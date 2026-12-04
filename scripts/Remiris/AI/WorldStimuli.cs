using System;
using System.Collections.Generic;
using Godot;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.AI;

public enum StimKind { Fire, Blast, Fight, Corpse, Scream, Lightning, PowerCast, Stampede, LiveGround }

/// <summary>Something happened at a point that the living world can notice (heard, seen or smelled within Radius).</summary>
public readonly record struct Stim(StimKind Kind, Vector3 At, float Radius, Node Source, double Time);

/// <summary>v9 living world (12/04): one bus of things townsfolk, wildlife and foes react to. It listens to what already
/// exists (ElementWorld.Reacted and Cast, WeatherHooks.SkyStrike) and to the AI's own news (fights, fallen bodies,
/// screams). Listeners either subscribe to <see cref="Raised"/> or read <see cref="Recent"/> (the last few seconds).
/// The magic thread's ElementSense alerts and the weather thread's Weather events will feed in here when both land.</summary>
public static class WorldStimuli
{
    public static event Action<Stim> Raised;
    public static readonly List<Stim> Recent = new();
    public static double Now { get; private set; }
    public static int Count { get; private set; }
    static bool _wired;
    static float _rewire;

    public static void Emit(StimKind kind, Vector3 at, float radius, Node source = null)
    {
        Wire();
        var s = new Stim(kind, at, radius, source, Now);
        Count++;
        Recent.Add(s);
        if (Recent.Count > 96) Recent.RemoveAt(0);
        Raised?.Invoke(s);
    }

    /// <summary>The newest stimulus of the given kinds that reaches <paramref name="at"/> (radius x reach), since <paramref name="since"/>.</summary>
    public static Stim? Reaching(Vector3 at, double since, float reach = 1f, params StimKind[] kinds)
    {
        for (int i = Recent.Count - 1; i >= 0; i--)
        {
            var s = Recent[i];
            if (s.Time < since) break;
            if (kinds.Length > 0 && Array.IndexOf(kinds, s.Kind) < 0) continue;
            var d = s.At - at; d.Y = 0f;
            if (d.Length() <= s.Radius * reach) return s;
        }
        return null;
    }

    public static void Tick(float d)
    {
        Now += d;
        while (Recent.Count > 0 && Now - Recent[0].Time > 10.0) Recent.RemoveAt(0);
        _rewire -= d;
        if (_rewire <= 0f) { _rewire = 1f; _wired = false; Wire(); }   // WeatherHooks.Reset drops handlers: re-hook now and then
    }

    public static void Reset() { Recent.Clear(); Count = 0; }

    static void Wire()
    {
        if (_wired) return;
        _wired = true;
        ElementWorld.Reacted -= OnElement; ElementWorld.Reacted += OnElement;
        ElementWorld.Cast -= OnCast; ElementWorld.Cast += OnCast;
        Remiris.Field.WeatherHooks.SkyStrike -= OnSky; Remiris.Field.WeatherHooks.SkyStrike += OnSky;
        Weather.Lightning -= OnBolt; Weather.Lightning += OnBolt;
        ElementSense.Alert -= OnAlert; ElementSense.Alert += OnAlert;   // r3: the magic thread's director alerts
    }

    static void OnElement(ElementEvent e)
    {
        switch (e.Kind)
        {
            case ElementEventKind.Ignite or ElementEventKind.StructureIgnite:
                if (Reaching(e.At, Now - 1.0, 0.5f, StimKind.Fire) == null) Emit(StimKind.Fire, e.At, 12f, e.Source);
                break;
            case ElementEventKind.Detonate or ElementEventKind.StructureBreak or ElementEventKind.Shatter:
                Emit(StimKind.Blast, e.At, 25f, e.Source);
                break;
        }
    }

    /// <summary>r3: a blaze or a fire at the houses carries further than a first flame; a stampede, a live pool and a
    /// collapse reach the bus too. The same thing within a second is one stimulus.</summary>
    static void OnAlert(ElementSense.AlertInfo a)
    {
        Alerts++;
        switch (a.Kind)
        {
            case ElementSense.AlertKind.FireStarted or ElementSense.AlertKind.AnimalFire: Once(StimKind.Fire, a.At, 12f, a.Cause); break;
            case ElementSense.AlertKind.FireNearProperty: Emit(StimKind.Fire, a.At, 18f, a.Cause); break;
            case ElementSense.AlertKind.Blaze: Emit(StimKind.Fire, a.At, 24f, a.Cause); break;
            case ElementSense.AlertKind.StructureCollapse: Once(StimKind.Blast, a.At, 25f, a.Cause); break;
            case ElementSense.AlertKind.Stampede: Emit(StimKind.Stampede, a.At, 20f, a.Cause); break;
            case ElementSense.AlertKind.PoolLive: Emit(StimKind.LiveGround, a.At, 8f, a.Cause); break;
            case ElementSense.AlertKind.Strike: OnBolt(a.At); break;
        }
    }
    static void Once(StimKind k, Vector3 at, float r, Node src) { if (Reaching(at, Now - 1.0, 0.5f, k) == null) Emit(k, at, r, src); }
    public static int Alerts { get; private set; }

    static void OnCast(Vector3 at, Polarity element, Node source) => Emit(StimKind.PowerCast, at, 8f, source);
    static void OnSky(Vector3 at, float power) => OnBolt(at);
    static void OnBolt(Vector3 at) { if (Reaching(at, Now - 0.5, 0.1f, StimKind.Lightning) == null) Emit(StimKind.Lightning, at, 30f, null); }   // one strike, one stimulus
}
