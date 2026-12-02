using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Levels;

namespace Remiris.Tests;

/// <summary>v9.0 (OPTION): the central region's overworld greybox. Tag: levels.</summary>
public partial class CoreLoopTest
{
    float? RayDown(Vector3 from, float len)
    {
        var hit = GetViewport().FindWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, from + Vector3.Down * len));
        return hit.Count > 0 ? ((Vector3)hit["position"]).Y : null;
    }

    async Task OverworldTests(Vector3 origin)
    {
        // ---- 21. the central region
        var ow = Blockout.Build(this, "overworld_central", origin, null, spawnFoes: false);
        await Frames(3);
        var k = (OverworldKit)ow.Kit;
        Vector3 L(Vector3 world) => ow.ToLocal(world);
        float gy = ow.ToGlobal(Vector3.Zero).Y;
        bool data = ow.Data.Errors.Count == 0 && ow.Data.OpenScale;
        bool city = k.Gates.Count == 4 && k.Districts.Count == 7 && RayDown(ow.Start + Vector3.Up * 3f, 10f) is { } sy && Mathf.Abs(sy - gy) < 0.5f;
        // the river leaves the south gate and reaches the sea; the lake is north; the castle and pond west; the mountains west of them
        bool river = k.River.Count > 2 && k.River[0].Z < k.CityRadius && k.River[^1].Z > k.SeaAt && k.River.Zip(k.River.Skip(1)).All(p => p.Second.Z > p.First.Z);
        bool lake = k.LakeAt.Y < -k.CityRadius && ow.Markers.Count >= 0 && k.FindChild("Dam", false, false) != null;
        bool west = k.CastleAt.X < -k.CityRadius && k.PondAt.X < -k.CityRadius && k.RidgeX < k.CastleAt.X;
        var peak = k.Peaks.First();
        bool solidPeak = RayDown(peak.GlobalPosition + Vector3.Up * 400f, 900f) is { } py && py > gy + 50f;
        var space = GetViewport().FindWorld3D().DirectSpaceState;
        bool Blocked(Vector3 a, Vector3 b) => space.IntersectRay(PhysicsRayQueryParameters3D.Create(a, b)).Count > 0;
        var south = k.Gates["south"] + Vector3.Up * 2f;
        bool walled = !Blocked(south + Vector3.Forward * 15f, south + Vector3.Back * 15f)
                      && Blocked(south + Vector3.Right * 60f + Vector3.Forward * 15f, south + Vector3.Right * 60f + Vector3.Back * 15f);
        // the boat rows across; the tower door goes to the ring tower
        k.Feet = k.BoatAt; k.Step(0.1f, true);
        bool rowed = k.OnIsland && k.Feet.Value.DistanceTo(k.IslandAt) < 45f;
        bool toTower = false; k.ToTower += () => toTower = true;
        k.Feet = k.TowerDoor; k.Step(0.1f);
        bool tower = toTower;
        bool seaFar = k.River[^1].Z - L(ow.Start).Z > 2500f;
        ow.QueueFree(); await Frames(2);
        Check(data && city && river && lake && west && solidPeak && walled && rowed && tower && seaFar,
            "levels (overworld): the central region builds on the loader from Oriid's map: the walled city in the centre with four gates and seven districts, the river out of the south gate to the sea on the horizon, the great lake and its dam to the north, the Old Castle and its pond with the island castle to the west, solid mountains beyond; the boat rows to the island and the ring tower's door leads to the tower climb",
            $"data={data} city={city} river={river} lake={lake} west={west} peak={solidPeak} walls={walled} boat={rowed} tower={tower} sea={seaFar}", "levels");
    }
}
