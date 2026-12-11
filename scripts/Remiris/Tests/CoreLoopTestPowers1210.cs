using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Oriid's 12/10 playtest, powers lane: dual recharge, twin-cast follow, friendly fire, fat shots, Thrum, lance,
/// air-jump gate, teleport wall bounce. Tag: powers1210.</summary>
public partial class CoreLoopTest
{
    async Task Powers1210Tests()
    {
        var c = P.Caster;
        bool unlimited = DebugSettings.UnlimitedPowers;
        DebugSettings.UnlimitedPowers = true;
        int aimWas = CombatAssists.PowerAim;
        CombatAssists.PowerAim = 0;
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand); P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        var origin = new Vector3(60f, 0.05f, 60f);

        // ---- 1. a dual fires: the held hand stays up, shows empty for about a second, then recharges from 0 and casts on release
        await AimFrom(origin, origin + new Vector3(0f, 0.3f, -8f));
        c.AbortCast();
        c.SetHands(Polarity.Thermal, Polarity.Kinetic);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(40);
        int duals = c.DualCasts;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
        bool fired = c.DualCasts == duals + 1;
        bool heldUp = c.IsChargingHand(Hand.Left) && c.ChargeSecondsOf(Hand.Left) < 0.01f && !c.IsChargingHand(Hand.Right);
        await Frames(Mathf.CeilToInt(Constants.DualRechargeDelay * 60f) + 40);
        float refill = c.ChargeSecondsOf(Hand.Left);
        int casts = c.CastsFired;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        bool castOnRelease = c.CastsFired == casts + 1;
        Check(fired && heldUp && refill > 0.3f && castOnRelease,
            "Playtest 12/10: after a dual, only the released hand's circle goes off. The held hand stays up, waits about a second, recharges from 0, and casts when let go",
            $"fired={fired} heldUp={heldUp} refill={refill:0.00} castOnRelease={castOnRelease} name={c.LastComboName} msg={c.LastMessage} note={c.LastCastNote}", "powers1210");

        // ---- 2. twin-cast follows a new power picked for either hand
        c.AbortCast(); ReleaseAll(); await Frames(2);
        c.SetHands(Polarity.Aqua, Polarity.Gravitational);
        c.TogglePowerDual(Hand.Right);
        bool twinDraw = c.PowerDualActive && c.CastPower(Hand.Left) == Polarity.Gravitational && c.CastPower(Hand.Right) == Polarity.Gravitational;
        c.Assign(Polarity.Thermal, Hand.Left, true);
        bool follows = c.PowerDualActive && c.CastPower(Hand.Left) == Polarity.Thermal && c.CastPower(Hand.Right) == Polarity.Thermal;
        c.EndPowerDual();
        Check(twinDraw && follows, "Playtest 12/10: while dual-wielding a power, picking a new power for a hand changes what both hands cast",
            $"draw={twinDraw} follows={follows} L={c.CastPower(Hand.Left)} R={c.CastPower(Hand.Right)}", "powers1210");

        // ---- 3. friendly fire: a Volt arc at an ally hurts and stuns them; switched off it does not
        var ally = MakeDummy("FFAlly", origin + new Vector3(0f, 0f, -6f), 70f);
        ally.AddToGroup("ally");
        ally.Freeze = true;
        await Frames(3);
        c.SetHands(Polarity.Electrostatic, Polarity.Electrostatic);
        await AimFrom(origin, ally.GlobalPosition + Vector3.Up * 1.1f);
        float hp0 = ally.Health.Current;
        Input.ActionPress(InputActions.HandRight); await Frames(30); Input.ActionRelease(InputActions.HandRight); await Frames(20);
        var allyHost = StatusHost.FindOn(ally);
        bool hurt = ally.Health.Current < hp0 - 0.5f && allyHost.Has(StatusIds.Stunned);
        FriendlyFire.On = false;
        allyHost.Remove(StatusIds.Stunned);
        float hp1 = ally.Health.Current;
        Input.ActionPress(InputActions.HandRight); await Frames(30); Input.ActionRelease(InputActions.HandRight); await Frames(20);
        bool spared = Mathf.IsEqualApprox(ally.Health.Current, hp1, 0.05f);
        FriendlyFire.On = true;
        ally.QueueFree();
        Check(hurt && spared, "Playtest 12/10: powers hurt and stun allies (friendly fire), and the switch turns that off",
            $"hp {hp0:0.0}->{hp1:0.0}->{ally.Health.Current:0.0} stunned={hurt} spared={spared}", "powers1210");

        // ---- 4. a shard aimed just past a foe's chest still lands (shots have thickness)
        var foe = MakeDummy("FatFoe", origin + new Vector3(0f, 0f, -7f), 70f);
        foe.Freeze = true;
        await Frames(3);
        c.SetHands(Polarity.Kinetic, Polarity.Kinetic);
        int aimShard = CombatAssists.PowerAim; CombatAssists.PowerAim = 0;   // no assist bend: the ball itself must catch the chest
        await AimFrom(origin, foe.GlobalPosition + new Vector3(0.5f, 1.375f, 0f));
        float fhp = foe.Health.Current;
        int fat0 = c.FatShotHits;
        Input.ActionPress(InputActions.HandRight); await Frames(30); Input.ActionRelease(InputActions.HandRight); await Frames(10); CombatAssists.PowerAim = aimShard;
        // the ray itself: a line passing 0.45 m beside the chest (outside the body) is still caught by the ball; 0.9 m beside is a miss
        var chest = Remiris.Field.LockOn.AimPoint(foe);
        var eye = chest + new Vector3(0f, 0.2f, 7f);
        var near = c.FatShotProbe(eye, chest + new Vector3(0.64f, 0f, -3f));
        var wide = c.FatShotProbe(eye, chest + new Vector3(0.9f, 0f, -3f) + new Vector3(0.9f, 0f, 0f));
        bool fat = foe.Health.Current < fhp && near == foe && wide != foe;
        Check(fat, "Playtest 12/10: an ice shard aimed a hand's width past a foe's chest still hits (shots are a ball, not a thin ray)",
            $"near={near?.Name} wide={wide?.Name} fatHits+{c.FatShotHits - fat0} hp {fhp:0.0}->{foe.Health.Current:0.0} eye={c.LastEye} end={c.LastEyeHit} chest={Remiris.Field.LockOn.AimPoint(foe)} name={c.LastComboName} tgt={c.LastTarget?.Name}", "powers1210");

        // ---- 5. the charged Dawnlight beam is a lance: it runs through a second body on the line
        var back = MakeDummy("LanceBack", origin + new Vector3(0f, 0f, -10f), 70f);
        back.Freeze = true;
        await Frames(3);
        c.SetHands(Polarity.Luminous, Polarity.Luminous);
        await AimFrom(origin, foe.GlobalPosition + Vector3.Up * 1.1f);
        float bhp = back.Health.Current;
        Input.ActionPress(InputActions.HandRight); await Frames(110); Input.ActionRelease(InputActions.HandRight); await Frames(6);
        bool lance = c.LastComboName == "Charged beam" && c.LastLancePierced >= 1 && back.Health.Current < bhp;
        Check(lance, "Playtest 12/10: the one-hand charged Dawnlight beam is a lance that runs through the body behind the first",
            $"name={c.LastComboName} pierced={c.LastLancePierced} back {bhp:0.0}->{back.Health.Current:0.0}", "powers1210");

        // ---- 6. a strong Thrum cast throws a repulsion cone at living bodies
        c.SetHands(Polarity.Resonant, Polarity.Resonant);
        foe.GlobalPosition = origin + new Vector3(0f, 0f, -3.5f); back.GlobalPosition = origin + new Vector3(0.6f, 0f, -5.5f);
        await Frames(2);
        foe.Freeze = false; back.Freeze = false;
        await AimFrom(origin, foe.GlobalPosition + Vector3.Up * 1.1f);
        int waves = c.ThrumWaves;
        var backAt = back.GlobalPosition;
        Input.ActionPress(InputActions.HandRight); await Frames(100); Input.ActionRelease(InputActions.HandRight); await Frames(20);
        bool wave = c.ThrumWaves == waves + 1 && c.LastWaveThrown >= 1 && back.GlobalPosition.DistanceTo(backAt) > 0.1f;
        string waveDbg = $"foe={foe.GlobalPosition} back={back.GlobalPosition} last={c.LastTarget?.Name}";
        foe.QueueFree(); back.QueueFree();
        Check(wave, "Playtest 12/10: a strong Thrum cast throws a cone of gravitational repulsion that shoves the living bodies in front",
            $"waves+{c.ThrumWaves - waves} thrown={c.LastWaveThrown} back moved {back.GlobalPosition.DistanceTo(backAt):0.00} m {waveDbg}", "powers1210");

        // ---- 7. the air jump needs Thrum (Oriid card 12/11) and shows the push under the feet
        bool gating = Remiris.Story.Labyrinths.Gating;
        await Place(origin, 0f, 6);
        Remiris.Story.Labyrinths.Gating = true;
        bool sealedThrum = !Remiris.Story.Labyrinths.Holds(Polarity.Resonant);
        int dj0 = P.Movement.DoubleJumps;
        await Tap(InputActions.Jump); await Frames(12); await Tap(InputActions.Jump); await Frames(30);
        bool blocked = P.Movement.DoubleJumps == dj0;
        Remiris.Story.Labyrinths.Gating = false;
        await Place(origin, 0f, 6);
        int pulses = P.AirJumpPulses;
        await Tap(InputActions.Jump); await Frames(12); await Tap(InputActions.Jump); await Frames(30);
        bool allowed = P.Movement.DoubleJumps == dj0 + 1 && P.AirJumpPulses == pulses + 1;
        Remiris.Story.Labyrinths.Gating = gating;
        Check((!sealedThrum || blocked) && allowed, "Oriid card 12/11: the air double jump needs Thrum, and it pushes gravity down out of the feet",
            $"sealed={sealedThrum} blocked={blocked} allowed={allowed} pulses+{P.AirJumpPulses - pulses}", "powers1210");

        // ---- 8. a teleport aimed up a wall bounces off it; straight in still stops on the near side
        await Place(origin, 0f, 6);
        var wall = new StaticBody3D { Name = "BounceWall" };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(8f, 8f, 0.4f) } });
        _main.AddChild(wall);
        wall.GlobalPosition = origin + new Vector3(0f, 4f, -5f);
        await Frames(3);
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        P.AimAt(origin + new Vector3(0f, 6.5f, -5f));
        await Frames(2);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(110);
        bool bounced = c.AimBounced && c.AimPathPoints.Count == 3;
        int b0 = c.TeleportBounces;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(14);
        bool went = c.TeleportBounces == b0 + 1 && c.LastComboName == "Aimed teleport" && c.LastTeleportTo.Z > wall.GlobalPosition.Z + 0.2f;
        Input.ActionRelease(InputActions.HandLeft);
        c.EndHover();
        await Place(origin, 0f, 6);
        P.AimAt(origin + new Vector3(0f, 1.2f, -5f));
        await Frames(2);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(110);
        bool straight = !c.AimBounced;
        Input.ActionRelease(InputActions.HandRight); await Frames(14); Input.ActionRelease(InputActions.HandLeft);
        c.EndHover();
        wall.QueueFree();
        Check(bounced && went && straight, "Playtest 12/10: a Dawnlight teleport aimed up a wall reflects off it (with a path line) and lands on the near side; straight into the wall does not bounce",
            $"bounced={bounced} path={c.AimPathPoints.Count} went={went} to={c.LastTeleportTo} straight={straight}", "powers1210");

        c.AbortCast(); ReleaseAll();
        CombatAssists.PowerAim = aimWas;
        DebugSettings.UnlimitedPowers = unlimited;
        await Frames(2);
    }
}
