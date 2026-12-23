// Recognizes known TIA icons by sample points and provides their modern versions.
using System;
using System.Collections.Generic;
using System.Globalization;

// Two neighbour pixels that are rare elsewhere: the search starts from them.
class Anchor { public KnownIcon Icon; public int X, Y; }

// The known icons of one display scale. Key: side of a small icon (16 at 100 %, 20 at 125 %, 24 at 150 %...).
class IconGroup
{
    public readonly int Small;
    public readonly List<KnownIcon> List = new List<KnownIcon>();
    readonly Dictionary<ulong, List<Anchor>> all = new Dictionary<ulong, List<Anchor>>();
    readonly uint[] filter = new uint[2048]; // quick test by the first anchor color

    // Equal neighbours would all get the same hash code (the halves of a long cancel out), so the bits are mixed.
    static ulong Key(uint a, uint b) { return ((ulong)a << 24 ^ b) * 0x9E3779B97F4A7C15UL; }
    static int Hash(uint c) { return (int)((c * 2654435761u) >> 16); }
    public bool Maybe(uint c) { int h = Hash(c); return (filter[h >> 5] & 1u << (h & 31)) != 0; }
    public List<Anchor> Find(uint a, uint b) { List<Anchor> r; return all.TryGetValue(Key(a, b), out r) ? r : null; }

    public IconGroup(int small, string[] data)
    {
        Small = small; if (data == null) return;
        foreach (string line in data)
        {
            string[] s = line.Split(' ');
            KnownIcon k = new KnownIcon(); string[] id = s[0].Split('@'); k.Name = id[0]; k.S = id.Length > 1 ? int.Parse(id[1]) : 20;
            k.Art = IconSet.Get(k.Name, s[1] == "1", k.S); if (s[1] == "2" || s[1] == "3") k.Art = IconSet.OnTile(k.Art, k.S, s[1] == "2"); if (k.Art == null) continue;
            k.X = int.Parse(s[2]); k.Y = int.Parse(s[3]); k.W = int.Parse(s[4]); k.H = int.Parse(s[5]); k.Points = Convert.FromBase64String(s[7]); List.Add(k);
            foreach (string t in s[6].Split(','))
            {
                string[] v = t.Split(':'); Anchor n = new Anchor(); n.Icon = k; n.X = int.Parse(v[0]); n.Y = int.Parse(v[1]);
                uint a = uint.Parse(v[2], NumberStyles.HexNumber), b = uint.Parse(v[3], NumberStyles.HexNumber);
                ulong key = Key(a, b); List<Anchor> l;
                if (!all.TryGetValue(key, out l)) all[key] = l = new List<Anchor>();
                l.Add(n); int h = Hash(a); filter[h >> 5] |= 1u << (h & 31);
            }
        }
    }

    static readonly Dictionary<int, IconGroup> groups = new Dictionary<int, IconGroup>();
    // The group for a small icon side; built on first use. A scale without signatures gets an empty group: no icons are replaced there.
    public static IconGroup For(int small)
    {
        lock (groups)
        {
            IconGroup g; if (!groups.TryGetValue(small, out g)) groups[small] = g = new IconGroup(small, Signatures.For(small));
            return g;
        }
    }
}

class KnownIcon
{
    public int X, Y, W, H;                   // box inside the cell
    public byte[] Points;                    // x, y, r, g, b, kind (1 = solid, 2 = soft edge)
    public string Name;
    public int S = 20;                       // side of the cell: the small size of its scale, or twice that for the HMI Toolbox
    public uint[] Art;                       // premultiplied ARGB, S x S

    // The 125 % group, for the tools that only know that scale.
    public static List<KnownIcon> List { get { return IconGroup.For(20).List; } }
    public static bool Maybe(uint c) { return IconGroup.For(20).Maybe(c); }
    public static List<Anchor> Find(uint a, uint b) { return IconGroup.For(20).Find(a, b); }
    public static void Load() { IconGroup.For(20); }

    // px is w pixels wide; i is the top left corner of the cell.
    // under is the panel below the icon: on selected or highlighted rows the soft edges take its color.
    public int Score(uint[] px, int w, int i, uint under, int part = 12, int stop = 9999)
    {
        bool dim = (under >> 16 & 255) < 215 && (under & 255) > 190; // a selected row
        int bad = 0, soft = 0, n1 = 0, n2 = 0; // 0 is a perfect match, -1 is none
        for (int k = 0; k < Points.Length; k += 6)
        {
            uint c = px[i + Points[k + 1] * w + Points[k]];
            int d = Math.Max(Math.Abs((int)(c >> 16 & 255) - Points[k + 2]), Math.Max(Math.Abs((int)(c >> 8 & 255) - Points[k + 3]), Math.Abs((int)(c & 255) - Points[k + 4])));
            if (Points[k + 5] == 1) { n1++; if (d > 24 && !(dim && Off(c, k, 16, under) <= 24 && Off(c, k, 8, under) <= 24 && Off(c, k, 0, under) <= 24)) bad++; } // shadows take the color of the row
            else { n2++; if (Off(c, k, 16, under) > 60 || Off(c, k, 8, under) > 60 || Off(c, k, 0, under) > 60) soft++; }
            if (bad * 4 + soft >= stop) return -1;
        }
        if (S <= 20 && (bad > 0 ? n1 < 40 : n1 < 25) && soft * 12 > n2) return -1; // few solid points: no room for errors
        return bad * part <= n1 && soft * (S > 20 ? 2 : 5) <= n2 ? bad * 4 + soft : -1;
    }

    // A pale icon looks like almost any light area: the points that stand out from the panel have to be there.
    public bool Rail(uint[] px, int w, int i)
    {
        // A line that runs on beside the cell is no part of an icon.
        int[] row = new int[S]; int solid = 0, top = 0; for (int k = 0; k < Points.Length; k += 6) if (Points[k + 5] == 1) { solid++; if (++row[Points[k + 1]] > row[top]) top = Points[k + 1]; }
        if (solid >= 8 && row[top] * 10 >= solid * 3)
        {
            int o = i + top * w, n = 0; uint f = px[o + S / 2]; for (int k = -3; k < S + 3; k++) if (o + k >= 0 && o + k < px.Length && px[o + k] == f) n++;
            if (n == S + 6) return true;
        }
        return false;
    }
    public bool Weak(uint[] px, int w, int i, uint under)
    {
        if (Rail(px, w, i)) return true;
        if (Points.Length >= 40 * 6)
        {
            // A plain area is no icon: a grey color sample is as even as a pale plug is in some points.
            uint f = px[i + Points[0 + 1] * w + Points[0]]; int even = 0, own = 0, all = Points.Length / 6;
            for (int t = 0; t < 4 && even * 10 < all * 8; t++)
            {
                int z = all * (2 * t + 1) / 8 * 6; f = px[i + Points[z + 1] * w + Points[z]]; even = own = 0;
                for (int k = 0; k < Points.Length; k += 6) { if (px[i + Points[k + 1] * w + Points[k]] == f) even++; if (Math.Max(Math.Abs(Points[k + 2] - Points[z + 2]), Math.Max(Math.Abs(Points[k + 3] - Points[z + 3]), Math.Abs(Points[k + 4] - Points[z + 4]))) <= 6) own++; }
            }
            if (even * 10 >= all * 8 && own * 10 < all * 7) return true;
        }
        bool few = Points.Length < 60 * 6; int strong = 0, hit = 0, ug = (int)(under >> 8 & 255), ur = (int)(under >> 16 & 255), ub = (int)(under & 255); if (ug < 195) return false;
        for (int k = 0; k < Points.Length; k += 6)
        {
            int dr = Points[k + 2] - 236, dg = Points[k + 3] - 236, db = Points[k + 4] - 236; if (Math.Max(Math.Abs(dr), Math.Max(Math.Abs(dg), Math.Abs(db))) < 34) continue;
            uint c = px[i + Points[k + 1] * w + Points[k]]; strong++;
            uint flat = few ? 0xF0F0F0u : under; if (Off(c, k, 16, flat) <= 34 && Off(c, k, 8, flat) <= 34 && Off(c, k, 0, flat) <= 34 && Math.Max(Math.Abs((int)(c >> 16 & 255) - ur), Math.Max(Math.Abs((int)(c >> 8 & 255) - ug), Math.Abs((int)(c & 255) - ub))) >= 8) hit++;
        }
        return strong >= 10 && hit * 100 < strong * (few ? 92 : 80);
    }


    // The rows of the cell that show this icon, when the edge of a list cuts it off. Starts from row y, which fits. 0 is none.
    public int Cut(uint[] px, int w, int i, int y, uint under, out int from, out int to)
    {
        from = to = 0; if (y < 0 || y >= S) return 0;
        for (int k = 0; k < Points.Length; k += 6)
        {
            if (Points[k + 1] != y || Points[k + 5] != 1) continue; uint c = px[i + y * w + Points[k]]; // most icons fail here
            if (Math.Abs((int)(c >> 16 & 255) - Points[k + 2]) > 24 || Math.Abs((int)(c >> 8 & 255) - Points[k + 3]) > 24 || Math.Abs((int)(c & 255) - Points[k + 4]) > 24) return 0;
        }
        int[] bad = new int[S + 1], n = new int[S + 1]; int first = S, last = -1, strong = 0; from = to = 0;
        for (int k = 0; k < Points.Length; k += 6)
        {
            int r = Points[k + 1]; first = Math.Min(first, r); last = Math.Max(last, r); if (Points[k + 5] != 1) continue;
            uint c = px[i + r * w + Points[k]]; n[r]++;
            if (Math.Max(Math.Abs((int)(c >> 16 & 255) - Points[k + 2]), Math.Max(Math.Abs((int)(c >> 8 & 255) - Points[k + 3]), Math.Abs((int)(c & 255) - Points[k + 4]))) > 24) bad[r]++;
        }
        int a = y, b = y; while (a > 0 && bad[a - 1] * 6 <= n[a - 1]) a--; while (b < S - 1 && bad[b + 1] * 6 <= n[b + 1]) b++;
        if (bad[y] > 0 || (a > first) == (b < last)) return 0; // whole, or cut at both ends
        int edge = a > first ? a - 1 : b + 1; uint e = px[i + edge * w];
        for (int x = 1; x < S; x++) if (px[i + edge * w + x] != e) return 0; // the list ends with a plain line
        int sum = 0; for (int r = a; r <= b; r++) sum += n[r];
        for (int k = 0; k < Points.Length; k += 6)
        {
            if (Points[k + 5] != 1 || Points[k + 1] < a || Points[k + 1] > b) continue;
            if (Math.Max(Math.Abs(Points[k + 2] - (int)(under >> 16 & 255)), Math.Max(Math.Abs(Points[k + 3] - (int)(under >> 8 & 255)), Math.Abs(Points[k + 4] - (int)(under & 255)))) > 40) strong++;
        }
        from = a > first ? a : -3; to = b < last ? b + 1 : S + 3;
        int vivid = 0; for (int k = 0; k < Points.Length; k += 6) if (Points[k + 5] == 1 && Points[k + 1] >= a && Points[k + 1] <= b && Math.Max(Points[k + 2], Math.Max(Points[k + 3], Points[k + 4])) - Math.Min(Points[k + 2], Math.Min(Points[k + 3], Points[k + 4])) > 40) vivid++;
        if (vivid < 4 && b - a < 8) return 0; // grey icons look like the upper half of letters
        int soft = 0, off = 0; if (sum < 7 || strong < 6 || b - a < 3) return 0;
        for (int k = 0; k < Points.Length; k += 6)
        {
            if (Points[k + 5] == 1 || Points[k + 1] < a || Points[k + 1] > b) continue;
            uint c = px[i + Points[k + 1] * w + Points[k]]; soft++; if (Off(c, k, 16, under) > 60 || Off(c, k, 8, under) > 60 || Off(c, k, 0, under) > 60) off++;
        }
        return sum + soft >= 14 && off * 8 <= soft ? sum * 2 + soft - off * 3 : 0;
    }

    // How well the rows a..b of the cell fit, for an icon that the end of a list cuts off. 0 = another picture.
    public int Part(uint[] px, int w, int i, int a, int b, uint under)
    {
        int bad = 0, solid = 0, soft = 0, vivid = 0, strong = 0, ur = (int)(under >> 16 & 255), ug = (int)(under >> 8 & 255), ub = (int)(under & 255);
        for (int k = 0; k < Points.Length; k += 6)
        {
            int r = Points[k + 1]; if (r < a || r > b) continue; uint c = px[i + r * w + Points[k]];
            if (Points[k + 5] == 1)
            {
                solid++; int e = Points[k + 2], f = Points[k + 3], g = Points[k + 4];  if (Math.Abs(e - ur) > 18 || Math.Abs(f - ug) > 18 || Math.Abs(g - ub) > 18) strong++;
                if (Math.Abs((int)(c >> 16 & 255) - e) > 24 || Math.Abs((int)(c >> 8 & 255) - f) > 24 || Math.Abs((int)(c & 255) - g) > 24) { if (++bad > 3) return 0; }
                else if (Math.Max(e, Math.Max(f, g)) - Math.Min(e, Math.Min(f, g)) > 40) vivid++;
            }
            else { soft++; if (Off(c, k, 16, under) > 50 || Off(c, k, 8, under) > 50 || Off(c, k, 0, under) > 50) if (++bad > 3) return 0; }
        }
        int all = solid + soft; if (all < 7 || solid < 2 || strong * 3 < solid * 2 || bad * 9 > all) return 0;
        if (vivid < 3 && (b - a < 7 || solid < 14 || bad > 0)) return 0; // grey icons look like the upper half of letters
        return all * 2 - bad * 9;
    }

    // The columns that the solid points of the rows a..b take, without those that look like the panel.
    public void Span(int a, int b, uint under, out int from, out int to)
    {
        from = S; to = -1;
        for (int k = 0; k < Points.Length; k += 6)
        {
            if (Points[k + 5] != 1 || Points[k + 1] < a || Points[k + 1] > b) continue;
            if (Math.Abs(Points[k + 2] - (int)(under >> 16 & 255)) <= 18 && Math.Abs(Points[k + 3] - (int)(under >> 8 & 255)) <= 18 && Math.Abs(Points[k + 4] - (int)(under & 255)) <= 18) continue;
            from = Math.Min(from, Points[k]); to = Math.Max(to, Points[k]);
        }
    }

    // Share of wrong solid points in 1/1000, for a cell under the mouse.
    public int Solid(uint[] px, int w, int i, int stop)
    {
        int bad = 0, n = 0, all = Points.Length / 6;
        for (int k = 0; k < Points.Length; k += 6)
        {
            if (Points[k + 5] != 1) continue;
            uint c = px[i + Points[k + 1] * w + Points[k]]; n++;
            int d = Math.Max(Math.Abs((int)(c >> 16 & 255) - Points[k + 2]), Math.Max(Math.Abs((int)(c >> 8 & 255) - Points[k + 3]), Math.Abs((int)(c & 255) - Points[k + 4])));
            if (d > 24 && ++bad * 1000 >= stop * all) return 1000;
        }
        return n < 15 ? 1000 : bad * 1000 / n;
    }

    // TIA draws a normal toolbar icon twice, but only once while the button is pressed or under the mouse: every half
    // transparent pixel is then lighter, at most half the way to the panel color. Wrong points in 1/1000, 1000 is none.
    public int Once(uint[] px, int w, int i, uint under, int stop)
    {
        int bad = 0, strong = 0, seen = 0, sum = 0, all = Points.Length / 6, ur = (int)(under >> 16 & 255), ug = (int)(under >> 8 & 255), ub = (int)(under & 255);
        for (int k = 0; k < Points.Length; k += 6)
        {
            uint c = px[i + Points[k + 1] * w + Points[k]];
            int pr = Points[k + 2], pg = Points[k + 3], pb = Points[k + 4], vr = ur - pr, vg = ug - pg, vb = ub - pb;
            int cr = (int)(c >> 16 & 255) - pr, cg = (int)(c >> 8 & 255) - pg, cb = (int)(c & 255) - pb;
            int len = vr * vr + vg * vg + vb * vb, f = len == 0 ? 0 : Math.Max(0, Math.Min(140, (cr * vr + cg * vg + cb * vb) * 256 / len));
            int d = Math.Max(Math.Abs(cr - vr * f / 256), Math.Max(Math.Abs(cg - vg * f / 256), Math.Abs(cb - vb * f / 256)));
            if (Math.Max(Math.Abs(vr), Math.Max(Math.Abs(vg), Math.Abs(vb))) > 53) { strong++; if (Math.Max(Math.Abs(cr - vr), Math.Max(Math.Abs(cg - vg), Math.Abs(cb - vb))) > 22) seen++; }
            sum += Math.Min(d, 60);
            if (d > 24 && ++bad * 12 > all) return 1000;
        }
if (strong < 25 || bad * 9 > strong || seen * 10 < strong * 8 || sum > all * 6) return 1000;
        return Math.Min(1000, sum * 16 / all + bad * 300 / all);
    }

    int Off(uint c, int k, int shift, uint under)
    {
        int v = (int)(c >> shift & 255), e = Points[k + 4 - shift / 8], z = e + (int)(under >> shift & 255) - 240, lo = Math.Min(e, z), hi = Math.Max(e, z);
        return v < lo ? lo - v : v > hi ? v - hi : 0;
    }
}
