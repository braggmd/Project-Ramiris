using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>Big-fight beats (gf_*) around the posture duels, and Cassius's Overtime walk when every priest is dead.
/// Tag: volt.</summary>
public partial class CoreLoopTest
{
    async Task FightBeatsTests()
    {
        LevelBeats.Enabled = false;
        StoryFlags.ClearPrefix("scene.gf_");
        var errs = new List<string>();
        var home = P.GlobalPosition + new Vector3(0f, 0f, 30f);
        EnemyAI body = null;
        async Task<FightBeats> Fight(string id)
        {
            if (body != null && IsInstanceValid(body)) body.QueueFree();
            await Frames(2);
            var d = BossData.Load(id, errs);
            body = EnemyAI.Spawn(_main, d.Body, home, 0f);
            body.Health.MaxHealth = d.Health; body.Health.Heal(d.Health);
            await Frames(2);
            var mv = BossRunner.Attach(body, d, P, _ => true).Moves;
            mv.Calm(999f);
            var fb = FightBeats.Attach(this, mv, () => P);
            fb.Step();
            return fb;
        }
        // Wade: the open, a guard, the last quarter, the final break
        WorldState.Set("wade_branch", "bad");   // gf_wade_open's file-level need
        var w = await Fight("army_wade");
        w.Moves.Used["shield_wall"] = 1; w.Step();
        body.Health.SetCurrent(body.Health.MaxHealth * 0.2f); w.Step();
        body.Health.Damage(1e6f); w.Step();
        bool wade = new[] { "gf_wade_open", "gf_wade_guard", "gf_wade_helm", "gf_wade_last" }.All(w.Beats.Played.Contains);
        // a priest: the arena, a move beat, the withdraw at a quarter
        var a = await Fight("hunt_almoner");
        a.Moves.Used["ledger_call"] = 1; a.Step();
        body.Health.SetCurrent(body.Health.MaxHealth * 0.2f); a.Step();
        bool almoner = new[] { "gf_almoner_arena", "gf_almoner_ledger", "gf_almoner_withdraw" }.All(a.Beats.Played.Contains);
        // Cassius at the door: the open; three parries
        var c = await Fight("archon_cassius");
        c.Moves.Used["hand_of_five"] = 1; c.Step();
        bool cas = c.Beats.Played.Contains("gf_cas_door_open") && c.Beats.Played.Contains("gf_cas_door_hand");
        if (body != null && IsInstanceValid(body)) body.QueueFree();
        WorldState.Set("wade_branch", "");
        foreach (var fb in new[] { w, a, c }) if (IsInstanceValid(fb)) fb.QueueFree();
        await Frames(2);

        // Overtime with every priest dead: Cassius walks, kneels three times; a cast saves a farm, a kneel run out takes one
        var keepDead = OvertimeKit.AllPriestsDead;
        OvertimeKit.AllPriestsDead = () => true;
        WorldState.Set("overtime", "");
        var origin = P.GlobalPosition + new Vector3(0f, 80f, 7000f);
        var ov = Blockout.Build(this, "overtime", origin, null, spawnFoes: false);
        await Frames(3);
        var k = (OvertimeKit)ov.Kit;
        StoryFlags.Set("overtime");
        k.Feet = k.BikeAt; k.Step(0.1f, true);
        bool walks = k.CassiusWalks && k.Racing && k.Wagons.All(x => x.Stopped) && k.Beats.Played.Contains("gf_cas_ot_start");
        for (int i = 0; i < 400 && k.Rite < 0; i++) k.Step(0.5f);
        bool knelt = k.Rite == 0 && k.Beats.Played.Contains("gf_cas_ot_stop");
        k.Hit(Polarity.Thermal, k.Pieces.First(p => p.Id == "cassius").At);
        bool saved = k.Rites.Count == 1 && k.Rites[0] == "saved" && WorldState.Get("overtime.rite.1") == "saved";
        for (int i = 0; i < 800 && k.Result == ""; i++) k.Step(0.5f);
        bool done = k.Rites.SequenceEqual(new[] { "saved", "lost", "lost" }) && k.Result == "lost" && k.Beats.Played.Contains("gf_cas_ot_end")
            && k.Beats.Played.Contains("gf_cas_ot_lost") && k.Beats.Played.Contains("gf_cas_ot_saved");
        k.Talk.Through();
        string ends = k.EndsIn;
        ov.QueueFree(); await Frames(2);
        OvertimeKit.AllPriestsDead = keepDead;
        StoryFlags.Clear("overtime"); WorldState.Set("overtime", ""); WorldState.Set("overtime_lost", 0); WorldState.Set("overtime_district", ""); WorldState.Set("district_price.overtime_applied", 0); WorldState.Set(Remiris.Systems.DistrictPrice.StateKey(ends), "");
        for (int i = 1; i <= 3; i++) WorldState.Set($"overtime.rite.{i}", "");
        LevelBeats.Enabled = true;
        Check(errs.Count == 0 && wade && almoner && cas && walks && knelt && saved && done,
            "fight beats: Wade's, a priest's and Cassius's gf_* beats play off the fight (open, moves, last quarter, final break); Overtime with every priest dead is Cassius's walk: he kneels at three farms, a cast saves one, a kneel run out takes one and loses Overtime",
            $"errs={string.Join(";", errs)} wade={wade} ({string.Join(",", w.Beats.Played)}) almoner={almoner} ({string.Join(",", a.Beats.Played)}) cas={cas} walks={walks} knelt={knelt} saved={saved} done={done} rites={string.Join(",", k.Rites)} result={k.Result}", "volt");
    }
}
