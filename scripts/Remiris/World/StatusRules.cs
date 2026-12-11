using System.Collections.Generic;
using Godot;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.World;

public static class StatusIds
{
    // Thermal ladder + residue (BUILD_CONTEXT.md §7: heated -> smolder -> burn -> charred; wet fire -> steam)
    public const string Heated = "heated", Smolder = "smolder", Burn = "burn", Charred = "charred", Scorch = "scorch";
    public const string Chilled = "chilled";     // PROTOTYPE: what Thermal- leaves once no heat is left to strip
    public const string Frozen = "frozen";       // bottom of the cold ladder: ice skin that slows (art sheet v2; PROTOTYPE numbers)
    public const string Wet = "wet", Steam = "steam", Oil = "oil";
    // Other axes (ids are PROTOTYPE; the docs name the verbs, not the statuses)
    public const string Charged = "charged", Bound = "bound", Detuned = "detuned";
    public const string Dazzled = "dazzled", Revealed = "revealed", Shrouded = "shrouded";
    public const string Stunned = "stunned";     // v5 Electricity: living hosts are stunned (PROTOTYPE 1.5 s)

    /// <summary>Pseudo-ids for the two signs of the Thermal write. Rules resolve them into real statuses.</summary>
    public const string HeatWrite = "+heat", StripWrite = "-heat";
}

public enum ApplyOutcome { Applied, Escalated, Cancelled, Converted, Refused, Removed }

public readonly record struct ApplyResult(ApplyOutcome Outcome, string FinalId, string Note);

/// <summary>
/// The only pairing table (BUILD_CONTEXT.md §7: "StatusLibrary + StatusRules are the only pairing table. Apply never
/// switches on skill id." Order: Resolve -> ConvertsFrom -> CanApply -> Removes/cancel -> stack).
/// Polarity verbs ask for a status id; this class decides what actually happens on that host.
/// The ladder order and wet/oil behaviour are from the docs; durations, stack caps and the Chilled floor are PROTOTYPE.
/// </summary>
public static class StatusRules
{
    public readonly record struct Def(float Duration, int MaxStacks);

    // Duration <= 0 = permanent until removed.
    /// <summary>Multiplier on every timed status written while it is set (dual same-element amplify sets x1.6).</summary>
    public static float DurationScale = 1f;

    public static Def Lookup(string id)
    {
        var def = Library[id]; // direct; do not call Lookup
        // v6.2.8: all timed status durations (and Charge stacks) read live Tuning
        return id switch
        {
            StatusIds.Burn => new Def(LiveTuning.BurnDuration, LiveTuning.BurnMaxStacks),
            StatusIds.Charred => new Def(LiveTuning.CharredCooldown, 1),
            StatusIds.Scorch => new Def(LiveTuning.BurnDuration, LiveTuning.BurnMaxStacks),
            StatusIds.Charged => new Def(LiveTuning.ChargedDuration, LiveTuning.ChargeMaxStacks),
            StatusIds.Heated => def with { Duration = LiveTuning.HeatedDuration },
            StatusIds.Smolder => def with { Duration = LiveTuning.SmolderDuration },
            StatusIds.Chilled => def with { Duration = LiveTuning.ChilledDuration },
            StatusIds.Frozen => def with { Duration = LiveTuning.FrozenDuration },
            StatusIds.Steam => def with { Duration = LiveTuning.SteamDuration },
            StatusIds.Bound => def with { Duration = LiveTuning.BoundDuration },
            StatusIds.Detuned => def with { Duration = LiveTuning.DetunedDuration },
            StatusIds.Dazzled => def with { Duration = LiveTuning.DazzledDuration },
            StatusIds.Revealed => def with { Duration = LiveTuning.RevealedDuration },
            StatusIds.Shrouded => def with { Duration = LiveTuning.ShroudedDuration },
            StatusIds.Stunned => def with { Duration = LiveTuning.StunDuration },
            _ => def,
        };
    }

    public static readonly Dictionary<string, Def> Library = new()
    {
        { StatusIds.Heated,   new(LiveTuning.HeatedDuration, 1) },
        { StatusIds.Smolder,  new(LiveTuning.SmolderDuration, 1) },
        { StatusIds.Burn,     new(Constants.BurnDuration, Constants.BurnMaxStacks) },  // live via Lookup
        { StatusIds.Charred,  new(Constants.CharredCooldown, 1) },  // live via Lookup. A cooldown, not permanent.
        { StatusIds.Scorch,   new(Constants.BurnDuration, Constants.BurnMaxStacks) },  // live via Lookup
        { StatusIds.Chilled,  new(LiveTuning.ChilledDuration, 1) },
        { StatusIds.Frozen,   new(LiveTuning.FrozenDuration, 1) },
        { StatusIds.Wet,      new(0f, 1) },
        { StatusIds.Steam,    new(LiveTuning.SteamDuration, 1) },
        { StatusIds.Oil,      new(0f, 1) },
        { StatusIds.Charged,  new(Constants.ChargedDuration, Constants.ChargeMaxStacks) },  // live via Lookup
        { StatusIds.Bound,    new(LiveTuning.BoundDuration, 1) },
        { StatusIds.Detuned,  new(LiveTuning.DetunedDuration, 1) },
        { StatusIds.Dazzled,  new(LiveTuning.DazzledDuration, 1) },
        { StatusIds.Revealed, new(LiveTuning.RevealedDuration, 1) },
        { StatusIds.Shrouded, new(LiveTuning.ShroudedDuration, 1) },
        { StatusIds.Stunned,  new(LiveTuning.StunDuration, 1) },
    };

    /// <summary>What a status decays into when its timer runs out (residue / cooling). Missing = just removed.</summary>
    public static readonly Dictionary<string, string> ExpiresInto = new()
    {
        { StatusIds.Burn, StatusIds.Charred },   // doc: "Expire can leave residue (charred, fractured)"
        { StatusIds.Smolder, StatusIds.Heated }, // PROTOTYPE: smolder cools back to heated
        { StatusIds.Frozen, StatusIds.Chilled }, // PROTOTYPE: ice thaws back to chilled
    };

    // Ladder used by both thermal signs.
    static readonly string[] HeatLadder = { StatusIds.Heated, StatusIds.Smolder, StatusIds.Burn };

    public static ApplyResult Apply(StatusHost h, string id, int stacks = 1)
    {
        // A downed body has dropped its statuses; a later blast must not light it again (it would cool into a charred residue on a corpse).
        if (h.Body != null && Remiris.Characters.HealthComponent.FindOn(h.Body) is { IsDead: true }
            && id is StatusIds.HeatWrite or StatusIds.Heated or StatusIds.Smolder or StatusIds.Burn or StatusIds.Scorch or StatusIds.Charred)
            return new ApplyResult(ApplyOutcome.Refused, id, "down");
        var mat = MaterialProfiles.Get(h.Material);
        switch (id)
        {
            case StatusIds.HeatWrite: return Heat(h, mat, stacks);
            case StatusIds.StripWrite: return Strip(h, stacks);
        }

        // Tier 1. Burning is put out by wet. A full charge meeting wet stuns. Charged plus burning is not a pair.
        if (id == StatusIds.Wet && (h.Has(StatusIds.Burn) || h.Stacks(StatusIds.Charged) >= Lookup(StatusIds.Charged).MaxStacks))
            return FieldChemistry.Douse(h);
        if (id == StatusIds.Charged && h.Has(StatusIds.Wet))
        {
            var poured = ApplyStacked(h, stacks, StatusIds.Charged);
            FieldChemistry.Conduct(h);
            return poured;
        }

        // CanApply gates
        if (id == StatusIds.Detuned && !mat.Crystal) return new(ApplyOutcome.Refused, id, "only crystal detunes");
        if (id == StatusIds.Stunned && !h.Living) return new(ApplyOutcome.Refused, id, "only living hosts are stunned");
        if ((id == StatusIds.Revealed || id == StatusIds.Dazzled) && h.Has(StatusIds.Shrouded))
            return new(ApplyOutcome.Cancelled, id, "shroud swallows the light");   // oppose pair
        if (id == StatusIds.Shrouded) { h.Remove(StatusIds.Revealed); h.Remove(StatusIds.Dazzled); }

        return ApplyStacked(h, stacks, id);
    }

    static ApplyResult ApplyStacked(StatusHost h, int stacks, string id)
    {
        var def = Lookup(id);
        int now = Mathf.Min(def.MaxStacks, h.Stacks(id) + stacks);
        bool had = h.Has(id);
        h.Set(id, now, def.Duration);
        return new(had ? ApplyOutcome.Escalated : ApplyOutcome.Applied, id, $"{id} x{now}");
    }

    static ApplyResult Heat(StatusHost h, MaterialProfile mat, int steps)
    {
        steps = Mathf.Max(1, Mathf.RoundToInt(steps * mat.Thermal));
        string note = "";
        for (int i = 0; i < steps; i++)
        {
            // Wet fire -> steam: the heat is spent boiling the water; the ladder is not skipped.
            if (h.Has(StatusIds.Wet)) { h.Remove(StatusIds.Wet); h.Set(StatusIds.Steam, 1, LiveTuning.SteamDuration); note = "wet -> steam"; continue; }
            // Oil flashes to burning (flammable hosts).
            if (h.Has(StatusIds.Oil) && mat.Flammable) { h.Remove(StatusIds.Oil); SetLadder(h, StatusIds.Burn); note = "pitch flash -> burn"; continue; }
            // Oppose pairs: heat thaws ice first (frozen -> chilled), then cancels chill.
            if (h.Has(StatusIds.Frozen)) { h.Remove(StatusIds.Frozen); h.Set(StatusIds.Chilled, 1, LiveTuning.ChilledDuration); note = "ice thawed -> chilled"; continue; }
            if (h.Has(StatusIds.Chilled)) { h.Remove(StatusIds.Chilled); note = "chill cancelled"; continue; }
            int rung = LadderRung(h);
            int cap = mat.Flammable && !h.Has(StatusIds.Charred) ? 2 : 0; // non-flammable, or charred during its cooldown, tops out at heated
            int next = Mathf.Min(rung + 1, cap);
            SetLadder(h, HeatLadder[next]);
            note = HeatLadder[next];
        }
        var top = h.TopThermal() ?? note;
        return new(ApplyOutcome.Escalated, top, note);
    }

    static ApplyResult Strip(StatusHost h, int steps)
    {
        string note = "";
        for (int i = 0; i < steps; i++)
        {
            if (h.Has(StatusIds.Steam)) { h.Remove(StatusIds.Steam); h.Set(StatusIds.Wet, 1, 0f); note = "steam condenses -> wet"; continue; } // PROTOTYPE
            int rung = LadderRung(h);
            if (rung > 0) { SetLadder(h, HeatLadder[rung - 1]); note = HeatLadder[rung - 1]; continue; }
            if (rung == 0) { h.Remove(StatusIds.Heated); note = "heat stripped"; continue; }
            // Art sheet v2 Thermal WORLD: "freezes water" - wet goes straight to an ice skin.
            if (h.Has(StatusIds.Wet)) { h.Remove(StatusIds.Wet); h.Set(StatusIds.Frozen, 1, LiveTuning.FrozenDuration); note = "wet -> frozen"; continue; }
            // v5 (Oriid): frost only takes hold of ORGANICS. A dry object is cooled (above) but never chilled or frozen.
            if (!h.Organic) { if (note == "") note = "not organic - frost finds nothing to bite"; break; }
            if (h.Has(StatusIds.Chilled) || h.Has(StatusIds.Frozen))
            {
                h.Remove(StatusIds.Chilled);
                h.Set(StatusIds.Frozen, 1, LiveTuning.FrozenDuration); note = StatusIds.Frozen;   // bottom of the ladder
                continue;
            }
            h.Set(StatusIds.Chilled, 1, LiveTuning.ChilledDuration); note = StatusIds.Chilled;
        }
        return new(ApplyOutcome.Removed, h.TopThermal() ?? (h.Has(StatusIds.Frozen) ? StatusIds.Frozen : h.Has(StatusIds.Chilled) ? StatusIds.Chilled : "none"), note);
    }

    static int LadderRung(StatusHost h)
    {
        for (int i = HeatLadder.Length - 1; i >= 0; i--) if (h.Has(HeatLadder[i])) return i;
        return -1;
    }

    static void SetLadder(StatusHost h, string id)
    {
        foreach (var s in HeatLadder) if (s != id) h.Remove(s);
        var def = Lookup(id);
        int stacks = id == StatusIds.Burn ? Mathf.Min(def.MaxStacks, h.Stacks(id) + 1) : 1;
        h.Set(id, stacks, def.Duration);
        if (id == StatusIds.Heated && !h.Profile.Flammable)
        {
            var scorch = Lookup(StatusIds.Scorch);
            h.Set(StatusIds.Scorch, Mathf.Min(scorch.MaxStacks, h.Stacks(StatusIds.Scorch) + 1), scorch.Duration);
        }
    }
}
