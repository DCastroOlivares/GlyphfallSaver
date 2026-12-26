using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

// Installs GlyphfallSaver for the current user, without administrator rights.
// The files travel inside this program as resources; a copy of it stays in the folder to uninstall.
//   (nothing)    window to install       /uninstall   uninstall
//   /silent      with no questions       /settings    open the settings of the screensaver
static class Installer
{
    const string Name = "GlyphfallSaver";
    const string Page = "https://github.com/DCastroOlivares/GlyphfallSaver";
    const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + Name;
    const string DesktopKey = @"Control Panel\Desktop";
    const string Current = "SCRNSAVE.EXE", Wait = "ScreenSaveTimeOut";
    const int DefaultWait = 600; // seconds, only when Windows has none

    [DllImport("user32.dll")] static extern bool SystemParametersInfo(int action, int value, IntPtr pointer, int flags);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetShortPathName(string path, StringBuilder result, int size);

    static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Name);
    static readonly string Saver = Path.Combine(Folder, Name + ".scr");
    static readonly string Copy = Path.Combine(Folder, "Setup.exe");
    static readonly string Shortcut = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Name + ".lnk");

    static string Version
    {
        get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(3); }
    }

    static string T(string spanish, string english)
    {
        return System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es" ? spanish : english;
    }

    [STAThread]
    static int Main(string[] args)
    {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        var options = new List<string>(args);
        bool silent = options.Contains("/silent");
        try
        {
            if (options.Contains("/settings")) { OpenSettings(); return 0; }
            if (options.Contains("/uninstall"))
            {
                string question = T("\u00BFQuitar GlyphfallSaver y sus ajustes?", "Remove GlyphfallSaver and its settings?");
                if (!silent && MessageBox.Show(question, Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return 1;
                Uninstall();
                if (!silent) MessageBox.Show(T("GlyphfallSaver se ha quitado.", "GlyphfallSaver has been removed."), Name);
                return 0;
            }
            if (silent) { Install(true); return 0; }
            Application.Run(new Window());
            return 0;
        }
        catch (Exception e)
        {
            if (!silent) ShowError(e);
            return 2;
        }
    }

    static void ShowError(Exception e)
    {
        string help = e is IOException || e is UnauthorizedAccessException
            ? T("Si el salvapantallas o sus ajustes est\u00E1n abiertos, ci\u00E9rralos y vuelve a intentarlo.", "If the screensaver or its settings are open, close them and try again.") + "\n\n" : "";
        MessageBox.Show(help + e.Message, Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    static void OpenSettings()
    {
        Process.Start(new ProcessStartInfo(Saver, "/c") { UseShellExecute = false }); // the shell would run it full screen
    }

    // The resources are named like the files, with "/" between folders.
    static string Target(string resource) { return Path.Combine(Folder, resource.Replace('/', '\\')); }

    static void Install(bool activate)
    {
        var assembly = Assembly.GetExecutingAssembly();
        long bytes = 0;
        foreach (string resource in assembly.GetManifestResourceNames())
        {
            string target = Target(resource);
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            using (var from = assembly.GetManifestResourceStream(resource))
            using (var to = File.Create(target)) { from.CopyTo(to); bytes += from.Length; }
        }
        if (!string.Equals(Application.ExecutablePath, Copy, StringComparison.OrdinalIgnoreCase)) File.Copy(Application.ExecutablePath, Copy, true);
        bytes += new FileInfo(Copy).Length;

        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link = shell.CreateShortcut(Shortcut);
        link.TargetPath = Copy;
        link.Arguments = "/settings";
        link.Description = T("Ajustes de GlyphfallSaver", "GlyphfallSaver settings");
        link.Save();

        using (var key = Registry.CurrentUser.CreateSubKey(UninstallKey))
        {
            key.SetValue("DisplayName", Name);
            key.SetValue("DisplayVersion", Version);
            key.SetValue("Publisher", "Daniel Castro Olivares");
            key.SetValue("URLInfoAbout", Page);
            key.SetValue("InstallLocation", Folder);
            key.SetValue("DisplayIcon", Copy);
            key.SetValue("UninstallString", "\"" + Copy + "\" /uninstall");
            key.SetValue("QuietUninstallString", "\"" + Copy + "\" /uninstall /silent");
            key.SetValue("EstimatedSize", (int)(bytes / 1024), RegistryValueKind.DWord);
            key.SetValue("NoModify", 1, RegistryValueKind.DWord);
            key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            if (activate) Activate(key);
        }
    }

    static bool IsOurs(string path)
    {
        return path != null && (string.Equals(path, Saver, StringComparison.OrdinalIgnoreCase) || string.Equals(path, Short(Saver), StringComparison.OrdinalIgnoreCase));
    }

    // Windows itself writes the short path, because of the spaces.
    static string Short(string path)
    {
        var result = new StringBuilder(1024);
        int length = GetShortPathName(path, result, result.Capacity);
        return length > 0 && length < result.Capacity ? result.ToString() : path;
    }

    // Chooses the screensaver and remembers what was there, for the day it is uninstalled.
    static void Activate(RegistryKey memory)
    {
        using (var desktop = Registry.CurrentUser.CreateSubKey(DesktopKey))
        {
            string before = desktop.GetValue(Current) as string;
            if (!IsOurs(before)) memory.SetValue("PreviousSaver", before ?? "");
            desktop.SetValue(Current, Short(Saver));
            int seconds;
            if (!int.TryParse(desktop.GetValue(Wait) as string, out seconds) || seconds <= 0)
            {
                SystemParametersInfo(0x0F, DefaultWait, IntPtr.Zero, 3); // SPI_SETSCREENSAVETIMEOUT, saved and announced
                desktop.SetValue(Wait, DefaultWait.ToString());
                memory.SetValue("WaitAdded", 1, RegistryValueKind.DWord);
            }
        }
        SystemParametersInfo(0x11, 1, IntPtr.Zero, 3); // SPI_SETSCREENSAVEACTIVE
    }

    static void Uninstall()
    {
        if (File.Exists(Saver)) File.Delete(Saver); // first: if it is running nothing else is touched
        using (var memory = Registry.CurrentUser.OpenSubKey(UninstallKey))
        using (var desktop = Registry.CurrentUser.CreateSubKey(DesktopKey))
        {
            if (IsOurs(desktop.GetValue(Current) as string) || PointsHere(desktop.GetValue(Current) as string))
            {
                string before = memory == null ? "" : memory.GetValue("PreviousSaver") as string;
                if (string.IsNullOrEmpty(before)) desktop.DeleteValue(Current, false);
                else desktop.SetValue(Current, before);
                if (memory != null && memory.GetValue("WaitAdded") != null && desktop.GetValue(Wait) as string == DefaultWait.ToString()) desktop.DeleteValue(Wait, false);
            }
        }
        // Only what was installed: the fonts added by the user stay.
        foreach (string resource in Assembly.GetExecutingAssembly().GetManifestResourceNames()) File.Delete(Target(resource));
        File.Delete(Shortcut);
        Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);
        Registry.CurrentUser.DeleteSubKeyTree(@"Software\" + Name, false);
        string fonts = Path.Combine(Folder, "fonts");
        if (Directory.Exists(fonts) && Directory.GetFileSystemEntries(fonts).Length == 0) Directory.Delete(fonts);
        if (!File.Exists(Copy)) return;
        // This program cannot delete itself while it runs. "rmdir" leaves the folder if something is still in it.
        string command = "/d /c \"ping -n 3 127.0.0.1 >nul & del /q \"" + Copy + "\" & rmdir \"" + Folder + "\"\"";
        Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), command) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetTempPath() });
    }

    // The short path cannot be asked for once the file is gone.
    static bool PointsHere(string path)
    {
        try { return !string.IsNullOrEmpty(path) && string.Equals(Path.GetFullPath(path), Saver, StringComparison.OrdinalIgnoreCase) || (path != null && path.StartsWith(Short(Folder) + "\\", StringComparison.OrdinalIgnoreCase)); }
        catch (ArgumentException) { return false; }
    }

    class Window : Form
    {
        public Window()
        {
            Font = SystemFonts.MessageBoxFont;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96, 96);
            Text = Installer.Name + " " + Version; // "Name" alone is the one of the window
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = SystemColors.Window;
            ClientSize = new Size(440, 232);
            var title = new Label { Text = Installer.Name, Font = new Font(Font.FontFamily, 16), Location = new Point(20, 16), AutoSize = true };
            var about = new Label
            {
                Location = new Point(22, 58), Size = new Size(396, 64),
                Text = T("Salvapantallas de escritura animada, con sus fuentes. Se instala solo para tu usuario y se quita desde las aplicaciones instaladas de Windows.",
                         "Animated writing screensaver, with its fonts. It is installed only for your user and can be removed from the installed apps of Windows.")
            };
            var use = new CheckBox { Text = T("Usarlo como salvapantallas", "Use it as the screensaver"), Location = new Point(24, 126), AutoSize = true, Checked = true };
            var note = new LinkLabel { Text = T("P\u00E1gina del proyecto", "Project page"), Location = new Point(22, 190), AutoSize = true };
            note.LinkClicked += delegate { Process.Start(Page); };
            var install = new Button { Text = T("Instalar", "Install"), Location = new Point(222, 184), Size = new Size(94, 30) };
            var close = new Button { Text = T("Cancelar", "Cancel"), Location = new Point(324, 184), Size = new Size(94, 30), DialogResult = DialogResult.Cancel };
            close.Click += delegate { Close(); };
            bool done = false;
            install.Click += delegate
            {
                try
                {
                    if (done) { OpenSettings(); Close(); return; }
                    Cursor = Cursors.WaitCursor;
                    Install(use.Checked);
                    done = true;
                    use.Visible = false;
                    about.Height *= 2;
                    about.Text = T("Instalado. Para cambiar de modo, colores o texto abre \u00ABGlyphfallSaver\u00BB en el men\u00FA Inicio. El tiempo de espera se elige en la configuraci\u00F3n del protector de pantalla de Windows.",
                                   "Installed. To change the mode, colors or text, open \"GlyphfallSaver\" in the Start menu. The waiting time is chosen in the screen saver settings of Windows.");
                    install.Text = T("Ajustes", "Settings");
                    close.Text = T("Cerrar", "Close");
                }
                catch (Exception e) { ShowError(e); }
                finally { Cursor = Cursors.Default; }
            };
            AcceptButton = install;
            CancelButton = close;
            Controls.AddRange(new Control[] { title, about, use, note, install, close });
        }
    }
}
