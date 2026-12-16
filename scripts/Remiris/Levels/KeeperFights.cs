using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9 combat round 4: ties the Drowned Mercy's and the Bellwright's fight moves (Story/BossMovesFight.cs) to their
/// arenas. The arenas keep their own state (AquaKit's basins and sores, KeeperArena's bells); this only passes calls both
/// ways. [DRAFT - Claude]</summary>
public partial class MercyFight : Node
{
    public AquaKit Kit;
    public BossRunner Runner;
    int _basins;
    public int Calms { get; private set; }
    int _sores;
    public bool Rested { get; private set; }
    /// <summary>Is the player at a basin now? (Tests stand in for the lagoon's basin sensors.)</summary>
    public System.Func<bool> AtBasin;
    public LevelBeats Beats;
    BossData.Move _seen;
    /// <summary>Moves she started while the player stood at a basin (as_mercy_thrash).</summary>
    public int Thrashes { get; private set; }

    public static MercyFight Attach(Node parent, AquaKit kit, BossRunner runner)
    {
        var f = new MercyFight { Name = "MercyFight", Kit = kit, Runner = runner, _basins = kit?.BasinsCleaned ?? 0 };
        parent.AddChild(f);
        f.AtBasin = f.PlayerAtBasin;
        f.Beats = new LevelBeats { Name = "MercyBeats", Player = () => kit?.Level?.Player };
        f.AddChild(f.Beats);
        return f;
    }

    bool PlayerAtBasin()
    {
        var p = Kit?.Level?.Player;
        if (p == null || !IsInstanceValid(p) || Kit.Level.Chemistry == null) return false;
        return Kit.Level.Chemistry.Sensors.Any(x => x.Id.StartsWith("ak_basin_") && (x.At with { Y = 0 }).DistanceTo(p.GlobalPosition with { Y = 0 }) <= x.Radius + Constants.MercyBasinNear);
    }

    public override void _PhysicsProcess(double delta) => Step();

    /// <summary>Each basin cleaned calms her for a while (a black vein fades). All five: she sinks and rests, and the fight
    /// ends without a killing blow.</summary>
    public void Step()
    {
        var body = Runner?.Body;
        if (body == null || !IsInstanceValid(body) || body.Health == null || body.Health.IsDead || Rested) return;
        var mv = Runner.Moves;
        var cur = mv != null && mv.Now == BossMoves.Step.Windup ? mv.Current : null;
        if (cur != null && !ReferenceEquals(cur, _seen) && (AtBasin?.Invoke() ?? false))
        {   // she lashes out while the player works a basin
            Thrashes++;
            Beats?.Play("as_mercy_thrash");
        }
        _seen = cur;
        if (Kit == null) return;
        if (Kit.BasinsCleaned > _basins)
        {
            _basins = Kit.BasinsCleaned;
            Runner.Moves?.Calm(Constants.MercyBasinCalm);
            Remiris.Feedback.DamageNumber.SpawnText(body.GetTree().CurrentScene ?? body.GetParent(), body.GlobalPosition + Vector3.Up * 3f, "she stills", new Color(0.6f, 0.85f, 0.9f));
            Calms++;
            Remiris.Story.EndgameLines.Keeper("aqua", "basin_cleansed", body);
        }
        if (Kit.SoresHealed > _sores) { _sores = Kit.SoresHealed; if (_sores < 5) Remiris.Story.EndgameLines.Keeper("aqua", "sore_healed", body); }
        if (Kit.SoresHealed >= 5 || StoryFlags.Has("labyrinth.aqua.mercy_cleansed"))
        {
            Remiris.Story.EndgameLines.Keeper("aqua", "sores_five", body); Remiris.Story.CombatBarks.ResetTimers(); Remiris.Story.EndgameLines.Keeper("aqua", "sores_five_narr");
            Rested = true;
            StoryFlags.Set("keeper.drowned_mercy.rested");
            body.Health.Damage(body.Health.Current + 1f, null);
        }
    }
}

/// <summary>The Bellwright at the tree's foot: his tolls set the bells ringing; a bell answered with Thrum on the beat
/// stuns him; every pattern answered opens a long stagger and cracks his ward; a missed bell rings at the player.</summary>
public partial class BellFight : Node
{
    public KeeperArena Arena;
    public BossRunner Runner;
    float _held;
    public int Stuns { get; private set; }
    public int Opens { get; private set; }
    public int Misses { get; private set; }
    /// <summary>Missed bells that stung the player, and those that did not (one sting a run of bells, inside the toll's reach).</summary>
    public int Stings { get; private set; }
    public int Spared { get; private set; }
    bool _stung;

    public static BellFight Attach(KeeperArena arena, BossRunner runner)
    {
        var f = new BellFight { Name = "BellFight", Arena = arena, Runner = runner };
        arena.AddChild(f);
        if (runner?.Moves is { } mv)
        {
            mv.TollHook = bells => { f._stung = false; int n = f.Arena.Pieces.Count(p => p.Kind == "bell"); if (n > 0) f.Arena.StartPattern(bells.Select(b => b % n)); };
            mv.HeldByArena = () => f._held > 0f;
        }
        arena.Stagger += f.OnStagger;
        arena.Finisher += f.OnFinisher;
        arena.Missed += f.OnMissed;
        return f;
    }

    public override void _ExitTree()
    {
        if (Arena == null || !IsInstanceValid(Arena)) return;
        Arena.Stagger -= OnStagger; Arena.Finisher -= OnFinisher; Arena.Missed -= OnMissed;
    }

    public int Silences { get; private set; }
    bool _wasSilent;

    public override void _PhysicsProcess(double delta)
    {
        if (_held > 0f) _held -= (float)delta;
        bool silent = Runner?.Moves is { Silenced: true };
        if (silent && !_wasSilent && Alive) { Silences++; Arena?.PlayBeat("ic_bell_silence"); }   // nothing rings; the player waits
        _wasSilent = silent;
    }

    bool Alive => Runner?.Body is { } b && IsInstanceValid(b) && b.Health != null && !b.Health.IsDead;

    public void OnStagger()
    {
        if (!Alive) return;
        Stuns++;
        Remiris.Story.EndgameLines.Keeper("thrum", "beat_answered", Runner?.Body);
        _held = Mathf.Max(_held, Constants.BellStaggerSeconds);
        StatusHost.FindOn(Runner.Body)?.SetTimed(StatusIds.Stunned, 1, Constants.BellStaggerSeconds);
    }

    public void OnFinisher()
    {
        if (!Alive) return;
        Opens++;
        Remiris.Story.EndgameLines.Keeper("thrum", "beat_run", Runner?.Body);
        _held = Mathf.Max(_held, Constants.BellFinisherSeconds);
        if (Runner.Ward is { Up: true } w) w.Break("every bell answered", Polarity.Resonant);
        StatusHost.FindOn(Runner.Body)?.SetTimed(StatusIds.Stunned, 1, Constants.BellFinisherSeconds);
        Runner.Body.AddPosture(Runner.Body.PostureMax * 2f, Arena.Level?.Player);
    }

    public void OnMissed()
    {
        if (!Alive) return;
        Misses++;
        Remiris.Story.EndgameLines.Keeper("thrum", "beat_missed", Runner?.Body);
        var p = Arena.Level?.Player ?? GetTree()?.GetFirstNodeInGroup("player") as Remiris.Player.PlayerController;
        if (p == null || !IsInstanceValid(p) || p.Invulnerable) return;
        // 12/16 bot tuning: every unanswered bell stung (about thirty a try, none of it dodgeable: three quarters of what
        // killed even the expert bot). A missed run of bells now stings once, and only inside the toll's own reach.
        if (_stung || Runner.Body.GlobalPosition.DistanceTo(p.GlobalPosition) > (Runner.Data.Moves.FirstOrDefault(m => m.Kind == "toll")?.Range ?? 6f)) { Spared++; return; }
        _stung = true; Stings++;
        var dmg = (Runner.Data.Moves.FirstOrDefault(m => m.Kind == "toll")?.Damage ?? 12f) * Constants.BellMissedShare * Remiris.Systems.DifficultyRows.FoeDamageMult(!p.ChildMode);
        p.TakeHit(dmg, Vector3.Zero, Runner.Body);
    }
}
