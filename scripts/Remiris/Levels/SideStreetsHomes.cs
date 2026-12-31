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
using Remiris.World;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31. Eighteen of the lane houses are somebody's (data/world/lane_homes.json, written by tools/gen_lane_homes.py):
/// two in each of the nine districts, with the same room and door as the homes on the rebuilt blocks. Whoever lives there is at the
/// door or the bench by day or out on an errand (SideStreetsDay.cs), at the table in the evening and asleep at night. Nine of them have a small job
/// (SideStreetsJobs.cs); whoever has been helped shares their table once a day.</summary>
public partial class SideStreets
{
    public const string HomesPath = "res://data/world/lane_homes.json";
    public sealed record HomeDef(string Id, int House, string Name, string Trade, string Job, string Look, bool She, string[] Lines)
    {
        /// <summary>What they say about their day and their street: before, morning, noon, full (SideStreetsDay.cs).</summary>
        public Dictionary<string, string> Day = new();
        int _seed = -1;
        /// <summary>The body this person has: the house's own draw, or the next one that fits how the others speak of them.</summary>
        public int Seed { get { if (_seed < 0) { string d = Houses[House].District; _seed = 900 + House; for (int i = 0; i < 24; i++) if (CrowdLooks.For(Job, d, 900 + House + i).Woman == She) { _seed = 900 + House + i; break; } } return _seed; } }
    }
    public static readonly List<HomeDef> HomeDefs = new();
    public static readonly Dictionary<string, string> HomeSays = new();
    static bool _homesRead;

    public static List<string> LoadHomes(bool again = false)
    {
        var errs = new List<string>(); if (_homesRead && !again) return errs;
        _homesRead = true; HomeDefs.Clear(); HomeSays.Clear(); Jobs.Clear(); _routes.Clear(); _dayWays.Clear(); _days.Clear();
        if (!FileAccess.FileExists(HomesPath)) { errs.Add(HomesPath + " not found"); return errs; }
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(HomesPath)); var r = doc.RootElement;
        static string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) ? v.GetString() : ""; static string[] L(JsonElement e, string k) => e.TryGetProperty(k, out var v) ? v.EnumerateArray().Select(x => x.GetString()).ToArray() : Array.Empty<string>();
        static float F(JsonElement e, string k) => e.TryGetProperty(k, out var v) ? v.GetSingle() : 0f; static bool B(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.GetBoolean();
        foreach (var h in r.GetProperty("homes").EnumerateArray()) HomeDefs.Add(new(S(h, "id"), h.GetProperty("house").GetInt32(), S(h, "name"), S(h, "trade"), S(h, "job"), S(h, "look"), B(h, "she"), L(h, "lines")) { Day = h.TryGetProperty("day", out var dy) ? dy.EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetString()) : new() });
        foreach (var j in r.GetProperty("jobs").EnumerateArray()) Jobs.Add(new(S(j, "id"), S(j, "kind"), S(j, "rule"), S(j, "giver"), S(j, "to"), (int)F(j, "marks"), (int)F(j, "pay"), F(j, "seconds"), S(j, "thing"), S(j, "name"), S(j, "tell"), S(j, "back"), S(j, "fail"), S(j, "again"), B(j, "shy"), B(j, "sneak"), B(j, "night"), L(j, "foes"))
        {
            Stage = (int)F(j, "stage"), Places = j.TryGetProperty("places", out var ps) ? ps.EnumerateArray().Select(p => new JobPlace(p.TryGetProperty("yard", out var y) ? y.GetInt32() : -1, S(p, "square"), S(p, "name"), S(p, "no"))).ToArray() : Array.Empty<JobPlace>(),
            Stops = j.TryGetProperty("stops", out var ss) ? ss.EnumerateArray().Select(p => new JobStop(S(p, "name"), p.GetProperty("at").GetInt32(), S(p, "clue"), S(p, "done"))).ToArray() : Array.Empty<JobStop>(),
        });
        foreach (var s in r.GetProperty("says").EnumerateObject()) HomeSays[s.Name] = s.Value.GetString();
        Load();
        foreach (var h in HomeDefs) foreach (var k in new[] { "before", "morning", "noon", "full" }) if (!h.Day.ContainsKey(k)) errs.Add($"lane home {h.Id}: no words for {k}");
        foreach (var h in HomeDefs) if (h.House < 0 || h.House >= Houses.Count) errs.Add($"lane home {h.Id}: no house {h.House}");
        foreach (var j in Jobs)
        {
            if (HomeDefs.All(h => h.Id != j.Giver) || j.To.Length > 0 && HomeDefs.All(h => h.Id != j.To)) errs.Add($"lane job {j.Id}: nobody called {j.Giver} or {j.To}");
            foreach (var p in j.Places) if (p.Square.Length > 0 ? Squares.All(q => q.Id != p.Square) : p.Yard < 0 || p.Yard >= Yards.Count) errs.Add($"lane job {j.Id}: no place {p.Yard}{p.Square}");
            if (j.Kind == "round" && (j.Stops.Length == 0 || j.Stops.Any(s => s.At < 0 || s.At >= j.Places.Length))) errs.Add($"lane job {j.Id}: a thing belongs nowhere");
            foreach (var t in new[] { j.Ask, j.End }) { var te = new List<string>(); if (Dialogue.Load(t, te) == null || te.Count > 0) errs.Add($"{t}: {string.Join("; ", te)}"); }
        }
        return errs;
    }

    public sealed class Resident : Stroller
    {
        public HomeDef Def; public Box House; public DistrictBlock.Home Home; public BlockLook.Style Style; public Vector3 Goal; public readonly Queue<Vector3> Way = new();
        public string At = ""; public float Pause, Sit; public int Turn; public bool Greeted;
        public string First => Def.Name.Split(' ')[0];
        /// <summary>12/31: a family that comes back with its district (SideStreetsReturn.cs), and whoever else lives with this one.</summary>
        public Family Fam; public Node3D Other; public Vector3 OtherAt; public int OtherSaid; public bool Settled;
        /// <summary>The house's own frame: front +Z, the door in the middle of the front.</summary>
        public Transform3D Frame;
    }
    public readonly List<Resident> Residents = new();
    public Resident ResidentOf(string id) => Residents.FirstOrDefault(r => r.Def.Id == id);
    public static bool HomesOff => OS.GetCmdlineUserArgs().Contains("--no-lane-homes");

    // ------------------------------------------------------------------ the houses
    /// <summary>The frame of an open house: its front stands where the closed one's did.</summary>
    static Transform3D OpenFrame(Box h) { var b = new Basis(Vector3.Up, Mathf.DegToRad(h.Yaw)); return new(b, new Vector3(h.X, 0f, h.Z) + b * new Vector3(0f, 0f, h.D * 0.5f - 4.5f)); }

    /// <summary>Raises house number <paramref name="no"/> as a home, its shell drawn with the lane's others. False: it is one of the closed ones.</summary>
    bool RaiseOpen(int no, Box h, Func<Vector3, Mason> piece)
    {
        var kin = FamilyAt(no); if (HomesOff || (HomeDefs.FirstOrDefault(d => d.House == no) ?? kin?.Def) is not { } def) return false;
        var s = BlockLook.Of(h.District); int seed = 1000 + no * 7; float tall = BlockLook.Tall(s, seed); var at = OpenFrame(h);
        var m = piece(at.Origin); m.Lit = LightsOf(no); m.Frame(at, () => BlockLook.House(m, s, seed, tall, open: true)); m.Lit = null;
        var f = new Node3D { Name = "LaneHome_" + def.Id }; AddChild(f); f.Transform = at;
        var home = DistrictBlock.RaiseHome(f, s, tall, 70f); home.Leaf.AddToGroup("no_batch");
        (kin == null ? Residents : Kin).Add(new Resident { Fam = kin, Def = def, House = h, Home = home, Style = s, Frame = at, Job = def.Job, District = h.District, Seed = def.Seed, Label = "Resident_" + def.Id, Square = SquareOf(def.Id) }); return true;
    }

    // ------------------------------------------------------------------ the people
    const float HomeFloor = 0.235f, Wake = 6.5f;
    /// <summary>The hour somebody turns the lamp out: late for anyone who lies awake over what comes at night.</summary>
    public static float BedOf(string id) => id is "tolly" || Jobs.Any(j => j.Night && j.Giver == id && StateOf(j) < Done) ? 28.5f : 23f;
    public bool Awake(Resident r) => Open(CityClock.Hour, Wake, BedOf(r.Def.Id)) || Within(r, _me);
    static bool Within(Resident r, Vector3 local) { var l = r.Frame.AffineInverse() * local; return Mathf.Abs(l.X) < 4.7f && Mathf.Abs(l.Z) < 4.3f && l.Y > -1f && l.Y < r.Home.First; }
    public Resident HomeWith(Vector3 local) => Lived_.FirstOrDefault(r => Within(r, local));
    static Vector3 Door(Resident r) => r.Frame * new Vector3(0f, Floor, 5.6f);
    Vector3 _me;
    static readonly Vector3 OwnStool = new(BlockLook.HomeTable.X, HomeFloor, BlockLook.HomeTable.Z - 0.92f);

    /// <summary>From the door out to the lane and along it toward the square, as far as anybody looks.</summary>
    static List<Vector3> OutWay(Resident r)
    {
        var door = Door(r); var (l, seg, at) = NearestLane(new(door.X, door.Z)); var way = new List<Vector3> { new(at.X, Floor, at.Y) }; if (l == null) return way;
        var q = SitPairs.FirstOrDefault(p => p.Lane == r.Def.Id) is { } pair ? Squares.First(s => s.Id == pair.Square) : null; var to = q == null ? at : new Vector2(q.X, q.Z);
        bool on = l.Points[^1].DistanceTo(to) < l.Points[0].DistanceTo(to); float left = Constants.LaneFolkSee * 0.9f; var last = at;
        for (int i = on ? seg + 1 : seg; i >= 0 && i < l.Points.Count && left > 0f; i += on ? 1 : -1) { float leg = last.DistanceTo(l.Points[i]); var p = leg > left ? last.Lerp(l.Points[i], left / leg) : l.Points[i]; way.Add(new(p.X, Floor, p.Y)); left -= leg; last = l.Points[i]; }
        return way;
    }

    static Vector3 StandAt(Resident r, string at) => r.Frame * (at switch { "bench" => new Vector3(-3.05f, HomeFloor, -2.35f), "table" => BlockLook.HomeSeat with { Y = HomeFloor }, "out" => r.Frame.AffineInverse() * OutWay(r)[^1], _ => new Vector3(1.35f, Floor, r.House.District == "lumen_ring" ? 6.7f : 5.75f) });   // the Ring's houses have an arcade: out in front of its pier
    static Vector3 FaceAt(Resident r, string at) => r.Frame.Basis * (at switch { "bench" => Vector3.Left, _ => Vector3.Back });

    void Send(Resident r, string at)
    {
        if (r.At == at) return; string was = r.At; bool back = false, from = r.At is "bench" or "table", into = at is "bench" or "table"; r.At = at; r.Way.Clear();
        Vector3 G(float x, float z, float y) => r.Frame * new Vector3(x, y, z);
        if (from) r.Way.Enqueue(G(-0.25f, -1.6f, HomeFloor));
        if (from && !into) { r.Way.Enqueue(G(0f, 3.2f, HomeFloor)); r.Way.Enqueue(G(0f, 5.7f, Floor)); }
        if (!from && into) { r.Way.Enqueue(G(0f, 5.7f, Floor)); r.Way.Enqueue(G(0f, 3.2f, HomeFloor)); r.Way.Enqueue(G(-0.25f, -1.6f, HomeFloor)); }
        if (was == "out") foreach (var p in OutWay(r).AsEnumerable().Reverse().Skip(1).Concat(r.Way).ToList()) { if (!back) { r.Way.Clear(); back = true; } r.Way.Enqueue(p); }
        if (at == "out") { foreach (var p in OutWay(r)) r.Way.Enqueue(p); return; }
        r.Way.Enqueue(StandAt(r, at));
    }

    /// <summary>Where they would be at this hour.</summary>
    string PlaceNow(Resident r)
    {
        if (_foes.Count > 0 && Errand is { Kind: "guard" } g && g.Giver == r.Def.Id) return "table";   // indoors while it goes on outside
        if (r.Fam != null && CityClock.Hour is >= Constants.ReturnFrom and < Constants.ReturnTo && MovingIn(r.Def.House) && !Within(r, _me)) return "door";
        if (Within(r, _me)) return r.At is "" or "door" ? "table" : r.At;   // with a guest in, they stay in
        if (LaneOut(r.Def.Id)) return "out";   // 12/31: on a bench on the square (SideStreetsEvenings.cs)
        float h = CityClock.Hour; if (h is < 8f or > 18.5f) return "table";
        return r.Fam != null ? r.Turn % 3 == 1 ? "door" : "table" : r.Turn % 3 == 2 ? "bench" : "door";   // a family's bench is the other one's
    }

    void HomesTick(float d, Vector3 me)
    {
        _me = me;
        foreach (var r in Lived_)
        {
            if (DayTick(r, d, me)) { if (r.Fam != null) OtherTick(r, Flat(r.Frame.Origin, me) < Constants.LaneFolkSee, me, d); DistrictBlock.SwingDoor(r.Home, false, d); continue; }
            float far = Flat(r.Frame.Origin, me); bool near = far < Constants.LaneFolkSee, awake = near && Awake(r), inside = near && Within(r, me);
            bool show = near && awake; if (show && r.Body == null)
            {
                if (!LivingBodies.FolkReady(CrowdLooks.OffWork(r.Def.Job), r.House.District, r.Def.Seed)) continue;
                r.Body = Dressed(CrowdLooks.OffWork(r.Def.Job), r.House.District, r.Def.Seed, "Resident_" + r.Def.Id); r.At = PlaceNow(r); r.Way.Clear(); r.Pos = StandAt(r, r.At); r.Pause = 20f; Turn(r.Body, FaceAt(r, r.At), 99f);
            }
            if (r.Body != null && !near) { Undress(r); r.At = ""; }
            bool open = inside || awake && (Flat(Door(r), me) < Constants.HomeDoorReach || r.Body != null && r.Way.Count > 0 && Flat(Door(r), r.Pos) < 2.6f);
            if (r.Fam != null && r.Home.Room != null && r.Home.Swing <= 0f && r.Settled != Settled(r)) { r.Home.Room.QueueFree(); r.Home.Room = null; }
            if (near && open) { if (r.Home.Room == null) r.Settled = Settled(r); DistrictBlock.Furnish(r.Home, r.Style, r.Def.Look, r.Fam != null ? r.Settled : Helped(r), 340 + r.Def.House); }
            DistrictBlock.SwingDoor(r.Home, open, d); if (r.Fam != null) OtherTick(r, near, me, d);
            if (r.Body == null) continue;
            r.Body.Visible = show && (r.At != "out" || r.Way.Count > 0) && (r.At == "door" || r.Way.Count > 0 || r.Home.Swing > 0f);   // behind a shut door nobody is drawn
            if (inside && !r.Greeted && r.Body.Visible) { r.Greeted = true; if (r.Fam == null && !Helped(r) && Errand == null) Tell(string.Format(HomeSays["guest"], r.First)); }
            r.Walking = false;
            if (r.Way.Count > 0) { r.Walking = Step(r.Body, ref r.Pos, r.Way.Peek(), Constants.LaneFolkWalk, d); if (!r.Walking) { r.Way.Dequeue(); r.Walking = r.Way.Count > 0; } }
            else
            {
                if ((r.Pause -= d) <= 0f) { r.Pause = 26f + r.Def.House % 9; r.Turn++; }
                if (_kit is { BlocksHeld: false }) Send(r, PlaceNow(r));
                bool talks = Flat(r.Pos, me) < 3.6f; Turn(r.Body, talks ? me - r.Pos : FaceAt(r, r.At), d * 4f);
            }
            bool down = r.At == "table" && r.Way.Count == 0; r.Sit = Mathf.MoveToward(r.Sit, down ? 1f : 0f, d * 1.8f);   // 12/31: they sit at their table
            r.Body.Position = r.Pos.Lerp(r.Frame * OwnStool, r.Sit); if (r.Sit > 0.1f) { Turn(r.Body, FaceAt(r, "table"), 99f); Show(r.Body, Sitters.Any(s => s.State == "visit" && s.Pair.Lane == r.Def.Id) ? "sit_talk" : "sit_eat"); continue; }
            r.Call = Mathf.Max(0f, r.Call - d); Show(r.Body, r.Walking ? "walk" : r.Call > 0f ? "shout" : r.At == "bench" && Flat(r.Pos, me) > 3.6f ? "work" : "idle");
        }
        JobTick(d, me);
    }

    void Tell(string line) { if (Player is { } p && line.Length > 0) p.Post(line); }

    // ------------------------------------------------------------------ talk and table
    /// <summary>Has the player done something for whoever lives here (or for the one they care about)?</summary>
    public static bool Helped(Resident r) => r.Fam != null || Jobs.Any(j => StateOf(j) >= Done && (j.Giver == r.Def.Id || j.To == r.Def.Id));
    static string TableKey(string id) => "lanes.table." + id;
    public bool CanShare(Resident r) => Helped(r) && r.At == "table" && r.Way.Count == 0 && WorldState.GetInt(TableKey(r.Def.Id), 0) != CityClock.Day;
    Resident TableBy(Vector3 me) => HomeWith(me) is { Body.Visible: true } r && CanShare(r) && Flat(r.Frame * BlockLook.HomeTable, me) < Constants.HomeTableReach ? r : null;
    Resident ResidentNear(Vector3 me) => Lived_.Where(r => r.With == null && r.Body is { Visible: true } && Flat(r.Pos, me) < Constants.BlockUseReach && Mathf.Abs(me.Y - r.Pos.Y) < 2f).MinBy(r => Flat(r.Pos, me));
    Resident SleeperNear(Vector3 me) => Lived_.FirstOrDefault(r => Flat(Door(r), me) < 2.2f && !Awake(r));

    string HomePrompt(Vector3 me)
    {
        if (JobPrompt(me) is { Length: > 0 } jp) return jp;
        if (GoerFirst(me) is { } g) return string.Format(HomeSays["talk"], g.First);
        if (OtherNear(me) is { } o) return string.Format(HomeSays["talk"], o.Fam.With.First);
        if (ResidentNear(me) is { } r)
        {
            if (TalkFor(r).Length == 0 && TableBy(me) == r) return string.Format(HomeSays["eat"], r.First);
            return OfferOf(r) != null && Errand == null ? string.Format(HomeSays["job"], r.First) : string.Format(HomeSays["talk"], r.First);
        }
        return TableBy(me) is { } t ? string.Format(HomeSays["eat"], t.First) : "";
    }

    bool HomeUse(Vector3 me)
    {
        if (JobUse(me)) return true;
        if (GoerFirst(me) is { } g) { g.Hold = 6f; Tell($"{g.First}: {LineOf(g)}"); return true; }
        if (OtherNear(me) is { } o) { Tell($"{o.Fam.With.First}: {(o.OtherSaid % 3 == 1 ? HintOf(o) : null) ?? o.Fam.With.Lines[1 + o.OtherSaid++ % (o.Fam.With.Lines.Length - 1)]}"); return true; }
        var r = ResidentNear(me);
        if (r != null && TalkFor(r) is { Length: > 0 } talk) { _kit.Talk.Start(talk); _talkId = _kit.Talk.Running ? talk : ""; _talkJob = Errand ?? OfferOf(r); return true; }
        if (TableBy(me) is { } t && Player is { } pl)
        {
            WorldState.Set(TableKey(t.Def.Id), CityClock.Day); pl.Health.Heal(9999f); CityClock.Advance(Constants.HomeMealMinutes); Tell(string.Format(HomeSays["ate"], t.First)); return true;
        }
        if (r != null && ThingNow is { } thing && Errand.Giver == r.Def.Id) { Tell(string.Format(HomeSays["still"], r.First, thing.Clue)); return true; }
        if (r != null) { r.Hold = 6f; Tell($"{r.First}: {LineOf(r)}"); return true; }
        if (OutNear(me) is { } gone) { Tell(string.Format(HomeSays["out"], gone.First)); return true; }
        if (SleeperNear(me) != null) { Tell(HomeSays["asleep"]); return true; }
        return false;
    }
}
