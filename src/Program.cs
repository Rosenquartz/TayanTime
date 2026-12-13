using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// The name Windows shows for this program (notifications, Task Manager, file properties).
[assembly: AssemblyTitle("TayanTime")]
[assembly: AssemblyProduct("TayanTime")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace TayanTime
{
    // Launch options:
    //   (none)      open the settings window
    //   --tray      start hidden in the tray (used by the startup entry)
    //   --popup N   show an N-second popup at launch; for testing, e.g. over a game
    static class Program
    {
        private const string MutexName = "TayanTime.SingleInstance";
        private const string ShowSettingsEventName = "TayanTime.ShowSettings";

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
            bool openSettings = !trayOnly && popupSeconds <= 0;

            bool isFirst;
            using (Mutex mutex = new Mutex(true, MutexName, out isFirst))
            {
                if (!isFirst)
                {
                    // Already running: ask that copy to open its settings window, then exit.
                    if (openSettings)
                    {
                        SignalRunningCopy();
                    }
                    return;
                }

                using (EventWaitHandle showSettings = new EventWaitHandle(false, EventResetMode.AutoReset, ShowSettingsEventName))
                {
                    // Render crisply on high-DPI screens instead of being bitmap-stretched.
                    SetProcessDPIAware();
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);

                    TrayApp app = new TrayApp(showSettings);
                    if (popupSeconds > 0)
                    {
                        app.ShowPopup(popupSeconds);
                    }
                    else if (openSettings)
                    {
                        app.OpenSettings();
                    }
                    Application.Run(app);
                }
            }
        }

        private static void SignalRunningCopy()
        {
            try
            {
                // Let the running copy bring its settings window to the front.
                AllowSetForegroundWindow(-1);
                using (EventWaitHandle showSettings = EventWaitHandle.OpenExisting(ShowSettingsEventName))
                {
                    showSettings.Set();
                }
            }
            catch (Exception)
            {
                // The running copy is shutting down; nothing to do.
            }
        }
    }
}
