using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9 living world (OPTION, 12/04): the land regions' ecology on top of the wildlife chemistry.
/// - Predators and prey: a predator (ecology temper "predator": the grey wolf; the lynx and coyote hunt small game only) that is calm, not sated and has
///   no player within PreyKeepOff hunts at dawn, dusk and night: it picks the nearest grazer (a herd or skittish animal on
///   the ground, not huge) within PreyReach and runs it down; the prey bolts (a herd stampedes together). Caught within
///   CatchReach: the prey is taken, the predator feeds FeedSeconds, then is sated SatedSeconds. A chase past ChaseSeconds
///   is given up. No hunting in a storm or a gale (everything hunkers).
/// - Wildfire: a big fire (a cluster of ExodusCells or more, growing) empties the land round it: every animal within
///   ExodusReach runs from its centre, the hunters too (a hunter only circles a small fire).
/// - Beast tribe territories: a beast tribe (Corrupted, BeastTribes) holds the ground round its den; one that has followed
///   a player more than TerritoryReach out gives up and walks home. Grazers keep TerritoryReach / 2 off a den.
/// - Canon: beasts spare cultists only through the Cult's corruption (Factions: Corrupted to Cult is Ignore), and never
///   work with any human.
/// All numbers PROTOTYPE.</summary>
public partial class LevelChemistry
{
    public static float PreyReach = 35f, PreyKeepOff = 25f, CatchReach = 1.8f, ChaseSeconds = 10f, FeedSeconds = 12f, SatedSeconds = 180f;
    public static float ExodusReach = 90f, TerritoryReach = 40f;
    public static int ExodusCells = 20;
    public int Hunts { get; private set; }
    public int Kills { get; private set; }
    public int Exoduses { get; private set; }
    public int TerritoryReturns { get; private set; }
    public int DenShy { get; private set; }

    sealed class Chase { public RegionKit.Wild Prey; public float T; }
    readonly Dictionary<Node3D, Chase> _chases = new();
    readonly Dictionary<Node3D, float> _sated = new();
    readonly HashSet<Vector3> _exodusFrom = new();
    float _ecoLook;

    public bool Chasing(Node3D predator) => _chases.ContainsKey(predator);
    public bool Sated(Node3D predator) => _sated.TryGetValue(predator, out var t) && t > 0f;
    /// <summary>Tests: allow hunting by day too.</summary>
    public static bool HuntAnyHour;

    /// <summary>The land hunters: the predator temper (the grey wolf) and the small hunters (lynx, coyote) that take only small game.</summary>
    static bool IsPredator(string creature) => (BeastOf(creature).Temper == "predator" || SmallHunter(creature)) && !IsFlyer(creature) && !RegionKit.IsSwimmer(creature);
    static bool SmallHunter(string creature) => creature is "lynx" or "coyote";
    static bool CanTake(string hunter, string prey) => hunter != prey && (!SmallHunter(hunter) || (BeastOf(prey).Size == "small" && !SmallHunter(prey)));
    static bool IsPrey(string creature) => BeastOf(creature).Temper is "herd" or "skittish" && BeastOf(creature).Size != "huge" && !IsFlyer(creature) && !RegionKit.IsSwimmer(creature);
    static bool IsBeastTribe(RegionKit.Wild w) => w.Creature.StartsWith("beast_") || w.Foe?.Def?.Id == "beast";

    void EcologyTick(RegionKit k, float d)
    {
        foreach (var key in _sated.Keys.ToList()) { _sated[key] -= d; if (_sated[key] <= 0f || !IsInstanceValid(key)) _sated.Remove(key); }
        ChaseTick(k, d);
        if ((_ecoLook -= d) > 0f) return;
        _ecoLook = 0.5f;
        var seats = SeatNodes();
        bool stormy = Weather.Active && Weather.Now is WeatherKind.Storm or WeatherKind.Gale or WeatherKind.Blizzard;
        bool hour = HuntAnyHour || Remiris.World.CityClock.Part is DayPart.Dawn or DayPart.Dusk or DayPart.Night;
        // ---- predators start a hunt
        if (!stormy && hour)
            foreach (var w in k.Wilds)
            {
                if (!Live(w) || !IsPredator(w.Creature) || _chases.ContainsKey(w.Body) || Sated(w.Body)) continue;
                if (w.Foe != null && (w.Foe.Health.IsDead || w.Foe.State is not (AiState.Idle or AiState.Patrol or AiState.GiveUp))) continue;
                if (_bolting.ContainsKey(w.Body)) continue;
                var at = w.Body.GlobalPosition;
                if (seats.Any(s => FlatLen(s.GlobalPosition - at) <= PreyKeepOff)) continue;
                var prey = k.Wilds.Where(o => o != w && Live(o) && IsPrey(o.Creature) && CanTake(w.Creature, o.Creature) && !_chases.Values.Any(c => c.Prey == o) && FlatLen(o.Body.GlobalPosition - at) <= PreyReach)
                    .OrderBy(o => FlatLen(o.Body.GlobalPosition - at)).FirstOrDefault();
                if (prey == null) continue;
                _chases[w.Body] = new Chase { Prey = prey };
                Hunts++;
                Bolt(k, prey, at, ChaseSeconds, cause: w.Body);
            }
        // ---- wildfire: a big growing fire empties the land round it (once per fire)
        foreach (var f in ElementSense.Fires())
        {
            if (f.Cells < ExodusCells || !f.Growing) continue;
            var c = f.Centre.Snapped(Vector3.One * 10f);
            if (!_exodusFrom.Add(c)) continue;
            Exoduses++;
            foreach (var w in k.Wilds.ToList())
                if (Live(w) && !IsBeastTribe(w) && !IsFlyer(w.Creature) && FlatLen(w.Body.GlobalPosition - f.Centre) <= ExodusReach)   // birds take wing on their own
                {
                    _chases.Remove(w.Body);
                    Bolt(k, w, f.Centre, 10f, burning: true, cause: f.Cause);   // burning: even a hunter runs from this one
                }
        }
        if (_exodusFrom.Count > 32) _exodusFrom.Clear();
        // ---- beast tribe territories
        foreach (var w in k.Wilds)
        {
            if (!Live(w) || !IsBeastTribe(w)) continue;
            if (w.Foe != null && !w.Foe.Health.IsDead && FlatLen(w.Foe.GlobalPosition - w.Home) > TerritoryReach
                && w.Foe.State is AiState.Chase or AiState.Approach or AiState.Circle or AiState.Search)
            {
                w.Foe.Calm(4f);
                w.Foe.HearCallout(w.Home);
                TerritoryReturns++;
            }
            foreach (var o in k.Wilds)
                if (o != w && Live(o) && IsPrey(o.Creature) && o.Foe == null && !_bolting.ContainsKey(o.Body) && FlatLen(o.Body.GlobalPosition - w.Home) <= TerritoryReach * 0.5f)
                { Bolt(k, o, w.Home, 4f); DenShy++; }
        }
    }

    void ChaseTick(RegionKit k, float d)
    {
        foreach (var (pred, c) in _chases.ToList())
        {
            if (!IsInstanceValid(pred) || c.Prey.Body == null || !IsInstanceValid(c.Prey.Body)) { _chases.Remove(pred); continue; }
            c.T += d;
            var to = c.Prey.Body.GlobalPosition - pred.GlobalPosition; to.Y = 0f;
            if (to.Length() <= CatchReach)
            {   // taken
                _chases.Remove(pred);
                _bolting.Remove(c.Prey.Body);
                k.Wilds.Remove(c.Prey);
                c.Prey.Body.QueueFree();
                Kills++;
                _sated[pred] = FeedSeconds + SatedSeconds;
                if (k.Wilds.FirstOrDefault(x => x.Body == pred) is { Foe: { } wolf }) wolf.Calm(FeedSeconds);
                continue;
            }
            if (c.T >= ChaseSeconds) { _chases.Remove(pred); _sated[pred] = 30f; continue; }
            var wildPred = k.Wilds.FirstOrDefault(x => x.Body == pred);
            if (wildPred?.Foe != null) wildPred.Foe.HearCallout(c.Prey.Body.GlobalPosition);
            else pred.GlobalPosition += to.Normalized() * Mathf.Min(to.Length(), (SpeedOf(wildPred?.Creature) + 1.5f) * d);   // a little faster than its prey
        }
    }

    static float FlatLen(Vector3 v) => new Vector2(v.X, v.Z).Length();
}
