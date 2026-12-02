using Godot;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.AI;

/// <summary>v9 powers pass: every mark a power leaves changes how a foe behaves, and the foe shows it.
///   dazzled  - blinded: flinches, and its strikes miss while it lasts
///   revealed - marked: takes more damage from everything
///   charged  - a hit during its windup jolts it out of the attack
///   detuned  - rattled by Thrum: guard open (a Warden's Defense is broken), takes more damage
/// Burn, chilled, frozen and stunned keep their older reactions in EnemyAI.cs.
/// PROTOTYPE [GUESS]: Claude's design, not signed off by Oriid.</summary>
public partial class EnemyAI
{
    public int DazzledMisses { get; private set; }
    public int Jolts { get; private set; }
    public int Rattles { get; private set; }

    /// <summary>Damage multiplier from the marks on this foe.</summary>
    public float PowerVulnerability =>
        (Host != null && Host.Has(StatusIds.Revealed) ? Constants.MarkedDamageMult : 1f) *
        (Host != null && Host.Has(StatusIds.Detuned) ? Constants.RattledDamageMult : 1f);

    /// <summary>Seconds this foe's feet stay frozen to the ground (Hoarfrost heavy shard). It can still turn and swing.</summary>
    public float PinnedT { get; private set; }
    public int Pins { get; private set; }
    public void Pin(float seconds)
    {
        if (seconds <= 0f || State == AiState.Dead) return;
        bool fresh = PinnedT <= 0f;
        PinnedT = Mathf.Max(PinnedT, seconds);
        if (!fresh) return;
        Pins++;
        Remiris.Feedback.DamageNumber.SpawnText(GetParent(), GlobalPosition + Vector3.Up * (Def.Height + 0.4f), "PINNED", PolarityVisuals.Color(Polarity.Kinetic));
    }

    void SetupPowerReactions()
    {
        var prev = Health.IncomingMultiplier;
        Health.IncomingMultiplier = () => (prev?.Invoke() ?? 1f) * PowerVulnerability;
        Health.OnDamaged += (amt, src) =>
        {
            if (amt <= 0f || Health.IsDead || State != AiState.Windup || !Host.Has(StatusIds.Charged)) return;
            Jolts++;
            PowerPopup("JOLT", Polarity.Electrostatic);
            React("jolt", Constants.JoltStagger);
        };
        Host.OnStatusChanged += (h, id, added) =>
        {
            if (!added || State == AiState.Dead) return;
            if (id == StatusIds.Dazzled) { PowerPopup("BLINDED", Polarity.Luminous); React("dazzled", Constants.DazzleFlinch); }
            else if (id == StatusIds.Detuned)
            {
                Rattles++;
                PowerPopup(Kind == ThrallKind.Warden ? "GUARD BROKEN" : "RATTLED", Polarity.Resonant);
                if (Kind == ThrallKind.Warden) GuardBrokenT = Mathf.Max(GuardBrokenT, Constants.RattledDuration);
                React("rattled", Constants.RattleFlinch);
            }
            else if (id == StatusIds.Revealed) PowerPopup("MARKED", Polarity.Luminous);
        };
    }

    /// <summary>A dazzled foe swings at where it thinks you are. True = this strike misses.</summary>
    bool PowerMiss()
    {
        if (Host == null || !Host.Has(StatusIds.Dazzled)) return false;
        DazzledMisses++;
        PowerPopup("MISS", Polarity.Luminous);
        return true;
    }

    void PowerPopup(string text, Polarity p)
    {
        if (!IsInsideTree()) return;
        var world = GetTree().CurrentScene ?? GetParent();
        Remiris.Feedback.DamageNumber.SpawnText(world, GlobalPosition + Vector3.Up * (Def.Height + 1.2f), text, PolarityVisuals.Color(p));
    }
}

public partial class EnemyAI
{
    /// <summary>Tests: run one strike check right now against a given target.</summary>
    public void DebugStrikeAt(IStealthTarget t) { Target = t; StrikeCheck(); }
}
