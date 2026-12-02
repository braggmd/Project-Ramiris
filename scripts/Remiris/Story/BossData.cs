using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>v9: one JSON file per boss in data/bosses/ (systems thread, vault Claude/systems/Boss_data_spec_v1_OPTION.md).
/// The loader reads the fields the game acts on today and keeps the rest for later (phases, music, rewards, retry).
/// All boss content is [DRAFT - Claude]. PROTOTYPE numbers live in the files.</summary>
public sealed class BossData
{
    public const string Folder = "res://data/bosses/";
    public string Id = "", Name = "", Kind = "", Body = "";
    public float Health;
    public int Tier, ReformMax = Constants.WardAdaptMax, Braziers;
    public float ReformSeconds = Constants.WardReformSeconds, StaggerSeconds = Constants.WardBreakStun;
    public Polarity? StartWard, FinalWard;
    public bool BladeOnlyWard, FinalCelestial;
    /// <summary>startWard "per_build": the ward is chosen against the power the player leans on.</summary>
    public bool StartPerBuild;
    /// <summary>body "none": a Keeper met as a puzzle or a talk; nothing to fight.</summary>
    public bool NoFight => Body == "none";
    public readonly List<string> OnWin = new();

    public static IEnumerable<string> Ids()
    {
        using var d = DirAccess.Open(Folder);
        if (d == null) yield break;
        foreach (var f in d.GetFiles().OrderBy(x => x)) if (f.EndsWith(".json")) yield return f[..^5];
    }

    static bool Power(string s, out Polarity p) => System.Enum.TryParse(s, out p) && System.Enum.IsDefined(p);

    public static BossData Load(string id, List<string> errors)
    {
        var text = FileAccess.FileExists(Folder + id + ".json") ? FileAccess.GetFileAsString(Folder + id + ".json") : "";
        if (text.Length == 0) { errors.Add($"boss {id}: file not found"); return null; }
        return Parse(id, text, errors);
    }

    public static BossData Parse(string id, string json, List<string> errors)
    {
        var b = new BossData();
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            var r = doc.RootElement;
            string S(string k) => r.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
            float F(string k, float dflt) => r.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetSingle() : dflt;
            bool B(string k) => r.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.True;
            b.Id = S("id"); b.Name = S("name"); b.Kind = S("kind"); b.Body = S("body");
            b.Health = F("health", 0f); b.Tier = (int)F("tier", 0f);
            b.ReformMax = (int)F("reformMax", Constants.WardAdaptMax); b.ReformSeconds = F("reformSeconds", Constants.WardReformSeconds);
            b.StaggerSeconds = F("staggerSeconds", Constants.WardBreakStun); b.BladeOnlyWard = B("bladeOnlyWard");
            if (b.Id != id) errors.Add($"boss {id}: \"id\" says \"{b.Id}\" but the file is named {id}.json");
            if (b.Name.Length == 0) errors.Add($"boss {id}: needs a \"name\"");
            if (!b.NoFight && !EnemyDefs.Table.ContainsKey(b.Body)) errors.Add($"boss {id}: body \"{b.Body}\" is not an enemy kind (or \"none\")");
            if (!b.NoFight && b.Health <= 0f) errors.Add($"boss {id}: needs \"health\" above 0");
            if (b.Tier is not (0 or 2 or 3)) errors.Add($"boss {id}: tier must be 0, 2 or 3");
            string sw = S("startWard");
            if (sw == "per_build") b.StartPerBuild = true;
            else if (sw.Length > 0 && sw != "none") { if (Power(sw, out var p)) b.StartWard = p; else errors.Add($"boss {id}: startWard \"{sw}\" is not a power"); }
            if (b.Tier > 0 && b.StartWard == null && !b.StartPerBuild && !b.NoFight) errors.Add($"boss {id}: a tier {b.Tier} boss needs a startWard");
            string fw = S("finalWard");
            if (fw == "celestial") b.FinalCelestial = true;
            else if (fw.Length > 0) { if (Power(fw, out var p)) b.FinalWard = p; else errors.Add($"boss {id}: finalWard \"{fw}\" is not a power or \"celestial\""); }
            if (r.TryGetProperty("arena", out var arena) && arena.ValueKind == JsonValueKind.Array)
                foreach (var a in arena.EnumerateArray())
                    if (a.TryGetProperty("piece", out var pc) && pc.GetString() == "brazier" && a.TryGetProperty("count", out var n)) b.Braziers = n.GetInt32();
            if (r.TryGetProperty("onWin", out var win) && win.ValueKind == JsonValueKind.Array)
                foreach (var w in win.EnumerateArray()) if (w.ValueKind == JsonValueKind.String) b.OnWin.Add(w.GetString());
        }
        catch (JsonException ex) { errors.Add($"boss {id}: {ex.Message}"); return null; }
        return b;
    }
}

/// <summary>Arena piece: a brazier that feeds the Keeper's ward while it burns. A blade swing beside it puts it out.</summary>
public partial class Brazier : Node3D
{
    public bool Lit { get; private set; } = true;
    public static readonly List<Brazier> All = new();
    MeshInstance3D _flame; OmniLight3D _light;
    PlayerController _p;

    public static Brazier Make(Node root, Vector3 at, PlayerController p)
    {
        var b = new Brazier { Name = "Brazier", _p = p };
        root.AddChild(b);
        b.GlobalPosition = at;
        return b;
    }
    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);
    public override void _Ready()
    {
        AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.45f, BottomRadius = 0.25f, Height = 0.9f }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#3A3028"), Metallic = 0.6f }, Position = new Vector3(0, 0.45f, 0) });
        var fire = new StandardMaterial3D { AlbedoColor = new Color("#FF9A3C"), EmissionEnabled = true, Emission = new Color("#FF7A1A"), EmissionEnergyMultiplier = 3f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        _flame = new MeshInstance3D { Name = "Flame", Mesh = new SphereMesh { Radius = 0.3f, Height = 0.8f }, MaterialOverride = fire, Position = new Vector3(0, 1.25f, 0) };
        AddChild(_flame);
        _light = new OmniLight3D { LightColor = new Color("#FF9A3C"), LightEnergy = 2f, OmniRange = 6f, Position = new Vector3(0, 1.4f, 0) };
        AddChild(_light);
    }
    public void Set(bool lit) { Lit = lit; if (_flame != null) { _flame.Visible = lit; _light.Visible = lit; } }
    public override void _Process(double delta)
    {
        if (!Lit || _p == null || !IsInstanceValid(_p) || !_p.SwingActive) return;
        var to = _p.GlobalPosition - GlobalPosition; to.Y = 0f;
        if (to.Length() <= Constants.BrazierReach) { Set(false); Remiris.Audio.AudioHooks.Play("block"); }
    }
}

/// <summary>Runs one boss from its data file: spawns nothing itself (the campaign hands it the body), raises the ward
/// with the file's rules, builds the arena pieces and feeds the ward from lit braziers.</summary>
public partial class BossRunner : Node
{
    public BossData Data { get; private set; }
    public EnemyAI Body { get; private set; }
    public EnemyWard Ward { get; private set; }
    public readonly List<Brazier> Braziers = new();
    public int Lit => Braziers.Count(b => IsInstanceValid(b) && b.Lit);
    public int Relights { get; private set; }
    int _reformsSeen;

    public static BossRunner Attach(EnemyAI body, BossData data, PlayerController p, System.Func<Polarity, bool> holds)
    {
        var r = new BossRunner { Name = "BossRunner", Data = data, Body = body };
        body.AddChild(r);
        Callable.From(() =>
        {
            if (!IsInstanceValid(body)) return;
            body.Health.MaxHealth = data.Health;
            body.Health.Heal(data.Health);
        }).CallDeferred();
        Polarity? startWard = data.StartWard;
        if (data.StartPerBuild) startWard = EnemyWard.Adapt(Polarity.Thermal, null, EnemyWard.Favoured(), holds);
        if (data.Tier >= 2 && startWard is Polarity start)
        {
            var ward = EnemyWard.Answerable(start, holds) ?? (data.BladeOnlyWard ? start : (Polarity?)null);
            if (ward != null)
            {
                r.Ward = EnemyWard.Attach(body, ward.Value, data.Tier);
                r.Ward.ReformMax = data.ReformMax; r.Ward.ReformSeconds = data.ReformSeconds; r.Ward.BreakStun = data.StaggerSeconds;
                r.Ward.BladeOnlyAllowed = data.BladeOnlyWard; r.Ward.FinalWard = data.FinalWard; r.Ward.FinalCelestial = data.FinalCelestial;
            }
        }
        var root = body.GetParent();
        for (int i = 0; i < data.Braziers; i++)
        {
            float a = Mathf.Tau * i / data.Braziers;
            r.Braziers.Add(Brazier.Make(root, body.GlobalPosition + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Constants.BrazierRing, p));
        }
        return r;
    }

    public override void _Process(double delta)
    {
        if (Ward == null || Body == null || !IsInstanceValid(Body)) return;
        if (Ward.Up) Ward.Feed(Lit * Constants.BrazierHealPerSecond * (float)delta);
        if (Ward.Reforms > _reformsSeen)
        {   // each time the ward turns, the Keeper relights one brazier
            _reformsSeen = Ward.Reforms;
            var dark = Braziers.FirstOrDefault(b => IsInstanceValid(b) && !b.Lit);
            if (dark != null) { dark.Set(true); Relights++; }
        }
    }

    public override void _ExitTree()
    {
        foreach (var b in Braziers) if (IsInstanceValid(b)) b.QueueFree();
        if (Body != null && Body.Health != null && Body.Health.IsDead) foreach (var f in Data.OnWin) Remiris.Core.StoryFlags.Set(f);
    }
}
