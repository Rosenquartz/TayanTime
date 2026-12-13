using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace TayanTime
{
    // Launch options:
    //   (none)      open the wizard (prefilled from settings)
    //   --tray      start hidden in the tray (used by the startup entry)
    //   --popup N   show an N-second popup at launch; for testing, e.g. over a game
    static class Program
    {
        private const string MutexName = "TayanTime.SingleInstance";
        private const string ShowWizardEventName = "TayanTime.ShowWizard";

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        private static extern bool AllowSetForegroundWindow(int processId);

        [STAThread]
        static void Main(string[] args)
        {
            bool trayOnly = Array.IndexOf(args, "--tray") >= 0;
            int popupSeconds = 0;
            if (args.Length == 2 && args[0] == "--popup")
            {
                int.TryParse(args[1], out popupSeconds);
            }
            bool openWizard = !trayOnly && popupSeconds <= 0;

            bool isFirst;
            using (Mutex mutex = new Mutex(true, MutexName, out isFirst))
            {
                if (!isFirst)
                {
                    // Already running: ask that copy to open the wizard, then exit.
                    if (openWizard)
                    {
                        SignalRunningCopy();
                    }
                    return;
                }

                using (EventWaitHandle showWizard = new EventWaitHandle(false, EventResetMode.AutoReset, ShowWizardEventName))
                {
                    // Render crisply on high-DPI screens instead of being bitmap-stretched.
                    SetProcessDPIAware();
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);

                    TrayApp app = new TrayApp(showWizard);
                    if (popupSeconds > 0)
                    {
                        app.ShowPopup(popupSeconds);
                    }
                    else if (openWizard)
                    {
                        app.OpenWizard();
                    }
                    Application.Run(app);
                }
            }
        }

        private static void SignalRunningCopy()
        {
            try
            {
                // Let the running copy bring its wizard to the front.
                AllowSetForegroundWindow(-1);
                using (EventWaitHandle showWizard = EventWaitHandle.OpenExisting(ShowWizardEventName))
                {
                    showWizard.Set();
                }
            }
            catch (Exception)
            {
                // The running copy is shutting down; nothing to do.
            }
        }
    }
}
