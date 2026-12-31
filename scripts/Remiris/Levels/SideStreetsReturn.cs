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

/// <summary>[DRAFT - Claude] 12/31. What rebuilding a district changes round about it. Half of the closed lane houses stand empty and nailed up
/// until people come back to the district; at each stage a share of them is moved into, for good. On that day and the next the families are at
/// their doors with what they carried, later one of them stands on the step for a while each day. The fuller the district, the less its
/// counters and carts ask. Words, shares and prices: data/world/lane_return.json (tools/gen_lane_return.py).</summary>
public partial class SideStreets
{
    public const string ReturnPath = "res://data/world/lane_return.json";
    static float[] _emptyShare = { 0f, 0f, 0f, 0f }, _stagePrice = { 1f, 1f, 1f, 1f }; static readonly Dictionary<string, string[]> _backSays = new(); static bool _returnRead;
    public static string[] MovingLines = Array.Empty<string>(), StepLines = Array.Empty<string>();
    public static bool ReturnOff => OS.GetCmdlineUserArgs().Contains("--no-lane-return");

    public static List<string> LoadReturn(bool again = false)
    {
        var errs = new List<string>(); if (_returnRead && !again) return errs; _returnRead = true; _backSays.Clear();
        if (!FileAccess.FileExists(ReturnPath)) { errs.Add(ReturnPath + " not found"); return errs; }
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(ReturnPath)); var r = doc.RootElement; static string[] L(JsonElement e) => e.ValueKind == JsonValueKind.Array ? e.EnumerateArray().Select(x => x.GetString()).ToArray() : new[] { e.GetString() };
        _emptyShare = r.GetProperty("empty").EnumerateArray().Select(x => x.GetSingle()).ToArray(); _stagePrice = r.GetProperty("price").EnumerateArray().Select(x => x.GetSingle()).ToArray();
        foreach (var s in r.GetProperty("says").EnumerateObject()) _backSays[s.Name] = L(s.Value); MovingLines = L(r.GetProperty("moving")); StepLines = L(r.GetProperty("step"));
        LoadFamilies(r, errs); errs.AddRange(LoadTales());
        if (_emptyShare.Length != 4 || _stagePrice.Length != 4 || _backSays.GetValueOrDefault("price")?.Length != 4) errs.Add("lane return: four shares, prices and price lines, one a stage");
        for (int i = 1; i < 4 && errs.Count == 0; i++) if (_emptyShare[i] > _emptyShare[i - 1] || _stagePrice[i] > _stagePrice[i - 1]) errs.Add("lane return: a fuller district never has more empty houses or dearer goods");
        return errs;
    }
    static string BackSay(string k, int n) => _backSays.TryGetValue(k, out var l) && l.Length > 0 ? l[Mathf.PosMod(n, l.Length)] : "";

    // ------------------------------------------------------------------ prices
    /// <summary>What the district's stage does to its prices.</summary>
    public static float StreetPrice(string district) { LoadReturn(); return ReturnOff ? 1f : _stagePrice[CityWorks.DistrictStage(district ?? "")]; }
    public static string StreetPriceNote(string district) => StreetPrice(district) < 1f ? BackSay("price", CityWorks.DistrictStage(district)) : "";

    // ------------------------------------------------------------------ empty houses
    static float DiceOf(int no) { var h = Houses[no]; return Mathf.PosMod(Mathf.Sin(h.X * 39.346f + h.Z * 11.135f) * 24634.634f, 1f); }
    /// <summary>The furthest a district has ever come: whoever has moved in stays.</summary>
    static int ReachedStage(string district) { int n = 0; while (n < 3 && StoryFlags.Has($"works.district.{district}.{n + 1}")) n++; return n; }
    static bool EmptyAt(int no, int stage) => !ReturnOff && Closed(no) && DiceOf(no) < _emptyShare[stage];
    /// <summary>Nobody lives in this closed house yet.</summary>
    public static bool Empty(int no) => EmptyAt(no, ReachedStage(Houses[no].District));
    /// <summary>The stage at which its people came back, or 0: they never left, or they are still away.</summary>
    public static int CameBack(int no) { int now = ReachedStage(Houses[no].District); for (int n = 1; n <= now; n++) if (EmptyAt(no, n - 1) && !EmptyAt(no, n)) return n; return 0; }
    /// <summary>How many families a stage brings back to a district's lanes.</summary>
    public static int Families(string district, int stage) { Load(); LoadHomes(); LoadReturn(); return stage < 1 ? 0 : Enumerable.Range(0, Houses.Count).Count(i => Houses[i].District == district && EmptyAt(i, stage - 1) && !EmptyAt(i, stage)); }
    /// <summary>What is said when a district grows, "" when nobody comes back with it.</summary>
    public static string ReturnLine(string district, int stage) => !Off && Families(district, stage) is > 1 and var n ? Families_.FirstOrDefault(f => f.District == district && f.Stage == stage) is { } f ? string.Format(BackSay("named", 0), n, f.Name) : string.Format(BackSay("back", 0), n) : "";
    static bool MovingIn(int no) => CameBack(no) is > 0 and var n && CityClock.Day - WorldState.GetInt($"works.district.{Houses[no].District}.day{n}", -9) is 0 or 1;

    /// <summary>The families at their doors: with their things on the day they come and the next, then a while on the step each day.</summary>
    IEnumerable<(string id, float d, Func<Worker> make)> Newcomers(Vector3 me)
    {
        if (ReturnOff) yield break; float h = CityClock.Hour;
        for (int i = 0; i < Houses.Count; i++)
        {
            var b = Houses[i]; float d = new Vector2(b.X - me.X, b.Z - me.Z).Length(); if (d > Constants.LaneFolkSee || !StepHours(i, h) || CameBack(i) == 0) continue;
            bool moving = MovingIn(i); if (Wet && !moving) continue; int no = i; var fam = FamilyAt(i); if (fam != null && !moving) continue;
            for (int s = fam == null ? 0 : 1; s < (moving ? 2 : 1); s++) { int slot = s; yield return ($"home{i}.{s}", d + s * 10f - (moving ? 8f : 0f), () => new Worker { House = no, Slot = slot, Who = fam != null ? $"{fam.With.First} {fam.Name}" : Names(no, slot), Named = true, Job = CrowdLooks.OffWork(fam != null ? fam.With.Job : slot == 0 ? "dock_porter" : "house_servant"), District = b.District, Lines = fam != null ? new[] { fam.With.Lines[0] } : moving ? MovingLines : StepLines, Seed = fam != null ? fam.With.Seed : DoorSeed(no, slot), Said = no + slot * 2 }); }
        }
    }
    static bool StepHours(int no, float h) => MovingIn(no) ? h is >= Constants.ReturnFrom and < Constants.ReturnTo : h >= Constants.ReturnFrom + DiceOf(no) * 50f % 8f && h < Constants.ReturnFrom + DiceOf(no) * 50f % 8f + 1.6f;
    static Transform3D HouseFrame(int no) { var h = Houses[no]; return new(new Basis(Vector3.Up, Mathf.DegToRad(h.Yaw)), new Vector3(h.X, 0f, h.Z)); }
    void PlaceAtDoor(Worker w)
    {
        var f = HouseFrame(w.House); float z = Houses[w.House].D * 0.5f; bool moving = MovingIn(w.House);
        w.Stands = (moving ? w.Slot == 0 ? new[] { new Vector3(0f, Floor, z + 0.9f), new Vector3(1.7f, Floor, z + 1.35f) } : new[] { new Vector3(-1.5f, Floor, z + 1.5f) } : new[] { new Vector3(0.5f, Floor, z + 0.8f) }).Select(p => f * p).ToArray(); w.Pos = w.Stands[0]; w.Face = moving && w.Slot == 1 ? -f.Basis.Z : f.Basis.Z;
    }

    // ------------------------------------------------------------------ what it looks like
    MultiMeshInstance3D _nailed; readonly Dictionary<int, Node3D> _piles = new(); int _nailedKey = -1; float _returnT; public int NailedUp { get; private set; }
    void ReturnTick(float d, Vector3 me)
    {
        if (ReturnOff || (_returnT -= d) > 0f) return; _returnT = 0.5f; LoadReturn(); LoadNight();
        DoorsTick(); int key = 0; foreach (string q in _districtsHere ??= Houses.Select(h => h.District).Distinct().ToArray()) key = key * 4 + ReachedStage(q);
        if (key != _nailedKey)
        {   // planks over the doors of the empty ones, all of them one draw
            _nailedKey = key;
            if (_nailed == null)
            {
                var m = new Mason(5); BlockLook.Nailed(m); var tmp = new Node3D(); var one = m.Build(tmp, 0f); var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = one.Mesh, InstanceCount = Houses.Count, VisibleInstanceCount = 0 }; tmp.Free();
                _nailed = new MultiMeshInstance3D { Name = "NailedDoors", Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; _nailed.AddToGroup("no_batch"); ProxyArt.Mark(_nailed); AddChild(_nailed);
            }
            LightUp(); int n = 0; for (int i = 0; i < Houses.Count; i++) if (Empty(i)) _nailed.Multimesh.SetInstanceTransform(n++, HouseFrame(i) * new Transform3D(Basis.Identity, new Vector3(0f, 0f, Houses[i].D * 0.5f))); _nailed.Multimesh.VisibleInstanceCount = NailedUp = n;
        }
        for (int i = 0; i < Houses.Count; i++)
        {
            bool want = Mathf.Abs(Houses[i].X - me.X) < 60f && Mathf.Abs(Houses[i].Z - me.Z) < 60f && MovingIn(i); if (want == _piles.ContainsKey(i)) continue;
            if (!want) { _piles[i].QueueFree(); _piles.Remove(i); continue; }
            var p = new Node3D { Name = "Belongings_" + i }; _folk.AddChild(p); p.Transform = HouseFrame(i) * new Transform3D(Basis.Identity, new Vector3(2.1f, Floor, Houses[i].D * 0.5f + 0.75f)); ProxyArt.Mark(p); var m = new Mason(i); BlockLook.Belongings(m); m.Build(p, 70f); _piles[i] = p;
        }
    }
    string[] _districtsHere;
}
