using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Systems;
using Remiris.World;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>Design audit 12/16, blocker 1: the story moves into the open world. The world level stands round the Lumen
/// Ring plaza (Levels/WorldHome.cs) and the whole city is open, held by its watch, locks and street packs (Levels/StreetDangers.cs).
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

    static float SegDist(Vector3 q, Vector3 a, Vector3 b) => (Geometry3D.GetClosestPointToSegment(q with { Y = 0f }, a with { Y = 0f }, b with { Y = 0f }) - q with { Y = 0f }).Length();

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

        // ---- 12/30 people on the high streets: strung out along the way in pairs, on the street itself, and walking it
        {
            var clock0 = Remiris.World.CityClock.StartOverride;
            Remiris.World.CityClock.StartOverride = 12 * 60; Remiris.World.CityClock.Reset();
            k.LifeStep(new Vector3(1e6f, 0f, 1e6f), 0.25f);
            var way = k.HeartStreetPaths["warrenrow"];
            float Off(Vector3 q) => way.Zip(way.Skip(1)).Min(l => SegDist(q, l.First, l.Second));
            var on = k.Npcs.Where(n => n.District == "warrenrow" && n.Word == "street").ToList();
            var was = on.Select(n => n.Pos).ToList();
            float off = on.Count == 0 ? 99f : on.Max(n => Off(n.Pos)), spread = on.Count == 0 ? 0f : on.Max(n => on.Max(m => n.Pos.DistanceTo(m.Pos)));
            bool pairs = on.Count(n => on.Any(m => m != n && m.Pos.DistanceTo(n.Pos) < RegionKit.OverheardPair)) >= on.Count - 1;   // an odd one out walks alone
            for (int i = 0; i < 80; i++) k.LifeStep(new Vector3(1e6f, 0f, 1e6f), 0.25f);
            int moved = on.Where((n, i) => n.Pos.DistanceTo(was[i]) > 2f).Count();
            Check(on.Count >= 8 && off < Shared.Constants.WorldStreetHalf && spread > 80f && pairs && moved >= on.Count - 2,
                "worldhome by day Warrenrow's people are out along their high street two by two, on the street, and walk it",
                $"part={Remiris.World.CityClock.Part} words={string.Join(",", k.Npcs.Where(n => n.District == "warrenrow").GroupBy(n => n.Word).Select(g => g.Key + g.Count()))} on={on.Count} off={off:0.0} spread={spread:0} pairs={pairs} moved={moved}", "worldhome");
            var tight = new List<string>();
            var round = k.RingWalk ?? new List<Vector3>();
            Campaign.RaiseBreakIns();
            await Frames(4);
            for (int i = 1; i < round.Count; i++)
                for (float f = 0f; f < 1f; f += 0.125f)
                    foreach (float side in new[] { -RegionKit.StrollSide, 0f, RegionKit.StrollSide })
                    {
                        var dir = (round[i] - round[i - 1]).Normalized();
                        var q = (round[i - 1].Lerp(round[i], f) + dir.Cross(Vector3.Up) * side) with { Y = at.Y + 1.6f };
                        if (WorldBodyNameAt(world, q, 0.5f) is { } hn) tight.Add($"{(q - at).Round()}:{hn}");
                        else if (WorldRoofName(world, q) is { } rn) tight.Add($"{(q - at).Round()}:under {rn}");
                    }
            Remiris.World.CityClock.StartOverride = 23 * 60; Remiris.World.CityClock.Reset();
            k.LifeStep(new Vector3(1e6f, 0f, 1e6f), 0.25f);
            int late = k.Npcs.Count(n => n.District == "warrenrow" && n.Word == "street"), abed = k.Npcs.Count(n => n.District == "warrenrow" && n.Word == "home");
            Check(k.RingWalk != null && tight.Count == 0 && late is >= 2 and <= 10 && abed > late,
                "worldhome the Ring's people walk round the plaza with nothing in their way, and at night a few of each street are still out while most sleep",
                $"tight={tight.Count} ({string.Join("; ", tight.Take(16))}) late={late} abed={abed}", "worldhome");
            Remiris.World.CityClock.StartOverride = clock0; Remiris.World.CityClock.Reset();
        }

        // ---- 12/30: a street duel is fought on open ground, with the crew round it
        string InRing(Vector3 mid, float ring)
        {
            for (float x = -ring; x <= ring; x += 1.5f)
                for (float z = -ring; z <= ring; z += 1.5f)
                    if (new Vector2(x, z).Length() <= ring && (WorldBodyNameAt(world, mid + new Vector3(x, 1.5f, z), 0.5f) ?? WorldRoofName(world, mid + new Vector3(x, 1.5f, z))) is { } nm) return $"{nm} at ({x:0},{z:0})";
            return "";
        }
        foreach (var site in Remiris.Levels.StreetDuels.Read().Values)
        {
            string inside = InRing(k.CityCentre + site.At with { Y = 0f }, site.Ring + 1f);
            Check(inside == "", $"worldhome the duel ground of {site.Name} is open all the way round", inside, "worldhome");
            if (inside != "") for (float r = 6f; r <= 60f; r += 4f) for (int i = 0; i < 24; i++)
            {   // where it could stand instead
                var alt = site.At with { Y = 0f } + new Vector3(Mathf.Cos(i * Mathf.Tau / 24f), 0f, Mathf.Sin(i * Mathf.Tau / 24f)) * r;
                if (InRing(k.CityCentre + alt, site.Ring + 2f) == "") GD.Print($"[duel ground] {site.Id}: clear at {alt.X:0},{alt.Z:0} ({r:0} m off)");
            }
        }

        // ---- 12/29 slice: the break-in buildings stand clear of the streets and roads, with room to walk round them
        Campaign.RaiseBreakIns();
        await Frames(4);
        foreach (var d in BreakIn.All)
        {
            var b = BreakIn.Of(d.Id);
            if (b == null) { Check(false, $"worldhome {d.Id} stands in the city", "missing", "worldhome"); continue; }
            var bad = new List<string>();
            foreach (var (id, path) in k.HeartStreetPaths)
                for (int seg = 0; seg + 1 < path.Count; seg++)
                {
                    var near = Geometry3D.GetClosestPointToSegment(b.GlobalPosition, path[seg] with { Y = b.GlobalPosition.Y }, path[seg + 1] with { Y = b.GlobalPosition.Y });
                    var ln = b.ToLocal(near);
                    if (Mathf.Abs(ln.X) < d.Half.X + Shared.Constants.WorldStreetHalf && Mathf.Abs(ln.Z) < d.Half.Y + Shared.Constants.WorldStreetHalf) bad.Add($"street {id} at {ln.Snapped(0.1f)}");
                }
            foreach (var (name, dir) in WorldHome.Lanes)
            {
                var rel = (b.GlobalPosition - at) with { Y = 0f };
                if (rel.Dot(dir) > 0f && rel.Length() < 140f && (rel - dir * rel.Dot(dir)).Length() < d.Half.Length() + 9f) bad.Add($"lane {name} at {(rel - dir * rel.Dot(dir)).Length():0}");
            }
            for (float x = -d.Half.X - 3.5f; x <= d.Half.X + 3.5f; x += 1.5f)
                for (float z = -d.Half.Y - 9f; z <= d.Half.Y + 5f; z += 1.5f)
                {
                    if (Mathf.Abs(x) < d.Half.X + 0.6f && Mathf.Abs(z) < d.Half.Y + 0.6f) continue;
                    var pt = b.W(new Vector3(x, 1.5f, z));
                    if (WorldBodyNameAt(world, pt, 0.5f) is { } nm && !nm.Contains("Shell") && !nm.Contains("BreakIn_") || WorldRoofName(world, pt) is { } rf && !rf.Contains("Shell") && !rf.Contains("BreakIn_")) bad.Add($"({x:0},{z:0}):{WorldBodyNameAt(world, pt, 0.5f) ?? WorldRoofName(world, pt)}");
                }
            foreach (var st in d.Ways.Select(w => w.Walk[0].At).Append(d.Front))
            {
                var pt = b.W(st);
                var q = PhysicsRayQueryParameters3D.Create(pt + Vector3.Up * 20f, pt + Vector3.Down * 5f); q.Exclude = new Godot.Collections.Array<Rid> { P.GetRid() };
                var hit = _main.GetWorld3D().DirectSpaceState.IntersectRay(q);
                float y = hit.Count > 0 ? ((Vector3)hit["position"]).Y - b.GlobalPosition.Y : -99f;
                if (Mathf.Abs(y) > 0.35f) bad.Add($"ground {y:0.00} at {st}");
            }
            Check(bad.Count == 0, $"worldhome {d.Id} stands in the city clear of the streets and the plaza's roads, with open ground round it for every way in",
                $"bad={bad.Count} ({string.Join("; ", bad.Take(12))})", "worldhome");
        }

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

        // ---- the whole city can be walked from the first chapter: nothing sets the player back, and the story's reach only
        // decides where the player has business (the watch stands aside, the wall's gates open)
        var c = k.CityCentre;
        Vector3 In(string d) => k.CityDistricts[d] with { Y = c.Y } + Vector3.Up * 1f;
        bool startShut = Campaign.PlaceOpen("lumen_ring") && !Campaign.PlaceOpen("inkward") && !Campaign.PlaceOpen("veinworks") && !Campaign.PlaceOpen(Campaign.Land);
        string vq = QuestLog.All.Values.FirstOrDefault(q => q.Where == "veinworks")?.Id ?? "";
        string lab = QuestLog.All.Values.FirstOrDefault(q => q.Id.StartsWith("q_lab_") && q.Where == "verdant_crowns")?.Id ?? "";
        string landQ = QuestLog.All.Values.FirstOrDefault(q => q.Kind == "main" && q.Where is "endless_reach" or "w_old_castle")?.Id ?? "";
        string[] quiet = { "q_faction_guard", "q_faction_houses", "q_hunt_shepherd" };   // run from Chapter 1 on: never the watch's or the wall's business
        var ws0 = new[] { vq, lab, landQ }.Concat(quiet).Where(id => id != "").ToDictionary(id => id, QuestLog.State);
        // in a full run the debug test room from an earlier group still stands, and puts the player back inside it every tick
        var room = Remiris.Debugging.TestRoom.Live; bool roomOn = IsInstanceValid(room) && room.IsPhysicsProcessing();
        if (roomOn) room.SetPhysicsProcess(false);
        await StreetDangerTests(k, c);
        CitySkyTests(plaza);
        if (roomOn && IsInstanceValid(room)) room.SetPhysicsProcess(true);
        if (vq != "") WorldState.Set(QuestLog.Key(vq), "active");
        if (lab != "") WorldState.Set(QuestLog.Key(lab), "active");
        foreach (var id in quiet) WorldState.Set(QuestLog.Key(id), "active");
        Campaign.OpenReached("1.1");
        bool byQuest = !Campaign.PlaceOpen("citadel_spine") && !Campaign.PlaceOpen("crown_terraces") && vq != "" && Campaign.PlaceOpen("veinworks") && !Campaign.PlaceOpen("inkward") && !Campaign.PlaceOpen(Campaign.Land);
        Campaign.OpenReached("2.1");
        if (landQ != "") { WorldState.Set(QuestLog.Key(landQ), "active"); Campaign.OpenReached("2.1"); byQuest &= !Campaign.PlaceOpen(Campaign.Land); }   // not reached yet: only WalkToPlace or its end opens the wall
        bool middle = Campaign.PlaceOpen("civic_heart") && Campaign.PlaceOpen("parkside") && !Campaign.PlaceOpen("dustveil");
        if (landQ != "") WorldState.Set(QuestLog.Key(landQ), "done");
        Campaign.OpenReached("2.1");
        bool land = landQ != "" && Campaign.PlaceOpen(Campaign.Land);
        Campaign.OpenReached("3");
        bool all = Campaign.WorldDistrictOrder.All(Campaign.PlaceOpen);
        foreach (var (id, st) in ws0) WorldState.Set(QuestLog.Key(id), st);
        Check(startShut && byQuest && middle && land && all && StoryFlags.Has(Campaign.FlagPlaceOpen + "veinworks"),
            "worldhome the story gives the player business in one place after another: a district once a quest set there is under way; Civic Heart and Parkside with Act 2; the land past the wall with its first main quest out there (background quests open neither the wall nor a guarded district); all from Chapter 3",
            $"startShut={startShut} byQuest={byQuest} ({vq}) middle={middle} land={land} ({landQ}) all={all} opened=[{string.Join(",", Campaign.OpenedThisRun)}]", "worldhome");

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

        // ---- 12/31: a talk far outside has a cart waiting on the plaza, and it sets the player down a few steps short, both on open ground
        {
            var carts = new List<string>(); bool cartsOk = true;
            foreach (var d in new[] { "w_old_castle", "endless_reach", "gr_kaelin" })
            {
                if (Campaign.WorldSpot(d) is not { } sp) continue;
                var (stand, down) = Campaign.CartPoints(sp, c); float off = WorldFlat(down - sp);
                bool ok = WorldFlat(stand - c) < 26f && !WorldBodyAt(world, stand + Vector3.Up * 1.3f, 1f) && !WorldBodyAt(world, down + Vector3.Up * 1.3f, 1f) && off is > 6f and < 30f;
                cartsOk &= ok; carts.Add($"{d}:{(ok ? "ok" : "BAD")}@{WorldFlat(stand - c):0}>{off:0}");
            }
            Check(cartsOk && carts.Count == 3, "worldhome a story talk far outside the city has a cart waiting at the plaza's edge that sets the player down a few steps short of it, on open ground at both ends", string.Join(" ", carts), "worldhome");
        }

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

        // ---- 12/31: a fight that holds ground up at the Citadel brings its foes there (they came to the plaza, 40 m below)
        {
            var hold = Campaign.WorldSpot("citadel_spine") ?? c;
            var bad = new List<string>(); int far = 0;
            for (int i = 0; i < 12; i++)
            {
                var f = Campaign.StreetRing(hold, i * 1.7f, 24f);
                if (Mathf.Abs(f.Y - hold.Y) > 1.6f || WorldFlat(f - hold) > 25f || WorldBodyAt(world, f + Vector3.Up * 1.4f, 0.8f)) bad.Add($"{i}:{f - hold}");
                if (WorldFlat(f - hold) >= 7.9f) far++;
            }
            Check(bad.Count == 0 && far >= 10, "worldhome a fight that holds the bell stair brings its foes to the player on the hill, on open ground of the same height",
                $"far={far}/12 bad={string.Join(" ", bad.Take(3))}", "worldhome");
        }

        // ---- the world goes: the plaza is a closed diorama again
        var swClose = System.Diagnostics.Stopwatch.StartNew();
        {   // 12/30: Chapters 1 and 2 have no weather yet, but the clock's night still hides whoever keeps low out in the streets
            bool wx = Remiris.World.Weather.Active; string clock = WorldState.Get("clock.minutes");
            Remiris.World.Weather.Active = false;
            var dark = at + new Vector3(0f, 300f, 0f);   // up in the open air: no lamp near
            WorldState.Set("clock.minutes", 12 * 60); float noon = Remiris.AI.StealthWorld.WorldSight(null, dark, null);
            WorldState.Set("clock.minutes", 23 * 60); float low = Remiris.AI.StealthWorld.WorldSight(null, dark, null);
            var lamp = new OmniLight3D { OmniRange = 10f, LightEnergy = 2f }; _main.AddChild(lamp);
            lamp.GlobalPosition = dark + new Vector3(0f, 3f, 0.5f); lamp.AddToGroup(Remiris.AI.StealthWorld.LightGroup); await Frames(2);
            float lit = Remiris.AI.StealthWorld.WorldSight(null, dark + new Vector3(0f, 0f, 0.5f), null);
            WorldHome.SetAway(true); float pocket = Remiris.AI.StealthWorld.WorldSight(null, dark, null); WorldHome.SetAway(false);
            lamp.QueueFree(); Remiris.World.Weather.Active = wx; WorldState.Set("clock.minutes", clock);
            Check(noon == 1f && low < 0.8f && lit == 1f && pocket == 1f, "worldhome night without weather: the dark shortens a foe's sight in the streets, a lamp or the day gives it back, and pocket places stay as they were",
                $"noon={noon:0.00} night={low:0.00} lamp={lit:0.00} pocket={pocket:0.00} paused={Remiris.AI.StealthWorld.Paused}", "worldhome");
        }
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

    /// <summary>Oriid's card 12/29, "Open streets, real danger" (Levels/StreetDangers.cs).</summary>
    /// <summary>12/30: day, night and weather over the open city from Chapter 1 (World/CitySky.cs, Story/CampaignSky.cs).</summary>
    void CitySkyTests(Node plaza)
    {
        bool active0 = Weather.Active; var forced0 = Weather.Forced; string clock0 = WorldState.Get("clock.minutes");
        CitySky.End(); if (SkyDriver.Instance is { } left && IsInstanceValid(left)) { left.GetParent().RemoveChild(left); left.QueueFree(); }   // a sky the campaign's tests put up: it would be taken over below, and its look is not the scene's own
        Weather.Active = false; Weather.Forced = WeatherKind.Rain;
        WorldState.Set("clock.minutes", 1440 + 12 * 60);
        var envs = GetTree().Root.FindChildren("*", "WorldEnvironment", true, false).OfType<WorldEnvironment>().ToList();
        var look0 = envs.Select(e => e.Environment).ToList();
        CitySky.Step(plaza, P, open: false, held: false, 5f);
        bool shut = !CitySky.Running && !Weather.Active && CityClock.Minutes == 1440 + 720;
        CitySky.Step(plaza, P, open: true, held: false, 5f / Shared.Constants.ClockMinutesPerSecond);
        bool runs = CitySky.Running && Weather.Active && CitySky.MinuteTurned && CityClock.Minutes >= 1440 + 724 && Remiris.Field.WeatherHooks.Raining;
        bool first = Enumerable.Range(0, 24).All(h => Climate.At(ClimateZone.Heartland, 1, h) == WeatherKind.Clear) && Enumerable.Range(0, 240).Any(h => Climate.At(ClimateZone.Heartland, 2 + h / 24, h % 24) != WeatherKind.Clear);
        int at = CityClock.Minutes;
        CitySky.Step(plaza, P, open: true, held: true, 30f);
        bool held = CityClock.Minutes == at && CitySky.ClockHeld && CitySky.Running && Weather.Active;
        CitySky.Step(plaza, P, open: false, held: false, 5f);
        bool back = !CitySky.Running && SkyDriver.Instance == null && !Weather.Active && !Remiris.Field.WeatherHooks.Raining && CityClock.Minutes == at
                    && envs.Select(e => e.Environment).SequenceEqual(look0);
        Check(shut && runs && first && held && back,
            "worldhome sky: day, night and weather run over the open city, the clock waits through talks and fights, and a pocket place or the Festival gets its own still light back; the first day is clear",
            $"shut={shut} runs={runs} first={first} held={held} back={back}", "worldhome");

        // hours the story's own words fix
        var missing = Campaign.StoryHours.Keys.Where(t => !t.EndsWith("_none") && !FileAccess.FileExists(Dialogue.Folder + t + ".json")).ToList();
        var camp = new Campaign();
        WorldState.Set("clock.minutes", 1440 + 12 * 60);
        camp.KeepStoryHour("a1_saiya_stall");
        bool free = !camp.StoryHourHeld && CityClock.Part == DayPart.Day;
        camp.KeepStoryHour("vf_oath");
        bool midnight = camp.StoryHourHeld && CityClock.Part == DayPart.Night && CityClock.Minutes == 2 * 1440;
        camp.KeepStoryHour("vf_oath");
        midnight &= CityClock.Minutes == 2 * 1440;   // already night: nothing more passes
        StoryFlags.Set("scene.vf_oath");
        bool over = !camp.StoryHourHeld;
        StoryFlags.Set("ch2.job.night");
        bool job = Campaign.StoryHourOf("ch2_job_inside") == 22f;
        StoryFlags.Clear("ch2.job.night"); StoryFlags.Clear("scene.vf_oath");
        job &= Campaign.StoryHourOf("ch2_job_inside") == null;
        camp.Free();
        Check(missing.Count == 0 && free && midnight && over && job,
            "worldhome sky: a talk whose words fix the hour gets it (the oath at midnight), the clock holds until it is over, and other talks leave the clock alone",
            $"missing=[{string.Join(",", missing)}] free={free} midnight={midnight} over={over} job={job}", "worldhome");
        Weather.Forced = forced0; Weather.Active = active0; WorldState.Set("clock.minutes", clock0);
    }

    async Task StreetDangerTests(RegionKit k, Vector3 c)
    {
        var home = P.GlobalPosition; float yaw0 = P.Rotation.Y; bool child0 = P.ChildMode; var rp = P.ReturnPoint; float rpy = P.ReturnYaw;
        var guard0 = P.Health.LethalGuard;
        if (child0) P.SetChildMode(false);
        P.Health.Revive();
        CityClock.SkipTo(12f);
        var stand = c + new Vector3(20f, 0.3f, 20f);
        P.TeleportTo(stand, 0f);
        bool busy = false, night = false; int day = 10;
        var s = StreetDangers.Attach(k, P, (def, tag, at, yaw, loop) => EnemyAI.Spawn(k.Level, def, at, yaw, loop, tag), () => busy);
        s.Night = () => night; s.Today = () => day;
        s.SetPhysicsProcess(false);
        void Run(float seconds) { for (float t = 0f; t < seconds; t += 0.1f) s.Tick(0.1f); }
        Run(6f);
        await Frames(2);

        // every pack and post has its ground: open, off the high streets, away from where story talks are met
        var bad = new List<string>();
        foreach (var p in s.Posts)
        {
            if (!p.Placed || p.Shut) { bad.Add(p.Id + ":no ground"); continue; }
            if (p.Mouth) continue;
            if (WorldBodyAt(k.Level, p.At + Vector3.Up * 1.3f, 0.8f)) bad.Add(p.Id + ":blocked");
            if (p.Loop.Append(p.At).Any(q => WorldFlat(q - c - new Vector3(-216f, 0f, -225f)) < 32f)) bad.Add(p.Id + ":on the rebuilt block");
            if (p.Walk > 0f && p.Loop.Count < 3) bad.Add(p.Id + ":no round");
            if (!p.Watch && p.District != "lumen_ring" && Campaign.WorldSpot(p.District) is { } sp && WorldFlat(sp - p.At) < Shared.Constants.StreetStoryClear) bad.Add(p.Id + ":on the story's spot");
        }
        bool early = s.Posts.Count(p => p.District == "lumen_ring") >= 3 && s.Posts.Count(p => p.District == "warrenrow") >= 5;
        Check(bad.Count == 0 && early, "worldhome streets: every pack and watch post stands on open ground with a round to walk, off the spots where story talks are met, the Lumen Ring and Warrenrow the busiest",
            $"posts={s.Posts.Count} bad=[{string.Join(",", bad)}] early={early}", "worldhome");

        // a pack: there when the player comes near, unaware of one out of its sight, hunting one it sees, gone when far
        var crew = s.Posts.First(p => p.Id == "warren_crew");
        var off = (crew.At - k.CityDistricts["warrenrow"]) with { Y = 0f };
        P.TeleportTo(crew.At + off.Normalized() * 60f + Vector3.Up * 0.2f, 0f);
        Run(0.3f); await Frames(3);
        int outNow = crew.Live.Count(StreetUp);
        bool calm = crew.Live.All(e => e.State is AiState.Patrol or AiState.Idle) && crew.Live.Count(e => e.HasPosture) == 1;   // its lead duels
        var one = crew.Live.FirstOrDefault();
        bool seen = false;
        if (one != null)
        {
            var before = P.GlobalPosition;
            P.TeleportTo(one.GlobalPosition + one.Forward * 5f + Vector3.Up * 0.2f, 0f);
            for (int i = 0; i < 180 && !seen; i++) { P.Health.Heal(999f); await Frame(); seen = crew.Live.Any(e => StreetUp(e) && e.State is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Windup); }
        }
        busy = true; Run(0.2f); await Frames(2);
        bool steppedBack = crew.Live.Count == 0;
        busy = false; P.TeleportTo(crew.At + off.Normalized() * 60f + Vector3.Up * 0.2f, 0f); Run(9f); await Frames(2);
        bool cameBack = crew.Live.Count(StreetUp) == crew.Foes.Length;
        foreach (var e in crew.Live.ToList()) e.Health.Damage(9999f);
        Run(0.2f);
        bool beaten = crew.Live.Count == 0 && crew.Beaten == day; Run(1f); beaten &= crew.Live.Count == 0;
        day += Shared.Constants.StreetPackDays; Run(1f); await Frames(2);
        bool nextDays = crew.Live.Count(StreetUp) == crew.Foes.Length;
        P.TeleportTo(stand, 0f); Run(0.2f); await Frames(2);
        bool gone = crew.Live.Count == 0;
        Check(outNow == crew.Foes.Length && calm && seen && steppedBack && cameBack && beaten && nextDays && gone,
            "worldhome streets: a Warrenrow crew walks its round until it sees the player, hunts them, steps back for a story talk or fight, stays gone for days once beaten and is not kept while the player is far",
            $"out={outNow} calm={calm} seen={seen} steppedBack={steppedBack} cameBack={cameBack} beaten={beaten} nextDays={nextDays} gone={gone}", "worldhome");

        // night brings its own
        var nightPack = s.Posts.First(p => p.Id == "ring_cellars");
        P.TeleportTo(nightPack.At * 1f + (c - nightPack.At).Normalized() * 45f + Vector3.Up * 0.3f, 0f);
        Run(0.5f); bool dayQuiet = nightPack.Live.Count == 0;
        night = true; Run(0.5f); bool nightOut = nightPack.Live.Count == 3; night = false;
        Check(dayQuiet && nightOut, "worldhome streets: thralls come up in the Ring's back streets after dark, not by day", $"day={dayQuiet} night={nightOut}", "worldhome");

        // the watch: a word at the mouth, after a trespasser inside, a beating walks them out alive; business there lets them by
        var post = s.Posts.First(p => p.Id == "crown_post");
        var crown = k.CityDistricts["crown_terraces"] with { Y = c.Y };
        P.TeleportTo(s.MouthOf("crown_terraces") + (c - crown).Normalized() * 40f + Vector3.Up * 0.2f, 0f);
        Run(0.5f); await Frames(2);
        P.TeleportTo(post.At + (c - crown).Normalized() * 12f + Vector3.Up * 0.2f, 0f);
        Run(0.2f); await Frames(30);
        bool warned = post.Live.Count == post.Foes.Length && s.Warned == 1 && P.LastMessage.Contains("Crown Terraces") && post.Live.All(e => e.Blind && e.HasPosture && StreetDangers.IsGuard(e) && Factions.Of(e) == WorldSide.Townsfolk);
        P.TeleportTo(post.At - (c - crown).Normalized() * 14f + Vector3.Up * 0.2f, 0f);
        bool trespass = s.TrespassAt(P.GlobalPosition) == "crown_terraces";
        Run(0.2f);
        bool after = post.Live.All(e => !e.Blind);
        var before2 = P.GlobalPosition;
        P.Health.SetCurrent(5f);
        P.Health.Damage(50f, post.Live[0]);
        bool alive = !P.Health.IsDead;
        await Frames(3);
        bool walkedOut = s.TakenIn == 1 && s.TrespassAt(P.GlobalPosition) == "" && P.GlobalPosition.DistanceTo(before2) > 20f && P.Health.Current > P.Health.MaxHealth * 0.4f;
        StoryFlags.Set(Campaign.FlagPlaceOpen + "crown_terraces");
        P.TeleportTo(post.At - (c - crown).Normalized() * 14f + Vector3.Up * 0.2f, 0f);
        Run(0.3f);
        bool by = s.TrespassAt(P.GlobalPosition) == "" && post.Live.All(e => e.Blind);
        post.Live[0].Health.Damage(5f, P);
        Run(0.2f);
        bool struck = post.Live.All(e => !e.Blind);
        StoryFlags.Clear(Campaign.FlagPlaceOpen + "crown_terraces");
        LawDriver.Clean();
        Check(warned && trespass && after && alive && walkedOut && by && struck,
            "worldhome streets: the watch at the Crown Terraces warns the player off, comes after a trespasser, walks one it beats back out alive, stands aside for one with business there, and answers a blow",
            $"warned={warned} trespass={trespass} after={after} alive={alive} walkedOut={walkedOut} by={by} struck={struck} msg='{P.LastMessage}'", "worldhome");

        // the wall's gates: five, down, solid; up for someone outside and once the land opens. The Citadel road's: the key
        P.TeleportTo(stand, 0f); Run(0.2f); await Frames(3);
        bool Solid(StreetDangers.Gate g)
        {
            var q = PhysicsRayQueryParameters3D.Create(g.At - g.Out * 3f + Vector3.Up * 3f, g.At + g.Out * 3f + Vector3.Up * 3f);
            q.Exclude = new Godot.Collections.Array<Rid> { P.GetRid() };
            var hit = _main.GetWorld3D().DirectSpaceState.IntersectRay(q);
            return hit.Count > 0 && hit["collider"].AsGodotObject() is Node n && n.Name == "GateBody";
        }
        var walls = s.Gates.Where(g => g.Id.StartsWith("wall_")).ToList();
        bool down = walls.Count == 5 && walls.All(Solid);
        P.TeleportTo(walls[0].At + walls[0].Out * 10f + Vector3.Up * 0.3f, 0f); Run(1.5f); await Frames(3);
        bool fromOutside = !Solid(walls[0]);
        P.TeleportTo(stand, 0f); Run(1.5f); await Frames(3);
        bool downAgain = Solid(walls[0]);
        StoryFlags.Set(Campaign.FlagPlaceOpen + Campaign.Land); Run(1.5f); await Frames(3);
        bool open = walls.All(g => !Solid(g));
        StoryFlags.Clear(Campaign.FlagPlaceOpen + Campaign.Land);
        var cit = s.Gates.First(g => g.Id == "citadel_road");
        bool citDown = Solid(cit);
        var cp = s.Posts.First(p => p.Id == "citadel_post");
        P.TeleportTo(cp.At + (c - cp.At).Normalized() * 40f + Vector3.Up * 0.3f, 0f); Run(0.5f); await Frames(2);
        if (cp.Live.Count > 0) cp.Live[0].Health.Damage(9999f);
        Run(1.5f); await Frames(3);
        bool key = StoryFlags.Has(StreetDangers.FlagKey + "citadel_spine") && !Solid(cit);
        Check(down && fromOutside && downAgain && open && citDown && key,
            "worldhome streets: the wall's five gates are down and solid until the land opens (one lifts for someone outside); the Citadel road's gate is locked until its guard drops the key",
            $"down={down} ({walls.Count}) fromOutside={fromOutside} downAgain={downAgain} open={open} citadel={citDown} key={key} guards={cp.Live.Count}", "worldhome");

        s.QueueFree(); await Frames(2);
        P.Health.LethalGuard = guard0;
        StoryFlags.Clear(StreetDangers.FlagKey + "citadel_spine");
        LawDriver.Clean();
        foreach (var p in s.Posts) WorldState.Set($"street.{p.Id}.beaten", -99);
        P.Health.Revive(); P.TeleportTo(home, yaw0); P.SetReturnPoint(rp, rpy);
        if (child0) P.SetChildMode(true);
        await Frames(2);
    }
    static bool StreetUp(EnemyAI e) => IsInstanceValid(e) && !e.Health.IsDead;

    static float WorldFlat(Vector3 v) => new Vector2(v.X, v.Z).Length();
}
