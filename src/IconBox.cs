// Modern icons of the HMI Toolbox. The originals are 36x36 pixels, so these are shown in 40x40 cells.
using System;
using System.Collections.Generic;
using System.Drawing;

static partial class IconSet
{
    static readonly Color Sky = C(0x8DBBFF), Pale = C(0xAFC3F2), Deep = C(0x2B3554);

    static void Tile(Pen2 p) { p.G(Light, Pale, 1, 1, 18, 18, 2.2f); }
    // A small block at the lower right corner: this control shows a block of the PLC.
    static void Plc(Pen2 p) { p.Cut(8.8f, 10.6f, 11.2f, 9.4f, 2); p.R(Violet, 9.4f, 12.6f, 3, 1.5f, 0.6f); p.R(Violet, 9.4f, 16, 3, 1.5f, 0.6f); p.R(Violet, 17, 14.2f, 3, 1.5f, 0.6f); p.G(Violet, VioletD, 11, 11.4f, 7.2f, 7.8f, 1.5f); p.R(White, 13.2f, 13.6f, 2.8f, 3.2f, 0.7f); }
    static void Axes(Pen2 p) { p.L(SlateD, 1.1f, 4.4f, 4, 4.4f, 15.6f, 16, 15.6f); }
    static void Window(Pen2 p, float x, float y, float w, float h) { p.G(Light, Pale, x, y, w, h, 1.8f); p.R(Blue, x, y, w, 3.4f, 1.6f); p.R(Blue, x, y + 1.8f, w, 1.8f, 0); p.E(White, x + w - 2, y + 1.8f, 0.6f); p.E(White, x + w - 4, y + 1.8f, 0.6f); }
    static void Warn(Pen2 p, float x, float y, float s) { p.P(Amber, x, y - 5.2f * s, x + 6 * s, y + 5 * s, x - 6 * s, y + 5 * s); p.L(Ink, 1.5f * s, x, y - 1.6f * s, x, y + 1.4f * s); p.E(Ink, x, y + 3.4f * s, 0.85f * s); }
    static void Spin(Pen2 p) { p.G(Slate, SlateD, 13.4f, 2.6f, 4, 14.8f, 1); p.P(White, 13.9f, 6.2f, 15.4f, 4, 16.9f, 6.2f); p.P(White, 13.9f, 13.8f, 15.4f, 16, 16.9f, 13.8f); }

    static void Kind(Pen2 p) { p.G(C(0xFFD98A), C(0xF2B233), 0.8f, 0.8f, 18.2f, 18.2f, 3); }
    static void Lines(Pen2 p, Color back, Color ink, float x) { p.R(back, x, 9.6f, 7.4f, 9.6f, 1.2f); for (int k = 0; k < 3; k++) p.R(ink, x + 1.5f, 11.2f + 2.5f * k, 4.4f, 1.2f, 0.4f); }
    static void Ban(Pen2 p) { p.Cut(7.8f, 7.8f, 12.2f, 12.2f, 6.1f); p.E(White, 14.3f, 14.3f, 5); p.Ring(Red, 1.8f, 14.3f, 14.3f, 4.2f); p.L(Red, 1.6f, 11.6f, 17, 17, 11.6f); }
    static void Place(Pen2 p, int h, int v)
    {
        p.G(C(0x55659A), C(0x3F4C7A), 2.5f, 3.5f, 15, 13, 1.4f); p.O(Slate, 0.8f, 2.9f, 3.9f, 14.2f, 12.2f, 1.2f);
        float x = 3.4f + 3.1f * h, y = 4.4f + 2.6f * v; p.G(Light, Pale, x, y, 7, 6, 0.8f); p.E(Orange, x + 1.8f, y + 1.7f, 0.9f); p.P(Blue, x + 0.8f, y + 5.2f, x + 2.8f, y + 2.8f, x + 4, y + 4, x + 5, y + 3, x + 6.3f, y + 5.2f);
    }

    static readonly Dictionary<string, Action<Pen2>> box = new Dictionary<string, Action<Pen2>>
    {
        // Settings > General > Library: what is wrong with a type or with its version.
        { "typeundo", p => { Kind(p); p.Cut(6.6f, 7.4f, 13.4f, 12.6f, 3); p.L(Blue, 1.9f, 11, 8.6f, 8, 11.6f, 11, 14.6f); p.L(Blue, 1.9f, 8.6f, 11.6f, 14.4f, 11.6f); p.A(Blue, 1.9f, 14.4f, 15, 3.6f, 3.4f, -90, 180); } },
        { "typedup", p => { Kind(p); p.Cut(6.4f, 6.4f, 13.6f, 13.6f, 2.4f); p.R(Slate, 7.4f, 7.4f, 7, 9.6f, 1.2f); p.Cut(10.6f, 8.6f, 9.4f, 11.4f, 1.6f); Lines(p, White, SlateD, 11.6f); } },
        { "typehalf", p => { Kind(p); p.Cut(7.6f, 7.6f, 12.4f, 12.4f, 6.2f); p.E(Light, 14.2f, 14.2f, 5.2f); p.Pie(Blue, 14.2f, 14.2f, 5.2f, 90, 180); } },
        { "typemulti", p => { Kind(p); p.Cut(6.4f, 6.4f, 13.6f, 13.6f, 2.4f); Lines(p, Sky, BlueD, 7.4f); p.Cut(12.6f, 6.4f, 7.4f, 13.6f, 1.6f); p.R(Blue, 13.6f, 7.4f, 6, 11.8f, 1.2f); for (int k = 0; k < 3; k++) p.R(White, 14.8f, 9.6f + 3 * k, 3.6f, 1.4f, 0.5f); } },
        { "typeban", p => { Kind(p); Ban(p); } },
        { "typebanlib", p => { Kind(p); p.Cut(11.4f, 0, 9, 6.4f, 0); p.P(Sky, 12.8f, 1, 19, 1, 19, 7.2f); Ban(p); } },
        { "projserver", p => { p.G(C(0x9AA8CE), C(0x6C7BA6), 1, 1, 10.6f, 17.6f, 1.6f); for (int k = 0; k < 3; k++) p.R(Deep, 2.8f, 3 + 3.2f * k, 7, 1.5f, 0.6f); p.R(Cyan, 2.8f, 13, 2.4f, 1.6f, 0.6f); p.Cut(7, 6.6f, 13, 13.4f, 2); p.Page(White, C(0xC3D2F7), 8.2f, 7.6f, 10.6f, 11.6f); p.L(Blue, 1.3f, 10.6f, 11, 16.4f, 11); p.L(Blue, 1.3f, 10.6f, 13.6f, 16.4f, 13.6f); p.L(Blue, 1.3f, 10.6f, 16.2f, 14, 16.2f); } },
        { "infosign", p => { p.E(Blue, 12, 10, 6); p.E(White, 12, 7, 1.05f); p.L(White, 1.9f, 12, 9.7f, 12, 13); } },
        // Settings > Visualization > Position: where the old screen goes on the new one.
        { "tileview", p => { p.R(Blue, 1, 2, 18, 16, 2.2f); p.R(White, 2.2f, 5.2f, 15.6f, 11.6f, 1); p.R(Blue, 4, 6.8f, 5.2f, 3.8f, 0.8f); p.R(Orange, 10.8f, 6.8f, 5.2f, 3.8f, 0.8f); p.R(Violet, 4, 11.8f, 5.2f, 3.8f, 0.8f); p.R(Green, 10.8f, 11.8f, 5.2f, 3.8f, 0.8f); } },
        { "pos00", p => Place(p, 0, 0) }, { "pos10", p => Place(p, 1, 0) }, { "pos20", p => Place(p, 2, 0) },
        { "pos01", p => Place(p, 0, 1) }, { "pos11", p => Place(p, 1, 1) }, { "pos21", p => Place(p, 2, 1) },
        { "pos02", p => Place(p, 0, 2) }, { "pos12", p => Place(p, 1, 2) }, { "pos22", p => Place(p, 2, 2) },
        { "tileplc", p => { p.G(C(0x9AA8CE), C(0x6C7BA6), 0.6f, 1, 18.8f, 18, 1.2f); p.R(C(0x4A5880), 8, 1, 11.4f, 18, 1.2f); p.R(C(0x4A5880), 7.4f, 1, 2, 18, 0); p.G(C(0x5B6A98), C(0x3F4C74), 8.2f, 1.8f, 10.4f, 16.4f, 0.8f); p.R(Cyan, 2.6f, 2.8f, 2.8f, 14.4f, 0.6f); for (int k = 0; k < 4; k++) p.R(Pale, 10.8f, 4.4f + 3.4f * k, 5.2f, 0.9f, 0.4f); } },
        { "tilehmi", p => { p.G(C(0x9AA8CE), C(0x6C7BA6), 0.4f, 2.8f, 19.2f, 14.4f, 1.4f); p.R(Deep, 2, 4.4f, 12.6f, 11.2f, 0.8f); p.G(C(0x8FE3F5), C(0x5B9DFF), 2.6f, 5, 11.4f, 10, 0.5f); p.R(White, 4.2f, 6.8f, 4.6f, 1, 0.5f); p.R(White, 4.2f, 8.8f, 3, 1, 0.5f); for (int k = 0; k < 3; k++) p.E(Light, 17, 6.4f + 3.6f * k, 0.9f); } },
        { "tilepc", p => { p.R(C(0x7F8DB5), 2, 1, 16, 12.2f, 1.2f); p.G(C(0x8FE3F5), C(0x5B9DFF), 3, 2, 14, 10.2f, 0.6f); p.R(C(0x7F8DB5), 8, 13, 4, 1.6f, 0); p.G(C(0x9AA8CE), C(0x6C7BA6), 1, 14.6f, 18, 4.4f, 1); p.R(Deep, 3, 16.2f, 6, 1.1f, 0.4f); p.E(Green, 16.2f, 16.8f, 0.9f); } },
        { "tbtext", p => { p.L(Light, 2.2f, 4.4f, 17, 10, 3, 15.6f, 17); p.L(Light, 2, 6.6f, 12, 13.4f, 12); } },
        { "tbimage", p => { Tile(p); p.E(Orange, 7, 6.6f, 2.2f); p.P(Blue, 2.8f, 16.6f, 8, 9.6f, 11, 13.4f, 13, 11, 17.2f, 16.6f); } },
        { "tbline", p => p.L(Sky, 1.6f, 3, 17, 17, 3) },
        { "tbrect", p => p.G(Sky, BlueD, 1, 3.4f, 18, 13.2f, 1.6f) },
        { "tbcircle", p => { p.E(BlueD, 10, 10, 9); p.E(Blue, 10, 10, 8.2f); p.A(Sky, 1.4f, 10, 10, 6, 6, 190, 80); } },
        { "tbellipse", p => { p.El(BlueD, 1, 4.8f, 18, 10.4f); p.El(Blue, 1.8f, 5.6f, 16.4f, 8.8f); p.A(Sky, 1.3f, 10, 10, 6, 2.7f, 190, 80); } },
        { "tbpolyline", p => p.L(Sky, 1.6f, 2.4f, 12.6f, 11.6f, 3, 11.6f, 10.6f, 17.4f, 16.6f, 2.4f, 16.6f) },
        { "tbpolygon", p => { p.P(Blue, 1.6f, 11.6f, 12, 2.4f, 12, 10, 19, 17, 1.6f, 17); p.L(Sky, 1.1f, 2.2f, 12, 11.4f, 3.6f, 11.4f, 10.2f, 17.6f, 16.4f, 2.2f, 16.4f, 2.2f, 12); } },
        { "tbarc", p => p.A(Sky, 1.6f, 10, 10, 8, 8, 0, 270) },
        { "tbellarc", p => p.A(Sky, 1.6f, 10, 10, 8.2f, 4.6f, 0, 270) },
        { "tbpie", p => { p.E(BlueD, 10, 10, 9); p.E(Blue, 10, 10, 8.2f); p.Cut(10.4f, 0, 9.6f, 9.6f, 0); p.L(Sky, 1.1f, 10, 2, 10, 10, 18, 10); } },
        { "tbellpie", p => { p.El(BlueD, 1, 4.8f, 18, 10.4f); p.El(Blue, 1.8f, 5.6f, 16.4f, 8.8f); p.Cut(10.4f, 0, 9.6f, 9.6f, 0); p.L(Sky, 1.1f, 10, 5.6f, 10, 10, 18, 10); } },
        { "tbiofield", p => { p.R(Slate, 1, 4.4f, 18, 11.2f, 2); p.R(Deep, 2, 5.4f, 16, 9.2f, 1.2f); p.Ring(Cyan, 1.2f, 5.4f, 10, 1.9f); p.E(Cyan, 8.7f, 12, 0.7f); p.L(Cyan, 1.2f, 10.2f, 8.8f, 11.2f, 8, 11.2f, 12); p.L(Cyan, 1.2f, 13.2f, 8.6f, 14.6f, 7.9f, 15.6f, 9, 13.2f, 12, 15.9f, 12); } },
        { "tbsymlist", p => { Tile(p); p.L(SlateD, 1.3f, 4, 8.8f, 6.8f, 3.6f, 9.6f, 8.8f); p.L(SlateD, 1.1f, 5.2f, 7.2f, 8.4f, 7.2f); p.L(BlueD, 1.3f, 4, 16.4f, 6.8f, 11.2f, 9.6f, 16.4f); p.L(BlueD, 1.1f, 5.2f, 14.8f, 8.4f, 14.8f); Spin(p); } },
        { "tbcombo", p => { p.G(Light, Pale, 1, 4.8f, 18, 10.4f, 2); p.L(SlateD, 1.5f, 4.4f, 7.6f, 4.4f, 12.4f); p.Ring(SlateD, 1.4f, 8, 10, 1.9f); p.R(Blue, 12, 4.8f, 7, 10.4f, 2); p.L(White, 1.5f, 13.8f, 9.2f, 15.5f, 11, 17.2f, 9.2f); } },
        { "tblistbox", p => { Tile(p); for (int k = 0; k < 5; k++) p.R(k == 1 ? Blue : SlateD, 3, 3.6f + 2.8f * k, 8.8f, 1.6f, 0.7f); Spin(p); } },
        { "tbbutton", p => { p.R(SlateD, 1, 5.4f, 18, 10.4f, 2.4f); p.G(C(0xC9D4F2), C(0x8FA0CC), 1, 4.4f, 18, 10, 2.4f); p.R(White, 6, 8.6f, 8, 1.6f, 0.8f); } },
        { "tbswitch", p => { p.R(Slate, 1, 1.6f, 18, 16.8f, 2.4f); p.R(Deep, 2.2f, 2.8f, 15.6f, 14.4f, 1.6f); p.Ring(Light, 1.1f, 6, 5.8f, 1.5f); p.L(Light, 1.3f, 14, 4.2f, 14, 7.4f); p.R(Green, 4, 9.6f, 12, 5.8f, 2.9f); p.E(White, 13, 12.5f, 2.2f); } },
        { "tbbar", p => { p.R(Deep, 2.6f, 1.2f, 8, 17.6f, 1.4f); p.R(Blue, 2.6f, 5, 8, 13.8f, 1.4f); p.R(Green, 2.6f, 13, 8, 5.8f, 1.4f); p.R(Green, 2.6f, 13, 8, 2, 0); for (int k = 0; k < 5; k++) p.R(Light, 12.6f, 1.8f + 3.8f * k, k % 2 == 0 ? 5 : 3, 1.3f, 0.5f); } },
        { "tbslider", p => { p.R(Slate, 6.4f, 1.2f, 2, 17.6f, 1); p.G(Sky, BlueD, 2.4f, 5, 10, 5, 1.6f); p.R(White, 4, 7, 6.8f, 1, 0.5f); for (int k = 0; k < 5; k++) p.R(Light, 14.2f, 1.8f + 3.8f * k, k % 2 == 0 ? 4 : 2.6f, 1.3f, 0.5f); } },
        { "tbgauge", p => { p.E(Light, 10, 10, 9); p.E(Deep, 10, 10, 8); p.A(Green, 2, 10, 10, 6.2f, 6.2f, 140, 60); p.A(Amber, 2, 10, 10, 6.2f, 6.2f, 212, 100); p.A(C(0xFF5A5A), 2, 10, 10, 6.2f, 6.2f, 325, 72); p.L(White, 1.5f, 10, 10.6f, 6.6f, 6.8f); p.E(White, 10, 10.6f, 1.6f); } },
        { "tbclock", p => { p.E(Blue, 10, 10, 9); p.E(Light, 10, 10, 7.6f); p.L(SlateD, 1.5f, 10, 5, 10, 10.4f, 13.8f, 10.4f); } },
        { "tbcheck", p => { p.R(Blue, 1.4f, 2, 7, 7, 1.6f); p.L(White, 1.4f, 3, 5.6f, 4.5f, 7, 7, 3.9f); p.R(Slate, 1.4f, 11, 7, 7, 1.6f); p.R(Deep, 2.5f, 12.1f, 4.8f, 4.8f, 0.8f); p.R(Light, 11, 4.6f, 8, 1.6f, 0.8f); p.R(Light, 11, 13.6f, 8, 1.6f, 0.8f); } },
        { "tbradio", p => { p.E(Blue, 4.9f, 5.4f, 3.7f); p.E(White, 4.9f, 5.4f, 1.6f); p.E(Slate, 4.9f, 14.6f, 3.7f); p.E(Deep, 4.9f, 14.6f, 2.5f); p.R(Light, 11, 4.6f, 8, 1.6f, 0.8f); p.R(Light, 11, 13.8f, 8, 1.6f, 0.8f); } },
        { "tbalarm", p => { p.Mail(0.8f, 1.2f, 12, 8); p.Cut(4.6f, 5.4f, 15.4f, 14.6f, 3); Warn(p, 12.4f, 13, 1.1f); } },
        { "tbalarmlist", p => { p.Mail(0.8f, 1.2f, 12, 8); for (int k = 0; k < 3; k++) p.R(Light, 0.8f, 10.8f + 3 * k, 6, 1.5f, 0.7f); p.Cut(6, 6, 14, 14, 3); Warn(p, 13.2f, 13.2f, 1.05f); } },
        { "tbtrend", p => { Tile(p); Axes(p); p.L(Violet, 1.7f, 5.6f, 12.8f, 8, 8.4f, 11, 9.6f, 15.6f, 5); } },
        { "tbfxy", p => { Tile(p); Axes(p); p.L(Violet, 1.6f, 5.6f, 10.6f, 8, 12.6f, 11.4f, 8.8f, 15.6f, 5.4f); p.L(BlueD, 1.1f, 6.2f, 3.2f, 7.4f, 5, 8.6f, 3.2f); p.L(BlueD, 1.1f, 7.4f, 5, 7, 6.6f); p.L(BlueD, 1.1f, 13, 11, 15.4f, 14); p.L(BlueD, 1.1f, 15.4f, 11, 13, 14); } },
        { "tbtrendtable", p => { p.G(Light, Pale, 0.8f, 0.8f, 14, 14, 1.8f); for (int r = 0; r < 4; r++) for (int c = 0; c < 3; c++) p.R(SlateD, 2.6f + 3.8f * c, 3 + 2.8f * r, 2.8f, 1.2f, 0.5f); p.Cut(5.8f, 6.8f, 14.2f, 13.2f, 2); p.G(C(0x3FB6DC), C(0x2586AE), 7, 8, 12.4f, 11.2f, 1.8f); p.L(White, 1.4f, 8.8f, 16, 11.6f, 12.4f, 14, 14.2f, 17.6f, 10.2f); } },
        { "tbscreenwin", p => { Window(p, 1, 1.4f, 18, 17.2f); p.R(Blue, 3.6f, 7.6f, 3.4f, 8.6f, 0.8f); p.R(Green, 3.6f, 13, 3.4f, 3.2f, 0.8f); for (int k = 0; k < 3; k++) p.R(SlateD, 8, 8 + 3.2f * k, 2.4f, 1.1f, 0.4f); p.R(Slate, 12, 13.4f, 5, 2.8f, 0.8f); } },
        { "tbdetail", p => { p.R(Slate, 0.8f, 2, 18.4f, 16, 2.2f); p.G(Light, Pale, 2.4f, 3.6f, 15.2f, 12.8f, 1); p.Ring(BlueD, 1.5f, 7.2f, 10, 2.8f); p.R(SlateD, 11.8f, 5.4f, 4, 1.2f, 0.5f); p.R(SlateD, 11.8f, 7.6f, 4, 1.2f, 0.5f); p.Ring(Cyan, 1.3f, 13.8f, 12.6f, 1.8f); } },
        { "tbrecipe", p => { p.R(C(0x8DD3F5), 4.2f, 1.2f, 14, 9, 1.2f); p.R(C(0xB9E4FA), 3.2f, 3.4f, 14, 9, 1.2f); p.R(Light, 2.2f, 5.6f, 14, 9, 1.2f); p.G(Blue, BlueD, 0.8f, 10, 17.4f, 8.8f, 1.8f); p.R(White, 6.6f, 13, 5.8f, 2.2f, 1); } },
        { "tbdiag", p => { Tile(p); p.A(SlateD, 1.5f, 8, 7, 3.4f, 5, 0, 180); p.L(SlateD, 1.5f, 4.6f, 4, 4.6f, 7); p.L(SlateD, 1.5f, 11.4f, 4, 11.4f, 7); p.A(SlateD, 1.5f, 11.4f, 12.2f, 3.4f, 4, 70, 110); p.E(Blue, 13.8f, 13, 2); } },
        { "tbweb", p => { Window(p, 1, 1.4f, 15.4f, 14.4f); p.Cut(6, 6.6f, 14, 13.4f, 6.6f); Globe(p, 13, 13.4f, 6); } },
        { "tbmedia", p => { p.A(C(0xFF6B5E), 2.8f, 10, 10, 7.6f, 7.6f, 184, 82); p.A(Green, 2.8f, 10, 10, 7.6f, 7.6f, 274, 82); p.A(Amber, 2.8f, 10, 10, 7.6f, 7.6f, 4, 82); p.A(Blue, 2.8f, 10, 10, 7.6f, 7.6f, 94, 82); p.E(Light, 10, 10, 5.4f); p.P(BlueD, 8.2f, 6.8f, 8.2f, 13.2f, 13.6f, 10); } },
        { "tbcustom", p => { Tile(p); Color[] c = { C(0xFF5A5A), Orange, Green, C(0xFF5A5A), Slate, Violet }; for (int k = 0; k < 6; k++) p.R(c[k], 3.4f + 4.8f * (k % 3), 4.4f + 4.8f * (k / 3), 3.6f, 3.6f, 0.9f); p.Cut(9.6f, 11, 10.4f, 9, 2); p.R(Light, 12, 12.4f, 5, 6, 1.4f); p.L(Light, 1.3f, 9.8f, 15.4f, 12, 15.4f); p.L(Light, 1.3f, 17, 13.8f, 19.2f, 13.8f); p.L(Light, 1.3f, 17, 17, 19.2f, 17); } },
        { "tbtouch", p => { Tile(p); p.R(Blue, 4.4f, 4, 3, 9, 1.5f); p.R(Blue, 4.4f, 9.2f, 8.6f, 7, 2.6f); p.L(SlateD, 1.5f, 10, 5.8f, 16, 5.8f); p.L(SlateD, 1.5f, 13.6f, 3.4f, 16.2f, 5.8f, 13.6f, 8.2f); } },
        { "tbalarmind", p => { p.G(Light, Pale, 9, 1, 10, 14, 1.6f); p.L(Green, 1.7f, 12.6f, 5.4f, 14.4f, 7.4f, 17.2f, 3.6f); p.R(SlateD, 12.6f, 10.4f, 4, 1.4f, 0.7f); p.Cut(0.2f, 3.4f, 11.6f, 16.4f, 2); p.G(Light, Pale, 1, 4.2f, 10, 14.6f, 1.6f); Warn(p, 6, 9.4f, 0.62f); p.R(SlateD, 4, 14.8f, 4, 1.4f, 0.7f); } },
        { "tbplctable", p => { Tile(p); for (int k = 0; k < 9; k++) p.R(SlateD, 3.2f + 4.9f * (k % 3), 4 + 3 * (k / 3), 3.6f, 1.4f, 0.7f); Plc(p); } },
        { "tbgraph", p => { Tile(p); p.R(C(0xFFD08A), 1, 7.4f, 18, 5, 0); p.L(SlateD, 1.2f, 10, 3, 10, 17); p.R(Slate, 6.4f, 2.8f, 7.2f, 3, 0.8f); p.R(Orange, 6.4f, 8.4f, 7.2f, 3, 0.8f); p.R(Slate, 6.4f, 14, 7.2f, 3, 0.8f); Plc(p); } },
        { "tbplccode", p => { Tile(p); p.R(Violet, 2.8f, 6.6f, 4, 2, 0.8f); p.R(Violet, 2.8f, 11.4f, 4, 2, 0.8f); p.R(Violet, 13.2f, 9, 4, 2, 0.8f); p.G(Violet, VioletD, 5.6f, 4.8f, 8.8f, 10.4f, 1.8f); p.R(White, 8.6f, 8, 3.2f, 4, 0.8f); } },
        { "tbreport", p => { p.G(Light, Pale, 3.6f, 1.6f, 12.8f, 16.8f, 1.8f); p.R(Blue, 3.6f, 1.6f, 12.8f, 2, 1); p.R(SlateD, 6, 6, 8, 1.3f, 0.6f); p.R(SlateD, 6, 8.8f, 8, 1.3f, 0.6f); p.R(Violet, 6, 14.2f, 1.6f, 2, 0.3f); p.R(Blue, 8.2f, 13.4f, 1.6f, 2.8f, 0.3f); p.R(Orange, 10.4f, 12.6f, 1.6f, 3.6f, 0.3f); p.R(Cyan, 12.6f, 11.8f, 1.6f, 4.4f, 0.3f); } },
        { "tbaudit", p => { p.G(Light, Pale, 3.6f, 1.6f, 12.8f, 16.8f, 1.8f); p.R(Blue, 3.6f, 1.6f, 12.8f, 2, 1); p.R(SlateD, 6, 8.8f, 8, 1.3f, 0.6f); p.R(Violet, 6, 14.2f, 1.6f, 2, 0.3f); p.R(Orange, 8.2f, 13, 1.6f, 3.2f, 0.3f); p.E(C(0xCFE6FF), 7, 7, 4.6f); p.Ring(BlueD, 1.7f, 7, 7, 4.8f); p.L(BlueD, 2.6f, 10.8f, 10.8f, 16, 16); } },
    };
}
