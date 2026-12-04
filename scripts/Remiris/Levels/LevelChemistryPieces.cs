using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9 world chemistry (OPTION, 12/03): chemistry pieces any block-out file can list as objects, so a level
/// designer builds puzzles from the world's own rules instead of a script per object. Positions are room-local floor
/// points, "size" is [w, h, l] in metres, as for every block-out object.
/// - chem_surface: a patch of ground. "surface": water, brush, grass, planks, metal, mud, snow, stone. "frozen": seconds
///   the water starts frozen for (a glacier plug: 0 = liquid; a big number = until someone thaws it).
/// - chem_block: a solid breakable block. "mat": timber, rope, cloth, stone, metal, ice, crystal, glass, ancient.
///   "cracked": true. "supportedBy": "id,id" (falls when they all break). Breaking it sets the state "&lt;id&gt;.broken".
/// - chem_source: a fixed source that gives off a stimulus every "every" seconds ("stimulus": shock, heat, cold, wet;
///   "strength", "radius"). A storm crystal in the wall, a steam vent, a cold draft.
/// - chem_sensor: sets the state "&lt;id&gt;.on" once its condition has held for "hold" seconds within "radius":
///   "when": shock (live water or metal), fire (burning ground or a burning block), ice (frozen ground), wet, heat
///   (fire or a hot block). "latch": false lets it switch off again (state "&lt;id&gt;.on" is then removed).
/// Doors whose opensWhen names a state ("r4_plate.on", "hg_curtain.broken") open by themselves (Blockout.SetState).</summary>
public partial class LevelChemistry
{
    public sealed class Source { public string Id; public Vector3 At; public Stimulus S; public float Every, Strength, Radius, T; }
    public sealed class Sensor { public string Id; public Vector3 At; public string When; public float Radius, Hold, T; public bool Latch, On; public MeshInstance3D Lamp; }

    public readonly List<Source> Sources = new();
    public readonly List<Sensor> Sensors = new();
    public readonly Dictionary<string, Breakable> Blocks = new();
    public event Action<string> SensorChanged;

    static readonly StandardMaterial3D LampOff = new() { AlbedoColor = new Color("#3A4250") };
    static readonly StandardMaterial3D LampOn = new() { AlbedoColor = new Color("#7FE7FF"), EmissionEnabled = true, Emission = new Color("#7FE7FF"), EmissionEnergyMultiplier = 2f };

    void Pieces()
    {
        if (Level?.Data == null) return;
        var supports = new List<(Breakable b, string ids)>();
        // the block-out's own chem_* objects, then the labyrinth overlay's (data/levels/labyrinth_chem.json, OPTION 12/04)
        var all = new List<(BlockoutData.Obj o, Node3D n)>();
        foreach (var r in Level.Data.AllRooms)
            foreach (var o in r.Objects.Where(o => o.Kind.StartsWith("chem_")))
                if (Level.Markers.TryGetValue(o.Id, out var m) && IsInstanceValid(m)) all.Add((o, m));
        all.AddRange(OverlayMarkers());
        foreach (var (o, n) in all)
            {
                n.GetNodeOrNull("Shape")?.QueueFree();      // the loader's plain marker box; the piece draws itself
                var size = o.Size ?? new Vector3(2f, 1f, 2f);
                switch (o.Kind)
                {
                    case "chem_surface":
                        {
                            var kind = ParseSurface(o.Str("surface", "water"));
                            var surf = new ElementSurface { Name = "Surface", Kind = kind, Size = new Vector2(size.X, size.Z), Outdoors = o.Str("outdoors", Level.Kit is RegionKit ? "true" : "false") == "true" };
                            n.AddChild(surf);
                            surf.Position = Vector3.Up * 0.03f;   // its _Ready paints the cells at this height
                            float frozen = o.Num("frozen", 0f);
                            if (frozen > 0f && kind == Surface.Water) ElementWorld.Grid.FreezeRect(surf.GlobalPosition, surf.Size, frozen);
                            Painted++;
                            break;
                        }
                    case "chem_block":
                        {
                            var mat = ParseMat(o.Str("mat", "stone"));
                            var box = new CsgBox3D { Name = "Block", Size = size, UseCollision = true, Material = BlockMat(mat) };
                            n.AddChild(box);
                            box.Position = Vector3.Up * size.Y * 0.5f;
                            var b = new Breakable { Name = "Breakable", Mat = mat, Owned = false, Cracked = o.Str("cracked") == "true" };
                            box.AddChild(b);
                            string id = o.Id;
                            b.Broke += _ => Level.SetState(id + ".broken");
                            Blocks[o.Id] = b;
                            if (o.Str("supportedBy") is { Length: > 0 } sup) supports.Add((b, sup));
                            Structures++;
                            break;
                        }
                    case "chem_source":
                        Sources.Add(new Source
                        {
                            Id = o.Id, At = n.GlobalPosition + Vector3.Up * 0.05f, S = ParseStimulus(o.Str("stimulus", "shock")),
                            Every = Mathf.Max(0.2f, o.Num("every", 2f)), Strength = o.Num("strength", 1f), Radius = o.Num("radius", 0.8f),
                        });
                        n.AddChild(new MeshInstance3D { Name = "Crystal", Mesh = new PrismMesh { Size = new Vector3(0.7f, 1.4f, 0.7f) }, MaterialOverride = LampOn, Position = Vector3.Up * 0.7f });
                        break;
                    case "chem_sensor":
                        {
                            var s = new Sensor
                            {
                                Id = o.Id, At = n.GlobalPosition, When = o.Str("when", "shock"), Radius = o.Num("radius", 0.9f),
                                Hold = o.Num("hold", 0.4f), Latch = o.Str("latch", "true") != "false",
                            };
                            s.Lamp = new MeshInstance3D { Name = "Lamp", Mesh = new SphereMesh { Radius = 0.18f, Height = 0.36f }, MaterialOverride = LampOff, Position = Vector3.Up * 1.4f };
                            n.AddChild(s.Lamp);
                            n.AddChild(new MeshInstance3D { Name = "Post", Mesh = new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.05f, Height = 1.2f }, MaterialOverride = LampOff, Position = Vector3.Up * 0.7f });
                            Sensors.Add(s);
                            break;
                        }
                }
            }
        foreach (var (b, ids) in supports)
            foreach (var id in ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                if (Blocks.TryGetValue(id, out var s)) b.SupportedBy.Add(s);
    }

    /// <summary>Runs the sources and sensors (called every physics frame; tests call it with their own step).</summary>
    public void TickPieces(float d)
    {
        foreach (var s in Sources)
        {
            s.T -= d;
            if (s.T > 0f) continue;
            s.T = s.Every;
            ElementWorld.ApplyStimulusAt(s.At, s.S, s.Strength, s.Radius, Level);
        }
        foreach (var s in Sensors)
        {
            bool now = Holds(s);
            s.T = now ? s.T + d : 0f;
            bool on = s.On ? (s.Latch || now) : s.T >= s.Hold;
            if (on == s.On) continue;
            s.On = on;
            s.Lamp.MaterialOverride = on ? LampOn : LampOff;
            if (on) Level.SetState(s.Id + ".on"); else Level.States.Remove(s.Id + ".on");
            SensorChanged?.Invoke(s.Id);
        }
    }

    bool Holds(Sensor s)
    {
        var cells = ElementWorld.Grid.In(s.At + Vector3.Up * 0.05f, s.Radius);
        switch (s.When)
        {
            case "shock":
                if (cells.Any(c => c.Charge > 0f && (Stimuli.Conducts(c.Now) || c.Wet > 0f))) return true;
                return Near(s).Any(b => b.Charged > 0f);
            case "fire": return cells.Any(c => c.Burning) || Near(s).Any(b => b.Burning);
            case "heat": return cells.Any(c => c.Burning || c.Heat > 0.3f) || Near(s).Any(b => b.Burning || b.Heat > 0.3f);
            case "ice": return cells.Any(c => c.Now == Surface.Ice);
            case "wet": return cells.Any(c => c.IsWet);
            // a basin is clean once none of its sludge (or sludge burnt to ash) is left and some of it ran clear
            case "clean": return cells.Any(c => c.Cleaned) && !cells.Any(c => c.Base == Surface.Sludge);
            default: return false;
        }
    }

    IEnumerable<Breakable> Near(Sensor s) => Blocks.Values.Where(b => !b.Broken && b.DistanceTo(s.At) <= s.Radius);

    public Sensor SensorById(string id) => Sensors.FirstOrDefault(s => s.Id == id);

    internal static Surface ParseSurface(string s) => Enum.TryParse<Surface>(s, true, out var v) ? v : Surface.Stone;
    internal static StructMat ParseMat(string s) => Enum.TryParse<StructMat>(s, true, out var v) ? v : StructMat.Stone;
    internal static Stimulus ParseStimulus(string s) => Enum.TryParse<Stimulus>(s, true, out var v) ? v : Stimulus.Shock;

    static readonly Dictionary<StructMat, StandardMaterial3D> _mats = new();
    internal static StandardMaterial3D BlockMat(StructMat m)
    {
        if (_mats.TryGetValue(m, out var x)) return x;
        var col = m switch
        {
            StructMat.Ice => new Color(0.68f, 0.86f, 0.96f, 0.82f),
            StructMat.Metal => new Color("#4C525C"),
            StructMat.Crystal => new Color("#5FD4E8"),
            StructMat.Timber => new Color("#7A5535"),
            StructMat.Glass => new Color(0.8f, 0.9f, 0.95f, 0.5f),
            StructMat.Ancient => new Color("#E6DCC2"),
            _ => new Color("#7D7A74"),
        };
        x = new StandardMaterial3D { AlbedoColor = col, Roughness = m is StructMat.Ice or StructMat.Glass ? 0.15f : 0.85f };
        if (col.A < 1f) x.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        if (m == StructMat.Crystal) { x.EmissionEnabled = true; x.Emission = col; x.EmissionEnergyMultiplier = 0.4f; }
        return _mats[m] = x;
    }
}

public partial class LevelChemistry
{
    /// <summary>Aqua's tide (art kit 12/03): from the half-way mark up, the whole tidal flat is one connected pool, so a
    /// spark anywhere in it shocks everyone standing in it, the player too (the charge spreads up to ElementTuning.ChargeMaxCells).
    /// It drains back to unconnected puddles below the mark. Site pools, basins and sludge painted on top keep their own cells.</summary>
    public bool TideFlooded { get; private set; }
    public static readonly Rect2 TideFlat = new(-200f, -50f, 400f, 900f);   // level frame x, z (aqua world 400 x 900)
    float _tideT;
    Rect2 _tideRect;

    void Tide(AquaKit k, float d)
    {
        if ((_tideT += d) < 0.5f) return;
        _tideT = 0f;
        SetTide(k.TideLevel >= (LevelTuning.TideLow + LevelTuning.TideHigh) * 0.5f, k.TideLevel);
    }

    public void SetTide(bool flooded, float level)
    {
        if (flooded == TideFlooded) return;
        TideFlooded = flooded;
        if (flooded)
        {
            var a = Level.ToGlobal(new Vector3(TideFlat.Position.X, level, TideFlat.Position.Y));
            var b = Level.ToGlobal(new Vector3(TideFlat.End.X, level, TideFlat.End.Y));
            _tideRect = new Rect2(Mathf.Min(a.X, b.X), Mathf.Min(a.Z, b.Z), Mathf.Abs(b.X - a.X), Mathf.Abs(b.Z - a.Z));
            ElementWorld.Grid.PaintRegion(_tideRect, a.Y, Surface.Water);
        }
        else ElementWorld.Grid.ClearRegion(_tideRect, Surface.Water);
    }
}
