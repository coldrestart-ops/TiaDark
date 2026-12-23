// TIA shows a menu in light colors, and the overlay covers it only some milliseconds later.
// A curtain is a dark empty window that is put over a new menu at once, on a thread of its own.
// It is taken away when the overlay shows the menu in dark colors.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

class Curtain : Form
{
    delegate void EventProc(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint thread, uint time);
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint from, uint to, IntPtr mod, EventProc p, uint pid, uint thread, uint flags);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);

    static readonly Color Panel = Color.FromArgb(0x16, 0x1A, 0x28); // an empty menu in dark colors
    const int MaxTime = 250; // ms, the menu must never stay hidden
    static readonly List<Curtain> all = new List<Curtain>();
    static volatile Dictionary<uint, IntPtr> mains = new Dictionary<uint, IntPtr>(); // main windows that are shown dark, by process
    static EventProc proc;

    IntPtr over; int since;
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();

    Curtain()
    {
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; BackColor = Panel; Text = "TiaDark curtain";
        CreateHandle(); Native.SetLayeredWindowAttributes(Handle, 0, 255, 2);
        timer.Interval = 40; timer.Tick += delegate { if (unchecked(Environment.TickCount - since) > MaxTime || !Native.IsWindowVisible(over)) Off(); };
    }

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override void SetVisibleCore(bool value) { base.SetVisibleCore(false); }
    protected override CreateParams CreateParams
    {
        get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x8000000 | 8; return p; } // LAYERED | TRANSPARENT | TOOLWINDOW | NOACTIVATE | TOPMOST
    }

    public static void Start()
    {
        Thread t = new Thread(delegate()
        {
            for (int k = 0; k < 4; k++) all.Add(new Curtain());
            proc = Shown;
            IntPtr hook = SetWinEventHook(0x8002, 0x8002, IntPtr.Zero, proc, 0, 0, 2); // OBJECT_SHOW, not from this program
            Application.Run();
            UnhookWinEvent(hook);
        });
        t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Priority = ThreadPriority.Highest; t.Start();
    }

    // Called by the overlays: which main windows are dark now.
    public static void Watch(uint pid, IntPtr main, bool dark)
    {
        IntPtr old; bool known = mains.TryGetValue(pid, out old);
        if (dark ? known && old == main : !known) return;
        Dictionary<uint, IntPtr> m = new Dictionary<uint, IntPtr>(mains); if (dark) m[pid] = main; else m.Remove(pid);
        mains = m;
    }

    static void Shown(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint thread, uint time)
    {
        if (obj != 0 || h == IntPtr.Zero) return;
        uint pid; Native.GetWindowThreadProcessId(h, out pid);
        IntPtr main; if (!mains.TryGetValue(pid, out main) || h == main || GetAncestor(h, 2) != h || !Native.IsWindowVisible(h)) return;
        uint front; Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out front); if (front != pid) return;
        long style = Native.GetWindowLongPtr(h, -16).ToInt64(), ex = Native.GetWindowLongPtr(h, -20).ToInt64();
        if ((style & 0xC00000) == 0xC00000 || (ex & 0x80000) != 0) return; // dialogs, shaped and fading windows
        StringBuilder cls = new StringBuilder(64); Native.GetClassNameW(h, cls, 64); if (cls.ToString() == "SysShadow") return;
        Native.RECT r, m; if (!Native.GetWindowRect(h, out r) || !Native.GetWindowRect(main, out m)) return;
        int w = r.Right - r.Left, hh = r.Bottom - r.Top;
        if (w < 24 || hh < 24 || w > 1200 || r.Right <= m.Left || r.Left >= m.Right || r.Bottom <= m.Top || r.Top >= m.Bottom) return;
        Curtain free = null;
        foreach (Curtain c in all) if (c.over == h) free = c; else if (c.over == IntPtr.Zero && free == null) free = c;
        if (free != null) free.Cover(h, new Rectangle(r.Left, r.Top, w, hh));
    }

    void Cover(IntPtr h, Rectangle r)
    {
        over = h; since = Environment.TickCount;
        Native.SetWindowPos(Handle, new IntPtr(-1), r.X, r.Y, r.Width, r.Height, 0x10 | 0x40 | 0x200); // NOACTIVATE | SHOWWINDOW | NOOWNERZORDER
        Refresh(); timer.Start();
    }

    void Off()
    {
        timer.Stop(); over = IntPtr.Zero;
        Native.SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x80 | 0x10 | 1 | 2 | 4 | 0x200);
    }

    // Called by the overlay when these menus are visible in dark colors.
    public static void Release(List<IntPtr> layers)
    {
        foreach (Curtain c in all)
        {
            IntPtr h = c.over; Curtain d = c;
            if (h != IntPtr.Zero && layers.Contains(h)) c.BeginInvoke((Action)delegate { if (d.over == h) d.Off(); });
        }
    }
}
