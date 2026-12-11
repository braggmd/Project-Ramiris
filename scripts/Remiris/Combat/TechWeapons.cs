using System.Collections.Generic;
using Godot;
using Remiris.Characters;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.Combat;

/// <summary>Ramiris tech weapons (Oriid's card 12/11, "Ramiris tech weapons") [DRAFT - Claude]: a small ranged class of
/// crystal-tech weapons next to the foci. Not firearms: each one is a tuned crystal that throws shards of itself, so it
/// needs no power and no ammunition, only its own crystal cell, which hums back to full a moment after it stops firing.
/// Foci still shape the player's powers; these are the hand weapons for people (and moments) without one.
///   Shard Sling  - a palm sling: each press throws one fast straight shard (Pierce). Hold to keep throwing.
///   Hum Bow      - a crystal bow: hold to draw (the hum rises), release to loose one heavy bolt (Pierce); a full draw
///                  goes through the first fodder body.
///   Scatter Bell - a struck bell: one press bursts a short cone of shards (Slash) that knocks fodder back.
/// Shots land on body parts like blows do (head, torso, arms, legs; see <see cref="HitZones"/>), so a head shot counts.
/// All numbers PROTOTYPE in <see cref="Constants"/>.</summary>
public static class TechWeapons
{
    /// <summary>The weapons' placeholder sounds (generated tones, like the rest of the catalog until .ogg files land).</summary>
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void RegisterSounds()
    {
        var t = Remiris.Audio.AudioCatalog.Tones;
        t.TryAdd("tech_sling", new(Remiris.Audio.Wave.Sine, 2300, 1500, 0.12f, -17f, 0.003f, 22f, NoiseMix: 0.25f, Positional: true, Note: "Shard Sling: a crystal ping"));
        t.TryAdd("tech_bow", new(Remiris.Audio.Wave.Sine, 700, 2600, 0.38f, -14f, 0.01f, 8f, NoiseMix: 0.2f, Positional: true, Note: "Hum Bow: the hum lets go"));
        t.TryAdd("tech_bell", new(Remiris.Audio.Wave.Sine, 1320, 1290, 1.0f, -13f, 0.002f, 3.5f, NoiseMix: 0.1f, Positional: true, Note: "Scatter Bell: struck"));
    }
    public static string FireSound(Kind k) => k switch { Kind.Bow => "tech_bow", Kind.Bell => "tech_bell", _ => "tech_sling" };

    public enum Kind { Sling, Bow, Bell }

    public sealed record Spec(string Id, Kind Kind, string Name, string Short, string Text, int Cell, float Damage, float Range,
                              float Interval, DamageType Type, float Posture);

    public const string SlingId = "tech_shard_sling", BowId = "tech_hum_bow", BellId = "tech_scatter_bell";

    public static readonly Spec Sling = new(SlingId, Kind.Sling, "Shard Sling", "Sling",
        "A palm sling of tuned crystal. Each press throws one fast shard; hold to keep throwing.",
        Constants.TechSlingCell, Constants.TechSlingDamage, Constants.TechSlingRange, Constants.TechSlingInterval, DamageType.Pierce, 4f);
    public static readonly Spec Bow = new(BowId, Kind.Bow, "Hum Bow", "Bow",
        "A crystal bow. Hold to draw while the hum rises, release to loose a bolt. A full draw goes through the first body.",
        Constants.TechBowCell, Constants.TechBowDamage, Constants.TechBowRange, Constants.TechBowInterval, DamageType.Pierce, 14f);
    public static readonly Spec Bell = new(BellId, Kind.Bell, "Scatter Bell", "Bell",
        "A hand bell that sheds shards when struck: a short cone that knocks fodder back.",
        Constants.TechBellCell, Constants.TechBellDamage, Constants.TechBellRange, Constants.TechBellInterval, DamageType.Slash, 6f);

    public static readonly Spec[] All = { Sling, Bow, Bell };
    public static Spec Of(ItemDefinition d) { if (d == null) return null; foreach (var s in All) if (s.Id == d.Id) return s; return null; }
    public static bool Is(ItemDefinition d) => d?.Category == ItemCategory.TechWeapon;

    /// <summary>Called by <see cref="ItemDatabase.Initialize"/>: the three item rows (one-handed, off hand by default).</summary>
    public static IEnumerable<ItemDefinition> Defs()
    {
        foreach (var s in All)
            yield return new ItemDefinition
            {
                Id = s.Id, Name = s.Name, Short = s.Short, Category = ItemCategory.TechWeapon,
                Size = s.Kind == Kind.Bow ? new Vector2I(1, 3) : new Vector2I(1, 2), Weight = s.Kind == Kind.Bow ? 1.4f : 0.9f,
                Damage = s.Damage, MagazineCapacity = s.Cell,
            };
    }

    // ---------------------------------------------------------------- counters (tests, HUD)
    public static int Shots { get; private set; }
    public static int Hits { get; private set; }
    public static int Pierced { get; private set; }
    public static BodyPart LastPart { get; private set; }
    public static float LastDamage { get; private set; }
    public static string LastResult { get; private set; } = "";

    public readonly record struct Shot(Vector3 From, Vector3 To, Node Hit, BodyPart Part, float Damage);

    /// <summary>Fire <paramref name="s"/> from <paramref name="from"/> toward <paramref name="aim"/> (a world point).
    /// <paramref name="draw"/> is the bow's draw (0-1; 1 for the others). Returns every shard's path for the tracer.</summary>
    public static List<Shot> Fire(Node3D owner, Spec s, Vector3 from, Vector3 aim, float draw = 1f)
    {
        var shots = new List<Shot>();
        if (owner == null || !owner.IsInsideTree()) return shots;
        Shots++;
        var dir = aim - from;
        if (dir.LengthSquared() < 1e-4f) dir = -owner.GlobalBasis.Z;
        dir = dir.Normalized();
        switch (s.Kind)
        {
            case Kind.Sling:
                shots.Add(Ray(owner, s, from, dir, s.Damage, 1f, pierce: false));
                break;
            case Kind.Bow:
                draw = Mathf.Clamp(draw, 0f, 1f);
                float dmg = Mathf.Lerp(s.Damage * Constants.TechBowMinDraw, s.Damage, draw);
                shots.Add(Ray(owner, s, from, dir, dmg, Mathf.Lerp(0.5f, 1f, draw), pierce: draw >= 0.999f));
                break;
            case Kind.Bell:
                var right = dir.Cross(Vector3.Up);
                if (right.LengthSquared() < 1e-4f) right = Vector3.Right;
                right = right.Normalized();
                var up = right.Cross(dir).Normalized();
                int n = Constants.TechBellShards;
                var hitOnce = new HashSet<ulong>();
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Tau * i / n;
                    float spread = Mathf.DegToRad(Constants.TechBellCone * 0.5f) * (i == 0 ? 0f : (i % 2 == 0 ? 1f : 0.55f));
                    var d = (dir + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * Mathf.Tan(spread)).Normalized();
                    shots.Add(Ray(owner, s, from, d, s.Damage, 1f, pierce: false, hitOnce));
                }
                break;
        }
        return shots;
    }

    static Shot Ray(Node3D owner, Spec s, Vector3 from, Vector3 dir, float dmg, float postureMult, bool pierce, HashSet<ulong> once = null)
    {
        var space = owner.GetWorld3D().DirectSpaceState;
        var ex = new Godot.Collections.Array<Rid>();
        if (owner is CollisionObject3D co) ex.Add(co.GetRid());
        var start = from;
        var end = from + dir * s.Range;
        Node first = null; BodyPart firstPart = BodyPart.Torso; float firstDmg = 0f;
        for (int pass = 0; pass < 3; pass++)
        {
            using var q = PhysicsRayQueryParameters3D.Create(start, end);
            q.Exclude = ex;
            q.CollideWithAreas = false;
            var hit = space.IntersectRay(q);
            if (hit.Count == 0) break;
            var at = (Vector3)hit["position"];
            var n = hit["collider"].AsGodotObject() as Node;
            var hp = n != null ? HealthComponent.FindOn(n) : null;
            if (hp == null || hp.IsDead || n.IsInGroup("ally") || (once != null && !once.Add(n.GetInstanceId())))
            {   // a wall, an ally or a body this burst already cut: a wall stops it, the rest let it pass
                if (hp == null) { end = at; break; }
                if (hit["rid"].AsRid() is var rid) ex.Add(rid);
                start = at + dir * 0.05f;
                continue;
            }
            var part = n is Node3D b ? HitZones.PartAt(b, at, from) : BodyPart.Torso;
            float d = dmg * DamageTypes.PartDamage(part, s.Type) * Remiris.AI.EnemyAI.FodderDamageMult(n, owner);
            float applied = hp.Damage(d, owner);
            Hits++; LastPart = part; LastDamage = applied;
            LastResult = $"{s.Name} hit {n.Name} for {applied:0} ({s.Type}, {part})";
            Remiris.AI.EnemyAI.TakePosture(n, s.Posture * postureMult * DamageTypes.PartPosture(part), owner, false, dir * (s.Kind == Kind.Bell ? 1.5f : 0.4f));
            if (!hp.IsDead) Remiris.AI.PartEffects.Land(n, part, s.Type, s.Kind == Kind.Bow && postureMult >= 1f, owner, null);
            if (s.Kind == Kind.Bell && Remiris.AI.EnemyAI.FodderDamageMult(n, owner) > 1f && n is RigidBody3D rb && !rb.Freeze)
                rb.ApplyCentralImpulse(new Vector3(dir.X, 0.25f, dir.Z).Normalized() * rb.Mass * Constants.TechBellPush);
            if (first == null) { first = n; firstPart = part; firstDmg = applied; }
            if (!pierce || n is Remiris.AI.EnemyAI e && e.HasPosture) { end = at; break; }   // a full bolt goes through fodder, not an elite
            Pierced++;
            if (hit["rid"].AsRid() is var r2) ex.Add(r2);
            start = at + dir * 0.05f;
        }
        return new Shot(from, end, first, firstPart, firstDmg);
    }

    public static void ResetCounters() { Shots = Hits = Pierced = 0; LastDamage = 0f; LastResult = ""; }
}
