using System;
using System.Drawing;
using System.Globalization;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TayanTime
{
    // The reminder popup. Centered on the active window's monitor, always on top,
    // never takes focus, click-through, and cannot be dismissed: it closes only
    // when its timer runs out.
    class PopupForm : Form
    {
        private const int WS_EX_TOPMOST = 0x00000008;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_LAYERED = 0x00080000;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private const uint LWA_ALPHA = 0x2;

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
            int x, int y, int cx, int cy, uint flags);

        [DllImport("user32.dll")]
        private static extern bool SetLayeredWindowAttributes(IntPtr hWnd, uint colorKey,
            byte alpha, uint flags);

        private Timer closeTimer;
        private Timer topTimer;

        public PopupForm(string template, int seconds)
        {
            string text = FormatMessage(template);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.DimGray;          // shows as a 1 px border around the label
            Padding = new Padding(1);

            Label label = new Label();
            label.Text = text;
            label.Font = new Font("Malgun Gothic", 12f);
            label.BackColor = SystemColors.Window;
            label.ForeColor = SystemColors.WindowText;
            label.TextAlign = ContentAlignment.MiddleCenter;
            label.Padding = new Padding(32, 20, 32, 20);
            label.Dock = DockStyle.Fill;
            label.UseMnemonic = false;          // show "&" literally
            Controls.Add(label);

            Size textSize = TextRenderer.MeasureText(text, label.Font);
            ClientSize = new Size(
                textSize.Width + label.Padding.Horizontal + Padding.Horizontal,
                textSize.Height + label.Padding.Vertical + Padding.Vertical);

            closeTimer = new Timer();
            closeTimer.Interval = seconds * 1000;
            closeTimer.Tick += delegate { Close(); };

            // Some borderless games push themselves on top; push back once a second.
            topTimer = new Timer();
            topTimer.Interval = 1000;
            topTimer.Tick += delegate { BringToTop(); };
        }

        // Replaces {time} with the current time, e.g. "11:00 pm".
        public static string FormatMessage(string template)
        {
            string time = DateTime.Now.ToString("h:mm tt", CultureInfo.InvariantCulture).ToLowerInvariant();
            return template.Replace("{time}", time);
        }

        // Show without taking focus from the game.
        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                // Topmost via the style (the TopMost property can activate the window),
                // click-through (layered + transparent), no focus, hidden from Alt+Tab.
                cp.ExStyle |= WS_EX_TOPMOST | WS_EX_LAYERED | WS_EX_TRANSPARENT
                            | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // A layered window is invisible until its opacity is set: fully opaque.
            SetLayeredWindowAttributes(Handle, 0, 255, LWA_ALPHA);
        }

        // Center here, once the window has its final size.
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // Center on the monitor the user is looking at (the active window's).
            IntPtr fg = GetForegroundWindow();
            Screen screen = fg != IntPtr.Zero ? Screen.FromHandle(fg) : Screen.PrimaryScreen;
            Rectangle area = screen.WorkingArea;
            Location = new Point(
                area.Left + (area.Width - Width) / 2,
                area.Top + (area.Height - Height) / 2);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            SystemSounds.Exclamation.Play();
            closeTimer.Start();
            topTimer.Start();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            closeTimer.Dispose();
            topTimer.Dispose();
            base.OnFormClosed(e);
        }

        private void BringToTop()
        {
            SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }
    }
}
