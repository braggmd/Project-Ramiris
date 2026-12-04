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
