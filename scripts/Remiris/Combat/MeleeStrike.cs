using Godot;

namespace Remiris.Combat;

/// <summary>Shared line check for a melee hit. A wall between chest and chest rejects the swing.</summary>
public static class MeleeStrike
{
    public static bool Clear(Node3D fromBody, Vector3 from, Vector3 to, Node target)
    {
        if (fromBody?.GetWorld3D() == null) return true;
        using var q = PhysicsRayQueryParameters3D.Create(from, to);
        if (fromBody is CollisionObject3D body) q.Exclude = new Godot.Collections.Array<Rid> { body.GetRid() };
        var hit = fromBody.GetWorld3D().DirectSpaceState.IntersectRay(q);
        if (hit.Count == 0) return true;
        var col = hit["collider"].AsGodotObject() as Node;
        for (var n = col; n != null; n = n.GetParent())
            if (n == target) return true;
        return false;
    }
}
