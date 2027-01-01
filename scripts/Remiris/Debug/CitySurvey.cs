using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Levels;

namespace Remiris.Debugging;

/// <summary>[DRAFT - Claude] 12/31. Writes down the city as it stands, for tools/gen_side_streets.py to lay streets in the gaps:
/// the height of everything on a 2 m grid over the city, and where people, spots, packs and lamps are.
///   godot --headless --path . --fixed-fps 60 -- --chapter=2 --no-side-streets --city-survey=FILE</summary>
public static class CitySurvey
{
    const int Side = 540; const float Cell = 2f;
    static float _t;

    public static void Tick(SceneTree tree, float dt)
    {
        string path = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--city-survey="))?["--city-survey=".Length..];
        if (path == null || !WorldHome.Open || WorldHome.Kit is not { } kit || (_t += dt) < 6f) return;
        var space = kit.GetWorld3D().DirectSpaceState; var c = kit.CityCentre; var basis = WorldHome.Level.GlobalBasis; var back = basis.Inverse();
        var rows = new List<string>();
        for (int z = 0; z < Side; z++)
        {
            var row = new System.Text.StringBuilder();
            for (int x = 0; x < Side; x++)
            {
                var at = c + basis * new Vector3((x + 0.5f - Side * 0.5f) * Cell, 0f, (z + 0.5f - Side * 0.5f) * Cell);
                var hit = space.IntersectRay(new PhysicsRayQueryParameters3D { From = at + Vector3.Up * 140f, To = at + Vector3.Up * 0.4f, CollisionMask = 1 });
                float h = hit.Count > 0 ? hit["position"].AsVector3().Y - c.Y - Shared.Constants.WorldFootRise : 0f;
                row.Append((char)('0' + Mathf.Clamp(Mathf.CeilToInt(h / 1.5f), 0, 40)));   // 1.5 m a step
            }
            rows.Add(row.ToString());
        }
        var pts = new List<object[]>();
        void Point(string kind, string name, Vector3 v, float r) { var q = back * (v - c); if (new Vector2(q.X, q.Z).Length() < 530f) pts.Add(new object[] { kind, name, Mathf.Round(q.X * 10f) / 10f, Mathf.Round(q.Z * 10f) / 10f, Mathf.Round(q.Y * 10f) / 10f, r }); }
        foreach (var s in kit.Spots) Point("spot", s.ToString(), s.At, 7f);
        foreach (var (id, at) in kit.Places) Point("place", id, at, 4f);
        foreach (var (id, at) in kit.CityDistricts) Point("district", id, at, 0f);
        if (StreetDangers.Instance is { } d) foreach (var p in d.Posts) Point(p.Placed ? "post" : "post_unplaced", p.Id, p.At, p.Walk);
        foreach (var (id, path2) in kit.HeartStreetPaths) foreach (var v in path2) Point("street", id, v, 0f);
        foreach (var n in WorldHome.Level.FindChildren("*", "Node3D", true, false).OfType<Node3D>())
            if (n is Area3D or CharacterBody3D or OmniLight3D or Marker3D or Label3D or RigidBody3D) Point(n.GetType().Name, n.GetParent().Name + "/" + n.Name, n.GlobalPosition, 0f);
        foreach (var n in tree.Root.FindChildren("*", "Node3D", true, false).OfType<Node3D>())
            if (n is CharacterBody3D or Area3D && !WorldHome.Level.IsAncestorOf(n)) Point("outside", n.GetParent().Name + "/" + n.Name, n.GlobalPosition, 0f);
        foreach (var b in kit.GetChildren().OfType<CsgBox3D>().Where(b => b.Name.ToString().Contains("House_")))
            pts.Add(new object[] { "house", b.Name.ToString(), (back * (b.GlobalPosition - c)).X, (back * (b.GlobalPosition - c)).Z, b.Size.Y, b.Size.X, b.Size.Z, b.GlobalRotation.Y });
        System.IO.File.WriteAllText(path, System.Text.Json.JsonSerializer.Serialize(new { side = Side, cell = Cell, rows, pts }));
        GD.Print($"[survey] {path}: {pts.Count} points");
        tree.Quit();
    }
}
