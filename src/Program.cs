using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace TayanTime
{
    static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main(string[] args)
        {
            // Only one copy may run. If another holds the mutex, exit.
            // (Milestone 4: signal the running copy to open the wizard instead.)
            bool isFirst;
            using (Mutex mutex = new Mutex(true, "TayanTime.SingleInstance", out isFirst))
            {
                if (!isFirst)
                {
                    return;
                }

                // Render crisply on high-DPI screens instead of being bitmap-stretched.
                SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                TrayApp app = new TrayApp();
                // Temporary (milestone 2 testing): "--popup N" shows an N-second popup at launch.
                if (args.Length == 2 && args[0] == "--popup")
                {
                    app.ShowPopup(int.Parse(args[1]));
                }
                Application.Run(app);
            }
        }
    }
}
