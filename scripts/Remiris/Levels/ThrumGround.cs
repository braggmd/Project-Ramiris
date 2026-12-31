using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31: Ironroot's trees grown shut. The way on is each site's: two trunks lean apart for the answered note; the
/// ring of moving trees is whole, and its open gaps let a body through only while a pulse shows them; the three asking doors stand in
/// the wood, and each has its long way round for whoever keeps what is asked (ThrumLongWays: a loop with two Pack Hunters, the climb over
/// the wood, the longest way with a pair); the hollow wall is the only thin place in the fourth. What the doors took is given back at the
/// Keeper's trees.</summary>
public partial class ThrumKit
{
    public const float RingGap = 5.6f, CanopyHigh = 14.7f; public const int ShakeHits = 6;   // PROTOTYPE: degrees each side of a moving tree, metres, rings that shake the hollow wall down
    static readonly Vector2[] WestA = Pts(0, -34, -30, -22, -42, 10, -40, 46, -50, 90, -54, 127, -48, 165, -42, 200), WestB = Pts(-42, 238, -36, 270, -34, 310, -44, 345, -42, 380, -46, 415, -42, 450, -46, 490, -44, 540, -28, 582, 0, 596);
    static readonly Vector2[] EastA = Pts(0, -34, 28, -22, 44, 10, 40, 46, 52, 90, 54, 127, 50, 165, 46, 206, 44, 220, 50, 260, 62, 300, 62, 310, 58, 345, 56, 380, 54, 415, 50, 430), EastB = Pts(48, 468, 48, 500, 46, 540, 28, 582, 0, 596);
    Node3D _leanL, _leanR; readonly List<Node3D> _curtains = new(); int _shaken; float _backShown; readonly HashSet<string> _toldBefore = new();
    Remiris.Items.ItemInstance _itemGiven; float _healthGiven; string _powerGiven = ""; public bool GaveBack { get; private set; }
    public static bool ForceLight;

    void BuildGround()
    {
        foreach (var f in new[] { "thrum_gift_item", "thrum_gift_charge", "thrum_gift_health" }) if (StoryFlags.Has(f)) _toldBefore.Add(f);
        if (Room("thrum_r6") == null || Level.Data.Keeper == null) return;
        BuildLanes(out var lw, out var le); Wall("West", WestA.Concat(lw).Concat(WestB).ToArray()); Wall("East", EastA.Concat(le).Concat(EastB).ToArray());
        // 1: two trunks crossed over the way
        Wall("Wood1W", Pts(-41, 46, -4, 46)); Wall("Wood1E", Pts(4, 46, 41, 46)); Stop("t1_trunks", new(0f, 7f, 46f), new(8.4f, 15f, 2.4f));
        // 2: the ring. Whole between its moving trees; a gap is a gap only while the ring of a pulse shows it
        float rr = Room("thrum_r2").Radius * 0.75f, zc = Room("thrum_r2").At.Z; int n = LevelTuning.TreeRing;
        Vector2 On(float deg, float r) => new(Mathf.Sin(Mathf.DegToRad(deg)) * r, zc + Mathf.Cos(Mathf.DegToRad(deg)) * r);
        for (int i = 0; i < n; i++)
        {
            float a = i * 360f / n, b = a + 360f / n; Wall($"Ring{i}", Enumerable.Range(0, 5).Select(k => On(Mathf.Lerp(a + RingGap, b - RingGap, k / 4f), rr)).ToArray(), 2.4f);
            var c = On(a, rr); Stop($"t2_gap{i}", new(c.X, FenceHigh * 0.5f, c.Y), new(6.2f, FenceHigh, 2.2f), Mathf.DegToRad(a));
        }
        Vector2 w = On(-75f, rr), e = On(75f, rr); Wall("Wood2W", new[] { new Vector2(-54f, w.Y), w }); Wall("Wood2E", new[] { e, new Vector2(54f, e.Y) });
        // 3, 5, 6: the asking doors, and what stands beside them. The two long ways round are bulges of the outer wood
        Wall("Wood3W", Pts(-35, 220, -2, 220)); Wall("Wood3E", Pts(2, 220, 45, 220)); Lintel("t3_lintel", 0f, 220f, 4f, 4f);
        Wall("Wood4W", Pts(-35, 310, 27, 310)); Wall("Wood4E", Pts(33, 310, 63, 310)); Lintel("t4_lintel", 30f, 310f, 6f, 4f);
        // over the fifth the fallen trunk crosses: the wood stands taller beside it, so nobody steps off onto the treetops
        Wall("Wood5W", Pts(-43, 380, -2, 380)); Wall("Wood5E", Pts(2, 380, 57, 380), FenceThick, FenceHigh); Lintel("t5_lintel", 0f, 380f, 4f, 4f);
        Wall("Over5W", Pts(-43, 380, 39.3f, 380), FenceThick, 40f, false); GroundLift("Over5W"); Wall("Over5E", Pts(44.7f, 380, 57, 380), FenceThick, 40f, false); GroundLift("Over5E");
        Wall("Wood6W", Pts(-43, 450, -2, 450)); Wall("Wood6E", Pts(2, 450, 41, 450)); Lintel("t6_lintel", 0f, 450f, 4f, 4f);
        BuildClimb();
        if (Drawn) { DrawGround(); DrawLanes(); }
    }
    /// <summary>That tall one stands over the door's opening too: its foot starts at the top of the others.</summary>
    void GroundLift(string name) { if (OpenPlace.GetNodeOrNull<StaticBody3D>("Fence_" + name) is { } b) b.Position = Vector3.Up * FenceHigh; }

    void DrawGround()
    {
        if (P != null || ForceLight) PlaceLight = RoadLight.Raise(Level, "ironroot");
        Floor(new Color("#4C4B38"));
        Marks(GroundLook.Moss); DrawFences(GroundLook.TreeWall, 1600);
        if (Level.Geometry?.GetNodeOrNull<CsgCylinder3D>("Landmark") is { } lm)
        {   // the Bellwright's tree
            var big = new Mason(1795); GroundLook.Trunk(big, Vector3.Zero, 7.4f, lm.Height, new Vector3(3f, 0f, -2f)); for (int i = 0; i < 9; i++) { float a = i * 0.7f + 0.3f; var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); WarrenLook.RootLimb(big, new[] { o * 5f + Vector3.Up * 6f, o * 10f + Vector3.Up * 2.2f, o * big.R(13f, 17f) + Vector3.Down * 0.6f }, 1.7f, 0.4f, GroundLook.Iron, 8, 4); }
            NotDrawn(lm); Lay(big, "GreatTree", lm, 900f).Position = Vector3.Down * lm.Height * 0.5f;
        }
        for (int s = 0; s < 2; s++)
        {
            var o = new Node3D { Name = s == 0 ? "LeanL" : "LeanR", Position = new Vector3(s == 0 ? -4.4f : 4.4f, 0f, 46f + (s == 0 ? -0.5f : 0.5f)) }; GroundRoot().AddChild(o); var m = new Mason(1800 + s); float to = s == 0 ? 1f : -1f;
            foreach (var (x, h) in new[] { (0f, 15f), (to * 1.5f, 12f), (to * 3f, 9f) }) GroundLook.Trunk(m, new Vector3(x, 0f, 0f), 0.85f, h, new Vector3(to * 3f, 0f, 0f)); m.Frame(new Vector3(to * 2.2f, 0f, 0f), 0f, () => GroundLook.RootCurtain(m, 4.4f, 5.5f)); Lay(m, "Look", o); if (s == 0) _leanL = o; else _leanR = o;
        }
        for (int i = 0; i < _trees.Count; i++)
        {
            var t = _trees[i]; var o = new Node3D { Name = $"Curtain{i}", Rotation = new Vector3(0f, i * Mathf.Tau / _trees.Count, 0f), Position = Level.ToLocal(t.GlobalPosition) with { Y = 0f } }; GroundRoot().AddChild(o); var m = new Mason(1820 + i);
            GroundLook.Trunk(m, Vector3.Zero, 1.1f, 20f, new Vector3(0.6f, 0f, 0.4f)); GroundLook.RootCurtain(m, 6f, 5.4f); Lay(m, "Look", o); NotDrawn(t); _curtains.Add(o);
        }
        int no = 0; foreach (var (id, rings) in new[] { ("t3_door", 1), ("t5_door", 2), ("t6_door", 3) })
        {
            var at = Level.ToLocal(ObjAt(id)); var a = new Mason(1840 + no) { At = new Transform3D(Basis.Identity, at) }; GroundLook.WoodArch(a, 4f, 4f); Lay(a, "Arch_" + id);
            if (Level.Doors.TryGetValue(id, out var d) && d.Body != null) { var m = new Mason(1850 + no); GroundLook.AskingDoor(m, 4f, 4f, 0.4f, rings); NotDrawn(d.Body); Lay(m, "Look", d.Body).Position = Vector3.Down * 2f; } no++;
        }
        if (_wall != null) { var m = new Mason(1860); GroundLook.HollowPatch(m, 6f, 4.4f); NotDrawn(_wall); Lay(m, "Look", _wall).Position = Vector3.Down * _wall.Position.Y; }
    }

    /// <summary>A gap in the ring is open to a body only while it shows.</summary>
    bool GapOpen(int i) => i % (_trees.Count / LevelTuning.TreeGaps) == OpenGap && Shown > 0f;

    void GroundTick(float d)
    {
        if (OpenPlace == null) return;
        LanesTick(d); SmallLooks();
        if (Answered && IsShut("t1_trunks"))
        {
            Shut("t1_trunks", false);
            if (_leanL != null) { var tw = CreateTween().SetParallel(); tw.TweenProperty(_leanL, "rotation:z", 0.62f, 3f).SetTrans(Tween.TransitionType.Sine); tw.TweenProperty(_leanR, "rotation:z", -0.62f, 3f).SetTrans(Tween.TransitionType.Sine); tw.TweenProperty(_leanL, "position:x", -7.2f, 3f).SetTrans(Tween.TransitionType.Sine); tw.TweenProperty(_leanR, "position:x", 7.2f, 3f).SetTrans(Tween.TransitionType.Sine); }
        }
        for (int i = 0; i < _trees.Count; i++)
        {
            bool open = GapOpen(i); if (!open && !IsShut($"t2_gap{i}") && P != null && IsInstanceValid(P) && ((P.GlobalPosition - _trees[i].GlobalPosition) with { Y = 0f }).Length() < 4f) open = true;   // never shut on a body
            Shut($"t2_gap{i}", !open); if (i < _curtains.Count) _curtains[i].Visible = !open;
        }
        // the talk at a door is an answer too: "Give it" gives it
        foreach (var (flag, id) in new[] { ("thrum_gift_item", "t3_door"), ("thrum_gift_charge", "t5_door"), ("thrum_gift_health", "t6_door") })
            if (!_toldBefore.Contains(flag) && StoryFlags.Has(flag) && !Given.ContainsKey(id)) Give(id, id == "t5_door" ? FirstPower() : "");
        if (GaveBack && _itemGiven != null && P?.Inventory is { } inv && inv.TryAdd(_itemGiven)) _itemGiven = null;   // a full bag: it waits until there is room
        if (!GaveBack && Given.Count > 0 && Level.Data.Keeper is { } k && Level.Entered.Contains(k.Id)) GiveBack();
    }
    static string FirstPower() => new[] { Polarity.Thermal, Polarity.Kinetic, Polarity.Aqua, Polarity.Electrostatic, Polarity.Resonant }.FirstOrDefault(Labyrinths.Holds, Polarity.Resonant).ToString();

    /// <summary>Left before the Keeper gave it back: the power is whole again outside.</summary>
    public override void _ExitTree() { base._ExitTree(); if (!GaveBack && _powerGiven != "") WorldState.Set("thrum.weak." + _powerGiven.ToLowerInvariant(), 0); }

    /// <summary>At the Keeper's trees everything the doors took is waiting.</summary>
    void GiveBack()
    {
        GaveBack = true;
        if (_healthGiven > 0f && P?.Health is { } h) h.SetCurrent(h.Current + _healthGiven);
        if (_powerGiven != "") WorldState.Set("thrum.weak." + _powerGiven.ToLowerInvariant(), 0);
        Say("In the roots lies what the doors took from you.");
    }
}
