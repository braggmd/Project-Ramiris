using Godot;
using Remiris.Art;

namespace Remiris.Levels;

/// <summary>v10 first two hours (art thread, 12/04): the Festival escape's streets get their houses. Until now the course
/// was a strip of paving in an empty night: the east spoke, the cross street and the Citadel Spine had no buildings, so
/// the player read the route from floor seams and lamp posts. This adds house blocks along both sides of each street,
/// set back clear of the lamps, curbs, doors, alleys and niches the beats use, and a ring of houses round the plaza edge
/// (the spoke's mouth left open). The blocks collide, so the street reads and plays as a street; with the art set on
/// they wear the Lumen Ring's sinter walls and copper roofs (Workshop kit, ProxyCity.Building), and the lamps become
/// the kit's lamp posts. No beat, spot, foe route or timing moves.</summary>
public partial class FestivalCourse
{
    /// <summary>How far a house's street face sits from the street's edge (m). PROTOTYPE</summary>
    public const float HouseSetback = 1.2f;   // PROTOTYPE
    /// <summary>House depth and the gap between neighbours (m). PROTOTYPE</summary>
    public const float HouseDepth = 8f, HouseGap = 1.6f;   // PROTOTYPE
    public int Houses { get; private set; }
    public int HousePieces { get; private set; }

    /// <summary>File-frame x ranges (x0, x1) on a side of the east spoke that the beats need open.</summary>
    static readonly (float x0, float x1)[] SpokeNorthKeep = { (52f, 68f) };            // the origin space (flat, yard, hiding room)
    static readonly (float x0, float x1)[] SpokeSouthKeep = { (91.5f, 106f) };         // the bell alley's mouth and the bell niche
    static readonly (float x0, float x1)[] CrossNorthKeep = { (92f, 101f), (111f, 129f) };   // the alley's corner, the spare's house
    static readonly (float x0, float x1)[] CrossSouthKeep = { };

    void BuildStreets(Node geo)
    {
        float edge = 5f + HouseSetback;   // the spoke is z -5..5
        Row(geo, "SpokeN", 50f, 100f, edge, +1, SpokeNorthKeep, 0);
        Row(geo, "SpokeS", 50f, 92f, -edge, -1, SpokeSouthKeep, 100);
        // the cross street is z -34..-26
        Row(geo, "CrossN", 100f, 134f, -26f + HouseSetback, +1, CrossNorthKeep, 200);
        Row(geo, "CrossS", 100f, 134f, -34f - HouseSetback, -1, CrossSouthKeep, 300);
        // the Citadel Spine: a diagonal street 8 m wide from (132, -30) to (222, -75); houses on both sides along it
        var a = new Vector2(138f, -33f); var b = new Vector2(214f, -71f);
        var dir = (b - a).Normalized(); var side = new Vector2(-dir.Y, dir.X);   // +side is north-west
        float len = a.DistanceTo(b);
        for (int s = -1; s <= 1; s += 2)
            for (float t = 0f; t + 6f <= len; t += 12f + HouseGap)
            {
                float w = Mathf.Min(12f, len - t);
                var mid = a + dir * (t + w * 0.5f) + side * s * (4f + HouseSetback + HouseDepth * 0.5f);
                if (s < 0 && Mathf.Abs(mid.X - 160f) < 9f) continue;   // the rain barrel's hiding spot stays open on the south side
                if (s > 0 && Mathf.Abs(mid.X - 190f) < 9f) continue;   // the spine bell's post
                float h = HouseHeight(400 + (int)t + s * 50);
                var box = new CsgBox3D { Name = $"SpineHouse{(s < 0 ? "S" : "N")}{(int)t}", Size = new Vector3(w, h, HouseDepth), Material = Wall, UseCollision = true };
                geo.AddChild(box);
                var at = F(mid.X, mid.Y, h * 0.5f);
                var along = (F(b.X, b.Y) - F(a.X, a.Y)).Normalized();
                box.Transform = new Transform3D(new Basis(along, Vector3.Up, along.Cross(Vector3.Up)).Orthonormalized(), at);
                Dress(box, 400 + (int)t + (s < 0 ? 0 : 1000));
            }
        PlazaRing(geo);
    }

    /// <summary>Houses along one side of a street that runs along x. zFace is the street face's z; dirZ which way the
    /// house goes back from it (+1 north). Gaps in keep stay open.</summary>
    void Row(Node geo, string name, float x0, float x1, float zFace, int dirZ, (float x0, float x1)[] keep, int seed)
    {
        float x = x0; int i = 0;
        while (x < x1 - 4f)
        {
            float w = Mathf.Min(8f + (seed + i) * 7 % 3 * 2f, x1 - x);
            bool blocked = false;
            foreach (var k in keep) if (x < k.x1 && x + w > k.x0) { blocked = true; x = Mathf.Max(x + 1f, k.x1); break; }
            if (blocked) continue;
            if (w >= 4f)
            {
                float h = HouseHeight(seed + i);
                float zb = zFace + dirZ * HouseDepth;
                var box = Span(geo, $"{name}House{i}", x, x + w, Mathf.Min(zFace, zb), Mathf.Max(zFace, zb), 0f, h, Wall);
                Dress(box, seed + i);
            }
            x += w + HouseGap; i++;
        }
    }

    /// <summary>A ring of houses just past the plaza's 50 m edge, the east spoke's mouth (and the citadel side's
    /// processional to the halo stair) left open.</summary>
    void PlazaRing(Node geo)
    {
        const int n = 30; const float r = 50f + HouseSetback + HouseDepth * 0.5f;
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Tau * (i + 0.5f) / n;
            var p = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            if (p.X > 0f && Mathf.Abs(p.Y) < 24f) continue;   // the east spoke's mouth and the origin space beside it
            float h = HouseHeight(600 + i);
            var box = new CsgBox3D { Name = $"RingHouse{i}", Size = new Vector3(Mathf.Tau * r / n - HouseGap, h, HouseDepth), Material = Wall, UseCollision = true };
            geo.AddChild(box);
            var at = F(p.X, p.Y, h * 0.5f);
            var outward = (at with { Y = 0f }).Normalized();
            box.Transform = new Transform3D(new Basis(outward.Cross(Vector3.Up).Normalized() * -1f, Vector3.Up, outward), at);
            Dress(box, 600 + i);
        }
    }

    static float HouseHeight(int seed) => 7f + (seed * 37 % 3) * 3.5f;   // two to four storeys. PROTOTYPE

    void Dress(CsgBox3D box, int seed)
    {
        // v10 perf (12/04): a house collides as a plain box body, not as CSG. CSG collision is a baked trimesh, and the
        // fight navmesh (AiNav) has to read CSG back from the GPU; a box shape is cheap for both. The CSG stays for the
        // greybox look (and is hidden when the kit dresses it).
        box.UseCollision = false;
        var body = new StaticBody3D { Name = "Solid" };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = box.Size } });
        box.AddChild(body);
        Houses++;
        HousePieces += ProxyCity.Building(box, "sinter", "copper", 7000 + seed);
    }

    /// <summary>The kit's lamp post over a course lamp's greybox post and head (the light itself stays the game's).</summary>
    void DressLamp(Node parent, string name, OmniLight3D light)
    {
        if (!ProxyArt.On || ProxyArt.Make("pieces/LU_lamp_post.glb") is not { } lamp) return;
        ProxyArt.Mark(lamp);
        lamp.Name = name + "Look";
        parent.AddChild(lamp);
        lamp.Position = light.Position with { Y = 0f };
        ProxyProps.SetState(lamp, "lit");
        light.SetMeta("look", lamp);
        foreach (var g in new[] { parent.GetNodeOrNull<GeometryInstance3D>(name + "Post"), parent.GetNodeOrNull<GeometryInstance3D>(name + "Head") })
            if (g != null) { Remiris.World.LayerSwap.Set(g, 0); g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
        foreach (var c in parent.GetNodeOrNull<Node>(name + "Head")?.GetChildren() ?? new Godot.Collections.Array<Node>())
            if (c is GeometryInstance3D gi) Remiris.World.LayerSwap.Set(gi, 0);
    }

    /// <summary>A course lamp goes out: its kit lamp goes dark with it.</summary>
    static void LampOut(OmniLight3D l)
    {
        l.Visible = false;
        if (l.HasMeta("look") && l.GetMeta("look").AsGodotObject() is Node3D look && IsInstanceValid(look)) ProxyProps.SetState(look, "dark");
    }
}
