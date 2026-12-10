using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Movement;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>Traversal lane (12/10): ledge hang, shimmy and climb-up; rope walk; swinging. Tag: traversal.</summary>
public partial class CoreLoopTest
{
    async Task TraversalTests()
    {
        if (P == null) return;
        ReleaseAll();
        bool child0 = P.ChildMode; var home = P.GlobalPosition;
        if (child0) P.SetChildMode(false);
        var C = new Vector3(-260f, 0f, -260f);
        var root = new Node3D { Name = "TraversalTestRig" };
        AddChild(root);
        // a 3 m wall block (front face at z = C.z + 1), its lip marked as a ledge
        var wall = new StaticBody3D { Name = "Wall" };
        root.AddChild(wall);
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(6f, 3f, 2f) } });
        wall.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(6f, 3f, 2f) } });
        wall.GlobalPosition = C + new Vector3(0f, 1.5f, 0f);
        var ledge = TraverseSpot.Ledge("t_lip", C + new Vector3(-2.5f, 3f, 1f), C + new Vector3(2.5f, 3f, 1f), Vector3.Back);
        root.AddChild(ledge);
        await Frames(2);

        // ---- ledge: fall past the lip with the hands near it: catch
        var t0 = P.Traverse;
        int catches0 = t0.Catches;
        await Place(C + new Vector3(0f, 1.7f, 1f + Constants.HangOut), 0f, 0);
        for (int i = 0; i < 40 && t0.Now != Traversal.Mode.Hang; i++) await Frame();
        bool caught = t0.Now == Traversal.Mode.Hang && t0.Catches > catches0;
        float hangHands = P.GlobalPosition.Y + Constants.HangDropAdult;
        await Frames(20);
        bool holds = t0.Now == Traversal.Mode.Hang && Mathf.Abs(P.GlobalPosition.Y + Constants.HangDropAdult - 3f) < 0.05f;

        // shimmy right (facing the wall, yaw 0 faces -Z: right is +X)
        float x0 = P.GlobalPosition.X;
        Input.ActionPress(InputActions.MoveRight);
        await Frames(40);
        Input.ActionRelease(InputActions.MoveRight);
        await Frames(2);
        float moved = P.GlobalPosition.X - x0;
        bool shimmied = t0.Now == Traversal.Mode.Hang && moved > 0.6f;

        // climb up: jump
        int ups0 = t0.ClimbUps;
        await Tap(InputActions.Jump, 2);
        for (int i = 0; i < 60 && t0.Active; i++) await Frame();
        await Frames(10);
        bool topped = !t0.Active && t0.ClimbUps == ups0 + 1 && P.GlobalPosition.Y > 2.8f && P.GlobalPosition.Z < C.Z + 1f;
        Check(caught && holds && shimmied && topped,
            "traversal ledge: falling past a marked lip catches it, the hang holds, left/right shimmies along it, and jump climbs up onto the top",
            $"caught={caught} hands={hangHands:0.00} holds={holds} shimmy={moved:0.00} topped={topped} at {P.GlobalPosition:0.00}", "traversal");

        // ---- ledge: back + jump kicks away; crouch lets go
        await Place(C + new Vector3(0f, 1.7f, 1f + Constants.HangOut), 0f, 0);
        for (int i = 0; i < 40 && t0.Now != Traversal.Mode.Hang; i++) await Frame();
        bool again = t0.Now == Traversal.Mode.Hang;
        Input.ActionPress(InputActions.MoveBack);
        await Tap(InputActions.Jump, 2);
        Input.ActionRelease(InputActions.MoveBack);
        bool kicked = !t0.Active && P.Velocity.Z > 1f;
        await Frames(40);
        bool regrabWait = t0.Now != Traversal.Mode.Hang;   // flew away, did not snap back onto the same lip
        Check(again && kicked && regrabWait,
            "traversal ledge: back + jump kicks away from the wall (no snap back onto the same lip)",
            $"again={again} kicked={kicked} vz={P.Velocity.Z:0.0} regrabWait={regrabWait}", "traversal");

        // ---- rope: land on it, walk along it, walk off the end
        var rA = C + new Vector3(10f, 2f, 0f); var rB = C + new Vector3(10f, 2f, -8f);
        var rope = TraverseSpot.RopeLine("t_rope", rA, rB);
        root.AddChild(rope);
        await Frames(2);
        int walks0 = t0.RopeWalks;
        await Place(rA + new Vector3(0f, 0.6f, -1f), 0f, 0);   // yaw 0 faces -Z, down the rope
        for (int i = 0; i < 40 && t0.Now != Traversal.Mode.Rope; i++) await Frame();
        bool onRope = t0.Now == Traversal.Mode.Rope && t0.RopeWalks > walks0;
        float rt0 = t0.T;
        Input.ActionPress(InputActions.MoveForward);
        await Frames(30);
        float rt1 = t0.T;
        bool level = t0.Now == Traversal.Mode.Rope && Mathf.Abs(P.GlobalPosition.Y - 2.02f) < 0.05f && Mathf.Abs(P.GlobalPosition.X - rA.X) < 0.01f;
        for (int i = 0; i < 300 && t0.Now == Traversal.Mode.Rope; i++) await Frame();
        Input.ActionRelease(InputActions.MoveForward);
        bool offEnd = !t0.Active && P.GlobalPosition.Z < rB.Z;
        Check(onRope && rt1 > rt0 + 0.05f && level && offEnd,
            "traversal rope: landing on a rope keeps the feet on its line, the stick walks along it, and walking past the end steps off",
            $"on={onRope} t {rt0:0.00}->{rt1:0.00} level={level} offEnd={offEnd} at {P.GlobalPosition:0.00}", "traversal");

        // ---- swing: jump into a hanging rope, pump it, let go with its speed
        var pivot = C + new Vector3(20f, 9f, 0f);
        var sw = TraverseSpot.SwingRope("t_swing", pivot, 4f);
        root.AddChild(sw);
        await Frames(2);
        int swings0 = t0.Swings;
        await Place(pivot + new Vector3(0.4f, -3.2f - Constants.HangDropAdult, 0f), 0f, 0);
        for (int i = 0; i < 40 && t0.Now != Traversal.Mode.Swing; i++) await Frame();
        bool grabbed = t0.Now == Traversal.Mode.Swing && t0.Swings > swings0;
        float peak = 0f;
        Input.ActionPress(InputActions.MoveForward);
        for (int i = 0; i < 240; i++) { await Frame(); peak = Mathf.Max(peak, t0.SwingVelocity.Length()); }
        Input.ActionRelease(InputActions.MoveForward);
        float handsFromPivot = (P.GlobalPosition + Vector3.Up * Constants.HangDropAdult).DistanceTo(pivot);
        bool onRopeLen = t0.Now == Traversal.Mode.Swing && handsFromPivot < 4.05f;
        await Tap(InputActions.Jump, 2);
        bool letGo = !t0.Active;
        bool flung = letGo && P.Velocity.Length() > 2f;
        Check(grabbed && peak > 5f && onRopeLen && letGo && flung,
            "traversal swing: jumping into a hanging rope catches it, the stick pumps the swing, the rope holds its length, and jump lets go with the swing's speed",
            $"grabbed={grabbed} peak={peak:0.0} m/s hands@{handsFromPivot:0.00} letGo={letGo} v={P.Velocity.Length():0.0}", "traversal");

        // ---- the kid catches marked ledges too (shorter hang); spots are listed only while in the tree
        P.SetChildMode(true);
        await Place(C + new Vector3(-1f, 3f - Constants.HangDropChild - 0.1f + 0.4f, 1f + Constants.HangOut), 0f, 0);
        for (int i = 0; i < 40 && t0.Now != Traversal.Mode.Hang; i++) await Frame();
        bool kidHang = t0.Now == Traversal.Mode.Hang && Mathf.Abs(P.GlobalPosition.Y + Constants.HangDropChild - 3f) < 0.05f;
        await Tap(InputActions.Duck, 2);
        bool kidDrop = !t0.Active;
        P.SetChildMode(child0);
        root.QueueFree();
        await Frames(3);
        bool unlisted = !TraverseSpot.All.Exists(s => s.Id.StartsWith("t_"));
        Check(kidHang && kidDrop && unlisted,
            "traversal: the child body catches marked ledges with a shorter hang and crouch lets go; a freed spot leaves the list",
            $"kidHang={kidHang} kidDrop={kidDrop} unlisted={unlisted}", "traversal");
        P.TeleportTo(home, 0f);
        ReleaseAll();
    }

    /// <summary>The spots placed in real levels: the Festival's play corner (child) and the Pyre (balcony lip, swing, shaft lips).</summary>
    async Task TraversalLevelTests()
    {
        if (P == null) return;
        ReleaseAll();
        bool child0 = P.ChildMode; var home = P.GlobalPosition;
        var t0 = P.Traverse;
        TraverseSpot Find(string id) => TraverseSpot.All.Find(s => s.Id == id && IsInstanceValid(s));

        // ---- Festival play corner: the kid hangs on the dais side and climbs up; walks the beam end to end; catches the swing
        var fat = new Vector3(-420f, 0f, 420f);
        var fest = Remiris.Levels.Blockout.Build(this, "festival", fat, null, spawnFoes: false);
        await Frames(3);
        P.SetChildMode(true);
        var lip = Find("fest_dais_east"); var beam = Find("fest_beam"); var swing = Find("fest_swing");
        bool built = lip != null && beam != null && swing != null;
        bool kidLedge = false, kidBeam = false, kidSwing = false; string fd = "";
        if (built)
        {
            var mid = lip.At(0.5f);
            await Place(mid + lip.WorldOut * Constants.HangOut + Vector3.Down * (Constants.HangDropChild - 0.3f), 0f, 0);
            for (int i = 0; i < 40 && t0.Now != Traversal.Mode.Hang; i++) await Frame();
            bool hung = t0.Now == Traversal.Mode.Hang;
            await Tap(InputActions.Jump, 2);
            for (int i = 0; i < 60 && t0.Active; i++) await Frame();
            await Frames(10);
            kidLedge = hung && !t0.Active && P.GlobalPosition.Y > mid.Y - 0.1f && P.IsOnFloor();
            fd += $"ledge hung={hung} y={P.GlobalPosition.Y:0.00}/{mid.Y:0.00}; ";

            var a = beam.WorldA; var b = beam.WorldB; var along = (b - a).Normalized();
            float yaw = Mathf.Atan2(-along.X, -along.Z);
            await Place(a - along * 0.35f + Vector3.Up * 0.05f, yaw, 6);
            Input.ActionPress(InputActions.MoveForward);
            bool got = false;
            for (int i = 0; i < 400; i++) { await Frame(); got |= t0.Now == Traversal.Mode.Rope && t0.Spot == beam; if (got && !t0.Active) break; }
            Input.ActionRelease(InputActions.MoveForward);
            await Frames(10);
            kidBeam = got && !t0.Active && (P.GlobalPosition - b).Dot(along) > 0f && P.GlobalPosition.Y > b.Y - 0.2f;
            fd += $"beam got={got} at {P.GlobalPosition:0.0} end {b:0.0}; ";

            var hands = swing.WorldA + Vector3.Down * (Remiris.Levels.FestivalCourse.PlaySwingRope - 0.5f);
            await Place(hands + Vector3.Right * 0.3f + Vector3.Down * Constants.HangDropChild, 0f, 0);
            for (int i = 0; i < 30 && t0.Now != Traversal.Mode.Swing; i++) await Frame();
            kidSwing = t0.Now == Traversal.Mode.Swing && t0.Spot == swing;
            t0.Release();
        }
        P.SetChildMode(child0);
        fest.QueueFree(); await Frames(3);
        Check(built && kidLedge && kidBeam && kidSwing,
            "traversal Festival: the kids' play corner (west plaza) has a hang ledge on the dais side, a balance beam and a swing, and the child uses all three",
            $"built={built} ledge={kidLedge} beam={kidBeam} swing={kidSwing} :: {fd}", "traversal");

        // ---- Pyre: the balcony lip sits on the balcony's top, catches and climbs; the swing and the shaft's hang lips exist
        Remiris.Levels.PyreKit.Register();
        var pat = new Vector3(700f, 0f, -700f);
        var pyre = Remiris.Levels.Blockout.Build(this, "pyre", pat, null, spawnFoes: false);
        await Frames(4);
        var bl = Find("r5_balcony_lip"); var ps = Find("r5_swing");
        int shaftLips = TraverseSpot.All.FindAll(s => s.Id.StartsWith("r6_ledges_lip") && IsInstanceValid(s)).Count;
        bool pyreOk = false; string pd = "";
        if (bl != null)
        {
            var mid = bl.At(0.5f);
            var q = PhysicsRayQueryParameters3D.Create(mid - bl.WorldOut * 0.4f + Vector3.Up * 1f, mid - bl.WorldOut * 0.4f + Vector3.Down * 2f);
            var hit = GetViewport().World3D.DirectSpaceState.IntersectRay(q);
            float top = hit.Count > 0 ? ((Vector3)hit["position"]).Y : float.NaN;
            await Place(mid + bl.WorldOut * Constants.HangOut + Vector3.Down * (Constants.HangDropAdult - 0.3f), Mathf.Atan2(bl.WorldOut.X, bl.WorldOut.Z), 0);
            for (int i = 0; i < 40 && t0.Now != Traversal.Mode.Hang; i++) await Frame();
            bool hung = t0.Now == Traversal.Mode.Hang && t0.Spot == bl;
            await Tap(InputActions.Jump, 2);
            for (int i = 0; i < 60 && t0.Active; i++) await Frame();
            await Frames(10);
            pyreOk = Mathf.Abs(top - mid.Y) < 0.06f && hung && P.GlobalPosition.Y > mid.Y - 0.1f;
            pd = $"top={top:0.00} lip={mid.Y:0.00} hung={hung} y={P.GlobalPosition.Y:0.00}";
        }
        pyre.QueueFree(); await Frames(3);
        P.TeleportTo(home, 0f);
        Check(pyreOk && ps != null && shaftLips >= 6,
            "traversal Pyre: the r5 balcony's front lip is a hang ledge on its top (catch, climb up), a swing hangs over the smoke lane, and every r6 climbing ledge has a hang lip",
            $"{pd} swing={(ps != null)} shaftLips={shaftLips}", "traversal");
        ReleaseAll();
    }

    /// <summary>The rooftop run, played by a bot with the real moves: gap jump (or lip catch), jump onto the rope and walk it,
    /// jump into the swing and let go onto the next roof, jump to the tall roof's lip and climb. Then the rules: gates in
    /// order, the finish keeps the best time, a fall to the street puts the runner back on the last gate's roof.</summary>
    async Task RooftopRunTests()
    {
        if (P == null) return;
        ReleaseAll();
        bool child0 = P.ChildMode; var home = P.GlobalPosition;
        if (child0) P.SetChildMode(false);
        var defs = Remiris.Levels.RooftopRun.Load();
        var run = Remiris.Levels.RooftopRun.Spawn(this, "warrenrow_roofs", new Vector3(-600f, 0f, -600f) - (defs.Find(d => d.Id == "warrenrow_roofs")?.At ?? Vector3.Zero), P);
        if (run == null) { Check(false, "traversal rooftop run loads", $"runs={defs.Count}", "traversal"); return; }
        await Frames(3);
        float yaw = run.GlobalRotation.Y + Mathf.Pi;   // along the run
        string key = $"rooftop.{run.Data.Id}.best_ms"; string best0 = Remiris.Story.WorldState.Get(key, "");
        var t0 = P.Traverse;
        float Z() => run.ToLocal(P.GlobalPosition).Z;
        float Y() => run.ToLocal(P.GlobalPosition).Y;
        Vector3 At(float x, float y, float z) => run.ToGlobal(new Vector3(x, y, z));

        // a run-up along +z: hold forward (and sprint), jump once past jumpZ; true when the predicate holds within the frames
        async Task<bool> RunJump(float jumpZ, System.Func<bool> done, int frames = 240, bool hold = true)
        {
            Input.ActionPress(InputActions.MoveForward);
            bool jumped = false, ok = false;
            for (int i = 0; i < frames; i++)
            {
                await Frame();
                if (!jumped && Z() >= jumpZ) { Input.ActionPress(InputActions.Jump); jumped = true; await Frames(3); Input.ActionRelease(InputActions.Jump); }
                if (jumped && !hold) Input.ActionRelease(InputActions.MoveForward);
                if (done()) { ok = true; break; }
            }
            Input.ActionRelease(InputActions.MoveForward);
            return ok;
        }
        async Task ClimbIfHanging()
        {
            if (t0.Now != Traversal.Mode.Hang) return;
            await Tap(InputActions.Jump, 2);
            for (int i = 0; i < 60 && t0.Active; i++) await Frame();
            await Frames(6);
        }

        // 1. roof A to roof B over the 3 m gap: land on B, or catch its lip and climb
        await Place(At(0f, 4.05f, 6f), yaw, 10);
        bool seg1 = await RunJump(9.4f, () => t0.Now == Traversal.Mode.Hang || P.IsOnFloor() && Z() > 13.2f && Y() > 4.3f);
        await ClimbIfHanging();
        seg1 &= Z() > 13f && Y() > 4.3f && P.IsOnFloor();
        string d1 = $"A->B {seg1} at z={Z():0.0} y={Y():0.0}";

        // 2. B onto the rope (5 m up, 0.5 above B), walk it onto roof C
        await Place(At(0f, 4.55f, 19f), yaw, 10);
        bool onRope = await RunJump(21.0f, () => t0.Now == Traversal.Mode.Rope, 120);
        bool seg2 = false;
        if (onRope)
        {
            Input.ActionPress(InputActions.MoveForward);
            for (int i = 0; i < 400 && t0.Now == Traversal.Mode.Rope; i++) await Frame();
            await Frames(15);
            Input.ActionRelease(InputActions.MoveForward);
            seg2 = !t0.Active && Z() > 32f && Y() > 4.8f && P.IsOnFloor();
        }
        string d2 = $"rope on={onRope} {seg2} z={Z():0.0} y={Y():0.0}";

        // 3. C into the swing, let go onto roof D (z 50..60, 4 m)
        await Place(At(0f, 5.05f, 35f), yaw, 10);
        bool caught = await RunJump(39.3f, () => t0.Now == Traversal.Mode.Swing, 120);
        bool seg3 = false; float peakZ = 0f;
        if (caught)
        {
            Input.ActionPress(InputActions.MoveForward);
            for (int i = 0; i < 600 && t0.Now == Traversal.Mode.Swing; i++)
            {
                await Frame();
                peakZ = Mathf.Max(peakZ, Z());
                var lv = run.GlobalBasis.Inverse() * t0.SwingVelocity;
                if (Z() > 46.2f && lv.Z > 3f) { Input.ActionPress(InputActions.Jump); await Frames(2); Input.ActionRelease(InputActions.Jump); break; }
            }
            for (int i = 0; i < 200 && !(P.IsOnFloor() && !t0.Active); i++) await Frame();
            Input.ActionRelease(InputActions.MoveForward);
            await Frames(5);
            seg3 = Z() > 50f && Z() < 60f && Y() > 3.8f && P.IsOnFloor();
        }
        string d3 = $"swing caught={caught} peakZ={peakZ:0.0} {seg3} z={Z():0.0} y={Y():0.0}";

        // 4. D to the tall roof E (7 m): jump, catch its lip, climb
        await Place(At(0f, 4.05f, 57f), yaw, 10);
        bool seg4 = await RunJump(59.6f, () => t0.Now == Traversal.Mode.Hang || P.IsOnFloor() && Y() > 6.8f, 200);
        await ClimbIfHanging();
        seg4 &= Y() > 6.8f && Z() > 63f && P.IsOnFloor();
        string d4 = $"D->E {seg4} z={Z():0.0} y={Y():0.0}";
        Check(seg1 && seg2 && seg3 && seg4,
            "traversal rooftop run (Warrenrow roofs) is playable with the real moves: the gap to B, the rope to C, the swing to D and the tall roof's lip to E",
            $"{d1} | {d2} | {d3} | {d4}", "traversal");

        // ---- the run's rules
        await Place(run.StartAt + Vector3.Right * 8f, yaw, 3); run.Step(0.016f);
        await Place(run.StartAt, yaw, 3); run.Step(0.016f);
        bool going = run.State == Remiris.Levels.RooftopRun.RunState.Running && run.NextGate == 0;
        // skipping gate 0 does not count gate 1
        await Place(run.GateAt(1), yaw, 3); run.Step(0.016f);
        bool order = run.NextGate == 0;
        await Place(run.GateAt(0), yaw, 3); run.Step(0.016f);
        bool g0 = run.NextGate == 1;
        // a fall: back on gate 0's roof
        await Place(run.ToGlobal(new Vector3(0f, 0.1f, 27f)), yaw, 3); run.Step(0.016f);
        await Frames(2);
        bool reset = run.Falls == 1 && P.GlobalPosition.DistanceTo(run.GateAt(0)) < 0.5f;
        for (int i = 1; i < run.Data.Gates.Count; i++) { await Place(run.GateAt(i), yaw, 3); run.Step(0.016f); }
        bool done = run.State == Remiris.Levels.RooftopRun.RunState.Done && run.LastTime > 0f;
        bool kept = Remiris.Story.WorldState.GetInt(key, 0) > 0;
        Check(going && order && g0 && reset && done && kept,
            "traversal rooftop run rules: the start ring starts the clock, gates count only in order, a fall to the street puts the runner back on the last gate's roof, and the finish keeps the best time",
            $"going={going} order={order} g0={g0} reset={reset} (falls {run.Falls}) done={done} t={run.LastTime:0.0} kept={kept}", "traversal");
        Remiris.Story.WorldState.Set(key, best0);
        run.QueueFree(); await Frames(3);
        if (child0) P.SetChildMode(true);
        P.TeleportTo(home, 0f);
        ReleaseAll();
    }
}
