using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: AssemblyTitle("GlyphfallSaver")]
[assembly: AssemblyProduct("GlyphfallSaver")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Daniel Castro Olivares")]
[assembly: AssemblyVersion("1.0.1")]

static class Program
{
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main(string[] args)
    {
        try { if (!SetProcessDpiAwarenessContext(new IntPtr(-4))) SetProcessDPIAware(); }
        catch (EntryPointNotFoundException) { SetProcessDPIAware(); }
        Application.EnableVisualStyles();

        // Windows passes /s (run), /p <hwnd> (preview) or /c[:hwnd] (configure).
        string mode = args.Length > 0 ? args[0].ToLowerInvariant() : "/c";
        if (mode.StartsWith("/s"))
        {
            var s = Settings.Load().Effective();
            FullScreen.Show(s, Application.Exit);
            Application.Run();
        }
        else if (mode.StartsWith("/p"))
        {
            long hwnd;
            string value = args.Length > 1 ? args[1] : mode.Substring(2).TrimStart(':');
            if (long.TryParse(value, out hwnd))
                Application.Run(new RainForm(Settings.Load().Effective(), new IntPtr(hwnd)));
        }
        else Application.Run(new SettingsForm());
    }
}
