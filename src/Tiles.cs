// The palettes "Graphics" and "Dynamic widgets" show pictures for the screens. They keep their own colors:
// the tiles are looked up in the whole window, below the splitter with the two small arrow buttons.
using System;
using System.Collections.Generic;

// Pic is missing for the orange field around the CPU of a connected device: it becomes a frame.
// Soft: the picture has transparent parts, Ground is the original color below it.
class PicTile { public int X, Y, W, H; public uint[] Pic; public bool Soft; public uint Ground; }

static unsafe class Tiles
{
    const uint Back = 0xF0F0F0, Line = 0x8A8A8A, Navy = 0x1D243A;
    const int Cell = 94, Size = 40, Rim = 3, Text = 46; // distances of the tiles, the picture and its label
    static readonly uint[] shades = { 0xA5A5A5, 0xAEAEAE, 0xB6B6B6, 0xBFBFBF, 0xC8C8C8, 0xD0D0D0 }; // rows of a splitter button
    static readonly PicTile[] none = new PicTile[0];

    public static PicTile[] Find(uint* px, int w, int h)
    {
        List<PicTile> l = null;
        for (int y = 8; y < h - 60; y += 4)
        {
            uint* p = px + (long)y * w;
            for (int x = 40; x < w - 120; x += 8)
            {
                uint c = p[x] & 0xFFFFFF; if (c < 0xA5A5A5 || c > 0xD0D0D0 || (p[x + 8] & 0xFFFFFF) != c) continue;
                int s = Array.IndexOf(shades, c); if (s < 0) continue;
                int a = x; while (a > x - 30 && (p[a] & 0xFFFFFF) == c) a--; if ((p[a] & 0xFFFFFF) != Line) continue;
                int top = y - s - 1, end = top + 9; if (top < 0 || (p[a - 1] & 0xFFFFFF) != 0xD9D9D9) continue;
                if (Run(px, w, a, top, 80) && Run(px, w, a, end, 80) && At(px, w, a + 42, y) == Line && At(px, w, a, end - 1) == 0xFFFFFF)
                { if (l == null) l = new List<PicTile>(); Area(px, w, h, a, end, l); y = end; break; }
            }
        }
        Fields(px, w, h, ref l); if (Recolorer.NewIcons) Progress.Find(px, w, h, ref l); return l == null ? none : l.ToArray();
    }
    public const uint Orange = 0xFF9E00;
    static void Fields(uint* px, int w, int h, ref List<PicTile> l)
    {
        for (int y = 20; y < h - 20; y += 40) for (int x = 10; x < w - 20; x += 20)
        {
            if (At(px, w, x, y) != Orange || At(px, w, x + 6, y) != Orange) continue;
            int a = x, t = y, r = x, b = y; while (a > 0 && At(px, w, a - 1, y) == Orange) a--; while (t > 0 && At(px, w, a + 1, t - 1) == Orange) t--;
            while (b < h - 1 && At(px, w, a + 1, b + 1) == Orange) b++; while (r < w - 1 && At(px, w, r + 1, t + 1) == Orange || r < w - 8 && r > a + 8 && At(px, w, r + 5, t + 1) == Orange) r++;
            int tw = r - a + 1, th = b - t + 1; if (tw < 100 || th < 100 || tw > 400 || th > 400 || At(px, w, a + 8, t + 8) != Orange || At(px, w, r - 8, b - 8) != Orange) continue;
            if (l == null) l = new List<PicTile>(); foreach (PicTile o in l) if (o.Pic == null && o.X == a && o.Y == t) { tw = 0; break; } if (tw == 0) continue;
            PicTile f = new PicTile(); f.X = a; f.Y = t; f.W = tw; f.H = th; l.Add(f);
        }
    }

    static uint At(uint* px, int w, int x, int y) { return px[(long)y * w + x] & 0xFFFFFF; }
    static bool Run(uint* px, int w, int x, int y, int n) { for (int k = 0; k < n; k++) if (At(px, w, x + k, y) != Line) return false; return true; }

    static void Area(uint* px, int w, int h, int x, int y, List<PicTile> l)
    {
        int left = x, right = x; while (left > 0 && At(px, w, left - 1, y) == Line) left--; while (right < w - 1 && At(px, w, right + 1, y) == Line) right++;
        int top = y + 2, low = top, x0 = left + Shift; while (low < h && (At(px, w, left + 2, low) == Back || At(px, w, left + 2, low) == Sel || At(px, w, left + 2, low) == Hover || At(px, w, left + 2, low) == Rest || At(px, w, left + 2, low) == 0xFFFFFF && At(px, w, left + 1, low) != 0xFFFFFF)) low++;
        if (low - top < 60) return;
        while (low > top + 8 && Blank(px, w, left + 3, right - 3, low - 1)) low--; low = Math.Min(h, low + 2);
        ulong q = (ulong)top << 40 | (ulong)left << 20 | (uint)low; for (int v = top; v < low; v++) { uint* p = px + (long)v * w; for (int u = left + 3; u < right - 2; u++) q = (q ^ (p[u] & 0xFFFFFF)) * 1099511628211UL; }
        List<PicTile> old; if (cache.TryGetValue(q, out old)) { l.AddRange(old); return; }
        if (cache.Count > 30) cache.Clear(); old = new List<PicTile>(); cache[q] = old;
        // "Graphics" has no labels: the columns between the pictures are empty.
        HashSet<uint> inks = new HashSet<uint>(); for (int c = left + 50; c + 2 <= right; c += StepX) for (int v = top; v < low && inks.Count < 7; v++) for (int u = c; u < c + 2; u++) inks.Add(At(px, w, u, v));
        bool bare = inks.Count < 7;
        exact = false; if (bare) { Plates(px, w, left, right, top, low, old); l.AddRange(old); return; }
        // The labels are wider than the pictures. Their upper ends give the position of the rows.
        int[] votes = new int[Cell]; int best = -1;
        for (int c = x0; c + Size < right; c += Cell)
        {
            int from = -1;
            for (int v = top; v <= low; v++)
            {
                bool ink = false;
                if (v < low) for (int u = Math.Max(left + 3, c - 24); u < c + Size + 24 && u < right - 3; u++) { if (u == c - 4) u = c + Size + 4; if (At(px, w, u, v) != Back) { ink = true; break; } }
                if (ink) { if (from < 0) from = v; continue; }
                if (from > top && v - from >= 8 && v - from <= 40) { int k = ((from - Text - top) % Cell + Cell) % Cell; votes[k]++; if (best < 0 || votes[k] > votes[best]) best = k; }
                from = -1;
            }
        }
        if (best < 0) return;
        for (int r = top + best - Cell; r < low; r += Cell)
            for (int c = x0; c + Size < right; c += Cell)
            {
                int t = Math.Max(top, r - Rim), b = Math.Min(low, r + Size + Rim); if (b - t < 3) continue;
                old.Add(Make(px, w, c - Rim, t, Math.Min(Size + 2 * Rim, right - c), b - t));
            }
        l.AddRange(old);
    }
    static readonly Dictionary<ulong, List<PicTile>> cache = new Dictionary<ulong, List<PicTile>>();
    static bool Blank(uint* px, int w, int x0, int x1, int y) { for (int x = x0; x < x1; x++) if (At(px, w, x, y) != Back) return false; return true; }
    const int Shift = 28;

    // "Graphics": every picture lies on a light plate, so that it keeps its own colors and its black lines stay visible.
    const int StepX = 52, StepY = 44, PlateW = 50;
    const uint Plate = 0xDCE1EB, Hover = 0xBEE6FA, Rest = 0xC3CDD7;
    static void Plates(uint* px, int w, int left, int right, int top, int low, List<PicTile> l)
    {
        // The list can be scrolled: the rows lie where the thin gaps between the pictures are.
        int best = 1, least = int.MaxValue;
        for (int k = 0; k < StepY; k++)
        {
            int o = (k + 1) % StepY, n = 0;
            for (int y = top + o - 1 - StepY; y < low; y += StepY) for (int d = 0; d < 3; d++) if (y + d >= top && y + d < low) for (int x = left + 1; x < right; x += 1) { uint c = At(px, w, x, y + d); if (c != Back && c != Sel && c != 0xFFFFFF && c != Hover && c != Rest) n++; }
            if (n < least) { least = n; best = o; }
        }
        for (int y = top + best - StepY; y < low; y += StepY) for (int x = left; x + PlateW <= right + 1; x += StepX)
        {
            int t = Math.Max(top, y + 1), b = Math.Min(low, y + StepY - 1); if (b - t < 3) continue;
            int ink = 0; for (int v = t; v < b; v++) for (int u = 1; u < PlateW; u++) if (At(px, w, x + u, v) != Back) ink++;
            if (ink == 0) continue;
            // States of TIA: under the mouse, selected, selected without focus, dotted focus frame.
            int m = Math.Min(b - 1, t + 1); uint ground = At(px, w, x + 2, m); uint edge = At(px, w, x + 1, t), e2 = At(px, w, x + 1, t + 1);
            bool dots = false; { int n = 0; for (int v = t; v < b; v++) if (At(px, w, x + PlateW - 1, v) == Sel || At(px, w, x, v) == Sel) n++; dots = n * 3 > b - t; }
            bool sel = ground == Sel, hov = ground == Hover, rest = ground == Rest; if (!sel && !hov && !rest) ground = Back;
            uint plate = sel ? 0x9CC0FFu : hov ? 0xF6F9FFu : rest ? 0xBCCBEAu : Plate, frame = sel || dots ? 0x5C98FFu : hov ? 0x8FB8FFu : rest ? 0x6E8FD0u : plate;
            PicTile p = new PicTile(); p.X = x; p.Y = t; p.W = PlateW; p.H = b - t; p.Pic = new uint[p.W * p.H]; int h0 = y + 1 - t, h1 = y + StepY - 2 - t;
            for (int v = 0; v < p.H; v++) for (int u = 0; u < p.W; u++)
            {
                int cut = Math.Min(u, p.W - 1 - u) + Math.Min(v - h0, h1 - v); uint c = At(px, w, x + u, t + v);
                bool rim = u == 0 || u == p.W - 1 || v == h0 || v == h1 || cut == 2 || (frame != plate && (u == 1 || u == p.W - 2 || v == h0 + 1 || v == h1 - 1));
                p.Pic[v * p.W + u] = cut < 2 ? Navy : rim ? frame : c == ground || c == Back && (u < 3 || v - h0 < 1) ? plate : c;
            }
            l.Add(p);
        }
    }

    // The selected graphic lies on a blue tile with a dotted frame.
    const uint Sel = 0x3366D3;
    static void Frame(uint* px, int w, PicTile t)
    {
        int l = t.W, r = -1, a = t.H, b = -1, n = 0;
        for (int v = 0; v < t.H; v++) for (int u = 2; u < t.W; u++) if (At(px, w, t.X + u, t.Y + v) == Sel && At(px, w, t.X + u - 1, t.Y + v) == Sel && At(px, w, t.X + u - 2, t.Y + v) == Sel) { n++; l = Math.Min(l, u - 2); r = Math.Max(r, u); a = Math.Min(a, v); b = Math.Max(b, v); }
        if (n < 150 || r - l > 60 || b - a > 60) return; while (l > 0 && At(px, w, t.X + l - 1, t.Y + a + 1) != Back) l--; while (r < t.W - 1 && At(px, w, t.X + r + 1, t.Y + a + 1) != Back) r++;
        while (a > 0 && At(px, w, t.X + l + 3, t.Y + a - 1) != Back) a--; while (b < t.H - 1 && At(px, w, t.X + l + 3, t.Y + b + 1) != Back) b++;
        for (int v = a; v <= b; v++) for (int u = l; u <= r; u++)
        {
            uint c = At(px, w, t.X + u, t.Y + v); if (v == a || v == b || u == l || u == r) t.Pic[v * t.W + u] = 0x6EA4FF; else if (c == Sel) t.Pic[v * t.W + u] = 0x2F559B; else t.Pic[v * t.W + u] = c;
        }
    }

    static PicTile Make(uint* px, int w, int x, int y, int tw, int th)
    {
        PicTile t = new PicTile(); t.X = x; t.Y = y; t.W = tw; t.H = th; t.Pic = new uint[tw * th]; bool[] hole = new bool[tw * th];
        // Pale spots inside of a picture belong to it. Where the background itself shines through, they do not.
        int[] stack = new int[tw * th]; bool[] seen = new bool[tw * th];
        for (int i0 = 0; i0 < tw * th; i0++)
        {
            if (seen[i0] || !Pale(At(px, w, x + i0 % tw, y + i0 / tw))) continue;
            int n = 0, clear = 0, k = 0; bool outside = false; stack[n++] = i0; seen[i0] = true;
            while (k < n)
            {
                int i = stack[k++], u = i % tw, v = i / tw; if (At(px, w, x + u, y + v) == Back) clear++; if (u == 0 || v == 0 || u == tw - 1 || v == th - 1) { outside = true; }
                for (int d = 0; d < 4; d++)
                {
                    int p = u + (d == 0 ? 1 : d == 1 ? -1 : 0), q = v + (d == 2 ? 1 : d == 3 ? -1 : 0); if (p < 0 || q < 0 || p >= tw || q >= th) continue;
                    int j = q * tw + p; if (!seen[j] && Pale(At(px, w, x + p, y + q))) { seen[j] = true; stack[n++] = j; }
                }
            }
            int l0 = tw, l1 = 0, m0 = th, m1 = 0; if (exact && n < 200) for (k = 0; k < n; k++) { l0 = Math.Min(l0, stack[k] % tw); l1 = Math.Max(l1, stack[k] % tw); m0 = Math.Min(m0, stack[k] / tw); m1 = Math.Max(m1, stack[k] / tw); }
            if (!outside && (n <= 2 || exact && l1 >= l0 && l1 - l0 < 4 && m1 - m0 > 9 || n <= 14 && clear * 2 < n)) for (k = 0; k < n; k++) hole[stack[k]] = true;
        }
        for (int v = 0; v < th; v++) for (int u = 0; u < tw; u++)
        {
            uint c = At(px, w, x + u, y + v); int i = v * tw + u; if (Pale(c) && !hole[i]) { t.Pic[i] = Navy; continue; }
            bool edge = u > 0 && Open(px, w, x + u - 1, y + v, hole, i - 1) || u < tw - 1 && Open(px, w, x + u + 1, y + v, hole, i + 1) || v > 0 && Open(px, w, x + u, y + v - 1, hole, i - tw) || v < th - 1 && Open(px, w, x + u, y + v + 1, hole, i + tw);
            if (!edge) { t.Pic[i] = c; continue; }
            // A soft edge is mixed with the light background: take that part out again.
            int r = (int)(c >> 16), g = (int)(c >> 8 & 255), b = (int)(c & 255), far = Math.Max(Math.Abs(r - 0xF0), Math.Max(Math.Abs(g - 0xF0), Math.Abs(b - 0xF0))), m = Math.Min(256, far * 5 / 2);
            t.Pic[i] = (uint)((0x1D * (256 - m) + r * m) >> 8) << 16 | (uint)((0x24 * (256 - m) + g * m) >> 8) << 8 | (uint)((0x3A * (256 - m) + b * m) >> 8);
        }
        return t;
    }
    static bool Open(uint* px, int w, int x, int y, bool[] hole, int i) { return Pale(At(px, w, x, y)) && !hole[i]; }
    static bool exact; // the pictures of "Graphics" have hard edges
    static bool Pale(uint c) { return exact ? c == Back : Math.Min(c >> 16, Math.Min(c >> 8 & 255, c & 255)) >= 0xEA && Math.Max(c >> 16, Math.Max(c >> 8 & 255, c & 255)) <= 0xF2; }
}
