using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

class IconGen
{
    static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        GraphicsPath p = new GraphicsPath();
        float d = radius * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static void Draw(Graphics g, float s)
    {
        float k = s / 256f;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(Color.Transparent);

        RectangleF bg = new RectangleF(6 * k, 6 * k, 244 * k, 244 * k);
        using (GraphicsPath path = RoundRect(bg, 54 * k))
        {
            using (LinearGradientBrush br = new LinearGradientBrush(
                new PointF(0, 0), new PointF(s, s),
                Color.FromArgb(96, 165, 250), Color.FromArgb(29, 64, 175)))
                g.FillPath(br, path);
            using (Pen edge = new Pen(Color.FromArgb(40, 255, 255, 255), 3 * k))
                g.DrawPath(edge, path);
        }

        using (GraphicsPath doc = RoundRect(new RectangleF(64 * k, 52 * k, 104 * k, 132 * k), 10 * k))
            g.FillPath(Brushes.White, doc);

        using (Pen pen = new Pen(Color.FromArgb(180, 199, 226), 9 * k))
        {
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            g.DrawLine(pen, 86 * k, 92 * k, 146 * k, 92 * k);
            g.DrawLine(pen, 86 * k, 118 * k, 146 * k, 118 * k);
            g.DrawLine(pen, 86 * k, 144 * k, 128 * k, 144 * k);
        }

        // 镜片：用背景渐变填成"挖空"，文档被挡在镜片后面，边界干净
        using (LinearGradientBrush lens = new LinearGradientBrush(
            new PointF(0, 0), new PointF(s, s),
            Color.FromArgb(96, 165, 250), Color.FromArgb(29, 64, 175)))
            g.FillEllipse(lens, 117.5f * k, 113.5f * k, 81 * k, 81 * k);
        using (Pen r = new Pen(Color.White, 15 * k)) g.DrawEllipse(r, 116 * k, 112 * k, 84 * k, 84 * k);
        using (Pen h = new Pen(Color.White, 20 * k))
        {
            h.StartCap = LineCap.Round;
            h.EndCap = LineCap.Round;
            g.DrawLine(h, 184 * k, 180 * k, 214 * k, 210 * k);
        }
    }

    static Bitmap Render(int size, int supersample)
    {
        using (Bitmap big = new Bitmap(size * supersample, size * supersample, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(big)) Draw(g, big.Width);
            Bitmap small = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g2 = Graphics.FromImage(small))
            {
                g2.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g2.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g2.DrawImage(big, new Rectangle(0, 0, size, size));
            }
            return small;
        }
    }

    static byte[] Png(Bitmap bmp)
    {
        using (MemoryStream ms = new MemoryStream())
        {
            bmp.Save(ms, ImageFormat.Png);
            return ms.ToArray();
        }
    }

    static byte[] Dib(Bitmap bmp)
    {
        int w = bmp.Width, h = bmp.Height;
        int stride = w * 4;
        byte[] pixels = new byte[stride * h];
        BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        for (int y = 0; y < h; y++)
            Marshal.Copy(new IntPtr(bd.Scan0.ToInt64() + (long)(h - 1 - y) * bd.Stride), pixels, y * stride, stride);
        bmp.UnlockBits(bd);

        using (MemoryStream ms = new MemoryStream())
        using (BinaryWriter bw = new BinaryWriter(ms))
        {
            bw.Write((int)40); bw.Write((int)w); bw.Write((int)(h * 2));
            bw.Write((short)1); bw.Write((short)32);
            bw.Write((int)0); bw.Write((int)(stride * h));
            bw.Write((int)0); bw.Write((int)0); bw.Write((int)0); bw.Write((int)0);
            bw.Write(pixels);
            int maskStride = ((w + 31) / 32) * 4;
            bw.Write(new byte[maskStride * h]);
            bw.Flush();
            return ms.ToArray();
        }
    }

    static void Main(string[] args)
    {
        string outDir = args[0];
        Directory.CreateDirectory(outDir);

        int[] pngSizes = new int[] { 1024, 512, 256, 128 };
        foreach (int sz in pngSizes)
        {
            using (Bitmap b = Render(sz, sz >= 512 ? 2 : 1))
            {
                string f = Path.Combine(outDir, "icon-" + sz + ".png");
                File.WriteAllBytes(f, Png(b));
                Console.WriteLine("png " + f + " " + new FileInfo(f).Length);
            }
        }

        int[] icoSizes = new int[] { 16, 24, 32, 48, 64, 128, 256 };
        System.Collections.Generic.List<byte[]> frames = new System.Collections.Generic.List<byte[]>();
        System.Collections.Generic.List<int> dims = new System.Collections.Generic.List<int>();
        foreach (int sz in icoSizes)
        {
            using (Bitmap b = Render(sz, sz <= 64 ? 4 : 2))
            {
                frames.Add(sz >= 128 ? Png(b) : Dib(b));
                dims.Add(sz);
            }
        }

        string icoPath = Path.Combine(outDir, "app.ico");
        using (FileStream fs = new FileStream(icoPath, FileMode.Create))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            bw.Write((short)0); bw.Write((short)1); bw.Write((short)frames.Count);
            int offset = 6 + 16 * frames.Count;
            for (int i = 0; i < frames.Count; i++)
            {
                int d = dims[i];
                bw.Write((byte)(d >= 256 ? 0 : d));
                bw.Write((byte)(d >= 256 ? 0 : d));
                bw.Write((byte)0); bw.Write((byte)0);
                bw.Write((short)1); bw.Write((short)32);
                bw.Write(frames[i].Length);
                bw.Write(offset);
                offset += frames[i].Length;
            }
            foreach (byte[] f in frames) bw.Write(f);
        }
        Console.WriteLine("ico " + icoPath + " " + new FileInfo(icoPath).Length);
    }
}