using System.Threading.Tasks;
using Godot;
using Remiris.Characters;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>--powers: each power's full-charge pose and release pose on the player rig. Saves to user://shots_powers/.
/// Run: xvfb-run -a godot --rendering-driver opengl3 --path . res://tests/screenshots.tscn -- --no-capture --powers</summary>
public partial class ScreenshotDirector
{
    async Task PowerShots()
    {
        DisplayServer.WindowSetSize(new Vector2I(640, 720));
        GetWindow().Size = new Vector2I(640, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_powers");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        P.Movement.Teleport(Remiris.Debugging.TestRoom.SetupPad, 0f);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand); P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        await Frames(30);
        var cam = new Camera3D { Fov = 40f };
        _main.AddChild(cam);
        cam.MakeCurrent();
        P.Cam?.SetProcess(false);
        var offset = new Vector3(-2.6f, 0.3f, -2.9f);
        foreach (var p in System.Enum.GetValues<Polarity>())
        {
            string id = CastPoses.For(p).Id;
            foreach (bool release in new[] { false, true })
            {
                P.Rig.DebugCastPose = p; P.Rig.DebugCastRelease = release;
                for (int i = 0; i < 24; i++)
                {
                    var at = P.GlobalPosition + new Vector3(0, 1.25f, 0);
                    cam.GlobalPosition = at + P.GlobalBasis * offset;
                    cam.LookAt(at, Vector3.Up);
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                }
                RenderingServer.ForceDraw();
                GetViewport().GetTexture().GetImage().SavePng($"{dir}/{id}_{(release ? "2_release" : "1_charge")}.png");
                GD.Print($"[power-shot] {id} {(release ? "release" : "charge")} pose={P.Rig.Pose}");
            }
        }
        P.Rig.DebugCastPose = null;

        // 12/13 flair: a strip per power from behind the shoulder: the circle opening, half and full charge, the peak,
        // the power in flight (shot, beam, pull field or wave), and where it lands with the world's answer. Saved as
        // <power>_flair_1..6.png; tools/flair_strips.sh turns them into strips and slow GIFs.
        var shoulder = new Vector3(0.9f, 0.55f, 2.6f);
        async Task Snap(string file, int frames = 6)
        {
            for (int i = 0; i < frames; i++)
            {
                var at = P.GlobalPosition + new Vector3(0, 1.3f, 0);
                cam.GlobalPosition = at + P.GlobalBasis * shoulder;
                cam.LookAt(at + P.GlobalBasis * new Vector3(0f, 0f, -4f), Vector3.Up);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            RenderingServer.ForceDraw();
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{file}");
        }
        var fwd = -(P.GlobalBasis.Z);
        foreach (var p in System.Enum.GetValues<Polarity>())
        {
            string id = CastPoses.For(p).Id;
            P.Rig.DebugCastPose = p; P.Rig.DebugCastRelease = false;
            float[] charges = { 0.15f, 0.55f, 1f };
            for (int k = 0; k < 3; k++) { P.Rig.DebugCastCharge = charges[k]; await Snap($"{id}_flair_{k + 1}.png", k == 0 ? 8 : 20); }
            var hand = P.Rig.HandR != null ? P.Rig.HandR.GlobalTransform * new Vector3(0f, -0.26f, 0f) : P.GlobalPosition + Vector3.Up * 1.3f;
            P.Rig.DebugCastPose = null;
            Remiris.Field.FxPulse.DebugHoldK = 0.12f;
            var peak = Remiris.Field.PowerFlair.Release(_main, hand, fwd, p, 1f);
            await Snap($"{id}_flair_4.png", 5);
            peak?.QueueFree();
            Remiris.Field.FxPulse.DebugHoldK = null;
            var land = P.GlobalPosition + fwd * 8f + Vector3.Up * 0.05f;
            Node3D flight = null;
            switch (p)
            {
                case Polarity.Thermal or Polarity.Kinetic or Polarity.Electrostatic:
                    {
                        var shot = new Remiris.Field.PyreShot { Charge = 0.8f, Bar = 0.8f, Cold = p == Polarity.Kinetic, Volt = p == Polarity.Electrostatic, VisualOnly = true, Velocity = fwd * 9f, Range = 30f, TopLevel = true };
                        _main.AddChild(shot);
                        shot.GlobalPosition = hand;
                        for (int i = 0; i < 18; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                        await Snap($"{id}_flair_5.png", 1);
                        flight = shot;
                        break;
                    }
                case Polarity.Luminous:
                    Remiris.Field.BeamFx.DebugHoldK = 0.18f;
                    flight = Remiris.Field.PowerFlair.Beam(_main, hand, land + Vector3.Up * 0.9f, p, heavy: true);
                    await Snap($"{id}_flair_5.png", 6);
                    Remiris.Field.BeamFx.DebugHoldK = null;
                    break;
                case Polarity.Gravitational:
                    {
                        var holder = new Node3D { TopLevel = true };
                        _main.AddChild(holder);
                        holder.GlobalPosition = land + Vector3.Up * 0.6f;
                        Remiris.Field.PowerFlair.PullField(holder, 3.5f, 9f);
                        await Snap($"{id}_flair_5.png", 40);
                        flight = holder;
                        break;
                    }
                case Polarity.Resonant:
                    Remiris.Field.FxPulse.DebugHoldK = 0.35f;
                    flight = Remiris.Field.PowerFlair.ThrumWave(_main, P.GlobalPosition + Vector3.Up, fwd, 10f);
                    await Snap($"{id}_flair_5.png", 6);
                    Remiris.Field.FxPulse.DebugHoldK = null;
                    break;
                default:   // Aqua: its water leaves the hand in a lob; show the throw's spray mid-air
                    {
                        var tr = Remiris.Field.PowerFlair.Trail(p, 0.3f);
                        var holder = new Node3D { TopLevel = true };
                        _main.AddChild(holder); holder.AddChild(tr);
                        var ball = Remiris.Field.PowerLook.Hand(p); holder.AddChild(ball); ball.Scale = Vector3.One * 1.8f;
                        for (int i = 0; i < 20; i++) { holder.GlobalPosition = hand + fwd * (0.3f * i) + Vector3.Up * Mathf.Sin(i * 0.15f) * 0.8f; await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
                        await Snap($"{id}_flair_5.png", 1);
                        flight = holder;
                        break;
                    }
            }
            if (flight != null && IsInstanceValid(flight)) flight.QueueFree();
            // where it lands, and the world's answer
            Remiris.Field.FxPulse.DebugHoldK = 0.3f;
            var burst = Remiris.Field.PolarityFx.Burst(_main, land, p, false, 1.2f);
            Remiris.Field.WorldFlair.DebugAll = true;
            Remiris.Field.FxPulse world = p switch
            {
                Polarity.Thermal => Remiris.Field.PowerFlair.Catch(_main, land + fwd * 1.2f),
                Polarity.Kinetic => Remiris.Field.PowerFlair.FrostCrack(_main, land, 14),
                Polarity.Electrostatic => Remiris.Field.PowerFlair.GroundArcs(_main, land, 12),
                Polarity.Aqua => Remiris.Field.PowerFlair.Hiss(_main, land + fwd * 0.8f, splash: true),
                Polarity.Gravitational => Remiris.Field.PowerFlair.Pop(_main, land + Vector3.Up * 0.6f, 3.5f, big: true),
                _ => null,
            };
            Remiris.Field.WorldFlair.DebugAll = false;
            await Snap($"{id}_flair_6.png", 10);
            burst?.QueueFree(); world?.QueueFree();
            Remiris.Field.FxPulse.DebugHoldK = null;
            GD.Print($"[power-shot] {id} flair strip");
            await Frames(20);
        }
        P.Rig.DebugCastCharge = 1f;

        // impacts: each power's burst held a third of the way through its life, on open floor
        Remiris.Field.FxPulse.DebugHoldK = 0.3f;
        var spot = P.GlobalPosition + P.GlobalBasis * new Vector3(0f, 0.05f, -9f);
        foreach (var p in System.Enum.GetValues<Polarity>())
        {
            var fx = Remiris.Field.PolarityFx.Burst(_main, spot, p, false, 1.3f);
            for (int i = 0; i < 14; i++)
            {
                cam.GlobalPosition = spot + new Vector3(2.4f, 1.5f, 3.2f);
                cam.LookAt(spot + Vector3.Up * 0.8f, Vector3.Up);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            RenderingServer.ForceDraw();
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{CastPoses.For(p).Id}_3_impact.png");
            GD.Print($"[power-shot] {CastPoses.For(p).Id} impact parts={Remiris.Field.PowerLook.LastImpactParts}");
            fx.QueueFree();
            await Frames(2);
        }
        // v10 grounded (12/10): the same impacts where it is wet, dry or windy
        foreach (var (p, tag, wet, dry, wind) in new (Polarity, string, bool, bool, Vector2)[] {
            (Polarity.Thermal, "wet", true, false, Vector2.Zero), (Polarity.Thermal, "dry_wind", false, true, new Vector2(1f, 0f)),
            (Polarity.Electrostatic, "wet", true, false, Vector2.Zero), (Polarity.Kinetic, "wet", true, false, Vector2.Zero) })
        {
            Remiris.Field.PowerLook.ForceWet = wet; Remiris.Field.PowerLook.ForceDry = dry; Remiris.Field.PowerLook.ForceWind = wind;
            var fx = Remiris.Field.PolarityFx.Burst(_main, spot, p, false, 1.3f);
            for (int i = 0; i < 14; i++)
            {
                cam.GlobalPosition = spot + new Vector3(2.4f, 1.5f, 3.2f);
                cam.LookAt(spot + Vector3.Up * 0.8f, Vector3.Up);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            RenderingServer.ForceDraw();
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{CastPoses.For(p).Id}_4_{tag}.png");
            GD.Print($"[power-shot] {CastPoses.For(p).Id} {tag} conditions={Remiris.Field.PowerLook.LastConditions}");
            fx.QueueFree();
            await Frames(2);
        }
        Remiris.Field.PowerLook.ForceWet = Remiris.Field.PowerLook.ForceDry = null; Remiris.Field.PowerLook.ForceWind = null;
        Remiris.Field.FxPulse.DebugHoldK = null;

        // a foe winding up a cast at the player: ring on the ground, the power's shape overhead
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        await Frames(4);
        var here = P.GlobalPosition;
        int n = 0;
        foreach (var p in new[] { Polarity.Thermal, Polarity.Resonant })
        {
            var foe = Remiris.AI.EnemyAI.Spawn(_main, "cultist", here + P.GlobalBasis * new Vector3(n == 0 ? 0f : 0.5f, 0.05f, -7f), 0f);
            await Frames(6);
            foe.Freeze_(true);
            var cast = Remiris.AI.EnemyCaster.Attach(foe, p);
            cast.Manual = true; cast.DebugHoldAt = 0.7f;
            cast.Begin();
            for (int i = 0; i < 16; i++)
            {
                cam.GlobalPosition = here + P.GlobalBasis * new Vector3(4.5f, 3.4f, 4.2f);
                cam.LookAt(here + P.GlobalBasis * new Vector3(0f, 0.9f, -3.2f), Vector3.Up);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            RenderingServer.ForceDraw();
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/foe_cast_{CastPoses.For(p).Id}.png");
            GD.Print($"[power-shot] foe cast {CastPoses.For(p).Id} casting={cast.Casting}");
            foe.QueueFree();
            await Frames(4);
            n++;
        }
    }
}
