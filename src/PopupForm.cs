using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TayanTime
{
    // The reminder popup. Centered on the active window's monitor, always on top,
    // never takes focus, click-through, and cannot be dismissed: it closes only
    // when its timer runs out.
    //
    // Style: bold white text with a thin dark outline and no background; the time
    // is drawn larger. The window itself is fully transparent (per-pixel alpha).
    class PopupForm : Form
    {
        // Look. Tweak these to taste.
        private const string FontName = "Malgun Gothic";   // has Korean characters
        private const FontStyle TextStyle = FontStyle.Bold;
        private const float FontPoints = 15f;
        private const float TimeFontPoints = 18f;         // the {time} part, e.g. "11:00 PM"
        private const float OutlinePixels = 1.5f;         // visible outline width around each letter

        private const int WS_EX_TOPMOST = 0x00000008;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_LAYERED = 0x00080000;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private const int ULW_ALPHA = 0x2;
        private const byte AC_SRC_ALPHA = 0x1;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X; public int Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct SIZE { public int Cx; public int Cy; }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
            int x, int y, int cx, int cy, uint flags);

        [DllImport("user32.dll")]
        private static extern bool UpdateLayeredWindow(IntPtr hWnd, IntPtr hdcDst, ref POINT pptDst,
            ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int flags);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr obj);

        private Bitmap image;
        private Timer closeTimer;
        private Timer topTimer;

        public PopupForm(string template, int seconds)
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;

            image = RenderText(template);

            closeTimer = new Timer();
            closeTimer.Interval = seconds * 1000;
            closeTimer.Tick += delegate { Close(); };

            // Some borderless games push themselves on top; push back once a second.
            topTimer = new Timer();
            topTimer.Interval = 1000;
            topTimer.Tick += delegate { BringToTop(); };
        }

        // The current time, e.g. "11:00 PM".
        public static string CurrentTime()
        {
            return DateTime.Now.ToString("h:mm tt", CultureInfo.InvariantCulture);
        }

        // Replaces {time} with the current time.
        public static string FormatMessage(string template)
        {
            return template.Replace("{time}", CurrentTime());
        }

        // White text with a dark outline on a transparent bitmap, lines centered.
        // The {time} part is drawn larger, sharing the baseline with the words around it.
        private static Bitmap RenderText(string template)
        {
            float dpi;
            using (Graphics screen = Graphics.FromHwnd(IntPtr.Zero))
            {
                dpi = screen.DpiY;
            }
            float textPixels = FontPoints * dpi / 72f;
            float timePixels = TimeFontPoints * dpi / 72f;
            float outline = OutlinePixels * dpi / 96f;
            int margin = (int)Math.Ceiling(outline) + 2;
            FontStyle style = TextStyle;
            string time = CurrentTime();

            using (FontFamily family = new FontFamily(FontName))
            using (Font textFont = new Font(family, textPixels, style, GraphicsUnit.Pixel))
            using (Font timeFont = new Font(family, timePixels, style, GraphicsUnit.Pixel))
            using (StringFormat format = (StringFormat)StringFormat.GenericTypographic.Clone())
            using (Bitmap scratch = new Bitmap(1, 1))
            using (Graphics measure = Graphics.FromImage(scratch))
            using (GraphicsPath path = new GraphicsPath())
            {
                format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                float emHeight = family.GetEmHeight(style);
                float ascentRatio = family.GetCellAscent(style) / emHeight;
                float lineRatio = family.GetLineSpacing(style) / emHeight;

                // Lay out each line as segments: plain text, time, plain text, ...
                string[] lines = template.Replace("\r", "").Split('\n');
                List<GraphicsPath> linePaths = new List<GraphicsPath>();
                List<float> lineWidths = new List<float>();
                List<float> lineHeights = new List<float>();
                foreach (string line in lines)
                {
                    string[] parts = line.Split(new string[] { "{time}" }, StringSplitOptions.None);
                    bool hasTime = parts.Length > 1;
                    float baseline = (hasTime ? timePixels : textPixels) * ascentRatio;
                    float x = 0;
                    GraphicsPath linePath = new GraphicsPath();
                    for (int i = 0; i < parts.Length; i++)
                    {
                        if (i > 0)
                        {
                            x = AddSegment(linePath, measure, time, family, style, timeFont, timePixels, ascentRatio, format, x, baseline);
                            // A space's width of breathing room after the time, so "PM" doesn't touch the next word.
                            x += measure.MeasureString(" ", textFont, PointF.Empty, format).Width;
                        }
                        x = AddSegment(linePath, measure, parts[i], family, style, textFont, textPixels, ascentRatio, format, x, baseline);
                    }
                    linePaths.Add(linePath);
                    lineWidths.Add(x);
                    lineHeights.Add((hasTime ? timePixels : textPixels) * lineRatio);
                }

                // Stack the lines, each centered.
                float maxWidth = 0;
                foreach (float w in lineWidths)
                {
                    maxWidth = Math.Max(maxWidth, w);
                }
                float y = 0;
                for (int i = 0; i < linePaths.Count; i++)
                {
                    using (Matrix place = new Matrix())
                    {
                        place.Translate((maxWidth - lineWidths[i]) / 2, y);
                        linePaths[i].Transform(place);
                    }
                    if (linePaths[i].PointCount > 0)
                    {
                        path.AddPath(linePaths[i], false);
                    }
                    linePaths[i].Dispose();
                    y += lineHeights[i];
                }

                // Move the ink so its top-left sits at (margin, margin).
                RectangleF bounds = path.PointCount > 0 ? path.GetBounds() : new RectangleF(0, 0, 1, 1);
                using (Matrix shift = new Matrix())
                {
                    shift.Translate(margin - bounds.X, margin - bounds.Y);
                    path.Transform(shift);
                }

                Bitmap bmp = new Bitmap(
                    (int)Math.Ceiling(bounds.Width) + 2 * margin,
                    (int)Math.Ceiling(bounds.Height) + 2 * margin,
                    PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(bmp))
                using (Pen pen = new Pen(Color.FromArgb(230, 0, 0, 0), outline * 2))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    pen.LineJoin = LineJoin.Round;
                    g.DrawPath(pen, path);          // pen is centered on the edge; the fill covers the inner half
                    g.FillPath(Brushes.White, path);
                }
                return bmp;
            }
        }

        // Adds one run of text to the line path at x, sitting on the line's baseline.
        // Returns the x where the next run starts.
        private static float AddSegment(GraphicsPath linePath, Graphics measure, string text,
            FontFamily family, FontStyle style, Font font, float pixels, float ascentRatio,
            StringFormat format, float x, float baseline)
        {
            if (text.Length == 0)
            {
                return x;
            }
            linePath.AddString(text, family, (int)style, pixels,
                new PointF(x, baseline - pixels * ascentRatio), format);
            return x + measure.MeasureString(text, font, PointF.Empty, format).Width;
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
                // per-pixel transparency (layered), click-through, no focus, hidden from Alt+Tab.
                cp.ExStyle |= WS_EX_TOPMOST | WS_EX_LAYERED | WS_EX_TRANSPARENT
                            | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        // Center on the monitor the user is looking at (the active window's),
        // then hand the drawn image to Windows.
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            IntPtr fg = GetForegroundWindow();
            Screen screen = fg != IntPtr.Zero ? Screen.FromHandle(fg) : Screen.PrimaryScreen;
            Rectangle area = screen.WorkingArea;
            Bounds = new Rectangle(
                area.Left + (area.Width - image.Width) / 2,
                area.Top + (area.Height - image.Height) / 2,
                image.Width, image.Height);
            ShowImage();
        }

        // Puts the bitmap on screen with its alpha channel (UpdateLayeredWindow).
        private void ShowImage()
        {
            IntPtr screenDc = GetDC(IntPtr.Zero);
            IntPtr memDc = CreateCompatibleDC(screenDc);
            IntPtr hBitmap = image.GetHbitmap(Color.FromArgb(0));
            IntPtr oldBitmap = SelectObject(memDc, hBitmap);
            try
            {
                SIZE size = new SIZE();
                size.Cx = image.Width;
                size.Cy = image.Height;
                POINT source = new POINT();
                POINT dest = new POINT();
                dest.X = Left;
                dest.Y = Top;
                BLENDFUNCTION blend = new BLENDFUNCTION();
                blend.SourceConstantAlpha = 255;
                blend.AlphaFormat = AC_SRC_ALPHA;
                UpdateLayeredWindow(Handle, screenDc, ref dest, ref size, memDc, ref source, 0, ref blend, ULW_ALPHA);
            }
            finally
            {
                SelectObject(memDc, oldBitmap);
                DeleteObject(hBitmap);
                DeleteDC(memDc);
                ReleaseDC(IntPtr.Zero, screenDc);
            }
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
            image.Dispose();
            base.OnFormClosed(e);
        }

        private void BringToTop()
        {
            SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }
    }
}
