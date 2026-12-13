using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;

namespace TayanTime
{
    // Checks the clock every 5 seconds and raises Due when the current minute is
    // in the time list. Each minute fires at most once. Missed times (PC off or
    // asleep) are simply skipped: there is no catch-up.
    class Scheduler
    {
        public event EventHandler Due;

        private Timer timer;
        private List<string> times = new List<string>();
        private string lastFired = "";

        public Scheduler()
        {
            timer = new Timer();
            timer.Interval = 5000;
            timer.Tick += OnTick;
        }

        public void SetTimes(List<string> newTimes)
        {
            times = new List<string>(newTimes);
        }

        public void Start()
        {
            timer.Start();
        }

        public void Stop()
        {
            timer.Stop();
        }

        private void OnTick(object sender, EventArgs e)
        {
            string now = Now();
            if (now != lastFired && times.Contains(now))
            {
                lastFired = now;
                if (Due != null)
                {
                    Due(this, EventArgs.Empty);
                }
            }
        }

        private static string Now()
        {
            return DateTime.Now.ToString("HH:mm", CultureInfo.InvariantCulture);
        }
    }
}
