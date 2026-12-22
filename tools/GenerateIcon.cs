// Draw the mark used by the native trainer at standard Windows icon sizes.
// Run the compiled tool from the repository root.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

static class GenerateIcon
{
    static void Main()
    {
        int[] sizes = { 16, 24, 32, 48, 64, 128, 256 };
        using (var writer = new BinaryWriter(File.Create("NohBoard/ApexMovement.ico")))
        {
            writer.Write((short)0);
            writer.Write((short)1);
            writer.Write((short)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            foreach (int n in sizes)
            {
                int bytes = 40 + (n * 4 + MaskStride(n)) * n;
                writer.Write((byte)(n % 256));
                writer.Write((byte)(n % 256));
                writer.Write((short)0);
                writer.Write((short)1);
                writer.Write((short)32);
                writer.Write(bytes);
                writer.Write(offset);
                offset += bytes;
            }
            foreach (int n in sizes) WriteImage(writer, n);
        }
    }

    static int MaskStride(int n) { return ((n + 31) / 32) * 4; }

    static void WriteImage(BinaryWriter writer, int n)
    {
        using (var bitmap = new Bitmap(n, n))
        using (var graphics = Graphics.FromImage(bitmap))
        using (var accent = new Pen(Color.FromArgb(71, 236, 194), 11))
        using (var dot = new SolidBrush(Color.FromArgb(118, 172, 255)))
        using (var background = new SolidBrush(Color.FromArgb(18, 29, 44)))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.ScaleTransform(n / 64f, n / 64f);
            graphics.FillEllipse(background, 0, 0, 64, 64);
            accent.LineJoin = LineJoin.Round;
            graphics.DrawLines(accent, new[] { new Point(12, 48), new Point(32, 12), new Point(52, 48) });
            graphics.FillEllipse(dot, 26, 35, 12, 12);

            writer.Write(40);
            writer.Write(n);
            writer.Write(2 * n);
            writer.Write((short)1);
            writer.Write((short)32);
            writer.Write(new byte[24]);
            for (int y = n - 1; y >= 0; --y)
                for (int x = 0; x < n; ++x)
                    writer.Write(bitmap.GetPixel(x, y).ToArgb());
            for (int y = n - 1; y >= 0; --y)
            {
                var mask = new byte[MaskStride(n)];
                for (int x = 0; x < n; ++x)
                    if (bitmap.GetPixel(x, y).A == 0) mask[x / 8] |= (byte)(128 >> (x % 8));
                writer.Write(mask);
            }
        }
    }
}
