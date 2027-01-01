using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Art;
using Remiris.Characters;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31. Who comes back to the empty lane houses (SideStreetsReturn.cs). Every family has a name, on its door and at it.
/// In each district one family of the first stage and one of the second has a room that can be walked into: two people, a trade
/// and a table that anybody may sit down to, since the player brought the street back. Names and words: data/world/lane_return.json.
/// The windows and door lamps of an empty house stay dark until its people are in it.</summary>
public partial class SideStreets
{
    public sealed record Kinsman(string First, bool She, string Job, string[] Lines) { public int Seed; }
    public sealed class Family
    {
        public string Id, District, Name, Look; public int Stage, House = -1; public Kinsman Here, With; public HomeDef Def;
        public string Moving => Here.Lines[0];
        public string[] Lines => Here.Lines[1..];
    }
    static readonly List<Family> Families_ = new(); static string[] _surnames = Array.Empty<string>(), _women = _surnames, _men = _surnames; static Dictionary<int, string> _nameOf;
    public static IReadOnlyList<Family> FamilyHomes => Families_;
    /// <summary>The homes of families that come back, whether they are here yet or not.</summary>
    public readonly List<Resident> Kin = new();
    /// <summary>Everybody with a room that can be walked into today.</summary>
    IEnumerable<Resident> Lived_ => Residents.Concat(Kin.Where(r => !Empty(r.Def.House)));

    static void LoadFamilies(JsonElement r, List<string> errs)
    {
        Families_.Clear(); _nameOf = null; string[] L(string k) => r.GetProperty(k).EnumerateArray().Select(x => x.GetString()).ToArray(); _surnames = L("names"); _women = L("women"); _men = L("men"); Load(); LoadHomes();
        foreach (var h in r.GetProperty("homes").EnumerateArray())
        {
            string S(string k) => h.GetProperty(k).GetString(); var two = h.GetProperty("people").EnumerateArray().Select(p => new Kinsman(p.GetProperty("first").GetString(), p.GetProperty("she").GetBoolean(), p.GetProperty("job").GetString(), p.GetProperty("lines").EnumerateArray().Select(x => x.GetString()).ToArray())).ToArray();
            var f = new Family { Id = S("id"), District = S("district"), Stage = h.GetProperty("stage").GetInt32(), Name = S("name"), Look = S("look"), Here = two[0], With = two[1] }; if (two.Any(p => p.Lines.Length < 2)) errs.Add($"lane return: the {f.Name} family has too little to say");
            foreach (int stage in new[] { f.Stage, 3, 2, 1 }) if (f.House < 0) { f.Stage = stage; f.House = PickHouse(f); }   // a small quarter may have none of the wanted stage
            if (f.House < 0) { errs.Add($"lane return: no house for the {f.Name} family in {f.District}"); continue; }
            f.Def = new HomeDef("fam_" + f.Id, f.House, $"{f.Here.First} {f.Name}", "", f.Here.Job, f.Look, f.Here.She, f.Lines); f.With.Seed = SeedFor(f.With, f.District, 5200 + f.House); Families_.Add(f);
        }
        int never = Enumerable.Range(0, Houses.Count).Count(i => EmptyAt(i, 0)) - Families_.Count; if (_surnames.Length < never) errs.Add($"lane return: {never} families and only {_surnames.Length} names");
    }
    /// <summary>Whoever has a room in the lanes, there from the start or come back.</summary>
    internal static HomeDef DefOf(string id) => HomeDefs.FirstOrDefault(h => h.Id == id) ?? Families_.First(f => f.Def.Id == id).Def;
    static Family FamilyBy(string id) => id.StartsWith("fam_") ? Families_.FirstOrDefault(f => f.Def.Id == id) : null;
    static int SeedFor(Kinsman k, string district, int from) { for (int i = 0; i < 24; i++) if (CrowdLooks.For(CrowdLooks.OffWork(k.Job), district, from + i).Woman == k.She) return from + i; return from; }

    /// <summary>A house its stage fills, big enough for a room, with its front on a lane. The same one every time.</summary>
    static int PickHouse(Family f)
    {
        int best = -1; float score = float.MaxValue; var goTo = HomeDefs.Where(h => Houses[h.House].District == f.District).Select(h => SquareOf(h.Id)).Where(q => q != null).Distinct().ToList();   // 12/31: near where the neighbours meet
        for (int i = 0; i < Houses.Count; i++)
        {
            var h = Houses[i]; if (h.District != f.District || h.W < 9.1f || h.D < 8.4f || Families_.Any(o => o.House == i) || !EmptyAt(i, f.Stage - 1) || EmptyAt(i, f.Stage)) continue;
            float a = Mathf.DegToRad(h.Yaw); var dir = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); var front = new Vector2(h.X, h.Z) + dir * h.D * 0.5f; var (_, _, at) = NearestLane(front); float far = at.DistanceTo(front);
            if (far is < 3f or > 5.2f || (at - front).Normalized().Dot(dir) < 0.9f) continue;
            float s = Mathf.Max(0f, 10f - h.W) * 40f + Mathf.Max(0f, h.W - 10f) * 3f + Mathf.Abs(h.D - 9f) * 2f + (goTo.Count == 0 ? 0f : Mathf.Max(0f, goTo.Min(q => new Vector2(q.X - h.X, q.Z - h.Z).Length()) - 50f)); if (s < score) { score = s; best = i; }
        }
        return best;
    }
    public static Family FamilyAt(int no) { LoadReturn(); return ReturnOff || HomesOff ? null : Families_.FirstOrDefault(f => f.House == no); }

    // ------------------------------------------------------------------ names
    /// <summary>The name of whoever comes back to a house, "" for one that never stood empty.</summary>
    public static string FamilyName(int no)
    {
        LoadReturn(); if (FamilyAt(no) is { } f) return f.Name;
        if (_nameOf == null) { _nameOf = new(); int n = 0; for (int i = 0; i < Houses.Count; i++) if (EmptyAt(i, 0) && Families_.All(x => x.House != i)) { _nameOf[i] = _surnames[n * 53 % _surnames.Length]; n++; } }
        return _nameOf.GetValueOrDefault(no, "");
    }
    static int DoorSeed(int no, int slot) => 1700 + no * 2 + slot;
    /// <summary>First and last name of one of the two who stand at a door.</summary>
    public static string Names(int no, int slot)
    {
        if (FamilyAt(no) is { } f) return $"{(slot == 0 ? f.Here : f.With).First} {f.Name}";
        bool woman = CrowdLooks.For(CrowdLooks.OffWork(slot == 0 ? "dock_porter" : "house_servant"), Houses[no].District, DoorSeed(no, slot)).Woman; var pool = woman ? _women : _men; return $"{pool[(no * 7 + slot * 3) % pool.Length]} {FamilyName(no)}";
    }

    // ------------------------------------------------------------------ light in the windows
    readonly Dictionary<int, Mason> _lights = new(); Node3D _lit; public int LitHouses { get; private set; }
    /// <summary>Where a house's lights are laid if it may stand empty, else null: they go into the house.</summary>
    Mason LightsOf(int no) => EmptyAt(no, 0) ? _lights[no] = new Mason(1) : null;
    /// <summary>The lights of everybody who is back, one draw for all of them.</summary>
    void LightUp()
    {
        KinGone();
        _lit?.QueueFree(); _lit = null; LitHouses = 0; var all = new Mason(1); foreach (var (no, m) in _lights) if (!Empty(no)) { all.TakeGlow(m); LitHouses++; }
        if (LitHouses == 0) return; _lit = new Node3D { Name = "ReturnedLights" }; _lit.AddToGroup("no_batch"); ProxyArt.Mark(_lit); AddChild(_lit); all.Build(_lit, 0f);
    }

    /// <summary>The world went back to before they came (an older save): the door is shut again and nobody is in.</summary>
    void KinGone() { foreach (var r in Kin) if (Empty(r.Def.House)) { if (r.Body != null) { Undress(r); r.At = ""; } r.Out = null; r.Other?.QueueFree(); r.Other = null; DistrictBlock.SwingDoor(r.Home, false, 9f); } }

    // ------------------------------------------------------------------ the other one in the room
    static bool Settled(Resident r) => r.Fam == null || CityClock.Day - WorldState.GetInt($"works.district.{r.House.District}.day{r.Fam.Stage}", -9) >= Constants.FamilySettles;
    /// <summary>Whoever shares the house works at the bench, drawn while the door is open.</summary>
    void OtherTick(Resident r, bool near, Vector3 me, float d)
    {
        bool outside = People.Any(w => w.House == r.Def.House), want = near && !outside && r.Home.Swing > 0f; string job = CrowdLooks.OffWork(r.Fam.With.Job);
        if (!near) { r.Other?.QueueFree(); r.Other = null; return; }
        if (want && r.Other == null)
        {
            if (!LivingBodies.FolkReady(job, r.House.District, r.Fam.With.Seed)) return;
            r.Other = Dressed(job, r.House.District, r.Fam.With.Seed, "With_" + r.Def.Id); r.OtherAt = StandAt(r, "bench"); r.Other.Position = r.OtherAt; Turn(r.Other, FaceAt(r, "bench"), 99f);
        }
        if (r.Other == null) return; r.Other.Visible = want; if (!want) return; bool talks = Flat(r.OtherAt, me) < 2.6f; Turn(r.Other, talks ? me - r.OtherAt : FaceAt(r, "bench"), d * 4f); Show(r.Other, talks ? "idle" : "work");
    }
    Resident OtherNear(Vector3 me) => Lived_.FirstOrDefault(r => r.Other is { Visible: true } && Within(r, me) && Flat(r.OtherAt, me) is var f && f < Constants.BlockUseReach && (r.Body is not { Visible: true } || f < Flat(r.Pos, me)));
}
