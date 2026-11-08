using System;
using Godot;
using Remiris.Characters;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Field;

/// <summary>
/// Body energy + installed crystal magazine + overload meter.
/// Docs: energy max 100, regen 4/s, overload at 95, magazine 30 (IMPLEMENTATION.md);
/// "Crystal magazines required to hold and spend charge"; "Costs magazine + energy" (ALPHA_PLAN A7);
/// TrySpend requires an installed magazine of the right polarity and fails cleanly (ALPHA_SPRINT W1D4-03);
/// Exploding dumps leftover field into the local volume, then drops to safe (W2D3-03).
/// Overload ladder above 95 (Critical 120, Exploding 140) and vent rate are PROTOTYPE.
/// </summary>
public partial class RemirisEnergy : Node
{
    public float Energy { get; private set; } = Constants.EnergyMax;
    public float MaxEnergy => LiveTuning.EnergyMax;

    public bool MagazineInstalled { get; private set; } = true;
    public Polarity MagazinePolarity { get; private set; } = Polarity.Kinetic;
    public float MagazineCharge { get; private set; } = Constants.MagazineCapacity;
    public float MagazineCapacity => Constants.MagazineCapacity;
    public int SpareMagazines { get; private set; } = Constants.StartingSpareMagazines;

    public float Overload { get; private set; }
    public OverloadState State { get; private set; } = OverloadState.Safe;
    public int DumpCount { get; private set; }
    public string LastFail { get; private set; } = "";

    /// <summary>PROTOTYPE magazine rack: one attuned magazine per polarity. Selecting a polarity swaps its magazine in
    /// (charge is kept per magazine). The docs require a magazine of the right polarity but don't say how a player
    /// carries six (BUILD_CONTEXT §12 C23 "polarity mismatch" is open).</summary>
    readonly System.Collections.Generic.Dictionary<Polarity, float> _rack = new();

    public event Action<OverloadState> OnOverloadStateChanged;
    public event Action OnOverloadDump;

    float _ventDelay;
    float _explodingHold;

    /// <summary>v5: each hand can hold a different element, so a cast spends from that element's magazine in the rack
    /// (the installed one is the right hand's, shown on the HUD). Same failure rules as v4.</summary>
    public bool CanSpend(Polarity p, float cost)
    {
        if (DebugSettings.UnlimitedPowers) { LastFail = ""; return true; }
        if (!MagazineInstalled) { LastFail = "No crystal magazine installed (E)"; return false; }
        if (RackCharge(p) < cost) { LastFail = $"{Elements.Name(p)} magazine empty - press E to install a fresh one"; return false; }
        if (Energy < cost) { LastFail = "Not enough Remiris energy"; return false; }
        LastFail = "";
        return true;
    }

    public bool TrySpend(Polarity p, float cost)
    {
        if (!CanSpend(p, cost)) return false;
        if (DebugSettings.UnlimitedPowers) return true;   // F2: no energy / magazine cost
        if (p == MagazinePolarity) MagazineCharge -= cost; else _rack[p] = RackCharge(p) - cost;
        Energy -= cost;
        return true;
    }

    /// <summary>v7.0: both magazines and the shared energy pool are checked against the sum before either side is reduced.</summary>
    public bool TrySpendTogether(Polarity a, float ca, Polarity b, float cb)
    {
        if (DebugSettings.UnlimitedPowers) { LastFail = ""; return true; }
        if (!MagazineInstalled) { LastFail = "No crystal magazine installed (E)"; return false; }
        if (RackCharge(a) < ca) { LastFail = $"{Elements.Name(a)} magazine empty - press E to install a fresh one"; return false; }
        if (RackCharge(b) < cb) { LastFail = $"{Elements.Name(b)} magazine empty - press E to install a fresh one"; return false; }
        if (Energy < ca + cb) { LastFail = "Not enough Remiris energy"; return false; }
        if (a == MagazinePolarity) MagazineCharge -= ca; else _rack[a] = RackCharge(a) - ca;
        if (b == MagazinePolarity) MagazineCharge -= cb; else _rack[b] = RackCharge(b) - cb;
        Energy -= ca + cb;
        LastFail = "";
        return true;
    }

    public bool TrySpendEnergy(float cost)
    {
        if (DebugSettings.UnlimitedPowers) return true;
        if (Energy < cost) { LastFail = "Not enough Remiris energy"; return false; }
        Energy -= cost;
        return true;
    }

    /// <summary>Every cast pushes load onto the overload meter (old NotifyLargeCast).</summary>
    public void NotifyCast(float load)
    {
        if (!FeatureFlags.OverloadSeal) return;   // v6 (Oriid WB-G4b): overload seal OFF - no load, no lock, no dump
        if (State == OverloadState.Exploding || DebugSettings.UnlimitedPowers) return;   // F2: no overload either
        Overload += load;
        _ventDelay = Constants.OverloadVentDelay;
        UpdateState();
    }

    public float RackCharge(Polarity p) => p == MagazinePolarity ? MagazineCharge : _rack.TryGetValue(p, out var v) ? v : Constants.MagazineCapacity;

    /// <summary>Swap the rack's magazine for polarity p into the caster (PROTOTYPE: instant).</summary>
    public void SwapTo(Polarity p)
    {
        if (p == MagazinePolarity) return;
        _rack[MagazinePolarity] = MagazineCharge;
        MagazinePolarity = p;
        MagazineCharge = _rack.TryGetValue(p, out var v) ? v : Constants.MagazineCapacity;
    }

    /// <summary>Install a fresh magazine of the currently selected polarity from the shared spare pool.</summary>
    public bool InstallMagazine()
    {
        if (DebugSettings.GodmodePreset)
        {
            MagazineInstalled = true;
            MagazineCharge = Constants.MagazineCapacity;
            LastFail = "";
            return true;
        }
        if (SpareMagazines <= 0) { LastFail = "No spare magazines"; return false; }
        SpareMagazines--;
        MagazineInstalled = true;
        MagazineCharge = Constants.MagazineCapacity;
        return true;
    }

    /// <summary>Consumable refill (echo vial — PROTOTYPE effect).</summary>
    public void Restore(float amount) => Energy = Mathf.Min(MaxEnergy, Energy + amount);

    public void DebugRefill()
    {
        Energy = MaxEnergy;
        MagazineInstalled = true;
        MagazineCharge = MagazineCapacity;
        _rack.Clear();
        SpareMagazines = Constants.StartingSpareMagazines;
        Overload = 0f;
        UpdateState();
    }

    /// <summary>Top the live magazine and the energy pool without touching spare count or health.</summary>
    public void DebugFillHeld()
    {
        Energy = MaxEnergy;
        MagazineInstalled = true;
        MagazineCharge = MagazineCapacity;
        foreach (var key in new System.Collections.Generic.List<Polarity>(_rack.Keys)) _rack[key] = MagazineCapacity;
    }

    public void DebugRestoreHeld(float energy, float magazine, int spares)
    {
        Energy = Mathf.Clamp(energy, 0f, MaxEnergy);
        MagazineCharge = Mathf.Clamp(magazine, 0f, MagazineCapacity);
        SpareMagazines = System.Math.Max(0, spares);
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        Energy = Mathf.Min(MaxEnergy, Energy + LiveTuning.EnergyRegen * d);
        if (State == OverloadState.Exploding)
        {
            _explodingHold -= d;
            if (_explodingHold <= 0f) { Overload = 0f; UpdateState(); }
            return;
        }
        if (_ventDelay > 0f) _ventDelay -= d;
        else if (Overload > 0f) { Overload = Mathf.Max(0f, Overload - Constants.OverloadVentRate * d); UpdateState(); }
    }

    void UpdateState()
    {
        var prev = State;
        OverloadState next;
        if (prev == OverloadState.Exploding && Overload > 0f) next = OverloadState.Exploding;
        else if (Overload >= Constants.OverloadExploding) next = OverloadState.Exploding;
        else if (Overload >= Constants.OverloadCritical) next = OverloadState.Critical;
        else if (Overload >= Constants.OverloadThreshold) next = OverloadState.Warning;
        else next = OverloadState.Safe;
        if (next == prev) return;
        State = next;
        OnOverloadStateChanged?.Invoke(next);
        if (next == OverloadState.Exploding) Dump();
    }

    /// <summary>Ungrammatical discharge: kinetic nudge + damage to everything in a radius, including the caster.</summary>
    void Dump()
    {
        DumpCount++;
        _explodingHold = 1.0f;
        var owner = GetParent() as Node3D;
        if (owner != null && owner.IsInsideTree())
        {
            var space = owner.GetWorld3D().DirectSpaceState;
            var q = new PhysicsShapeQueryParameters3D
            {
                Shape = new SphereShape3D { Radius = LiveTuning.OverloadDumpRadius },
                Transform = new Transform3D(Basis.Identity, owner.GlobalPosition + Vector3.Up),
                CollideWithBodies = true,
            };
            foreach (var hit in space.IntersectShape(q, 32))
            {
                var col = hit["collider"].AsGodotObject();
                if (col is RigidBody3D rb)
                {
                    var dir = (rb.GlobalPosition - owner.GlobalPosition);
                    dir.Y = Mathf.Max(dir.Y, 0.5f);
                    rb.Sleeping = false;
                    rb.ApplyCentralImpulse(dir.Normalized() * LiveTuning.OverloadDumpImpulse);
                }
                if (col is Node n && n != owner)
                {
                    HealthComponent.FindOn(n)?.Damage(LiveTuning.OverloadDumpDamage, owner);
                    // W2D3-03: "dump leftover field into a radius (heat + kinetic nudge + integrity tick)"
                    Remiris.World.StatusHost.FindOn(n)?.Apply(Remiris.World.StatusIds.HeatWrite);
                }
            }
            HealthComponent.FindOn(owner)?.Damage(LiveTuning.OverloadDumpDamage, owner);
            // Art sheet: "seal shatters in a white flash; leftover field dumps into the area".
            var world = owner.GetParent() ?? owner;
            var at = owner.GlobalPosition + Vector3.Up;
            PolarityFx.Ring(world, at, PolarityVisuals.OverloadExploding, LiveTuning.OverloadDumpRadius, 0.6f).RotationDegrees = new Vector3(90, 0, 0);
            PolarityFx.Star(world, at, PolarityVisuals.OverloadExploding, 2.5f, 0.5f);
        }
        GD.Print("[RemirisEnergy] OVERLOAD EXPLODING - field dumped into local volume");
        OnOverloadDump?.Invoke();
    }
}
