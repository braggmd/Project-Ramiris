using System.Reflection;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Feedback;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>combat 12/04: co-op combo hit feedback and boss health for two. Tag: coopcombo.</summary>
public partial class CoreLoopTest
{
    async Task CoopComboTests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 6);
        var fwd = (-P.GlobalBasis.Z with { Y = 0f }).Normalized();
        var spot = P.GlobalPosition + fwd * 5f;
        var near = EnemyAI.Spawn(_main, "thrall", spot + Vector3.Right * 1.5f, 0f);
        var far = EnemyAI.Spawn(_main, "thrall", spot + Vector3.Right * 9f, 0f);
        near.PostureOverride = far.PostureOverride = true;   // v10 RAM-12: fodder has no bar; this checks the elite meter
        await Frames(3); near.Freeze_(true); far.Freeze_(true);
        int f0 = ComboFeedback.Fired, stops0 = WorldFreeze.Count, rocked0 = ComboFeedback.FoesRocked;
        float pNear = near.Posture, pFar = far.Posture;
        ComboFeedback.CalledSpot = spot; ComboFeedback.CalledAt = Time.GetTicksMsec() / 1000.0;
        ComboFeedback.Fire("Live water", Polarity.Aqua, Polarity.Electrostatic, spot, P, P);
        await Frames(10);
        bool fed = ComboFeedback.Fired == f0 + 1 && WorldFreeze.Count > stops0 && ComboFeedback.FoesRocked == rocked0 + 1
            && near.Posture > pNear && Mathf.IsEqualApprox(far.Posture, pFar) && ComboFeedback.Answered >= 1;
        Check(fed, "coopcombo A co-op combo lands like a finisher: hit-stop, the SYNC name, and a break-bar blow to foes caught in it; a called spot counts as answered",
            $"fired={ComboFeedback.Fired - f0} stops={WorldFreeze.Count - stops0} rocked={ComboFeedback.FoesRocked - rocked0} posture={pNear:0}->{near.Posture:0} far={pFar:0}->{far.Posture:0} answered={ComboFeedback.Answered}", "coopcombo");
        near.QueueFree(); far.QueueFree();

        // a boss Hulk in co-op: the boss share survives the second player leaving
        Remiris.Coop.CoopFoes.Enable(GetTree());
        var h = EnemyAI.Spawn(_main, "thrall_hulk", spot, 0f);
        await Frames(3); h.Freeze_(true);
        float coop = h.Health.MaxHealth;
        typeof(Remiris.Story.EncounterStage).GetMethod("BossScale", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { h });
        float boss = h.Health.MaxHealth;
        Remiris.Coop.CoopFoes.Disable();
        float solo = h.Health.MaxHealth;
        Check(Mathf.IsEqualApprox(boss, coop * Constants.EncounterBossHealthHeavy) && Mathf.IsEqualApprox(solo, boss / Constants.CoopFoeHealthMult),
            "coopcombo A boss Hulk is x1.5 on top of the co-op share, and keeps x1.5 when the second player leaves",
            $"coop={coop:0} boss={boss:0} afterLeave={solo:0}", "coopcombo");
        h.QueueFree();
        await Frames(3);
    }
}
