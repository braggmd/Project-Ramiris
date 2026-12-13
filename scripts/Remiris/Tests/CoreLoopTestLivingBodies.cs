using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.Combat;

namespace Remiris.Tests;

/// <summary>Living world bodies (DRAFT, art thread 12/04): townsfolk by job and place, wildlife with the AI thread's pose
/// words (idle, walk, graze, run, fly, lie, hunker; stun, slip, swim for the magic thread's beast modes). Tag: livingbodies.</summary>
public partial class CoreLoopTest
{
    /// <summary>4b. 12/13 crowd (tier 1) on the rigged body: one draw per person, shared meshes, class and district
    /// outfits, builds and ages, each person's own walk; the pose words drive the rig.</summary>
    async Task CrowdBodyChecks(string tag)
    {
        if (!Remiris.Characters.SkinnedBody.On) { Check(true, "livingbodies crowd (rigged body off: skipped)", "", tag); return; }
        int builds0 = Remiris.Characters.SkinnedBody.CrowdMeshBuilds, hits0 = Remiris.Characters.SkinnedBody.CrowdMeshHits;
        var made = new List<Node3D>();
        Node3D Make(string job, string district, int seed) { var n = LivingBodies.Folk(job, district, seed); if (n != null) { _main.AddChild(n); made.Add(n); } return n; }
        var a = Make("sweeper", "warrenrow", 3); var twin = Make("sweeper", "warrenrow", 3 + Remiris.Characters.CrowdLooks.Variants); var other = Make("sweeper", "warrenrow", 4);
        var noble = Make("noble", "crown_terraces", 1); var porter = Make("dock_porter", "veinworks", 2); var guard = Make("guard", "citadel_spine", 5);
        var flame = Make("flame", "civic_heart", 0); var scholar = Make("scholar", "inkward", 2); var beggar = Make("beggar", "dustveil", 1);
        await Frames(2);
        var rigA = LivingBodies.CrowdRig(a);
        // one mesh per person, merged head; one surface (Flame two: the lit seams)
        int Meshes(Node n) { int c = 0; void W(Node x) { if (x is MeshInstance3D mi && mi.Mesh != null && mi.Visible) c++; foreach (var ch in x.GetChildren()) W(ch); } W(n); return c; }
        var people = new[] { a, twin, other, noble, porter, guard, flame, scholar, beggar };
        var bad = new List<string>();
        foreach (var p in people)
        {
            var r = LivingBodies.CrowdRig(p);
            if (r == null || !r.IsCrowd || r.Skinned?.Mesh?.Mesh == null) { bad.Add((p?.Name ?? "null") + ": no crowd rig"); continue; }
            int m = Meshes(p), sf = r.Skinned.Mesh.Mesh.GetSurfaceCount();
            bool fl = p == flame;
            if (m != 1 || sf != (fl ? 2 : 1)) bad.Add($"{p.GetMeta("living_crowd")}: meshes={m} surfaces={sf}");
        }
        bool shared = rigA != null && LivingBodies.CrowdRig(twin)?.Skinned.Mesh.Mesh == rigA.Skinned.Mesh.Mesh && LivingBodies.CrowdRig(other)?.Skinned.Mesh.Mesh != rigA.Skinned.Mesh.Mesh;
        Check(bad.Count == 0 && shared && Remiris.Characters.SkinnedBody.CrowdMeshHits > hits0,
            "livingbodies crowd: each townsperson is one skinned mesh (head, clothes, hat and tools merged: one draw, the Flame's lit seams a second); two of the same kind share one mesh, another variant has its own",
            $"bad=[{string.Join("; ", bad.Take(6))}] shared={shared} builds={Remiris.Characters.SkinnedBody.CrowdMeshBuilds - builds0} hits={Remiris.Characters.SkinnedBody.CrowdMeshHits - hits0}", tag);

        // class and district: the outfit kit, the build; the Flame member is cloaked (hood up)
        string Kit(Node3D n) => n?.GetMeta("living_crowd").AsString();
        var fr = LivingBodies.CrowdRig(flame);
        bool classes = Kit(noble) == "noble" && Kit(porter) == "porter" && Kit(guard) == "guard" && Kit(flame) == "flame" && Kit(scholar) == "scholar" && Kit(beggar) == "beggar";
        var nob = Remiris.Characters.CrowdLooks.For("noble", "crown_terraces", 1); var dust = Remiris.Characters.CrowdLooks.For("beggar", "dustveil", 1);
        var flp = Remiris.Characters.CrowdLooks.For("flame", "civic_heart", 0);
        bool dressed = nob.Look.Folk == "f_noble" && nob.Look.Coat != null && dust.Look.Folk == "f_beggar" && flp.Look.FlameCloak == 1 && flp.Look.Flame != null;
        // variety over one street's worth of people: builds, ages, heights, skirts, beards
        var shapes = new HashSet<string>(); var heights = new HashSet<int>(); int old = 0, young = 0, women = 0, beards = 0;
        foreach (var (job, dis) in new[] { ("dock_porter", "veinworks"), ("scholar", "inkward"), ("noble", "crown_terraces"), ("beggar", "dustveil"), ("stall_keeper", "lumen_ring"), ("clerk", "civic_heart") })
            for (int sd = 0; sd < 12; sd++)
            {
                var p = Remiris.Characters.CrowdLooks.For(job, dis, sd);
                shapes.Add(p.Shape.Id.Split('~')[0]); heights.Add(Mathf.RoundToInt(p.Height * 100f));
                if (p.Old) old++; if (p.Young) young++; if (p.Woman) women++; if (p.Look.Beard != null) beards++;
            }
        Check(classes && dressed && shapes.Count >= 4 && heights.Count >= 20 && old > 0 && young > 0 && women > 6 && beards > 3,
            "livingbodies crowd: outfits by class and district (noble coat and hat, porter's sack, Guard tabard and kettle helm, scholar's gown, Dustveil rags, Flame cloaked over the armor); builds, ages, heights, women and beards vary across a street",
            $"classes={classes} dressed={dressed} shapes={string.Join(",", shapes)} heights={heights.Count} old={old} young={young} women={women} beards={beards}", tag);

        // the walk: speed, stride, posture and carries differ; the pose words drive the rig
        var speeds = new HashSet<int>(); var strides = new HashSet<int>(); var carries = new HashSet<int>(); var idles = new HashSet<string>();
        foreach (var job in new[] { "dock_porter", "scholar", "noble", "beggar", "guard", "letter_runner", "sweeper", "stall_keeper" })
            for (int sd = 0; sd < 6; sd++)
            {
                var p = Remiris.Characters.CrowdLooks.For(job, "lumen_ring", sd);
                speeds.Add(Mathf.RoundToInt(p.Speed * 20f)); strides.Add(Mathf.RoundToInt(p.Stride * 50f)); carries.Add(p.Carry); idles.Add(p.Idle);
            }
        string w = LivingBodies.Play(a, "walk"); float gw = rigA?.NpcGaitSpeed ?? -9f;
        string c = LivingBodies.Play(a, "cower"); bool cp = rigA != null && rigA.NpcPanic && rigA.NpcIdleClip == "HR_loco_crouch" && rigA.NpcGaitSpeed == 0f;
        string i = LivingBodies.Play(a, "idle"); bool ip = rigA != null && !rigA.NpcPanic && rigA.NpcGaitSpeed == 0f;
        await Frames(3);
        string pose = rigA?.Pose;
        Check(w == "crowd_walk" && gw > 0.5f && c == "crowd_cower" && cp && i == "crowd_idle" && ip && pose == "idle" && speeds.Count >= 6 && strides.Count >= 6 && carries.Count >= 4 && idles.Count >= 4,
            "livingbodies crowd: each townsperson walks at their own pace and stride with their own carry (hands behind, a sack on the shoulder, a staff, a book) and idle; walk, cower and idle set the rig's gait",
            $"walk={w}/{gw:0.00} cower={c}/{cp} idle={i}/{ip} pose={pose} speeds={speeds.Count} strides={strides.Count} carries={carries.Count} idles={idles.Count}", tag);
        // a new kind's mesh is built on a worker: the street waits for it (a life step never spends the ~20 ms), then it is shared
        var fresh = Remiris.Characters.CrowdLooks.For("gardener", "crown_terraces", 4);
        fresh.Look.CrowdKey += "|test" + Time.GetTicksMsec();
        int async0 = Remiris.Characters.SkinnedBody.CrowdAsyncBuilds;
        bool first = Remiris.Characters.SkinnedBody.CrowdReady(fresh.Look, fresh.Shape), later = false; int waited = 0;
        for (; waited < 600 && !later; waited++) { await Frame(); later = Remiris.Characters.SkinnedBody.CrowdReady(fresh.Look, fresh.Shape); }
        Check(!first && later && Remiris.Characters.SkinnedBody.CrowdAsyncBuilds > async0,
            "livingbodies crowd: a townsperson of a kind not seen yet waits for their mesh, built off the main thread, then steps out",
            $"first={first} later={later} frames={waited} async={Remiris.Characters.SkinnedBody.CrowdAsyncBuilds - async0}", tag);
        foreach (var n in made) n.QueueFree();
        await Frames(2);
    }

    async Task LivingBodiesTests()
    {
        const string tag = "livingbodies";
        ReleaseAll();
        CombatAnim.Load();
        // 1. every job in every district has two builds, each with the seven pose clips; settlements wear the Reach colours
        using var folk = JsonDocument.Parse(FileAccess.GetFileAsString(LivingBodies.FolkPath));
        var sets = folk.RootElement.GetProperty("sets");
        var miss = new List<string>(); int pairs = 0;
        foreach (var f in DirAccess.GetFilesAt("res://data/world/districts").Where(f => f.EndsWith(".json")))
        {
            using var d = JsonDocument.Parse(FileAccess.GetFileAsString("res://data/world/districts/" + f));
            string did = d.RootElement.GetProperty("id").GetString();
            foreach (var j in d.RootElement.GetProperty("people").GetProperty("jobs").EnumerateArray())
                if (!LivingBodies.CrowdOnlyJobs.Contains(j.GetString()))   // 12/13: nobles and Flame members are dressed by the crowd system only
                foreach (int seed in new[] { 0, 1 })
                {
                    pairs++;
                    var file = LivingBodies.FolkFile(j.GetString(), did, seed);
                    var key = file?.Replace("_anims.glb", "");
                    if (key == null || !key.StartsWith($"tf_{did}_") || !sets.TryGetProperty(key, out var s)) { miss.Add($"{did}.{j.GetString()}.{seed}"); continue; }
                    var clips = s.GetProperty("clips").EnumerateArray().Select(c => c.GetProperty("clip").GetString()).ToHashSet();
                    foreach (var w in LivingBodies.FolkWords) if (!clips.Contains("TF_" + w)) miss.Add($"{key}: TF_{w}");
                }
        }
        string village = LivingBodies.PlaceFor("farmer", "millbrook"), trader = LivingBodies.PlaceFor("verge_trader", "two_wells"), yard = LivingBodies.PlaceFor("yard_keeper", "lumen_ring");
        Check(miss.Count == 0 && village == "endless_reach" && trader == "endless_reach" && yard == "lumen_ring",
            "livingbodies every district's jobs have two townsfolk builds in that district's colours, each with idle, walk, work, run, cry, cower and shout; village folk and Verge traders wear the Reach's, the yard keeper the market's",
            $"pairs={pairs} miss=[{string.Join("; ", miss.Take(6))}] village={village} trader={trader} yard={yard}", tag);

        // 2. every plain wildlife species in ecology.json has its own body row with the pose words (birds fly)
        using var eco = JsonDocument.Parse(FileAccess.GetFileAsString("res://data/world/ecology.json"));
        var wbad = new List<string>(); int species = 0;
        foreach (var c in eco.RootElement.GetProperty("creatures").EnumerateArray())
        {
            string id = c.GetProperty("id").GetString(), kind = c.GetProperty("kind").GetString();
            if (kind != "wildlife" && id is not ("thunderhoof_bison" or "windstrider" or "thunderbird")) continue;
            species++;
            if (LivingBodies.WildRow(id) is not { } row) { wbad.Add(id + ": no row"); continue; }
            bool bird = row.TryGetProperty("flap", out _);
            foreach (var w in bird ? new[] { "idle", "walk", "graze", "fly", "lie", "hunker", "stun" } : new[] { "idle", "walk", "graze", "run", "lie", "hunker", "stun", "slip", "swim" })
                if (!row.TryGetProperty(w, out var cl) || CombatAnim.Get(cl.GetString()) == null) wbad.Add($"{id}.{w}");
            if (!bird && EnemyAI.WildArtKeyOf(id) is "rabbit" or "fox" or "red_deer" && id is not ("rabbit" or "fox" or "red_deer")) wbad.Add(id + ": borrows a body");
        }
        Check(wbad.Count == 0 && species >= 25, "livingbodies each wild species (and the charged herds and the Thunderbird) has its own body with idle, walk, graze, run or fly, lie, hunker and stun; land animals slip and swim too",
            $"species={species} bad=[{string.Join("; ", wbad.Take(8))}]", tag);

        // 3. a wild animal that fights wears its own model (eco tag), the greybox otherwise
        var fl = ProxyArt.FoeLook("wl_bear", "eco:brown_bear"); var fm = ProxyArt.FoeLook("wl_bison", "eco:moose");
        Check(fl?.file == "wl_bear_anims.glb" && fm?.file == "wl_moose_anims.glb" && ProxyArt.FoeLook("cultist", "eco:cultist")?.file == "cult_cultist_anims.glb",
            "livingbodies a bear or a moose that fights wears its own model; a cultist from the ecology table keeps the cultist's", $"bear={fl?.file} moose={fm?.file}", tag);

        // 4. live (proxy set unpacked): a sweeper in Warrenrow plays the pose words; two seeds give two faces and heights
        bool live = true; string seen = "no proxy set";
        LivingBodies.ForceOldFolk = true;   // 12/13: this is the proxy glb townsfolk's check (--old-folk); the crowd's is 4b
        if (ProxyArt.On && FileAccess.FileExists(LivingBodies.FolkFolder + LivingBodies.FolkFile("sweeper", "warrenrow", 3)))
        {
            var a = LivingBodies.Folk("sweeper", "warrenrow", 3); var b = LivingBodies.Folk("sweeper", "warrenrow", 8);
            _main.AddChild(a); _main.AddChild(b); await Frames(2);
            string r = LivingBodies.Play(a, "run"), w = LivingBodies.Play(a, "work"), c = LivingBodies.Play(b, "cower");
            var ap = CombatAnim.FindPlayer(a);
            bool differ = a.GetMeta("living_skin").AsString() != b.GetMeta("living_skin").AsString() || a.GetMeta("living_hair").AsString() != b.GetMeta("living_hair").AsString() || a.Scale != b.Scale;
            var m = LivingBodies.Animal("moose"); var h = LivingBodies.Animal("heron");
            _main.AddChild(m); _main.AddChild(h); await Frames(2);
            string mh = LivingBodies.Play(m, "hunker"), hf = LivingBodies.Play(h, "fly"), ml = LivingBodies.Play(m, "lie");
            live = r == "TF_run" && w == "TF_work" && c == "TF_cower" && ap?.CurrentAnimation == "TF_work" && differ && a.Scale.X is >= 0.93f and <= 1.07f
                   && mh == "WL_moose_hunker" && hf == "WL_heron_flap" && ml == "WL_moose_lie" && CombatAnim.FindPlayer(m)?.CurrentAnimation == "WL_moose_lie";
            seen = $"run={r} work={w} cower={c} playing={ap?.CurrentAnimation} differ={differ} scale={a.Scale.X:0.00} moose={mh}/{ml} heron={hf}";
            a.QueueFree(); b.QueueFree(); m.QueueFree(); h.QueueFree();
            await Frames(2);
        }
        LivingBodies.ForceOldFolk = false;
        await CrowdBodyChecks(tag);
        Check(live, "livingbodies a Warrenrow sweeper's model runs, works and cowers on the pose words, and two of them differ in face or height; a moose hunkers and lies, a heron flies (when the proxy set is unpacked)", seen, tag);

        // 5. the Azure Expanse's charged fauna (art 12/04): koi, reef warden, drake, sky whale, siren and behemoth have their own
        // bodies with every pose word, and their own moves: the warden's Aqua calm and slam, the drake's dive, the siren's song, the behemoth's maw and lures
        var sea = new[] { "luminous_koi", "reef_warden", "azure_drake", "sky_whale", "abyssal_siren", "trench_behemoth", "veil_phantom", "barnacle_hulk" };
        var sbad = new List<string>();
        foreach (var id in sea)
        {
            if (LivingBodies.WildRow(id) is not { } row) { sbad.Add(id + ": no row"); continue; }
            foreach (var w in new[] { "idle", "walk", "graze", "run", "fly", "lie", "hunker", "stun", "slip", "swim", "hurt", "fall" })
                if (!(w == "fly" && id is "reef_warden" or "barnacle_hulk") && (!row.TryGetProperty(w, out var cl) || CombatAnim.Get(cl.GetString()) == null)) sbad.Add($"{id}.{w}");   // the warden walks the reef: no fly
        }
        foreach (var (id, w) in new[] { ("reef_warden", "calm"), ("reef_warden", "slam"), ("azure_drake", "attack"), ("abyssal_siren", "sing"), ("abyssal_siren", "attack"), ("trench_behemoth", "attack"), ("trench_behemoth", "lure"), ("veil_phantom", "attack"), ("veil_phantom", "ward"), ("barnacle_hulk", "dormant"), ("barnacle_hulk", "wake"), ("barnacle_hulk", "guard"), ("barnacle_hulk", "attack") })
            if (LivingBodies.WildRow(id) is not { } r2 || !r2.TryGetProperty(w, out var c2) || CombatAnim.Get(c2.GetString()) == null) sbad.Add($"{id}.{w}");
        var dl = ProxyArt.FoeLook("wl_bison", "eco:azure_drake");
        bool dive = CombatAnim.Get("WL_azure_drake_attack") is { } dv && dv.Hit > 1f && dv.GlintStart > 0f;
        Check(sbad.Count == 0 && dl?.file == "wl_azure_drake_anims.glb" && dive, "livingbodies all eight of the Azure Expanse's charged fauna (koi, reef warden, azure drake, sky whale, abyssal siren, trench behemoth, veil phantom, barnacle hulk) have their own bodies with every pose word, and their own moves: the warden's calm and slam, the drake's dive, the siren's song, the behemoth's maw and lures, the phantom's wrap and ward, the hulk's rock sleep, waking and guard",
            $"bad=[{string.Join("; ", sbad.Take(8))}] drake={dl?.file} dive={dive}", tag);
        ReleaseAll();
    }
}
