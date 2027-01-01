using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Story;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Levels;

/// <summary>v9.0: the data-driven overworld greybox (world_blockout.json: the whole map as one streaming level). The
/// world frame is data/world/overworld.json's (the city at 0,0, north -z, east +x, the marked map 8 km square). The file's
/// "region" block lists what to raise beside the sites:
///   water (discs and rects), woods (scattered tree cones kept off water, roads and sites; "rise" lifts them toward a
///   side), hills (cones, "snow" capped), grass (flat colour patches), roads (polylines) and signs.
///   "edge": true builds the storm bands as glowing walls along the marked map's edges, open where the gaps are, and
///   attaches EdgeStorm to the player.
/// Site objects, besides the slice talk spots and obstacles (SliceKit):
///   settlement: houses by "people", looked up on WorldState settle.&lt;id&gt;.state (thriving, watched, raided, burned,
///     rebuilding, safe, growing); its talk is rd_settle_&lt;state&gt; (freed for safe and growing).
///   raider_camp: a stockade and tents for "party"; the leader's opener rd_&lt;party&gt;_pre at the camp's centre; a party
///     with WorldState raid.&lt;party&gt; = wiped leaves an empty burned stockade.
///   landmark: a tall marker ("size", "color", "light").</summary>
public partial class RegionKit : SliceKit
{
    public sealed class Settlement { public string Id = ""; public int People; public string State = ""; public Vector3 At; public readonly List<CsgBox3D> Houses = new(); public Spot Talk; }
    public sealed class Camp { public string Party = ""; public bool Wiped; public Vector3 At; public Spot Talk; }
    public readonly List<Settlement> Settlements = new();
    public readonly List<Camp> Camps = new();
    public readonly List<(string id, Vector3 at, float r)> Waters = new();
    public readonly List<List<Vector3>> Roads = new();
    public readonly Dictionary<string, Node3D> Landmarks = new();
    public int Trees { get; private set; }
    public EdgeStorm Storm { get; private set; }
    public readonly List<Node3D> StormWalls = new();
    // the streamed woods: trees bucketed by cell, a cell's trees built only while the player is near
    public float CellSize { get; private set; }
    public float StreamRadius { get; private set; } = 1500f;
    readonly Dictionary<Vector2I, List<Transform3D>> _cells = new();
    public readonly Dictionary<Vector2I, MultiMeshInstance3D> Loaded = new();
    public int TotalCells => _cells.Count;
    public int Builds { get; private set; }
    float _streamT;
    // waystones and doors to other levels
    public sealed class Waystone { public string Id = "", Region = "", Flag = ""; public Vector3 At; public Node3D Body; public OmniLight3D Light; public bool Lit => StoryFlags.Has(Flag); }
    public readonly List<Waystone> Waystones = new();
    public sealed class LevelDoor { public string Id = "", Level = "", Name = ""; public Vector3 At; public float Reach; }
    public readonly List<LevelDoor> Doors = new();
    public event Action<string> ToLevel;
    public event Action<string> Traveled;
    /// <summary>True while a fight or raid is on (the game thread's; fast travel is refused).</summary>
    public Func<bool> InFight = () => false;
    float _doorCooldown;
    readonly List<(Vector3 at, float r)> _storms = new();
    /// <summary>A Chime Storm is on around the player (the Groves' storm hollow).</summary>
    public bool ChimeStorm { get; private set; }
    public readonly List<List<Vector3>> Rivers = new();
    public readonly Dictionary<string, Vector3> Gates = new();

    static readonly StandardMaterial3D WaterMat = new() { AlbedoColor = new Color(0.2f, 0.45f, 0.62f), Roughness = 0.7f, MetallicSpecular = 0.1f };
    static readonly StandardMaterial3D SeaMat = new() { AlbedoColor = new Color(0.16f, 0.36f, 0.56f), Roughness = 0.7f, MetallicSpecular = 0.1f };
    static readonly StandardMaterial3D TreeMat = Mat("#3E5A36"), RoadMat = Mat("#8A7A5E"), RockMat = Mat("#6E6A66"), SnowMat = Mat("#E8EEF2"),
        HouseMat = Mat("#A8865E"), RoofMat = Mat("#8A5A44"), BurnMat = Mat("#2A2420"), ScaffoldMat = Mat("#C8A878"), StockadeMat = Mat("#5A4630"), TentMat = Mat("#6A3A30"),
        RottingMat = Mat("#E8E4D8", 0.3f, 0.12f), HemMat = Mat("#D8E8F8", 0.8f, 0.22f), WallMat = Mat("#F4F8FF", 1.6f, 0.4f);

    Vector3 W(float x, float z, float y = 0f) => Level.ToGlobal(new Vector3(x, y, z));

    /// <summary>12/16 world home: this world stands round the Lumen Ring plaza (WorldHome). The plaza's footprint and
    /// its exit lanes are kept clear of the city's own pieces, and the world's own centre marks are left out.</summary>
    public bool Heart { get; private set; }

    /// <summary>A place off the marked map names its own dress (ClimateDress); empty = the zone it stands in.</summary>
    protected virtual string DressName => "";

    protected override void Build()
    {
        Heart = WorldHome.BuildingHeart;
        base.Build();
        foreach (var r in Level.Data.Rooms)
            foreach (var o in r.Objects)
            {
                var at = Level.World(r, o.Pos);
                switch (o.Kind)
                {
                    case "settlement": BuildSettlement(o.Id, (int)o.Num("people", 20f), at, o.Str("talkSpot")); break;
                    case "raider_camp": BuildCamp(o.Str("party"), at); break;
                    case "waystone":
                        var ws = new Waystone { Id = o.Id, Region = o.Str("region"), Flag = o.Str("flag") is { Length: > 0 } f ? f : "travel." + o.Id.Replace('_', '.'), At = at };
                        ws.Body = Block("Waystone_" + o.Id, at, new Vector3(1.4f, 3.2f, 1.4f), Mat("#8A8F9A"), true);
                        ws.Light = new OmniLight3D { Name = "WaystoneLight_" + o.Id, LightColor = new Color("#9AD0FF"), OmniRange = 14f, LightEnergy = 2f };
                        AddChild(ws.Light); ws.Light.GlobalPosition = at + Vector3.Up * 3.6f; ws.Light.Visible = ws.Lit; ws.Light.AddToGroup(Remiris.AI.StealthWorld.LightGroup);   // r7: a lit waystone lights whoever stands by it
                        Waystones.Add(ws);
                        break;
                    case "chime_storm":
                        _storms.Add((at, o.Num("radius", 150f)));
                        Block("ChimeTree_" + o.Id, at, new Vector3(3f, 26f, 3f), Mat("#E8F4FF", 2.2f), false);
                        break;
                    case "level_door":
                        var dr = new LevelDoor { Id = o.Id, Level = o.Str("level"), Name = r.Name, At = at, Reach = o.Num("reach", 6f) };
                        Block("Door_" + o.Id, at, new Vector3(4f, 5f, 0.6f), Mat("#3A2E24"), false);
                        Doors.Add(dr);
                        break;
                    case "landmark":
                        var size = o.Size ?? new Vector3(10, 60, 10);
                        var lm = Block("Landmark_" + o.Id, at + Vector3.Up * size.Y * 0.5f, size, Mat(o.Str("color") is { Length: > 0 } c ? c : "#E8D9A8", 0.4f), true);
                        Landmarks[o.Id] = lm;
                        if (o.Str("light") is { Length: > 0 } lc) { var l = new OmniLight3D { Name = "Light_" + o.Id, LightColor = new Color(lc), OmniRange = 60f, LightEnergy = 2f }; AddChild(l); l.GlobalPosition = at + Vector3.Up * (size.Y + 4f); }
                        break;
                }
            }
        ReadRegion();
        BuildKeepers();
        PlaceTalkSpots();   // 12/04 v10: speakers for the quest talks and the city works people (RegionKitTalkSpots)
        PlaceBlocks();       // 12/29 rebuilding districts: Tallow Lane in Warrenrow (RegionKitBlocks)
        FarCull();
        // v9 regional art: climate-zone dress and the ground look of the weather
        if (Remiris.Art.ProxyArt.On) AddChild(Dress = new Remiris.Art.ClimateDress { Kit = this, Only = DressName });
        AddChild(WeatherArt = new Remiris.Art.WeatherLook());
        HookMap();
    }

    // ------------------------------------------------------------------ the world map (Systems/WorldMap, world map thread 12/04)
    float _mapT, _gateT;
    /// <summary>12/04: the four gates' spots (local), filled at build from settlements, sites and the district ring.</summary>
    public readonly System.Collections.Generic.Dictionary<string, Vector3> GateSpots = new();
    readonly System.Collections.Generic.HashSet<string> _gateArmed = new();
    public System.Collections.Generic.List<string> GatesStaged = new();
    void GateTick(Vector3 local)
    {
        if (GateSpots.Count == 0) FindGates();
        foreach (var (gate, at) in GateSpots)
        {
            float dist = (at with { Y = 0 }).DistanceTo(local with { Y = 0 });
            if (dist <= Remiris.AI.StealthGates.Far && Level.Player != null) Remiris.AI.StealthGates.Tick(gate, Level.ToGlobal(at), Level.Player);   // AI r8: the back way's "slip past"
            if (dist > Remiris.Systems.GateStage.Far) { _gateArmed.Add(gate); continue; }
            if (dist <= Remiris.Systems.GateStage.Near && _gateArmed.Remove(gate))
            {
                GatesStaged.Add(gate);
                Remiris.Systems.GateStage.Call(Level, gate, Level.ToGlobal(at), Level.Player);
            }
        }
        BountyTick(local);
        QuestFightTick(local);   // 12/04 v10: side quest fights at their places (RegionKitQuestFights)
    }
    /// <summary>12/04: a taken bounty's fight is staged the first time the player comes near its site (again after leaving).</summary>
    readonly System.Collections.Generic.HashSet<string> _bountyArmed = new(), _bountySeen = new();
    public System.Collections.Generic.List<string> BountiesStaged = new();
    void BountyTick(Vector3 local)
    {
        var taken = Remiris.Systems.Bounties.Taken().ToList();
        _bountySeen.RemoveWhere(e => !taken.Any(t => Remiris.Systems.Bounties.EncounterOf(t.Id) == e));   // paid: a new take starts fresh
        foreach (var b in taken)
        {
            var (x, z, _) = Remiris.Systems.Bounties.SiteOf(b.Id);
            float dist = new Vector2(x - local.X, z - local.Z).Length();
            string enc = Remiris.Systems.Bounties.EncounterOf(b.Id);
            if (_bountySeen.Add(enc)) _bountyArmed.Add(enc);   // a freshly taken bounty is live at once
            if (dist > Remiris.Systems.Bounties.StageFar) { _bountyArmed.Add(enc); continue; }
            if (dist <= Remiris.Systems.Bounties.StageNear && _bountyArmed.Remove(enc))
            {
                BountiesStaged.Add(enc);
                Remiris.Systems.Bounties.Call(Level, enc, Level.ToGlobal(new Vector3(x, local.Y, z)), Level.Player);
            }
        }
    }
    /// <summary>12/04 ACCESS auto pick-up: ready gathering nodes within reach are taken without pressing Use.</summary>
    public int AutoPicked { get; private set; }
    void AutoPick(Vector3 me)
    {
        if (!Remiris.Core.AccessOptions.AutoPickUp) return;
        foreach (var n in Nodes.Where(n => NodeReady(n) && (n.At with { Y = 0 }).DistanceTo(me with { Y = 0 }) <= Remiris.Core.AccessOptions.AutoPickUpReach).ToList())
            if (Gather(n)) AutoPicked++;
    }
    void FindGates()
    {
        foreach (var (gate, site) in Remiris.Systems.GateStage.Places)
        {
            if (DistrictAt.TryGetValue(site, out var da)) { GateSpots[gate] = Level.ToLocal(da.Item1); continue; }
            if (Settlements.FirstOrDefault(x => x.Id == site) is { } st) { GateSpots[gate] = Level.ToLocal(st.At); continue; }
            if (Remiris.Systems.WorldMap.Places.FirstOrDefault(p => p.Id == site) is { } pl) { GateSpots[gate] = new Vector3(pl.X, 0, pl.Z); continue; }
            if (DistrictRing.FirstOrDefault(x => x.id == site) is { id.Length: > 0 } dr) { float a = Mathf.DegToRad(dr.angle); GateSpots[gate] = new Vector3(Mathf.Cos(a) * dr.r, 0, -Mathf.Sin(a) * dr.r); }
        }
        foreach (var g in GateSpots.Keys) _gateArmed.Add(g);
    }
    bool _mapHooked;
    /// <summary>The world level (it has the waystones) feeds the map: where the player is, how travel moves them, and what
    /// refuses it. Map metres are this level's local x and z.</summary>
    void HookMap()
    {
        if (Waystones.Count == 0) return;
        _mapHooked = true;
        Remiris.Systems.WorldMap.PlayerAt = () =>
        {
            if (!IsInstanceValid(this) || !IsInsideTree()) return null;
            var me = PlayerAt; if (me.X > 9e5f) return null;
            var l = Level.ToLocal(me); return (l.X, l.Z);
        };
        Remiris.Systems.WorldMap.Blocked = () => InFight() ? "Not in a fight." : "";
        Remiris.Systems.WorldMap.TravelHandler = (pt, hours) =>
        {
            if (!IsInstanceValid(this) || !IsInsideTree()) return false;
            var at = W(pt.X, pt.Z);
            if (pt.Kind == "waystone" && Waystones.FirstOrDefault(w => w.Id == pt.Id) is { } ws) at = ws.At + Level.GlobalBasis * new Vector3(0, 0.3f, 3f);
            else if (pt.Kind == "station" && CityDistricts.TryGetValue(pt.Id, out var d)) at = d + Vector3.Up * 0.3f;
            Remiris.World.CityClock.Advance(hours * 60);
            Put(at);
            if (CellSize > 0f) StreamAt(Level.ToLocal(at));
            Say($"You travel to {pt.Name}. {hours} hour{(hours == 1 ? "" : "s")} pass.");
            Traveled?.Invoke(pt.Id);
            return true;
        };
    }

    public override void _ExitTree()
    {
        Remiris.Art.LivingBodies.DropPrebuilt();   // v10 clean-up: the spare townsfolk models made on a worker thread
        if (_mapHooked)
        {
            Remiris.Systems.WorldMap.PlayerAt = () => null;
            Remiris.Systems.WorldMap.TravelHandler = null;
            Remiris.Systems.WorldMap.Blocked = () => "";
        }
        base._ExitTree();
    }
    /// <summary>The climate-zone dress (art thread), null without the proxy art.</summary>
    public Remiris.Art.ClimateDress Dress { get; private set; }
    public Remiris.Art.WeatherLook WeatherArt { get; private set; }

    /// <summary>The Deck pass: every plain box the world built (houses, roads, doors, stalls, walls) that nothing
    /// changes later becomes one instance in a MultiMesh per 400 m cell and material, with its collision kept as a box
    /// shape, so a busy view draws a handful of batches instead of hundreds of boxes. Landmarks, waystones, Cult
    /// sites, the Reach's houses (their state shows) and anything over 60 m stay as they are. Returns the boxes batched.</summary>
    public int Batched { get; private set; }
    public int Batches { get; private set; }
    static readonly BoxMesh UnitBox = new() { Size = Vector3.One };
    void Batch()
    {
        var keep = new HashSet<Node>(Landmarks.Values);
        foreach (var w in Waystones) if (w.Body != null) keep.Add(w.Body);
        foreach (var c in CultSites) if (c.Body != null) keep.Add(c.Body);
        foreach (var st in Settlements) foreach (var h in st.Houses) keep.Add(h);
        var groups = new Dictionary<(Vector2I cell, string mat), List<CsgBox3D>>();
        float cell = CellSize > 0f ? CellSize : 400f;
        foreach (var n in GetChildren())
        {
            if (n is not CsgBox3D b || keep.Contains(b) || b.Operation != CsgShape3D.OperationEnum.Union || b.GetChildCount() > 0 || b.Material == null) continue;
            if (Mathf.Max(b.Size.X, Mathf.Max(b.Size.Y, b.Size.Z)) > 60f) continue;
            var l = Level.ToLocal(b.GlobalPosition);
            string look = b.Material is StandardMaterial3D sm ? $"{sm.AlbedoColor.ToHtml()}|{(sm.EmissionEnabled ? sm.EmissionEnergyMultiplier : 0f)}|{sm.Transparency}" : b.Material.GetInstanceId().ToString();
            var key = (new Vector2I(Mathf.FloorToInt(l.X / cell), Mathf.FloorToInt(l.Z / cell)), look);
            if (!groups.TryGetValue(key, out var list)) groups[key] = list = new();
            list.Add(b);
        }
        foreach (var ((c, _), list) in groups)
        {
            var mat = list[0].Material;
            if (list.Count < 3) continue;
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = UnitBox, InstanceCount = list.Count };
            var inst = new MultiMeshInstance3D { Name = $"Batch_{c.X}_{c.Y}_{Batches}", Multimesh = mm, MaterialOverride = mat };
            AddChild(inst);
            inst.GlobalTransform = Transform3D.Identity;
            StaticBody3D body = null;
            for (int i = 0; i < list.Count; i++)
            {
                var b = list[i];
                var t = b.GlobalTransform;
                mm.SetInstanceTransform(i, new Transform3D(t.Basis * Basis.FromScale(b.Size), t.Origin));
                if (b.UseCollision)
                {
                    if (body == null) { body = new StaticBody3D { Name = $"BatchBody_{c.X}_{c.Y}_{Batches}" }; AddChild(body); body.GlobalTransform = Transform3D.Identity; }
                    var cs = new CollisionShape3D { Shape = new BoxShape3D { Size = b.Size } };
                    body.AddChild(cs); cs.GlobalTransform = t;
                }
                RemoveChild(b); b.QueueFree();
            }
            Batched += list.Count; Batches++;
        }
    }

    /// <summary>The perf sweep's fix: every small piece of the world fades out past a range by its size (a house at
    /// ~200 m, a cathedral or hill at 3 km), so a view draws what is near plus the big shapes. Signs stay to 2.5 km;
    /// the ground, water, sea and woods cells (streamed) are left alone. Returns how many got a range.</summary>
    public int FarCulled { get; private set; }
    void FarCull()
    {
        var stack = new Stack<Node>(); stack.Push(Level);
        while (stack.Count > 0)
        {
            var n = stack.Pop();
            foreach (var c in n.GetChildren()) stack.Push(c);
            if (n is not GeometryInstance3D g || g is MultiMeshInstance3D || g.VisibilityRangeEnd > 0f) continue;
            float size = g switch
            {
                CsgBox3D b => Mathf.Max(b.Size.X, Mathf.Max(b.Size.Y, b.Size.Z)),
                CsgCylinder3D cy => Mathf.Max(cy.Radius * 2f, cy.Height),
                CsgSphere3D sp => sp.Radius * 2f,
                MeshInstance3D m when m.Mesh != null => m.Mesh.GetAabb().GetLongestAxisSize() * m.Scale.X,
                Label3D => 60f,
                _ => 0f,
            };
            if (size <= 0f || size > 1500f) continue;
            g.VisibilityRangeEnd = Mathf.Clamp(size * 25f, 180f, 3000f);
            g.VisibilityRangeEndMargin = 20f;
            g.VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Disabled;
            FarCulled++;
        }
    }

    void ReadRegion()
    {
        string path = BlockoutData.Folder + Level.Data.Name + "_blockout.json";
        if (!FileAccess.FileExists(path)) return;
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        if (!doc.RootElement.TryGetProperty("region", out var g)) return;
        static float N(JsonElement e, string k, float or) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetSingle() : or;
        static string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
        static Vector2 V2(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.GetArrayLength() >= 2 ? new Vector2(v[0].GetSingle(), v[1].GetSingle()) : Vector2.Zero;
        static float[] Arr(JsonElement e, string k) => e.TryGetProperty(k, out var v) ? v.EnumerateArray().Select(x => x.GetSingle()).ToArray() : Array.Empty<float>();
        IEnumerable<JsonElement> L(string k) => g.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Array ? v.EnumerateArray() : Enumerable.Empty<JsonElement>();

        foreach (var w in L("water"))
        {
            var mat = S(w, "kind") == "sea" ? SeaMat : WaterMat;
            if (w.TryGetProperty("rect", out _))
            {
                var r = Arr(w, "rect");
                var m = new MeshInstance3D { Name = "Water_" + S(w, "id"), Mesh = new PlaneMesh { Size = new Vector2(Mathf.Abs(r[2] - r[0]), Mathf.Abs(r[3] - r[1])) }, MaterialOverride = mat };
                AddChild(m);
                m.GlobalPosition = W((r[0] + r[2]) * 0.5f, (r[1] + r[3]) * 0.5f, 0.6f);
                Waters.Add((S(w, "id"), W((r[0] + r[2]) * 0.5f, (r[1] + r[3]) * 0.5f), -1f));
                _waterRects.Add(new Rect2(Mathf.Min(r[0], r[2]), Mathf.Min(r[1], r[3]), Mathf.Abs(r[2] - r[0]), Mathf.Abs(r[3] - r[1])));
            }
            else if (S(w, "kind") == "river")
            {
                var pts = w.GetProperty("points").EnumerateArray().Select(q => new Vector3(q[0].GetSingle(), 0, q[1].GetSingle())).ToList();
                float wd = N(w, "width", 40f);
                for (int i = 1; i < pts.Count; i++)
                {
                    var a = pts[i - 1]; var b = pts[i]; var d = b - a;
                    var m = new MeshInstance3D { Name = $"River_{S(w, "id")}_{i}", Mesh = new PlaneMesh { Size = new Vector2(wd, d.Length() + wd * 0.5f) }, MaterialOverride = mat };
                    AddChild(m);
                    m.GlobalPosition = Level.ToGlobal((a + b) * 0.5f) + Vector3.Up * 0.6f;
                    m.Rotation = new Vector3(0, Mathf.Atan2(d.X, d.Z) + Level.GlobalRotation.Y, 0);
                }
                Rivers.Add(pts.Select(Level.ToGlobal).ToList());
                _riverWidth.Add(wd);
            }
            else
            {
                var at = V2(w, "at"); float rad = N(w, "r", 100f);
                var m = new MeshInstance3D { Name = "Water_" + S(w, "id"), Mesh = new CylinderMesh { TopRadius = rad, BottomRadius = rad, Height = 0.1f, RadialSegments = 48 }, MaterialOverride = mat };
                AddChild(m);
                m.GlobalPosition = W(at.X, at.Y, 0.6f);
                // an ellipse: "rx" and "rz" stretch the disc (rad is then 1)
                float rx = N(w, "rx", 0f), rz = N(w, "rz", 0f);
                if (rx > 0f && rz > 0f) { ((CylinderMesh)m.Mesh).TopRadius = 1f; ((CylinderMesh)m.Mesh).BottomRadius = 1f; m.Scale = new Vector3(rx, 1f, rz); _ellipses.Add((at, new Vector2(rx, rz))); rad = Mathf.Max(rx, rz); }
                else Waters.Add((S(w, "id"), W(at.X, at.Y), rad));
                if (rx > 0f && rz > 0f) Waters.Add((S(w, "id"), W(at.X, at.Y), -2f));
            }
        }
        CellSize = N(g, "stream", 0f);
        StreamRadius = N(g, "streamRadius", StreamRadius);
        EdgeStorm.CoastZ = N(g, "coastZ", EdgeStorm.CoastZ);
        if (g.TryGetProperty("city", out var city)) BuildCity(V2(city, "at"), N(city, "radius", 550f));
        foreach (var rd in L("roads"))
        {
            var pts = rd.GetProperty("points").EnumerateArray().Select(p => W(p[0].GetSingle(), p[1].GetSingle())).ToList();
            float width = N(rd, "width", 8f);
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                var a = pts[i]; var b = pts[i + 1];
                var seg = new CsgBox3D { Name = $"Road_{S(rd, "id")}_{i}", Size = new Vector3(width, 0.2f, a.DistanceTo(b) + width), Material = RoadMat, UseCollision = false };
                AddChild(seg);
                seg.GlobalTransform = new Transform3D(Basis.LookingAt((b - a).Normalized(), Vector3.Up), (a + b) * 0.5f + Vector3.Up * 0.1f);
            }
            Roads.Add(pts);
        }
        foreach (var gr in L("grass"))
        {
            var r = Arr(gr, "rect");
            Block("Grass_" + S(gr, "id"), W((r[0] + r[2]) * 0.5f, (r[1] + r[3]) * 0.5f, 0.05f), new Vector3(Mathf.Abs(r[2] - r[0]), 0.1f, Mathf.Abs(r[3] - r[1])), Mat(S(gr, "color") is { Length: > 0 } c ? c : "#B8B060"), false);
        }
        int hill = 0;
        foreach (var h in L("hills"))
        {
            var at = V2(h, "at"); float r = N(h, "r", 200f), ht = N(h, "h", 150f);
            var cone = new CsgCylinder3D { Name = $"Hill_{hill++}_{S(h, "id")}", Cone = true, Radius = r, Height = ht, Sides = 10, Material = S(h, "color") is { Length: > 0 } c ? Mat(c) : RockMat, UseCollision = true };
            AddChild(cone);
            cone.GlobalPosition = W(at.X, at.Y, ht * 0.5f);
            if (h.TryGetProperty("snow", out var sn) && sn.ValueKind == JsonValueKind.True)
            {
                var cap = new CsgCylinder3D { Name = "Snow", Cone = true, Radius = r * 0.3f, Height = ht * 0.3f, Sides = 10, Material = SnowMat, UseCollision = false };
                cone.AddChild(cap);
                cap.Position = new Vector3(0, ht * 0.35f + 0.5f, 0);
            }
        }
        var trees = new List<Transform3D>();
        foreach (var wd in L("woods"))
        {
            var at = V2(wd, "at"); float r = N(wd, "r", 400f); int n = (int)N(wd, "count", 300f);
            var rise = V2(wd, "rise");   // metres of extra height per km toward a direction
            var rng = new RandomNumberGenerator { Seed = (ulong)N(wd, "seed", 3f) };
            for (int i = 0, tries = 0; i < n && tries < n * 4; tries++)
            {
                float a = rng.RandfRange(0f, Mathf.Tau), d = Mathf.Sqrt(rng.Randf()) * r;
                var p = new Vector2(at.X + Mathf.Cos(a) * d, at.Y + Mathf.Sin(a) * d);
                if (!TreeFree(p)) continue;
                float scale = 1f + Mathf.Max(0f, (p - at).Dot(rise) / 1000f);
                trees.Add(new Transform3D(Basis.Identity.Scaled(new Vector3(1f, scale, 1f)), new Vector3(p.X, 18f * scale, p.Y)));
                i++;
            }
        }
        if (trees.Count > 0 && CellSize > 0f)
        {
            foreach (var t in trees) { var c = CellOf(t.Origin); if (!_cells.TryGetValue(c, out var list)) _cells[c] = list = new(); list.Add(t); }
            Trees = trees.Count;
        }
        else if (trees.Count > 0)
        {
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new CylinderMesh { TopRadius = 0f, BottomRadius = 10f, Height = 36f, RadialSegments = 6 }, InstanceCount = trees.Count };
            for (int i = 0; i < trees.Count; i++) mm.SetInstanceTransform(i, trees[i]);
            Level.AddChild(new MultiMeshInstance3D { Name = "Woods", Multimesh = mm, MaterialOverride = TreeMat });
            Trees = trees.Count;
        }
        foreach (var s in L("signs")) { var at = V2(s, "at"); Sign(S(s, "text"), W(at.X, at.Y, N(s, "y", 40f)), N(s, "size", 2f)); }
        if (g.TryGetProperty("edge", out var e) && e.ValueKind == JsonValueKind.True) BuildEdge();
        if (g.TryGetProperty("life", out var life) && life.ValueKind == JsonValueKind.Object) BuildLife(life);
    }

    readonly List<Rect2> _waterRects = new();
    readonly List<(Vector2 c, Vector2 r)> _ellipses = new();
    readonly List<float> _riverWidth = new();

    protected bool NearLine(List<Vector3> line, Vector2 p, float within)
    {
        for (int i = 0; i + 1 < line.Count; i++)
        {
            var a = Level.ToLocal(line[i]); var b = Level.ToLocal(line[i + 1]);
            var a2 = new Vector2(a.X, a.Z); var ab = new Vector2(b.X, b.Z) - a2;
            float t = Mathf.Clamp((p - a2).Dot(ab) / ab.LengthSquared(), 0f, 1f);
            if (p.DistanceTo(a2 + ab * t) < within) return true;
        }
        return false;
    }

    // ------------------------------------------------------------------ streaming
    public Vector2I CellOf(Vector3 local) => new(Mathf.FloorToInt(local.X / CellSize), Mathf.FloorToInt(local.Z / CellSize));

    /// <summary>Build the tree cells near a level-frame point and free the far ones. Called every half second.</summary>
    /// <summary>The last and worst StreamAt times in ms (the perf sweep reads them).</summary>
    public double StreamMs, StreamMaxMs;
    public void StreamAt(Vector3 local)
    {
        if (CellSize <= 0f) return;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        StreamCore(local);
        StreamMs = sw.Elapsed.TotalMilliseconds; StreamMaxMs = Math.Max(StreamMaxMs, StreamMs);
    }
    void StreamCore(Vector3 local)
    {
        var here = CellOf(local);
        int reach = Mathf.CeilToInt(StreamRadius / CellSize);
        var want = new HashSet<Vector2I>();
        for (int dx = -reach; dx <= reach; dx++)
            for (int dz = -reach; dz <= reach; dz++)
            {
                var c = new Vector2I(here.X + dx, here.Y + dz);
                var centre = new Vector2((c.X + 0.5f) * CellSize, (c.Y + 0.5f) * CellSize);
                if (centre.DistanceTo(new Vector2(local.X, local.Z)) <= StreamRadius + CellSize * 0.71f && _cells.ContainsKey(c)) want.Add(c);
            }
        foreach (var c in Loaded.Keys.Where(c => !want.Contains(c)).ToList()) { Loaded[c].QueueFree(); Loaded.Remove(c); }
        foreach (var c in want)
        {
            if (Loaded.ContainsKey(c)) continue;
            var list = _cells[c];
            // v9 regional art: the zone's tree in place of the cone, standing on the ground at a varied size
            var dressed = Remiris.Art.ClimateDress.WoodsLook(new Vector2((c.X + 0.5f) * CellSize, (c.Y + 0.5f) * CellSize));
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = dressed?.mesh ?? TreeMesh, InstanceCount = list.Count };
            for (int i = 0; i < list.Count; i++)
                mm.SetInstanceTransform(i, dressed is { } dl
                    ? new Transform3D(Basis.FromEuler(new Vector3(0f, i * 2.39996f, 0f)).Scaled(Vector3.One * dl.scale * list[i].Basis.Y.Length() * (0.8f + 0.4f * ((i * 7919) % 100) / 100f)), list[i].Origin with { Y = 0f })
                    : list[i]);
            var node = new MultiMeshInstance3D { Name = $"Woods_{c.X}_{c.Y}", Multimesh = mm, MaterialOverride = dressed == null ? TreeMat : null };
            Level.AddChild(node);
            Loaded[c] = node;
            Builds++;
        }
    }
    static readonly CylinderMesh TreeMesh = new() { TopRadius = 0f, BottomRadius = 10f, Height = 36f, RadialSegments = 6 };

    /// <summary>The last and worst Tick times in ms (the perf sweep reads them).</summary>
    public double TickMs, TickMaxMs;
    protected override void Tick(float d)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        TickCore(d);
        TickMs = sw.Elapsed.TotalMilliseconds; TickMaxMs = Math.Max(TickMaxMs, TickMs);
    }
    void TickCore(float d)
    {
        base.Tick(d);
        TalkerStep(d);   // 12/30: speakers stand there as people (RegionKitTalkers)
        TickDoors(d);   // 12/31: shops and homes stand up once their room can be asked for
        CityTick(d);   // plan phase 2 job 12 (12/10): Lucendra switched on (RegionKitCity)
        var me = PlayerAt;
        bool real = me.X < 9e5f;
        if (CellSize > 0f && real) { _streamT -= d; if (_streamT <= 0f) { _streamT = 0.5f; StreamAt(Level.ToLocal(me)); } }
        if (_mapHooked && real) { _mapT -= d; if (_mapT <= 0f) { _mapT = 0.5f; var ml = Level.ToLocal(me); Remiris.Systems.WorldMap.Visit(ml.X, ml.Z); } }
        if (real) { _gateT -= d; if (_gateT <= 0f) { _gateT = 0.5f; GateTick(Level.ToLocal(me)); AutoPick(me); } }
        if (_doorCooldown > 0f) _doorCooldown -= d;
        bool storm = real && _storms.Any(x => (x.at with { Y = 0 }).DistanceTo(me with { Y = 0 }) < x.r);
        if (storm != ChimeStorm) { ChimeStorm = storm; if (storm) Say("The trees start to ring. A Chime Storm: every voice in the grove sounds like someone you lost."); }
        if (_lifeOn && real) TickLife(d, me);
        if (real) { foreach (var (_, (light, flag)) in Keepers) light.Visible = !StoryFlags.Has(flag); TickPlace(d, me); }
        if (real) TickBlocks(d, me);
        if (!real || Talk.Running || HoldTalks) return;
        if (UsePressed && (UseBlocks(me) || UseLife())) return;
        foreach (var dr in Doors)
            if (_doorCooldown <= 0f && Near(dr.At, dr.Reach)) { _doorCooldown = 3f; if (!DoorAllowed(dr)) return; Say(dr.Name + "."); GoingThrough(dr); ToLevel?.Invoke(dr.Level); return; }
        if (!UsePressed) return;
        var ws = Waystones.FirstOrDefault(w => Near(w.At, 3f));
        if (ws == null) return;
        if (!ws.Lit) { Light(ws); return; }
        var next = Waystones.Where(w => w.Lit && w != ws).ToList();
        if (next.Count == 0) { Say("The stone hums. No other stone answers yet."); return; }
        int i = Waystones.IndexOf(ws);
        var to = Waystones.Skip(i + 1).Concat(Waystones.Take(i)).First(w => w.Lit);
        TravelTo(to.Id, ws);
    }

    /// <summary>Hooks for a place built on the region kit (the Rabbit Folk valley): a door may refuse, going through
    /// may leave a mark, and the place gets its own tick (before talks and doors).</summary>
    protected virtual bool DoorAllowed(LevelDoor dr) => true;
    protected virtual void GoingThrough(LevelDoor dr) { }
    protected virtual void TickPlace(float d, Vector3 me) { }

    /// <summary>Light a waystone (its flag; the stone glows).</summary>
    public void Light(Waystone ws)
    {
        StoryFlags.Set(ws.Flag);
        ws.Light.Visible = true;
        Say("The waystone lights. You can travel here from any other lit stone.");
    }

    /// <summary>Why fast travel is refused now, or "" (overworld.json travel.fastTravel: lit stones only, never at warrant 2+,
    /// never in a fight or raid; the level's labyrinths are other levels, so "inside a labyrinth" never holds here).</summary>
    public string TravelBlocked(Waystone to, Waystone from = null)
    {
        if (to == null) return "no such stone";
        if (!to.Lit) return "that stone is not lit";
        if (from != null && !from.Lit) return "this stone is not lit";
        if (WorldState.GetInt("wanted") >= 2) return "the watch is after you";
        if (InFight()) return "not in a fight";
        return "";
    }

    /// <summary>Fast travel to a lit waystone: costs 1 hour per km straight-line, rounded up, on the city clock.</summary>
    public bool TravelTo(string id, Waystone from = null)
    {
        var to = Waystones.FirstOrDefault(w => w.Id == id);
        string why = TravelBlocked(to, from);
        if (why != "") { Say("You can't travel: " + why + "."); return false; }
        var start = from?.At ?? PlayerAt;
        float km = (start with { Y = 0 }).DistanceTo(to.At with { Y = 0 }) / 1000f;
        int hours = Mathf.Max(1, Mathf.CeilToInt(km));
        Remiris.World.CityClock.Advance(hours * 60);
        Put(to.At + Level.GlobalBasis * new Vector3(0, 0.3f, 3f));
        if (CellSize > 0f) StreamAt(Level.ToLocal(to.At));
        Say($"You travel to the {to.Region.Replace('_', ' ')} stone. {hours} hour{(hours == 1 ? "" : "s")} pass.");
        Traveled?.Invoke(id);
        return true;
    }

    // ------------------------------------------------------------------ the city
    internal static readonly (string id, string name, float angle, float r)[] DistrictRing =
    {
        ("lumen_ring", "Lumen Ring", 0f, 0f), ("citadel_spine", "Citadel Spine", 165f, 230f), ("crown_terraces", "Crown Terraces", 30f, 330f),
        ("inkward", "Inkward", -30f, 330f), ("warrenrow", "Warrenrow", 150f, 330f), ("dustveil", "Dustveil", 210f, 360f), ("veinworks", "Veinworks", 270f, 330f),
        ("civic_heart", "Civic Heart (the Council Hall)", 60f, 160f), ("parkside", "Parkside", 120f, 200f),
    };

    /// <summary>Lucendra (world chemistry reads these): the centre at ground, the wall's inner radius, and each
    /// district's centre (the Citadel's is on top of its hill). Zero radius = no city in this world.</summary>
    public Vector3 CityCentre { get; private set; }
    public float CityRadius { get; private set; }
    public readonly Dictionary<string, Vector3> CityDistricts = new();
    /// <summary>World home: city pieces left out because they stood on the plaza or across one of its roads (tests).</summary>
    public int HeartCleared { get; private set; }

    public CityFields Fields { get; private set; }

    void BuildCity(Vector2 centre, float radius)
    {
        var c = W(centre.X, centre.Y);
        CityCentre = c; CityRadius = radius;
        // 12/31: the world is stood on where its ground is drawn. The wash, the paving and the lanes lie up to 0.2 m over the flat ground, so everybody's feet were in it
        var o = Level.OpenGround; var foot = new StaticBody3D { Name = "FootGround" }; AddChild(foot); foot.GlobalTransform = Level.GlobalTransform * new Transform3D(Basis.Identity, new(o.GetCenter().X, Constants.WorldFootRise - 1f, o.GetCenter().Y));
        foot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(o.Size.X, 2f, o.Size.Y) } });
        var wall = new CsgCylinder3D { Name = "CityWall", Radius = radius + 4f, Height = 14f, Sides = 64, Material = Mat("#A89A84"), UseCollision = true };
        AddChild(wall);
        wall.GlobalPosition = c + Vector3.Up * 7f;
        wall.AddChild(new CsgCylinder3D { Name = "Inside", Operation = CsgShape3D.OperationEnum.Subtraction, Radius = radius, Height = 16f, Sides = 64 });
        foreach (var (id, deg) in new[] { ("north", 90f), ("north_east", 45f), ("east", 0f), ("south", -90f), ("west", 180f) })
        {
            float a = Mathf.DegToRad(deg);
            var dir = new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a));
            var gap = new CsgBox3D { Name = "Gate_" + id, Operation = CsgShape3D.OperationEnum.Subtraction, Size = new Vector3(30f, 12f, 30f) };
            wall.AddChild(gap);
            gap.Position = dir * (radius + 2f) + Vector3.Down * 1f;
            gap.Rotation = new Vector3(0, -a, 0);
            Gates[id] = c + Level.GlobalBasis * (dir * (radius + 2f));
        }
        foreach (var (id, name, ang, r) in DistrictRing)
        {
            float a = Mathf.DegToRad(ang);
            var at = c + Level.GlobalBasis * new Vector3(Mathf.Cos(a) * r, 0, -Mathf.Sin(a) * r);
            if (id == "lumen_ring" && !Heart)   // round the plaza the Ring's own dais and lamps are the centre
            {
                Block("LumenPillar", at, new Vector3(6f, 80f, 6f), Mat("#E8D9A8", 1.2f), true);
                var l = new OmniLight3D { Name = "LumenLight", OmniRange = 300f, LightEnergy = 3f, LightColor = new Color("#FFF1E0") };
                AddChild(l); l.GlobalPosition = at + Vector3.Up * 82f;
            }
            if (id == "citadel_spine")
            {   // canon 12/03: the Citadel is a castle on a raised hill, west of the plaza and a bit north
                var hill = new CsgCylinder3D { Name = "CitadelHill", Radius = Constants.WorldCitadelHillRadius, Height = 40f, Sides = 28, Material = Mat("#5F6A4E"), UseCollision = true };
                AddChild(hill); hill.GlobalPosition = at + Vector3.Up * 20f;
                var keep = Block("CitadelKeep", at + Vector3.Up * 40f, new Vector3(30f, 60f, 26f), Mat("#B0A796"), true);
                // v9 art swap: the proxy castle on the hilltop; the keep block keeps its collision
                if (Remiris.Art.ProxyLevel.Citadel(this, Vector3.Zero, 90f, new GeometryInstance3D[] { keep }) is Node3D castle)
                    castle.GlobalPosition = at + Vector3.Up * 40f;
                at += Vector3.Up * 40f;
            }
            CityDistricts[id] = at;
            var (mark, markR) = DistrictLandmark(id, at, c);
            var rng = new RandomNumberGenerator { Seed = (ulong)(id.Length * 977 + (int)ang) };
            var blocked = new List<(Vector3, float)> { (mark, markR) };
            for (int i = 0; i < 10; i++)
            {
                float ha = rng.RandfRange(0, Mathf.Tau), hr = rng.RandfRange(id == "lumen_ring" ? 60f : 15f, id == "lumen_ring" ? 120f : 90f);
                var hs = new Vector3(rng.RandfRange(10f, 24f), rng.RandfRange(8f, id == "citadel_spine" ? 40f : 18f), rng.RandfRange(10f, 24f));
                // the landmark's ground stays clear (the random draws above still happen, so the other houses don't move)
                if (Heart && id == "lumen_ring") hr = Mathf.Lerp(Constants.WorldHeartClear + 14f, 124f, (hr - 60f) / 60f);   // the Ring's houses stand back from the plaza's terraces
                if (id == "citadel_spine") hr = Mathf.Min(hr, Constants.WorldCitadelHillRadius - 3f - new Vector2(hs.X, hs.Z).Length() * 0.5f);   // 12/31: none sticks out over the cliff
                var hp = at + new Vector3(Mathf.Cos(ha) * hr, 0f, Mathf.Sin(ha) * hr);   // feet on the street (Block lifts by half the height; it used to be lifted twice and float)
                if (Heart && WorldHome.HeartBlocked(hp - c, new Vector2(hs.X, hs.Z).Length() * 0.5f)) { HeartCleared++; continue; }   // not on the plaza, not across a road out of it
                if (markR > 0f && (hp with { Y = 0f }).DistanceTo(mark with { Y = 0f }) < markR + new Vector2(hs.X, hs.Z).Length() * 0.5f + 3f) continue;
                var house = Block($"CityHouse_{id}_{i}", hp, hs, i % 3 == 0 ? RoofMat : HouseMat, true);
                Remiris.Art.ProxyCity.House(house, id, i, new[] { (at, 34f), (mark, markR + 3f) });   // v9 art swap (DRAFT): the district's walls and roofs
                blocked.Add((hp, new Vector2(hs.X, hs.Z).Length() * 0.5f * 1.6f));   // the house and room for a wing
            }
            float lampR = 40f;
            if (Heart && id == "lumen_ring")
            {   // the Ring's street lamps stand out past the terraces, and none in a road
                lampR = Constants.WorldHeartClear + 10f;
                foreach (var (_, dir) in WorldHome.Lanes) blocked.Add((c + dir * lampR, Constants.WorldHeartLaneHalf));
            }
            Remiris.Art.ProxyCity.Streets(this, id, at, id == "lumen_ring" ? 110f : id == "citadel_spine" ? 60f : 85f, Array.IndexOf(DistrictRing, DistrictRing.First(d => d.id == id)), blocked, lampR);
            Sign(name, at + Vector3.Up * 50f, 1.4f);
        }
        if (Heart) { HeartStreets(c); Lanes = SideStreets.Build(this); Fields = CityFields.Build(this); }   // 12/31: and the lanes between them
    }

    /// <summary>World home: the city's own talk spots and street people wait while the campaign is in a talk or a fight.</summary>
    protected override bool HoldTalks => Heart && Remiris.Story.Campaign.Instance is { } c && IsInstanceValid(c) && (c.Talking || c.Fighting);

    /// <summary>World home: houses flanking the plaza's roads out (pieces built) and the high streets to the outer districts (tests).</summary>
    public int HeartStreetHouses { get; private set; }

    /// <summary>World home (12/16): the story now walks from the plaza to the districts, and between the Ring and an outer
    /// district there was only open grass. A paved high street runs from the Ring's edge to each district 300 m out,
    /// with a row of houses down each side (the district's own look), set back from the paving, never on the plaza, a road
    /// out of it, or a district's own ground. The Citadel's road ends at its gatehouse and the city's middle is close
    /// enough to need none.</summary>
    void HeartStreets(Vector3 c)
    {
        var pave = Mat("#8E8578");
        var hill = CityDistricts.TryGetValue("citadel_spine", out var hc) ? hc with { Y = c.Y } : (Vector3?)null;
        foreach (var (id, _, ang, r) in DistrictRing)
        {
            if (r < Constants.WorldStreetMinDistrict || id == "citadel_spine") continue;
            float a = Mathf.DegToRad(ang);
            var dir = Level.GlobalBasis * new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a));
            var from = c + dir * (Constants.WorldRingRadius - 20f);
            var to = c + dir * (r - Constants.WorldStreetDistrictKeep);
            // the Citadel's hill is a cliff all round: a street that would run into it bends round its city side
            var path = new List<Vector3> { from, to };
            if (hill is { } h && SegmentDistance(h, from, to) < Constants.WorldCitadelHillRadius + Constants.WorldStreetHalf + 6f)
            {
                var hr0 = (h - c).Length();
                float hillAng = Mathf.Atan2(-(h - c).Z, (h - c).X);
                float bend = Mathf.DegToRad(Constants.WorldStreetHillBend) * (Mathf.Wrap(a - hillAng, -Mathf.Pi, Mathf.Pi) < 0f ? -1f : 1f);
                var w = c + Level.GlobalBasis * new Vector3(Mathf.Cos(hillAng + bend), 0f, -Mathf.Sin(hillAng + bend)) * hr0;
                var dw = (w - c).Normalized();
                // and comes into the district from the bend's side (its Ring side is under the hill's flank)
                var dc = c + dir * r;
                to = dc + ((w - dc) with { Y = 0f }).Normalized() * Constants.WorldStreetDistrictKeep;
                path = new List<Vector3> { c + dw * (Constants.WorldRingRadius - 20f), w, to };
            }
            var rng = new RandomNumberGenerator { Seed = (ulong)(id.Length * 7919 + (int)ang * 31 + 5) };
            int i = 0;
            for (int seg = 0; seg + 1 < path.Count; seg++)
            {
                var p0 = path[seg]; var p1 = path[seg + 1];
                var along = (p1 - p0) with { Y = 0f }; float len = along.Length();
                if (len < 10f) continue;
                var sd = along / len;
                var side = sd.Cross(Vector3.Up).Normalized();
                float yaw = Mathf.Atan2(sd.X, sd.Z);
                var road = Block($"HighStreet_{id}" + (seg > 0 ? "_" + seg : ""), (p0 + p1) * 0.5f + Vector3.Up * 0.19f, new Vector3(Constants.WorldStreetHalf * 2f - 2f, 0.04f, len + (seg > 0 ? Constants.WorldStreetHalf : 0f)), pave, false);
                road.GlobalRotation = new Vector3(0f, yaw, 0f);
                road.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;   // drawn just over the city's ground wash (no collision: no lip to trip on)
                foreach (float sgn in new[] { -1f, 1f })
                    for (float t = 8f; t < len; t += Constants.WorldStreetHouseStep)
                    {
                        var hs = new Vector3(rng.RandfRange(11f, 17f), rng.RandfRange(7f, 14f), rng.RandfRange(10f, 15f));
                        float set = Constants.WorldStreetHalf + rng.RandfRange(3f, 6f) + hs.X * 0.5f;   // turned to the street: its X runs across it (and a wing may stick out)
                        var hp = p0 + sd * (t + rng.RandfRange(-2f, 2f)) + side * sgn * set;
                        float hr = new Vector2(hs.X, hs.Z).Length() * 0.5f;
                        if (WorldHome.HeartBlocked(hp - c, hr)) continue;
                        if (DistrictRing.Any(d => d.id != "lumen_ring" && CityDistricts.TryGetValue(d.id, out var dc) && (dc with { Y = hp.Y }).DistanceTo(hp) < (d.id == "citadel_spine" ? Constants.WorldCitadelHillRadius + 5f : 92f) + hr)) continue;
                        if ((hp with { Y = c.Y }).DistanceTo(c) > CityRadius - 20f - hr) continue;
                        // never across any high street (a bend's houses could stand in the other leg)
                        if (path.Zip(path.Skip(1)).Any(l => SegmentDistance(hp with { Y = c.Y }, l.First, l.Second) < Constants.WorldStreetHalf + hr * 0.6f)) continue;
                        var house = Block($"StreetHouse_{id}_{i++}", hp, hs, i % 3 == 0 ? RoofMat : HouseMat, true);
                        house.GlobalRotation = new Vector3(0f, yaw, 0f);
                        var onRoad = p0 + sd * (hp - p0).Dot(sd);   // its wing (if it grows one) keeps off the street
                        Remiris.Art.ProxyCity.House(house, id, 40 + i, new[] { (onRoad, Constants.WorldStreetHalf + 1f), (onRoad + sd * 10f, Constants.WorldStreetHalf + 1f), (onRoad - sd * 10f, Constants.WorldStreetHalf + 1f) });
                        HeartStreetHouses++;
                    }
            }
            HeartStreetPaths[id] = path;
        }
        CitadelRoad(c);
        // the districts' own houses that stand across a high street (the Ring's outer row, Parkside's by the bend) make way
        foreach (var b in GetChildren().OfType<CsgBox3D>().Where(b => b.Name.ToString().StartsWith("CityHouse_") || b.Name.ToString().StartsWith("StreetHouse_")).ToList())
        {
            float hr = new Vector2(b.Size.X, b.Size.Z).Length() * 0.5f;
            var paths = b.Name.ToString().StartsWith("StreetHouse_") ? HeartStreetPaths.Where(kv => kv.Key == "citadel_road").Select(kv => kv.Value) : HeartStreetPaths.Values;   // street houses already keep off their own streets
            if (!paths.Any(path => path.Zip(path.Skip(1)).Any(l => SegmentDistance(b.GlobalPosition with { Y = c.Y }, l.First, l.Second) < Constants.WorldStreetHalf + hr + 2f))) continue;
            if (b.Name.ToString().StartsWith("StreetHouse_")) HeartStreetHouses--;
            b.Name = b.Name + "_Cleared"; b.QueueFree(); HeartCleared++;
        }
        // and the street lamps standing in one (the Ring's lamp row stood in the Citadel road's mouth)
        foreach (var lamp in GetChildren().OfType<Node3D>().Where(n => n.Name.ToString().StartsWith("Streets_")).SelectMany(r => r.GetChildren().OfType<Node3D>()).Where(n => n.Name != "Paving").ToList())
            foreach (var (pid, path) in HeartStreetPaths)
            {
                float keep = (pid == "citadel_road" ? Constants.WorldCitadelRoadHalf + 2f : Constants.WorldStreetHalf);
                if (!path.Zip(path.Skip(1)).Any(l => SegmentDistance(lamp.GlobalPosition with { Y = c.Y }, l.First, l.Second) < keep)) continue;
                lamp.Name = lamp.Name + "_Cleared"; lamp.QueueFree(); HeartCleared++;
                break;
            }
    }

    /// <summary>World home: the Citadel road's foot and top (where it meets the hill's rim), or zero (tests).</summary>
    public Vector3 CitadelRoadFoot { get; private set; }
    public Vector3 CitadelRoadTop { get; private set; }
    /// <summary>Flat direction from the road's top onto the hilltop (zero without the road).</summary>
    public Vector3 CitadelRoadIn { get; private set; }
    /// <summary>Flat uphill direction of the road (its top end runs on onto the landing that way).</summary>
    public Vector3 CitadelRoadOnward { get; private set; }

    /// <summary>World home (12/16): the Citadel's hill is a 40 m cliff all round, and the story walks there. A road climbs
    /// its flank on the Ring's side: a straight ramp laid along the cliff (touching it at the top), railed on both sides,
    /// starting out in the street to the side of the gatehouse and ending on a landing that runs onto the hilltop. Houses
    /// standing on its line make way (they join the street paths, so the clearing below takes them too).</summary>
    void CitadelRoad(Vector3 c)
    {
        if (!CityDistricts.TryGetValue("citadel_spine", out var top)) return;
        float hillR = Constants.WorldCitadelHillRadius, rise = top.Y - c.Y;
        var h = top with { Y = c.Y };
        var toCity = ((c - h) with { Y = 0f }).Normalized();
        // the ramp touches the hill's rim at T, a bearing turned away from the city side; it climbs toward T from the city side
        var radial = toCity.Rotated(Vector3.Up, -Mathf.DegToRad(Constants.WorldCitadelRoadTurn));   // the Dustveil side: the Warrenrow street bends round the other
        var tangent = radial.Cross(Vector3.Up).Normalized();
        if (tangent.Dot(toCity) > 0f) tangent = -tangent;   // uphill runs away from the city side, so the foot is toward it
        float half = Constants.WorldCitadelRoadHalf, run = rise / Mathf.Tan(Mathf.DegToRad(Constants.WorldCitadelRoadSlope));
        var tp = h + radial * (hillR + half);                 // the top end's centre, just off the rim
        var foot = tp - tangent * run;                        // out in the street
        var upAlong = ((tp + Vector3.Up * rise) - foot).Normalized();
        var basis = Basis.LookingAt(-upAlong, Vector3.Up);    // local +Z runs uphill
        float len = (tp + Vector3.Up * rise - foot).Length();
        var face = new Node3D { Name = "CitadelCrag" }; Remiris.Art.ProxyArt.Mark(face); AddChild(face); face.GlobalTransform = new Transform3D(Basis.Identity, h);
        var stone = new Remiris.Art.Mason(230); Remiris.Art.BlockLook.Crag(stone, hillR, rise, Mathf.Atan2(radial.Z, radial.X)); stone.Build(face, 0f);   // 12/31: the hill was a smooth drum
        var pave = Mat("#7C7468");
        var ramp = new CsgBox3D { Name = "CitadelRoad", Size = new Vector3(half * 2f, 1f, len + 2f), Material = pave, UseCollision = true };
        AddChild(ramp);
        ramp.GlobalTransform = new Transform3D(basis, (foot + tp + Vector3.Up * rise) * 0.5f - upAlong * 1f - basis.Y * 0.5f + Vector3.Down * 0.02f);   // the spare length goes under the street, none past the top
        foreach (float sgn in new[] { -1f, 1f })
        {
            var rail = new CsgBox3D { Name = sgn < 0 ? "CitadelRoadRailL" : "CitadelRoadRailR", Size = new Vector3(0.5f, 1.1f, len), Material = Mat("#6A6258"), UseCollision = true };
            AddChild(rail);
            rail.GlobalTransform = new Transform3D(basis, (foot + tp + Vector3.Up * rise) * 0.5f + basis.X * sgn * (half - 0.25f) + basis.Y * 0.55f);
        }
        // the landing: just past the ramp's top end (not over it: that left a knee-high step), running in onto the hilltop,
        // a hand's breadth over it; its part out past the rim gets a rail on its two open sides
        float landOut = hillR + half * 2f, landIn = hillR - half - 10f;   // across the ramp's whole width, then 14 m in
        var landing = new CsgBox3D { Name = "CitadelRoadLanding", Size = new Vector3(half * 2f, 1f, landOut - landIn), Material = pave, UseCollision = true };
        AddChild(landing);
        var landAt = h + radial * ((landOut + landIn) * 0.5f) + tangent * half;
        landing.GlobalTransform = new Transform3D(Basis.LookingAt(-radial, Vector3.Up), landAt + Vector3.Up * (rise - 0.5f + 0.03f));
        var railMat = Mat("#6A6258");
        var outer = new CsgBox3D { Name = "CitadelRoadLandingRailOut", Size = new Vector3(half * 2f, 1.1f, 0.5f), Material = railMat, UseCollision = true };
        AddChild(outer);
        outer.GlobalTransform = new Transform3D(Basis.LookingAt(-radial, Vector3.Up), h + radial * (hillR + half * 2f - 0.25f) + tangent * half + Vector3.Up * (rise + 0.58f));
        var far = new CsgBox3D { Name = "CitadelRoadLandingRailFar", Size = new Vector3(0.5f, 1.1f, half * 2f), Material = railMat, UseCollision = true };
        AddChild(far);
        far.GlobalTransform = new Transform3D(Basis.LookingAt(-radial, Vector3.Up), h + radial * (hillR + half) + tangent * (half * 2f - 0.25f) + Vector3.Up * (rise + 0.58f));
        // 12/31: a low wall round the hilltop, open where the road comes in: a step too far was a 40 m fall
        const int Rim = 64; float rimR = hillR - 1.4f, each = Mathf.Tau / Rim, seg = rimR * each + 0.25f; var solid = new StaticBody3D { Name = "CitadelRim" }; AddChild(solid); solid.GlobalTransform = face.GlobalTransform; var wall = new Remiris.Art.Mason(231); var rimAt = new Node3D { Name = "CitadelRimLook" }; Remiris.Art.ProxyArt.Mark(rimAt); AddChild(rimAt); rimAt.GlobalTransform = face.GlobalTransform;
        for (int i = 0; i < Rim; i++)
        {
            float a = i * each; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var on = o * rimR; if (o.Dot(radial) > 0f && Mathf.Abs(on.Dot(tangent) - half) < half + seg * 0.5f) continue;
            float yaw = Mathf.Pi * 0.5f - a; solid.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(seg, 1.4f, 0.8f) }, Position = on + Vector3.Up * (rise + 0.5f), Rotation = new(0f, yaw, 0f) });
            wall.Box(new(seg, 1.3f, 0.7f), on + Vector3.Up * (rise + 0.45f), new Color("#7E766A"), Remiris.Art.Pat.Ashlar, 0.7f, 1f, rot: new(0f, yaw, 0f)); wall.Box(new(seg + 0.05f, 0.16f, 0.9f), on + Vector3.Up * (rise + 1.15f), new Color("#968D7F"), Remiris.Art.Pat.Plain, rot: new(0f, yaw, 0f));
        }
        wall.Build(rimAt, 0f);
        CitadelRoadFoot = foot; CitadelRoadTop = tp + Vector3.Up * rise; CitadelRoadIn = -radial; CitadelRoadOnward = tangent;
        HeartStreetPaths["citadel_road"] = new List<Vector3> { foot, tp };
    }

    /// <summary>World home: each high street's path (Ring end, any bend, district end), by district (tests).</summary>
    public readonly Dictionary<string, List<Vector3>> HeartStreetPaths = new();

    static float SegmentDistance(Vector3 p, Vector3 a, Vector3 b)
    {
        var ab = (b - a) with { Y = 0f }; var ap = (p - a) with { Y = 0f };
        float t = ab.LengthSquared() > 0.001f ? Mathf.Clamp(ap.Dot(ab) / ab.LengthSquared(), 0f, 1f) : 0f;
        return (ap - ab * t).Length();
    }

    /// <summary>12/10 grounded look: the district's signature building (ProxyCity.Landmarks), out from the district centre
    /// on the side away from the city centre, its front to the centre, clear of the centre's talk spots and fountains. The
    /// Citadel Spine's gatehouse stands at the foot of the Citadel hill on the city side. Returns its centre and radius.</summary>
    (Vector3 at, float r) DistrictLandmark(string id, Vector3 centre, Vector3 city)
    {
        if (!Remiris.Art.ProxyCity.Landmarks.TryGetValue(id, out var l)) return (centre, 0f);
        var away = (centre - city) with { Y = 0f };
        var dirOut = away.Length() > 1f ? away.Normalized() : Level.GlobalBasis * Vector3.Back;
        float r = new Vector2(l.size.X, l.size.Z).Length() * 0.5f;
        var at = id == "citadel_spine" ? centre - dirOut * (95f + l.size.Z) + Vector3.Down * 40f : centre + dirOut * (32f + r);
        if (Heart && id == "lumen_ring")
        {   // the Lumen shrine stands in the Ring's south-west block, between the Veinworks road and the Dustveil road, facing the plaza
            dirOut = new Vector3(Mathf.Cos(Mathf.DegToRad(Constants.WorldHeartShrineBearing)), 0f, Mathf.Sin(Mathf.DegToRad(Constants.WorldHeartShrineBearing)));
            at = centre + dirOut * (Constants.WorldHeartClear + r + 6f);
        }
        var b = Block("Landmark_" + id, at, l.size, HouseMat, true);
        b.GlobalRotation = new Vector3(0f, Mathf.Atan2(-dirOut.X, -dirOut.Z), 0f);   // front (+Z) to the district centre
        if (l.open != Vector3.Zero)
            b.AddChild(new CsgBox3D { Name = "Passage", Operation = CsgShape3D.OperationEnum.Subtraction, Size = l.open, Position = new Vector3(0f, (l.open.Y - l.size.Y) * 0.5f - 0.05f, 0f) });
        Remiris.Art.ProxyCity.Landmark(b, id);
        return (at, r);
    }

    /// <summary>True where a tree may stand (level frame x,z): not in water, on a road or in a site.</summary>
    public bool TreeFree(Vector2 p)
    {
        foreach (var (_, at, r) in Waters) if (r > 0f) { var l = Level.ToLocal(at); if (new Vector2(l.X, l.Z).DistanceTo(p) < r + 20f) return false; }
        foreach (var rc in _waterRects) if (rc.Grow(20f).HasPoint(p)) return false;
        foreach (var (c, r) in _ellipses) { var q = (p - c) / (r + new Vector2(20f, 20f)); if (q.LengthSquared() < 1f) return false; }
        for (int k = 0; k < Rivers.Count; k++) if (NearLine(Rivers[k], p, _riverWidth[k] * 0.5f + 12f)) return false;
        foreach (var r in Level.Data.Rooms) if (new Vector2(p.X - r.At.X, p.Y - r.At.Z).Length() < r.Radius + 25f) return false;
        foreach (var road in Roads)
            for (int i = 0; i + 1 < road.Count; i++)
            {
                var a = Level.ToLocal(road[i]); var b = Level.ToLocal(road[i + 1]);
                var a2 = new Vector2(a.X, a.Z); var ab = new Vector2(b.X, b.Z) - a2;
                float t = Mathf.Clamp((p - a2).Dot(ab) / ab.LengthSquared(), 0f, 1f);
                if (p.DistanceTo(a2 + ab * t) < 16f) return false;
            }
        var g = Level.OpenGround;
        if (!g.HasPoint(p)) return false;
        if (Mathf.Max(Mathf.Abs(p.X), Mathf.Abs(p.Y)) < 600f) return false;   // never in the city
        return true;
    }

    void BuildSettlement(string id, int people, Vector3 at, string talkSpot)
    {
        var s = new Settlement { Id = id, People = people, At = at, State = WorldState.Get($"settle.{id}.state") is { Length: > 0 } st ? st : "thriving" };
        bool burned = s.State == "burned", raided = s.State == "raided", rebuilding = s.State == "rebuilding";
        int houses = Mathf.Clamp(people / 5, 2, 10);
        for (int i = 0; i < houses; i++)
        {
            float a = i * Mathf.Tau / houses, r = 22f + i % 2 * 10f;
            var hAt = at + Level.GlobalBasis * new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            var h = Block($"House_{id}_{i}", hAt, new Vector3(8f, burned ? 2f : 6f, 7f), burned ? BurnMat : HouseMat, true);
            s.Houses.Add(h);
            if (!burned) Remiris.Art.ProxyCity.Building(h, "timber", null, i);   // v9 art swap (DRAFT)
            if (!burned && Block($"Roof_{id}_{i}", hAt + Vector3.Up * 6f, new Vector3(9f, 1f, 8f), rebuilding && i % 2 == 0 ? ScaffoldMat : RoofMat, false) is { } roof
                && !(rebuilding && i % 2 == 0)) Remiris.Art.ProxyCity.RoofBlock(roof, "thatch");
            if (raided && i % 3 == 0) { var f = new OmniLight3D { Name = $"Fire_{id}_{i}", LightColor = new Color("#FF7A30"), OmniRange = 18f, LightEnergy = 3f }; AddChild(f); f.GlobalPosition = hAt + Vector3.Up * 7f; f.AddToGroup(Remiris.AI.StealthWorld.LightGroup); }
        }
        if (s.State is "safe" or "growing") Block($"Bonfire_{id}", at, new Vector3(2f, 1f, 2f), Mat("#FFB060", 1.5f), false);
        if (s.State == "growing") Block($"TraderStall_{id}", at + Level.GlobalBasis * new Vector3(8f, 0f, 0), new Vector3(4f, 2.4f, 2f), Mat("#8E3A2E"), true);
        string talk = "rd_settle_" + (s.State is "safe" or "growing" ? "freed" : s.State == "watched" ? "thriving" : s.State);
        s.Talk = AddSpot($"{id}_talk", talk, at + Level.GlobalBasis * new Vector3(0, 0, 6f), "");
        Sign(Level.Data.AllRooms.FirstOrDefault(r => r.Objects.Any(o => o.Id == id))?.Name ?? id, at + Vector3.Up * 40f, 0.8f);
        Settlements.Add(s);
    }

    void BuildCamp(string party, Vector3 at)
    {
        var c = new Camp { Party = party, At = at, Wiped = WorldState.Get($"raid.{party}") == "wiped" };
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.Tau / 16f;
            if (i == 4) continue;   // the gate
            var stake = Block($"Stockade_{party}_{i}", at + Level.GlobalBasis * new Vector3(Mathf.Cos(a) * 26f, 2.5f, Mathf.Sin(a) * 26f), new Vector3(10.5f, 5f, 1f), c.Wiped ? BurnMat : StockadeMat, true);
            stake.Rotation = new Vector3(0, Level.GlobalRotation.Y - a + Mathf.Pi * 0.5f, 0);
            if (!c.Wiped) Remiris.Art.ProxyCity.Row(stake, stake.Size, "OW_stockade_wall", new Vector3(3f, 2.35f, 0.38f), stake);   // v9 art swap (DRAFT)
        }
        if (!c.Wiped)
        {
            for (int i = 0; i < 4; i++)
            {
                var tent = Block($"Tent_{party}_{i}", at + Level.GlobalBasis * new Vector3(-10f + i * 7f, 1.5f, -8f), new Vector3(5f, 3f, 5f), TentMat, true);
                Remiris.Art.ProxyCity.Fit(tent, tent.Size, "OW_tent_raider", new Vector3(4f, 2f, 4f), tent);   // v9 art swap (DRAFT)
            }
            c.Talk = AddSpot($"{party}_leader", $"rd_{party}_pre", at + Level.GlobalBasis * new Vector3(0, 0, 4f), "");
        }
        Camps.Add(c);
    }

    Spot AddSpot(string id, string talk, Vector3 at, string need)
    {
        var s = new Spot { Id = id, Talk = talk, Need = need, At = at };
        s.Body = Block("Speaker_" + id, at, new Vector3(0.6f, 1.8f, 0.6f), Mat("#C8A070", 0.2f), false);
        Talker(s.Body, "leader", "", id);
        Spots.Add(s);
        return s;
    }

    // ------------------------------------------------------------------ the edge storm
    void BuildEdge()
    {
        var g = Level.OpenGround;
        float H = EdgeStorm.Half;
        const bool diag = true;
        foreach (var side in new[] { 'N', 'S', 'E', 'W' })
        {
            // one segment per run along the side, cut where a gap opens, clipped to the ground
            float lo = side is 'N' or 'S' ? g.Position.X : g.Position.Y, hi = side is 'N' or 'S' ? g.End.X : g.End.Y;
            float edge = side switch { 'N' => -H, 'S' => H, 'E' => H, _ => -H };
            bool inGround = side switch { 'N' => g.Position.Y <= -H + 200f, 'S' => g.End.Y >= H - 200f, 'E' => g.End.X >= H - 200f, _ => g.Position.X <= -H + 200f };
            if (!inGround) continue;
            float sign = side is 'N' or 'W' ? -1f : 1f;
            var cuts = new List<(float a, float b, EdgeStorm.Gap gap)>();
            float from = Mathf.Max(lo, -H - 2000f), to = Mathf.Min(hi, H + 2000f);
            if (diag && side is 'E' or 'S') to = Mathf.Min(to, EdgeStorm.DiagSum - H);   // the drawn map cuts the SE corner
            foreach (var gp in EdgeStorm.Gaps.Where(x => x.Side == side).OrderBy(x => x.From))
            {
                if (gp.From > from) cuts.Add((from, gp.From, null));
                cuts.Add((gp.From, gp.To, gp));
                from = gp.To;
            }
            if (to > from) cuts.Add((from, to, null));
            foreach (var (a, b, gp) in cuts)
            {
                if (b - a < 1f) continue;
                void Band(string n, float d0, float d1, Material m, float ht)
                {
                    float mid = (a + b) * 0.5f, d = edge + sign * (d0 + d1) * 0.5f, len = b - a, w = d1 - d0;
                    var at = side is 'N' or 'S' ? W(mid, d, ht * 0.5f) : W(d, mid, ht * 0.5f);
                    var size = side is 'N' or 'S' ? new Vector3(len, ht, w) : new Vector3(w, ht, len);
                    StormWalls.Add(Block($"Storm_{side}_{n}_{(int)a}", at, size, m, false));
                }
                float shift = gp != null && !gp.Thin && gp.Id != "graveyard_gap" ? gp.Extra : 0f;
                if (gp is { Thin: true })
                {
                    Band("hem", 0f, EdgeStorm.HemTo, HemMat, 60f);
                    Band("hem_far", gp.Extra, gp.Extra + EdgeStorm.HemTo, HemMat, 60f);
                    Band("wall_far", gp.Extra + EdgeStorm.HemTo, gp.Extra + EdgeStorm.WallTo, WallMat, 200f);
                    continue;
                }
                Band("rotting", EdgeStorm.RottingFrom + shift, shift, RottingMat, 4f);
                Band("hem", shift, shift + EdgeStorm.HemTo, HemMat, 60f);
                Band("wall", shift + EdgeStorm.HemTo, shift + EdgeStorm.WallTo, WallMat, 200f);
            }
        }
        if (diag) BuildDiagonal();
        Storm = new EdgeStorm { Name = "EdgeStorm", Player = Level.Player, Feet = () => PlayerAt.X > 9e5f ? null : Level.ToLocal(PlayerAt), Say = t => { if (t.Length > 0) Say(t); }, PutBack = p => Put(Level.ToGlobal(p)) };
        AddChild(Storm);
    }

    /// <summary>The SE corner's diagonal edge (x + z = DiagSum), with the warren gap's thin storm.</summary>
    void BuildDiagonal()
    {
        float H = EdgeStorm.Half, uMax = (H - (EdgeStorm.DiagSum - H)) / Mathf.Sqrt(2f);
        var n = new Vector2(1f, 1f).Normalized(); var t = new Vector2(1f, -1f).Normalized();
        var foot = n * (EdgeStorm.DiagSum / Mathf.Sqrt(2f));
        var gap = EdgeStorm.Gaps.First(g => g.Side == 'D');
        void Band(string name, float u0, float u1, float d0, float d1, Material m, float ht)
        {
            var mid = foot + t * ((u0 + u1) * 0.5f) + n * ((d0 + d1) * 0.5f);
            var b = Block($"Storm_D_{name}_{(int)u0}", W(mid.X, mid.Y, ht * 0.5f), new Vector3(u1 - u0, ht, d1 - d0), m, false);
            b.Rotation = new Vector3(0, Level.GlobalRotation.Y + Mathf.Atan2(-t.Y, t.X), 0);
            StormWalls.Add(b);
        }
        foreach (var (u0, u1) in new[] { (-uMax, gap.From), (gap.To, uMax) })
        {
            Band("rotting", u0, u1, EdgeStorm.RottingFrom, 0f, RottingMat, 4f);
            Band("hem", u0, u1, 0f, EdgeStorm.HemTo, HemMat, 60f);
            Band("wall", u0, u1, EdgeStorm.HemTo, EdgeStorm.WallTo, WallMat, 200f);
        }
        Band("hem", gap.From, gap.To, 0f, EdgeStorm.HemTo, HemMat, 60f);
        Band("hem_far", gap.From, gap.To, gap.Extra, gap.Extra + EdgeStorm.HemTo, HemMat, 60f);
        Band("wall_far", gap.From, gap.To, gap.Extra + EdgeStorm.HemTo, gap.Extra + EdgeStorm.WallTo, WallMat, 200f);
    }

    void Sign(string text, Vector3 world, float size = 1f)
    {
        var l = new Label3D { Name = "Sign_" + string.Concat(text.Where(char.IsLetterOrDigit)), Text = text, FontSize = 96, PixelSize = 0.25f * size, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = new Color(1, 1, 1, 0.85f) };
        AddChild(l);
        l.GlobalPosition = world;
        // v10 art (12/04): with the art set on, the giant floating names go; the map and the region banner carry them.
        // The greybox build keeps them as a block-out aid.
        // v10 polish (12/09): the floating names are a dev aid only (--dev), never in a player's game.
        l.Visible = !Remiris.Art.ProxyArt.On && Remiris.Core.DevFlag.On;
    }
}
