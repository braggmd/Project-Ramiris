using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Combat;
using Remiris.Feedback;
using Remiris.Items;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Combat feel polish: contact stop per weapon and weave, heat and level colours on weaves, rumble,
/// the finisher punch-in. Tag: juice.</summary>
public partial class CoreLoopTest
{
    async Task JuiceTests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 8);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.Health.GodMode = true;

        // ---- the tables
        bool frames = CombatJuice.ContactFrames(WeaponClass.Jab, false, false, null) == 1 && CombatJuice.ContactFrames(WeaponClass.Blunt, true, false, null) == 4
            && CombatJuice.ContactFrames(WeaponClass.Slash, false, true, null) == Constants.JuiceFinisherFrames
            && CombatJuice.ContactFrames(WeaponClass.Slash, false, false, Polarity.Kinetic) == 4;
        var cool = CombatJuice.FireTint(CombatJuice.WeaveTemp(0f)); var hot = CombatJuice.FireTint(CombatJuice.WeaveTemp(1f));
        var v0 = CombatJuice.VoltTint(CombatJuice.WeaveLevel(0f)); var v1 = CombatJuice.VoltTint(CombatJuice.WeaveLevel(1f));
        bool tints = hot.B > cool.B + 0.3f && hot.G > cool.G && v1 != v0;
        CombatJuice.Tint = (p, x) => p == Polarity.Thermal ? Colors.Magenta : null;
        bool hook = CombatJuice.FireTint(1f) == Colors.Magenta && CombatJuice.VoltTint(1.7f) != Colors.Magenta;
        CombatJuice.Tint = null;
        Check(frames && tints && hook, "juice Contact stop per weapon (jab 1, blunt heavy 4, finisher 5, a Hoarfrost weave +2); fire weaves run red to white-hot, Volt pale to bright; the elements thread's tints plug in",
            $"frames={frames} cool={cool} hot={hot} v0={v0} v1={v1} hook={hook}", "juice");

        // ---- live: a swing lands with its stop and rumble; a Volt weave arcs and stutters; the finisher punches in
        EquipLeft(ItemDatabase.StreetCleaver);
        var foe = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + (-P.GlobalBasis.Z with { Y = 0f }).Normalized() * 1.4f, Mathf.Pi);
        await Frames(3);
        foe.Health.MaxHealth = 9000f; foe.Health.Heal(9000f); foe.Freeze_(true);
        int r0 = CombatJuice.Rumbles, a0 = CombatJuice.Arcs, s0 = CombatJuice.Stutters, f0 = P.Cam.FinisherPunches;
        P.Combat.TryAttack();
        await WaitPhase(CombatPhase.Recover, 60);
        bool stop = CombatJuice.LastStop > 0f && CombatJuice.Rumbles > r0;
        await Frames(2);
        P.Combat.TryAttack(); await Frames(3);
        bool wq = P.Combat.QueueWeave(Polarity.Electrostatic);
        await WaitPhase(CombatPhase.Idle, 200);
        bool arc = CombatJuice.Arcs > a0 && CombatJuice.Stutters > s0;
        // swing the string out to its finisher
        float punch = 0f;
        for (int i = 0; i < 8 && P.Cam.FinisherPunches == f0; i++)
        {
            P.Combat.TryAttack();
            for (int k = 0; k < 40 && P.Cam.FinisherPunches == f0; k++) await Frame();
            punch = Mathf.Max(punch, P.Cam.FovPunch);
            await Frames(2);
        }
        for (int k = 0; k < 6; k++) { punch = Mathf.Max(punch, P.Cam.FovPunch); await Frame(); }
        bool fin = P.Cam.FinisherPunches > f0 && punch > 0f && CombatJuice.LastRumble is "finisher" or "break" or "weave";
        Check(stop && wq && arc && fin, "juice A hit holds and rumbles; a Volt weave throws an arc and stutters; the finisher punches the view in without turning the camera",
            $"stop={CombatJuice.LastStop:0.000} rumbles={CombatJuice.Rumbles - r0} weave={wq} arcs={CombatJuice.Arcs - a0} stutters={CombatJuice.Stutters - s0} punches={P.Cam.FinisherPunches - f0} fov={punch:0.0} last={CombatJuice.LastRumble}", "juice");
        // ---- pw_two (achievement.veiled_edge): a second Embodiment held while the first still runs
        Remiris.Core.StoryFlags.Clear("achievement.veiled_edge");
        P.Energy.Restore(100f);
        bool on = P.Embodied.TryActivate(P.Energy, Polarity.Thermal) && P.Embodied.SwapTo(Polarity.Electrostatic, 0.7f);
        bool two = on && P.Embodied.Overlapping && Remiris.Core.StoryFlags.Has("achievement.veiled_edge");
        P.Embodied.Deactivate();
        Check(two, "juice Two Embodiments held at once (a two-handed swap's overlap) sets achievement.veiled_edge",
            $"on={on} overlap={P.Embodied.Overlapping} flag={Remiris.Core.StoryFlags.Has("achievement.veiled_edge")}", "juice");

        // ---- the elements thread's glue: weave colours are the world's own ramps; a Flame arc does half on a wet foe
        bool same = CombatJuice.FireTint(1.2f) == Stimuli.FireTint(1.2f) && CombatJuice.VoltTint(1.4f) == Stimuli.VoltTint(1.4f);
        float maxHit = 0f;
        foe.Health.OnDamaged += (amt, src) => { if (src == P && P.Combat.CurrentWeave == Polarity.Thermal) maxHit = Mathf.Max(maxHit, amt); };
        async Task<float> FlameArc(bool wet)
        {
            await WaitPhase(CombatPhase.Idle, 200); await Frames(40);
            foe.Host.ClearAll(); if (wet) foe.Host.SetTimed(StatusIds.Wet, 1, 30f);
            foe.Health.SetCurrent(foe.Health.MaxHealth); maxHit = 0f;
            P.Combat.TryAttack(); await Frames(3);
            P.Combat.QueueWeave(Polarity.Thermal);
            await WaitPhase(CombatPhase.Idle, 200);
            return maxHit;
        }
        float dryArc = await FlameArc(false), wetArc = await FlameArc(true);
        Check(same && dryArc > 0f && wetArc < dryArc * 0.75f, "juice Weave colours use the world's fire and Volt ramps; a Flame arc does half on a wet foe",
            $"same={same} dry={dryArc:0.0} wet={wetArc:0.0}", "juice");
        foe.QueueFree();
        await Frames(3);
        P.Health.GodMode = false;
    }
}
