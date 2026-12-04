using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Remiris.Art;

/// <summary>
/// v9 art (DRAFT, art thread 12/04): bodies for the living world. Townsfolk by job and place (data/anim/clips_folk.json:
/// tf_&lt;place&gt;_&lt;job&gt;_&lt;a|b&gt;, 13 places x their jobs x 2 builds) and wildlife by ecology creature (the wildlife rows
/// in data/anim/cast_map.json). Each body plays a clip for the AI thread's pose word (RegionKit.PoseOf /
/// LevelChemistry.PoseOf): people walk, idle, work, run, cry, cower, shout; animals idle, walk, graze, run, fly, lie,
/// hunker, stun, slip, swim. A seed varies skin, hair and height so a street is not one person twice.
/// Null bodies when the proxy art is not unpacked (tools/fetch_proxy_art.sh): the greybox stays.
/// </summary>
public static class LivingBodies
{
    public const string FolkPath = "res://data/anim/clips_folk.json";
    public const string FolkFolder = "res://art/proxy/anim/folk/";
    public static readonly string[] FolkWords = { "idle", "walk", "work", "run", "cry", "cower", "shout" };
    public static readonly string[] WildWords = { "idle", "walk", "graze", "run", "fly", "lie", "hunker", "stun", "slip", "swim" };
    /// <summary>One-shot words; the rest loop.</summary>
    static readonly HashSet<string> Once = new() { "cry", "shout" };

    // seeded variety (PROTOTYPE palette): skin and hair swapped for the model's marker colours
    static readonly string[] Skins = { "#f0d0b4", "#e0b896", "#c98f69", "#b97d58", "#a06a48", "#7a4e34", "#5a3a28" };
    static readonly string[] Hairs = { "#1a1410", "#2e2018", "#4a3020", "#6a4a2a", "#8a6a44", "#b89a6a", "#8a8680", "#d6d6d2", "#7a2e1a" };
    public const float HeightMin = 0.94f, HeightMax = 1.06f;   // PROTOTYPE

    static JsonDocument _folk;
    static JsonElement Folk_ { get { if (_folk == null && FileAccess.FileExists(FolkPath)) _folk = JsonDocument.Parse(FileAccess.GetFileAsString(FolkPath)); return _folk?.RootElement ?? default; } }
    static string Marker(string k) => Folk_.ValueKind == JsonValueKind.Object && Folk_.TryGetProperty("markers", out var m) ? m.GetProperty(k).GetString() : null;

    /// <summary>The place whose people wear this job: the district itself, else (a settlement or village) the Reach
    /// villages' colours, else the farms', else any place with the job. Null when no model has the job.</summary>
    public static string PlaceFor(string job, string district)
    {
        if (Folk_.ValueKind != JsonValueKind.Object) return null;
        var places = Folk_.GetProperty("places");
        bool Has(string p) => p != null && places.TryGetProperty(p, out var pl) && pl.GetProperty("jobs").EnumerateArray().Any(j => j.GetString() == job);
        if (Has(district)) return district;
        foreach (var p in new[] { "endless_reach", "east_farms" }) if (Has(p)) return p;
        return places.EnumerateObject().Select(p => p.Name).FirstOrDefault(Has);
    }

    /// <summary>The model file (under anim/folk/) for a person, or null.</summary>
    public static string FolkFile(string job, string district, int seed)
    {
        var place = PlaceFor(job, district);
        return place == null ? null : $"tf_{place}_{job}_{(((seed % 2) + 2) % 2 == 0 ? "a" : "b")}_anims.glb";
    }

    /// <summary>A townsperson's body (toon-banded, varied by the seed), or null when the art is not unpacked.</summary>
    public static Node3D Folk(string job, string district, int seed)
    {
        var file = FolkFile(job, district, seed);
        var n = file == null ? null : Load(FolkFolder + file);
        if (n == null) return null;
        ProxyArt.Toon(n);
        Vary(n, seed);
        Loops(n);
        n.Name = ProxyArt.LookName;
        n.SetMeta("living", "folk");
        Remiris.World.BodyMerge.Track(n);   // v9 draw-call pass 2: merged once it is placed
        return n;
    }

    /// <summary>An animal's body for an ecology creature id, or null (no row, or the art is not unpacked).</summary>
    public static Node3D Animal(string creature)
    {
        var row = WildRow(creature);
        if (row is not { } r || !r.TryGetProperty("set", out var set)) return null;
        var n = Load($"res://art/anim/{set.GetString()}_anims.glb") ?? Load($"res://art/proxy/anim/{set.GetString()}_anims.glb");
        if (n == null) return null;
        ProxyArt.Toon(n);
        Loops(n);
        n.Name = ProxyArt.LookName;
        n.SetMeta("living", "wild:" + creature);
        Remiris.World.BodyMerge.Track(n);   // v9 draw-call pass 2: merged once it is placed
        return n;
    }

    public static JsonElement? WildRow(string creature) => Remiris.Combat.CombatAnim.Section("wildlife", Remiris.AI.EnemyAI.WildArtKeyOf(creature));

    /// <summary>The clip a pose word plays on this body (null: keep what is playing).</summary>
    public static string ClipFor(Node3D look, string word)
    {
        if (look == null || string.IsNullOrEmpty(word)) return null;
        var kind = look.HasMeta("living") ? look.GetMeta("living").AsString() : "";
        if (kind == "folk") return "TF_" + (FolkWords.Contains(word) ? word : "idle");
        if (!kind.StartsWith("wild:") || WildRow(kind[5..]) is not { } row) return null;
        // a word the set lacks falls back: fly -> flap, glide, run; run -> flap (birds); anything else -> idle
        foreach (var k in word switch { "fly" => new[] { "fly", "flap", "glide", "run" }, "run" => new[] { "run", "flap" }, _ => new[] { word, "idle" } })
            if (row.TryGetProperty(k, out var c)) return c.GetString();
        return row.TryGetProperty("idle", out var i) ? i.GetString() : null;
    }

    /// <summary>Play the pose word's clip (no restart when it is already playing). Returns the clip.</summary>
    public static string Play(Node3D look, string word)
    {
        var clip = ClipFor(look, word);
        if (clip == null || Remiris.Combat.CombatAnim.FindPlayer(look) is not AnimationPlayer ap || !ap.HasAnimation(clip)) return clip;
        if (ap.CurrentAnimation != clip && !(Once.Contains(word) && ap.AssignedAnimation == clip)) ap.Play(clip, 0.15);
        look.SetMeta("living_clip", clip);
        return clip;
    }

    /// <summary>Skin, hair and height from the seed: the marker colours are swapped on this body's own materials.</summary>
    public static void Vary(Node3D n, int seed)
    {
        uint h = (uint)seed * 2654435761u;
        string skin = Skins[h % Skins.Length], hair = Hairs[(h / 7) % Hairs.Length];
        var mk = (s: "toon_c" + (Marker("skin") ?? "#c98f6a").TrimStart('#').ToLowerInvariant(), h: "toon_c" + (Marker("hair") ?? "#2e2019").TrimStart('#').ToLowerInvariant());
        void Walk(Node node)
        {
            if (node is MeshInstance3D mi && mi.Mesh != null)
                for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
                {
                    var m = mi.GetSurfaceOverrideMaterial(i) ?? mi.Mesh.SurfaceGetMaterial(i);
                    if (m == null) continue;
                    string col = m.ResourceName == mk.s ? skin : m.ResourceName == mk.h ? hair : null;
                    if (col != null) mi.SetSurfaceOverrideMaterial(i, Tint(m, new Color(col)));
                }
            foreach (var c in node.GetChildren()) Walk(c);
        }
        Walk(n);
        n.Scale = Vector3.One * Mathf.Lerp(HeightMin, HeightMax, (h >> 8) % 1000 / 999f);
        n.SetMeta("living_skin", skin); n.SetMeta("living_hair", hair);
    }

    static readonly Dictionary<(Material, Color), Material> TintCache = new();
    static Material Tint(Material m, Color c)
    {
        if (TintCache.TryGetValue((m, c), out var t)) return t;
        var d = (Material)m.Duplicate();
        if (d is ShaderMaterial sm) { sm.SetShaderParameter("albedo", c); sm.SetShaderParameter("shade", new Color(c.R * 0.6f, c.G * 0.56f, c.B * 0.6f)); }
        else if (d is BaseMaterial3D b) b.AlbedoColor = c;
        return TintCache[(m, c)] = d;
    }

    static void Loops(Node3D n)
    {
        if (Remiris.Combat.CombatAnim.FindPlayer(n) is not AnimationPlayer ap) return;
        foreach (var name in ap.GetAnimationList())
        {
            var a = ap.GetAnimation(name);
            bool once = name is "TF_cry" or "TF_shout" || name.EndsWith("_attack") || name.EndsWith("_hurt") || name.EndsWith("_fall");
            a.LoopMode = once ? Animation.LoopModeEnum.None : Animation.LoopModeEnum.Linear;
        }
    }

    /// <summary>The imported scene when the editor has imported it, else straight from the .glb file.</summary>
    static Node3D Load(string path)
    {
        if (!ProxyArt.On) return null;
        if (ResourceLoader.Exists(path) && ResourceLoader.Load<PackedScene>(path) is { } ps && ps.Instantiate() is Node3D n) return n;
        var abs = ProjectSettings.GlobalizePath(path);
        if (!System.IO.File.Exists(abs)) return null;
        var doc = new GltfDocument(); var st = new GltfState();
        return doc.AppendFromFile(abs, st) == Error.Ok ? doc.GenerateScene(st) as Node3D : null;
    }
}
