// Recolors a picture: text, lines and panels become dark-theme colors,
// icons and color samples keep their original colors.
using System;
using System.Collections.Generic;
using System.Drawing;

unsafe class Recolorer
{
    public static volatile bool NewIcons = true;
    public const int Pad = 56;          // context around a block, larger than any icon
    public uint Simple(uint c) { return Dark(c); }
    const int BigSide = 48;             // a one-color area longer than this is background
    const int MaxIcon = 72;
    readonly uint[] tone = new uint[256]; // panel brightness -> dark theme color

    // Side of a small icon on the monitor of the window: 16 at 100 %, 20 at 125 %, 24 at 150 %, 28 at 175 %, 32 at 200 %.
    public int Sz = 20; IconGroup grp = IconGroup.For(20);
    public void Scale(int small) { if (small != Sz) { Sz = small; grp = IconGroup.For(small); } }
    int Z(int v) { return (v * Sz + 10) / 20; } // a distance measured at 125 %, on this scale
    // Work buffers, one Recolorer per thread.
    bool[] solid, house; int[] dist, lab, par, minx, miny, maxx, maxy, area, stack; uint[] px, col; byte[] fg, keep, core, seen, kind; uint[] bg, res;

    public Recolorer()
    {
        // The navy palette of the TIA Portal view, spread a little for contrast.
        int[] v = { 0, 110, 130, 178, 204, 225, 234, 240, 255 };
        uint[] t = { 0x7482AC, 0x7482AC, 0x65729A, 0x465179, 0x303A58, 0x2A3350, 0x202740, 0x1D243A, 0x161A28 };
        for (int k = 0; k + 1 < v.Length; k++)
            for (int x = v[k]; x <= v[k + 1]; x++) tone[x] = Mix(t[k], t[k + 1], x - v[k], v[k + 1] - v[k]);
    }

    static uint Mix(uint a, uint b, int k, int n)
    {
        int r = (int)(a >> 16), g = (int)(a >> 8 & 255), c = (int)(a & 255);
        return Rgb(r + ((int)(b >> 16) - r) * k / n, g + ((int)(b >> 8 & 255) - g) * k / n, c + ((int)(b & 255) - c) * k / n);
    }

    static int Luma(uint c) { return (int)((77 * (c >> 16 & 255) + 150 * (c >> 8 & 255) + 29 * (c & 255)) >> 8); }

    static int Chroma(int r, int g, int b) { return Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b)); }

    static int Chroma(uint c) { return Chroma((int)(c >> 16 & 255), (int)(c >> 8 & 255), (int)(c & 255)); }

    int Find(int i) { while (par[i] != i) { par[i] = par[par[i]]; i = par[i]; } return i; }

    void Ensure(int n)
    {
        if (lab != null && lab.Length >= n) return;
        solid = new bool[n]; house = new bool[n]; dist = new int[n]; lab = new int[n]; par = new int[n]; minx = new int[n]; miny = new int[n]; maxx = new int[n]; maxy = new int[n]; area = new int[n]; stack = new int[n];
        px = new uint[n]; col = new uint[n]; fg = new byte[n]; keep = new byte[n]; core = new byte[n]; seen = new byte[n]; kind = new byte[n]; bg = new uint[n]; res = new uint[n];
    }

    // Recolors the block x0..x1, y0..y1 of a w*h picture.
    public void Block(uint* src, uint* dst, int w, int h, int x0, int y0, int x1, int y1, Shot[] photos, PicTile[] tiles)
    {
        int ax = Math.Max(0, x0 - Pad), ay = Math.Max(0, y0 - Pad), bx = Math.Min(w, x1 + Pad), by = Math.Min(h, y1 + Pad);
        // Photos and tiles are found in the whole window: blocks with them are not remembered.
        foreach (PicTile t in tiles) if (t.X < bx && t.X + t.W > ax && t.Y < by && t.Y + t.H > ay) { Make(src, dst, w, h, x0, y0, x1, y1, photos, tiles); return; }
        foreach (Shot s in photos) if (s.X < bx && s.X + PhotoData.W > ax && s.Y < by && s.Y + PhotoData.H > ay) { Make(src, dst, w, h, x0, y0, x1, y1, photos, tiles); return; }
        bool icons = NewIcons; MemoKey k = Memo.Key(src, w, ax, ay, bx, by, x0, y0, x1, y1); if (!icons) k.Shape = ~k.Shape; k.Shape ^= Sz << 24; // the same pixels on another scale can hold other icons
        if (Memo.Get(k, dst, w, x0, y0, x1, y1)) return;
        Make(src, dst, w, h, x0, y0, x1, y1, photos, tiles); if (NewIcons == icons) Memo.Put(k, dst, w, x0, y0, x1, y1);
    }

    static uint Over(uint a, uint b)
    {
        uint n = 255 - (a >> 24); return ((a >> 16 & 255) + (b >> 16 & 255) * n / 255) << 16 | ((a >> 8 & 255) + (b >> 8 & 255) * n / 255) << 8 | (a & 255) + (b & 255) * n / 255;
    }

    void Make(uint* src, uint* dst, int w, int h, int x0, int y0, int x1, int y1, Shot[] photos, PicTile[] tiles)
    {
        int ax = Math.Max(0, x0 - Pad), ay = Math.Max(0, y0 - Pad), bx = Math.Min(w, x1 + Pad), by = Math.Min(h, y1 + Pad);
        int aw = bx - ax, ah = by - ay, n = aw * ah;
        Ensure(n);
        for (int y = 0; y < ah; y++) { uint* s = src + (long)(ay + y) * w + ax; int o = y * aw; for (int x = 0; x < aw; x++) px[o + x] = s[x] & 0xFFFFFF; }
        Array.Clear(keep, 0, n); Array.Clear(seen, 0, n);

        foreach (PicTile t in tiles) if (t.Pic == null) Field(t, ax, ay, aw, ah);
        Undim(aw, ah); Corner(aw, ah);
        Colors(n);
        Regions(aw, ah);
        Backgrounds(aw, ah);
        lit.Clear(); Hovers(aw, ah);
        Devices(aw, ah); DeskPicture(aw, ah);
        Samples(aw, ah);
        figures.Clear(); Pressed(aw, ah); Touched(aw, ah); Icons(aw, ah);
        Titles(aw, ah);
        Buttons(aw, ah);
        heads.Clear();
        if (NewIcons) { bool at125 = Sz == 20; // the passes that read fixed shapes know them only at 125 %
            if (at125) Ports(aw, ah); Swap(aw, ah); if (at125) SwapFigures(aw, ah); SwapLit(aw, ah); if (at125) CutRows(aw, ah); if (at125) { StatusIcons(aw, ah); DarkChecks(aw, ah); Steps(aw, ah); ActiveStepButtons(aw, ah); InfoButton(aw, ah); SignButtons(aw, ah); } }
        BlackCells(aw, ah); DefaultButton(aw, ah); Selections(aw, ah); Symbols(aw, ah); Dotted(aw, ah); OrangeBars(aw, ah); Badges(aw, ah); Slanted(aw, ah); CalmBars(aw, ah); Signals(aw, ah); FocusFrame(aw, ah); FrameGaps(aw, ah); OrangeFrames(aw, ah); Wire(aw, ah);

        foreach (PicTile t in tiles) if (t.Pic == null) Tint(t, ax, ay, aw, ah); else
            for (int y = Math.Max(y0, t.Y); y < Math.Min(y1, t.Y + t.H); y++)
                for (int x = Math.Max(x0, t.X); x < Math.Min(x1, t.X + t.W); x++) { int i = (y - ay) * aw + x - ax; keep[i] = New; uint q = t.Pic[(y - t.Y) * t.W + x - t.X]; res[i] = t.Soft ? Over(q, Dark(t.Ground)) : q; }
        for (int k = 0; k < photos.Length; k++) // after all other passes: a photo is never changed
            for (int y = Math.Max(y0, photos[k].Y); y < Math.Min(y1, photos[k].Y + PhotoData.H); y++)
                for (int x = Math.Max(x0, photos[k].X); x < Math.Min(x1, photos[k].X + PhotoData.W); x++) { int i = (y - ay) * aw + x - ax; keep[i] = New; res[i] = Photos.Color(photos[k].Kind, px[i]); }

        for (int y = y0; y < y1; y++)
        {
            uint* d = dst + (long)y * w; int o = (y - ay) * aw - ax;
            uint lastIn = 0xFF000000, lastBack = 0, lastOut = 0;
            for (int x = x0; x < x1; x++)
            {
                int i = o + x; uint c = px[i];
                if (c == Selected && keep[i] != 0 && (keep[i] != New || res[i] == c)) { d[x] = Dark(c); continue; } // the narrow end of a selected row
                if (keep[i] != 0) { d[x] = keep[i] == 1 ? c : keep[i] == 2 ? 0x7C818Cu : res[i]; continue; }
                if (dist[i] == Marked) { d[x] = c; continue; }
                int k = kind[lab[i]]; uint b = bg[i];
                if (k == Panel) { d[x] = c == 0xFFFFFF && Cells(i, x - ax, y - ay, aw, ah) ? GridLine : Dark(c); continue; }
                if (k == Line && Native(c) && Chroma(c) > 20 && maxx[lab[i]] - minx[lab[i]] >= 60 && maxy[lab[i]] - miny[lab[i]] >= 2) { d[x] = c; continue; } // a dark gap between panels
                if (k == Line) { d[x] = Grid(i, x - ax, y - ay, aw, ah) ? (Luma(c) < Luma(b) && Luma(b) - Luma(c) < 36 ? Dark(c) : GridLine) : LineColor(c, b); continue; }
                uint l = x > ax ? px[i - 1] : c, r = x < bx - 1 ? px[i + 1] : c;
                bool flat = c == l && c == r;
                if (flat && c == lastIn && b == lastBack) { d[x] = lastOut; continue; }
                uint q; int yc = Luma(c), rg = lab[i];
                if (yc >= 190 && c != 0xFFFFFF && Chroma(c) < 34 && maxy[rg] - miny[rg] <= 2 && Smooth(i, x - ax, y - ay, aw, ah, yc)) { d[x] = Dark(c); continue; } // a slanting gradient
                if (Luma(b) < 190 && yc >= 170 && yc < 250 && Chroma(c) < 30 && Strip(i, x - ax, aw)) { d[x] = Dark(c); continue; } // a column header beside a dark bar
                if (Native(b)) { uint u = Around(i, x - ax, aw, b); if (u != None) b = u; }
                if (yc >= 200 && Chroma(c) < 30 && Native(b) && (maxx[rg] - minx[rg] >= 20 || !Inside(i, x - ax, aw, b))) { d[x] = Dark(c); continue; } // a light strip beside a dark bar
                if (Chroma(c) < 60 && (yc > Luma(b) + 2 ? Luma(b) < 190 && !Native(b) && (solid[rg] && c != 0xFFFFFF || !Inside(i, x - ax, aw, b, true)) : yc >= 110 && maxx[rg] - minx[rg] >= 9 && !Native(b))) q = Dark(c); // a nested light area or button
                else q = Convert(c, l, r, flat, b);
                d[x] = q; if (flat && yc < 110) { lastIn = c; lastBack = b; lastOut = q; }
            }
        }
        DrawHeads(dst, w, ax, ay, aw, ah, x0, y0, x1, y1);
    }

    const uint Bar = 0x1C1C1C;          // black of the title bars of TIA windows

    static uint BarTone(int v) { return Mix(0x161B2B, 0x2F3A5E, Math.Min(Math.Max(v - 28, 0), 120), 120); }

    // Between the frame of its window and the panels TIA leaves one column unpainted: pieces of the desktop
    // or of an old picture stay there. The column gets the color of the frame.
    void FrameGaps(int w, int h)
    {
        if (!hasBar) return;
        uint t = BarTone(28);
        for (int y = 0; y < h; y++) for (int x = 2, i = y * w + 2; x < w - 2; x++, i++)
        {
            if (px[i] != Bar) continue;
            if (y > 1 && y < h - 4 && px[i - w] == 0xFFFFFF && px[i - 2 * w] == 0xFFFFFF && px[i + 2 * w] == 0x8E8E8E && px[i + 3 * w] == 0x848484) { keep[i + w] = New; res[i + w] = BarTone(0x71); } // the same in the row under the top of the frame
            for (int s = -1; s <= 1; s += 2)
            {
                if (!FrameAt(i, s)) continue; int g = i - s; if (px[g] == Bar || px[g] == 0xFFFFFF && px[g - s] == 0xFFFFFF) continue;
                if (!(y >= 8 && FrameAt(i - 4 * w, s) && FrameAt(i - 8 * w, s) || y < h - 8 && FrameAt(i + 4 * w, s) && FrameAt(i + 8 * w, s))) continue;
                keep[g] = New; res[g] = t;
            }
        }
    }
    bool FrameAt(int i, int s) { return px[i] == Bar && px[i + s] == 0xFFFFFF && px[i + 2 * s] == 0xFFFFFF; }

    // Title bars are grey over black. Both parts become one quiet navy, letters and buttons on them stay light.
    void Titles(int w, int h)
    {
        if (hasBar) for (int y = 9; y < h; y++)
            for (int x = 0, i = y * w; x < w; x++, i++)
            {
                if (px[i] != Bar || (px[i - w] != 0x5B5B5B && px[i - w] != 0x555555)) continue;
                int x0 = x, x1 = x;
                for (int k = x + 1; k < w && k - x1 < 90; k++) if (px[y * w + k] == Bar && px[(y - 1) * w + k] == px[i - w]) x1 = k;
                int top = y - 1; while (top > 0 && y - top < 12 && px[top * w + x] != Bar) top--;
                int end = y; while (end + 1 < h && end - y < 24 && RowHas(w, end + 1, x0, x1, Bar)) end++;
                if (x1 - x0 < 12) { x = x1; i = y * w + x; continue; }
                // Buttons at the right end can hide the last columns.
                while (x0 > 0 && px[top * w + x0 - 1] == Bar) x0--;
                while (x1 < w - 1 && px[top * w + x1 + 1] == Bar) x1++;
                for (int v = top; v <= end; v++)
                {
                    int g = v >= y ? 28 : (int)(px[v * w + x] & 255); uint t = BarTone(g);
                    for (int u = x0; u <= x1; u++)
                    {
                        int j = v * w + u; uint c = px[j]; if (seen[j] == 4) continue;
                        keep[j] = New; seen[j] = 4;
                        res[j] = Rgb(Over((int)(c >> 16), g, (int)(t >> 16)), Over((int)(c >> 8 & 255), g, (int)(t >> 8 & 255)), Over((int)(c & 255), g, (int)(t & 255)));
                    }
                }
                x = x1; i = y * w + x;
            }
        // Long black separators (trace editor) are lines, not text.
        if (hasBlack) for (int y = 1; y < h - 1; y++)
            for (int x = 0, i = y * w; x < w; x++, i++)
            {
                if (px[i] != 0 || !Page(px[i - w]) || px[i - w] != px[i + w]) continue;
                int e = x; while (e + 1 < w && px[y * w + e + 1] == 0 && px[(y - 1) * w + e + 1] == px[i - w] && px[(y + 1) * w + e + 1] == px[i - w]) e++;
                if (e - x >= (x == 0 || e == w - 1 ? 16 : 100)) for (int u = x; u <= e; u++) { keep[y * w + u] = New; res[y * w + u] = 0x4D5A82; }
                x = e; i = y * w + e;
            }
        // The frame of a window: black and grey rows at the bottom, white lines around.
        for (int y = 0; y < h; y++)
            for (int x = 0, i = y * w; x < w; x++, i++)
            {
                uint c = px[i]; if ((c != 0xFFFFFF && (c >> 8 & 255) > 0x90) || seen[i] == 4 || keep[i] == 1) continue;
                int r = lab[i]; if (maxx[r] - minx[r] < 45 && maxy[r] - miny[r] < 45) continue;
                if (c == Bar) { if (maxy[r] - miny[r] < 12 || maxx[r] - minx[r] < 3 || kind[r] == Line || Thin(i, x, y, w, h)) { keep[i] = New; res[i] = BarTone(28); } }
                else if (c == 0xFFFFFF) { if (kind[r] == Line && NextToBar(i, x, y, w, h)) { keep[i] = New; res[i] = 0x2F3A5E; } }
                else if (Chroma(c) == 0 && (c & 255) >= 0x55 && miny[r] == maxy[r] && y > 0 && y < h - 1 && Chroma(px[i - w]) == 0 && Chroma(px[i + w]) == 0 && px[i + w] < c && px[i - w] > c && (c & 255) - (px[i + w] & 255) < 80 && (px[i - w] & 255) - (c & 255) < 70)
                { keep[i] = New; res[i] = BarTone((int)(c & 255)); }
            }
    }

    static bool Page(uint c) { return Chroma(c) == 0 && Luma(c) > 190 && Luma(c) < 240; }

    const uint Marker = 0x2F559B, FocusLine = 0x5574B8; // selected item, keyboard focus

    static bool SelBlue(uint c) { return c == 0x3366D3 || c == 0x0078D4; }

    // The white lines of a symbol cut its fill into pieces: pieces of one color close to each other belong together.
    readonly Dictionary<Rectangle, uint> symColors = new Dictionary<Rectangle, uint>();
    List<Rectangle> Joined()
    {
        symColors.Clear(); List<Rectangle> all = new List<Rectangle>();
        for (int pass = 0; pass < 2; pass++)
        {
            uint s = pass == 0 ? 0x3366D3u : Unfocused; List<Rectangle> l = new List<Rectangle>();
            for (int r = 0; r < count && l.Count < 200; r++) if (par[r] == r && col[r] == s && area[r] >= 12 && maxx[r] - minx[r] >= 3 && maxy[r] - miny[r] >= 3) l.Add(Rectangle.FromLTRB(minx[r], miny[r], maxx[r] + 1, maxy[r] + 1));
            for (int i = 0; i < l.Count; i++) for (int k = i + 1; k < l.Count; k++)
                if (l[i].Left <= l[k].Right + 4 && l[k].Left <= l[i].Right + 4 && l[i].Top <= l[k].Bottom + 4 && l[k].Top <= l[i].Bottom + 4) { l[i] = Rectangle.Union(l[i], l[k]); l.RemoveAt(k); i = -1; break; }
            foreach (Rectangle q in l) if (!symColors.ContainsKey(q)) { symColors[q] = s; all.Add(q); }
        }
        return all;
    }
    static bool FocusDot(uint c) { return c == 0x808080 || c == 0x2D354D; }

    // A selected symbol of a network (contact, coil, box): white lines on a calm fill, quieter when another part has the focus.
    void Symbols(int w, int h)
    {
        foreach (Rectangle a in Joined())
        {
            uint s; int x0 = a.Left, x1 = a.Right - 1, y0 = a.Top, y1 = a.Bottom - 1, bw = a.Width, bh = a.Height; s = symColors[a]; if (bw < 12 || bh < 12 || bw > 600 || bh > 400) continue;
            if (x0 > 3 && y0 > 3 && x1 < w - 4 && y1 < h - 4) for (int k = 0; k < 2; k++) { if (FocusDot(px[y0 * w + x0 - 1]) || FocusDot(px[(y0 + 1) * w + x0 - 1])) x0--; if (FocusDot(px[y0 * w + x1 + 1]) || FocusDot(px[(y0 + 1) * w + x1 + 1])) x1++; if (FocusDot(px[(y0 - 1) * w + x0 + 4]) || FocusDot(px[(y0 - 1) * w + x0 + 5])) y0--; if (FocusDot(px[(y1 + 1) * w + x0 + 4]) || FocusDot(px[(y1 + 1) * w + x0 + 5])) y1++; }
            bw = x1 - x0 + 1; bh = y1 - y0 + 1;
            // It stands on the white page of the network, and the lines of the symbol are white.
            if (x0 < 2 || y0 < 2 || x1 > w - 3 || y1 > h - 3 || px[(y0 - 2) * w + x0 + 1] != 0xFFFFFF || px[(y1 + 2) * w + x0 + 1] != 0xFFFFFF || px[(y0 + 1) * w + x0 - 2] != 0xFFFFFF) continue;
            uint m = s == Unfocused ? 0x46527Au : Marker; int white = 0, other = 0, fill = 0; bool[] own = new bool[bw * bh];
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                uint c = px[y * w + x]; if (c == s) fill++; if (c == s || FocusDot(c)) { own[(y - y0) * bw + x - x0] = true; continue; }
                if (c == 0xFFFFFF) white++;
                int lo = int.MaxValue, hi = int.MinValue; // the share of white in each channel
                for (int k = 0; k <= 16; k += 8) { int p = (int)(s >> k & 255), v = (int)(c >> k & 255), q = (v - p) * 100 / (255 - p); lo = Math.Min(lo, q); hi = Math.Max(hi, q); }
                if (lo >= -3 && hi - lo <= 12) own[(y - y0) * bw + x - x0] = true; else other++;
            }
            if (white < 8 || other * 8 > bw * bh || fill * 8 < bw * bh) continue; // a thin frame around a cell is not a filled symbol
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                if (!own[(y - y0) * bw + x - x0]) continue; int i = y * w + x; uint c = px[i]; keep[i] = New; if (FocusDot(c)) { res[i] = m; continue; }
                res[i] = Rgb(Between((int)(c >> 16), (int)(s >> 16), (int)(m >> 16)), Between((int)(c >> 8 & 255), (int)(s >> 8 & 255), (int)(m >> 8 & 255)), Between((int)(c & 255), (int)(s & 255), (int)(m & 255)));
            }
        }
    }

    // Selected items: a soft fill with round corners instead of a hard blue box with a dotted frame. Letters stay white.
    void Selections(int w, int h)
    {
        for (int r = 0; r < count; r++)
        {
            if (par[r] != r || !SelBlue(col[r])) continue;
            uint s = col[r]; int x0 = minx[r], x1 = maxx[r], y0 = miny[r], y1 = maxy[r], bw = x1 - x0 + 1, bh = y1 - y0 + 1;
            if (bw < 14 || bh < 12 || bh > 90 || area[r] * 100 < bw * bh * 45) continue;
            int letters = 0; for (int y = y0 + 1; y < y1; y++) for (int x = x0 + 1; x < x1; x++) if (Luma(px[y * w + x]) > 190) letters++;
            bool part = (x0 == 0 || x1 == w - 1) && bw >= 40 && bh <= 32; // the text is in the next block
            bool grey = letters < 6 && bw >= 60 && bh <= 32; // an entry of a menu that cannot be used now
            if (letters < 6 && !part && !grey) continue;
            if (y0 > 0 && Dots(w, x0, y0 - 1, bw, 1)) y0--; if (y1 < h - 1 && Dots(w, x0, y1 + 1, bw, 1)) y1++;
            if (x0 > 0 && Dots(w, x0 - 1, y0 + 1, bh - 2, w)) x0--; if (x1 < w - 1 && Dots(w, x1 + 1, y0 + 1, bh - 2, w)) x1++;
            int sr = (int)(s >> 16), sg = (int)(s >> 8 & 255), sb = (int)(s & 255), mr = (int)(Marker >> 16), mg = (int)(Marker >> 8 & 255), mb = (int)(Marker & 255);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                int i = y * w + x; uint c = px[i]; bool edge = x == x0 || x == x1 || y == y0 || y == y1;
                if (keep[i] == New) { if (res[i] == s || Sq(res[i], s) < 30 || edge && res[i] == FocusLine) res[i] = Marker; continue; }
                if (keep[i] == 1 && !edge && !SelBlue(c) && c != 0xFFFFFF && Chroma(c) > 60 && Luma(c) < 150) continue; // part of a picture
                keep[i] = New;
                if (edge) { res[i] = Marker; continue; }
                if (grey) { int off = Math.Max(Math.Abs((int)(c >> 16) - sr), Math.Abs((int)(c & 255) - sb)); res[i] = Mix(Marker, 0x93A6D6, Math.Min(off, 90), 90); continue; }
                res[i] = Rgb(Between((int)(c >> 16), sr, mr), Between((int)(c >> 8 & 255), sg, mg), Between((int)(c & 255), sb, mb));
            }
            if (bw >= 40 && bh <= 32 && Chooser(w, h, x0, y0, x1, y1, s)) continue;
            // The grid lines above and below stay even.
            for (int y = y0 - 1; y <= y1 + 1; y += y1 - y0 + 2)
            {
                if (y < 0 || y >= h) continue;
                int n = 0; for (int x = x0; x <= x1; x++) if (px[y * w + x] == 0xFFFFFF) n++;
                if (n == x1 - x0 + 1) for (int x = x0; x <= x1; x++) { keep[y * w + x] = New; res[y * w + x] = GridLine; }
            }
            // Round corners show the panel behind.
            for (int k = 0; k < 4; k++)
            {
                int cx = k % 2 == 0 ? x0 : x1, cy = k < 2 ? y0 : y1, ox = k % 2 == 0 ? cx - 1 : cx + 1, oy = k < 2 ? cy - 1 : cy + 1; if (ox < 0 || oy < 0 || ox >= w || oy >= h) continue;
                uint b = px[cy * w + ox]; if (b == 0xFFFFFF) b = px[oy * w + cx]; if (Luma(b) < 150 || Chroma(b) > 60) continue; uint d = Dark(b);
                int ix = k % 2 == 0 ? 1 : -1, iy = k < 2 ? 1 : -1; res[cy * w + cx] = d; res[cy * w + cx + ix] = Mix(d, Marker, 1, 2); res[(cy + iy) * w + cx] = Mix(d, Marker, 1, 2);
            }
        }
    }

    // A chosen dropdown field: its arrow button and the frame around it.
    bool Chooser(int w, int h, int x0, int y0, int x1, int y1, uint s)
    {
        int row = y1 - 4, a = -1, b = -1;
        for (int x = x0 + 20; x < Math.Min(w - 12, x1 + 4) && a < 0; x++)
        {
            if (!Pale(px[row * w + x]) || Pale(px[row * w + x - 1])) continue;
            int n = x; while (n < w && Pale(px[row * w + n])) n++;
            if (n - x >= 12 && n - x <= 26 && n < w) { a = x; b = n - 1; }
        }
        int t = y0, e = y1;
        if (a >= 0)
        {
            int black = 0; for (int y = y0; y <= y1; y++) for (int x = a + 2; x < b - 1; x++) if (Luma(px[y * w + x]) < 60) black++;
            if (black < 10 || black > 60) a = -1;
        }
        if (a >= 0)
            for (int y = t; y <= e; y++) for (int x = a; x <= b; x++)
            {
                int i = y * w + x; uint c = px[i]; if (c == s) continue;
                keep[i] = New; res[i] = Luma(c) < 110 ? 0xFFFFFF : Dark(Chroma(c) < 14 ? c : 0xE1E1E1);
            }
        // Without the focus the field has a thin line of its own blue.
        int last = a >= 0 ? Math.Max(b, x1) : x1;
        for (int y = y0; y <= y1; y++)
        {
            int n = 0; for (int x = x0; x <= x1; x++) if (px[y * w + x] == 0xFFFFFF) n++;
            if (n * 2 > (x1 - x0 + 1)) for (int x = x0; x <= last; x++) if (px[y * w + x] == 0xFFFFFF) { keep[y * w + x] = New; res[y * w + x] = Marker; }
        }
        for (int k = 1; k <= 2 && y1 + k < h; k++) if (px[(y1 + k) * w + x0 + 30 - (x0 + 30 < w ? 0 : 30)] == s)
            for (int y = y1 + 1; y <= y1 + k; y++) for (int x = x0; x <= Math.Min(w - 1, last + 1); x++) if (px[y * w + x] == s || px[y * w + x] == 0xFFFFFF) { keep[y * w + x] = New; res[y * w + x] = Marker; }
        if (last + 1 < w) for (int y = y0; y <= y1; y++) if (px[y * w + last + 1] == s) { keep[y * w + last + 1] = New; res[y * w + last + 1] = Marker; }
        // Around the field: a blue line and dots that show the focus.
        if (y0 < 3 || y1 > h - 4 || x0 + 24 >= w) return a >= 0;
        int blue = 0, dots = 0;
        for (int x = x0 + 4; x < x0 + 24; x++) { if (Bluish(px[(y0 - 1) * w + x])) blue++; uint c = px[(y0 - 2) * w + x]; if (Chroma(c) < 12 && Luma(c) < 130) dots++; }
        if (blue < 18 || dots < 5) return a >= 0;
        int xe = a >= 0 ? b : x1; uint panel = px[(y0 - 3) * w + x0 + 8];
        for (int y = y0 - 2; y <= y1 + 2; y++) for (int x = Math.Max(0, x0 - 2); x <= Math.Min(w - 1, xe + 2); x++)
        {
            if (y >= y0 && y <= y1 && x >= x0 && x <= x1 || a >= 0 && x >= a && x <= b && y >= y0 && y <= y1) continue;
            int i = y * w + x; uint c = px[i];
            if (Bluish(c)) { keep[i] = New; res[i] = Marker; } else if (Chroma(c) < 12 && Luma(c) < 130) { keep[i] = New; res[i] = Dark(panel); }
        }
        return true;
    }
    static bool Pale(uint c) { return Chroma(c) < 14 && Luma(c) > 150; }
    static bool Bluish(uint c) { return (int)(c & 255) - (int)(c >> 16) > 30 && Luma(c) < 190; }

    static int Between(int c, int from, int to) { return from >= 255 ? to : c <= from ? to * c / Math.Max(1, from) : to + (c - from) * (255 - to) / (255 - from); }

    // A dotted frame lies directly outside of the blue area.
    bool Dots(int w, int x, int y, int n, int step)
    {
        int ok = 0; for (int k = 0; k < n; k++) { uint c = px[y * w + x + k * step]; if (c == 0x2D354D || c == 0xFF872B) ok += 2; else if (c == 0xFFFFFF || SelBlue(c)) ok++; else return false; }
        return ok > n + n / 4;
    }

    // One side of a focus frame is an even area. Letters have edges on both sides.
    bool Plain(int i, int side, int step, int len)
    {
        if (side == 0) return false; uint c = px[i + side + step]; int bad = 0;
        for (int k = 0; k < len; k++) if (px[i + side + k * step] != c && ++bad > len / 12 + 1) return false;
        return true;
    }

    static bool Dot(uint c) { return c == 0x0F0F0F || c == 0x000000 || c == 0x8A8A8A || c == 0x8495BF || c == 0x3366D3 || c == 0x2D354D || c == HeaderDot; }
    const uint HeaderDot = 0x585858; // focus frame on the header of a palette: the header behind it has a gradient
    // The sides of such a frame start at its upper line. Letters of a vertical word do not.
    bool Joined(int w, int h, int i)
    {
        for (int y = -2; y <= 1; y++) for (int x = -4; x <= 4; x++) { int j = i + y * w + x; if (j >= 0 && j < w * h && keep[j] == New && res[j] == FocusLine) return true; }
        return false;
    }
    bool OnGreen(int i) { if (keep[i] != New) return false; int r = (int)(res[i] >> 16 & 255), g = (int)(res[i] >> 8 & 255), b = (int)(res[i] & 255); return g > r + 30 && g > b + 20; } // on the default button

    // Dotted focus frames become quiet solid lines.
    // An empty icon comes out as a black square (layers of an HMI screen): show the panel instead.
    void BlackCells(int w, int h)
    {
        for (int r = 0; r < count; r++)
        {
            if (par[r] != r || col[r] != 0) continue; int x0 = minx[r], x1 = maxx[r], y0 = miny[r], y1 = maxy[r], bw = x1 - x0 + 1, bh = y1 - y0 + 1;
            if (bw != bh || bw < 16 || bw > 24 || area[r] != bw * bh || x0 == 0 || y0 == 0 || x1 >= w - 1 || y1 >= h - 1) continue;
            uint b = px[y0 * w + x1 + 1]; if (Luma(b) < 225 || Chroma(b) > 4 || b == 0xFFFFFF) continue; bool ok = true;
            for (int k = 0; k < bw && ok; k++) ok = px[(y0 - 1) * w + x0 + k] == b && px[(y1 + 1) * w + x0 + k] == b && px[(y0 + k) * w + x1 + 1] == b;
            if (ok) for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { keep[y * w + x] = New; res[y * w + x] = Dark(b); }
        }
    }

    // The dots are the ends of letters: most of them go on in the next line.
    bool Stems(int i, int step, int len, int side, uint a)
    {
        if (side == 0) return false; int n = 0, on = 0;
        for (int k = 2; k < len - 2; k++) if (px[i + k * step] == a) { n++; if (px[i + k * step + side] == a) on++; }
        return on * 5 > n || on > 1;
    }

    void Dotted(int w, int h)
    {
        bool[] dots = new bool[w]; bool any = false; for (int y = 0, i = 0; y < h; y++) for (int x = 0; x < w; x++, i++) { uint a = px[i]; if ((a & 0xFF00) <= 0x9500 && Dot(a)) any = dots[x] = true; }
        if (!any) return;
        for (int d = 0; d < 2; d++)
        {
            int step = d == 0 ? 1 : w, n = d == 0 ? w : h, m = d == 0 ? h : w, min = d == 0 ? 20 : 12;
            for (int v = 0; v < m; v++)
            {
                if (d == 1 && !dots[v]) continue;
                for (int u = 0; u < n - min; u++)
                {
                    int i = d == 0 ? v * w + u : u * w + v; uint a = px[i]; if ((a & 0xFF00) > 0x9500) continue; if (keep[i] == New && res[i] == Marker || !Dot(a)) continue;
                    uint b = None; int last = u, turns = 0, run = 1;
                    for (int k = u + 1; k < n; k++)
                    {
                        uint c = px[i + (k - u) * step]; if (c != a && b == None) b = c;
                        if (a == HeaderDot && c != a) b = c;
                        if (c != a && c != b) break;
                        if (c == px[i + (k - u - 1) * step] || a == HeaderDot && c != a && px[i + (k - u - 1) * step] != a) { if (++run > 3) break; } else { run = 1; turns++; }
                        if (c == a) last = k;
                    }
                    int len = last - u + 1;
                    if (len >= min && turns * 5 >= len * 2 && !Stems(i, step, len, d == 0 ? (v < m - 1 ? w : 0) : (v < m - 1 ? 1 : 0), a) && !Stems(i, step, len, d == 0 ? (v > 0 ? -w : 0) : (v > 0 ? -1 : 0), a) && b != None && (a == HeaderDot ? !OnGreen(i) && (d == 0 || Joined(w, h, i)) : Luma(b) >= 170) && (a == HeaderDot || Plain(i, v > 0 ? (d == 0 ? -w : -1) : 0, step, len) || Plain(i, v < m - 1 ? (d == 0 ? w : 1) : 0, step, len))) {
                        for (int k = 0; k < len; k++) { int j = i + k * step; if (keep[j] == New && (res[j] == Marker || k < 2 || k >= len - 2)) continue; keep[j] = New; res[j] = FocusLine; }
                        if (a == HeaderDot && d == 0 && v < m - 10 && px[i + w + 4] == 0x34ABE3) // a selected tile: its upper edge is almost white and belongs to the blue area
                            for (int s = 2; s < 8; s++) for (int k = 1; k < len - 1; k++) { int j = i + s * w + k; if (px[j] == px[i + s * w + 4] && Luma(px[j]) >= 244) { keep[j] = New; res[j] = 0x34629E; } }
                        if (a == HeaderDot)
                            for (int s = d == 0 ? -w : -1, z = 0; z < 2; s = -s, z++) // the thin frame outside of it
                            {
                                if (v == 0 || v == m - 1 || px[i + s + 2 * step] != 0x8A8A8A || !Plain(i, s, step, len)) continue;
                                for (int k = 0; k < len; k++) { keep[i + s + k * step] = New; res[i + s + k * step] = 0x606D95; }
                            }
                        // The grid line beside the frame stays even.
                        if (d == 0 && a != HeaderDot) for (int s = -w; s <= w; s += 2 * w)
                            if (v + s / w >= 0 && v + s / w < h && px[i + s + 1] == 0xFFFFFF && Plain(i, s, 1, len))
                                for (int k = 0; k < len; k++) if (px[i + s + k] == 0xFFFFFF) { keep[i + s + k] = New; res[i + s + k] = GridLine; }
                    }
                    u = Math.Max(u, last);
                }
            }
        }
    }

    // The default button of a dialog is green. It becomes a calm green with white letters.
    void DefaultButton(int w, int h)
    {
        for (int y = 0; y < h - 8; y++)
            for (int x = 0; x < w; x++)
            {
                if (px[y * w + x] != 0x8A8A8A || !Green(px[(y + 1) * w + x])) continue;
                int e = x; while (e + 1 < w && px[y * w + e + 1] == 0x8A8A8A && Green(px[(y + 1) * w + e + 1])) e++;
                if (e - x < 24) { x = e; continue; }
                if (x > 0 && px[(y + 1) * w + x - 1] == 0xFFFFFF) { x = e; continue; } // a green color sample in a white field
                int b = y + 1; while (b < h && b - y < 40 && px[b * w + (x + e) / 2] != 0x8A8A8A) b++;
                for (int v = y + 1; v < b; v++)
                {
                    uint p = px[v * w + x + 3]; int yp = Math.Max(1, Luma(p)); uint t = Mix(0x2F8F63, 0x22704D, v - y, b - y);
                    for (int u = x; u <= e; u++)
                    {
                        int i = v * w + u, l = Luma(px[i]), a = l >= yp - 6 || v < y + 4 || v > b - 4 || u < x + 4 || u > e - 4 ? 0 : Math.Min(255, (yp - l) * 255 / yp);
                        keep[i] = New; res[i] = v == y + 1 ? 0x4DB384u : Mix(t, 0xFFFFFF, a, 255);
                    }
                }
                x = e;
            }
    }
    static bool Green(uint c) { int r = (int)(c >> 16), g = (int)(c >> 8 & 255), b = (int)(c & 255); return g > r + 40 && g > b + 40; }

    // The information switch of the security editor is dark already.
    // The small square buttons with a check mark and a cross at the bottom of lists: calm green for OK, navy for Cancel.
    void SignButtons(int w, int h)
    {
        if (!hasLine) return;
        for (int y = 0; y < h - 24; y++)
            for (int x = 1; x < w - 23; x++)
            {
                int i = y * w + x; if (px[i] != 0x8A8A8A || px[i - 1] == 0x8A8A8A || px[i + w] == 0x8A8A8A || px[i + w - 1] != 0x8A8A8A || px[i + 24 * w] != 0x8A8A8A || px[i + 12 * w - 1] != 0x8A8A8A || px[i + 12 * w + 23] != 0x8A8A8A) continue;
                bool line = px[i + 23] != 0x8A8A8A; for (int k = 0; k < 23 && line; k++) line = px[i + k] == 0x8A8A8A && px[i + 24 * w + k] == 0x8A8A8A; if (!line) continue;
                int green = 0, blue = 0, other = 0;
                for (int v = 1; v < 24; v++) for (int u = 0; u < 23; u++)
                {
                    uint c = px[i + v * w + u]; int r = (int)(c >> 16), g = (int)(c >> 8 & 255), b = (int)(c & 255);
                    if (g > r + 60 && g > b + 40) green++; else if (b > r + 90 && b > g + 90) blue++; else if (r > g + 50 || r > b + 50) other++;
                }
                if (other > 4 || !(green >= 30 && blue == 0 || blue >= 30 && green == 0)) continue;
                uint[] art; string name = green > 0 ? "btncheck" : "btncross"; lock (large) if (!large.TryGetValue(name, out art)) large[name] = art = IconSet.Get(name, false, 20);
                for (int v = 0; v < 25; v++) for (int u = -1; u < 24; u++)
                {
                    int j = i + v * w + u; if ((u < 0 || u > 22) && (v == 0 || v == 24)) continue;
                    bool rim = v == 0 || v == 24 || u < 0 || u > 22; uint t = green > 0 ? (rim ? 0x4DB384u : Mix(0x2F8F63, 0x22704D, v, 24)) : (rim ? 0x7A8BC4u : Mix(0x3A4674, 0x2A3458, v, 24)), c = 0;
                    if (u >= 1 && v >= 2 && u < 21 && v < 22) c = art[(v - 2) * 20 + u - 1]; int a = 255 - (int)(c >> 24);
                    keep[j] = New; res[j] = Rgb((int)(c >> 16 & 255) + (int)(t >> 16) * a / 255, (int)(c >> 8 & 255) + (int)(t >> 8 & 255) * a / 255, (int)(c & 255) + (int)(t & 255) * a / 255);
                }
            }
    }
    // TIA never paints a short column at the lower right corner of its dialogs: there is anything in it.
    // It gets what lies left of it.
    void Corner(int w, int h)
    {
        for (int y = 1; y < h - 8; y++) for (int x = 1, i = y * w + 1; x < w - 1; x++, i++)
        {
            if (px[i + 1] != Bar || px[i - w] != 0xB2B2B2 || px[i] == 0xB2B2B2 || !Ramp(px[i - 1], 0x8D)) continue;
            if (!Ramp(px[i + w - 1], 0x7F) || !Ramp(px[i + 2 * w - 1], 0x71) || !Ramp(px[i + 3 * w - 1], 0x62) || px[i + 4 * w - 1] != Bar) continue;
            for (int k = 0; k < 16 && y + k < h && px[i + k * w + 1] == Bar && (k < 4 || px[i + k * w - 1] == Bar); k++) px[i + k * w] = px[i + k * w - 1];
        }
    }
    static bool Ramp(uint c, int g) { int d = (int)(c & 255) - g; return Chroma(c) == 0 && d >= -2 && d <= 2; }
    // The line between the PC and the CPU in "Go online" and "Download": one color, also where it touches the picture.
    void Wire(int w, int h)
    {
        for (int y = 0; y < h; y++) for (int x = 1, i = y * w + 1; x < w - 5; x++, i++)
        {
            if (px[i] != 0x808080 || px[i - 1] != 0xCCCCCC || px[i + 4] != 0xCCCCCC || (y > 0 && px[i - w] == 0x808080 && px[i - w - 1] == 0xCCCCCC)) continue;
            int n = 0; while (y + n < h && WireRow(i + n * w)) n++;
            if (n < (y == 0 || y + n == h ? 8 : 30)) continue;
            for (int k = 0; k < n; k++) for (int u = 0; u < 4; u++) { keep[i + k * w + u] = New; res[i + k * w + u] = 0x6E7AA6; }
        }
    }
    bool WireRow(int i) { return px[i] == 0x808080 && px[i + 1] == 0x808080 && px[i + 2] == 0x808080 && px[i + 3] == 0x808080 && (px[i - 1] == 0xCCCCCC || px[i - 1] == 0xFF9E00) && px[i + 4] == px[i - 1]; }
    // The orange field behind a connected CPU: inside it becomes a normal panel, so that text and check box look as everywhere.
    void Field(PicTile t, int ax, int ay, int w, int h)
    {
        int x0 = Math.Max(0, t.X + 4 - ax), x1 = Math.Min(w, t.X + t.W - 4 - ax), y0 = Math.Max(0, t.Y + 4 - ay), y1 = Math.Min(h, t.Y + t.H - 4 - ay);
        for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
        {
            uint c = px[y * w + x]; int r = (int)(c >> 16), g = (int)(c >> 8 & 255), b = (int)(c & 255); if (b > 12 || g > 160) continue;
            int cr = r * 0xCC / 255, cg = Math.Min(0xCC, g * 0xCC / 0x9E); px[y * w + x] = Rgb(cr, cg, cg);
        }
    }
    void Tint(PicTile t, int ax, int ay, int w, int h)
    {
        int x0 = Math.Max(0, t.X + 4 - ax), x1 = Math.Min(w, t.X + t.W - 4 - ax), y0 = Math.Max(0, t.Y + 4 - ay), y1 = Math.Min(h, t.Y + t.H - 4 - ay);
        for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) { int i = y * w + x; if (px[i] == 0xCCCCCC) { keep[i] = New; res[i] = 0x4A4046; } }
        // Dotted focus frame around the text: a thin solid one, as everywhere.
        int l0 = w, r0 = -1, o0 = h, u0 = -1, dots = 0;
        for (int y = Math.Max(y0, t.Y + t.H - 80 - ay); y < y1; y++) for (int x = Math.Max(x0, t.X + 33 - ax); x < x1; x++) { uint c = px[y * w + x]; if ((int)(c & 255) - (int)(c >> 16) < 50 || (c & 255) < 150) continue; dots++; l0 = Math.Min(l0, x); r0 = Math.Max(r0, x); o0 = Math.Min(o0, y); u0 = Math.Max(u0, y); }
        if (dots > 40 && u0 - o0 > 15) for (int y = o0; y <= u0; y++) for (int x = l0; x <= r0; x++) if (y == o0 || y == u0 || x == l0 || x == r0) { keep[y * w + x] = New; res[y * w + x] = FocusLine; }
        // The check box is drawn new: its old soft edges are mixed with orange.
        int bx = t.X + 14 - ax, by = t.Y + t.H - 57 - ay; if (bx < 0 || by < 0 || bx + 20 > w || by + 20 > h) return;
        int dark = 0, blue = 0; for (int v = 0; v < 20; v++) for (int u = 0; u < 20; u++) { uint c = px[(by + v) * w + bx + u]; if (c != 0xCCCCCC) dark++; if ((int)(c & 255) - (int)(c >> 16) > 90 && Luma(c) < 110) blue++; }
        if (dark < 200) return; KnownIcon.Load(); string name = blue >= 14 ? "checkon" : "checkoff"; KnownIcon k = grp.List.Find(delegate(KnownIcon o) { return o.Name == name && o.S == Sz; }); if (k == null) return;
        for (int v = 0; v < 20; v++) for (int u = 0; u < 20; u++)
        {
            int i = (by + v) * w + bx + u; uint a = k.Art[v * 20 + u], q = 255 - (a >> 24); keep[i] = New;
            res[i] = Rgb((int)((a >> 16 & 255) + 0x4A * q / 255), (int)((a >> 8 & 255) + 0x40 * q / 255), (int)((a & 255) + 0x46 * q / 255));
        }
    }
    // The steps in the side panel of a wizard are balls of 20 pixels on the dark panel: done, current and still to come.
    void Steps(int w, int h)
    {
        if (!hasStep) return;
        for (int y = 0; y < h - 20; y++) for (int x = 1; x < w - 20; x++)
        {
            // The upper edge of the ball: light in the middle, the panel in the corners.
            int i = y * w + x; uint e = px[i + 9]; if (e != px[i + 10]) continue;
            string name = e == 0xF6F6F7 ? "step" : e == 0x8E92A6 && px[i + w + 9] == 0x52566D ? "steptodo" : null; if (name == null) continue;
            uint under = px[i + 1]; if (Luma(under) > 80 || px[i + 18] != under || px[i + 19 * w + 1] != under || px[i + 19 * w + 18] != under || px[i + 19 * w + 9] != px[i + 19 * w + 10]) continue;
            if (name == "step") { uint m = px[i + 2 * w + 9]; if (m == 0xC1C1C1) name = "stepdone"; else if (m == 0x8895CA) name = "stepnow"; else continue; }
            KnownIcon.Load(); uint[] art; lock (large) if (!large.TryGetValue(name, out art)) large[name] = art = IconSet.Get(name, false, 20); if (art == null) continue;
            for (int v = 0; v < 20; v++) for (int u = 0; u < 20; u++)
            {
                int j = i + v * w + u; if (u == 0 && px[j] == px[i + 10 * w] && px[j] == px[i + 5 * w]) continue; // the focus frame
                uint a = art[v * 20 + u], q = 255 - (a >> 24); keep[j] = New;
                res[j] = Rgb((int)((a >> 16 & 255) + (under >> 16 & 255) * q / 255), (int)((a >> 8 & 255) + (under >> 8 & 255) * q / 255), (int)((a & 255) + (under & 255) * q / 255));
            }
            x += 19;
        }
    }
    // Check boxes on the dark side panel of a wizard: the panel keeps its color, the box is drawn new.
    void DarkChecks(int w, int h)
    {
        for (int y = 2; y < h - 19; y++) for (int x = 4; x < w - 18; x++)
        {
            int i = y * w + x; uint c = px[i]; if ((c & 0xFF00) > 0x9900 || (c & 0xFF00) < 0x4800) continue; int l = Luma(c);
            if (l < 96 || l > 128 || Chroma(c) > 24 || px[i + 8] != c || px[i - w * 2] != px[i - w * 2 + 8] || Luma(px[i - w * 2]) > 80) continue;
            int n = 1; while (n < 14 && px[i + n] == c) n++; if (n < 9 || n > 13) continue;
            uint under = px[i - w * 2]; bool box = true;
            // The same panel on all four sides, and a gray frame at the left, right and bottom.
            int[] out1 = { i + 7 * w - 6, i + 7 * w + n + 4, i + 17 * w + 5 };
            foreach (int j in out1) if (j >= w * h || j < 0 || px[j] != under) box = false;
            for (int v = 4; v < 12 && box; v += 3) { uint a = px[i + v * w - 2], b = px[i + v * w + n + 1]; if (Chroma(a) > 70 || Chroma(b) > 70 || Math.Abs(Luma(a) - Luma(under)) < 40 || Math.Abs(Luma(b) - Luma(under)) < 40) box = false; }
            if (!box) continue;
            int dark = 0; for (int v = 3; v < 13; v++) for (int u = 0; u < n; u++) if (Luma(px[i + v * w + u]) < 100) dark++;
            KnownIcon.Load(); string name = dark >= 10 ? "checkon" : "checkoff"; KnownIcon k = grp.List.Find(delegate(KnownIcon o) { return o.Name == name && o.S == Sz; }); if (k == null) return;
            int bx = x + n / 2 - 10, by = y + 8 - 10; if (bx < 0 || by < 0 || bx + 20 > w || by + 20 > h) continue;
            for (int v = 0; v < 20; v++) for (int u = 0; u < 20; u++)
            {
                int j = (by + v) * w + bx + u; uint a = k.Art[v * 20 + u], q = 255 - (a >> 24); keep[j] = New;
                res[j] = Rgb((int)((a >> 16 & 255) + (under >> 16 & 255) * q / 255), (int)((a >> 8 & 255) + (under >> 8 & 255) * q / 255), (int)((a & 255) + (under & 255) * q / 255));
            }
            x += 16;
        }
    }
    // The status bar is dark, but its icons stand on white squares of 16x16.
    static uint[] statusPc;
    void StatusIcons(int w, int h)
    {
        if (!hasBar) return;
        for (int y = 1; y < h - 17; y++)
            for (int x = 1; x < w - 17; x++)
            {
                if (px[y * w + x] == 0xDDE4FD && px[y * w + x - 1] == 0x1C1C1C && px[y * w + x - w] == 0x1C1C1C && px[y * w + x + 3] == 0x1C1C1C) // the moving white bar of the progress indicator
                    for (int v = 0; v < 12; v++) for (int u = 0; u < 3; u++) { int j = (y + v) * w + x + u; keep[j] = New; res[j] = px[j]; }
                int i = y * w + x; if (px[i] != 0xFFFFFF || px[i - 1] != 0x1C1C1C || px[i - w] != 0x1C1C1C) continue;
                bool ok = true;
                for (int k = 0; k < 16 && ok; k++) ok = px[i - w + k] == 0x1C1C1C && px[i + 16 * w + k] == 0x1C1C1C && px[i - 1 + k * w] == 0x1C1C1C && px[i + 16 + k * w] == 0x1C1C1C;
                if (!ok || px[i + 15 * w + 15] != 0xFFFFFF) continue;
                uint f = px[i + w + 2]; bool pc = px[i + 12 * w + 3] == 0x18CE3B && px[i + 4 * w + 5] == 0x2FC3CD; int glow = pc ? Math.Max(0, 255 - (int)(f >> 16)) : 0; // its screen pulses between white and green
                if (pc && statusPc == null) statusPc = IconSet.Get("pc", false, 16);
                bool[] back = new bool[256]; for (int k = 0; k < 256; k++) back[k] = px[i + (k >> 4) * w + (k & 15)] == 0xFFFFFF && ((k & 15) == 0 || (k & 15) == 15 || k < 16 || k >= 240);
                for (int pass = 0; pass < 8; pass++) for (int k = 17; k < 239; k++) if (!back[k] && px[i + (k >> 4) * w + (k & 15)] == 0xFFFFFF && (back[k - 1] || back[k + 1] || back[k - 16] || back[k + 16])) back[k] = true;
                for (int k = 0; k < 256; k++)
                {
                    int j = i + (k >> 4) * w + (k & 15); keep[j] = New; if (!pc) { res[j] = back[k] ? 0x1C1C1Cu : px[j]; continue; }
                    uint c = statusPc[k]; int a = 255 - (int)(c >> 24); if (a == 0 && (c & 255) > 0xF0) c = 0xFF000000 | Mix(c & 0xFFFFFF, 0x5FE39A, glow, 330);
                    res[j] = Rgb((int)(c >> 16 & 255) + 0x1C * a / 255, (int)(c >> 8 & 255) + 0x1C * a / 255, (int)(c & 255) + 0x1C * a / 255);
                }
            }
    }
    void InfoButton(int w, int h)
    {
        if (!hasEdge) return;
        for (int y = 1; y < h - 26; y++)
            for (int x = 1; x < w - 31; x++)
            {
                int i = y * w + x; if (px[i] != 0x1B2030 || px[i + w + 1] != 0x2D354D || px[i - 1] != 0xCCCCCC || px[i - w] != 0xCCCCCC) continue;
                int e = x; while (e < w && px[y * w + e] == 0x1B2030) e++; int bw = e - x; if (bw < 26 || bw > 40) continue;
                int bh = 1; while (y + bh < h && bh < 34 && px[i + bh * w] == 0x1B2030) bh++; if (bh < 22 || bh > 32) continue;
                KnownIcon art = null; foreach (KnownIcon k in grp.List) if (k.Name == "infomsg" && k.S == Sz) { art = k; break; }
                int ax = (bw - 20) / 2, ay = (bh - 20) / 2;
                for (int v = 0; v < bh; v++) for (int u = 0; u < bw; u++)
                {
                    int j = i + v * w + u; uint t = v == 0 || u == 0 || v == bh - 1 || u == bw - 1 ? FocusLine : 0x202A48u, c = 0;
                    if (art != null && u >= ax && v >= ay && u < ax + 20 && v < ay + 20) c = art.Art[(v - ay) * 20 + u - ax]; int a = 255 - (int)(c >> 24);
                    keep[j] = New; res[j] = Rgb((int)(c >> 16 & 255) + (int)(t >> 16) * a / 255, (int)(c >> 8 & 255) + (int)(t >> 8 & 255) * a / 255, (int)(c & 255) + (int)(t & 255) * a / 255);
                }
            }
    }

    // Status badges in the device view stand in a white frame on a colored bar: the bar goes on behind the new badge.
    void Badges(int w, int h)
    {
        for (int y = 2; y < h - 22; y++)
            for (int x = 2, i = y * w + x; x < w - 22; x++, i++)
            {
                if (px[i] != 0xFFFFFF || px[i + 1] != 0xFFFFFF || px[i - 1] == 0xFFFFFF || px[i - w] != px[i - 1] || Luma(px[i - 1]) > 200 || px[i - 1] != px[i - w - 1]) continue;
                bool ok = true; for (int k = 0; k < 19 && ok; k++) ok = px[i + k] == 0xFFFFFF && px[i + k * w] == 0xFFFFFF && px[i - w + k] == px[i - 1];
                uint m = px[i + 2 * w + 2]; int mg = (int)(m >> 8 & 255); bool stop = mg > 150 && (int)(m >> 16) > 230 && (m & 255) < 90; if (!ok || !stop && (mg < 120 || mg < (int)(m >> 16) + 60)) continue;
                if (SelBlue(px[i - 1]) || Luma(px[i + 3 * w + 16]) > 190 || Luma(px[i + 16 * w + 3]) > 190 || Luma(px[i + 16 * w + 16]) > 190) continue; // a smaller picture in a white field
                bool run = m == 0x00D246 || px[i + 2 * w + 9] == m; KnownIcon art = null; foreach (KnownIcon k in grp.List) if (k.Name == (stop ? "cpustop" : run ? "cpurun" : "modok") && k.S == Sz) { art = k; break; }
                if (art == null) continue; uint d = Dark(px[i - 1]);
                for (int v = -1; v < 22; v++) for (int u = -1; u < 22; u++) { int j = i + v * w + u; if (px[j] == px[i - 1]) { keep[j] = New; res[j] = d; } }
                for (int v = 0; v < 21; v++) for (int u = 0; u < 21; u++)
                {
                    int j = i + v * w + u; if (SelBlue(px[j]) || px[j] == Unfocused) continue; uint c = u < 20 && v < 20 ? art.Art[v * 20 + u] : 0; int a = 255 - (int)(c >> 24); keep[j] = New;
                    res[j] = Rgb((int)(c >> 16 & 255) + (int)(d >> 16) * a / 255, (int)(c >> 8 & 255) + (int)(d >> 8 & 255) * a / 255, (int)(c & 255) + (int)(d & 255) * a / 255);
                }
                // The frame of the selected device on the right and the line under the bar stay whole.
                for (int v = -1; v < 22; v++) for (int u = 19; u < 25; u++) { int j = i + v * w + u; if (x + u < w && (SelBlue(px[j]) || px[j] == Unfocused)) { keep[j] = New; res[j] = px[j] == Unfocused ? px[j] : x + u + 1 < w && SelBlue(px[j + 1]) ? 0x68AAFFu : 0x87B7FFu; } }
                for (int v = 20; v < 24 && y + v < h; v++) for (int u = -1; u < 22; u++) { int j = i + v * w + u; if (px[j] == 0xFFFFFF) { keep[j] = New; res[j] = GridLine; } }
            }
    }

    // A selected device name stands at 45 degrees: white letters on blue, the corners belong to the page.
    void Slanted(int w, int h)
    {
        for (int r = 0; r < count; r++)
        {
            if (par[r] != r || !SelBlue(col[r]) && col[r] != Unfocused) continue;
            int x0 = minx[r], x1 = maxx[r], y0 = miny[r], y1 = maxy[r], bw = x1 - x0 + 1, bh = y1 - y0 + 1;
            if (bw < 24 || bh < 24 || bw > 260 || Math.Abs(bw - bh) > 4 || area[r] * 100 > bw * bh * 75) continue;
            if (px[y0 * w + x0] == col[r] || px[y0 * w + x1] == col[r] || px[y1 * w + x0] == col[r] || px[y1 * w + x1] == col[r]) continue; uint mark = col[r] == Unfocused ? 0x46527Au : Marker;
            x0 = Math.Max(0, x0 - 1); x1 = Math.Min(w - 1, x1 + 1); y0 = Math.Max(0, y0 - 1); y1 = Math.Min(h - 1, y1 + 1); bw = x1 - x0 + 1; bh = y1 - y0 + 1;
            uint s = col[r], page = px[y0 * w + x0]; if (page != px[y1 * w + x1] || Luma(page) < 190) continue;
            // The page around: everything that the corners reach without crossing the blue.
            bool[] outer = new bool[bw * bh]; Stack<int> t = new Stack<int>(); t.Push(0); t.Push(bw - 1); t.Push(bw * (bh - 1)); t.Push(bw * bh - 1);
            while (t.Count > 0)
            {
                int p = t.Pop(); if (outer[p]) continue; int u = p % bw, v = p / bw; uint c = px[(y0 + v) * w + x0 + u]; if (c == s) continue; outer[p] = true;
                if (c != page) continue; // the soft edge ends the search
                if (u > 0) t.Push(p - 1); if (u < bw - 1) t.Push(p + 1); if (v > 0) t.Push(p - bw); if (v < bh - 1) t.Push(p + bw);
            }
            uint dark = Dark(page); int sr = (int)(s >> 16), pr = (int)(page >> 16);
            for (int p = 0; p < bw * bh; p++)
            {
                int i = (y0 + p / bw) * w + x0 + p % bw; keep[i] = New; uint c = px[i];
                if (outer[p]) { res[i] = Mix(mark, dark, Math.Max(0, Math.Min((int)(c >> 16) - sr, pr - sr)), pr - sr); continue; }
                if (s == Unfocused) { res[i] = Mix(mark, 0xFFFFFF, Math.Max(0, Luma(s) - Luma(c)), Luma(s)); continue; } // its letters are black
                res[i] = Rgb(Between((int)(c >> 16), sr, (int)(mark >> 16)), Between((int)(c >> 8 & 255), (int)(s >> 8 & 255), (int)(mark >> 8 & 255)), Between((int)(c & 255), (int)(s & 255), (int)(mark & 255)));
            }
        }
    }

    // Plain green, blue and cyan of the memory bars and the cycle time diagram are calmer on a dark page.
    static bool Teal(uint c) { int r = (int)(c >> 16), g = (int)(c >> 8 & 255), b = (int)(c & 255); return r < 40 && g > 110 && g < 170 && Math.Abs(g - b) < 14; }
    static uint Tone(uint s) { return s == 0xFFBB03 ? 0x9A6200u : s == 0x00FF00 ? 0x1E7F4Bu : s == 0xFF0000 ? 0xB23A42u : 0x3B7BEAu; }

    // Pure green, red and blue areas of the GRAPH and CEM editors show a running program. They become
    // calm tones with white letters. Only shapes that belong to these editors: color samples stay.
    void Signals(int w, int h)
    {
        for (int r = 0; r < count; r++)
        {
            uint s = col[r]; if (par[r] != r) continue;
            int x0 = minx[r], x1 = maxx[r], y0 = miny[r], y1 = maxy[r], bw = x1 - x0 + 1, bh = y1 - y0 + 1; if (bw < 5 || bh < 14) continue;
            int m = (y0 + y1) / 2 * w;
            if (s == 0xC3CDD7) // a step selected in the overview: white letters in a dotted black frame
            {
                if (bw < 40 || bw > 200 || bh < 18 || bh > 70 || x0 < 3 || x1 > w - 4 || !Dotty(x0, y0 - 1, x1, w, h)) continue; bool letters = false;
                for (int y = y0 + 1; y < y1; y++) for (int x = x0 + 4; x < x1 - 3; x++) if (px[y * w + x] == 0xFFFFFF) letters = true;
                if (letters) for (int y = y0 + 1; y < y1; y++) for (int x = x0 + 1; x < x1; x++) { int i = y * w + x; if (px[i] == 0) continue; keep[i] = New; res[i] = Mix(Marker, 0xFFFFFF, Math.Max(0, (int)(px[i] >> 16) - 0xC3), 0x3C); }
                continue;
            }
            if (s == 0x5F73FC && !(bw > 34 && bh > 34 && area[r] < bw * bh / 2)) s = 0x0000FF; if (s == 0x5FF27D) s = 0x00FF00; // under a selected or hovered cell
            if (s == 0x00B900 || s == 0x5FCF7D || (s == 0x5ACA5C || s == 0x8CD8AB) && bw > 34 && bh > 34 || (s == 0x0000FF || s == 0x5F73FC || s == 0x5A5AF7 || s == 0x8CA0F8) && bw > 34 && bw < 44 && bh > 34 && bh < 44 && area[r] < bw * bh / 2) { Ring(r, x0, y0, bw, bh, w, h); continue; }
            if (s != 0x00FF00 && s != 0xFF0000 && s != 0x0000FF) continue;
            if (area[r] == bw * bh)
            {
                // The mark of the whole sequence, and the bars beside the causes and below the effects.
                bool mark = s != 0x0000FF && bw < 12 && bh < 40 && x1 + 1 < w && px[m + x1 + 1] == 0xF0F0F0;
                bool bar = bw > 12 && bw < 30 && bh > 40 && x1 + 1 < w && px[m + x1 + 1] == 0x8A8A8A || bh > 12 && bh < 30 && bw > 50 && y1 + 1 < h && px[(y1 + 1) * w + (x0 + x1) / 2] == 0x8A8A8A;
                if (mark || bar) for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { keep[y * w + x] = New; res[y * w + x] = s == 0x00FF00 ? 0x2FB868u : s == 0xFF0000 ? 0xE0525Au : 0x3B7BEAu; }
                continue;
            }
        }
        Veiled(w, h);         ActiveSteps(w, h);
    }

    // Step over, step into, step out: only their grey form could be recorded. TIA makes it from the colored
    // one by brightness, so an active button is found by the same sample points after the same conversion.
    static readonly string[] stepShapes =
    {
        "stepover 10 1 AAAACwAABAHFBwFACQEACgGEDQGEEAGEBQJTCALHCwKEDgKEEQLHEgIAAwM/BgPMDAPHDwPHBASyDQSEEASEAQUAAgVlDAUADgWEEQXHAwaRCgYADwbHBAfbCAcADQeEEAeEEwcAAghlBQhADgiEEQjHAwlTBglADwnHBApkBwpACgqEDQqEEAqEAAsABQtACAtACwuEDguEEQvHBgxACQzHDAzHDwzHBw3HEg0ABQ5AEA4AAw8ABg/HDg8AARAADBAAChEACBIAExIABhMAERMA",
        "stepinto 10 1 AAAACwAABAFaBwFMCQEACgGEDQGEEAGEAgKvBQKPCALJCwKEDgKEEQLHEgIAAwOKBgNADAPHDwPHBATXBwRADQSEEASEAQUAAgVWCAVADAUADgWEEQXHAwZYBgZCCQZACgYADwbHBAdfBwdACgfHDQeEEAeEEwcABQjQCAhADgiEEQjHBAkABglACQnHDwnHAgoABwrHCgqEDQqEEAqEAAsACwuEDguEEQvHCQwADAzHDwzHBw0AEg0ABQ4AEA4AAw8ADg8AARAADBAAChEACBIAExIABhMAERMA",
        "stepout 10 1 AAAACwAACQEACgGEDQGEEAGEBwIACwKEDgKEEQLHEgIABQMADAPHDwPHBARaBwRMCgRMDQSEEASEAQUAAgWvBQWPCAWRCwXJDAUADgWEEQXHAwaKBgbbCQbdDwbHBAfXCAcADQeEEAeEEwcAAghJBQhADgiEEQjHAwmCBglADwnHBApZBwpACgqEDQqEEAqEAAsABQtGCAtACwuEDguEEQvHBgxACQzHDAzHDwzHBw3HEg0ABQ5AEA4AAw8ABg/HDg8AARAADBAAChEACBIAExIABhMAERMA"
    };
    sealed class StepShape { public int Ax, Ay; public byte[] P; public uint[] Art; }
    static readonly StepShape[] steps = LoadSteps();
    static StepShape[] LoadSteps()
    {
        StepShape[] l = new StepShape[stepShapes.Length];
        for (int k = 0; k < l.Length; k++) { string[] f = stepShapes[k].Split(' '); l[k] = new StepShape { Ax = int.Parse(f[1]), Ay = int.Parse(f[2]), P = System.Convert.FromBase64String(f[3]), Art = IconSet.Get(f[0], false) }; }
        return l;
    }
    void ActiveStepButtons(int w, int h)
    {
        for (int y = 2; y < h - 21; y++) for (int x = 11, i = y * w + 11; x < w - 11; x++, i++)
        {
            uint c = px[i]; if (c == px[i - 1] || c != px[i + 1] || c != px[i + 6] || c == px[i + 7] || c != px[i + 3] || keep[i] == New) continue;
            int l = Luma(c); if (l < 50 || l > 130) continue;
            foreach (StepShape s in steps)
            {
                if (y < s.Ay + 2 || y - s.Ay + 20 > h || x < s.Ax + 1) continue; int o = i - s.Ay * w - s.Ax, bad = 0, n = s.P.Length / 3;
                for (int k = 0; k < s.P.Length && bad * 12 <= n; k += 3)
                {
                    int v = Luma(px[o + s.P[k + 1] * w + s.P[k]]), g = s.P[k + 2];
                    if (g == 0 ? v < 222 : Math.Abs(64 + v * 76 / 100 - g) > 24) bad++;
                }
                if (bad * 12 > n) continue;
                for (int v = 0; v < 20; v++)
                {
                    int q = o + (v - 2) * w; uint b = Dark(px[q]);
                    for (int u = 0; u < 20; u++)
                    {
                        uint a = s.Art[v * 20 + u]; int r = 255 - (int)(a >> 24); keep[q + u] = New;
                        res[q + u] = Rgb((int)(a >> 16 & 255) + (int)(b >> 16 & 255) * r / 255, (int)(a >> 8 & 255) + (int)(b >> 8 & 255) * r / 255, (int)(a & 255) + (int)(b & 255) * r / 255);
                    }
                }
                break;
            }
        }
    }

    // The thin green frame around the list that has the focus: one color along its whole length.
    void FocusFrame(int w, int h)
    {
        const uint G = 0x198C0A;
        for (int i = 0; i < w * h; i++)
        {
            if (px[i] != G) continue; int x = i % w, y = i / w;
            bool flat = (x > 0 && px[i - 1] == G) || (x < w - 1 && px[i + 1] == G), tall = (y > 0 && px[i - w] == G) || (y < h - 1 && px[i + w] == G);
            if (!flat && !tall) continue; int n = 1, s = flat ? 1 : w;
            for (int k = i - s; k >= 0 && n < 24 && px[k] == G && (s == w || k / w == y); k -= s) n++;
            for (int k = i + s; k < w * h && n < 24 && px[k] == G && (s == w || k / w == y); k += s) n++;
            if (n >= 24) { keep[i] = New; res[i] = 0x2F9E5E; }
        }
    }

    // GRAPH lays a light blue veil over the small button under the mouse: one even tile, its sign light.
    void Veiled(int w, int h)
    {
        const uint V = 0xDEF2FC;
        for (int y = 0; y < h; y++) for (int x = 1, i = y * w + 1; x < w - 8; x++, i++)
        {
            if (px[i] != V || keep[i] == New || px[i - 1] == V || px[i + 7] != V) continue;
            int x0 = x, y0 = y, x1 = x, y1 = y;
            while (x1 - x0 < 38 && x0 > 0 && Veil(px[y * w + x0 - 1])) x0--; while (x1 - x0 < 38 && x1 < w - 1 && Veil(px[y * w + x1 + 1])) x1++; if (x1 - x0 < 15 || x1 - x0 > 36) continue;
            while (y1 - y0 < 38 && y0 > 0 && Veil(px[(y0 - 1) * w + x])) y0--; while (y1 - y0 < 38 && y1 < h - 1 && Veil(px[(y1 + 1) * w + x])) y1++; if (y1 - y0 < 15 || y1 - y0 > 36) continue;
            bool ok = true; int ink = 0; for (int v = y0; v <= y1 && ok; v++) for (int u = x0; u <= x1; u++) { uint c = px[v * w + u]; if (!Veil(c)) { ok = false; break; } if (Luma(c) < 220) ink++; }
            if (!ok || ink < 16) continue;
            uint t = Dark(V), o = Dark(px[Math.Max(0, y0 - 2) * w + Math.Max(0, x0 - 3)]);
            for (int v = y0; v <= y1; v++) for (int u = x0; u <= x1; u++)
            {
                int j = v * w + u, a = v < y0 + 3 || v > y1 - 3 || u < x0 + 2 || u > x1 - 2 ? 0 : Math.Max(0, Math.Min(255, (232 - Luma(px[j])) * 2)); keep[j] = New;
                res[j] = (u == x0 || u == x1) && (v == y0 || v == y1) ? Mix(t, o, 128, 255) : Mix(t, 0xFFFFFF, a, 255);
            }
        }
    }
    // White, grey and dark blue below the veil: always a little more blue than red.
    static bool Veil(uint c) { int r = (int)(c >> 16), g = (int)(c >> 8 & 255), b = (int)(c & 255); return r >= 88 && g - r >= 12 && b - r >= 20 && b >= g; }

    // Active steps: full rectangles of pure green, red or yellow. A line of the sequence can be joined to
    // them, so they are found by their top left corner, not as a region.
    void ActiveSteps(int w, int h)
    {
        List<Rectangle> l = null;
        for (int y = 0; y < h - 4; y++) for (int x = 0, i = y * w; x < w - 8; x++, i++)
        {
            uint s = px[i]; if (s != 0x00FF00 && s != 0xFF0000 && s != 0xFFBB03 || x > 0 && px[i - 1] == s || y > 0 && px[i - w] == s || px[i + 1] != s || px[i + w] != s) continue;
            int bw = 1, bh = 0; while (x + bw < w && px[i + bw] == s) bw++;
            int b2 = 1; while (x + b2 < w && px[i + 2 * w + b2] == s) b2++; if (b2 > bw) bw = b2; // a line can end in the first row
            if (bw < 8 || bw > 400) continue;
            // The height: the lowest full row. The edge of a block can cut a letter, so try some columns.
            for (int k = 0; k < bw; k += k < 12 ? 3 : 9)
            {
                if (px[i + k] != s) continue; int n = 1; while (y + n < h && px[i + n * w + k] == s) n++; if (n <= bh || n > 160) continue;
                int low = 0; for (int q = 0; q < bw; q++) if (px[i + (n - 1) * w + q] == s) low++; if (low * 10 > bw * 6) bh = n; // the shadow of the table button covers a part of the row
            }
            if (bh < 5) continue;
            int b3 = 0; while (x + b3 < w && px[i + (bh - 1) * w + b3] == s) b3++; if (b3 > bw) bw = b3; // the table button stands in the upper right corner
            int edge = 0; for (int k = 0; k < bh; k++) if (px[i + k * w + bw - 1] == s) edge++; // a splitter can cut through a letter
            if (edge * 2 <= bh && b3 != bw) continue;
            if (l == null) l = new List<Rectangle>(); l.Add(new Rectangle(x, y, bw, bh)); if (l.Count > 200) return;
        }
        if (l == null) return;
        foreach (Rectangle a in l)
        {
            // A condition symbol of a step that is hardly in view.
            if (a.Width > 23 && a.Width < 41 && a.Height > 9 && a.Height < 19)
            {
                int my = (a.Y + a.Height / 2) * w, ink = 0; bool step = false;
                for (int x = a.X; x < a.Right; x++) if (Luma(px[my + x]) < 60) ink++;
                for (int x = a.Right + 1; x < Math.Min(w, a.Right + 12); x++) if (px[my + x] == px[a.Y * w + a.X]) step = true;
                if (ink > 5 && step) { Calm(px[a.Y * w + a.X], a.X, a.Y, a.Right - 1, a.Bottom - 1, w); continue; }
            }
            if (a.Width < 14 || a.Height < 14) continue; uint s = px[a.Y * w + a.X];
            bool teal = false; for (int y = a.Y + 1; y < a.Bottom - 1 && !teal; y++) for (int x = a.X + 3; x < a.Right - 1; x++) if (Teal(px[y * w + x])) { teal = true; break; }
            // Only a part without letters is in this block: the number and the name are stacked with a white line between them.
            if (!teal && (a.X == 0 || a.Right == w) && a.Height < 60)
                foreach (Rectangle b in l) if (b.X == a.X && Math.Abs(b.Right - a.Right) < 2 && b.Height < 60 && b.Y - a.Bottom > 0 && b.Y - a.Bottom < 4 && px[b.Y * w + b.X] == s && px[a.Bottom * w + a.X + 4] == 0xFFFFFF) teal = true;
            if (!teal) continue;
            Calm(s, a.X, a.Y, a.Right - 1, a.Bottom - 1, w);
            foreach (Rectangle b in l) // the name below the number, and the condition on the left
            {
                if (b == a || px[b.Y * w + b.X] != s) continue;
                bool name = Math.Abs(b.X - a.X) < 4 && Math.Abs(b.Right - a.Right) < 4 && b.Y >= a.Bottom && b.Y - a.Bottom < 5;
                bool cond = b.Right <= a.X && a.X - b.Right < 12 && b.Width < 60 && b.Y >= a.Y - 4 && b.Bottom <= a.Bottom + 8;
                if (name || cond) Calm(s, b.X, b.Y, b.Right - 1, b.Bottom - 1, w);
            }
        }
    }

    bool Dotty(int x0, int y, int x1, int w, int h) { if (y < 0) return false; int n = 0; for (int x = x0; x <= x1; x++) if (px[y * w + x] == 0) n++; return n * 4 > x1 - x0; }

    void Calm(uint s, int x0, int y0, int x1, int y1, int w)
    {
        uint t = Tone(s); int sr = (int)(s >> 16), sg = (int)(s >> 8 & 255);
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
        {
            int i = y * w + x; uint c = px[i]; keep[i] = New; if (c == s) { res[i] = t; continue; }
            int r = (int)(c >> 16), g = (int)(c >> 8 & 255), b = (int)(c & 255), lo = Math.Min(r, Math.Min(g, b));
            // White is the little table button or a separator: its grey cells become light.
            if (lo > 90 || c == 0xFFFFFF) { res[i] = Chroma(c) > 14 ? t : Mix(t, 0xFFFFFF, Math.Min(150, 255 - lo), 160); continue; }
            res[i] = Mix(t, 0xFFFFFF, Math.Min(255, Math.Abs(r - sr) + Math.Abs(g - sg) + b), 255);
        }
    }

    // The round action of a cause and effect matrix.
    void Ring(int r, int x0, int y0, int bw, int bh, int w, int h)
    {
        if (bw < 30 || bw > 60 || Math.Abs(bw - bh) > 2) return; uint rc = col[r]; bool green = rc == 0x00B900 || rc == 0x5FCF7D || rc == 0x5ACA5C || rc == 0x8CD8AB, sel = rc == 0x5FCF7D || rc == 0x5F73FC, pale = rc == 0x5ACA5C || rc == 0x8CD8AB || rc == 0x5A5AF7 || rc == 0x8CA0F8;
        uint fill = rc == 0x5ACA5C ? 0x5AF55Cu : rc == 0x8CD8AB ? 0x8CEDABu : rc == 0x5A5AF7 ? 0xC9C9F7u : rc == 0x8CA0F8 ? 0xC3D7F8u : sel ? green ? 0x5FF27Du : 0xBACEFCu : green ? 0x00FF00u : 0xB7B7FFu; // sel: the cell is selected, pale: selected with a light veil
        int cx = x0 + bw / 2, cy = y0 + bh / 2, n = 0; for (int x = x0 + 5; x < x0 + bw - 5; x++) if (px[(cy + 8) * w + x] == fill) n++; if (n < 10) return;
        uint ring = green ? 0x2FB868u : 0x3B7BEAu, body = green ? 0x1E7F4Bu : 0x22335Cu, back = Dark(pale ? px[Math.Max(0, y0 - 3) * w + Math.Max(0, x0 - 3)] : sel ? 0xDEF2FCu : 0xFFFFFFu);
        double R = bw / 2.0; for (int y = Math.Max(0, y0 - 4); y < y0 + bh + 4 && y * w < w * h; y++) for (int x = Math.Max(0, x0 - 4); x < Math.Min(w, x0 + bw + 4); x++) if (Luma(px[y * w + x]) > 200) { keep[y * w + x] = New; res[y * w + x] = back; }
        for (int y = y0; y < y0 + bh; y++) for (int x = x0; x < x0 + bw; x++)
        {
            int i = y * w + x; double d = Math.Sqrt((x + .5 - x0 - R) * (x + .5 - x0 - R) + (y + .5 - y0 - R) * (y + .5 - y0 - R)); keep[i] = New;
            if (d > R) { res[i] = Mix(back, ring, (int)(Math.Max(0, R + .5 - d) * 255), 255); continue; }
            if (d > R - 4.5) { res[i] = Mix(body, ring, (int)(Math.Min(1, d - R + 4.5) * 255), 255); continue; }
            uint c = px[i]; int a = green ? 255 - (int)(c >> 8 & 255) : (255 - (int)(c & 255) + Math.Max(0, 0xB7 - (int)(c >> 16)) + Math.Max(0, 0xB7 - (int)(c >> 8 & 255))) * 255 / 621;
            if (sel) a = Math.Max(0, green ? (242 - (int)(c >> 8 & 255)) * 2 : (Math.Max(0, 0xBA - (int)(c >> 16)) + Math.Max(0, 0xCE - (int)(c >> 8 & 255)) + 0xFC - (int)(c & 255)) * 255 / 309);
            if (pale) a = Math.Max(0, (Luma(fill) - Luma(c)) * 255 / (green ? (rc == 0x8CD8AB ? 45 : 90) : rc == 0x8CA0F8 ? 45 : 93));
            if (green && d > R - 7) a = 0; res[i] = Mix(body, 0xFFFFFF, Math.Min(255, a * 5 / 4), 255);
        }
    }

    // Color samples keep their color: they have a frame or stand in a table cell.
    void CalmBars(int w, int h)
    {
        for (int r = 0; r < count; r++)
        {
            uint c = col[r]; if (par[r] != r || (c != 0x0000FF && c != 0x00FF00 && c != 0x00FFFF)) continue;
            int x0 = minx[r], x1 = maxx[r], y0 = miny[r], y1 = maxy[r], bw = x1 - x0 + 1, bh = y1 - y0 + 1; if (bh < 8) continue;
            int m = (y0 + y1) / 2 * w; bool ok, cl = x0 < 4, cr = x1 > w - 5, ct = y0 < 4 || y1 > h - 5; if (cl && cr) continue; // the rest may be in the next part of the window
            if (c == 0x00FFFF) ok = bh > 40 || ct;
            else if (c == 0x00FF00) ok = (bw >= 24 || cl || cr) && bw <= 70 && (bh > 50 || ct) && (cl || px[m + x0 - 1] == 0xCCCCCC) && (cr || px[m + x1 + 3] == 0xCCCCCC);
            else ok = !cr && px[m + x1 + 1] == 0x00FFFF || bh >= 14 && bh < 40 && (cl || cr || bw > 50) && (cl || px[m + x0 - 1] == 0xEAEAEA && px[m + x0 - 4] == 0xEAEAEA) && (cr || px[m + x1 + 1] == 0xEAEAEA);
            if (!ok) continue; uint t = c == 0x0000FF ? 0x3B7BEAu : c == 0x00FF00 ? 0x2FB868u : 0x2586AEu;
            if (c != 0x00FFFF) for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { int i = y * w + x; if (px[i] == c && lab[i] == r) { keep[i] = New; res[i] = t; } }
            if (c == 0x00FFFF && y1 + 1 < h) for (int x = x0; x <= x1; x++) { int i = (y1 + 1) * w + x; if (px[i] == 0) { keep[i] = New; res[i] = 0xFFFFFF; } } // the axis below
        }
    }

    // Title bars are orange while online: white text and buttons stay white on a deeper orange.
    void OrangeBars(int w, int h)
    {
        for (int r = 0; r < count; r++)
        {
            if (par[r] != r || col[r] != 0xFF9E00) continue;
            int bw = maxx[r] - minx[r] + 1, bh = maxy[r] - miny[r] + 1; if (bw < 60 || bh < 14 || bh > 60 || area[r] * 2 < bw * bh) continue;
            for (int y = miny[r]; y <= maxy[r]; y++) for (int x = minx[r]; x <= maxx[r]; x++)
            {
                int i = y * w + x; uint c = px[i]; int cr = (int)(c >> 16), cg = (int)(c >> 8 & 255), cb = (int)(c & 255); if (cr < 0xE0 || cg < 0x98) continue;
                int g = Math.Max(0, (cg - 0x9E) * 256 / 97), b = cb * 256 / 255, m = (g + b) / 2; keep[i] = New;
                res[i] = Rgb(0xC9 + (255 - 0xC9) * m / 256, 0x7F + (255 - 0x7F) * g / 256, 0x1E + (255 - 0x1E) * b / 256);
            }
        }
    }
    // The frame around the target device keeps its meaning.
    void OrangeFrames(int w, int h)
    {
        for (int i = 0; i < w * h; i++) if (px[i] == 0xFF9E00 && keep[i] != New) { int r = lab[i]; if (maxx[r] - minx[r] >= 40 || maxy[r] - miny[r] >= 40) { keep[i] = New; res[i] = 0xE39A35; } }
    }

    // Frames of popups join the black bar below and the black line on the left into one area.
    bool Thin(int i, int x, int y, int w, int h)
    {
        int n = 1, up = 1; for (; up < 13 && y - up >= 0 && px[i - up * w] == Bar; up++) n++; for (int k = 1; k < 13 && y + k < h && px[i + k * w] == Bar; k++) n++;
        if (n < 12) return y - up >= 0 && Ramp(px[i - up * w], 0x62);
        n = 1; for (int k = 1; k < 4 && x - k >= 0 && px[i - k] == Bar; k++) n++; for (int k = 1; k < 4 && x + k < w && px[i + k] == Bar; k++) n++;
        return n < 3;
    }

    static int Over(int c, int g, int t) { return c <= g ? t * c / Math.Max(1, g) : t + (c - g) * (255 - t) / Math.Max(1, 255 - g); }

    bool NextToBar(int i, int x, int y, int w, int h)
    {
        for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            if (x + dx >= 0 && x + dx < w && y + dy >= 0 && y + dy < h && px[i + dy * w + dx] == Bar) return true;
        return false;
    }

    // The small drawing of two connected ports on a property page: fresh colors and clean edges.
    void Ports(int w, int h)
    {
        for (int r = 0; r < count; r++)
        {
            if (par[r] != r || col[r] != 0x5E697E || area[r] < 600 || maxx[r] - minx[r] > 64 || maxx[r] - minx[r] < 50 || maxy[r] - miny[r] > 40) continue;
            int x0 = Math.Max(0, minx[r] - 2), x1 = Math.Min(w - 1, maxx[r] + 2), y0 = Math.Max(0, miny[r] - 3), y1 = Math.Min(h - 1, maxy[r] + 44);
            if (Luma(px[(miny[r] + 4) * w + x0]) < 200 || px[(miny[r] + 4) * w + x0] == 0xFFFFFF) continue; // only on a grey page
            if (y0 > 0) y0 = Math.Max(0, y0 - 4);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                int i = y * w + x; uint c = px[i]; int cr = (int)(c >> 16), cg = (int)(c >> 8 & 255), cb = (int)(c & 255), l = Luma(c); uint p = Dark(bg[i]);
                if (kind[lab[i]] == Panel && l > 190) continue;
                bool green = cg > cr + 8 && cg > cb + 8; uint q;
                if (green)
                {
                    // Cable and plugs; the pale sides of the cable are see-through.
                    int a = l > 170 ? 70 : 256; q = Mix(p, l < 60 ? 0x1C5A1Cu : cb < 45 && cg > 180 ? 0x7CF03Cu : 0x58D63Cu, a, 256);
                }
                else if (l > 150 && cb > cr + 30) q = l > 190 ? 0xBFF4FFu : 0xA9C4FFu;                     // lamps and grille
                else if (l > 105 && !(cb > cr + 25)) q = Mix(p, 0x4C7FE0, Math.Max(0, 217 - l), 112);   // soft edges
                else if (l < 60) q = Chroma(c) < 12 ? 0x1B2E5Au : 0x1F3566u;
                else q = Rgb(cr * 76 / 94, cg * 127 / 105, cb * 224 / 126);
                keep[i] = New; res[i] = q;
            }
        }
    }

    // Colors of the light-blue gradient that TIA draws under the mouse on buttons and column headers.
    static bool Hover(uint c)
    {
        int r = (int)(c >> 16), g = (int)(c >> 8 & 255), b = (int)(c & 255);
        return r >= 50 && r < 240 && b >= 218 && Math.Abs(g - 150 - r * 42 / 100) <= 5 && Math.Abs(b - 220 - r * 14 / 100) <= 8;
    }

    // Rows of such a gradient are panels, and everything between their ends lies on them.
    void Hovers(int w, int h)
    {
        if (hasHover) for (int y = 0; y < h; y++)
            for (int x = 0, i = y * w; x < w; x++, i++)
            {
                uint c = px[i]; if ((c & 255) < 218 || c >= 0xF00000 || !Hover(c) || x + 2 >= w || px[i + 1] != c || px[i + 2] != c || maxy[lab[i]] - miny[lab[i]] > 2) continue; // edges of ClearType letters can have the same color
                int n = 0, end = x; for (int k = x; k < w && k - end <= 60; k++) if (px[y * w + k] == c) { n++; end = k; }
                if (n < 6 || end - x < 9) continue;
                for (int k = x; k <= end; k++)
                {
                    int j = y * w + k; bg[j] = c;
                    if (px[j] == c) { kind[lab[j]] = Panel; fg[j] = 0; } else if (kind[lab[j]] == Line && maxy[lab[j]] - miny[lab[j]] < 24) kind[lab[j]] = 0;
                }
                AddLit(x, end, y);
                x = end; i = y * w + x;
            }
        // Rows that a wide icon covers almost completely.
        foreach (Box o in lit)
        {
            if (o.Y1 - o.Y0 > 34) continue;
            for (int y = o.Y0; y <= o.Y1; y++)
            {
                uint c = px[y * w + o.X0]; if (!Hover(c)) c = px[y * w + o.X1]; if (!Hover(c)) continue;
                for (int x = o.X0; x <= o.X1; x++) { int j = y * w + x; bg[j] = c; if (px[j] == c) { kind[lab[j]] = Panel; fg[j] = 0; } else if (kind[lab[j]] == Line && maxy[lab[j]] - miny[lab[j]] < 24) kind[lab[j]] = 0; }
            }
        }
    }

    // The color beside an icon in row y: the first place that is panel, not a frame line.
    const uint Selected = 0xB5C2DD;     // selected table row
    const uint SelectedCell = 0xC1CEE9; // its narrow cells with a status
    uint Beside(int w, int cx, int y, int dx)
    {
        uint edge = None;
        for (int k = 0; k < 4; k++)
        {
            int x = k == 0 ? cx - 2 + dx : k == 1 ? cx - 1 + dx : k == 2 ? cx + Sz + 1 : cx + Sz; if (x < 0 || x >= w) continue;
            uint c = px[y * w + x]; if (Hover(c) || (Luma(c) >= 170 && (Chroma(c) < 12 ? Luma(c) >= 190 : (kind[lab[y * w + x]] == Panel || c == Selected || c == SelectedCell) && Chroma(c) < 60)))
            {
                if (k < 2 && c == 0xFFFFFF && cx + Sz + 1 < w && (px[y * w + cx + Sz + 1] == Selected || px[y * w + cx + Sz + 1] == SelectedCell)) { edge = c; continue; } // the grid line of a selected row
                if (k < 2 && c != SelectedCell && cx + Sz + 1 < w && px[y * w + cx + Sz + 1] == SelectedCell) { edge = SelectedCell; continue; } // the dotted frame on the left of a status cell
                if (k == 0 && c == 0xFFFFFF && cx + Sz + 1 < w && px[y * w + x + 1] != c && Chroma(px[y * w + x + 1]) < 60 && px[y * w + x + 1] == px[y * w + cx + Sz + 1]) { edge = c; continue; } // the grid line right beside the icon
                if (k == 0 && c != 0xFFFFFF && cx + Sz + 1 < w && (px[y * w + x + 1] == 0xFFFFFF || dx < 0 && px[y * w + x + 2] == 0xFFFFFF)) // the grid line: another cell
                { uint f = px[y * w + cx + Sz + 1]; if (f != c && f == px[y * w + cx + Sz] && Chroma(f) < 12 && Luma(f) >= 190 && Luma(f) < 245) { edge = c; continue; } }
                if (k == 0) { uint f = px[y * w + x + 1]; if (Chroma(f) < 12 && Luma(f) >= 100 && Luma(f) < 190) continue; } // the frame of a button, the panel outside does not count
                if (k == 1 && x > 0 && Luma(px[y * w + x - 1]) < 110) { edge = c; continue; } // only the border of the list
                if (k == 1 && c == 0xFFFFFF && x > 0 && px[y * w + x - 1] != c && cx + Sz + 1 < w) // a white line around a selected grey cell
                { uint f = px[y * w + cx + Sz + 1]; if (f == px[y * w + cx + Sz] && Chroma(f) < 12 && Luma(f) >= 190 && Luma(f) < 245) { edge = c; continue; } }
                return c;
            }
        }
        return edge;
    }

    struct Box { public int X0, X1, Y0, Y1; }
    readonly List<Box> lit = new List<Box>(); // places under the mouse

    void AddLit(int x0, int x1, int y)
    {
        for (int k = 0; k < lit.Count; k++)
        {
            Box o = lit[k]; if (y - o.Y1 > 3 || x1 < o.X0 || x0 > o.X1) continue;
            o.X0 = Math.Min(o.X0, x0); o.X1 = Math.Max(o.X1, x1); o.Y1 = y; lit[k] = o; return;
        }
        Box n = new Box(); n.X0 = x0; n.X1 = x1; n.Y0 = n.Y1 = y; lit.Add(n);
    }

    // Under the mouse the soft edges of an icon look different: compare the solid parts with all known icons.
    void SwapLit(int w, int h)
    {
        int size = Sz;
        foreach (Box o in lit)
            {
            if (o.X1 - o.X0 < 20 && o.Y1 - o.Y0 < 20) { int mx = (o.X0 + o.X1) / 2, my = (o.Y0 + o.Y1) / 2; if (!Switch(w, h, mx - 9, my - 9, mx + 9, my + 9)) if (!Switch(w, h, mx - 9, my - 6, mx + 9, my + 12)) Switch(w, h, mx - 9, my - 12, mx + 9, my + 6); } }
        foreach (Box o in lit)
        {
            if (o.Y1 - o.Y0 < 17 || o.Y1 - o.Y0 > 34 || o.X1 - o.X0 < 17 || o.X1 - o.X0 > 160) continue;
            bool done = false; for (int x = o.X0; x <= Math.Min(o.X1, o.X0 + 24); x++) if (keep[(o.Y0 + o.Y1) / 2 * w + x] == New) done = true;
            if (done) continue;
            KnownIcon best = null; int bx = 0, by = 0, low = 250;
            for (int cy = Math.Max(0, o.Y0 - 2); cy <= Math.Min(h - size, o.Y1 - size + 3); cy++)
                for (int cx = Math.Max(0, o.X0 - 2); cx <= Math.Min(w - size, Math.Min(o.X0 + 8, o.X1 - size + 3)); cx++)
                    foreach (KnownIcon k in grp.List) { if (k.S != size) continue; int s = k.Solid(px, w, cy * w + cx, low); if (s < low) { low = s; best = k; bx = cx; by = cy; } }
            if (best != null) Put(best, w, h, bx, by);
        }
        // What is left of the old soft edges around a modern icon becomes the plain highlight.
        foreach (Box o in lit)
        {
            if (o.X1 - o.X0 > 34 || o.Y1 - o.Y0 > 34 || keep[(o.Y0 + o.Y1) / 2 * w + (o.X0 + o.X1) / 2] != New) continue;
            for (int y = o.Y0; y <= o.Y1; y++) for (int x = o.X0; x <= o.X1; x++) { int i = y * w + x; if (keep[i] != New && Hover(bg[i])) { keep[i] = New; res[i] = Dark(bg[i]); } }
        }
    }

    bool Smooth(int i, int x, int y, int w, int h, int l)
    {
        if (x < 1 || y < 1 || x > w - 2 || y > h - 2) return false;
        for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (Math.Abs(Luma(px[i + dy * w + dx]) - l) > 6) return false;
        return true;
    }

    // At least 14 equal pixels in a row: an area, not a letter.
    bool Strip(int i, int x, int w)
    {
        int n = 1; uint c = px[i];
        for (int k = 1; k < 14 && x + k < w && px[i + k] == c; k++) n++;
        for (int k = 1; k < 14 && x - k >= 0 && px[i - k] == c; k++) n++;
        return n >= 14;
    }

    // Text on a button next to a strongly colored field belongs to the button.
    uint Around(int i, int x, int w, uint b)
    {
        uint a = Beside(i, x, w, b, -1); if (a == None) return None;
        return a == Beside(i, x, w, b, 1) ? a : None;
    }
    // The first plain area on one side: None when it is the strong color itself.
    uint Beside(int i, int x, int w, uint b, int s)
    {
        for (int k = 1; k <= 24; k++)
        {
            int p = x + s * k, q = p + s; if (q < 0 || q >= w) return None;
            uint c = px[i + s * k], d = px[i + s * k + s]; if (c != d) continue;
            if (c == b && q + s >= 0 && q + s < w && px[i + s * k + 2 * s] == b) return None;
            if (c != 0xFFFFFF && Luma(c) > 170 && Chroma(c) < 12) return c;
        }
        return None;
    }

    // A light highlight under the mouse in a dark title bar: the white sign on it stays white.
    void Buttons(int w, int h)
    {
        for (int r = 0; r < count; r++)
        {
            if (par[r] != r || Chroma(col[r]) < 10 || Chroma(col[r]) > 30 || Luma(col[r]) < 170 || Luma(col[r]) > 230) continue;
            int rw = maxx[r] - minx[r] + 1, rh = maxy[r] - miny[r] + 1; if (rw < 16 || rw > 30 || rh < 16 || rh > 30 || minx[r] < 2 || maxx[r] > w - 3) continue;
            int mid = (miny[r] + maxy[r]) / 2 * w; if (!Native(px[mid + minx[r] - 1]) || !Native(px[mid + maxx[r] + 1])) continue;
            uint b = col[r], t = 0x3F5FA0; int yb = Luma(b);
            for (int y = miny[r]; y <= maxy[r]; y++) for (int x = minx[r]; x <= maxx[r]; x++)
            { int i = y * w + x, a = Math.Max(0, Math.Min(255, (Luma(px[i]) - yb) * 255 / (255 - yb))); keep[i] = New; res[i] = Mix(t, 0xFFFFFF, a, 255); }
        }
    }

    // While a dialog is open or blinks, TIA shows title bars dimmed: 0.737 c + 67. The normal colors are restored first.
    void Undim(int w, int h)
    {
        // A block can start in the middle of a title bar.
        for (int x = 0; x < w; x++)
        {
            if (px[x] != 0x585858) continue;
            int x1 = x, end = 0; for (int k = x + 1; k < w && k - x1 < 90; k++) if (px[k] == 0x585858) x1 = k;
            if (x1 - x > 60)
            {
                while (end + 1 < h && end < 26 && RowHas(w, end + 1, x, x1, 0x585858)) end++;
                for (int v = 0; v <= end; v++) for (int k = x; k <= x1; k++) { uint c = px[v * w + k]; if (c != 0xFFFFFF) px[v * w + k] = c == 0x585858 ? Bar : Rgb(Undim((int)(c >> 16)), Undim((int)(c >> 8 & 255)), Undim((int)(c & 255))); }
            }
            x = x1;
        }
        for (int y = 1; y < h; y++)
            for (int x = 0, i = y * w; x < w; x++, i++)
            {
                if (px[i] != 0x585858) continue;
                uint u = px[i - w]; if (u != 0x868686 && u != 0x828282 && u != 0x8C8C8C) continue;
                int x1 = x, top = y - 1, end = y;
                for (int k = x + 1; k < w && k - x1 < 90; k++) if (px[y * w + k] == 0x585858 && px[(y - 1) * w + k] == u) x1 = k;
                if (x1 - x < 12) { x = x1; i = y * w + x; continue; }
                while (top > 0 && y - top < 12 && px[(top - 1) * w + x] != Bar && px[(top - 1) * w + x] != 0xB2B2B2 && px[(top - 1) * w + x] != 0xCCCCCC) top--;
                while (end + 1 < h && end - y < 26 && RowHas(w, end + 1, x, x1, 0x585858)) end++;
                int x0 = x; while (x0 > 0 && px[top * w + x0 - 1] == px[top * w + x]) x0--; while (x1 < w - 1 && px[top * w + x1 + 1] == px[top * w + x]) x1++;
                for (int v = top; v <= end; v++) for (int k = x0; k <= x1; k++)
                {
                    int j = v * w + k; uint c = px[j]; if (c == 0xFFFFFF) continue;
                    if (c == 0x585858) { px[j] = Bar; continue; }
                    px[j] = Rgb(Undim((int)(c >> 16)), Undim((int)(c >> 8 & 255)), Undim((int)(c & 255)));
                }
                x = x1; i = y * w + x;
            }
    }
    // Letters can hide single columns, so a few places of the row are tested.
    bool RowHas(int w, int y, int x0, int x1, uint c) { for (int k = x0; k <= x1; k += 5) if (px[y * w + k] == c && (k == x1 || px[y * w + k + 1] == c)) return true; return false; }
    static int Undim(int v) { return Math.Max(0, Math.Min(255, (v * 1000 - 67000 + 368) / 737)); }

    // Round and square switches under the mouse have a blue filling that differs from all samples.
    bool Switch(int w, int h, int x0, int y0, int x1, int y1)
    {
        int bw = x1 - x0 + 1, bh = y1 - y0 + 1; if (bw < 15 || bw > 21 || bh < 15 || bh > 21 || Math.Abs(bw - bh) > 2) return false;
        if (x0 < 4 || y0 < 4 || x1 > w - 5 || y1 > h - 5) return false;
        float cx = (x0 + x1) / 2f, cy = (y0 + y1) / 2f;
        for (int k = 0; k < 2; k++)
        {
            // The middle between the frame lines.
            int mx = (int)cx, my = (int)cy, l = Wall(w, mx, my, -1, 0), r = Wall(w, mx, my, 1, 0), t = Wall(w, mx, my, 0, -1), b = Wall(w, mx, my, 0, 1);
            if (l + r < 12 || t + b < 12 || l + r > 20 || t + b > 20) return false;
            cx = mx + (r - l) / 2f; cy = my + (b - t) / 2f;
        }
        int ring = 0, side = 0, light = 0, n = 0;
        for (int k = 0; k < 16; k++)
        {
            double a = Math.PI * k / 8, c = Math.Cos(a), s = Math.Sin(a), m = Math.Max(Math.Abs(c), Math.Abs(s));
            bool r = false, q = false;
            for (float d = 6.5f; d <= 10.5f; d += 0.5f) { if (Frame(w, (int)Math.Round(cx + c * d), (int)Math.Round(cy + s * d))) r = true; if (Frame(w, (int)Math.Round(cx + c * d / m), (int)Math.Round(cy + s * d / m))) q = true; }
            if (r) ring++; if (q) side++;
        }
        for (int y = (int)cy - 4; y <= (int)cy + 4; y++) for (int x = (int)cx - 4; x <= (int)cx + 4; x++)
        {
            if (Math.Abs(x - cx) + Math.Abs(y - cy) < 4) continue;
            uint c = px[y * w + x]; int r = (int)(c >> 16), g = (int)(c >> 8 & 255), b = (int)(c & 255); n++; if (b >= 190 && g >= 150 && r <= g + 4 && g <= b + 4) light++;
        }
        bool round = ring >= 15 && !Frame(w, (int)(cx - 7), (int)(cy - 7)) && !Frame(w, (int)(cx + 8), (int)(cy + 8)); if (!round && side < 15) return false;
        uint mid = px[(int)(cy + 0.5f) * w + (int)(cx + 0.5f)]; bool on = Luma(mid) < 125;
        if (light * 10 < n * (round ? 7 : 5)) return false;
        if (!round) { on = false; for (int y = (int)cy - 4; y <= (int)cy + 4; y++) for (int x = (int)cx - 4; x <= (int)cx + 4; x++) if (Luma(px[y * w + x]) < 90) on = true; }
        string name = (round ? "radio" : "check") + (on ? "on" : "off");
        foreach (KnownIcon k in grp.List)
            if (k.Name == name) { int ux = (int)Math.Round(cx) - 10, uy = (int)Math.Round(cy) - 10; if (ux < 0 || uy < 0 || ux + 20 > w || uy + 20 > h) return false; Put(k, w, h, ux, uy); return true; }
        return false;
    }
    int Wall(int w, int x, int y, int dx, int dy) { for (int k = 4; k <= 12; k++) if (Frame(w, x + k * dx, y + k * dy)) return k; return 99; }
    bool Frame(int w, int x, int y) { if (x < 0 || y < 0 || x >= w || y * w + x >= px.Length) return false; uint c = px[y * w + x]; return Luma(c) < 150 && Chroma(c) < 62; }

    static readonly Dictionary<string, uint[]> large = new Dictionary<string, uint[]>();

    // The large sign of a message box, drawn in the same style.
    bool Sign(int w, int h, int x0, int y0, int x1, int y1)
    {
        int bw = x1 - x0 + 1, bh = y1 - y0 + 1; if (bw < 26 || bw > 76 || bh < 26 || bh > 76 || Math.Abs(bw - bh) > 10 || bg[y0 * w + x0] != 0xCBCBCB && bg[y0 * w + x0] != 0xCCCCCC) return false;
        int yellow = 0, red = 0, blue = 0;
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
        {
            uint c = px[y * w + x]; int r = (int)(c >> 16), g = (int)(c >> 8 & 255), b = (int)(c & 255);
            if (r > 200 && g > 180 && b < 90) yellow++; else if (r > 150 && g < 90 && b < 90) red++; else if (b > 150 && r < 110 && b > r + 70) blue++;
        }
        int area = bw * bh; bool small = bw < 36 || bh < 36; string name = yellow * 10 > area * 3 && red * 20 < area ? "warnmsg" : red * 10 > area * 4 ? "errmsg" : blue * 10 > area * 4 ? "infomsg" : null; if (name == null || small && name != "warnmsg") return false;
        if (name == "infomsg")
        {
            // A question mark is wider than an i in its upper half.
            int l = x1, r1 = x0; for (int y = y0 + bh * 18 / 100; y < y0 + bh * 45 / 100; y++) for (int x = x0 + bw / 5; x <= x1 - bw / 5; x++) if (Luma(px[y * w + x]) > 215) { l = Math.Min(l, x); r1 = Math.Max(r1, x); }
            if ((r1 - l) * 100 > bw * 37) name = "askmsg";
        }
        int size = Math.Max(bw, bh); uint[] art; string key = name + size;
        lock (large) if (!large.TryGetValue(key, out art)) large[key] = art = IconSet.Get(name, false, size);
        uint p = Dark(bg[y0 * w + x0]);
        for (int y = y0 - 2; y <= y1 + 2; y++) for (int x = x0 - 2; x <= x1 + 2; x++)
        {
            int u = x - (x0 + x1 - size + 1) / 2, v = y - (y0 + y1 - size + 1) / 2, i = y * w + x; uint c = u >= 0 && v >= 0 && u < size && v < size ? art[v * size + u] : 0; int a = 255 - (int)(c >> 24);
            keep[i] = New; res[i] = Rgb((int)(c >> 16 & 255) + (int)(p >> 16) * a / 255, (int)(c >> 8 & 255) + (int)(p >> 8 & 255) * a / 255, (int)(c & 255) + (int)(p & 255) * a / 255);
        }
        return true;
    }

    readonly List<int[]> figures = new List<int[]>();                       // colored figures of this block
    readonly Dictionary<ulong, int[]> known = new Dictionary<ulong, int[]>(); // figures seen before: icon number and place, or none

    // Buttons that are pressed or switched on: a blue frame around a white area, the icon is what is not white.
    // The frame can have no corner pixels, and while the mouse button is down one side of it can be missing.
    void Pressed(int w, int h)
    {
        const uint F = 0x3366D3;
        for (int y = 0; y < h - 22; y++)
            for (int x = 1, i = y * w + 1; x < w - 20; x++, i++)
            {
                if (px[i] != F || px[i - 1] == F || px[i + 8] != F || px[i + 15] != F || px[i + w + 8] != 0xFFFFFF) continue;
                int bw = 1; while (bw < 48 && x + bw < w && px[i + bw] == F) bw++; if (bw < 18 || bw > 46) continue;
                int bh = 20; while (bh <= 36 && y + bh < h && !(px[i + bh * w + 8] == F && px[i + bh * w + 1] == F && px[i + bh * w + bw - 2] == F)) bh++; if (bh > 36 || y + bh >= h) continue;
                int mid = i + bh / 2 * w; bool left = px[mid] == F || px[mid - 1] == F, right = px[mid + bw - 1] == F || x + bw < w && px[mid + bw] == F; if (!left && !right) continue;
                int a = px[mid - 1] == F ? x : px[mid] == F ? x + 1 : x, b = right && px[mid + bw - 1] == F ? x + bw - 1 : x + bw; if (bw > 32) b = Math.Min(b, a + 25); // the arrow of a list is no part of the icon
                int x0 = w, x1 = -1, y0 = h, y1 = -1;
                for (int v = y + 1; v < y + bh; v++) for (int u = a; u < b; u++) if (px[v * w + u] != 0xFFFFFF && px[v * w + u] != F) { x0 = Math.Min(x0, u); x1 = Math.Max(x1, u); y0 = Math.Min(y0, v); y1 = Math.Max(y1, v); }
                if (x1 - x0 > 5 && y1 - y0 > 5) figures.Add(new int[] { x0, y0, x1, y1, 2 });
            }
    }

    // The same under the mouse: a thin grey frame, inside it a light gradient. A button with a list has a line before the arrow.
    void Touched(int w, int h)
    {
        for (int y = 0; y < h - 22; y++)
            for (int x = 0, i = y * w; x < w - 22; x++, i++)
            {
                uint c = px[i]; if ((c & 0xFF00) > 0xEB00 || (c & 0xFF00) < 0x6400) continue; if (Luma(c) < 130 || Luma(c) > 205 || Chroma(c) > 30 || px[i + w] != c || px[i + 12 * w] != c || px[i + w + 1] == c || Luma(px[i + w + 1]) < 222) continue;
                int o = y > 0 && px[i - w + 12] == c && px[i - w + 2] == c ? -1 : px[i + 12] == c && px[i + 2] == c ? 0 : 1; if (o == 1) continue; // the corner pixel is missing
                int bh = 1; while (bh < 36 && y + bh < h && px[i + bh * w] == c) bh++; if (bh < 20 || bh > 32) continue;
                int bw = 3; while (bw < 200 && x + bw < w && px[i + o * w + bw] == c) bw++; if (bw < 20) continue;
                int x0 = w, x1 = -1, y0 = h, y1 = -1, e = Math.Min(x + 25, x + bw - 1);
                for (int v = y + o + 2; v < y + bh - 1; v++) { uint p = px[v * w + x + 1]; if (Luma(p) < 200) { x1 = -1; break; } for (int u = x + 2; u < e; u++) { uint q = px[v * w + u]; if (Math.Abs(Luma(q) - Luma(p)) > 6 || Chroma(q) > 12 + Chroma(p)) { x0 = Math.Min(x0, u); x1 = Math.Max(x1, u); y0 = Math.Min(y0, v); y1 = Math.Max(y1, v); } } }
                if (x1 - x0 > 5 && y1 - y0 > 5) figures.Add(new int[] { x0, y0, x1, y1, 3 });
            }
    }

    // A figure in the middle of a small button that is pressed or under the mouse.
    bool Framed(int w, int h, int x0, int y0, int x1, int y1)
    {
        if (x1 - x0 > 26 || y1 - y0 > 26 || x1 - x0 < 6 || y1 - y0 < 6) return false;
        int cx = (x0 + x1) / 2, cy = (y0 + y1) / 2;
        return Edge(w, h, cx, y0, 0, -1) && Edge(w, h, cx, y1, 0, 1) && (Edge(w, h, x0, cy, -1, 0) || Edge(w, h, x1, cy, 1, 0));
    }
    bool Edge(int w, int h, int x, int y, int dx, int dy)
    {
        for (int k = 2; k < 12; k++)
        {
            int u = x + k * dx, v = y + k * dy; if (u < 8 || v < 8 || u > w - 9 || v > h - 9) return false;
            uint c = px[v * w + u], a = px[(v + 8 * dx) * w + u + 8 * dy], b = px[(v - 8 * dx) * w + u - 8 * dy], p = px[(v - dy) * w + u - dx];
            if (c == a && c == b && Math.Abs(Luma(c) - Luma(p)) > 12 && Luma(p) > 215) return true;
        }
        return false;
    }

    // An area of one color is a color sample, not an icon.
    bool Plain(int w, int x0, int y0, int x1, int y1)
    {
        uint c = px[(y0 + y1) / 2 * w + (x0 + x1) / 2]; int n = 0, all = (x1 - x0 + 1) * (y1 - y0 + 1);
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (px[y * w + x] == c) n++;
        return all >= 60 && n * 10 >= all * 9;
    }

    // Compares every colored figure with all known icons, so an icon is found on any panel color.
    void SwapFigures(int w, int h)
    {
        int size = Sz;
        foreach (int[] f in figures)
        {
            int x0 = f[0], y0 = f[1], bw = f[2] - x0 + 1, bh = f[3] - y0 + 1;
            if (x0 > 3 && y0 > 3 && f[2] < w - 4 && f[3] < h - 4 && (Sign(w, h, x0, y0, f[2], f[3]))) continue;
            if (bw > 26 || bh > 26 || x0 < 4 || y0 < 4 || f[2] > w - 5 || f[3] > h - 5 || keep[(y0 + f[3]) / 2 * w + (x0 + f[2]) / 2] == New || (f[4] < 2 && keep[(y0 + f[3]) / 2 * w + (x0 + f[2]) / 2] == 1)) continue;
            if (Plain(w, x0, y0, f[2], f[3])) continue;
            uint under = f[4] == 2 ? 0xFFFFFF : f[4] == 3 ? 0xE8E8E8 : bg[(y0 + f[3]) / 2 * w + x0 - 3];
            ulong q = 14695981039346656037UL;
            for (int y = y0 - 2; y <= f[3] + 2; y++) for (int x = x0 - 2; x <= f[2] + 2; x++) q = (q ^ px[y * w + x]) * 1099511628211UL;
            q = (q ^ under) * 1099511628211UL ^ (ulong)(bw << 8 | bh);
            int[] a;
            if (!known.TryGetValue(q, out a))
            {
                int low = 170;
                for (int n = 0; n < grp.List.Count; n++)
                {
                    KnownIcon k = grp.List[n]; if (k.S != size || Math.Abs(k.W - bw - 1) > 5 || Math.Abs(k.H - bh - 1) > 5) continue;
                    for (int dy = -4; dy <= 2; dy++) for (int dx = -4; dx <= 2; dx++)
                    {
                        int cx = x0 - k.X + dx, cy = y0 - k.Y + dy; if (cx < 0 || cy < 0 || cx + size > w || cy + size > h) continue;
                        int s = k.Solid(px, w, cy * w + cx, low); if (s >= low || k.Score(px, w, cy * w + cx, under, 5) < 0) continue;
                        low = s; a = new int[] { n, cx - x0, cy - y0 };
                    }
                }
                if (a == null || f[4] > 0)
                {
                    a = null; low = 900;
                    for (int n = 0; n < grp.List.Count; n++)
                    {
                        KnownIcon k = grp.List[n]; if (k.S != size || Math.Abs(k.W - bw - 1) > 3 || Math.Abs(k.H - bh - 1) > 3) continue;
                        for (int dy = -4; dy <= 2; dy++) for (int dx = -4; dx <= 2; dx++)
                        {
                            int cx = x0 - k.X + dx, cy = y0 - k.Y + dy; if (cx < 0 || cy < 0 || cx + size > w || cy + size > h) continue;
                            int s = k.Once(px, w, cy * w + cx, under, low); if (s >= low || k.Rail(px, w, cy * w + cx)) continue;
                            low = s; a = new int[] { n, cx - x0, cy - y0 };
                        }
                    }
                }
                if (known.Count > 3000) known.Clear();
                known[q] = a;
            }
            if (a == null && f[4] > 0) continue;
            if (a == null) { Switch(w, h, x0, y0, f[2], f[3]); continue; }
            int ux = x0 + a[1], uy = y0 + a[2]; if (ux >= 0 && uy >= 0 && ux + size <= w && uy + size <= h) Put(grp.List[a[0]], w, h, ux, uy);
        }
    }

    const byte New = 8; // pixel of a modern icon

    // Icons that the upper or lower edge of a list cuts off: only the visible rows are replaced.
    void SwapCut(int w, int h)
    {
        for (int y = 0; y < h; y++)
            for (int x = 0, i = y * w; x < w - 1; x++, i++)
            {
                if (!grp.Maybe(px[i]) || keep[i] == New) continue;
                List<Anchor> l = grp.Find(px[i], px[i + 1]); if (l == null) continue;
                Anchor best = null; int most = 0, r0 = 0, r1 = 0;
                foreach (Anchor n in l)
                {
                    int cx = x - n.X, cy = y - n.Y, size = n.Icon.S; if (size != Sz || cx < 0 || cy < 0 || cx + size > w || cy + size > h) continue;
                    uint under = Beside(w, cx, y, 0); if (under == None || Luma(under) < 150) continue; if (n.Icon.Rail(px, w, cy * w + cx)) continue;
                    int a, b, s = n.Icon.Cut(px, w, cy * w + cx, n.Y, under, out a, out b); if (s > most) { most = s; best = n; r0 = a; r1 = b; }
                }
                if (best == null || OffMargin(best.Icon, (y - best.Y) * w + x - best.X, w)) continue;
                PutRows(best.Icon, w, h, x - best.X, y - best.Y, r0, r1);
            }
    }
    void PutRows(KnownIcon k, int w, int h, int ox, int oy, int r0, int r1)
    {
                int t = 0;
                for (int v = -12; v < Sz + 12; v++) for (int u = -12; u < Sz + 12; u++, t++) { int X = ox + u, Y = oy + v; if (X >= 0 && Y >= 0 && X < w && Y < h) { cutKeep[t] = keep[Y * w + X]; cutRes[t] = res[Y * w + X]; } }
                Put(k, w, h, ox, oy); t = 0;
                for (int v = -12; v < Sz + 12; v++) for (int u = -12; u < Sz + 12; u++, t++) { int X = ox + u, Y = oy + v; if (X >= 0 && Y >= 0 && X < w && Y < h && (v < r0 || v >= r1)) { keep[Y * w + X] = cutKeep[t]; res[Y * w + X] = cutRes[t]; } }
    }
    // The small breakpoint marks only stand on the grey margin of the text editors.
    bool OffMargin(KnownIcon k, int i, int w) { if (k.Name == "bpnew") { int n = 0; for (int v = 11; v < 16; v++) for (int u = 14; u < 19; u++) if (Luma(px[i + v * w + u]) < 200) n++; return n > 3; } return (k.Name == "bparrows" || k.Name == "bpheres" || k.Name == "bpsets" || k.Name == "bpidles" || k.Name == "bpwaits") && (px[i + 10 * w + 4] != 0xC3C3C3 || px[i + 10 * w + 17] != 0xC3C3C3); }
    readonly byte[] cutKeep = new byte[44 * 44]; readonly uint[] cutRes = new uint[44 * 44];

    // Draws the rows of an icon that are left between the end of a list, v is its last row, and the far side of the icon.
    void PutCut(KnownIcon k, int w, int h, int ox, int oy, int v, int d, uint under)
    {
        int from = d < 0 ? oy + Math.Min(0, k.Y) : v, to = d < 0 ? v : oy + Math.Max(k.S - 1, k.Y + k.H);
        for (int y = Math.Max(0, from); y <= Math.Min(h - 1, to); y++)
        {
            uint l = ox > 1 ? px[y * w + ox - 2] : None, r = ox + k.S + 1 < w ? px[y * w + ox + k.S + 1] : None, e = l == r ? l : l != None && Luma(l) >= 170 && Chroma(l) < 70 && l != 0xFFFFFF ? l : r != None && Luma(r) >= 170 && Chroma(r) < 70 ? r : under;
            if (e == None || Luma(e) < 150) e = under; if (e == 0xFFFFFF && under != e) continue; uint back = Dark(e); // white: the line between two rows
            for (int x = Math.Max(0, ox + Math.Min(0, k.X)); x <= Math.Min(w - 1, ox + Math.Max(k.S - 1, k.X + k.W)); x++)
            {
                int u = x - ox, t = y - oy; uint c = u >= 0 && t >= 0 && u < k.S && t < k.S ? k.Art[t * k.S + u] : 0;
                keep[y * w + x] = New; res[y * w + x] = Over(c, back);
            }
        }
        if (d > 0 && v > 0 && px[(v - 1) * w + ox + 10] == 0xFFFFFF) for (int x = Math.Max(0, ox - 1); x <= Math.Min(w - 1, ox + k.S); x++) if (px[(v - 1) * w + x] == 0xFFFFFF) { keep[(v - 1) * w + x] = New; res[(v - 1) * w + x] = GridLine; }
        Release(w, h, ox, oy, k.S);
    }
    // The rest of an icon at the end of a list, v is the last row of the list: compared with all icons.
    bool CutFigure(int w, int h, int x0, int x1, int v, int d, int far)
    {
        int size = Sz, top = d < 0 ? v - far : v, end = d < 0 ? v : v + far;
        uint line = px[(v - d) * w + x0]; for (int x = Math.Max(0, x0 - 3); x < Math.Min(w, x0 + size); x++) if (px[(v - d) * w + x] != line) return false; if (line != 0xFFFFFF && Luma(line) > 225) return false;
        ulong q = d < 0 ? 7UL : 9UL; for (int y = Math.Max(0, top - 2); y <= Math.Min(h - 1, end + 2); y++) for (int x = Math.Max(0, x0 - 2); x <= Math.Min(w - 1, x1 + 2); x++) q = (q ^ px[y * w + x]) * 1099511628211UL;
        int[] old; if (cutKnown.TryGetValue(q, out old)) { if (old == null) return false; PutCut(grp.List[old[0]], w, h, x0 + old[1], v + old[2], v, d, (uint)old[3]); return true; }
        if (cutKnown.Count > 2000) cutKnown.Clear(); cutKnown[q] = null;
        uint under = Beside(w, x0 - 2, (top + end) / 2, 0); if (under == None || under == 0xFFFFFF) under = Beside(w, x0 - 2, d < 0 ? top - 1 : end + 1, 0); if (under == None || Luma(under) < 150) return false; KnownIcon best = null; int most = 0, bx = 0, by = 0;
        foreach (KnownIcon k in grp.List)
        {
            if (k.S != size || x1 - x0 + 1 > k.W + 4 || k.Name.StartsWith("check") || k.Name.StartsWith("radio")) continue;
            for (int dy = -2; dy <= 2; dy++)
            {
                int cy = (d < 0 ? top - k.Y : end - k.Y - k.H + 1) + dy, a = d < 0 ? 0 : v - cy, b = d < 0 ? v - cy : size - 1; if (cy < 0 || cy + size > h || a < 0 || b >= size || d < 0 && b >= k.Y + k.H - 1 || d > 0 && a <= k.Y) continue;
                for (int cx = Math.Max(0, x1 - k.X - k.W - 1); cx <= Math.Min(w - size, x0 - k.X + 2); cx++)
                { int s = k.Part(px, w, cy * w + cx, a, b, under), f, t; if (s <= most) continue; k.Span(a, b, under, out f, out t); if (cx + f >= x0 - 2 && cx + t <= x1 + 2) { most = s; best = k; bx = cx; by = cy; } }
            }
        }
        if (best == null || OffMargin(best, by * w + bx, w) || best.Rail(px, w, by * w + bx)) return false;

        cutKnown[q] = new int[] { grp.List.IndexOf(best), bx - x0, by - v, (int)under }; PutCut(best, w, h, bx, by, v, d, under); return true;
    }
    // Looks along the lines that end a list for the rest of an icon.
    void CutRows(int w, int h)
    {
        for (int y = 20; y < h - 20; y++)
            for (int x = 1; x < w - 40; x++)
            {
                uint e = px[y * w + x]; int l = Luma(e); if (l > 225 || Chroma(e) > 24) { while (x + 1 < w - 40 && px[y * w + x + 1] == e) x++; continue; }
                int n = 1; while (x + n < w && px[y * w + x + n] == e) n++;
                if (n >= 40) for (int d = -1; d <= 1; d += 2) CutRow(w, h, x, y, n, d);
                x += n - 1;
            }
    }
    void CutRow(int w, int h, int x, int y, int n, int d)
    {
        int v = y + d; if (px[v * w + x + n / 2] == px[y * w + x]) return; // inside of an area
        if (px[v * w + x + n / 2] == 0xFFFFFF && px[(v + d) * w + x + n / 2] != 0xFFFFFF) v += d; // the white line below a header
        for (int k = 0; k < 20; k++) cutBack[k] = k < 4 ? Even(w, x, n, v + k * d) : 0; uint list = cutBack[0] != None ? cutBack[0] : cutBack[1]; if (list == None || !Ink(px[y * w + x], list)) return; // the line has another color than the list
        int a = -1, gap = 0, last = -1, known = 4;
        for (int u = x; u <= x + n; u++)
        {
            bool ink = false; if (u < x + n && keep[(v + d) * w + u] != New) for (int k = 0; k < 4 && !ink; k++) { uint c = px[(v + k * d) * w + u]; ink = c != px[y * w + x] && Ink(c, cutBack[k]); }
            if (ink) { if (a < 0) a = u; last = u; gap = 0; continue; }
            if (a < 0 || (++gap <= 2 && u < x + n)) continue;
            if (last - a >= 5 && last - a <= 24)
            {
                int far = 0, x0 = a, x1 = last, vivid = 0; // how far the figure reaches away from the line, and its sides
                for (int k = 0; k < 20 && v + k * d >= 0 && v + k * d < h; k++)
                {
                    int r = (v + k * d) * w; bool any = false; for (; known <= k; known++) cutBack[known] = Even(w, x, n, v + known * d); uint e = cutBack[k];
                    while (x1 - x0 < 23 && x0 > 1 && Ink(px[r + x0 - 1], e)) x0--; while (x1 - x0 < 23 && x1 < w - 2 && Ink(px[r + x1 + 1], e)) x1++;
                    for (int q = x0; q <= x1; q++) if (Ink(px[r + q], e)) { any = true; if (Chroma(px[r + q]) > 30) vivid++; }
                    if (any) far = k; else if (k > 4) break;
                }
                if (far >= 3 && far < 19 && (vivid >= 6 || far >= 5)) CutFigure(w, h, x0, x1, v, d, far);
            }
            a = -1; gap = 0;
        }
    }
    readonly uint[] cutBack = new uint[20];
    // The plain color of a row: the first 12 equal light pixels.
    uint Even(int w, int x, int n, int y)
    {
        if (y < 0) return None; uint c = None; int k = 0;
        for (int i = y * w + x, e = i + n; i < e; i++) { if (px[i] == c) { if (++k >= 12) return c; } else { c = Luma(px[i]) >= 170 ? px[i] : None; k = 1; } }
        return None;
    }
    static bool Ink(uint c, uint e)
    {
        if (e == None || c == e || c == 0xFFFFFF) return false;
        return Math.Abs((int)(c >> 16) - (int)(e >> 16)) > 10 || Math.Abs((int)(c >> 8 & 255) - (int)(e >> 8 & 255)) > 10 || Math.Abs((int)(c & 255) - (int)(e & 255)) > 10;
    }

    readonly Dictionary<ulong, int[]> cutKnown = new Dictionary<ulong, int[]>();
    bool Ends(int w, int h, int x, int y, int d)
    {
        for (int k = 1; k <= 4; k++)
        {
            int v = y + k * d; if (v < 0 || v >= h || x + 20 > w || x < 1) return false; uint e = px[v * w + x - 1]; if (Luma(e) > 225) continue;
            int n = 0; while (n < 20 && px[v * w + x + n] == e) n++; if (n == 20) return true;
        }
        return false;
    }

    // Puts modern icons in place of the ones that are known.
    void Swap(int w, int h)
    {
        uint noA = None, noB = None; // the last pair of pixels that starts no icon
        KnownIcon.Load();
        for (int y = 0; y < h; y++)
            for (int x = 0, i = y * w; x < w - 1; x++, i++)
            {
                uint pa = px[i], pb = px[i + 1]; if (pa == noA && pb == noB) continue;
                if (!grp.Maybe(pa)) { noA = pa; noB = pb; continue; }
                List<Anchor> l = grp.Find(pa, pb); if (l == null) { noA = pa; noB = pb; continue; }
                foreach (Anchor n in l)
                {
                    int cx = x - n.X, cy = y - n.Y, size = n.Icon.S;
                    if (cx < 0 || cy < 0 || cx + size > w || cy + size > h || (size == Sz && keep[(cy + size / 2) * w + cx + size / 2] == New)) continue;
                    KnownIcon k = n.Icon; uint under = Beside(w, cx, cy + size / 2, 0); if (under == None) under = 0xF0F0F0; int best = k.Score(px, w, cy * w + cx, under); if (best < 0) continue;
                    if (best > 0)
                    {
                        // Similar icons: the closest one wins, also when it sits one pixel beside.
                        int bx = cx, by = cy;
                        for (int q = 0; q < (best > 8 ? 13 : 9) && best > 0; q++)
                        {
                            int tx = q < 9 ? cx + (q + 1) % 3 - 1 : cx + (q < 11 ? q - 12 : q - 9), ty = q < 9 ? cy + (q / 3 + 1) % 3 - 1 : cy; if (tx < 0 || ty < 0 || tx + size > w || ty + size > h) continue;
                            foreach (KnownIcon o in grp.List) { if (o.S != size) continue; int s = o.Score(px, w, ty * w + tx, under, 12, best); if (s >= 0 && s < best) { best = s; k = o; bx = tx; by = ty; } }
                        }
                        cx = bx; cy = by;
                    }
                    if (size <= Z(24) && k.Weak(px, w, cy * w + cx, under)) continue;
                    if (OffMargin(k, cy * w + cx, w)) continue;
                    Put(k, w, h, cx, cy); break;
                }
            }
    }

    // An icon in a column header: the header has a gradient and a line on its left. It is drawn after
    // all other passes, on the finished colors of the header right beside it.
    struct HeadIcon { public KnownIcon K; public int X, Y, Line; }
    readonly List<HeadIcon> heads = new List<HeadIcon>();
    const uint HeadLine = 0xB2B2B2;
    bool InHeader(KnownIcon k, int w, int h, int cx, int cy)
    {
        int r = cx + Z(23); if (k.S != Sz || cx < Z(5) || cy < 1 || r + 1 >= w || cy + Z(15) >= h) return false;
        if (Math.Abs(Luma(px[(cy + Z(3)) * w + r]) - Luma(px[(cy + Z(14)) * w + r])) < 4) return false;
        for (int l = cx - Z(4); l <= cx + Z(2); l++)
        {
            bool ok = true;
            for (int y = cy + Z(3); y <= cy + Z(14) && ok; y++) { uint c = px[y * w + r]; ok = px[y * w + l] == HeadLine && px[y * w + l + 1] != HeadLine && c == px[y * w + r + 1] && Luma(c) > 190 && Chroma(c) < 20; }
            if (!ok || !HeadRule(w, h, l, r, cy + 1, -1) || !HeadRule(w, h, l, r, cy + Z(16), 1)) continue;
            HeadIcon n = new HeadIcon(); n.K = k; n.X = cx; n.Y = cy; n.Line = l; heads.Add(n); return true;
        }
        return false;
    }
    // The line above or below the whole header row; tabs do not have it on both sides.
    bool HeadRule(int w, int h, int l, int r, int y, int step)
    {
        for (int k = 0; k < 9; k++, y += step)
        {
            if (y < 0 || y >= h || l < 4) return false;
            bool all = true; for (int x = l - 4; x <= r && all; x++) all = px[y * w + x] == HeadLine || px[y * w + x] == 0xCCCCCC; if (all) return true;
        }
        return false;
    }
    void DrawHeads(uint* dst, int w, int ax, int ay, int aw, int ah, int x0, int y0, int x1, int y1)
    {
        foreach (HeadIcon n in heads)
            for (int v = -2; v < Z(23); v++)
            {
                int y = n.Y + v, r = n.X + Z(23); if (y < 0 || y >= ah || y + ay < y0 || y + ay >= y1) continue;
                uint c = px[y * aw + r]; if (px[y * aw + n.Line] != HeadLine || c == HeadLine || Luma(c) < 190) continue;
                uint b = r + ax < x1 ? dst[(long)(y + ay) * w + r + ax] : Dark(c);
                for (int x = Math.Max(n.Line + 1, x0 - ax); x < Math.Min(r, x1 - ax); x++)
                {
                    int u = x - n.X; uint p = u >= 0 && u < n.K.S && v >= 0 && v < n.K.S ? n.K.Art[v * n.K.S + u] : 0; int a = 255 - (int)(p >> 24);
                    dst[(long)(y + ay) * w + x + ax] = Rgb((int)(p >> 16 & 255) + (int)(b >> 16 & 255) * a / 255, (int)(p >> 8 & 255) + (int)(b >> 8 & 255) * a / 255, (int)(p & 255) + (int)(b & 255) * a / 255);
                }
            }
    }

    void Put(KnownIcon k, int w, int hi, int cx, int cy)
    {
        if (InHeader(k, w, hi, cx, cy)) { Release(w, hi, cx, cy, k.S); return; }
        // The light tile around a large picture belongs to the tile, not to the picture.
        if (k.S > 2 * Sz)
            for (int y = Math.Max(0, cy - Z(6)); y < Math.Min(hi, cy + k.S + Z(6)); y++) for (int x = Math.Max(0, cx - Z(34)); x < Math.Min(w, cx + k.S + Z(34)); x++)
            { int i = y * w + x; if (keep[i] == 1 && Luma(px[i]) > 190 && Chroma(px[i]) < 12) { keep[i] = New; res[i] = Dark(px[i]); } }
        // The panel under the icon, taken next to it.
        int dx = k.S == Sz && k.W < Z(13) && k.H < Z(13) && k.X > Z(3) ? k.X : Math.Min(0, k.X); uint b = Beside(w, cx, cy + 2, dx); if (b == None) b = cx > 3 ? bg[(cy + 2) * w + cx - 2 + dx] : bg[(cy + 2) * w + cx + k.S - 1]; uint d = Dark(b);
        // The rest of a cell or a tab that is too small to count as a panel.
        if (k.S == Sz)
            for (int y = Math.Max(0, cy - Z(3)); y < Math.Min(hi, cy + k.S + Z(3)); y++) for (int x = Math.Max(0, cx - Z(7)); x < Math.Min(w, cx + k.S + Z(9)); x++)
            {
                int i = y * w + x; uint c = px[i]; if (x > cx + Z(14) && SelBlue(c)) break; if (keep[i] == New) continue;
                if (c == b && b != None || (c != 0xFFFFFF && Luma(c) > 225 && Chroma(c) < 4 && Luma(b) > 225 && Chroma(b) < 4)) { keep[i] = New; res[i] = Dark(c); }
            }
        for (int y = Math.Max(-cy, Math.Min(0, k.Y - 1)), ye = Math.Min(hi - cy, Math.Max(k.S, k.Y + k.H + 1)); y < ye; y++)
        {
            // Tabs have a gradient: every row continues its own color.
            uint e = cy + y < 0 || cy + y >= hi ? None : Beside(w, cx, cy + y, dx); if (e == None) e = cx > 3 ? px[(cy + y) * w + cx - 2 + dx] : b;
            uint dr = Hover(e) || (Math.Abs(Luma(e) - Luma(b)) < (k.S > 2 * Sz ? 90 : 30) && (Chroma(e) < 12 || Chroma(b) >= 12)) ? Dark(e) : d;
            for (int x = Math.Max(-cx, Math.Min(0, k.X - 1)), xe = Math.Min(w - cx, Math.Max(k.S, k.X + k.W + 1)); x < xe; x++)
            {
                int i = (cy + y) * w + cx + x;
                bool box = x >= k.X && x < k.X + k.W && y >= k.Y && y < k.Y + k.H, rim = !box && x >= k.X - 1 && x <= k.X + k.W && y >= k.Y - 1 && y <= k.Y + k.H && Luma(px[i]) > 150 && Chroma(px[i]) < 12 || !box && k.S == 2 * Sz && SelBlue(e) && x >= k.X && x <= k.X + k.W && y >= k.Y && y <= k.Y + k.H; // shadows
                bool cell = x >= 0 && y >= 0 && x < k.S && y < k.S; // some originals are a little larger
                uint c = cell ? k.Art[y * k.S + x] : 0; int a = 255 - (int)(c >> 24);
                if (!box && !rim && (a == 255 || px[i] != e)) continue;
                keep[i] = New;
                res[i] = Rgb((int)(c >> 16 & 255) + (int)(dr >> 16) * a / 255, (int)(c >> 8 & 255) + (int)(dr >> 8 & 255) * a / 255, (int)(c & 255) + (int)(dr & 255) * a / 255);
            }
        }
        if (k.S == Sz) Release(w, hi, cx, cy, k.S);
    }

    // Letters and gradients that were taken for a part of the old icon are free again.
    readonly Stack<int> todo = new Stack<int>();
    static bool Old(byte k) { return k != 0 && k != New; }
    bool Loose(int i) { return Old(keep[i]); }
    void Release(int w, int h, int cx, int cy, int s)
    {
        todo.Clear(); int x0 = Math.Max(0, cx - Z(10)), x1 = Math.Min(w - 1, cx + s + Z(14)), y0 = Math.Max(0, cy - 1), y1 = Math.Min(h - 1, cy + s);
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (Loose(y * w + x)) { keep[y * w + x] = 0; todo.Push(y * w + x); }
        for (int n = 0; todo.Count > 0 && n < 20000; n++)
        {
            int i = todo.Pop(), x = i % w, y = i / w;
            if (x > 0 && Loose(i - 1)) { keep[i - 1] = 0; todo.Push(i - 1); }
            if (x < w - 1 && Loose(i + 1)) { keep[i + 1] = 0; todo.Push(i + 1); }
            if (y > y0 && Loose(i - w)) { keep[i - w] = 0; todo.Push(i - w); }
            if (y < y1 && Loose(i + w)) { keep[i + w] = 0; todo.Push(i + w); }
        }
    }

    // True when panel color b is close on both sides, as around letters.
    bool Inside(int i, int x, int w, uint b, bool upright = false)
    {
        bool l = false, r = false;
        for (int k = 1; k <= 24; k++) { if (k <= x && px[i - k] == b && (b != 0 || kind[lab[i - k]] == Panel)) l = true; if (x + k < w && px[i + k] == b && (b != 0 || kind[lab[i + k]] == Panel)) r = true; } // black letters beside a black area do not count
        if (l && r) return true;
        if (upright && Sz > 20 && (l || r) && Luma(px[i]) >= 245) { bool u = false, v = false; for (int k = 1; k <= 24; k++) { int a = i - k * w, e = i + k * w; if (a >= 0 && px[a] == b) u = true; if (e < px.Length && px[e] == b) v = true; } return u && v; } // letters of a vertical word: the panel above and below
        return false;
    }

    const byte Panel = 1, Line = 2;
    const uint None = 0xFF000000;       // no panel found in this row

    // Areas that are dark or strongly colored already keep their colors, with everything on them.
    static bool Native(uint c) { int y = Luma(c); return y < 110 || (y < 130 && Chroma(c) > 14) || (y < 150 && Chroma(c) > 80); }

    static uint Rgb(int r, int g, int b)
    {
        return (uint)((r < 0 ? 0 : r > 255 ? 255 : r) << 16 | (g < 0 ? 0 : g > 255 ? 255 : g) << 8 | (b < 0 ? 0 : b > 255 ? 255 : b));
    }

    // Dark theme color of a panel: hue stays, the brightness picks the tone.
    uint Dark(uint c)
    {
        if (Hover(c)) { int q = (int)(c >> 16) - 50; return Mix(0x2A4F8E, 0x35639F, q, 190); }
        if (c == SelectedCell) return 0x243B74;
        if (c == Rlo) return 0x1B5E3B;
        if (Native(c)) return c;
        int y = Luma(c); uint t = tone[y];
        return Rgb((int)(t >> 16) + (int)(c >> 16 & 255) - y, (int)(t >> 8 & 255) + (int)(c >> 8 & 255) - y, (int)(t & 255) + (int)(c & 255) - y);
    }

    const uint GridLine = 0x4D5A82;

    // A light line of 1 or 2 pixels between table cells: it differs from both sides in the same way.
    // Rows of a color gradient do not.
    bool Grid(int i, int x, int y, int w, int h)
    {
        uint c = px[i]; int yc = Luma(c); if (yc < 150 || Chroma(c) > 30) return false;
        return (y > 1 && y < h - 2 && Ridge(yc, Luma(px[i - w] == c ? px[i - 2 * w] : px[i - w]), Luma(px[i + w] == c ? px[i + 2 * w] : px[i + w])))
            || (x > 1 && x < w - 2 && Ridge(yc, Luma(px[i - 1] == c ? px[i - 2] : px[i - 1]), Luma(px[i + 1] == c ? px[i + 2] : px[i + 1])));
    }

    static bool Ridge(int c, int a, int b) { return a >= 110 && b >= 110 && ((c - a >= 5 && c - b >= 5) || (a - c >= 5 && b - c >= 5)); }

    // A table line that runs into a white cell and so belongs to its area: grey cells of one color along both sides.
    bool Cells(int i, int x, int y, int w, int h)
    {
        if (x < 9 || y < 9 || x > w - 10 || y > h - 10) return false;
        return Along(i, 1, w) || Along(i, w, 1);
    }
    bool Along(int i, int step, int side)
    {
        uint a = px[i - side], b = px[i + side]; if (a == 0xFFFFFF || b == 0xFFFFFF || Luma(a) < 150 || Luma(b) < 150 || Chroma(a) > 12 || Chroma(b) > 12) return false;
        int f = 0, g = 0; while (f < 9 && px[i + f * step] == 0xFFFFFF && px[i + f * step - side] == a && px[i + f * step + side] == b) f++; while (g < 9 && px[i - g * step] == 0xFFFFFF && px[i - g * step - side] == a && px[i - g * step + side] == b) g++;
        return f + g >= 10;
    }

    // Long thin lines: window seams and table grids are quiet, drawing lines stay clear.
    uint LineColor(uint c, uint b)
    {
        if (c == 0x1B2030) return 0x10141F;
        if (Native(b)) return Luma(c) >= 110 ? Dark(c) : c;
        return Chroma(c) > 40 || Luma(c) < 100 ? Convert(c, c, c, true, b) : Dark(c);
    }

    // Text and drawings on a panel of color b. Dark and light swap, the hue stays:
    // 1 - input + 2 * color, where color is the input without its brightness. The result is
    // stretched so that the panel becomes its dark color and black becomes white.
    // Color is averaged over neighbours of similar brightness, so the colored edges of
    // ClearType text stay correct and letters stay sharp.
    uint Convert(uint c, uint l, uint n, bool flat, uint b)
    {
        if (Native(b)) return c;
        uint d = Dark(b); int yb = Luma(b), yc = Luma(c);
        int b0 = (int)(c & 255), g0 = (int)(c >> 8 & 255), r0 = (int)(c >> 16);
        int dr = (int)(d >> 16), dg = (int)(d >> 8 & 255), db = (int)(d & 255);
        if (yc > yb + 2 && Chroma(c) < 60)
        {
            // Light text on a grey title bar stays light. Elsewhere lighter means a nested panel.
            if (yb >= 190) return Dark(c);
            int br = (int)(b >> 16), bg0 = (int)(b >> 8 & 255), bb = (int)(b & 255);
            return Rgb(dr + (r0 - br) * (255 - dr) / Math.Max(1, 255 - br), dg + (g0 - bg0) * (255 - dg) / Math.Max(1, 255 - bg0), db + (b0 - bb) * (255 - db) / Math.Max(1, 255 - bb));
        }
        int wt = 256, cr = 256 * (r0 - yc), cg = 256 * (g0 - yc), cb = 256 * (b0 - yc);
        if (!flat) { Add(l, yc, ref wt, ref cr, ref cg, ref cb); Add(n, yc, ref wt, ref cr, ref cg, ref cb); }
        return Rgb(Stretch(255 - r0 + 2 * cr / wt, (int)(b >> 16), yb, dr), Stretch(255 - g0 + 2 * cg / wt, (int)(b >> 8 & 255), yb, dg), Stretch(255 - b0 + 2 * cb / wt, (int)(b & 255), yb, db));
    }

    static int Stretch(int v, int b, int yb, int d)
    {
        int z = 255 - b + 2 * (b - yb); if (z > 200) z = 200;
        int k = Math.Max(0, Math.Min(256, (v - z) * 256 / (255 - z)));
        k += k * (256 - k) / 900; // thin and grey letters get a little stronger
        return d + k * (255 - d) / 256;
    }

    static void Add(uint p, int yc, ref int wt, ref int cr, ref int cg, ref int cb)
    {
        int y = Luma(p), k = 256 - 2 * Math.Abs(y - yc);
        if (k <= 0) return;
        wt += k; cr += k * ((int)(p >> 16 & 255) - y); cg += k * ((int)(p >> 8 & 255) - y); cb += k * ((int)(p & 255) - y);
    }

    // Finds the panel color behind every pixel.
    void Backgrounds(int w, int h)
    {
        Array.Clear(solid, 0, count);
        for (int y = 4; y < h; y++)
            for (int x = 4, i = y * w + 4; x < w; x++, i++)
            {
                int r = lab[i];
                if (!solid[r] && lab[i - 4] == r && lab[i - 4 * w] == r && lab[i - 4 * w - 4] == r && lab[i - 2 * w - 2] == r) solid[r] = true;
            }
        for (int r = 0; r < count; r++)
        {
            kind[r] = 0; if (par[r] != r) continue;
            bool big = Big(r, w, h); if (!big && !Cell(r, w)) continue;
            int rw = maxx[r] - minx[r] + 1, rh = maxy[r] - miny[r] + 1, m = Math.Min(rw, rh);
            // Frames and drawing lines have no solid 5x5 spot.
            // The black lines of a step sequence are thick, but they fill only a small part of their place.
            if (solid[r] && m >= 6 && !(col[r] == 0 && area[r] < 12000 && area[r] * 4 < rw * rh && OnWhite(r, w))) kind[r] = Panel;
            else if (big) kind[r] = Line;
        }
        // Nearest panel in four directions, at most Reach pixels away: two sweeps over the picture.
        int n = w * h;
        for (int i = 0, y = 0; y < h; y++) for (int x = 0; x < w; x++, i++)
        {
            if (kind[lab[i]] == Panel) { bg[i] = px[i]; dist[i] = 0; continue; }
            int e = Reach; uint b = None;
            if (x > 0 && dist[i - 1] + 1 < e) { e = dist[i - 1] + 1; b = bg[i - 1]; }
            if (y > 0 && dist[i - w] + 1 < e) { e = dist[i - w] + 1; b = bg[i - w]; }
            dist[i] = e; bg[i] = b;
        }
        for (int i = n - 1, y = h - 1; y >= 0; y--) for (int x = w - 1; x >= 0; x--, i--)
        {
            int e = dist[i]; if (e == 0) continue;
            if (x < w - 1 && dist[i + 1] + 1 < e) { e = dist[i + 1] + 1; bg[i] = bg[i + 1]; }
            if (y < h - 1 && dist[i + w] + 1 < e) { e = dist[i + w] + 1; bg[i] = bg[i + w]; }
            dist[i] = e; if (bg[i] == None) bg[i] = 0xE0E0E0;
        }
        // Everything on a selected text belongs to the selection, also the last letter at its edge.
        for (int r = 0; r < count; r++)
        {
            if (par[r] != r || col[r] != Selection || kind[r] != Panel || maxy[r] - miny[r] > 40) continue;
            for (int y = miny[r]; y <= maxy[r]; y++) for (int x = minx[r]; x <= maxx[r]; x++) { int i = y * w + x; if (kind[lab[i]] != Panel) { bg[i] = Selection; dist[i] = Marked; } }
        }
    }
    const int Reach = 40, Marked = -7;
    const uint Selection = 0x3366D3;

    // Which rare colors this block has: a pass that starts from one of them is left out when it is missing.
    bool hasBar, hasBlack, hasStep, hasDesk, hasHover, hasEdge, hasLine;
    void Colors(int n)
    {
        hasBar = hasBlack = hasStep = hasDesk = hasHover = hasEdge = hasLine = false; uint last = None;
        for (int i = 0; i < n; i++)
        {
            uint c = px[i]; if (c == last) continue; last = c;
            if (c == Bar) hasBar = true; else if (c == 0) hasBlack = true; else if (c == 0xF6F6F7 || c == 0x8E92A6) hasStep = true; else if (c == 0x1B2030) hasEdge = true; else if (c == 0x8A8A8A) hasLine = true;
            else if (!hasDesk && c < 0x500000 && Desk(c)) hasDesk = true; else if (!hasHover && (c & 255) >= 218 && Hover(c)) hasHover = true;
        }
    }

    // Connected one-color regions. Large ones are background, the rest is foreground.
    void Regions(int w, int h)
    {
        int cnt = 0;
        for (int y = 0; y < h; y++)
            for (int x = 0, i = y * w; x < w; x++, i++)
            {
                uint c = px[i];
                if (x > 0 && y > 0 && px[i - 1] == c && px[i - w] == c && lab[i - 1] == lab[i - w]) { int q0 = Find(lab[i - 1]); lab[i] = q0; area[q0]++; if (y > maxy[q0]) maxy[q0] = y; continue; } // inside of an area
                int a = x > 0 && px[i - 1] == c ? Find(lab[i - 1]) : -1, b = y > 0 && px[i - w] == c ? Find(lab[i - w]) : -1;
                int r;
                if (a < 0 && b < 0) { r = cnt++; par[r] = r; col[r] = c; minx[r] = maxx[r] = x; miny[r] = maxy[r] = y; area[r] = 0; }
                else if (a < 0) r = b;
                else if (b < 0 || a == b) r = a;
                else
                {
                    r = Math.Min(a, b); int q = Math.Max(a, b); par[q] = r; area[r] += area[q];
                    minx[r] = Math.Min(minx[r], minx[q]); maxx[r] = Math.Max(maxx[r], maxx[q]); miny[r] = Math.Min(miny[r], miny[q]); maxy[r] = Math.Max(maxy[r], maxy[q]);
                }
                lab[i] = r; area[r]++;
                if (x < minx[r]) minx[r] = x; if (x > maxx[r]) maxx[r] = x; if (y > maxy[r]) maxy[r] = y;
            }
        HashSet<uint> back = new HashSet<uint>();
        for (int r = 0; r < cnt; r++) if (par[r] == r && Big(r, w, h) && area[r] > 400) back.Add(col[r]);
        for (int r = 0; r < cnt; r++) if (par[r] == r) stack[r] = Big(r, w, h) || (back.Contains(col[r]) && area[r] < 40) || Cell(r, w) || GradientRow(r) ? 0 : 1;
        for (int r = 0; r < cnt; r++) par[r] = par[par[r]]; // a parent has always the smaller number
        for (int i = 0; i < w * h; i++) { int r = par[lab[i]]; lab[i] = r; fg[i] = (byte)stack[r]; }
        count = cnt;
    }
    int count;

    bool Big(int r, int w, int h)
    {
        return maxx[r] - minx[r] >= BigSide || maxy[r] - miny[r] >= BigSide || minx[r] == 0 || miny[r] == 0 || maxx[r] == w - 1 || maxy[r] == h - 1;
    }

    // A piece of a light gradient between letters: one or two rows high, wider than high.
    bool GradientRow(int r)
    {
        int rw = maxx[r] - minx[r] + 1, rh = maxy[r] - miny[r] + 1; if (Luma(col[r]) <= 170) return false;
        return (rh <= 2 && rw > rh && Chroma(col[r]) < 50) || (rh <= 4 && rw >= 3 * rh && Chroma(col[r]) < 10);
    }

    // A light part that lies completely inside the analyzed area and is not larger than a photo of a device.
    bool Within(int r, int w, int h)
    {
        return minx[r] > 0 && miny[r] > 0 && maxx[r] < w - 1 && maxy[r] < h - 1 && maxx[r] - minx[r] < 110 && maxy[r] - miny[r] < 110 && Luma(col[r]) > 225;
    }

    // Canvas between two grid lines is a low full rectangle, the white ground of a photo is not.
    bool Photo(int r) { int a = maxx[r] - minx[r] + 1, b = maxy[r] - miny[r] + 1; return b >= 14 || area[r] < a * b; }

    // Light areas between two parts of a housing, above and below, belong to the picture too.
    void Enclosed(int w, int h)
    {
        for (int x = 0; x < w; x++)
        {
            int last = -1;
            for (int y = 0; y < h; y++)
            {
                int i = y * w + x; if (keep[i] != 1) continue;
                if (last >= 0 && y - last > 1 && y - last <= Pad && (Edge(last, x - 2, w) || Edge(last, x + 2, w)) && Near(last, -1, x, w, h) && Near(y, 1, x, w, h))
                    if (!Header(last + 1, y, x, w)) for (int v = last + 1; v < y; v++) if (Luma(px[v * w + x]) > 235 || Luma(px[v * w + x]) < 190) { keep[v * w + x] = Filled; seen[v * w + x] = 1; }
                last = y;
            }
        }
        for (int i = 0; i < w * h; i++) if (keep[i] == Filled) keep[i] = 1;
    }

    // Mostly the light color of a slot header: the dark parts are the slot number, not a picture.
    bool Header(int y0, int y1, int x, int w) { int n = 0; for (int y = y0; y < y1; y++) { int l = Luma(px[y * w + x]); if (l >= 190 && l <= 235) n++; } return n * 2 > y1 - y0; }

    const byte Filled = 9;

    // The upper edge of a photo is horizontal.
    bool Edge(int y, int x, int w) { return x >= 0 && x < w && keep[y * w + x] == 1 && keep[(y + 1) * w + x] != 1; }

    // A photo can have a thin frame of its own.
    bool Near(int y, int step, int x, int w, int h)
    {
        for (int k = 0; k < 4; k++, y += step) if (y >= 0 && y < h && Housing(px[y * w + x])) return true;
        return false;
    }

    const uint EmptySlots = 0xA3A6B8; // collapsed slots of a rack
    const uint Unfocused = 0x888F9E; // selected symbol of a network while another window part has the focus

    // The dark picture with gears that TIA shows while no editor is open.
    static bool Desk(uint c) { int r = (int)(c >> 16), g = (int)(c >> 8 & 255), b = (int)(c & 255); return r >= 0x2E && r <= 0x4C && g - r >= 6 && g - r <= 13 && b - r >= 26 && b - r <= 48; }

    static bool DeskPart(uint c) { int r = (int)(c >> 16), g = (int)(c >> 8 & 255), b = (int)(c & 255); return r >= 0x28 && r <= 0x58 && g - r >= 3 && g - r <= 16 && b - r >= 18 && b - r <= 52; }

    // That picture is dark already and stays as it is.
    void DeskPicture(int w, int h)
    {
        if (!hasDesk) return;
        int top = 0, n = w * h;
        for (int i = 0; i < n; i++) if (Desk(px[i]) && area[lab[i]] >= 300 && maxx[lab[i]] - minx[lab[i]] >= 20) { keep[i] = New; res[i] = px[i]; seen[i] = 1; stack[top++] = i; }
        while (top > 0)
        {
            int i = stack[--top], x = i % w, y = i / w;
            for (int k = 0; k < 4; k++)
            {
                int u = x + (k == 0 ? 1 : k == 1 ? -1 : 0), v = y + (k == 2 ? 1 : k == 3 ? -1 : 0); if (u < 0 || v < 0 || u >= w || v >= h) continue;
                int j = v * w + u; if (keep[j] != 0 || !DeskPart(px[j])) continue;
                keep[j] = New; res[j] = px[j]; seen[j] = 1; stack[top++] = j;
            }
        }
    }

    static bool Housing(uint c) { int y = Luma(c), ch = Chroma(c); return !Desk(c) && y >= 60 && y <= 180 && ch >= 12 && ch <= 60 && (c & 255) >= (c >> 16) + 10; }

    // Pictures of devices (grey-blue housings) keep their colors, with all parts that touch them.
    void Devices(int w, int h)
    {
        int top = 0, n = w * h;
        // The test is made once for every region.
        bool some = false;
        for (int r = 0; r < count; r++)
        {
            house[r] = false; if (par[r] != r) continue; uint c = col[r]; int y = Luma(c), ch = Chroma(c);
            if (c == EmptySlots || c == Unfocused || !solid[r] || Desk(c) || y < 60 || y > 180 || ch < 12 || ch > 60 || (c & 255) < (c >> 16) + 10 || area[r] < 150 || Math.Max(maxx[r] - minx[r], maxy[r] - miny[r]) < 20) continue;
            house[r] = some = true;
        }
        if (!some) return;
        for (int i = 0; i < n; i++) if (house[lab[i]]) { keep[i] = 1; seen[i] = 1; stack[top++] = i; }
        if (top == 0) return;
        while (top > 0)
        {
            int i = stack[--top], x = i % w, y = i / w;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            {
                int u = x + dx, v = y + dy; if (u < 0 || v < 0 || u >= w || v >= h) continue;
                int j = v * w + u; if (keep[j] != 0) continue;
                int r = lab[j], l = Luma(px[j]);
                if (((kind[r] == Panel || (l > 225 && area[r] >= 60)) && l > 150 && !(Photo(r) && Within(r, w, h))) || (kind[r] == Line && (l > 190 || Chroma(px[j]) > 100))) continue;
                if (l > 195 && l <= 225 && area[r] >= 20 && Chroma(px[j]) < 20) continue; // body of a device box in the network view
                if (px[j] == 0x1B2030 || px[j] == EmptySlots) continue; // frame of a TIA pane
                if (l > 195 && Chroma(px[j]) < 20 && maxx[r] - minx[r] < 4 && maxy[r] - miny[r] >= 5) continue; // a strip of the canvas beside a picture
                keep[j] = 1; seen[j] = 1; stack[top++] = j;
            }
        }
        Enclosed(w, h);
    }

    // A table cell around an icon: a light box that owns its corners.
    // Black lines drawn on white paper, not a black outline of a picture on grey.
    bool OnWhite(int r, int w)
    {
        int white = 0, all = 0;
        for (int y = miny[r]; y <= maxy[r]; y++) for (int x = Math.Max(1, minx[r]); x <= maxx[r]; x++)
        {
            int i = y * w + x; if (px[i] != 0 || px[i - 1] == 0) continue;
            all++; if (px[i - 1] == 0xFFFFFF) white++;
        }
        return white * 2 > all;
    }

    const uint Rlo = 0xC6FFD6; // result column of the STL status
    bool Cell(int r, int w)
    {
        bool sel = col[r] == 0x3366D3; if (maxx[r] - minx[r] < (sel ? 11 : 17) || maxy[r] - miny[r] < (sel ? 13 : 17) || (!sel && ((Chroma(col[r]) > 30 && col[r] != 0xC1CEE9 && col[r] != 0xB5C1DF && col[r] != Rlo) || Luma(col[r]) < 120))) return false;
        uint c = col[r]; int n = 0;
        if (px[miny[r] * w + minx[r]] == c) n++; if (px[miny[r] * w + maxx[r]] == c) n++;
        if (px[maxy[r] * w + minx[r]] == c) n++; if (px[maxy[r] * w + maxx[r]] == c) n++;
        return n >= 3; // grid lines can cut one corner
    }

    // Color samples: small filled rectangles of one color.
    // Pass 1 counts vivid ones by size: in a palette grey samples have the same size as vivid ones.
    void Samples(int w, int h)
    {
        Dictionary<int, int> sizes = new Dictionary<int, int>();
        for (int pass = 0; pass < 2; pass++)
        for (int r = 0; r < count; r++)
        {
            if (par[r] != r) continue;
            int rw = maxx[r] - minx[r] + 1, rh = maxy[r] - miny[r] + 1;
            if (rw < 8 || rh < 8 || rw > 44 || rh > 32 || area[r] != rw * rh || Big(r, w, h)) continue;
            int x0 = minx[r] - 1, x1 = maxx[r] + 1, y0 = miny[r] - 1, y1 = maxy[r] + 1;
            // The frame around a sample is darker than the sample and than table lines.
            int dk = 0, all = 2 * (rw + rh), lim = Math.Min(170, Luma(col[r]) - 30);
            for (int x = minx[r]; x <= maxx[r]; x++) { if (Luma(px[y0 * w + x]) < lim) dk++; if (Luma(px[y1 * w + x]) < lim) dk++; }
            for (int y = miny[r]; y <= maxy[r]; y++) { if (Luma(px[y * w + x0]) < lim) dk++; if (Luma(px[y * w + x1]) < lim) dk++; }
            bool cutoff = minx[r] < 2 || miny[r] < 2 || maxx[r] > w - 3 || maxy[r] > h - 3; // only a part of it is in this block
            bool frame = !cutoff && dk * 10 >= all * 9;
            bool vivid = Chroma(col[r]) > 60, dark = Luma(col[r]) < 60;
            int size = rw * 256 + rh, same; sizes.TryGetValue(size, out same);
            if (keep[miny[r] * w + minx[r]] == 1) continue; // a part of a device picture
            if (pass == 0) { if (vivid) sizes[size] = same + 1; continue; }
            int inner; // a grey sample merges with its grey frame and is 2 pixels larger
            sizes.TryGetValue((rw - 2) * 256 + rh - 2, out inner);
            if (same >= 4 || (inner >= 4 && Chroma(col[r]) < 20)) vivid = true;
            if (!cutoff && x0 > 5 && px[(miny[r] + maxy[r]) / 2 * w + x0] == 0xFFFFFF && px[(miny[r] + maxy[r]) / 2 * w + x0 - 4] == 0x8A8A8A && px[y0 * w + x0 + 5] == 0x8A8A8A && px[y1 * w + x0 + 5] == 0x8A8A8A) vivid = true; // at the left end of a dropdown field
            if (!vivid && !dark && x0 > 0 && y0 > 0 && px[(y0 - 1) * w + x0 - 1] == col[r]) continue; // an empty disabled field
            if (!vivid && !dark && !(frame && rw * 10 >= rh * 12)) continue;
            for (int y = miny[r]; y <= maxy[r]; y++) for (int x = minx[r]; x <= maxx[r]; x++) { keep[y * w + x] = 1; seen[y * w + x] = 1; }
            // A grey outline keeps a sample visible on the dark panel.
            for (int x = x0; x <= x1; x++) keep[y0 * w + x] = keep[y1 * w + x] = 2;
            for (int y = y0; y <= y1; y++) keep[y * w + x0] = keep[y * w + x1] = 2;
            // The narrow white strip between the frame of a dropdown field and its sample.
            if (x0 > 8 && px[(miny[r] + maxy[r]) / 2 * w + x0] == 0xFFFFFF)
                for (int y = miny[r]; y <= maxy[r]; y++)
                {
                    int n = 1; while (n < 8 && px[y * w + x0 - n] == 0xFFFFFF) n++;
                    if (n < 8) for (int k = 1; k < n; k++) { keep[y * w + x0 - k] = New; res[y * w + x0 - k] = Dark(0xFFFFFF); seen[y * w + x0 - k] = 1; }
                }
        }
    }

    // Icons: compact colored figures with a solid body. Letters are too thin to have one.
    void Icons(int w, int h)
    {
        Array.Clear(core, 0, w * h);
        for (int y = 1; y < h - 1; y++)
            for (int x = 1, i = y * w + 1; x < w - 1; x++, i++)
                if (fg[i] != 0 && fg[i - 1] != 0 && fg[i + 1] != 0 && fg[i - w] != 0 && fg[i + w] != 0 && fg[i - w - 1] != 0 && fg[i - w + 1] != 0 && fg[i + w - 1] != 0 && fg[i + w + 1] != 0) core[i] = 1;
        for (int i0 = 0; i0 < w * h; i0++)
        {
            if (core[i0] != 1 || seen[i0] != 0) continue;
            // Solid body. Parts up to 2 pixels apart belong together.
            int top = 0, head = 0, bx0 = w, bx1 = 0, by0 = h, by1 = 0;
            stack[top++] = i0; core[i0] = 2;
            while (head < top)
            {
                int i = stack[head++], x = i % w, y = i / w;
                if (x < bx0) bx0 = x; if (x > bx1) bx1 = x; if (y < by0) by0 = y; if (y > by1) by1 = y;
                for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++)
                {
                    int u = x + dx, v = y + dy; if (u < 0 || v < 0 || u >= w || v >= h) continue;
                    int j = v * w + u; if (core[j] == 1) { core[j] = 2; stack[top++] = j; }
                }
            }
            int bw = bx1 - bx0 + 1, bh = by1 - by0 + 1;
            if (bw < 4 || bh < 4 || bw > MaxIcon || bh > MaxIcon || top < 20) continue;
            Icon(w, h, Math.Max(0, bx0 - 5), Math.Max(0, by0 - 5), Math.Min(w - 1, bx1 + 5), Math.Min(h - 1, by1 + 5), top);
        }
    }

    // True when a figure is drawn with one color on its panel, like a colored word.
    bool OneInk(int n)
    {
        uint b = bg[stack[0]], f = b; int far = 0, off = 0;
        for (int k = 0; k < n; k++) { int e = Sq(px[stack[k]], b); if (e > far) { far = e; f = px[stack[k]]; } }
        if (far == 0) return false;
        for (int k = 0; k < n; k++)
        {
            uint p = px[stack[k]]; long dot = 0;
            for (int s = 0; s <= 16; s += 8) dot += ((int)(p >> s & 255) - (int)(b >> s & 255)) * ((int)(f >> s & 255) - (int)(b >> s & 255));
            if (Sq(p, b) - dot * dot / far > 2500 && !Between(p, b, f)) off++; // ClearType letters: every channel lies between ink and panel
        }
        return off * 10 < n;
    }

    static bool Between(uint p, uint b, uint f)
    {
        for (int s = 0; s <= 16; s += 8) { int v = (int)(p >> s & 255), x = (int)(b >> s & 255), y = (int)(f >> s & 255); if (v < Math.Min(x, y) - 8 || v > Math.Max(x, y) + 8) return false; }
        return true;
    }

    // True when more of the same ink follows closely on the left or right: the figure is a part of a colored word.
    bool Word(int n, int w, int x0, int y0, int x1, int y1)
    {
        uint b = bg[stack[0]], f = b; int far = 0, a = int.MaxValue, e = -1, t = int.MaxValue, u = -1;
        for (int k = 0; k < n; k++)
        {
            int i = stack[k], x = i % w, y = i / w, q = Sq(px[i], b); if (q > far) { far = q; f = px[i]; }
            if (x < a) a = x; if (x > e) e = x; if (y < t) t = y; if (y > u) u = y;
        }
        if (far < 4000 || u - t > 24) return false;
        for (int side = 0; side < 2; side++)
        {
            int hit = 0, from = side == 0 ? Math.Max(0, a - 3) : e + 1, to = side == 0 ? a - 1 : Math.Min(w - 1, e + 3);
            for (int y = t; y <= u; y++) for (int x = from; x <= to; x++) if (fg[y * w + x] != 0 && Sq(px[y * w + x], f) < 4000) hit++;
            if (hit >= 4) return true;
        }
        return false;
    }

    static int Sq(uint a, uint b) { int r = (int)(a >> 16 & 255) - (int)(b >> 16 & 255), g = (int)(a >> 8 & 255) - (int)(b >> 8 & 255), c = (int)(a & 255) - (int)(b & 255); return r * r + g * g + c * c; }

    readonly int[] left = new int[128], right = new int[128], up = new int[128], down = new int[128];

    // An absolute address such as %M0.0: bold letters of one ink that touch each other. Every channel lies between ink and panel.
    bool Address(int w, int h, int x0, int y0, int x1, int y1)
    {
        const int Ink = 0x99; int full = 0, all = 0, off = 0;
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
        {
            int i = y * w + x; uint c = px[i], b = bg[i]; if (c == 0x009999) full++; if (c == b) continue; all++;
            if ((c >> 16 & 255) > (b >> 16 & 255) + 8 || (c >> 8 & 255) < Ink - 4 || (c & 255) < Ink - 4) off++;
        }
        return full >= 4 && off * 12 < all;
    }

    void Icon(int w, int h, int x0, int y0, int x1, int y1, int top)
    {
        if (Address(w, h, x0, y0, x1, y1)) return;
        // Real color of the solid body. The colored edges of ClearType letters cancel out over 7 pixels.
        int vivid = 0, body = top;
        for (int k = 0; k < top; k++)
        {
            int i = stack[k], x = i % w, a0 = i - Math.Min(3, x), a1 = i + Math.Min(3, w - 1 - x), r = 0, g = 0, b = 0, m = a1 - a0 + 1;
            for (int j = a0; j <= a1; j++) { uint c = px[j]; r += (int)(c >> 16 & 255); g += (int)(c >> 8 & 255); b += (int)(c & 255); }
            int lim = 36 + Chroma(bg[i]) / 2; // letters on a colored row are mixed with its color
            if (Chroma(r / m, g / m, b / m) > lim && Chroma(px[i]) > lim) vivid++;
        }
        // Add the thin parts connected to the body (stack already holds the body).
        for (int k = 0; k < top; k++) seen[stack[k]] = 3;
        for (int head = 0; head < top; head++)
        {
            int i = stack[head], x = i % w, y = i / w;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            {
                int u = x + dx, v = y + dy; if (u < x0 || v < y0 || u > x1 || v > y1) continue;
                int j = v * w + u; if (fg[j] != 0 && seen[j] != 3) { seen[j] = 3; stack[top++] = j; }
            }
        }
        if (vivid >= 8 || Hover(bg[(y0 + y1) / 2 * w + x0])) figures.Add(new int[] { x0 + 4, y0 + 4, x1 - 4, y1 - 4, 0 });
        else if (Framed(w, h, x0 + 4, y0 + 4, x1 - 4, y1 - 4)) figures.Add(new int[] { x0 + 4, y0 + 4, x1 - 4, y1 - 4, 1 });
        int bw = x1 - x0 + 1, bh = y1 - y0 + 1;
        for (int k = 0; k < bw; k++) { up[k] = int.MaxValue; down[k] = -1; }
        for (int k = 0; k < bh; k++) { left[k] = int.MaxValue; right[k] = -1; }
        for (int k = 0; k < top; k++)
        {
            int i = stack[k], x = i % w, y = i / w;
            if (x < left[y - y0]) left[y - y0] = x; if (x > right[y - y0]) right[y - y0] = x;
            if (y < up[x - x0]) up[x - x0] = y; if (y > down[x - x0]) down[x - x0] = y;
        }
        // A nearly black figure would disappear on the dark panel, so it is recolored like text.
        int black = 0, bright = 0;
        for (int k = 0; k < top; k++) { uint c = px[stack[k]]; if (Luma(c) < 75 && Chroma(c) < 110) black++; if (Chroma(c) > 80) bright++; }
        bool ok = black * 2 < top && (black * 4 < top || bright * 5 >= top) && vivid >= 10 && vivid * 8 >= body;
        if (ok && body * 100 < 60 * (x1 - x0 - 9) * (y1 - y0 - 9) && OneInk(body)) ok = false;
        if (ok)
        {
            // A short highlighted word is a grey box with colored letters, not an icon.
            int a = int.MaxValue, b = -1, t = int.MaxValue, e = -1;
            for (int k = 0; k < bh; k++) if (right[k] >= 0) { a = Math.Min(a, left[k]); b = Math.Max(b, right[k]); t = Math.Min(t, k + y0); e = Math.Max(e, k + y0); }
            uint c = px[t * w + a];
            if (Chroma(c) < 30 && Luma(c) > 120 && c == px[t * w + b] && c == px[e * w + a] && c == px[e * w + b]
                && seen[t * w + a] == 3 && seen[t * w + b] == 3 && seen[e * w + a] == 3 && seen[e * w + b] == 3) ok = false;
        }
        if (ok && bg[(y0 + y1) / 2 * w + x0] == 0xFFF8A1 && y1 - y0 < 24) ok = false; // letters of a yellow tooltip
        if (ok && Word(top, w, x0, y0, x1, y1)) ok = false;
        if (ok && y1 - y0 < 30) { int ink = 0; for (int k = 0; k < top; k++) if (px[stack[k]] == 0x3366D3) ink++; if (ink * 5 >= top) ok = false; } // letters of a tab under the mouse
        if (ok && y1 - y0 >= 30 && x1 - x0 < 40)
        {
            // The same on a side tab: the name may hang together with a light step of the gradient of the tab.
            int ink = 0, light = 0;
            for (int k = 0; k < top; k++) { uint c = px[stack[k]]; if (c == 0x3366D3) ink++; else if (Chroma(c) < 12 && Luma(c) > 200) light++; }
            if (light * 2 >= top && ink >= 40 && ink * 4 >= top - light) ok = false;
        }
        for (int k = 0; k < top; k++) seen[stack[k]] = 1;
        if (!ok) return;
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                if (x >= left[y - y0] && x <= right[y - y0] && y >= up[x - x0] && y <= down[x - x0]) { int i = y * w + x; if (keep[i] == 0 && !Passing(i, y * w + x0, y * w + x1)) { keep[i] = Soft; res[i] = Lift(px[i]); } }
        Matte(w, x0, y0, x1, y1);
    }

    // Rows of a light gradient go on behind an icon or a letter.
    bool Passing(int i, int a, int b)
    {
        uint c = px[i]; if (c == bg[i] || (b - a > 36 && Luma(c) > Luma(bg[i]) - 14) || Luma(c) < 170 || Chroma(c) > 50) return false;
        if (Chroma(c) < 10 && GradientRow(lab[i]) && maxx[lab[i]] - minx[lab[i]] >= 3) return true;
        return (a > 0 && px[a] == c && px[a + 1] == c) || (px[b] == c && px[b - 1] == c);
    }

    const byte Soft = 5, Clear = 6, Next = 7; // icon pixel, see-through icon pixel, see-through since this pass

    // The soft edges and shadows of an icon are mixed with the light panel behind it.
    // From the outside inwards the light part is replaced by the dark panel color.
    void Matte(int w, int x0, int y0, int x1, int y1)
    {
        bool large = x1 - x0 > 36 && y1 - y0 > 36; // pictures of the toolbox are white pages: only their grey shadow is see-through
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
        {
            int i = y * w + x; uint b = bg[i];
            if (keep[i] == Soft && px[i] == b && b != 0xFFFFFF && !Native(b)) { keep[i] = Clear; res[i] = Dark(b); }
            int r = lab[i]; // a light table cell behind the icon, perhaps cut off by a menu
            if (keep[i] == Soft && Chroma(px[i]) < 12 && Luma(px[i]) > 200 && area[r] >= 60 && !Native(px[i]) && (px[i] == 0xCCCCCC || px[i] == 0xE1E1E1 || minx[r] < x0 || maxx[r] > x1 || miny[r] < y0 || maxy[r] > y1)) { keep[i] = Clear; res[i] = Dark(px[i]); }
        }
        for (int pass = 0; pass < 2; pass++)
        {
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                int i = y * w + x; uint b = bg[i];
                if (keep[i] != Soft || core[i] == 9 || Native(b)) continue;
                int ox = 0, oy = 0, n = 0;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                {
                    int u = x + dx, v = y + dy;
                    if (u < x0 || u > x1 || v < y0 || v > y1 || keep[v * w + u] == 0 || keep[v * w + u] == Clear) { ox += dx; oy += dy; n++; }
                }
                if (n == 0) continue;
                // A pixel two steps further inside shows the pure icon color.
                int fx = Math.Max(x0, Math.Min(x1, x - 2 * Math.Sign(ox))), fy = Math.Max(y0, Math.Min(y1, y - 2 * Math.Sign(oy)));
                uint f = px[fy * w + fx];
                int a = large ? Shade(px[i], b) : Alpha(px[i], b, keep[fy * w + fx] == Soft ? f : b);
                core[i] = 9; // done
                uint d = Dark(b), c = px[i]; int t = 256 - a;
                res[i] = Rgb((int)(c >> 16) - t * ((int)(b >> 16) - (int)(d >> 16)) / 256, (int)(c >> 8 & 255) - t * ((int)(b >> 8 & 255) - (int)(d >> 8 & 255)) / 256, (int)(c & 255) - t * ((int)(b & 255) - (int)(d & 255)) / 256);
                if (a > 250) res[i] = Lift(c);
                if (a < (large ? 128 : Chroma(c) > 40 ? 90 : 128)) keep[i] = Next;
            }
            bool more = false;
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (keep[y * w + x] == Next) { keep[y * w + x] = Clear; more = true; }
            if (!more) break;
        }
    }

    // How much of pixel p belongs to the icon (0..256), when b is behind it and f is the icon color.
    static int Alpha(uint p, uint b, uint f)
    {
        int best = Cover(p, b), dot = 0, len = 0, yb = Luma(b), yp = Luma(p) - yb, yf = Luma(f) - yb;
        if (Chroma(p) < 24 && yp > -8 && yp < 3) return 0; // nearly the panel itself
        // Pale icons such as a sheet of paper: only their grey shadow is see-through.
        if (f != b && (yf >= 3 || Cover(f, b) < 90) && (yp >= 3 || Chroma(p) >= 24)) return 256;
        for (int s = 0; s <= 16; s += 8)
        {
            int q = (int)(p >> s & 255) - (int)(b >> s & 255), g = (int)(f >> s & 255) - (int)(b >> s & 255);
            dot += q * g; len += g * g;
        }
        if (len > 900 && dot > 0) best = Math.Max(best, (int)Math.Min(256L, 256L * dot / len));
        return best;
    }

    static int Shade(uint p, uint b) { return p == b ? 0 : Chroma(p) < 12 && Luma(p) < Luma(b) && Luma(p) > 140 ? Cover(p, b) : 256; }

    // The least cover that can turn color b into color p.
    static int Cover(uint p, uint b)
    {
        int best = 0;
        for (int s = 0; s <= 16; s += 8)
        {
            int pc = (int)(p >> s & 255), bc = (int)(b >> s & 255);
            best = Math.Max(best, pc < bc ? (bc - pc) * 256 / bc : bc < 255 ? (pc - bc) * 256 / (255 - bc) : 0);
        }
        return best;
    }

    // Very dark blue parts of icons get a little lighter, or they would vanish on the navy panel.
    static uint Lift(uint c)
    {
        int y = Luma(c), k = y < 70 && Chroma(c) > 40 ? (70 - y) / 2 : 0;
        return Rgb((int)(c >> 16) + k, (int)(c >> 8 & 255) + k, (int)(c & 255) + k);
    }
}
