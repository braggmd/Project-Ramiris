using System.Collections.Generic;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>Design audit 12/16, job 9 (connect the finale). The priests, Wade and Cassius fight on their own boss files
/// (data/bosses hunt_*, army_wade, archon_cassius) through the live boss driver (BossData + BossRunner, the same path the
/// Keepers use), not as a renamed cultist or Hulk. After Cassius the moon's five places are on by default, and the
/// Celestial's fight (Story/CelestialFight.cs) runs around them: tier 1's games while the player walks the places, then
/// the committed ending's route (sealed, the Unmaking, or tiers 2 and 3 for Best and Damnation).</summary>
public partial class Campaign
{
    /// <summary>The boss file a story boss fights from: Cassius, Wade, or a priest's hunt.</summary>
    public static string FinaleBossFile(string key) => key switch
    {
        "cassius" => "archon_cassius",
        "merrick" or "wade" => "army_wade",
        _ => "hunt_" + HuntOf(key),
    };

    /// <summary>Tests: the boss file each story boss of this run loaded, by key.</summary>
    public readonly Dictionary<string, string> FinaleBossesLoaded = new();
    /// <summary>Tests: the Celestial fight of this run (null before the moon).</summary>
    public CelestialFight Celestial { get; private set; }

    /// <summary>The boss file for a story boss, or null when it is missing or broken (the old stand-in fights then).</summary>
    static BossData FinaleData(string key)
    {
        var errs = new List<string>();
        var d = BossData.Load(FinaleBossFile(key), errs);
        if (d == null || errs.Count > 0 || d.NoFight) { if (errs.Count > 0) GD.PushWarning("[finale] " + string.Join("; ", errs)); return null; }
        return d;
    }

    /// <summary>A story boss on its own file: the body the file names, then the boss driver (its moves, ward and health).</summary>
    EnemyAI FinaleBoss(BossData d, string key, string name, Vector3 at, out BossRunner runner)
    {
        var e = Boss(d.Body, at, name, 1f, key);
        runner = BossRunner.Attach(e, d, _kid, Labyrinths.Holds);
        FinaleBossesLoaded[key] = d.Id;
        return e;
    }

    // ------------------------------------------------------------------ the Celestial

    /// <summary>Tier 1 begins with the arrival on the moon: the puppet plays its games while the player walks the places.</summary>
    void BeginCelestial(Vector3 centre)
    {
        if (Celestial != null && IsInstanceValid(Celestial)) return;
        Celestial = CelestialFight.Begin(_root, centre, _kid, "");
        Celestial.StepTaken();   // the first game plays from the start
    }

    /// <summary>The place has been acted at and what waits behind the light is still to be fought.</summary>
    public const string FlagCelestialOwed = "celestial.owed";
    /// <summary>12/31: a load in the middle of tiers 2 or 3 (the game saves the moment before a fight) used to go straight to the ending's card.</summary>
    async System.Threading.Tasks.Task CelestialAgain(int g)
    {
        if (MoonOn && await OpenMoon(g, WindowRoom) && (Moon.Kit as Remiris.Levels.MoonKit)?.Starter is { } start) { start.Asleep = false; Celestial = start.Wake(); }
        if (!Alive(g)) return;
        if (Celestial == null || !IsInstanceValid(Celestial)) BeginCelestial(_kid.GlobalPosition + _kid.GlobalBasis * new Vector3(0f, 0f, -4f));
        await FinishCelestial(g, _kid.GlobalPosition);
    }

    /// <summary>12/31: it takes the player along when it goes outside time (they were left on top of the stair, 30 m off and 12 m up), and a
    /// defeat stands up again in the fight.</summary>
    void FaceCelestial(CelestialFight f)
    {
        if (f.Body == null || !IsInstanceValid(f.Body)) return;
        var at = f.Centre + new Vector3(0f, 0.05f, Constants.CelStandOff); var to = f.Body.GlobalPosition - at;
        _kid.RespawnAt(at, Mathf.Atan2(-to.X, -to.Z));
    }
    readonly HashSet<string> _celTold = new();
    static void CelNote(CelestialFight f, string what)
        => GD.Print($"[celestial] {f.Now} {what}: health {f.Body?.Health.Current:0}/{f.Body?.Health.MaxHealth:0}, tears {f.Moves?.TearHits}/{f.Moves?.TearsOpened}, motes hit {f.Moves?.MotesHit} cancelled {f.Moves?.MotesCancelled} dodged {f.Moves?.MotesDodged}, folds {f.Moves?.FoldCrushes} perched {f.Moves?.FoldPerched}, echo {f.Moves?.EchoHits}/{f.Moves?.EchoStrikes}, storms {f.Moves?.StormHits}, steps through time {f.Moves?.StepThroughs}");

    /// <summary>After the place commits: the fight takes the ending's route. Sealed and the Unmaking end at once; Best and
    /// Damnation fight tiers 2 and 3 until the stalemate. A defeat turns to stone and stands up again; the fight goes on.</summary>
    async System.Threading.Tasks.Task FinishCelestial(int g, Vector3 home)
    {
        var f = Celestial;
        if (f == null || !IsInstanceValid(f)) return;
        if (CelestialFight.Route(EndingPlaces.Chosen) is "best" or "damnation") StoryFlags.Set(FlagCelestialOwed);
        f.Step();   // the committed act decides the route before the loop looks
        Fighting = true; _died = false; var seen = CelestialFight.Phase.None;
        while (Alive(g) && IsInstanceValid(f) && f.Now != CelestialFight.Phase.Done)
        {
            if (_skip) { _skip = false; f.DebugFinish(); break; }
            if (f.Now != seen) { seen = f.Now; if (seen is CelestialFight.Phase.Tier2 or CelestialFight.Phase.Tier3) { FaceCelestial(f); _kid.Health.Heal(_kid.Health.MaxHealth); CelNote(f, "begins"); } }
            if (_died)
            {
                Fighting = false; CelNote(f, "a defeat"); await StoneWait(g); if (!Alive(g) || !IsInstanceValid(f)) return;
                if (f.Now is CelestialFight.Phase.Tier2 or CelestialFight.Phase.Tier3) FaceCelestial(f); else _kid.RespawnAt(home + Vector3.Up * 0.05f, _kid.Rotation.Y);
                DefeatRules.NewFight(); Restarts++; _died = false; Fighting = true;
            }
            if (f.Moves is { } mv && IsInstanceValid(mv) && mv.Now != BossMoves.Step.Idle && mv.Current is { } move && StoryDraft.CelestialHint(move.Kind) is { Length: > 0 } hint && _celTold.Add(move.Kind)) Say(hint);
            Objective = f.Now switch
            {
                CelestialFight.Phase.Tier2 => StoryDraft.Get("5.celestial_sky").Body,
                CelestialFight.Phase.Tier3 => StoryDraft.Get("5.celestial_land").Body,
                _ => "",
            };
            await Frame();
        }
        if (Alive(g)) StoryFlags.Clear(FlagCelestialOwed);
        Fighting = false;
        Objective = "";
        if (IsInstanceValid(f))
        {
            if (f.Body != null && IsInstanceValid(f.Body)) f.Body.QueueFree();
            f.QueueFree();
        }
    }
}
