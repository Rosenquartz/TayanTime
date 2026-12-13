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

        public TrayApp()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Exit", null, OnExit);

            trayIcon = new NotifyIcon();
            trayIcon.Icon = SystemIcons.Information;
            trayIcon.Text = "TayanTime";
            trayIcon.ContextMenuStrip = menu;
            trayIcon.Visible = true;
        }

        private void OnExit(object sender, EventArgs e)
        {
            // Hide the icon first, or it lingers in the tray until hovered.
            trayIcon.Visible = false;
            trayIcon.Dispose();
            ExitThread();
        }
    }
}
