using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>Design audit 12/16, blocker 1: the story moves into the open world. The world level stands round the Lumen
/// Ring plaza (Levels/WorldHome.cs) and its districts open as the story reaches them (Story/CampaignWorld.cs).
/// Tag: worldhome. Builds a stand-in plaza (the real one's six exit roads and signs) far from the test room.</summary>
public partial class CoreLoopTest
{
    static readonly (string Name, Transform3D T)[] TestPlazaExits =
    {
        ("Exit_Crown", new Transform3D(new Basis(new Vector3(-1, 0, -1.22465e-16f), new Vector3(-2.19248e-17f, 0.983844f, 0.17903f), new Vector3(1.20486e-16f, 0.17903f, -0.983844f)), new Vector3(0f, 1.5f, -62f))),
        ("Exit_Warrenrow", new Transform3D(new Basis(new Vector3(-0.5f, 0, -0.866025f), new Vector3(0, 1, 0), new Vector3(0.866025f, 0, -0.5f)), new Vector3(53.6936f, -0.5f, -31f))),
        ("Exit_Veinworks", new Transform3D(new Basis(new Vector3(0.422618f, 0, -0.906308f), new Vector3(0, 1, 0), new Vector3(0.906308f, 0, 0.422618f)), new Vector3(56.1911f, -0.5f, 26.2023f))),
        ("Exit_Processional", new Transform3D(new Basis(new Vector3(1, 0, 0), new Vector3(0, 0.983844f, 0.17903f), new Vector3(0, -0.17903f, 0.983844f)), new Vector3(0f, -2.5f, 62f))),
        ("Exit_Dustveil", new Transform3D(new Basis(new Vector3(0.5f, 0, 0.866025f), new Vector3(-0.155044f, 0.983844f, 0.0895148f), new Vector3(-0.852034f, -0.17903f, 0.491922f)), new Vector3(-53.6936f, -2.5f, 31f))),
        ("Exit_Citadel", new Transform3D(new Basis(new Vector3(-0.34202f, 0, 0.939693f), new Vector3(0.168233f, 0.983844f, 0.0612317f), new Vector3(-0.924511f, 0.17903f, -0.336494f)), new Vector3(-58.2609f, 1.5f, -21.2052f))),
    };

    Node3D TestPlaza(Vector3 at)
    {
        var plaza = new Node3D { Name = "TestPlaza" };
        _main.AddChild(plaza);
        plaza.GlobalPosition = at;
        var level = new Node3D { Name = "Level" };
        plaza.AddChild(level);
        level.AddChild(new CsgCylinder3D { Name = "Floor", Radius = 57f, Height = 1f, Position = new Vector3(0f, -0.5f, 0f), UseCollision = true, Sides = 48 });
        foreach (var (name, t) in TestPlazaExits)
            level.AddChild(new CsgBox3D { Name = name, Transform = t, Size = new Vector3(10.456f, 1f, 22f), UseCollision = true });
        var signs = new Node3D { Name = "Signs" };
        plaza.AddChild(signs);
        foreach (var s in WorldHome.SignText.Keys) signs.AddChild(new Label3D { Name = s, Text = s.Replace("Sign_", "").ToUpperInvariant() });
        PlazaEdge.Build(plaza);
        return plaza;
    }

    /// <summary>Is any body of the world level (not the plaza's) inside a sphere?</summary>
    bool WorldBodyAt(Blockout world, Vector3 at, float r) => WorldBodyNameAt(world, at, r) != null || WorldRoofOver(world, at);
    /// <summary>A point inside a house touches none of its walls (CSG collision is a shell): anything of the world overhead?</summary>
    bool WorldRoofOver(Blockout world, Vector3 at) => WorldRoofName(world, at) != null;
    string WorldRoofName(Blockout world, Vector3 at)
    {
        var q = PhysicsRayQueryParameters3D.Create(at + Vector3.Up * 40f, at);
        q.Exclude = new Godot.Collections.Array<Rid> { P.GetRid() };
        var hit = _main.GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count > 0 && hit["collider"].AsGodotObject() is Node n && world.IsAncestorOf(n) ? n.Name + "<" + n.GetParent()?.Name + $"@{((Vector3)hit["position"]).Y - at.Y:0.0}" : null;
    }
    string WorldBodyNameAt(Blockout world, Vector3 at, float r)
    {
        var space = _main.GetWorld3D().DirectSpaceState;
        using var q = new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = r }, Transform = new Transform3D(Basis.Identity, at), CollideWithAreas = false };
        q.Exclude = new Godot.Collections.Array<Rid> { P.GetRid() };
        foreach (var hit in space.IntersectShape(q, 16))
            if (hit["collider"].AsGodotObject() is Node n && world.IsAncestorOf(n)) return n.Name.ToString() + (n.GetParent() is { } pa ? "<" + pa.Name : "");
        return null;
    }

    async Task WorldHomeTests()
    {
        if (P == null) return;
        ReleaseAll();
        var flags0 = StoryFlags.All.ToList();
        StoryFlags.Clear(); Campaign.OpenedThisRun.Clear();
        if (!QuestLog.Loaded || QuestLog.All.Count == 0) QuestLog.Load(new List<string>());
        var at = new Vector3(-3000f, 300f, -3000f);
        var plaza = TestPlaza(at);
        await Frames(2);
        WorldHome.Quiet = false;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var world = WorldHome.Build(plaza, P);
        long ms = sw.ElapsedMilliseconds;
        await Frames(3);
        var k = WorldHome.Kit;
        if (k == null) { Check(false, "worldhome the world level stands round the plaza", "no kit", "worldhome"); WorldHome.Quiet = true; plaza.QueueFree(); return; }
        k.FreezeFoes = true;

        // ---- the world round the plaza: centred on it, just under its floor, nothing of the city on its floor or its roads
        bool centred = world.GlobalPosition.DistanceTo(at + Vector3.Down * Shared.Constants.WorldHeartDrop) < 0.01f && (k.CityCentre with { Y = 0f }).DistanceTo(at with { Y = 0f }) < 1f;
        var blocked = new List<string>();
        for (int i = 0; i < 24; i++)
        {
            float a = i * Mathf.Tau / 24f;
            foreach (float r in new[] { 10f, 30f, 50f, 70f })
            {
                var p = at + new Vector3(Mathf.Cos(a) * r, 1.6f, Mathf.Sin(a) * r);
                if (WorldBodyAt(world, p, 0.9f)) blocked.Add($"r{r}@{i * 15}");
            }
        }
        foreach (var (name, dir) in WorldHome.Lanes)
            for (float r = 76f; r <= 118f; r += 6f)   // the Citadel road ends at the gatehouse under the Citadel's hill (about 125 m out)
            {
                var p = at + dir * r + Vector3.Up * 1.6f;
                if (WorldBodyNameAt(world, p, 0.9f) is { } hitName) blocked.Add($"{name}@{r}:{hitName}");
                else if (WorldRoofOver(world, p)) blocked.Add($"{name}@{r}:under a roof");
            }
        Check(centred && blocked.Count == 0 && k.Heart && k.HeartCleared > 0 && WorldHome.Lanes.Count == 7,
            "worldhome the open world stands round the Lumen Ring plaza: its city centred on the plaza just under the floor, nothing of the city on the plaza or across its six roads and the roof run's lane",
            $"centred={centred} blocked={blocked.Count} ({string.Join(",", blocked.Take(6))}) heart={k.Heart} cleared={k.HeartCleared} lanes={WorldHome.Lanes.Count} build={ms}ms", "worldhome");

        // ---- high streets from the Ring to the outer districts: houses down both sides, the way itself clear
        var streetBlocked = new List<string>(); int streets = 0;
        foreach (var (id, path) in k.HeartStreetPaths)
        {
            if (id == "citadel_road") continue;   // it climbs: checked on its own below
            streets++;
            for (int seg = 0; seg + 1 < path.Count; seg++)
            {
                var p0 = path[seg] with { Y = k.CityCentre.Y }; var p1 = path[seg + 1] with { Y = k.CityCentre.Y };
                var sd = (p1 - p0).Normalized(); float len = (p1 - p0).Length();
                for (float t = 0f; t < len; t += 8f)
                {
                    var sp = p0 + sd * t + Vector3.Up * 1.6f;
                    foreach (float off in new[] { 0f, -(Shared.Constants.WorldStreetHalf - 1.5f), Shared.Constants.WorldStreetHalf - 1.5f })
                    {
                        var q = sp + sd.Cross(Vector3.Up).Normalized() * off;
                        if (WorldBodyNameAt(world, q, 0.9f) is { } hn) streetBlocked.Add($"{id}.{seg}@{t:0}/{off:0}:{hn}");
                        else if (WorldRoofName(world, q) is { } rn) streetBlocked.Add($"{id}.{seg}@{t:0}/{off:0}:under {rn}");
                    }
                }
            }
        }
        Check(streets == 5 && k.HeartStreetHouses >= 40 && streetBlocked.Count == 0,
            "worldhome a high street runs from the Ring to each outer district with houses down both sides, and nothing stands in the way itself",
            $"streets={streets} houses={k.HeartStreetHouses} blocked={streetBlocked.Count} ({string.Join(",", streetBlocked.Take(4))})", "worldhome");

        // ---- a road climbs the Citadel's hill: walkable slope, a clear way up its middle, onto the hilltop
        var roadFoot = k.CitadelRoadFoot; var roadTop = k.CitadelRoadTop;
        var roadBad = new List<string>(); float slope = 0f;
        if (roadTop != Vector3.Zero)
        {
            var flatRun = (roadTop - roadFoot) with { Y = 0f };
            slope = Mathf.RadToDeg(Mathf.Atan2(roadTop.Y - roadFoot.Y, flatRun.Length()));
            // walk it a metre at a time as a player would: up the ramp's middle, on past its top end onto the landing, then
            // in onto the hilltop; no step over half a metre, nothing at chest height
            var along = flatRun.Normalized();
            var walk = new List<Vector3>();
            for (float d = 0f; d < flatRun.Length(); d += 1f) walk.Add(roadFoot + along * d);
            var landEnd = roadTop + k.CitadelRoadOnward * Shared.Constants.WorldCitadelRoadHalf;
            for (float d = 0f; d <= Shared.Constants.WorldCitadelRoadHalf; d += 1f) walk.Add(roadTop + k.CitadelRoadOnward * d);
            for (float d = 1f; d <= 20f; d += 1f) walk.Add(landEnd + k.CitadelRoadIn * d);
            float lastY = roadFoot.Y; int wi = 0;
            foreach (var w in walk)
            {
                var q = PhysicsRayQueryParameters3D.Create(w with { Y = lastY + 2.5f }, w with { Y = lastY - 2.5f });
                q.Exclude = new Godot.Collections.Array<Rid> { P.GetRid() };
                var hit = _main.GetWorld3D().DirectSpaceState.IntersectRay(q);
                if (hit.Count == 0) { roadBad.Add($"no floor@{wi}"); break; }
                float y = ((Vector3)hit["position"]).Y;
                if (Mathf.Abs(y - lastY) > 0.5f) roadBad.Add($"step {y - lastY:0.00}@{wi}");
                if (WorldBodyNameAt(world, (Vector3)hit["position"] + Vector3.Up * 1.1f, 0.35f) is { } hn) roadBad.Add($"{wi}:{hn}");
                lastY = y; wi++;
            }
            if (Mathf.Abs(lastY - roadTop.Y) > 0.4f) roadBad.Add($"ends at {lastY:0.0}, not on the hilltop");
            foreach (var lamp in world.FindChildren("Streets_*", "", true, false).SelectMany(r => r.GetChildren().OfType<Node3D>()))
                if (!lamp.Name.ToString().EndsWith("_Cleared") && lamp.Name != "Paving" && WorldFlat(lamp.GlobalPosition - roadFoot) < Shared.Constants.WorldCitadelRoadHalf + 2f) roadBad.Add("lamp in the road's mouth: " + lamp.Name);
        }
        Check(roadTop != Vector3.Zero && slope > 10f && slope < 30f && roadBad.Count == 0 && Mathf.Abs(roadTop.Y - k.CityDistricts["citadel_spine"].Y) < 0.1f,
            "worldhome a railed road climbs the Citadel's hill from the street to its top at a walkable slope, its way clear, onto the hilltop",
            $"slope={slope:0.0} foot={roadFoot - k.CityCentre} top={roadTop - k.CityCentre} bad={roadBad.Count} ({string.Join(",", roadBad.Take(5))})", "worldhome");

        // ---- the plaza opened: the roads run down to the street, the rim walls are gone, the signs name the real districts
        var level = plaza.GetNode("Level");
        var exits = level.GetChildren().OfType<CsgBox3D>().Where(b => b.Name.ToString().StartsWith("Exit_")).ToList();
        bool ramps = exits.Count == 6 && exits.All(e =>
        {
            var dir = (e.Position with { Y = 0f }).Normalized();
            float half = e.Size.Z * 0.5f;
            var top = e.GlobalTransform * new Vector3(0f, e.Size.Y * 0.5f, 0f);
            var innerTop = e.GlobalTransform * new Vector3(0f, e.Size.Y * 0.5f, -half);
            var outerTop = e.GlobalTransform * new Vector3(0f, e.Size.Y * 0.5f, half);
            if (WorldFlat(outerTop - at) < WorldFlat(innerTop - at)) (innerTop, outerTop) = (outerTop, innerTop);
            return Mathf.Abs(innerTop.Y - at.Y) < 0.05f && Mathf.Abs(outerTop.Y - (at.Y - Shared.Constants.WorldHeartDrop - Shared.Constants.WorldHeartRampSink)) < 0.05f;
        });
        bool edgeGone = plaza.GetNodeOrNull(PlazaEdge.RootName) == null;
        var signText = plaza.GetNode("Signs").GetChildren().OfType<Label3D>().ToDictionary(l => l.Name.ToString(), l => l.Text);
        bool signs = WorldHome.SignText.All(kv => signText.GetValueOrDefault(kv.Key) == kv.Value);
        // the street past each road's end is the world's ground, a step under the road
        bool street = WorldHome.Lanes.Where(l => l.Name.StartsWith("Exit_")).All(l =>
        {
            var from = at + l.Dir * 90f + Vector3.Up * 20f;
            var q = PhysicsRayQueryParameters3D.Create(from, from + Vector3.Down * 60f);
            q.Exclude = new Godot.Collections.Array<Rid> { P.GetRid() };
            var hit = _main.GetWorld3D().DirectSpaceState.IntersectRay(q);
            return hit.Count > 0 && Mathf.Abs(((Vector3)hit["position"]).Y - at.Y) < 0.6f;
        });
        Check(ramps && edgeGone && signs && street,
            "worldhome the plaza opens into the city: its six roads run down from the plaza floor to the street, the unseen rim walls go, and the signs name the districts each road really reaches",
            $"ramps={ramps} edgeGone={edgeGone} signs={signs} street={street}", "worldhome");

        // ---- pocket places: lifted over the map while the world stands; the world is put away while the player is up there
        bool lift = WorldHome.Lift == Vector3.Up * Shared.Constants.WorldPocketLift;
        var arena = Arena.Get(_main, "cistern");
        bool arenaUp = arena.GlobalPosition.Y >= Shared.Constants.WorldPocketLift - 1f;
        arena.QueueFree();
        WorldHome.SetAway(true);
        bool away = WorldHome.Away && !world.Visible && world.ProcessMode == Node.ProcessModeEnum.Disabled;
        WorldHome.SetAway(false);
        bool back = !WorldHome.Away && world.Visible && world.ProcessMode == Node.ProcessModeEnum.Inherit;
        Check(lift && arenaUp && away && back && Shared.Constants.WorldPocketLift - 60f > Shared.Constants.WorldAwayHeight,
            "worldhome labyrinths, arenas and trial courses stand high over the map while the world is open, and the world is hidden and stilled while the player is up in one",
            $"lift={lift} arenaUp={arenaUp} away={away} back={back}", "worldhome");

        // ---- districts open one at a time: the Ring from the start, a district when a quest set there is under way
        var c = k.CityCentre;
        Vector3 In(string d) => k.CityDistricts[d] with { Y = c.Y } + Vector3.Up * 1f;
        var outside = c + new Vector3(k.CityRadius - 5f, 1f, 0f);
        bool startShut = Campaign.ClosedPlaceAt(c + new Vector3(20f, 1f, 90f)) == "" && Campaign.ClosedPlaceAt(In("inkward")) == "inkward"
            && Campaign.ClosedPlaceAt(In("veinworks")) == "veinworks" && Campaign.ClosedPlaceAt(outside) == Campaign.Land;
        var tb = Campaign.TurnBackPoint(In("inkward"), "inkward");
        var tbWall = Campaign.TurnBackPoint(outside, Campaign.Land);
        bool turnBack = Campaign.ClosedPlaceAt(tb) == "" && Campaign.ClosedPlaceAt(tbWall) == "";
        // a quest under way in Veinworks opens Veinworks; a labyrinth out in the land does not open the land
        string vq = QuestLog.All.Values.FirstOrDefault(q => q.Where == "veinworks")?.Id ?? "";
        string lab = QuestLog.All.Values.FirstOrDefault(q => q.Id.StartsWith("q_lab_") && q.Where == "verdant_crowns")?.Id ?? "";
        string landQ = QuestLog.All.Values.FirstOrDefault(q => q.Where == "endless_reach" && !q.Id.StartsWith("q_lab_"))?.Id ?? "";
        var ws0 = new[] { vq, lab, landQ }.Where(id => id != "").ToDictionary(id => id, QuestLog.State);
        if (vq != "") WorldState.Set(QuestLog.Key(vq), "active");
        if (lab != "") WorldState.Set(QuestLog.Key(lab), "active");
        Campaign.OpenReached("1.1");
        bool byQuest = vq != "" && Campaign.PlaceOpen("veinworks") && Campaign.ClosedPlaceAt(In("veinworks")) == "" && !Campaign.PlaceOpen("inkward") && !Campaign.PlaceOpen(Campaign.Land);
        Campaign.OpenReached("2.1");
        bool middle = Campaign.PlaceOpen("civic_heart") && Campaign.PlaceOpen("parkside") && !Campaign.PlaceOpen("dustveil");
        if (landQ != "") WorldState.Set(QuestLog.Key(landQ), "done");
        Campaign.OpenReached("2.1");
        bool land = landQ != "" && Campaign.PlaceOpen(Campaign.Land) && Campaign.ClosedPlaceAt(outside) == "";
        Campaign.OpenReached("3");
        bool all = Campaign.WorldDistrictOrder.All(Campaign.PlaceOpen) && Campaign.ClosedPlaceAt(In("crown_terraces")) == "";
        foreach (var (id, st) in ws0) WorldState.Set(QuestLog.Key(id), st);
        Check(startShut && turnBack && byQuest && middle && land && all && StoryFlags.Has(Campaign.FlagPlaceOpen + "veinworks"),
            "worldhome the districts open one at a time: the Ring from the start; a district once a quest set there is under way; Civic Heart and Parkside with Act 2; the land past the wall with its first quest out there (not a labyrinth); all from Chapter 3; a closed place turns the player back to just outside it",
            $"startShut={startShut} turnBack={turnBack} byQuest={byQuest} ({vq}) middle={middle} land={land} ({landQ}) all={all} opened=[{string.Join(",", Campaign.OpenedThisRun)}]", "worldhome");

        // ---- story talks set in a district are met in the district: on its street at the edge facing the Ring, clear of houses
        var spots = new List<string>(); bool spotsOk = true;
        foreach (var d in new[] { "warrenrow", "citadel_spine", "inkward", "veinworks", "dustveil", "crown_terraces", "civic_heart", "parkside", "endless_reach", "w_old_castle", "gr_kaelin" })
        {
            var s0 = Campaign.WorldSpot(d);
            if (s0 is not { } sp) { spots.Add(d + ":none"); spotsOk = false; continue; }
            float fromRing = WorldFlat(sp - c);
            float wantY = d == "citadel_spine" ? k.CitadelRoadTop.Y : c.Y;   // the Citadel's up its road, on the hilltop
            bool ok = Mathf.Abs(sp.Y - wantY) < 1f && !WorldBodyAt(world, sp + Vector3.Up * 1.5f, 1.1f)
                && (d == "citadel_spine" ? WorldFlat(sp - k.CityDistricts[d]) < Shared.Constants.WorldCitadelHillRadius - 5f : true)
                && (d is "endless_reach" or "w_old_castle" or "gr_kaelin" ? fromRing > k.CityRadius - 60f && fromRing < k.CityRadius : WorldFlat(sp - k.CityDistricts[d]) < Shared.Constants.WorldDistrictRadius + 1f && fromRing > Shared.Constants.WorldHeartClear);
            if (d == "w_old_castle")
            {   // met at the wall on the Old Castle's side (the map puts it west of the city)
                var castle = k.Level.ToGlobal(new Vector3(-800f, 0f, -100f));
                ok &= ((sp - c) with { Y = 0f }).Normalized().Dot(((castle - c) with { Y = 0f }).Normalized()) > 0.95f;
            }
            spotsOk &= ok;
            spots.Add($"{d}:{(ok ? "ok" : "BAD")}@{fromRing:0}/{sp.Y - c.Y:0.0}");
        }
        Check(spotsOk, "worldhome a story talk set in a district is met in that district (its street, on the side facing the Ring, clear of houses; the Citadel's up its road on the hilltop), and one out in the land at the wall toward it",
            string.Join(" ", spots), "worldhome");

        // ---- a talk in the Ring (or the city at large) walks the player back to the plaza from out in the world's streets
        {
            var mid = c; var vein = Campaign.WorldSpot("veinworks") ?? c;
            bool walkBack = Campaign.RingWalkBack("lumen_ring", vein, mid) && Campaign.RingWalkBack("lucendra", vein, mid)
                && !Campaign.RingWalkBack("lumen_ring", mid + new Vector3(20f, 0f, 0f), mid) && !Campaign.RingWalkBack("veinworks", vein, mid)
                && !Campaign.RingWalkBack("inkward", mid, mid);
            Check(walkBack, "worldhome a talk set in the Lumen Ring or the city at large walks the player back to the plaza when they are out in the world's streets (not when already in the plaza; districts keep their own spots)",
                $"back={walkBack} vein={WorldFlat(vein - mid):0} m", "worldhome");
        }

        // ---- a story fight out in the streets moves its centre onto open ground (the spawn ring not through a house)
        var houseNode = world.FindChild("StreetHouse_veinworks_*", true, false) as Node3D;
        bool fightOk = false; string fightDetail = "no house";
        if (houseNode != null)
        {
            var inHouse = houseNode.GlobalPosition with { Y = c.Y };   // the fight starts with the player inside a house's footprint
            var fc = Campaign.WorldFightCentre(inHouse);
            int hits = 0;
            for (int i = 0; i < 8; i++) { float a = i * Mathf.Tau / 8f; if (WorldBodyAt(world, fc + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Shared.Constants.WorldFightRing + Vector3.Up * 1.2f, 0.9f)) hits++; }
            float moved = WorldFlat(fc - inHouse);
            fightOk = moved > 1f && moved <= Shared.Constants.WorldFightSearch + 0.1f && hits == 0 && !WorldBodyAt(world, fc + Vector3.Up * 1.2f, 0.9f);
            fightDetail = $"moved={moved:0.0} ringHits={hits}";
        }
        bool plazaSame = Campaign.WorldFightCentre(at + new Vector3(0f, 0f, 3000f)) == at + new Vector3(0f, 0f, 3000f);
        Check(fightOk && plazaSame, "worldhome a story fight out in the city's streets is centred on open ground near the player, its spawn ring clear of houses; outside the city the point stays",
            $"{fightDetail} outsideSame={plazaSame}", "worldhome");

        // ---- the world goes: the plaza is a closed diorama again
        var swClose = System.Diagnostics.Stopwatch.StartNew();
        WorldHome.Close(plaza);
        await Frames(3);
        long closeMs = swClose.ElapsedMilliseconds;
        bool edgeBack = plaza.GetNodeOrNull(PlazaEdge.RootName) != null;
        bool roadsBack = exits.All(e => TestPlazaExits.Any(t => t.Name == e.Name.ToString() && e.Transform.Origin.DistanceTo(t.T.Origin) < 0.01f));
        bool signsBack = plaza.GetNode("Signs").GetChildren().OfType<Label3D>().All(l => l.Text == l.Name.ToString().Replace("Sign_", "").ToUpperInvariant());
        bool closed = !WorldHome.Open && edgeBack && roadsBack && signsBack;
        Check(closed, "worldhome closing the world puts the plaza back as it was (roads, rim walls, signs)", $"open={WorldHome.Open} edge={edgeBack} roads={roadsBack} signs={signsBack} close={closeMs}ms", "worldhome");

        WorldHome.Quiet = true;
        plaza.QueueFree();
        await Frames(2);
        StoryFlags.Clear(); foreach (var f in flags0) StoryFlags.Set(f);
        Campaign.OpenedThisRun.Clear();
    }

    static float WorldFlat(Vector3 v) => new Vector2(v.X, v.Z).Length();
}
