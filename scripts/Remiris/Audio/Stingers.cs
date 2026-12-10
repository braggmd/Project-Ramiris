using System.Collections.Generic;
using Remiris.Shared;
using Remiris.Systems;

namespace Remiris.Audio;

/// <summary>Sound pass 12/10: the music.json stingers finally play. An event ("first_cast_pyre", "perfect_parry",
/// "death_outside", "labyrinth_door") looks up its cue in MusicRules.Stinger, renders it (LoopSynth.Sting, a file wins)
/// and plays it on the Music bus on the next beat when the layered score runs (music.json quantize: beat), else at once.
/// music.json maxOnePerBars: one stinger per bar at most; a perfect parry rings at most once every
/// <see cref="ParryGap"/> s so a parry chain does not turn into a jingle. Each power's motif plays the first time the
/// power is cast in a session. Stingers duck nothing (the layers carry on under them). PROTOTYPE.</summary>
public static class Stingers
{
    public const float ParryGap = 8f, StingDb = -10f;
    public static readonly Dictionary<string, int> Played = new();
    public static string Last { get; private set; } = "";
    static readonly HashSet<Polarity> _castOnce = new();
    static double _lastAt = -99, _lastParry = -99;

    public static int Count(string ev) => Played.TryGetValue(ev, out var n) ? n : 0;
    static double Now => Godot.Time.GetTicksMsec() / 1000.0;

    /// <summary>Play the stinger for a music.json event. Returns false when it has no cue or was held back.</summary>
    public static bool Play(string ev)
    {
        string cue = MusicRules.Stinger(ev);
        if (cue.Length == 0) return false;
        double now = Now;
        if (now - _lastAt < MusicRules.BarSeconds) return false;   // maxOnePerBars: 1
        if (ev == "perfect_parry") { if (now - _lastParry < ParryGap) return false; _lastParry = now; }
        _lastAt = now;
        Played[ev] = Count(ev) + 1; Last = cue;
        var stream = LoopSynth.Sting(cue);
        var tree = AudioHooks.Tree;
        float wait = MusicLayers.Current != null && Godot.GodotObject.IsInstanceValid(MusicLayers.Current) ? MusicLayers.Current.ToNextBeat : 0f;
        if (tree == null || wait <= 0.01f) AudioHooks.PlayMusic(stream, StingDb);
        else tree.CreateTimer(wait, true).Timeout += () => AudioHooks.PlayMusic(stream, StingDb);
        return true;
    }

    /// <summary>A power's motif the first time it is cast this session ("first_cast_pyre" for Thermal).</summary>
    public static bool FirstCast(Polarity p)
    {
        if (!_castOnce.Add(p)) return false;
        return Play("first_cast_" + Elements.Get(p).DisplayName.ToLowerInvariant());
    }

    public static void ResetForTests() { Played.Clear(); _castOnce.Clear(); _lastAt = -99; _lastParry = -99; Last = ""; }
}
