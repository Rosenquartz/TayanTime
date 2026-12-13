using System;
using System.Threading;
using System.Windows.Forms;

namespace TayanTime
{
    static class Program
    {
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

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayApp());
            }
        }
    }
}
