using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Feedback;
using Remiris.Field;
using Remiris.Tuning;

namespace Remiris.World;

/// <summary>Tier 1 pairs and the first power-to-room hooks. Numbers are PROVISIONAL F3 rows. No fire spread.</summary>
public static class FieldChemistry
{
    public static int VfxCap => Mathf.RoundToInt(LiveTuning.Get("field.vfx_cap", 12f));
    public static int SteamCap => Mathf.RoundToInt(LiveTuning.Get("field.steam_cap", 4f));
    public static float LastPosture { get; private set; } = 1f;
    public static int Conducted { get; private set; }
    public static event Action<BreakableLamp> FuseFired;
    public static void RaiseFuse(BreakableLamp lamp) => FuseFired?.Invoke(lamp);
    /// <summary>v9 round 5: a tier 1 pair reaction on a host ("douse", "stun", "shatter"), for achievement.cross_hands.</summary>
    public static event Action<StatusHost, string> PairReacted;

    public static bool ChildCasting(Node caster) => caster is Player.PlayerController p && p.ChildMode;

    /// <summary>Wet puts a burning host out at once. The host is wet. Charged at max stuns and clears.</summary>
    public static ApplyResult Douse(StatusHost host)
    {
        if (host == null) return new(ApplyOutcome.Refused, StatusIds.Wet, "no host");
        bool burning = host.Has(StatusIds.Burn);
        int charged = host.Stacks(StatusIds.Charged);
        int cap = StatusRules.Lookup(StatusIds.Charged).MaxStacks;
        if (burning)
        {
            PairReacted?.Invoke(host, "douse");
            host.Remove(StatusIds.Burn);
            host.Remove(StatusIds.Smolder);
            host.Remove(StatusIds.Heated);
        }
        if (charged >= cap && cap > 0)
        {
            host.Remove(StatusIds.Charged);
            host.EnsureStun(LiveTuning.Get("status.pair_stun_s", 1.5f));
            PairReacted?.Invoke(host, "stun");
        }
        float dry = LiveTuning.Get("status.wet_open_s", 20f);
        host.Set(StatusIds.Wet, 1, dry);
        return new(burning ? ApplyOutcome.Converted : ApplyOutcome.Applied, StatusIds.Wet, burning ? "burn doused -> wet" : "wet");
    }

    /// <summary>One charge stack to other wet hosts within range. Wet stays. One pass.</summary>
    public static int Conduct(StatusHost source)
    {
        Conducted = 0;
        if (source?.Body == null || !source.Has(StatusIds.Wet)) return 0;
        float r = LiveTuning.Get("status.conduct_radius", 3f);
        int max = Mathf.RoundToInt(LiveTuning.Get("status.conduct_hosts", 4f));
        foreach (var other in StatusHost.All.Where(h => h != source && GodotObject.IsInstanceValid(h) && h.Body != null && h.Has(StatusIds.Wet)))
        {
            if (Conducted >= max) break;
            if (other.Body.GlobalPosition.DistanceTo(source.Body.GlobalPosition) > r) continue;
            var def = StatusRules.Lookup(StatusIds.Charged);
            other.Set(StatusIds.Charged, Mathf.Min(def.MaxStacks, other.Stacks(StatusIds.Charged) + 1), def.Duration);
            Conducted++;
        }
        return Conducted;
    }

    public static void Voltarc(StatusHost host)
    {
        if (host == null) return;
        int cap = StatusRules.Lookup(StatusIds.Charged).MaxStacks;
        if (host.Stacks(StatusIds.Charged) >= cap)
        {
            host.EnsureStun(LiveTuning.Get("status.pair_stun_s", 1.5f));
            if (host.Has(StatusIds.Wet)) PairReacted?.Invoke(host, "stun");
        }
        if (host.Has(StatusIds.Wet)) Conduct(host);
        if (host.Body != null) ChargePuddle(host.Body.GlobalPosition);
    }

    public static float ShockTaken(StatusHost host, float damage)
    {
        if (host == null) return damage;
        float per = LiveTuning.Get("status.shock_per_stack", 0.10f);
        return damage * (1f + per * host.Stacks(StatusIds.Charged));
    }

    public static float WindupMult(StatusHost host) =>
        host != null && host.Has(StatusIds.Frozen) ? LiveTuning.Get("status.frozen_windup", 1.5f) : 1f;

    public static float MoveMult(StatusHost host) =>
        host != null && host.Has(StatusIds.Frozen) ? LiveTuning.Get("status.frozen_move", 0.5f) : 1f;

    /// <summary>A heavy hit on a frozen host removes frozen, adds the extra damage, and reports posture.</summary>
    public static float ShatterFrozen(StatusHost host, float damage)
    {
        LastPosture = 1f;
        if (host == null || !host.Has(StatusIds.Frozen) || damage < FeedbackCatalog.HeavyHitDamage) return 0f;
        host.Remove(StatusIds.Frozen);
        // the world hears it too (the shatter effect and sound, the Field Grammar page, the Glass Jaw achievement)
        if (host.Body != null && host.Body.IsInsideTree()) ElementWorld.Emit(new ElementEvent(ElementEventKind.Shatter, host.Body.GlobalPosition, 1, null, host));
        PairReacted?.Invoke(host, "shatter");
        LastPosture = LiveTuning.Get("status.frozen_shatter_posture", 2f);
        return damage * (LiveTuning.Get("status.frozen_shatter_damage", 1.5f) - 1f);
    }

    public static void AquaLamp(BreakableLamp lamp, Node caster)
    {
        if (lamp == null || ChildCasting(caster) || lamp.State == LampState.Shattered) return;
        lamp.Douse();
    }

    public static void PyreLamp(BreakableLamp lamp, Node caster)
    {
        if (lamp == null || ChildCasting(caster) || lamp.State == LampState.Shattered) return;
        lamp.Relight(LiveTuning.Get("field.lamp_fuse_s", 3f));
    }

    public static AquaField FreezeWater(Node world, Vector3 at, Node caster)
    {
        if (world == null || ChildCasting(caster)) return null;
        if (!WaterPatch.At(at)) return null;
        var ice = new AquaField { Name = "IceSheet", Kind = AquaFieldKind.BlackIce, Radius = LiveTuning.BlackIceRadius, Lifetime = LiveTuning.BlackIceDuration };
        world.AddChild(ice);
        ice.GlobalPosition = at;
        return ice;
    }

    public static int ChargePuddle(Vector3 at)
    {
        var patch = WaterPatch.Find(at);
        if (patch == null) return 0;
        int n = 0;
        foreach (var h in StatusHost.All.Where(h => GodotObject.IsInstanceValid(h) && h.Body != null && h.Has(StatusIds.Wet) && patch.Contains(h.Body.GlobalPosition)))
        {
            StatusRules.Apply(h, StatusIds.Charged, 1);
            n++;
        }
        return n;
    }
}

/// <summary>A wet patch in the test room. Hoarfrost on it lays Black Ice. Voltarc charges whoever is standing in it wet.</summary>
public partial class WaterPatch : StaticBody3D
{
    public float Radius = 3f;
    public static readonly List<WaterPatch> All = new();
    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);
    public bool Contains(Vector3 p)
    {
        var d = p - GlobalPosition; d.Y = 0f;
        return d.Length() <= Radius && Mathf.Abs(p.Y - GlobalPosition.Y) < 2f;
    }
    public static bool At(Vector3 p) => Find(p) != null;
    public static WaterPatch Find(Vector3 p) => All.FirstOrDefault(w => GodotObject.IsInstanceValid(w) && w.IsInsideTree() && w.Contains(p));
}
