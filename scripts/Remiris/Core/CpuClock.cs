using System;
using System.Runtime.InteropServices;

namespace Remiris.Core;

/// <summary>
/// How long this thread has really worked, in milliseconds. A wall clock also counts the time the system gives the core to
/// somebody else, so a budget check beside other test processes failed for their work. On Linux this reads the thread's own CPU
/// clock (a collection that runs on the thread is in it, as it should be); elsewhere it is the wall clock.
/// </summary>
public readonly struct CpuClock
{
    [StructLayout(LayoutKind.Sequential)] struct Timespec { public long Sec, Nsec; }
    [DllImport("libc", EntryPoint = "clock_gettime")] static extern int ClockGetTime(int id, out Timespec t);
    const int ThreadCpu = 3;   // CLOCK_THREAD_CPUTIME_ID

    static readonly bool Own = Probe();
    readonly double _from;

    CpuClock(double from) => _from = from;
    public static CpuClock Start() => new(Now());
    public double Ms => Now() - _from;

    static double Now()
    {
        if (Own && ClockGetTime(ThreadCpu, out var t) == 0) return t.Sec * 1000.0 + t.Nsec / 1e6;
        return System.Diagnostics.Stopwatch.GetTimestamp() * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
    }

    static bool Probe()
    {
        if (!OperatingSystem.IsLinux() || !Environment.Is64BitProcess) return false;
        try { return ClockGetTime(ThreadCpu, out _) == 0; }
        catch (Exception) { return false; }
    }
}
