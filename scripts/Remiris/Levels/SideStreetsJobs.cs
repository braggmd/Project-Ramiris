using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31. The small jobs that start at the lane houses' doors, nine from the first day and five more as their districts fill (Stage), one at a time, kept in the save:
///   carry: bring a thing to another door. Soup goes cold on a clock; a jar breaks on a blow, a dodge or a hard landing.
///   search: a cat that bolts from anyone upright, or an earring that catches the light.
///   guard: something comes down the lane to a door. It keeps to its way there, so it can be met from behind.
///   round: things to leave where they belong, each worked out from what it looks like.
///   letter: bad news to hand over, or to lose.
/// A thing that goes wrong can be asked for again. Every job pays a little, and the person remembers.</summary>
public partial class SideStreets
{
    public sealed record LaneJob(string Id, string Kind, string Rule, string Giver, string To, int Marks, int Pay, float Seconds, string Thing, string Name, string Tell, string Back, string Fail, string Again, bool Shy, bool Sneak, bool Night, string[] Foes)
    {
        public string Ask => $"lanejob_{Id}_ask"; public string End => $"lanejob_{Id}_end"; public string Key => "lanes.job." + Id;
        public int Stage { get; init; }
        public JobPlace[] Places { get; init; } = Array.Empty<JobPlace>(); public JobStop[] Stops { get; init; } = Array.Empty<JobStop>();
    }
    /// <summary>Somewhere a thing can be left: a yard (its number) or a small square, and what is said if the thing isn't from there.</summary>
    public sealed record JobPlace(int Yard, string Square, string Name, string No);
    public sealed record JobStop(string Name, int At, string Clue, string Done);
    public static readonly List<LaneJob> Jobs = new();
    public const int Asked = 1, Got = 2, Done = 3, DoneOther = 4;
    public static int StateOf(LaneJob j) => WorldState.GetInt(j.Key, 0);
    static void SetState(LaneJob j, int s) => WorldState.Set(j.Key, s);
    /// <summary>The job under way, or null.</summary>
    public static LaneJob Errand { get { LoadHomes(); return Jobs.FirstOrDefault(j => StateOf(j) is Asked or Got); } }
    public static LaneJob OfferOf(Resident r) => Jobs.FirstOrDefault(j => j.Giver == r.Def.Id && StateOf(j) == 0 && j.Stage <= ReachedStage(r.House.District));
    static string NameOf(string id) => HomeDefs.FirstOrDefault(h => h.Id == id)?.Name.Split(' ')[0] ?? "";

    string _talkId = "", _carried = ""; LaneJob _talkJob;
    public float Clock { get; private set; }
    readonly List<EnemyAI> _foes = new(); public IReadOnlyList<EnemyAI> JobFoes => _foes;
    Node3D _held, _found; Vector3 _foundAt, _foundTo; int _foundNo, _bolts; OmniLight3D _glint; float _wait, _hurtMark, _fall, _away; bool _came; string _cameFor = ""; int _down;
    public Vector3 FoundAt => _foundAt;

    /// <summary>The talk this person has ready now, or "".</summary>
    string TalkFor(Resident r)
    {
        if (Errand is { } e) return (e.To.Length > 0 ? e.To == r.Def.Id : e.Giver == r.Def.Id && StateOf(e) == Got) ? e.End : "";
        return OfferOf(r)?.Ask ?? "";
    }

    void Take(LaneJob j)
    {
        SetState(j, Asked); WorldState.Set(StopKey(j), 0); StoryFlags.Clear(j.Key + ".yes"); _carried = ""; _came = false; _wait = 0f; ClearFound();
        Tell(string.Format(j.Tell, NameOf(j.To), NameOf(j.Giver)) + Whither(j) + (ThingNow is { } first ? " " + string.Format(HomeSays["next"], first.Clue) : ""));
    }

    /// <summary>How far and which way the errand's next door is from its first.</summary>
    string Whither(LaneJob j)
    {
        if (j.To.Length == 0 || ResidentOf(j.Giver) is not { } a || ResidentOf(j.To) is not { } b) return "";
        var go = b.Frame.Origin - a.Frame.Origin; string ns = Mathf.Abs(go.Z) < go.Length() * 0.38f ? "" : go.Z < 0f ? "north" : "south", ew = Mathf.Abs(go.X) < go.Length() * 0.38f ? "" : go.X > 0f ? "east" : "west";
        return $" It's about {Mathf.RoundToInt(go.Length() / 10f) * 10} metres {ns}{(ns != "" && ew != "" ? "-" : "")}{ew}, the door with a lamp hung out.";
    }

    /// <summary>Where the errand leads now, in city metres: a door, or null while something has to be looked for.</summary>
    public (Vector2 at, string who)? ErrandDoor()
    {
        if (Errand is not { } e) return null; string id = e.To.Length > 0 ? e.To : e.Giver;
        return ResidentOf(id) is { } r ? (new Vector2(r.Frame.Origin.X, r.Frame.Origin.Z), r.First) : null;
    }

    void JobTick(float d, Vector3 me)
    {
        if (_talkId.Length > 0 && _kit is { Talk.Running: false }) { string t = _talkId; _talkId = ""; TalkOver(t, _talkJob); }
        var e = Errand; DoorLamp(e);
        if (_cameFor != (e?.Id ?? "")) { _cameFor = e?.Id ?? ""; _came = false; _wait = 0f; SendOff(); }   // another job, or another save: nobody has come yet
        if (e == null) { Drop(); return; }
        switch (e.Kind)
        {
            case "carry": Carry(e, d); break;
            case "search": Search(e, d, me); break;
            case "guard": Guard(e, d, me); break;
            case "round": if (_carried != e.Id) { _carried = e.Id; Hold(e.Thing); } break;
            case "letter": break;
        }
    }

    void TalkOver(string talk, LaneJob j)
    {
        if (j == null) return;
        if (talk == j.Ask)
        {
            if (StoryFlags.Has(j.Key + ".yes")) Take(j);
            else if (StoryFlags.Has(j.Key + ".pay")) { StoryFlags.Clear(j.Key + ".pay"); if (Purse.Pay(j.Pay, "a debt in the lanes")) { SetState(j, DoneOther); Tell(HomeSays["paid"]); Deeds.Note("lane_help", ResidentOf(j.Giver).House.District, Deeds.Know.Known); } else Tell(string.Format(LifeSays["poor"], "", j.Pay)); }
        }
        else if (talk == j.End) Finish(j, StoryFlags.Has(j.Key + ".torn") ? DoneOther : Done);
    }

    void Finish(LaneJob j, int how)
    {
        SetState(j, how); Drop(); ClearFound(); Purse.Earn(j.Marks, "a job in the lanes"); Remiris.Audio.AudioHooks.Play("ui_buy");
        Deeds.Note("lane_help", ResidentOf(j.Giver).House.District, Deeds.Know.Known); WorldState.Set("lanes.jobs", WorldState.GetInt("lanes.jobs") + 1); StreetDirector.Note("lane job " + j.Id);
        foreach (var r in Residents) if (Helped(r)) { r.Greeted = true; }
    }

    /// <summary>It went wrong: back to the start, and whoever asked will ask again.</summary>
    void Spoil(LaneJob j, string line) { SetState(j, 0); StoryFlags.Set(j.Key + ".tried"); Drop(); ClearFound(); Tell(line); }

    // ------------------------------------------------------------------ carrying
    void Carry(LaneJob j, float d)
    {
        if (Player is not { } p) return;
        if (_carried != j.Id) { _carried = j.Id; Clock = j.Seconds; _hurtMark = p.Health.TotalDamageTaken; _fall = 0f; Hold(j.Thing); }
        if (_kit.BlocksHeld) { _hurtMark = p.Health.TotalDamageTaken; return; }
        if (j.Rule == "warm") { if ((Clock -= d) <= 0f) Spoil(j, j.Fail); return; }
        float down = -p.Velocity.Y; bool hard = _fall > Constants.LaneJarDrop && down < 1f; _fall = down;
        if (hard || p.Movement.IsDodging || p.Health.TotalDamageTaken > _hurtMark + 0.5f) { Remiris.Audio.AudioHooks.Play("pickup"); Spoil(j, j.Fail); }
    }

    void Hold(string thing)
    {
        Drop(false); if (Player is not { } p) return;
        _held = new Node3D { Name = "LaneErrand" }; p.AddChild(_held); _held.AddToGroup("no_batch"); _held.Position = new Vector3(0f, p.ChildMode ? 0.75f : 1.02f, -0.42f); var m = new Mason(3); BlockLook.LaneThing(m, thing); m.Build(_held, 60f);
    }
    void Drop(bool forget = true) { if (_held != null && IsInstanceValid(_held)) { _held.GetParent()?.RemoveChild(_held); _held.QueueFree(); } _held = null; if (forget) _carried = ""; }

    // ------------------------------------------------------------------ a round of lost things
    static string StopKey(LaneJob j) => j.Key + ".stop";
    /// <summary>The thing in hand on a round, or null.</summary>
    public static JobStop ThingNow => Errand is { Kind: "round" } j && StateOf(j) == Asked && WorldState.GetInt(StopKey(j), 0) is var n && n < j.Stops.Length ? j.Stops[n] : null;
    /// <summary>Where one stands to leave something: a yard's gate, or beside what is in the middle of the square.</summary>
    public static Vector3 PlaceAt(JobPlace p)
    {
        if (p.Square.Length > 0) { var q = Squares.First(s => s.Id == p.Square); return new(q.X, Floor, q.Z); }
        var y = Yards[p.Yard]; float a = Mathf.DegToRad(y.Yaw); return new(y.X + Mathf.Sin(a) * y.D * 0.5f, Floor, y.Z + Mathf.Cos(a) * y.D * 0.5f);
    }
    JobPlace PlaceBy(Vector3 me) => ThingNow == null ? null : Errand.Places.Where(p => Flat(PlaceAt(p), me) < Constants.LaneLeaveReach).MinBy(p => Flat(PlaceAt(p), me));
    void Leave(JobPlace p)
    {
        var j = Errand; var s = ThingNow; if (j.Places[s.At] != p) { Tell(p.No + " " + s.Clue); return; }
        int n = WorldState.GetInt(StopKey(j), 0) + 1; WorldState.Set(StopKey(j), n); Remiris.Audio.AudioHooks.Play("pickup");
        if (n < j.Stops.Length) { Tell(s.Done + " " + string.Format(HomeSays["next"], j.Stops[n].Clue)); return; }
        SetState(j, Got); Tell(s.Done + " " + string.Format(j.Back, "", NameOf(j.Giver)));
    }

    // ------------------------------------------------------------------ looking for something
    /// <summary>Places along the lanes near a home where a lost thing may lie, nearest first.</summary>
    public List<Vector3> HidingPlaces(Resident r)
    {
        var door = Door(r); var all = new List<Vector3>(); int n = 0;
        foreach (var l in Lanes) for (float q = 4f; q < LengthOf(l) - 4f; q += 8f) if (Along(l, q, (n++ % 2 == 0 ? 1f : -1f) * (Half - 0.7f)) is var p && Flat(p, door) is > 14f and < 48f) all.Add(p);
        return all.OrderBy(p => Flat(p, door)).Take(12).ToList();
    }

    void Search(LaneJob j, float d, Vector3 me)
    {
        if (StateOf(j) == Got) { if (_carried != j.Id) { _carried = j.Id; ClearFound(); if (j.Thing == "cat") Hold(j.Thing); } return; }
        var spots = HidingPlaces(ResidentOf(j.Giver));
        if (_found == null)
        {
            _foundNo = Mathf.PosMod((int)GD.Hash(j.Id + CityClock.Day), Mathf.Max(1, spots.Count - 1)) + (spots.Count > 3 ? 1 : 0); _foundNo %= spots.Count; _bolts = 0; _foundAt = _foundTo = spots[_foundNo];
            _found = new Node3D { Name = "LaneFound" }; _found.AddToGroup("no_batch"); AddChild(_found); var m = new Mason(9); BlockLook.LaneThing(m, j.Thing); m.Build(_found, 45f);
            if (!j.Shy) { _glint = new OmniLight3D { LightColor = new Color("#FFF1D0"), OmniRange = 1.6f, LightEnergy = 0f, ShadowEnabled = false }; _found.AddChild(_glint); _glint.Position = Vector3.Up * 0.25f; }
        }
        _wait += d; bool runs = Flat(_foundAt, _foundTo) > 0.15f;
        if (runs) { Turn(_found, _foundTo - _foundAt, d * 12f); _foundAt = _foundAt.MoveToward(_foundTo, Constants.LaneCatRun * d); }
        else if (j.Shy && _bolts < Constants.LaneCatBolts && Player is { } p && Flat(_foundAt, me) < Constants.LaneCatShy && !p.Movement.IsCrouching)
        {   // over there, and she will not be hurried
            _bolts++; _foundNo = Enumerable.Range(0, spots.Count).Where(i => i != _foundNo).OrderByDescending(i => Mathf.Min(30f, Flat(spots[i], me)) - Flat(spots[i], _foundAt) * 0.3f).First(); _foundTo = spots[_foundNo]; Tell(HomeSays["bolt"]);
        }
        if (_glint != null) _glint.LightEnergy = Mathf.Max(0f, Mathf.Sin(_wait * 2.6f)) * 2.2f;
        _found.Position = _foundAt + Vector3.Up * (runs ? Mathf.Abs(Mathf.Sin(_wait * 14f)) * 0.15f : 0f);
    }
    void ClearFound() { if (_found != null && IsInstanceValid(_found)) _found.QueueFree(); _found = null; _glint = null; }

    // ------------------------------------------------------------------ keeping a door
    void Guard(LaneJob j, float d, Vector3 me)
    {
        if (StateOf(j) == Got || ResidentOf(j.Giver) is not { } r || Player is not { } p) return; float far = Flat(Door(r), me);
        if (!_came)
        {
            bool hour = !j.Night || CityClock.Hour is >= 21f or < 4.5f; if (!hour || far > 26f || _kit.BlocksHeld) { _wait = 0f; return; }
            if ((_wait += d) < Constants.LaneGuardWait) return;
            _came = true; _down = 0; _away = 0f; Send(j, r); Tell(HomeSays["come"]); return;
        }
        _down += _foes.RemoveAll(f => IsInstanceValid(f) && f.State == AiState.Dead); _foes.RemoveAll(f => !IsInstanceValid(f));
        if (_foes.Count == 0 && _down == 0) { _came = false; _wait = 0f; return; }   // taken away by something else: they come again
        if (_foes.Count == 0) { SetState(j, Got); Tell(HomeSays["won"] + " " + j.Back); return; }
        _away = far > 75f || p.Health.IsDead ? _away + d : 0f;
        if (_away > 8f) { SendOff(); _came = false; _wait = -20f; Tell(HomeSays["left"]); return; }
        foreach (var f in _foes)
        {
            if (f.Target != null) continue; var at = ToLocal(f.GlobalPosition); bool there = Flat(at, Door(r)) < 4f;
            if (there && !_scratched) { _scratched = true; if (j.Sneak) Tell(HomeSays["scratch"]); }
            if (!j.Sneak && (Flat(at, me) < Constants.LaneGuardSees || there)) { f.Target = p; f.Enter(AiState.Chase); }
        }
    }
    bool _scratched;

    void Send(LaneJob j, Resident r)
    {
        _scratched = false; var door = Door(r); var (lane, seg, at) = NearestLane(new(door.X, door.Z)); float s = SOf(lane, seg, at), len = LengthOf(lane);
        for (int i = 0; i < j.Foes.Length; i++)
        {
            float way = i % 2 == 0 ? 1f : -1f; if (way > 0f ? len - s < 14f : s < 14f) way = -way;
            float start = Mathf.Clamp(s + way * (Constants.LaneGuardFrom + i * 2.5f), 1.5f, len - 1.5f); var path = new List<Vector3>();
            for (float q = start; Mathf.Abs(q - s) > 5f; q = Mathf.MoveToward(q, s, 6f)) path.Add(ToGlobal(Along(lane, q, (i - 1) * 0.8f))); path.Add(ToGlobal(r.Frame * new Vector3((i - 1) * 1.1f, Floor, 5.4f)));
            var kind = j.Foes[i].Split(':'); var from = ToGlobal(Along(lane, start, (i - 1) * 0.8f)) + Vector3.Up * 0.1f; var go = path[Mathf.Min(1, path.Count - 1)] - from; float yaw = Mathf.Atan2(-go.X, -go.Z);
            var f = StreetDangers.Instance is { SpawnFoe: { } spawn } sd && IsInstanceValid(sd) ? spawn(kind[0], kind.Length > 1 ? kind[1] : "lane", from, yaw, path) : EnemyAI.Spawn(_kit.Level, kind[0], from, yaw, path, kind.Length > 1 ? kind[1] : "lane");
            if (f == null) continue; if (kind.Length > 1 && kind[1] == "raider_lead") StreetDangers.Tough(f, Constants.StreetLeadHealth); _foes.Add(f);
        }
    }
    void SendOff() { foreach (var f in _foes) if (IsInstanceValid(f)) f.QueueFree(); _foes.Clear(); }

    // ------------------------------------------------------------------ prompts
    string JobPrompt(Vector3 me) => Errand is { Kind: "search" } j && StateOf(j) == Asked && _found != null && Flat(_foundAt, me) < Constants.LaneHenReach && Flat(_foundAt, _foundTo) < 0.2f ? "Pick up " + j.Name : PlaceBy(me) is { } p ? string.Format(HomeSays["leave"], ThingNow.Name, p.Name) : "";
    bool JobUse(Vector3 me)
    {
        if (PlaceBy(me) is { } at) { Leave(at); return true; }
        if (JobPrompt(me).Length > 0) { var j = Errand; SetState(j, Got); Remiris.Audio.AudioHooks.Play("pickup"); ClearFound(); Tell(string.Format(HomeSays["took"], j.Name) + " " + string.Format(j.Back, NameOf(j.To), NameOf(j.Giver))); return true; }
        // somebody who has asked before only has to nod
        if (Errand == null && ResidentNear(me) is { } r && OfferOf(r) is { } again && StoryFlags.Has(again.Key + ".tried")) { StoryFlags.Clear(again.Key + ".tried"); Tell($"{r.First}: {again.Again}"); SetState(again, Asked); _carried = ""; return true; }
        return false;
    }

    // ------------------------------------------------------------------ the lamp at the door an errand leads to
    Node3D _doorLamp; string _lampFor = "";
    void DoorLamp(LaneJob e)
    {
        string want = e == null ? "" : e.To.Length > 0 ? e.To : e.Giver; if (want == _lampFor) return; _lampFor = want;
        _doorLamp?.QueueFree(); _doorLamp = null; if (ResidentOf(want) is not { } r) return;
        _doorLamp = new Node3D { Name = "ErrandLamp" }; _doorLamp.AddToGroup("no_batch"); AddChild(_doorLamp); _doorLamp.Transform = r.Frame * new Transform3D(Basis.Identity, new Vector3(0f, 0f, 4.5f)); var m = new Mason(4); BlockLook.HungLamp(m, r.Style); m.Build(_doorLamp, 160f);
        var l = new OmniLight3D { LightColor = new Color("#FFD9A0"), LightEnergy = 1.6f, OmniRange = 9f, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 60f, DistanceFadeLength = 20f }; _doorLamp.AddChild(l); l.Position = new Vector3(0f, 2.3f, 1f);
    }
}
