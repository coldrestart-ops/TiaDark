// Modern icons of the editor toolbars, drawn with the same parts as the ones in IconSet.cs.
using System;
using System.Collections.Generic;
using System.Drawing;

static partial class IconSet
{
    // Line with an arrow head at its end.
    static void Arrow(Pen2 p, Color c, float t, float x1, float y1, float x2, float y2, float s)
    {
        float dx = x2 - x1, dy = y2 - y1, n = (float)Math.Sqrt(dx * dx + dy * dy); dx = dx / n * s; dy = dy / n * s;
        p.L(c, t, x1, y1, x2, y2); p.L(c, t, x2 - dx - dy, y2 - dy + dx, x2, y2, x2 - dx + dy, y2 - dy - dx);
    }
    static void Both(Pen2 p, Color c, float t, float x1, float y1, float x2, float y2, float s) { Arrow(p, c, t, x1, y1, x2, y2, s); Arrow(p, c, t, x2, y2, x1, y1, s); }
    static void PlusBadge(Pen2 p) { p.Cut(9.4f, 9.4f, 11, 11, 5.6f); p.Plus(); }
    static void CrossBadge(Pen2 p) { p.Cut(9, 9, 11, 11, 3); p.L(Red, 2.1f, 11.4f, 11.6f, 17.6f, 17.8f); p.L(Red, 2.1f, 17.6f, 11.6f, 11.4f, 17.8f); }
    static void CheckBadge(Pen2 p) { p.Cut(8, 9, 12, 11, 3); p.L(Green, 2.1f, 10, 14.6f, 13, 17.4f, 18.2f, 11.6f); }
    static void Contact(Pen2 p, float y) { p.L(Blue, 1.8f, 1.5f, y, 6.5f, y); p.L(Blue, 2, 6.5f, y - 4, 6.5f, y + 4); p.L(Blue, 2, 12.5f, y - 4, 12.5f, y + 4); p.L(Blue, 1.8f, 12.5f, y, 17.5f, y); }
    static void Rows(Pen2 p, Color c, float x, float y, float w, int n, float step) { for (int k = 0; k < n; k++) p.R(c, x, y + step * k, w, 2.4f, 1.1f); }
    static void Bubble(Pen2 p, Color c, float x, float y, float w, float h) { p.R(c, x, y, w, h, 3.4f); p.P(c, x + 3, y + h - 1, x + 7, y + h - 1, x + 3, y + h + 3); for (int k = -1; k < 2; k++) p.E(SlateD, x + w / 2 + k * w * 0.24f, y + h / 2, 1.1f); }
    static void CurveDown(Pen2 p, Color c) { p.A(c, 2, 9, 8.6f, 6.4f, 6.4f, 160, 110); p.A(c, 2, 9, 8.6f, 6.4f, 6.4f, 110, 60); p.L(c, 2, 3.2f, 14.8f, 7, 14.8f, 7, 11); }
    static void CurveUp(Pen2 p, Color c) { p.A(c, 2, 9, 11.4f, 6.4f, 6.4f, 120, 135); p.L(c, 2, 3.4f, 5, 7.4f, 5, 7.4f, 9); }
    static void ErrorBadge(Pen2 p, float x, float y) { p.Cut(x - 5.6f, y - 5.6f, 11.2f, 11.2f, 5.6f); p.E(Red, x, y, 4.6f); p.L(White, 1.5f, x - 1.7f, y - 1.7f, x + 1.7f, y + 1.7f); p.L(White, 1.5f, x + 1.7f, y - 1.7f, x - 1.7f, y + 1.7f); }
    static void Number(Pen2 p) { p.Cut(8, 7, 12, 13, 2.6f); p.G(Violet, VioletD, 9, 8, 10.4f, 11, 2.2f); p.R(White, 11, 10.6f, 2.8f, 5.8f, 1.3f); p.R(VioletD, 11.95f, 11.8f, 0.9f, 3.4f, 0.4f); p.R(White, 15.6f, 10.6f, 1.5f, 5.8f, 0.5f); }
    static void Ribbon(Pen2 p, float x, float y, float h) { p.P(BlueD, x, y, x + 6, y, x + 6, y + h, x + 3, y + h - 3, x, y + h); p.P(Blue, x, y, x + 6, y, x + 6, y + h * 0.4f, x, y + h * 0.4f); }
    static void Glasses(Pen2 p, Color c, float y) { p.Ring(c, 1.7f, 5.4f, y, 3); p.Ring(c, 1.7f, 14.6f, y, 3); p.A(c, 1.6f, 10, y, 1.7f, 1.3f, 180, 180); }
    static void HalfDisc(Pen2 p, Color c, float cx, float cy, float r, bool left) { float[] v = new float[2 * 19]; for (int k = 0; k <= 18; k++) { double a = Math.PI * (left ? 90 + k * 10 : -90 + k * 10) / 180; v[2 * k] = cx + (float)(r * Math.Cos(a)); v[2 * k + 1] = cy - (float)(r * Math.Sin(a)); } p.P(c, v); }
    static void Lens(Pen2 p, Color c, float x, float y, float r) { p.Ring(c, 1.8f, x, y, r); p.L(Blue, 2.3f, x + r * 0.85f, y + r * 0.85f, x + r * 1.7f, y + r * 1.7f); }
    static void Dotted(Pen2 p, float x, float y, float w, float h)
    {
        for (float k = 0; k <= w - 1.5f; k += 3.4f) { p.L(Light, 1.5f, x + k, y, x + k + 1.4f, y); p.L(Light, 1.5f, x + k, y + h, x + k + 1.4f, y + h); }
        for (float k = 3.2f; k <= h - 2; k += 3.4f) { p.L(Light, 1.5f, x, y + k, x, y + k + 1.2f); p.L(Light, 1.5f, x + w, y + k, x + w, y + k + 1.2f); }
    }
    static void Chart(Pen2 p, float x, float y, float w, float h) { p.G(C(0x3FB6DC), C(0x2586AE), x, y, w, h, 2.2f); p.L(White, 1.6f, x + 1.8f, y + h * 0.66f, x + w * 0.3f, y + h * 0.34f, x + w * 0.58f, y + h * 0.62f, x + w - 1.8f, y + h * 0.28f); }
    static void OrangeChart(Pen2 p, float x, float y, float w, float h) { p.G(Orange, C(0xE86A1E), x, y, w, h, 2); p.L(White, 1.6f, x + 1.8f, y + h * 0.66f, x + w * 0.32f, y + h * 0.34f, x + w * 0.62f, y + h * 0.66f, x + w - 1.8f, y + h * 0.34f); }
    static void Sheet(Pen2 p) { p.G(C(0x3A4872), C(0x2D3960), 1, 1, 18, 18, 3); p.O(Slate, 1.2f, 1.6f, 1.6f, 16.8f, 16.8f, 2.6f); }
    static void Box(Pen2 p, float x, float y, float w, float h) { p.G(Blue, BlueD, x, y, w, h, 1.4f); }
    static void Grey(Pen2 p, float x, float y, float w, float h) { p.G(Light, C(0xAFC3F2), x, y, w, h, 1.4f); }
    static void Star(Pen2 p, float cx, float cy, float r, Color c)
    {
        float[] v = new float[20]; for (int k = 0; k < 10; k++) { double a = Math.PI * k / 5 - Math.PI / 2; float q = k % 2 == 0 ? r : r * 0.46f; v[2 * k] = cx + (float)Math.Cos(a) * q; v[2 * k + 1] = cy + (float)Math.Sin(a) * q; }
        p.P(c, v);
    }
    static void Book(Pen2 p) { p.G(Blue, BlueD, 1, 3.4f, 18, 13.6f, 2); p.P(White, 3, 5, 9, 6, 9, 15.4f, 3, 14.4f); p.P(Light, 17, 5, 11, 6, 11, 15.4f, 17, 14.4f); }
    static void Text(Pen2 p, int align) { float[] w = { 16, 10, 16, 10 }; for (int k = 0; k < 4; k++) p.R(k % 2 == 0 ? Light : Blue, align == 0 ? 2 : align == 1 ? 10 - w[k] / 2 : 18 - w[k], 2.4f + 4.2f * k, w[k], 2.2f, 1); }
    static void Order(Pen2 p, bool front, bool one)
    {
        if (one) { if (front) { Grey(p, 1.5f, 1.5f, 11, 11); p.Cut(6.5f, 6.5f, 13, 13, 2.2f); Box(p, 7.5f, 7.5f, 11, 11); } else { Box(p, 1.5f, 1.5f, 11, 11); p.Cut(6.5f, 6.5f, 13, 13, 2.2f); Grey(p, 7.5f, 7.5f, 11, 11); } }
        else if (front) { Grey(p, 1.5f, 1.5f, 7, 7); Grey(p, 11.5f, 11.5f, 7, 7); p.Cut(4, 4, 12, 12, 2.2f); Box(p, 5, 5, 10, 10); }
        else { Box(p, 5, 5, 10, 10); p.Cut(0.5f, 0.5f, 9, 9, 2.2f); p.Cut(10.5f, 10.5f, 9, 9, 2.2f); Grey(p, 1.5f, 1.5f, 7, 7); Grey(p, 11.5f, 11.5f, 7, 7); }
    }
    static void Layer(Pen2 p, Color c, float y) { p.P(c, 11, y, 19, y, 16, y + 4.4f, 8, y + 4.4f); }
    static void Eye(Pen2 p, float x, float y, float w) { float h = w * 0.6f; p.El(Light, x, y, w, h); p.E(BlueD, x + w / 2, y + h / 2, w * 0.21f); p.E(Ink, x + w / 2, y + h / 2, w * 0.1f); }

    static readonly Dictionary<string, Action<Pen2>> tools = new Dictionary<string, Action<Pen2>>
    {
        // ---- LAD and SCL ----
        { "netnew", p => { Contact(p, 6.5f); PlusBadge(p); } },
        { "netdel", p => { Contact(p, 6.5f); CrossBadge(p); } },
        { "rowins", p => { Rows(p, Light, 2, 3, 15, 1, 0); Rows(p, Blue, 2, 8, 15, 1, 0); Rows(p, Light, 2, 13, 15, 1, 0); PlusBadge(p); } },
        { "rowadd", p => { Rows(p, Light, 2, 3, 15, 2, 5); Rows(p, Blue, 2, 13, 15, 1, 0); PlusBadge(p); } },
        { "dbreset", p => { p.Cylinder(C(0xA5B0FF), C(0x5F70F0), 1.5f, 1.5f, 11, 14, 4.2f); p.Cut(8, 8.6f, 12, 11.4f, 3); p.L(Light, 1.7f, 12.2f, 9.8f, 9.6f, 12.4f, 12.2f, 15); p.L(Light, 1.7f, 10, 12.4f, 15.4f, 12.4f); p.A(Light, 1.7f, 15.4f, 15.1f, 2.8f, 2.7f, -90, 180); p.L(Light, 1.7f, 15.4f, 17.8f, 13.4f, 17.8f); } },
        { "outline", p => { for (int k = 0; k < 3; k++) { p.R(Blue, 2, 2.4f + 5.8f * k, 5, 3.4f, 1.1f); p.R(Light, 8.6f, 3 + 5.8f * k, 9.6f, 2.2f, 1); } } },
        { "netopen", p => { p.G(Light, C(0xC3D2F7), 1.5f, 1.5f, 17, 17, 2.6f); p.R(BlueD, 1.5f, 1.5f, 17, 6, 2.6f); p.R(BlueD, 1.5f, 5, 17, 2.5f, 0); p.L(White, 1.5f, 4, 3.8f, 5.6f, 5.4f, 7.2f, 3.8f); p.L(SlateD, 1.5f, 4.6f, 13, 15.4f, 13); } },
        { "netclose", p => { p.G(Blue, BlueD, 1.5f, 2, 17, 7, 2); p.G(Blue, BlueD, 1.5f, 11, 17, 7, 2); for (int k = 0; k < 2; k++) { p.L(White, 1.4f, 4.2f, 3.9f + 9 * k, 5.8f, 5.5f + 9 * k, 4.2f, 7.1f + 9 * k); p.L(White, 1.4f, 8.6f, 5.5f + 9 * k, 15.6f, 5.5f + 9 * k); } } },
        { "comment", p => Bubble(p, Light, 1, 2.5f, 18, 11.5f) },
        { "tagview", p => { p.Tag(Violet, White, 4, 2); p.Tag(BlueD, White, 4, 11); } },
        { "commentview", p => { Bubble(p, Light, 1, 1, 14, 9); p.Cut(6, 10.4f, 14, 9.6f, 2); p.Tag(Violet, White, 7.4f, 12); } },
        { "netview", p => { Contact(p, 5.2f); p.Tag(Violet, White, 4, 12); } },
        { "netcomment", p => { p.G(Light, C(0xC3D2F7), 1, 2.5f, 18, 15, 2.4f); p.R(BlueD, 3.6f, 5.6f, 4, 2.6f, 1); p.L(SlateD, 1.6f, 10, 6.9f, 15.8f, 6.9f); p.L(SlateD, 1.6f, 4.4f, 12.6f, 15.8f, 12.6f); } },
        { "favorites", p => { for (int k = 0; k < 3; k++) p.O(Blue, 1.5f, 1.8f, 1.8f + 6 * k, 3.6f, 3.6f, 1); Star(p, 13, 8.4f, 6, Amber); } },
        { "errprev", p => { CurveUp(p, Light); ErrorBadge(p, 14.4f, 5.6f); } },
        { "errnext", p => { CurveDown(p, Light); ErrorBadge(p, 14.4f, 14.4f); } },
        { "useprev", p => { CurveUp(p, Light); Number(p); } },
        { "usenext", p => { CurveDown(p, Light); Number(p); } },
        { "blockcheck", p => { p.L(Light, 1.6f, 1, 5.4f, 4, 5.4f); p.L(Light, 1.6f, 1, 10.6f, 4, 10.6f); p.L(Light, 1.6f, 15, 8, 18.4f, 8); p.G(Blue, BlueD, 3.6f, 2, 12, 12, 2.4f); CheckBadge(p); } },
        { "gotonet", p => { CurveDown(p, Light); p.Cut(8, 4, 12, 13, 1.5f); Rows(p, Slate, 9.4f, 5, 9.4f, 1, 0); Rows(p, Slate, 9.4f, 9, 9.4f, 1, 0); Rows(p, Blue, 9.4f, 13, 9.4f, 1, 0); } },
        { "cmton", p => { p.L(Green, 2, 2.2f, 11, 5.2f, 2.4f); p.L(Green, 2, 6.2f, 11, 9.2f, 2.4f); Rows(p, Blue, 8.6f, 9, 10, 3, 3.8f); } },
        { "cmtoff", p => { p.L(Slate, 2, 2.2f, 11, 5.2f, 2.4f); p.L(Slate, 2, 6.2f, 11, 9.2f, 2.4f); Rows(p, Blue, 8.6f, 9, 10, 3, 3.8f); p.L(Red, 2, 1.6f, 2.6f, 10.6f, 11); } },
        { "marknew", p => { Ribbon(p, 3, 1.6f, 16); PlusBadge(p); } },
        { "marknext", p => { CurveDown(p, Light); p.Cut(9.6f, 2, 10, 18, 1.5f); Ribbon(p, 11.4f, 4, 14.4f); } },
        { "markprev", p => { CurveUp(p, Light); p.Cut(9.6f, 0, 10, 18, 1.5f); Ribbon(p, 11.4f, 1.6f, 14.4f); } },
        { "compare", p => { Lens(p, Light, 11.4f, 6.2f, 4.6f); p.Cut(0.4f, 9.6f, 10, 10, 5); p.A(Blue, 3.4f, 5, 14.8f, 2.4f, 2.4f, 90, 180); p.A(Slate, 3.4f, 6, 14.8f, 2.4f, 2.4f, -90, 180); } },
        { "monitor", p => { Glasses(p, Light, 5); p.P(Green, 8, 11, 15.4f, 14.8f, 8, 18.6f); } },
        { "stepmonitor", p => { Glasses(p, Light, 5); p.L(Slate, 1.8f, 2, 14.8f, 9, 14.8f); p.P(Green, 10, 11.4f, 16.6f, 14.8f, 10, 18.2f); } },
        { "dblock", p => { p.Cylinder(C(0xA5B0FF), C(0x5F70F0), 1.5f, 1.5f, 12, 15, 4.4f); p.Cut(9, 7.6f, 11, 12.4f, 2.4f); p.A(Light, 1.5f, 14.6f, 12.4f, 2.3f, 2.8f, 180, 180); p.R(Amber, 10.6f, 12.4f, 8.2f, 6.6f, 1.5f); p.E(Ink, 14.7f, 15.6f, 1.1f); } },
        { "insertsrc", p => { p.Page(Light, C(0xAFC3F2), 1, 1, 13, 18); p.L(Slate, 1.3f, 4, 5, 11, 5); p.L(Slate, 1.3f, 4, 15, 9, 15); p.Cut(6, 6, 14, 8, 2); Arrow(p, Blue, 2, 7.4f, 10, 18, 10, 3); } },
        { "indent", p => { Rows(p, Light, 2, 2, 16, 1, 0); Rows(p, Blue, 10, 6.6f, 8, 2, 4.2f); Rows(p, Light, 2, 15.4f, 16, 1, 0); Arrow(p, Cyan, 1.8f, 2, 10, 7.4f, 10, 2.3f); } },
        { "outdent", p => { Rows(p, Light, 2, 2, 16, 1, 0); Rows(p, Blue, 10, 6.6f, 8, 2, 4.2f); Rows(p, Light, 2, 15.4f, 16, 1, 0); Arrow(p, Cyan, 1.8f, 7.6f, 10, 2.2f, 10, 2.3f); } },
        { "reformat", p => { for (int k = 0; k < 3; k++) Arrow(p, Cyan, 1.6f, 1.4f, 4 + 6 * k, 6.6f, 4 + 6 * k, 2); p.L(Slate, 1.2f, 9, 1.6f, 9, 18.4f); Rows(p, Blue, 11, 2.8f, 8, 1, 0); Rows(p, Light, 11, 8.8f, 6, 1, 0); Rows(p, Blue, 11, 14.8f, 8, 1, 0); } },
        { "collapse", p => { Rows(p, Blue, 9, 2.6f, 10, 1, 0); Rows(p, Light, 11.5f, 6.6f, 7.5f, 1, 0); Rows(p, Blue, 9, 11.4f, 10, 1, 0); Rows(p, Light, 11.5f, 15.4f, 7.5f, 1, 0); p.L(Light, 1.8f, 1.6f, 3.8f, 6, 3.8f); p.L(Light, 1.8f, 1.6f, 12.6f, 6, 12.6f); } },
        { "expand", p => { for (int k = 0; k < 2; k++) { Rows(p, Blue, 9, 4 + 9 * k, 10, 1, 0); p.L(Light, 1.8f, 1.4f, 5.2f + 9 * k, 6.6f, 5.2f + 9 * k); p.L(Light, 1.8f, 4, 2.6f + 9 * k, 4, 7.8f + 9 * k); } } },
        { "fitwidth", p => { p.L(Slate, 1.6f, 1.6f, 2, 1.6f, 18); p.L(Slate, 1.6f, 18.4f, 2, 18.4f, 18); Both(p, Blue, 2, 4.4f, 10, 15.6f, 10, 3); } },
        // ---- HMI screens ----
        { "brush", p => { p.L(Amber, 3.2f, 16.6f, 3.4f, 11.4f, 8.6f); p.P(Light, 7.6f, 6.4f, 13.6f, 12.4f, 10, 17.4f, 2.6f, 10); p.L(Blue, 1.8f, 7.4f, 6.6f, 13.4f, 12.6f); } },
        { "rotright", p => { p.P(Blue, 9, 18, 18, 18, 18, 8.6f); p.A(Light, 1.9f, 8, 10, 5.6f, 6, 130, 170); p.L(Light, 1.9f, 7.4f, 1.8f, 11, 4.8f, 7.6f, 7.8f); } },
        { "rotleft", p => { p.P(Blue, 9, 18, 18, 18, 18, 8.6f); p.A(Light, 1.9f, 8.4f, 9.4f, 5.6f, 5.6f, 170, 130); p.L(Light, 1.9f, 0.9f, 7.8f, 2.8f, 11.4f, 6.2f, 9); } },
        { "flip", p => { p.P(Blue, 1.4f, 17.6f, 8.6f, 17.6f, 8.6f, 10); p.P(Slate, 18.6f, 17.6f, 11.4f, 17.6f, 11.4f, 10); p.A(Light, 1.8f, 10, 8.6f, 6.4f, 5.6f, 190, 160); p.L(Light, 1.8f, 12.8f, 7.6f, 16.4f, 7.8f, 17, 4); } },
        { "alleft", p => { p.L(Light, 1.8f, 2, 1.6f, 2, 18.4f); Box(p, 4.6f, 3, 9, 5.6f); Box(p, 4.6f, 11.4f, 14, 5.6f); } },
        { "alcenter", p => { p.L(Light, 1.8f, 10, 1.6f, 10, 18.4f); Box(p, 5.4f, 3, 9.2f, 5.6f); Box(p, 2.4f, 11.4f, 15.2f, 5.6f); } },
        { "alright", p => { p.L(Light, 1.8f, 18, 1.6f, 18, 18.4f); Box(p, 6.4f, 3, 9, 5.6f); Box(p, 1.4f, 11.4f, 14, 5.6f); } },
        { "altop", p => { p.L(Light, 1.8f, 1.6f, 2, 18.4f, 2); Box(p, 3, 4.6f, 5.6f, 9); Box(p, 11.4f, 4.6f, 5.6f, 14); } },
        { "almiddle", p => { p.L(Light, 1.8f, 1.6f, 10, 18.4f, 10); Box(p, 3, 5.4f, 5.6f, 9.2f); Box(p, 11.4f, 2.4f, 5.6f, 15.2f); } },
        { "albottom", p => { p.L(Light, 1.8f, 1.6f, 18, 18.4f, 18); Box(p, 3, 6.4f, 5.6f, 9); Box(p, 11.4f, 1.4f, 5.6f, 14); } },
        { "centerboth", p => { p.L(Light, 1.8f, 10, 1.4f, 10, 18.6f); p.L(Light, 1.8f, 1.4f, 10, 18.6f, 10); Box(p, 5.4f, 5.4f, 9.2f, 9.2f); } },
        { "centerh", p => { Sheet(p); p.L(Light, 1.5f, 10, 2.6f, 10, 17.4f); Box(p, 6.4f, 6.4f, 7.2f, 7.2f); } },
        { "centerv", p => { Sheet(p); p.L(Light, 1.5f, 2.6f, 10, 17.4f, 10); Box(p, 6.4f, 6.4f, 7.2f, 7.2f); } },
        { "disth", p => { for (int k = 0; k < 3; k++) Box(p, 1.4f + 6.6f * k, 1.4f, 4, 11); p.L(Light, 1.5f, 3.4f, 15.2f, 3.4f, 18.4f); p.L(Light, 1.5f, 10, 15.2f, 10, 18.4f); p.L(Light, 1.5f, 16.6f, 15.2f, 16.6f, 18.4f); p.L(Light, 1.5f, 3.4f, 16.8f, 16.6f, 16.8f); } },
        { "distv", p => { for (int k = 0; k < 3; k++) Box(p, 7.6f, 1.4f + 6.6f * k, 11, 4); p.L(Light, 1.5f, 1.6f, 3.4f, 4.8f, 3.4f); p.L(Light, 1.5f, 1.6f, 10, 4.8f, 10); p.L(Light, 1.5f, 1.6f, 16.6f, 4.8f, 16.6f); p.L(Light, 1.5f, 3.2f, 3.4f, 3.2f, 16.6f); } },
        { "sameheight", p => { Box(p, 10, 1.6f, 7.4f, 16.8f); Both(p, Light, 1.8f, 5, 2.6f, 5, 17.4f, 2.6f); } },
        { "samewidth", p => { Box(p, 1.6f, 10, 16.8f, 7.4f); Both(p, Light, 1.8f, 2.6f, 5, 17.4f, 5, 2.6f); } },
        { "samesize", p => { Box(p, 7.6f, 7.6f, 11, 11); Both(p, Light, 1.7f, 8, 3.4f, 18, 3.4f, 2.2f); Both(p, Light, 1.7f, 3.4f, 8, 3.4f, 18, 2.2f); } },
        { "tofront", p => Order(p, true, false) }, { "toback", p => Order(p, false, true) }, { "forward", p => Order(p, true, true) }, { "backward", p => Order(p, false, false) },
        { "layerup", p => { Layer(p, Blue, 5); Layer(p, Slate, 12.6f); Arrow(p, Light, 2, 4, 15, 4, 2.4f, 3); } },
        { "layerdown", p => { Layer(p, Slate, 3); Layer(p, Blue, 10.6f); Arrow(p, Light, 2, 4, 5, 4, 17.6f, 3); } },
        { "textleft", p => Text(p, 0) }, { "textcenter", p => Text(p, 1) }, { "textright", p => Text(p, 2) },
        { "linewidth", p => { p.R(Light, 2, 2.6f, 16, 1.6f, 0.6f); p.R(Light, 2, 7.4f, 16, 3, 1); p.R(Blue, 2, 13, 16, 4.6f, 1.4f); } },
        // ---- devices and networks ----
        { "netmode", p => { p.L(Green, 1.8f, 4, 12, 4, 6, 15.6f, 6); p.R(Cyan, 1.4f, 11.6f, 5.2f, 6.6f, 1.4f); p.R(Cyan, 13.4f, 1.6f, 5.2f, 6.6f, 1.4f); p.Cut(7.6f, 8, 12, 12, 2); p.P(Light, 9.6f, 9, 17.6f, 14, 13.6f, 14.8f, 11.4f, 18.4f); } },
        { "connmode", p => { p.R(Cyan, 2, 1.4f, 5.4f, 7, 1.4f); p.R(Cyan, 12.6f, 1.4f, 5.4f, 7, 1.4f); for (int k = 0; k < 2; k++) { p.E(Light, 4.7f, 11.4f + 3.4f * k, 1.1f); p.E(Light, 15.3f, 11.4f + 3.4f * k, 1.1f); } for (int k = 0; k < 4; k++) p.E(Light, 4.7f + 3.53f * k, 18, 1.1f); } },
        { "name", p => { p.G(Light, C(0xC3D2F7), 1, 1.6f, 18, 9, 2.2f); p.L(BlueD, 1.5f, 3.8f, 8.2f, 3.8f, 4, 6.6f, 8.2f, 6.6f, 4); p.L(Slate, 1.4f, 9.2f, 6.1f, 16, 6.1f); p.L(Light, 1.8f, 14.6f, 12.6f, 14.6f, 15.8f, 7, 15.8f); p.L(Light, 1.8f, 9, 13.2f, 6.4f, 15.8f, 9, 18.4f); } },
        { "netvis", p => { p.G(Slate, SlateD, 1, 1.4f, 18, 6.4f, 1.8f); p.L(Violet, 1.8f, 10, 5, 10, 12); p.L(Violet, 1.8f, 1.6f, 12, 12, 12); p.R(Violet, 8.2f, 3, 3.6f, 3.6f, 1); p.Cut(7.6f, 10.4f, 12.4f, 9, 4); Eye(p, 8.6f, 11.6f, 11); } },
        { "labelbox", p => { p.G(Slate, SlateD, 5.4f, 2, 13, 16, 1.8f); p.R(Light, 1.4f, 2, 12.6f, 5.4f, 1.6f); p.L(SlateD, 1.4f, 4, 4.7f, 11, 4.7f); } },
        { "pagebreak", p => { Sheet(p); for (int k = 0; k < 4; k++) { p.L(Cyan, 1.5f, 3.6f + 3.9f * k, 10, 5 + 3.9f * k, 10); p.L(Cyan, 1.5f, 10, 3.6f + 3.9f * k, 10, 5 + 3.9f * k); } } },
        { "tablepane", p => { Sheet(p); p.G(Light, C(0xC3D2F7), 10.6f, 2.2f, 7.2f, 15.6f, 1.6f); for (int k = 0; k < 4; k++) { p.L(BlueD, 1.2f, 12.2f, 5 + 3.4f * k, 13, 5 + 3.4f * k); p.L(Slate, 1.2f, 14.8f, 5 + 3.4f * k, 16.2f, 5 + 3.4f * k); } } },
        { "zoomin", p => { Lens(p, Light, 8, 8, 6); p.L(Blue, 1.8f, 8, 5.2f, 8, 10.8f); p.L(Blue, 1.8f, 5.2f, 8, 10.8f, 8); } },
        { "zoomout", p => { Lens(p, Light, 8, 8, 6); p.L(Blue, 1.8f, 5.2f, 8, 10.8f, 8); } },
        { "devnet", p => { p.L(Slate, 1.5f, 8, 6, 8, 11); p.L(Slate, 1.5f, 3.4f, 12, 3.4f, 9.6f, 12.8f, 9.6f, 12.8f, 12); p.R(Cyan, 5.2f, 1, 5.6f, 6, 1.4f); p.R(Blue, 1, 12, 5, 6.4f, 1.3f); p.R(Blue, 10.4f, 12, 5, 6.4f, 1.3f); Arrow(p, Light, 1.9f, 19, 4, 13, 4, 2.4f); } },
        { "ruler", p => { for (int k = 0; k < 3; k++) p.R(Cyan, 2.2f + 5.6f * k, 2, 4.4f, 7, 1.1f); Both(p, Light, 1.8f, 2, 14.6f, 18, 14.6f, 3); } },
        { "labels", p => { p.L(Light, 2, 6, 10.6f, 14.6f, 2); p.G(Slate, SlateD, 1, 9.4f, 18, 8, 1.8f); p.Cut(7.6f, 10.4f, 12.4f, 9, 4); Eye(p, 8.6f, 11.6f, 11); } },
        { "topology", p => { p.L(Green, 1.8f, 5, 13, 5, 10, 15, 10, 15, 7); p.G(Blue, BlueD, 9, 1.4f, 10, 6, 1.6f); p.R(Cyan, 15, 3, 2.6f, 2.8f, 0.6f); p.G(Blue, BlueD, 1, 12.6f, 10, 6, 1.6f); p.R(Cyan, 2.6f, 14.2f, 2.6f, 2.8f, 0.6f); } },
        // ---- property lists ----
        { "sort", p => { Arrow(p, Light, 2, 4.6f, 2.4f, 4.6f, 17.4f, 3); p.L(Blue, 1.7f, 10.6f, 8.2f, 13.8f, 1.6f, 17, 8.2f); p.L(Blue, 1.5f, 11.8f, 6.2f, 15.8f, 6.2f); p.L(Blue, 1.7f, 11, 11.8f, 16.6f, 11.8f, 11, 18.2f, 16.6f, 18.2f); } },
        { "category", p => { p.Folder(); p.L(White, 1.5f, 4, 12, 14.6f, 12); } },
        { "catlist", p => { for (int k = 0; k < 3; k++) { p.R(AmberD, 1.4f, 1.6f + 6 * k, 6, 2.6f, 0.9f); p.G(C(0xFFD98A), C(0xF7BC4B), 1.4f, 2.8f + 6 * k, 17.2f, 3.4f, 1); } } },
        { "filter", p => { p.P(Amber, 2.4f, 2.4f, 17.6f, 2.4f, 11.8f, 9.6f, 11.8f, 15.4f, 8.2f, 18, 8.2f, 9.6f); } },
        { "star", p => Star(p, 10, 10.4f, 8.6f, Amber) },
        { "eye", p => Eye(p, 0.6f, 4.4f, 18.8f) },
        // ---- traces ----
        { "trdown", p => { Chart(p, 1, 1, 15, 12); p.Cut(10, 6, 10, 14, 2); Arrow(p, Light, 2, 15, 7.6f, 15, 18, 3); } },
        { "trup", p => { Chart(p, 1, 1, 15, 12); p.Cut(10, 6, 10, 14, 2); Arrow(p, Light, 2, 15, 18, 15, 7.8f, 3); } },
        { "trmonitor", p => { Chart(p, 1, 1, 16, 10); Glasses(p, Light, 15.2f); } },
        { "trrec", p => { Chart(p, 1, 1, 15, 12); p.Cut(9, 9, 11, 11, 5.5f); p.E(Red, 14.6f, 14.6f, 4.2f); } },
        { "trstop", p => { Chart(p, 1, 1, 15, 12); p.Cut(9.4f, 9.4f, 10.6f, 10.6f, 2.6f); p.R(Light, 10.8f, 10.8f, 8, 8, 1.6f); } },
        { "trdel", p => { Chart(p, 1, 1, 15, 12); CrossBadge(p); } },
        { "trrepeat", p => { p.A(Blue, 2, 9, 10, 6.8f, 6.8f, 70, 220); p.L(Blue, 2, 8.4f, 0.8f, 11.4f, 3.6f, 8.2f, 6.4f); p.E(Red, 2.8f, 10, 2.4f); p.R(Light, 11.4f, 6.4f, 7.4f, 7.4f, 1.6f); } },
        { "trcopy", p => { Chart(p, 1, 1, 13, 10); p.Cut(7.6f, 8, 12.4f, 12, 2.4f); p.Page(White, C(0xC3D2F7), 8.8f, 9.2f, 10, 9.8f); p.L(Light, 1.6f, 15.4f, 2.4f, 17.4f, 2.4f, 17.4f, 6.4f); } },
        { "trexport", p => { Chart(p, 1, 8.4f, 15, 10.6f); Arrow(p, Light, 2, 6, 4, 18, 4, 2.8f); } },
        { "back", p => { p.E(Blue, 10, 10, 8.8f); Arrow(p, White, 2, 14.6f, 10, 5.6f, 10, 3.4f); } },
        { "next", p => { p.E(Blue, 10, 10, 8.8f); Arrow(p, White, 2, 5.4f, 10, 14.4f, 10, 3.4f); } },
        { "trpin", p => { p.A(Cyan, 1.8f, 5, 6, 3.6f, 4, 180, 180); p.A(Cyan, 1.8f, 12.2f, 6, 3.6f, 4, 180, -180); p.Cut(9, 8.4f, 11, 11.6f, 2); p.R(Light, 11, 9.4f, 7, 2.2f, 0.8f); p.R(Light, 12.2f, 11, 4.6f, 3.6f, 0); p.L(Light, 1.5f, 14.5f, 15, 14.5f, 18.6f); } },
        { "hand", p => { for (int k = 0; k < 4; k++) p.L(Light, 2.3f, 6.4f + 3 * k, k == 0 || k == 3 ? 5 : 3, 6.4f + 3 * k, 12); p.L(Light, 2.3f, 2.8f, 10.4f, 6.4f, 14.4f); p.R(Light, 5.4f, 9.6f, 11, 8.6f, 3.6f); } },
        { "zoomarea", p => { Dotted(p, 2, 2, 12, 11); p.Cut(7, 7, 13, 13, 5); Lens(p, Light, 12, 12, 3.8f); } },
        { "zoomy", p => { Dotted(p, 2, 2, 10, 11); p.Cut(6, 8, 14, 12, 5); Lens(p, Light, 11, 13, 3.2f); Both(p, Cyan, 1.5f, 17, 1.6f, 17, 10, 2); } },
        { "zoomx", p => { Dotted(p, 2, 6.6f, 12, 10); p.Cut(7, 9, 13, 11, 5); Lens(p, Light, 12.4f, 13, 3.2f); Both(p, Cyan, 1.5f, 6, 2.4f, 18, 2.4f, 2); } },
        { "zoomfull", p => { Lens(p, Light, 8, 8, 6); p.L(Blue, 1.5f, 5.4f, 6, 5.4f, 10); p.L(Blue, 1.5f, 10.6f, 6, 10.6f, 10); p.E(Blue, 8, 6.8f, 0.8f); p.E(Blue, 8, 9.4f, 0.8f); } },
        { "fity", p => { p.L(Slate, 1.6f, 2, 1.8f, 9, 1.8f); p.L(Slate, 1.6f, 2, 18.2f, 9, 18.2f); Both(p, Blue, 1.9f, 5.5f, 4.4f, 5.5f, 15.6f, 2.6f); p.L(Light, 1.8f, 12, 7, 14.8f, 12); p.L(Light, 1.8f, 17.8f, 7, 13.6f, 15.4f); } },
        { "fitx", p => { p.L(Slate, 1.6f, 1.8f, 11, 1.8f, 18); p.L(Slate, 1.6f, 18.2f, 11, 18.2f, 18); Both(p, Blue, 1.9f, 4.4f, 14.5f, 15.6f, 14.5f, 2.6f); p.L(Light, 1.8f, 7.4f, 2, 12.6f, 8.6f); p.L(Light, 1.8f, 12.6f, 2, 7.4f, 8.6f); } },
        { "curves", p => { Sheet(p); p.L(Cyan, 1.7f, 3.8f, 8, 7.4f, 5, 12.2f, 8, 16.2f, 5); p.L(Orange, 1.7f, 3.8f, 15, 7.4f, 12, 12.2f, 15, 16.2f, 12); } },
        { "points", p => { Sheet(p); p.L(Blue, 1.4f, 4.6f, 12.6f, 10, 13.4f, 15, 7); p.E(Light, 4.6f, 12.6f, 1.7f); p.E(Light, 10, 13.4f, 1.7f); p.E(Light, 15, 7, 1.7f); } },
        { "line", p => { Sheet(p); p.L(Blue, 1.6f, 5, 15, 15, 5); p.E(Light, 5, 15, 1.8f); p.E(Light, 15, 5, 1.8f); } },
        { "cursorv", p => { Sheet(p); p.L(Cyan, 1.7f, 6.6f, 3.4f, 6.6f, 16.6f); p.L(Orange, 1.7f, 13.4f, 3.4f, 13.4f, 16.6f); } },
        { "cursorh", p => { Sheet(p); p.L(Cyan, 1.7f, 3.4f, 6.6f, 16.6f, 6.6f); p.L(Orange, 1.7f, 3.4f, 13.4f, 16.6f, 13.4f); } },
        { "cursorzoom", p => { Sheet(p); p.L(Cyan, 1.7f, 5, 3.4f, 5, 16.6f); p.Cut(7, 6, 13, 14, 5); Lens(p, Light, 12, 11.4f, 3.8f); } },
        { "dock", p => { p.G(C(0xFFD98A), C(0xF2B23E), 9, 1.4f, 9.6f, 17.2f, 1.8f); p.E(Ink, 16.2f, 10, 1); p.Cut(0, 6, 12.6f, 8, 2); Arrow(p, Light, 1.9f, 11, 10, 2, 10, 3); } },
        { "legend", p => { Color[] c = { Cyan, Orange, Green }; for (int k = 0; k < 3; k++) { p.R(c[k], 2, 2.2f + 6 * k, 4, 4, 1); p.L(Light, 1.8f, 9, 4.2f + 6 * k, 17.6f, 4.2f + 6 * k); } } },
        { "bucket", p => { p.L(Slate, 1.5f, 6.6f, 5, 10.6f, 1.4f); p.P(Light, 10, 2, 16.6f, 8.4f, 10, 14, 4.6f, 8); p.P(Blue, 5.4f, 8.2f, 16, 8.2f, 10, 13.6f); p.E(Blue, 17.6f, 12.4f, 1.5f); p.R(Amber, 1, 16, 18, 3, 1); } },
        { "trconfig", p => { p.G(Slate, SlateD, 1, 3, 9, 4, 1.2f); p.G(Slate, SlateD, 1, 8.4f, 9, 4, 1.2f); p.G(Slate, SlateD, 1, 13.8f, 9, 4, 1.2f); p.Cut(8.6f, 0, 12, 20, 2); p.Wrench(C(0x7DB2FF), 14.6f, 2, 1); } },
        { "trdiagram", p => { Sheet(p); p.L(Cyan, 1.6f, 3.8f, 7, 7.4f, 4.4f, 12.2f, 7, 16.2f, 4.4f); p.L(Orange, 1.6f, 4, 15.8f, 6.4f, 15.8f, 6.4f, 11.4f, 10, 11.4f, 10, 15.8f, 13.4f, 15.8f, 13.4f, 11.4f, 16, 11.4f); } },
        // ---- tabs ----
        { "layout", p => { p.G(Light, C(0xC3D2F7), 1, 2, 17, 14, 2.2f); p.R(BlueD, 1, 2, 17, 4.6f, 2.2f); p.R(BlueD, 1, 4.4f, 17, 2.2f, 0); p.Cut(9, 8, 11, 12, 3); p.E(Amber, 14.6f, 11.8f, 2.6f); p.P(Blue, 10.8f, 18.6f, 12, 15.8f, 17.2f, 15.8f, 18.4f, 18.6f); } },
        { "properties", p => { p.Page(Light, C(0xAFC3F2), 1, 1, 14, 18); p.L(Slate, 1.3f, 4, 5, 11, 5); p.L(Slate, 1.3f, 4, 8, 7, 8); p.Cut(6, 6.4f, 14, 13.6f, 5); Lens(p, Blue, 12, 12, 4); } },
        { "infotab", p => { p.E(Blue, 10, 10, 8.8f); p.E(White, 10, 5.8f, 1.3f); p.L(White, 2.2f, 10, 9.4f, 10, 14.4f); } },
        { "diagtab", p => { p.A(Light, 1.9f, 7, 5, 4.4f, 6.6f, 0, 180); p.L(Light, 1.9f, 2.6f, 5, 2.6f, 2, 4.4f, 2); p.L(Light, 1.9f, 11.4f, 5, 11.4f, 2, 9.6f, 2); p.A(Light, 1.9f, 11, 13, 4, 5, 60, 120); p.A(Light, 1.9f, 11, 13, 4, 5, 0, 60); p.L(Light, 1.9f, 15, 13, 15, 11); p.E(Cyan, 15, 8.6f, 2.5f); } },
        // ---- tags, messages, menus ----
        { "textimport", p => { p.Page(Light, C(0xAFC3F2), 1, 1, 13, 18); p.L(Slate, 1.3f, 4, 5, 11, 5); p.L(Slate, 1.3f, 4, 15, 9, 15); p.Cut(6, 6, 14, 8, 2); Arrow(p, Blue, 2, 18, 10, 7.6f, 10, 3); } },
        { "tagtab", p => { p.P(Violet, 1.2f, 10, 6.4f, 4.4f, 18.6f, 4.4f, 18.6f, 15.6f, 6.4f, 15.6f); p.E(White, 5.8f, 10, 1.3f); p.L(White, 1.6f, 10, 8, 15.6f, 8); p.L(White, 1.6f, 10, 12, 15.6f, 12); } },
        { "consttab", p => { p.G(Blue, BlueD, 2, 4, 16, 12, 2.8f); p.L(White, 1.7f, 6.4f, 8.2f, 13.6f, 8.2f); p.L(White, 1.7f, 6.4f, 11.8f, 13.6f, 11.8f); } },
        { "sysconst", p => { p.G(Blue, BlueD, 4, 1.6f, 15, 11.4f, 2.6f); p.L(White, 1.6f, 8, 5.6f, 15, 5.6f); p.L(White, 1.6f, 8, 9.2f, 15, 9.2f); p.Cut(0, 9.4f, 10.6f, 10.6f, 5); p.E(Amber, 5.2f, 14.6f, 4.4f); p.E(Ink, 5.2f, 14.6f, 1.6f); } },
        { "taskcard", p => { p.G(C(0xFFD98A), C(0xF2B23E), 2, 2, 13, 16.6f, 2.2f); p.R(White, 4, 5, 9, 11.6f, 1); p.R(SlateD, 5.4f, 0.8f, 6.2f, 3.4f, 1.2f); p.L(Slate, 1.3f, 5.8f, 8, 11, 8); p.L(Slate, 1.3f, 5.8f, 11, 9, 11); CheckBadge(p); } },
        { "window", p => { p.G(Light, C(0xC3D2F7), 1.5f, 2.5f, 17, 15, 2.4f); p.R(BlueD, 1.5f, 2.5f, 17, 4.4f, 2.4f); p.R(BlueD, 1.5f, 4.8f, 17, 2.1f, 0); } },
        { "detailview", p => { p.G(Light, C(0xC3D2F7), 1.5f, 2.5f, 17, 15, 2.4f); p.R(BlueD, 1.5f, 2.5f, 17, 4.4f, 2.4f); p.R(BlueD, 1.5f, 4.8f, 17, 2.1f, 0); for (int k = 0; k < 3; k++) { p.L(SlateD, 1.4f, 4.6f + 4.2f * k, 10, 6.6f + 4.2f * k, 10); p.L(SlateD, 1.4f, 4.6f + 4.2f * k, 13.8f, 6.6f + 4.2f * k, 13.8f); } } },
        { "refreshview", p => { p.G(Light, C(0xC3D2F7), 1, 5, 15, 13.4f, 2.2f); p.R(BlueD, 1, 5, 15, 4, 2.2f); p.L(SlateD, 1.4f, 4, 12, 6, 12); p.L(SlateD, 1.4f, 4, 15.4f, 6, 15.4f); p.Cut(6.4f, 0, 13.6f, 14, 4); p.A(Green, 2.2f, 10, 8, 5.4f, 5.4f, -90, 80); p.L(Green, 2.2f, 12, 7.8f, 15.2f, 11, 18.2f, 7.8f); } },
        { "treenew", p => { p.G(Blue, BlueD, 1.5f, 2, 6, 4.6f, 1.3f); p.L(Slate, 1.5f, 4.4f, 7, 4.4f, 15.4f, 8, 15.4f); p.L(Slate, 1.5f, 4.4f, 10.4f, 8, 10.4f); p.R(Light, 8.4f, 8.2f, 6, 4.2f, 1.2f); p.R(Light, 8.4f, 13.6f, 6, 4.2f, 1.2f); PlusBadge(p); } },
        { "finddown", p => { Lens(p, Light, 7, 7.4f, 5); p.Cut(12, 1, 8, 18, 2); Arrow(p, Cyan, 2, 16, 3, 16, 16.6f, 3); } },
        { "findup", p => { Lens(p, Light, 7, 7.4f, 5); p.Cut(12, 1, 8, 18, 2); Arrow(p, Cyan, 2, 16, 16.8f, 16, 3.2f, 3); } },
        { "errmsg", p => { p.E(Red, 10, 10, 8.8f); p.L(White, 2.2f, 6.8f, 6.8f, 13.2f, 13.2f); p.L(White, 2.2f, 13.2f, 6.8f, 6.8f, 13.2f); } },
        { "warnmsg", p => { p.P(Amber, 10, 2, 18.4f, 17, 1.6f, 17); p.L(Ink, 2, 10, 7.4f, 10, 11.6f); p.E(Ink, 10, 14.6f, 1.2f); } },
        { "infomsg", p => { p.E(Blue, 10, 10, 8.8f); p.E(White, 10, 5.8f, 1.3f); p.L(White, 2.2f, 10, 9.4f, 10, 14.4f); } },
        { "okmsg", p => { p.E(GreenD, 10, 10, 8.8f); p.L(White, 2.2f, 5.8f, 10.4f, 8.8f, 13.4f, 14.4f, 7); } },
        { "infobadge", p => { p.E(Amber, 10, 10, 8); p.E(Ink, 10, 6.2f, 1.2f); p.L(Ink, 2, 10, 9.6f, 10, 14); } },
        { "languages", p => { p.Page(Light, C(0xAFC3F2), 1, 1, 13, 16); p.L(Slate, 1.3f, 4, 5, 10, 5); p.L(Slate, 1.3f, 4, 8, 7, 8); p.Cut(6.6f, 6.6f, 13.4f, 13.4f, 6.6f); p.E(C(0x2FA8F0), 13.4f, 13.4f, 5.6f); p.A(White, 1, 13.4f, 13.4f, 2.2f, 5, 0, 360); p.L(White, 1, 8.6f, 13.4f, 18.2f, 13.4f); } },
        { "nameassign", p => { p.G(Blue, BlueD, 1, 1.5f, 18, 8, 2); p.L(White, 1.5f, 4, 5.5f, 11, 5.5f); p.E(Amber, 15, 5.5f, 1.6f); p.R(Cyan, 1.5f, 11.5f, 4, 5, 1); p.L(Light, 1.7f, 16, 11.4f, 16, 14, 9, 14); p.P(Light, 11, 11.2f, 11, 16.8f, 7, 14); p.L(Green, 2, 1.5f, 18.6f, 18, 18.6f); } },
        { "library", p => Book(p) },
        { "libnew", p => { Book(p); PlusBadge(p); } },
        { "libopen", p => { Book(p); p.Cut(7, 0, 13, 11, 4); p.A(Green, 2, 9.6f, 7, 5, 5, -90, 75); p.L(Green, 2, 11.8f, 6.4f, 14.8f, 9.4f, 17.6f, 6.4f); } },
        { "libtree", p => { Book(p); p.R(White, 5.4f, 5.4f, 9.2f, 8.2f, 1); p.R(Violet, 8.2f, 5.6f, 3.6f, 2.8f, 0.7f); p.L(SlateD, 1.2f, 10, 8.4f, 10, 9.8f); p.L(SlateD, 1.2f, 7, 11, 7, 9.8f, 13, 9.8f, 13, 11); p.R(Violet, 5.4f, 10.8f, 3.4f, 2.6f, 0.7f); p.R(Violet, 11.2f, 10.8f, 3.4f, 2.6f, 0.7f); } },
        { "libmanage", p => { Book(p); p.Cut(8.4f, 8, 11.6f, 12, 5); p.L(Slate, 2.2f, 11, 17.6f, 16.4f, 12.2f); p.O(Slate, 2, 14.6f, 9.4f, 4.4f, 4.4f, 2.2f); } },
        { "libinfo", p => { Book(p); p.Cut(9.4f, 8.6f, 10.6f, 11.4f, 5.3f); p.E(Slate, 14.8f, 14.4f, 4.4f); p.L(White, 1.8f, 12.6f, 14.4f, 17, 14.4f); } },
        { "dbstack", p => { p.Cylinder(C(0x9DB2FF), C(0x3552E8), 3.4f, 10, 13.2f, 8.4f, 4.2f); p.Cylinder(C(0xC4D1FF), C(0x5C7BFF), 3.4f, 1.6f, 13.2f, 8.6f, 4.2f); } },
        { "libsave", p => { Book(p); p.Cut(8.4f, 8.4f, 11.6f, 11.6f, 1.6f); p.R(BlueD, 9.4f, 9.4f, 9.8f, 9.6f, 1.4f); p.R(White, 11.6f, 9.4f, 5, 3.4f, 0.5f); p.R(White, 11.2f, 14.6f, 6.2f, 4.4f, 0.5f); } },
        { "libclose", p => { Book(p); p.Cut(0, 0, 13, 10.4f, 3); p.L(Slate, 2, 2.2f, 5, 7.6f, 5); p.A(Slate, 2, 7.6f, 8.4f, 3.4f, 3.4f, -90, 90); p.L(Slate, 2, 5, 2, 2, 5, 5, 8); } },
        { "reftext", p => { p.Page(Light, C(0xAFC3F2), 3, 1, 14, 18); p.L(BlueD, 1.3f, 7, 4, 6.4f, 9); p.L(BlueD, 1.3f, 10, 4, 9.4f, 9); p.L(BlueD, 1.2f, 5.4f, 5.4f, 11, 5.4f); p.L(BlueD, 1.2f, 5.2f, 7.6f, 10.8f, 7.6f); p.L(Slate, 1.3f, 6, 12.4f, 14, 12.4f); p.L(Slate, 1.3f, 6, 15.4f, 12, 15.4f); } },
        { "trimport", p => { Chart(p, 4, 8.4f, 15, 10.6f); Arrow(p, Light, 2, 14, 4, 2, 4, 2.8f); } },
        { "trexpmany", p => { Chart(p, 4, 1, 14, 9); p.Cut(0, 7, 15.4f, 12.6f, 2); Chart(p, 1, 8.4f, 13, 9.6f); p.Cut(8.4f, 11, 12, 8.6f, 2); Arrow(p, Light, 2, 9.6f, 15, 18.4f, 15, 2.8f); } },
        { "timeaxis", p => { p.Ring(Light, 1.7f, 7.6f, 6.8f, 5); p.L(Light, 1.5f, 7.6f, 4, 7.6f, 7, 9.6f, 8); Arrow(p, Blue, 2, 2, 16, 17.6f, 16, 2.8f); } },
    };
}
