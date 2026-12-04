using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9 world chemistry (OPTION, 12/03): the open world's wildlife answers the elements, read from ecology.json
/// (temper, size, notes):
/// - herds stampede: when one of a herd bolts (fire, a strike, a loud blast) every one of its kind within HerdReach runs
///   with it, the same way, at its size's speed (the pronghorn fastest); a medium or large stampede tramples fences,
///   stalls and crates in its path;
/// - the marmot's whistle: a marmot that bolts warns every herd within MarmotReach, and they bolt too;
/// - birds flush: flyers rise and fly off from a strike within StormFlushReach, a loud blast within LoudReach (detonation,
///   a structure breaking, ice shattering, a fan of wind) or anyone walking up on them; they land back at home after
///   FlushSeconds; cave bats also flush from any power used within BatReach;
/// - the thunderhoof bison stampede TOWARD lightning, and Volt calms them (a Volt cast within CalmReach stops the herd);
/// - fire on the hoof: animals carry a StatusHost, so fire on the ground sets them burning (ElementWorld.Bodies); a
///   burning animal panics and runs, lighting dry grass and brush as it goes, until water puts it out or the burn burns
///   out (charred, never killed: plain wildlife has no health, so the player never loses a deer to a grass fire);
/// - a stunned or frozen animal stands where it is until it thaws;
/// - skittish animals bolt from any seat that walks within SeatSpook (crouched: SneakSpook).
/// Thralls are not wildlife and never flee.</summary>
public partial class LevelChemistry
{
    public static float HerdReach = 15f, MarmotReach = 60f, LoudReach = 30f, StormFlushReach = 80f, BatReach = 25f, CalmReach = 14f;
    public static float SeatSpook = 10f, SneakSpook = 4f, FlushSeconds = 20f, FlushHeight = 12f, TrampleReach = 1.4f;
    public int Stampedes { get; private set; }
    public int Flushes { get; private set; }
    public int Trampled { get; private set; }
    public int Warnings { get; private set; }
    public int Charges { get; private set; }
    public int Calmed { get; private set; }
    public int AnimalFires { get; private set; }

    sealed class Run { public Vector3 Dir; public float T, Speed; public bool Trample, Toward; public float Check; public Node Cause; }
    sealed class Flight { public Vector3 Dir, Home; public float T; public bool Back; }
    readonly Dictionary<Node3D, Run> _bolting = new();
    readonly Dictionary<Node3D, Flight> _flying = new();
    readonly List<(ElementEventKind kind, Vector3 at, Node source)> _loud = new();
    readonly List<(Vector3 at, Node source)> _casts = new();
    RegionKit _wildKit;
    float _seatT;

    public bool Bolting(Node3D body) => _bolting.ContainsKey(body);
    public bool Flying(Node3D body) => _flying.ContainsKey(body);
    public bool Charging(Node3D body) => _bolting.TryGetValue(body, out var r) && r.Toward;

    // ------------------------------------------------------------------ what each creature is
    public readonly record struct Beast(string Temper, string Size, float Radius = 0f);
    static Dictionary<string, Beast> _beasts;
    static readonly HashSet<string> Flyers = new() { "heron", "eagle", "condor", "cave_bat", "thunderbird", "azure_drake", "sky_whale" };

    public static Beast BeastOf(string creature)
    {
        if (_beasts == null)
        {
            _beasts = new();
            try
            {
                using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://data/world/ecology.json"));
                foreach (var c in doc.RootElement.GetProperty("creatures").EnumerateArray())
                    _beasts[c.GetProperty("id").GetString()] = new Beast(
                        c.TryGetProperty("temper", out var t) ? t.GetString() ?? "" : "",
                        c.TryGetProperty("size", out var s) ? s.GetString() ?? "" : "",
                        c.TryGetProperty("radius", out var r) && r.ValueKind == JsonValueKind.Number ? r.GetSingle() : 0f);
            }
            catch (Exception e) { GD.PushWarning($"[LevelChemistry] ecology: {e.Message}"); }
        }
        return _beasts.TryGetValue(creature ?? "", out var b) ? b : new Beast("skittish", "medium");
    }

    public static bool IsFlyer(string creature) => Flyers.Contains(creature ?? "");

    /// <summary>Running speed in m/s: small 5, medium 7, large 6, the pronghorn 10.</summary>
    public static float SpeedOf(string creature) => creature == "pronghorn" ? 10f : BeastOf(creature).Size switch
    {
        "small" => 5f, "large" => 6f, "huge" => 4f, _ => 7f,
    };

    static StatusHost Host(RegionKit.Wild w) => w.Body?.GetNodeOrNull<StatusHost>("StatusHost");
    Vector3 Heading(RegionKit.Wild w) => _bolting.TryGetValue(w.Body, out var r) ? r.Dir : Vector3.Forward;

    // ------------------------------------------------------------------ hooks
    void WildHook(RegionKit k)
    {
        if (_wildKit == k) return;
        WildUnhook();
        _wildKit = k;
        ElementWorld.Reacted += OnWildEvent;
        ElementWorld.Cast += OnWildCast;
        ElementWorld.Cast += OnSeaCast;
    }

    void WildUnhook()
    {
        if (_wildKit == null) return;
        ElementWorld.Reacted -= OnWildEvent;
        ElementWorld.Cast -= OnWildCast;
        ElementWorld.Cast -= OnSeaCast;
        _wildKit = null;
    }

    void OnWildEvent(ElementEvent e)
    {
        switch (e.Kind)
        {
            case ElementEventKind.Detonate or ElementEventKind.StructureBreak or ElementEventKind.Shatter or ElementEventKind.Fan:
                if (_loud.Count < 16) _loud.Add((e.Kind, e.At, e.Source));
                break;
            case ElementEventKind.Ignite when e.Source is Node3D n && _bolting.ContainsKey(n):
                AnimalFires += e.Cells;
                ElementSense.Raise(ElementSense.AlertKind.AnimalFire, e.At, e.Cells, null);
                break;
        }
    }

    void OnWildCast(Vector3 at, Polarity element, Node source)
    {
        if (_casts.Count < 16) _casts.Add((at, source));
        if (element == Polarity.Electrostatic) _loud.Add((ElementEventKind.Electrify, at, source));
    }

    // ------------------------------------------------------------------ the tick
    void WildTick(RegionKit k, float d)
    {
        WildHook(k);
        // loud blasts and casts since the last frame
        foreach (var (kind, at, src) in _loud)
        {
            if (kind == ElementEventKind.Electrify) { CalmNear(at); continue; }
            foreach (var w in k.Wilds.ToList())
                if (Live(w) && w.Foe == null && w.Body.GlobalPosition.DistanceTo(at) <= LoudReach) Bolt(k, w, at, 6f, cause: src);
        }
        _loud.Clear();
        foreach (var (at, _) in _casts)
            foreach (var w in k.Wilds)
                if (Live(w) && w.Creature == "cave_bat" && w.Body.GlobalPosition.DistanceTo(at) <= BatReach) Flush(w, at);
        _casts.Clear();

        // anyone walking up on the skittish
        if ((_seatT += d) >= 0.25f)
        {
            _seatT = 0f;
            var seats = Remiris.Coop.CoopWorld.Seats(GetTree(), Level.Player).Where(IsInstanceValid).ToList();
            if (seats.Count > 0)
                foreach (var w in k.Wilds.ToList())
                {
                    if (!Live(w) || w.Foe != null || BeastOf(w.Creature).Temper != "skittish" || _bolting.ContainsKey(w.Body) || _flying.ContainsKey(w.Body)) continue;
                    foreach (var s in seats)
                    {
                        float reach = s.CrouchLatched ? SneakSpook : SeatSpook;
                        if ((s.GlobalPosition with { Y = 0 }).DistanceTo(w.Body.GlobalPosition with { Y = 0 }) > reach) continue;
                        Bolt(k, w, s.GlobalPosition, 4f, cause: s);
                        break;
                    }
                }
        }

        SeaTick(k, d);   // the Azure Expanse's sea creatures (LevelChemistrySea.cs)
        BeastTick(k, d);
        EcologyTick(k, d);   // v9 living world r6: predators and prey, wildfire, beast tribe territories (LevelChemistryEcology.cs)
        LifeTick(k, d);   // v9 living world: the AI's news, fear of the Corrupted, a day of grazing (LevelChemistryLife.cs)

        // running: on foot, the way they bolted; a stunned or frozen animal stands still
        foreach (var (body, r) in _bolting.ToList())
        {
            if (!IsInstanceValid(body) || r.T <= 0f) { _bolting.Remove(body); continue; }
            var host = body.GetNodeOrNull<StatusHost>("StatusHost");
            if (host != null && (host.Has(StatusIds.Stunned) || host.Has(StatusIds.Frozen))) continue;
            // a burning animal keeps running while it burns
            if (host != null && host.Has(StatusIds.Burn)) r.T = Mathf.Max(r.T, 0.5f);
            body.GlobalPosition += r.Dir * r.Speed * d;
            r.T -= d;
            if (r.Trample && (r.Check -= d) <= 0f) { r.Check = 0.1f; Trample(body, r.Cause); }
        }

        // flying: up and away, aloft a while, then back home to land
        foreach (var (body, f) in _flying.ToList())
        {
            if (!IsInstanceValid(body)) { _flying.Remove(body); continue; }
            f.T += d;
            var p = body.GlobalPosition;
            if (!f.Back)
            {
                float away = f.T < 6f ? 9f : 2f;   // a fast climb out, then circling
                p += f.Dir * away * d;
                p.Y = Mathf.MoveToward(p.Y, f.Home.Y + FlushHeight, 4f * d);
                if (f.T >= FlushSeconds) f.Back = true;
            }
            else
            {
                var to = f.Home - p;
                float step = 12f * d;
                if (to.Length() <= step) { body.GlobalPosition = f.Home; _flying.Remove(body); continue; }
                p += to.Normalized() * step;
            }
            body.GlobalPosition = p;
        }
    }

    bool Live(RegionKit.Wild w) => w.Body != null && IsInstanceValid(w.Body);

    // ------------------------------------------------------------------ reactions
    /// <summary>Wildlife spooked by something at <paramref name="from"/>: a brain (EnemyAI) is spooked through Spook; a bird
    /// flushes; a herd stampedes together; a marmot warns the herds round it; the thunderhoof charge a strike.</summary>
    /// <param name="cause">Who started it (the node that lit the fire, cast the power or set off the blast): a stampede's
    /// trampled town fence is blamed on them, as a fire they lit spreading is (PropertyLaw).</param>
    void Bolt(RegionKit k, RegionKit.Wild w, Vector3 from, float seconds, bool strike = false, bool burning = false, Node cause = null, bool fire = false)
    {
        var body = w.Body;
        if (w.Creature == "sky_whale") return;   // v9 living world: the whale glides on, far above it all (RegionKitSea.cs)
        if (w.Foe != null) { w.Foe.Spook(from, seconds); if (w.Foe.SpookedNow) Scared++; return; }
        if (IsFlyer(w.Creature)) { Flush(w, from); return; }
        burning |= Host(w)?.Has(StatusIds.Burn) == true;
        // a hunter does not run from a fire it is not on: it circles it (LevelChemistryBeasts)
        if (fire && !burning && IsHunter(w.Creature)) return;
        if (_bolting.TryGetValue(body, out var running) && !(strike && w.Creature == "thunderhoof_bison" && !running.Toward)) return;
        var beast = BeastOf(w.Creature);
        bool toward = strike && w.Creature == "thunderhoof_bison";
        var dir = toward ? from - body.GlobalPosition : body.GlobalPosition - from;
        dir.Y = 0f;
        if (dir.LengthSquared() < 0.01f) dir = Vector3.Forward;
        dir = dir.Normalized();
        float speed = SpeedOf(w.Creature);
        float t = toward ? Mathf.Max(1f, ((from - body.GlobalPosition) with { Y = 0 }).Length() / speed) : seconds * 0.75f;
        bool herd = beast.Temper == "herd";
        bool trample = herd && beast.Size is "medium" or "large" or "huge";
        _bolting[body] = new Run { Dir = dir, T = t, Speed = speed, Trample = trample, Toward = toward, Cause = cause };
        Scared++;
        if (toward) Charges++;
        if (herd)
        {
            // the whole herd runs with it
            int joined = 0;
            foreach (var o in k.Wilds)
            {
                if (o == w || !Live(o) || o.Foe != null || o.Creature != w.Creature || _bolting.ContainsKey(o.Body)) continue;
                if (o.Body.GlobalPosition.DistanceTo(body.GlobalPosition) > HerdReach) continue;
                var od = toward ? ((from - o.Body.GlobalPosition) with { Y = 0 }).Normalized() : dir;
                float ot = toward ? Mathf.Max(1f, ((from - o.Body.GlobalPosition) with { Y = 0 }).Length() / speed) : t;
                _bolting[o.Body] = new Run { Dir = od, T = ot, Speed = speed, Trample = trample, Toward = toward, Cause = cause };
                joined++; Scared++;
            }
            if (joined > 0) { Stampedes++; ElementSense.Raise(ElementSense.AlertKind.Stampede, body.GlobalPosition, joined + 1, cause, w.Creature); }
        }
        if (w.Creature == "marmot")
        {
            // the whistle: every herd round it bolts from the same thing
            Warnings++;
            foreach (var o in k.Wilds.ToList())
                if (Live(o) && o.Foe == null && BeastOf(o.Creature).Temper == "herd" && !_bolting.ContainsKey(o.Body)
                    && o.Body.GlobalPosition.DistanceTo(body.GlobalPosition) <= MarmotReach)
                    Bolt(k, o, from, seconds, cause: cause);
        }
    }

    void Flush(RegionKit.Wild w, Vector3 from)
    {
        if (_flying.ContainsKey(w.Body)) { _flying[w.Body].T = Mathf.Min(_flying[w.Body].T, 6f); _flying[w.Body].Back = false; return; }
        var dir = w.Body.GlobalPosition - from; dir.Y = 0f;
        if (dir.LengthSquared() < 0.01f) dir = Vector3.Forward;
        _flying[w.Body] = new Flight { Dir = dir.Normalized(), Home = w.Body.GlobalPosition };
        Flushes++; Scared++;
        ElementSense.Raise(ElementSense.AlertKind.Flush, w.Body.GlobalPosition, 1f, null, w.Creature);
    }

    /// <summary>A strike in a storm: birds flush from much farther than the herds bolt.</summary>
    void StormFlush(RegionKit k, Vector3 at)
    {
        foreach (var w in k.Wilds.ToList())
            if (Live(w) && w.Foe == null && IsFlyer(w.Creature) && w.Body.GlobalPosition.DistanceTo(at) <= StormFlushReach) Flush(w, at);
        // the thunderhoof feel a strike from far off and charge it
        foreach (var w in k.Wilds.ToList())
            if (Live(w) && w.Creature == "thunderhoof_bison" && w.Foe == null && !Charging(w.Body) && w.Body.GlobalPosition.DistanceTo(at) <= StormFlushReach)
                Bolt(k, w, at, 8f, strike: true);
    }

    /// <summary>Volt calms a thunderhoof herd: a Volt cast near one stops every charging bison round it.</summary>
    void CalmNear(Vector3 at)
    {
        int n = 0;
        foreach (var (body, r) in _bolting.ToList())
            if (r.Toward && IsInstanceValid(body) && body.GlobalPosition.DistanceTo(at) <= CalmReach + HerdReach) { _bolting.Remove(body); n++; }
        if (n > 0) Calmed++;
    }

    /// <summary>A stampeding animal breaks the light timber and cloth in its way: fences, stalls, crates. Houses stand.</summary>
    void Trample(Node3D body, Node cause)
    {
        var at = body.GlobalPosition;
        foreach (var b in Breakable.All)
        {
            if (b.Broken || !IsInstanceValid(b) || b.Mat is not (StructMat.Timber or StructMat.Cloth)) continue;
            if (b.DistanceTo(at) > TrampleReach) continue;
            var size = b.Bounds().Size;
            if (size.Y > 2.2f || Mathf.Max(size.X, size.Z) > 4.5f) continue;
            b.Damage(1e6f, cause);   // the cause is blamed (PropertyLaw); null = nobody (a storm, a wild fire)
            Trampled++;
            break;   // one a check: Break raises events that may change the list
        }
    }

    /// <summary>Plain animals carry a StatusHost so the ground's fire, water and frost reach them.</summary>
    public static void GiveHost(Node3D body)
    {
        if (body.GetNodeOrNull<StatusHost>("StatusHost") != null) return;
        body.AddChild(new StatusHost { Name = "StatusHost", Organic = true, LabelHeight = 1.2f });
    }
}
