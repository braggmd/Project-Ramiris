using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.Audio;
using Remiris.Player;
using Remiris.World;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31. Night in the lanes (data/world/lane_night.json).
///   Lamps   a post every couple of dozen metres. At dusk they come on one after another along each lane, more of them the further
///           the district is rebuilt; some go out after the curfew bell. Water, frost or force puts one out until the next dusk and a
///           flame lights any of them. The watch and the foes see by them (StealthWorld.LightGroup).
///   Doors   each closed house has one household, heard through its door in its own hours, always the same one. Anybody can
///           knock; a knock at night carries to the watch (WorldNoise).
/// All the flames together are one draw, and only the nearest few lamps are real lights.</summary>
public partial class SideStreets
{
    public const string NightPath = "res://data/world/lane_night.json";
    public sealed record Household(string Id, string Sound, float From, float To, string[] Lines);
    public static readonly List<Household> Households = new();
    static float[] _litShare = { 1f, 1f, 1f, 1f }; static readonly Dictionary<string, string[]> _doorSays = new();
    static bool _nightRead;
    public static bool NightOff => OS.GetCmdlineUserArgs().Contains("--no-lane-night");

    public static List<string> LoadNight(bool again = false)
    {
        var errs = new List<string>(); if (_nightRead && !again) return errs; _nightRead = true; Households.Clear(); _doorSays.Clear();
        if (!FileAccess.FileExists(NightPath)) { errs.Add(NightPath + " not found"); return errs; }
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(NightPath)); var r = doc.RootElement; static string[] L(JsonElement e) => e.EnumerateArray().Select(x => x.GetString()).ToArray();
        _litShare = r.GetProperty("lit").EnumerateArray().Select(x => x.GetSingle()).ToArray(); if (_litShare.Length != 4) errs.Add("lane night: four shares of lamps, one a stage");
        foreach (var h in r.GetProperty("homes").EnumerateArray()) Households.Add(new(h.GetProperty("id").GetString(), h.GetProperty("sound").GetString(), h.GetProperty("from").GetSingle(), h.GetProperty("to").GetSingle(), L(h.GetProperty("lines"))));
        foreach (var s in r.GetProperty("says").EnumerateObject()) _doorSays[s.Name] = s.Value.ValueKind == JsonValueKind.Array ? L(s.Value) : new[] { s.Value.GetString() };
        foreach (var h in Households) { if (!AudioCatalog.Tones.ContainsKey(h.Sound)) errs.Add("lane night: no sound " + h.Sound); if (h.Lines.Length < 2) errs.Add("lane night: too few lines, " + h.Id); }
        return errs;
    }
    static string DoorSay(string k, int n) => _doorSays.TryGetValue(k, out var l) && l.Length > 0 ? l[Mathf.PosMod(n, l.Length)] : "";

    // ------------------------------------------------------------------ lamps
    public sealed class LaneLamp { public Vector3 At; public string District; public float Dice, On; public bool Late, Lit; public int Out = -9, Fed = -9; }
    public readonly List<LaneLamp> Lamps = new(); MultiMeshInstance3D _flames; readonly List<OmniLight3D> _pool = new(); float _lampT; bool _hearsTouch;
    public int LampsLit { get; private set; }

    /// <summary>Clear spots for posts, at the edge of each lane and out of the way of doors, gates and crossings.</summary>
    static List<(Vector3 at, float share)> LampSpots()
    {
        var all = new List<(Vector3, float)>(); var keep = new List<Vector2>();
        foreach (var h in Houses) { var f = new Vector2(Mathf.Sin(Mathf.DegToRad(h.Yaw)), Mathf.Cos(Mathf.DegToRad(h.Yaw))); keep.Add(new Vector2(h.X, h.Z) + f * (h.D * 0.5f + 1f)); }
        foreach (var y in Yards) { var f = new Vector2(Mathf.Sin(Mathf.DegToRad(y.Yaw)), Mathf.Cos(Mathf.DegToRad(y.Yaw))); keep.Add(new Vector2(y.X, y.Z) + f * (y.D * 0.5f + 1f)); }
        foreach (var l in Lanes)
        {
            float len = LengthOf(l); int n = 0;
            for (float s = 8f; s < len - 6f; s += Constants.LaneLampStep)
                foreach (float shift in new[] { 0f, 2.5f, -2.5f, 5f, -5f, 100f, 102.5f, 97.5f, 105f, 95f })   // 100: the lane's other side
                {
                    var p = Along(l, Mathf.Clamp(s + (shift > 50f ? shift - 100f : shift), 4f, len - 4f), (n % 2 == 0 == shift < 50f ? 1f : -1f) * (Half - 0.3f)); var q = new Vector2(p.X, p.Z);
                    if (Taken(q.X, q.Y, 0.25f) || keep.Any(k => k.DistanceSquaredTo(q) < 2.6f * 2.6f) || Squares.Any(z => new Vector2(z.X, z.Z).DistanceTo(q) < SquareR + 1f) || all.Any(a => Flat(a.Item1, p) < 12f)) continue;
                    if (Lanes.Any(o => o != l && Enumerable.Range(0, o.Points.Count - 1).Any(j => Geometry2D.GetClosestPointToSegment(q, o.Points[j], o.Points[j + 1]).DistanceTo(q) < Half - 0.5f))) continue;   // out in another lane's way; two lanes on one line share their lamps
                    all.Add((p, s / len)); n++; break;
                }
        }
        return all;
    }

    /// <summary>The posts go into the lanes' own meshes; the flames are one mesh for all of them.</summary>
    void RaiseLamps(Func<Vector3, Mason> piece, Action<Vector3, Transform3D, Vector3, Vector3> solid)
    {
        if (NightOff) return; foreach (var e in LoadNight()) GD.PushWarning(e);
        foreach (var (at, share) in LampSpots())
        {
            var d = NearestDistrict(new(at.X, at.Z)); float dice = Mathf.PosMod(Mathf.Sin(at.X * 12.9898f + at.Z * 78.233f) * 43758.547f, 1f);
            Lamps.Add(new LaneLamp { At = at, District = d, Dice = dice, On = 18.1f + share * 0.7f + dice * 0.25f, Late = Mathf.PosMod(dice * 7.3f, 1f) < 0.6f });
            var m = piece(at); m.Frame(new Transform3D(Basis.Identity, at), () => BlockLook.LanePost(m, BlockLook.Of(d))); solid(at, new Transform3D(Basis.Identity, at), new Vector3(0.24f, 3f, 0.24f), Vector3.Up * 1.5f);
        }
        var flame = new Mason(5); BlockLook.PostFlame(flame); var tmp = new Node3D(); var one = flame.Build(tmp, 0f); var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = one.Mesh, InstanceCount = Lamps.Count, VisibleInstanceCount = 0 }; tmp.Free();
        _flames = new MultiMeshInstance3D { Name = "LaneFlames", Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; _flames.AddToGroup("no_batch"); ProxyArt.Mark(_flames); AddChild(_flames);
        for (int i = 0; i < Constants.LaneLampLights; i++)
        {
            var l = new OmniLight3D { Name = "LanePool_" + i, LightColor = new Color("#FFC982"), LightEnergy = 0f, OmniRange = 11f, ShadowEnabled = false, Visible = false, DistanceFadeEnabled = true, DistanceFadeBegin = 42f, DistanceFadeLength = 14f };
            AddChild(l); l.AddToGroup(StealthWorld.LightGroup); _pool.Add(l);
        }
    }

    static float NightHour => CityClock.Hour < 12f ? CityClock.Hour + 24f : CityClock.Hour;
    /// <summary>The evening a night belongs to: the small hours are still last night's.</summary>
    static int Evening => CityClock.Hour < 12f ? CityClock.Day - 1 : CityClock.Day;
    public static bool Burns(LaneLamp l, float hour, int evening, int stage)
        => hour > 18f && hour < 30f && l.Out != evening && (l.Fed == evening || l.Dice < _litShare[Mathf.Clamp(stage, 0, 3)] && hour >= l.On && hour < (l.Late ? 29.2f + l.Dice * 0.5f : 22.6f + l.Dice * 0.8f));

    void LampTick(float d, Vector3 me)
    {
        if (_flames == null) return; if (!_hearsTouch) { _hearsTouch = true; ElementWorld.Touched += LampTouched; }
        if ((_lampT -= d) > 0f) return; _lampT = 0.4f; float h = NightHour; int eve = Evening, n = 0; bool changed = false; var stage = new Dictionary<string, int>();
        foreach (var l in Lamps) { if (!stage.TryGetValue(l.District, out int st)) stage[l.District] = st = CityWorks.DistrictStage(l.District); bool on = Burns(l, h, eve, st); changed |= on != l.Lit; l.Lit = on; }
        if (changed) { foreach (var l in Lamps) if (l.Lit) _flames.Multimesh.SetInstanceTransform(n++, new Transform3D(Basis.Identity, l.At)); _flames.Multimesh.VisibleInstanceCount = LampsLit = n; }
        // the nearest lit ones shine; a light keeps its post while that post is still among them
        var near = Lamps.Where(l => l.Lit && Flat(l.At, me) < 58f).OrderBy(l => Flat(l.At, me)).Take(_pool.Count).Select(l => l.At + Vector3.Up * 2.8f).ToList();
        foreach (var o in _pool) { if (o.Visible && near.Remove(near.FirstOrDefault(p => p.DistanceTo(o.Position) < 0.1f, Vector3.Inf))) continue; o.Visible = false; }
        foreach (var o in _pool) if (!o.Visible && near.Count > 0) { o.Position = near[0]; near.RemoveAt(0); o.LightEnergy = 1.25f; o.Visible = true; }
    }

    void LampTouched(Vector3 at, Stimulus s, float radius)
    {
        if (!IsInsideTree() || s is Stimulus.Shock or Stimulus.Sound) return; var here = ToLocal(at); bool lights = s is Stimulus.Heat or Stimulus.Light;
        var l = Lamps.Where(x => (x.At + Vector3.Up * 2.5f).DistanceTo(here) < Constants.LaneLampHit + Mathf.Min(radius, 2f) && x.Lit != lights).MinBy(x => Flat(x.At, here)); if (l == null) return;
        if (lights) { if (NightHour is > 18f and < 30f) { l.Fed = Evening; l.Out = -9; _lampT = 0f; } return; }
        l.Out = Evening; l.Fed = -9; _lampT = 0f; AudioHooks.Play("lane_puff", ToGlobal(l.At + Vector3.Up * 2.8f));
    }
    public override void _ExitTree() { if (_hearsTouch) { ElementWorld.Touched -= LampTouched; _hearsTouch = false; } }

    // ------------------------------------------------------------------ behind the doors
    /// <summary>One of the houses that stay shut: nobody's door opens there. An empty family house is one until its people are back.</summary>
    static bool Closed(int no) => HomeDefs.All(d => d.House != no);
    static bool Lived(int no) => Closed(no) && (FamilyAt(no) == null || Empty(no));
    static Vector3 Step(Box h) => new Vector3(h.X, Floor, h.Z) + new Vector3(Mathf.Sin(Mathf.DegToRad(h.Yaw)), 0f, Mathf.Cos(Mathf.DegToRad(h.Yaw))) * (h.D * 0.5f + 0.5f);
    public static Household HouseholdOf(int no) => Households[Mathf.PosMod(no * 5 + 3 + no / Households.Count, Households.Count)];
    static bool Heard(Household h, float hour) => hour >= h.From && hour < h.To;
    float _voiceIn = 4f, _answerIn; int _lastVoice = -1, _answerFrom = -1, _knocks; readonly Dictionary<int, int> _knocked = new();
    public string LastVoice { get; private set; } = "";

    int DoorNear(Vector3 me, float reach) { int best = -1; float far = reach; if (Mathf.Abs(me.Y - Floor) > 2f) return -1; for (int i = 0; i < Houses.Count; i++) if (Mathf.Abs(Houses[i].X - me.X) < 30f && Mathf.Abs(Houses[i].Z - me.Z) < 30f && Lived(i) && Flat(Step(Houses[i]), me) is var f && f < far) { far = f; best = i; } return best; }

    void DoorTick(float d, Vector3 me)
    {
        if (Households.Count == 0) return;
        if (_answerIn > 0f && (_answerIn -= d) <= 0f) { if (Flat(Step(Houses[_answerFrom]), me) < 6f) Answer(_answerFrom); }
        if ((_voiceIn -= d) > 0f) return; _voiceIn = 1.5f;
        if (Player is not { } p || p.InCombat || _kit is not { BlocksHeld: false } || Mathf.Abs(me.Y) > 4f) return;
        float hour = NightHour; int best = -1; float far = Constants.LaneVoiceReach;
        for (int i = 0; i < Houses.Count; i++) if (i != _lastVoice && Lived(i) && Flat(Step(Houses[i]), me) is var f && f < far && !Empty(i) && Heard(HouseholdOf(i), hour)) { far = f; best = i; }
        if (best < 0) { _lastVoice = -1; return; }
        _lastVoice = best; LastVoice = HouseholdOf(best).Id; _voiceIn = _dice.RandfRange(Constants.LaneVoiceGap, Constants.LaneVoiceGap * 2f); AudioHooks.Play(HouseholdOf(best).Sound, ToGlobal(Step(Houses[best]) + Vector3.Up * 1.4f));
    }

    string DoorPrompt(Vector3 me) => !NightOff && _answerIn <= 0f && Households.Count > 0 && DoorNear(me, Constants.LaneKnockReach) is >= 0 and var no ? Empty(no) ? BackSay("prompt", 0) : CameBack(no) > 0 ? string.Format(BackSay("knock", 0), FamilyName(no)) : DoorSay("prompt", 0) : "";

    bool Knock(Vector3 me)
    {
        if (DoorPrompt(me).Length == 0) return false; int no = DoorNear(me, Constants.LaneKnockReach); _answerFrom = no; _answerIn = Empty(no) ? 0.2f : 1.5f; _knocks++; var at = ToGlobal(Step(Houses[no]) + Vector3.Up * 1.2f);
        AudioHooks.Play("lane_knock", at); WorldNoise.Emit(GetTree(), at, Constants.LaneKnockHeard, "knock"); return true;
    }

    void Answer(int no)
    {
        if (Empty(no)) { Tell(BackSay("nailed", no)); return; }
        var h = HouseholdOf(no); float hour = NightHour; int today = Evening, n = no + _knocks; bool again = _knocked.GetValueOrDefault(no, -9) == today; _knocked[no] = today; string line;
        if (Heard(h, hour)) line = again ? DoorSay("again", n) : h.Lines[n % h.Lines.Length];
        else if (hour is >= 22f and < 30f) line = again ? "" : DoorSay("asleep", n);
        else line = CameBack(no) > 0 && !again ? BackSay("home", n) : no % 3 == 0 ? "" : again ? DoorSay("again", n) : DoorSay("day", n);
        Tell(line.Length == 0 ? DoorSay("nobody", n) : CameBack(no) > 0 ? string.Format(BackSay("from", 0), Names(no, h.Id.Length % 2), line) : string.Format(DoorSay("from", 0), line));
        if (h.Id == "dog" && Heard(h, hour)) AudioHooks.Play(h.Sound, ToGlobal(Step(Houses[no]) + Vector3.Up * 0.8f));
    }

    // ------------------------------------------------------------------ the watch's way through
    /// <summary>The lane the watch walks in a district: its longest, clear of the doors where somebody has a job for the night. Null: none long enough.</summary>
    public static Lane WatchLane(string district)
    {
        LoadHomes(); var jobs = Jobs.Where(j => j.Night).Select(j => HomeDefs.First(h => h.Id == j.Giver).House).Select(i => new Vector2(Houses[i].X, Houses[i].Z)).ToList();
        return Lanes.Where(l => { var m = Along(l, LengthOf(l) * 0.5f); return LengthOf(l) > 80f && NearestDistrict(new(m.X, m.Z)) == district && !jobs.Any(j => Enumerable.Range(0, l.Points.Count - 1).Any(i => Geometry2D.GetClosestPointToSegment(j, l.Points[i], l.Points[i + 1]).DistanceTo(j) < 45f)); }).MaxBy(LengthOf);
    }
    public List<Vector3> WatchWay(string district) => NightOff || WatchLane(district) is not { } l ? null : l.Points.Select(p => ToGlobal(new Vector3(p.X, Floor, p.Y))).ToList();
}
