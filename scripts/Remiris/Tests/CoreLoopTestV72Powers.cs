using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V72PowerRestore()
    {
        var c = P.Caster;
        bool wasUnlimited = DebugSettings.UnlimitedPowers;
        DebugSettings.UnlimitedPowers = true;
        c.AbortCast();
        ReleaseAll();
        await Frames(2);

        bool dawn = CastMap.For(Polarity.Luminous, CastMap.Slot.SingleLight) == CastMap.Effect.DawnlightBeam
                    && CastMap.For(Polarity.Luminous, CastMap.Slot.SingleHeavy) == CastMap.Effect.DawnlightChargedBeam
                    && CastMap.For(Polarity.Luminous, CastMap.Slot.DualLight) == CastMap.Effect.FlashStep
                    && CastMap.For(Polarity.Luminous, CastMap.Slot.DualHeavy) == CastMap.Effect.AimedTeleport;
        bool pyreMap = CastMap.For(Polarity.Thermal, CastMap.Slot.SingleLight) == CastMap.Effect.PyreFireball
                       && CastMap.For(Polarity.Thermal, CastMap.Slot.SingleHeavy) == CastMap.Effect.PyreFireball
                       && CastMap.For(Polarity.Thermal, CastMap.Slot.DualLight) == CastMap.Effect.PyreBurst
                       && CastMap.For(Polarity.Thermal, CastMap.Slot.DualHeavy) == CastMap.Effect.PyreMassive;
        bool drawMap = CastMap.For(Polarity.Gravitational, CastMap.Slot.SingleLight) == CastMap.Effect.DrawPull
                       && CastMap.For(Polarity.Gravitational, CastMap.Slot.SingleHeavy) == CastMap.Effect.DrawLift
                       && CastMap.For(Polarity.Gravitational, CastMap.Slot.DualLight) == CastMap.Effect.DrawField
                       && CastMap.For(Polarity.Gravitational, CastMap.Slot.DualHeavy) == CastMap.Effect.DrawHeavyLift;
        bool aquaPending = CastMap.For(Polarity.Aqua, CastMap.Slot.SingleLight) == CastMap.Effect.ExistingSolo
                           && CastMap.For(Polarity.Aqua, CastMap.Slot.SingleHeavy) == CastMap.Effect.ExistingSolo
                           && CastMap.For(Polarity.Aqua, CastMap.Slot.DualLight) == CastMap.Effect.AquaHeal
                           && CastMap.For(Polarity.Aqua, CastMap.Slot.DualHeavy) == CastMap.Effect.AquaWall;
        bool othersPending = CastMap.For(Polarity.Kinetic, CastMap.Slot.DualLight) == CastMap.Effect.FrostBurst
                             && CastMap.For(Polarity.Kinetic, CastMap.Slot.DualHeavy) == CastMap.Effect.DeepFreeze
                             && CastMap.For(Polarity.Electrostatic, CastMap.Slot.DualLight) == CastMap.Effect.VoltArc
                             && CastMap.For(Polarity.Electrostatic, CastMap.Slot.DualHeavy) == CastMap.Effect.VoltSurge
                             && CastMap.For(Polarity.Resonant, CastMap.Slot.DualLight) == CastMap.Effect.ThrumPulse
                             && CastMap.For(Polarity.Resonant, CastMap.Slot.DualHeavy) == CastMap.Effect.ThrumShock;
        bool costs = Constants.ChargeCostSingleLight == 2 && Constants.ChargeCostSingleHeavy == 3 && Constants.ChargeCostDualLight == 4
                     && Constants.ChargeCostDualHeavyMin == 6 && Constants.ChargeCostDualHeavyMax == 10;
        Check(dawn && pyreMap && drawMap && aquaPending && othersPending && costs,
            "v7.4 Dawnlight's four casts stay. Pyre single is the fireball. Dual light is the heat wave and a full dual heavy is the mininuke. Draw has four own slots. Aqua light is the close heal and dual heavy is the water wall. Hoarfrost, Volt, and Thrum duals stay. Charge costs stay 2, 3, 4, and 6 to 10",
            $"dawn={dawn} pyre={pyreMap} draw={drawMap} aqua={aquaPending} others={othersPending} costs={costs}", "powers");

        var origin = new Vector3(0f, 0.4f, -50f);
        var burner = MakeDummy("PyreBurner", origin, 60f);
        var inside = MakeProp("PyreInside", origin + new Vector3(3.2f, 0f, 0f), 8f, MaterialKind.Timber);
        var outside = MakeProp("PyreOutside", origin + new Vector3(14f, 0f, 0f), 8f, MaterialKind.Timber);
        var stone = MakeProp("PyreStone", origin + new Vector3(-3f, 0f, 0f), 8f, MaterialKind.Stone);
        await Frames(3);
        var burnHost = StatusHost.FindOn(burner);
        await AimFrom(new Vector3(0f, 0.05f, -58f), burner.GlobalPosition + Vector3.Up * 0.9f);
        c.SetHands(Polarity.Thermal, Polarity.Thermal);
        P.Energy.DebugRefill();
        float hp0 = burner.Health.Current;
        await Cast(6);
        float soloDrop = hp0 - burner.Health.Current;
        bool solo = c.LastTarget == burner && soloDrop > 1f && Mathf.IsEqualApprox(soloDrop, c.LastImpactDamage, 0.05f)
                    && burnHost.Has(StatusIds.Heated) && !burnHost.Has(StatusIds.Burn) && burnHost.BurnTicks == 0;
        float afterSolo = burner.Health.Current;
        await Frames(70);
        bool noTick = Mathf.IsEqualApprox(burner.Health.Current, afterSolo, 0.05f) && burnHost.BurnTicks == 0 && !burnHost.Has(StatusIds.Burn);
        Check(solo && noTick,
            "v7.2 A Pyre hit deals direct damage on impact. Heated is not burn, and no burn tick follows",
            $"drop={soloDrop:0.00} impact={c.LastImpactDamage:0.00} status={St(burnHost)} ticks={burnHost.BurnTicks} hp={burner.Health.Current:0.00}", "powers");

        int casts = c.CastsFired;
        await AimFrom(new Vector3(0f, 0.05f, -58f), burner.GlobalPosition + Vector3.Up * 0.9f);
        float hp1 = burner.Health.Current;
        int ticks0 = burnHost.BurnTicks;
        await HoldDual(24);
        float burstDrop = hp1 - burner.Health.Current;
        await Frames(90);
        var timberHeat = StatusHost.FindOn(inside);
        var stoneHeat = StatusHost.FindOn(stone);
        var farHeat = StatusHost.FindOn(outside);
        bool burst = c.LastComboName == "Range heat" && Mathf.IsEqualApprox(c.LastComboRadius, Constants.PyreHeatRadius, 0.05f)
                     && timberHeat.Heat > stoneHeat.Heat + 0.05f
                     && farHeat.Heat < 0.02f;
        await Frames(160);
        bool ticked = timberHeat.Has(StatusIds.Burn) && !stoneHeat.Has(StatusIds.Burn);
        Input.ActionRelease(InputActions.HandLeft);
        c.AbortCast();
        ReleaseAll();
        await Frames(2);
        Check(burst && ticked,
            "v7.4 Pyre dual light is a heat wave, not the 4.5 m fireball. Wood inside heats faster than stone and then ignites. A host outside the wave stays cold",
            $"name={c.LastComboName} r={c.LastComboRadius:0.00} wood={timberHeat?.Heat:0.00} stone={stoneHeat?.Heat:0.00} far={farHeat?.Heat:0.00} burn={timberHeat?.Has(StatusIds.Burn)}", "powers");

        var beyond = MakeProp("PyreBeyond", origin + new Vector3(12f, 0f, 0f), 8f, MaterialKind.Timber);
        await Frames(2);
        int pending = c.PendingCasts;
        await AimFrom(new Vector3(0f, 0.05f, -58f), burner.GlobalPosition + Vector3.Up * 0.9f);
        var nukeProp = MakeProp("PyreNuke", origin + new Vector3(4f, 0.4f, 0f), 8f, MaterialKind.Stone);
        nukeProp.GravityScale = 0f;
        nukeProp.AxisLockLinearY = true;
        await Frames(2);
        float nukeNear = nukeProp.GlobalPosition.DistanceTo(origin);
        await HoldDual(200);
        await Frames(8);
        float blown = nukeProp.GlobalPosition.DistanceTo(origin);
        await Frames(30);
        float pulled = nukeProp.GlobalPosition.DistanceTo(origin);
        bool pyreHeavy = c.LastComboName == "Mininuke" && c.PendingCasts == pending && c.CastsFired >= casts + 2
                         && Mathf.IsEqualApprox(c.LastComboRadius, Constants.PyreNukeRadius, 0.05f)
                         && blown > nukeNear + 0.4f && pulled < blown - 0.2f
                         && !c.LastMessage.Contains("THERMAL EXPLOSION");
        nukeProp.QueueFree();
        Input.ActionRelease(InputActions.HandLeft);
        c.AbortCast();
        ReleaseAll();
        Check(pyreHeavy,
            "v7.4 A full Pyre dual heavy is a mininuke, not the 9 m fireball. The prop is thrown out, then pulled back in. The pair explosion is not used",
            $"name={c.LastComboName} r={c.LastComboRadius:0.00} near={nukeNear:0.00} out={blown:0.00} back={pulled:0.00} msg='{c.LastMessage}'", "powers");
        beyond.QueueFree();

        burner.Health.Damage(10000f, burner);
        await Frames(2);
        bool cleared = burner.Health.IsDead && burnHost.Active.Count == 0 && !burnHost.Has(StatusIds.Burn);
        int leftStatuses = burnHost.Active.Count;
        burner.QueueFree(); inside.QueueFree(); outside.QueueFree(); stone.QueueFree();
        await Frames(2);
        Check(cleared, "v7.2 A burn from the Pyre burst is cleared when the dummy goes down", $"cleared={cleared} left={leftStatuses}", "combat");

        var pad = new Vector3(24f, Remiris.Debugging.TestRoom.FloorTop + 0.45f, -50f);
        var light = MakeProp("DrawLight", pad, 8f, MaterialKind.Timber);
        var actor = MakeDummy("DrawActor", pad + new Vector3(2.2f, -0.25f, 0f), 60f);
        await Frames(3);
        await AimFrom(new Vector3(24f, Remiris.Debugging.TestRoom.FloorTop + 0.05f, -56f), light.GlobalPosition + Vector3.Up * 0.2f);
        c.SetHands(Polarity.Gravitational, Polarity.Gravitational);
        P.Energy.DebugRefill();
        float lightY = light.GlobalPosition.Y;
        float actorY = actor.GlobalPosition.Y;
        await Cast(100);
        bool lifted = c.LastComboName == "Draw lift" && c.DrawHeld == light && light.GlobalPosition.Y > lightY + 0.7f
                      && !c.LastDistinctHeavyPending && actor.GlobalPosition.Y < actorY + 0.25f && c.DrawHeld != actor;
        c.ReleaseDrawPull();
        await Frames(2);
        bool dropped = c.DrawHeld == null && Mathf.IsEqualApprox(light.GravityScale, 1f, 0.05f);
        Check(lifted && dropped,
            "v7.2 Draw single heavy lifts a lightweight object and does not lift an actor. Letting go restores gravity",
            $"name={c.LastComboName} held={c.DrawHeld?.Name} lightY={light.GlobalPosition.Y - lightY:0.00} actorY={actor.GlobalPosition.Y - actorY:0.00} grav={light.GravityScale:0.00}", "powers");

        await AimFrom(new Vector3(24f, Remiris.Debugging.TestRoom.FloorTop + 0.05f, -56f), actor.GlobalPosition + Vector3.Up * 0.9f);
        float actorY2 = actor.GlobalPosition.Y;
        await HoldDual(100);
        bool heavyLift = c.LastComboName == "Draw heavy lift" && c.DrawHeld == actor && actor.GlobalPosition.Y > actorY2 + 0.7f;
        float actorRise = actor.GlobalPosition.Y - actorY2;
        c.ReleaseDrawPull();
        Input.ActionRelease(InputActions.HandLeft);
        ReleaseAll();
        light.QueueFree();
        actor.QueueFree();
        await Frames(2);
        var heavy = MakeProp("DrawHeavy", new Vector3(24f, Remiris.Debugging.TestRoom.FloorTop + 0.45f, -50f), 40f, MaterialKind.Timber);
        await Frames(3);
        await AimFrom(new Vector3(24f, Remiris.Debugging.TestRoom.FloorTop + 0.05f, -56f), heavy.GlobalPosition + Vector3.Up * 0.2f);
        float heavyY = heavy.GlobalPosition.Y;
        await HoldDual(100);
        bool heavyObject = c.LastComboName == "Draw heavy lift" && c.DrawHeld == heavy && heavy.GlobalPosition.Y > heavyY + 0.7f;
        c.ReleaseDrawPull();
        Input.ActionRelease(InputActions.HandLeft);
        ReleaseAll();
        Check(heavyLift && heavyObject,
            "v7.2 Draw dual heavy lifts a heavy actor and a heavier object",
            $"actor={heavyLift} rise={actorRise:0.00} object={heavyObject} y={heavy.GlobalPosition.Y - heavyY:0.00} held={c.DrawHeld?.Name} name={c.LastComboName}", "powers");

        var centre = new Vector3(24f, 0.45f, -30f);
        var anchor = MakeProp("DrawAnchor", centre + new Vector3(0f, 0.8f, 0f), 8f, MaterialKind.Timber, 1.2f);
        var near = MakeDummy("DrawNear", centre + new Vector3(2.5f, 0f, 0f), 60f);
        var far = MakeProp("DrawFar", centre + new Vector3(8.2f, 0f, 0f), 8f, MaterialKind.Timber);
        var crate = MakeProp("DrawCrate", centre + new Vector3(-2.5f, 0f, 0f), 40f, MaterialKind.Timber);
        var hulk = MakeDummy("DrawHulk", centre + new Vector3(3.2f, 0f, 2.2f), 320f);
        var pinned = MakeProp("DrawPinned", centre + new Vector3(-4.2f, 0f, 1.2f), 8f, MaterialKind.Timber);
        pinned.Freeze = true;
        var floorMark = new StaticBody3D { Name = "DrawFloor", Position = centre + new Vector3(4f, 0f, 2f) };
        floorMark.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.4f, 0.4f, 0.4f) } });
        _main.AddChild(floorMark);
        await Frames(3);
        await AimFrom(new Vector3(24f, 0.05f, -36f), anchor.GlobalPosition + Vector3.Up * 0.2f);
        var player0 = P.GlobalPosition;
        await HoldDual(24);
        var at = c.LastHitPoint;
        float H(Node3D n) => new Vector3(n.GlobalPosition.X - at.X, 0f, n.GlobalPosition.Z - at.Z).Length();
        float near0 = H(near), far0 = H(far), crate0 = H(crate), hulk0 = H(hulk), pin0 = H(pinned);
        var floor0 = floorMark.GlobalPosition;
        await Frames(18);
        float nearPull = H(near), farPull = H(far), cratePull = Mathf.Abs(H(crate) - crate0), hulkPull = Mathf.Abs(H(hulk) - hulk0), pinPull = Mathf.Abs(H(pinned) - pin0);
        bool pulling = c.LastComboName == "Draw field" && Mathf.IsEqualApprox(Constants.DrawPullRadius, 7f) && Mathf.IsEqualApprox(Constants.DrawBlastRadius, 9f)
                       && nearPull < near0 - 0.25f && Mathf.Abs(farPull - far0) < 0.3f
                       && cratePull < 0.25f && hulkPull < 0.25f && pinPull < 0.15f
                       && floorMark.GlobalPosition.DistanceTo(floor0) < 0.05f
                       && P.GlobalPosition.DistanceTo(player0) < 0.45f && c.LastDrawBlasted == 0;
        await Frames(55);
        float farEnd = H(far), crateEnd = Mathf.Abs(H(crate) - crate0), hulkEnd = Mathf.Abs(H(hulk) - hulk0);
        int blastedN = c.LastDrawBlasted;
        bool blasted = blastedN > 0 && farEnd > farPull + 0.4f && crateEnd < 0.4f && hulkEnd < 0.4f
                       && floorMark.GlobalPosition.DistanceTo(floor0) < 0.05f;
        Input.ActionRelease(InputActions.HandLeft);
        c.ReleaseDrawPull();
        ReleaseAll();
        string hitName = c.LastTarget is Node hitNode && GodotObject.IsInstanceValid(hitNode) ? hitNode.Name : "";
        near.QueueFree(); far.QueueFree(); crate.QueueFree(); hulk.QueueFree(); pinned.QueueFree(); floorMark.QueueFree(); anchor.QueueFree();
        heavy.QueueFree();
        await Frames(2);
        Check(pulling && blasted,
            "v7.3 Draw dual light pulls inside 7 m and blasts inside 9 m. A 40 kg crate, a hulk, a frozen body, the floor marker, and the player stay put",
            $"pull r={Constants.DrawPullRadius:0.0} blast r={Constants.DrawBlastRadius:0.0} hit={hitName} near {near0:0.00}->{nearPull:0.00} far {far0:0.00}->{farPull:0.00}->{farEnd:0.00} crate={crateEnd:0.00} hulk={hulkEnd:0.00} blasted={blastedN} name={c.LastComboName}", "powers");

        await V73Aqua(c);
        DebugSettings.UnlimitedPowers = wasUnlimited;
    }

    async Task V73Aqua(Remiris.Field.PolarityCaster c)
    {
        c.SetHands(Polarity.Aqua, Polarity.Aqua);
        P.Energy.DebugRefill();
        P.Health.SetCurrent(40f);
        var nearAlly = MakeDummy("AquaNear", P.GlobalPosition + new Vector3(1.2f, 0f, 0f), 60f);
        nearAlly.IsAlly = true;
        nearAlly.AddToGroup("ally");
        var farAlly = MakeDummy("AquaFar", P.GlobalPosition + new Vector3(8f, 0f, 0f), 60f);
        farAlly.IsAlly = true;
        farAlly.AddToGroup("ally");
        await Frames(3);
        nearAlly.Health.SetCurrent(40f);
        farAlly.Health.SetCurrent(40f);
        float self0 = P.Health.Current, near0hp = nearAlly.Health.Current, far0 = farAlly.Health.Current;
        P.AimAt(P.GlobalPosition + new Vector3(0f, 0.2f, 6f));
        await Frames(2);
        await HoldDual(20);
        bool selfOnly = c.LastComboName == "Close heal" && P.Health.Current > self0 + 5f
                        && Mathf.IsEqualApprox(nearAlly.Health.Current, near0hp, 0.1f)
                        && Mathf.IsEqualApprox(farAlly.Health.Current, far0, 0.1f);
        Input.ActionRelease(InputActions.HandLeft);
        ReleaseAll();
        await Frames(2);
        P.Health.SetCurrent(55f);
        nearAlly.Health.SetCurrent(40f);
        P.AimAt(nearAlly.GlobalPosition + Vector3.Up * 0.9f);
        await Frames(2);
        await HoldDual(20);
        bool oneAlly = c.LastComboName == "Close heal" && Mathf.IsEqualApprox(P.Health.Current, 55f, 0.1f)
                       && nearAlly.Health.Current > 50f && Mathf.IsEqualApprox(farAlly.Health.Current, far0, 0.1f)
                       && !c.LastMessage.Contains("WAVE");
        Input.ActionRelease(InputActions.HandLeft);
        ReleaseAll();
        await AimFrom(P.GlobalPosition + new Vector3(0f, 0f, -6f), P.GlobalPosition + new Vector3(0f, 0.4f, 4f));
        var wet = MakeProp("AquaWet", P.GlobalPosition + new Vector3(0f, 0.4f, 4f), 8f, MaterialKind.Timber);
        await Frames(2);
        await Cast(100);
        bool douse = c.LastAbility == "aqua_douse" && c.LastComboName == "Existing cast";
        Check(selfOnly && oneAlly && douse,
            "v7.3 Aqua dual light heals one recipient: you, unless the aim is on a close ally. A second nearby ally is not healed. A single cast stays Douse",
            $"self={selfOnly} ally={oneAlly} you={P.Health.Current:0} near={nearAlly.Health.Current:0} far={farAlly.Health.Current:0} douse={douse} ab={c.LastAbility}", "powers");

        int before = AquaWall.All.Count;
        await HoldDual(100);
        var first = AquaWall.ForOwner(P);
        if (first == null)
        {
            Check(false, "v7.3 The water wall sits ahead of the aim, blocks a hit that crosses it, lets a same-side hit through, replaces itself on recast, breaks when its durability is spent, and expires", "no wall", "powers");
            return;
        }
        bool placed = first != null && AquaWall.All.Count == before + 1
                      && first.GlobalPosition.DistanceTo(P.GlobalPosition) > 2f
                      && first.GlobalPosition.DistanceTo(P.GlobalPosition) < Constants.AquaWallDistance + 1.5f;
        var ahead = -first.GlobalBasis.Z; ahead.Y = 0f; ahead = ahead.LengthSquared() < 0.0001f ? Vector3.Forward : ahead.Normalized();
        var foe = MakeDummy("AquaFoe", first.GlobalPosition + ahead * 1.6f + new Vector3(0f, -first.Height * 0.5f, 0f), 60f);
        var beside = MakeDummy("AquaBeside", P.GlobalPosition + P.GlobalBasis.X * 1.2f, 60f);
        await Frames(3);
        float foeHp = foe.Health.Current, sideHp = beside.Health.Current, dura = first.Durability;
        float blocked = foe.Health.Damage(25f, P);
        float sameSide = beside.Health.Damage(25f, P);
        bool gate = placed && blocked == 0f && foe.Health.Current == foeHp && first.Durability < dura - 10f
                    && sameSide > 0f && beside.Health.Current < sideHp;
        var oldId = first.GetInstanceId();
        Input.ActionRelease(InputActions.HandLeft);
        c.AbortCast();
        ReleaseAll();
        await Frames(2);
        await HoldDual(100);
        var second = AquaWall.ForOwner(P);
        bool replaced = second != null && !GodotObject.IsInstanceValid(first) && second.GetInstanceId() != oldId && AquaWall.All.Count(w => w.Caster == P) == 1;
        Input.ActionRelease(InputActions.HandLeft);
        ReleaseAll();
        LiveTuning.Set("aqua.wall_life", 0.4f, "test");
        LiveTuning.Set("aqua.wall_durability", 10f, "test");
        await HoldDual(100);
        var brief = AquaWall.ForOwner(P);
        if (brief != null)
        {
            var face = -brief.GlobalBasis.Z; face.Y = 0f; face = face.LengthSquared() < 0.0001f ? ahead : face.Normalized();
            foe.GlobalPosition = brief.GlobalPosition + face * 1.6f + new Vector3(0f, -brief.Height * 0.5f, 0f);
            await Frames(2);
        }
        float brokeHp = foe.Health.Current;
        float brokeDura = brief != null && GodotObject.IsInstanceValid(brief) ? brief.Durability : -1f;
        float broke = foe.Health.Damage(30f, P);
        bool spent = brief == null || !GodotObject.IsInstanceValid(brief) || brief.Broken;
        bool noLeak = broke == 0f && Mathf.IsEqualApprox(foe.Health.Current, brokeHp, 0.01f);
        await Frames(40);
        bool expired = AquaWall.ForOwner(P) == null;
        float after = foe.Health.Damage(15f, P);
        LiveTuning.Set("aqua.wall_life", Constants.AquaWallLife, "test");
        LiveTuning.Set("aqua.wall_durability", Constants.AquaWallDurability, "test");
        foreach (var w in AquaWall.All.ToArray()) if (GodotObject.IsInstanceValid(w)) w.QueueFree();
        nearAlly.QueueFree(); farAlly.QueueFree(); wet.QueueFree(); foe.QueueFree(); beside.QueueFree();
        Check(gate && replaced && spent && noLeak && expired && after > 0f,
            "v7.3 The water wall sits ahead of the aim, blocks a hit that crosses it, lets a same-side hit through, replaces itself on recast, breaks when its durability is spent, and expires",
            $"placed={placed} block={blocked:0} side={sameSide:0} replaced={replaced} dura={brokeDura:0} break={spent}/{noLeak} expired={expired} later={after:0}", "powers");
    }

    async Task HoldDual(int frames)
    {
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(frames);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
    }

    TrainingDummy MakeDummy(string name, Vector3 at, float mass)
    {
        var d = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        d.Name = name;
        d.Mass = mass;
        d.Position = at;
        _main.AddChild(d);
        return d;
    }

    RigidBody3D MakeProp(string name, Vector3 at, float mass, MaterialKind material, float radius = 0.35f)
    {
        var b = new RigidBody3D { Name = name, Mass = mass, Position = at, CanSleep = false, GravityScale = 1f };
        b.AxisLockAngularX = true;
        b.AxisLockAngularY = true;
        b.AxisLockAngularZ = true;
        b.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = radius } });
        b.AddChild(new StatusHost { Material = material });
        _main.AddChild(b);
        return b;
    }
}
