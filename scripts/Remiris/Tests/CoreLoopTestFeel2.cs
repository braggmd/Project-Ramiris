using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Combat;
using Remiris.Feedback;
using Remiris.Field;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>v9 feel pass: per-step key poses and per-contact hit-stop (art thread's Player Moves Kit). Tag: feel2.</summary>
public partial class CoreLoopTest
{
    async Task Feel2Tests()
    {
        ReleaseAll();
        var at = new Vector3(55f, 0.05f, 55f);
        await Place(at, 0f, 10);
        var rig = P.Rig;
        EquipLeft(ItemDatabase.StreetCleaver);
        await Frames(3);

        // ---- each step of the cleaver string has its own key poses
        var poses = new System.Collections.Generic.List<string>();
        for (int s = 0; s < 3; s++)
        {
            P.Stamina.Refill();
            bool ok = false;
            for (int f = 0; f < 120 && !ok; f++) { ok = P.Combat.TryAttack(); if (!ok) await Frame(); }
            for (int f = 0; f < 60; f++)
            {
                await Frame();
                if (rig.Pose.StartsWith("move-") && !poses.Contains(rig.Pose)) poses.Add(rig.Pose);
                if (P.Combat.Phase == CombatPhase.Recover) break;
            }
        }
        await WaitPhase(CombatPhase.Idle, 200);
        bool keyed = poses.Contains("move-rising-cut-windup") && poses.Contains("move-return-cut-active") && poses.Contains("move-cleave-windup") && poses.Contains("move-cleave-active");
        Check(keyed, "feel2 the cleaver string plays its own key poses: Rising cut, Return cut, Cleave (art Player Moves Kit)",
            $"poses=[{string.Join(",", poses)}]", "feel2");

        // ---- a weave flares the off hand
        DebugSettings.UnlimitedPowers = true;
        P.Caster.Assign(Polarity.Thermal, Hand.Right, true);
        P.Combat.TryAttack(); await Frames(2);
        P.Combat.QueueWeave(Polarity.Thermal);
        bool flare = false;
        for (int f = 0; f < 90 && !flare; f++) { await Frame(); flare = rig.OffHandFlare; }
        await WaitPhase(CombatPhase.Idle, 200);
        DebugSettings.UnlimitedPowers = false;
        Check(flare, "feel2 pressing the power hand mid-string flares the off hand", $"flare={flare}", "feel2");

        // ---- contact: the blade holds a few frames on every hit; no melee hit freezes the world
        var foe = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(0f, 0.05f, -1.3f), Mathf.Pi);
        await Frames(4); foe.Freeze_(true);
        foe.Health.MaxHealth = 9000f; foe.Health.Heal(9000f);
        int stops0 = P.Feedback.ContactStops, holds0 = P.Combat.ContactHolds;
        int freezes0 = WorldFreeze.Count;
        await RunString(3);
        int stops = P.Feedback.ContactStops - stops0, holds = P.Combat.ContactHolds - holds0;
        bool shortStop = WorldFreeze.Count == freezes0 && CombatJuice.LastStop <= Constants.JuiceFinisherFrames / 60f + 0.001f && Mathf.IsEqualApprox(Constants.HitStopLight, 2f / 60f) && Mathf.IsEqualApprox(Constants.HitStopHeavy, 3f / 60f);
        Check(stops >= 3 && holds >= 2 && holds <= stops * 4 && shortStop,
            "feel2 every contact holds the blade a few frames, and no melee hit freezes the world (one hit-stop: the local contact stop)",
            $"contacts={stops} held frames={holds} world freezes={WorldFreeze.Count - freezes0} last stop={CombatJuice.LastStop * 60f:0} frames", "feel2");
        foe.QueueFree();
        ReleaseAll();
        await Frames(5);
    }
}
