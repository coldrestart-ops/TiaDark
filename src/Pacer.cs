// Wakes the overlay a few milliseconds after its last look. A normal window timer cannot be faster than 16 ms and comes late.
using System;
using System.Runtime.InteropServices;
using System.Threading;

class Pacer : IDisposable
{
    public const int Message = 0x8001; // WM_APP + 1
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWaitableTimerExW(IntPtr sec, string name, uint flags, uint access);
    [DllImport("kernel32.dll")] static extern bool SetWaitableTimer(IntPtr t, ref long due, int period, IntPtr done, IntPtr arg, bool resume);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h, uint ms);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("user32.dll")] static extern bool PostMessageW(IntPtr h, int msg, IntPtr w, IntPtr l);

    readonly IntPtr window; readonly AutoResetEvent armed = new AutoResetEvent(false); volatile int pause = 30; volatile bool closed;

    public Pacer(IntPtr h)
    {
        window = h; Thread t = new Thread(Run); t.IsBackground = true; t.Priority = ThreadPriority.Highest; t.Name = "Pacer"; t.Start();
    }
    // One message for each call: a slow look never piles up more of them.
    public void Next(int ms) { pause = ms; armed.Set(); }
    public void Dispose() { closed = true; armed.Set(); }

    void Run()
    {
        IntPtr timer = CreateWaitableTimerExW(IntPtr.Zero, null, 2, 0x1F0003); // HIGH_RESOLUTION
        while (true)
        {
            armed.WaitOne(); if (closed) break;
            long due = -10000L * pause;
            if (timer == IntPtr.Zero || !SetWaitableTimer(timer, ref due, 0, IntPtr.Zero, IntPtr.Zero, false)) Thread.Sleep(pause); else WaitForSingleObject(timer, 1000);
            if (closed) break;
            PostMessageW(window, Message, IntPtr.Zero, IntPtr.Zero);
        }
        if (timer != IntPtr.Zero) CloseHandle(timer);
    }
}

// Times of the steps, only in the test build.
static class Perf
{
#if PERF
    static readonly System.Collections.Generic.Dictionary<string, double[]> d = new System.Collections.Generic.Dictionary<string, double[]>(); static long at, wrote;
    public static void Start() { at = System.Diagnostics.Stopwatch.GetTimestamp(); }
    public static void Step(string s)
    {
        long n = System.Diagnostics.Stopwatch.GetTimestamp(); double ms = (n - at) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; double[] v; if (!d.TryGetValue(s, out v)) d[s] = v = new double[3]; v[0]++; v[1] += ms; v[2] = Math.Max(v[2], ms); 
        if (n - wrote > 2 * System.Diagnostics.Stopwatch.Frequency) { wrote = n; var b = new System.Text.StringBuilder(); foreach (var k in d) b.AppendFormat("{0} n {1} avg {2:N2} max {3:N1}\r\n", k.Key, k.Value[0], k.Value[1] / k.Value[0], k.Value[2]); System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "TiaDark_pace.txt"), b.ToString()); }
        at = System.Diagnostics.Stopwatch.GetTimestamp();
    }
#else
    [System.Diagnostics.Conditional("PERF")] public static void Start() { }
    [System.Diagnostics.Conditional("PERF")] public static void Step(string s) { }
#endif
}
