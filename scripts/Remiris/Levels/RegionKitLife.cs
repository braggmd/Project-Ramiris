using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9.0: the world level's life, from the region block's "life" (world_blockout.json):
///   People: every district (data/world/districts/*.json) gets its regulars, each on its job's schedule (dawn, day, dusk,
///     night places); every Reach settlement gets half its head count on the farm schedule. Only the NpcCap nearest who are
///     out of doors and within NpcRange have a body (the budget's 16 animated people); the rest are simulated as
///     positions. Remiris.AI.PacingDirector.Streets.Street().Crowd thins how many are out. NpcsNear is the director's hook.
///   Doors: a shop door at each district's bakery, stall, tavern and forge (ShopOpened); a property door for every
///     property.json home and business sold in a district, and every world home at its settlement (Property.Block and
///     Buy, or the home's hm_ talk where one exists); the lockdown shelter's door in Warrenrow loads the shelter rooms.
///   Gathering: ecology.json's gathering nodes, a few per region, one MultiMesh per kind (Use takes them; they come back
///     after their respawnDays; night-only nodes show at night).
///   Wildlife and foes: every EcologySpawner.TickSeconds, EcologySpawner.Pick for the region the player is in (WorldTime's
///     context: part, weather, act, near water, raids, the region's Cult site), spawned 90-160 m off behind the player,
///     never within 60 m of a waystone or settlement; hostile ids with an enemy def spawn as EnemyAI, the rest as simple
///     animals that drift and bolt from the player; despawned past 220 m once out of view for 30 s.
///   Cult sites (one per wild region, cleared by WorldState cult.site.&lt;id&gt; = cleared), the two beast hunts' lairs,
///   and the Keepers' names over the labyrinth doors (the light goes out once the Keeper falls).</summary>
public partial class RegionKit
{
    public sealed class Npc { public string Id = "", District = "", Job = ""; public Vector3 Pos, Jitter; public Node3D Body; public string Word = "";
        internal int WordPart = -1; internal string BaseWord = "home"; internal bool Late;
        /// <summary>12/30: somebody who saw a crime runs here for help (Story/LawWitness.cs); nothing else moves them meanwhile.</summary>
        public Vector3? Errand;
        /// <summary>1/1: whoever keeps this shop stands behind its counter while it is open (RegionKitDoors.cs).</summary>
        public Shop Keeps;
        /// <summary>1/1: a street moment has them (Story/StreetDirector.cs): it moves the body, and the day goes on from where it leaves them.</summary>
        public bool Directed; }   // r9 perf: the schedule word, read once a day part
    public sealed class Shop { public string Id = "", District = "", Kind = ""; public Vector3 At; }
    public sealed class Home { public string Id = "", Place = "", Talk = ""; public Vector3 At; public bool World; }
    public sealed class GatherNode { public string Kind = "", Region = ""; public string[] Gives = Array.Empty<string>(); public string[] Parts = Array.Empty<string>(); public int Respawn; public Vector3 At; public int TakenDay = -999; public MultiMesh Mesh; public int Index; }
    public sealed class Wild { public string Creature = "", Region = ""; public Node3D Body; public EnemyAI Foe; public float Unseen; public Vector3 Home; }
    public sealed class CultSite { public string Id = "", Region = ""; public Vector3 At; public CsgBox3D Body; public bool Cleared => WorldState.Get("cult.site." + Id) == "cleared"; }

    public readonly List<Npc> Npcs = new();
    public readonly Dictionary<string, (Vector3 at, float r)> DistrictAt = new();
    public readonly Dictionary<string, Vector3> Places = new();
    public readonly List<Shop> Shops = new();
    public readonly List<Home> Homes = new();
    public readonly List<GatherNode> Nodes = new();
    public readonly List<Wild> Wilds = new();
    public readonly List<CultSite> CultSites = new();
    public readonly Dictionary<string, (Vector2 at, float r)> RegionAreas = new();
    public readonly Dictionary<string, (OmniLight3D light, string flag)> Keepers = new();
    public int NpcCap { get; private set; } = 16;
    public float NpcRange { get; private set; } = 120f;
    public int ActiveNpcs => Npcs.Count(n => n.Body != null);
    public int EcoTicks { get; private set; }
    public event Action<string, string> ShopOpened;   // (district, kind)
    public event Action<string, string> HomeOpened;   // (property id, place)
    /// <summary>Tests can freeze spawned foes.</summary>
    public bool FreezeFoes;
    bool _lifeOn;
    float _lifeT, _ecoT = EcologySpawner.TickSeconds;
    readonly Random _rng = new(17);
    (Home home, float t) _buyAsk;

    static readonly HashSet<string> ShopWords = new() { "bakery", "stall", "tavern", "forge" };
    static readonly Dictionary<string, string> FoeDefs = new()
    {
        ["cultist"] = "cultist",
        ["cult_adept"] = "cultist",
        ["raider_human"] = "handler",
        ["thrall_pack_hunter"] = "thrall_pack",
        ["thrall_warden"] = "thrall_warden",
        ["thrall_hulk"] = "thrall_hulk",
        ["thrall_skirler"] = "skirler",
        ["thrall_binder"] = "binder",
        ["beast_hollowhorn"] = "beast",
        ["beast_stiltwing"] = "beast",
        ["beast_rimeback"] = "beast",
        ["beast_brinejaw"] = "beast",
    };
    static readonly CapsuleMesh NpcMesh = new() { Radius = 0.3f, Height = 1.75f };
    static readonly BoxMesh AnimalMesh = new() { Size = new Vector3(0.8f, 0.9f, 1.4f) };
    static readonly StandardMaterial3D NpcMat = Mat("#C9B48A"), AnimalMat = Mat("#8A6A4A"), CultMat = Mat("#2A1A2A", 0.3f), CultClearMat = Mat("#7A7A7A"), NodeMat = Mat("#6AA05A", 0.3f);

    static Dictionary<string, JsonElement> ReadJson(string path)
    {
        if (!FileAccess.FileExists(path)) return new();
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        return doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.Clone());
    }
    static int Hash(string s) { unchecked { int h = 17; foreach (char c in s) h = h * 31 + c; return h & 0x7fffffff; } }

    void BuildLife(JsonElement life)
    {
        _lifeOn = true;
        if (life.TryGetProperty("npcCap", out var nc)) NpcCap = nc.GetInt32();
        if (life.TryGetProperty("npcRange", out var nr)) NpcRange = nr.GetSingle();
        Vector3 P2(JsonElement a) => W(a[0].GetSingle(), a[1].GetSingle());
        // districts: the city's from the ring, the outer ones from the file
        foreach (var (id, _, ang, r) in DistrictRing)
        {
            float a = Mathf.DegToRad(ang);
            DistrictAt[id] = (W(Mathf.Cos(a) * r, -Mathf.Sin(a) * r), id == "lumen_ring" ? 110f : 80f);
        }
        if (life.TryGetProperty("districts", out var ds)) foreach (var d in ds.EnumerateObject()) DistrictAt[d.Name] = (P2(d.Value.GetProperty("at")), d.Value.GetProperty("r").GetSingle());
        if (life.TryGetProperty("regions", out var rs)) foreach (var r in rs.EnumerateObject()) RegionAreas[r.Name] = (new Vector2(r.Value[0].GetSingle(), r.Value[1].GetSingle()), r.Value[2].GetSingle());

        foreach (var (id, c) in CityDistricts) if (DistrictAt.TryGetValue(id, out var dc)) DistrictAt[id] = (dc.at with { Y = c.Y }, dc.r);   // the Citadel's people live on its hill

        // people and places
        foreach (var (did, (centre, rad)) in DistrictAt)
        {
            var data = ReadJson($"res://data/world/districts/{did}.json");
            if (!data.TryGetValue("schedules", out var sch)) continue;
            int regulars = data.TryGetValue("people", out var ppl) && ppl.TryGetProperty("regulars", out var rg) ? (rg[0].GetInt32() + rg[1].GetInt32()) / 2 : 20;
            AddPeople(did, centre, rad, sch, regulars);
        }
        // the Reach's settlements and the world-home villages get people on the farm schedule
        var farm = ReadJson("res://data/world/districts/east_farms.json");
        if (farm.TryGetValue("schedules", out var fsch))
        {
            foreach (var s in Settlements.Where(s => s.State != "burned")) { DistrictAt[s.Id] = (s.At, 40f); AddPeople(s.Id, s.At, 40f, fsch, Math.Max(3, s.People / 2)); }
            if (life.TryGetProperty("villages", out var vs))
                foreach (var v in vs.EnumerateArray())
                {
                    string id = v.GetProperty("id").GetString();
                    var at = P2(v.GetProperty("at"));
                    int ppl = v.GetProperty("people").GetInt32();
                    for (int i = 0; i < Mathf.Clamp(ppl / 5, 2, 8); i++)
                    {
                        float a = i * Mathf.Tau / Mathf.Clamp(ppl / 5, 2, 8) + 0.4f;
                        var hAt = at + Level.GlobalBasis * new Vector3(Mathf.Cos(a) * 24f, 0, Mathf.Sin(a) * 24f);
                        Block($"VHouse_{id}_{i}", hAt, new Vector3(8f, 6f, 7f), HouseMat, true);
                        Block($"VRoof_{id}_{i}", hAt + Vector3.Up * 6f, new Vector3(9f, 1f, 8f), RoofMat, false);
                    }
                    Sign(v.GetProperty("name").GetString(), at + Vector3.Up * 36f, 0.7f);
                    DistrictAt[id] = (at, 40f);
                    _villageIds.Add(id);
                    AddPeople(id, at, 40f, fsch, Math.Max(3, ppl / 2));
                }
        }
        // shops and property doors
        foreach (var (key, at) in Places)
        {
            var parts = key.Split('|');
            if (!ShopWords.Contains(parts[1]) || !DistrictAt.ContainsKey(parts[0])) continue;
            var shop = new Shop { Id = $"shop_{parts[0]}_{parts[1]}", District = parts[0], Kind = parts[1], At = at };
            Shops.Add(shop);
        }
        BuildTraders();   // v9 living world r4: yard keepers and Verge traders (RegionKitTrade.cs)
        Property.Get("");   // loads the defs
        foreach (var def in Property.Defs.Values.Where(d => !d.World).ToList())
            foreach (var place in def.Places.Where(DistrictAt.ContainsKey))
            {
                int i = Homes.Count(h => h.Place == place);
                var at = (Places.TryGetValue(place + "|home", out var h0) ? h0 : DistrictAt[place].at) + Level.GlobalBasis * new Vector3(6f + i * 5f, 0, 6f);
                AddHome(def.Id, place, at, false);
            }
        if (life.TryGetProperty("worldHomes", out var wh))
            foreach (var def in Property.Defs.Values.Where(d => d.World && d.Id != RabbitFolk.Burrow).ToList())   // the burrow is in the Rabbit Folk valley
                if (wh.TryGetProperty(def.Places[0], out var p)) AddHome(def.Id, def.Places[0], P2(p), true);
                else if (Settlements.FirstOrDefault(st => st.Id == def.Places[0]) is { } st) AddHome(def.Id, st.Id, st.At + Level.GlobalBasis * new Vector3(14f, 0, 14f), true);   // the Reach's homes sit at their village
        if (life.TryGetProperty("shelter", out var sh))
        {
            var at = Places.TryGetValue("warrenrow|shelter", out var s0) ? s0 : P2(sh.GetProperty("at"));
            Doors.Add(new LevelDoor { Id = "shelter_door", Level = sh.GetProperty("level").GetString(), Name = "The lockdown shelter", At = at, Reach = 3f });
            _hatchAt = at;   // raised with the counters (RegionKitDoors.cs)
        }
        BuildNodes(life);
        if (life.TryGetProperty("cultSites", out var cs))
            foreach (var c in cs.EnumerateArray())
            {
                var site = new CultSite { Id = c.GetProperty("id").GetString(), Region = c.GetProperty("region").GetString(), At = P2(c.GetProperty("at")) };
                site.Body = Block("CultSite_" + site.Id, site.At, new Vector3(3f, 12f, 3f), site.Cleared ? CultClearMat : CultMat, true);
                CultSites.Add(site);
                CultLife.SiteRegion[site.Id] = site.Region;   // AI r6: a cleared site hurts the Cult in its region
            }
        if (life.TryGetProperty("hunts", out var hs))
            foreach (var h in hs.EnumerateArray())
            {
                string id = h.GetProperty("id").GetString();
                var at = P2(h.GetProperty("at"));
                var name = ReadJson(BossData.Folder + id + ".json").TryGetValue("name", out var n) ? n.GetString() : id;
                Block("Lair_" + id, at, new Vector3(14f, 8f, 14f), Mat("#4A3A2A"), true);
                Sign("Lair: " + name, at + Vector3.Up * 30f, 0.8f);
            }
    }

    /// <summary>Each labyrinth door gets its Keeper's name and a light that goes out once the Keeper falls (every region kit).</summary>
    void BuildKeepers()
    {
        foreach (var dr in Doors)
        {
            var kf = DirAccess.GetFilesAt(BossData.Folder).FirstOrDefault(f => f.StartsWith("keeper_") && ReadJson(BossData.Folder + f).TryGetValue("onWin", out var w) && w.ToString().Contains($"labyrinth.{dr.Level}.keeper"));
            if (kf == null) continue;
            var name = ReadJson(BossData.Folder + kf).TryGetValue("name", out var kn) ? kn.GetString() : kf;
            Sign("Keeper: " + name, dr.At + Vector3.Up * 22f, 0.7f);
            var l = new OmniLight3D { Name = "KeeperLight_" + dr.Level, LightColor = new Color("#FF8A50"), OmniRange = 30f, LightEnergy = 2f };
            AddChild(l); l.GlobalPosition = dr.At + Vector3.Up * 16f;
            Keepers[dr.Level] = (l, $"labyrinth.{dr.Level}.keeper");
        }
    }

    void AddPeople(string place, Vector3 centre, float rad, JsonElement schedules, int count)
    {
        var jobs = schedules.EnumerateObject().Select(j => (j.Name, j.Value)).ToList();
        foreach (var (_, sch) in jobs)
            foreach (var w in sch.EnumerateObject())
            {
                string word = w.Value.GetString(), key = place + "|" + word;
                if (Places.ContainsKey(key)) continue;
                int h = Hash(key);
                float a = h % 360 * Mathf.Pi / 180f, d = rad * (0.3f + h % 61 / 100f);
                if (Heart && place == "lumen_ring")
                {   // world home: the Ring's bakery, stall, tavern and homes stand on its streets, outside the plaza's terraces and off its roads
                    d = Mathf.Lerp(Constants.WorldHeartClear + 4f, rad - 6f, Mathf.Clamp((d - rad * 0.3f) / (rad * 0.6f), 0f, 1f));
                    for (int turn = 0; turn < 24 && WorldHome.HeartBlocked(new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d), 3f); turn++) a += Mathf.DegToRad(7f);
                }
                Places[key] = centre + Level.GlobalBasis * new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
            }
        for (int i = 0; i < count; i++)
        {
            var (job, _) = jobs[i % jobs.Count];
            int h = Hash(place + i);
            var n = new Npc { Id = $"{place}_{job}_{i}", District = place, Job = job, Jitter = new Vector3(h % 13 - 6f, 0, h / 13 % 13 - 6f) };
            Npcs.Add(n);   // 1/1: counted among their trade before their first step: whoever was out of doors at load got the first pair's place, and whole trades walked as one
            n.Word = WordFor(n, schedules);
            n.Pos = Target(n);
            _schedules[n.Id] = schedules;
        }
        if (Npcs.Count > 0) LivingBodies.WarmFolk(Npcs[^1].Job, Npcs[^1].District, Hash(Npcs[^1].Id));   // v10 clean-up: first-body costs at load, not in the street
    }
    readonly Dictionary<string, JsonElement> _schedules = new();
    static string WordFor(Npc n, JsonElement schedules)
    {
        int part = (int)CityClock.Part;   // r9 perf: a new string per person per step was most of the crowd's garbage
        if (n.WordPart != part)
        {
            n.WordPart = part;
            n.BaseWord = schedules.TryGetProperty(n.Job, out var s) && s.TryGetProperty(WorldTime.PartWord(CityClock.Part), out var w) ? w.GetString() : "home";
        }
        return n.BaseWord;
    }
    Vector3 Target(Npc n) => CounterTarget(n) ?? StrollTarget(n) ?? (Places.TryGetValue(PlaceKey(n.District, n.Word), out var at) ? at : DistrictAt.TryGetValue(n.District, out var d) ? d.at : Vector3.Zero) + Level.GlobalBasis * n.Jitter;
    readonly Dictionary<(string, string), string> _placeKeys = new();
    string PlaceKey(string district, string word)
    {
        if (!_placeKeys.TryGetValue((district, word), out var k)) _placeKeys[(district, word)] = k = district + "|" + word;
        return k;
    }

    void AddHome(string id, string place, Vector3 at, bool world)
    {
        string talk = FileAccess.FileExists($"res://data/dialogue/hm_{id}.json") ? "hm_" + id : "";
        Homes.Add(new Home { Id = id, Place = place, At = at, World = world, Talk = talk });
    }

    void BuildNodes(JsonElement life)
    {
        int per = life.TryGetProperty("nodesPerRegion", out var np) ? np.GetInt32() : 4;
        var eco = ReadJson(EcologySpawner.DataPath);
        if (!eco.TryGetValue("gathering", out var g) || !g.TryGetProperty("nodes", out var nodes)) return;
        foreach (var kind in nodes.EnumerateArray())
        {
            if (kind.GetProperty("regions").ValueKind != JsonValueKind.Array) continue;   // crystals and calcified bone come from labyrinths and bodies
            string id = kind.GetProperty("id").GetString();
            var gives = kind.GetProperty("gives").EnumerateArray().Select(x => x.GetString()).ToArray();
            var parts = kind.TryGetProperty("parts", out var pp) ? pp.EnumerateArray().Select(x => x.GetString()).ToArray() : Array.Empty<string>();
            int respawn = kind.TryGetProperty("respawnDays", out var rd) && rd.ValueKind == JsonValueKind.Number ? rd.GetInt32() : 3;
            var list = new List<GatherNode>();
            foreach (var region in kind.GetProperty("regions").EnumerateArray().Select(x => x.GetString()))
            {
                if (!RegionAreas.TryGetValue(region, out var area)) continue;
                var rng = new RandomNumberGenerator { Seed = (ulong)Hash(id + region) };
                for (int i = 0, tries = 0; i < per && tries < 60; tries++)
                {
                    float a = rng.RandfRange(0, Mathf.Tau), d = Mathf.Sqrt(rng.Randf()) * area.r * 0.8f;
                    var p = area.at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    if (!TreeFree(p) || EdgeStorm.At(p.X, p.Y).band != EdgeStorm.Band.None) continue;
                    list.Add(new GatherNode { Kind = id, Region = region, Gives = gives, Parts = parts, Respawn = respawn, At = W(p.X, p.Y) });
                    i++;
                }
            }
            if (list.Count == 0) continue;
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new BoxMesh { Size = new Vector3(1.2f, 0.8f, 1.2f) }, InstanceCount = list.Count };
            for (int i = 0; i < list.Count; i++) { list[i].Mesh = mm; list[i].Index = i; }
            AddChild(new MultiMeshInstance3D { Name = "Nodes_" + id, Multimesh = mm, MaterialOverride = NodeMat });
            Nodes.AddRange(list);
        }
        ShowNodes();
    }

    public bool NodeReady(GatherNode n) => CityClock.Day >= n.TakenDay + n.Respawn && (n.Parts.Length == 0 || n.Parts.Contains(WorldTime.PartWord(CityClock.Part)));
    void ShowNodes() { foreach (var n in Nodes) n.Mesh.SetInstanceTransform(n.Index, new Transform3D(Basis.Identity.Scaled(NodeReady(n) ? Vector3.One : Vector3.One * 0.001f), Level.ToLocal(n.At) - Level.ToLocal(Vector3.Zero) + Level.ToLocal(Vector3.Zero) + Vector3.Up * 0.4f)); }

    /// <summary>Take a gathering node: its items into the pack, back after its respawn days.</summary>
    public bool Gather(GatherNode n)
    {
        if (!NodeReady(n)) return false;
        var got = n.Gives.Where(x => !x.Contains('<')).Select(x => Remiris.Systems.Pickups.Give(x)).ToList();
        n.TakenDay = CityClock.Day;
        ShowNodes();
        Say($"You gather {string.Join(", ", got).ToLowerInvariant()}.");
        return true;
    }

    /// <summary>The region a level-frame point is in (the nearest whose area holds it), or "".</summary>
    public string RegionAt(Vector3 local)
    {
        var p = new Vector2(local.X, local.Z);
        return RegionAreas.Where(r => p.DistanceTo(r.Value.at) <= r.Value.r).OrderBy(r => p.DistanceTo(r.Value.at) / r.Value.r).Select(r => r.Key).FirstOrDefault() ?? "";
    }

    /// <summary>The director's hook: the people near a point (bodied or not).</summary>
    public IEnumerable<Npc> NpcsNear(Vector3 at, float range) => Npcs.Where(n => (n.Pos with { Y = 0 }).DistanceTo(at with { Y = 0 }) <= range);

    void TickLife(float d, Vector3 me)
    {
        _lifeT -= d;
        if (_lifeT <= 0f) { _lifeT = 0.25f; LifeStep(me, 0.25f); }
        RingStep();   // plan job 8: the talk ring on the crowd (RegionKitRing.cs), every frame for input
        _ecoT -= d;
        if (_ecoT <= 0f) { _ecoT = EcologySpawner.TickSeconds; EcoTick(me); }
        SeaTick(d, me);   // v9 living world: the sky whales glide on (RegionKitSea.cs)
    }

    /// <summary>Move the people on their schedules and give bodies to the nearest who are out (tests call it).</summary>
    public void LifeStep(Vector3 me, float d)
    {
        var mood = Remiris.AI.PacingDirector.Streets.Street();
        PanicStep(d);   // v9 living world: frightened people run, then go indoors (RegionKitPanic.cs)
        AsideNow = 0; _strollT += d;
        foreach (var n in Npcs)
        {
            if (n.Directed) { if (n.Body != null && !Panicking(n)) { n.Pos = n.Body.GlobalPosition - Vector3.Up * (0.9f + Constants.WorldFootRise); continue; } n.Directed = false; }
            n.Word = WordFor(n, _schedules[n.Id]);
            if (n.Keeps != null) n.Word = ShopOpen ? "counter" : "home";
            bool late = n.Keeps == null && OutLate(n);   // 12/30: a few are still in the streets at night (RegionKitStroll.cs)
            if (late) n.Word = "street";
            n.Late = late;
            if (Panicking(n)) n.Word = "fleeing";
            else if (Shaken(n) || n.Keeps == null && ShelteredNow(n)) n.Word = "home";   // shaken, or the weather says get under cover
            if (n.Errand != null) n.Word = "fetching";
            var target = n.Errand ?? PanicTarget(n) ?? (n.Keeps == null ? AsideTarget(n, me) : null) ?? Target(n);   // v9 living world: out of a wanted or feared player's way (RegionKitTalk.cs)
            if (n.Body == null) n.Pos = target;
            else
            {
                var to = target - n.Pos; to.Y = 0;
                float step = LivingBodies.PaceOf(n.Body.GetNodeOrNull<Node3D>(LookPath), Panicking(n) || n.Errand != null) * d;   // 12/29: each body at its own pace
                bool moving = to.Length() > 0.05f;
                n.Pos = to.Length() <= step ? target : n.Pos + to.Normalized() * step;
                n.Body.GlobalPosition = n.Pos + Vector3.Up * (0.9f + Constants.WorldFootRise);
                if (n.Body.GetNodeOrNull<Node3D>(LookPath) is { } look)   // v9 art: the townsperson's model plays the pose word
                {
                    if (moving) look.GlobalRotation = new Vector3(0, Mathf.Atan2(to.X, to.Z), 0);
                    else if (n.Keeps != null && n.Word == "counter") look.GlobalRotation = new Vector3(0, KeeperFacing(n, me), 0);
                    else if (Facing(n, me)) { var tp = (me - n.Pos) with { Y = 0 }; if (tp.LengthSquared() > 0.01f) look.GlobalRotation = new Vector3(0, Mathf.Atan2(tp.X, tp.Z), 0); }   // a known hero passing
                    LivingBodies.Play(look, FolkWord(n, moving));
                }
            }
        }
        // who is out: not at home, within range, thinned by the street mood; the nearest NpcCap get a body
        float crowd = CityClock.Part == DayPart.Night && WorkDone("lamps") ? Mathf.Max(mood.Crowd, LitNightCrowd) : mood.Crowd;   // r6: lit lanes (city works) bring people out at night
        // r9 perf: no LINQ sort of the whole city 4 times a second; a reused list, sorted only when it holds more than the cap
        _outList.Clear(); _out.Clear();
        var meFlat = me with { Y = 0 };
        foreach (var n in Npcs)
        {
            if (n.Directed) { _outList.Add((0f, n)); continue; }
            if (n.Word == "home" || n.Errand == null && n.Keeps == null && (HashOf(n) % 100) >= crowd * 100f && !(n.Late && mood.Crowd >= StrollLateCrowd)) continue;
            float dist = (n.Pos with { Y = 0 }).DistanceTo(meFlat);
            if (dist <= NpcRange) _outList.Add((dist, n));
        }
        if (_outList.Count > NpcCap) _outList.Sort(static (a, b) => a.d.CompareTo(b.d));
        for (int i = 0; i < _outList.Count && i < NpcCap; i++) _out.Add(_outList[i].n);
        var out_ = _out;
        LivingBodies.NextStep();
        int made = 0;
        long madeFrom = System.Diagnostics.Stopwatch.GetTimestamp();
        if (_makeOrder.Count != Npcs.Count) { _makeOrder.Clear(); _makeOrder.AddRange(Npcs.OrderBy(n => n.Keeps == null)); }   // 1/1: whoever keeps a shop is there before its customers are
        foreach (var n in _makeOrder)
        {
            // r9 perf: a few new bodies a step, not a district's worth at once. v10 clean-up: and only while the step's
            // body budget lasts (one model costs ~4 ms), with the model already loaded on a worker thread
            if (out_.Contains(n) && n.Body == null && made < BodiesPerStep
                && (LivingBodies.Immediate || (made == 0 ? !LivingBodies.StepBusy : System.Diagnostics.Stopwatch.GetElapsedTime(madeFrom).TotalMilliseconds < Constants.LifeBodyBudgetMs))
                && LivingBodies.FolkReady(n.Job, n.District, Hash(n.Id)))
            {
                made++;
                LivingBodies.MarkBusy();   // no first-time model planning after a body in the same step
                n.Body = new MeshInstance3D { Name = "Npc_" + n.Id, Mesh = NpcMesh, MaterialOverride = NpcMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                AddChild(n.Body);
                n.Body.GlobalPosition = n.Pos + Vector3.Up * (0.9f + Constants.WorldFootRise);
                if (LivingBodies.Folk(n.Job, n.District, Hash(n.Id)) is { } look)   // v9 art: a townsperson by job and place, in place of the capsule
                {
                    ((MeshInstance3D)n.Body).Mesh = null;
                    n.Body.AddChild(ProxyArt.Mark(look));
                    look.Position = Vector3.Down * 0.9f;
                    LivingBodies.Play(look, "idle");
                }
            }
            else if (!out_.Contains(n) && n.Body != null) { n.Body.QueueFree(); n.Body = null; }
        }
        foreach (var w in Wilds)   // v9 art: plain animals play the pose word (foes animate through combat's driver)
            if (w.Foe == null && w.Body != null && IsInstanceValid(w.Body) && w.Body.GetNodeOrNull<Node3D>(ProxyArt.LookName) is { } wl)
                LivingBodies.Play(wl, AnimalWord(w.Body));
        if (Nodes.Count > 0) ShowNodes();
        NewsDistrict = _newsDistrict ??= () => IsInstanceValid(this) ? DistrictOf(PlayerAt) : "";
        TalkStep(me, d);   // v9 living world: the townsfolk talk about the player (RegionKitTalk.cs)
        OverheardStep(me, d);
    }
    Func<string> _newsDistrict;
    static readonly NodePath LookPath = ProxyArt.LookName;   // v10 clean-up: no new NodePath per body per step
    readonly List<(float d, Npc n)> _outList = new();
    readonly List<Npc> _makeOrder = new();
    public static int BodiesPerStep = 4;
    readonly HashSet<Npc> _out = new();
    readonly Dictionary<Npc, int> _hashes = new();
    int HashOf(Npc n) { if (!_hashes.TryGetValue(n, out var h)) _hashes[n] = h = Hash(n.Id); return h; }

    // ---- v9 art: pose words. The AI thread's RegionKit.PoseOf(Npc) / LevelChemistry.PoseOf(Node3D) win when they exist.
    static System.Reflection.MethodInfo _folkPose, _wildPose;
    static bool _posesLooked;
    static void LookPoses()
    {
        if (_posesLooked) return; _posesLooked = true;
        _folkPose = typeof(RegionKit).GetMethod("PoseOf", new[] { typeof(Npc) });
        _wildPose = typeof(LevelChemistry).GetMethod("PoseOf", new[] { typeof(Node3D) });
    }
    static LevelChemistry FindChem(Node n)
    {
        if (n is LevelChemistry c) return c;
        foreach (var k in n.GetChildren()) if (FindChem(k) is { } f) return f;
        return null;
    }
    string FolkWord(Npc n, bool moving)
    {
        if (PoseOf(n) is { Length: > 0 } w) return w;   // v10 clean-up: RegionKit.PoseOf is built in now; a direct call, not reflection per body per step
        if (Panicking(n)) return "run";
        if (moving) return "walk";
        if (Shaken(n)) return "cower";
        return n.Word is "home" or "shelter" or "" ? "idle" : "work";
    }
    LevelChemistry _chem; float _chemLook = -1f;
    string AnimalWord(Node3D body)
    {
        if (body.HasMeta("creature") && body.GetMeta("creature").AsString() == "sky_whale") return "fly";   // v9 living world: always aloft
        LookPoses();
        if (_wildPose != null)
        {
            object who = null;
            if (!_wildPose.IsStatic)
            {   // the level's LevelChemistry node (looked up at most every 5 s while missing)
                if ((_chem == null || !IsInstanceValid(_chem)) && Time.GetTicksMsec() / 1000f - _chemLook > 5f)
                {
                    _chemLook = Time.GetTicksMsec() / 1000f;
                    _chem = FindChem(GetTree().Root);
                }
                who = _chem != null && IsInstanceValid(_chem) ? _chem : null;
            }
            if ((who != null || _wildPose.IsStatic) && _wildPose.Invoke(who, new object[] { body }) is string w && w != "") return w;
        }
        if (CityClock.Part == DayPart.Night) return "lie";
        return (Hash(body.Name) & 1) == 0 ? "graze" : "idle";
    }

    /// <summary>One ecology tick at a level-frame point; returns what spawned (tests call it).</summary>
    public (string creature, int count)? EcoTick(Vector3 me)
    {
        EcoTicks++;
        var local = Level.ToLocal(me);
        // despawn first: past 220 m and unseen for 30 s (unseen = behind the player)
        foreach (var w in Wilds.ToList())
        {
            if (w.Body == null || !IsInstanceValid(w.Body)) { Wilds.Remove(w); continue; }
            float dist = (w.Body.GlobalPosition with { Y = 0 }).DistanceTo(me with { Y = 0 });
            if (dist <= 40f && InView(w.Body.GlobalPosition)) Remiris.Systems.Codex.Seen(w.Creature);
            if (w.Foe != null && w.Foe.Health != null && w.Foe.Health.IsDead) Remiris.Systems.Codex.Known(w.Creature);
            w.Unseen = dist > EcologySpawner.DespawnRange && !InView(w.Body.GlobalPosition) ? w.Unseen + EcologySpawner.TickSeconds : 0f;
            if (w.Unseen >= EcologySpawner.DespawnOutOfView) { w.Body.QueueFree(); Wilds.Remove(w); }
        }
        string region = RegionAt(local);
        if (region == "") return null;
        int alive = Wilds.Count(w => w.Region == region);
        var tags = Waters.Any(x => (x.at with { Y = 0 }).DistanceTo(me with { Y = 0 }) < Mathf.Max(150f, x.r + 150f)) || Rivers.Any(r => NearLine(r, new Vector2(local.X, local.Z), 150f)) ? new[] { "water" } : Array.Empty<string>();
        tags = SeaTags(local, tags);   // v9 living world: the Azure Expanse's places (Shallows, shore, rocks, reef breaks, the Veils, river mouth)
        bool raid = CityClock.Part == DayPart.Night && WorldTime.RaidsTonight.Any(s => Settlements.Any(x => x.Id == s && (x.At with { Y = 0 }).DistanceTo(me with { Y = 0 }) < RaidCycle.LiveRadius));
        bool cult = CultSites.Any(c => c.Region == region && !c.Cleared);
        raid |= PacingDirector.Fight.HoldHostiles && !FreezeFoes;   // v9 AI director: a breather after a fight pauses the hostile rows, as a raid does
        var pick = EcologySpawner.Pick(WorldTime.Ecology(region, alive, 1, tags, raid, cult), _rng);
        if (pick is not { } p) return null;
        if (p.Creature == "sky_whale") return WhalePass(me, region) ? p : null;   // v9 living world: the whale crosses ahead, not behind (RegionKitSea.cs)
        var spot = SpawnSpot(me, IsSwimmer(p.Creature));
        if (spot == null) return null;
        for (int i = 0; i < p.Count; i++)
        {
            var at = spot.Value + new Vector3(i % 3 * 3f, 0, i / 3 * 3f);
            if (IsSwimmer(p.Creature) && SwimSpot(at) == null) continue;   // a school stays in the water
            var w = new Wild { Creature = p.Creature, Region = region, Home = at };
            string def = FoeDefs.TryGetValue(p.Creature, out var fd) ? fd : EnemyAI.Wildlife.TryGetValue(p.Creature, out var wd) ? wd.Def : null;   // v9 round 6: wildlife fights
            if (def != null && EnemyDefs.Table.ContainsKey(def))
            {
                w.Foe = EnemyAI.Spawn(Level, def, at, _rng.NextSingle() * Mathf.Tau, null, "eco:" + p.Creature);
                if (FreezeFoes) w.Foe.Freeze_(true);
                w.Body = w.Foe;
                Mark(w.Foe, p.Creature, plain: false);
                CultLife.OnSpawn(w.Foe, region, PlayerAt);   // AI r6: while the Cult hunts the player here, a new patrol comes looking
                if (i == 0 && p.Count >= 3 && Factions.Of(w.Foe) == WorldSide.Cult) w.Foe.SetMeta("spotter", true);   // AI r7: a band of three or more keeps a lookout (StealthWorld)
            }
            else
            {
                var b = new MeshInstance3D { Name = $"Wild_{p.Creature}_{EcoTicks}_{i}", Mesh = AnimalMesh, MaterialOverride = AnimalMat };
                AddChild(b);
                b.GlobalPosition = at + Vector3.Up * 0.45f;
                if (LivingBodies.Animal(p.Creature) is { } look)   // v9 art: the creature's own model, in place of the block
                {
                    b.Mesh = null;
                    b.AddChild(ProxyArt.Mark(look));
                    look.Position = Vector3.Down * 0.45f;
                    look.Rotation = new Vector3(0, _rng.NextSingle() * Mathf.Tau, 0);
                    LivingBodies.Play(look, AnimalWord(b));
                }
                LevelChemistry.GiveHost(b);   // the ground's fire, water and frost reach it (LevelChemistryWild)
                w.Body = b;
                Mark(b, p.Creature, plain: true);
            }
            Wilds.Add(w);
        }
        return p;
    }

    bool InView(Vector3 at)
    {
        if (P == null || !IsInstanceValid(P)) return false;   // no camera (tests): nothing is in view
        var fwd = -P.GlobalBasis.Z;
        var to = (at - PlayerAt) with { Y = 0 };
        return to.Normalized().Dot(fwd with { Y = 0 }) > 0.2f;
    }

    /// <summary>90-160 m off, behind the player, on open land, never within 60 m of a waystone or settlement.</summary>
    Vector3? SpawnSpot(Vector3 me, bool swim = false)
    {
        var back = P != null && IsInstanceValid(P) ? P.GlobalBasis.Z with { Y = 0 } : Level.GlobalBasis * Vector3.Back;
        if (back.LengthSquared() < 0.01f) back = Vector3.Back;
        back = back.Normalized();
        for (int tries = 0; tries < 12; tries++)
        {
            float ang = (_rng.NextSingle() - 0.5f) * Mathf.Pi * 0.9f, dist = Mathf.Lerp(EcologySpawner.SpawnRingMin, EcologySpawner.SpawnRingMax, _rng.NextSingle());
            var at = me + back.Rotated(Vector3.Up, ang) * dist;
            at.Y = Level.GlobalPosition.Y;
            var l = Level.ToLocal(at);
            if (swim ? !InWater(new Vector2(l.X, l.Z)) : !TreeFree(new Vector2(l.X, l.Z)) || InWater(new Vector2(l.X, l.Z))) continue;   // v9 living world: swimmers in water, the rest on land
            if (Waystones.Any(w => (w.At with { Y = 0 }).DistanceTo(at with { Y = 0 }) < EcologySpawner.KeepClearOf)) continue;
            if (Settlements.Any(s => (s.At with { Y = 0 }).DistanceTo(at with { Y = 0 }) < EcologySpawner.KeepClearOf + 40f)) continue;
            if (EdgeStorm.At(l.X, l.Z).band != EdgeStorm.Band.None) continue;
            return swim ? at with { Y = Level.GlobalPosition.Y + 0.6f - SwimDepth } : at;
        }
        return null;
    }

    /// <summary>Use on a shop, a home door or a gathering node. True when one took the press.</summary>
    bool UseLife()
    {
        if (UseTrader()) return true;   // v9 r4: the trade runs' people
        var shop = Shops.FirstOrDefault(s => Near(s.At, 3f));
        if (shop != null) { Say($"The {shop.Kind} in {shop.District.Replace('_', ' ')}. (The shop screen is the game's.)"); ShopOpened?.Invoke(shop.District, shop.Kind); return true; }
        var home = Homes.FirstOrDefault(h => Near(h.At, 3f));
        if (home != null) { UseHome(home); return true; }
        var node = Nodes.FirstOrDefault(n => Near(n.At, 2.5f) && NodeReady(n));
        if (node != null) return Gather(node);
        return false;
    }

    public void UseHome(Home h)
    {
        if (Property.Owns(h.Id, h.Place)) { Say("Your home. Rest and save here."); HomeOpened?.Invoke(h.Id, h.Place); return; }
        string block = Property.Block(h.Id, h.Place);
        if (block != "")
        {
            if (FileAccess.FileExists($"res://data/dialogue/hm_{h.Id}_closed.json")) Talk.Start($"hm_{h.Id}_closed");
            else Say("Not for sale to you: " + block + ".");
            return;
        }
        if (h.Talk != "") { Talk.Start(h.Talk); return; }
        var def = Property.Get(h.Id);
        if (_buyAsk.home == h && Time.GetTicksMsec() / 1000f - _buyAsk.t < 6f)
        {
            _buyAsk = default;
            Say(Property.Buy(h.Id, h.Place) ? $"It's yours: the {h.Id.Replace('_', ' ')}." : "You can't pay for it yet.");
            return;
        }
        _buyAsk = (h, Time.GetTicksMsec() / 1000f);
        Say(def.RentWeek > 0 ? $"For rent: {def.RentWeek} marks a week. Use again to take it." : $"For sale: {def.Price} marks. Use again to buy.");
    }
}
