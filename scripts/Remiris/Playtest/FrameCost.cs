using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Remiris.Playtest;

/// <summary>v9 performance pass (12/04): a per-system CPU meter for the main thread. Off unless a bench turns it
/// on, so the game pays one bool test per call site. Systems wrap their per-frame work in
/// <c>long t = FrameCost.Begin(); ... FrameCost.End(FrameCost.Ai, t);</c>; the bench reads the frame's totals with
/// <see cref="Take"/>. Budgets (ms per 60 fps frame on the recommended PC's main thread) come from the performance and
/// platform budget v1 (game logic, AI and directors 4.0; audio and UI 1.0), split per system here.</summary>
public static class FrameCost
{
    public static bool On;
    public const string Ai = "ai", Bodies = "bodies", Elements = "elements", ElementView = "element_view", Sky = "sky_weather",
        Audio = "audio", Players = "players", Split = "split_camera", Coop = "coop", BodyMerge = "body_merge";

    /// <summary>Budget per system, ms (mean over a frame). The sum is the budget doc's 5.0 ms of logic and audio.
    /// v10 perf pass (12/10): body merge 0.3 -> 0.5 (a 20-foe brawl still reads one engine transform per animated
    /// proxy piece near a camera, ~0.15 ms over 0.3 after every cut; merging saves ~17 draw calls a foe), paid by
    /// elements 0.8 -> 0.5 (worst case uses 0.10-0.14), sky 0.25 -> 0.2 and co-op 0.2 -> 0.1 (worst 0.08 and 0.03);
    /// the old split summed to 5.25.</summary>
    public static readonly Dictionary<string, float> Budget = new()
    {
        [Ai] = 1.6f, [Bodies] = 0.4f, [Elements] = 0.5f, [ElementView] = 0.4f, [Sky] = 0.2f, [Audio] = 0.3f,
        [Players] = 0.8f, [Split] = 0.2f, [Coop] = 0.1f, [BodyMerge] = 0.5f,
    };

    static readonly Dictionary<string, long> _ticks = new();
    static readonly Dictionary<string, int> _calls = new();
    static readonly Dictionary<string, long> _bytes = new();
    [System.ThreadStatic] static long _allocAtBegin;

    public static long Begin()
    {
        if (!On) return 0L;
        _allocAtBegin = System.GC.GetAllocatedBytesForCurrentThread();   // nested Begins share it: bytes are approximate when calls nest
        return Stopwatch.GetTimestamp();
    }

    public static void End(string key, long t0)
    {
        if (!On || t0 == 0L) return;
        long d = Stopwatch.GetTimestamp() - t0;
        _ticks[key] = _ticks.GetValueOrDefault(key) + d;
        _calls[key] = _calls.GetValueOrDefault(key) + 1;
        _bytes[key] = _bytes.GetValueOrDefault(key) + System.GC.GetAllocatedBytesForCurrentThread() - _allocAtBegin;
    }

    [System.ThreadStatic] static long _probeAt;
    /// <summary>Allocation hunting: charge the bytes allocated since the previous Probe to <paramref name="key"/>
    /// (a probe with key null just sets the start). Sprinkle temporarily, read with <see cref="TakeBytes"/>.</summary>
    public static void Probe(string key)
    {
        if (!On) return;
        long now = System.GC.GetAllocatedBytesForCurrentThread();
        if (key != null) _bytes[key] = _bytes.GetValueOrDefault(key) + now - _probeAt;   // no string building here, so the probe adds no garbage of its own
        _probeAt = System.GC.GetAllocatedBytesForCurrentThread();
    }

    /// <summary>Bytes each system allocated since the last <see cref="TakeBytes"/> (the garbage that makes GC pauses).</summary>
    public static Dictionary<string, long> TakeBytes() { var o = new Dictionary<string, long>(_bytes); _bytes.Clear(); return o; }

    /// <summary>This frame's ms per system (and how many calls), then clears for the next frame.</summary>
    public static Dictionary<string, (double ms, int calls)> Take()
    {
        var o = _ticks.ToDictionary(kv => kv.Key, kv => (kv.Value * 1000.0 / Stopwatch.Frequency, _calls.GetValueOrDefault(kv.Key)));
        _ticks.Clear(); _calls.Clear();
        return o;
    }

    public static void Reset() { _ticks.Clear(); _calls.Clear(); _bytes.Clear(); }
}
