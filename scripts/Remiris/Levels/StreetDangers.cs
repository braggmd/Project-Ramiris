using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>Oriid's card 12/29, "Open streets, real danger" [DRAFT - Claude]: the whole city can be walked from Chapter 1 and
/// nothing unseen turns the player back. What holds them is in the street and can be beaten, dodged or climbed:
///   Packs (data/world/street_dangers.json "packs"): raiders, Cult cells and thralls walking a round off the high streets,
///     by day or by night. They hunt by sight and hearing (sneaking past works), leave once the player is far, and stay
///     beaten for <see cref="Constants.StreetPackDays"/> days.
///   The watch ("watch", tag <see cref="GuardTag"/>): the districts named in "guarded" are shut to a nobody until the story
///     gives them business there (Campaign.PlaceOpen). Guards who see a trespasser come after them; one they bring down is
///     walked back out and fined, not killed. With business there they stand aside. Struck, they fight back anywhere.
///   Locks: the barred gate at the Citadel road's foot. A guard knocked down there drops the key.
///   The five wall gates: a dropped portcullis with two guards until the land opens. No key; it lifts from the outside for
///     anyone who got over the wall.
/// Everyone steps back while a story talk or fight is on. Lives in the world level (hidden and still with it).</summary>
public partial class StreetDangers : Node3D
{
    public const string GuardTag = "city_guard", DataPath = "res://data/world/street_dangers.json";
    public static StreetDangers Instance { get; private set; }
    /// <summary>Ground other builders own (centre from the plaza's middle, radius): no pack or round stands or walks there.</summary>
    public static readonly List<(Vector3 At, float R)> KeepOut = new();

    readonly List<(Vector3 At, float R)> _kept = new();   // the data file's own

    public sealed class Post
    {
        public string Id = "", District = "", When = "always", GoneWith = "";   // GoneWith: a flag after which nobody stands here any more
        public bool Watch, Mouth, Placed, Shut;   // Shut: no open ground found, nobody comes
        public string[] Foes = Array.Empty<string>();
        public float Turn, Dist, Walk, Angry;
        public Vector3 At;
        public float Yaw;
        public List<Vector3> Loop = new();
        public readonly List<EnemyAI> Live = new();
        public int Beaten = -99;
        public bool Out => Live.Any(Up);
    }
    public sealed class Gate { public string Id = ""; public Vector3 At, Out; public Node3D Bars; public CollisionShape3D Shape; public float Width, Height, Drop; public bool Locked = true; }

    public readonly List<Post> Posts = new();
    public readonly List<Gate> Gates = new();
    public readonly HashSet<string> Guarded = new();
    static HashSet<string> _guardedIds;
    /// <summary>Is this one of the districts the watch keeps (also asked before the streets stand)?</summary>
    public static bool IsGuarded(string district)
    {
        if (_guardedIds == null)
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(DataPath));
            _guardedIds = doc.RootElement.GetProperty("guarded").EnumerateArray().Select(g => g.GetString()).ToHashSet();
        }
        return _guardedIds.Contains(district);
    }
    public PlayerController P;
    public RegionKit Kit;
    public Func<bool> Busy = () => false;
    /// <summary>Makes a foe whose blows land on the player (def, tag, feet, yaw, round).</summary>
    public Func<string, string, Vector3, float, List<Vector3>, EnemyAI> SpawnFoe;
    public Func<bool> Night = () => CityClock.Part is DayPart.Dusk or DayPart.Night;
    public Func<int> Today = () => CityClock.Hour < 5f ? CityClock.Day - 1 : CityClock.Day;
    public int TakenIn { get; private set; }
    public int Warned { get; private set; }
    public string LastTaken { get; private set; } = "";

    float _calm, _warnT, _seenT, _lockT, _age;
    bool _taking;
    Func<float, Node, bool> _guardWas;

    static bool Up(EnemyAI e) => IsInstanceValid(e) && !e.IsQueuedForDeletion() && !e.Health.IsDead;
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    public static bool IsGuard(EnemyAI e) => e != null && (e.Tag ?? "").Contains(GuardTag);

    public static StreetDangers Attach(RegionKit k, PlayerController p, Func<string, string, Vector3, float, List<Vector3>, EnemyAI> spawn, Func<bool> busy)
    {
        if (Instance != null && IsInstanceValid(Instance)) Instance.QueueFree();
        var s = new StreetDangers { Name = "StreetDangers", Kit = k, P = p, SpawnFoe = spawn, Busy = busy ?? (() => false) };
        k.Level.AddChild(s);
        s.Read();
        s.WallGates();
        s.CitadelGate();
        s.HookTakeIn();
        NightWatch.Attach(s);   // 12/30: the patrols after the curfew bell
        return s;
    }

    public override void _EnterTree() => Instance = this;
    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
        if (P != null && IsInstanceValid(P) && P.Health != null && _guardWas != null) P.Health.LethalGuard = _guardWas;
        foreach (var e in Posts.SelectMany(p => p.Live)) if (IsInstanceValid(e)) e.QueueFree();
    }

    // ------------------------------------------------------------------ the data
    void Read()
    {
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(DataPath));
        var root = doc.RootElement;
        foreach (var g in root.GetProperty("guarded").EnumerateArray()) Guarded.Add(g.GetString());
        foreach (var k in root.GetProperty("keepOut").EnumerateArray()) _kept.Add((new Vector3(k.GetProperty("x").GetSingle(), 0f, k.GetProperty("z").GetSingle()), k.GetProperty("radius").GetSingle()));
        static float N(JsonElement e, string k) => e.TryGetProperty(k, out var v) ? v.GetSingle() : 0f;
        foreach (var (key, watch) in new[] { ("packs", false), ("watch", true) })
            foreach (var e in root.GetProperty(key).EnumerateArray())
            {
                var p = new Post
                {
                    Id = e.GetProperty("id").GetString(),
                    District = e.GetProperty("district").GetString(),
                    Watch = watch,
                    Mouth = e.TryGetProperty("at", out var at) && at.GetString() == "mouth",
                    When = e.TryGetProperty("when", out var w) ? w.GetString() : "always",
                    GoneWith = e.TryGetProperty("goneWith", out var gw) ? gw.GetString() : "",
                    Turn = e.TryGetProperty("angle", out _) ? N(e, "angle") : N(e, "toRing"),
                    Dist = N(e, "dist"),
                    Walk = N(e, "walk"),
                    Foes = watch ? Enumerable.Repeat("cultist:" + GuardTag, (int)N(e, "guards")).ToArray() : e.GetProperty("foes").EnumerateArray().Select(f => f.GetString()).ToArray(),
                };
                p.Beaten = WorldState.GetInt(BeatenKey(p.Id), -99);
                Posts.Add(p);
            }
    }
    static string BeatenKey(string id) => $"street.{id}.beaten";

    // ------------------------------------------------------------------ places
    Vector3 C => Kit.CityCentre;
    Vector3 Centre(string d) => Kit.CityDistricts[d];

    /// <summary>Where someone walked out of a guarded district is set down, and where a district is come back to after a
    /// defeat in it: on its street, outside.</summary>
    public Vector3 MouthOf(string district)
    {
        if (district == "citadel_spine" && Kit.CitadelRoadTop != Vector3.Zero) return Kit.CitadelRoadFoot - Kit.CitadelRoadOnward * Constants.StreetMouthOut;
        var c = Centre(district) with { Y = C.Y };
        if (Kit.HeartStreetPaths.TryGetValue(district, out var path) && path.Count > 1)
        {
            var back = ((path[^2] - path[^1]) with { Y = 0f }).Normalized();
            return (path[^1] with { Y = C.Y }) + back * Constants.StreetMouthOut * 2f;
        }
        return c + ((C - c) with { Y = 0f }).Normalized() * Mathf.Min(Constants.WorldDistrictRadius, Flat(C - c) - Constants.WorldHeartClear);
    }

    /// <summary>The guarded district, shut to the player, that a point stands in, or "". The Citadel's is its hill.</summary>
    public string TrespassAt(Vector3 p)
    {
        foreach (var d in Guarded)
        {
            if (Campaign.PlaceOpen(d)) continue;
            var c = Centre(d);
            if (d == "citadel_spine" ? Flat(p - c) < Constants.WorldCitadelHillRadius + 14f && p.Y > C.Y + Constants.StreetHillTrespass : Flat(p - c) < Constants.StreetGuardedRadius) return d;
        }
        return "";
    }

    void Place(Post p)
    {
        p.Placed = true;
        var c = Centre(p.District);
        Vector3 want;
        if (p.Mouth)
        {   // at the street's end (the Citadel's: before its road's gate), across the way in
            var m = MouthOf(p.District);
            var inward = (p.District == "citadel_spine" ? Kit.CitadelRoadOnward : (c - m) with { Y = 0f }).Normalized();
            p.At = m + inward * (p.District == "citadel_spine" ? Constants.StreetMouthOut - 3f : Constants.StreetMouthOut * 2f - 2f);
            p.Yaw = Mathf.Atan2(inward.X, inward.Z);   // facing back down the street
            p.At = Campaign.GroundUnder(p.At + Vector3.Up * 2f, 6f);
            return;
        }
        Vector3 dir;
        if (p.District == "lumen_ring") { float a = Mathf.DegToRad(p.Turn); dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); }
        else dir = ((C - c) with { Y = 0f }).Normalized().Rotated(Vector3.Up, Mathf.DegToRad(p.Turn));
        want = c + dir * p.Dist;
        if (Open(want, p) is not { } at) { p.Shut = true; GD.PushWarning($"[streets] no open ground for {p.Id}"); return; }
        p.At = at; p.Yaw = Mathf.Atan2(-dir.X, -dir.Z);
        p.Loop = Round(at, p);
    }

    /// <summary>The round: corners about the spot that stand open and can be walked to in a straight line from the one before.</summary>
    List<Vector3> Round(Vector3 at, Post p)
    {
        var loop = new List<Vector3> { at };
        for (int i = 0; i < 6 && p.Walk > 0f; i++)
        {
            float a = i * Mathf.Tau / 6f;
            var q = Campaign.GroundUnder(at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * p.Walk + Vector3.Up * 2f, 6f);
            if (Clear(q, 0.9f, at.Y) && !Kept(q, p) && LineClear(loop[^1], q) && LineClear(q, at)) loop.Add(q);
        }
        return loop;
    }

    bool Clear(Vector3 feet, float r, float floor) => Mathf.Abs(feet.Y - floor) < 1.2f && !Campaign.StreetBlocked(feet, r);
    bool LineClear(Vector3 a, Vector3 b)
    {
        var q = PhysicsRayQueryParameters3D.Create(a + Vector3.Up * 0.8f, b + Vector3.Up * 0.8f);
        if (P != null) q.Exclude = new Godot.Collections.Array<Rid> { P.GetRid() };
        return GetWorld3D().DirectSpaceState.IntersectRay(q).Count == 0;
    }

    /// <summary>Ground a pack keeps off: another builder's, the plaza and its roads, the high streets, where story talks are met.</summary>
    bool Kept(Vector3 at, Post p)
    {
        if (KeepOut.Concat(_kept).Any(k => Flat(at - C - k.At) < k.R + Constants.StreetKeepOutGap)) return true;
        if (p.Watch) return false;
        if (WorldHome.HeartBlocked(at - C, 3f)) return true;
        foreach (var path in Kit.HeartStreetPaths.Values)
            for (int i = 0; i + 1 < path.Count; i++)
                if (Flat(at - Geometry3D.GetClosestPointToSegment(at with { Y = path[i].Y }, path[i], path[i + 1])) < Constants.WorldStreetHalf + 5f) return true;
        return Campaign.PlaceGates.ContainsKey(p.District) && p.District != "lumen_ring" && Campaign.WorldSpot(p.District) is { } spot && Flat(at - spot) < Constants.StreetStoryClear;
    }

    /// <summary>The nearest patch of street to a point with room to stand (never inside a house).</summary>
    public Vector3 StandingRoom(Vector3 want)
    {
        for (float r = 0f; r <= Constants.StreetSpotSearch; r += 3f)
            for (int i = 0; i < (r == 0f ? 1 : 10); i++)
            {
                float a = i * Mathf.Tau / 10f;
                var at = Campaign.GroundUnder(new Vector3(want.X + Mathf.Cos(a) * r, C.Y + 2f, want.Z + Mathf.Sin(a) * r), 6f);
                if (Clear(at, 0.9f, C.Y)) return at;
            }
        return want with { Y = C.Y };
    }

    Vector3? Open(Vector3 want, Post p)
    {
        for (float r = 0f; r <= Constants.StreetSpotSearch; r += 5f)
            for (int i = 0; i < (r == 0f ? 1 : 12); i++)
            {
                float a = i * Mathf.Tau / 12f;
                var at = Campaign.GroundUnder(want + new Vector3(Mathf.Cos(a) * r, 2f, Mathf.Sin(a) * r), 6f);
                if (Clear(at, 1.6f, want.Y) && !Kept(at, p) && Enumerable.Range(0, 6).All(k => Clear(at + new Vector3(Mathf.Cos(k * Mathf.Tau / 6f), 0f, Mathf.Sin(k * Mathf.Tau / 6f)) * 3f, 0.6f, want.Y))
                    && (p.Walk <= 0f || Round(at, p).Count >= 3)) return at;
            }
        return null;
    }

    // ------------------------------------------------------------------ gates and locks
    static StandardMaterial3D _iron;
    Gate Bars(string id, Vector3 at, float yaw, float width, float height, Vector3 outward)
    {
        _iron ??= new StandardMaterial3D { AlbedoColor = new Color("#3B3D42"), Metallic = 0.7f, Roughness = 0.5f };
        var root = new Node3D { Name = "Gate_" + id };
        AddChild(root);
        root.GlobalPosition = at; root.GlobalRotation = new Vector3(0f, yaw, 0f);
        var bars = new Node3D { Name = "Bars" };
        root.AddChild(bars);
        int up = Mathf.RoundToInt(width / 0.9f), across = Mathf.Max(2, Mathf.RoundToInt(height / 2.4f));
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new BoxMesh { Size = Vector3.One, Material = _iron }, InstanceCount = up + 1 + across };
        for (int i = 0; i <= up; i++) mm.SetInstanceTransform(i, new Transform3D(Basis.FromScale(new Vector3(0.16f, height, 0.16f)), new Vector3(-width * 0.5f + width * i / up, height * 0.5f, 0f)));
        for (int i = 0; i < across; i++) mm.SetInstanceTransform(up + 1 + i, new Transform3D(Basis.FromScale(new Vector3(width, 0.22f, 0.24f)), new Vector3(0f, height * (i + 0.5f) / across, 0f)));
        bars.AddChild(new MultiMeshInstance3D { Name = "Iron", Multimesh = mm });
        var body = new StaticBody3D { Name = "GateBody" };
        root.AddChild(body);
        var shape = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(width, height, 0.6f) }, Position = Vector3.Up * height * 0.5f };
        body.AddChild(shape);
        var g = new Gate { Id = id, At = at, Out = outward.Normalized(), Bars = bars, Shape = shape, Width = width, Height = height };
        Gates.Add(g);
        return g;
    }

    void WallGates()
    {
        foreach (var (id, at) in Kit.Gates)
        {
            var outward = ((at - C) with { Y = 0f }).Normalized();
            Bars("wall_" + id, at with { Y = C.Y }, Mathf.Atan2(outward.X, outward.Z), 30f, 12f, outward);
            var post = new Post { Id = "wall_" + id, District = "", Watch = true, Mouth = true, Placed = true, Foes = Enumerable.Repeat("cultist:" + GuardTag, 2).ToArray(), At = (at with { Y = C.Y }) - outward * 8f, Yaw = Mathf.Atan2(outward.X, outward.Z) };
            Posts.Add(post);
        }
    }

    void CitadelGate()
    {
        if (Kit.CitadelRoadTop == Vector3.Zero) return;
        var up = Kit.CitadelRoadOnward;
        Bars("citadel_road", Kit.CitadelRoadFoot + up * 4f, Mathf.Atan2(up.X, up.Z), Constants.WorldCitadelRoadHalf * 2f + 0.6f, 6f, up);
    }

    public const string FlagKey = "watch.key.";
    /// <summary>Is this gate down now? The wall's until the land opens (it lifts for anyone outside it), the Citadel's until
    /// the player has business up there, its key, or stands on its far side.</summary>
    public bool Down(Gate g)
    {
        if (g.Id == "citadel_road" ? Campaign.PlaceOpen("citadel_spine") || StoryFlags.Has(FlagKey + "citadel_spine") : Campaign.PlaceOpen(Campaign.Land)) return false;
        if (P == null) return true;
        var to = (P.GlobalPosition - g.At) with { Y = 0f };
        float past = to.Dot(g.Out);
        return !(past > (g.Locked ? 0.8f : -1.5f) && to.Length() < Constants.StreetGateOutside);
    }

    void GateTick(float d)
    {
        foreach (var g in Gates)
        {
            g.Locked = Down(g);
            if (g.Shape.Disabled == g.Locked) g.Shape.Disabled = !g.Locked;
            float want = g.Locked ? 0f : g.Height + 0.3f;   // an open gate sinks into its slot
            if (Mathf.IsEqualApprox(g.Drop, want)) continue;
            g.Drop = Mathf.MoveToward(g.Drop, want, d * g.Height);
            g.Bars.Position = Vector3.Down * g.Drop;
            g.Bars.Visible = g.Drop < g.Height;
        }
        _lockT -= d;
        var near = Gates.FirstOrDefault(g => g.Locked && Flat(P.GlobalPosition - g.At) < g.Width * 0.5f + 3f && Mathf.Abs(((P.GlobalPosition - g.At) with { Y = 0f }).Dot(g.Out)) < 5f);
        if (near == null || _lockT > 0f) return;
        _lockT = 20f;
        P.Post(near.Id == "citadel_road" ? StoryDraft.WatchCitadelLocked : StoryDraft.WatchWallShut);
    }

    // ------------------------------------------------------------------ the tick
    public override void _PhysicsProcess(double delta) => Tick((float)delta);

    public void Tick(float d)
    {
        if (P == null || !IsInstanceValid(P) || Kit == null || !IsInstanceValid(Kit)) return;
        _age += d;
        GateTick(d);
        if (P.ChildMode) { foreach (var p in Posts) Free(p); return; }
        if (_age < 0.3f) return;   // the world's bodies are in the physics space first
        if (Posts.FirstOrDefault(p => !p.Placed) is { } next) Place(next);   // one a tick
        bool busy = Busy(), night = Night();
        _calm = busy ? Constants.StreetCalmSeconds : Mathf.Max(0f, _calm - d);
        _warnT -= d; _seenT -= d;
        var me = P.GlobalPosition;
        string trespass = TrespassAt(me);
        if (Law.Current == null && LawDriver.Heat > 0f && !Posts.Any(p => p.Watch && p.Live.Any(e => Up(e) && e.Sense.Sees))) LawDriver.Unseen(d);   // before the Ring's law stands, nobody else lets a warrant cool
        foreach (var p in Posts)
        {
            if (!p.Placed || p.Shut) continue;
            float far = Flat(me - p.At);
            p.Live.RemoveAll(e => !IsInstanceValid(e));
            if (p.Live.Count > 0 && p.Live.All(e => e.Health.IsDead))
            {
                p.Beaten = Today(); WorldState.Set(BeatenKey(p.Id), p.Beaten);
                p.Live.Clear();
                continue;
            }
            if (p.GoneWith != "" && StoryFlags.Has(p.GoneWith) && !p.Live.Any(Hunting)) { Free(p); continue; }   // 12/30: robbed or beaten for good
            bool here = (p.When == "always" || p.When == "night" == night) && (p.Watch || !CityWorks.PackGone(p.District, p.Id) && (p.When != "night" || NightRules.PackOut(p.Id, Today())));   // 12/30: packs leave a district that is lived in again
            if (far > Constants.StreetForget || (busy && !p.Watch) || (!here && far > 40f && !p.Live.Any(Hunting))) { Free(p); continue; }
            if (p.Live.Count == 0 && here && !busy && _calm <= 0f && Today() - p.Beaten >= Constants.StreetPackDays + (p.Watch ? 0 : DistrictPosts.BeatDays(p.District)) && far < Constants.StreetWake && far > Constants.StreetPopIn) StepOut(p);
            if (p.Watch) WatchTick(p, d, busy, trespass, far);
        }
    }

    static bool Hunting(EnemyAI e) => Up(e) && e.State is not (AiState.Idle or AiState.Patrol or AiState.GiveUp);

    void WatchTick(Post p, float d, bool busy, string trespass, float far)
    {
        p.Angry = busy ? 0f : Mathf.Max(0f, p.Angry - d);
        bool after = !busy && !_taking && (p.Angry > 0f || (trespass != "" && trespass == p.District) || LawDriver.Wanted >= 2);
        foreach (var e in p.Live)
        {
            if (!Up(e)) continue;
            if (e.Blind && after) { e.Blind = false; if (p.Angry > 0f) { e.Sense.Awareness = 1f; e.Sense.LastKnown = P.GlobalPosition; e.Sense.HasLastKnown = true; } }
            else if (!e.Blind && !after) { e.Blind = true; e.Enter(AiState.GiveUp); }
            if (after && _seenT <= 0f && e.State == AiState.Chase) { _seenT = 30f; P.Post(p.Angry > 0f ? StoryDraft.WatchStruck : StoryDraft.WatchSeen); }
        }
        if (!busy && p.Mouth && p.District != "" && trespass == "" && !Campaign.PlaceOpen(p.District) && far < Constants.StreetWarnReach && p.Out && _warnT <= 0f)
        {
            _warnT = 45f; Warned++;
            P.Post(StoryDraft.WatchWarn.Replace("{place}", Campaign.PlaceName(p.District)));
        }
    }

    void Free(Post p)
    {
        foreach (var e in p.Live) if (IsInstanceValid(e)) e.QueueFree();
        p.Live.Clear();
        p.Angry = 0f;
    }

    void StepOut(Post p)
    {
        // 12/30: a district on edge puts one more on the watch
        var foes = p.Watch && Deeds.OnEdge(p.District) ? p.Foes.Append(p.Foes[^1]).ToArray() : p.Foes;
        for (int i = 0; i < foes.Length; i++)
        {
            var f = foes[i].Split(':');
            Vector3 at;
            if (p.Mouth) at = p.At + new Vector3(Mathf.Cos(p.Yaw), 0f, -Mathf.Sin(p.Yaw)) * (i - (foes.Length - 1) * 0.5f) * (p.District == "" ? 9f : 2.6f);
            else { float a = Mathf.Tau * i / foes.Length; at = p.At + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (foes.Length > 1 ? 1.8f : 0f); }
            // a round walked together: each a pace off the one before
            var off = foes.Length > 1 ? new Vector3(Mathf.Cos(i * 2.4f), 0f, Mathf.Sin(i * 2.4f)) * 0.8f : Vector3.Zero;
            var loop = p.Loop.Count > 2 ? p.Loop.Select(q => q + off).ToList() : new List<Vector3> { at };
            var e = SpawnFoe?.Invoke(f[0], f.Length > 1 ? f[1] : "street", at, p.Yaw + (p.Mouth ? 0f : i), loop);
            if (e == null) continue;
            e.SetMeta("kind", f.Length > 1 ? f[1] : f[0]);
            p.Live.Add(e);
            if (p.Watch) MakeGuard(e, p);
            else if (f.Length > 1 && f[1] == "raider_lead") Tough(e, Constants.StreetLeadHealth);
        }
        if (p.Live.FirstOrDefault(e => e.Kind == EnemyAI.ThrallKind.Warden) is { } lead)
            foreach (var e in p.Live) if (e != lead && e.Kind is EnemyAI.ThrallKind.PackHunter or EnemyAI.ThrallKind.Hulk) Morale.Link(e, lead);
    }

    /// <summary>An elite of the streets: it duels (posture bar, no reel on every blow), it takes more, and it never waits its turn.</summary>
    public static void Tough(EnemyAI e, float health)
    {
        e.BossSpeed = Constants.StreetLeadSpeed; e.BlowScale = Constants.StreetLeadBlow;
        e.PostureOverride = true; e.DuelsAsElite = true;
        e.PoiseOverride = Constants.StreetLeadPoise; e.PostureTakenMult = Constants.StreetLeadPostureTaken;   // 12/30: a light string no longer holds it in its windup
        e.TakesTurns = false;
        e.Health.MaxHealth *= health;
        e.Health.Heal(e.Health.MaxHealth);
    }

    internal void MakeGuard(EnemyAI e, Post p)
    {
        e.Blind = true;
        Tough(e, Constants.StreetGuardHealth);
        e.Health.OnDamaged += (amt, src) =>
        {
            if (amt <= 0f || src is EnemyAI || src == null || !IsInstanceValid(this)) return;
            if (p.Angry <= 0f) LawDriver.Report("assault", p.District == "" ? "outskirts" : p.District, CityClock.Day, guardSaw: true);
            p.Angry = Constants.StreetGuardAnger;   // 12/30: a night patrol is a post of its own (NightWatch)
            foreach (var q in Posts) if (q.Watch && q.District == p.District && Flat(q.At - p.At) < 60f) q.Angry = Constants.StreetGuardAnger;
        };
        e.Health.OnDeath += src =>
        {
            if (IsInstanceValid(this) && PropertyLaw.ByPlayer(src))   // 12/30: dawn gives a guard back, and one who saw the player remembers (Oriid's rule); a colleague still standing tells at once
                Deeds.Note("guard_down", p.District, p.Live.Any(o => o != e && Up(o)) ? Deeds.Know.Known : Deeds.Know.Wakes);
            if (!IsInstanceValid(this) || p.Id != "citadel_post" || StoryFlags.Has(FlagKey + "citadel_spine")) return;
            StoryFlags.Set(FlagKey + "citadel_spine");
            P?.Post(StoryDraft.WatchKey);
        };
    }

    // ------------------------------------------------------------------ taken in
    /// <summary>A guard's killing blow takes the player in instead: they come round outside, fined.</summary>
    void HookTakeIn()
    {
        if (P?.Health == null) return;
        _guardWas = P.Health.LethalGuard ?? ((_, _) => false);
        P.Health.LethalGuard = (amt, src) =>
        {
            if (_taking) return true;
            if (!IsInstanceValid(this) || src is not EnemyAI e || !IsGuard(e)) return _guardWas(amt, src);
            _taking = true;
            var post = Posts.Concat(NightWatch.Posts).FirstOrDefault(p => p.Live.Contains(e));
            Callable.From(() => TakeIn(post)).CallDeferred();
            return true;
        };
    }

    public void TakeIn(Post post)
    {
        TakenIn++; LastTaken = post?.District ?? "";
        LawDriver.Report("trespass", LastTaken, CityClock.Day, guardSaw: true);
        string said = LawDriver.Caught("The watch");
        Deeds.Note("taken_in", LastTaken, Deeds.Know.Known); Deeds.Amends(LastTaken);
        Purse.PayFines(all: false);
        foreach (var p in Posts.Where(p => p.Watch).Concat(NightWatch.Posts)) { p.Angry = 0f; foreach (var e in p.Live) if (Up(e)) { e.Blind = true; e.ResetToLoop(); } }
        var outAt = post == null ? P.GlobalPosition : post.District == "" ? post.At + (C - post.At).Normalized() * 20f : post.District == "lumen_ring" ? C + Vector3.Back * Constants.WorldRingSpotIn : MouthOf(post.District) + (C - MouthOf(post.District)).Normalized() * Constants.StreetWarnReach;
        P.TeleportTo(StandingRoom(outAt) + Vector3.Up * 0.1f, P.Rotation.Y);
        P.Velocity = Vector3.Zero;
        float cost = CityWorks.Mult("death_cost");   // 12/30: the works that make a fall in the city cost less: an hour and half your health, less their share
        P.Health.Heal(P.Health.MaxHealth * (1f - Constants.TakenInHealth * cost));
        CityClock.Advance(Mathf.RoundToInt(Constants.TakenInMinutes * cost));
        P.Post(said.Length > 0 ? StoryDraft.WatchTaken + " " + said + "." : StoryDraft.WatchTaken);
        _taking = false;
    }
}
