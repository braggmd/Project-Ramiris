using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V79Health()
    {
        ReleaseAll();
        if (P.Health.IsDead) P.Health.Revive();
        if (P.ChildMode) P.DebugUi.SetChildMode(false);
        await Place(new Vector3(70f, 0.05f, 70f), 0f, 8);
        P.Condition.ClearWounds();
        P.Health.SetCurrent(P.Health.MaxHealth);
        bool pool = Mathf.IsEqualApprox(P.Health.MaxHealth, 100f)
                    && Mathf.IsEqualApprox(Constants.HealCommitAmount, 35f)
                    && Mathf.IsEqualApprox(Constants.HealCommitSeconds, 0.6f)
                    && Mathf.IsEqualApprox(LiveTuning.Get("ramiri_heal.hp"), Constants.RamiriHealHp)
                    && Mathf.IsEqualApprox(Constants.RamiriHealHp, 20f)
                    && Mathf.IsEqualApprox(LiveTuning.Get("health.hurt_enter"), 0.35f)
                    && Mathf.IsEqualApprox(LiveTuning.Get("health.down_enter"), 0.15f);
        P.Health.SetCurrent(50f);
        float held = P.Health.Current;
        await Frames(60);
        bool noRegen = Mathf.IsEqualApprox(P.Health.Current, held, 0.05f);
        Check(pool && noRegen,
            "v7.5 S4 Health stays 100 HP with no regen. The bandage is still 35 HP after 0.6 s. Ramiri heal is 20 HP",
            $"max={P.Health.MaxHealth:0} hp={P.Health.Current:0.0} ramiri={LiveTuning.Get("ramiri_heal.hp"):0}", "combat");

        P.Health.SetCurrent(100f);
        await Frames(50);
        bool fine = P.Condition.Stage == 0 && P.Condition.PostureWeight < 0.08f && P.Condition.EdgeDrain < 0.08f;
        P.Health.SetCurrent(25f);
        await Frames(40);
        bool hurt = P.Condition.Stage == 1 && P.Condition.PostureWeight > 0.45f && P.Condition.EdgeDrain < 0.15f;
        P.Health.SetCurrent(5f);
        await Frames(50);
        bool down = P.Condition.Stage == 2 && P.Condition.EdgeDrain > 0.5f && P.Condition.PostureWeight > 0.8f;
        P.Health.SetCurrent(16f);
        await Frames(3);
        bool holdDown = P.Condition.Stage == 2;
        P.Health.SetCurrent(22f);
        await Frames(3);
        bool backToHurt = P.Condition.Stage == 1;
        P.Health.SetCurrent(5f);
        await Frames(40);
        var stoopWound = P.Condition.OpenWound(P.GlobalPosition + new Vector3(0.2f, 1.4f, 0.25f));
        var upright = P.ToGlobal(stoopWound.LocalPoint);
        bool woundFollows = stoopWound?.Tear != null && stoopWound.Tear.GlobalPosition.DistanceTo(upright) > 0.08f;
        MeshInstance3D belt = null;
        foreach (var n in P.Gear.GetChildren())
            if (n is MeshInstance3D mi && mi.Mesh is CylinderMesh) belt = mi;
        bool beltFollows = belt != null && belt.GlobalTransform.Basis.Y.Dot(Vector3.Up) < 0.97f;
        P.Condition.ClearWounds();
        Check(fine && hurt && down && holdDown && backToHurt && !P.Condition.LimpAffectsSpeed && woundFollows && beltFollows,
            "v7.5 S4 Posture starts at 35% and the grey edge at 15%, with hysteresis. The limp does not change speed. Wounds and the belt follow the stoop",
            $"fine={fine} hurt={hurt} w={P.Condition.PostureWeight:0.00} edge={P.Condition.EdgeDrain:0.00} wound={woundFollows} belt={beltFollows}", "combat");

        var far = P.GlobalPosition + new Vector3(4f, 1.1f, 3f);
        var onBody = P.Condition.OpenWound(far);
        float radial = new Vector2(onBody.LocalPoint.X, onBody.LocalPoint.Z).Length();
        bool onSurface = onBody != null && Mathf.Abs(radial - Constants.CapsuleRadius) < 0.08f;
        P.Condition.ClearWounds();
        Check(onSurface && Mathf.IsEqualApprox(Constants.HealthEdgeSatMin, 0.2f),
            "v7.5 S4 A wound sits on the body surface, and the grey edge keeps about 20 percent saturation at empty",
            $"radial={radial:0.00} radius={Constants.CapsuleRadius:0.00} sat={Constants.HealthEdgeSatMin:0.00}", "combat");

        var p1 = P.GlobalPosition + new Vector3(0.3f, 1.05f, -0.1f);
        var p2 = P.GlobalPosition + new Vector3(-0.3f, 1.4f, 0.2f);
        var p3 = P.GlobalPosition + new Vector3(0f, 1.2f, 0.45f);
        P.Condition.ClearWounds();
        var w1 = P.Condition.OpenWound(p1);
        var w2 = P.Condition.OpenWound(p2);
        var w3 = P.Condition.OpenWound(p3);
        float before = P.Health.Current;
        float gained = P.ApplyRamiriHeal(p1);
        bool nearest = P.Condition.OpenCount == 2 && !P.Condition.Open.Contains(w1) && P.Condition.Open.Contains(w2) && P.Condition.Open.Contains(w3)
                       && gained > 19f && P.Health.Current > before + 19f;
        P.Condition.ClearWounds();
        w1 = P.Condition.OpenWound(p1);
        w2 = P.Condition.OpenWound(p2);
        w3 = P.Condition.OpenWound(p3);
        P.ApplyRamiriHeal(null);
        bool recent = P.Condition.OpenCount == 2 && !P.Condition.Open.Contains(w3) && P.Condition.Open.Contains(w1);
        Check(nearest && recent,
            "v7.5 S4 One ramiri heal closes the nearest wound only, or the most recent when there is no hit point. Three wounds become two",
            $"nearest={nearest} recent={recent} open={P.Condition.OpenCount} gained={gained:0.0}", "combat");

        P.Condition.ClearWounds();
        P.Health.SetCurrent(40f);
        w1 = P.Condition.OpenWound(p1);
        w2 = P.Condition.OpenWound(p2);
        w3 = P.Condition.OpenWound(p3);
        int stacks0 = P.Inventory.CountOf(Remiris.Items.ItemDatabase.FieldBandage);
        P.GiveBandages(1);
        int stacks = P.Inventory.CountOf(Remiris.Items.ItemDatabase.FieldBandage);
        float hp0 = P.Health.Current;
        await JoyButton(Godot.JoyButton.DpadUp, true);
        await JoyButton(Godot.JoyButton.DpadUp, false);
        await Frames(6);
        bool tying = P.HealCommitting && Mathf.IsEqualApprox(P.Health.Current, hp0, 0.1f) && P.Condition.OpenCount == 3;
        await Frames(40);
        bool tearsKept = P.Condition.Open.All(w => w.Tear != null && GodotObject.IsInstanceValid(w.Tear) && w.Tear.Visible && !w.Stain.Visible);
        bool bandaged = !P.HealCommitting && P.Health.Current > hp0 + 34f && P.Condition.OpenCount == 3
                        && P.Condition.Open.All(w => w.Bandaged) && P.Condition.BandageApplies >= 1
                        && tearsKept
                        && P.Inventory.CountOf(Remiris.Items.ItemDatabase.FieldBandage) == stacks - 1
                        && stacks == stacks0 + 1;
        bool wrap = P.Condition.Open.All(w => w.Wrap?.MaterialOverride is StandardMaterial3D mat
                    && mat.AlbedoColor.R > 0.85f && mat.AlbedoColor.G > 0.8f && mat.AlbedoColor.B > 0.75f && mat.AlbedoColor.R < 0.96f);
        bool outline = P.Condition.Open.Any(w => w.Rim != null && w.Rim.Visible && w.Rim.Mesh is QuadMesh card
                    && card.Size.X > 0.14f && card.Size.Y > 0.16f
                    && w.Rim.MaterialOverride is StandardMaterial3D rim && rim.AlbedoColor.R < 0.2f && rim.AlbedoColor.G < 0.15f);
        P.Health.SetCurrent(25f);
        await Frames(4);
        int puffs0 = P.Condition.BreathPuffs;
        P.Condition.DebugBeginExhale();
        await Frames(4);
        bool puff = P.Condition.LivePuffs >= 3 && P.Condition.LivePuffs <= 5 && P.Condition.BreathPuffs == puffs0 + 1;
        bool period = Mathf.Abs(BodyCondition.BreathPeriod(0.35f) - 2.5f) < 0.06f && BodyCondition.BreathPeriod(0.01f) < 1.35f && BodyCondition.BreathPeriod(0.01f) > 1.05f;
        P.Condition.ClearWounds();
        P.Health.SetCurrent(P.Health.MaxHealth);
        Check(tying && bandaged && wrap && outline && puff && period,
            "v7.5 S4 The bandage is still the slow full route: 0.6 s, then 35 HP, bleeding stops, tears stay, wound count unchanged",
            $"tying={tying} bandaged={bandaged} outline={outline} hp={P.Health.Current:0.0} open={P.Condition.OpenCount} stacks={stacks}", "combat");

        Remiris.Tuning.LiveTuning.Reset("health.breath_peak");
        Remiris.Tuning.LiveTuning.Reset("health.breath_end");
        P.Condition.ClearWounds();
        P.Health.SetCurrent(25f);
        await Frames(2);
        P.Condition.DebugBeginExhale();
        bool breath25 = P.Condition.LastPuffCount == 3
                        && Mathf.Abs(P.Condition.LastPuffPeak - 0.42f) < 0.021f
                        && P.Condition.LastPuffEnd >= 0.31f
                        && P.Condition.LastPuffRise >= 0.11f
                        && P.Condition.LastPuffHeight > Constants.CapsuleHeight
                        && P.Condition.LastPuffForward > Constants.CapsuleRadius
                        && P.Condition.LastPuffGap >= 0.04f
                        && Mathf.IsEqualApprox(Constants.HealthBreathLift, 0.30f)
                        && Mathf.IsEqualApprox(Constants.HealthBreathRiseCap, 0.30f);
        P.Health.SetCurrent(15f);
        P.Condition.DebugBeginExhale();
        bool breath15 = Mathf.Abs(P.Condition.LastPuffPeak - 0.45f) < 0.021f && P.Condition.LastPuffCount == 3;
        P.Health.SetCurrent(1f);
        P.Condition.DebugBeginExhale();
        bool breath1 = Mathf.Abs(P.Condition.LastPuffPeak - 0.45f) < 0.021f && P.Condition.LastPuffCount == 3;
        P.Condition.ClearWounds();
        P.Health.SetCurrent(40f);
        var closed = P.Condition.OpenWound(P.GlobalPosition + new Vector3(0.28f, 1.05f, 0.2f));
        var spare = P.Condition.OpenWound(P.GlobalPosition + new Vector3(-0.32f, 1.1f, -0.1f));
        P.ApplyRamiriHeal(P.GlobalPosition + new Vector3(0.28f, 1.05f, 0.2f));
        bool closing = P.Condition.FadingCount == 1 && P.Condition.Open.Contains(spare) && !P.Condition.Open.Contains(closed);
        await Frames(36);
        bool bare = P.Condition.FadingCount == 0 && P.Condition.Open.Contains(spare) && spare.Tear != null && spare.Tear.Visible;
        Check(breath25 && breath15 && breath1 && closing && bare,
            "v7.5 S4 Breath rises in front of the face as three soft sprites, and a ramiri heal leaves bare coat",
            $"p25={breath25} peak={P.Condition.LastPuffPeak:0.00} h={P.Condition.LastPuffHeight:0.00} fwd={P.Condition.LastPuffForward:0.00} gap={P.Condition.LastPuffGap:0.00} p15={breath15} p1={breath1} fade={closing}/{bare}", "combat");
    }
}
