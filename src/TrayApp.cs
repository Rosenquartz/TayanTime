using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace TayanTime
{
    // Runs the app with no main window: just a tray icon.
    // Owns the settings, the scheduler, the popup and the settings window.
    class TrayApp : ApplicationContext
    {
        private const int PopupSeconds = 60;
        private const int TestPopupSeconds = 5;

        private NotifyIcon trayIcon;
        private PopupForm popup;
        private SettingsForm settingsForm;
        private Settings settings;
        private Scheduler scheduler;
        private Control invoker;                  // runs code on the UI thread
        private RegisteredWaitHandle showSettingsWait;

        // showSettingsSignal is set by a second launch of the app (see Program).
        public TrayApp(EventWaitHandle showSettingsSignal)
        {
            // Only the installed copy (Program Files) manages the startup entry on its
            // own, so running a test copy from another folder never changes what
            // starts at sign-in.
            if (Settings.IsInstalledCopy)
            {
                if (!Settings.FileExists && Defaults.RunAtStartup)
                {
                    // First run for this user: apply the default "Run at Windows
                    // startup". Unticking it and saving turns it off for good.
                    Settings.StartupEnabled = true;
                }
                else if (Settings.StartupEnabled)
                {
                    // Point an existing entry at this copy (e.g. it pointed at a test copy).
                    Settings.StartupEnabled = true;
                }
            }
            settings = Settings.Load();

            scheduler = new Scheduler();
            scheduler.SetTimes(settings.Times);
            scheduler.Due += OnDue;
            scheduler.Start();

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Settings...", null, delegate { OpenSettings(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit", null, OnExit);

            trayIcon = new NotifyIcon();
            trayIcon.Icon = AppIcon.Small();
            trayIcon.Text = "TayanTime";
            trayIcon.ContextMenuStrip = menu;
            trayIcon.DoubleClick += delegate { OpenSettings(); };
            trayIcon.Visible = true;

            // When another launch signals, open the settings window here (on the UI thread).
            invoker = new Control();
            IntPtr forceHandle = invoker.Handle;
            showSettingsWait = ThreadPool.RegisterWaitForSingleObject(showSettingsSignal,
                delegate { invoker.BeginInvoke((MethodInvoker)OpenSettings); },
                null, Timeout.Infinite, false);
        }

        // Opens the settings window, or brings it to the front if it is already
        // open (keeping any edits in progress).
        public void OpenSettings()
        {
            if (settingsForm == null || settingsForm.IsDisposed)
            {
                settingsForm = new SettingsForm();
                settingsForm.Saved = OnSettingsSaved;
                settingsForm.TestPopup = delegate(string message) { ShowPopup(TestPopupSeconds, message); };
            }
            if (!settingsForm.Visible)
            {
                settingsForm.LoadSettings(settings);
            }
            settingsForm.Show();
            settingsForm.Activate();
        }

        private void OnSettingsSaved(Settings saved)
        {
            settings = saved;
            scheduler.SetTimes(settings.Times);
            // Confirm the save with a Windows notification from the tray icon.
            trayIcon.ShowBalloonTip(3000, "TayanTime", "Settings saved.", ToolTipIcon.Info);
        }

        // A scheduled time arrived. In Movie Mode, skip it (no popup, no chime, not
        // shown later) while VLC is fullscreen on the primary monitor.
        private void OnDue(object sender, EventArgs e)
        {
            if (settings.MovieMode && MovieMode.VlcFullscreenOnPrimary())
            {
                return;
            }
            ShowPopup(PopupSeconds);
        }

        public void ShowPopup(int seconds)
        {
            ShowPopup(seconds, settings.Message);
        }

        // Shows the popup. Closes any popup already open so they never stack.
        public void ShowPopup(int seconds, string message)
        {
            if (popup != null && !popup.IsDisposed)
            {
                popup.Close();
            }
            popup = new PopupForm(message, seconds);
            popup.Show();
        }

        private void OnExit(object sender, EventArgs e)
        {
            scheduler.Stop();
            showSettingsWait.Unregister(null);
            if (popup != null && !popup.IsDisposed)
            {
                popup.Close();
            }
            if (settingsForm != null && !settingsForm.IsDisposed)
            {
                settingsForm.Dispose();
            }
            // Hide the icon first, or it lingers in the tray until hovered.
            trayIcon.Visible = false;
            trayIcon.Dispose();
            invoker.Dispose();
            ExitThread();
        }
    }
}
