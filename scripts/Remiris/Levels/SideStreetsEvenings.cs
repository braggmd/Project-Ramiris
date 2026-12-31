using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Art;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.UI;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31. People sit down together (data/world/square_evenings.json, written by tools/gen_square_evenings.py).
/// Before supper, every other dry day, somebody from a lane house and somebody the player brought home to a rebuilt block share a
/// bench on the small square nearest the lane house. Both really are out: their own doors stay shut. Whoever sits with them once
/// and says the right thing makes friends of them. Friends spend the evenings between at the lane house's table, and the
/// block person's work grows a step faster (Systems/DistrictPosts.cs). Nothing is lost by never stopping.</summary>
public partial class SideStreets
{
    public const string EveningsPath = "res://data/world/square_evenings.json";
    public sealed record SitPair(string Id, string Lane, string Block, string Who, string Square, int Bench, int Turn, (string who, string line)[] Later, (string who, string line) Visit)
    {
        public string Talk => "sit_" + Id;
        public string Flag => "lanes.friends." + Id;
        public bool Friends => StoryFlags.Has(Flag);
    }
    public static readonly List<SitPair> SitPairs = new();
    public static readonly Dictionary<string, string> SitSays = new();
    static bool _sitRead;
    public static bool SitOff => OS.GetCmdlineUserArgs().Contains("--no-evenings");

    public static List<string> LoadEvenings(bool again = false)
    {
        var errs = new List<string>(); if (_sitRead && !again) return errs;
        _sitRead = true; SitPairs.Clear(); SitSays.Clear();
        if (!FileAccess.FileExists(EveningsPath)) { errs.Add(EveningsPath + " not found"); return errs; }
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(EveningsPath)); var r = doc.RootElement;
        static string S(JsonElement e, string k) => e.GetProperty(k).GetString(); static (string, string) Two(JsonElement e) => (e[0].GetString(), e[1].GetString());
        foreach (var p in r.GetProperty("pairs").EnumerateArray())
            SitPairs.Add(new(S(p, "id"), S(p, "lane"), S(p, "block"), S(p, "who"), S(p, "square"), p.GetProperty("bench").GetInt32(), p.GetProperty("turn").GetInt32(), p.GetProperty("later").EnumerateArray().Select(Two).ToArray(), Two(p.GetProperty("visit"))));
        foreach (var s in r.GetProperty("says").EnumerateObject()) SitSays[s.Name] = s.Value.GetString();
        Load(); LoadHomes();
        foreach (var p in SitPairs)
        {
            if (HomeDefs.All(h => h.Id != p.Lane)) errs.Add($"{p.Id}: nobody called {p.Lane} lives in the lanes");
            if (CityWorks.BlockOf(p.Block)?.Person(p.Who) == null) errs.Add($"{p.Id}: no {p.Who} on {p.Block}");
            if (Squares.All(q => q.Id != p.Square)) errs.Add($"{p.Id}: no square {p.Square}");
            if (!FileAccess.FileExists($"res://data/dialogue/{p.Talk}.json")) errs.Add($"{p.Id}: no talk {p.Talk}");
        }
        return errs;
    }

    // ------------------------------------------------------------------ who is where
    /// <summary>Where a pair is now: "bench" (on the square), "visit" (at the lane house's table) or "" (each at home).</summary>
    public static string PlanOf(SitPair p)
    {
        if (SitOff || Off || !CityWorks.Homed(p.Block, p.Who) || Errand is { } e && (e.Giver == p.Lane || e.To == p.Lane)) return "";
        float h = CityClock.Hour; bool bench = (CityClock.Day + p.Turn) % 2 == 0;
        if (bench) return !Wet && h >= Constants.SitFrom && h < Constants.SitTo ? "bench" : "";
        return p.Friends && h >= Constants.VisitFrom && h < Constants.VisitTo ? "visit" : "";
    }
    /// <summary>Is somebody from a rebuilt block out with a friend just now?</summary>
    public static bool BlockOut(string who) { LoadEvenings(); foreach (var p in SitPairs) if (p.Who == who) return PlanOf(p).Length > 0; return false; }
    static bool LaneOut(string id) { foreach (var p in SitPairs) if (p.Lane == id) return PlanOf(p) == "bench"; return false; }
    public static bool HasFriend(string who) { LoadEvenings(); foreach (var p in SitPairs) if (p.Who == who && p.Friends) return true; return false; }

    // ------------------------------------------------------------------ the bench
    public sealed class Sitter
    {
        public SitPair Pair; public string Id = "", State = "sit";   // coming, sit, leaving, visit
        public int Slot; public Node3D Body; public Vector3 Pos, Seat, Face; public readonly Queue<Vector3> Way = new(); public float Down;
        public bool Lane => Slot == 0;
    }
    public readonly List<Sitter> Sitters = new();
    readonly HashSet<string> _benchSeen = new(); SitPair _sitTalk; float _sitClock; int _sitSaid;
    const float BenchTop = 0.71f;

    static float BenchAngle(int bench) => bench * Mathf.Pi * 0.5f + 0.5f;
    static Transform3D BenchFrame(SitPair p)
    {
        var q = Squares.First(s => s.Id == p.Square); float a = BenchAngle(p.Bench);
        return new(new Basis(Vector3.Up, -a - Mathf.Pi * 0.5f), OnRim(q, a, SquareR * 0.74f) with { Y = 0.23f });
    }
    public static Vector3 BenchSeat(SitPair p, int slot) => BenchFrame(p) * new Vector3(slot == 0 ? -0.68f : 0.28f, 0f, 0.02f);

    /// <summary>From a lane's mouth across the square to the bench, in city metres: round the middle, never through it.</summary>
    public static List<Vector3> WayToBench(SitPair p, int slot)
    {
        var q = Squares.First(s => s.Id == p.Square); var mid = new Vector2(q.X, q.Z); var mouths = new List<List<Vector2>>();
        foreach (var l in Lanes)
            for (int i = 0; i < l.Points.Count; i++)
            {
                if (l.Points[i].DistanceTo(mid) >= SquareR + 1f) continue;
                foreach (int way in new[] { -1, 1 })
                {
                    if (i + way < 0 || i + way >= l.Points.Count || l.Points[i + way].DistanceTo(mid) < SquareR + 1f) continue;
                    var run = new List<Vector2>(); float far = 0f; var last = l.Points[i];
                    for (int j = i + way; j >= 0 && j < l.Points.Count && far < Constants.LaneFolkSee * 0.7f; j += way)
                    {
                        float leg = last.DistanceTo(l.Points[j]), room = Constants.LaneFolkSee * 0.7f - far; run.Add(leg > room ? last.Lerp(l.Points[j], room / leg) : l.Points[j]); far += leg; last = l.Points[j];
                    }
                    mouths.Add(run);
                }
            }
        var f = BenchFrame(p); float to = BenchAngle(p.Bench); var way0 = new List<Vector3>(); float a = to;
        if (mouths.Count > 0)
        {
            var m = mouths[(slot + p.Turn) % mouths.Count]; a = (m[0] - mid).Angle(); m.Reverse();
            way0.AddRange(m.Select(v => new Vector3(v.X, Floor, v.Y))); way0.Add(OnRim(q, a, SquareR * 0.95f) with { Y = 0.23f });
        }
        float turn = Mathf.AngleDifference(a, to); int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(turn) / 0.45f));
        for (int i = 0; i <= steps; i++) way0.Add(OnRim(q, a + turn * i / steps, SquareR * 0.46f) with { Y = 0.23f });
        way0.Add(f * new Vector3(slot == 0 ? -0.68f : 0.28f, 0f, 0.62f));
        return way0;
    }

    Node3D SitBody(SitPair p, int slot)
    {
        if (slot == 0) { var h = HomeDefs.First(x => x.Id == p.Lane); string d = Houses[h.House].District; return LivingBodies.FolkReady(CrowdLooks.OffWork(h.Job), d, h.Seed) ? Dressed(CrowdLooks.OffWork(h.Job), d, h.Seed, "Sit_" + p.Lane) : null; }
        var b = CityWorks.BlockOf(p.Block); var n = b.Person(p.Who); return LivingBodies.FolkReady(CrowdLooks.OffWork(n.Job), b.District, n.Seed) ? Dressed(CrowdLooks.OffWork(n.Job), b.District, n.Seed, "Sit_" + p.Who) : null;
    }

    void SitRoll(Vector3 me)
    {
        foreach (var p in SitPairs)
        {
            string plan = PlanOf(p); var here = Sitters.Where(s => s.Pair == p).ToList(); var f = BenchFrame(p); bool near = Flat(f.Origin, me) < Constants.LaneFolkSee; bool talking = _sitTalk == p;
            foreach (var s in here)
            {
                if (s.State == "visit") { var r0 = ResidentOf(p.Lane); if (r0 == null || Flat(s.Pos, me) > Constants.LaneFolkSee * 1.25f || plan != "visit" && r0.Home.Swing <= 0f) Gone(s); continue; }
                if (Flat(s.Pos, me) > Constants.LaneFolkSee * 1.4f || s.State == "leaving" && s.Way.Count == 0) { Gone(s); continue; }
                if (plan != "bench" && s.State != "leaving" && !talking) { s.State = "leaving"; s.Way.Clear(); var way = WayToBench(p, s.Slot); way.Reverse(); foreach (var v in way) s.Way.Enqueue(v); }
            }
            if (plan == "bench" && near)
                for (int slot = 0; slot < 2; slot++)
                {
                    if (here.Any(s => s.Slot == slot)) continue; if (SitBody(p, slot) is not { } body) break;
                    var s = new Sitter { Pair = p, Slot = slot, Id = slot == 0 ? p.Lane : p.Who, Body = body, Seat = BenchSeat(p, slot), Face = f.Basis * new Vector3(slot == 0 ? 0.38f : -0.38f, 0f, 1f) };
                    if (_benchSeen.Contains(p.Id)) { var way = WayToBench(p, slot); s.State = "coming"; s.Pos = way[0]; foreach (var v in way.Skip(1)) s.Way.Enqueue(v); Turn(body, way.Count > 1 ? way[1] - way[0] : s.Face, 99f); }
                    else { s.Pos = s.Seat; s.Down = 1f; Turn(body, s.Face, 99f); }
                    body.Position = s.Pos; Sitters.Add(s); break;   // one a roll
                }
            else if (plan == "visit" && here.Count == 0 && ResidentOf(p.Lane) is { } r && Flat(r.Frame.Origin, me) < Constants.LaneFolkSee && r.Home.Swing <= 0f && r.At == "table" && r.Way.Count == 0 && SitBody(p, 1) is { } guest)
            {   // they came before you did: nobody appears in a room somebody is looking into
                var s = new Sitter { Pair = p, Slot = 1, Id = p.Who, Body = guest, State = "visit", Seat = r.Frame * GuestStool, Face = r.Frame.Basis * Vector3.Forward, Down = 1f }; s.Pos = s.Seat; guest.Position = s.Pos; guest.Visible = false; Turn(guest, s.Face, 99f); Sitters.Add(s);
            }
            // whoever was in sight of the empty bench sees them walk up to it
            if (near && plan != "bench") _benchSeen.Add(p.Id); else if (!near) _benchSeen.Remove(p.Id);
        }
        void Gone(Sitter s) { s.Body?.QueueFree(); Sitters.Remove(s); }
    }
    static readonly Vector3 GuestStool = new(BlockLook.HomeTable.X, HomeFloor, BlockLook.HomeTable.Z + 0.92f);

    void SitTick(float d, Vector3 me)
    {
        if (SitOff) return; LoadEvenings(); _sitClock += d;
        if (_sitTalk != null && _kit is { Talk.Running: false }) { var p = _sitTalk; _sitTalk = null; SitOver(p); }
        foreach (var s in Sitters)
        {
            if (s.State == "visit") { s.Body.Visible = ResidentOf(s.Pair.Lane)?.Home.Swing > 0f; Show(s.Body, "sit_eat"); continue; }
            if (s.State == "sit" && Scared(s.Pos)) { s.State = "leaving"; var way = WayToBench(s.Pair, s.Slot); way.Reverse(); foreach (var v in way) s.Way.Enqueue(v); }
            bool walking = false;
            if (s.State == "leaving" && s.Down > 0f) { s.Down = Mathf.Max(0f, s.Down - d * 2f); }   // up first
            else if (s.Way.Count > 0) { walking = Step(s.Body, ref s.Pos, s.Way.Peek(), Constants.LaneFolkWalk, d); if (!walking) { s.Way.Dequeue(); walking = s.Way.Count > 0; if (!walking && s.State == "coming") s.State = "sit"; } }
            else if (s.State == "sit") { s.Down = Mathf.Min(1f, s.Down + d * 1.6f); s.Pos = s.Pos.MoveToward(s.Seat, d * 0.9f); Turn(s.Body, s.Face, d * 6f); }
            s.Body.Position = s.Pos;
            // one talks while the other listens, and they change over
            bool both = Sitters.Count(o => o.Pair == s.Pair && o.State == "sit") == 2, mine = (int)(_sitClock / 4.5f + s.Pair.Turn) % 2 == s.Slot;
            Show(s.Body, walking ? "walk" : s.State == "sit" && s.Down > 0.1f ? both && mine ? "sit_talk" : "sit" : "idle");
        }
    }

    // ------------------------------------------------------------------ sitting with them
    static string FirstOf(SitPair p, string id) => (id == p.Lane ? HomeDefs.First(h => h.Id == id).Name : CityWorks.BlockOf(p.Block).Person(p.Who).Name).Split(' ')[0];
    /// <summary>The pair in reach that is sitting, or null.</summary>
    SitPair SatNear(Vector3 me) => Sitters.Where(s => s.State == "sit" && s.Down >= 1f && Flat(s.Pos, me) < Constants.SitReach && Mathf.Abs(me.Y - s.Pos.Y) < 2.5f && Sitters.Count(o => o.Pair == s.Pair && o.State == "sit" && o.Down >= 1f) == 2).MinBy(s => Flat(s.Pos, me))?.Pair;
    Sitter GuestNear(Vector3 me) => Sitters.FirstOrDefault(s => s.State == "visit" && s.Body.Visible && Flat(s.Pos, me) < 1.6f && HomeWith(me) is { } r && r.Def.Id == s.Pair.Lane && !CanShare(r));

    string SitPrompt(Vector3 me) => SatNear(me) is { } p ? string.Format(SitSays["sit"], FirstOf(p, p.Lane), FirstOf(p, p.Who)) : GuestNear(me) is { } g ? string.Format(HomeSays["talk"], FirstOf(g.Pair, g.Id)) : "";

    bool SitUse(Vector3 me)
    {
        if (SatNear(me) is { } p)
        {
            if (!p.Friends) { _kit.Talk.Start(p.Talk); if (_kit.Talk.Running) _sitTalk = p; return true; }
            var (who, line) = p.Later[_sitSaid++ % p.Later.Length]; Tell($"{FirstOf(p, who)}: {line}"); return true;
        }
        if (GuestNear(me) is { } g) { Tell($"{FirstOf(g.Pair, g.Pair.Visit.who)}: {g.Pair.Visit.line}"); return true; }
        return false;
    }

    void SitOver(SitPair p)
    {
        if (!p.Friends) return;
        CityClock.Advance(Constants.SitMinutes); Remiris.Audio.AudioHooks.Play("ui_buy"); Tell(string.Format(SitSays["friends"], FirstOf(p, p.Lane), FirstOf(p, p.Who)));
    }
}
