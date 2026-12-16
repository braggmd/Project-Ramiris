using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9 world chemistry (12/03): Lucendra inside its walls (the open world's greybox city, RegionKit.BuildCity).
/// - District materials: the Lumen Ring, the Civic Heart (the Council Hall), the Crown Terraces and the Citadel Spine are
///   cut stone (break_rebuilt, never burn); Warrenrow, Dustveil, Inkward and Parkside are timber on plank yards, so a fire
///   walks yard to yard and house to house; the Veinworks is iron sheds (conducts, never burns).
/// - Fire breaks: each timber district ends at a paved stone avenue (a ring at FireBreakRadius round its centre), so a blaze
///   burns out its own district and never jumps to the next. The Lumen Canal is a second break on the city's east side.
/// - The Citadel: its keep and its hilltop yard are stone, far above any street fire (canon 12/03: a castle on a raised
///   hill west of the plaza; the Council Hall stays in the city's civic heart).
/// - Water: four fountains round the Lumen pillar and one before the Council Hall (Aqua refills, Frost freezes, a spark
///   runs through the basin), and the Lumen Canal (north to south, cut by bridges into reaches; a spark runs one reach).
/// - The law inside the walls: every house in the city is owned. Where a house stands decides whose law it breaks: the
///   district's "law" (data/world/districts) is the guard's almost everywhere, Dustveil's is the syndicates'. Outside the
///   walls, the towns keep the guard's law and the wilds have none (PropertyLaw.Jurisdiction).
/// Positions of the fountains, canal and avenues are guesses on the greybox; the art thread's city plan wins.</summary>
public partial class LevelChemistry
{
    public const float FireBreakRadius = 100f, CanalX = 140f, CanalWidth = 6f;
    static readonly HashSet<string> StoneDistricts = new() { "lumen_ring", "civic_heart", "crown_terraces", "citadel_spine" };
    static readonly HashSet<string> TimberDistricts = new() { "warrenrow", "dustveil", "inkward", "parkside" };

    public readonly Dictionary<string, List<Breakable>> CityHouses = new();
    public readonly List<Vector3> Fountains = new();
    public readonly Dictionary<string, List<Vector3>> CityYards = new();
    public readonly List<Rect2> CanalReaches = new();
    public readonly Dictionary<string, string> DistrictLaw = new();
    public Breakable CitadelKeep { get; private set; }
    Vector3 _cityAt; float _cityR;

    void Lucendra(RegionKit k)
    {
        if (k.CityRadius <= 0f) return;
        _cityAt = k.CityCentre; _cityR = k.CityRadius;
        float ground = k.CityCentre.Y;
        foreach (var (id, at) in k.CityDistricts)
        {
            var mat = StoneDistricts.Contains(id) ? StructMat.Stone : TimberDistricts.Contains(id) ? StructMat.Timber : StructMat.Metal;
            var list = CityHouses[id] = new();
            foreach (var h in k.FindChildren($"CityHouse_{id}_*", "", true, false).OfType<Node3D>())
            {
                list.Add(Add(h, mat, owned: true, hp: mat == StructMat.Timber ? 220f : 0f));
                if (mat != StructMat.Timber || RectOf(h) is not { } r) continue;
                // the yard: planks round the house, a few metres out, so a burning house lights its neighbours' yards
                var box = h.GlobalTransform * ((VisualInstance3D)h).GetAabb();
                var yard = r.rect.Grow(3f);
                ElementWorld.Grid.PaintRegion(yard, box.Position.Y + 0.02f, Surface.Planks);
                if (!CityYards.TryGetValue(id, out var ys)) CityYards[id] = ys = new();
                ys.Add(new Vector3(r.rect.GetCenter().X, box.Position.Y + 0.02f, r.rect.GetCenter().Y));
                Painted++;
            }
            if (TimberDistricts.Contains(id))
            {
                // the paved avenue round it: 32 stone squares on a ring (rectangles on the grid)
                for (int i = 0; i < 32; i++)
                {
                    float a = i * Mathf.Tau / 32f;
                    var p = at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * FireBreakRadius;
                    ElementWorld.Grid.PaintRegion(new Rect2(p.X - 10f, p.Z - 10f, 20f, 20f), ground + 0.02f, Surface.Stone);
                }
            }
            DistrictLaw[id] = DistrictLawOf(id);
        }
        // the Citadel on its hill: the keep is stone, the hilltop yard is stone
        if (k.CityDistricts.TryGetValue("citadel_spine", out var cit))
        {
            if (k.FindChild("CitadelKeep", true, false) is Node3D keep) CitadelKeep = Add(keep, StructMat.Stone, owned: true, hp: 4000f);
            ElementWorld.Grid.PaintRegion(new Rect2(cit.X - 60f, cit.Z - 60f, 120f, 120f), cit.Y + 0.02f, Surface.Stone);
        }
        // fountains: four round the Lumen pillar, one before the Council Hall
        var spots = new List<Vector3>();
        if (k.CityDistricts.TryGetValue("lumen_ring", out var lumen))
            for (int i = 0; i < 4; i++) { float a = Mathf.Pi * 0.25f + i * Mathf.Pi * 0.5f; spots.Add(lumen + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (k.Heart ? Remiris.Shared.Constants.WorldHeartClear + 12f : 30f)); }   // world home: out on the Ring's streets, past the plaza's terraces
        if (k.CityDistricts.TryGetValue("civic_heart", out var civic)) spots.Add(civic + new Vector3(0, 0, 40f));
        foreach (var f in spots)
        {
            var basin = new CsgCylinder3D { Name = "Fountain", Radius = 4f, Height = 0.9f, Sides = 20, Material = BlockMat(StructMat.Stone), UseCollision = true };
            Level.AddChild(basin); basin.GlobalPosition = f + Vector3.Up * 0.45f;
            Remiris.Art.ProxyCity.Fountain(basin);   // v9 art swap (DRAFT)
            WaterMesh(new Vector3(f.X, ground + 0.8f, f.Z), new Vector2(5.4f, 5.4f));
            ElementWorld.Grid.PaintRegion(new Rect2(f.X - 2.8f, f.Z - 2.8f, 5.6f, 5.6f), ground + 0.8f, Surface.Water, true);
            Fountains.Add(f with { Y = ground + 0.8f });
            Painted++;
        }
        // the Lumen Canal: north to south east of the Lumen Ring, bridges at the Processional and every 90 m
        float x = _cityAt.X + CanalX;
        float[] bridges = { -90f, 0f, 90f };
        float z0 = _cityAt.Z - _cityR * 0.5f, z1 = _cityAt.Z + _cityR * 0.5f;
        var cuts = new List<float> { z0 };
        foreach (var b in bridges) { cuts.Add(_cityAt.Z + b - 4f); cuts.Add(_cityAt.Z + b + 4f); }
        cuts.Add(z1);
        for (int i = 0; i + 1 < cuts.Count; i += 2)
        {
            var reach = new Rect2(x - CanalWidth * 0.5f, cuts[i], CanalWidth, cuts[i + 1] - cuts[i]);
            if (reach.Size.Y < 2f) continue;
            ElementWorld.Grid.PaintRegion(reach, ground - 0.4f, Surface.Water, true);
            WaterMesh(new Vector3(reach.GetCenter().X, ground + 0.19f, reach.GetCenter().Y), reach.Size);   // 12/10: over the climate wash (0.17), under the bridge decks; at -0.4 it never showed
            CanalReaches.Add(reach);
            Remiris.Art.ProxyCity.CanalBanks(Level, reach, ground);   // v9 art swap (DRAFT)
            Painted++;
        }
        foreach (var b in bridges) Remiris.Art.ProxyCity.Bridge(Level, new Vector3(x, ground, _cityAt.Z + b), 8f);   // v9 art swap (DRAFT)
        PropertyLaw.Jurisdiction = LawAt;
    }

    void WaterMesh(Vector3 at, Vector2 size)
    {
        var m = new MeshInstance3D { Name = "CityWater", Mesh = new PlaneMesh { Size = size }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.25f, 0.5f, 0.62f, 0.85f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.1f } };
        m.AddToGroup("no_batch");   // 12/10: see-through water drew nothing once merged
        Level.AddChild(m); m.GlobalPosition = at;
    }

    static string DistrictLawOf(string id)
    {
        var path = $"res://data/world/districts/{id}.json";
        if (!FileAccess.FileExists(path)) return "guard";
        try
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(path));
            return doc.RootElement.TryGetProperty("law", out var l) && l.ValueKind == JsonValueKind.String ? l.GetString() : "guard";
        }
        catch (JsonException) { return "guard"; }
    }

    /// <summary>Whose law holds at a point (PropertyLaw.Jurisdiction while this world is loaded).</summary>
    public string LawAt(Vector3 p)
    {
        var flat = new Vector2(p.X - _cityAt.X, p.Z - _cityAt.Z);
        if (_cityR > 0f && flat.Length() <= _cityR)
        {
            var kit = Level?.Kit as RegionKit;
            string best = "lumen_ring"; float bestD = float.MaxValue;
            if (kit != null)
                foreach (var (id, at) in kit.CityDistricts)
                {
                    float d = new Vector2(p.X - at.X, p.Z - at.Z).Length();
                    if (d < bestD) { bestD = d; best = id; }
                }
            return DistrictLaw.TryGetValue(best, out var law) && law is "syndicates" ? "syndicates" : "guard";
        }
        if (Level?.Kit is RegionKit rk && rk.Settlements.Any(s => (s.At with { Y = 0 }).DistanceTo(p with { Y = 0 }) < 60f)) return "guard";
        return "none";
    }

    public override void _ExitTree()
    {
        WildUnhook();
        if (PropertyLaw.Jurisdiction == (System.Func<Vector3, string>)LawAt) PropertyLaw.Jurisdiction = null;
    }
}
