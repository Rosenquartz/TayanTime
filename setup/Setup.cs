using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

// The name Windows shows for this program (UAC prompt, file properties).
[assembly: AssemblyTitle("TayanTime Setup")]
[assembly: AssemblyProduct("TayanTime")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace TayanTimeSetup
{
    // TayanTimeSetup.exe: installs TayanTime (embedded in this EXE) into
    // C:\Program Files\TayanTime. Runs as administrator (see setup.manifest).
    //
    // A copy of this EXE is installed as Uninstall.exe; Windows "Installed apps"
    // runs it with /uninstall.
    static class Program
    {
        public const string AppName = "TayanTime";
        public const string AppExe = "TayanTime.exe";
        public const string UninstallExe = "Uninstall.exe";
        private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\TayanTime";
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static string InstallDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), AppName); }
        }

        private static string StartMenuShortcut
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), AppName + ".lnk"); }
        }

        private static string DesktopShortcut
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), AppName + ".lnk"); }
        }

        private static string SettingsDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppName); }
        }

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (Array.IndexOf(args, "/uninstall") >= 0)
            {
                RunUninstall();
            }
            else
            {
                Application.Run(new SetupForm());
            }
        }

        // ---- Install ----

        public static void Install(bool desktopShortcut)
        {
            StopApp();
            Directory.CreateDirectory(InstallDir);

            // 1. The app, from this EXE's embedded resource.
            string appPath = Path.Combine(InstallDir, AppExe);
            using (Stream src = Assembly.GetExecutingAssembly().GetManifestResourceStream(AppExe))
            using (FileStream dst = File.Create(appPath))
            {
                src.CopyTo(dst);
            }

            // 2. The uninstaller: a copy of this EXE. Skip if we are already it.
            string self = Assembly.GetExecutingAssembly().Location;
            string uninstallPath = Path.Combine(InstallDir, UninstallExe);
            if (!string.Equals(Path.GetFullPath(self), Path.GetFullPath(uninstallPath), StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(self, uninstallPath, true);
            }

            // 3. Shortcuts (all users).
            CreateShortcut(StartMenuShortcut, appPath);
            if (desktopShortcut)
            {
                CreateShortcut(DesktopShortcut, appPath);
            }
            else if (File.Exists(DesktopShortcut))
            {
                File.Delete(DesktopShortcut);
            }

            // 4. The entry in Windows "Installed apps".
            using (RegistryKey key = Registry.LocalMachine.CreateSubKey(UninstallKey))
            {
                key.SetValue("DisplayName", AppName);
                key.SetValue("DisplayIcon", appPath);
                key.SetValue("DisplayVersion", "1.0");
                key.SetValue("InstallLocation", InstallDir);
                key.SetValue("UninstallString", "\"" + uninstallPath + "\" /uninstall");
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                long kb = (new FileInfo(appPath).Length + new FileInfo(uninstallPath).Length) / 1024;
                key.SetValue("EstimatedSize", (int)kb, RegistryValueKind.DWord);
            }
        }

        // Starts the app as the signed-in user, not as administrator: anything this
        // (elevated) process starts directly would also be elevated. Explorer runs
        // unelevated, so it launches the app normally.
        public static void LaunchApp()
        {
            Process.Start("explorer.exe", "\"" + Path.Combine(InstallDir, AppExe) + "\"");
        }

        // ---- Uninstall ----

        private static void RunUninstall()
        {
            if (MessageBox.Show("Uninstall TayanTime?", "TayanTime Uninstall",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }
            bool deleteSettings = MessageBox.Show(
                "Also delete your TayanTime settings (reminder times and message)?",
                "TayanTime Uninstall", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

            try
            {
                StopApp();

                DeleteFile(StartMenuShortcut);
                DeleteFile(DesktopShortcut);
                Registry.LocalMachine.DeleteSubKeyTree(UninstallKey, false);

                // The startup entry and settings of the user running the uninstall.
                using (RegistryKey run = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (run != null)
                    {
                        run.DeleteValue(AppName, false);
                    }
                }
                if (deleteSettings && Directory.Exists(SettingsDir))
                {
                    Directory.Delete(SettingsDir, true);
                }

                DeleteFile(Path.Combine(InstallDir, AppExe));

                // This EXE may be running from the install folder, and a running EXE
                // cannot delete itself: let a hidden cmd remove the folder after we exit.
                ProcessStartInfo cleanup = new ProcessStartInfo("cmd.exe",
                    "/c timeout /t 2 /nobreak >nul & rmdir /s /q \"" + InstallDir + "\"");
                cleanup.CreateNoWindow = true;
                cleanup.UseShellExecute = false;
                cleanup.WorkingDirectory = Path.GetTempPath();
                Process.Start(cleanup);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Uninstall did not finish:\n" + ex.Message, "TayanTime Uninstall",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            MessageBox.Show("TayanTime was uninstalled.", "TayanTime Uninstall",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // ---- Helpers ----

        // Closes every running copy of the app so its files can be replaced or removed.
        private static void StopApp()
        {
            foreach (Process p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(AppExe)))
            {
                try
                {
                    p.Kill();
                    p.WaitForExit(5000);
                }
                catch (Exception)
                {
                    // Already gone.
                }
                p.Dispose();
            }
        }

        private static void DeleteFile(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        // Creates a .lnk with Windows Script Host, through COM late binding.
        private static void CreateShortcut(string lnkPath, string target)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(shellType);
            object link = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell,
                new object[] { lnkPath });
            Type linkType = link.GetType();
            linkType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { target });
            linkType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link,
                new object[] { Path.GetDirectoryName(target) });
            linkType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, link, new object[] { target + ",0" });
            linkType.InvokeMember("Description", BindingFlags.SetProperty, null, link,
                new object[] { "TayanTime time reminders" });
            linkType.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
        }
    }

    // The one-screen installer window.
    class SetupForm : Form
    {
        private CheckBox desktopBox;
        private CheckBox launchBox;
        private Button installButton;

        public SetupForm()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "TayanTime Setup";
            Font = new Font("Segoe UI", 9f);
            Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(460, 230);

            Label title = new Label();
            title.Text = "Install TayanTime";
            title.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            title.AutoSize = true;
            title.Location = new Point(16, 14);
            Controls.Add(title);

            Label info = new Label();
            info.Text = "TayanTime will be installed to:\n" + Program.InstallDir +
                        "\n\nIt also gets a Start Menu shortcut and an entry in Installed apps.";
            info.SetBounds(16, 48, 428, 76);
            Controls.Add(info);

            desktopBox = new CheckBox();
            desktopBox.Text = "Create a desktop shortcut";
            desktopBox.AutoSize = true;
            desktopBox.Location = new Point(18, 130);
            Controls.Add(desktopBox);

            launchBox = new CheckBox();
            launchBox.Text = "Launch TayanTime when done";
            launchBox.Checked = true;
            launchBox.AutoSize = true;
            launchBox.Location = new Point(18, 154);
            Controls.Add(launchBox);

            installButton = new Button();
            installButton.Text = "Install";
            installButton.SetBounds(272, 190, 84, 28);
            installButton.Click += OnInstall;
            Controls.Add(installButton);
            AcceptButton = installButton;

            Button cancel = new Button();
            cancel.Text = "Cancel";
            cancel.SetBounds(364, 190, 84, 28);
            cancel.Click += delegate { Close(); };
            Controls.Add(cancel);
            CancelButton = cancel;

            ResumeLayout(false);
        }

        private void OnInstall(object sender, EventArgs e)
        {
            installButton.Enabled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                Program.Install(desktopBox.Checked);
            }
            catch (Exception ex)
            {
                Cursor = Cursors.Default;
                installButton.Enabled = true;
                MessageBox.Show(this, "Install did not finish:\n" + ex.Message, "TayanTime Setup",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Cursor = Cursors.Default;
            if (launchBox.Checked)
            {
                Program.LaunchApp();
            }
            MessageBox.Show(this, "TayanTime is installed.", "TayanTime Setup",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }
    }
}
