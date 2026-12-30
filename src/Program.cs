using System.Windows;
using System.IO;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Interop;
namespace Linde;

internal static class Program
{
    internal static readonly string Local = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Linde");
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr handle);
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd, int id);
    internal const int ShortcutId = 0x4C54;
    internal static void Bind(Panel window, Application app)
    {
        var h = new WindowInteropHelper(window).EnsureHandle();
        var source = HwndSource.FromHwnd(h)!;
        source.AddHook((IntPtr handle, int msg, IntPtr wp, IntPtr lp, ref bool handled) =>
        {
            if (msg == 0x0312 && wp.ToInt32() == ShortcutId)
            {
                handled = true;
                window.Reveal();
            }
            return IntPtr.Zero;
        });
        if (RegisterHotKey(h, ShortcutId, 0x4001, 0x54))
        {
            app.Exit += (_, _) => UnregisterHotKey(h, ShortcutId);
            return;
        }
        MessageBox.Show("Alt + T está ocupado. Puedes abrir Linde ejecutando Linde.exe. Libera el atajo y reinicia Linde para activarlo.", "Linde");
    }
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int l, t, r, b; }
    [StructLayout(LayoutKind.Sequential)] struct Info { public int size; public Rect monitor, work; public int flags; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr mon, ref Info data);
    [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr mon, int type, out uint x, out uint y);
    internal static void Position(Panel w, IntPtr old)
    {
        var m = MonitorFromWindow(old, 1);
        Info a = new() { size = Marshal.SizeOf<Info>() };
        if (!GetMonitorInfo(m, ref a)) return;
        GetDpiForMonitor(m, 0, out uint dpi, out _); double scale = dpi > 0 ? dpi / 96.0 : 1;
        var r = a.work;
        double height = (r.b - r.t) / scale;
        w.Width = Math.Min(616, (r.r - r.l) / scale);
        w.Left = (r.l + r.r) / (2 * scale) - w.Width / 2;
        w.Top = r.t / scale + Math.Clamp(height * .093, 12, 135);
        w.Scroll.MaxHeight = Math.Clamp(height * .65 - 230, 98, 350);
    }
    [STAThread]
    static void Main(string[] args)
    {
        string key = @"Local\Linde-Orbita-7CF1";
        using var guard = new Mutex(true, key, out bool fresh);
        using var wake = new EventWaitHandle(false, EventResetMode.AutoReset, key + "-show");
        if (!fresh)
        {
            foreach (var p in Process.GetProcessesByName("Linde"))
            {
                if (p.Id != Environment.ProcessId) try { if (p.MainModule?.FileName == Environment.ProcessPath) AllowSetForegroundWindow(p.Id); } catch { }
            }
            if (!args.Contains("--background")) wake.Set();
            return;
        }
        try
        {
            Directory.CreateDirectory(Local);
            System.Windows.Media.RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var win = new Panel();
            var watcher = ThreadPool.RegisterWaitForSingleObject(wake, (_, _) => app.Dispatcher.BeginInvoke(win.Reveal), null, -1, false);
            app.Exit += (_, _) => { watcher.Unregister(null); win.Release(); };
            Bind(win, app);
            if (!args.Contains("--background")) win.Reveal();
            else
            {
                Position(win, GetForegroundWindow());
                win.Measure(new System.Windows.Size(win.Width, double.PositiveInfinity));
                win.Arrange(new System.Windows.Rect(win.DesiredSize));
                win.UpdateLayout();
            }
            app.Run();
        }
        catch (Exception e)
        {
            MessageBox.Show("No se pudo iniciar Linde. " + e.GetType().Name, "Linde");
        }
        finally { guard.ReleaseMutex(); }
    }
}
