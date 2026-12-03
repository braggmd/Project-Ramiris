using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 combat round 5: the Celestial's puppet (tier 1) and its body on the land (tier 3). Tag: celestial.</summary>
public partial class CoreLoopTest
{
    async Task CelestialTests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home + new Vector3(0f, 0f, 2f), 0f, 10);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.CombatOverride = () => true;
        var errs = new List<string>();
        var pup = BossData.Load("celestial_puppet", errs);
        var land = BossData.Load("celestial_land", errs);
        Check(errs.Count == 0 && pup.Puppet && !pup.WeaveCrush && land.WeaveCrush && Mathf.IsEqualApprox(land.WithdrawAt, 0.15f) && land.ParryReelMoves.Contains("grasp"),
            "celestial Puppet and land files load: the puppet never harms, the land body takes weave crushes and locks at 15%",
            $"errs={string.Join(";", errs)}", "celestial");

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

        // ---- the puppet: caught means thrown 6 m back and nothing lost
        await Boss(pup);
        bool caughtEv = false; mv.OnCaught += () => caughtEv = true;
        await Place(home + new Vector3(0f, 0f, 2f), 0f, 2);
        P.Health.SetCurrent(P.Health.MaxHealth * 0.5f);
        float hp = P.Health.Current;
        var at = P.GlobalPosition;
        mv.DebugStart("slap"); await Rest();
        float thrown = new Vector2(P.GlobalPosition.X - at.X, P.GlobalPosition.Z - at.Z).Length();
        Check(mv.Caught == 1 && caughtEv && Mathf.Abs(P.Health.Current - hp) < 0.5f && thrown > 4.5f,
            "celestial Caught by the puppet: thrown about 6 m back, no health lost, and the level is told to undo the step",
            $"caught={mv.Caught} hp={hp:0}->{P.Health.Current:0} thrown={thrown:0.0}", "celestial");

        // it cannot be hurt
        float bhp = body.Health.Current; body.Health.Damage(500f);
        Check(Mathf.IsEqualApprox(body.Health.Current, bhp), "celestial The puppet takes no harm: only its break bar fills", $"hp={bhp:0}->{body.Health.Current:0}", "celestial");

        // a parried slap fills its bar
        await Place(home + new Vector3(0f, 0f, 2f), 0f, 2);
        body.DebugSetPosture(0f);
        mv.DebugStart("slap");
        for (int n = 0; mv.Now == BossMoves.Step.Windup && n < 200; n++) { if (mv.StepLeft < 0.1f) P.DebugGuard(true, true); await Frame(); }
        ReleaseAll(); P.DebugGuard(false, false);
        float fill = body.Posture / body.PostureMax;
        await Rest();
        Check(fill >= Constants.CelPuppetParryPosture - 0.01f && mv.Caught == 1, "celestial A parried slap fills the puppet's break bar",
            $"fill={fill:0.00} caught={mv.Caught}", "celestial");

        // the break hangs it slack for 2.2 s; a crushing blow cuts a thread and slows the next game by a quarter
        bool slackEv = false; mv.OnSlack += () => slackEv = true;
        body.AddPosture(body.PostureMax * 2f, P);
        await Frames(3);
        float slackFor = body.BrokenT;
        Check(slackEv && mv.Slacks == 1 && slackFor > 2.0f && slackFor <= 2.2f, "celestial A full bar hangs the puppet slack for the 2.2 s window",
            $"slack={mv.Slacks} left={slackFor:0.00}", "celestial");
        EnemyAI.BrokenDamageMult(body, true);
        await Frames(3);
        float speed = mv.TakeGameSpeed();
        Check(mv.Threads == Constants.CelPuppetThreads - 1 && Mathf.IsEqualApprox(speed, 0.75f) && Mathf.IsEqualApprox(mv.TakeGameSpeed(), 1f),
            "celestial A crushing blow on the slack puppet cuts a thread: its next game runs a quarter slower",
            $"threads={mv.Threads} speed={speed:0.00}", "celestial");

        // ---- the land: a weave art on its broken bar lands as a crushing blow; at 15% the bars lock
        await Boss(land);
        float h0 = body.Health.Current;
        mv.WeaveCrushHit(100f);
        bool noBreak = Mathf.IsEqualApprox(body.Health.Current, h0) && mv.WeaveCrushes == 0;
        body.AddPosture(body.PostureMax * 2f, P);
        await Frames(2);
        mv.WeaveCrushHit(100f);
        float extra = h0 - body.Health.Current;
        await Frames(2);
        Check(noBreak && mv.WeaveCrushes == 1 && extra > 100f && !body.PostureBroken,
            "celestial On the land, each break lets one weave art land as a crushing blow (the break is spent)",
            $"noBreak={noBreak} crushes={mv.WeaveCrushes} extra={extra:0} broken={body.PostureBroken}", "celestial");
        StoryFlags.Clear("celestial.stalemate");
        body.Health.SetCurrent(body.Health.MaxHealth * 0.12f);
        await Frames(4);
        Check(mv.Withdrawn && StoryFlags.Has("celestial.stalemate") && body.Health.GodMode, "celestial At 15% its bar locks and the stalemate flag is set",
            $"w={mv.Withdrawn} flag={StoryFlags.Has("celestial.stalemate")}", "celestial");

        if (IsInstanceValid(body)) body.QueueFree();
        P.CombatOverride = null;
        await Frames(3);
    }
}
