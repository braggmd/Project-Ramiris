using System.Threading.Tasks;
using Godot;
using Remiris.Coop;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>v9 co-op prototype (OPTION): the shared view that splits when the players part. Tag: coop.</summary>
public partial class CoreLoopTest
{
    async Task CoopSplitTests()
    {
        var o = new Vector3(0f, 0f, 0f);
        Vector3 East(float m) => new(m, 0f, 0f);
        const float dt = 1f / 60f;

        // ---- close together is one view at the midpoint; widening as they part; split past the split distance
        var s = new SplitCamState();
        var f = s.Step(o, East(3f), dt);
        bool together = !f.Split && f.TargetA.IsEqualApprox(East(1.5f)) && f.TargetA == f.TargetB && f.LineWidth == 0f;
        float nearBoom = f.Boom;
        f = s.Step(o, East(Constants.CoopSplitDistance - 0.5f), dt);
        bool wide = !f.Split && f.Boom > nearBoom + 3f;
        f = s.Step(o, East(Constants.CoopSplitDistance + 1f), dt);
        bool split = f.Split && f.Reason == "far apart";
        Check(together && wide && split,
            "coop the view is shared and centred between the players when close, pulls back as they part, and splits past the split distance",
            $"together={together} wide={wide} (boom {nearBoom:0.0} -> {f.Boom:0.0}) split={split}", "coop");

        // ---- the cut is invisible at the moment of the split: both views show the same picture either side of the line
        s.Reset();
        var before = s.Step(o, East(Constants.CoopSplitDistance - 0.01f), dt);
        var after = s.Step(o, East(Constants.CoopSplitDistance + 0.01f), dt);
        bool seamless = after.Split && after.TargetA.DistanceTo(before.TargetA) < 0.05f && after.TargetB.DistanceTo(before.TargetB) < 0.05f
                        && after.TargetA.DistanceTo(after.TargetB) < 0.05f && Mathf.Abs(after.Boom - before.Boom) < 0.05f && after.LineWidth > 0f;
        var far = s.Step(o, East(40f), dt);
        bool ownHalves = far.TargetA.IsEqualApprox(East(Constants.CoopSplitDistance * 0.5f)) && far.TargetB.IsEqualApprox(East(40f - Constants.CoopSplitDistance * 0.5f));
        Check(seamless && ownHalves,
            "coop at the split both views are the same picture (no jump), and far apart each view leads its player by half the split distance",
            $"seamless={seamless} A {before.TargetA}->{after.TargetA} B {before.TargetB}->{after.TargetB} ownHalves={ownHalves}", "coop");

        // ---- hysteresis: hovering around the split line does not flicker; joining needs the merge distance and a short dwell
        s.Reset();
        for (int i = 0; i < 240; i++) s.Step(o, East(i % 20 < 10 ? Constants.CoopSplitDistance + 0.6f : Constants.CoopSplitDistance - 0.6f), dt);
        bool noFlicker = s.Split && s.Flips == 1;
        s.Step(o, East(Constants.CoopMergeDistance - 1f), dt);
        bool waits = s.Split;
        for (int i = 0; i < (int)(Constants.CoopMergeDwell / dt) + 2; i++) s.Step(o, East(Constants.CoopMergeDistance - 1f), dt);
        bool joins = !s.Split && s.Flips == 2;
        Check(noFlicker && waits && joins,
            "coop hovering on the split line splits once and stays split; the views join only inside the merge distance after a short dwell",
            $"noFlicker={noFlicker} flips={s.Flips} waits={waits} joins={joins}", "coop");

        // ---- rooftop vs street splits even when close; forced and the always-split setting split at any range
        s.Reset();
        var roof = new Vector3(2f, Constants.CoopSplitHeight + 0.5f, 0f);
        for (int i = 0; i < 60; i++) f = s.Step(o, roof, dt);
        bool floors = f.Split && f.Reason == "different floors" && f.TargetA.DistanceTo(f.TargetB) > 1f;
        s.Reset();
        f = s.Step(o, East(2f), dt, "a labyrinth door");
        bool forced = f.Split && f.Reason.StartsWith("forced");
        s.Reset(); s.Policy = SplitPolicy.AlwaysSplit;
        f = s.Step(o, East(1f), dt);
        bool always = f.Split;
        s.Policy = SplitPolicy.Dynamic;
        // stacked exactly on top of each other: the fallback puts P2 on screen right, and the line agrees
        s.Reset();
        for (int i = 0; i < 60; i++) f = s.Step(o, new Vector3(0f, 8f, 0f), dt);
        bool stacked = f.Split && f.TargetB.X < 0f && f.TargetA.X > 0f && SplitCamState.ScreenDir(o, new Vector3(0f, 8f, 0f), 0f) == Vector2.Right;
        Check(floors && forced && always && stacked,
            "coop a big height gap (rooftop vs street) splits even when close; a forced reason and the always-split setting split at any range",
            $"floors={floors} forced={forced} always={always} stacked={stacked}", "coop");

        // ---- headings: split views must turn to one heading before they join
        s.Reset();
        s.Step(o, East(30f), dt);
        bool held = true;
        for (int i = 0; i < 90; i++) { s.Step(o, East(5f), dt, null, 1.2f); held &= s.Split; }
        for (int i = 0; i < 60; i++) s.Step(o, East(5f), dt, null, 0.05f);
        bool joined = !s.Split;
        var dirE = SplitCamState.ScreenDir(o, East(5f), 0f);
        var dirN = SplitCamState.ScreenDir(o, new Vector3(0f, 0f, -5f), 0f);
        var dirTurned = SplitCamState.ScreenDir(o, East(5f), -Mathf.Pi * 0.5f);   // camera turned to face east (Godot yaw -90): P2 is straight ahead
        bool screen = dirE.IsEqualApprox(Vector2.Right) && dirN.IsEqualApprox(Vector2.Up) && dirTurned.IsEqualApprox(Vector2.Up);
        Check(held && joined && screen,
            "coop split views with different headings stay split until the headings agree; the split line follows the players' on-screen direction",
            $"held={held} joined={joined} E={dirE} N={dirN} turned={dirTurned}", "coop");

        // ---- partner cue (Oriid 12/02): each half's arrow sits inside that half, on its edge, pointing at the partner
        var scr = new Vector2(1280f, 720f);
        var pa = SplitCamState.PointerPos(new Vector2(300f, 400f), Vector2.Right, scr, Vector2.Right, -1f, Constants.CoopPointerInset);
        var pb = SplitCamState.PointerPos(new Vector2(980f, 300f), Vector2.Left, scr, Vector2.Right, +1f, Constants.CoopPointerInset);
        var diag = new Vector2(1f, -1f).Normalized();
        var pd = SplitCamState.PointerPos(new Vector2(200f, 650f), diag, scr, diag, -1f, Constants.CoopPointerInset);
        bool inHalf = Mathf.IsEqualApprox(pa.X, 640f - Constants.CoopPointerInset) && Mathf.IsEqualApprox(pb.X, 640f + Constants.CoopPointerInset)
                      && Mathf.IsEqualApprox((pd - scr * 0.5f).Dot(diag), -Constants.CoopPointerInset, 0.5f);
        var top = SplitCamState.PointerPos(new Vector2(300f, 400f), Vector2.Up, scr, Vector2.Right, -1f, Constants.CoopPointerInset);   // partner straight up: stops at the top border
        bool border = Mathf.IsEqualApprox(top.Y, Constants.CoopPointerInset) && top.X < 640f;
        string words = SplitCamState.PointerText("P2", o, new Vector3(30f, 6f, 0f));
        bool text = words == "P2 30 m, above" && SplitCamState.PointerText("P1", o, East(12f)) == "P1 12 m";
        Check(inHalf && border && text,
            "coop the partner arrow sits on the edge of its own half (split line or screen border) and points at the partner; range words name metres and above or below",
            $"inHalf={inHalf} a={pa} b={pb} diag={pd} border={top} text='{words}'", "coop");

        // ---- cost: P2's viewport renders only while split, and both views drop their render scale then
        var a = new Node3D { Name = "CoopTestA" }; var b = new Node3D { Name = "CoopTestB" };
        AddChild(a); AddChild(b);
        a.GlobalPosition = new Vector3(500f, 0f, 500f); b.GlobalPosition = a.GlobalPosition + East(3f);
        float baseScale = GetViewport().Scaling3DScale;
        var rig = new DynamicSplitCamera { Name = "CoopTestRig", ShowStatus = false };
        AddChild(rig);
        rig.Bind(a, b, 0f);
        await Frames(3);
        bool sharedCheap = rig.ViewB.RenderTargetUpdateMode == SubViewport.UpdateMode.Disabled && !rig.Overlay.Visible
                           && Mathf.IsEqualApprox(GetViewport().Scaling3DScale, baseScale) && rig.ViewB.World3D == GetViewport().World3D;
        b.GlobalPosition = a.GlobalPosition + East(40f);
        await Frames(3);
        bool splitOn = rig.ViewB.RenderTargetUpdateMode == SubViewport.UpdateMode.Always && rig.Overlay.Visible
                       && Mathf.IsEqualApprox(GetViewport().Scaling3DScale, baseScale * Constants.CoopSplitRenderScale)
                       && Mathf.IsEqualApprox(rig.ViewB.Scaling3DScale, baseScale * Constants.CoopSplitRenderScale);
        bool tagsHidden = !rig.TagA.Visible && !rig.TagB.Visible;
        bool faint = rig.PointerA.Visible && rig.PointerB.Visible && !rig.PointerTextA.Visible && !rig.RingA.Visible
                     && rig.PointerA.Scale.X < 1.01f && rig.PointerA.Modulate.A <= Constants.CoopPointerAlpha + 0.01f;
        bool heldA = false;
        rig.HudHeldA = () => heldA;
        heldA = true;
        await Frames(20);
        bool hudShows = rig.PointerTextA.Visible && rig.RingA.Visible && rig.PointerA.Modulate.A > 0.8f
                        && !rig.PointerTextB.Visible && !rig.RingB.Visible   // only the player holding it
                        && rig.TagA.Visible && !rig.TagB.Visible;
        heldA = false;
        await Frames(20);
        bool hudHides = !rig.PointerTextA.Visible && !rig.RingA.Visible && rig.PointerA.Visible && !rig.TagA.Visible;
        heldA = true;
        b.GlobalPosition = a.GlobalPosition + East(3f);
        await Frames(50);
        bool cueOffShared = !rig.RingA.Visible && !rig.PointerA.Visible && !rig.Last.Split && rig.TagA.Visible && rig.TagB.Visible;
        heldA = false;
        await Frames(2);
        bool tagsOffShared = !rig.TagA.Visible && !rig.TagB.Visible;
        Check(tagsHidden && tagsOffShared && faint && hudShows && hudHides && cueOffShared,
            "coop while split a small see-through arrow points to the partner; holding the HUD button adds range words and the ring and P1/P2 tags for that player only; shared shows tags only while held",
            $"tagsHidden={tagsHidden} tagsOffShared={tagsOffShared} faint={faint} (scale {rig.PointerA.Scale.X:0.00}) hudShows={hudShows} hudHides={hudHides} cueOffShared={cueOffShared}", "coop");
        rig.CamA.Current = false;
        rig.QueueFree(); a.QueueFree(); b.QueueFree();
        await Frames(2);
        bool restored = Mathf.IsEqualApprox(GetViewport().Scaling3DScale, baseScale);
        P?.Cam?.Camera?.MakeCurrent();
        Check(sharedCheap && splitOn && restored,
            "coop the shared view renders once (P2's viewport is off and shares the world); split turns it on at a lower render scale; leaving restores the scale",
            $"sharedCheap={sharedCheap} splitOn={splitOn} restored={restored}", "coop");
    }
}
