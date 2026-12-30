using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>v9 combat round 6: the cast clips (bosses, Keepers, puppet, companions) through the hookup file. Tag: castanim.</summary>
public partial class CoreLoopTest
{
    async Task CastAnimTests()
    {
        ReleaseAll();
        var errs = CombatAnim.Load();
        int cast = 0; foreach (var k in CombatAnim.Clips.Keys) if (k.StartsWith("BS_") || k.StartsWith("KP_") || k.StartsWith("CP_") || k.StartsWith("WL_")) cast++;
        Check(errs.Count == 0 && cast > 100 && CombatAnim.Section("bosses", "archon_cassius") != null && CombatAnim.Section("companions", "lirael") != null,
            "castanim The cast clips and the hookup file load, and every clip the file names exists", $"errs={string.Join(";", errs)} clips={cast}", "castanim");

        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home + new Vector3(0f, 0f, 3f), 0f, 10);
        P.CombatOverride = () => true;
        P.Health.GodMode = true;
        EnemyAI body = null; BossMoves mv = null; CastAnimDriver drv = null;
        async Task Boss(string id)
        {
            if (body != null && IsInstanceValid(body)) body.QueueFree();
            await Frames(3);
            var d = BossData.Load(id, new List<string>());
            body = EnemyAI.Spawn(_main, d.Body, home, 0f);
            await Frames(3); body.Freeze_(true);
            mv = BossRunner.Attach(body, d, P, _ => true).Moves;
            mv.Calm(999f);
            var set = CombatAnim.Section("bosses", id).Value.GetProperty("set").GetString();
            var look = CombatAnim.LoadModel(CombatAnim.CastFile(set)); if (look != null) look.Name = "Look";
            drv = CombatAnim.Hook(body, look) as CastAnimDriver;
            await Frames(3);
        }
        async Task Rest() { for (int i = 0; i < 300 && mv.Now != BossMoves.Step.Idle; i++) await Frame(); await Frames(3); }

        // Cassius: idle, his two cuts take turns, each timed to land on the windup end; broken stretched to the reel
        await Boss("archon_cassius");
        bool idle = drv?.Anim != null && drv.Playing == "BS_cassius_idle";
        mv.DebugStart("first_war_blade"); await Frames(2);
        string c1 = drv?.Playing; float s1 = drv?.Speed ?? 0f;
        var clip1 = CombatAnim.Get(c1);
        bool timed = clip1 != null && Mathf.Abs(clip1.Hit / s1 - 0.55f) < 0.02f;
        await Rest();
        mv.DebugStart("first_war_blade"); await Frames(2);
        string c2 = drv?.Playing;
        await Rest();
        Check(idle && c1 == "BS_cassius_cut_1" && c2 == "BS_cassius_cut_2" && timed, "castanim Cassius idles, then his two cuts take turns, each landing on the game's hit frame",
            $"idle={idle} {c1}->{c2} speed={s1:0.00}", "castanim");
        body.AddPosture(body.PostureMax * 2f, P); await Frames(2);
        var bc = CombatAnim.Get("BS_cassius_broken");
        Check(drv?.Playing == "BS_cassius_broken" && bc != null && Mathf.Abs(bc.Seconds / drv.Speed - body.BrokenT) < 0.15f,
            "castanim A break plays Cassius's broken clip stretched to his reel", $"now={drv?.Playing} speed={drv?.Speed:0.00}", "castanim");
        bool kneel = drv != null && drv.Gesture("kneel") && drv.Playing == "BS_cassius_kneel";
        Check(kneel, "castanim A story beat can make Cassius kneel", $"{drv?.Playing}", "castanim");

        // the Bellwright's two bells take turns on his toll
        await Boss("keeper_bellwright");
        mv.DebugStart("toll"); await Frames(2); string b1 = drv?.Playing; await Rest();
        mv.DebugStart("toll"); await Frames(2); string b2 = drv?.Playing; await Rest();
        Check(b1 == "KP_bell_ring_left" && b2 == "KP_bell_ring_right", "castanim The Bellwright's toll swings the left bell, then the right", $"{b1} {b2}", "castanim");

        // the puppet: a catch plays its catch clip
        await Boss("celestial_puppet");
        await Place(home + new Vector3(0f, 0f, 2f), 0f, 2);
        P.Health.GodMode = false; P.Health.SetCurrent(P.Health.MaxHealth);   // caught means a blow taken (then undone)
        mv.DebugStart("slap");
        for (int i = 0; i < 200 && mv.Caught == 0; i++) await Frame();
        Check(mv.Caught == 1 && drv?.Playing == "BS_puppet_catch", "castanim The puppet's catch plays when it catches the player", $"caught={mv.Caught} now={drv?.Playing}", "castanim");
        P.Health.GodMode = true;
        if (IsInstanceValid(body)) body.QueueFree();

        // a companion: stance, then her strike clip on a strike
        StoryFlags.Set(Companion.FlagRecruited);
        StoryFlags.ClearPrefix(Companion.FlagDead); StoryFlags.ClearPrefix(Companion.FlagSoul);
        if (Companion.Instance != null && IsInstanceValid(Companion.Instance)) { Companion.Instance.QueueFree(); await Frames(2); }
        await Place(home, 0f, 4);
        var comp = Companion.SpawnBeside(_main, P);
        await Frames(3);
        comp.Who = "rhen";
        var look2 = CombatAnim.LoadModel(CombatAnim.CastFile("rhen")); if (look2 != null) look2.Name = "Look";
        var cd = CombatAnim.Hook(comp, look2) as CastAnimDriver;
        await Frames(3);
        bool stance = cd?.Playing == "CP_rhen_stance";
        var foe = EnemyAI.Spawn(_main, "cultist", home + new Vector3(0f, 0f, -3f), Mathf.Pi);
        foe.Health.MaxHealth = 3000f; foe.Health.Heal(3000f); foe.Target = P; foe.Freeze_(true);
        bool struck = false;
        for (int i = 0; i < 400 && !struck; i++) { await Frame(); struck = cd?.Playing == "CP_rhen_wide_slash"; }
        Check(stance && struck, "castanim A companion stands in their stance and swings their strike clip when they strike", $"stance={stance} struck={struck} now={cd?.Playing} strikes={comp.Strikes} down={comp.Down} held={comp.Held} alive={comp.Alive} target={comp.Combat?.Target?.Name} foes={(comp.Combat == null ? -1 : System.Linq.Enumerable.Count(comp.Combat.Foes()))} foe={foe.State} dormant={foe.Dormant} hp={foe.Health?.Current:0} aim={foe.Target != null} gap={(foe.GlobalPosition - comp.GlobalPosition).Length():0.0} pgap={(foe.GlobalPosition - P.GlobalPosition).Length():0.0} sneak={CompanionCombat.Sneaking(P)} crouch={P.Movement.IsCrouching} hidden={((IStealthTarget)P).Hidden} shroud={Remiris.AI.StealthWorld.Shrouded(P.GlobalPosition)} unseen={Campaign.Instance?.Unseen} excl={comp.Combat?.Excluded(foe)}", "castanim");
        foe.QueueFree();
        if (IsInstanceValid(comp)) comp.QueueFree();
        P.Health.GodMode = false;
        P.CombatOverride = null;
        await Frames(3);
    }
}
