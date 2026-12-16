using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Levels;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>12/16 playtest bots: the fight bot finished the Thrum labyrinth, went under the plaza in a later fight and
    /// never came back: the player's return point was still the Keeper hall's entry, the labyrinth was gone, so each respawn
    /// dropped the body into nothing and the fall line respawned it again. Two guards: a level that leaves the tree hands
    /// back the return point the player had before it, and a respawn onto a point with no ground under it uses the last
    /// floor the player stood on.</summary>
    async Task ReturnPointTests()
    {
        const string tag = "returnpoint";
        var start = P.GlobalPosition; float yaw = P.Rotation.Y;
        bool lock0 = P.CutsceneLock; P.CutsceneLock = false;
        // its own floor, far from whatever the tests before it left standing (and at height 0: the fall line is absolute)
        var home = new Vector3(4000f, 0f, -4000f);
        var homeFloor = new StaticBody3D { Name = "ReturnPointHomeFloor" };
        homeFloor.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(12f, 1f, 12f) } });
        AddChild(homeFloor);
        homeFloor.GlobalPosition = home + new Vector3(0f, -0.5f, 0f);
        await Frames(2);
        P.TeleportTo(home + Vector3.Up * 0.05f, yaw);
        P.Velocity = Vector3.Zero;
        for (int i = 0; i < 30 && !P.IsOnFloor(); i++) await Frames(1);
        await Frames(4);   // the last floor stood on is noted
        var ret0 = P.ReturnPoint; float retYaw0 = P.ReturnYaw;
        P.SetReturnPoint(home + Vector3.Up * 0.05f, yaw);
        var before = P.ReturnPoint;

        // ---- a level sets room entries as return points; when it goes, the earlier point comes back
        int handed0 = Blockout.ReturnPointsHandedBack;
        var lv = Blockout.Build(this, "pyre", new Vector3(4000f, 60f, -5000f), P, spawnFoes: false);
        await Frames(2);
        var first = lv.Data.Rooms.First();
        var entry = lv.Entry(first.Id);
        lv.Track(entry, 0.016f);
        bool set = P.ReturnPoint.DistanceTo(entry) < 0.05f && lv.HoldsReturnPoint();
        P.SetReturnPoint(entry + new Vector3(0f, 0.05f, 2.5f), 0f);   // a zone's first-visit point, a few steps into the room
        bool zoneHeld = lv.HoldsReturnPoint();
        lv.QueueFree();
        await Frames(3);
        bool back = P.ReturnPoint.DistanceTo(before) < 0.05f && Blockout.ReturnPointsHandedBack == handed0 + 1;
        Check(set && zoneHeld && back,
            "return point: a level's room entry is the player's return point while it stands, and when the level is taken down the player gets back the point they had before it",
            $"set={set} zoneHeld={zoneHeld} back={back} (now {P.ReturnPoint}, before {before}, entry {entry}, handed {Blockout.ReturnPointsHandedBack - handed0})", tag);

        // ---- a return point over nothing: the respawn lands on the last floor stood on, not in the fall
        int rescues0 = P.ReturnPointRescues;
        var nowhere = new Vector3(4000f, 0f, -4300f);
        bool voidSeen = !P.GroundUnder(nowhere) && P.GroundUnder(home);
        P.SetReturnPoint(nowhere, 0f);
        P.Respawn();
        await Frames(6);
        bool rescued = P.ReturnPointRescues == rescues0 + 1 && (P.GlobalPosition - home).Length() < 3f && P.GlobalPosition.Y > home.Y - 1.5f;
        // a good return point is left alone
        var spot = home + new Vector3(1.5f, 0.05f, 0f);
        P.SetReturnPoint(spot, yaw);
        P.Respawn();
        await Frames(4);
        bool kept = P.ReturnPointRescues == rescues0 + 1 && (P.GlobalPosition - spot).Length() < 1.5f;
        Check(voidSeen && rescued && kept,
            "return point: a respawn whose point has no ground under it puts the player on the last floor they stood on (no endless fall), and a point with ground is used as it is",
            $"voidSeen={voidSeen} rescued={rescued} (at {P.GlobalPosition}, home {home}, rescues {P.ReturnPointRescues - rescues0}) kept={kept}", tag);

        // ---- a fall out of the world a long way from the return point comes back to the floor stood on a moment before
        P.TeleportTo(home, yaw);
        for (int i = 0; i < 50; i++) { P.Velocity = Vector3.Zero; await Frames(1); }   // the floor here is noted (twice, half a second apart)
        var farFloor = new StaticBody3D { Name = "ReturnPointFarFloor" };
        farFloor.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(6f, 1f, 6f) } });
        AddChild(farFloor);
        farFloor.GlobalPosition = home + new Vector3(0f, -0.5f, -400f);
        await Frames(2);
        var farPoint = home + new Vector3(0f, 0.05f, -400f);
        bool farHasGround = P.GroundUnder(farPoint);
        P.SetReturnPoint(farPoint, yaw);
        int falls0 = P.FellOut, backs0 = P.FallsBackToFloor;
        P.GlobalPosition = new Vector3(home.X, -45f, home.Z);   // under the fall line
        await Frames(6);
        bool backToFloor = P.FellOut == falls0 + 1 && P.FallsBackToFloor == backs0 + 1 && (P.GlobalPosition - home).Length() < 3f && P.ReturnPoint.DistanceTo(farPoint) < 0.05f;
        // near the return point, a fall uses the return point
        P.SetReturnPoint(spot, yaw);
        P.GlobalPosition = new Vector3(home.X, -45f, home.Z);
        await Frames(6);
        bool nearUsesPoint = P.FellOut == falls0 + 2 && P.FallsBackToFloor == backs0 + 1 && (P.GlobalPosition - spot).Length() < 1.5f;
        farFloor.QueueFree();
        Check(farHasGround && backToFloor && nearUsesPoint,
            "return point: a fall out of the world far from the return point comes back to the floor stood on a moment before (the fight it fell out of can go on), and a fall near the return point uses it",
            $"farGround={farHasGround} backToFloor={backToFloor} (at {P.GlobalPosition}, falls {P.FellOut - falls0}, backs {P.FallsBackToFloor - backs0}) near={nearUsesPoint}", tag);

        homeFloor.QueueFree();
        P.TeleportTo(start, yaw);
        P.SetReturnPoint(ret0, retYaw0);
        P.CutsceneLock = lock0;
        await Frames(2);
    }
}
