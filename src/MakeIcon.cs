using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

class MakeIcon
{
    static GraphicsPath RoundRect(Rectangle r, int radius)
    {
        GraphicsPath p = new GraphicsPath();
        int d = radius * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static void Main(string[] args)
    {
        int s = 256;
        byte[] png;
        using (Bitmap bmp = new Bitmap(s, s, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (GraphicsPath bg = RoundRect(new Rectangle(6, 6, s - 12, s - 12), 54))
                using (LinearGradientBrush br = new LinearGradientBrush(new Point(0, 0), new Point(s, s),
                    Color.FromArgb(59, 130, 246), Color.FromArgb(29, 64, 175)))
                    g.FillPath(br, bg);

                using (GraphicsPath doc = RoundRect(new Rectangle(64, 52, 104, 132), 10))
                    g.FillPath(Brushes.White, doc);
                using (Pen pen = new Pen(Color.FromArgb(180, 199, 226), 9))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, 86, 92, 146, 92);
                    g.DrawLine(pen, 86, 118, 146, 118);
                    g.DrawLine(pen, 86, 144, 128, 144);
                }
                using (Pen r = new Pen(Color.White, 15))
                    g.DrawEllipse(r, 116, 112, 84, 84);
                using (Pen h = new Pen(Color.White, 20))
                {
                    h.StartCap = LineCap.Round;
                    h.EndCap = LineCap.Round;
                    g.DrawLine(h, 184, 180, 214, 210);
                }
            }
            using (MemoryStream ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Png);
                png = ms.ToArray();
            }
        }
        using (FileStream fs = new FileStream(args[0], FileMode.Create))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            bw.Write((short)0); bw.Write((short)1); bw.Write((short)1);
            bw.Write((byte)0); bw.Write((byte)0);
            bw.Write((byte)0); bw.Write((byte)0);
            bw.Write((short)1); bw.Write((short)32);
            bw.Write(png.Length);
            bw.Write(22);
            bw.Write(png);
        }
        Console.WriteLine("icon written: " + args[0]);
    }
}
