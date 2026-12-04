using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Characters;
using Remiris.Shared;
using Remiris.World;
using Remiris.Tuning;

namespace Remiris.Field;

/// <summary>v6: Aqua (the 7th power, Oriid A-1) and its six cross reactions (WB-G11 PROPOSED, pending Oriid -
/// placeholders like the v5.7 twelve). "Sync" = casting with both hands at once (Oriid WB-G3).</summary>
public partial class PolarityCaster
{
    public AquaField LastAquaField { get; private set; }
    public int LastSoaked { get; private set; }
    public int LastMudMade { get; private set; }
    public int LastMudDried { get; private set; }
    public float LastChainReach { get; private set; }

    /// <summary>The six proposed Aqua cross reactions (order doesn't matter).</summary>
    public static readonly Dictionary<(Polarity, Polarity), Reaction> AquaReactions = new()
    {
        { Key(Polarity.Thermal, Polarity.Aqua),       new("Steam Veil",       ReactionKind.SteamVeil,       false) },   // Pyre + Aqua
        { Key(Polarity.Kinetic, Polarity.Aqua),       new("Black Ice",        ReactionKind.BlackIce,        false) },   // Hoarfrost + Aqua
        { Key(Polarity.Electrostatic, Polarity.Aqua), new("Conductive Surge", ReactionKind.ConductiveSurge, false) },   // Volt + Aqua
        { Key(Polarity.Luminous, Polarity.Aqua),      new("Prism Mist",       ReactionKind.PrismMist,       false) },   // Dawnlight + Aqua
        { Key(Polarity.Gravitational, Polarity.Aqua), new("Maelstrom",        ReactionKind.Maelstrom,       false) },   // Draw + Aqua
        { Key(Polarity.Resonant, Polarity.Aqua),      new("Breaker Wave",     ReactionKind.BreakerWave,     false) },   // Thrum + Aqua
    };

    /// <summary>Douse: a water spray at the aim point. Wets every host within AquaSprayRadius (puts fire out), splashes living
    /// foes for a little damage, shoves loose bodies, and turns dirt patches there to mud.</summary>
    void Douse(Ctx c)
    {
        var at = c.End;
        float r = LiveTuning.AquaSprayRadius * Mathf.Max(1f, _pot);
        var col = PolarityVisuals.Color(Polarity.Aqua);
        LastSoaked = 0;
        foreach (var h in StatusHost.All.ToArray())
        {
            if (!h.IsInsideTree() || h.Body == null || h.Body == _owner) continue;
            if (h.Body.GlobalPosition.DistanceTo(at) > r + 0.6f && h != c.Host) continue;
            AquaField.AquaWet(h); LastSoaked++;
            if (h.IsAlly) continue;
            var hp = HealthComponent.FindOn(h.Body);
            if (hp != null && !hp.IsDead) { hp.Damage(ScalePower(Mathf.Lerp(LiveTuning.AquaDamageMin, LiveTuning.AquaDamageMax, c.Charge) * _pot), _owner); LastStruck.Add(h.Body); }
            if (h.Body is RigidBody3D rb && !rb.Freeze) { rb.Sleeping = false; rb.ApplyCentralImpulse(c.Dir * Mathf.Lerp(LiveTuning.AquaPushMin, LiveTuning.AquaPushMax, c.Charge) * rb.Mass * 0.5f); }
        }
        LastMudMade = DirtPatch.SoakAt(at, r);
        PolarityFx.Ring(World, at + Vector3.Up * 0.05f, col, r, 0.6f).RotationDegrees = new Vector3(90, 0, 0);
        PolarityFx.Burst(World, at, Polarity.Aqua, false, 1.1f);
        Say($"Douse at {c.Name}: {LastSoaked} wet{(LastMudMade > 0 ? $", {LastMudMade} dirt patch(es) to MUD" : "")} (cost {c.Cost:0.0})");
    }

    /// <summary>v6: fire dries mud (any Pyre impact, and Steam Veil).</summary>
    void DryMud(Vector3 at, float r) { LastMudDried = DirtPatch.DryAt(at, r); }

    AquaField SpawnAquaField(AquaFieldKind k, Vector3 at, float r, float life)
    {
        r *= SyncScale; life *= SyncScale;   // v6.2.1 heavy placeholder
        var f = new AquaField { Kind = k, Radius = r, Lifetime = life, Owner3D = _owner, TopLevel = true };
        f.Position = at;
        World.AddChild(f);
        LastAquaField = f; LastComboRadius = r;
        return f;
    }

    void ComboSteamVeil(Ctx c)
    {
        var at = c.End + c.Normal * 0.2f + Vector3.Up * 0.8f;
        var f = SpawnAquaField(AquaFieldKind.SteamVeil, at, LiveTuning.SteamVeilRadius, LiveTuning.SteamVeilDuration);
        DryMud(c.End, LiveTuning.SteamVeilRadius);
        PolarityFx.Burst(World, at, Polarity.Thermal, false, 1.2f);
        Say($"STEAM VEIL r {f.Radius:0.0} m for {f.Lifetime:0} s: blocks sight, scalds {LiveTuning.SteamVeilScaldPerSec:0}/s (cost {c.Cost:0.0})");
    }

    void ComboBlackIce(Ctx c)
    {
        var at = c.Hit && c.Normal.Y > 0.6f ? c.End : FloorBelow(c.End);
        var f = SpawnAquaField(AquaFieldKind.BlackIce, at, LiveTuning.BlackIceRadius, LiveTuning.BlackIceDuration);
        // the cast itself soaks the ground first, so everything standing in the sheet is Wet -> Frozen at once
        foreach (var h in StatusHost.All.ToArray().Where(h => h.IsInsideTree() && h.Body != null && h.Body != _owner && !h.IsAlly && f.Contains(h.Body.GlobalPosition)))
            if (h.Has(StatusIds.Wet)) { h.Remove(StatusIds.Wet); h.SetTimed(StatusIds.Frozen, 1, LiveTuning.FrozenDuration); LastStruck.Add(h.Body); }
        Say($"BLACK ICE r {f.Radius:0.0} m for {f.Lifetime:0} s: enemies slip and slow x{LiveTuning.BlackIceSlowMult:0.00}; {f.FrozenOnForm + LastStruck.Count} wet target(s) frozen (cost {c.Cost:0.0})");
    }

    Vector3 FloorBelow(Vector3 p)
    {
        using var q = PhysicsRayQueryParameters3D.Create(p + Vector3.Up * 0.5f, p + Vector3.Down * 30f);
        q.Exclude = new Godot.Collections.Array<Rid> { _owner.GetRid() };
        var hit = _owner.GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count > 0 ? (Vector3)hit["position"] : p;
    }

    /// <summary>Conductive Surge: a chain bolt whose reach grows through Wet targets, water and mud.</summary>
    void ComboConductiveSurge(Ctx c)
    {
        float t = c.Charge;
        float total = L(LiveTuning.BoltDamageMin, LiveTuning.BoltDamageMax, t), chain = L(LiveTuning.BoltChainMin, LiveTuning.BoltChainMax, t) * LiveTuning.ConductiveSurgeChainMult;
        int maxN = Mathf.RoundToInt(L(LiveTuning.BoltTargetsMin, LiveTuning.BoltTargetsMax, t)) + 2;
        var col = PolarityVisuals.Color(Polarity.Electrostatic);
        var foes = LivingFoes().ToList();
        foreach (var f in foes) if (f.Body.GlobalPosition.DistanceTo(c.End) <= LiveTuning.AquaSprayRadius) AquaField.AquaWet(f);   // the water half soaks the strike point
        var struck = new List<StatusHost>();
        var first = c.Host;
        if (first != null && foes.Contains(first)) struck.Add(first);
        float maxReach = 0f;
        while (struck.Count < maxN)
        {
            var from = struck.Count > 0 ? Center(struck[^1]) : c.End;
            bool wetFrom = struck.Count == 0 ? DirtPatch.MudAt(c.End) || first?.Has(StatusIds.Wet) == true : struck[^1].Has(StatusIds.Wet) || DirtPatch.MudAt(struck[^1].Body.GlobalPosition);
            StatusHost next = null; float best = float.MaxValue;
            foreach (var f in foes)
            {
                if (struck.Contains(f)) continue;
                bool wet = wetFrom || f.Has(StatusIds.Wet) || DirtPatch.MudAt(f.Body.GlobalPosition);
                float reach = chain * (wet ? LiveTuning.WetArcRangeMult : 1f), dd = Center(f).DistanceTo(from);
                if (dd <= reach && dd < best) { best = dd; next = f; maxReach = Mathf.Max(maxReach, reach); }
            }
            if (next == null) break;
            PolarityFx.Arc(World, from, Center(next), col, 0.6f, 10);
            struck.Add(next);
        }
        LastChainReach = maxReach;
        float each = ScalePower(struck.Count > 0 ? total / struck.Count : 0f);
        LastBoltEach = each; LastShockTotal = total;
        foreach (var s in struck)
        {
            HealthComponent.FindOn(s.Body)?.Damage(each, _owner);
            s.Apply(StatusIds.Stunned);
            LastStruck.Add(s.Body); LastComboDamage[s.Body] = each;
        }
        PolarityFx.Burst(World, c.End, Polarity.Aqua, false, 1.2f);
        Say($"CONDUCTIVE SURGE {total:0} over {struck.Count} (chain {chain:0.0} m, x{LiveTuning.WetArcRangeMult} through wet / water / mud) (cost {c.Cost:0.0})");
    }

    void ComboPrismMist(Ctx c)
    {
        var at = c.End + c.Normal * 0.3f + Vector3.Up * 0.6f;
        var f = SpawnAquaField(AquaFieldKind.PrismMist, at, LiveTuning.PrismMistRadius, LiveTuning.PrismMistDuration);
        PolarityFx.Burst(World, at, Polarity.Luminous, false, 1.4f);
        Say($"PRISM MIST: {f.Dazzled} dazzled, {f.RevealedHides} hide spot(s) and {f.RevealedItems} item(s) revealed for {f.Lifetime:0} s (cost {c.Cost:0.0})");
    }

    void ComboMaelstrom(Ctx c)
    {
        var at = c.Hit && c.Normal.Y > 0.6f ? c.End : FloorBelow(c.End);
        var f = SpawnAquaField(AquaFieldKind.Maelstrom, at, LiveTuning.MaelstromRadius, LiveTuning.MaelstromDuration);
        foreach (var h in LivingFoes().Where(h => h.Body.GlobalPosition.DistanceTo(at) <= f.Radius)) { AquaField.AquaWet(h); LastStruck.Add(h.Body); }
        DirtPatch.SoakAt(at, f.Radius);
        Say($"MAELSTROM r {f.Radius:0.0} m: pulls to the centre for {f.Lifetime:0} s and soaks ({LastStruck.Count} wet) (cost {c.Cost:0.0})");
    }

    void ComboBreakerWave(Ctx c)
    {
        var at = c.Hit ? c.End + c.Normal * 0.3f : _owner.GlobalPosition + c.Dir * 3f;
        LastComboRadius = LiveTuning.BreakerWaveRadius;
        int bodies = Blast(at, LiveTuning.BreakerWaveRadius * SyncScale, LiveTuning.BreakerWavePush * SyncScale, LiveTuning.BreakerWaveDamage * SyncScale, heat: false);
        foreach (var h in StatusHost.All.ToArray().Where(h => h.IsInsideTree() && h.Body != null && h.Body != _owner && h.Body.GlobalPosition.DistanceTo(at) <= LiveTuning.BreakerWaveRadius))
        { AquaField.AquaWet(h); if (!h.IsAlly) LastStruck.Add(h.Body); }
        DirtPatch.SoakAt(at, LiveTuning.BreakerWaveRadius);
        PolarityFx.Ripples(World, at, PolarityVisuals.Color(Polarity.Aqua), LiveTuning.BreakerWaveRadius, 3, 0.1f);
        Say($"BREAKER WAVE: {bodies} bodies thrown, {LastStruck.Count} knocked back + wet (cost {c.Cost:0.0})");
    }

    /// <summary>v6.2.1 (Oriid pt87u) PROTOTYPE heavy Radiant sync: one big strike from above on the locked / aimed target
    /// (high damage + stun) with a small splash.</summary>
    void ComboLightningStrike(Ctx c)
    {
        var col = PolarityVisuals.Color(Polarity.Electrostatic);
        var at = c.Host?.Body is Node3D hb ? Center(c.Host) : c.End;
        PolarityFx.Arc(World, at + Vector3.Up * 14f, at, col, 0.6f, 9);
        PolarityFx.Burst(World, at, Polarity.Electrostatic, false, 1.4f);
        LastStruck.Clear(); LastComboDamage.Clear();
        LastComboRadius = LiveTuning.LightningStrikeSplash;
        float main = L(LiveTuning.LightningStrikeDamageMin, LiveTuning.LightningStrikeDamageMax, c.Charge);
        foreach (var h in LivingFoes().ToList())
        {
            bool isMain = h == c.Host;
            if (!isMain && Center(h).DistanceTo(at) > LiveTuning.LightningStrikeSplash) continue;
            var hp = HealthComponent.FindOn(h.Body);
            float dmg = ScalePower(isMain ? main : main * LiveTuning.LightningStrikeSplashMult);
            hp.Damage(dmg, _owner); h.Apply(StatusIds.Stunned);
            LastStruck.Add(h.Body); LastComboDamage[h.Body] = dmg;
        }
        Say($"LIGHTNING STRIKE {main:0} dmg + stun, {LiveTuning.LightningStrikeSplash:0} m splash x{LiveTuning.LightningStrikeSplashMult:0.00} ({LastStruck.Count} struck, cost {c.Cost:0.0})");
    }
}
