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
        var walk = yard.GetNode<Node3D>("Walk6");
        float walkTop = walk.GlobalPosition.Y + 0.25f;
        float planeY = yard.GetNode<Node3D>("YardGround").GlobalPosition.Y;
        var reach = yard.GetNode<StaticBody3D>("BayReach");
        var space = yard.GetWorld3D().DirectSpaceState;
        var foot = reach.GlobalPosition + Vector3.Up * 2f;
        var footHit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(foot, foot + Vector3.Down * 4f));
        var crateFlat = bay.Crate.GlobalPosition - bay.Span.GlobalPosition;
        crateFlat.Y = 0f;
        float crateGap = crateFlat.Length();
        float crateBottom = bay.Crate.GlobalPosition.Y - 0.575f;
        bool raised = Mathf.Abs(bay.GlobalPosition.Y - FeelYard.Origin.Y) < 0.02f
                      && Mathf.Abs(bay.FloorTop - walkTop) < 0.08f
                      && bay.FloorTop > yard.Dummy.GlobalPosition.Y + 1.5f
                      && bay.FloorTop > planeY + 0.3f
                      && Mathf.Abs((bay.GlobalPosition.X - yard.Dummy.GlobalPosition.X) - Constants.BreakBayOffset) < 0.05f;
        bool aside = raised
                     && Mathf.Abs(rail.GlobalPosition.X - FeelYard.Origin.X) < 3f
                     && bay.GetParent() == yard
                     && bay.Floor.GetChild<CollisionShape3D>(0).Shape != null
                     && reach.GetChild<CollisionShape3D>(0).Shape is BoxShape3D
                     && footHit.Count > 0 && footHit["collider"].AsGodotObject() == reach
                     && crateGap > 1.4f && crateGap < 2.6f
                     && Mathf.Abs(crateBottom - bay.FloorTop) < 0.08f
                     && bay.LeftStump == null && bay.RightStump == null
                     && bay.FindChild("CrushStand", true, false) == null
                     && bay.Crate.GetChildren().OfType<MeshInstance3D>().Any(m => m.MaterialOverride == BreakTell.Mark);
        bool jolt = engine.Contains("Jolt");
        Check(order && distances && aside && jolt,
            "Break bay is on the walk floor, 14 m off the dummy, with its own pad and a reach from the course. The locked order and distances are unchanged",
            $"starts={yard.Starts.Length} y={bay.GlobalPosition.Y:0.00} walk={walkTop:0.00} plane={planeY:0.00} aside={bay.GlobalPosition.X - yard.Dummy.GlobalPosition.X:0.0} crate={crateGap:0.00} engine={engine}", "movement");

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
        bool crateShard = bay.GetChildren().OfType<RigidBody3D>().Any(b => b.GetChildren().OfType<MeshInstance3D>().Any(m => m.MaterialOverride == BreakTell.Shard));
        bool crateBroke = bay.Crate.Broken && bay.Span.Supports == 2 && crateShard;
        Check(lightSwing && charged && heavySwing && crateBroke,
            "A light swing leaves the crate solid. A charged heavy swing swap-breaks it",
            $"light={lightSwing} charge={P.Combat.MaulCharge:0.00} started={heavySwing} broken={bay.Crate.Broken} phase={P.Combat.Phase}", "combat");

        var onSpan = bay.Span.GlobalPosition + Vector3.Up * (bay.Span.Size.Y * 0.5f + 0.1f);
        P.Movement.Teleport(onSpan, 0f);
        await Frames(6);
        float hpOn = P.Health.Current;
        bool OnSpan()
        {
            var feet = new Vector2(P.GlobalPosition.X - bay.Span.GlobalPosition.X, P.GlobalPosition.Z - bay.Span.GlobalPosition.Z);
            return P.StaggerT <= 0.001f && Mathf.IsEqualApprox(P.Health.Current, hpOn)
                   && feet.Length() < 2.2f && P.GlobalPosition.Y > bay.Span.GlobalPosition.Y;
        }
        bool Level() => bay.Span.Supports == 1 && bay.Span.Standable && !bay.Span.Released && !bay.Span.Sagging && Standable(bay)
                        && Mathf.Abs(bay.Span.GlobalPosition.Y - bay.Span.Home.Y) < 0.02f
                        && Mathf.Abs(bay.Span.Rotation.Z) < 0.01f
                        && Mathf.Abs(Constants.BreakSpanSettle) < 0.001f && Mathf.Abs(Constants.BreakSpanLean) < 0.001f;
        var heavyRock = new ThrownRock { Name = "HeavyThrow", Damage = Constants.BreakThrownHeavyDamage, Velocity = Vector3.Right * 18f };
        _main.AddChild(heavyRock);
        heavyRock.GlobalPosition = bay.Left.GlobalPosition + Vector3.Left * 1.4f;
        for (int i = 0; i < 50 && !bay.Left.Broken; i++) await Frame();
        await Frames(2);
        bool cracking = bay.Left.Broken && !bay.Left.Crumbled && bay.Left.DustOn && bay.LeftStump == null
                        && bay.Left.CrackLeft > 0.15f && bay.Left.CrackLeft <= Constants.BreakCrack
                        && Constants.BreakCrack >= 0.3f && Constants.BreakCrack <= 0.4f
                        && bay.Left.GetChildren().OfType<MeshInstance3D>().Any(m => m.Visible && m.Name != "Crack")
                        && OnSpan() && Level();
        for (int i = 0; i < 40 && !bay.Left.Crumbled; i++) await Frame();
        var rubble = bay.GetChildren().OfType<RigidBody3D>().Where(b => b.Name == "Rubble").ToList();
        bool falling = rubble.Count >= 1 && rubble.Count <= Constants.BreakPillarReserve
                       && rubble.All(b => !b.Freeze && BreakDebris.IsLive(b) && b.GlobalPosition.Y > bay.FloorTop + 0.45f
                           && b.GetChild<CollisionShape3D>(0).Shape is BoxShape3D box
                           && box.Size.X >= 0.22f && box.Size.Y >= 0.22f && box.Size.Z >= 0.22f);
        bool faces = rubble.All(b =>
        {
            var mats = b.GetChildren().OfType<MeshInstance3D>().Select(m => m.MaterialOverride).ToList();
            return mats.Contains(BreakTell.Mark) && mats.Contains(BreakTell.Fill) && !mats.Contains(BreakTell.Shard);
        });
        for (int i = 0; i < 120 && rubble.Any(b => !b.Freeze); i++) await Frame();
        bool settled = rubble.All(b => GodotObject.IsInstanceValid(b) && b.Freeze
                            && b.FreezeMode == RigidBody3D.FreezeModeEnum.Static
                            && !BreakDebris.IsLive(b)
                            && b.GlobalPosition.Y > bay.FloorTop && b.GlobalPosition.Y < bay.FloorTop + 0.8f);
        var stumpBox = bay.LeftStump?.GetChild<CollisionShape3D>(0).Shape as BoxShape3D;
        var stumpMats = bay.LeftStump?.GetChildren().OfType<MeshInstance3D>().Select(m => m.MaterialOverride).ToList();
        bool stumpTell = bay.LeftStump is StaticBody3D && bay.RightStump == null && stumpBox != null && stumpMats != null
                         && stumpBox.Size.Y >= 0.4f && stumpBox.Size.Y <= 0.6f
                         && stumpBox.Size.Y < Constants.FeelRail && stumpBox.Size.Y < 0.9f
                         && Mathf.Abs(bay.LeftStump.GlobalPosition.X - bay.Left.GlobalPosition.X) < 0.05f
                         && Mathf.Abs(bay.LeftStump.GlobalPosition.Z - bay.Left.GlobalPosition.Z) < 0.05f
                         && stumpMats.Contains(BreakTell.Mark) && stumpMats.Contains(BreakTell.Fill) && !stumpMats.Contains(BreakTell.Shard);
        bool noTan = bay.FindChild("CrushStand", true, false) == null;
        bool pillarApart = cracking && falling && faces && settled && bay.Left.Crumbled && !bay.Right.Broken && stumpTell && noTan && OnSpan()
                           && bay.Left.GetChildren().OfType<MeshInstance3D>().All(m => !m.Visible);
        Check(pillarApart && Level(),
            "One support fails: the pillar cracks, then the pieces fall and freeze on the pad. The player on the span is not knocked down, and the span stays level",
            $"crack={cracking} fall={falling} settled={settled} rubble={rubble.Count} stump={stumpBox?.Size.Y:0.00} knock={OnSpan()} live={BreakDebris.LiveColliding} drop={bay.Span.Home.Y - bay.Span.GlobalPosition.Y:0.00}", "combat");

        float hp0 = P.Health.Current;
        P.Movement.Teleport(new Vector3(bay.Span.GlobalPosition.X, bay.FloorTop + 0.1f, bay.Span.GlobalPosition.Z + 0.35f), 0f);
        await Frames(2);
        BreakPiece.Offer(bay.Right, BreakKind.Force, bay.Right.GlobalPosition, Vector3.Forward);
        bool heard = WorldNoise.Last is { Kind: "collapse" } collapse && Mathf.IsEqualApprox(collapse.Radius, Constants.BreakNoiseRadius);
        bool warned = bay.Right.Broken && bay.Span.Supports == 0 && !bay.Span.Released
                      && bay.Span.Telegraph >= 0.5f && bay.Span.Telegraph <= 1f && bay.Span.DustOn
                      && bay.Span.CreakCount >= 1 && heard;
        await Frames(15);
        bool stillUp = !bay.Span.Released && bay.Span.Telegraph > 0f;
        bool bases = false; bool playerCrush = false; bool spanAir = false;
        for (int i = 0; i < 120 && (!bases || !playerCrush); i++)
        {
            await Frame();
            bases = bay.LeftStump != null && bay.RightStump != null;
            if (bay.Span.Body != null && !bay.Span.Body.Freeze) spanAir = true;
            if (P.Health.Current < hp0 && P.Health.Current >= 1f && !P.Health.IsDead && P.StaggerT > 0f) playerCrush = true;
        }
        P.Movement.Teleport(new Vector3(bay.GlobalPosition.X - 8f, bay.FloorTop + 0.2f, bay.GlobalPosition.Z + 6f), 0f);
        for (int i = 0; i < 150 && (bay.Span.Body == null || !bay.Span.Body.Freeze); i++) await Frame();
        bool fell = bay.Span.Released && bay.Span.Body != null && !bay.Span.Standable && bay.Span.Body.Freeze
                    && bay.Span.Body.FreezeMode == RigidBody3D.FreezeModeEnum.Static
                    && bay.Span.Body.GetChildren().OfType<CollisionShape3D>().Any(c => c.Shape is BoxShape3D);
        float plane = yard.GetNode<Node3D>("YardGround").GlobalPosition.Y;
        bool onYard = bay.Span.Body != null && bay.Span.Body.GlobalPosition.Y > plane + 0.2f && bay.Span.Body.GlobalPosition.Y < bay.FloorTop + 1.3f;
        var loose = bay.GetChildren().OfType<RigidBody3D>().Where(b => b.Name != "SpanBody").ToList();
        bool shardsUp = loose.Count > 0 && loose.All(b => b.GlobalPosition.Y > plane + 0.05f);
        Check(warned && stillUp && fell && spanAir && bases && playerCrush && onYard && shardsUp,
            "Both pillars gone: the span warns for 0.5–1.0 s, then falls onto the pad and freezes. The player on it is knocked down and kept alive",
            $"warn={warned} hold={stillUp} fell={fell} air={spanAir} bases={bases} onYard={onYard} shards={shardsUp} spanY={bay.Span.Body?.GlobalPosition.Y:0.00} floor={bay.FloorTop:0.00} plane={plane:0.00} hp={hp0:0}->{P.Health.Current:0} player={playerCrush} creak={bay.Span.CreakCount}", "combat");

        var shown = bay.Span.GetChildren().OfType<MeshInstance3D>().Where(m => m.Visible).ToList();
        var walkGrey = new Color("808080");
        bool spanWalk = shown.Count >= 1 && bay.Span.Body != null
                        && shown.All(m => m.MaterialOverride is StandardMaterial3D s
                            && s.ShadingMode == BaseMaterial3D.ShadingModeEnum.Unshaded
                            && s.AlbedoColor.IsEqualApprox(walkGrey)
                            && !ReferenceEquals(s, BreakTell.Shard))
                        && !bay.Span.Body.GetChildren().OfType<MeshInstance3D>().Any(m => m.MaterialOverride == BreakTell.Shard)
                        && shown[0].GlobalPosition.DistanceTo(bay.Span.Body.GlobalPosition) < 0.3f;
        var face = shown.FirstOrDefault()?.MaterialOverride as StandardMaterial3D;
        Check(spanWalk,
            "The fallen, frozen span is still the Walk-grey beam, not a crate shard",
            $"albedo={face?.AlbedoColor.ToHtml(false)} shade={face?.ShadingMode} faces={shown.Count} sharedShard={shown.Any(m => ReferenceEquals(m.MaterialOverride, BreakTell.Shard))} bodyY={bay.Span.Body?.GlobalPosition.Y:0.00}", "combat");

        var shard = loose.FirstOrDefault(b => b.Name == "Shard" && b.Freeze) ?? loose.FirstOrDefault(b => b.Freeze);
        var shardPos = shard?.GlobalPosition ?? Vector3.Zero;
        var spanPos = bay.Span.Body.GlobalPosition;
        bool box = shard != null && shard.GetChild<CollisionShape3D>(0).Shape is BoxShape3D;
        var bumper = new RigidBody3D { Name = "Bump", Mass = 30f };
        bay.AddChild(bumper);
        bumper.GlobalPosition = shardPos + Vector3.Right * 0.85f;
        bumper.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = Vector3.One * 0.35f } });
        bumper.LinearVelocity = Vector3.Left * 7f;
        await Frames(18);
        bool bump = shard != null && shard.Freeze && shard.FreezeMode == RigidBody3D.FreezeModeEnum.Static
                    && shard.GlobalPosition.DistanceTo(shardPos) < 0.04f
                    && bay.Span.Body.Freeze && bay.Span.Body.GlobalPosition.DistanceTo(spanPos) < 0.04f;
        bumper.QueueFree();
        P.Movement.Teleport(shardPos + Vector3.Up * 0.55f, 0f);
        await Frames(20);
        bool step = shard != null && shard.Freeze && shard.GlobalPosition.DistanceTo(shardPos) < 0.04f
                    && bay.Span.Body.Freeze && GodotObject.IsInstanceValid(shard) && GodotObject.IsInstanceValid(bay.Span.Body);
        for (int i = 0; i < 90 && loose.Any(b => GodotObject.IsInstanceValid(b) && !b.Freeze && b.GlobalPosition.Y > plane); i++) await Frame();
        bool freed = rubble.All(b => GodotObject.IsInstanceValid(b) && b.Freeze && !BreakDebris.IsLive(b))
                     && loose.Where(b => GodotObject.IsInstanceValid(b) && b.GlobalPosition.Y > plane).All(b => b.Freeze && !BreakDebris.IsLive(b))
                     && BreakDebris.LiveColliding < Constants.BreakShardCap;
        int later = 0;
        for (int i = 0; i < Constants.BreakCrateShards; i++)
            if (BreakDebris.Spawn(bay, Vector3.One * 0.44f, bay.GlobalPosition + new Vector3(-1.5f + i * 0.2f, 1.3f, 2.6f), Vector3.Down, BreakTell.Shard) != null)
                later++;
        bool laterCrate = later == Constants.BreakCrateShards;
        var deck = new StaticBody3D { Name = "UnderLid" };
        bay.AddChild(deck);
        deck.GlobalPosition = new Vector3(bay.GlobalPosition.X + 4.2f, plane - 1.3f, bay.GlobalPosition.Z);
        deck.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2f, 0.2f, 2f) } });
        var sunk = BreakDebris.Spawn(bay, Vector3.One * 0.44f, deck.GlobalPosition + Vector3.Up * 0.55f, Vector3.Zero, BreakTell.Fill, DebrisKind.Pillar, Vector3.Right);
        for (int i = 0; i < 40; i++) await Frame();
        bool underOpen = sunk != null && GodotObject.IsInstanceValid(sunk) && !sunk.Freeze && BreakDebris.IsLive(sunk);
        var light = new CrushStand { Class = MassClass.Light };
        light.Apply(null);
        var mid = new CrushStand { Class = MassClass.Medium };
        mid.Apply(null);
        bool masses = !light.Dead && !light.Knocked && light.Damage == Constants.BreakCrushLight
                      && mid.Knocked && !mid.Dead && mid.Damage == Constants.BreakCrushMedium
                      && Constants.BreakCrushLight < Constants.BreakCrushMedium && Constants.BreakCrushMedium < Constants.BreakCrushHeavy;
        BreakDebris.Clear();
        bool kept = rubble.All(b => GodotObject.IsInstanceValid(b) && b.Freeze) && GodotObject.IsInstanceValid(bay.Span.Body) && bay.Span.Body.Freeze;
        int crateGot = 0;
        for (int i = 0; i < Constants.BreakCrateShards + 1; i++)
            if (BreakDebris.Spawn(_main, Vector3.One * 0.44f, new Vector3(0f, -40f, 0f), Vector3.Zero, BreakTell.Shard) != null) crateGot++;
        var held = BreakDebris.Spawn(_main, Vector3.One * 0.44f, new Vector3(1f, -40f, 0f), Vector3.Zero, BreakTell.Fill, DebrisKind.Pillar, Vector3.Right);
        bool crateFirst = crateGot == Constants.BreakCrateShards && held != null && BreakDebris.PillarLive == 1;
        BreakDebris.Clear();
        Check(bump && step && freed && laterCrate && underOpen && kept && box && masses && crateFirst && spanAir,
            "Settled shards and the fallen span freeze static. A bump or a footstep does not wake them, and they leave the live cap",
            $"bump={bump} step={step} freed={freed} later={later} under={underOpen} kept={kept} air={spanAir} crate={crateGot} held={held != null} live={BreakDebris.LiveColliding}", "combat");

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
