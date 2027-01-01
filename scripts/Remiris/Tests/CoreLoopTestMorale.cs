using Remiris.Shared;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Tuning;

namespace Remiris.Tests;

/// <summary>Warden death is an event. The numbers term stays off while its step is 0.</summary>
public partial class CoreLoopTest
{
    async System.Threading.Tasks.Task MoraleTests()
    {
        var warden = EnemyAI.Spawn(_main, "thrall_warden", new Vector3(420f, 1f, 420f), 0f);
        var linked = EnemyAI.Spawn(_main, "thrall_pack", warden.GlobalPosition + new Vector3(2f, 0f, 0f), 0f);
        var loose = EnemyAI.Spawn(_main, "thrall_pack", warden.GlobalPosition + new Vector3(3f, 0f, 1f), 0f);
        var hulk = EnemyAI.Spawn(_main, "thrall_hulk", warden.GlobalPosition + new Vector3(1f, 0f, 2f), 0f);
        hulk.ChainedTo = warden;
        Morale.Link(linked, warden);
        Morale.Link(hulk, warden);
        await Frames(2);
        float beforeLoose = Morale.Of(loose).Value;
        warden.Health.Damage(warden.Health.MaxHealth * 2f, null);
        await Frames(3);
        var hunter = Morale.Of(linked);
        var hulkM = Morale.Of(hulk);
        // thralls never flee (Oriid 11/25, card 12/03): a broken Pack Hunter keeps fighting
        bool fled = hunter.Value <= 20.1f && !hunter.Fleeing && !linked.FleeingNow && !loose.Health.IsDead && Mathf.IsEqualApprox(Morale.Of(loose).Value, beforeLoose, 0.1f);
        bool unleashed = hulk.Unleashed && hulkM.UnleashedLeft > 11f && hulk.ChainedTo == null;

        var ally = EnemyAI.Spawn(_main, "thrall_pack", linked.GlobalPosition + new Vector3(1f, 0f, 0f), 0f);
        var allyM = Morale.Of(ally);
        allyM.Value = 20f;
        bool started = Morale.BeginRally(linked);
        int raised = Morale.FinishRally(linked);
        bool rallied = started && raised >= 1 && allyM.Value >= 45f;

        var guest = new Remiris.Coop.GuestActor { Name = "MoraleGuest" };
        _main.AddChild(guest);
        guest.GlobalPosition = linked.GlobalPosition;
        await Frames(1);
        hunter.Tick(0.25f);
        bool emptyDenom = Mathf.IsEqualApprox(hunter.RatioTerm, 0f, 0.001f);
        guest.GlobalPosition = linked.GlobalPosition;
        LiveTuning.Set("morale.step", 5f);
        hunter.Tick(0.25f);
        float withStep = hunter.RatioTerm;
        var biasOn = hunter.Bias;
        LiveTuning.Set("morale.step", 0f);
        hunter.Tick(0.25f);
        bool stepOff = Mathf.IsEqualApprox(hunter.RatioTerm, 0f, 0.001f) && withStep > 0f && withStep <= 20f
            && biasOn == MoraleBias.Reckless && hunter.Bias == MoraleBias.Reckless;
        guest.GlobalPosition = linked.GlobalPosition + new Vector3(40f, 0f, 0f);
        hunter.Tick(0.25f);
        emptyDenom = emptyDenom && Mathf.IsEqualApprox(hunter.RatioTerm, 0f, 0.001f) && hunter.Bias == MoraleBias.Even;
        string readout = hunter.Readout;
        bool shown = readout.Contains("morale") && readout.Contains("bias=");

        var warden2 = EnemyAI.Spawn(_main, "thrall_warden", new Vector3(460f, 1f, 420f), 0f);
        var pack = new EnemyAI[3];
        for (int i = 0; i < 3; i++)
        {
            pack[i] = EnemyAI.Spawn(_main, "thrall_pack", warden2.GlobalPosition + new Vector3(1.5f * (i + 1), 0f, 0f), 0f);
            Morale.Link(pack[i], warden2);
            Morale.Of(pack[i]).Value = 80f;
        }
        await Frames(2);
        warden2.Health.Damage(100000f, null);
        await Frames(2);
        bool held = pack.All(p => !Morale.Of(p).Fleeing && Morale.Of(p).Value > 30f && Morale.Of(p).Band == PackBand.Shaken);

        Check(fled && unleashed && rallied && stepOff && emptyDenom && shown && held,
            "A dead Warden breaks its linked hunters (they keep fighting: thralls never flee) and unleashes its Hulk. Rally lifts a shaken ally. The numbers step stays off at 0",
            $"flee={fled} ({hunter.Value:0} loose={Morale.Of(loose).Value:0}) hulk={unleashed} rally={rallied} ({allyM.Value:0}) step={withStep:0.0} bias={hunter.Bias} denom0={emptyDenom} held={held} text={shown}");

        foreach (var e in new[] { warden, linked, loose, hulk, ally, warden2 }.Concat(pack))
            if (e != null && GodotObject.IsInstanceValid(e)) e.QueueFree();
        if (GodotObject.IsInstanceValid(guest)) guest.QueueFree();
        await Frames(2);
        await MoraleGapTests();
    }

    /// <summary>Offload §8.5 gaps: Shaken spacing, ally-death and burning penalties, recovery (claude/festival-spare-polish).</summary>
    async System.Threading.Tasks.Task MoraleGapTests()
    {
        var at = new Vector3(520f, 1f, 420f);
        var a = EnemyAI.Spawn(_main, "thrall_pack", at, 0f);
        var b = EnemyAI.Spawn(_main, "thrall_pack", at + new Vector3(2f, 0f, 0f), 0f);
        var far = EnemyAI.Spawn(_main, "thrall_pack", at + new Vector3(30f, 0f, 0f), 0f);
        await Frames(2);
        var bm = Morale.Of(b);
        bm.Value = 50f;
        float farBefore = Morale.Of(far).Value;
        a.Health.Damage(a.Health.MaxHealth * 2f, null);
        await Frames(2);
        bool penalty = Mathf.IsEqualApprox(bm.Value, 50f - Remiris.Shared.Constants.MoraleAllyDeathPenalty, 0.5f)
                       && Mathf.IsEqualApprox(Morale.Of(far).Value, farBefore, 0.1f);
        Check(penalty, "morale a nearby ally's death costs morale; agents out of range are untouched",
            $"near={bm.Value:0.0} far={Morale.Of(far).Value:0.0} (was {farBefore:0.0})", "morale");

        bm.Value = 45f;
        float shaken = bm.AttackSpacing;
        bm.Value = 80f;
        float steady = bm.AttackSpacing;
        Check(shaken > 1.01f && Mathf.IsEqualApprox(steady, 1f), "morale Shaken agents space their attacks out; Steady ones do not",
            $"shaken x{shaken:0.00} steady x{steady:0.00}", "morale");

        bm.Value = 10f; bm.Fleeing = true; bm.BrokenLeft = 0f;
        float baseV = Morale.Base(b);
        for (int i = 0; i < 60; i++) bm.Tick(0.5f);
        float rec = bm.Value;
        bool recovered = Mathf.IsEqualApprox(rec, baseV, 0.01f) && !bm.Fleeing;
        bm.Value = 50f; bm.Fleeing = false;
        b.Host.Apply(Remiris.World.StatusIds.Burn, 1);
        for (int i = 0; i < 4; i++) bm.Tick(0.25f);
        bool burned = !b.Host.Has(Remiris.World.StatusIds.Burn) || bm.Value < 49f;
        Check(recovered && burned, "morale recovers to base after a calm spell with nobody near (and a broken agent stops fleeing); burning drains it",
            $"recovered to {rec:0.0}/{baseV:0} fleeing={bm.Fleeing} burn drained={burned} ({bm.Value:0.0})", "morale");

        // broken morale actually runs: a chasing cultist with Fleeing set backs away from the player
        var runner = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(4f, 0f, 0f), 0f);
        await Frames(2);
        runner.Sense.Awareness = 1f; runner.Sense.LastKnown = P.GlobalPosition; runner.Sense.HasLastKnown = true;
        runner.DebugGoTo(P.GlobalPosition);
        var rm = Morale.Of(runner);
        rm.Value = 10f; rm.Fleeing = true; rm.BrokenLeft = 5f;
        float d0 = new Vector2(runner.GlobalPosition.X - P.GlobalPosition.X, runner.GlobalPosition.Z - P.GlobalPosition.Z).Length();
        await Frames(45);
        float d1 = new Vector2(runner.GlobalPosition.X - P.GlobalPosition.X, runner.GlobalPosition.Z - P.GlobalPosition.Z).Length();
        bool ran = runner.FleeingNow && runner.FleeFrames > 10 && d1 > d0 + 0.5f;
        Check(ran, "morale a broken (fleeing) enemy runs from the player instead of closing in", $"flee frames={runner.FleeFrames} dist {d0:0.0} -> {d1:0.0} m", "morale");
        // 01/01: a runner gets winded; the last raider at Saiya's cart ran laps of the whole city just ahead of the player
        rm.Value = 10f; rm.Fleeing = true; rm.BrokenLeft = 5f; float fresh = new Vector2(runner.LinearVelocity.X, runner.LinearVelocity.Z).Length(); bool whole = runner.Winded > 0.99f;
        runner.DebugRanFor(Constants.AiFleeFresh + Constants.AiFleeTires); await Frames(40); float tired = new Vector2(runner.LinearVelocity.X, runner.LinearVelocity.Z).Length();
        Check(whole && runner.FleeingNow && tired > 0.5f && tired < fresh * 0.7f, "morale a runner gets winded, so that he is caught or left behind", $"fresh={fresh:0.0} tired={tired:0.0} m/s flee={runner.FleeingNow}", "morale");
        runner.QueueFree();
        foreach (var e in new[] { a, b, far }) if (e != null && GodotObject.IsInstanceValid(e)) e.QueueFree();
        await Frames(2);
    }
}
