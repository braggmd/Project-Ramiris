using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;

namespace Remiris.Art;

/// <summary>
/// v9 art (art thread 12/04): bodies for the living world. Townsfolk by job and place (data/anim/clips_folk.json:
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
    /// <summary>12/31: seated, for bodies on a rig only (a glb body has no such clip and idles).</summary>
    public static readonly string[] SitWords = { "sit", "sit_talk", "sit_eat" };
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

    // v10 clean-up (12/04): a townsperson's model loads on a worker thread before their body is made. The first load of a
    // folk .glb on the main thread cost 15-18 ms, inside the city's life step (the busiest-night frame check failed).
    sealed class FolkLoad { public bool Ready; public PackedScene Scene; public int Polled = -1; }
    static int _step;
    static HashSet<string> _folkFiles;
    /// <summary>The folk folder's imported models, listed once (an imported .glb has a .import, or a .remap in an export).</summary>
    static bool FolkFileListed(string file)
    {
        if (_folkFiles == null)
        {
            _folkFiles = new();
            foreach (var f in DirAccess.GetFilesAt(FolkFolder) ?? System.Array.Empty<string>())
                if (f.EndsWith(".import")) _folkFiles.Add(f[..^7]); else if (f.EndsWith(".remap")) _folkFiles.Add(f[..^6]);
        }
        return _folkFiles.Contains(file);
    }
    /// <summary>A new life step: each loading file may be asked about once more.</summary>
    public static void NextStep() => _step++;
    static readonly Dictionary<string, FolkLoad> _folkLoads = new();
    /// <summary>True when this person's model can be made now without a load or an instancing on the main thread (or
    /// there is nothing to load: art off, no row, no imported file). False starts that work in the background; ask
    /// again next step. Cheap: the loader is asked about a file at most once a life step.</summary>
    /// <summary>Tests and teleports that need the bodies this step: loads on the main thread and ignores the life step's
    /// body budget (the pre-0013 behaviour). Leave it off in play.</summary>
    public static bool Immediate;
    // a threaded load request costs ~1 ms of the main thread (a whole district asking at once was 3-5 ms)
    const int MaxRequestsPerStep = 1;
    static int _requestStep = -1, _requests;

    public static bool FolkReady(string job, string district, int seed)
    {
        if (Crowd) return Immediate || Remiris.Characters.SkinnedBody.CrowdReady(PersonOf(job, district, seed).Look, PersonOf(job, district, seed).Shape);   // 12/13: the shared mesh is built on a worker first
        if (!ProxyArt.On || Immediate) return true;
        var file = FolkFile(job, district, seed);
        if (file == null) return true;
        var path = FolkFolder + file;
        if (!_folkLoads.TryGetValue(path, out var fl))
        {
            _folkLoads[path] = fl = new FolkLoad();
            if (!FolkFileListed(file)) { fl.Ready = true; return true; }   // no import: Folk reads the .glb itself
            if (ResourceLoader.HasCached(path)) { fl.Ready = true; fl.Scene = EngineCalls.Load<PackedScene>(path); return ReadyToMake(path, file, fl.Scene); }
            if (_requestStep == _step && _requests >= MaxRequestsPerStep) { _folkLoads.Remove(path); return false; }   // asked again next step
            if (_requestStep != _step) { _requestStep = _step; _requests = 0; }
            _requests++;
            ResourceLoader.LoadThreadedRequest(path, "PackedScene");
            fl.Polled = _step;
            return false;
        }
        if (fl.Ready) return ReadyToMake(path, file, fl.Scene);
        if (fl.Polled == _step) return false;
        fl.Polled = _step;
        switch (ResourceLoader.LoadThreadedGetStatus(path))
        {
            case ResourceLoader.ThreadLoadStatus.InProgress: return false;
            case ResourceLoader.ThreadLoadStatus.Loaded:
                fl.Scene = ResourceLoader.LoadThreadedGet(path) as PackedScene;   // held here, so it stays cached
                fl.Ready = true;
                return ReadyToMake(path, file, fl.Scene);
            default: fl.Ready = true; return true;   // failed: Folk tries the plain way and says why
        }
    }

    // The model is also put together (instanced) on a worker thread, one ahead per file: instancing a folk scene cost
    // ~4 ms of the life step. Folk() takes the prebuilt one; the toon look and tints stay on the main thread.
    static readonly Dictionary<string, Node3D> _prebuilt = new();
    static readonly HashSet<string> _prebuilding = new();
    static readonly object _preLock = new();
    public static bool NoPrebuild => System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--no-folk-prebuild") >= 0;

    static bool Prebuilt(string path, PackedScene ps)
    {
        if (NoPrebuild || ps == null) return true;
        lock (_preLock)
        {
            if (_prebuilt.ContainsKey(path)) return true;
            if (_prebuilding.Contains(path)) return false;
            _prebuilding.Add(path);
            Remiris.Core.Workers.Run(() =>
            {
                Node3D n = null;
                try { n = ps.Instantiate() as Node3D; } catch (System.Exception) { }
                lock (_preLock)
                {
                    _prebuilding.Remove(path);
                    if (n == null) return;
                    if (_dropLanding) { n.CallDeferred(Node.MethodName.Free); if (_prebuilding.Count == 0) _dropLanding = false; }
                    else _prebuilt[path] = n;
                }
            });
            return false;
        }
    }

    // A file's first body also worked out its toon and tint plans and looped its clips on the main thread (2-4 ms on
    // top of the body). That first-time work now runs on the prebuilt copy in a life step of its own, one file a step
    // and never in a step that made a body, so a step does one heavy thing at most.
    static int _busyStep = -1;
    public static bool StepBusy => _busyStep == _step;
    public static void MarkBusy() => _busyStep = _step;
    static bool Planned(string file) => _toonPlans.ContainsKey(file) && _varyPlans.ContainsKey(file) && _looped.Contains(file);

    static bool ReadyToMake(string path, string file, PackedScene ps)
    {
        if (!Prebuilt(path, ps)) return false;
        if (NoPrebuild || ps == null || Planned(file)) return true;
        if (StepBusy) return false;
        var n = TakePrebuilt(path);
        if (n == null) return true;
        ToonByPlan(n, file);
        VaryByPlan(n, file, 0);
        if (_looped.Add(file)) Loops(n);
        lock (_preLock) _prebuilt[path] = n;   // its own slot: only one copy of a file is ever being built
        MarkBusy();
        return false;
    }

    static bool _warmed;
    /// <summary>Once a run, while a region loads: makes one townsperson and throws it away, so the first body in the
    /// street does not pay the one-time costs (code warm-up, the toon shader and materials, ~15-20 ms).</summary>
    public static void WarmFolk(string job, string district, int seed)
    {
        if (_warmed || !ProxyArt.On) return;
        _warmed = true;
        var n = Folk(job, district, seed);
        if (n != null) { Play(n, "idle"); n.Free(); }
    }

    /// <summary>Frees the spare prebuilt models (a region closing). Ones still being built are freed when they land.</summary>
    public static void DropPrebuilt()
    {
        lock (_preLock)
        {
            foreach (var n in _prebuilt.Values) if (GodotObject.IsInstanceValid(n)) n.Free();
            _prebuilt.Clear();
            _dropLanding = _prebuilding.Count > 0;
        }
    }
    static bool _dropLanding;

    static readonly HashSet<string> _looped = new();

    // Which surfaces of a file are skin and hair, worked out once (Vary reads every surface's material name each time).
    static readonly Dictionary<string, List<(int[] at, int surface, Material mat, bool skin)>> _varyPlans = new();
    static void VaryByPlan(Node3D n, string file, int seed)
    {
        if (!_varyPlans.TryGetValue(file, out var plan))
        {
            var mk = (s: "toon_c" + (Marker("skin") ?? "#c98f6a").TrimStart('#').ToLowerInvariant(), h: "toon_c" + (Marker("hair") ?? "#2e2019").TrimStart('#').ToLowerInvariant());
            plan = new();
            void Walk(Node node, List<int> at)
            {
                if (node is MeshInstance3D mi && mi.Mesh != null)
                    for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
                    {
                        var m = mi.GetSurfaceOverrideMaterial(i) ?? mi.Mesh.SurfaceGetMaterial(i);
                        if (m == null) continue;
                        if (m.ResourceName == mk.s) plan.Add((at.ToArray(), i, m, true));
                        else if (m.ResourceName == mk.h) plan.Add((at.ToArray(), i, m, false));
                    }
                int k = 0;
                foreach (var c in node.GetChildren()) { at.Add(k++); Walk(c, at); at.RemoveAt(at.Count - 1); }
            }
            Walk(n, new List<int>());
            _varyPlans[file] = plan;
        }
        uint h = (uint)seed * 2654435761u;
        string skin = Skins[h % Skins.Length], hair = Hairs[(h / 7) % Hairs.Length];
        foreach (var (at, surface, mat, isSkin) in plan)
        {
            Node node = n;
            foreach (int i in at) node = node?.GetChildOrNull<Node>(i);
            if (node is MeshInstance3D mi) mi.SetSurfaceOverrideMaterial(surface, Tint(mat, new Color(isSkin ? skin : hair)));
        }
        n.Scale = Vector3.One * Mathf.Lerp(HeightMin, HeightMax, (h >> 8) % 1000 / 999f);
        n.SetMeta("living_skin", skin); n.SetMeta("living_hair", hair);   // as Vary does
    }

    // The toon look of a file, worked out once: which surfaces of which mesh nodes get which toon material. Later copies
    // get the same overrides straight away (ProxyArt.Toon reads every surface's material name each time).
    static readonly Dictionary<string, List<(int[] at, int surface, Material mat)>> _toonPlans = new();
    static void ToonByPlan(Node3D n, string file)
    {
        if (_toonPlans.TryGetValue(file, out var plan))
        {
            foreach (var (at, surface, mat) in plan)
            {
                Node node = n;
                foreach (int i in at) node = node?.GetChildOrNull<Node>(i);
                if (node is MeshInstance3D mi && surface < mi.GetSurfaceOverrideMaterialCount()) mi.SetSurfaceOverrideMaterial(surface, mat);
            }
            return;
        }
        ProxyArt.Toon(n);
        plan = new();
        void Walk(Node node, List<int> at)
        {
            if (node is MeshInstance3D mi && mi.Mesh != null)
                for (int s = 0; s < mi.GetSurfaceOverrideMaterialCount(); s++)
                    if (mi.GetSurfaceOverrideMaterial(s) is { } m) plan.Add((at.ToArray(), s, m));
            int k = 0;
            foreach (var c in node.GetChildren()) { at.Add(k++); Walk(c, at); at.RemoveAt(at.Count - 1); }
        }
        Walk(n, new List<int>());
        _toonPlans[file] = plan;
    }

    static Node3D TakePrebuilt(string path)
    {
        lock (_preLock) { if (_prebuilt.Remove(path, out var n)) return n; }
        return null;
    }

    /// <summary>12/13 crowd (tier 1): townsfolk wear the rigged body (CrowdLooks: class and district outfits, builds,
    /// ages, each person's walk). --old-folk keeps the proxy glb townsfolk.</summary>
    public static bool Crowd => Remiris.Characters.SkinnedBody.On && System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--old-folk") < 0 && !ForceOldFolk;
    /// <summary>Tests: the proxy glb townsfolk even with the rigged body on.</summary>
    public static bool ForceOldFolk;
    /// <summary>Jobs that only the rigged-body crowd dresses (no proxy glb): the Crown terraces' nobles, Flame members about the city.</summary>
    public static readonly HashSet<string> CrowdOnlyJobs = new() { "noble", "flame" };
    static readonly StringName RigMeta = "living_rig", QuickMeta = "living_quick", PaceMeta = "living_pace";
    /// <summary>12/29 body variety: how fast this townsperson covers ground (m/s): their own walk, or their own best run.
    /// The street moves them at the speed their legs show.</summary>
    public static float PaceOf(Node3D look, bool run) => run ? Remiris.Shared.Constants.LifePanicSpeed * (look?.GetMeta(QuickMeta, 1f).AsSingle() ?? 1f) : look?.GetMeta(PaceMeta, 1.4f).AsSingle() ?? 1.4f;

    /// <summary>A townsperson on the rigged body, facing +Z with feet at 0 (the holder turns the rig, which faces -Z).</summary>
    // the person a (job, district, seed) makes, kept while their body is waiting on its mesh (FolkReady asks every step)
    static readonly Dictionary<(string, string, int), Remiris.Characters.CrowdLooks.Person> _people = new();
    static Remiris.Characters.CrowdLooks.Person PersonOf(string job, string district, int seed)
    {
        if (_people.TryGetValue((job, district, seed), out var p)) return p;
        if (_people.Count > 256) _people.Clear();
        return _people[(job, district, seed)] = Remiris.Characters.CrowdLooks.For(job, district, seed);
    }

    public static Node3D CrowdFolk(string job, string district, int seed)
    {
        var p = PersonOf(job, district, seed);
        var n = new Node3D { Name = ProxyArt.LookName };
        var inner = new Node3D { Name = "Turn", Rotation = new Vector3(0f, Mathf.Pi, 0f) };
        n.AddChild(inner);
        var rig = Remiris.Characters.HumanRig.MakeCrowd(inner, p.Height, p.Look, p.Shape);
        rig.NpcStride = p.Stride; rig.NpcArmAmp = p.ArmAmp; rig.NpcHunch = p.Hunch; rig.NpcSway = p.Sway; rig.NpcCarry = p.Carry;
        rig.NpcIdleClip = p.Idle;
        uint h = (uint)seed * 2246822519u;
        rig.NpcIdleRate = 0.85f + (h % 300) / 1000f; rig.NpcIdlePhase = (h / 300 % 1000) / 100f;   // no two idle in step
        n.SetMeta("living", "folk");
        n.SetMeta("living_crowd", p.Class);
        n.SetMeta("living_speed", p.Speed);
        n.SetMeta(QuickMeta, p.Quick);
        n.SetMeta(PaceMeta, p.Speed * p.Height / 1.83f);
        n.SetMeta("living_idle", p.Idle ?? "");
        n.SetMeta("living_work", p.Work ?? "");
        n.SetMeta(RigMeta, rig);
        return n;
    }

    /// <summary>The crowd rig under a body made by CrowdFolk (null for other bodies).</summary>
    public static Remiris.Characters.HumanRig CrowdRig(Node3D look) =>
        look != null && look.HasMeta(RigMeta) && look.GetMeta(RigMeta).AsGodotObject() is Remiris.Characters.HumanRig r && GodotObject.IsInstanceValid(r) ? r : null;

    /// <summary>A townsperson's body (toon-banded, varied by the seed), or null when the art is not unpacked.</summary>
    public static Node3D Folk(string job, string district, int seed)
    {
        if (Crowd) return CrowdFolk(job, district, seed);   // (--old-folk: nobles and Flame members have no proxy model and stay capsules)
        var file = FolkFile(job, district, seed);
        var n = file == null ? null : TakePrebuilt(FolkFolder + file) ?? Load(FolkFolder + file);
        if (n == null) return null;
        ToonByPlan(n, file);
        VaryByPlan(n, file, seed);
        if (_looped.Add(file)) Loops(n);   // the clips are shared by every copy of the file: once is enough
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
    // v10 clean-up: the player is found once a body and kept on it; the tree search ran for every body every life step
    // (up to 5 ms of a step when a district's people came out)
    static readonly StringName ApMeta = "living_ap";
    static AnimationPlayer PlayerOf(Node3D look)
    {
        if (look.HasMeta(ApMeta) && look.GetMeta(ApMeta).AsGodotObject() is AnimationPlayer kept && GodotObject.IsInstanceValid(kept) && look.IsAncestorOf(kept)) return kept;
        var ap = Remiris.Combat.CombatAnim.FindPlayer(look);
        if (ap != null) look.SetMeta(ApMeta, ap);
        return ap;
    }

    public static string Play(Node3D look, string word)
    {
        if (CrowdRig(look) is { } rig) return PlayCrowd(look, rig, word);
        var clip = ClipFor(look, word);
        if (clip == null || PlayerOf(look) is not AnimationPlayer ap || !ap.HasAnimation(clip)) return clip;
        if (ap.CurrentAnimation != clip && !(Once.Contains(word) && ap.AssignedAnimation == clip)) ap.Play(clip, 0.15);
        look.SetMeta("living_clip", clip);
        return clip;
    }

    /// <summary>12/13 crowd: the pose word sets the rig's walk and stance (the rig poses itself every frame). Returns
    /// "crowd_" + the word it took.</summary>
    static string PlayCrowd(Node3D look, Remiris.Characters.HumanRig rig, string word)
    {
        if (!FolkWords.Contains(word ?? "") && !SitWords.Contains(word)) word = "idle";
        float speed = look.GetMeta("living_speed", 1.4f).AsSingle();
        string idle = look.GetMeta("living_idle", "").AsString(), work = look.GetMeta("living_work", "").AsString();
        rig.NpcPanic = word is "run" or "cower";
        rig.NpcSwing = 0f; rig.NpcSit = word switch { "sit" => 1, "sit_talk" => 2, "sit_eat" => 3, _ => 0 };
        switch (word)
        {
            case "walk": rig.NpcGaitSpeed = speed; rig.NpcIdleClip = idle; break;
            case "run": rig.NpcGaitSpeed = Remiris.Shared.Constants.LifePanicSpeed * look.GetMeta(QuickMeta, 1f).AsSingle(); rig.NpcIdleClip = idle; break;
            case "work": rig.NpcGaitSpeed = 0f; rig.NpcIdleClip = string.IsNullOrEmpty(work) ? idle : work; break;
            case "cower": rig.NpcGaitSpeed = 0f; rig.NpcIdleClip = "HR_loco_crouch"; break;
            case "cry": rig.NpcGaitSpeed = 0f; rig.NpcIdleClip = "HR_EM_palm"; break;
            case "shout": rig.NpcGaitSpeed = 0f; rig.NpcIdleClip = "HR_EM_point"; break;
            default: rig.NpcGaitSpeed = 0f; rig.NpcIdleClip = idle; break;
        }
        if (string.IsNullOrEmpty(rig.NpcIdleClip)) rig.NpcIdleClip = null;
        var clip = "crowd_" + word;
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
        if (ResourceLoader.Exists(path) && EngineCalls.Load<PackedScene>(path) is { } ps && ps.Instantiate() is Node3D n) return n;
        var abs = ProjectSettings.GlobalizePath(path);
        if (!System.IO.File.Exists(abs)) return null;
        var doc = new GltfDocument(); var st = new GltfState();
        return doc.AppendFromFile(abs, st) == Error.Ok ? doc.GenerateScene(st) as Node3D : null;
    }
}
