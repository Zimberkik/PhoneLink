using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

internal static class IconGen
{
    private static void Main(string[] args)
    {
        string outPath = args.Length > 0 ? args[0] : "phone.ico";
        string preview = args.Length > 1 ? args[1] : null;

        int[] sizes = new int[] { 16, 20, 24, 32, 40, 48, 64, 96, 128, 256 };
        byte[][] frames = new byte[sizes.Length][];
        for (int i = 0; i < sizes.Length; i++) frames[i] = ToDib(Render(sizes[i]));

        using (FileStream fs = new FileStream(outPath, FileMode.Create))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            bw.Write((short)0);
            bw.Write((short)1);
            bw.Write((short)sizes.Length);

            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                int s = sizes[i];
                bw.Write((byte)(s >= 256 ? 0 : s));
                bw.Write((byte)(s >= 256 ? 0 : s));
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((short)1);
                bw.Write((short)32);
                bw.Write(frames[i].Length);
                bw.Write(offset);
                offset += frames[i].Length;
            }
            for (int i = 0; i < sizes.Length; i++) bw.Write(frames[i]);
            bw.Flush();
        }

        if (!string.IsNullOrEmpty(preview))
        {
            using (Bitmap b = Render(256)) b.Save(preview, ImageFormat.Png);
        }
        Console.WriteLine("OK: " + outPath);
    }

    private static byte[] ToDib(Bitmap bmp)
    {
        int w = bmp.Width;
        int h = bmp.Height;
        int stride = w * 4;
        int maskStride = ((w + 31) / 32) * 4;
        int total = 40 + stride * h + maskStride * h;

        byte[] data = new byte[total];
        using (MemoryStream ms = new MemoryStream(data))
        using (BinaryWriter bw = new BinaryWriter(ms))
        {
            bw.Write(40);
            bw.Write(w);
            bw.Write(h * 2);
            bw.Write((short)1);
            bw.Write((short)32);
            bw.Write(0);
            bw.Write(0);
            bw.Write(0);
            bw.Write(0);
            bw.Write(0);
            bw.Write(0);
        }

        int pos = 40;
        for (int y = h - 1; y >= 0; y--)
        {
            for (int x = 0; x < w; x++)
            {
                Color c = bmp.GetPixel(x, y);
                data[pos++] = c.B;
                data[pos++] = c.G;
                data[pos++] = c.R;
                data[pos++] = c.A;
            }
        }
        // AND mask: all zeros = opaque, already zeroed
        return data;
    }

    private static GraphicsPath Rounded(RectangleF r, float rad)
    {
        GraphicsPath p = new GraphicsPath();
        float d = rad * 2f;
        if (d > r.Width) d = r.Width;
        if (d > r.Height) d = r.Height;
        if (d <= 0) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    private static Bitmap Render(int size)
    {
        Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            float padX = size * 0.16f;
            float padY = size * 0.06f;
            RectangleF body = new RectangleF(padX, padY, size - 2f * padX, size - 2f * padY);
            float rad = size * 0.14f;

            using (GraphicsPath bp = Rounded(body, rad))
            {
                using (LinearGradientBrush lg = new LinearGradientBrush(
                    new PointF(body.X, body.Y), new PointF(body.X, body.Bottom),
                    Color.FromArgb(255, 116, 172, 255), Color.FromArgb(255, 52, 104, 232)))
                {
                    g.FillPath(lg, bp);
                }
                if (size >= 48)
                {
                    using (Pen pen = new Pen(Color.FromArgb(70, 255, 255, 255), Math.Max(1f, size * 0.012f)))
                        g.DrawPath(pen, bp);
                }
            }

            float insetX = size * 0.055f;
            float insetTop = size * 0.09f;
            float insetBottom = size * 0.10f;
            RectangleF scr = new RectangleF(
                body.X + insetX, body.Y + insetTop,
                body.Width - 2f * insetX, body.Height - insetTop - insetBottom);

            using (GraphicsPath sp = Rounded(scr, size * 0.075f))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(255, 16, 21, 30)))
                g.FillPath(sb, sp);

            if (size >= 24)
            {
                float cx = size / 2f;
                float cy = scr.Y + scr.Height * 0.42f;
                Color accent = Color.FromArgb(255, 120, 175, 255);
                using (Pen pen = new Pen(accent, Math.Max(1.2f, size * 0.040f)))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    for (int k = 0; k < 3; k++)
                    {
                        float r = size * (0.085f + k * 0.068f);
                        g.DrawArc(pen, cx - r, cy - r, r * 2f, r * 2f, 225, 90);
                    }
                    using (SolidBrush dot = new SolidBrush(accent))
                        g.FillEllipse(dot, cx - size * 0.032f, cy - size * 0.032f, size * 0.064f, size * 0.064f);
                }
            }

            if (size >= 40)
            {
                float bw = size * 0.20f;
                float bh = Math.Max(1.5f, size * 0.022f);
                using (SolidBrush bb = new SolidBrush(Color.FromArgb(170, 255, 255, 255)))
                using (GraphicsPath hb = Rounded(new RectangleF(size / 2f - bw / 2f, body.Bottom - size * 0.075f, bw, bh), bh / 2f))
                    g.FillPath(bb, hb);
            }

            if (size >= 48)
            {
                float sw = size * 0.10f;
                float sh = Math.Max(1f, size * 0.014f);
                using (SolidBrush sb2 = new SolidBrush(Color.FromArgb(120, 255, 255, 255)))
                using (GraphicsPath hp = Rounded(new RectangleF(size / 2f - sw / 2f, body.Y + size * 0.045f, sw, sh), sh / 2f))
                    g.FillPath(sb2, hp);
            }
        }
        return bmp;
    }
}
