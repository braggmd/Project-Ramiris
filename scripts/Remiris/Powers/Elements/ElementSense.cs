using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Shared;

namespace Remiris.World;

/// <summary>v9 world chemistry (12/04): what the AI reads from the elements. Enemy brains, companions, wildlife
/// and the AI director ask here instead of walking the grid themselves:
/// - <see cref="HazardsAt"/>, <see cref="Nearest"/>, <see cref="AwayFrom"/>: what is dangerous where, and which way is out
///   (thinking bodies step round and flee; Thralls are mindless and ignore all of it);
/// - <see cref="Exploits"/>: the set-ups round a target an attacker can use (a wet target and Volt, dry grass and Pyre ...);
/// - <see cref="Fires"/>: this frame's fire clusters (centre, cells, growing, near property, who lit it);
/// - <see cref="Alert"/>: a coarse, rare event for the director (a fire started or became a blaze, a pool went live, a
///   building came down, a stampede, a strike, the weather turned). Never per cell; the same alert within AlertGap
///   metres and seconds is dropped. Cause = the node that started it (null = nature), so player-made can be told apart.
/// Fine-grained reactions stay on ElementWorld.Reacted; powers landing on ElementWorld.Cast.</summary>
public static class ElementSense
{
    [Flags]
    public enum Hazards { None = 0, Fire = 1, LiveWater = 2, LiveMetal = 4, Ice = 8, Steam = 16, Sludge = 32, DeepWater = 64, Wet = 128 }
    public const Hazards Harmful = Hazards.Fire | Hazards.LiveWater | Hazards.LiveMetal | Hazards.Steam;

    public enum AlertKind { FireStarted, Blaze, FireNearProperty, FireOut, PoolLive, FreezeSheet, StructureCollapse, Stampede, Flush, AnimalFire, Strike, Weather, SmokeRoom, StrikeWarning, Ring }
    public readonly record struct AlertInfo(AlertKind Kind, Vector3 At, float Size, Node Cause, string Detail = "");
    public static event Action<AlertInfo> Alert;
    public static float AlertGap = 6f;
    public static int Alerts { get; private set; }
    public static readonly List<AlertInfo> RecentAlerts = new();

    public sealed record FireCluster(Vector3 Centre, int Cells, bool Growing, bool NearProperty, Node Cause);
    public readonly record struct Exploit(string Kind, Vector3 At, Polarity Power);

    // ------------------------------------------------------------------ hazards
    public static Hazards HazardsAt(Vector3 p)
    {
        var c = ElementWorld.CellAt(p) ?? ElementWorld.CellAt(p + Vector3.Down);
        if (c == null) return Hazards.None;
        var h = Hazards.None;
        if (c.Burning) h |= Hazards.Fire;
        if (c.Charge > 0f && (c.Now == Surface.Water || c.Wet > 0f)) h |= Hazards.LiveWater;
        if (c.Charge > 0f && c.Now == Surface.Metal) h |= Hazards.LiveMetal;
        if (c.Now == Surface.Ice) h |= Hazards.Ice;
        if (c.Steam > 0f) h |= Hazards.Steam;
        if (c.Now == Surface.Sludge) h |= Hazards.Sludge;
        if (c.IsWet) h |= Hazards.Wet;
        if (c.Now == Surface.Water && Deep(p)) h |= Hazards.DeepWater;
        return h;
    }

    static bool Deep(Vector3 p)
    {
        foreach (var o in new[] { new Vector3(2f, 0, 0), new Vector3(-2f, 0, 0), new Vector3(0, 0, 2f), new Vector3(0, 0, -2f) })
            if ((ElementWorld.CellAt(p + o) ?? ElementWorld.CellAt(p + o + Vector3.Down)) is not { Now: Surface.Water }) return false;
        return true;
    }

    static Hazards Of(ElementCell c)
    {
        var h = Hazards.None;
        if (c.Burning) h |= Hazards.Fire;
        if (c.Charge > 0f && (c.Now == Surface.Water || c.Wet > 0f)) h |= Hazards.LiveWater;
        if (c.Charge > 0f && c.Now == Surface.Metal) h |= Hazards.LiveMetal;
        if (c.Now == Surface.Ice) h |= Hazards.Ice;
        if (c.Steam > 0f) h |= Hazards.Steam;
        if (c.Now == Surface.Sludge) h |= Hazards.Sludge;
        return h;
    }

    /// <summary>The closest cell within <paramref name="radius"/> with any of <paramref name="mask"/>, or null.</summary>
    public static (Vector3 at, Hazards kind, float dist)? Nearest(Vector3 p, float radius, Hazards mask = Harmful)
    {
        (Vector3, Hazards, float)? best = null;
        foreach (var c in ElementWorld.Grid.In(p, radius))
        {
            var h = Of(c) & mask;
            if (h == Hazards.None) continue;
            float d = (c.Center - p).Length();
            if (best == null || d < best.Value.Item3) best = (c.Center, h, d);
        }
        return best;
    }

    /// <summary>A flat unit direction away from the middle of the hazards in reach (zero when there are none).</summary>
    public static Vector3 AwayFrom(Vector3 p, float radius, Hazards mask = Harmful)
    {
        Vector3 sum = Vector3.Zero; int n = 0;
        foreach (var c in ElementWorld.Grid.In(p, radius))
            if ((Of(c) & mask) != Hazards.None) { sum += c.Center; n++; }
        if (n == 0) return Vector3.Zero;
        var away = (p - sum / n) with { Y = 0f };
        return away.LengthSquared() < 0.0001f ? Vector3.Forward : away.Normalized();
    }

    // ------------------------------------------------------------------ exploits
    /// <summary>What the world round a target offers an attacker (enemy or companion AI), best first.</summary>
    public static List<Exploit> Exploits(Vector3 target, float radius = 6f, StatusHost host = null)
    {
        var list = new List<Exploit>();
        var c = ElementWorld.CellAt(target) ?? ElementWorld.CellAt(target + Vector3.Down);
        bool wet = c is { IsWet: true } || host != null && host.Has(StatusIds.Wet);
        if (c is { Now: Surface.Water } || wet)
        {
            list.Add(new Exploit("shock_water", target, Polarity.Electrostatic));
            list.Add(new Exploit("freeze_wet", target, Polarity.Kinetic));
        }
        bool oiled = host != null && host.Has(StatusIds.Oil) || c is { Now: Surface.Sludge };
        if (oiled || c != null && Stimuli.Flammable(c.Now) && !c.IsWet && !c.Burning) list.Add(new Exploit(oiled ? "ignite_oil" : "ignite_fuel", target, Polarity.Thermal));
        if (c is { Now: Surface.Ice }) list.Add(new Exploit("shove_on_ice", target, Polarity.Resonant));
        foreach (var b in Breakable.All)
        {
            if (b.Broken || !GodotObject.IsInstanceValid(b) || !b.IsInsideTree() || b.DistanceTo(target) > radius) continue;
            if (b.Mat == StructMat.Crystal) list.Add(new Exploit("detonate_crystal", b.Center, Polarity.Thermal));
            else if (b.Center.Y > target.Y + 1.5f && b.Mat is StructMat.Timber or StructMat.Rope or StructMat.Cloth) list.Add(new Exploit("drop_burning", b.Center, Polarity.Thermal));
            else if (b.Center.Y > target.Y + 1.5f && b.Cracked) list.Add(new Exploit("drop_cracked", b.Center, Polarity.Resonant));
        }
        // a pool nearby the target could be lured into
        if (c is not { Now: Surface.Water })
        {
            var pool = ElementWorld.Grid.In(target, radius).FirstOrDefault(x => x.Now == Surface.Water && x.Charge <= 0f);
            if (pool != null) list.Add(new Exploit("lure_to_water", pool.Center, Polarity.Electrostatic));
        }
        return list;
    }

    // ------------------------------------------------------------------ fires
    static List<FireCluster> _fires = new(), _prev = new();
    static ulong _firesFrame = ulong.MaxValue; static int _firesEvents = -1;

    /// <summary>This frame's fire clusters: burning cells within 4 m of each other's first cell. Cached per frame.</summary>
    public static IReadOnlyList<FireCluster> Fires()
    {
        ulong frame = Engine.GetPhysicsFrames();
        if (frame == _firesFrame && ElementWorld.Events == _firesEvents) return _fires;
        _firesFrame = frame; _firesEvents = ElementWorld.Events;
        _prev = _fires;
        var acc = new List<(Vector3 first, Vector3 sum, int n, Node by)>();
        if (ElementWorld.Grid.BurningCount > 0)
            foreach (var c in ElementWorld.Grid.Active)
            {
                if (!c.Burning) continue;
                int i = -1;
                var mid = c.Center;
                for (int k = 0; k < acc.Count; k++) if (acc[k].first.DistanceSquaredTo(mid) <= 16f) { i = k; break; }
                var by = c.By != null && GodotObject.IsInstanceValid(c.By) ? c.By : null;
                if (i < 0) acc.Add((c.Center, c.Center, 1, by));
                else acc[i] = (acc[i].first, acc[i].sum + c.Center, acc[i].n + 1, acc[i].by ?? by);
            }
        _fires = acc.Select(a =>
        {
            var centre = a.sum / a.n;
            var before = _prev.FirstOrDefault(p => (p.Centre - centre).LengthSquared() <= 36f);
            bool near = Breakable.All.Any(b => b.Owned && !b.Broken && !b.Burning && GodotObject.IsInstanceValid(b) && b.IsInsideTree() && b.DistanceTo(centre) <= 4f);
            return new FireCluster(centre, a.n, before == null || a.n > before.Cells, near, a.by);
        }).ToList();
        return _fires;
    }

    // ------------------------------------------------------------------ alerts
    static readonly List<(AlertKind kind, Vector3 at, double t)> _sent = new();
    static double _now;
    static float _scanT;

    /// <summary>Raise a director alert (the wildlife layer, the weather and the strikes call this too). Returns false when
    /// the same kind was raised within AlertGap metres in the last AlertGap seconds.</summary>
    public static bool Raise(AlertKind kind, Vector3 at, float size = 1f, Node cause = null, string detail = "")
    {
        _sent.RemoveAll(s => _now - s.t > AlertGap);
        if (_sent.Any(s => s.kind == kind && (s.at - at).LengthSquared() <= AlertGap * AlertGap)) return false;
        _sent.Add((kind, at, _now));
        var a = new AlertInfo(kind, at, size, cause != null && GodotObject.IsInstanceValid(cause) ? cause : null, detail);
        Alerts++;
        RecentAlerts.Add(a);
        if (RecentAlerts.Count > 32) RecentAlerts.RemoveAt(0);
        Alert?.Invoke(a);
        return true;
    }

    /// <summary>The weather turned (the weather thread calls this from its Changed event).</summary>
    public static void WeatherTurned(string kind, float intensity, Vector3 at) => Raise(AlertKind.Weather, at, intensity, null, kind);

    /// <summary>One fire as the director sees it: every cluster within FireJoin metres of it belongs to it.</summary>
    sealed class Tracked { public Vector3 Centre; public int Cells; public bool Blaze, Property; public Node Cause; public List<Vector3> Parts = new(); }
    static readonly List<Tracked> _tracked = new();
    /// <summary>A cluster this close to any part of a known fire (last look, or this one) belongs to that fire.</summary>
    public static float FireJoin = 9f;

    /// <summary>Called by ElementWorld.Step: twice a second, compare the fire clusters with the fires already known.</summary>
    internal static void Tick(float dt)
    {
        _now += dt;
        if ((_scanT += dt) < 0.5f) return;
        if (ElementWorld.ShareFrame(_scanT, 0.5f, dt)) return;
        _scanT = 0f;
        var fires = Fires();
        var groups = new Dictionary<Tracked, List<FireCluster>>();
        foreach (var f in fires)
        {
            float j2 = FireJoin * FireJoin;
            Tracked t = null;   // plain loops: a wide grass fire is a hundred clusters (CPU pass 12/31)
            foreach (var x in _tracked) if (Joins(x, f.Centre)) { t = x; break; }
            if (t == null) foreach (var x in groups.Keys) if (Joins(x, f.Centre)) { t = x; break; }
            bool Joins(Tracked x, Vector3 at)
            {
                foreach (var p in x.Parts) if (p.DistanceSquaredTo(at) <= j2) return true;
                if (groups.TryGetValue(x, out var gl)) foreach (var g in gl) if (g.Centre.DistanceSquaredTo(at) <= j2) return true;
                return false;
            }
            if (t == null)
            {
                t = new Tracked { Centre = f.Centre, Cause = f.Cause, Parts = { f.Centre } };
                Raise(AlertKind.FireStarted, f.Centre, f.Cells, f.Cause);
            }
            if (!groups.TryGetValue(t, out var l)) groups[t] = l = new();
            l.Add(f);
        }
        _tracked.RemoveAll(t => { if (!groups.ContainsKey(t)) { if (t.Blaze) Raise(AlertKind.FireOut, t.Centre, t.Cells); return true; } return false; });
        foreach (var (t, l) in groups)
        {
            if (!_tracked.Contains(t)) _tracked.Add(t);
            t.Cells = l.Sum(f => f.Cells);
            t.Parts = l.Select(f => f.Centre).ToList();
            var sum = Vector3.Zero; foreach (var f in l) sum += f.Centre * f.Cells;
            t.Centre = sum / Mathf.Max(1, t.Cells);
            t.Cause ??= l.Select(f => f.Cause).FirstOrDefault(c => c != null);
            if (!t.Blaze && t.Cells >= 20) { t.Blaze = true; Raise(AlertKind.Blaze, t.Centre, t.Cells, t.Cause); }
            if (!t.Property && l.Any(f => f.NearProperty)) { t.Property = true; Raise(AlertKind.FireNearProperty, l.First(f => f.NearProperty).Centre, t.Cells, t.Cause); }
        }
    }

    /// <summary>Called by ElementWorld for every reaction: the big ones become alerts.</summary>
    internal static void OnReaction(ElementEvent e)
    {
        switch (e.Kind)
        {
            case ElementEventKind.Electrify when e.Cells >= 10: Raise(AlertKind.PoolLive, e.At, e.Cells, e.Source); break;
            case ElementEventKind.Freeze when e.Cells >= 10: Raise(AlertKind.FreezeSheet, e.At, e.Cells, e.Source); break;
            case ElementEventKind.StructureBreak when e.Subject is Breakable b && (b.Owned || b.Bounds().Size.Y >= 2.5f):
                Raise(AlertKind.StructureCollapse, e.At, b.Bounds().Size.Length(), e.Source, b.Mat.ToString()); break;
        }
    }

    public static void Reset()
    {
        _sent.Clear(); _tracked.Clear(); _fires = new(); _prev = new(); _firesFrame = ulong.MaxValue; _scanT = 0f;
    }
}
