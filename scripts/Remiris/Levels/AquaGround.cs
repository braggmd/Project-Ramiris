using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31: the Shallows' reefs. The flat is a chain of lagoons now, shut in by reef, and each way on is the site's:
/// the coral ahead of the pool parts for the healed crab; the only way over the second reef is the high ledge in hall A, and the water
/// lifts the player to it; the weeping door stands in the third; the channel is pinched six times and sludge plugs every neck; the
/// count's door and the tide gate are the only gaps in the last two. A wave that comes back carries whoever is in it out again.</summary>
public partial class AquaKit
{
    public const float WaterRise = 2.6f, HallTurn = 3f, CurrentPush = 4.2f, WaveDeep = 10f, WaveWash = 9f, NeckWide = 4f;   // PROTOTYPE: metres a second, seconds between two turns of the water, metres
    static readonly Vector2[] West = Pts(0, -32, -28, -24, -46, 8, -46, 48, -60, 96, -60, 152, -72, 190, -70, 230, -52, 268, -46, 302, -42, 358, -58, 400, -54, 460, -66, 508, -58, 560, -64, 625, -56, 695, -38, 742, 0, 764);
    static readonly Vector2[] East = Pts(0, -32, 28, -24, 50, 8, 46, 48, 62, 100, 58, 152, 52, 190, 54, 230, 48, 268, 46, 302, 40, 358, 56, 396, 54, 460, 62, 512, 56, 560, 60, 622, 58, 695, 40, 742, 0, 764);
    AnimatableBody3D _lift; float _liftY, _sinceTurn = 99f; MeshInstance3D _hallB, _crack, _waveLook; Node3D _armL, _armR, _crab; readonly List<Node3D> _heaps = new(); bool _washing;
    /// <summary>How high hall A's water stands and bears a body (0 = drained).</summary>
    public float LiftY => _liftY;
    public bool Washing => _washing;
    public AnimatableBody3D Bears => _lift;
    const float LiftDeep = 6.4f;   // the water fills the hall to its floor: nobody walks in under it

    void BuildGround()
    {
        if (Room("aqua_r6") == null || Level.Data.Keeper == null) return;
        Wall("West", West); Wall("East", East);
        // 1: coral grown across the way, until the crab is well
        Wall("Reef1W", Pts(-46, 48, -5, 48)); Wall("Reef1E", Pts(5, 48, 47, 48)); Stop("a1_arms", new(0f, 7f, 48f), new(10.4f, 15f, 2.4f));
        // 2: two halls. The ledge high in A is the way over; the reef is whole everywhere else
        const float t = 1.5f, zN = 152.75f, xL = -17.75f, xR = -2.25f; float sill = LevelTuning.HallFlooded - 0.5f;
        Wall("Reef2W", Pts(-61, zN, xL, zN)); Wall("Reef2E", Pts(xR, zN, 59, zN));
        Wall("HallW", Pts(xL, 126.5f, xL, zN), t); Wall("HallE", Pts(xR, 126.5f, xR, zN), t); Wall("HallS1", Pts(xL, 127.25f, -12.2f, 127.25f), t); Wall("HallS2", Pts(-7.8f, 127.25f, xR, 127.25f), t);
        Wall("HallB1", Pts(17.75f, 128, 17.75f, zN), t);
        Stop("a2_sill", new(-10f, sill * 0.5f, zN), new(15.6f, sill, t)); foreach (float s in new[] { -1f, 1f }) Stop(s < 0f ? "a2_sideW" : "a2_sideE", new(-10f + s * 4.95f, FenceHigh * 0.5f, zN), new(5.9f, FenceHigh, t));
        Stop("a2_shutter", new(-10f, (sill + FenceHigh) * 0.5f + 0.2f, zN), new(4.1f, FenceHigh - sill - 0.4f, 0.8f));
        _lift = new AnimatableBody3D { Name = "HallWaterBears", SyncToPhysics = false }; _lift.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(13.9f, LiftDeep, 23.9f) } }); GroundRoot().AddChild(_lift); SetLift(0f);
        var down = Ribbon("HallShelf", new Vector3[] { new(-10f, sill + 0.4f, 153.3f), new(-10f, sill + 0.38f, 154.6f), new(-11f, 3f, 163f), new(-13f, 0.2f, 173f), new(-13.3f, -0.12f, 174.4f) }, 2f, 7f);
        // 3: the weeping door
        Wall("Reef3W", Pts(-71, 230, -42, 230)); Wall("Reef3E", Pts(-38, 230, 55, 230)); Lintel("a3_lintel", -40f, 230f, 4f, 4f);
        // 4: the channel, pinched once in every length of it. The neck is what the sludge plugs
        Wall("Reef4W", Pts(-47, 302, -7, 302)); Wall("Reef4E", Pts(7, 302, 47, 302)); Wall("ChannelW", Pts(-7, 302, -7, 360)); Wall("ChannelE", Pts(7, 302, 7, 360));
        // the block-out also stood a row of six solid boxes across the middle, which nothing ever took away
        foreach (var (id, mark) in Level.Markers.Where(k => k.Key.StartsWith("a4_sludge_"))) foreach (var b in mark.FindChildren("*", "CSGShape3D", true, false).OfType<CsgShape3D>()) { b.UseCollision = false; b.Visible = false; }
        for (int i = 0; i < _segAt.Count; i++)
        {
            float z = NeckZ(i); foreach (float s in new[] { -1f, 1f }) Stop($"a4_fin{(s < 0f ? "W" : "E")}{i}", new(s * 3.85f, FenceHigh * 0.5f, z), new(3.7f, FenceHigh, 1.4f));
            Stop($"a4_neck{i}", new(0f, FenceHigh * 0.5f, z), new(NeckWide + 0.2f, FenceHigh, 1.2f));
        }
        // 5: the count
        Wall("Reef5W", Pts(-55, 460, -2, 460)); Wall("Reef5E", Pts(2, 460, 55, 460)); Lintel("a5_lintel", 0f, 460f, 4f, 4f);
        // 6: the gap the tide pours through, ten metres of it
        float half = (Obj("a6_wave")?.Num("width", 25f) ?? 25f) * 0.5f;
        Wall("Reef6W", Pts(-59, 560, -half, 560)); Wall("Reef6E", Pts(half, 560, 57, 560)); Wall("GapW", Pts(-half - 1.5f, 553, -half - 1.5f, 567)); Wall("GapE", Pts(half + 1.5f, 553, half + 1.5f, 567));
        Stop("a6_tide", new(0f, FenceHigh * 0.5f, 560f), new(half * 2f + 0.2f, FenceHigh, WaveDeep - 0.6f));
        if (_wave != null) { _wave.Size = new Vector3(half * 2f, 5f, WaveDeep); _wave.Position += Vector3.Up; }
        if (Drawn) DrawGround(down, half);
    }
    float NeckZ(int i) => ToLevel(_segAt[i]).Z - 2f;
    Vector3 ToLevel(Vector3 world) => Level.ToLocal(world);

    void SetLift(float y) { _liftY = y; if (_lift != null) _lift.Position = new Vector3(-10f, y - LiftDeep * 0.5f - (y < 0.05f ? 0.3f : 0f), 140f); }

    void DrawGround(List<Vector3> shelf, float half)
    {
        if (P != null || ForceLight) PlaceLight = RoadLight.Raise(Level, "azure_shallows");
        Floor(new Color("#8C7F68"));
        Marks(GroundLook.Bone); DrawFences(GroundLook.ReefWall, 1200);
        for (int s = 0; s < 2; s++)
        {   // the arms that part
            var arm = new Node3D { Name = s == 0 ? "ArmL" : "ArmR", Position = new Vector3(s == 0 ? -5f : 5f, 0f, 48f), Rotation = new Vector3(0f, s == 0 ? 0f : Mathf.Pi, 0f) }; GroundRoot().AddChild(arm);
            var m = new Mason(1400 + s); GroundLook.CoralArms(m, 5f, 6.4f); Lay(m, "Look", arm); if (s == 0) _armL = arm; else _armR = arm;
        }
        // hall A: the shelf the far side comes down by, and a rib over the ledge
        var h = new Mason(1410); for (int i = 0; i + 1 < shelf.Count; i++)
        {
            Vector3 a = shelf[i], b = shelf[i + 1], sa = GroundLook.Side(shelf, i) * 2f, sb = GroundLook.Side(shelf, i + 1) * 2f; var top = GroundLook.ReefPale.Darkened(0.12f); var low = GroundLook.ReefWet;
            foreach (float s in new[] { -1f, 1f }) { var v = new[] { a + sa * s, b + sb * s, (b + sb * s * 1.25f) with { Y = -0.1f }, (a + sa * s * 1.25f) with { Y = -0.1f } }; if (s < 0f) (v[0], v[1], v[2], v[3]) = (v[1], v[0], v[3], v[2]); h.Blend(v[1], v[0], v[3], v[2], top, top, low, low, Pat.Earth); h.Blend(v[0], v[1], v[2], v[3], top, top, low, low, Pat.Earth); }
            h.Blend(a - sa, a + sa, b + sb, b - sb, top, top, top, top, Pat.Earth); h.Blend(b - sb, b + sb, a + sa, a - sa, top, top, top, top, Pat.Earth);
        }
        GroundLook.ReefWall(h, Pts(-17.9f, 152.75f, -12.1f, 152.75f), 0f, 5.8f, 1.5f); GroundLook.ReefWall(h, Pts(-7.9f, 152.75f, -2.1f, 152.75f), 0f, 5.8f, 1.5f);
        if (Level.Geometry?.GetNodeOrNull<CsgCylinder3D>("Landmark") is { } lm) { var sp = new Mason(1405); GroundLook.Spire(sp, lm.Height); NotDrawn(lm); Lay(sp, "Spire", lm, 900f).Position = Vector3.Down * lm.Height * 0.5f; }
        if (Level.Markers.TryGetValue("a1_crab", out var crab)) { foreach (var c in crab.FindChildren("*", "CSGShape3D", true, false).OfType<CsgShape3D>()) NotDrawn(c); var cm = new Mason(1406); GroundLook.Crab(cm); _crab = new Node3D { Name = "Crab", Position = new Vector3(0f, 0.25f, 30f), Rotation = new Vector3(0f, 0.5f, 0.42f) }; GroundRoot().AddChild(_crab); Lay(cm, "Look", _crab); }
        h.Frame(new Vector3(-10f, 2.7f, 152.75f), 0f, () => h.Box(new(4.4f, 6.1f, 1.7f), Vector3.Zero, GroundLook.Reef, Pat.Earth, 0.6f, 1f));
        foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 4; i++) GroundLook.Rib(h, new(-10f + s * 8.4f, 4f, 131f + i * 6f), new(-s, 0f, 0f), 9f);
        foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 3; i++) GroundLook.Rib(h, new(10f + s * 7.4f, 0f, 133f + i * 7f), new(-s, 0f, 0f), 11f);
        Lay(h, "Halls");
        foreach (var b in GetChildren().OfType<CsgBox3D>().Where(b => b.Name == "HallAHighExit")) b.MaterialOverride = Mason.Wall(GroundLook.Bone.Darkened(0.2f), Pat.Earth);
        _hallB = new MeshInstance3D { Name = "HallBWater", Mesh = new BoxMesh { Size = new Vector3(14f, 0.5f, 24f) }, MaterialOverride = Water, Visible = false, Position = new Vector3(10f, 0.2f, 140f) }; GroundRoot().AddChild(_hallB);
        // the two doors in their reefs
        foreach (var (x, z, no) in new[] { (-40f, 230f, 0), (0f, 460f, 1) }) { var a = new Mason(1420 + no) { At = new Transform3D(Basis.Identity, new Vector3(x, 0f, z)) }; GroundLook.ReefArch(a, 4f, 4f); Lay(a, "Arch" + no); }
        var f = new Mason(1430); GroundLook.FaceDoor(f, 4f, 4f, 0.6f); NotDrawn(_face); var fl = Lay(f, "Face", _face); fl.Position = Vector3.Down * 2f; var k = new Mason(1431); GroundLook.FaceCrack(k, 4f, 0.6f); _crack = Lay(k, "Crack", _face); _crack.Position = Vector3.Down * 2f;
        if (Level.Doors.TryGetValue("a5_count", out var cd) && cd.Body != null) { var d = new Mason(1432); GroundLook.FaceDoor(d, 4f, 4f, 0.5f); NotDrawn(cd.Body); Lay(d, "Face", cd.Body).Position = Vector3.Down * 2f; }
        for (int i = 0; i < _segBlocks.Count; i++) { var s = new Mason(1440 + i); GroundLook.SludgeHeap(s, 3.6f, _segBlocks[i].Size.Z, -2f); NotDrawn(_segBlocks[i]); var o = Lay(s, "Heap", _segBlocks[i]); o.Position = Vector3.Down * 0.6f; _heaps.Add(o); }
        var fin = new Mason(1450); for (int i = 0; i < _segAt.Count; i++) foreach (float s in new[] { -1f, 1f }) fin.Frame(new Vector3(s * 3.85f, 0f, NeckZ(i)), 0f, () => { for (int q = 0; q < 4; q++) fin.Ball(new(2.05f - q * 0.12f, 1.25f, 0.95f), new(0f, 0.7f + q * 1.5f, 0f), GroundLook.Reef.Lerp(GroundLook.ReefPale, q * 0.22f), Pat.Earth, sides: 9, rings: 5, rough: 0.07f); GroundLook.Fan(fin, new(-s * 1.2f, 5.8f, 0f), new(-s, 0f, 0f), 1.6f, q2(fin)); }); Lay(fin, "Fins");
        static Color q2(Mason m) => m.Chance(0.5f) ? GroundLook.FanRust : GroundLook.FanPlum;
        if (_wave != null) { _waveLook = new MeshInstance3D { Name = "WaveLook", Mesh = GroundLook.Wave(half * 2f + 1f, 5.2f, WaveDeep), MaterialOverride = TideWater, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = Vector3.Down * 2.5f }; _wave.AddChild(_waveLook); }
    }
    bool _poolsDrawn;
    /// <summary>The fouled basins and banks as pools with a worn edge, the sensors as glass weed, and the stones a player touches.</summary>
    void DrawPools()
    {
        TouchStones(1500); int no = 0;
        foreach (var su in Level.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().Where(x => x.Name == "Plate" && x.GetParent() is Remiris.World.ElementSurface).ToList())
        {
            if (su.Mesh is not BoxMesh box) continue; var size = new Vector2(box.Size.X, box.Size.Z); int seed = 1520 + no++; su.Mesh = GroundLook.Pool(size, seed);
            var m = new Mason(1560 + no); GroundLook.PoolRim(m, size + Vector2.One * 1.1f, seed, Mathf.Max(size.X, size.Y) < 5f); Lay(m, "Rim", (Node3D)su.GetParent(), 140f);
        }
        foreach (var post in Level.FindChildren("Post", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(x => x.GetParent().GetNodeOrNull("Lamp") != null).ToList()) { NotDrawn(post); var m = new Mason(1600 + no++); GroundLook.WeedStalk(m, 1.3f); Lay(m, "Stalk", (Node3D)post.GetParent(), 90f); }
    }
    public static bool ForceLight;
    static readonly StandardMaterial3D TideWater = Mat("#5F9DA2", 0.12f, 0.86f);

    /// <summary>Everything that opens or shuts a way, from the states the site keeps.</summary>
    void GroundTick(float d)
    {
        if (OpenPlace == null) return;
        if (!_poolsDrawn && Drawn && Level.Chemistry is { Sensors.Count: > 0 }) { _poolsDrawn = true; DrawPools(); }
        if (CrabHealed && IsShut("a1_arms"))
        {
            Shut("a1_arms", false);
            if (_crab != null) { var cw = CreateTween(); cw.TweenProperty(_crab, "rotation:z", 0f, 0.8f); cw.TweenProperty(_crab, "rotation:y", 0f, 0.6f); cw.TweenProperty(_crab, "position:x", -9f, 6f); }   // it rights itself and walks off sideways, unbothered
            if (_armL != null) { var tw = CreateTween().SetParallel(); foreach (var (a, s) in new[] { (_armL, -1f), (_armR, 1f) }) { tw.TweenProperty(a, "position:x", a.Position.X + s * 4.6f, 2.4f).SetTrans(Tween.TransitionType.Sine); tw.TweenProperty(a, "rotation:z", 0.5f, 2.4f).SetTrans(Tween.TransitionType.Sine); } }
        }
        // the halls: once the ledge is out, the water lifts whoever stands in A
        Shut("a2_shutter", Halls is HallStep.Flooded or HallStep.Lowered); _sinceTurn += d;
        float want = Halls == HallStep.Raised ? LevelTuning.HallFlooded - 0.08f : 0f;
        if (!Mathf.IsEqualApprox(_liftY, want)) { SetLift(Mathf.MoveToward(_liftY, want, WaterRise * d)); if (Halls is HallStep.Raised or HallStep.LeverPulled) SetHallWater(_liftY + 0.08f); }
        if (_hallB != null) _hallB.Visible = Halls is HallStep.Lowered or HallStep.LeverPulled;
        for (int i = 0; i < Segments.Count; i++) Shut($"a4_neck{i}", Segments[i] < 1f);
        // the tide: shut behind a wave, never on top of a body. Whoever it catches is carried back out
        if (_wave == null) return;
        bool open = WaveOpen > 0f; float half = _wave.Size.X * 0.5f; var p = P != null && IsInstanceValid(P) ? ToLevel(P.GlobalPosition) : Vector3.One * 1e6f; bool inside = Mathf.Abs(p.X) < half && Mathf.Abs(p.Z - 560f) < WaveDeep * 0.5f + 0.35f;
        bool wash = !open && inside; if (wash && !_washing) Say("The tide comes back and carries you out with it."); _washing = wash;
        if (wash) { P.MoveAndCollide(Level.GlobalBasis * new Vector3(0f, 0f, (p.Z > 563f ? 1f : -1f) * WaveWash * d)); _wave.UseCollision = false; }
        Shut("a6_tide", !open && !inside); if (_waveLook != null) { _waveLook.MaterialOverride = open ? _wave.Material : TideWater; _waveLook.Scale = new Vector3(1f, open && WaveHow == "held" ? 0.12f : 1f, 1f); if (!_wave.IsInGroup("no_batch")) NotDrawn(_wave); }
    }

    /// <summary>Cleansed water runs, and takes the player along with it as far as the next plug.</summary>
    void Current(float d)
    {
        if (P == null || !IsInstanceValid(P) || Feet != null) return;
        var p = ToLevel(P.GlobalPosition); if (Mathf.Abs(p.X) > NeckWide * 0.5f) return;
        for (int i = 0; i < _segAt.Count; i++)
        {
            float z = ToLevel(_segAt[i]).Z; if (Segments[i] < 1f || Mathf.Abs(p.Z - z) > 4.7f) continue;
            if (i + 1 < Segments.Count && Segments[i + 1] < 1f && p.Z > z + 1f) return;
            P.MoveAndCollide(Level.GlobalBasis * _channelDir * CurrentPush * d); Carried++; return;
        }
    }
}
