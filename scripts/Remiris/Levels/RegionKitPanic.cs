using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9 living world (12/04, DRAFT): townsfolk notice trouble. A person out on the street who is reached by fire,
/// a blast, a fight, a fallen body, lightning close by, a power cast at them, a scream, or an armed Cult or Corrupted foe
/// within <see cref="FoeReach"/> panics: they run away from it at <see cref="Constants.LifePanicSpeed"/> for
/// <see cref="Constants.LifePanicSeconds"/>, and the first to run cries out (a Scream the others hear, so fear spreads
/// through a crowd, one hop at a time). After running they are shaken: they head home and go indoors for
/// <see cref="ShakenSeconds"/> instead of following their schedule.
/// The Guard does not run from fights, bodies, screams or foes: it calls out instead (guard.* lines), and only runs
/// from fire and blasts.
/// Weather (weather thread's WeatherState): where the weather says get under cover (Shelter), people go indoors; the
/// Guard keeps its post. A storm surge on the coast sends people running from the shore band.
/// Lines come from the story thread's data/story/living_world.json (townsfolk.&lt;stimulus&gt;.flee/.shaken, guard.*).</summary>
public partial class RegionKit
{
    public static float FoeReach = 14f, ShakenSeconds = 25f, GuardCallGap = 20f;
    sealed class Fright { public Vector3 From; public float T, Shaken; public bool Cried, SaidShaken; public string Why = "fight"; }
    readonly Dictionary<Npc, Fright> _fright = new();
    readonly Dictionary<Npc, float> _guardCall = new();
    double _stimSince;
    int _cry;
    public int Panics { get; private set; }
    public int Cries { get; private set; }
    public int GuardCalls { get; private set; }
    public int ArsonCalls { get; private set; }
    int _arsonToldDay = -999;   // v9 living world: one arson news a day (RegionKitTalk.cs)
    public int HazardFrights { get; private set; }
    float _hazLook;
    public int Sheltering { get; private set; }
    public string LastLine { get; private set; } = "";

    public bool Panicking(Npc n) => n != null && _fright.TryGetValue(n, out var f) && f.T > 0f;
    readonly List<Npc> _frightKeys = new();
    /// <summary>Any cell burning, live or steaming now (the active cells only; wet and drying ground is no hazard).</summary>
    void HarmfulLive()
    {
        _haz.Clear();
        foreach (var c in ElementWorld.Grid.Active)
        {
            bool fire = c.Burning, live = c.Charge > 0f && (c.IsWet || c.Now == Surface.Metal);
            if (fire || live || c.Steam > 0f) _haz.Add((c.Center, fire));
        }
    }
    readonly List<(Vector3 at, bool fire)> _haz = new();
    /// <summary>The nearest harmful cell to a person from this look's list (as ElementSense.Nearest, without its grid walk).</summary>
    (Vector3 at, bool fire)? NearestHaz(Vector3 p, float radius)
    {
        (Vector3, bool)? best = null; float bd = float.MaxValue, reach = radius + 0.5f * ElementTuning.Cell;
        foreach (var h in _haz)
        {
            if (Mathf.Abs(h.at.Y - p.Y) > 2f) continue;
            var dv = h.at - p; float flat = new Vector2(dv.X, dv.Z).Length();
            if (flat > reach) continue;
            float dd = dv.Length();
            if (dd < bd) { bd = dd; best = h; }
        }
        return best;
    }
    public bool Shaken(Npc n) => n != null && _fright.TryGetValue(n, out var f) && f.T <= 0f && f.Shaken > 0f;
    static bool Guard(Npc n) => n.Job != null && n.Job.Contains("guard");

    /// <summary>The weather says get under cover here (and it is not a Guard on duty).</summary>
    public bool Sheltered(Npc n) => n != null && !Guard(n) && Weather.Active && Weather.StateAt(n.Pos).Shelter;
    /// <summary>Sheltered as worked out at the top of this life step (PanicStep).</summary>
    bool ShelteredNow(Npc n) => _shelter.Contains(n);
    readonly HashSet<Npc> _shelter = new();
    readonly Dictionary<string, bool> _districtShelter = new();

    static string Word(StimKind k) => k switch
    {
        StimKind.Fire => "fire",
        StimKind.Blast => "blast",
        StimKind.Fight => "fight",
        StimKind.Corpse => "body",
        StimKind.Lightning => "lightning",
        StimKind.PowerCast => "cast",
        StimKind.Scream => "scream",
        StimKind.Stampede => "scream",
        StimKind.LiveGround => "lightning",
        _ => "fight",
    };

    /// <summary>Called at the top of each life step.</summary>
    void PanicStep(float d)
    {
        _frightKeys.Clear(); foreach (var kv in _fright) _frightKeys.Add(kv.Key);
        foreach (var n in _frightKeys)
        {
            var f = _fright[n];
            if (f.T > 0f)
            {
                f.T -= d;
                if (f.T <= 0f && !f.SaidShaken && n.Body != null && Panics % 3 == 1) { f.SaidShaken = true; Say(n, LivingWorldText.Next("townsfolk." + f.Why + ".shaken")); }
            }
            else if ((f.Shaken -= d) <= 0f) _fright.Remove(n);
        }
        foreach (var g in _guardCall.Keys.ToList()) if ((_guardCall[g] -= d) <= 0f) _guardCall.Remove(g);
        // r9 perf: the weather is read once per district a step, not twice per person (506 at night with lit lanes)
        _shelter.Clear(); _districtShelter.Clear();
        if (Weather.Active)
            foreach (var n in Npcs)
            {
                if (Guard(n)) continue;
                bool sh;
                if (n.Body != null || !DistrictAt.TryGetValue(n.District, out var da)) sh = Weather.StateAt(n.Pos).Shelter;   // bodied people read their own spot
                else if (!_districtShelter.TryGetValue(n.District, out sh)) _districtShelter[n.District] = sh = Weather.StateAt(da.at).Shelter;
                if (sh) _shelter.Add(n);
            }
        Sheltering = _shelter.Count;
        if (!IsInsideTree()) return;
        var foes = GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>()
            .Where(e => IsInstanceValid(e) && !e.Dormant && e.State != AiState.Dead && Factions.Of(e) is WorldSide.Cult or WorldSide.Corrupted
                        && e.State is not (AiState.Idle or AiState.Patrol))
            .Select(e => (at: e.GlobalPosition, corrupt: Factions.Of(e) == WorldSide.Corrupted)).ToList();
        double since = _stimSince;
        _stimSince = WorldStimuli.Now;
        bool hazLook = (_hazLook -= d) <= 0f;
        if (hazLook) _hazLook = 0.5f;
        // r9 perf: a quiet element world (nothing burning, live or steaming) has no hazard to look for; the grid search
        // per person (it builds cells as it goes) was most of a night crowd's step
        if (hazLook) { HarmfulLive(); hazLook = _haz.Count > 0; }
        foreach (var n in Npcs)
        {
            if (n.Body == null) continue;
            var at = n.Body.GlobalPosition;
            bool guard = Guard(n);
            if (!guard && !Panicking(n) && Weather.Active && WeatherEvents.InSurge(at))
            {   // the sea is coming in: off the shore
                var surge = WeatherEvents.Find(WeatherEventKind.StormSurge);
                Frighten(n, surge?.At ?? at + Vector3.Back, true, "storm");
                continue;
            }
            var s = WorldStimuli.Reaching(at, since, 1f, StimKind.Fire, StimKind.Blast, StimKind.Fight, StimKind.Corpse, StimKind.Scream, StimKind.Lightning, StimKind.PowerCast, StimKind.Stampede, StimKind.LiveGround);
            if (s is { } st && st.Source != n.Body)
            {
                if (guard && st.Kind == StimKind.Fire && PropertyLaw.ByPlayer(st.Source)) { GuardCall(n, "player"); ArsonCalls++; if (ArsonCalls == 1 || _arsonToldDay != CityClock.Day) { _arsonToldDay = CityClock.Day; Tell("arson", "", fear: 2, district: n.District); } continue; }   // r3: the Guard calls out an arsonist
                if (guard && st.Kind is StimKind.Fight or StimKind.Corpse or StimKind.Scream or StimKind.PowerCast or StimKind.Lightning)
                    GuardCall(n, st.Kind == StimKind.Corpse ? "body" : "fight");
                else Frighten(n, st.At, st.Kind != StimKind.Scream, Word(st.Kind));
                continue;
            }
            if (Panicking(n)) continue;
            if (hazLook && NearestHaz(at, Constants.LifeHazardReach) is { } hz)
            {   // r3: standing by fire, live water or steam (the magic thread's ElementSense): get away from it, Guard too
                Frighten(n, hz.at, !guard, hz.fire ? "fire" : "lightning");
                HazardFrights++;
                continue;
            }
            foreach (var (p, corrupt) in foes)
            {
                if (((p - at) with { Y = 0 }).Length() > FoeReach) continue;
                if (guard) GuardCall(n, corrupt ? "corrupted" : "fight");
                else Frighten(n, p, true, corrupt ? "corrupted" : "fight");
                break;
            }
        }
    }

    void Frighten(Npc n, Vector3 from, bool mayCry, string why)
    {
        bool fresh = !Panicking(n);
        if (!_fright.TryGetValue(n, out var f)) _fright[n] = f = new Fright();
        f.From = from; f.T = Constants.LifePanicSeconds; f.Shaken = ShakenSeconds; f.Why = why;
        if (fresh) { Panics++; f.SaidShaken = false; }
        if (!mayCry || f.Cried || n.Body == null) return;
        f.Cried = true; Cries++;
        WorldStimuli.Emit(StimKind.Scream, n.Body.GlobalPosition, Constants.LifeScreamReach, n.Body);
        if (Cries % 3 != 1) return;
        string line = LivingWorldText.Next("townsfolk." + why + ".flee");
        if (line == "" && StoryDraft.PanicCries.Length > 0) line = StoryDraft.PanicCries[_cry++ % StoryDraft.PanicCries.Length];
        Say(n, line);
    }

    void GuardCall(Npc n, string what)
    {
        if (_guardCall.ContainsKey(n)) return;
        _guardCall[n] = GuardCallGap;
        GuardCalls++;
        Say(n, LivingWorldText.Next("guard." + what));
    }

    void Say(Npc n, string line)
    {
        if (string.IsNullOrEmpty(line) || n.Body == null || !IsInstanceValid(n.Body)) return;
        LastLine = line;
        Remiris.Feedback.DamageNumber.SpawnText(this, n.Body.GlobalPosition + Vector3.Up * 1.4f, line, new Color("#E8D9C0"));
    }

    /// <summary>Where a frightened person runs: away from what frightened them, and (r3) bending away from any fire,
    /// live water or steam close by (ElementSense.AwayFrom), so nobody runs from a fight into a burning street.</summary>
    Vector3? PanicTarget(Npc n)
    {
        if (!Panicking(n)) return null;
        var away = (n.Pos - _fright[n].From) with { Y = 0 };
        if (away.LengthSquared() < 0.01f) away = Vector3.Forward;
        away = away.Normalized();
        var hz = ElementSense.AwayFrom(n.Pos, 8f);
        if (hz != Vector3.Zero)
        {   // never toward the hazard: drop the part of the run that heads into it, then lean away from it
            float into = away.Dot(hz);
            if (into < 0f) { away -= hz * into; if (away.LengthSquared() < 0.01f) away = hz.Rotated(Vector3.Up, Mathf.Pi / 2f); }
            away = (away.Normalized() + hz * 0.5f) with { Y = 0 };
            away = away.Normalized();
        }
        return n.Pos + away * 8f;
    }

    /// <summary>Tests: frighten a person from a point.</summary>
    public void DebugFrighten(Npc n, Vector3 from) => Frighten(n, from, true, "fight");
}

public partial class RegionKit
{
    /// <summary>v9 living world r4: one pose word per person, for the art thread's clips: cry (the first second of a
    /// panic, if they cried out), run (panicking), shout (a Guard calling out, 1.5 s), cower (shaken or sheltering, on the
    /// way indoors), walk (going to a spot), work (at a schedule spot), idle.</summary>
    public string PoseOf(Npc n)
    {
        if (n == null) return "idle";
        if (_fright.TryGetValue(n, out var f))
        {
            if (f.T > 0f) return f.Cried && Constants.LifePanicSeconds - f.T < 1f ? "cry" : "run";
            if (f.Shaken > 0f) return "cower";
        }
        if (_guardCall.TryGetValue(n, out var gc) && gc > GuardCallGap - 1.5f) return "shout";
        if (Sheltered(n) || Cowering(n, PlayerAt)) return "cower";   // r5: near a wanted player too
        var to = (Target(n) - n.Pos) with { Y = 0 };
        if (to.Length() > 0.6f) return "walk";
        return n.Word is "home" or "" ? "idle" : "work";
    }
}
