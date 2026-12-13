# Generates assets\TayanTime.ico: a white bold "T" on a cerulean rounded square,
# drawn with a Windows font. Run once (or after changing the look), then commit
# the .ico. build.bat compiles it into TayanTime.exe.
#
#   powershell -ExecutionPolicy Bypass -File tools\make_icon.ps1

$out = Join-Path $PSScriptRoot "..\assets\TayanTime.ico"
New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class IconMaker
{
    static readonly Color Blue = Color.FromArgb(0, 123, 167);   // cerulean, #007BA7

    static Bitmap Draw(int size)
    {
        Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        using (GraphicsPath square = new GraphicsPath())
        using (GraphicsPath letter = new GraphicsPath())
        using (FontFamily family = new FontFamily("Segoe UI"))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            // Rounded square filling the icon.
            float r = size * 0.22f;
            float d = r * 2;
            float e = size - 0.5f;
            square.AddArc(0, 0, d, d, 180, 90);
            square.AddArc(e - d, 0, d, d, 270, 90);
            square.AddArc(e - d, e - d, d, d, 0, 90);
            square.AddArc(0, e - d, d, d, 90, 90);
            square.CloseFigure();
            using (Brush b = new SolidBrush(Blue)) g.FillPath(b, square);

            // The T, centered on its ink, about 70% of the icon tall.
            letter.AddString("T", family, (int)FontStyle.Bold, 100f, PointF.Empty, StringFormat.GenericTypographic);
            RectangleF ink = letter.GetBounds();
            float scale = size * 0.70f / ink.Height;
            using (Matrix m = new Matrix())
            {
                m.Translate(size / 2f, size / 2f);
                m.Scale(scale, scale);
                m.Translate(-(ink.X + ink.Width / 2), -(ink.Y + ink.Height / 2));
                letter.Transform(m);
            }
            g.FillPath(Brushes.White, letter);
        }
        return bmp;
    }

    // Classic icon image: BITMAPINFOHEADER + bottom-up BGRA pixels + AND mask.
    static byte[] Dib(Bitmap bmp)
    {
        int s = bmp.Width;
        MemoryStream ms = new MemoryStream();
        BinaryWriter w = new BinaryWriter(ms);
        w.Write(40); w.Write(s); w.Write(s * 2); w.Write((short)1); w.Write((short)32);
        w.Write(0); w.Write(0); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
        for (int y = s - 1; y >= 0; y--)
            for (int x = 0; x < s; x++)
            {
                Color c = bmp.GetPixel(x, y);
                w.Write(c.B); w.Write(c.G); w.Write(c.R); w.Write(c.A);
            }
        int maskRow = ((s + 31) / 32) * 4;
        w.Write(new byte[maskRow * s]);   // all zero: alpha channel decides
        return ms.ToArray();
    }

    static byte[] Png(Bitmap bmp)
    {
        MemoryStream ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Png);
        return ms.ToArray();
    }

    public static void Write(string path)
    {
        int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 256 };
        byte[][] images = new byte[sizes.Length][];
        for (int i = 0; i < sizes.Length; i++)
            using (Bitmap bmp = Draw(sizes[i]))
                images[i] = sizes[i] == 256 ? Png(bmp) : Dib(bmp);

        using (BinaryWriter w = new BinaryWriter(File.Create(path)))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                w.Write((byte)0); w.Write((byte)0);
                w.Write((short)1); w.Write((short)32);
                w.Write(images[i].Length); w.Write(offset);
                offset += images[i].Length;
            }
            foreach (byte[] img in images) w.Write(img);
        }

        // Preview for humans.
        using (Bitmap bmp = Draw(256)) bmp.Save(Path.ChangeExtension(path, ".preview.png"), ImageFormat.Png);
    }
}
"@

[IconMaker]::Write([IO.Path]::GetFullPath($out))
"Wrote " + [IO.Path]::GetFullPath($out)
