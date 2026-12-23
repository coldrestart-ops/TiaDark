// The small switch in the title bar of TIA: a moon while TIA is dark, a sun while it is light.
// It is a window of TiaDark that lies over the title bar. TIA itself is not changed.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class ModeButton : Form
{
    [StructLayout(LayoutKind.Sequential)] struct PT { public int X, Y; public PT(int x, int y) { X = x; Y = y; } }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte Op, Flags, Alpha, Format; }
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, IntPtr pos, ref PT size, IntPtr src, ref PT from, int key, ref BLEND b, int flags);

    readonly Action click;
    bool dark = true, over, down;

    public ModeButton(Action click, ContextMenuStrip menu)
    {
        this.click = click; ContextMenuStrip = menu;
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Text = "TiaDark button";
        CreateHandle();
    }

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80000 | 0x80 | 0x8000000; return p; } // LAYERED | TOOLWINDOW | NOACTIVATE
    }
    // Only SetWindowPos shows this window.
    protected override void SetVisibleCore(bool value) { base.SetVisibleCore(false); }

    public bool Dark { set { if (dark == value) return; dark = value; Draw(); } }

    Size drawn;
    public void Fit(Size s) { if (drawn != s) { drawn = s; Draw(); } }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } // MA_NOACTIVATE: TIA keeps the keyboard
        base.WndProc(ref m);
    }
    protected override void OnMouseEnter(EventArgs e) { over = true; Draw(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { over = down = false; Draw(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { down = true; Draw(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        bool hit = down && e.Button == MouseButtons.Left && new Rectangle(Point.Empty, drawn).Contains(e.Location);
        down = false; Draw(); base.OnMouseUp(e); if (hit) click();
    }

    public static Bitmap Picture(Size s, bool dark, bool over, bool down)
    {
        Bitmap b = new Bitmap(s.Width, s.Height, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.FromArgb(1, 0, 0, 0)); // not fully see-through, or clicks would go to TIA
            float u = s.Height / 24f, cx = s.Width / 2f, cy = s.Height / 2f;
            if (over)
                using (GraphicsPath p = new GraphicsPath())
                using (Brush f = new SolidBrush(Color.FromArgb(down ? 85 : 50, 255, 255, 255)))
                {
                    float d = 8 * u, w = s.Width - 1, h = s.Height - 1;
                    p.AddArc(0.5f, 0.5f, d, d, 180, 90); p.AddArc(w - d, 0.5f, d, d, 270, 90); p.AddArc(w - d, h - d, d, d, 0, 90); p.AddArc(0.5f, h - d, d, d, 90, 90); p.CloseFigure();
                    g.FillPath(f, p);
                }
            if (dark)
                using (GraphicsPath p = new GraphicsPath())
                {
                    // A crescent: a disc without a second disc that is moved up and to the right.
                    float r = 7.6f * u, q = 6.6f * u, ox = cx - 0.6f * u, oy = cy + 0.4f * u;
                    p.AddEllipse(ox - r, oy - r, 2 * r, 2 * r);
                    using (Bitmap m = new Bitmap(s.Width, s.Height, PixelFormat.Format32bppPArgb))
                    {
                        using (Graphics k = Graphics.FromImage(m))
                        {
                            k.SmoothingMode = SmoothingMode.AntiAlias; k.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            using (Brush f = new SolidBrush(Color.FromArgb(255, 200, 87))) k.FillPath(f, p);
                            // Erase with soft edges: multiply the alpha by the part outside of the second disc.
                            using (Bitmap e = new Bitmap(s.Width, s.Height, PixelFormat.Format32bppArgb))
                            {
                                using (Graphics z = Graphics.FromImage(e)) { z.SmoothingMode = SmoothingMode.AntiAlias; z.PixelOffsetMode = PixelOffsetMode.HighQuality; z.FillEllipse(Brushes.Black, ox + 3.6f * u - q, oy - 3.2f * u - q, 2 * q, 2 * q); }
                                k.Flush();
                                for (int y = 0; y < s.Height; y++) for (int x = 0; x < s.Width; x++)
                                { Color c = m.GetPixel(x, y); int a = c.A * (255 - e.GetPixel(x, y).A) / 255; m.SetPixel(x, y, Color.FromArgb(a, 255, 200, 87)); }
                            }
                        }
                        g.DrawImageUnscaled(m, 0, 0);
                    }
                }
            else
                using (Brush f = new SolidBrush(Color.White)) using (Pen p = new Pen(Color.White, 1.8f * u))
                {
                    p.StartCap = p.EndCap = LineCap.Round; float r = 3.9f * u; g.FillEllipse(f, cx - r, cy - r, 2 * r, 2 * r);
                    for (int k = 0; k < 8; k++) { double a = k * Math.PI / 4; float x = (float)Math.Cos(a), y = (float)Math.Sin(a); g.DrawLine(p, cx + x * 6.6f * u, cy + y * 6.6f * u, cx + x * 8.4f * u, cy + y * 8.4f * u); }
                }
        }
        return b;
    }

    void Draw()
    {
        if (drawn.Width < 1 || !IsHandleCreated) return;
        using (Bitmap b = Picture(drawn, dark, over, down)) using (Dib d = new Dib(drawn.Width, drawn.Height))
        {
            BitmapData q = b.LockBits(new Rectangle(Point.Empty, drawn), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            int[] row = new int[drawn.Width];
            for (int y = 0; y < drawn.Height; y++) { Marshal.Copy(new IntPtr(q.Scan0.ToInt64() + y * q.Stride), row, 0, row.Length); Marshal.Copy(row, 0, new IntPtr(d.Bits.ToInt64() + y * row.Length * 4), row.Length); }
            b.UnlockBits(q);
            PT size = new PT(drawn.Width, drawn.Height), zero = new PT(0, 0); BLEND n = new BLEND(); n.Alpha = 255; n.Format = 1;
            UpdateLayeredWindow(Handle, IntPtr.Zero, IntPtr.Zero, ref size, d.Dc, ref zero, 0, ref n, 2);
        }
    }
}

// Start with Windows: one value in the Run key of the user.
static class Autostart
{
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run", Name = "TiaDark";
    static string Command { get { return "\"" + Application.ExecutablePath + "\""; } }
    public static bool On
    {
        get { using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Key)) return k != null && string.Equals(k.GetValue(Name) as string, Command, StringComparison.OrdinalIgnoreCase); }
        set { using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Key)) if (value) k.SetValue(Name, Command); else k.DeleteValue(Name, false); }
    }
}
