using Godot;

namespace Remiris.Core;

/// <summary>v10 clean-up (12/04): keeps garbage-collection pauses short. .NET sizes its young generation from the
/// CPU's L3 cache, so on a big-cache CPU about 2 MB/s of frame garbage piled up for a minute and was then collected in
/// one 0.5-1 s freeze (the idle stutter in the v10 soak); a 32 MB budget still froze 70-100 ms every 15 s. Godot does not
/// pass the game's runtimeconfig GC settings to the runtime, so this node does it by hand: after
/// Constants.GcPacerMegabytes of new allocation it runs a young-generation collection (about 15 ms every ~4 s idle, under
/// the 50 ms hitch line). A natural collection resets the count. `-- --no-gc-pacer` turns it off.</summary>
public partial class GcPacer : Node
{
    public static int Collections { get; private set; }
    public static bool Off => System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--no-gc-pacer") >= 0;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        ProcessPriority = int.MaxValue;   // after the frame's own work
        _base = System.GC.GetTotalAllocatedBytes(false);
        _gen0 = System.GC.CollectionCount(0);
    }

    public override void _Process(double delta)
    {
        long t = System.Diagnostics.Stopwatch.GetTimestamp();
        _slow = System.Diagnostics.Stopwatch.GetElapsedTime(_frameAt, t).TotalMilliseconds > 50.0; _frameAt = t;
        Step();
    }
    public const int MostWaitMs = 3;
    static bool _slow; static long _frameAt;

    static long _base;
    static int _gen0;
    /// <summary>Collect if the frame's garbage passed the budget. The node calls it once a frame; a timing test that runs
    /// many steps inside one frame calls it between its timed steps, as frames would (outside the stopwatch).</summary>
    public static void Step()
    {
        long now = System.GC.GetTotalAllocatedBytes(false);
        int g0 = System.GC.CollectionCount(0);
        if (g0 != _gen0) { Settle(); _gen0 = System.GC.CollectionCount(0); _base = now; return; }   // the runtime collected on its own
        if (now - _base < (long)(Remiris.Shared.Constants.GcPacerMegabytes * 1048576f)) return;
        System.GC.Collect(0, System.GCCollectionMode.Forced, blocking: true);
        Settle();
        Collections++;
        _gen0 = System.GC.CollectionCount(0);
        _base = System.GC.GetTotalAllocatedBytes(false);
    }

    /// <summary>12/31: wait here, between two frames, until what was collected is really gone. Godot's C# objects let go of their engine half on another
    /// thread, and doing that while the game was making or loading something made a load fail (see Core/EngineCalls). In play it waits no longer than
    /// MostWaitMs, since the whole wait was about 10 ms, a stutter every second or two; in a slow frame (loading, building a place) it waits to the end.</summary>
    static void Settle()
    {
        long t = System.Diagnostics.Stopwatch.GetTimestamp();
        if (_slow) System.GC.WaitForPendingFinalizers();
        else System.Threading.Tasks.Task.Run(System.GC.WaitForPendingFinalizers).Wait(MostWaitMs);
        float ms = (float)System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds; WaitMs += ms; Waits++; if (ms > WorstWaitMs) WorstWaitMs = ms;
    }
    public static float WaitMs { get; private set; }
    public static float WorstWaitMs { get; private set; }
    public static int Waits { get; private set; }
}
