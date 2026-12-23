// Setup and uninstall for TiaDark. Everything goes to the current user: no administrator rights, nothing in the TIA folders.
// Switches: /S silent, /D=folder, /A start with Windows, /K desktop shortcut, /U uninstall.
using System; using System.Diagnostics; using System.Drawing; using System.IO; using System.Reflection; using System.Runtime.InteropServices; using System.Threading; using System.Windows.Forms; using Microsoft.Win32;
[assembly: AssemblyTitle("TiaDark Setup")]
[assembly: AssemblyProduct("TiaDark")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]

static class Setup
{
    public const string Version = "1.2";
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\TiaDark";
    public static string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\TiaDark");
    static string App { get { return Path.Combine(Folder, "TiaDark.exe"); } }
    static string Remover { get { return Path.Combine(Folder, "Uninstall.exe"); } }
    static string MenuLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "TiaDark.lnk"); } }
    static string DeskLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "TiaDark.lnk"); } }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool MoveFileEx(string a, string b, int f);

    [STAThread]
    static int Main(string[] args)
    {
        bool silent = false, remove = false, auto = false, desk = false, moved = false;
        foreach (string a in args)
        {
            string u = a.ToUpperInvariant(); if (u == "/S") silent = true; else if (u == "/U") remove = true; else if (u == "/A") auto = true; else if (u == "/K") desk = true; else if (u == "/MOVED") moved = true;
            else if (u.StartsWith("/D=")) Folder = Path.GetFullPath(a.Substring(3));
        }
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            if (remove || string.Equals(Path.GetFileName(Application.ExecutablePath), "Uninstall.exe", StringComparison.OrdinalIgnoreCase)) return Uninstall(silent, moved);
            if (silent) { Stop(false); Install(auto, desk); return 0; }
            using (Window w = new Window()) Application.Run(w); return 0;
        }
        catch (Exception e) { if (!silent) MessageBox.Show(e.Message, "TiaDark", MessageBoxButtons.OK, MessageBoxIcon.Error); return 1; }
    }

    // Copies of the program that run now. any: also those from another folder.
    public static bool Stop(bool any)
    {
        bool other = false;
        foreach (Process p in Process.GetProcessesByName("TiaDark"))
            using (p)
            {
                string f = null; try { f = p.MainModule.FileName; } catch { }
                if (any || string.Equals(f, App, StringComparison.OrdinalIgnoreCase)) { try { p.Kill(); p.WaitForExit(5000); } catch { other = true; } } else other = true;
            }
        return other;
    }

    public static void Install(bool auto, bool desk)
    {
        if (Environment.OSVersion.Version.Major < 10 || !Environment.Is64BitOperatingSystem) throw new Exception("64-bit Windows 10 or 11 is required.");
        Directory.CreateDirectory(Folder);
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("TiaDark.exe")) using (FileStream f = File.Create(App)) s.CopyTo(f);
        if (!string.Equals(Application.ExecutablePath, Remover, StringComparison.OrdinalIgnoreCase)) File.Copy(Application.ExecutablePath, Remover, true);
        Link(MenuLink); if (desk) Link(DeskLink);
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey)) if (auto) k.SetValue("TiaDark", "\"" + App + "\"");
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(UninstallKey))
        {
            k.SetValue("DisplayName", "TiaDark"); k.SetValue("DisplayVersion", Version); k.SetValue("DisplayIcon", App); k.SetValue("InstallLocation", Folder);
            k.SetValue("UninstallString", "\"" + Remover + "\" /U"); k.SetValue("QuietUninstallString", "\"" + Remover + "\" /U /S"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1);
            k.SetValue("EstimatedSize", (int)((new FileInfo(App).Length + new FileInfo(Remover).Length) / 1024));
        }
    }
    public static void Launch() { Process.Start(new ProcessStartInfo(App) { WorkingDirectory = Folder, UseShellExecute = true }); }

    static void Link(string file)
    {
        Type t = Type.GetTypeFromProgID("WScript.Shell"); object sh = Activator.CreateInstance(t);
        object l = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { file }); Type q = l.GetType();
        q.InvokeMember("TargetPath", BindingFlags.SetProperty, null, l, new object[] { App }); q.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, l, new object[] { Folder });
        q.InvokeMember("Description", BindingFlags.SetProperty, null, l, new object[] { "Dark theme for TIA Portal" }); q.InvokeMember("Save", BindingFlags.InvokeMethod, null, l, null);
    }
    static string Target(string file)
    {
        if (!File.Exists(file)) return ""; Type t = Type.GetTypeFromProgID("WScript.Shell"); object l = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, Activator.CreateInstance(t), new object[] { file });
        return (string)l.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, l, null);
    }

    static int Uninstall(bool silent, bool moved)
    {
        if (!moved)
        {
            // A running program cannot delete itself: a copy in the temp folder does the work.
            Folder = Path.GetDirectoryName(Application.ExecutablePath);
            if (!File.Exists(App)) throw new Exception("TiaDark is not installed here.");
            if (!silent && MessageBox.Show("Remove TiaDark from this computer?", "TiaDark", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return 2;
            string temp = Path.Combine(Path.GetTempPath(), "TiaDark_remove_" + Guid.NewGuid().ToString("N") + ".exe"); File.Copy(Application.ExecutablePath, temp);
            Process.Start(new ProcessStartInfo(temp, "/U /MOVED " + (silent ? "/S " : "") + "\"/D=" + Folder + "\"") { UseShellExecute = false, WorkingDirectory = Path.GetTempPath() }); return 0;
        }
        Stop(false);
        foreach (string l in new[] { MenuLink, DeskLink }) if (string.Equals(Target(l), App, StringComparison.OrdinalIgnoreCase)) File.Delete(l);
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true)) if (k != null && string.Equals(k.GetValue("TiaDark") as string, "\"" + App + "\"", StringComparison.OrdinalIgnoreCase)) k.DeleteValue("TiaDark", false);
        bool mine; using (RegistryKey k = Registry.CurrentUser.OpenSubKey(UninstallKey)) mine = k != null && string.Equals(k.GetValue("InstallLocation") as string, Folder, StringComparison.OrdinalIgnoreCase);
        if (mine) Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);
        // Only the files of this program, the folder only when it is empty.
        foreach (string f in new[] { App, Path.ChangeExtension(App, ".log"), Remover })
            for (int n = 0; File.Exists(f); n++) { try { File.Delete(f); } catch { if (n > 40) throw; Thread.Sleep(150); } }
        if (Directory.Exists(Folder) && Directory.GetFileSystemEntries(Folder).Length == 0) Directory.Delete(Folder);
        MoveFileEx(Application.ExecutablePath, null, 4); // the copy goes at the next start of Windows
        if (!silent) MessageBox.Show("TiaDark has been removed.", "TiaDark", MessageBoxButtons.OK, MessageBoxIcon.Information); return 0;
    }
}

sealed class Window : Form
{
    readonly CheckBox auto = new CheckBox(), desk = new CheckBox(), run = new CheckBox(); readonly Button ok = new Button(), no = new Button(); readonly Label text = new Label(); bool done;
    static readonly Color Back = Color.FromArgb(30, 35, 56), Panel = Color.FromArgb(43, 52, 82), Accent = Color.FromArgb(59, 123, 234), Soft = Color.FromArgb(190, 199, 224);
    public Window()
    {
        AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi; SuspendLayout();
        Text = "TiaDark Setup " + Setup.Version; Font = new Font("Segoe UI", 9.75f); BackColor = Back; ForeColor = Color.White; ClientSize = new Size(500, 330); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        Label head = new Label { Text = "TiaDark", Font = new Font("Segoe UI Semibold", 18f), Location = new Point(24, 18), AutoSize = true };
        text.Text = "Dark theme and modern icons for TIA Portal V21.\r\nTIA files and projects are not changed. No administrator rights needed.\r\n\r\nFolder: " + Setup.Folder; text.ForeColor = Soft; text.Location = new Point(26, 62); text.Size = new Size(450, 94);
        Box(auto, "Start with Windows", 166, true); Box(desk, "Desktop shortcut", 194, false); Box(run, "Start after setup", 222, true);
        Key(ok, "Install", 256, Accent); Key(no, "Cancel", 374, Panel); ok.Click += delegate { Go(); }; no.Click += delegate { Close(); }; AcceptButton = ok; CancelButton = no;
        Controls.AddRange(new Control[] { head, text, auto, desk, run, ok, no }); ResumeLayout(false); PerformLayout();
    }
    void Box(CheckBox b, string s, int y, bool on) { b.Text = s; b.Location = new Point(28, y); b.AutoSize = true; b.Checked = on; }
    void Key(Button b, string s, int x, Color c) { b.Text = s; b.Location = new Point(x, 274); b.Size = new Size(108, 34); b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0; b.BackColor = c; }
    void Go()
    {
        if (done) { Close(); return; }
        try
        {
            ok.Enabled = no.Enabled = false; Cursor = Cursors.WaitCursor; bool start = run.Checked;
            if (Setup.Stop(false) && start)
            {
                if (MessageBox.Show(this, "TiaDark is already running from another folder. Close it and start the new one?", "TiaDark", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) Setup.Stop(true); else start = false;
            }
            Setup.Install(auto.Checked, desk.Checked); if (start) Setup.Launch();
            text.Text = "TiaDark is installed.\r\n\r\nSwitch the dark theme with Win+F12, the moon in the TIA title bar or the icon next to the clock."; auto.Visible = desk.Visible = run.Visible = no.Visible = false; ok.Text = "Close"; ok.Left = no.Left; done = true;
        }
        catch (Exception e) { MessageBox.Show(this, e.Message, "TiaDark", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        finally { ok.Enabled = no.Enabled = true; Cursor = Cursors.Default; }
    }
}
