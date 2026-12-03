using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 combat round 4: the duels, Cassius and Wade (story thread's big fight scripts). Tag: duels.</summary>
public partial class CoreLoopTest
{
    async Task DuelTests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home + new Vector3(0f, 0f, 2f), 0f, 10);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.CombatOverride = () => true;   // the parry only counts in a fight
        var errs = new List<string>();
        var cas = BossData.Load("archon_cassius", errs);
        var wade = BossData.Load("army_wade", errs);
        bool data = errs.Count == 0 && cas.ParryReelCount == 3 && Mathf.IsEqualApprox(cas.ParryReelSeconds, 2.2f) && Mathf.IsEqualApprox(cas.MantleReel, 1.2f)
            && wade.ParryReelMoves.Contains("charge") && wade.Moves.Select(m => m.Kind).SequenceEqual(new[] { "melee", "guard", "summon", "well", "gap_close" }) && wade.MaxStage == 2;
        Check(data, "duels Cassius's file: three parries reel him 2.2 s, 1.2 s under the mantle; Wade's: guard, rows, well and a charge whose parry reels him",
            $"errs={string.Join(";", errs)} wadeKinds={string.Join(",", wade.Moves.Select(m => m.Kind))} stages={wade.MaxStage}", "duels");

        EnemyAI body = null; BossMoves mv = null;
        async Task Boss(BossData d)
        {
            if (body != null && IsInstanceValid(body)) body.QueueFree();
            await Frames(3);
            body = EnemyAI.Spawn(_main, d.Body, home, 0f);
            body.Health.MaxHealth = d.Health; body.Health.Heal(d.Health);
            await Frames(3);
            body.Freeze_(true);
            mv = BossRunner.Attach(body, d, P, _ => true).Moves;
            mv.Calm(999f);
            await Frames(3);
        }
        async Task Rest() { for (int i = 0; i < 300 && mv.Now != BossMoves.Step.Idle; i++) await Frame(); await Frames(3); }
        float reelAt = 0f;
        async Task Parried(string id)
        {
            await Place(home + new Vector3(0f, 0f, 2f), 0f, 2);
            mv.DebugStart(id);
            int n = 0;
            bool g = false;
            while (mv.Now == BossMoves.Step.Windup && n++ < 200) { if (mv.StepLeft < 0.1f) { g = true; P.DebugGuard(true, true); } await Frame(); }
            reelAt = body.BrokenT;
            ReleaseAll(); P.DebugGuard(false, false);
            await Rest();
        }

        // ---- Cassius: three clean parries in a row reel him for 2.2 s; a hit taken resets the row
        await Boss(cas);
        await Parried("first_war_blade"); await Parried("first_war_blade");
        bool notYet = !body.PostureBroken && mv.ParriesInRow == 2;
        await Parried("first_war_blade");
        bool reel = body.PostureBroken && mv.ParryReels == 1 && body.BrokenT > 1.6f && body.BrokenT <= 2.2f;
        Check(notYet && reel, "duels Three clean parries in a row stagger Cassius for the full 2.2 s reel",
            $"row={mv.ParriesInRow} broken={body.PostureBroken} reels={mv.ParryReels} left={body.BrokenT:0.00}", "duels");
        for (int i = 0; i < 200 && body.PostureBroken; i++) await Frame();
        await Parried("first_war_blade"); await Parried("first_war_blade");
        await Place(home + new Vector3(0f, 0f, 2f), 0f, 2);
        mv.DebugStart("first_war_blade"); await Rest();   // this one lands
        await Parried("first_war_blade");
        bool reset = !body.PostureBroken && mv.ParriesInRow == 1;
        Check(reset, "duels A blow taken resets the row of parries", $"row={mv.ParriesInRow} broken={body.PostureBroken}", "duels");

        // the mantle shortens the reel to 1.2 s; Dawn cut dazzles him and gives back the full reel
        mv.DebugStart("celestial_mantle"); await Rest();
        await Place(home + new Vector3(0f, 0f, 2f), 0f, 2);
        mv.DebugStart("first_war_blade"); await Rest();   // a blow taken: a fresh row
        await Parried("first_war_blade"); await Parried("first_war_blade"); await Parried("first_war_blade");
        float shortReel = reelAt;
        for (int i = 0; i < 200 && body.PostureBroken; i++) await Frame();
        mv.Dazzle();
        await Parried("first_war_blade"); await Parried("first_war_blade"); await Parried("first_war_blade");
        float fullReel = reelAt;
        Check(mv.MantleOn && shortReel > 0.6f && shortReel <= 1.2f && fullReel > 1.6f, "duels Cassius's mantle cuts his reel to 1.2 s; Dawn cut's dazzle gives back the full 2.2 s",
            $"mantle={mv.MantleOn} short={shortReel:0.00} full={fullReel:0.00}", "duels");
        for (int i = 0; i < 200 && body.PostureBroken; i++) await Frame();

        // the seal pull drags the player toward the door; a Hoarfrost or Draw cast anchors them
        var door = home + new Vector3(0f, 0f, -24f);
        mv.SealAt = () => door;
        await Place(home + new Vector3(0f, 0f, -3f), 0f, 3);
        float d0 = P.GlobalPosition.DistanceTo(door);
        mv.DebugStart("seal_pull"); await Rest();
        float d1 = P.GlobalPosition.DistanceTo(door);
        await Place(home + new Vector3(0f, 0f, -3f), 0f, 3);
        mv.DebugStart("seal_pull");
        for (int i = 0; i < 300 && mv.Now != BossMoves.Step.Idle; i++) { mv.DebugAnchor(); await Frame(); }
        float d2 = P.GlobalPosition.DistanceTo(door);
        Check(d1 < d0 - 3f && d2 > d0 - 1.5f, "duels The seal pull drags the player toward the door; a Hoarfrost or Draw cast anchors them",
            $"dist {d0:0.0} -> pulled {d1:0.0}, anchored {d2:0.0}", "duels");

        // the priests' crafts: one per living priest; none when all five are dead
        mv.PriestsAlive = () => 0;
        await Place(home + new Vector3(0f, 0f, 4f), 0f, 3);
        mv.DebugStart("priest_pattern"); await Rest();
        bool empty = mv.LastTell == "an empty palm";
        mv.PriestsAlive = () => 3;
        mv.DebugStart("priest_pattern"); await Rest();
        bool craft = new[] { "binding_crook", "sludge_tide", "stolen_clause" }.Contains(mv.LastCraft);
        Check(empty && craft, "duels Cassius's palm holds one craft per living priest (crook, sludge tide, stolen clause...), and nothing once all five are dead",
            $"empty={empty} craft={mv.LastCraft}", "duels");

        // ---- Wade: the iron guard stops blows from the front; Thrum breaks it; the cleave after it reels him when parried
        await Boss(wade);
        await Place(home + new Vector3(0f, 0f, -2f), Mathf.Pi, 3);   // in front of him (he faces -Z)
        mv.DebugStart("shield_wall");
        for (int i = 0; i < 120 && mv.GuardLeft <= 0f; i++) await Frame();
        await Frames(3);
        bool front = body.Health.GodMode;
        mv.DuelHit(Polarity.Resonant);
        bool rung = mv.GuardLeft <= 0f && !body.Health.GodMode && body.Posture > 0f;
        Check(front && rung, "duels Wade's iron guard takes nothing from the front, and a Thrum blow breaks it",
            $"front={front} rung={rung} posture={body.Posture:0}", "duels");
        await Rest();
        for (int i = 0; i < 120 && mv.Current?.Id != "cleave"; i++) await Frame();
        bool follows = mv.Current?.Id == "cleave";
        int n2 = 0;
        bool g2 = false;
        while (mv.Now == BossMoves.Step.Windup && n2++ < 200) { if (mv.StepLeft < 0.1f) { g2 = true; P.DebugGuard(true, true); } await Frame(); }
        ReleaseAll(); P.DebugGuard(false, false);
        bool cleaveReel = body.PostureBroken;
        Check(follows && cleaveReel, "duels His cleave follows the guard, and a clean parry of it reels him",
            $"follows={follows} broken={body.PostureBroken}", "duels");
        await Rest();
        for (int i = 0; i < 300 && body.PostureBroken; i++) await Frame();

        // the charge: parried, it drops him for the full reel
        await Place(home + new Vector3(0f, 0f, -4f), Mathf.Pi, 3);
        mv.DebugStart("charge");
        int n3 = 0;
        bool g3 = false;
        while (mv.Now == BossMoves.Step.Windup && n3++ < 200) { if (mv.StepLeft < 0.1f) { g3 = true; P.DebugGuard(true, true); } await Frame(); }
        await Frames(2);
        ReleaseAll(); P.DebugGuard(false, false);
        bool chargeReel = body.PostureBroken && body.BrokenT > 1.6f;
        Check(chargeReel, "duels A parried charge drops Wade for the full 2.2 s reel", $"broken={body.PostureBroken} left={body.BrokenT:0.00} reels={mv.ParryReels}", "duels");
        await Rest();

        // the rows rise round the arena; the well pulls the player in unless anchored
        mv.DebugStart("formation_call"); await Rest();
        bool rows = mv.RowCount == Constants.WadeRows;
        await Place(body.GlobalPosition + new Vector3(0f, 0f, -6f), Mathf.Pi, 3);
        float w0 = P.GlobalPosition.DistanceTo(body.GlobalPosition);
        mv.DebugStart("ground_well"); await Rest();
        float w1 = P.GlobalPosition.DistanceTo(body.GlobalPosition);
        Check(rows && w1 < w0 - 2f, "duels Wade's formation call raises shield rows round the arena, and his ground well pulls the player in",
            $"rows={mv.RowCount} well {w0:0.0}->{w1:0.0}", "duels");
        foreach (var r in GetTree().GetNodesInGroup("shield_row")) (r as Node)?.QueueFree();
        P.CombatOverride = null;
        body.QueueFree();
        ElementWorld.Reset();
        await Frames(5);
    }
}
