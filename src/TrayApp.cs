using System;
using System.Drawing;
using System.Windows.Forms;

namespace TayanTime
{
    // Runs the app with no main window: just a tray icon.
    // Owns the scheduler and forms (added in later milestones).
    class TrayApp : ApplicationContext
    {
        private NotifyIcon trayIcon;
        private PopupForm popup;

        public TrayApp()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            // Temporary test items until the scheduler and wizard exist (milestones 3 and 4).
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

        // Shows the popup. Closes any popup already open so they never stack.
        public void ShowPopup(int seconds)
        {
            if (popup != null && !popup.IsDisposed)
            {
                popup.Close();
            }
            popup = new PopupForm(Defaults.Message, seconds);
            popup.Show();
        }

        private void OnExit(object sender, EventArgs e)
        {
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
