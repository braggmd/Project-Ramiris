using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Art;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31. What the named people of the lanes think of their district as it fills, and the small stories they tell each
/// other. An opinion follows from what has happened: how far the district is rebuilt, the one thing that person looks at first, what the
/// district has seen the player do, and whether they have eaten or worked together. Whoever changes their mind says so.
/// A story goes on at the square's food cart at noon between the district's first family and a lane neighbour, one part a day and only
/// with the player there to hear it, so none is ever missed. When it is over something stays on the square.
/// Words: data/world/lane_tales.json (tools/gen_lane_tales.py).</summary>
public partial class SideStreets
{
    public const string TalesPath = "res://data/world/lane_tales.json";
    public sealed record View(int Lean, string Looks, string[] Says);
    /// <summary>One line of a story: the family's or the neighbour's.</summary>
    public sealed record Tale(string District, string Lane, string Fam, string Thing, string Hint, (bool Fam, string Line)[][] Parts, string AfterLane, string AfterFam)
    {
        public string Key => "lanes.tale." + District;
        public int Heard => WorldState.GetInt(Key, 0);
        public bool Over => Heard >= Parts.Length;
        public bool Due => !Over && WorldState.GetInt(Key + ".day", -9) < CityClock.Day;
    }
    public static readonly Dictionary<string, View> Views = new(); public static readonly List<Tale> Tales = new();
    static readonly Dictionary<string, string> _walkSays = new(), _taleSays = new(); static string[] _greets = Array.Empty<string>();
    public static bool TalesOff => OS.GetCmdlineUserArgs().Contains("--no-lane-tales");

    /// <summary>Read with the families, whose people it is about.</summary>
    static List<string> LoadTales()
    {
        var errs = new List<string>(); Views.Clear(); Tales.Clear(); _walkSays.Clear(); _taleSays.Clear(); if (!FileAccess.FileExists(TalesPath)) { errs.Add(TalesPath + " not found"); return errs; }
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(TalesPath)); var r = doc.RootElement; static string S(JsonElement e, string k) => e.GetProperty(k).GetString(); static string[] L(JsonElement e) => e.EnumerateArray().Select(x => x.GetString()).ToArray();
        foreach (var v in r.GetProperty("views").EnumerateObject()) Views[v.Name] = new(v.Value.GetProperty("lean").GetInt32(), S(v.Value, "looks"), L(v.Value.GetProperty("says")));
        foreach (var w in r.GetProperty("walk").EnumerateObject()) _walkSays["fam_" + w.Name] = w.Value.GetString();
        foreach (var s in r.GetProperty("says").EnumerateObject()) if (s.Value.ValueKind == JsonValueKind.Array) _greets = L(s.Value); else _taleSays[s.Name] = s.Value.GetString();
        foreach (var t in r.GetProperty("tales").EnumerateObject())
        {
            var f = Families_.FirstOrDefault(x => x.District == t.Name && x.Stage == 1); if (f == null || HomeDefs.All(h => h.Id != S(t.Value, "lane"))) { errs.Add("lane tales: nobody to tell the one in " + t.Name); continue; }
            Tales.Add(new(t.Name, S(t.Value, "lane"), f.Def.Id, S(t.Value, "thing"), S(t.Value, "hint"), t.Value.GetProperty("parts").EnumerateArray().Select(p => L(p).Select(x => (x[0] == 'f', x[2..])).ToArray()).ToArray(), S(t.Value.GetProperty("after"), "lane"), S(t.Value.GetProperty("after"), "fam")));
        }
        foreach (var d in HomeDefs.Concat(Families_.Select(f => f.Def))) if (!Views.TryGetValue(d.Id, out var v) || v.Says.Length != 3) errs.Add("lane tales: no opinion for " + d.Id);
        foreach (var f in Families_) if (!_walkSays.ContainsKey(f.Def.Id)) errs.Add("lane tales: nothing to say on the way for " + f.Id);
        return errs;
    }

    /// <summary>Which side of a cart a family stands on: beside whoever they have a story with.</summary>
    static float FamilySide(Family f)
    {
        var lane = HomeDefs.Where(h => Houses[h.House].District == f.District).Select(h => h.Id).ToList(); var t = Tales.FirstOrDefault(x => x.District == f.District); float side = t == null || lane.IndexOf(t.Lane) % 2 == 0 ? -1f : 1f; return t?.Fam == f.Def.Id ? side : -side;
    }

    // ------------------------------------------------------------------ what they think
    /// <summary>What somebody thinks of their district now: 0 wary, 1 coming round, 2 glad.</summary>
    public static int ViewOf(string id)
    {
        if (!Views.TryGetValue(id, out var v)) return 0; string d = Houses[DefOf(id).House].District; int stage = CityWorks.DistrictStage(d), seen = Deeds.Opinion(d), n = v.Lean;
        n += stage >= 3 ? 3 : stage >= 1 ? 1 : 0; n += seen > 0 ? 1 : seen < 0 ? -1 : 0;
        if (v.Looks switch { "company" => stage >= 2, "trade" => stage >= 3, "watch" => WatchedBy(d), _ => seen >= Constants.ViewDeeds }) n++;
        if (WorldState.GetInt(TableKey(id), 0) > 0 || Jobs.Any(j => StateOf(j) >= Done && (j.Giver == id || j.To == id)) || Tales.Any(t => t.Over && (t.Lane == id || t.Fam == id))) n++;
        return n >= Constants.ViewGlad ? 2 : n >= Constants.ViewRound ? 1 : 0;
    }
    /// <summary>Does a neighbour from a rebuilt block walk a beat in this district?</summary>
    static bool WatchedBy(string district) => CityWorks.Blocks.Where(b => b.District == district).SelectMany(b => b.People).Any(p => DistrictPosts.Opened(p.Id) && DistrictPosts.Of(p.Id)?.Kind == "beat");
    static string ViewKey(string id) => "lanes.view." + id;

    /// <summary>An opinion that has changed, a word on the walk or on how a story ended, each in its turn. "" for whatever else they have to say.</summary>
    string TaleWord(Resident r)
    {
        if (TalesOff || r.Fam != null && MovingIn(r.Def.House)) return ""; int n = r.Said, view = ViewOf(r.Def.Id); bool changed = WorldState.GetInt(ViewKey(r.Def.Id), 0) != view + 1;
        if (n % 4 == 2 && Tales.FirstOrDefault(t => t.Lane == r.Def.Id || t.Fam == r.Def.Id) is { Over: true } t2) { r.Said++; return r.Fam != null ? t2.AfterFam : t2.AfterLane; }
        if (r.Out != null && n % 2 == 0) { if (!_walkSays.TryGetValue(r.Def.Id, out var go)) return ""; r.Said++; return go; }
        if (Views.TryGetValue(r.Def.Id, out var v) && (changed && n > 0 || n % 4 == 3)) { r.Said++; WorldState.Set(ViewKey(r.Def.Id), view + 1); return v.Says[view]; }
        return "";
    }
    /// <summary>What whoever is at home says about a story that is still going on, or null.</summary>
    static string HintOf(Resident r) => !TalesOff && Tales.FirstOrDefault(t => t.Fam == r.Def.Id) is { Over: false } t ? t.Hint : null;

    /// <summary>Those of a district with a room to visit who are in it now.</summary>
    static IEnumerable<HomeDef> NamedOf(string district) => HomeDefs.Concat(Families_.Select(f => f.Def).Where(d => !Empty(d.House))).Where(d => Houses[d.House].District == district);
    /// <summary>Where most of them are glad, one of them has paid for the player's dinner now and then.</summary>
    static string Treat(string district)
    {
        string key = "lanes.treat." + district; if (TalesOff || CityClock.Day - WorldState.GetInt(key, -99) < Constants.LaneTreatDays) return null;
        var glad = NamedOf(district).Where(d => ViewOf(d.Id) == 2).ToList(); if (glad.Count < Constants.LaneTreatGlad) return null;
        WorldState.Set(key, CityClock.Day); return string.Format(_taleSays["paid"], glad[CityClock.Day % glad.Count].Name.Split(' ')[0]);
    }

    // ------------------------------------------------------------------ the stories
    Tale _tale; Resident _teller, _hearer; int _taleLine; string _taleSaid = ""; float _taleT, _greetT = 8f; readonly Dictionary<string, int> _greeted = new();
    /// <summary>The story being told in the player's hearing, or null.</summary>
    public Tale TaleNow => _tale;
    Resident Named(string id) => Residents.FirstOrDefault(r => r.Def.Id == id) ?? Kin.FirstOrDefault(r => r.Def.Id == id);
    static bool AtCart(Resident r) => r is { Body.Visible: true, Out.Kind: "noon", Walking: false } && r.Along >= r.Out.Length - 0.05f;

    void TaleTick(float d, Vector3 me)
    {
        if (TalesOff || Player is not { } p) return; bool busy = p.InCombat || p.CutsceneLock || _kit is not { BlocksHeld: false } || _kit.Talk is { Running: true };
        if (_tale == null)
        {
            if (!busy && (_taleT -= d) <= 0f)
            {
                _taleT = 0.4f;
                foreach (var t in Tales) if (t.Due && Named(t.Lane) is { } a && Named(t.Fam) is { } b && AtCart(a) && AtCart(b) && a.Hold <= 0f && b.Hold <= 0f && Flat((a.Pos + b.Pos) * 0.5f, me) < Constants.TaleHear && Mathf.Abs(me.Y - a.Pos.Y) < 2.5f)
                    { (_tale, _hearer, _teller, _taleLine, _taleT) = (t, a, b, 0, 0.8f); a.With = b; b.With = a; break; }
            }
            if (!busy) { Carry(d, me); Greet(d, me); } return;
        }
        var part = _tale.Parts[Mathf.Min(_tale.Heard, _tale.Parts.Length - 1)];
        // called away or walked off: it starts again from the first line, today or another day
        if (busy || _teller.Body == null || _hearer.Body == null || _teller.Out == null || _hearer.Out == null || Scared(_teller.Pos) || Flat((_teller.Pos + _hearer.Pos) * 0.5f, me) > Constants.TaleLose) { EndTale(); _taleT = 3f; return; }
        _teller.Hold = _hearer.Hold = 1.5f; if (_taleLine > 0 && p.LastMessage != _taleSaid && p.LastMessageAge < 4f) { _taleT = Mathf.Max(_taleT, 0.5f); return; }   // somebody else is speaking to the player
        if ((_taleT -= d) > 0f) return;
        if (_taleLine >= part.Length) { WorldState.Set(_tale.Key + ".day", CityClock.Day); WorldState.Set(_tale.Key, _tale.Heard + 1); EndTale(); return; }
        var (fam, line) = part[_taleLine++]; _taleSaid = $"{(fam ? _teller : _hearer).First}: {line}"; Tell(_taleSaid); _taleT = Constants.TaleLineBase + line.Length * Constants.TaleLineLetter;
    }
    /// <summary>Has somebody a story still to tell, or told a part of one today? (The same all day, so nobody's dinner ends under them.)</summary>
    static bool Telling(string id) => !TalesOff && Tales.FirstOrDefault(t => t.Lane == id || t.Fam == id) is { } t && (!t.Over || WorldState.GetInt(t.Key + ".day", -9) == CityClock.Day);
    void EndTale() { _teller.With = _hearer.With = null; _teller.Hold = _hearer.Hold = 0f; _tale = null; _teller = _hearer = null; }

    float _carryT;
    /// <summary>1/1: talk at the food cart carries: whoever passes the square hears there is something to hear, once a day.</summary>
    void Carry(float d, Vector3 me)
    {
        if ((_carryT -= d) > 0f) return; _carryT = 0.5f; if (Player is not { } p || p.LastMessageAge < 4f) return;
        foreach (var t in Tales)
            if (t.Due && _greeted.GetValueOrDefault(t.Key, -9) != CityClock.Day && Named(t.Lane) is { } a && Named(t.Fam) is { } b && AtCart(a) && AtCart(b) && Flat(a.Pos, me) is > Constants.TaleHear and < Constants.TaleCarry)
            { _greeted[t.Key] = CityClock.Day; Tell(string.Format(_taleSays["carry"], a.First, b.First)); return; }
    }

    /// <summary>Somebody glad calls to the player in passing, once a day.</summary>
    void Greet(float d, Vector3 me)
    {
        if ((_greetT -= d) > 0f) return; _greetT = 0.5f; if (Player is not { } p || p.LastMessageAge < 4f) return;
        foreach (var r in Lived_)
        {
            if (r.Body is not { Visible: true } || r.At == "table" || Within(r, me) || Flat(r.Pos, me) is < 2.6f or > 7f || Mathf.Abs(me.Y - r.Pos.Y) > 2f || _greeted.GetValueOrDefault(r.Def.Id, -9) == CityClock.Day || ViewOf(r.Def.Id) < 2) continue;
            _greeted[r.Def.Id] = CityClock.Day; _greetT = Constants.LaneGreetGap; r.Call = 1.6f; r.Hold = Mathf.Max(r.Hold, 2f); Tell($"{r.First}: {_greets[(r.Def.House + CityClock.Day) % _greets.Length]}"); return;
        }
    }

    // ------------------------------------------------------------------ what is left of them on the square
    static Tale ToldAt(Spot q) => TalesOff ? null : Tales.FirstOrDefault(t => t.District == q.District && t.Over && SquareOf(t.Fam) == q);
    static bool Told(Spot q) { LoadReturn(); return ToldAt(q) != null; }
    /// <summary>On the rim beside the food cart, on the side with more room.</summary>
    static Vector3 ThingSpot(Spot q)
    {
        float a = CartAngle(q, 0), other = CartAngle(q, 1); var mid = new Vector2(q.X, q.Z); var near = Lanes.SelectMany(l => l.Points).Where(p => p.DistanceTo(mid) is > 1f and < 40f).Select(p => (p - mid).Angle()).Append(other).ToList();
        float Room(float x) => near.Min(n => Mathf.Abs(Mathf.AngleDifference(x, n))); float one = a + 0.3f, two = a - 0.3f; return OnRim(q, Room(one) >= Room(two) ? one : two, CartR);
    }
    void TaleThing(Mason m, Spot q, Node3D look, int stage)
    {
        if (stage < 1 || ToldAt(q) is not { } t) return; var at = ThingSpot(q) - new Vector3(q.X, 0f, q.Z); if (t.Thing == "bunting") { BlockLook.TaleBunting(m, CartR + 1.6f); return; } if (t.Thing == "doors") return;
        m.Frame(new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(-at.X, -at.Z)), at + Vector3.Up * 0.23f), () => BlockLook.TaleThing(m, t.Thing));
        var body = new StaticBody3D { Name = "Kept" }; look.AddChild(body); body.Position = at; body.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.38f, Height = 1.2f }, Position = Vector3.Up * 0.8f });
    }
    Tale ThingNear(Vector3 me) { foreach (var q in Squares) if (Mathf.Abs(q.X - me.X) < 12f && Mathf.Abs(q.Z - me.Z) < 12f && ToldAt(q) is { } t && _taleSays.GetValueOrDefault(t.Thing, "").Length > 0 && Flat(ThingSpot(q), me) < 1.7f) return t; return null; }
    string ThingPrompt(Vector3 me) => ThingNear(me) != null ? _taleSays["prompt"] : "";
    bool ThingUse(Vector3 me) { if (ThingNear(me) is not { } t) return false; Tell(_taleSays[t.Thing]); return true; }

    // the yellow doors of the civic heart: every closed door near the two who painted them, one draw for all
    MultiMeshInstance3D _yellow; bool _yellowUp;
    public int YellowDoors { get; private set; }
    public int YellowHouse { get; private set; } = -1;
    /// <summary>Where a district keeps what its story left, in city metres.</summary>
    public static Vector3 KeptAt(string district) => ThingSpot(SquareOf(Tales.First(t => t.District == district).Fam)) with { Y = 0.23f };
    void DoorsTick()
    {
        var t = Tales.FirstOrDefault(x => x.Thing == "doors"); bool want = !TalesOff && t is { Over: true }; if (want == _yellowUp) return; _yellowUp = want; YellowDoors = 0; _yellow?.QueueFree(); _yellow = null; if (!want) return;
        var from = Houses[DefOf(t.Fam).House]; var doors = Enumerable.Range(0, Houses.Count).Where(i => Houses[i].District == t.District && Closed(i) && FamilyAt(i) == null && !Empty(i)).OrderBy(i => new Vector2(Houses[i].X - from.X, Houses[i].Z - from.Z).Length()).Take(15).ToList();
        var m = new Mason(5); BlockLook.YellowDoor(m, BlockLook.Of(t.District)); var tmp = new Node3D(); var one = m.Build(tmp, 0f); var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = one.Mesh, InstanceCount = doors.Count }; tmp.Free();
        for (int i = 0; i < doors.Count; i++) mm.SetInstanceTransform(i, HouseFrame(doors[i]) * new Transform3D(Basis.Identity, new Vector3(0f, 0f, Houses[doors[i]].D * 0.5f)));
        _yellow = new MultiMeshInstance3D { Name = "YellowDoors", Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; _yellow.AddToGroup("no_batch"); ProxyArt.Mark(_yellow); AddChild(_yellow); YellowDoors = doors.Count; YellowHouse = doors.Count > 0 ? doors[0] : -1;
    }
}
