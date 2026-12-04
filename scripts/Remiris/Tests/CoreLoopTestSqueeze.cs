using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>Festival squeeze slots: three kid-width gaps beside the main path. Geometry only.</summary>
public partial class CoreLoopTest
{
    async Task SqueezeTests()
    {
        ReleaseAll();
        var pd = PrologueDirector.Instance;
        if (pd == null || !IsInstanceValid(pd)) { Check(false, "Squeeze slots need the plaza director", "no PrologueDirector"); return; }
        if (pd.Active) pd.Stop();
        await Frames(3);
        pd.Start(intro: false, festival: false);
        await Frames(8);

        var slots = pd.SqueezeSlots.Where(IsInstanceValid).ToList();
        var names = string.Join(",", slots.Select(s => s.Name.ToString()));
        bool named = slots.Count == 3 && names.Contains("SlotStalls") && names.Contains("SlotFountain") && names.Contains("SlotMarket");
        Check(named && pd.SqueezeOffsets.Count == 0,
            "Three squeeze slots spawn on the run, on the authored points",
            $"slots={slots.Count} [{names}] offsets=[{string.Join("; ", pd.SqueezeOffsets)}]");

        var want = new[]
        {
            ("SlotStalls", new Vector3(-10.3f, 0f, 29.0f), new Vector3(-16.5f, 0f, 23.5f)),
            ("SlotFountain", new Vector3(-31.8f, 0f, 12.5f), new Vector3(-29.5f, 0f, 8.5f)),
            ("SlotMarket", new Vector3(-26.3f, 0f, -11.5f), new Vector3(-30.5f, 0f, -9.0f)),
        };
        var handler = EnemyAI.Spawn(_main, "handler", new Vector3(0f, 40f, 0f), 0f);
        var liveCap = handler.GetChildren().OfType<CollisionShape3D>().Select(c => c.Shape).OfType<CapsuleShape3D>().FirstOrDefault();
        float liveHandlerR = liveCap?.Radius ?? -1f;
        float defHandlerR = EnemyDefs.Get("handler").Radius;
        handler.QueueFree();
        bool handlerMatch = liveHandlerR > 0.3f && Mathf.Abs(liveHandlerR - defHandlerR) < 0.001f && liveHandlerR * 2f > PrologueDirector.SqueezeGap;
        Check(handlerMatch && PrologueDirector.SqueezeGap > 0.62f && PrologueDirector.SqueezeGap < 0.68f,
            "Slot width stays inside 0.62–0.68 m and under the live handler collider",
            $"gap const={PrologueDirector.SqueezeGap:0.00} live handler r={liveHandlerR:0.00} def r={defHandlerR:0.00}");

        var space = _main.GetWorld3D().DirectSpaceState;
        bool kidFits = true, widerBlocked = true, measures = true, clearOf = true;
        string detail = "";
        foreach (var (name, at, group) in want)
        {
            var body = slots.FirstOrDefault(s => s.Name == name);
            if (body == null) { measures = false; detail += $"{name} missing; "; continue; }
            var shapes = body.GetChildren().OfType<CollisionShape3D>().Select(c => c.Shape).OfType<BoxShape3D>().ToList();
            var cols = body.GetChildren().OfType<CollisionShape3D>().ToList();
            if (shapes.Count != 2) { measures = false; detail += $"{name} shapes={shapes.Count}; "; continue; }
            var c0 = cols[0].GlobalPosition; var c1 = cols[1].GlobalPosition;
            float thick = shapes[0].Size.X;
            float gap = Flat(c1 - c0).Length() - thick;
            float depth = shapes[0].Size.Z;
            float height = shapes[0].Size.Y;
            var mid = (c0 + c1) * 0.5f; mid.Y = body.GlobalPosition.Y;
            var down = ThrownRock.Ray(space, mid + Vector3.Up * 3f, mid + Vector3.Down * 6f, P.GetRid());
            float floorY = down.Count > 0 ? ((Vector3)down["position"]).Y : 99f;
            bool gapOk = Mathf.Abs(gap - 0.66f) < 0.02f && gap > 0.62f && gap < 0.68f;
            bool depthOk = Mathf.Abs(depth - 1.2f) < 0.05f && depth < 1.6f;
            bool tall = height >= 2.0f && cols.Count == 2;
            bool onFloor = Mathf.Abs(body.GlobalPosition.Y - floorY) < 0.08f;
            float xzOff = Flat(body.GlobalPosition - at).Length();
            bool xz = xzOff < 0.05f;
            bool column = SlotColumnClear(body, floorY);
            if (!gapOk || !depthOk || !tall || !onFloor || !xz || !column) measures = false;
            var axis = Flat(at - group).Normalized();
            bool facesOut = Flat((mid + axis) - group).Length() > Flat((mid - axis) - group).Length();
            float pathD = PathDistance(pd, mid);
            bool offPath = pathD > 3f;
            bool offHide = HideSpot.All.Where(IsInstanceValid).All(h => Flat(h.GlobalPosition - mid).Length() > h.Radius + 0.3f);
            bool offClimb = pd.RouteClimbables.Where(IsInstanceValid).All(c => Flat(c.GlobalPosition - mid).Length() > 2.0f);
            if (!facesOut || !offPath || !offHide || !offClimb) clearOf = false;
            bool kid = CapsuleFits(space, mid, floorY, StealthTuning.ChildCapsuleRadius, axis);
            bool handlerBlocked = !CapsuleFits(space, mid, floorY, liveHandlerR > 0f ? liveHandlerR : defHandlerR, axis);
            bool adultBlocked = !CapsuleFits(space, mid, floorY, Constants.CapsuleRadius, axis);
            bool others = EnemyDefs.Table.Values.Where(d => d.Radius * 2f > 0.66f).All(d => !CapsuleFits(space, mid, floorY, d.Radius, axis));
            if (!kid) kidFits = false;
            if (!handlerBlocked || !adultBlocked || !others) widerBlocked = false;
            detail += $"{name} gap={gap:0.00} depth={depth:0.00} h={height:0.00} xz={xzOff:0.00} column={column} y={body.GlobalPosition.Y:0.00} floor={floorY:0.00} path={pathD:0.0} kid={kid} handlerBlocked={handlerBlocked}; ";
        }
        Check(measures, "Each slot is a 0.66 m by 1.2 m opening, at least 2.0 m clear, snapped to the floor", detail);
        Check(kidFits && widerBlocked, "The kid capsule passes each slot. The handler and every wider body do not", detail);
        Check(clearOf, "Slots sit off the hide rings, off Paths/Main, and off the route climbables, aimed out of the group", detail);

        bool pathOpen = true;
        if (pd.Paths.TryGetValue(pd.Path.ToString(), out var path))
        {
            for (int i = 0; i < path.Count; i++)
            {
                var a = path[i];
                if (!CapsuleFits(space, a, a.Y, StealthTuning.ChildCapsuleRadius, Vector3.Forward)) pathOpen = false;
                if (i + 1 < path.Count)
                {
                    var m = (a + path[i + 1]) * 0.5f;
                    if (!CapsuleFits(space, m, m.Y, StealthTuning.ChildCapsuleRadius, Vector3.Forward)) pathOpen = false;
                }
            }
        }
        else pathOpen = false;
        int pathPoints = pd.Paths.TryGetValue(pd.Path.ToString(), out var pathPts) ? pathPts.Count : 0;
        Check(pathOpen, "Paths/Main stays walkable for the kid without using a slot", $"points={pathPoints}");

        int spawned = slots.Count;
        pd.Stop();
        await Frames(3);
        bool freed = pd.SqueezeSlots.Count == 0 && slots.All(s => !IsInstanceValid(s) || !s.IsInsideTree());
        Check(spawned == 3 && freed, "Squeeze slots are freed when the run stops", $"spawned={spawned} left={pd.SqueezeSlots.Count}");
    }

    static bool SlotColumnClear(StaticBody3D body, float floorY)
    {
        var probe = body.GlobalTransform * new Vector3(0f, 1f, 0f);
        if (probe.Y > floorY + 2f) return false;
        foreach (var col in body.GetChildren().OfType<CollisionShape3D>())
        {
            if (col.Shape is not BoxShape3D box) return false;
            var local = col.GlobalTransform.AffineInverse() * probe;
            var half = box.Size * 0.5f;
            if (Mathf.Abs(local.X) <= half.X && Mathf.Abs(local.Y) <= half.Y && Mathf.Abs(local.Z) <= half.Z) return false;
        }
        return body.GetChildren().OfType<CollisionShape3D>().Count() == 2;
    }

    static bool CapsuleFits(PhysicsDirectSpaceState3D space, Vector3 at, float floorY, float radius, Vector3 axis)
    {
        if (radius <= 0f) return false;
        float height = Mathf.Max(1.2f, radius * 2f + 0.1f);
        var shape = new CapsuleShape3D { Radius = radius, Height = height };
        var flat = new Vector3(axis.X, 0f, axis.Z);
        if (flat.LengthSquared() < 0.01f) flat = Vector3.Forward;
        flat = flat.Normalized();
        foreach (float t in new[] { -0.35f, 0f, 0.35f })
        {
            var p = new Vector3(at.X, floorY + height * 0.5f + 0.04f, at.Z) + flat * t;
            using var q = new PhysicsShapeQueryParameters3D { Shape = shape, Transform = new Transform3D(Basis.Identity, p) };
            foreach (var hit in space.IntersectShape(q, 6))
            {
                var n = hit["collider"].As<Node>();
                if (n != null && (n.IsInGroup("squeeze_slot") || n.Name.ToString().StartsWith("Slot"))) return false;
            }
        }
        return true;
    }

    static float PathDistance(PrologueDirector pd, Vector3 p)
    {
        if (!pd.Paths.TryGetValue(pd.Path.ToString(), out var pts) || pts.Count < 2) return 0f;
        float best = 99f;
        for (int i = 1; i < pts.Count; i++)
        {
            var a = pts[i - 1]; var b = pts[i];
            var ab = new Vector3(b.X - a.X, 0f, b.Z - a.Z);
            float l2 = ab.LengthSquared();
            float t = l2 < 1e-4f ? 0f : Mathf.Clamp(((p.X - a.X) * ab.X + (p.Z - a.Z) * ab.Z) / l2, 0f, 1f);
            var q = a + (b - a) * t;
            best = Mathf.Min(best, new Vector2(p.X - q.X, p.Z - q.Z).Length());
        }
        return best;
    }

}
