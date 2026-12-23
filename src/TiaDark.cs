// TiaDark: shows the TIA Portal main window in dark colors.
// The program reads the picture of the TIA window, recolors it and draws it on a
// click-through overlay. Only changed parts are redrawn: over Remote Desktop a window
// that is redrawn all the time is sent as blurred video.
// TIA itself, its settings and its projects are not touched.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

static class Native
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)]
    public struct BITMAPINFO { public int Size, Width, Height; public short Planes, BitCount; public int Compression, SizeImage, X, Y, Used, Important, Colors; }
    [StructLayout(LayoutKind.Sequential)]
    public struct LASTINPUT { public int Size; public uint Time; }

    public delegate bool EnumProc(IntPtr h, IntPtr l);

    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr v);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] public static extern bool EnumChildWindows(IntPtr h, EnumProc p, IntPtr l);
    [DllImport("user32.dll")] public static extern int SetWindowRgn(IntPtr h, IntPtr rgn, bool redraw);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateRectRgn(int l, int t, int r, int b);
    [DllImport("gdi32.dll")] public static extern int CombineRgn(IntPtr d, IntPtr a, IntPtr b, int mode);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
    public delegate void EventProc(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint thread, uint time);
    [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint from, uint to, IntPtr mod, EventProc p, uint pid, uint thread, uint flags);
    [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("user32.dll")] public static extern IntPtr BeginDeferWindowPos(int n);
    [DllImport("user32.dll")] public static extern IntPtr DeferWindowPos(IntPtr d, IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] public static extern bool EndDeferWindowPos(IntPtr d);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassNameW(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] public static extern IntPtr GetWindowLongPtr(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] public static extern bool RedrawWindow(IntPtr h, IntPtr r, IntPtr rgn, uint f);
    [DllImport("user32.dll")] public static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint f);
    [DllImport("user32.dll")] public static extern bool GetLayeredWindowAttributes(IntPtr h, out uint key, out byte alpha, out uint f);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref LASTINPUT i);
    [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetWindowDC(IntPtr h);
    [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFO bi, uint use, out IntPtr bits, IntPtr sec, uint off);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")] public static extern bool GdiFlush();
    [DllImport("gdi32.dll")] public static extern bool BitBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, int rop);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
    [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr m, int type, out uint x, out uint y);
    [DllImport("gdi32.dll")] public static extern bool PatBlt(IntPtr dc, int x, int y, int w, int h, uint rop);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, uint flags);
    [DllImport("user32.dll")] public static extern bool IsHungAppWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern int GetDpiForWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern uint GetSystemDpiForProcess(IntPtr h);
    [DllImport("kernel32.dll")] public static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref POINT p);
    [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] public static extern int memcmp(IntPtr a, IntPtr b, UIntPtr n);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int size);
    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] public static extern int DwmGetInt(IntPtr h, int a, out int v, int size);
}

// 32-bit top-down picture that GDI can draw into.
class Dib : IDisposable
{
    public readonly int W, H; public readonly IntPtr Dc, Bits; readonly IntPtr bmp, old;
    public Dib(int w, int h)
    {
        W = w; H = h; Dc = Native.CreateCompatibleDC(IntPtr.Zero);
        Native.BITMAPINFO b = new Native.BITMAPINFO();
        b.Size = 40; b.Width = w; b.Height = -h; b.Planes = 1; b.BitCount = 32;
        bmp = Native.CreateDIBSection(Dc, ref b, 0, out Bits, IntPtr.Zero, 0);
        if (bmp == IntPtr.Zero) throw new OutOfMemoryException("No memory for the picture");
        old = Native.SelectObject(Dc, bmp);
    }
    public void Dispose() { Native.SelectObject(Dc, old); Native.DeleteObject(bmp); Native.DeleteDC(Dc); }
}

class Overlay : Form
{
    const int Tile = 32, SRCCOPY = 0xCC0020;
    // TIA knows only the display scale it started with (it is system DPI aware). On a monitor with another scale
    // Windows stretches its windows: they keep the pixels TIA drew, and the screen shows them larger or smaller.
    // Then the picture is made and recolored in the pixels of TIA, as on its own scale, and only the dark result
    // is stretched for the screen, the way Windows does it with the original.
    double zoom = 1; // pixels of TIA for one pixel of the screen
    Dib show; bool showOld; Stretcher stretch; // the dark picture in pixels of the screen, when zoom is not 1
    Dib Seen { get { return zoom == 1 || show == null ? dst : show; } }
    static int MonitorDpi(IntPtr h)
    {
        uint x, y; IntPtr m = Native.MonitorFromWindow(h, 2); // nearest
        try { if (m != IntPtr.Zero && Native.GetDpiForMonitor(m, 0, out x, out y) == 0 && x >= 48) return (int)x; } catch (DllNotFoundException) { } catch (EntryPointNotFoundException) { }
        return Native.GetDpiForWindow(h);
    }
    double TiaZoom() { int w = Native.GetDpiForWindow(target), m = MonitorDpi(target); return w < 48 || m < 48 || w == m ? 1 : (double)w / m; }
    // A length on the screen, and a place on the screen relative to the picture, in pixels of the picture.
    int Z(int v) { return zoom == 1 ? v : (int)Math.Floor(v * zoom + 0.5); }
    Rectangle ToPic(Rectangle p, Rectangle pic) { return Rectangle.FromLTRB(Z(p.Left - pic.X), Z(p.Top - pic.Y), Z(p.Right - pic.X), Z(p.Bottom - pic.Y)); }
    // A part of the picture on the screen, relative to the overlay, with a pixel more around it for the blending.
    Rectangle OnScreen(Rectangle q)
    {
        if (zoom == 1) return q;
        Rectangle s = Rectangle.FromLTRB((int)Math.Floor(q.Left / zoom) - 1, (int)Math.Floor(q.Top / zoom) - 1, (int)Math.Ceiling(q.Right / zoom) + 1, (int)Math.Ceiling(q.Bottom / zoom) + 1);
        return Rectangle.Intersect(s, new Rectangle(0, 0, show.W, show.H));
    }
    static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
    static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
    const uint SWP_NOACTIVATE = 0x10, SWP_SHOWWINDOW = 0x40, SWP_HIDEWINDOW = 0x80, SWP_NOMOVE = 2, SWP_NOSIZE = 1, SWP_NOZORDER = 4;

    Pacer pacer; int pace = 30, changedAt = Environment.TickCount, hotAt = Environment.TickCount - 100000;
    readonly ModeButton button;
    bool buttonShown, buttonPlaced;
    readonly List<IntPtr> layers = new List<IntPtr>();
    readonly List<Rectangle> areas = new List<Rectangle>(); // visible parts of the layers, on the screen
    readonly Dictionary<IntPtr, uint> keys = new Dictionary<IntPtr, uint>(); // see-through color of shaped windows
    // Dialogs can hang over the edge of the main window: the picture grows by these margins.
    const int MarginStep = 256; // the size of a recolored block, so that blocks stay where they are
    int left, top, right, bottom;
    Size mainSize;
    Dib src, prev, dst, work;
    Shot[] shots; PicTile[] tiles;
    int placedAt, placedLayers; bool unplaced; // the window still has to go to the place of the picture
    Dib solo; // the main window alone, made when something of TIA lies over it
    class Sheet { public Dib Pic, Work; public Rectangle R; public Shot[] Shots; public PicTile[] Tiles; } // one window above the main window
    readonly List<Sheet> sheets = new List<Sheet>(); int sheetCount;
    IntPtr target = IntPtr.Zero, anchor, blocker;
    uint targetPid;
    bool shown, placed, full;
    Rectangle last;
    int idleFrames, holesAt;
    List<Rectangle> holes = new List<Rectangle>();
    string shape = "";

    // One overlay for each running TIA. The menu and the switch belong to the program.
    public static bool On = true;
    static readonly uint Self = (uint)Process.GetCurrentProcess().Id;
    static readonly HashSet<IntPtr> Buttons = new HashSet<IntPtr>();
    public static bool Several;
    bool closed;

    public Overlay(Action toggle, ContextMenuStrip menu)
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Text = "TiaDark overlay";

        button = new ModeButton(toggle, menu); Buttons.Add(button.Handle);

    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams p = base.CreateParams;
            // LAYERED | TRANSPARENT (click-through) | TOOLWINDOW | NOACTIVATE
            p.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x8000000;
            return p;
        }
    }

    // Tick() decides when the window becomes visible.
    protected override void SetVisibleCore(bool value)
    {
        base.SetVisibleCore(false);
    }

    public void Open()
    {
        CreateHandle();
        Native.SetLayeredWindowAttributes(Handle, 0, 255, 2);
        button.Dark = On;
        pacer = new Pacer(Handle); pacer.Next(1);
    }

    // The main window of a TIA can change: first the start picture, then the real window.
    public void Follow(IntPtr window, uint pid)
    {
        target = window; if (pid == targetPid) return;
        targetPid = pid; Unhook(); moveProc = Moved;
        moveHook = Native.SetWinEventHook(0x800B, 0x800B, IntPtr.Zero, moveProc, pid, 0, 0); // OBJECT_LOCATIONCHANGE
    }
    void Unhook() { if (moveHook != IntPtr.Zero) Native.UnhookWinEvent(moveHook); moveHook = IntPtr.Zero; }

    // While the user drags the TIA window its picture stays the same. Windows reports every step,
    // and the overlay only goes along: no new picture is made until the window stands still.
    const int Rest = 120; // ms
    Native.EventProc moveProc; IntPtr moveHook;
    Rectangle seat; // the place of TIA that belongs to the place of the overlay
    bool busy; int movedAt; bool moving;

    void Moved(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint thread, uint time)
    {
        if (obj != 0) return;
        if (h == target) Track(); else if (layers.Count == 2 && layers[1] == h) Slide(h);
    }

    // A dialog that is dragged over TIA: its dark picture goes along, and what it uncovers comes from
    // the picture that was kept when the dialog opened. The real picture is made when it stands still.
    Dib under; bool keptUnder; Rectangle main;

    void Slide(IntPtr h)
    {
        if (zoom != 1 || busy || closed || !shown || last.IsEmpty || !keptUnder || under == null || under.W != dst.W || under.H != dst.H || areas.Count != 2 || keys.ContainsKey(h)) return;
        Rectangle old = areas[1], now = Rectangle.Intersect(VisibleRect(h), SystemInformation.VirtualScreen);
        if (steps.Count != 1 || now == old || now.Size != old.Size || !last.Contains(now)) return; // the next tick does it
        areas[1] = now; steps[0] = new Step(now, false); UpdateShape(main, last);
        Rectangle a = old, b = now, all = Rectangle.Union(old, now); a.Offset(-last.X, -last.Y); b.Offset(-last.X, -last.Y); all.Offset(-last.X, -last.Y);
        Native.BitBlt(dst.Dc, b.X, b.Y, b.Width, b.Height, dst.Dc, a.X, a.Y, SRCCOPY);
        foreach (Rectangle p in Rest4(a, b)) Native.BitBlt(dst.Dc, p.X, p.Y, p.Width, p.Height, under.Dc, p.X, p.Y, SRCCOPY);
        foreach (Rectangle p in new Rectangle[] { a, b }) Native.PatBlt(prev.Dc, p.X, p.Y, p.Width, p.Height, 0x550009); // DSTINVERT: make it new later
        Native.GdiFlush();
        IntPtr dc = Native.GetDC(Handle); Native.BitBlt(dc, all.X, all.Y, all.Width, all.Height, dst.Dc, all.X, all.Y, SRCCOPY); Native.ReleaseDC(Handle, dc);
        movedAt = Environment.TickCount; moving = true;
    }

    // The parts of a that b does not cover.
    static List<Rectangle> Rest4(Rectangle a, Rectangle b)
    {
        List<Rectangle> l = new List<Rectangle>(); Rectangle c = Rectangle.Intersect(a, b); if (c.IsEmpty) { l.Add(a); return l; }
        l.Add(Rectangle.FromLTRB(a.Left, a.Top, a.Right, c.Top)); l.Add(Rectangle.FromLTRB(a.Left, c.Bottom, a.Right, a.Bottom));
        l.Add(Rectangle.FromLTRB(a.Left, c.Top, c.Left, c.Bottom)); l.Add(Rectangle.FromLTRB(c.Right, c.Top, a.Right, c.Bottom));
        l.RemoveAll(delegate(Rectangle r) { return r.Width <= 0 || r.Height <= 0; }); return l;
    }

    void Track()
    {
        if (busy || closed || !shown || last.IsEmpty || seat.IsEmpty || Native.IsIconic(target)) return;
        Rectangle now = Place(target); int dx = now.X - seat.X, dy = now.Y - seat.Y;
        if (now.Size != seat.Size || (dx == 0 && dy == 0)) return;
        const uint f = SWP_NOACTIVATE | SWP_NOZORDER | SWP_NOSIZE | 0x200;
        Native.RECT b; IntPtr d = Native.BeginDeferWindowPos(2);
        d = Native.DeferWindowPos(d, Handle, IntPtr.Zero, last.X + dx, last.Y + dy, 0, 0, f);
        if (d != IntPtr.Zero && buttonShown && Native.GetWindowRect(button.Handle, out b)) d = Native.DeferWindowPos(d, button.Handle, IntPtr.Zero, b.Left + dx, b.Top + dy, 0, 0, f);
        if (d == IntPtr.Zero || !Native.EndDeferWindowPos(d)) return; // the next tick moves it
        seat = now; last.Offset(dx, dy); movedAt = Environment.TickCount; moving = true;
        for (int n = 0; n < holes.Count; n++) { Rectangle p = holes[n]; p.Offset(dx, dy); holes[n] = p; }
    }

    static Rectangle Place(IntPtr h)
    {
        Native.RECT r; if (Native.DwmGetWindowAttribute(h, 9, out r, 16) != 0) Native.GetWindowRect(h, out r);
        return Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
    }

    public void Switched() { button.Dark = On; if (!On) HideOverlay(); }

    public void Redraw() { full = true; last = Rectangle.Empty; }

    void HideOverlay()
    {
        Curtain.Watch(targetPid, target, false);
        if (!shown) return;
        Native.SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, SWP_HIDEWINDOW | SWP_NOACTIVATE | SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER);
        shown = false;
    }

    public static bool Cloaked(IntPtr h) { int c; return Native.DwmGetInt(h, 14, out c, 4) == 0 && c != 0; }
    static long ExStyle(IntPtr h) { return Native.GetWindowLongPtr(h, -20).ToInt64(); }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg != Pacer.Message) { base.WndProc(ref m); return; }
        try { Tick(); } finally { if (!closed) pacer.Next(pace); }
    }

    void Tick()
    {
        if (closed || busy) return;
        Track();
        if (moving && unchecked(Environment.TickCount - movedAt) < Rest) return;
        moving = false; busy = true;
        try { Look(); } catch (Exception e) { Log.Write(e); full = true; } finally { busy = false; }
        Track(); // moved in the meantime
    }

    int strayAt;

    void Look()
    {
        pace = 30;
        if (closed) return;
        if (!Native.IsWindow(target) || target == IntPtr.Zero || Native.IsIconic(target) || !Native.IsWindowVisible(target)) { HideOverlay(); HideButton(); return; }

        Native.RECT r;
        if (Native.DwmGetWindowAttribute(target, 9, out r, 16) != 0) Native.GetWindowRect(target, out r);
        Rectangle rc = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
        seat = Rectangle.Empty; Rectangle whole = rc;
        // Maximized: keep the taskbar out of the picture. Else always the whole window, also the part
        // beside the screen, so that it is there when the user drags the window back.
        if (Native.IsZoomed(target)) rc = Rectangle.Intersect(rc, Screen.FromHandle(target).Bounds.Contains(rc)
            ? Screen.FromHandle(target).WorkingArea : SystemInformation.VirtualScreen);
        if (rc.Width < 50 || rc.Height < 50) { HideOverlay(); HideButton(); return; }
        double z = TiaZoom(); if (z != zoom) { zoom = z; full = true; last = Rectangle.Empty; }

        // "Show desktop" can minimize the overlay: bring it back without taking the focus.
        if (Native.IsIconic(Handle)) { Native.ShowWindow(Handle, 4); last = Rectangle.Empty; }
        // Another program hid and restored all windows: the overlay can wake up small in the corner of
        // the screen. Put it back to its place and paint it again.
        if (shown && !last.IsEmpty)
        {
            Native.RECT own;
            if (Native.GetWindowRect(Handle, out own) && (own.Left != last.Left || own.Top != last.Top || own.Right != last.Right || own.Bottom != last.Bottom)
                && unchecked(Environment.TickCount - strayAt) > 200) { strayAt = Environment.TickCount; last = Rectangle.Empty; full = true; }
        }
        Perf.Start(); ScanWindowsAbove(rc, Screen.FromHandle(target).Bounds.Contains(rc) && Screen.AllScreens.Length == 1 ? Screen.FromHandle(target).WorkingArea : SystemInformation.VirtualScreen);
        if (!On) { PlaceButton(r); return; }
        int dx = left, dy = top;
        if (rc.Size != mainSize) { mainSize = rc.Size; left = top = right = bottom = 0; full = true; }
        foreach (Rectangle a in areas)
        {
            left = Grow(left, rc.Left - a.Left); top = Grow(top, rc.Top - a.Top);
            right = Grow(right, a.Right - rc.Right); bottom = Grow(bottom, a.Bottom - rc.Bottom);
        }
        dx = left - dx; dy = top - dy;
        Rectangle pic = Rectangle.FromLTRB(rc.Left - left, rc.Top - top, rc.Right + right, rc.Bottom + bottom);
        bool moved = pic != last || unplaced, resized = false; unplaced = moved;
        if (moved)
        {
            Size ps = new Size(Z(pic.Width), Z(pic.Height)); int zx = Z(dx), zy = Z(dy);
            if (src == null || src.W != ps.Width || src.H != ps.Height)
            {
                src = Regrow(src, ps, zx, zy); prev = Regrow(prev, ps, zx, zy); dst = Regrow(dst, ps, zx, zy); work = Regrow(work, ps, zx, zy); if (under != null) under = Regrow(under, ps, zx, zy);
                resized = true; if (waits) full = true; // the places that were put off have moved
            }
            if (zoom != 1 && (show == null || show.W != pic.Width || show.H != pic.Height)) { if (show != null) show.Dispose(); show = new Dib(pic.Width, pic.Height); resized = true; }
            if (zoom != 1 && (stretch == null || !stretch.Fits(zoom, src.W, src.H, show.W, show.H))) { stretch = new Stretcher(zoom, src.W, src.H, show.W, show.H); showOld = true; }
            last = pic;
        }
        UpdateShape(rc, pic);
        // Without input: look for changes less often.
        Native.LASTINPUT li = new Native.LASTINPUT(); li.Size = 8; Native.GetLastInputInfo(ref li);
        bool idle = false;
        // After an input or a large change the next change of TIA is expected soon: look again almost at once.
        uint age = unchecked((uint)Environment.TickCount - li.Time); int hot = unchecked(Environment.TickCount - hotAt);
        pace = age < 400 || hot >= 0 && hot < 300 ? 4 : age < 1000 ? 12 : age < 5000 || unchecked(Environment.TickCount - changedAt) < 5000 ? 30 : 50; // 50: nothing happens
        // A TIA in the background changes rarely.
        uint front; Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out front); if (front != targetPid) { idle = Several; if (pace < 30) pace = 30; }
        if (!idle || (!portal && (moved || !shown || full)) || ++idleFrames >= 5)
        {
            idleFrames = 0;
            main = rc;
            if (layers.Count == 1) keptUnder = false;
            else if (!keptUnder && shown && !full)
            {
                if (under == null || under.W != dst.W || under.H != dst.H) { if (under != null) under.Dispose(); under = new Dib(dst.W, dst.H); }
                Native.BitBlt(under.Dc, 0, 0, dst.W, dst.H, dst.Dc, 0, 0, SRCCOPY); keptUnder = true;
            }
            Perf.Step("windows"); CaptureWindows(rc, pic); Perf.Step("capture");
            portal = PortalView();
            if (portal) { HideOverlay(); HideButton(); full = true; last = Rectangle.Empty; return; }
            if (moved) { Native.SetWindowPos(Handle, IntPtr.Zero, pic.Left, pic.Top, pic.Width, pic.Height, SWP_NOACTIVATE | SWP_NOZORDER); unplaced = false; }
            Render();
            if (resized) PaintAll();
        }
        if (portal) return;
        // Windows can refuse a place: do not try it all the time.
        if (!shown || !placed && (layers.Count != placedLayers || unchecked(Environment.TickCount - placedAt) > 100)) { placedAt = Environment.TickCount; placedLayers = layers.Count; PlaceInZOrder(); }
        bool seen = Native.IsWindowVisible(Handle);
        if (seen && !shown) { full = true; PaintAll(); }
        shown = seen; // not shown yet: the next tick tries again
        Curtain.Watch(targetPid, target, seen);
        if (seen && layers.Count > 1) Curtain.Release(layers);
        PlaceButton(r);
        seat = whole;
    }

    void HideButton()
    {
        if (!buttonShown) return;
        Native.SetWindowPos(button.Handle, IntPtr.Zero, 0, 0, 0, 0, SWP_HIDEWINDOW | SWP_NOACTIVATE | SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER);
        buttonShown = false;
    }

    // The button sits left of the minimize sign in the title bar of TIA.
    void PlaceButton(Native.RECT r)
    {
        int dpi = MonitorDpi(target); if (dpi < 96) dpi = 96;
        Rectangle b = new Rectangle(r.Right - 100 * dpi / 120, r.Top + 5 * dpi / 120, 30 * dpi / 120, 25 * dpi / 120);
        bool hidden = !SystemInformation.VirtualScreen.Contains(b);
        for (int n = 1; n < areas.Count; n++) if (areas[n].IntersectsWith(b)) hidden = true; // under a menu or dialog of TIA
        if (hidden) { HideButton(); return; }
        button.Fit(b.Size);
        Native.RECT at; Native.GetWindowRect(button.Handle, out at);
        if (at.Left != b.Left || at.Top != b.Top || at.Right != b.Right || at.Bottom != b.Bottom) Native.SetWindowPos(button.Handle, IntPtr.Zero, b.Left, b.Top, b.Width, b.Height, SWP_NOACTIVATE | SWP_NOZORDER);
        if (!buttonPlaced || !buttonShown) PutAbove(button.Handle, buttonShown);
        buttonShown = Native.IsWindowVisible(button.Handle);
    }

    static int Grow(int margin, int need) { return need <= margin ? margin : (need + MarginStep - 1) / MarginStep * MarginStep; }

    // A larger or smaller picture with the old content moved by dx, dy.
    Dib Regrow(Dib old, Size s, int dx, int dy)
    {
        Dib d = new Dib(s.Width, s.Height);
        if (old != null) { if (!full) Native.BitBlt(d.Dc, dx, dy, old.W, old.H, old.Dc, 0, 0, SRCCOPY); old.Dispose(); }
        Native.GdiFlush();
        return d;
    }

    void PaintAll()
    {
        IntPtr dc = Native.GetDC(Handle); Dib d = Seen;
        Native.BitBlt(dc, 0, 0, d.W, d.H, d.Dc, 0, 0, SRCCOPY);
        Native.ReleaseDC(Handle, dc);
    }

    // The visible part of a window, without the invisible resize border and shadow.
    static Rectangle VisibleRect(IntPtr h)
    {
        Native.RECT r; if (!Native.GetWindowRect(h, out r)) return Rectangle.Empty;
        Rectangle w = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
        if (Native.DwmGetWindowAttribute(h, 9, out r, 16) == 0) w = Rectangle.Intersect(w, Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom));
        return w;
    }

    bool Covers(Rectangle r) { foreach (Rectangle a in areas) if (a.IntersectsWith(r)) return true; return false; }
    static bool Over(List<Rectangle> l, Rectangle r) { foreach (Rectangle a in l) if (a.IntersectsWith(r)) return true; return false; }
    // What lies over the main window, from below to above: parts of TIA, and other programs that stay visible.
    struct Step { public Rectangle R; public bool Cut; public Step(Rectangle r, bool cut) { R = r; Cut = cut; } }
    readonly List<Step> steps = new List<Step>();

    // Walks from the TIA main window upwards. TIA menus and dialogs lying over it become part of
    // the picture. The walk stops at the first window that must stay visible as it is.
    void ScanWindowsAbove(Rectangle rc, Rectangle room)
    {
        layers.Clear(); steps.Clear(); List<Rectangle> wait = new List<Rectangle>(); keys.Clear(); layers.Add(target); areas.Clear(); areas.Add(rc); anchor = target; blocker = IntPtr.Zero; placed = buttonPlaced = false;
        int guard = 0;
        for (IntPtr h = Native.GetWindow(target, 3); h != IntPtr.Zero && guard++ < 2000; h = Native.GetWindow(h, 3))
        {
            if (h == Handle) { placed = blocker == IntPtr.Zero; buttonPlaced = false; continue; } // the button must lie above the overlay
            if (h == button.Handle) { buttonPlaced = blocker == IntPtr.Zero; continue; }
            if (Buttons.Contains(h) || !Native.IsWindowVisible(h) || Native.IsIconic(h)) continue;
            Rectangle r = Rectangle.Intersect(VisibleRect(h), room); // TIA dialogs count everywhere on the screen
            if (r.Width <= 0 || r.Height <= 0 || Cloaked(h)) continue;
            long ex = ExStyle(h);
            StringBuilder cls = new StringBuilder(64); Native.GetClassNameW(h, cls, 64);
            uint pid; Native.GetWindowThreadProcessId(h, out pid);
            if (pid == targetPid)
            {
                if (cls.ToString() == "SysShadow") continue;
                uint k = 0, fl = 0; byte a = 255; bool layered = (ex & 0x80000) != 0;
                bool readable = !layered || Native.GetLayeredWindowAttributes(h, out k, out a, out fl);
                if (readable && layered && (fl & 2) != 0 && a < 100) continue; // still fading in
                if (!readable) { if (!Covers(r)) continue; if (blocker == IntPtr.Zero) blocker = h; wait.Add(r); continue; }
                // Windows of other programs below this one keep their place: the overlay gets a hole there.
                foreach (Rectangle c in wait) steps.Add(new Step(c, true)); wait.Clear(); blocker = IntPtr.Zero;
                // The corner mark of a dialog is a window of its own, 11x11, and has a shape. The frame looks better without it.
                if (layers.Count > 1 && r.Width <= 16 && r.Height <= 16) { anchor = h; placed = buttonPlaced = false; continue; }
                steps.Add(new Step(r, false));
                layers.Add(h); areas.Add(r); if (layered && (fl & 1) != 0) keys[h] = (k & 255) << 16 | (k & 0xFF00) | (k >> 16 & 255); anchor = h; placed = buttonPlaced = false;
                continue;
            }
            if ((ex & 0x20) != 0) continue; // click-through overlay of another program
            if (!Covers(r)) continue;
            if (blocker == IntPtr.Zero) blocker = h;
            wait.Add(r);
        }
    }

    // HMI screens are drawn by an embedded browser in another process and cannot be read from the
    // TIA window. The overlay has a hole there, so HMI screens keep their original colors.
    void UpdateShape(Rectangle rc, Rectangle pic)
    {
        if (unchecked(Environment.TickCount - holesAt) > 100 || holesAt == 0)
        {
            holesAt = Environment.TickCount | 1;
            List<Rectangle> found = new List<Rectangle>();
            Native.EnumChildWindows(target, delegate(IntPtr h, IntPtr l)
            {
                uint pid; Native.GetWindowThreadProcessId(h, out pid);
                if (pid == targetPid || !Native.IsWindowVisible(h)) return true;
                Native.RECT r; Native.GetWindowRect(h, out r);
                Rectangle p = Rectangle.Intersect(Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom), rc);
                if (p.Width > 4 && p.Height > 4 && !found.Contains(p)) found.Add(p);
                return true;
            }, IntPtr.Zero);
            holes = found;
        }
        // TIA menus and dialogs over a hole or over the edge of the main window are covered too.
        bool plain = holes.Count == 0 && pic == rc && !steps.Exists(delegate(Step s) { return s.Cut; });
        // Relative to the picture: a moved window keeps its shape.
        StringBuilder k = new StringBuilder(); k.Append(pic.Size).Append(rc.X - pic.X).Append('|').Append(rc.Y - pic.Y).Append('|').Append(rc.Size);
        if (!plain) { foreach (Rectangle p in holes) k.Append('/').Append(p.X - pic.X).Append(',').Append(p.Y - pic.Y).Append(p.Size); foreach (Step s in steps) k.Append(s.Cut ? '-' : '+').Append(s.R.X - pic.X).Append(',').Append(s.R.Y - pic.Y).Append(s.R.Size); }
        string key = k.ToString();
        if (key == shape) return;
        shape = key;
        if (plain) { Native.SetWindowRgn(Handle, IntPtr.Zero, true); return; }
        IntPtr rgn = Native.CreateRectRgn(0, 0, 0, 0);
        Combine(rgn, rc, pic, 2); // RGN_OR
        foreach (Rectangle p in holes) Combine(rgn, p, pic, 4); // RGN_DIFF
        foreach (Step s in steps) Combine(rgn, s.R, pic, s.Cut ? 4 : 2);
        Native.SetWindowRgn(Handle, rgn, true); // the system owns the region now
    }
    static void Combine(IntPtr rgn, Rectangle p, Rectangle rc, int mode)
    {
        IntPtr q = Native.CreateRectRgn(p.Left - rc.Left, p.Top - rc.Top, p.Right - rc.Left, p.Bottom - rc.Top);
        Native.CombineRgn(rgn, rgn, q, mode);
        Native.DeleteObject(q);
    }
    // A menu or dialog that has just opened is not painted completely yet. For a moment it is shown
    // as an empty panel, or parts of the window behind it would shine through.
    const int Settle = 70; // ms
    readonly Dictionary<IntPtr, int> opened = new Dictionary<IntPtr, int>();


    // A menu that opens while TIA is busy can stay unpainted. Then it holds a copy of the screen, which is the
    // dark picture of this program. TIA has no dark menus, so such a one is asked to paint itself again.
    readonly Dictionary<IntPtr, int> asked = new Dictionary<IntPtr, int>();
    unsafe bool Unpainted(IntPtr h, Rectangle p, Rectangle pic, int now)
    {
        if (p.Width < 40 || p.Height < 30 || (Native.GetWindowLongPtr(h, -16).ToInt64() & 0xC00000) != 0) return false;
        Native.GdiFlush(); int dark = 0, all = 0; Rectangle pp = ToPic(p, pic);
        for (int y = pp.Top + 2; y < pp.Bottom - 2; y += 5)
        {
            uint* a = (uint*)src.Bits + (long)y * src.W;
            for (int x = pp.Left + 2; x < pp.Right - 2; x += 3) { uint c = a[x]; all++; if ((77 * (c >> 16 & 255) + 150 * (c >> 8 & 255) + 29 * (c & 255)) >> 8 < 100) dark++; }
        }
        if (dark * 10 < all * 7) return false;
        int since; if (opened.TryGetValue(h, out since) && unchecked(now - since) > 3000) return false; // really dark
        int at; if (!asked.TryGetValue(h, out at) || unchecked(now - at) > 150) { asked[h] = now; Native.RedrawWindow(h, IntPtr.Zero, IntPtr.Zero, 0x85 | 0x400); } // INVALIDATE | ERASE | ALLCHILDREN | FRAME
        return true;
    }
    void CaptureWindows(Rectangle rc, Rectangle pic)
    {
        int now = Environment.TickCount; const uint White = 0xFF0062, Black = 0x42;
        foreach (IntPtr h in new List<IntPtr>(opened.Keys)) if (!layers.Contains(h)) { opened.Remove(h); asked.Remove(h); }
        foreach (IntPtr h in new List<IntPtr>(frames.Keys)) if (!layers.Contains(h)) { if (frames[h].Pic != null) frames[h].Pic.Dispose(); frames.Remove(h); }
        if (pic != rc) // nothing must stay from a closed dialog beside the main window
        {
            int l = Z(left), t = Z(top), rr = Z(right), bb = Z(bottom);
            Native.PatBlt(src.Dc, 0, 0, src.W, t, Black); Native.PatBlt(src.Dc, 0, src.H - bb, src.W, bb, Black);
            Native.PatBlt(src.Dc, 0, 0, l, src.H, Black); Native.PatBlt(src.Dc, src.W - rr, 0, rr, src.H, Black);
        }
        for (int n = 0; n < layers.Count; n++)
        {
            IntPtr h = layers[n]; Rectangle p = areas[n]; Native.RECT r; if (n > 1) Keep(n - 1, pic); if (!Native.GetWindowRect(h, out r)) continue;
            Rectangle pp = ToPic(p, pic);
            int since; if (!opened.TryGetValue(h, out since)) opened[h] = since = now;
            if (h != target && unchecked(now - since) < Settle) { Native.PatBlt(src.Dc, pp.X, pp.Y, pp.Width, pp.Height, White); continue; }
            Rectangle q = p;
            // The system draws the frame of standard dialogs (like Open) and the window DC does not have it.
            if (h != target && (Native.GetWindowLongPtr(h, -16).ToInt64() & 0xC00000) == 0xC00000)
            {
                Dib f = FramePicture(h, Z(r.Right - r.Left), Z(r.Bottom - r.Top));
                if (f != null)
                {
                    Native.BitBlt(src.Dc, pp.X, pp.Y, pp.Width, pp.Height, f.Dc, Z(p.X - r.Left), Z(p.Y - r.Top), SRCCOPY);
                    Native.RECT c; Native.POINT o = new Native.POINT();
                    if (Native.GetClientRect(h, out c) && Native.ClientToScreen(h, ref o)) q = Rectangle.Intersect(p, new Rectangle(o.X, o.Y, c.Right, c.Bottom));
                    if (q.Width <= 0 || q.Height <= 0) continue;
                }
            }
            IntPtr dc = Native.GetWindowDC(h);
            if (dc == IntPtr.Zero) continue;
            uint key; Rectangle qq = ToPic(q, pic);
            if (keys.TryGetValue(h, out key)) Shaped(dc, qq, Z(q.X - r.Left), Z(q.Y - r.Top), key);
            else Native.BitBlt(src.Dc, qq.X, qq.Y, qq.Width, qq.Height, dc, Z(q.X - r.Left), Z(q.Y - r.Top), SRCCOPY);
            Native.ReleaseDC(h, dc);
            if (h != target && Unpainted(h, p, pic, now)) Native.PatBlt(src.Dc, pp.X, pp.Y, pp.Width, pp.Height, White);
        }
        sheetCount = layers.Count - 1; if (sheetCount > 0) Keep(sheetCount, pic);
        Native.GdiFlush();
    }

    // Every window is recolored on its own. Else cut tabs and icons beside a dialog would not be recognized.
    void Keep(int n, Rectangle pic)
    {
        while (sheets.Count < n) sheets.Add(new Sheet());
        Sheet s = sheets[n - 1]; s.R = ToPic(areas[n], pic);
        if (s.Pic == null || s.Pic.W != s.R.Width || s.Pic.H != s.R.Height)
        {
            if (s.Pic != null) { s.Pic.Dispose(); s.Work.Dispose(); }
            s.Pic = new Dib(s.R.Width, s.R.Height); s.Work = new Dib(s.R.Width, s.R.Height);
        }
        Native.BitBlt(s.Pic.Dc, 0, 0, s.R.Width, s.R.Height, src.Dc, s.R.X, s.R.Y, SRCCOPY);
    }

    void KeepMain(Rectangle pic)
    {
        if (solo == null || solo.W != src.W || solo.H != src.H) { if (solo != null) solo.Dispose(); solo = new Dib(src.W, src.H); }
        Native.RECT r; IntPtr dc = Native.GetWindowRect(target, out r) ? Native.GetWindowDC(target) : IntPtr.Zero; Rectangle q = areas[0];
        Native.PatBlt(solo.Dc, 0, 0, solo.W, solo.H, 0x42); // BLACKNESS
        if (dc == IntPtr.Zero) { Native.BitBlt(solo.Dc, 0, 0, src.W, src.H, src.Dc, 0, 0, SRCCOPY); Native.GdiFlush(); return; }
        Rectangle qq = ToPic(q, pic); Native.BitBlt(solo.Dc, qq.X, qq.Y, qq.Width, qq.Height, dc, Z(q.X - r.Left), Z(q.Y - r.Top), SRCCOPY);
        Native.ReleaseDC(target, dc); Native.GdiFlush();
    }

    // Some dropdown lists have a see-through color: what is behind them stays visible there.
    unsafe void Shaped(IntPtr dc, Rectangle q, int sx, int sy, uint key) // q: in pixels of the picture
    {
        using (Dib t = new Dib(q.Width, q.Height))
        {
            Native.BitBlt(t.Dc, 0, 0, q.Width, q.Height, dc, sx, sy, SRCCOPY); Native.GdiFlush();
            for (int y = 0; y < q.Height; y++)
            {
                uint* a = (uint*)t.Bits + (long)y * q.Width; uint* b = (uint*)src.Bits + (long)(q.Y + y) * src.W + q.X;
                for (int x = 0; x < q.Width; x++) if ((a[x] & 0xFFFFFF) != key) b[x] = a[x];
            }
        }
    }

    class Frame { public Dib Pic; public bool Active; }
    readonly Dictionary<IntPtr, Frame> frames = new Dictionary<IntPtr, Frame>();

    // The whole window with its system frame. Taken again only when the size or the active state changes.
    Dib FramePicture(IntPtr h, int w, int hh)
    {
        Frame f; if (!frames.TryGetValue(h, out f)) frames[h] = f = new Frame();
        bool active = Native.GetForegroundWindow() == h;
        if (f.Pic != null && f.Pic.W == w && f.Pic.H == hh && f.Active == active) return f.Pic;
        if (w <= 0 || hh <= 0 || Native.IsHungAppWindow(h)) return f.Pic;
        if (f.Pic != null) f.Pic.Dispose();
        f.Pic = new Dib(w, hh); f.Active = active;
        if (!Native.PrintWindow(h, f.Pic.Dc, 2)) { f.Pic.Dispose(); f.Pic = null; } // PW_RENDERFULLCONTENT
        return f.Pic;
    }
    // The Portal view (start screen) is dark by design and stays as it is. Below the title bar it has
    // a dark strip where the project view has its light menu and toolbar.
    bool portal;
    unsafe bool PortalView()
    {
        int dark = 0, all = 0, top = Z(this.top), left = Z(this.left), right = Z(this.right), bottom = Z(this.bottom);
        for (int y = top + 40; y < Math.Min(top + 90, src.H - bottom); y += 5)
        {
            uint* p = (uint*)src.Bits + (long)y * src.W;
            for (int x = left + 20; x < src.W - right - 20; x += 7)
            {
                uint c = p[x]; all++;
                if ((77 * (c >> 16 & 255) + 150 * (c >> 8 & 255) + 29 * (c & 255)) >> 8 < 100) dark++;
            }
        }
        return all > 0 && dark * 10 > all * 6;
    }

    const int BlockTiles = 8; // a block of 256 pixels is recolored at once
    // Working memory of about 7 MB each: as many as run at the same time, not one for every thread that ever did.
    static readonly System.Collections.Concurrent.ConcurrentBag<Recolorer> recolorers = new System.Collections.Concurrent.ConcurrentBag<Recolorer>();

    // TIA paints a new editor in many steps. Half painted pictures are not worth the work: a large change waits
    // until the next look finds nothing new, but never longer than Patience.
    const int Patience = 25; // ms
    bool[] pending; int waitFrom; bool waits;

    static void Spread(int i, int j, int tx, int ty, int nx, int reach, bool[] redo)
    {
        for (int v = Math.Max(0, j - reach) / BlockTiles; v <= Math.Min(ty - 1, j + reach) / BlockTiles; v++)
            for (int u = Math.Max(0, i - reach) / BlockTiles; u <= Math.Min(tx - 1, i + reach) / BlockTiles; u++) redo[v * nx + u] = true;
    }

    int small = 20; // side of a small icon of TIA: 16 pixels at 100 %, growing with the display scale
    static int SmallIcon(int dpi) { return (dpi + 3) / 6; }
    uint dpiPid; int startDpi;
    // TIA draws its icons for the display scale it started with, on every monitor: a later change of the scale
    // needs a restart of TIA. Without that number (older Windows) the scale of its window is used.
    int IconDpi()
    {
        if (targetPid != dpiPid)
        {
            dpiPid = targetPid; startDpi = 0;
            try { IntPtr p = Native.OpenProcess(0x1000, false, targetPid); if (p != IntPtr.Zero) { startDpi = (int)Native.GetSystemDpiForProcess(p); Native.CloseHandle(p); } }
            catch (EntryPointNotFoundException) { }
        }
        return startDpi >= 72 ? startDpi : Native.GetDpiForWindow(target);
    }
    void Render()
    {
        int w = src.W, h = src.H, tx = (w + Tile - 1) / Tile, ty = (h + Tile - 1) / Tile;
        int dpi = IconDpi(); if (dpi >= 72) { int s = SmallIcon(dpi); if (s != small) { small = s; full = true; } }
        if (full || pending == null || pending.Length != tx * ty) { pending = null; waits = false; }
        bool[] dirty = new bool[tx * ty];
        bool all = full; full = false;
        Parallel.For(0, ty, delegate(int j) { FindChanges(j, tx, w, h, dirty, all); });

        // A change can turn a neighbour into an icon or back, so blocks near it are redone too.
        int nx = (tx + BlockTiles - 1) / BlockTiles, ny = (ty + BlockTiles - 1) / BlockTiles, reach = (Recolorer.Pad + Tile - 1) / Tile;
        bool[] redo = new bool[nx * ny]; bool any = false;
        for (int j = 0; j < ty; j++)
            for (int i = 0; i < tx; i++)
            {
                if (!dirty[j * tx + i]) continue;
                any = true; Spread(i, j, tx, ty, nx, reach, redo);
            }
        int many = 0; foreach (bool q in redo) if (q) many++; if (any) changedAt = Environment.TickCount; if (many > 5) hotAt = Environment.TickCount;
        int now = Environment.TickCount;
        if (many > 5 && !all && sheetCount == 0 && (!waits || unchecked(now - waitFrom) < Patience))
        {
            if (!waits) { waits = true; waitFrom = now; }
            if (pending == null) pending = dirty; else for (int k = 0; k < dirty.Length; k++) pending[k] |= dirty[k];
            pace = 2; Perf.Step("compare, waits"); return;
        }
        if (waits)
        {
            // What was put off is recolored now, together with the last changes.
            waits = false; for (int k = 0; k < dirty.Length; k++) if (pending[k]) { any = true; Spread(k % tx, k / tx, tx, ty, nx, reach, redo); }
            pending = null;
        }
        if (!any) return; Perf.Step("compare, changed");
        if (sheetCount > 0) KeepMain(last);
        unsafe
        {
            uint* m = (uint*)(sheetCount > 0 ? solo : src).Bits; shots = Photos.Find(m, w, h); tiles = Tiles.Find(m, w, h);
            for (int k = 0; k < sheetCount; k++) { Sheet s = sheets[k]; s.Shots = Photos.Find((uint*)s.Pic.Bits, s.Pic.W, s.Pic.H); s.Tiles = global::Tiles.Find((uint*)s.Pic.Bits, s.Pic.W, s.Pic.H); }
        }
        Perf.Step("photos"); bool[] draw = new bool[tx * ty];
        Parallel.For(0, nx * ny, delegate(int b) { if (redo[b]) RecolorBlock(b % nx, b / nx, tx, w, h, draw, all); });

        Perf.Step("colors"); IntPtr dc = IntPtr.Zero;
        int drawn = 0; foreach (bool q in draw) if (q) drawn++;
        List<Rectangle> runs = new List<Rectangle>();
        for (int j = 0; j < ty; j++)
            for (int i = 0; i < tx; i++)
            {
                if (!draw[j * tx + i]) continue;
                int s = i; while (i < tx && draw[j * tx + i]) i++;
                int x = s * Tile, y = j * Tile;
                runs.Add(OnScreen(new Rectangle(x, y, Math.Min(w, i * Tile) - x, Math.Min(h, y + Tile) - y)));
            }
        if (zoom != 1)
        {
            if (showOld) { showOld = false; drawn = draw.Length; runs.Clear(); runs.Add(new Rectangle(0, 0, show.W, show.H)); }
            List<Rectangle> bands = new List<Rectangle>(); // a few rows each, for all processors
            foreach (Rectangle q in runs) for (int y = q.Top; y < q.Bottom; y += 16) bands.Add(Rectangle.FromLTRB(q.Left, y, q.Right, Math.Min(q.Bottom, y + 16)));
            Native.GdiFlush(); Parallel.ForEach(bands, delegate(Rectangle q) { stretch.Run(dst, show, q); }); Perf.Step("stretch");
        }
        if (drawn * 3 > draw.Length) { PaintAll(); Perf.Step("paint all"); return; } // one step, nothing half painted
        foreach (Rectangle q in runs)
        {
            if (dc == IntPtr.Zero) dc = Native.GetDC(Handle);
            Native.BitBlt(dc, q.X, q.Y, q.Width, q.Height, Seen.Dc, q.X, q.Y, SRCCOPY);
        }
        if (dc != IntPtr.Zero) Native.ReleaseDC(Handle, dc);  Perf.Step("paint");
    }

    // Recolors one block into "work" and copies only tiles that look different to "dst".
    // An error in one block must never stop the program: the block gets a simple dark version, and the error goes to the log.
    unsafe void Paint(Recolorer rec, uint* a, uint* b, int w, int h, int x0, int y0, int x1, int y1, Shot[] s, PicTile[] t)
    {
        try { rec.Block(a, b, w, h, x0, y0, x1, y1, s, t); }
        catch (Exception e)
        {
            Log.Write(e);
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) b[(long)y * w + x] = rec.Simple(a[(long)y * w + x] & 0xFFFFFF);
        }
    }
    unsafe void RecolorBlock(int u, int v, int tx, int w, int h, bool[] draw, bool all)
    {
        int s = BlockTiles * Tile, x0 = u * s, y0 = v * s, x1 = Math.Min(w, x0 + s), y1 = Math.Min(h, y0 + s);
        Rectangle b0 = Rectangle.FromLTRB(x0, y0, x1, y1), near = Rectangle.Inflate(b0, Recolorer.Pad, Recolorer.Pad); bool mixed = false, hidden = false;
        for (int k = 0; k < sheetCount; k++) { if (sheets[k].R.IntersectsWith(near)) mixed = true; if (sheets[k].R.Contains(b0)) hidden = true; }
        Recolorer rec; if (!recolorers.TryTake(out rec)) rec = new Recolorer(); rec.Scale(small);
        if (!hidden) Paint(rec, (uint*)(mixed ? solo : src).Bits, (uint*)work.Bits, w, h, x0, y0, x1, y1, shots, tiles);
        for (int k = 0; mixed && k < sheetCount; k++)
        {
            Sheet t = sheets[k]; Rectangle i = Rectangle.Intersect(t.R, b0); if (i.IsEmpty) continue;
            bool over = false; for (int m = k + 1; m < sheetCount; m++) if (sheets[m].R.Contains(i)) over = true; if (over) continue;
            Paint(rec, (uint*)t.Pic.Bits, (uint*)t.Work.Bits, t.Pic.W, t.Pic.H, i.X - t.R.X, i.Y - t.R.Y, i.Right - t.R.X, i.Bottom - t.R.Y, t.Shots, t.Tiles);
            for (int y = i.Top; y < i.Bottom; y++)
            {
                uint* a = (uint*)t.Work.Bits + (long)(y - t.R.Y) * t.Work.W + i.X - t.R.X; uint* b = (uint*)work.Bits + (long)y * w + i.X;
                for (int x = 0; x < i.Width; x++) b[x] = a[x];
            }
        }
        recolorers.Add(rec);
        for (int y = y0; y < y1; y++)
        {
            uint* a = (uint*)work.Bits + (long)y * w; uint* b = (uint*)dst.Bits + (long)y * w;
            for (int x = x0; x < x1; x++)
                if (a[x] != b[x] || all) { b[x] = a[x]; draw[y / Tile * tx + x / Tile] = true; }
        }
    }
    unsafe void FindChanges(int j, int tx, int w, int h, bool[] dirty, bool all)
    {
        int y1 = Math.Min(h, (j + 1) * Tile);
        for (int y = j * Tile; y < y1; y++)
        {
            byte* a = (byte*)src.Bits + (long)y * w * 4, b = (byte*)prev.Bits + (long)y * w * 4;
            if (!all && Native.memcmp((IntPtr)a, (IntPtr)b, (UIntPtr)(uint)(w * 4)) == 0) continue;
            uint* p = (uint*)a; uint* q = (uint*)b;
            for (int x = 0; x < w; x++)
            {
                if (p[x] == q[x] && !all) continue;
                q[x] = p[x];
                int t = x / Tile; dirty[j * tx + t] = true;
                // Neighbours take part in the color of a pixel.
                if (x % Tile == 0 && t > 0) dirty[j * tx + t - 1] = true;
                if (x % Tile == Tile - 1 && t < tx - 1) dirty[j * tx + t + 1] = true;
            }
        }
    }

    // Puts the overlay directly above the highest TIA window of the picture, below everything else.
    void PlaceInZOrder() { PutAbove(Handle, shown); buttonPlaced = false; }

    void PutAbove(IntPtr me, bool visible)
    {
        uint f = SWP_NOACTIVATE | SWP_NOMOVE | SWP_NOSIZE | 0x200, show = visible ? 0u : SWP_SHOWWINDOW;
        bool top = (ExStyle(me) & 8) != 0, anchorTop = (ExStyle(anchor) & 8) != 0;
        bool blockerTop = blocker != IntPtr.Zero && (ExStyle(blocker) & 8) != 0;
        IntPtr after;
        if (!anchorTop && blocker != IntPtr.Zero && !blockerTop)
        {
            if (top) Native.SetWindowPos(me, HWND_NOTOPMOST, 0, 0, 0, 0, f);
            after = blocker;
        }
        else
        {
            // Windows does not let a background program go above the active window with HWND_TOP.
            // The lowest place among the topmost windows looks the same and is allowed.
            if (!top) Native.SetWindowPos(me, HWND_TOPMOST, 0, 0, 0, 0, f);
            after = anchorTop ? blocker : LowestTopmost();
            if (after == IntPtr.Zero) after = HWND_TOPMOST;
        }
        // Windows can refuse a place next to a window of an administrator program (Task Manager).
        if (!Native.SetWindowPos(me, after, 0, 0, 0, 0, f | show) && after != blocker) Native.SetWindowPos(me, HWND_TOPMOST, 0, 0, 0, 0, f | show);
    }

    IntPtr LowestTopmost()
    {
        IntPtr res = IntPtr.Zero; int guard = 0;
        for (IntPtr h = Native.GetWindow(Handle, 0); h != IntPtr.Zero && guard++ < 2000; h = Native.GetWindow(h, 2))
        {
            if ((ExStyle(h) & 8) == 0) break;
            uint pid; Native.GetWindowThreadProcessId(h, out pid); if (pid == Self) continue;
            res = h;
        }
        return res;
    }
    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (dst == null) return;
        IntPtr dc = e.Graphics.GetHdc(); Dib d = Seen;
        Native.BitBlt(dc, 0, 0, d.W, d.H, d.Dc, 0, 0, SRCCOPY);
        e.Graphics.ReleaseHdc(dc);
    }

    public void Shutdown()
    {
        closed = true; Unhook(); if (pacer != null) pacer.Dispose();
        Buttons.Remove(button.Handle); button.Dispose();
        Dispose();
        foreach (Sheet s in sheets) if (s.Pic != null) { s.Pic.Dispose(); s.Work.Dispose(); }
        foreach (Dib d in new Dib[] { src, prev, dst, work, under, solo }) if (d != null) d.Dispose();
    }
}

// The tray icon, its menu, the hotkey and the list of running TIA windows.
class Tray : Form
{
    const string TargetProcess = "Siemens.Automation.Portal";
    const int HotkeyId = 1;
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly ToolStripMenuItem toggleItem;
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    readonly Dictionary<uint, Overlay> overlays = new Dictionary<uint, Overlay>(); // by process

    public Tray()
    {
        ShowInTaskbar = false; FormBorderStyle = FormBorderStyle.None; Text = "TiaDark";

        toggleItem = new ToolStripMenuItem("Dark TIA window (Win+F12)", null, delegate { Toggle(); });
        toggleItem.Checked = true;
        menu.Items.Add(toggleItem);
        ToolStripMenuItem iconItem = new ToolStripMenuItem("Modern icons"); iconItem.Checked = true;
        iconItem.Click += delegate { Recolorer.NewIcons = iconItem.Checked = !iconItem.Checked; foreach (Overlay o in overlays.Values) o.Redraw(); };
        menu.Items.Add(iconItem);
        ToolStripMenuItem startItem = new ToolStripMenuItem("Start with Windows");
        startItem.Click += delegate { try { Autostart.On = !Autostart.On; } catch (Exception e) { MessageBox.Show(e.Message, "TiaDark"); } };
        menu.Opening += delegate { startItem.Checked = Autostart.On; };
        menu.Items.Add(startItem);
        menu.Items.Add(new ToolStripMenuItem("Exit", null, delegate { Application.Exit(); }));
        tray.Icon = MakeIcon();
        tray.Text = "TiaDark: Win+F12";
        tray.ContextMenuStrip = menu;
        tray.DoubleClick += delegate { Toggle(); };
        tray.Visible = true;

        timer.Interval = 700;
        timer.Tick += delegate { Search(); };
    }

    static Icon MakeIcon()
    {
        Bitmap b = new Bitmap(32, 32);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.FillEllipse(Brushes.White, 1, 1, 30, 30);
            g.FillPie(Brushes.Black, 3, 3, 26, 26, 90, 180);
        }
        return Icon.FromHandle(b.GetHicon());
    }

    protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80 | 0x8000000; return p; } }

    protected override void SetVisibleCore(bool value)
    {
        if (!IsHandleCreated) { CreateHandle(); Start(); }
        base.SetVisibleCore(false);
    }

    void Start()
    {
        // MOD_WIN | MOD_NOREPEAT, VK_F12
        if (!Native.RegisterHotKey(Handle, HotkeyId, 0x8 | 0x4000, 0x7B))
            tray.ShowBalloonTip(5000, "TiaDark", "Win+F12 is used by another program. Use the moon in the TIA title bar or double-click this icon to switch.", ToolTipIcon.Warning);
        Curtain.Start();
        Search(); timer.Start();
    }

    void Toggle()
    {
        Overlay.On = !Overlay.On; toggleItem.Checked = Overlay.On;
        foreach (Overlay o in overlays.Values) o.Switched();
    }

    // Main window = largest visible, unowned, not cloaked window of a TIA process.
    void Search()
    {
        Dictionary<uint, IntPtr> best = new Dictionary<uint, IntPtr>(); Dictionary<uint, long> size = new Dictionary<uint, long>();
        Process[] ps = Process.GetProcessesByName(TargetProcess);
        HashSet<uint> running = new HashSet<uint>(); foreach (Process p in ps) { running.Add((uint)p.Id); p.Dispose(); }
        if (running.Count > 0)
            Native.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (!Native.IsWindowVisible(h) || Native.GetWindow(h, 4) != IntPtr.Zero) return true;
                uint pid; Native.GetWindowThreadProcessId(h, out pid);
                if (!running.Contains(pid) || Overlay.Cloaked(h)) return true;
                Native.RECT r; Native.GetWindowRect(h, out r);
                long area = Native.IsIconic(h) ? 1 : (long)(r.Right - r.Left) * (r.Bottom - r.Top), old;
                if (area > 0 && (!size.TryGetValue(pid, out old) || area > old)) { size[pid] = area; best[pid] = h; }
                return true;
            }, IntPtr.Zero);
        foreach (uint pid in new List<uint>(overlays.Keys)) if (!running.Contains(pid)) { overlays[pid].Shutdown(); overlays.Remove(pid); }
        foreach (KeyValuePair<uint, IntPtr> b in best)
        {
            Overlay o;
            if (!overlays.TryGetValue(b.Key, out o)) { o = new Overlay(Toggle, menu); o.Follow(b.Value, b.Key); o.Open(); overlays[b.Key] = o; }
            else o.Follow(b.Value, b.Key);
        }
        Overlay.Several = overlays.Count > 1;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x312 && m.WParam.ToInt32() == HotkeyId) { Toggle(); return; }
        base.WndProc(ref m);
    }

    public void Shutdown()
    {
        timer.Stop(); foreach (Overlay o in overlays.Values) o.Shutdown();
        Native.UnregisterHotKey(Handle, HotkeyId);
        tray.Visible = false; tray.Dispose();
    }
}

static class Program
{
    [STAThread]
    static void Main()
    {
        bool first;
        using (Mutex mx = new Mutex(true, "TiaDark.SingleInstance", out first))
        {
            if (!first) return;
            Native.SetProcessDpiAwarenessContext(new IntPtr(-4)); // per-monitor v2
            Thread.CurrentThread.Priority = ThreadPriority.Highest; // goes along with a dragged window
            System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency; // no long pauses
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException); // no error windows, ever
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { Log.Write(e.Exception); };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { Log.Write(e.ExceptionObject as Exception); };
            Application.EnableVisualStyles();
            Tray o = new Tray();
            try { Application.Run(o); }
            catch (Exception ex) { Log.Write(ex); }
            finally { o.Shutdown(); }
        }
    }
}

// Errors go to TiaDark.log beside the program, every kind once and at most 100.
static class Log
{
    static readonly HashSet<string> seen = new HashSet<string>();
    public static void Write(Exception e)
    {
        if (e == null) return;
        try
        {
            string s = e.ToString();
            lock (seen) { if (seen.Count >= 100 || !seen.Add(s)) return; System.IO.File.AppendAllText(System.IO.Path.ChangeExtension(Application.ExecutablePath, ".log"), DateTime.Now.ToString("s") + " " + s + "\r\n\r\n"); }
        }
        catch { }
    }
}

// Shows the dark picture the way Windows shows TIA on a monitor with another display scale: a smaller pixel of the
// screen is the average of the pixels of TIA it covers, a larger one blends the two nearest pixels in each direction.
sealed class Stretcher
{
    readonly double zoom; readonly int sw, sh, dw, dh;
    readonly int[][] xi, xw, yi, yw; // for each pixel of the screen: the pixels of TIA and their weights, which add up to 256

    public Stretcher(double zoom, int sw, int sh, int dw, int dh)
    {
        this.zoom = zoom; this.sw = sw; this.sh = sh; this.dw = dw; this.dh = dh;
        Taps(zoom, sw, dw, out xi, out xw); Taps(zoom, sh, dh, out yi, out yw);
    }

    public bool Fits(double z, int a, int b, int c, int d) { return z == zoom && a == sw && b == sh && c == dw && d == dh; }

    static void Taps(double z, int sn, int dn, out int[][] idx, out int[][] wt)
    {
        idx = new int[dn][]; wt = new int[dn][];
        List<int> i = new List<int>(); List<double> f = new List<double>();
        for (int d = 0; d < dn; d++)
        {
            i.Clear(); f.Clear();
            if (z >= 1)
            {
                double a = d * z, b = a + z;
                for (int s = (int)Math.Floor(a); s < b; s++) { double o = Math.Min(b, s + 1) - Math.Max(a, s); if (o > 1e-6) { i.Add(Math.Min(Math.Max(s, 0), sn - 1)); f.Add(o / z); } }
            }
            else
            {
                double u = (d + 0.5) * z - 0.5; int s = (int)Math.Floor(u); double t = u - s;
                i.Add(Math.Min(Math.Max(s, 0), sn - 1)); f.Add(1 - t); i.Add(Math.Min(Math.Max(s + 1, 0), sn - 1)); f.Add(t);
            }
            int[] q = new int[f.Count]; int sum = 0, big = 0;
            for (int k = 0; k < q.Length; k++) { q[k] = (int)Math.Round(f[k] * 256); sum += q[k]; if (q[k] > q[big]) big = k; }
            q[big] += 256 - sum; idx[d] = i.ToArray(); wt[d] = q;
        }
    }

    // r: a part of the screen picture
    public unsafe void Run(Dib from, Dib to, Rectangle r)
    {
        uint* s0 = (uint*)from.Bits; int fw = from.W;
        for (int y = r.Top; y < r.Bottom; y++)
        {
            uint* o = (uint*)to.Bits + (long)y * to.W; int[] ri = yi[y], rw = yw[y];
            for (int x = r.Left; x < r.Right; x++)
            {
                int[] ci = xi[x], cw = xw[x]; int R = 0, G = 0, B = 0;
                for (int a = 0; a < ri.Length; a++)
                {
                    uint* s = s0 + (long)ri[a] * fw; int wy = rw[a];
                    for (int b = 0; b < ci.Length; b++) { uint c = s[ci[b]]; int k = wy * cw[b]; R += (int)(c >> 16 & 255) * k; G += (int)(c >> 8 & 255) * k; B += (int)(c & 255) * k; }
                }
                o[x] = (uint)((R + 32768) >> 16) << 16 | (uint)((G + 32768) >> 16) << 8 | (uint)((B + 32768) >> 16);
            }
        }
    }
}
