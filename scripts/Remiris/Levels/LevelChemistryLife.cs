using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9 living world (12/04, DRAFT), on top of the world chemistry wildlife:
/// - wildlife hears the AI's news (WorldStimuli): a fight within its reach, a scream, lightning close by, and (for all but
///   the hunters) a fresh body make it bolt the way a blast does;
/// - every animal fears the Corrupted: one within <see cref="CorruptReach"/> of an awake thrall or hybrid bolts away
///   from it, hunters included (no beast works with the abominations, and nothing wild hunts them);
/// - a day: every calm animal on the ground but the predators and the territorial (a defensive one only while its brain is Calm) browses slowly round their home by day, dawn and dusk (a new spot every few
///   seconds within <see cref="GrazeRadius"/>), and lies still at night. A hunting or pacing hunter keeps its own brain (LevelChemistryBeasts).
/// - weather (weather thread): where WeatherState.Shelter says get under cover, calm animals hunker down and stop
///   grazing; a storm surge sends them off the shore band.</summary>
public partial class LevelChemistry
{
    public static float CorruptReach = 14f, GrazeRadius = 6f, GrazeSpeed = 0.6f;
    public int LifeBolts { get; private set; }
    public int CorruptBolts { get; private set; }
    public int Grazing { get; private set; }
    public int Sheltered { get; private set; }
    public int SurgeBolts { get; private set; }
    public int HazardBolts { get; private set; }
    double _lifeSince;
    float _lifeT;
    readonly Dictionary<Node3D, (Vector3 spot, float t)> _graze = new();
    readonly RandomNumberGenerator _lifeRng = new() { Seed = 4242 };

    void LifeTick(RegionKit k, float d)
    {
        // news since the last look
        double since = _lifeSince;
        _lifeSince = WorldStimuli.Now;
        foreach (var w in k.Wilds.ToList())
        {
            if (!Live(w) || w.Foe != null || _bolting.ContainsKey(w.Body) || _flying.ContainsKey(w.Body)) continue;
            bool hunter = IsHunter(w.Creature);
            var s = hunter
                ? WorldStimuli.Reaching(w.Body.GlobalPosition, since, 1f, StimKind.Fight, StimKind.Lightning)
                : WorldStimuli.Reaching(w.Body.GlobalPosition, since, 1.3f, StimKind.Fight, StimKind.Scream, StimKind.Lightning, StimKind.Corpse);
            if (s is { } st) { Bolt(k, w, st.At, 5f, cause: st.Source); LifeBolts++; continue; }
            if (Weather.Active && WeatherEvents.InSurge(w.Body.GlobalPosition) && WeatherEvents.Find(WeatherEventKind.StormSurge) is { } surge)
            { Bolt(k, w, surge.At, 6f); SurgeBolts++; }
        }

        if ((_lifeT += d) < 0.5f) { GrazeStep(k, d); return; }
        _lifeT = 0f;
        // r3: off fire and steam close by (shock and live water stay with the magic thread's beasts) (the magic thread's ElementSense); a hunter only circles a fire it is not on
        foreach (var w in k.Wilds.ToList())
        {
            if (!Live(w) || w.Foe != null || _bolting.ContainsKey(w.Body) || _flying.ContainsKey(w.Body)) continue;
            if (ModeOf(w.Body) != BeastMode.Calm) continue;   // a beast already shocked, slipping or hunting is the magic thread's (LevelChemistryBeasts)
            if (ElementSense.Nearest(w.Body.GlobalPosition, Constants.LifeHazardReach, ElementSense.Hazards.Fire | ElementSense.Hazards.Steam) is not { } hz) continue;
            bool fire = (hz.kind & ElementSense.Hazards.Fire) != 0;
            if (fire && IsHunter(w.Creature) && hz.dist > 1f) continue;
            Bolt(k, w, hz.at, 4f, fire: fire); HazardBolts++;
        }
        // fear of the Corrupted
        if (IsInsideTree())
        {
            var corrupt = GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>()
                .Where(e => IsInstanceValid(e) && !e.Dormant && e.State != AiState.Dead && Factions.Of(e) == WorldSide.Corrupted)
                .Select(e => e.GlobalPosition).ToList();
            if (corrupt.Count > 0)
                foreach (var w in k.Wilds.ToList())
                {
                    if (!Live(w) || w.Foe != null || _bolting.ContainsKey(w.Body) || _flying.ContainsKey(w.Body)) continue;
                    foreach (var c in corrupt)
                        if (((c - w.Body.GlobalPosition) with { Y = 0 }).Length() <= CorruptReach) { Bolt(k, w, c, 6f); CorruptBolts++; break; }
                }
        }
        GrazeStep(k, d);
    }

    void GrazeStep(RegionKit k, float d)
    {
        bool night = CityClock.Part == DayPart.Night;
        Grazing = 0; Sheltered = 0;
        foreach (var w in k.Wilds)
        {
            if (!Live(w) || w.Foe != null || BeastOf(w.Creature).Temper is "predator" or "territorial" || IsHunter(w.Creature) && ModeOf(w.Body) != BeastMode.Calm || IsFlyer(w.Creature) || IsSeaCreature(w.Creature) || _bolting.ContainsKey(w.Body) || _flying.ContainsKey(w.Body)) continue;
            var host = w.Body.GetNodeOrNull<StatusHost>("StatusHost");
            if (host != null && (host.Has(StatusIds.Stunned) || host.Has(StatusIds.Frozen))) continue;
            if (night) continue;   // bedded down
            if (Weather.Active && Weather.StateAt(w.Home).Shelter) { Sheltered++; continue; }   // hunkered down out of the weather
            if (!_graze.TryGetValue(w.Body, out var g) || g.t <= 0f)
            {
                float a = _lifeRng.RandfRange(0f, Mathf.Tau), r = _lifeRng.RandfRange(GrazeRadius * 0.4f, GrazeRadius);
                g = (w.Home + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), _lifeRng.RandfRange(4f, 9f));
                if (ElementWorld.CellAt(g.spot) is { Now: Surface.Water } || ElementWorld.Burning(g.spot)) g = (w.Body.GlobalPosition, 2f);   // never graze into water or fire
            }
            g.t -= d;
            var p = w.Body.GlobalPosition;
            var to = (g.spot - p) with { Y = 0 };
            if (to.Length() > 0.2f) { w.Body.GlobalPosition = p + to.Normalized() * Mathf.Min(to.Length(), GrazeSpeed * d); Grazing++; }
            _graze[w.Body] = g;
        }
    }
}

public partial class LevelChemistry
{
    /// <summary>v9 living world r4: one pose word per plain wildlife body, for the art thread's clips:
    /// fly, run, stun, slip, swim, walk, graze, lie (night), hunker (storm shelter), idle.</summary>
    public string PoseOf(Node3D body)
    {
        if (body == null || !IsInstanceValid(body)) return "idle";
        if (_flying.ContainsKey(body) || body.HasMeta("creature") && body.GetMeta("creature").AsString() == "sky_whale") return "fly";
        if (_bolting.ContainsKey(body)) return "run";
        var host = body.GetNodeOrNull<StatusHost>("StatusHost");
        if (host != null && (host.Has(StatusIds.Stunned) || host.Has(StatusIds.Frozen))) return "stun";
        switch (ModeOf(body))
        {
            case BeastMode.Shock: return "stun";
            case BeastMode.Slip: return "slip";
            case BeastMode.Flounder: return "swim";
            case BeastMode.Hunt or BeastMode.Pace or BeastMode.Home or BeastMode.Recoil: return "walk";
        }
        if (CityClock.Part == DayPart.Night) return "lie";
        if (Weather.Active && Weather.StateAt(body.GlobalPosition).Shelter) return "hunker";
        if (_graze.TryGetValue(body, out var g) && g.t > 0f)
            return ((g.spot - body.GlobalPosition) with { Y = 0 }).Length() > 0.2f ? "walk" : "graze";
        return "idle";
    }
}
