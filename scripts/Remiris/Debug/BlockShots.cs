using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Debugging;

/// <summary>12/30: one run, many pictures: every rebuilt block dead, half and full, and every break-in building, from the same
/// spot each time, so two versions of the look can be laid side by side. Drawn frames only just before each picture.
///   xvfb-run godot --path . --rendering-driver vulkan --fixed-fps 60 -- --chapter=1.3 --clock=18.6 --weather=clear --block-shots=DIR
///     [--block-shots-ids=wick_lane,guardhouse,high_inkward,mid_parkside,...] [--block-shots-stages=dead,half,full] [--block-shots-view=mouth|street|above] [--block-shots-hours=18.4,12]</summary>
public sealed class BlockShots
{
    public static BlockShots Active;
    string _dir = "", _view = "mouth"; string[] _ids, _stages = { "dead", "half", "full" }; float[] _hours = { 18.4f };
    readonly Queue<(string id, string stage, float hour)> _todo = new();
    float _t; int _wait = -1; bool _set; Camera3D _cam; (string id, string stage, float hour) _now;

    static bool LifeShot(string id) => id.StartsWith("busy_") || id.StartsWith("cart_") || id.StartsWith("moment_") || id.StartsWith("lived_") || id.StartsWith("inroom_") || id.StartsWith("errand_") || id.StartsWith("night_") || id.StartsWith("sit_") || id.StartsWith("visit_") || DayShot(id);
    static bool DayShot(string id) => id.StartsWith("morning_") || id.StartsWith("noon_") || id.StartsWith("trade_") || id.StartsWith("way_") || id.StartsWith("goes_") || id.StartsWith("goway_") || id.StartsWith("nailed_") || id.StartsWith("moving_") || id.StartsWith("fam") || id.StartsWith("tale_") || id.StartsWith("kept_");

    public static void Boot()
    {
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            string v = a[(a.IndexOf('=') + 1)..];
            if (a.StartsWith("--block-shots=")) Active ??= new BlockShots { _dir = v };
            if (Active == null) continue;
            if (a.StartsWith("--block-shots-ids=")) Active._ids = v.Split(',');
            if (a.StartsWith("--block-shots-stages=")) Active._stages = v.Split(',');
            if (a.StartsWith("--block-shots-hours=")) Active._hours = v.Split(',').Select(h => float.Parse(h, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            if (a.StartsWith("--block-shots-view=")) Active._view = v;
        }
        if (Active != null) RenderingServer.RenderLoopEnabled = false;   // needs --fixed-fps; on again for the frames before each picture
    }

    public void Tick(SceneTree tree, float dt)
    {
        _t += dt;
        if (tree.GetFirstNodeInGroup("player") is not PlayerController p || WorldHome.Kit is not { } kit || kit.CityBlocks.Count == 0) { if (_t > 120f) tree.Quit(1); return; }
        if (_t < 4f) return;
        if (!_set)
        {
            _set = true; kit.FreezeFoes = true;
            foreach (var b in kit.CityBlocks) if (_ids == null || _ids.Contains(b.Data.Id)) foreach (var s in _stages) foreach (float h in _hours) _todo.Enqueue((b.Data.Id, s, h));
            foreach (var b in BreakIn.Standing.Values) if (_ids == null || _ids.Contains(b.D.Id)) foreach (float h in _hours) _todo.Enqueue((b.D.Id, "house", h));
            if (_ids != null) foreach (var k in _ids.Where(i => i.StartsWith("high_") || i.StartsWith("mid_") || i.StartsWith("plaza_") || i.StartsWith("lane_") || i.StartsWith("roofs_") || i.StartsWith("yard_") || i.StartsWith("home_") || i.StartsWith("door_") || LifeShot(i))) foreach (float h in _hours) _todo.Enqueue((k, "old", h));
            _cam = new Camera3D { Fov = 58f, Far = 2500f }; tree.Root.AddChild(_cam);
        }
        foreach (var layer in tree.Root.FindChildren("*", "CanvasLayer", true, false).OfType<CanvasLayer>()) layer.Visible = false;
        if (_wait < 0)
        {
            if (_todo.Count == 0) { tree.Quit(); return; }
            bool same = _now.id == _todo.Peek().id && _now.stage == _todo.Peek().stage;
            _now = _todo.Dequeue(); _wait = same ? 35 : _now.stage == "house" ? 40 : 170;
            CityClock.SkipTo(_now.hour); SkyDriver.Instance?.Apply(1f);   // the story holds its own hour in Chapter 1; a picture wants the light it asked for
            if (same) return;
            Node3D at; Vector3 eye, look;
            if (_now.id.StartsWith("plaza_"))
            {   // the Ring's plaza: gate (coming in), walk (along the houses), dais, roof (from the terrace walk), stalls
                at = kit; Vector3 G(float x, float y, float z) => kit.ToLocal(new Vector3(x, y, z));
                (eye, look) = _now.id[6..] switch
                {
                    "gate" => (G(39f, 2.6f, -20f), G(0f, 3f, 0f)), "walk" => (G(-10f, 2f, 40f), G(-46f, 3f, 12f)), "dais" => (G(-13f, 2.4f, 13f), G(4f, 3f, -8f)),
                    "stalls" => (G(-27f, 2f, 6f), G(-42f, 1.6f, 4f)), "north" => (G(4f, 2f, -20f), G(-14f, 3f, -46f)), "crowd" => (G(-14f, 1.9f, 26f), G(6f, 1.2f, 12f)), "people" => (G(-26f, 1.7f, 12f), G(-10f, 1.1f, 20f)), "exit" => (G(28f, 1.9f, -14f), G(47f, 4.5f, -27f)), _ => (G(-49f, 8f, 14f), G(10f, 1f, -8f)),
                };
            }
            else if (_now.id.StartsWith("home_") || _now.id.StartsWith("door_"))
            {   // 12/31: home_<person> stands inside that person's house, door_<person> before its open door
                if (_now.id.StartsWith("home_")) { CityClock.SkipTo(20f); SkyDriver.Instance?.Apply(1f); } string w = _now.id[5..]; var b = kit.CityBlocks.First(x => x.Data.People.Any(q => q.Id == w)); at = b;
                if (!CityWorks.Homed(b.Data.Id, w)) { RegionKit.Demo(b.Data, b.Data.Plots.Count); for (int i = 0; i < 40; i++) b.Tick(0.1f, b.GlobalPosition); }
                var h = b.Plots.First(q => q.Who == w).Home; Vector3 G(float x, float y, float z) => b.ToLocal(h.Frame.ToGlobal(new Vector3(x, y, z)));
                (eye, look) = _now.id.StartsWith("home_") ? (G(3.9f, 2.15f, 3.7f), G(-2.2f, 0.75f, -1.9f)) : (G(1.6f, 1.9f, 9f), G(-0.3f, 1.5f, 2f));
                p.TeleportTo(at.ToGlobal(_now.id.StartsWith("home_") ? G(3.2f, 0.4f, 2f) : G(0.8f, 0.4f, 6.4f)), 0f); p.Visible = false; for (int i = 0; i < 12; i++) b.Tick(0.1f, p.GlobalPosition);
                _cam.LookAtFromPosition(at.ToGlobal(eye), at.ToGlobal(look)); _cam.MakeCurrent(); return;
            }
            else if (LifeShot(_now.id))
            {   // 12/31: busy_<yard kind> a yard with its people, cart_<square> a square with both carts, moment_<id> something going on in a lane
                string k = _now.id[(_now.id.IndexOf('_') + 1)..]; var ss = kit.Lanes; at = ss; Remiris.Art.LivingBodies.Immediate = true; ss.MomentsManual = true;
                foreach (var b in CityWorks.Blocks) if (!CityWorks.Homed(b.Id, b.People[0].Id)) RegionKit.Demo(b, b.Plots.Count); for (int i = 0; i < 20; i++) ss._Process(1.1);
                CityClock.SkipTo(k is "lamp" or "walk" or "prowler" ? 21.6f : 16.4f); SkyDriver.Instance?.Apply(1f); Vector3 stand;
                if (_now.id.StartsWith("lived_") || _now.id.StartsWith("inroom_") || _now.id.StartsWith("errand_"))
                {   // lived_<person> a lane house from its lane, inroom_<person> inside it, errand_<job> what a job at the doors looks like
                    var j = _now.id.StartsWith("errand_") ? SideStreets.Jobs.First(v => v.Id == k) : null; var r = ss.ResidentOf(j == null ? k : j.To.Length > 0 ? j.To : j.Giver); if (j is { Night: true }) { CityClock.SkipTo(21.6f); SkyDriver.Instance?.Apply(1f); }
                    foreach (var v in SideStreets.Jobs) Remiris.Story.WorldState.Set(v.Key, 0); if (j != null) Remiris.Story.WorldState.Set(j.Key, 1); bool room = _now.id.StartsWith("inroom_");
                    stand = r.Frame * (room ? new Vector3(3.2f, 0.4f, 2f) : new Vector3(3f, 0.4f, 6.4f)); (eye, look) = room ? (r.Frame * new Vector3(3.9f, 2.15f, 3.7f), r.Frame * new Vector3(-2.2f, 0.75f, -1.9f)) : (r.Frame * new Vector3(3.4f, 1.9f, 9.2f), r.Frame * new Vector3(-0.6f, 1.5f, 3f));
                    if (j != null)
                    {
                        p.TeleportTo(ss.ToGlobal(stand), 0f); for (int i = 0; i < 90; i++) ss.LifeTick(0.1f, p.GlobalPosition);
                        if (j.Kind == "search") { var c = ss.FoundAt; var to = (r.Frame.Origin - c) with { Y = 0f }; look = c + Vector3.Up * 0.25f; eye = c + to.Normalized() * 2.4f + Vector3.Up * 1.1f; }
                        else if (ss.JobFoes.Count > 0) { var mid = ss.JobFoes.Aggregate(Vector3.Zero, (a, f) => a + ss.ToLocal(f.GlobalPosition)) / ss.JobFoes.Count; var f0 = ss.ToLocal(ss.JobFoes[0].GlobalPosition); var home = r.Frame * new Vector3(0f, 0f, 5.4f); look = f0 + Vector3.Up; eye = f0 + (home - f0).Normalized() * 7f + Vector3.Up * 1.8f; }
                    }
                }
                else if (_now.id.StartsWith("night_"))
                {   // night_<district>: down the lane the watch walks there, two hours after dusk
                    var l = SideStreets.WatchLane(k) ?? SideStreets.Lanes.MaxBy(SideStreets.LengthOf); float s = SideStreets.LengthOf(l) * 0.35f; CityClock.SkipTo(21f); SkyDriver.Instance?.Apply(1f);
                    stand = SideStreets.Along(l, s) + Vector3.Up * 0.2f; eye = SideStreets.Along(l, s, 1f) + Vector3.Up * 1.8f; look = SideStreets.Along(l, s + 16f, -0.6f) + Vector3.Up * 1.7f;
                }
                else if (_now.id.StartsWith("sit_") || _now.id.StartsWith("visit_"))
                {   // sit_<person> a lane resident and a neighbour on their bench, visit_<person> the same two at the table that evening
                    SideStreets.LoadEvenings(); var pair = SideStreets.SitPairs.First(v => v.Lane == k); bool visit = _now.id.StartsWith("visit_"); if (visit) Remiris.Core.StoryFlags.Set(pair.Flag); Weather.Forced = WeatherKind.Clear;
                    CityClock.SkipTo(12f); while ((CityClock.Day + pair.Turn) % 2 == (visit ? 0 : 1)) CityClock.Advance(1440); CityClock.SkipTo(visit ? 19.5f : 17.2f); SkyDriver.Instance?.Apply(1f); var r = ss.ResidentOf(k);
                    if (visit) { stand = r.Frame * new Vector3(3.2f, 0.4f, 2f); eye = r.Frame * new Vector3(1.6f, 1.75f, 2.6f); look = r.Frame * new Vector3(-2.1f, 0.85f, 0.3f); p.TeleportTo(ss.ToGlobal(r.Frame * new Vector3(0f, 0.4f, 16f)), 0f); for (int i = 0; i < 60; i++) ss.LifeTick(0.1f, p.GlobalPosition); }
                    else { var q = SideStreets.Squares.First(v => v.Id == pair.Square); var c = SideStreets.BenchSeat(pair, 0).Lerp(SideStreets.BenchSeat(pair, 1), 0.5f); var inw = (new Vector3(q.X, c.Y, q.Z) - c).Normalized(); eye = c + inw * 3.1f + new Vector3(inw.Z, 0f, -inw.X) * 1.1f + Vector3.Up * 1.5f; look = c + Vector3.Up * 0.75f; stand = c + inw * 9f + Vector3.Up * 0.3f; }
                }
                else if (_now.id.StartsWith("nailed_") || _now.id.StartsWith("moving_"))
                {   // nailed_<district> an empty lane house, moving_<district> a family on the day it comes back
                    Weather.Forced = WeatherKind.Clear; bool back = _now.id.StartsWith("moving_"); CityClock.SkipTo(10.5f); for (int n = 1; n <= 3; n++) Remiris.Core.StoryFlags.Clear($"works.district.{k}.{n}"); if (back) Remiris.Core.StoryFlags.Set($"works.district.{k}.1"); if (back) Remiris.Story.WorldState.Set($"works.district.{k}.day1", CityClock.Day); SkyDriver.Instance?.Apply(1f);
                    int no = Enumerable.Range(0, SideStreets.Houses.Count).First(i => SideStreets.Houses[i].District == k && (back ? SideStreets.CameBack(i) == 1 : SideStreets.Empty(i))); var h = SideStreets.Houses[no]; var f = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(h.Yaw)), new Vector3(h.X, 0f, h.Z));
                    eye = f * new Vector3(-2.4f, 1.8f, h.D * 0.5f + 5.2f); look = f * new Vector3(0.6f, 1.1f, h.D * 0.5f); stand = f * new Vector3(-3f, 0.4f, h.D * 0.5f + 6.5f); p.TeleportTo(ss.ToGlobal(stand), 0f); for (int i = 0; i < 60; i++) ss.LifeTick(0.1f, p.GlobalPosition);
                }
                else if (_now.id.StartsWith("fam"))
                {   // famdark_, famlit_ (their front at night before and after), famday_ (the day they come) and famroom_<family>
                    Weather.Forced = WeatherKind.Clear; var r = ss.Kin.First(v => v.Fam.Id == k); string d = r.House.District, w = _now.id[..^(k.Length + 1)]; CityClock.SkipTo(w == "famday" ? 10.5f : 20.5f); for (int n = 1; n <= 3; n++) { Remiris.Core.StoryFlags.Clear($"works.district.{d}.{n}"); if (w != "famdark" && n <= r.Fam.Stage) { Remiris.Core.StoryFlags.Set($"works.district.{d}.{n}"); Remiris.Story.WorldState.Set($"works.district.{d}.day{n}", w == "famday" ? CityClock.Day : CityClock.Day - 9); } }
                    SkyDriver.Instance?.Apply(1f); bool room = w == "famroom"; stand = r.Frame * (room ? new Vector3(3.2f, 0.4f, 2f) : new Vector3(-3.4f, 0.4f, 9.5f)); (eye, look) = room ? (r.Frame * new Vector3(3.9f, 2.15f, 3.7f), r.Frame * new Vector3(-2.2f, 0.75f, -1.9f)) : (r.Frame * new Vector3(-2.8f, 1.8f, 10.4f), r.Frame * new Vector3(0.5f, w == "famday" ? 1.3f : 2.6f, 4.5f));
                    if (room) { p.TeleportTo(ss.ToGlobal(r.Frame * new Vector3(0f, 0.4f, 16f)), 0f); for (int i = 0; i < 60; i++) ss.LifeTick(0.1f, p.GlobalPosition); } p.TeleportTo(ss.ToGlobal(stand), 0f); for (int i = 0; i < 60; i++) ss.LifeTick(0.1f, p.GlobalPosition);
                }
                else if (_now.id.StartsWith("tale_") || _now.id.StartsWith("kept_"))
                {   // tale_<district> its story being told at the cart at noon, kept_<district> what stands there afterwards
                    Weather.Forced = WeatherKind.Clear; bool over = _now.id.StartsWith("kept_"); var t = SideStreets.Tales.First(v => v.District == k); var q = SideStreets.SquareOf(t.Fam); for (int n = 1; n <= 3; n++) { Remiris.Core.StoryFlags.Set($"works.district.{k}.{n}"); Remiris.Story.WorldState.Set($"works.district.{k}.day{n}", CityClock.Day - 9); }
                    Remiris.Story.WorldState.Set(t.Key, over ? t.Parts.Length : 1); Remiris.Story.WorldState.Set(t.Key + ".day", CityClock.Day - 1); CityClock.SkipTo(over ? 17.6f : 12.3f); SkyDriver.Instance?.Apply(1f); for (int i = 0; i < 40; i++) ss._Process(1.1);
                    var a = SideStreets.WayToSquare(t.Fam, 0)[^1]; var c = a.Lerp(SideStreets.WayToSquare(t.Lane, 0)[^1], 0.5f); var inw = (new Vector3(q.X, c.Y, q.Z) - c).Normalized(); stand = c + inw * 3.2f + Vector3.Up * 0.3f; p.TeleportTo(ss.ToGlobal(new Vector3(-900f, 0f, -900f)), 0f); for (int i = 0; i < 10; i++) ss.LifeTick(0.1f, p.GlobalPosition);
                    p.TeleportTo(ss.ToGlobal(stand), 0f); for (int i = 0; i < 60; i++) ss.LifeTick(0.1f, p.GlobalPosition); eye = c + inw * 3.4f + new Vector3(inw.Z, 0f, -inw.X) * 1.2f + Vector3.Up * 1.65f; look = c + Vector3.Up * 1.1f;
                    if (over) { var kept = SideStreets.KeptAt(k); if (t.Thing == "doors") { var h = SideStreets.Houses[ss.YellowHouse]; var f = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(h.Yaw)), new Vector3(h.X, 0f, h.Z)); kept = f * new Vector3(0f, 0f, h.D * 0.5f); inw = f.Basis.Z; } else if (t.Thing == "bunting") { kept = new Vector3(q.X, 2.2f, q.Z); inw = -inw; eye = kept + inw * 10.5f; } else inw = (new Vector3(q.X, kept.Y, q.Z) - kept).Normalized();
                        if (t.Thing != "bunting") eye = kept + inw * (t.Thing == "doors" ? 6f : 2.6f) + new Vector3(inw.Z, 0f, -inw.X) * 1.1f + Vector3.Up * 1.6f; look = kept + Vector3.Up * 0.95f; stand = kept + inw * 9f + new Vector3(inw.Z, 0f, -inw.X) * 4f + Vector3.Up * 0.3f; p.TeleportTo(ss.ToGlobal(stand), 0f); for (int i = 0; i < 30; i++) ss.LifeTick(0.1f, p.GlobalPosition); }
                }
                else if (_now.id.StartsWith("goes_") || _now.id.StartsWith("goway_"))
                {   // goes_<person of a rebuilt block> at their district's square at noon, goway_<person> on the way home
                    Weather.Forced = WeatherKind.Clear; bool way = _now.id.StartsWith("goway_"); while (SideStreets.TurnOf(k, CityClock.Day + 1, 3) != 1) CityClock.Advance(1440); var t = SideStreets.BlockTrip(k, 1);
                    CityClock.SkipTo(way ? t.There + t.Stay + t.Walk * 0.5f : t.There + 0.1f); SkyDriver.Instance?.Apply(1f); p.TeleportTo(ss.ToGlobal(new Vector3(-900f, 0f, -900f)), 0f); for (int i = 0; i < 10; i++) { foreach (var b in kit.CityBlocks) b.Tick(0.1f, p.GlobalPosition); ss.LifeTick(0.1f, p.GlobalPosition); }
                    var c = way ? t.Way[t.Way.Count / 3] : t.Way[^1]; p.TeleportTo(ss.ToGlobal(c + Vector3.Up * 0.3f), 0f); for (int i = 0; i < 80; i++) { foreach (var b in kit.CityBlocks) b.Tick(0.1f, p.GlobalPosition); ss.LifeTick(0.1f, p.GlobalPosition); }
                    var g = ss.GoerOf(k); c = g.Pos; var f = g.Body?.Basis.Z ?? Vector3.Back; eye = c + f * (way ? 4.2f : 3.6f) + new Vector3(f.Z, 0f, -f.X) * 1.9f + Vector3.Up * 1.7f; look = c + Vector3.Up * 1.05f; stand = c + f * 9f + Vector3.Up * 0.3f;
                }
                else if (DayShot(_now.id))
                {   // morning_, noon_, trade_<person> a lane neighbour at their square, way_<person> on the way home from it with a meal
                    Weather.Forced = WeatherKind.Clear; bool way = _now.id.StartsWith("way_"); var day = SideStreets.DayOf(k, 3); var t = day.FirstOrDefault(v => v.Kind == (way ? "noon" : _now.id[.._now.id.IndexOf('_')])) ?? day[0]; var r = ss.ResidentOf(k); var q = SideStreets.SquareOf(k);
                    CityClock.SkipTo(way ? t.There + t.Stay + t.Walk * 0.55f : t.There + 0.1f); SkyDriver.Instance?.Apply(1f); p.TeleportTo(ss.ToGlobal(new Vector3(-900f, 0f, -900f)), 0f); for (int i = 0; i < 10; i++) ss.LifeTick(0.1f, p.GlobalPosition);
                    var c = way ? t.Way[t.Way.Count / 2] : t.Way[^1]; p.TeleportTo(ss.ToGlobal(c + Vector3.Up * 0.3f), 0f); for (int i = 0; i < 80; i++) ss.LifeTick(0.1f, p.GlobalPosition); c = r.Pos;
                    var inw = way ? r.Body.Basis.Z : (new Vector3(q.X, c.Y, q.Z) - c).Normalized() * (t.Kind == "morning" ? -1f : 1f); eye = c + inw * 3.6f + new Vector3(inw.Z, 0f, -inw.X) * 1.9f + Vector3.Up * 1.7f; look = c + Vector3.Up * 1.05f; stand = c + inw * 9f + Vector3.Up * 0.3f;
                }
                else if (_now.id.StartsWith("busy_"))
                {
                    var y = SideStreets.Yards.First(v => v.Kind == k); var f = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(y.Yaw)), new Vector3(y.X, 0f, y.Z));
                    eye = f * new Vector3(0.1f, 1.95f, y.D * 0.5f + 1.2f); look = f * new Vector3(-0.4f, 0.9f, -1.6f); stand = f * new Vector3(0f, 0.4f, y.D * 0.5f + 6f);
                }
                else if (_now.id.StartsWith("cart_"))
                {
                    var q = SideStreets.Squares.First(v => v.Id == k); var c = SideStreets.CartAt(q, 0); var mid = new Vector3(q.X, 0f, q.Z); var inw = (mid - c).Normalized();
                    eye = c + inw * 4.6f + new Vector3(inw.Z, 0f, -inw.X) * 1.8f + Vector3.Up * 1.8f; look = c + Vector3.Up * 1.35f; stand = c + inw * 9f + Vector3.Up * 0.4f;
                }
                else
                {
                    var l = SideStreets.Lanes.Where(v => SideStreets.LengthOf(v) > 90f).OrderByDescending(SideStreets.LengthOf).First(); float half = SideStreets.LengthOf(l) * 0.4f; stand = SideStreets.Along(l, half) + Vector3.Up * 0.2f;
                    p.TeleportTo(ss.ToGlobal(stand), 0f); ss.LifeTick(0.1f, p.GlobalPosition); ss.ClearMoment(); GD.Print($"[block-shots] {k} started {ss.Start(k)}"); var m = ss.Now; var to = SideStreets.Along(m.Lane, m.S, 0f); var back = SideStreets.Along(m.Lane, m.S - m.Way * 5.5f, 1.2f);
                    eye = back + Vector3.Up * 1.8f; look = to.Lerp(m.Pos, 0.5f) + Vector3.Up * 1.1f;
                }
                p.TeleportTo(ss.ToGlobal(stand), 0f); p.Visible = _now.id.StartsWith("errand_") && SideStreets.Errand?.Kind == "carry"; if (p.Visible) p.TeleportTo(ss.ToGlobal(stand - ((stand - eye) with { Y = 0f }) * 0.1f), 0f); for (int i = 0; i < 60; i++) ss.LifeTick(0.1f, p.GlobalPosition);
                _cam.LookAtFromPosition(at.ToGlobal(eye), at.ToGlobal(look)); _cam.MakeCurrent(); return;
            }
            else if (_now.id.StartsWith("lane_") || _now.id.StartsWith("roofs_") || _now.id.StartsWith("yard_"))
            {   // 12/31: lane_<square> walks up to a small square, roofs_<square> looks over its quarter, yard_<kind> into the first yard of a kind
                string k = _now.id[(_now.id.IndexOf('_') + 1)..]; at = kit.GetNode<Node3D>("SideStreets");
                if (_now.id.StartsWith("yard_"))
                {
                    var y = SideStreets.Yards.First(v => v.Kind == k); float a = Mathf.DegToRad(y.Yaw); var f = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); var c = new Vector3(y.X, 0f, y.Z);
                    eye = c + f * (y.D * 0.5f + 3.2f) + new Vector3(f.Z, 0f, -f.X) * 1.2f + Vector3.Up * 2.7f; look = c - f * 2f + Vector3.Up * 0.8f;
                }
                else
                {
                    var q = SideStreets.Squares.First(v => v.Id == k); var c = new Vector3(q.X, 0f, q.Z); var mid = new Vector2(q.X, q.Z);
                    var l = SideStreets.Lanes.Select(v => v.Points[0].DistanceTo(mid) < 1f ? v.Points : v.Points[^1].DistanceTo(mid) < 1f ? v.Points.AsEnumerable().Reverse().ToList() : null).First(v => v != null);
                    var go = (l[1] - l[0]).Normalized(); var w = new Vector3(go.X, 0f, go.Y); eye = c + w * Mathf.Min(24f, l[0].DistanceTo(l[1]) - 1f) + Vector3.Up * 2.1f; look = c + Vector3.Up * 2.4f;
                    if (_now.id.StartsWith("roofs_")) { eye = c + w * 34f + new Vector3(-w.Z, 0f, w.X) * 26f + Vector3.Up * 30f; look = c + Vector3.Up * 2f; }
                }
            }
            else if (_now.stage == "old")
            {   // the older city: high_<district> looks down its high street, mid_<district> across its middle
                string d = _now.id[(_now.id.IndexOf('_') + 1)..]; at = kit; bool high = _now.id.StartsWith("high_") && kit.HeartStreetPaths.ContainsKey(d);
                var a = high ? kit.HeartStreetPaths[d][^2] : kit.CityDistricts[d] + new Vector3(-46f, 0f, 30f); var b = high ? kit.HeartStreetPaths[d][^1] : kit.CityDistricts[d];
                var go = ((b - a) with { Y = 0f }).Normalized();
                eye = kit.ToLocal((high ? a.Lerp(b, 0.3f) : a) + Vector3.Up * (high ? 3.6f : 9f)); look = kit.ToLocal((high ? a.Lerp(b, 0.3f) : a) + go * 40f + Vector3.Up * 4.5f);
            }
            else if (_now.stage == "house")
            {
                var h = BreakIn.Of(_now.id); at = h;
                eye = new Vector3(-h.D.Half.X - 8f, 4.6f, -h.D.Half.Y - 12f); look = new Vector3(1f, 2.6f, 0f);
                if (_view == "above") { eye = new Vector3(h.D.Half.X + 11f, 11f, h.D.Half.Y + 11f); look = new Vector3(0f, 2f, 0f); }
            }
            else
            {
                var b = kit.CityBlocks.First(x => x.Data.Id == _now.id); at = b; float l = b.Data.Length * 0.5f;
                CityWorks.Reset();
                int n = b.Data.Plots.Count;
                RegionKit.Demo(b.Data, _now.stage switch { "dead" => 0, "half" => n / 2, _ => n });
                CityWorks.Dawn();
                (eye, look) = _view switch
                {
                    "street" => (new Vector3(-l + 3f, 2f, 1.2f), new Vector3(l * 0.4f, 2.6f, -1.5f)),
                    "above" => (new Vector3(-l - 8f, 19f, 20f), new Vector3(0f, 0f, -2f)),
                    _ => (new Vector3(-l - 11f, 4.2f, 5.5f), new Vector3(0f, 2.8f, -1.5f)),
                };
            }
            p.TeleportTo(at.ToGlobal(eye with { Y = 0.4f } * 1.25f), 0f); p.Visible = false;
            _cam.LookAtFromPosition(at.ToGlobal(eye), at.ToGlobal(look));
            _cam.MakeCurrent();
            return;
        }
        if (_wait == 5) RenderingServer.RenderLoopEnabled = true;
        _cam.MakeCurrent();
        if (_wait-- > 0) return;
        var err = DevTools.SaveShot(tree, $"{_dir}/{_now.id}_{_now.stage}{(_hours.Length > 1 ? $"_{(int)_now.hour}" : "")}.png");
        int Drawn(Viewport.RenderInfoType t) => tree.Root.GetRenderInfo(t, Viewport.RenderInfo.DrawCallsInFrame);
        GD.Print($"[block-shots] {_now.id} {_now.stage} {err} view={Drawn(Viewport.RenderInfoType.Visible)} shadow={Drawn(Viewport.RenderInfoType.Shadow)} draws={RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} t={Time.GetTicksMsec() / 1000}");
        if (OS.GetCmdlineUserArgs().Contains("--block-shots-cost")) GD.Print(Cost(tree));
        RenderingServer.RenderLoopEnabled = false;
    }

    /// <summary>What this view is made of: surfaces in the camera's sight and inside their own range, by who they belong to.</summary>
    string Cost(SceneTree tree)
    {
        var rows = new Dictionary<string, (int surf, int nodes)>(); var planes = _cam.GetFrustum(); var eye = _cam.GlobalPosition; int all = 0;
        foreach (var g in tree.Root.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>())
        {
            if (!g.IsVisibleInTree() || g.Layers == 0 || g is CsgShape3D c && !c.IsRootShape()) continue;   // the combiner draws for its parts
            if (!g.VisibilityParent.IsEmpty && g.GetNodeOrNull<GeometryInstance3D>(g.VisibilityParent) is { } par && (par.GlobalTransform * par.GetAabb()).GetCenter().DistanceTo(eye) > par.VisibilityRangeBegin) continue;
            var box = g.GlobalTransform * g.GetAabb(); float d = box.GetCenter().DistanceTo(eye);
            if (g.VisibilityRangeEnd > 0f && d > g.VisibilityRangeEnd || g.VisibilityRangeBegin > 0f && d < g.VisibilityRangeBegin) continue;
            if (planes.Any(p => Enumerable.Range(0, 8).All(i => p.IsPointOver(box.GetEndpoint(i))))) continue;
            int n = g switch { MeshInstance3D m => m.Mesh?.GetSurfaceCount() ?? 0, MultiMeshInstance3D mm => mm.Multimesh?.Mesh?.GetSurfaceCount() ?? 0, _ => 1 };
            if (g.MaterialOverlay != null) n *= 2;
            if (n == 0) continue;
            if (d < 22f && box.Size.Length() < 6f && OS.GetCmdlineUserArgs().Contains("--block-shots-near")) GD.Print($"[near] {_now.id} {_now.hour}: {d:0.0} m off, {box.Size} at {box.GetCenter()} {g.GetPath()}");
            var path = g.GetPath().ToString().Split('/'); string key = g.GetClass() + " " + string.Join("/", path.Skip(3).Take(path.Length - 4).Take(3).Append(path[^1]).Select(x => System.Text.RegularExpressions.Regex.Replace(x, "[0-9]+", "#")));
            var r = rows.GetValueOrDefault(key); rows[key] = (r.surf + n, r.nodes + 1); all += n;
        }
        return $"[cost] {_now.id} {_now.stage}: {all} surfaces\n" + string.Join("\n", rows.OrderByDescending(r => r.Value.surf).Take(30).Select(r => $"[cost] {r.Value.surf,5} surf {r.Value.nodes,5} nodes  {r.Key}"));
    }
}
