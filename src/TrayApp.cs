using System;
using System.Drawing;
using System.Windows.Forms;

namespace TayanTime
{
    // Runs the app with no main window: just a tray icon.
    // Owns the settings, the scheduler and the popup (the wizard comes in milestone 4).
    class TrayApp : ApplicationContext
    {
        private const int PopupSeconds = 60;

        private NotifyIcon trayIcon;
        private PopupForm popup;
        private Settings settings;
        private Scheduler scheduler;

        public TrayApp()
        {
            settings = Settings.Load();

            scheduler = new Scheduler();
            scheduler.SetTimes(settings.Times);
            scheduler.Due += OnDue;
            scheduler.Start();

            ContextMenuStrip menu = new ContextMenuStrip();
            // Temporary test items until the wizard exists (milestone 4).
            menu.Items.Add("Test popup (5 s)", null, delegate { ShowPopup(5); });
            menu.Items.Add("Test popup (60 s)", null, delegate { ShowPopup(60); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit", null, OnExit);

            trayIcon = new NotifyIcon();
            trayIcon.Icon = SystemIcons.Information;
            trayIcon.Text = "TayanTime";
            trayIcon.ContextMenuStrip = menu;
            trayIcon.Visible = true;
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

        // Shows the popup. Closes any popup already open so they never stack.
        public void ShowPopup(int seconds)
        {
            if (popup != null && !popup.IsDisposed)
            {
                popup.Close();
            }
            popup = new PopupForm(settings.Message, seconds);
            popup.Show();
        }

        private void OnExit(object sender, EventArgs e)
        {
            scheduler.Stop();
            if (popup != null && !popup.IsDisposed)
            {
                popup.Close();
            }
            // Hide the icon first, or it lingers in the tray until hovered.
            trayIcon.Visible = false;
            trayIcon.Dispose();
            ExitThread();
        }
    }
}
