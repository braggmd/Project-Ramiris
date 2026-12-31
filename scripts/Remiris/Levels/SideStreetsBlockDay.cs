using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Art;
using Remiris.Characters;
using Remiris.Shared;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31. The people of the rebuilt blocks go out into their district too: each of them takes one walk a day down to
/// its nearest small square, in turn for water, a meal and the counter, so a street never empties at once and a fuller district is
/// a busier one. They leave by the end of their street (DistrictBlock) and are carried from there by the same walk as the lane neighbours
/// (SideStreetsDay.cs). Whoever walks a beat, sits with a friend or has a guest stays with that; rain or a fright sends them home.
/// The ways: data/world/block_ways.json (Debug/BlockWays.cs). The lines: data/world/block_day.json (tools/gen_block_day.py).</summary>
public partial class SideStreets
{
    public const string BlockWaysPath = "res://data/world/block_ways.json", BlockDayPath = "res://data/world/block_day.json";
    static readonly Dictionary<string, (int End, Spot Square, List<Vector2> Way)> _blockWays = new(); static readonly Dictionary<string, string> _outSays = new();
    static readonly Dictionary<(string who, int cart), (List<Vector3> way, float len)> _goWays = new(); static readonly Dictionary<(string who, int kind), Trip> _goTrips = new();
    static bool _blockDayRead;
    public static readonly string[] TripKinds = { "morning", "noon", "trade" };

    public static List<string> LoadBlockDay(bool again = false)
    {
        var errs = new List<string>(); if (_blockDayRead && !again) return errs; _blockDayRead = true; _blockWays.Clear(); _outSays.Clear(); _goWays.Clear(); _goTrips.Clear(); Load(); LoadHomes(); CityWorks.BlockOf("");
        foreach (string p in new[] { BlockWaysPath, BlockDayPath }) if (!FileAccess.FileExists(p)) { errs.Add(p + " not found"); return errs; }
        using (var doc = JsonDocument.Parse(FileAccess.GetFileAsString(BlockWaysPath)))
            foreach (var w in doc.RootElement.GetProperty("ways").EnumerateObject())
                _blockWays[w.Name] = (w.Value.GetProperty("end").GetInt32(), Squares.FirstOrDefault(q => q.Id == w.Value.GetProperty("square").GetString()), w.Value.GetProperty("way").EnumerateArray().Select(p => new Vector2(p[0].GetSingle(), p[1].GetSingle())).ToList());
        using (var doc = JsonDocument.Parse(FileAccess.GetFileAsString(BlockDayPath))) foreach (var s in doc.RootElement.GetProperty("out").EnumerateObject()) _outSays[s.Name] = s.Value.GetString();
        foreach (var b in CityWorks.Blocks)
        {
            if (!_blockWays.TryGetValue(b.Id, out var w) || w.Square == null || w.Way.Count < 2) errs.Add("block day: no way from " + b.Id);
            else if (w.Square.District != b.District) errs.Add($"block day: {b.Id} goes to another district's square");
            foreach (var p in b.People) if (!_outSays.ContainsKey(p.Id)) errs.Add("block day: nothing to say, " + p.Id);
        }
        return errs;
    }
    public static int EndOf(string block) => _blockWays.TryGetValue(block, out var w) ? w.End : 0;
    public static Spot BlockSquare(string block) => _blockWays.TryGetValue(block, out var w) ? w.Square : null;
    static CityWorks.CityBlock BlockWith(string who) => CityWorks.Blocks.FirstOrDefault(b => b.Person(who) != null);

    static int NoOf(CityWorks.CityBlock b, string who) { int no = 0; foreach (var p in b.People) { if (p.Id == who) break; no++; } return no; }

    // ------------------------------------------------------------------ the way
    /// <summary>From the end of the street to the middle of the square (-1), its food cart (0) or its counter (1), in city metres. Everybody who
    /// can be there at once has a spot of their own.</summary>
    public static List<Vector3> BlockWay(string who, int cart)
    {
        if (BlockWith(who) is not { } b || !_blockWays.TryGetValue(b.Id, out var w) || w.Square == null) return new();
        var q = w.Square; var mid = new Vector2(q.X, q.Z); var way = w.Way.SkipLast(1).Select(p => new Vector3(p.X, Floor, p.Y)).ToList(); float a = (w.Way[^1] - mid).Angle(), r = cart < 0 ? MiddleOf(q.Kind) + 0.75f : CartR - 1.15f;
        var held = HomeDefs.Concat(Families_.Select(f => f.Def)).Where(h => SquareOf(h.Id) == q).Select(h => WayToSquare(h.Id, cart)).Where(v => v.Count > 0).Select(v => v[^1]).ToList();
        int turn = NoOf(b, who) % 3;   // only whoever goes for the same thing on the same day is ever there with them
        foreach (var o in CityWorks.Blocks.Where(o => BlockSquare(o.Id) == q)) foreach (var p in o.People) { if (p.Id == who) goto mine; if (NoOf(o, p.Id) % 3 == turn) held.Add(BlockWay(p.Id, cart)[^1]); }
    mine:
        float from = cart < 0 ? a : CartAngle(q, cart), to = from;
        for (int i = 0; i < 40; i++) { to = from + (i % 2 == 0 ? 1f : -1f) * (0.2f + i / 2 * 0.12f); var p = OnRim(q, to, r); if (held.All(h => Flat(h, p) > 0.95f)) break; }
        // where they come in a cart may stand: they go along the rim till they are past it
        way.Add(OnRim(q, a, SquareR * 0.95f) with { Y = 0.23f });
        for (int i = 0; i < 2; i++) if (Mathf.AngleDifference(CartAngle(q, i), a) is var off && Mathf.Abs(off) < 0.42f) { float past = CartAngle(q, i) + (off < 0f ? -0.45f : 0.45f); for (int j = 1; j <= 3; j++) way.Add(OnRim(q, Mathf.LerpAngle(a, past, j / 3f), SquareR * 0.95f) with { Y = 0.23f }); a = past; break; }
        way.AddRange(Round(q, a, to)); way.Add(OnRim(q, to, r) with { Y = 0.23f }); return way;
    }

    /// <summary>The walk somebody takes for water (0), a meal (1) or the counter (2).</summary>
    public static Trip BlockTrip(string who, int kind)
    {
        if (_goTrips.TryGetValue((who, kind), out var known)) return known;
        var way = BlockWay(who, kind - 1); float len = 0f; for (int i = 0; i + 1 < way.Count; i++) len += Flat(way[i], way[i + 1]);
        float there = kind switch { 0 => Constants.LaneTripMorning, 1 => Constants.LaneTripNoon, _ => Constants.LaneTripTrade }; var t = new Trip(TripKinds[kind], there, Constants.LaneTripStay, way, len);
        t = t with { There = Mathf.Clamp(there, Constants.BlockUpHour + 0.3f + t.Walk, Constants.SitFrom - 0.1f - t.Stay - t.Walk) };
        return _goTrips[(who, kind)] = way.Count == 0 ? null : t;
    }

    /// <summary>Whose turn it is for what: -1 is a day at home. The counter and the cart only stand once the district has come that far.</summary>
    public static int TurnOf(string who, int day, int stage)
    {
        if (BlockWith(who) is not { } b) return -1;
        int kind = Mathf.PosMod(day + NoOf(b, who), 3); return kind <= CartsAt(stage) ? kind : -1;
    }

    /// <summary>What somebody from a rebuilt block is out for now, or null.</summary>
    public static Trip BlockTripOf(string who)
    {
        if (DayOff || DayHeld || Off || LifeOff || Wet || BlockWith(who) is not { } b || !CityWorks.Homed(b.Id, who) || DistrictPosts.Opened(who) && DistrictPosts.Of(who)?.Kind == "beat") return null;
        float h = CityClock.Hour; if (h < Constants.BlockUpHour || h > Constants.SitFrom) return null;
        int kind = TurnOf(who, CityClock.Day, CityWorks.DistrictStage(b.District)); if (kind < 0 || BlockTrip(who, kind) is not { } t) return null;
        return h >= t.From - Constants.BlockTripLead && h < t.To ? t : null;
    }

    // ------------------------------------------------------------------ out and about
    public sealed class Goer : Stroller { public CityWorks.Neighbour Def; public DistrictBlock Block; public DistrictBlock.Person Person; public bool Seen; public string First => Def.Name.Split(' ')[0]; }
    public readonly List<Goer> Goers = new();
    public Goer GoerOf(string who) => Goers.FirstOrDefault(g => g.Def.Id == who);

    /// <summary>Is somebody out on their walk, or due to go? The street lets them go and takes them back by this.</summary>
    public bool DayWants(string who) => GoerOf(who)?.Out != null || BlockTripOf(who) is { } && !Scared(ToLocal(GoerOf(who)?.Block.EndAt(1) ?? GlobalPosition));
    /// <summary>They have just walked off the end of their street in front of somebody: their walk goes on from there.</summary>
    public void SetOff(string who) { if (GoerOf(who) is { } g) g.Seen = true; }

    void GoersTick(float d, Vector3 me)
    {
        if (Goers.Count == 0) { if (_kit == null || DayOff) return; foreach (var b in _kit.CityBlocks) foreach (var p in b.People) Goers.Add(new Goer { Def = p.Def, Block = b, Person = p, Job = p.Def.Job, Seed = p.Def.Seed, District = b.Data.District, Label = "Goer_" + p.Def.Id, Square = BlockSquare(b.Data.Id) }); }
        foreach (var g in Goers)
        {
            bool out_ = g.Person.Where == "out"; if (g.Out == null && !out_) { if (g.Body != null) Undress(g); continue; }   // the street has them back
            var plan = BlockTripOf(g.Def.Id); if (plan != null && g.Out != null && Scared(g.Pos)) plan = null;
            if (g.Out == null)
            {
                if (plan == null || g.Body != null) continue;
                g.Out = plan; g.Along = g.Seen ? 0f : Mathf.Clamp(plan.Along(CityClock.Hour), 0f, plan.Length);
                if (g.Seen && LivingBodies.FolkReady(CrowdLooks.OffWork(g.Job), g.District, g.Seed) && Flat(plan.Way[0], me) < Constants.LaneFolkSee) { g.Body = Dressed(CrowdLooks.OffWork(g.Job), g.District, g.Seed, g.Label); g.Pos = plan.Way[0]; Turn(g.Body, plan.Way[1] - plan.Way[0], 99f); }
                g.Seen = false;
            }
            Stroll(g, plan, d, me);
        }
    }

    Goer GoerNear(Vector3 me) => Goers.Where(g => g.Out != null && g.Body is { Visible: true } && Flat(g.Pos, me) < Constants.BlockUseReach && Mathf.Abs(me.Y - g.Pos.Y) < 2f).MinBy(g => Flat(g.Pos, me));
    /// <summary>Whoever is nearer is talked to: somebody from a rebuilt block, unless a lane neighbour stands closer.</summary>
    Goer GoerFirst(Vector3 me) => GoerNear(me) is { } g && (ResidentNear(me) is not { } r || Flat(g.Pos, me) < Flat(r.Pos, me)) ? g : null;
    /// <summary>Their own line about being out first, then their work's or their home's in turn.</summary>
    string LineOf(Goer g)
    {
        int n = g.Said++; if (n % 2 == 0 && _outSays.TryGetValue(g.Def.Id, out var o)) return o;
        return n % 4 == 1 && DistrictPosts.LineOf(g.Def.Id) is { Length: > 0 } job ? job : CityWorks.BlockLineOf(g.Block.Data.Id, g.Def.Id);
    }
}
