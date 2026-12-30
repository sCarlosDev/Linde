using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Interop;
using System.IO;
namespace Linde;

public partial class Panel : Window
{
    readonly DispatcherTimer idle = new() { Interval = TimeSpan.FromSeconds(15) };
    readonly string consent;
    bool connected, large;
    int direction;
    IntPtr previous;
    IMotor? engine;
    CancellationTokenSource? active;
    dynamic? speech;
    readonly Dictionary<string, object> voices = new();
    string english = "", translation = "";
    const string Help = "* De oído (pista opcional)";
    public Panel() : this(Path.Combine(Program.Local, "conexion-autorizada")) { }

    internal Panel(string consentPath)
    {
        consent = consentPath;
        InitializeComponent();
        connected = File.Exists(consent);
        idle.Tick += (_, _) =>
        {
            idle.Stop();
            if (active == null) ReleaseEngine();
            if (!IsVisible)
            {
                voices.Clear(); speech = null;
                GC.Collect(2, GCCollectionMode.Optimized, false);
            }
        };
        Closing += (_, e) => { if (!exiting) { e.Cancel = true; Disappear(); } };
        Loaded += (_, _) => { Entry.Focus(); Keyboard.Focus(Entry); };
        ContentRendered += (_, _) => Entry.Focus();
    }
    bool exiting;
    public void Reveal()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var before = Program.GetForegroundWindow();
        if (before != hwnd) previous = before;
        Program.Position(this, previous);
        if (!IsVisible) Show();
        Activate(); Program.SetForegroundWindow(new WindowInteropHelper(this).Handle);
        Entry.Focus(); Keyboard.Focus(Entry); Entry.SelectAll();
        connected = File.Exists(consent);
        if (!connected) ShowOptions();
    }
    void Disappear()
    {
        if (!IsVisible) return;
        Cancel(); Silence();
        bool restore = IsActive;
        Hide();
        if (restore && previous != IntPtr.Zero) Program.SetForegroundWindow(previous);
        Entry.Clear(); Entry.ClearUndoSafe(); ResetView(); Prefs.Visibility = Visibility.Collapsed;
        direction = 0; Label(); ArmIdle();
    }
    void ArmIdle() { idle.Stop(); if (engine != null || !IsVisible) idle.Start(); }
    void ReleaseEngine() { var old = engine; engine = null; if (old != null) Task.Run(old.Dispose); }
    internal void Release() { Cancel(); Silence(); engine?.Dispose(); engine = null; }
    void ExitNow(object sender, RoutedEventArgs e) { exiting = true; idle.Stop(); Application.Current.Shutdown(); }
    void HideNow(object sender, RoutedEventArgs e) => Disappear();
    void Cancel() { var pending = active; active = null; pending?.Cancel(); ArmIdle(); }
    void ResetView()
    {
        Result.Visibility = Notice.Visibility = Guess.Visibility = Visibility.Collapsed;
        Answer.Text = Guess.Text = Notice.Text = english = translation = ""; Extra.Children.Clear();
        State.Text = Help; Learn.Content = "Tab   Ampliar"; large = false;
    }
    void Typed(object s, TextChangedEventArgs e)
    {
        if (!IsInitialized) return;
        Cancel(); ResetView(); Silence(); Label();
        Hint.Visibility = Entry.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (Ear) State.Text = "De oído · Añade (pista)";
    }
    bool Ear => Entry.Text.TrimStart().StartsWith('*');
    void Label()
    {
        EarLamp.Visibility = Ear ? Visibility.Visible : Visibility.Collapsed;
        Lang.Visibility = Ear ? Visibility.Collapsed : Visibility.Visible;
        Lang.Content = direction switch { 1 => "EN → ES", 2 => "ES → EN", _ => "Auto  ·  EN ⇄ ES" };
    }
    void Flip(object? s, RoutedEventArgs? e)
    {
        if (!Ear) { Cancel(); direction = (direction + 1) % 3; ResetView(); Label(); }
        Entry.Focus();
    }
    void Keyed(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { Disappear(); e.Handled = true; return; }
        if (e.Key == Key.I && Keyboard.Modifiers == ModifierKeys.Control) { Flip(null, null); e.Handled = true; return; }
        if (e.Key == Key.C && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift)) { Copy(null!, null!); e.Handled = true; return; }
        if (e.Key == Key.F2 || e.Key == Key.F3) { Speak(e.Key == Key.F2 ? USA : UK, null!); e.Handled = true; return; }
        if (!Entry.IsKeyboardFocused || Keyboard.Modifiers != ModifierKeys.None) return;
        if (e.Key is Key.Return or Key.Tab)
        {
            e.Handled = true; if (!e.IsRepeat) { if (e.Key == Key.Return) Fast(sender, e); else Deep(sender, e); }
        }
    }
    void Fast(object s, RoutedEventArgs e) => _ = Go(false);
    void Deep(object s, RoutedEventArgs e)
    {
        if (large && active == null && translation.Length > 0) { large = false; Extra.Visibility = Visibility.Collapsed; Learn.Content = "Tab   Ampliar"; Entry.Focus(); return; }
        if (Extra.Visibility == Visibility.Collapsed && Extra.Children.Count > 0) { large = true; Extra.Visibility = Visibility.Visible; Learn.Content = "Tab   Contraer"; Entry.Focus(); return; }
        _ = Go(true);
    }
    void Warn(string message) { Notice.Text = message; Notice.Visibility = Visibility.Visible; }
    async Task Go(bool expand)
    {
        Entry.Focus();
        if (!connected || !File.Exists(consent)) { connected = false; ShowOptions(); return; }
        if (active != null) return;
        Consulta q;
        try { q = Consulta.Crear(Entry.Text, direction, expand); }
        catch (Aviso a) { Warn(a.Message); return; }
        if (!expand) ResetView();
        Silence();
        Notice.Visibility = Prefs.Visibility = Visibility.Collapsed;
        using var src = new CancellationTokenSource(); active = src; idle.Stop();
        var c = src.Token; var motor = engine ??= new Plus(); large = expand;
        State.Text = expand ? "Analizando…" : q.Oido ? "Interpretando…" : "Traduciendo…";
        Learn.Content = "Tab   Ampliar";
        try
        {
            var output = await Task.Run(() => motor.Traducir(q, c, chunk =>
            {
                if (!chunk.Contains('\n') || c.IsCancellationRequested) return;
                Dispatcher.InvokeAsync(() => { if (active == src) Display(q, chunk, false); });
            }), c);
            if (active != src) return;
            Display(q, output, true);
            Learn.Content = expand ? "Tab   Contraer" : "Tab   Ampliar";
            LoadSpeech();
        }
        catch (OperationCanceledException) when (c.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (active == src)
            {
                Warn(ex is Aviso ? ex.Message : "No se pudo conectar con Codex. Comprueba tu conexión y pulsa Enter.");
                large = false; ReleaseEngine();
            }
        }
        finally
        {
            if (active == src) { active = null; State.Text = Help; ArmIdle(); }
        }
    }
    void Display(Consulta q, string output, bool final)
    {
        var lines = output.Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length == 0) return;
        var parts = lines[0].Trim(' ', '|', '*').Split('|', 3, StringSplitOptions.TrimEntries);
        string src = parts[0].ToUpperInvariant();
        bool valid = parts.Length == 3 && src is "EN" or "ES" && parts[1].Length > 0 && parts[2].Length > 0;
        if (!valid && !final) return;
        Caption.Text = q.Oido ? "INTERPRETACIÓN PROBABLE" : !valid ? "RESPUESTA" : src == "EN" ? "INGLÉS   →   ESPAÑOL" : "ESPAÑOL   →   INGLÉS";
        english = valid ? parts[1] : ""; translation = valid ? parts[q.Oido || src == "EN" ? 2 : 1] : lines[0];
        Guess.Visibility = q.Oido && valid ? Visibility.Visible : Visibility.Collapsed;
        Guess.Text = english;
        Answer.Text = translation;
        Result.Visibility = Visibility.Visible;
        if (!final) return;
        Extra.Visibility = Visibility.Visible; Extra.Children.Clear(); Scroll.ScrollToTop();
        foreach (string raw in lines.Skip(1))
        {
            string line = raw.Trim(' ', '|', '*'); int sep = line.IndexOf('|');
            if (sep > 0 && sep < 40)
            {
                Extra.Children.Add(new TextBlock { Text = line[..sep].Trim().ToUpperInvariant(), FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Caption.Foreground, Margin = new(0, 12, 0, 3) });
                line = line[(sep + 1)..];
            }
            Extra.Children.Add(new TextBlock { Text = line.Trim().Replace("|", "  ·  "), FontSize = 15, TextWrapping = TextWrapping.Wrap, LineHeight = 21, Margin = new(0, 3, 6, 0) });
        }
    }
    void LoadSpeech()
    {
        try
        {
            if (speech == null)
            {
                speech = Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpVoice")!);
                foreach (var k in new[] { "409", "809" })
                {
                    dynamic vs = speech!.GetVoices("Language=" + k, "");
                    if (vs.Count > 0) voices[k] = vs.Item(0);
                }
            }
        }
        catch { }
        USA.Visibility = english.Length > 0 && voices.ContainsKey("409") ? Visibility.Visible : Visibility.Collapsed;
        UK.Visibility = english.Length > 0 && voices.ContainsKey("809") ? Visibility.Visible : Visibility.Collapsed;
    }
    void Silence() { try { if (speech != null) speech.Speak("", 19); } catch { } }
    void Speak(object s, RoutedEventArgs e)
    {
        if (english.Length == 0) return;
        if (!voices.TryGetValue((string)((Button)s).Tag, out object? v)) { Warn("Esa voz no está instalada en Windows."); return; }
        try { speech!.Voice = v; speech.Speak(english, 19); } catch { Warn("No se ha podido reproducir la voz."); }
        Entry.Focus();
    }
    void Copy(object s, RoutedEventArgs e)
    {
        if (translation.Length == 0) return;
        try { Clipboard.SetText(translation); State.Text = "Copiado"; } catch { Warn("Portapapeles ocupado."); }
        Entry.Focus();
    }
    void Settings(object s, RoutedEventArgs e) { if (Prefs.IsVisible) { Prefs.Visibility = Visibility.Collapsed; Entry.Focus(); } else ShowOptions(); }
    void ShowOptions()
    {
        Prefs.Visibility = Visibility.Visible;
        Privacy.Text = connected ? "ChatGPT Plus mediante Codex. Solo se envían consultas al pulsar Enter o Tab, o sus botones. Linde no guarda historial. Desconectar detiene el acceso de Linde y conserva tu sesión de Codex." : "Linde está desconectado. Inicia sesión en Codex con ChatGPT Plus. Al conectar, Enter y Tab o sus botones enviarán el texto y las pistas a OpenAI a través de Codex y consumirán cuota de tu plan.";
        Link.Content = connected ? "Desconectar Linde" : "Conectar con Codex";
    }
    void LinkClick(object sender, RoutedEventArgs e)
    {
        try
        {
            if (connected) { File.Delete(consent); Cancel(); ReleaseEngine(); Silence(); ResetView(); connected = false; ShowOptions(); }
            else { File.WriteAllText(consent, ""); connected = true; Prefs.Visibility = Visibility.Collapsed; }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Warn("No se ha podido guardar la opción.");
        }
        Entry.Focus();
    }
}
static class Limpieza { internal static void ClearUndoSafe(this TextBox t) { t.IsUndoEnabled = false; t.IsUndoEnabled = true; } }
