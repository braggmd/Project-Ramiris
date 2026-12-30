using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>[DRAFT - Claude] Design audit 12/16, blocker 1 (Oriid's card: "move the story into the open-world level now, one
/// district at a time"). The campaign's world: the `world` level stands round the Lumen Ring plaza (Levels/WorldHome.cs)
/// from the first chapter on.
///
/// Oriid's card 12/29, "Open streets, real danger", replaced the districts that turned the player back: the whole city can
/// be walked from Chapter 1, and guards, locks and street packs hold the player (Levels/StreetDangers.cs). The story
/// flags world.open.&lt;id&gt; stayed, with a new meaning: the player has business there. For a guarded district (Crown
/// Terraces, Citadel Spine) the watch stands aside; for "land" (outside the wall) the wall's gates open. They are set the first time a quest set there is under way or done (for the guarded
/// districts and the land, a main story quest); the city's middle with
/// Act 2; the land with the first main quest out there; all of it from Chapter 3.
///
/// A quest talk set in a district is met at that district's edge on the side facing the Ring (the speaker waits there
/// under the place marker), not at a plaza gate.</summary>
public partial class Campaign
{
    public const string FlagPlaceOpen = "world.open.";
    /// <summary>The land past the city wall, as one place.</summary>
    public const string Land = "land";
    /// <summary>The city districts in the order the story reaches them (the Ring first).</summary>
    public static readonly string[] WorldDistrictOrder = { "lumen_ring", "warrenrow", "citadel_spine", "inkward", "veinworks", "civic_heart", "parkside", "dustveil", "crown_terraces" };
    static readonly string[] CityMiddle = { "civic_heart", "parkside" };

    /// <summary>Has the player business in a district (the watch lets them by), or are the wall's gates open (<see cref="Land"/>)?</summary>
    public static bool PlaceOpen(string id) => id is "" or "lumen_ring" or "lucendra" || StoryFlags.Has(FlagPlaceOpen + id);

    /// <summary>Places opened this session, in order (tests).</summary>
    public static readonly List<string> OpenedThisRun = new();

    public static void OpenPlace(string id)
    {
        if (PlaceOpen(id)) return;
        StoryFlags.Set(FlagPlaceOpen + id);
        OpenedThisRun.Add(id);
        if (Instance is { } c && IsInstanceValid(c) && c._kid != null && IsInstanceValid(c._kid) && WorldHome.Open)
        {
            if (id == Land) c._kid.Post(StoryDraft.WorldLandOpened);
            else if (StreetDangers.Instance?.Guarded.Contains(id) == true) c._kid.Post(StoryDraft.WorldOpened.Replace("{place}", PlaceName(id)));
        }
    }

    public static string PlaceName(string id)
    {
        if (id == Land) return StoryDraft.WorldLandName;
        foreach (var (d, name, _, _) in RegionKit.DistrictRing) if (d == id) return name.Split(" (")[0];
        return id.Replace('_', ' ');
    }

    static bool IsCityDistrict(string id) => RegionKit.DistrictRing.Any(d => d.id == id);

    /// <summary>Open what the story has reached: every place a quest under way or done is set in, the city's middle from
    /// Act 2, everything from Chapter 3.</summary>
    public static void OpenReached(string chapter)
    {
        int at = System.Array.IndexOf(Order, chapter);
        if (at >= System.Array.IndexOf(Order, "3"))
        {
            foreach (var d in WorldDistrictOrder) OpenPlace(d);
            OpenPlace(Land);
            return;
        }
        if (at >= System.Array.IndexOf(Order, "2.1")) foreach (var d in CityMiddle) OpenPlace(d);
        if (!QuestLog.Loaded) return;
        foreach (var q in QuestLog.All.Values)
        {
            var st = QuestLog.State(q.Id);
            if (st != "active" && st != "done") continue;
            // the watch and the wall's gates answer to the main story only: standings, hunts and street events run quietly from
            // Chapter 1 and used to open the wall and the Crown Terraces within the first hours (12/29)
            // An unfinished main quest can also read as active long before the story gets to it, so only a finished one counts
            // here; WalkToPlace opens the place the moment the story really sends the player there.
            bool story = st == "done" && q.Kind == "main" && !q.Id.StartsWith("q_main_sc_p_");
            if (IsCityDistrict(q.Where)) { if (story || !StreetDangers.IsGuarded(q.Where)) OpenPlace(q.Where); }
            else if (story && q.Where is not ("" or "lucendra")) OpenPlace(Land);
        }
    }

    // ------------------------------------------------------------------ building the world round the plaza
    /// <summary>The campaign starts in the plaza: raise the world round it (once; a chapter jump keeps it).</summary>
    void BuildWorldHome()
    {
        if (!WorldHome.On || Signs() == null || _root == null || _kid == null) return;
        WorldHome.Build(_root, _kid);
        if (WorldHome.Kit is { } k && (StreetDangers.Instance == null || !IsInstanceValid(StreetDangers.Instance)))
        {
                StreetDangers.Attach(k, _kid, StreetFoe, () => Fighting || Talking);
            CityRail.Attach(k, () => Fighting || Talking);   // 12/30: a line up each high street
        }
        RaiseBreakIns();   // 12/29 slice: the guardhouse and the soup hall; 12/30: the jobs
        RaiseDuels();
        // dev: --world-at=X,Z,YAW stands the player there a moment after the start (pictures of the streets round the plaza)
        var arg = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--world-at="));
        var v = arg?["--world-at=".Length..].Split(',').Select(t => float.TryParse(t, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var f) ? f : float.NaN).ToArray();
        if (v is { Length: 3 } && v.All(float.IsFinite))
            GetTree().CreateTimer(2.5).Timeout += () => { if (IsInstanceValid(_kid)) _kid.TeleportTo(GroundAt(_kid.GetWorld3D().DirectSpaceState, new() { _kid.GetRid() }, new Vector3(v[0], 60f, v[1]), 80f) + Vector3.Up * 0.1f, Mathf.DegToRad(v[2])); };
    }

    // ------------------------------------------------------------------ the tick: put the world away, keep a near place to come back to
    float _openT;
    string _backFor = "";

    /// <summary>A foe of the streets: not on the story's enemy list, its blows land like any other's.</summary>
    EnemyAI StreetFoe(string def, string tag, Vector3 at, float yaw, List<Vector3> loop)
    {
        var e = EnemyAI.Spawn(WorldHome.Level, def, at, yaw, loop, tag);
        HookThrallHits(e, def);
        return e;
    }

    /// <summary>Is the world round the plaza here now (open, and the player not up in a pocket place)? Read from the
    /// player's height on the spot: the story goes on in the same frame a labyrinth sets the player back down, before the
    /// next tick (two district fights after labyrinths ran in the plaza because the world still counted as away).</summary>
    bool WorldHere()
    {
        if (!WorldHome.Open || _kid == null || !IsInstanceValid(_kid)) return false;
        WorldHome.SetAway(_kid.GlobalPosition.Y > Constants.WorldAwayHeight);
        return !WorldHome.Away;
    }

    void WorldTick(float d)
    {
        if (!WorldHome.Open || _kid == null || !IsInstanceValid(_kid)) return;
        var p = _kid.GlobalPosition;
        WorldHome.SetAway(p.Y > Constants.WorldAwayHeight);
        if (WorldHome.Away) { _backFor = ""; return; }
        _openT -= d;
        if (_openT > 0f) return;
        _openT = 0.5f;
        OpenReached(Chapter);
        ComeBackNear(p);
    }

    /// <summary>A defeat out in the streets sets the player down at the mouth of the district it happened in (or in the
    /// plaza), not wherever the last labyrinth left the return point.</summary>
    void ComeBackNear(Vector3 p)
    {
        if (Fighting || Talking || _kid.ChildMode || _kid.EnemyPursuing || StreetDangers.Instance is not { } s || !IsInstanceValid(s)) return;
        string d = WorldHome.Kit.CityDistrictOf(p);
        if (d == "" || d == _backFor) return;
        _backFor = d;
        var at = d == "lumen_ring" ? Clear(Center + Vector3.Back * Constants.WorldRingSpotIn) : s.StandingRoom(s.MouthOf(d));
        var to = d == "lumen_ring" ? Center - at : WorldHome.Kit.CityDistricts[d] - at;
        _kid.SetReturnPoint(at + Vector3.Up * 0.05f, Mathf.Atan2(-to.X, -to.Z));
    }

    /// <summary>The first floor under a point of the world, and whether something stands on it (StreetDangers).</summary>
    public static Vector3 GroundUnder(Vector3 from, float depth) => GroundAt(WorldHome.Kit?.GetWorld3D()?.DirectSpaceState, SkipPlayer(), from, depth);
    public static bool StreetBlocked(Vector3 feet, float r) => Blocked(WorldHome.Kit?.GetWorld3D()?.DirectSpaceState, SkipPlayer(), feet, r);
    static Godot.Collections.Array<Rid> SkipPlayer() => WorldHome.Level?.Player is { } pl && IsInstanceValid(pl) ? new() { pl.GetRid() } : new();

    // ------------------------------------------------------------------ story talks at the real place
    /// <summary>Where a quest talk set in <paramref name="where"/> is met in the world: where its high street comes into the
    /// district, else its edge facing the Ring (on its ground), or the city wall toward a place out in the land. Null without the world, or for a place it does
    /// not know.</summary>
    public static Vector3? WorldSpot(string where)
    {
        var k = WorldHome.Kit;
        if (k == null || WorldHome.Away) return null;
        var space = k.GetWorld3D()?.DirectSpaceState;
        var skip = k.Level.Player is { } pl && IsInstanceValid(pl) ? new Godot.Collections.Array<Rid> { pl.GetRid() } : new Godot.Collections.Array<Rid>();
        var centre = k.CityCentre with { Y = 0f };
        float groundY = k.CityCentre.Y;
        Vector3 hub, toward; float dist;
        if (where == "citadel_spine" && k.CitadelRoadIn != Vector3.Zero)
        {   // the Citadel's talks are met up its road, on the hilltop past the landing (the gate and the Spine stand up there)
            groundY = k.CitadelRoadTop.Y;
            hub = k.CitadelRoadTop with { Y = 0f };
            toward = k.CitadelRoadIn;
            dist = Constants.WorldCitadelRoadHalf * 2f + 10f + Constants.WorldStorySpotIn;
        }
        else if (k.CityDistricts.TryGetValue(where, out var c) && where != "lumen_ring")
        {
            hub = c with { Y = 0f };
            toward = (centre - hub).Normalized();
            // the Citadel stands on its hill (a cliff all round): without its road its talks are met at the hill's foot
            dist = where == "citadel_spine" ? Constants.WorldCitadelHillFoot : Constants.WorldDistrictRadius - Constants.WorldStorySpotIn;
            dist = Mathf.Min(dist, hub.DistanceTo(centre) - Constants.WorldHeartClear - 2f * Constants.WorldStorySpotIn);   // the city's middle stands close: not back at the plaza
            if (k.HeartStreetPaths.TryGetValue(where, out var street) && street.Count > 1)
            {   // a district with a high street: met where the street comes in (the Warrenrow street bends round the Citadel's hill)
                var end = street[^1] with { Y = 0f };
                toward = (end - hub).Normalized();
                dist = Mathf.Max(0f, end.DistanceTo(hub) - Constants.WorldStorySpotIn * 0.5f);
            }
        }
        else if (LandAt(k, where) is { } land && k.CityRadius > 0f)
        {
            var at = k.Level.ToGlobal(new Vector3(land.X, 0f, land.Y)) with { Y = 0f };
            hub = centre; toward = (at - centre).Normalized();
            dist = k.CityRadius - Constants.WorldWallInset - Constants.WorldStorySpotIn;
        }
        else return null;
        // the first open patch of street near that point (houses stand in the districts): turn round the hub a little at a time
        for (int i = 0; i < 15; i++)
        {
            float turn = Mathf.DegToRad(4f) * ((i + 1) / 2) * (i % 2 == 1 ? 1f : -1f);
            var flat = hub + toward.Rotated(Vector3.Up, turn) * dist;
            var feet = GroundAt(space, skip, flat with { Y = groundY + 3f }, 10f);   // (turned round the road's top, up on the Citadel's hill)
            if (Mathf.Abs(feet.Y - groundY) < 1f && !Blocked(space, skip, feet, 1.2f)) return feet;
        }
        return GroundAt(space, skip, (hub + toward * dist) with { Y = groundY + 3f }, 10f);
    }

    /// <summary>Where a place out in the land lies (level frame x, z): the world's own region areas, else the map's place
    /// or region of that id (the Old Castle and the Flame's errands were met back at a plaza gate). Null if unknown.</summary>
    static Vector2? LandAt(RegionKit k, string where)
    {
        if (k.RegionAreas.TryGetValue(where, out var area)) return area.at;
        var r = Remiris.Systems.WorldMap.RegionById(where);   // (loads the map)
        if (Remiris.Systems.WorldMap.Places.FirstOrDefault(p => p.Id == where) is { } pl) return new Vector2(pl.X, pl.Z);
        return r != null && !r.OffMap && where != "lucendra" ? new Vector2(r.X, r.Z) : null;
    }

    /// <summary>A story fight out in the city's streets: the nearest centre (within <see cref="Constants.WorldFightSearch"/> m)
    /// whose spawn ring stands in the open, not through a house wall. Anywhere else (arenas, labyrinths, no world) the point
    /// itself.</summary>
    public static Vector3 WorldFightCentre(Vector3 at)
    {
        var k = WorldHome.Kit;
        if (k == null || WorldHome.Away || (at with { Y = 0f }).DistanceTo(k.CityCentre with { Y = 0f }) > k.CityRadius) return at;
        var space = k.GetWorld3D()?.DirectSpaceState;
        var skip = k.Level.Player is { } pl && IsInstanceValid(pl) ? new Godot.Collections.Array<Rid> { pl.GetRid() } : new Godot.Collections.Array<Rid>();
        bool RingClear(Vector3 c)
        {
            if (Blocked(space, skip, c, 0.9f)) return false;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.Tau / 8f;
                if (Blocked(space, skip, c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Constants.WorldFightRing, 0.9f)) return false;
            }
            return true;
        }
        if (RingClear(at)) return at;
        for (float r = 4f; r <= Constants.WorldFightSearch; r += 4f)
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.Tau / 12f;
                var c = GroundAt(space, skip, at + new Vector3(Mathf.Cos(a) * r, 3f, Mathf.Sin(a) * r), 10f);
                if (Mathf.Abs(c.Y - at.Y) < 1.5f && RingClear(c)) return c;
            }
        return at;
    }

    static bool Blocked(PhysicsDirectSpaceState3D space, Godot.Collections.Array<Rid> skip, Vector3 feet, float r)
    {
        if (space == null) return false;
        using var q = new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = r }, Transform = new Transform3D(Basis.Identity, feet + Vector3.Up * (r + 0.3f)), CollideWithAreas = false };
        q.Exclude = skip;
        if (space.IntersectShape(q, 1).Count > 0) return true;
        // a sphere wholly inside a house's walls touches none of them (CSG collision is a shell): look for a roof overhead
        var up = PhysicsRayQueryParameters3D.Create(feet + Vector3.Up * Constants.WorldRoofProbe, feet + Vector3.Up * 0.5f);
        up.Exclude = skip;
        return space.IntersectRay(up).Count > 0;
    }

    /// <summary>The top of the first floor under a point, within <paramref name="depth"/>.</summary>
    static Vector3 GroundAt(PhysicsDirectSpaceState3D space, Godot.Collections.Array<Rid> skip, Vector3 from, float depth)
    {
        if (space == null) return from;
        var q = PhysicsRayQueryParameters3D.Create(from, from + Vector3.Down * depth);
        q.Exclude = skip;
        var hit = space.IntersectRay(q);
        return hit.Count > 0 ? (Vector3)hit["position"] : from;
    }
}
