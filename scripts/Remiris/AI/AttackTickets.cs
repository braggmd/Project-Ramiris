using System;
using System.Collections.Generic;
using Godot;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.AI;

/// <summary>v9 AI (12/04): weighted attack tickets, per target. Replaces the flat "two at once" count inside
/// <see cref="EnemyAI"/>.TurnFree. Every foe has a weight (a cultist 1, a Hulk or Binder 2, a Skirler half); a target can
/// have at most its budget of weight coming in or swinging at once, so one Hulk fills the space two cultists would, and four
/// Skirlers can rush where two cultists could. Per target, so in co-op each seat (and a companion) gets its own budget.
/// The director moves the budget a little (Peak +0.5, a breather -1, never under one attacker). A feral pack (its
/// Warden is dead, Oriid's card 12/04) ignores tickets. Other threads can refuse a ticket through <see cref="Veto"/>
/// (the combat thread's Pack Law and duel standoff).</summary>
public static class AttackTickets
{
    /// <summary>Return true to refuse this foe a ticket right now.</summary>
    public static readonly List<Func<EnemyAI, bool>> Veto = new();
    public static int Granted { get; private set; }
    public static int Refused { get; private set; }
    public static int Vetoed { get; private set; }
    public static void ResetCounts() => Granted = Refused = Vetoed = 0;

    // PROTOTYPE attack weights (data/ai/ai_tuning.json "attack_turns"); every other foe weighs 1
    public static float WeightHulk = 2f, WeightBinder = 2f, WeightWarden = 1.5f, WeightBeast = 1.5f, WeightSkirler = 0.5f;

    public static float Weight(EnemyAI e) => e?.Def == null ? 1f : e.Def.Id switch
    {
        "thrall_hulk" => WeightHulk,
        "binder" => WeightBinder,
        "thrall_warden" => WeightWarden,
        "beast" => WeightBeast,
        "skirler" => WeightSkirler,
        _ => 1f,
    };

    public static float Budget(Node3D target)
    {
        bool easier = GameDifficulty.IsEasier;
        float b = easier ? LiveTuning.Get("ai.ticket_budget_easier", Constants.AiTicketBudgetEasier)
                         : LiveTuning.Get("ai.ticket_budget", Constants.AiTicketBudget);
        return Mathf.Max(1f, b + PacingDirector.Fight.TicketDelta);
    }

    /// <summary>Weight already coming in or swinging at this target, not counting <paramref name="self"/>.</summary>
    public static float InUse(SceneTree tree, Node3D target, EnemyAI self)
    {
        float w = 0f;
        foreach (var n in tree.GetNodesInGroup("enemy"))
            if (n is EnemyAI e && e != self && GodotObject.IsInstanceValid(e) && e.Target?.Body == target && e.Attacking && !Squads.IsFeral(e))
                w += Weight(e);
        return w;
    }

    /// <summary>May this foe come in now? Feral foes always may; a vetoed one never; else its weight must fit the budget
    /// (a foe heavier than the whole budget may come only when nobody else is).</summary>
    public static bool TryTake(EnemyAI e)
    {
        if (e?.Target?.Body == null || !e.IsInsideTree()) return true;
        foreach (var v in Veto)
            if (v(e)) { Vetoed++; Refused++; return false; }
        if (Squads.IsFeral(e)) { Granted++; return true; }
        bool ok = Fits(e);
        if (ok) Granted++; else Refused++;
        return ok;
    }

    /// <summary>Would this foe's weight fit the budget now (no veto, no counting)? v10 polish: a foe jumping on the player's
    /// opening skips its own wait, but not the budget (a third raider used to swing at once on every whiff).</summary>
    public static bool Fits(EnemyAI e)
    {
        if (e?.Target?.Body == null || !e.IsInsideTree() || Squads.IsFeral(e)) return true;
        float used = InUse(e.GetTree(), e.Target.Body, e), budget = Budget(e.Target.Body), w = Weight(e);
        return used + w <= budget + 0.01f || used <= 0.01f;
    }
}
