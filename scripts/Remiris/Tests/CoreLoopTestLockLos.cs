using System.Threading.Tasks;
using Godot;
using Remiris.Field;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Lock-on uses a physics ray. A solid body between the camera and the target blocks it.</summary>
public partial class CoreLoopTest
{
    async Task LockLineOfSightTest()
    {
        var dummy = _main.GetNode<TrainingDummy>("Dummies/DummyA");
        await WaitAlive(dummy);
        await AimFrom(new Vector3(0f, 0.05f, 9f), dummy.GlobalPosition + Vector3.Up);
        P.Lock.Release("test");
        bool open = P.Lock.Acquire() && P.Lock.Target == dummy;
        P.Lock.Release("test");

        var wall = new StaticBody3D { Name = "LockLosWall" };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(6f, 4f, 0.6f) } });
        _main.AddChild(wall);
        var eye = P.Cam.Camera.GlobalPosition;
        var aim = LockOn.AimPoint(dummy);
        wall.GlobalPosition = eye.Lerp(aim, 0.45f);
        wall.LookAt(aim, Vector3.Up);
        await Frames(2);
        bool blocked = !P.Lock.Acquire();
        P.Lock.Release("test");
        wall.QueueFree();
        await Frames(1);

        Check(open && blocked,
            "lock-on acquires a clear dummy and refuses one hidden behind a solid wall",
            $"open={open} blocked={blocked} target={P.Lock.Target?.Name}",
            "locklos");
    }
}
