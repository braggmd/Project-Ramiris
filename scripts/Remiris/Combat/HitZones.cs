using System.Collections.Generic;
using Godot;

namespace Remiris.Combat;

/// <summary>Combat overhaul (Oriid playtest 12/10) [DRAFT - Claude]: body-part hit zones so a blow lands on a head, a torso,
/// an arm or hand, or the legs, and its effect follows the part. Zones are capsules (two points and a radius) in world space:
///   - On a rigged body (the proxy foes, the cast) they follow the skeleton's bones (Head, Hips..Neck, UpperArm..Hand,
///     UpperLeg..Foot), so a crouching or lunging foe is hit where its parts really are.
///   - On a plain body (capsules, the training dummies, yard actors) they come from its height, radius and facing.
/// Pure math, read only when a hit lands: the physics query still finds the body, then <see cref="Resolve"/> picks the part
/// the strike line meets. No extra physics bodies, so nothing costs a frame while nobody is swinging.</summary>
public static class HitZones
{
    public readonly record struct Zone(BodyPart Part, Vector3 A, Vector3 B, float Radius);

    /// <summary>Where a strike line sits on the attacker, as a share of the attacker's height.</summary>
    public static float LineHeight(StrikeLine l) => l switch { StrikeLine.High => 0.88f, StrikeLine.Low => 0.28f, StrikeLine.Hand => 0.62f, _ => 0.62f };

    static readonly Dictionary<ulong, Skeleton3D> _skel = new();
    static readonly Dictionary<ulong, ulong> _skelOwner = new();

    /// <summary>The body's skeleton (cached per body; null for plain bodies).</summary>
    public static Skeleton3D SkeletonOf(Node3D body)
    {
        if (body == null) return null;
        ulong id = body.GetInstanceId();
        if (_skel.TryGetValue(id, out var s) && GodotObject.IsInstanceValid(s) && s.IsInsideTree() && s.FindBone("Head") >= 0) return s;
        s = Find(body, 0);
        if (_skel.Count > 512) _skel.Clear();
        _skel[id] = s;
        return s;
    }

    static Skeleton3D Find(Node n, int depth)
    {
        if (n is Skeleton3D sk && sk.FindBone("Head") >= 0 && sk.FindBone("Hips") >= 0) return sk;
        if (depth > 7) return null;
        foreach (var c in n.GetChildren()) if (Find(c, depth + 1) is { } f) return f;
        return null;
    }

    /// <summary>The body's height and radius (its collision capsule or cylinder; falls back to 1.8 m x 0.35 m).</summary>
    public static (float h, float r, float baseY) Size(Node3D body)
    {
        foreach (var c in body.GetChildren())
        {
            if (c is not CollisionShape3D cs || cs.Disabled) continue;
            switch (cs.Shape)
            {
                case CapsuleShape3D cap: return (cap.Height, cap.Radius, cs.Position.Y - cap.Height * 0.5f);
                case CylinderShape3D cyl: return (cyl.Height, cyl.Radius, cs.Position.Y - cyl.Height * 0.5f);
                case BoxShape3D box: return (box.Size.Y, Mathf.Max(box.Size.X, box.Size.Z) * 0.5f, cs.Position.Y - box.Size.Y * 0.5f);
            }
        }
        return (1.8f, 0.35f, 0f);
    }

    static Vector3 FacingOf(Node3D body)
    {
        var f = body is Remiris.AI.EnemyAI e ? e.Forward : -body.GlobalBasis.Z;
        f.Y = 0f;
        return f.LengthSquared() < 1e-4f ? Vector3.Forward : f.Normalized();
    }

    /// <summary>The body's zones now, in world space.</summary>
    public static List<Zone> ZonesOf(Node3D body)
    {
        var list = new List<Zone>(6);
        if (body is Remiris.World.TrainingDummy td && td.ZonesInto(list)) return list;   // pass 2: zones from the dummy's own model
        var sk = SkeletonOf(body);
        if (sk != null && FromBones(sk, list)) return list;
        var (h, r, baseY) = Size(body);
        var fwd = FacingOf(body);
        var right = fwd.Cross(Vector3.Up).Normalized();
        var o = body.GlobalPosition + Vector3.Up * baseY;
        Vector3 P(float side, float y) => o + right * side + Vector3.Up * y;
        list.Add(new Zone(BodyPart.Head, P(0f, h * 0.88f), P(0f, h * 0.95f), Mathf.Max(0.1f, h * 0.075f)));
        list.Add(new Zone(BodyPart.Torso, P(0f, h * 0.5f), P(0f, h * 0.78f), r));
        list.Add(new Zone(BodyPart.ArmL, P(-(r + 0.06f), h * 0.78f), P(-(r + 0.1f), h * 0.46f), Mathf.Max(0.06f, h * 0.045f)));
        list.Add(new Zone(BodyPart.ArmR, P(r + 0.06f, h * 0.78f), P(r + 0.1f, h * 0.46f), Mathf.Max(0.06f, h * 0.045f)));
        list.Add(new Zone(BodyPart.Legs, P(0f, h * 0.04f), P(0f, h * 0.48f), r * 0.9f));
        return list;
    }

    static bool FromBones(Skeleton3D sk, List<Zone> list)
    {
        Vector3 B(string n) { int i = sk.FindBone(n); return i < 0 ? Vector3.Inf : sk.GlobalTransform * sk.GetBoneGlobalPose(i).Origin; }
        var head = B("Head"); var hips = B("Hips"); var neck = B("Neck");
        if (!head.IsFinite() || !hips.IsFinite()) return false;
        if (!neck.IsFinite()) neck = hips.Lerp(head, 0.85f);
        float scale = Mathf.Max(0.3f, hips.DistanceTo(head));   // ~0.75 m on a grown body
        list.Add(new Zone(BodyPart.Head, head, head + (head - neck).Normalized() * scale * 0.18f, scale * 0.17f));
        list.Add(new Zone(BodyPart.Torso, hips, neck, scale * 0.3f));
        foreach (var (side, part) in new[] { ("Left", BodyPart.ArmL), ("Right", BodyPart.ArmR) })
        {
            var a = B(side + "UpperArm"); var h = B(side + "Hand");
            if (a.IsFinite() && h.IsFinite()) list.Add(new Zone(part, a, h, scale * 0.1f));
            var l0 = B(side + "UpperLeg"); var l1 = B(side + "Foot");
            if (l0.IsFinite() && l1.IsFinite()) list.Add(new Zone(BodyPart.Legs, l0, l1, scale * 0.13f));
        }
        return true;
    }

    /// <summary>The part a shot from <paramref name="from"/> meets where it struck the body (<paramref name="point"/>):
    /// the zone band at that height, the side arm for a shot from the flank.</summary>
    public static BodyPart PartAt(Node3D body, Vector3 point, Vector3 from) => ResolveAtHeight(body, from, point.Y, false).part;

    public static float DistToSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        var ab = b - a;
        float t = ab.LengthSquared() < 1e-6f ? 0f : Mathf.Clamp((p - a).Dot(ab) / ab.LengthSquared(), 0f, 1f);
        return p.DistanceTo(a + ab * t);
    }

    /// <summary>The part a strike meets. The strike comes from <paramref name="from"/> (the attacker's feet) at
    /// <paramref name="line"/>'s height on a body <paramref name="attackerHeight"/> tall: the zone band at that height takes
    /// it (head, torso, legs), except that a body blow from the target's side meets the arm on that side, and a Hand strike
    /// always meets an arm (the near one from the side, the weapon arm from the front). Returns the part and the point.</summary>
    public static (BodyPart part, Vector3 point) Resolve(Node3D target, Vector3 from, float attackerHeight, StrikeLine line)
    {
        return ResolveAtHeight(target, from, from.Y + attackerHeight * LineHeight(line), line == StrikeLine.Hand);
    }

    /// <summary>The part a blow or shot meets at world height <paramref name="worldY"/>, coming from <paramref name="from"/>.</summary>
    public static (BodyPart part, Vector3 point) ResolveAtHeight(Node3D target, Vector3 from, float worldY, bool hand)
    {
        var zones = ZonesOf(target);
        var (h, r, baseY) = Size(target);
        float top = target.GlobalPosition.Y + baseY + h, bot = target.GlobalPosition.Y + baseY;
        float y = Mathf.Clamp(worldY, bot + 0.05f, top - 0.02f);
        var axis = new Vector3(target.GlobalPosition.X, y, target.GlobalPosition.Z);
        var toward = new Vector3(from.X - axis.X, 0f, from.Z - axis.Z);
        var dir = toward.LengthSquared() > 1e-4f ? toward.Normalized() : FacingOf(target);
        var p = axis + dir * r;
        if (zones.Count == 0) return (BodyPart.Torso, p);
        var right = FacingOf(target).Cross(Vector3.Up).Normalized();
        float lat = dir.Dot(right);   // +1: the attacker stands at the target's right
        BodyPart SideArm(float l) => l >= -0.3f ? BodyPart.ArmR : BodyPart.ArmL;   // from the front: the weapon (right) arm
        bool Has(BodyPart bp) { foreach (var z in zones) if (z.Part == bp) return true; return false; }
        if (hand)
        {
            var arm = SideArm(lat);
            return (Has(arm) ? arm : Has(BodyPart.ArmR) ? BodyPart.ArmR : Has(BodyPart.ArmL) ? BodyPart.ArmL : BodyPart.Torso, p);
        }
        float V(Zone z)
        {
            float lo = Mathf.Min(z.A.Y, z.B.Y), hi = Mathf.Max(z.A.Y, z.B.Y);   // the bones' own span, not padded: bands do not overlap
            return y < lo ? lo - y : y > hi ? y - hi : 0f;
        }
        BodyPart best = BodyPart.Torso; float bestV = float.MaxValue;
        foreach (var z in zones)
        {
            if (DamageTypes.IsArm(z.Part)) continue;
            float v = V(z);
            if (v < bestV) { bestV = v; best = z.Part; }
        }
        if (best == BodyPart.Torso && Mathf.Abs(lat) > 0.6f && Has(SideArm(lat))) best = SideArm(lat);
        return (best, p);
    }
}
