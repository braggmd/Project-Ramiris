using System.Collections.Generic;
using System.Text.Json;
using Godot;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>Element setups round the Act 3 to 5 fights (12/04, [DRAFT - Claude]): data/levels/encounter_chem.json
/// lists, per encounter id, the ground (surfaces), breakable blocks (cracked, supportedBy) and fixed sources (a brazier,
/// a cold draft) to build round the fight's centre when <see cref="EncounterStage"/> begins. They hang under the stage,
/// so they go when the fight's node goes. The same pieces as the block-out chem_* objects, without a level.</summary>
public partial class EncounterChemistry : Node3D
{
    public const string File = "res://data/levels/encounter_chem.json";
    public sealed record Piece(string Kind, string Id, string What, Vector2 At, float Y, Vector3 Size, bool Cracked, string SupportedBy, bool Outdoors, float Frozen, float Every, float Strength, float Radius, float Hp = 0f);
    public static readonly Dictionary<string, (string note, List<Piece> pieces)> Setups = new();
    static bool _loaded, _hooked;
    public static int Built { get; private set; }

    public string EncounterId = "";
    public readonly Dictionary<string, Breakable> Blocks = new();
    readonly List<(Vector3 at, Stimulus s, float every, float strength, float radius)> _sources = new();
    readonly List<float> _t = new();

    /// <summary>Hooks the stage (once). ElementWorld calls it when the world wires.</summary>
    public static void Hook()
    {
        if (_hooked) return;
        _hooked = true;
        EncounterStage.OnBegan += (stage, centre) => { if (GodotObject.IsInstanceValid(stage)) Build(stage, stage.Id, centre); };
    }

    public static void Load()
    {
        if (_loaded) return;
        _loaded = true;
        Setups.Clear();
        var text = FileAccess.GetFileAsString(File);
        if (string.IsNullOrEmpty(text)) return;
        using var doc = JsonDocument.Parse(text, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        if (!doc.RootElement.TryGetProperty("encounters", out var all)) return;
        foreach (var e in all.EnumerateObject())
        {
            var list = new List<Piece>();
            string note = e.Value.TryGetProperty("note", out var n) ? n.GetString() : "";
            foreach (var p in e.Value.GetProperty("pieces").EnumerateArray())
            {
                string S(string k, string f = "") => p.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : f;
                float F(string k, float f) => p.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetSingle() : f;
                float[] A(string k) { var r = new List<float>(); if (p.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Array) foreach (var x in v.EnumerateArray()) r.Add(x.GetSingle()); return r.ToArray(); }
                var at = A("at"); var sz = A("size");
                var kind = S("k");
                var size = kind == "surface" ? new Vector3(sz.Length > 0 ? sz[0] : 2f, 0f, sz.Length > 1 ? sz[1] : 2f) : new Vector3(sz.Length > 0 ? sz[0] : 1f, sz.Length > 1 ? sz[1] : 1f, sz.Length > 2 ? sz[2] : 1f);
                list.Add(new Piece(kind, S("id"), kind == "surface" ? S("surface", "stone") : kind == "block" ? S("mat", "stone") : S("stimulus", "heat"),
                    new Vector2(at.Length > 0 ? at[0] : 0f, at.Length > 1 ? at[1] : 0f), F("y", 0f), size,
                    p.TryGetProperty("cracked", out var c) && c.ValueKind == JsonValueKind.True, S("supportedBy"),
                    !(p.TryGetProperty("outdoors", out var o) && o.ValueKind == JsonValueKind.False), F("frozen", 0f),
                    F("every", 4f), F("strength", 0.6f), F("radius", 0.6f), F("hp", 0f)));
            }
            Setups[e.Name] = (note, list);
        }
    }

    /// <summary>Builds an encounter's setup round <paramref name="centre"/> under <paramref name="parent"/>. Null when the
    /// encounter has none.</summary>
    public static EncounterChemistry Build(Node parent, string id, Vector3 centre)
    {
        Load();
        if (parent == null || !Setups.TryGetValue(id, out var setup)) return null;
        var root = new EncounterChemistry { Name = "ElementSetup", EncounterId = id };
        parent.AddChild(root);
        root.GlobalPosition = centre;
        var supports = new List<(Breakable b, string ids)>();
        foreach (var p in setup.pieces)
        {
            var at = centre + new Vector3(p.At.X, 0f, p.At.Y);
            switch (p.Kind)
            {
                case "surface":
                {
                    var kind = LevelChemistry.ParseSurface(p.What);
                    // placed before it enters the tree: its _Ready paints the cells where it stands
                    var surf = new ElementSurface { Name = "Surface_" + p.What, Kind = kind, Size = new Vector2(p.Size.X, p.Size.Z), Outdoors = p.Outdoors, Position = new Vector3(p.At.X, 0.03f, p.At.Y) };
                    root.AddChild(surf);
                    if (p.Frozen > 0f && kind == Surface.Water) ElementWorld.Grid.FreezeRect(surf.GlobalPosition, surf.Size, p.Frozen);
                    break;
                }
                case "block":
                {
                    var mat = LevelChemistry.ParseMat(p.What);
                    var box = new CsgBox3D { Name = string.IsNullOrEmpty(p.Id) ? "Block" : p.Id, Size = p.Size, UseCollision = true, Material = LevelChemistry.BlockMat(mat), Position = new Vector3(p.At.X, p.Y + p.Size.Y * 0.5f, p.At.Y) };
                    root.AddChild(box);
                    var b = new Breakable { Name = "Breakable", Mat = mat, Owned = false, Cracked = p.Cracked, MaxHp = p.Hp, Outdoors = p.Outdoors };
                    box.AddChild(b);
                    if (!string.IsNullOrEmpty(p.Id)) root.Blocks[p.Id] = b;
                    if (p.SupportedBy.Length > 0) supports.Add((b, p.SupportedBy));
                    break;
                }
                case "source":
                    root._sources.Add((at + Vector3.Up * Mathf.Max(0.05f, p.Y), LevelChemistry.ParseStimulus(p.What), Mathf.Max(0.2f, p.Every), p.Strength, p.Radius));
                    root._t.Add(0.5f);
                    break;
            }
        }
        foreach (var (b, ids) in supports)
            foreach (var sid in ids.Split(',', System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries))
                if (root.Blocks.TryGetValue(sid, out var s)) b.SupportedBy.Add(s);
        Built++;
        return root;
    }

    public int Sources => _sources.Count;

    /// <summary>Fires the fixed sources (tests call it with their own step).</summary>
    public void Tick(float d)
    {
        for (int i = 0; i < _sources.Count; i++)
        {
            if ((_t[i] -= d) > 0f) continue;
            _t[i] = _sources[i].every;
            var s = _sources[i];
            ElementWorld.ApplyStimulusAt(s.at, s.s, s.strength, s.radius, this);
        }
    }

    public override void _PhysicsProcess(double delta) { if (ElementWorld.AutoStep) Tick((float)delta); }
}
