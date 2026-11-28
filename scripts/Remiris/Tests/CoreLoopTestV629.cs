using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Tests;

/// <summary>v6.2.9 LightstepDash — ground-only dash; Radiant Step unchanged.</summary>
public partial class CoreLoopTest
{
    async Task V629LightstepDashTests()
    {
        LiveTuning.ResetToDefaults("reset");
        DebugSettings.UnlimitedPowers = true;
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        await Frames(1);

        Check(Mathf.IsEqualApprox(LiveTuning.DefaultOf("lightstep.dash_min"), Constants.TeleportMin)
              && Mathf.IsEqualApprox(LiveTuning.DefaultOf("lightstep.dash_max"), Constants.RadiantRange)
              && Mathf.IsEqualApprox(LiveTuning.LightstepDashMin, Constants.TeleportMin)
              && Mathf.IsEqualApprox(LiveTuning.LightstepDashMax, Constants.RadiantRange)
              && Mathf.IsEqualApprox(LiveTuning.DefaultOf("cast.flash_step_max"), Constants.FlashStepMax)
              && Mathf.IsEqualApprox(LiveTuning.Get("cast.flash_step_max", -1f), Constants.FlashStepMax),
            "v6.2.9 T0 lightstep.dash_min/max stay TeleportMin / RadiantRange. v7.1 Flash Step travel is capped by cast.flash_step_max (default 5 m), which is not a teleport cap",
            $"min={LiveTuning.LightstepDashMin} max={LiveTuning.LightstepDashMax} flash={LiveTuning.Get("cast.flash_step_max", -1f)}", "debug");
        // Geometry checks below need a longer dash than the 5 m cap. They raise that cap, then a later check puts it back.
        LiveTuning.Set("cast.flash_step_max", 40f, "menu");

        var c = P.Caster;

        // T1 — dash along move input (view basis = identity → stick +X = world +X)
        await Place(new Vector3(0f, 0.05f, 0f), 0f, 8);
        c.ViewBasis = () => Basis.Identity;
        c.MoveStick = () => new Vector2(1f, 0f);
        var from = P.GlobalPosition;
        await FireLightstep(hold: 55);
        var delta = c.LastTeleportTo - from;
        bool alongX = Mathf.Abs(delta.X) > 3f && Mathf.Abs(delta.Z) < 1.5f && c.LastLightstepDir.Dot(Vector3.Right) > 0.9f
                      && c.LastComboName == "Flash Step";
        Check(alongX, "v6.2.9 T1 Lightstep dash follows move stick direction (relative to view)",
            $"name={c.LastComboName} from={from} to={c.LastTeleportTo} dir={c.LastLightstepDir} dist={c.LastLightstepDistance:0.0}", "powers");

        // T2 — no input → facing direction (-Z at yaw 0)
        // Origin facing -Z stops at about 2.25 m (plaza geometry, "stopped by wall"). Face +X, which is open.
        await Place(new Vector3(0f, 0.05f, 0f), -Mathf.Pi / 2f, 6);
        c.MoveStick = () => Vector2.Zero;
        c.ViewBasis = () => P.GlobalBasis;
        from = P.GlobalPosition;
        await FireLightstep(hold: 55);
        delta = c.LastTeleportTo - from;
        bool alongFace = delta.X > 3f && Mathf.Abs(delta.Z) < 1.5f && c.LastComboName == "Flash Step";
        Check(alongFace, "v6.2.9 T2 no move input → dash along facing",
            $"name={c.LastComboName} from={from} to={c.LastTeleportTo} dir={c.LastLightstepDir} msg={P.LastMessage}", "powers");

        // T3 — no height gain on flat ground (pin distance so we stay on the 40 m room floor)
        await Place(new Vector3(0f, 0.05f, 0f), -Mathf.Pi / 2f, 6);
        c.MoveStick = () => new Vector2(1f, 0f);
        LiveTuning.Set("lightstep.dash_min", 8f, "menu");
        LiveTuning.Set("lightstep.dash_max", 8f, "menu");
        from = P.GlobalPosition;
        await FireLightstep(hold: 55);
        bool flat = Mathf.Abs(c.LastTeleportTo.Y - from.Y) < 0.25f && !c.LastLightstepAirborne
                    && c.LastLightstepDistance > 5f;
        Check(flat, "v6.2.9 T3 Lightstep dash has no height gain on flat ground",
            $"y {from.Y:0.00}->{c.LastTeleportTo.Y:0.00} airborne={c.LastLightstepAirborne} dist={c.LastLightstepDistance:0.0}", "powers");
        LiveTuning.Reset("lightstep.dash_min"); LiveTuning.Reset("lightstep.dash_max");

        // T4 — stops before a wall (light hold, not Radiant)
        await Place(new Vector3(0f, 0.05f, 0f), 0f, 6);
        var wall = MakeBox(new Vector3(0f, 1.5f, -6f), new Vector3(4f, 3f, 0.5f));
        await Frames(6);
        c.MoveStick = () => new Vector2(0f, -1f);
        from = P.GlobalPosition;
        await FireLightstep(hold: 55);
        bool stopped = c.LastComboName == "Flash Step"
                       && c.LastTeleportTo.Z > -6f + 0.3f
                       && c.LastLightstepDistance < 8f;
        Check(stopped, "v6.2.9 T4 Lightstep dash stops before a wall",
            $"name={c.LastComboName} from={from.Z:0.0} to={c.LastTeleportTo.Z:0.0} dist={c.LastLightstepDistance:0.0}", "powers");
        wall.QueueFree(); await Frames(2);

        // T5 — carries over a ledge (raised platform so RayFloor 6 m look-down misses main floor)
        const float platTop = 8f;
        var plat = MakeBox(new Vector3(0f, platTop - 0.5f, 2f), new Vector3(6f, 1f, 8f)); // top y=8, z -2..+6
        await Frames(6);
        P.Movement.Teleport(new Vector3(0f, platTop + 0.05f, 0f), 0f); await Frames(8);
        c.MoveStick = () => new Vector2(0f, -1f);
        LiveTuning.Set("lightstep.dash_min", 12f, "menu");
        LiveTuning.Set("lightstep.dash_max", 12f, "menu");
        from = P.GlobalPosition;
        await FireLightstep(hold: 55);
        // DualRelease settles ~70 frames; by then the player has fallen onto the main floor.
        // Assert dash telemetry: over-ledge flag, dest past the platform edge at height, and forward carry.
        bool ledge = c.LastComboName == "Flash Step" && c.LastLightstepAirborne
                     && c.LastTeleportTo.Z < -2f
                     && Mathf.Abs(c.LastTeleportTo.Y - platTop) < 0.2f
                     && c.LastLightstepDistance > 10f
                     && c.LastLightstepDir.Dot(Vector3.Forward) > 0.9f; // Forward = (0,0,-1)
        Check(ledge, "v6.2.9 T5 Lightstep carries over a ledge; player airborne with forward momentum",
            $"name={c.LastComboName} airborneFlag={c.LastLightstepAirborne} to={c.LastTeleportTo} dir={c.LastLightstepDir} dist={c.LastLightstepDistance:0.0} (settled pos={P.GlobalPosition} state={P.Movement.State})", "powers");
        plat.QueueFree();
        LiveTuning.Reset("lightstep.dash_min"); LiveTuning.Reset("lightstep.dash_max");
        await Frames(2);

        // T6 — distance scales with charge / keys (still light syncs)
        await Place(new Vector3(0f, 0.05f, 0f), -Mathf.Pi / 2f, 6);
        c.MoveStick = () => new Vector2(1f, 0f);
        LiveTuning.Set("lightstep.dash_min", 5f, "menu");
        LiveTuning.Set("lightstep.dash_max", 20f, "menu");
        await FireLightstep(hold: 14);
        float dTap = c.LastLightstepDistance;
        string nTap = c.LastComboName;
        await Place(new Vector3(0f, 0.05f, 0f), 0f, 6);
        await FireLightstep(hold: 80);
        float dFull = c.LastLightstepDistance;
        string nFull = c.LastComboName;
        bool scaled = nTap == "Flash Step" && nFull == "Flash Step" && dTap < dFull - 2f && dTap > 3f && dFull > 15f;
        Check(scaled, "v6.2.9 T6 dash distance scales with charge using lightstep.dash_min/max",
            $"tap={dTap:0.0} ({nTap}) full={dFull:0.0} ({nFull}) keys 5..20", "powers");
        LiveTuning.ResetToDefaults("reset");

        await Place(new Vector3(0f, 0.05f, 0f), -Mathf.Pi / 2f, 6);
        c.ViewBasis = () => Basis.Identity;
        c.MoveStick = () => new Vector2(1f, 0f);
        from = P.GlobalPosition;
        await FireLightstep(hold: 80);
        bool openFive = c.LastComboName == "Flash Step"
                        && c.LastLightstepDistance <= Constants.FlashStepMax + 0.25f
                        && c.LastLightstepDistance >= Constants.FlashStepMax - 0.45f
                        && Mathf.IsEqualApprox(LiveTuning.RadiantRange, Constants.RadiantRange);
        Check(openFive, "v7.1 An unobstructed Flash Step travels about 5 m. Aimed teleport range is unchanged",
            $"dist={c.LastLightstepDistance:0.00} cap={LiveTuning.Get("cast.flash_step_max", -1f)} radiant={LiveTuning.RadiantRange}", "powers");

        await Place(new Vector3(0f, 0.05f, 0f), -Mathf.Pi / 2f, 6);
        var nearWall = MakeBox(new Vector3(2.6f, 1.5f, 0f), new Vector3(0.4f, 3f, 6f));
        await Frames(6);
        c.ViewBasis = () => Basis.Identity;
        c.MoveStick = () => new Vector2(1f, 0f);
        from = P.GlobalPosition;
        await FireLightstep(hold: 80);
        bool wallShort = c.LastComboName == "Flash Step"
                         && c.LastTeleportTo.X < 2.4f
                         && c.LastLightstepDistance < Constants.FlashStepMax - 0.8f
                         && c.LastLightstepDistance > 0.4f;
        nearWall.QueueFree();
        await Frames(2);
        Check(wallShort, "v7.1 A wall inside the 5 m cap stops Flash Step short of that wall",
            $"to={c.LastTeleportTo} dist={c.LastLightstepDistance:0.00} from={from}", "powers");

        // T7 — Radiant Step stays aimed teleport (heavy Dawnlight held; ignores stick)
        await Place(new Vector3(0f, 0.05f, 40f), 0f, 6);
        c.MoveStick = () => new Vector2(1f, 0f); // stick would dash +X if Lightstep
        P.AimAt(new Vector3(-12f, 0.5f, 30f)); await Frames(2);
        from = P.GlobalPosition;
        var x = await DualRelease(Polarity.Luminous, Polarity.Electrostatic, Hand.Right, hold: 110);
        bool radiant = x.name == "Aimed teleport" && !c.LastLightstepAirborne
                       && Flat(c.LastTeleportTo - from).Length() > 3f
                       && c.LastTeleportTo.X < from.X - 2f
                       && GameTitle.Build.StartsWith("WS0+") && GameTitle.Build.Length == 11;
        Check(radiant, "v6.2.9 T7 aimed teleport stays aimed (ignores stick dash); version v7.2",
            $"name={x.name} from={from} to={c.LastTeleportTo} stickWouldBe+X airborne={c.LastLightstepAirborne} build={GameTitle.Build}", "powers");

        // restore stick / view hooks
        c.MoveStick = () => Input.GetVector(InputActions.MoveLeft, InputActions.MoveRight, InputActions.MoveForward, InputActions.MoveBack);
        c.ViewBasis = () => P.Cam?.Camera != null ? P.Cam.Camera.GlobalBasis : P.GlobalBasis;
        LiveTuning.ResetToDefaults("reset");
        await Frames(1);
    }

    async Task FireLightstep(int hold)
    {
        // L=Dawnlight, R=Volt, release Right → Dawnlight held → Flash Step while the pooled seconds stay at or under 3.
        await DualRelease(Polarity.Luminous, Polarity.Electrostatic, Hand.Right, hold: hold);
        await Frames(4);
    }

    StaticBody3D MakeBox(Vector3 center, Vector3 size)
    {
        var b = new StaticBody3D { Position = center };
        b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        b.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size } });
        // attach under the active scene root so physics sees it with the player
        P.GetTree().CurrentScene?.AddChild(b);
        if (b.GetParent() == null) AddChild(b);
        return b;
    }
}
