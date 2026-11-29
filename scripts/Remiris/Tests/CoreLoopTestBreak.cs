using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Audio;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task BreakBayTests()
    {
        P.Health.GodMode = false;
        if (P.Health.Current < P.Health.MaxHealth) P.Health.Heal(P.Health.MaxHealth);
        ReleaseAll();
        var yard = FeelYard.Build(_main);
        await Frames(2);
        var bay = yard.GetNode<BreakBay>("BreakBay");
        var pit = yard.GetNode<Node3D>("Pit1");
        var rail = yard.GetNode<Node3D>("Rail");
        var ledge = yard.GetNode<Node3D>("Ledge");
        var beam = yard.GetNode<Node3D>("Beam");
        var wall = yard.GetNode<Node3D>("RunWall");
        var pitFloor = yard.GetNode<Node3D>("PitFloor");
        string engine = ProjectSettings.GetSetting("physics/3d/physics_engine").AsString();
        bool order = pit.GlobalPosition.Z < rail.GlobalPosition.Z && rail.GlobalPosition.Z < ledge.GlobalPosition.Z
                     && ledge.GlobalPosition.Z < beam.GlobalPosition.Z && beam.GlobalPosition.Z < wall.GlobalPosition.Z
                     && wall.GlobalPosition.Z < pitFloor.GlobalPosition.Z && yard.Dummy.GlobalPosition.Z >= pitFloor.GlobalPosition.Z - 1f;
        bool distances = Mathf.IsEqualApprox(Constants.FeelGap, 3f) && Mathf.IsEqualApprox(Constants.FeelRail, 1f)
                         && Mathf.IsEqualApprox(Constants.FeelLedge, 1.5f) && Mathf.IsEqualApprox(Constants.FeelBeam, 1.5f)
                         && Mathf.IsEqualApprox(Constants.FeelWallLedge, 2f) && Mathf.IsEqualApprox(Constants.FeelDrop, 2.5f)
                         && yard.Starts.Length == 8;
        bool aside = Mathf.Abs(bay.GlobalPosition.X - yard.Dummy.GlobalPosition.X) >= 10f
                     && Mathf.Abs(bay.GlobalPosition.X - FeelYard.Origin.X) >= 10f
                     && Mathf.Abs(rail.GlobalPosition.X - FeelYard.Origin.X) < 3f
                     && bay.GetParent() == yard;
        bool jolt = engine.Contains("Jolt");
        Check(order && distances && aside && jolt,
            "Break bay sits beside the dummy. The locked course order and distances are unchanged, and the physics engine is Jolt",
            $"starts={yard.Starts.Length} aside={bay.GlobalPosition.X - yard.Dummy.GlobalPosition.X:0.0} engine={engine} order={order}", "movement");

        bool floorHeld = !BreakPiece.Offer(bay.Floor, BreakKind.HeavyMelee, bay.Floor.GlobalPosition, Vector3.Up);
        bool railHeld = !BreakPiece.Offer(rail, BreakKind.Force, rail.GlobalPosition, Vector3.Up);
        bool spanHeld = !BreakPiece.Offer(bay.Span, BreakKind.HeavyMelee, bay.Span.GlobalPosition, Vector3.Down)
                        && bay.Span.Supports == 2 && !bay.Span.Sagging;
        bool kinds = BreakRules.FromMelee(StanceCombat.MaulSwing.Light, 1f) == BreakKind.Light
                     && BreakRules.FromMelee(StanceCombat.MaulSwing.Heavy, 0f) == BreakKind.Light
                     && BreakRules.FromMelee(StanceCombat.MaulSwing.Heavy, 1.2f) == BreakKind.HeavyMelee
                     && BreakRules.FromMelee(StanceCombat.MaulSwing.None, 1.4f) == BreakKind.ChargedMelee
                     && BreakRules.FromThrow(Constants.RockDamage, false) == BreakKind.Light
                     && BreakRules.FromThrow(Constants.BreakThrownHeavyDamage, false) == BreakKind.ThrownHeavy
                     && !BreakRules.Legal(BreakKind.Light) && !BreakRules.Legal(BreakKind.Bump) && BreakRules.Legal(BreakKind.Force);
        Check(floorHeld && railHeld && spanHeld && kinds && bay.Floor.GetChildCount() > 0,
            "The default is anchored. A light hit, a bump, and an under-charged heavy do not break. The span ignores hits and waits on its supports",
            $"floor={floorHeld} rail={railHeld} span={spanHeld} supports={bay.Span.Supports}", "combat");

        P.Movement.Teleport(bay.Crate.GlobalPosition + new Vector3(0f, 0.2f, -1.3f), Mathf.Pi);
        Input.ActionPress(InputActions.MoveForward);
        await Frames(25);
        Input.ActionRelease(InputActions.MoveForward);
        bool bumped = !bay.Crate.Broken;
        bool refused = BreakPiece.Offer(bay.Crate, BreakKind.Light, bay.Crate.GlobalPosition, Vector3.Forward)
                       && BreakPiece.Offer(bay.Crate, BreakKind.Bump, bay.Crate.GlobalPosition, Vector3.Forward)
                       && !bay.Crate.Broken;
        var pebble = new ThrownRock { Name = "Pebble", Damage = Constants.RockDamage, Velocity = Vector3.Down * 14f };
        _main.AddChild(pebble);
        pebble.GlobalPosition = bay.Crate.GlobalPosition + Vector3.Up * 1.4f;
        for (int i = 0; i < 40 && GodotObject.IsInstanceValid(pebble) && !pebble.Landed; i++) await Frame();
        bool pebbleSafe = !bay.Crate.Broken;
        Check(bumped && refused && pebbleSafe,
            "Running into a prop, a light offer, and a festival rock leave the crate solid",
            $"bumped={bumped} refused={refused} rock={pebbleSafe}", "combat");

        P.Stamina.Refill();
        P.Movement.Teleport(bay.Crate.GlobalPosition + new Vector3(0f, 0.15f, 0.85f), 0f);
        await Frames(2);
        P.Combat.TryAttack();
        for (int i = 0; i < 50 && P.Combat.Phase != CombatPhase.Idle; i++) await Frame();
        bool lightSwing = !bay.Crate.Broken;
        P.Stamina.Refill();
        P.Combat.MaulHeavyInput(true);
        await Frames(70);
        bool charged = P.Combat.MaulCharge >= Constants.MaulHeavyMinCharge;
        bool heavySwing = P.Combat.MaulHeavyInput(false);
        for (int i = 0; i < 60 && !bay.Crate.Broken && P.Combat.Phase != CombatPhase.Idle; i++) await Frame();
        await Frames(8);
        bool crateBroke = bay.Crate.Broken && bay.Span.Supports == 2;
        Check(lightSwing && charged && heavySwing && crateBroke,
            "A light swing leaves the crate solid. A charged heavy swing swap-breaks it",
            $"light={lightSwing} charge={P.Combat.MaulCharge:0.00} started={heavySwing} broken={bay.Crate.Broken} phase={P.Combat.Phase}", "combat");

        var heavyRock = new ThrownRock { Name = "HeavyThrow", Damage = Constants.BreakThrownHeavyDamage, Velocity = Vector3.Right * 18f };
        _main.AddChild(heavyRock);
        heavyRock.GlobalPosition = bay.Left.GlobalPosition + Vector3.Left * 1.4f;
        for (int i = 0; i < 50 && !bay.Left.Broken; i++) await Frame();
        await Frames(2);
        bool sag = bay.Left.Broken && !bay.Right.Broken && bay.Span.Sagging && bay.Span.Standable && !bay.Span.Released
                   && bay.Span.Supports == 1 && Standable(bay);
        Check(sag,
            "One pillar removed: the span sags and stays a static surface you can stand on",
            $"left={bay.Left.Broken} supports={bay.Span.Supports} sag={bay.Span.Sagging} stand={bay.Span.Standable} released={bay.Span.Released} top={bay.Span.GlobalPosition.Y:0.00}", "combat");

        float hp0 = P.Health.Current;
        P.Movement.Teleport(bay.Stand.GlobalPosition + new Vector3(2.1f, 0.15f, 0f), 0f);
        await Frames(2);
        BreakPiece.Offer(bay.Right, BreakKind.Force, bay.Right.GlobalPosition, Vector3.Forward);
        bool heard = WorldNoise.Last is { Kind: "collapse" } collapse && Mathf.IsEqualApprox(collapse.Radius, Constants.BreakNoiseRadius);
        bool warned = bay.Right.Broken && bay.Span.Supports == 0 && !bay.Span.Released
                      && bay.Span.Telegraph >= 0.5f && bay.Span.Telegraph <= 1f && bay.Span.DustOn
                      && bay.Span.CreakCount >= 1 && heard;
        await Frames(15);
        bool stillUp = !bay.Span.Released && bay.Span.Telegraph > 0f;
        bool crushed = false; bool playerCrush = false;
        for (int i = 0; i < 120 && (!crushed || !playerCrush); i++)
        {
            await Frame();
            crushed = bay.Stand.Crushed && bay.Stand.Dead && bay.Stand.Class == MassClass.Heavy && bay.Stand.Damage == Constants.BreakCrushHeavy;
            if (P.Health.Current < hp0 && P.Health.Current >= 1f && !P.Health.IsDead && P.StaggerT > 0f) playerCrush = true;
        }
        bool fell = bay.Span.Released && bay.Span.Body != null && !bay.Span.Standable
                    && bay.Span.Body.GetChildren().OfType<CollisionShape3D>().Any(c => c.Shape is BoxShape3D);
        Check(warned && stillUp && fell && crushed && playerCrush,
            "Both pillars gone: the span warns for 0.5–1.0 s, then falls. The stand-in takes a heavy crush. The player is knocked down and kept alive",
            $"warn={warned} hold={stillUp} fell={fell} crush={crushed}/{bay.Stand.Damage:0} hp={hp0:0}->{P.Health.Current:0} player={playerCrush} dust={bay.Span.DustOn} creak={bay.Span.CreakCount}", "combat");

        bool cap = BreakDebris.LiveColliding <= Constants.BreakShardCap && BreakDebris.LiveColliding > 0
                   && BreakDebris.Spawned > Constants.BreakShardCap && BreakDebris.Rejected > 0;
        var shard = bay.GetChildren().OfType<RigidBody3D>().FirstOrDefault(b => b.Name == "Shard");
        bool box = shard != null && shard.GetChild<CollisionShape3D>(0).Shape is BoxShape3D;
        var light = new CrushStand { Class = MassClass.Light };
        light.Apply(null);
        var mid = new CrushStand { Class = MassClass.Medium };
        mid.Apply(null);
        bool masses = !light.Dead && !light.Knocked && light.Damage == Constants.BreakCrushLight
                      && mid.Knocked && !mid.Dead && mid.Damage == Constants.BreakCrushMedium
                      && Constants.BreakCrushLight < Constants.BreakCrushMedium && Constants.BreakCrushMedium < Constants.BreakCrushHeavy;
        Check(cap && box && masses,
            "Live colliding shards stay at or under a dozen, and rubble uses a solid box. Crush scales light, medium, heavy",
            $"live={BreakDebris.LiveColliding} spawned={BreakDebris.Spawned} rejected={BreakDebris.Rejected} cap={Constants.BreakShardCap} box={box}", "combat");

        bool stayed = bay.Crate.Broken && bay.Left.Broken && bay.Right.Broken && bay.Span.Released;
        await Frames(180);
        stayed = stayed && bay.Crate.Broken && bay.Span.Released && bay.Span.Supports == 0;
        float allyHp = P.Health.Current;
        BreakRules.FriendlyKnock(P);
        bool ally = P.StaggerT > 0f && Mathf.IsEqualApprox(P.Health.Current, allyHp);
        P.Health.Heal(P.Health.MaxHealth);
        for (int i = 0; i < 50 && P.StaggerT > 0f; i++) await Frame();
        var reloaded = FeelYard.Build(_main);
        await Frames(2);
        var fresh = reloaded.GetNode<BreakBay>("BreakBay");
        bool reset = !fresh.Crate.Broken && !fresh.Left.Broken && fresh.Span.Supports == 2 && !fresh.Span.Released;
        Check(stayed && ally && reset && P.StaggerT <= 0f,
            "The bay stays broken for the session. A rebuild resets it. A co-op ally is knocked down and takes no damage",
            $"stayed={stayed} ally={ally} hp={P.Health.Current:0} reset={reset} stagger={P.StaggerT:0.00}", "combat");

        P.Movement.Teleport(new Vector3(0f, 0.05f, 0f), Mathf.Pi);
        reloaded.QueueFree();
        ReleaseAll();
        await Frames(2);
    }

    static bool Standable(BreakBay bay)
    {
        var span = bay.Span;
        var space = span.GetWorld3D()?.DirectSpaceState;
        if (space == null) return false;
        var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(span.GlobalPosition + Vector3.Up * 2f, span.GlobalPosition + Vector3.Down * 3f));
        if (hit.Count == 0 || hit["collider"].AsGodotObject() != span) return false;
        float top = span.GlobalPosition.Y + span.Size.Y * 0.5f;
        float floor = bay.Floor.GlobalPosition.Y + 0.2f;
        return !span.Released && top - floor > 1.2f;
    }
}
