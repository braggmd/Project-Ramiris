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
        bool fled = hunter.Value <= 20.1f && hunter.Fleeing && hunter.BrokenLeft >= 6f && !loose.Health.IsDead && Mathf.IsEqualApprox(Morale.Of(loose).Value, beforeLoose, 0.1f);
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
            "A dead Warden breaks its linked hunters and unleashes its Hulk. Rally lifts a shaken ally. The numbers step stays off at 0",
            $"flee={fled} ({hunter.Value:0} loose={Morale.Of(loose).Value:0}) hulk={unleashed} rally={rallied} ({allyM.Value:0}) step={withStep:0.0} bias={hunter.Bias} denom0={emptyDenom} held={held} text={shown}");

        foreach (var e in new[] { warden, linked, loose, hulk, ally, warden2 }.Concat(pack))
            if (e != null && GodotObject.IsInstanceValid(e)) e.QueueFree();
        if (GodotObject.IsInstanceValid(guest)) guest.QueueFree();
        await Frames(2);
    }
}
