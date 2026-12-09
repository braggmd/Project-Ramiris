using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>v10 polish (12/09): the combat camera no longer clips. Foes walking between the player and the camera don't
/// shove the boom in, a wall at the shoulder pulls the shoulder offset in, and the boom probes with a sphere.
/// Floating district and arena names are a dev aid only. Tag: campolish.</summary>
public partial class CoreLoopTest
{
    async Task CameraPolishTests()
    {
        ReleaseAll();
        var cam = P.Cam;
        await Place(new Vector3(-60f, 0.05f, 60f), 0f, 20);
        cam.SetPitch(0f);
        await Frames(30);
        float clear = cam.Arm.GetHitLength();
        bool sphere = cam.Arm.Shape is SphereShape3D s && Mathf.IsEqualApprox(s.Radius, Constants.CameraProbeRadius);

        // a foe right behind the player, in the boom's path
        var back = P.GlobalTransform.Basis.Z.Normalized();
        var foe = EnemyAI.Spawn(_main, "thrall_hulk", P.GlobalPosition + back * 1.8f + P.GlobalTransform.Basis.X * 0.6f, 0f);
        foe.Freeze_(true);
        cam.RefreshExclusions();
        await Frames(10);
        float withFoe = cam.Arm.GetHitLength();
        foe.QueueFree();
        Check(sphere && clear > Constants.CameraBoomLength * 0.9f && withFoe > Constants.CameraBoomLength * 0.9f && cam.BodiesIgnored >= 1,
            "campolish the boom probes with a sphere, and a foe standing between the player and the camera doesn't shove the camera in",
            $"sphere={sphere} clear={clear:0.00} withFoe={withFoe:0.00} ignored={cam.BodiesIgnored}", "campolish");

        // a wall at the right shoulder
        await Frames(2);
        var wall = new StaticBody3D { Name = "CamPolishWall" };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.4f, 4f, 4f) } });
        _main.AddChild(wall);
        wall.GlobalPosition = P.GlobalPosition + P.GlobalTransform.Basis.X * 0.6f + Vector3.Up * 2f;
        float room0 = cam.ShoulderRoom;
        await Frames(20);
        float roomWall = cam.ShoulderRoom;
        wall.QueueFree();
        await Frames(90);
        Check(room0 > 0.95f && roomWall < 0.6f && cam.ShoulderRoom > 0.9f,
            "campolish a wall at the shoulder pulls the over-the-shoulder offset in at once, and it eases back out when clear",
            $"before={room0:0.00} atWall={roomWall:0.00} after={cam.ShoulderRoom:0.00}", "campolish");

        // floating names: none in a player's game
        bool devWas = Remiris.Core.DevFlag.On;
        Remiris.Core.DevFlag.Force(false);
        var arena = Remiris.Story.Arena.Get(_main, "crane_yard");
        await Frames(2);
        bool hidden = true;
        foreach (var n in arena.FindChildren("*", "Label3D", true, false)) if (n is Label3D l && l.Visible) hidden = false;
        Remiris.Core.DevFlag.Force(devWas);
        Check(hidden, "campolish an arena's floating place name is hidden outside --dev", $"hidden={hidden}", "campolish");
        await Frames(2);
    }
}
