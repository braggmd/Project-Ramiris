using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Coop;
using Remiris.Tuning;

namespace Remiris.AI;

public enum PackBand { Steady, Shaken, Broken }
public enum MoraleBias { Even, Reckless, Defensive }

/// <summary>v4.1 morale. PROVISIONAL numbers. The ratio term is off while morale.step is 0.</summary>
public sealed class Morale
{
    public static readonly List<Morale> All = new();
    public EnemyAI Owner;
    public EnemyAI Warden;
    public float Value = 60f;
    public bool Fleeing;
    public float BrokenLeft;
    public float UnleashedLeft;
    public float RallyCooldown;
    public float RallyWindup;
    public bool Rallying;
    public float RatioTerm;
    public MoraleBias Bias = MoraleBias.Even;
    public static int RallyWindups;

    public PackBand Band => Value > 60f ? PackBand.Steady : Value >= 30f ? PackBand.Shaken : PackBand.Broken;

    public static Morale Of(EnemyAI e)
    {
        if (e == null) return null;
        foreach (var x in All) if (x.Owner == e) return x;   // a loop: every foe asks every frame (v9 perf pass)
        var m = new Morale { Owner = e, Value = Base(e) };
        All.Add(m);
        return m;
    }

    public static float Base(EnemyAI e) => e.Kind switch
    {
        EnemyAI.ThrallKind.Warden => 90f,
        EnemyAI.ThrallKind.Hulk => 100f,
        EnemyAI.ThrallKind.PackHunter => 60f,
        EnemyAI.ThrallKind.Basic => 55f,
        _ => e.IsHandler ? 70f : 50f,
    };

    public static void Link(EnemyAI agent, EnemyAI warden)
    {
        var m = Of(agent);
        m.Warden = warden;
    }

    public static void WardenDied(EnemyAI warden)
    {
        var linked = All.Where(m => m.Warden == warden && m.Owner != null && GodotObject.IsInstanceValid(m.Owner)).ToList();
        var hunters = linked.Where(m => m.Owner.Kind == EnemyAI.ThrallKind.PackHunter).ToList();
        foreach (var h in hunters) h.Add(-40f);
        float avg = hunters.Count == 0 ? 0f : hunters.Average(h => h.Value);
        bool hold = hunters.Count >= 3 && avg > 30f;
        foreach (var h in hunters)
        {
            if (hold) continue;
            // Pack Hunters are thralls: morale never makes them run. Losing the Warden can (Oriid 12/04): AI/Squads.cs breaks them
            // away and runs the few that are left.
        }
        foreach (var h in linked.Where(m => m.Owner.Kind == EnemyAI.ThrallKind.Hulk))
        {
            h.UnleashedLeft = 12f;
            h.Owner.SnapLeash();
            h.Owner.Target = h.Owner.ChooseTarget();
        }
    }

    public void Add(float delta) => Value = Mathf.Clamp(Value + delta, 0f, 100f);

    /// <summary>Not a Warden (that is its own event): every agent within range of the body loses morale; Broken ones run.</summary>
    public static int AllyDied(EnemyAI dead)
    {
        if (dead == null || dead.Kind == EnemyAI.ThrallKind.Warden) return 0;
        float r = LiveTuning.Get("morale.ally_death_radius", Remiris.Shared.Constants.MoraleAllyDeathRadius);
        float pen = LiveTuning.Get("morale.ally_death", Remiris.Shared.Constants.MoraleAllyDeathPenalty);
        int n = 0;
        foreach (var m in All.Where(x => x.Owner != null && x.Owner != dead && GodotObject.IsInstanceValid(x.Owner) && !x.Owner.Health.IsDead
                     && x.Owner.GlobalPosition.DistanceTo(dead.GlobalPosition) <= r))
        {
            m.Add(-pen);
            m._calmT = 0f;
            if (m.Band == PackBand.Broken && m.Owner.Kind == EnemyAI.ThrallKind.None) { m.Fleeing = true; m.BrokenLeft = Mathf.Max(m.BrokenLeft, 4f); }   // only cultists run
            n++;
        }
        return n;
    }

    /// <summary>Shaken agents leave longer gaps between attacks (Steady and Broken are unchanged: Broken ones flee).</summary>
    public float AttackSpacing => Band == PackBand.Shaken && UnleashedLeft <= 0f
        ? Mathf.Max(1f, LiveTuning.Get("morale.shaken_spacing", Remiris.Shared.Constants.MoraleShakenSpacing)) : 1f;

    public static bool BeginRally(EnemyAI leader)
    {
        var m = Of(leader);
        if (m.RallyCooldown > 0f || m.Rallying || RallyWindups > 0) return false;
        m.Rallying = true;
        m.RallyWindup = 1.5f;
        RallyWindups++;
        return true;
    }

    public static void HitRally(EnemyAI leader)
    {
        var m = Of(leader);
        if (!m.Rallying) return;
        m.Rallying = false;
        m.RallyWindup = 0f;
        RallyWindups = Mathf.Max(0, RallyWindups - 1);
    }

    public static int FinishRally(EnemyAI leader)
    {
        var m = Of(leader);
        if (!m.Rallying && m.RallyWindup <= 0f) return 0;
        m.Rallying = false;
        m.RallyWindup = 0f;
        m.RallyCooldown = 20f;
        RallyWindups = Mathf.Max(0, RallyWindups - 1);
        int n = 0;
        foreach (var other in All.Where(x => x.Owner != null && GodotObject.IsInstanceValid(x.Owner) && x.Owner != leader))
        {
            if (other.Band == PackBand.Steady) continue;
            if (other.Owner.GlobalPosition.DistanceTo(leader.GlobalPosition) > 15f) continue;
            other.Add(25f);
            n++;
        }
        return n;
    }

    float _tick, _calmT;
    public void Pump(float dt)
    {
        _tick += dt;
        float hz = Mathf.Max(1f, LiveTuning.Get("morale.tick_hz", 4f));
        if (_tick < 1f / hz) return;
        _tick = 0f;
        Tick(1f / hz);
    }

    public void Tick(float dt)
    {
        int allies = All.Count(x => x != this && x.Owner != null && GodotObject.IsInstanceValid(x.Owner)
            && x.Owner.GlobalPosition.DistanceTo(Owner.GlobalPosition) <= 12f);
        int people = PlayableRoster.All.Count(a => a != null && a.ValidTarget && a.Body != null && GodotObject.IsInstanceValid(a.Body)
            && a.Body.GlobalPosition.DistanceTo(Owner.GlobalPosition) <= 12f);
        if (people <= 0) { RatioTerm = 0f; Bias = MoraleBias.Even; }
        else
        {
            float ratio = allies / (float)people;
            float step = LiveTuning.Get("morale.step", 0f);
            RatioTerm = Mathf.Clamp((ratio - 1f) * step, -20f, 20f);
            Bias = ratio > 1f ? MoraleBias.Reckless : ratio < 1f ? MoraleBias.Defensive : MoraleBias.Even;
        }
        // burning hurts nerve; a calm spell with nobody near drifts back toward the base value
        if (Owner.Host != null && GodotObject.IsInstanceValid(Owner.Host) && Owner.Host.Has(Remiris.World.StatusIds.Burn))
        { Add(-LiveTuning.Get("morale.burn_per_s", Remiris.Shared.Constants.MoraleBurnPerSecond) * dt); _calmT = 0f; }
        else if (people > 0 || BrokenLeft > 0f) _calmT = 0f;
        else
        {
            _calmT += dt;
            float baseV = Base(Owner);
            if (_calmT >= LiveTuning.Get("morale.recover_delay", Remiris.Shared.Constants.MoraleRecoverDelay) && Value < baseV)
                Value = Mathf.Min(baseV, Value + LiveTuning.Get("morale.recover_per_s", Remiris.Shared.Constants.MoraleRecoverPerSecond) * dt);
        }
        if (Fleeing && BrokenLeft <= 0f && Band != PackBand.Broken) Fleeing = false;
        if (BrokenLeft > 0f) BrokenLeft = Mathf.Max(0f, BrokenLeft - dt);
        if (UnleashedLeft > 0f) UnleashedLeft = Mathf.Max(0f, UnleashedLeft - dt);
        if (RallyCooldown > 0f) RallyCooldown = Mathf.Max(0f, RallyCooldown - dt);
    }

    public string Readout => $"morale {Value:0} {Band} link={(Warden == null ? "none" : Warden.Name)} bias={Bias} term={RatioTerm:0.0} unleash={UnleashedLeft:0.0}";
}
