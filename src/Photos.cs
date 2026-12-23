// The two pictures of the "Start view" settings are photos of TIA itself. They are looked up in the whole window
// before the blocks are recolored, because a photo is larger than one block.
using System;
using System.Collections.Generic;

struct Shot { public int Kind, X, Y; }

static unsafe class Photos
{
    const int N = 11, Step = 16;
    static readonly Dictionary<ulong, int> first = Build();

    static Dictionary<ulong, int> Build()
    {
        Dictionary<ulong, int> d = new Dictionary<ulong, int>();
        for (int k = 0; k < PhotoData.Rows.Length; k += N) d[(ulong)PhotoData.Rows[k + 3] << 32 | PhotoData.Rows[k + 4]] = k;
        return d;
    }

    static readonly uint[] filter = Filter();
    static uint[] Filter() { uint[] f = new uint[2048]; for (int k = 0; k < PhotoData.Rows.Length; k += N) { uint h = PhotoData.Rows[k + 3] * 2654435761u >> 16; f[h >> 5] |= 1u << (int)(h & 31); } return f; }

    public static Shot[] Find(uint* px, int w, int h)
    {
        List<Shot> l = new List<Shot>(); uint[] r = PhotoData.Rows;
        for (int y = 0; y < h; y += Step)
        {
            uint* p = px + (long)y * w;
            for (int x = 0; x + 8 < w; x++)
            {
                uint c = p[x] & 0xFFFFFF, q = c * 2654435761u >> 16; if ((filter[q >> 5] & 1u << (int)(q & 31)) == 0) continue;
                int k; if (!first.TryGetValue((ulong)c << 32 | (p[x + 1] & 0xFFFFFF), out k)) continue;
                int j = 2; while (j < 8 && (p[x + j] & 0xFFFFFF) == r[k + 3 + j]) j++;
                if (j < 8) continue;
                Shot f = new Shot(); f.Kind = (int)r[k]; f.X = x - (int)r[k + 1]; f.Y = y - (int)r[k + 2];
                if (!l.Contains(f)) l.Add(f);
            }
        }
        return l.ToArray();
    }

    // The Portal view is dark by design and stays. In the light Project view the light areas become navy.
    public static uint Color(int kind, uint c)
    {
        if (kind == 0) return c;
        int y = (77 * (int)(c >> 16 & 255) + 150 * (int)(c >> 8 & 255) + 29 * (int)(c & 255)) >> 8; if (y < 150) return c;
        int t = (y - 150) * 256 / 105; // 150 stays as it is, white is the darkest
        int r = (int)(c >> 16 & 255), g = (int)(c >> 8 & 255), b = (int)(c & 255);
        return (uint)((r + (0x16 - r) * t / 256) << 16 | (g + (0x1B - g) * t / 256) << 8 | (b + (0x2C - b) * t / 256));
    }
}
