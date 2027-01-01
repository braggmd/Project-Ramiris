using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Levels;
using Remiris.Player;
using Remiris.World;

namespace Remiris.Debugging;

/// <summary>12/31: the whole city on foot, as somebody would find it who walks off anywhere from New Game. From the plaza it goes to every metre of
/// ground a body can step, climb or drop to, and writes down what is broken (ground that ends in nothing, places with a way in and no way out,
/// people and spots nobody can reach or who stand in a wall) and what is empty (tiles of open ground with nothing near them).
///   godot --headless --path . --fixed-fps 60 -- --chapter=1.3 --city-walk=FILE
/// With a window, --city-eyes=DIR [--city-eyes-at=X,Z,YAW;... (a p after it: the player's feet there)] [--city-eyes-gap=90] takes a picture at eye height all along the ways instead.</summary>
public static class CityWalk
{
    public const float Far = 500f, Up = 1.6f, Drop = 16f, Room = 1.75f;   // PROTOTYPE (test tooling)
    public readonly record struct Cell(int X, int Z, int H);   // H in half metres
    static float _t; static bool _done, _dark;

    static string Arg(string k) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(k))?[k.Length..];
    static bool Fixed(GodotObject o) => o is StaticBody3D or CsgShape3D or GridMap;

    public sealed class Ground
    {
        public readonly Dictionary<Cell, float> High = new();
        public readonly Dictionary<Cell, List<Cell>> Back = new();
        public readonly List<Vector3> Holes = new();
        public HashSet<Cell> Home = new();
        readonly PhysicsDirectSpaceState3D _space; readonly PhysicsShapeQueryParameters3D _body; readonly PhysicsRayQueryParameters3D _ray; readonly Node3D _city;
        public Ground(Node3D city, SceneTree tree)
        {
            _city = city; _space = city.GetWorld3D().DirectSpaceState; var skip = new Godot.Collections.Array<Rid>();
            foreach (var n in tree.Root.FindChildren("*", "CollisionObject3D", true, false)) if (n is CollisionObject3D c && !Fixed(c)) skip.Add(c.GetRid());
            _body = new PhysicsShapeQueryParameters3D { Shape = new BoxShape3D { Size = new(0.6f, 1.0f, 0.6f) }, CollisionMask = 1, Exclude = skip };
            _ray = new PhysicsRayQueryParameters3D { CollisionMask = 1, Exclude = skip };
        }
        public Vector3 World(Cell c) => _city.ToGlobal(new Vector3(c.X, High[c], c.Z));
        float? Floor(int x, int z, float from)
        {
            _ray.From = _city.ToGlobal(new Vector3(x, from + Up + 0.1f, z)); _ray.To = _city.ToGlobal(new Vector3(x, from - Drop, z)); var h = _space.IntersectRay(_ray);
            return h.Count == 0 ? null : _city.ToLocal(h["position"].AsVector3()).Y;
        }
        bool Fits(int x, int z, float y) { _body.Transform = new Transform3D(_city.GlobalBasis.Orthonormalized(), _city.ToGlobal(new Vector3(x, y + 1.15f, z))); return _space.IntersectShape(_body, 1).Count == 0; }
        bool Clear(int x, int z, int x2, int z2, float y) { _ray.From = _city.ToGlobal(new Vector3(x, y, z)); _ray.To = _city.ToGlobal(new Vector3(x2, y, z2)); return _space.IntersectRay(_ray).Count == 0; }
        public void Pour(Vector3 from)
        {
            var s = _city.ToLocal(from); int sx = Mathf.RoundToInt(s.X), sz = Mathf.RoundToInt(s.Z); float y0 = Floor(sx, sz, s.Y) ?? s.Y;
            var start = new Cell(sx, sz, Mathf.RoundToInt(y0 * 2f)); High[start] = y0; var open = new Queue<Cell>(); open.Enqueue(start);
            while (open.TryDequeue(out var c))
            {
                float y = High[c];
                foreach (var (i, j) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int x = c.X + i, z = c.Z + j; if (x * x + z * z > Far * Far) continue;
                    if (Floor(x, z, y) is not { } f) { if (Clear(c.X, c.Z, x, z, y + 0.9f)) Holes.Add(new(x, y, z)); continue; }
                    if (f - y > Up || !Clear(c.X, c.Z, x, z, Mathf.Max(y, f) + 0.9f)) continue;
                    var n = new Cell(x, z, Mathf.RoundToInt(f * 2f));
                    if (!High.ContainsKey(n)) { var near = new[] { n with { H = n.H - 1 }, n with { H = n.H + 1 } }.FirstOrDefault(High.ContainsKey); if (near != default) n = near; else if (!Fits(x, z, f)) continue; else { High[n] = f; open.Enqueue(n); } }
                    if (!Back.TryGetValue(n, out var l)) Back[n] = l = new(4); l.Add(c);
                }
            }
            Home = new() { start }; open.Enqueue(start);
            while (open.TryDequeue(out var c)) if (Back.TryGetValue(c, out var l)) foreach (var b in l) if (Home.Add(b)) open.Enqueue(b);
        }
        /// <summary>Is there ground a body can stand on this near?</summary>
        public bool Near(Vector3 at, float r, float up = 2.2f)
        {
            var p = _city.ToLocal(at); int x0 = Mathf.RoundToInt(p.X), z0 = Mathf.RoundToInt(p.Z), k = Mathf.CeilToInt(r); int h0 = Mathf.RoundToInt((p.Y - up) * 2f), h1 = Mathf.RoundToInt((p.Y + up) * 2f);
            for (int x = -k; x <= k; x++) for (int z = -k; z <= k; z++) if (x * x + z * z <= r * r + 1f) for (int h = h0; h <= h1; h++) if (Home.Contains(new(x0 + x, z0 + z, h))) return true;
            return false;
        }
    }

    static List<List<Cell>> Lumps(IEnumerable<Cell> of)
    {
        var left = new HashSet<Cell>(of); var all = new List<List<Cell>>();
        while (left.Count > 0)
        {
            var open = new Stack<Cell>(); open.Push(left.First()); left.Remove(open.Peek()); var lump = new List<Cell>();
            while (open.TryPop(out var c)) { lump.Add(c); for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++) for (int h = -3; h <= 3; h++) { var n = new Cell(c.X + x, c.Z + z, c.H + h); if (left.Remove(n)) open.Push(n); } }
            all.Add(lump);
        }
        return all.OrderByDescending(l => l.Count).ToList();
    }

    public static void Tick(SceneTree tree, float dt)
    {
        string file = Arg("--city-walk="), eyes = Arg("--city-eyes=");
        if (eyes != null && !_dark) { _dark = true; RenderingServer.RenderLoopEnabled = false; }   // needs --fixed-fps 60: only the frames before a picture are drawn
        if (_done || file == null && eyes == null && Arg("--city-near=") == null || !WorldHome.Open || WorldHome.Kit is not { Lanes: { } city } kit || tree.GetFirstNodeInGroup("player") is not PlayerController p) return;
        if ((_t += dt) < 8f) return;
        if (Arg("--city-near=") is { } nears)
        {   // what is drawn round a spot: --city-near=X,Z;X,Z
            _done = true; foreach (var a in nears.Split(';'))
            {
                var v = a.Split(',').Select(t => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); var mid = city.ToGlobal(new Vector3(v[0], 1.8f, v[1])); GD.Print($"[near] {a}");
                foreach (var n in kit.Npcs.Where(n => (n.Pos with { Y = 0f }).DistanceTo(mid with { Y = 0f }) < 8f)) GD.Print($"[near]   person {n.Id} {n.Word} at {city.ToLocal(n.Pos):0.0} body {n.Body != null}{(n.Keeps != null ? " keeps the counter" : "")}"); foreach (var c in kit.Counters.Where(c => c.at.Origin.DistanceTo(mid) < 8f)) GD.Print($"[near]   {c.kind} {c.id} customer at {city.ToLocal(c.at.Origin):0.0}, inside {city.ToLocal(c.at * new Vector3(0f, 0f, 2.3f)):0.0}");
                foreach (var n in tree.Root.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>()) { if (!n.IsVisibleInTree()) continue; var box = n.GlobalTransform * n.GetAabb(); if (box.Size.Length() < 25f && box.Grow(6f).HasPoint(mid)) GD.Print($"[near]   {box.Size:0.0} at {city.ToLocal(box.GetCenter()):0.0} layers {n.Layers} {n.GetPath().ToString()[^Mathf.Min(110, n.GetPath().ToString().Length)..]}"); }
            }
            tree.Quit(); return;
        }
        if (eyes != null) { Eyes(tree, dt, eyes, kit, city, p); return; }
        _done = true; var clock = System.Diagnostics.Stopwatch.StartNew();
        var g = new Ground(city, tree); g.Pour(city.ToGlobal(new Vector3(20f, 0.3f, 22f)));
        var lines = new List<string> { $"ground: {g.High.Count} m2 walked, {g.Home.Count} with a way back, {clock.ElapsedMilliseconds / 1000} s" }; void Say(string s) => lines.Add(s);
        string Quarter(Vector3 v) => kit.CityDistricts.MinBy(k => (city.ToLocal(k.Value) - v).LengthSquared()).Key;
        bool In(Vector3 v) { var q = city.ToLocal(v); return new Vector2(q.X, q.Z).Length() < Far - 20f; }
        string P(Vector3 v) => $"{v.X:0},{v.Y:0.0},{v.Z:0}"; string W(Vector3 v) => P(city.ToLocal(v));
        // nothing underfoot
        var holes = Lumps(g.Holes.Select(h => new Cell((int)h.X, (int)h.Z, Mathf.RoundToInt(h.Y * 2f))).Distinct()).ToList();
        Say($"HOLES {holes.Count}"); foreach (var l in holes.Take(40)) Say($"  hole {l.Count} m2 at {l[0].X},{l[0].H / 2f:0.0},{l[0].Z} in {Quarter(new Vector3(l[0].X, 0, l[0].Z))}");
        // in and not out
        var pits = Lumps(g.High.Keys.Where(c => !g.Home.Contains(c))); Say($"PITS {pits.Count}");
        foreach (var l in pits.Take(60)) Say($"  pit {l.Count} m2 at {l[0].X},{g.High[l[0]]:0.0},{l[0].Z}, x {l.Min(c => c.X)}..{l.Max(c => c.X)} z {l.Min(c => c.Z)}..{l.Max(c => c.Z)} y {l.Min(c => g.High[c]):0.0}..{l.Max(c => g.High[c]):0.0}");
        // people, spots, places
        var space = city.GetWorld3D().DirectSpaceState; int bad = 0; Say("OUT OF REACH");
        foreach (var s in kit.Spots) if (In(s.At) && !g.Near(s.At, 3f)) { bad++; Say($"  spot {s.Id} at {W(s.At)}"); }
        foreach (var (id, at) in kit.Places) if (city.ToLocal(at) is var q && new Vector2(q.X, q.Z).Length() < Far - 20f && !g.Near(at, 5f, 6f)) { bad++; Say($"  place {id} at {W(at)}"); }
        if (StreetDangers.Instance is { } d) foreach (var x in d.Posts) if (x.Placed && In(x.At) && !g.Near(x.At, 3f)) { bad++; Say($"  post {x.Id} at {W(x.At)}"); }
        var live = tree.Root.FindChildren("*", "Node3D", true, false).OfType<Characters.HumanRig>().Where(b => !p.IsAncestorOf(b) && b.IsVisibleInTree()).ToList();
        foreach (var b in live)
        {
            var q = city.ToLocal(b.GlobalPosition); if (new Vector2(q.X, q.Z).Length() > Far - 20f || Mathf.Abs(q.Y) > 60f) continue;
            if (!g.Near(b.GlobalPosition, 2f)) { bad++; Say($"  body {b.GetParent().Name}/{b.Name} at {P(q)}"); }
        }
        foreach (var id in kit.NoRoom) { bad++; Say($"  no room for {id}"); }
        foreach (var (id, what, at) in kit.Counters) if (In(at.Origin) && !g.Near(at.Origin, 2f)) { bad++; Say($"  {what} {id} at {W(at.Origin)}"); }
        Say($"  {bad} in all, {live.Count} bodies looked at");
        // empty ground: 12 m tiles that are mostly open, with no wall, person, spot or prop near
        var solid = new HashSet<(int, int)>(); var flat = g.Home.Where(c => Mathf.Abs(g.High[c]) < 3f).Select(c => (c.X, c.Z)).ToHashSet();
        foreach (var (x, z) in flat) foreach (var (i, j) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) if (!flat.Contains((x + i, z + j))) solid.Add((x + i, z + j));
        var tiles = solid.Select(s => (Mathf.FloorToInt(s.Item1 / 6f), Mathf.FloorToInt(s.Item2 / 6f))).ToHashSet();
        var bare = flat.GroupBy(f => (Mathf.FloorToInt(f.X / 6f), Mathf.FloorToInt(f.Z / 6f))).Where(t => t.Count() > 30).Select(t => t.Key).Where(t => { for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (tiles.Contains((t.Item1 + i, t.Item2 + j))) return false; return true; }).Select(t => new Cell(t.Item1, t.Item2, 0));
        var fields = Lumps(bare); Say($"BARE {fields.Count} fields, {fields.Sum(f => f.Count) * 36} m2 of {flat.Count}");
        foreach (var l in fields.Take(40)) { var m = new Vector3((float)l.Average(c => c.X) * 6f + 3f, 0f, (float)l.Average(c => c.Z) * 6f + 3f); Say($"  bare {l.Count * 36} m2 round {P(m)} x {l.Min(c => c.X) * 6}..{l.Max(c => c.X) * 6 + 6} z {l.Min(c => c.Z) * 6}..{l.Max(c => c.Z) * 6 + 6} in {Quarter(m)}"); }
        System.IO.File.WriteAllLines(file, lines);
        // a picture of the ground from above: grey ways, red pits, yellow holes, blue bare tiles
        int side = (int)Far * 2 + 1; var img = Image.CreateEmpty(side, side, false, Image.Format.Rgb8); void Dot(int x, int z, Color c) { x += (int)Far; z += (int)Far; if (x >= 0 && z >= 0 && x < side && z < side) img.SetPixel(x, z, c); }
        foreach (var c in g.Home.OrderBy(c => c.H)) { float h = g.High[c]; Dot(c.X, c.Z, h < 3f ? new Color(0.45f, 0.45f, 0.45f) : new Color(0.45f, 0.6f, 0.45f) * Mathf.Clamp(0.7f + h * 0.03f, 0.7f, 1.6f)); }
        foreach (var l in fields) foreach (var c in l) for (int i = 0; i < 6; i++) for (int j = 0; j < 6; j++) Dot(c.X * 6 + i, c.Z * 6 + j, new Color(0.25f, 0.35f, 0.8f));
        foreach (var l in pits) foreach (var c in l) Dot(c.X, c.Z, Colors.Red); foreach (var h in g.Holes) Dot((int)h.X, (int)h.Z, Colors.Yellow);
        foreach (var b in live) { var q = city.ToLocal(b.GlobalPosition); Dot((int)q.X, (int)q.Z, Colors.White); }
        img.SavePng(System.IO.Path.ChangeExtension(file, ".png"));
        Say("MOVED " + string.Join("  ", kit.Moved)); Say("COUNTERS " + string.Join("  ", kit.Counters.Select(c => $"{c.id} {W(c.at.Origin)}"))); System.IO.File.WriteAllLines(file, lines); GD.Print("[city-walk] " + string.Join("\n", lines.Take(4)) + $"\n[city-walk] done in {clock.ElapsedMilliseconds / 1000} s"); tree.Quit();
    }

    static readonly Queue<(Vector3 at, float yaw, string name)> _look = new(); static Camera3D _cam; static int _wait = -1; static bool _set; static string _name = "";
    static void Eyes(SceneTree tree, float dt, string dir, RegionKit kit, SideStreets city, PlayerController p)
    {
        if (!_set)
        {
            _set = true; kit.FreezeFoes = true; System.IO.Directory.CreateDirectory(dir); _cam = new Camera3D { Fov = 62f, Far = 2500f }; tree.Root.AddChild(_cam);
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            if (Arg("--city-eyes-at=") is { } list) foreach (var a0 in list.Split(';')) { string a = a0.TrimEnd('p'); var v = a.Split(',').Select(s => float.Parse(s, inv)).ToArray(); _look.Enqueue((new(v[0], v.Length > 3 ? v[3] : 0f, v[1]), v[2], $"{v[0]:0}_{v[1]:0}_{v[2]:0}{(a0.EndsWith('p') ? "p" : "")}")); }
            else
            {   // a spot every so many metres of walked ground, looking the way that is open the farthest
                float gap = float.Parse(Arg("--city-eyes-gap=") ?? "90", inv); var g = new Ground(city, tree); g.Pour(city.ToGlobal(new Vector3(20f, 0.3f, 22f))); var space = city.GetWorld3D().DirectSpaceState; var had = new List<Vector2>();
                foreach (var c in g.Home.Where(c => Mathf.Abs(g.High[c]) < 2.5f).OrderBy(c => (Mathf.FloorToInt((c.Z + 500) / gap), Mathf.FloorToInt((c.X + 500) / gap), (c.X * 73856093 ^ c.Z * 19349663) & 0xffff)))
                {
                    var v = new Vector2(c.X, c.Z); if (had.Any(h => h.DistanceTo(v) < gap)) continue; had.Add(v);
                    float best = 0f, yaw = 0f; for (int i = 0; i < 16; i++) { float a = i * Mathf.Tau / 16f; var from = city.ToGlobal(new Vector3(c.X, g.High[c] + 1.6f, c.Z)); var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(from, from + city.GlobalBasis * new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 60f, 1)); float d = hit.Count == 0 ? 60f : from.DistanceTo(hit["position"].AsVector3()); if (d > best) { best = d; yaw = Mathf.RadToDeg(a); } }
                    _look.Enqueue((new(c.X, g.High[c], c.Z), yaw, $"{c.X}_{c.Z}_{yaw:0}"));
                }
            }
            GD.Print($"[city-eyes] {_look.Count} pictures"); CityClock.SkipTo(float.Parse(Arg("--clock=") ?? "16", inv)); SkyDriver.Instance?.Apply(1f);   // the story holds its own hour
            RenderingServer.RenderLoopEnabled = false;
        }
        foreach (var layer in tree.Root.FindChildren("*", "CanvasLayer", true, false).OfType<CanvasLayer>()) layer.Visible = false;
        if (_wait < 0)
        {
            if (_look.Count == 0) { _done = true; tree.Quit(); return; }
            var (at, yaw, name) = _look.Dequeue(); _name = name; _wait = 240; float a = Mathf.DegToRad(yaw); var fwd = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); var eye = city.ToGlobal(at + Vector3.Up * 1.75f);
            p.TeleportTo(city.ToGlobal(at + Vector3.Up * 0.1f), 0f); _cam.LookAtFromPosition(eye, eye + city.GlobalBasis * fwd * 10f + Vector3.Up * 0.3f); if (_name.EndsWith('p')) _cam.LookAtFromPosition(eye - city.GlobalBasis * fwd * 2.2f + Vector3.Down * 1.1f, eye + Vector3.Down * 1.5f);   // the player's own feet, from low behind _cam.MakeCurrent(); return;
        }
        p.Visible = _name.EndsWith('p'); _cam.MakeCurrent(); if (--_wait == 3) RenderingServer.RenderLoopEnabled = true;
        if (_wait == 1) foreach (var n in kit.Npcs.Where(n => n.Keeps != null && (n.Pos with { Y = 0f }).DistanceTo(p.GlobalPosition with { Y = 0f }) < 12f)) GD.Print($"[eyes]   {n.Id} {n.Word} body {n.Body != null} pose {kit.PoseOf(n)}, clock {CityClock.Hour:0.0} {CityClock.Part}");
        if (_wait == 0) { tree.Root.GetTexture().GetImage().SaveJpg($"{dir}/{_name}.jpg", 0.85f); GD.Print($"[eyes] {_name}: {tree.Root.GetRenderInfo(Viewport.RenderInfoType.Visible, Viewport.RenderInfo.DrawCallsInFrame)} draws, {tree.Root.GetRenderInfo(Viewport.RenderInfoType.Visible, Viewport.RenderInfo.PrimitivesInFrame) / 1000}k triangles, {Time.GetTicksMsec() / 1000} s"); RenderingServer.RenderLoopEnabled = false; _wait = -1; }
    }
}
