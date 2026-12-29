// make-icon.cs -- draws the eSpeak DS9 icon (author, 2026-12-29: option 1): a black circle, red speaking
// lips (our own drawing, in the spirit of eSpeak NG's Android icon, not copied), "DS9" in white below,
// and the Nemoguća vizija sign (the eye in a prohibition sign) as a publisher's stamp at the bottom right.
// Small sizes leave out what cannot be seen: no stamp under 48 pixels, no text under 32.
// Writes an .ico with PNG images (16..256) and a 256-pixel PNG preview.
// Build: csc -nologo -r:System.Drawing.dll -out:make-icon.exe make-icon.cs
// Run:   make-icon.exe <nemoviz sign png> <output .ico> <preview .png>
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

static class MakeIcon
{
    static readonly int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 96, 128, 256 };
    static readonly Color red = Color.FromArgb(224, 36, 43), black = Color.FromArgb(22, 22, 22);

    static int Main(string[] a)
    {
        Image stamp = Image.FromFile(a[0]);
        var pngs = new List<byte[]>();
        foreach (int s in sizes)
        {
            using (Bitmap b = Draw(s, stamp))
            using (var ms = new MemoryStream())
            {
                b.Save(ms, ImageFormat.Png);
                pngs.Add(ms.ToArray());
                if (s == 256) b.Save(a[2], ImageFormat.Png);
                if (s == 16 || s == 32 || s == 48)   // small previews, enlarged 8 times without smoothing
                    using (var big = new Bitmap(s * 8, s * 8))
                    using (Graphics g = Graphics.FromImage(big))
                    {
                        g.InterpolationMode = InterpolationMode.NearestNeighbor;
                        g.PixelOffsetMode = PixelOffsetMode.Half;
                        g.Clear(Color.White);
                        g.DrawImage(b, 0, 0, s * 8, s * 8);
                        big.Save(Path.Combine(Path.GetDirectoryName(a[2]), "ds9-" + s + ".png"), ImageFormat.Png);
                    }
            }
        }
        using (var w = new BinaryWriter(File.Create(a[1])))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                int s = sizes[i];
                w.Write((byte)(s >= 256 ? 0 : s)); w.Write((byte)(s >= 256 ? 0 : s));
                w.Write((byte)0); w.Write((byte)0); w.Write((short)1); w.Write((short)32);
                w.Write(pngs[i].Length); w.Write(offset);
                offset += pngs[i].Length;
            }
            foreach (byte[] p in pngs) w.Write(p);
        }
        Console.WriteLine(a[1] + ": " + sizes.Length + " sizes");
        return 0;
    }

    static Bitmap Draw(int s, Image stamp)
    {
        var b = new Bitmap(s, s, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);
            float m = s / 64f;   // margin
            using (var br = new SolidBrush(black)) g.FillEllipse(br, m, m, s - 2 * m, s - 2 * m);

            bool text = s >= 32, badge = s >= 48;
            // the lips: larger and centred when there is no text
            float lw = text ? s * 0.58f : s * 0.70f, lh = lw * 0.52f;
            float lx = (s - lw) / 2, ly = text ? s * 0.20f : (s - lh) / 2;
            using (var br = new SolidBrush(red)) g.FillPath(br, Lips(lx, ly, lw, lh));

            if (text)
            {
                float fs = s * 0.22f;
                using (var f = new Font("Segoe UI", fs, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var br = new SolidBrush(Color.White))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString("DS9", f, br, new RectangleF(0, s * 0.56f, s, s * 0.26f), sf);
            }
            if (badge)
            {
                // the Nemoguća vizija sign, round, with a black ring to part it from the circle
                float d = s * 0.34f, x = s - d - s * 0.01f, y = s - d - s * 0.01f;
                using (var br = new SolidBrush(black)) g.FillEllipse(br, x - s * 0.02f, y - s * 0.02f, d + s * 0.04f, d + s * 0.04f);
                using (var clip = new GraphicsPath())
                {
                    clip.AddEllipse(x, y, d, d);
                    GraphicsState st = g.Save();
                    g.SetClip(clip);
                    // the source has a black square around the sign; its round sign fills about 94 % of it
                    float k = d / 0.94f;
                    g.DrawImage(stamp, x - (k - d) / 2, y - (k - d) / 2, k, k);
                    g.Restore(st);
                }
            }
        }
        return b;
    }

    /// <summary>Open, speaking lips: the upper lip with its bow, the lower lip, a dark gap between them.</summary>
    static GraphicsPath Lips(float x, float y, float w, float h)
    {
        Func<float, float, PointF> P = (u, v) => new PointF(x + u * w, y + v * h);
        var p = new GraphicsPath();
        // upper lip: outer edge from the left corner over the two peaks, back along the inner edge
        p.StartFigure();
        p.AddBezier(P(0f, 0.50f), P(0.15f, 0.22f), P(0.24f, 0.00f), P(0.35f, 0.02f));
        p.AddBezier(P(0.35f, 0.02f), P(0.43f, 0.03f), P(0.47f, 0.16f), P(0.50f, 0.17f));
        p.AddBezier(P(0.50f, 0.17f), P(0.53f, 0.16f), P(0.57f, 0.03f), P(0.65f, 0.02f));
        p.AddBezier(P(0.65f, 0.02f), P(0.76f, 0.00f), P(0.85f, 0.22f), P(1f, 0.50f));
        p.AddBezier(P(1f, 0.50f), P(0.80f, 0.44f), P(0.66f, 0.36f), P(0.50f, 0.37f));
        p.AddBezier(P(0.50f, 0.37f), P(0.34f, 0.36f), P(0.20f, 0.44f), P(0f, 0.50f));
        p.CloseFigure();
        // lower lip: inner edge, then the full outer curve
        p.StartFigure();
        p.AddBezier(P(0f, 0.50f), P(0.20f, 0.60f), P(0.34f, 0.72f), P(0.50f, 0.72f));
        p.AddBezier(P(0.50f, 0.72f), P(0.66f, 0.72f), P(0.80f, 0.60f), P(1f, 0.50f));
        p.AddBezier(P(1f, 0.50f), P(0.86f, 0.84f), P(0.70f, 1.00f), P(0.50f, 1.00f));
        p.AddBezier(P(0.50f, 1.00f), P(0.30f, 1.00f), P(0.14f, 0.84f), P(0f, 0.50f));
        p.CloseFigure();
        return p;
    }
}
