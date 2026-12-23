// The animated hourglass and the progress disc of TIA's waiting dialogs, drawn in the new design.
// The position of the sand and the angle are measured in the picture, so every frame and every scaling works.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

static unsafe class Progress
{
    const int Step = 6, Largest = 130;
    static readonly Dictionary<int, uint[]> drawn = new Dictionary<int, uint[]>();
    static readonly List<Point> places = new List<Point>(); // where they were found last: the picture must not tremble while it turns

    static uint At(uint* px, int w, int x, int y) { return px[(long)y * w + x] & 0xFFFFFF; }
    static bool Sand(uint c) { int r = (int)(c >> 16), b = (int)(c & 255); return b > 190 && b - r > 22 && b - r < 110 && r > 95 && (int)(c >> 8 & 255) - r < 28; }
    static bool Bar(uint c) { int r = (int)(c >> 16), b = (int)(c & 255); return b - r > 18 && b - r < 70 && r < 0x70; }
    static bool Pale(uint c) { int r = (int)(c >> 16), g = (int)(c >> 8 & 255), b = (int)(c & 255); return r > 0x82 && r < 0xCE && b > 0xF0 && g - r > 20 && b - r > 40; }
    static bool Done(uint c) { int r = (int)(c >> 16), g = (int)(c >> 8 & 255), b = (int)(c & 255); return r <= 0x82 && b > 0x88 && g - r > 18 && b - g > 30; }
    static bool Light(uint c) { int r = (int)(c >> 16), g = (int)(c >> 8 & 255), b = (int)(c & 255); return r > 190 && Math.Abs(r - g) < 5 && Math.Abs(g - b) < 5; }

    // Blue places that are something else: not measured again for a moment, that keeps every change fast.
    static readonly HashSet<long> other = new HashSet<long>(); static int otherAt;

    public static void Find(uint* px, int w, int h, ref List<PicTile> l)
    {
        if (unchecked((uint)(Environment.TickCount - otherAt)) > 300) { other.Clear(); otherAt = Environment.TickCount; }
        for (int y = 24; y < h - 20; y += Step)
        {
            uint* p = px + (long)y * w;
            for (int x = 12; x < w - 20; x += Step)
            {
                uint c = p[x] & 0xFFFFFF; if ((c & 255) < 0x88 || (c >> 16) > 0xE8 || (c & 255) - (c >> 16) < 23 || (c & 255) < (c >> 16)) continue;
                bool glass = Sand(c), disc = !glass && (Pale(c) || Done(c)) || glass && Pale(c); if (!glass && !disc) continue;
                if ((p[x + 5] & 0xFFFFFF) == c && (p[x - 5] & 0xFFFFFF) == c) continue; // an even area: a selected row, a button
                bool known = false; if (l != null) foreach (PicTile t in l) if (t.Soft && x >= t.X && x < t.X + t.W && y >= t.Y && y < t.Y + t.H) known = true; if (known) continue;
                long id = ((long)y << 13 | (uint)x) << 24 ^ c ^ (long)w << 50; if (other.Contains(id)) continue;
                Rectangle r; uint back; if (!Box(px, w, h, x, y, out r, out back)) { other.Add(id); continue; }
                PicTile n = Measure(px, w, r, back); if (n == null) { other.Add(id); continue; }
                if (n.X < 0 || n.Y < 0 || n.X + n.W > w || n.Y + n.H > h) continue;
                if (l == null) l = new List<PicTile>(); l.Add(n);
            }
        }
    }

    // Everything around the picture has one even light color.
    static bool Box(uint* px, int w, int h, int x, int y, out Rectangle r, out uint back)
    {
        r = Rectangle.Empty; back = 0; int a = x, low = Math.Max(5, x - Largest);
        for (; ; a--) { if (a < low) return false; uint c = At(px, w, a, y); if (Light(c) && At(px, w, a - 1, y) == c && At(px, w, a - 2, y) == c && At(px, w, a - 3, y) == c && At(px, w, a - 4, y) == c) { back = c; break; } }
        int x0 = a + 1, x1 = x, y0 = y, y1 = y; bool more = true;
        while (more)
        {
            more = false; if (x1 - x0 > Largest || y1 - y0 > Largest || x0 < 2 || y0 < 2 || x1 > w - 3 || y1 > h - 3) return false;
            for (int v = y0; v <= y1 && !more; v++) { if (Ink(At(px, w, x0 - 1, v), back)) { x0--; more = true; } else if (Ink(At(px, w, x1 + 1, v), back)) { x1++; more = true; } }
            if (more) continue;
            for (int u = x0; u <= x1 && !more; u++) { if (Ink(At(px, w, u, y0 - 1), back)) { y0--; more = true; } else if (Ink(At(px, w, u, y1 + 1), back)) { y1++; more = true; } }
        }
        r = Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1); return r.Width >= 24 && r.Height >= 24;
    }
    static bool Ink(uint c, uint back) { return Math.Abs((int)(c >> 16) - (int)(back >> 16)) + Math.Abs((int)(c >> 8 & 255) - (int)(back >> 8 & 255)) + Math.Abs((int)(c & 255) - (int)(back & 255)) > 6; }

    static PicTile Measure(uint* px, int w, Rectangle r, uint back)
    {
        int sand = 0, pure = 0, up = 0, bar = 0, black = 0, pale = 0, done = 0; double sx = 0, sy = 0, mx = r.X + (r.Width - 1) / 2.0, my = r.Y + (r.Height - 1) / 2.0;
        for (int y = r.Top; y < r.Bottom; y++) for (int x = r.Left; x < r.Right; x++)
        {
            uint c = At(px, w, x, y);
            if (Sand(c)) { sand++; if (!Pale(c)) pure++; sx += x; sy += y; if (y < my) up++; } else if (Bar(c)) bar++;
            if ((c >> 16) + (c >> 8 & 255) + (c & 255) < 60) black++; if (Pale(c)) pale++; else if (Done(c)) done++;
        }
        int all = r.Width * r.Height; double ratio = r.Width / (double)r.Height;
        int free = 0; for (int k = 0; k < 4; k++) if (At(px, w, k % 2 == 0 ? r.Left + 3 : r.Right - 4, k < 2 ? r.Top + 3 : r.Bottom - 4) == back) free++; // corners that show the dialog
        if (free == 4 && r.Width >= 46 && ratio > 0.93 && ratio < 1.07 && black * 200 < all && bar * 50 < all && (pale + done + pure) * 100 > all * 66)
            return Tile(Math.Max(r.Width, r.Height), 1, 0, (int)Math.Round(24.0 * done / (pale + done + pure)), mx, my, back);
        bool upright = ratio < 0.72 || ratio > 1.39; if (Math.Max(r.Width, r.Height) < 42 || !upright && free < 2 || upright && black * 100 < all * 3) return null;
        if (ratio < 0.55 || ratio > 1.8 || sand * 100 < all * 6 || sand * 100 > all * 24 || bar * 100 < all * 7 || bar * 100 > all * 22 || black * 1000 < all * 3 || black * 100 > all * 13) return null;
        if (sand * 100 < bar * 55 || sand > bar * 2) return null;
        int turn = 0, level = 24; double size;
        if (ratio < 0.72) { level = (int)Math.Round(24.0 * up / sand); size = r.Height; }
        else
        {
            turn = (int)Math.Round(Math.Atan2(sx / sand - mx, my - sy / sand) * 12 / Math.PI) * 15; double a = turn * Math.PI / 180;
            size = (r.Width + r.Height) / ((35.0 / 54 + 1) * (Math.Abs(Math.Cos(a)) + Math.Abs(Math.Sin(a))));
        }
        int side = (int)Math.Round(size / 10.8) * 11; // 54 at 125 %: steps of 25 %
        return Tile(side, 0, turn, level, mx, my, back);
    }

    static PicTile Tile(int size, int kind, int turn, int level, double mx, double my, uint back)
    {
        int side = kind == 1 ? size + 2 : size * 5 / 4 + 4; Point m = new Point((int)Math.Round(mx), (int)Math.Round(my)); bool found = false;
        foreach (Point p in places) if (Math.Abs(p.X - mx) < 1.6 && Math.Abs(p.Y - my) < 1.6) { m = p; found = true; break; }
        if (!found) { if (places.Count > 8) places.RemoveAt(0); places.Add(m); }
        int key = ((size * 2 + kind) * 25 + level) * 25 + (turn + 180) / 15; uint[] art;
        if (!drawn.TryGetValue(key, out art)) { if (drawn.Count > 200) drawn.Clear(); drawn[key] = art = kind == 1 ? Render(side, size, delegate(Graphics g) { Disc(g, level / 24f); }) : Render(side, size, delegate(Graphics g) { g.RotateTransform(turn); Glass(g, level / 24f, turn == 0); }); }
        PicTile t = new PicTile(); t.W = t.H = side; t.X = m.X - side / 2; t.Y = m.Y - side / 2; t.Pic = art; t.Soft = true; t.Ground = back; return t;
    }

    // The drawing is 54 units high, with its middle at 0,0.
    static uint[] Render(int side, int size, Action<Graphics> draw)
    {
        const int S = 4; uint[] o = new uint[side * side];
        using (Bitmap b = new Bitmap(side * S, side * S, PixelFormat.Format32bppPArgb))
        {
            using (Graphics g = Graphics.FromImage(b)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.Half; g.TranslateTransform((side / 2 + 0.5f) * S, (side / 2 + 0.5f) * S); g.ScaleTransform(size * S / 54f, size * S / 54f); draw(g); }
            BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            for (int i = 0; i < o.Length; i++)
            {
                uint a = 0, r = 0, v = 0, u = 0;
                for (int j = 0; j < S; j++) { uint* p = (uint*)((byte*)d.Scan0 + (i / side * S + j) * d.Stride) + i % side * S; for (int k = 0; k < S; k++) { uint c = p[k]; a += c >> 24; r += c >> 16 & 255; v += c >> 8 & 255; u += c & 255; } }
                o[i] = a / (S * S) << 24 | r / (S * S) << 16 | v / (S * S) << 8 | u / (S * S);
            }
            b.UnlockBits(d);
        }
        return o;
    }

    static Color C(int rgb) { return Color.FromArgb(255, rgb >> 16, rgb >> 8 & 255, rgb & 255); }
    static float Wide(float y, float less) { float t = Math.Min(1, Math.Abs(y) / 15.5f); return Math.Max(0.5f, 1.9f + 11.6f * t * t * (3 - 2 * t) - less); }
    static GraphicsPath Outline(float from, float to, float less)
    {
        List<PointF> l = new List<PointF>(); int n = 40;
        for (int k = 0; k <= n; k++) { float y = from + (to - from) * k / n; l.Add(new PointF(Wide(y, less), y)); }
        for (int k = n; k >= 0; k--) { float y = from + (to - from) * k / n; l.Add(new PointF(-Wide(y, less), y)); }
        GraphicsPath p = new GraphicsPath(); p.AddPolygon(l.ToArray()); return p;
    }

    // level: the part of the sand that is still in the upper half
    static void Glass(Graphics g, float level, bool falls)
    {
        using (GraphicsPath glass = Outline(-23, 23, 0))
        using (Brush fill = new SolidBrush(Color.FromArgb(46, 0xC9, 0xD8, 0xFF)))
        using (Pen rim = new Pen(C(0xD3DEFA), 2.1f)) { rim.LineJoin = LineJoin.Round; g.FillPath(fill, glass); g.DrawPath(rim, glass); }
        using (Brush sand = new LinearGradientBrush(new PointF(-14, 0), new PointF(14, 0), C(0xFFD577), C(0xF0A93A)))
        {
            if (level > 0.02f) using (GraphicsPath p = Outline(-20.5f * (float)Math.Pow(level, 0.62), 0.5f, 2.4f)) g.FillPath(sand, p);
            if (level < 0.98f)
            {
                float high = 19.5f * (float)Math.Pow(1 - level, 0.62), drop = Math.Min(6.5f, high * 0.7f); GraphicsState s = g.Save();
                using (GraphicsPath inner = Outline(0.5f, 21, 2.4f)) g.SetClip(inner, CombineMode.Intersect);
                using (GraphicsPath p = new GraphicsPath()) { p.AddBezier(-13, 21 - high + drop, -5, 21 - high + drop * 0.6f, -3, 21 - high, 0, 21 - high); p.AddBezier(0, 21 - high, 3, 21 - high, 5, 21 - high + drop * 0.6f, 13, 21 - high + drop); p.AddLine(13, 22, -13, 22); p.CloseFigure(); g.FillPath(sand, p); }
                g.Restore(s);
            }
            if (falls && level > 0.02f && level < 0.98f) using (Pen q = new Pen(C(0xFFC857), 1.3f)) g.DrawLine(q, 0, 0, 0, 21 - 19.5f * (float)Math.Pow(1 - level, 0.62));
        }
        foreach (int k in new int[] { -1, 1 })
            using (GraphicsPath p = Bar(-17, k * 24.6f - 2.6f, 34, 5.2f, 2.6f)) using (Brush b = new LinearGradientBrush(new PointF(-17, 0), new PointF(17, 0), C(0x7FB0FF), C(0x3B7BEA))) g.FillPath(b, p);
    }

    static GraphicsPath Bar(float x, float y, float w, float h, float r)
    {
        GraphicsPath p = new GraphicsPath(); p.AddArc(x, y, 2 * r, 2 * r, 90, 180); p.AddArc(x + w - 2 * r, y, 2 * r, 2 * r, 270, 180); p.CloseFigure(); return p;
    }

    static void Disc(Graphics g, float part)
    {
        RectangleF r = new RectangleF(-22.5f, -22.5f, 45, 45);
        using (Pen p = new Pen(C(0x4A5A8C), 7)) g.DrawEllipse(p, r);
        if (part > 0.01f) using (Pen p = new Pen(C(0x5B9DFF), 7)) { if (part > 0.99f) { g.DrawEllipse(p, r); return; } p.StartCap = p.EndCap = LineCap.Round; g.DrawArc(p, r, -90, 360 * part); }
    }
}
