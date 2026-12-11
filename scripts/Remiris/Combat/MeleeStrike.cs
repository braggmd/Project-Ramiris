using Godot;

namespace Remiris.Combat;

/// <summary>Shared line check for a melee hit. A wall between chest and chest rejects the swing.
/// Combat overhaul (Oriid 12/10, "fix hitboxes that miss"): the old check failed whenever the ray hit anything that was not
/// the target - another foe standing beside it, a wall BEHIND a short target (the ray passed over a low body), the
/// target's own child colliders. Now other living bodies never block, the ray aims at the target's own middle, and only a
/// wall that stands between the two counts.</summary>
public static class MeleeStrike
{
    public static int Rejected { get; private set; }

    public static bool Clear(Node3D fromBody, Vector3 from, Vector3 to, Node target)
    {
        if (fromBody?.GetWorld3D() == null) return true;
        if (target is Node3D t3)
        {   // aim at the target's middle, not a fixed chest height (low beasts, crouched or fallen bodies)
            var (h, _, baseY) = HitZones.Size(t3);
            to = new Vector3(to.X, t3.GlobalPosition.Y + baseY + Mathf.Clamp(h * 0.55f, 0.25f, 1.2f), to.Z);
        }
        var space = fromBody.GetWorld3D().DirectSpaceState;
        var exclude = new Godot.Collections.Array<Rid>();
        if (fromBody is CollisionObject3D body) exclude.Add(body.GetRid());
        float reachSq = from.DistanceSquaredTo(to);
        for (int i = 0; i < 5; i++)
        {
            using var q = PhysicsRayQueryParameters3D.Create(from, to);
            q.Exclude = exclude;
            var hit = space.IntersectRay(q);
            if (hit.Count == 0) return true;
            var col = hit["collider"].AsGodotObject() as Node;
            for (var n = col; n != null; n = n.GetParent())
                if (n == target) return true;
            // another living body (a second foe, a companion, a dummy) is not a wall
            if (col != null && Remiris.Characters.HealthComponent.FindOn(col) != null && col is CollisionObject3D co)
            { exclude.Add(co.GetRid()); continue; }
            // a surface at or past the target's middle is behind it
            if (from.DistanceSquaredTo((Vector3)hit["position"]) >= reachSq - 0.05f) return true;
            Rejected++;
            return false;
        }
        return true;
    }
}
