// Modern icons, drawn by code on a 20x20 grid. No picture files are needed.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

static partial class IconSet
{
    public const int Size = 20;
    const int Scale = 8; // drawn 8 times larger, then averaged: smooth edges without blur

    static readonly Color Blue = C(0x5B9DFF), BlueD = C(0x3B7BEA), Cyan = C(0x45D0E0), Violet = C(0xB07CFF), VioletD = C(0x8F55EE), Green = C(0x3ECF7A), GreenD = C(0x23A85B);
    static readonly Color Amber = C(0xFFC857), AmberD = C(0xE9A52F), Red = C(0xFF5D5D), Orange = C(0xFF8A3D), Yellow = C(0xFFD93B), Slate = C(0x8C9AC0), SlateD = C(0x5F6D94), Light = C(0xE6ECFB), Ink = C(0x1B2030), White = Color.White;

    static void Plate(Pen2 p, string s) { p.Cut(9.6f, 11.6f, 11, 9, 2.4f); p.R(Light, 10.4f, 12.4f, 9.6f, 7, 1.8f); p.Word(Ink, s, 15.2f, 15.9f, 5.8f); }
    static Color C(int rgb) { return Color.FromArgb(255, rgb >> 16, rgb >> 8 & 255, rgb & 255); }
    // A protected safety block: the letters stay readable above the lock.
    // Block symbol shared by OB, FC and FB: a chip with two inputs and one output.
    static void Chip(Pen2 p, Color a, Color b)
    {
        p.L(Slate, 1.8f, 0.6f, 7.4f, 5, 7.4f); p.L(Slate, 1.8f, 0.6f, 12.6f, 5, 12.6f); p.L(Slate, 1.8f, 15, 10, 19.4f, 10);
        p.G(a, b, 3.6f, 3.4f, 12.8f, 13.2f, 2.4f); p.R(White, 7.4f, 7.4f, 5.2f, 5.2f, 1);
    }

    // The same chip on the yellow safety tile, optionally with the lock.
    static void SafeChip(Pen2 p, Color a, Color b, bool locked)
    {
        p.R(Yellow, 0, 0, 20, 20, 3);
        float y = locked ? -1 : 0;
        p.L(Ink, 1.6f, 1.2f, 7.4f + y, 5, 7.4f + y); p.L(Ink, 1.6f, 1.2f, 12.6f + y, 5, 12.6f + y); p.L(Ink, 1.6f, 15, 10 + y, 18.8f, 10 + y);
        p.G(a, b, 4, 4 + y, 12, 12, 2.2f); p.R(White, 7.6f, 7.6f + y, 4.8f, 4.8f, 1);
        if (!locked) return;
        p.Cut(11, 10.6f, 9, 9.4f, 2); p.A(Light, 1.3f, 15.5f, 14.4f, 2, 2.4f, 180, 180); p.R(Light, 12, 14.4f, 7, 5.4f, 1.4f); p.E(Ink, 15.5f, 17, 1);
    }

    // Returns 20x20 premultiplied ARGB pixels, or null for an unknown name.
    public static uint[] Get(string name, bool disabled, int size = Size)
    {
        Action<Pen2> draw; if (!icons.TryGetValue(name, out draw) && !tools.TryGetValue(name, out draw) && !more.TryGetValue(name, out draw) && !box.TryGetValue(name, out draw)) return null;
        using (Bitmap b = new Bitmap(size * Scale, size * Scale, PixelFormat.Format32bppPArgb))
        {
            using (Graphics g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.Half; g.ScaleTransform((float)size / Size * Scale, (float)size / Size * Scale);
                draw(new Pen2(g));
            }
            uint[] res = new uint[size * size];
            BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            unsafe
            {
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                {
                    int a = 0, r = 0, v = 0, u = 0;
                    for (int j = 0; j < Scale; j++)
                    {
                        uint* p = (uint*)((byte*)d.Scan0 + (y * Scale + j) * d.Stride) + x * Scale;
                        for (int i = 0; i < Scale; i++) { uint c = p[i]; a += (int)(c >> 24); r += (int)(c >> 16 & 255); v += (int)(c >> 8 & 255); u += (int)(c & 255); }
                    }
                    int n = Scale * Scale; a /= n; r /= n; v /= n; u /= n;
                    if (disabled)
                    {
                        // Grey and half transparent, like a switched off button.
                        int l = (77 * r + 150 * v + 29 * u) >> 8; l = (l + a * 2 / 3) / 2;
                        a = a * 42 / 100; r = v = l * 40 / 100; u = Math.Min(a, l * 46 / 100); r = v = Math.Min(a, r);
                    }
                    res[y * size + x] = (uint)(a << 24 | r << 16 | v << 8 | u);
                }
            }
            b.UnlockBits(d);
            return res;
        }
    }

    // A selected icon of the HMI Toolbox lies on a rounded blue tile (quieter while another window is active).
    public static uint[] OnTile(uint[] art, int size, bool active)
    {
        if (art == null) return null;
        using (Bitmap b = new Bitmap(size, size, PixelFormat.Format32bppPArgb))
        {
            using (Graphics g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.Half; Pen2 p = new Pen2(g);
                p.R(active ? C(0x2F559B) : C(0x3A4568), 0, 0, size, size, 6); p.O(active ? C(0x6EA4FF) : C(0x6B7AAE), 1.4f, 0.7f, 0.7f, size - 1.4f, size - 1.4f, 5.3f);
            }
            uint[] res = new uint[size * size];
            BitmapData d = b.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            unsafe
            {
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                {
                    uint t = ((uint*)((byte*)d.Scan0 + y * d.Stride))[x], a = art[y * size + x], v = 255 - (a >> 24), c = 0;
                    for (int s = 0; s < 32; s += 8) c |= Math.Min(255, (a >> s & 255) + (t >> s & 255) * v / 255) << s;
                    res[y * size + x] = c;
                }
            }
            b.UnlockBits(d);
            return res;
        }
    }

    public static IEnumerable<string> Names { get { foreach (string s in icons.Keys) yield return s; foreach (string s in tools.Keys) yield return s; foreach (string s in more.Keys) yield return s; foreach (string s in box.Keys) yield return s; } }

    class Pen2
    {
        readonly Graphics g;
        public Pen2(Graphics g) { this.g = g; }

        static GraphicsPath Round(float x, float y, float w, float h, float r)
        {
            GraphicsPath p = new GraphicsPath(); float d = Math.Max(0.02f, 2 * r);
            p.AddArc(x, y, d, d, 180, 90); p.AddArc(x + w - d, y, d, d, 270, 90); p.AddArc(x + w - d, y + h - d, d, d, 0, 90); p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }
        public void R(Color c, float x, float y, float w, float h, float r) { using (GraphicsPath p = Round(x, y, w, h, r)) using (Brush b = new SolidBrush(c)) g.FillPath(b, p); }
        public void G(Color c, Color e, float x, float y, float w, float h, float r)
        {
            using (GraphicsPath p = Round(x, y, w, h, r)) using (Brush b = new LinearGradientBrush(new RectangleF(x, y - 0.5f, w, h + 1), c, e, 90f)) g.FillPath(b, p);
        }
        public void O(Color c, float t, float x, float y, float w, float h, float r) { using (GraphicsPath p = Round(x, y, w, h, r)) using (Pen q = new Pen(c, t)) g.DrawPath(q, p); }
        public void L(Color c, float t, params float[] v)
        {
            PointF[] p = new PointF[v.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new PointF(v[2 * i], v[2 * i + 1]);
            using (Pen q = new Pen(c, t)) { q.StartCap = q.EndCap = LineCap.Round; q.LineJoin = LineJoin.Round; g.DrawLines(q, p); }
        }
        public void P(Color c, params float[] v)
        {
            PointF[] p = new PointF[v.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new PointF(v[2 * i], v[2 * i + 1]);
            using (Brush b = new SolidBrush(c)) using (Pen q = new Pen(c, 0.8f)) { q.LineJoin = LineJoin.Round; g.FillPolygon(b, p); g.DrawPolygon(q, p); }
        }
        public void E(Color c, float cx, float cy, float r) { using (Brush b = new SolidBrush(c)) g.FillEllipse(b, cx - r, cy - r, 2 * r, 2 * r); }
        public void El(Color c, float x, float y, float w, float h) { using (Brush b = new SolidBrush(c)) g.FillEllipse(b, x, y, w, h); }
        public void Pie(Color c, float cx, float cy, float r, float a, float s) { using (Brush b = new SolidBrush(c)) g.FillPie(b, cx - r, cy - r, 2 * r, 2 * r, a, s); }
        public void Ring(Color c, float t, float cx, float cy, float r) { using (Pen q = new Pen(c, t)) g.DrawEllipse(q, cx - r, cy - r, 2 * r, 2 * r); }
        public void A(Color c, float t, float cx, float cy, float rx, float ry, float a, float s) { using (Pen q = new Pen(c, t)) { q.StartCap = q.EndCap = LineCap.Round; g.DrawArc(q, cx - rx, cy - ry, 2 * rx, 2 * ry, a, s); } }

        // Transparent gap around a badge.
        public void Cut(float x, float y, float w, float h, float r) { g.CompositingMode = CompositingMode.SourceCopy; R(Color.Transparent, x, y, w, h, r); g.CompositingMode = CompositingMode.SourceOver; }

        // A smooth word centered at x, y, for large pictures.
        public void Word(Color c, string s, float x, float y, float size)
        {
            using (GraphicsPath p = new GraphicsPath()) using (FontFamily f = new FontFamily("Segoe UI")) using (Brush b = new SolidBrush(c))
            {
                p.AddString(s, f, (int)FontStyle.Bold, size, new PointF(0, 0), StringFormat.GenericTypographic); RectangleF r = p.GetBounds();
                using (Matrix m = new Matrix()) { m.Translate(x - r.X - r.Width / 2, y - r.Y - r.Height / 2); p.Transform(m); } g.FillPath(b, p);
            }
        }

        // Letters on the pixel grid, 5x7, stay sharp at this size.
        public void T(Color c, int x, int y, string s)
        {
            g.SmoothingMode = SmoothingMode.None;
            using (Brush b = new SolidBrush(c))
                foreach (char k in s)
                {
                    string[] f = Glyph(k);
                    for (int j = 0; j < 7; j++) for (int i = 0; i < 5; i++) if (f[j][i] == '#') g.FillRectangle(b, x + i, y + j, 1, 1);
                    x += 6;
                }
            g.SmoothingMode = SmoothingMode.AntiAlias;
        }
        static string[] Glyph(char k)
        {
            switch (k)
            {
                case '1': return new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." };
                case '2': return new[] { ".###.", "#...#", "....#", "..##.", ".#...", "#....", "#####" };
                case '3': return new[] { ".###.", "#...#", "....#", "..##.", "....#", "#...#", ".###." };
                case 'H': return new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" };
                case 'E': return new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" };
                case 'X': return new[] { "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#" };
                case 'O': return new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." };
                case 'B': return new[] { "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####." };
                case 'F': return new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#...." };
                case 'C': return new[] { ".####", "#....", "#....", "#....", "#....", "#....", ".####" };
                default: return new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." };
            }
        }

        // ---- shared parts ----
        public void Folder(Color back, Color a, Color b)
        {
            R(back, 1, 3, 8, 6, 1.6f); R(back, 1, 5, 17, 10, 1.6f);
            G(a, b, 1, 7, 17, 10, 1.6f);
        }
        public void Folder() { Folder(AmberD, C(0xFFD98A), C(0xF7BC4B)); }
        // A folder with a place for a badge at the bottom right.
        public void Badge() { Folder(); Cut(7, 8, 13, 12, 3); }
        public void Page(Color c, Color e, float x, float y, float w, float h) { G(c, e, x, y, w, h, 1.8f); }
        public void Block(Color a, Color b, string s) { G(a, b, 1, 3, 18, 14, 3.2f); T(White, 4, 7, s); }
        public void Safe(Color a, Color b, string s) { R(Yellow, 0, 2, 20, 16, 4); G(a, b, 2, 4, 16, 12, 2.2f); T(White, 4, 7, s); }
        public void Cylinder(Color top, Color body, float x, float y, float w, float h, float e)
        {
            R(body, x, y + e / 2, w, h - e / 2, 0); El(body, x, y + h - e / 2, w, e); El(top, x, y, w, e);
        }
        public void Module(float x, float y, float w, float h) { G(C(0x9AA8CE), C(0x6C7BA6), x, y, w, h, 1.4f); R(Cyan, x + 1.5f, y + 1.8f, w * 0.26f, h - 3.6f, 0.6f); }
        public void Tag(Color a, Color b, float x, float y)
        {
            P(a, x + 0.6f, y + 3.5f, x + 3.6f, y + 0.6f, x + 10.4f, y + 0.6f, x + 10.4f, y + 6.4f, x + 3.6f, y + 6.4f); E(White, x + 3.9f, y + 3.5f, 1f); L(b, 1.2f, x + 6.6f, y + 3.5f, x + 8.9f, y + 3.5f);
        }
        public void Wrench(Color c, float x, float y, float s)
        {
            // Open jaw at the top, round grip below.
            A(c, 2.2f * s, x, y + 3.4f * s, 2.9f * s, 2.9f * s, -35, 250); L(c, 2.6f * s, x, y + 6.8f * s, x, y + 14.4f * s);
        }
        public void Screen(Color f, float x, float y, float w, float h) { R(f, x, y, w, h, 1.5f); G(C(0xBFE9FF), C(0x6FB4FF), x + 1.3f, y + 1.3f, w - 2.6f, h - 2.6f, 0.6f); }
        public void Mail(float x, float y, float w, float h) { G(C(0x8DBBFF), BlueD, x, y, w, h, 2); L(White, 1.4f, x + 1.8f, y + 2.6f, x + w / 2, y + h * 0.62f, x + w - 1.8f, y + 2.6f); }
        public void Mini(Color c) { R(c, 8, 9, 12, 11, 2.6f); }
        public void Plus() { E(Green, 15, 15, 4.6f); L(White, 1.5f, 15, 12.9f, 15, 17.1f); L(White, 1.5f, 12.9f, 15, 17.1f, 15); }
    }

    static readonly Dictionary<string, Action<Pen2>> icons = new Dictionary<string, Action<Pen2>>
    {
        // ---- project tree ----
        { "project", p => { p.Page(Light, C(0xAFC3F2), 3, 1, 14, 18); p.L(SlateD, 1.4f, 6.5f, 6, 11, 6); p.L(Slate, 1.4f, 6.5f, 10, 13.5f, 10); p.L(Slate, 1.4f, 6.5f, 14, 13.5f, 14); } },
        { "add", p => { p.G(Blue, BlueD, 2, 2, 16, 16, 4); p.L(White, 2, 10, 6.2f, 10, 13.8f); p.L(White, 2, 6.2f, 10, 13.8f, 10); } },
        { "network", p => { p.L(Slate, 1.4f, 10, 7, 10, 13); p.L(Slate, 1.4f, 3.5f, 13, 3.5f, 10, 16.5f, 10, 16.5f, 13); p.R(Cyan, 7, 1.5f, 6, 6, 1.5f); p.R(Blue, 1, 13, 5, 5, 1.3f); p.R(Blue, 7.5f, 13, 5, 5, 1.3f); p.R(Blue, 14, 13, 5, 5, 1.3f); } },
        { "plc", p => { p.Badge(); p.Module(8, 9, 12, 11); p.R(Yellow, 9.5f, 10.8f, 3, 7.4f, 0.6f); } },
        { "devconfig", p => { p.Module(1, 2, 10, 16); p.Cut(8.4f, 1, 12, 19, 3); p.Wrench(Light, 14.6f, 2, 1); } },
        { "diagnostics", p => { p.G(Light, C(0xB9CBF5), 2, 2, 16, 16, 3.5f); p.L(BlueD, 1.7f, 4.5f, 10.5f, 7, 10.5f, 8.8f, 6, 11.4f, 14, 13, 10.5f, 15.5f, 10.5f); } },
        { "safety", p => { p.E(Yellow, 10, 10, 8.8f); p.E(C(0xC93636), 10, 10.6f, 4.6f); p.E(Red, 10, 9.8f, 4.4f); } },
        { "units", p => { p.Badge(); p.R(Violet, 8, 10, 5.4f, 9, 1.5f); p.R(Violet, 14.4f, 10, 5.4f, 9, 1.5f); p.L(White, 1.2f, 9.8f, 14.5f, 11.6f, 14.5f); p.L(White, 1.2f, 16.2f, 14.5f, 18, 14.5f); } },
        { "blocks", p => { p.Badge(); p.L(Light, 1.4f, 8.6f, 12.5f, 11, 12.5f); p.L(Light, 1.4f, 8.6f, 16.5f, 11, 16.5f); p.L(Light, 1.4f, 17, 14.5f, 19.2f, 14.5f); p.R(Blue, 10, 10, 8, 9, 2); } },
        { "sysblocks", p => { p.Folder(SlateD, C(0xA9B5D6), C(0x8794BB)); p.Cut(7, 8, 13, 12, 3); p.L(Light, 1.4f, 8.6f, 12.5f, 11, 12.5f); p.L(Light, 1.4f, 8.6f, 16.5f, 11, 16.5f); p.L(Light, 1.4f, 17, 14.5f, 19.2f, 14.5f); p.R(Slate, 10, 10, 8, 9, 2); } },
        { "ob", p => Chip(p, Violet, VioletD) },
        { "fc", p => Chip(p, Green, GreenD) },
        { "fb", p => Chip(p, Blue, BlueD) },
        { "db", p => { p.R(C(0xDCE6FF), 0, 0, 20, 20, 3); p.Cylinder(C(0x9DB2FF), C(0x3552E8), 4, 2, 12, 16, 4.6f); } },
        { "fob", p => SafeChip(p, Violet, VioletD, true) },
        { "ffbl", p => SafeChip(p, Blue, BlueD, true) },
        { "ffcl", p => SafeChip(p, Green, GreenD, true) },
        { "ffb", p => SafeChip(p, Blue, BlueD, false) },
        { "fdb", p => { p.R(Yellow, 0, 0, 20, 20, 3); p.Cylinder(C(0x9DB2FF), C(0x3552E8), 4, 2, 12, 16, 4.6f); } },
        { "tech", p => { p.Badge(); for (int k = 0; k < 4; k++) { float a = (float)(k * Math.PI / 4), x = (float)Math.Cos(a) * 4.7f, y = (float)Math.Sin(a) * 4.7f; p.L(Blue, 2, 14 - x, 14 - y, 14 + x, 14 + y); } p.E(Blue, 14, 14, 3.9f); p.Cut(12.4f, 12.4f, 3.2f, 3.2f, 1.6f); } },
        { "sources", p => { p.Badge(); p.Mini(Light); p.L(BlueD, 1.4f, 12.4f, 12, 10.2f, 14.5f, 12.4f, 17); p.L(BlueD, 1.4f, 15.6f, 12, 17.8f, 14.5f, 15.6f, 17); } },
        { "tags", p => { p.Badge(); p.Tag(Violet, White, 8, 11); } },
        { "alltags", p => { p.Tag(VioletD, C(0xD9C2FF), 7, 1.5f); p.Cut(3, 5, 14, 9, 2); p.Tag(C(0x9D68F5), C(0xD9C2FF), 4.2f, 6.3f); p.Cut(0, 10, 14, 9.5f, 2); p.Tag(Violet, White, 1.2f, 11.2f); } },
        { "tagtable", p => { p.Page(Light, C(0xB9CBF5), 1, 1, 14, 14); p.R(Blue, 1, 1, 14, 4.2f, 1.8f); p.L(Slate, 1.2f, 4, 8, 12, 8); p.L(Slate, 1.2f, 4, 11, 8, 11); p.Cut(7, 10, 13, 10, 2); p.Tag(Violet, White, 8.2f, 11.8f); } },
        { "types", p => { p.Badge(); p.Mini(Light); p.L(SlateD, 1.3f, 11, 11.4f, 11, 17.2f, 13.5f, 17.2f); p.L(SlateD, 1.3f, 11, 14.2f, 13.5f, 14.2f); p.L(BlueD, 1.7f, 15, 14.2f, 17.4f, 14.2f); p.L(BlueD, 1.7f, 15, 17.2f, 17.4f, 17.2f); } },
        { "watch", p => { p.Badge(); p.El(Light, 8, 10.4f, 12, 8); p.E(BlueD, 14, 14.4f, 2.7f); p.E(Ink, 14, 14.4f, 1.2f); } },
        { "backups", p => { p.Badge(); p.Cylinder(C(0xFFB27D), Orange, 9.5f, 9.5f, 9, 8, 3.6f); } },
        { "traces", p => { p.Badge(); p.Mini(C(0x2C9FC4)); p.L(White, 1.5f, 9.8f, 15.6f, 12, 12.4f, 14.2f, 14.6f, 16, 16.6f, 18.2f, 13); } },
        { "opcua", p => { p.Badge(); p.L(Blue, 1.3f, 14, 14.4f, 10, 11.4f); p.L(Blue, 1.3f, 14, 14.4f, 18, 11.4f); p.L(Blue, 1.3f, 14, 14.4f, 14, 18.2f); p.E(Light, 14, 14.4f, 2.4f); p.E(Blue, 10, 11.2f, 1.8f); p.E(Blue, 18, 11.2f, 1.8f); p.E(Blue, 14, 18.2f, 1.8f); } },
        { "web", p => { p.Badge(); p.E(C(0x2FA8F0), 14, 14.2f, 5.6f); p.Ring(White, 1, 14, 14.2f, 5); p.A(White, 1, 14, 14.2f, 2.2f, 5, 0, 360); p.L(White, 1, 9.2f, 14.2f, 18.8f, 14.2f); } },
        { "settings", p => p.Wrench(C(0x7DB2FF), 10, 1.8f, 1) },
        { "proxy", p => { p.Badge(); p.Module(8, 9, 12, 11); p.L(White, 1.2f, 14.4f, 12.4f, 17.6f, 12.4f); p.L(White, 1.2f, 14.4f, 15, 17.6f, 15); } },
        { "info", p => { p.G(Light, C(0xB9CBF5), 1, 2, 15, 13, 2.4f); p.L(Slate, 1.3f, 4, 6, 12, 6); p.L(Slate, 1.3f, 4, 9.4f, 8, 9.4f); p.Cut(8.6f, 8.6f, 11.4f, 11.4f, 5.7f); p.E(BlueD, 14.4f, 14.4f, 4.8f); p.E(White, 14.4f, 12.1f, 0.9f); p.L(White, 1.4f, 14.4f, 14.5f, 14.4f, 16.9f); } },
        { "supervision", p => { p.Mail(1, 3, 17, 12); p.Cut(8, 10, 12, 10, 2); p.L(Orange, 1.7f, 9.6f, 18, 12.6f, 18, 12.6f, 12.6f, 16, 12.6f, 16, 18, 18.8f, 18); } },
        { "textlist", p => { p.Page(Light, C(0xAFC3F2), 3, 1, 14, 18); p.L(SlateD, 1.4f, 6, 5.5f, 11, 5.5f); p.L(SlateD, 1.4f, 6, 8.5f, 14, 8.5f); p.L(SlateD, 1.4f, 6, 11.5f, 14, 11.5f); p.L(SlateD, 1.4f, 6, 14.5f, 12, 14.5f); } },
        { "modules", p => { p.Badge(); p.Module(8, 9, 12, 11); } },
        { "hmi", p => { p.Badge(); p.Screen(SlateD, 8, 9.6f, 12, 9.4f); } },
        { "panel", p => { p.R(C(0x7F8DB5), 0.5f, 3, 19, 14, 2); p.G(C(0x7FE6F2), C(0x5B9DFF), 2.2f, 5, 13, 10, 1); p.E(Light, 17.3f, 7.5f, 0.8f); p.E(Light, 17.3f, 10.5f, 0.8f); } },
        { "screens", p => { p.Badge(); p.Screen(Light, 8, 9.6f, 12, 9.4f); } },
        { "screen", p => { p.Screen(Light, 1, 3.5f, 18, 13); } },
        { "startscreen", p => { p.Screen(Light, 1, 3.5f, 18, 13); p.Cut(0, 5, 9.4f, 10, 2); p.P(Green, 1.2f, 6.4f, 7, 10, 1.2f, 13.6f); } },
        { "screenmgmt", p => { p.Badge(); p.Mini(Light); p.Wrench(BlueD, 14, 10.6f, 0.52f); } },
        { "hmitags", p => { p.Badge(); p.Tag(Violet, White, 8, 11); } },
        { "connections", p => { p.L(Slate, 1.7f, 5, 5, 11, 5, 11, 10, 9, 10, 9, 15, 15, 15); p.R(Blue, 1, 2, 6, 6, 1.6f); p.R(Cyan, 13, 12, 6, 6, 1.6f); } },
        { "alarms", p => p.Mail(1, 3.5f, 18, 13) },
        { "reporting", p => { p.Page(Light, C(0xB9CBF5), 2, 1, 16, 18); p.R(BlueD, 5, 11, 2, 5, 0.6f); p.R(Blue, 9, 8, 2, 8, 0.6f); p.R(Cyan, 13, 5, 2, 11, 0.6f); } },
        { "folder", p => p.Folder() },
        { "logs", p => { p.G(C(0x9AA8CE), C(0x6C7BA6), 1, 2, 5.2f, 16, 1.4f); p.G(Blue, BlueD, 7.4f, 2, 5.2f, 16, 1.4f); p.G(C(0x9AA8CE), C(0x6C7BA6), 13.8f, 2, 5.2f, 16, 1.4f); for (int k = 0; k < 3; k++) p.L(White, 1.3f, 2.9f + 6.4f * k, 5.4f, 4.3f + 6.4f * k, 5.4f); } },
        { "tasks", p => { p.G(Light, C(0xB9CBF5), 2, 2, 16, 16, 3); p.R(BlueD, 2, 2, 16, 5.4f, 2.6f); p.R(BlueD, 2, 5, 16, 2.4f, 0); for (int k = 0; k < 3; k++) { p.E(SlateD, 6 + 4 * k, 10.6f, 1.1f); if (k < 2) p.E(SlateD, 6 + 4 * k, 14.4f, 1.1f); } } },
        { "scripts", p => { p.Badge(); p.Mini(C(0x33416B)); p.L(Cyan, 1.5f, 10.4f, 12, 12.8f, 14.4f, 10.4f, 16.8f); p.L(White, 1.5f, 14.4f, 17, 17.4f, 17); } },
        { "collab", p => { p.Cylinder(C(0xA5B0FF), C(0x5F70F0), 1.5f, 2, 12, 14, 4.6f); p.Cut(9, 9, 11, 11, 3); p.L(Cyan, 1.7f, 11, 12.6f, 18, 12.6f, 16, 10.8f); p.L(Cyan, 1.7f, 18.4f, 16.6f, 11.4f, 16.6f, 13.4f, 18.4f); } },
        { "cycles", p => { p.A(Blue, 2.1f, 10, 10.4f, 7, 7, -30, 290); p.P(Blue, 14.2f, 8.2f, 18.6f, 8.2f, 17.4f, 3.6f); } },
        { "lists", p => { p.Page(Light, C(0xB9CBF5), 1, 1, 18, 18); p.E(Orange, 5.6f, 6.2f, 2.3f); p.L(SlateD, 1.4f, 10, 6.2f, 15.6f, 6.2f); p.P(BlueD, 3.8f, 15.4f, 5.6f, 12.2f, 7.4f, 15.4f); p.L(SlateD, 1.4f, 10, 13.8f, 15.6f, 13.8f); } },
        { "device", p => { p.Badge(); p.Module(8, 9, 12, 11); p.E(Green, 16.6f, 12.4f, 1.5f); p.L(White, 1.2f, 15, 16.4f, 18, 16.4f); } },
        // ---- controls ----
        { "checkon", p => { p.R(BlueD, 1.6f, 1.8f, 16.6f, 16.6f, 3.8f); p.R(C(0x4E92FF), 2.4f, 2.6f, 15, 15, 3.2f); p.L(White, 2.5f, 5.8f, 10.3f, 8.8f, 13.3f, 14.2f, 7.3f); } },
        { "checkoff", p => { p.R(Ink, 1.8f, 2, 16.2f, 16.2f, 3.6f); p.O(C(0xA9B6DA), 1.5f, 2.4f, 2.6f, 15, 15, 3); } },
        { "radioon", p => { p.E(C(0x4E92FF), 10, 10, 8.6f); p.E(White, 10, 10, 3.7f); } },
        { "radiooff", p => { p.E(Ink, 10, 10, 8.4f); p.Ring(C(0xA9B6DA), 1.5f, 10, 10, 7.8f); } },
        // ---- toolbar ----
        { "new", p => { p.Page(Light, C(0xAFC3F2), 2, 1, 13, 17); p.Cut(9.4f, 9.4f, 11, 11, 5.6f); p.Plus(); } },
        { "open", p => { p.Folder(); p.Cut(8, 1, 12, 13, 4); p.A(Green, 2, 10.5f, 8, 5, 5, -90, 75); p.L(Green, 2, 12.6f, 8.2f, 15.6f, 11.2f, 18.4f, 8.2f); } },
        { "save", p => { p.G(Blue, BlueD, 2, 2, 16, 16, 3); p.R(White, 6, 2, 8, 5, 0.8f); p.R(BlueD, 11, 3, 1.7f, 3, 0.4f); p.R(Light, 5, 10.5f, 10, 7.5f, 1); p.L(Slate, 1.2f, 7, 13, 13, 13); p.L(Slate, 1.2f, 7, 15.5f, 11, 15.5f); } },
        { "print", p => { p.R(Light, 5, 1.5f, 10, 7, 1.2f); p.G(Blue, BlueD, 1, 6.5f, 18, 9, 2.4f); p.R(White, 5, 11.5f, 10, 7, 1.2f); p.L(Slate, 1.2f, 7.2f, 14, 12.8f, 14); p.L(Slate, 1.2f, 7.2f, 16.2f, 11, 16.2f); p.E(White, 16, 9, 0.9f); } },
        { "cut", p => { p.L(Light, 1.7f, 6, 2, 12.6f, 13); p.L(Light, 1.7f, 14, 2, 7.4f, 13); p.Ring(Blue, 1.8f, 6, 15.2f, 2.5f); p.Ring(Blue, 1.8f, 14, 15.2f, 2.5f); } },
        { "copy", p => { p.G(C(0xA9BDF0), C(0x8AA3E2), 2, 1, 11, 13, 2.2f); p.Cut(6, 5, 13, 15, 3); p.Page(White, C(0xC3D2F7), 7, 6, 11, 13); p.L(Slate, 1.2f, 9.6f, 10, 15.4f, 10); p.L(Slate, 1.2f, 9.6f, 12.8f, 15.4f, 12.8f); p.L(Slate, 1.2f, 9.6f, 15.6f, 13, 15.6f); } },
        { "paste", p => { p.G(C(0xFFD98A), C(0xF2B23E), 2, 2.5f, 13, 15.5f, 2.2f); p.R(SlateD, 5.5f, 1, 6, 3.6f, 1.2f); p.Cut(7.4f, 7, 12.6f, 13, 3); p.Page(White, C(0xC3D2F7), 8.5f, 8, 10, 11); p.L(Slate, 1.2f, 11, 11.6f, 16, 11.6f); p.L(Slate, 1.2f, 11, 14.6f, 14.4f, 14.6f); } },
        { "delete", p => { p.L(Red, 2.2f, 5, 5, 15, 15); p.L(Red, 2.2f, 15, 5, 5, 15); } },
        { "undo", p => { p.L(Blue, 2, 6.4f, 3.4f, 2.6f, 7.2f, 6.4f, 11); p.L(Blue, 2, 3, 7.2f, 12, 7.2f); p.A(Blue, 2, 12, 11.8f, 4.8f, 4.6f, -90, 180); p.L(Blue, 2, 12, 16.4f, 8, 16.4f); } },
        { "redo", p => { p.L(Blue, 2, 13.6f, 3.4f, 17.4f, 7.2f, 13.6f, 11); p.L(Blue, 2, 17, 7.2f, 8, 7.2f); p.A(Blue, 2, 8, 11.8f, 4.8f, 4.6f, 90, 180); p.L(Blue, 2, 8, 16.4f, 12, 16.4f); } },
        { "compile", p => { p.Page(Light, C(0xB9CBF5), 1, 1, 13, 13); p.L(SlateD, 1.3f, 4, 5, 10.6f, 5); p.L(SlateD, 1.3f, 4, 8, 7, 8); p.Cut(6.6f, 7.6f, 13.4f, 12.4f, 3); p.R(BlueD, 7.8f, 8.8f, 12, 10.6f, 2.4f); p.R(White, 10, 11.4f, 3, 5.4f, 1.3f); p.R(BlueD, 11, 12.6f, 1, 3, 0.4f); p.R(White, 15.4f, 11.4f, 1.5f, 5.4f, 0.6f); } },
        { "download", p => { p.Module(1, 1.5f, 18, 17); p.L(White, 2, 13, 5, 13, 14); p.L(White, 2, 9.9f, 11.2f, 13, 14.3f, 16.1f, 11.2f); } },
        { "upload", p => { p.Module(1, 1.5f, 18, 17); p.L(White, 2, 13, 6, 13, 15); p.L(White, 2, 9.9f, 8.6f, 13, 5.5f, 16.1f, 8.6f); } },
        { "simulate", p => { p.Screen(Light, 1, 2, 18, 13); p.P(BlueD, 8.2f, 5.6f, 12.6f, 8.5f, 8.2f, 11.4f); p.L(Slate, 1.8f, 6, 17.6f, 14, 17.6f); } },
        { "runtime", p => { p.Screen(Light, 1, 2, 18, 13); p.P(GreenD, 8.2f, 5.6f, 12.6f, 8.5f, 8.2f, 11.4f); p.L(Slate, 1.8f, 6, 17.6f, 14, 17.6f); } },
        { "online", p => { p.L(Orange, 1.8f, 2, 18, 5, 15); p.L(Orange, 1.8f, 18, 2, 15, 5); p.P(Orange, 5, 8.4f, 11.6f, 15, 8.8f, 16.8f, 5, 16.4f, 3.4f, 14.4f, 3.4f, 10.8f); p.P(C(0xFFA566), 8.4f, 5, 15, 11.6f, 16.8f, 8.8f, 16.4f, 5, 14.4f, 3.4f, 10.8f, 3.4f); } },
        { "offline", p => { p.L(Slate, 1.8f, 1.6f, 18.4f, 4, 16); p.L(Slate, 1.8f, 18.4f, 1.6f, 16, 4); p.P(BlueD, 3.8f, 10.2f, 9.8f, 16.2f, 7.4f, 17.6f, 4, 17, 2.6f, 15.4f, 2.6f, 12.4f); p.P(C(0x8DBBFF), 10.2f, 3.8f, 16.2f, 9.8f, 17.6f, 7.4f, 17, 4, 15.4f, 2.6f, 12.4f, 2.6f); } },
        { "accessible", p => { p.L(Slate, 1.4f, 8, 6, 8, 12); p.L(Slate, 1.4f, 3.5f, 12, 3.5f, 9.4f, 12, 9.4f); p.R(Cyan, 5, 1, 6, 6, 1.5f); p.R(Blue, 1, 12, 5.4f, 6, 1.4f); p.A(Light, 1.8f, 14.8f, 10.6f, 2.7f, 2.6f, 180, 215); p.L(Light, 1.8f, 15, 13.4f, 15, 14.6f); p.E(Light, 15, 17.6f, 1.2f); } },
        { "start", p => { p.Module(1, 1.5f, 15, 17); p.Cut(8.5f, 8, 11.5f, 12, 3); p.P(Green, 10.8f, 10, 18, 14, 10.8f, 18); } },
        { "stop", p => { p.Module(1, 1.5f, 15, 17); p.Cut(8.8f, 8.8f, 11.2f, 11.2f, 3); p.R(Red, 10, 10, 9, 9, 2); } },
        { "crossref", p => { p.O(Slate, 1.6f, 2, 2, 16, 16, 3.4f); p.L(Light, 1.9f, 6.6f, 6.6f, 13.4f, 13.4f); p.L(Light, 1.9f, 13.4f, 6.6f, 6.6f, 13.4f); } },
        { "splith", p => { p.G(Light, C(0xC3D2F7), 2, 2, 16, 7.2f, 2); p.G(Blue, BlueD, 2, 10.8f, 16, 7.2f, 2); } },
        { "splitv", p => { p.G(Light, C(0xC3D2F7), 2, 2, 7.2f, 16, 2); p.G(Blue, BlueD, 10.8f, 2, 7.2f, 16, 2); } },
        { "certok", p => { p.Page(Light, C(0xB9CBF5), 1, 2, 16, 12); p.L(SlateD, 1.3f, 9, 6, 14, 6); p.Ring(Orange, 1.8f, 5.6f, 7, 2.2f); p.Cut(8, 9, 12, 11, 3); p.L(Green, 2.1f, 10, 14.6f, 13, 17.4f, 18.2f, 11.6f); } },
        { "certno", p => { p.Page(Light, C(0xB9CBF5), 1, 2, 16, 12); p.L(SlateD, 1.3f, 9, 6, 14, 6); p.Ring(Orange, 1.8f, 5.6f, 7, 2.2f); p.Cut(9, 9, 11, 11, 3); p.L(Red, 2.1f, 11.4f, 11.6f, 17.6f, 17.8f); p.L(Red, 2.1f, 17.6f, 11.6f, 11.4f, 17.8f); } },
        { "search", p => { p.Ring(Light, 2, 8.4f, 8.4f, 5.6f); p.L(Blue, 2.6f, 13, 13, 17.4f, 17.4f); } },
    };
}
