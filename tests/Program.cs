using System.IO;
using System.Windows;
using System.Windows.Controls;
using Linde;

internal static class Tests
{
    static int checks;
    static void Check(bool value, string name)
    {
        if (!value) throw new Exception($"Falló la prueba «{name}»");
        Console.WriteLine($"OK  {name}");
        checks++;
    }

    static bool Rejected(Action action)
    {
        try { action(); return false; }
        catch (Aviso) { return true; }
    }

    static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    [STAThread]
    static void Main()
    {
        Check(Consulta.Crear("  Me apunto  ", 2) == new Consulta("Me apunto", Sentido: 2), "ES a EN");
        Check(Consulta.Crear("Hello (again)").Texto == "Hello (again)", "Paréntesis literales");
        Check(Consulta.Crear(" *As the matter of fact (La verdad) ", 2, true) ==
            new Consulta("As the matter of fact", "La verdad", true, 1, true), "De oído con pista");
        Check(Consulta.Crear("*ai dunno") == new Consulta("ai dunno", "", true, 1), "De oído sin pista");
        Check(Rejected(() => Consulta.Crear("  ")), "Entrada vacía");
        Check(Rejected(() => Consulta.Crear("* (pista)")), "Falta la frase");
        Environment.SetEnvironmentVariable("LINDE_CODEX_EXE", @"relative\codex.exe");
        Check(Rejected(() => Plus.Buscar()), "Se rechazan rutas relativas");

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var flag = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            var panel = new Linde.Panel(flag);
            var content = (FrameworkElement)panel.Content;
            content.Measure(new Size(panel.Width, double.PositiveInfinity));
            content.Arrange(new Rect(content.DesiredSize));
            Check(content.DesiredSize.Height > 0, "Carga del contenido sin mostrar la ventana");
            panel.Entry.Text = "*ai dunno";
            Check(panel.EarLamp.Visibility == Visibility.Visible, "Indicador de oído");
            Click(panel.Quick);
            Check(panel.Prefs.Visibility == Visibility.Visible && !File.Exists(flag)
                && Equals(panel.Link.Content, "Conectar con Codex"), "Conexión desactivada al empezar");
            Click(panel.Link);
            Check(new FileInfo(flag).Length == 0, "El permiso solo guarda un archivo vacío");
            Click(panel.Link);
            Check(!File.Exists(flag), "Permiso revocado");
            Click(panel.Learn);
            Check(panel.Prefs.Visibility == Visibility.Visible && !File.Exists(flag),
                "Ampliar requiere permiso tras desconectar");
            panel.Release();
        }
        finally
        {
            File.Delete(flag);
            app.Shutdown();
        }
        Console.WriteLine($"{checks} pruebas superadas.");
    }
}
