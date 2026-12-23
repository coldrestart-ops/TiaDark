// Remembers recolored blocks. The same picture part comes back all the time: another editor and back, a menu that
// closes, a row under the mouse, empty areas. Then the result is copied instead of computed again.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

struct MemoKey : IEquatable<MemoKey>
{
    public ulong A, B; public int Shape;
    public bool Equals(MemoKey o) { return A == o.A && B == o.B && Shape == o.Shape; }
    public override int GetHashCode() { return (int)(A >> 32); }
}

static unsafe class Memo
{
    const int Max = 400, Side = 256; // blocks of at most 256 x 256 pixels, 256 KB each
    class Item { public IntPtr Pic; public int W, H; public long Used; public int Busy; } // memory outside of the garbage collector
    static readonly Dictionary<MemoKey, Item> all = new Dictionary<MemoKey, Item>();
    static readonly Stack<IntPtr> spare = new Stack<IntPtr>();
    static long clock;

    // The key covers the block with everything around it that takes part in its colors. Two independent sums: 128 bits.
    public static MemoKey Key(uint* src, int w, int ax, int ay, int bx, int by, int x0, int y0, int x1, int y1)
    {
        ulong a = 14695981039346656037UL, b = 0x9E3779B97F4A7C15UL; int n = bx - ax;
        for (int y = ay; y < by; y++)
        {
            uint* p = src + (long)y * w + ax; int x = 0;
            for (; x < n; x += 2)
            {
                ulong v = x + 1 < n ? *(ulong*)(p + x) & 0x00FFFFFF00FFFFFFUL : p[x] & 0xFFFFFF;
                a = (a ^ v) * 0x9FB21C651E98DF25UL; a ^= a >> 32; b = (b + v) * 0xD6E8FEB86659FD93UL; b = b << 29 | b >> 35;
            }
        }
        MemoKey k = new MemoKey(); k.A = a; k.B = b;
        k.Shape = ((((x0 - ax) * 61 + y0 - ay) * 61 + bx - x1) * 61 + by - y1); // near the edge of the picture there is less around the block
        return k;
    }

    public static bool Get(MemoKey k, uint* dst, int w, int x0, int y0, int x1, int y1)
    {
        Item i; int n = x1 - x0;
        lock (all) { if (!all.TryGetValue(k, out i) || i.W != n || i.H != y1 - y0) return false; i.Used = ++clock; i.Busy++; }
        uint* s = (uint*)i.Pic; for (int y = y0; y < y1; y++) Copy(s + (y - y0) * n, dst + (long)y * w + x0, n);
        lock (all) i.Busy--;
        return true;
    }

    public static void Put(MemoKey k, uint* dst, int w, int x0, int y0, int x1, int y1)
    {
        int n = x1 - x0; if (n > Side || y1 - y0 > Side) return;
        IntPtr pic;
        lock (all)
        {
            if (all.ContainsKey(k)) return;
            if (all.Count >= Max) Drop();
            if (spare.Count > 0) pic = spare.Pop(); else if (all.Count < Max) pic = Marshal.AllocHGlobal(Side * Side * 4); else return;
        }
        for (int y = y0; y < y1; y++) Copy(dst + (long)y * w + x0, (uint*)pic + (y - y0) * n, n);
        Item e = new Item(); e.Pic = pic; e.W = n; e.H = y1 - y0;
        lock (all) { if (all.ContainsKey(k)) { spare.Push(pic); return; } e.Used = ++clock; all[k] = e; }
    }

    // The older half goes at once.
    static void Drop()
    {
        List<long> t = new List<long>(); foreach (Item i in all.Values) t.Add(i.Used); t.Sort(); long mid = t[t.Count / 2];
        foreach (MemoKey q in new List<MemoKey>(all.Keys)) { Item i = all[q]; if (i.Used < mid && i.Busy == 0) { spare.Push(i.Pic); all.Remove(q); } }
    }

    static void Copy(uint* a, uint* b, int n) { int x = 0; for (; x + 1 < n; x += 2) *(ulong*)(b + x) = *(ulong*)(a + x); if (x < n) b[x] = a[x]; }
}
