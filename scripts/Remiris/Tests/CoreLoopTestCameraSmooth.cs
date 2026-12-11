using System.Threading.Tasks;
using Godot;

using Remiris.Shared;
using Remiris.Player;
using Remiris.Core;

namespace Remiris.Tests;

/// <summary>v10 camera feel (Oriid 12/11: "choppy and jittery ... low quality"; "It shouldn't change my camera angle" when
/// healing). Draw-frame smoothing of the rig and model, a boom that pulls in at once and eases out, an eased lock-on turn,
/// the stick curve, and no lock pull while water is held. Tag: camsmooth.</summary>
public partial class CoreLoopTest
{
    async Task CameraSmoothTests()
    {
        const string tag = "camsmooth";
        ReleaseAll();
        P.Lock.Release("camsmooth");
        var cam = P.Cam;
        RemirisCamera.Interpolate = true;
        await Place(new Vector3(-60f, 0.05f, 60f), 0f, 20);

        // ---- running: the drawn frame sits between the last two physics steps (rig and model), never more than one step
        int smooth0 = cam.SmoothFrames;
        Input.ActionPress(InputActions.MoveForward);
        await Frames(40);
        var vis = P.GetNode<Node3D>("Visual");
        float step = Constants.SprintSpeed / 60f + 0.05f;
        float off = new Vector3(cam.RenderOffset.X, 0f, cam.RenderOffset.Z).Length(), visOff = vis.Position.Length();
        bool smoothed = cam.SmoothFrames - smooth0 >= 30 && off > 0.01f && off <= step && visOff > 0.01f && visOff <= step;
        Input.ActionRelease(InputActions.MoveForward);
        RemirisCamera.Interpolate = false;
        await Frames(3);
        bool offClean = cam.RenderOffset == Vector3.Zero && vis.Position == Vector3.Zero && Mathf.IsZeroApprox(cam.Rotation.Y);
        RemirisCamera.Interpolate = true;
        Check(smoothed && offClean,
            "camsmooth running: the camera rig and the player's model are drawn between the last two physics steps (no judder), within one step; off = no offsets",
            $"frames={cam.SmoothFrames - smooth0} rigOff={off:0.000} visOff={visOff:0.000} max={step:0.000} offClean={offClean}", tag);

        // ---- a teleport is a cut, not a slide
        int snaps0 = cam.Snaps;
        P.Movement.Teleport(P.GlobalPosition + new Vector3(30f, 0f, 0f), P.Rotation.Y);
        await Frames(2);
        Check(cam.RenderOffset.Length() < 0.4f,
            "camsmooth a teleport cuts straight to the new place (nothing is smoothed across it)",
            $"offset={cam.RenderOffset.Length():0.000} snaps={cam.Snaps - snaps0}", tag);
        await Place(new Vector3(-60f, 0.05f, 60f), 0f, 20);

        // ---- the boom: in at once behind a wall, then eases back out
        var back = P.GlobalTransform.Basis.Z.Normalized();
        var wall = new StaticBody3D { Name = "CamSmoothWall" };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(6f, 6f, 0.4f) } });
        _main.AddChild(wall);
        wall.GlobalPosition = P.GlobalPosition + back * 2.2f + Vector3.Up * 2f;
        wall.LookAt(wall.GlobalPosition + back, Vector3.Up);
        await Frames(2);
        float hitIn = cam.Arm.GetHitLength(), shownIn = cam.ShownBoom;
        wall.QueueFree();
        await Frames(4);
        float hitOut = cam.Arm.GetHitLength(), shownEasing = cam.ShownBoom;
        await Frames(120);
        float shownLater = cam.ShownBoom;
        Check(hitIn < Constants.CameraBoomLength * 0.8f && shownIn <= hitIn + 0.01f && shownEasing < hitOut - 0.2f && shownLater > cam.Arm.GetHitLength() - 0.05f,
            "camsmooth the boom pulls in at once behind a wall (never clips) and eases back out when clear (no pumping)",
            $"hitIn={hitIn:0.00} shownIn={shownIn:0.00} hitOut={hitOut:0.00} easing={shownEasing:0.00} later={shownLater:0.00}", tag);

        // ---- lock-on: an eased turn (big steps first, smaller as it arrives), not a fixed-speed snap
        var dummy = MakeDummy("CamSmoothDummy", P.GlobalPosition + new Vector3(0f, 0.4f, -8f), 60f);
        dummy.Freeze = true;
        await Frames(3);
        P.AimAt(dummy.GlobalPosition + Vector3.Up);
        await Frames(2);
        bool locked = P.Lock.Acquire();
        P.RotateY(1.0f);
        float Err() { var to = dummy.GlobalPosition - P.GlobalPosition; return Mathf.Abs(Mathf.Wrap(Mathf.Atan2(-to.X, -to.Z) - P.Rotation.Y, -Mathf.Pi, Mathf.Pi)); }
        float e0 = Err();
        await Frames(2);
        float e2 = Err();
        await Frames(8);
        float e10 = Err();
        await Frames(4);
        float e14 = Err();
        await Frames(60);
        float eEnd = Err();
        float first = (e0 - e2) / 2f, late = (e10 - e14) / 4f;
        Check(locked && first > late * 1.5f && late > 0f && eEnd < Mathf.DegToRad(2f),
            "camsmooth lock-on eases the view onto the target (fast when far, gentle at the end) and settles on it",
            $"locked={locked} err0={Mathf.RadToDeg(e0):0.0} e2={Mathf.RadToDeg(e2):0.0} e10={Mathf.RadToDeg(e10):0.0} e14={Mathf.RadToDeg(e14):0.0} end={Mathf.RadToDeg(eEnd):0.0} deg", tag);

        // ---- healing: holding water never steers the view, even locked
        var c = P.Caster;
        c.AbortCast();
        bool unlimited = DebugSettings.UnlimitedPowers;
        DebugSettings.UnlimitedPowers = true;
        c.SetHands(Polarity.Aqua, Polarity.Aqua);
        if (!P.Lock.Locked) P.Lock.Acquire();
        P.RotateY(0.8f);
        float yaw0 = P.Rotation.Y, pitch0 = cam.Pitch;
        int still0 = P.LockHeldStill;
        float trauma0 = cam.Trauma;
        Input.ActionPress(InputActions.HandRight);
        await Frames(20);
        float turned = Mathf.Abs(Mathf.Wrap(P.Rotation.Y - yaw0, -Mathf.Pi, Mathf.Pi));
        bool held = P.LockHeldStill > still0;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        bool noShake = cam.Trauma <= trauma0 + 0.001f;
        c.AbortCast();
        DebugSettings.UnlimitedPowers = unlimited;
        P.Lock.Release("camsmooth");
        dummy.QueueFree();
        Check(held && turned < 0.01f && Mathf.Abs(cam.Pitch - pitch0) < 0.01f && noShake,
            "camsmooth raising an arm to heal (water held) doesn't move the camera: no lock pull, no cast shake",
            $"held={held} turned={Mathf.RadToDeg(turned):0.00} deg pitch={cam.Pitch - pitch0:0.000} trauma={trauma0:0.000}->{cam.Trauma:0.000}", tag);

        // ---- the right stick: a curve (half tilt turns well under half speed) that eases in; full tilt unchanged
        var half = P.ShapeLook(new Vector2(0.5f, 0f), 1f);
        for (int i = 0; i < 30; i++) half = P.ShapeLook(new Vector2(0.5f, 0f), 1f / 60f);
        P.ShapeLook(Vector2.Zero, 1f);
        var firstFull = P.ShapeLook(new Vector2(1f, 0f), 1f / 60f);
        var full = firstFull;
        for (int i = 0; i < 30; i++) full = P.ShapeLook(new Vector2(1f, 0f), 1f / 60f);
        P.ShapeLook(Vector2.Zero, 1f);
        Check(half.X < 0.42f && half.X > 0.25f && full.X > 0.98f && firstFull.X < 0.6f,
            "camsmooth the look stick has a response curve (fine small moves, full tilt unchanged) and eases in over a few frames",
            $"half={half.X:0.00} full={full.X:0.00} firstFrame={firstFull.X:0.00}", tag);

        // ---- speed widens the view a little at a sprint
        Input.ActionPress(InputActions.MoveForward); Input.ActionPress(InputActions.Sprint);
        await Frames(90);
        float fovRun = cam.SpeedFovNow;
        ReleaseAll();
        await Frames(120);
        Check(fovRun > Constants.CameraSpeedFov * 0.6f && cam.SpeedFovNow < 0.5f,
            "camsmooth the view widens a little at a sprint and settles back when standing (reads faster)",
            $"sprint={fovRun:0.00} deg rest={cam.SpeedFovNow:0.00}", tag);
        await Frames(2);
    }
}
