using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace TayanTime
{
    // Runs the app with no main window: just a tray icon.
    // Owns the settings, the scheduler, the popup and the wizard.
    class TrayApp : ApplicationContext
    {
        private const int PopupSeconds = 60;
        private const int TestPopupSeconds = 5;

        private NotifyIcon trayIcon;
        private PopupForm popup;
        private WizardForm wizard;
        private Settings settings;
        private Scheduler scheduler;
        private Control invoker;                  // runs code on the UI thread
        private RegisteredWaitHandle showWizardWait;

        // showWizardSignal is set by a second launch of the app (see Program).
        public TrayApp(EventWaitHandle showWizardSignal)
        {
            settings = Settings.Load();

            scheduler = new Scheduler();
            scheduler.SetTimes(settings.Times);
            scheduler.Due += OnDue;
            scheduler.Start();

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Settings...", null, delegate { OpenWizard(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit", null, OnExit);

            trayIcon = new NotifyIcon();
            trayIcon.Icon = SystemIcons.Information;
            trayIcon.Text = "TayanTime";
            trayIcon.ContextMenuStrip = menu;
            trayIcon.DoubleClick += delegate { OpenWizard(); };
            trayIcon.Visible = true;

            // When another launch signals, open the wizard here (on the UI thread).
            invoker = new Control();
            IntPtr forceHandle = invoker.Handle;
            showWizardWait = ThreadPool.RegisterWaitForSingleObject(showWizardSignal,
                delegate { invoker.BeginInvoke((MethodInvoker)OpenWizard); },
                null, Timeout.Infinite, false);
        }

        // Opens the wizard, or brings it to the front if it is already open
        // (keeping any edits in progress).
        public void OpenWizard()
        {
            if (wizard == null || wizard.IsDisposed)
            {
                wizard = new WizardForm();
                wizard.Finished = OnWizardFinished;
                wizard.TestPopup = delegate(string message) { ShowPopup(TestPopupSeconds, message); };
            }
            if (!wizard.Visible)
            {
                wizard.LoadSettings(settings);
            }
            wizard.Show();
            wizard.Activate();
        }

        private void OnWizardFinished(Settings saved)
        {
            settings = saved;
            scheduler.SetTimes(settings.Times);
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
            showWizardWait.Unregister(null);
            if (popup != null && !popup.IsDisposed)
            {
                popup.Close();
            }
            if (wizard != null && !wizard.IsDisposed)
            {
                wizard.Dispose();
            }
            // Hide the icon first, or it lingers in the tray until hovered.
            trayIcon.Visible = false;
            trayIcon.Dispose();
            invoker.Dispose();
            ExitThread();
        }
    }
}
