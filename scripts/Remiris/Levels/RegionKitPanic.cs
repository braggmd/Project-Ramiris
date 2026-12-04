using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>v9 living world (12/04, DRAFT): townsfolk notice trouble. A person out on the street who is reached by fire,
/// a blast, a fight, a fallen body, lightning close by, a power cast at them, a scream, or an armed Cult or Corrupted foe
/// within <see cref="FoeReach"/> panics: they run away from it at <see cref="Constants.LifePanicSpeed"/> for
/// <see cref="Constants.LifePanicSeconds"/>, and the first to run cries out (a Scream the others hear, so fear spreads
/// through a crowd, one hop at a time). After running they are shaken: they head home and go indoors for
/// <see cref="ShakenSeconds"/> instead of following their schedule. The Guard does not run from fights, bodies or
/// screams, only from fire and blasts. Shelter from the weather comes with the weather thread's WeatherState.Shelter.</summary>
public partial class RegionKit
{
    public static float FoeReach = 14f, ShakenSeconds = 25f;
    sealed class Fright { public Vector3 From; public float T, Shaken; public bool Cried; }
    readonly Dictionary<Npc, Fright> _fright = new();
    double _stimSince;
    int _cry;
    public int Panics { get; private set; }
    public int Cries { get; private set; }

    public bool Panicking(Npc n) => n != null && _fright.TryGetValue(n, out var f) && f.T > 0f;
    public bool Shaken(Npc n) => n != null && _fright.TryGetValue(n, out var f) && f.T <= 0f && f.Shaken > 0f;
    static bool Guard(Npc n) => n.Job != null && n.Job.Contains("guard");

    /// <summary>Called at the top of each life step.</summary>
    void PanicStep(float d)
    {
        foreach (var (n, f) in _fright.ToList())
        {
            if (f.T > 0f) f.T -= d;
            else if ((f.Shaken -= d) <= 0f) _fright.Remove(n);
        }
        if (!IsInsideTree()) return;
        var foes = GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>()
            .Where(e => IsInstanceValid(e) && !e.Dormant && e.State != AiState.Dead && Factions.Of(e) is WorldSide.Cult or WorldSide.Corrupted
                        && e.State is not (AiState.Idle or AiState.Patrol))
            .Select(e => e.GlobalPosition).ToList();
        double since = _stimSince;
        _stimSince = WorldStimuli.Now;
        foreach (var n in Npcs)
        {
            if (n.Body == null) continue;
            var at = n.Body.GlobalPosition;
            var s = Guard(n)
                ? WorldStimuli.Reaching(at, since, 1f, StimKind.Fire, StimKind.Blast)
                : WorldStimuli.Reaching(at, since, 1f, StimKind.Fire, StimKind.Blast, StimKind.Fight, StimKind.Corpse, StimKind.Scream, StimKind.Lightning, StimKind.PowerCast);
            if (s is { } st) { if (st.Source != n.Body) Frighten(n, st.At, st.Kind != StimKind.Scream); continue; }
            if (Guard(n) || Panicking(n)) continue;
            foreach (var p in foes)
                if (((p - at) with { Y = 0 }).Length() <= FoeReach) { Frighten(n, p, true); break; }
        }
    }

    void Frighten(Npc n, Vector3 from, bool mayCry)
    {
        bool fresh = !Panicking(n);
        if (!_fright.TryGetValue(n, out var f)) _fright[n] = f = new Fright();
        f.From = from; f.T = Constants.LifePanicSeconds; f.Shaken = ShakenSeconds;
        if (fresh) Panics++;
        if (!mayCry || f.Cried || n.Body == null) return;
        f.Cried = true; Cries++;
        WorldStimuli.Emit(StimKind.Scream, n.Body.GlobalPosition, Constants.LifeScreamReach, n.Body);
        if (Cries % 3 == 1 && StoryDraft.PanicCries.Length > 0)
            Remiris.Feedback.DamageNumber.SpawnText(this, n.Body.GlobalPosition + Vector3.Up * 1.4f, StoryDraft.PanicCries[_cry++ % StoryDraft.PanicCries.Length], new Color("#E8D9C0"));
    }

    /// <summary>Where a frightened person runs: straight away from what frightened them.</summary>
    Vector3? PanicTarget(Npc n)
    {
        if (!Panicking(n)) return null;
        var away = (n.Pos - _fright[n].From) with { Y = 0 };
        if (away.LengthSquared() < 0.01f) away = Vector3.Forward;
        return n.Pos + away.Normalized() * 8f;
    }

    /// <summary>Tests: frighten a person from a point.</summary>
    public void DebugFrighten(Npc n, Vector3 from) => Frighten(n, from, true);
}
