using System.Collections.Generic;
using Godot;
using Remiris.Shared;

namespace Remiris.Characters;

/// <summary>
/// v9 feel pass [DRAFT - Claude]: key poses per weapon-string step, after the art thread's Player Moves Kit
/// (vault Claude/art/Player_moves_and_Keeper_fights_v1_OPTION.md). Each step has a windup key and a strike-end key; the
/// active phase sweeps between them, recover eases back. A finisher holds its windup key for the last 4 frames (the
/// maul's hang at the top). A weave flares the off hand. Joint angles in radians (shoulder X raises the arm forward and
/// up, Z swings it out, elbow bends, spine Y twists, spine X leans forward). Frame counts stay with WeaponMovesets.
/// </summary>
public partial class HumanRig
{
    /// <summary>ShRX, ShRZ, ElR, SpineY, SpineX, two hands.</summary>
    readonly record struct Key(float ShX, float ShZ, float El, float Twist, float Lean, bool TwoHands = false);
    readonly record struct MovePose(Key Windup, Key Strike);

    static readonly Dictionary<string, MovePose> Moves = new()
    {
        // Street Cleaver (Slash)
        ["Rising cut"] = new(new(-0.3f, 0.30f, 0.4f, 0.50f, 0.05f), new(2.4f, 0.20f, 0.15f, -0.30f, -0.10f)),
        ["Return cut"] = new(new(1.4f, 0.90f, 0.5f, -0.80f, 0f), new(1.4f, -0.60f, 0.15f, 0.90f, -0.05f)),
        ["Cleave"] = new(new(2.9f, 0.20f, 1.0f, 0.60f, 0.15f), new(-0.2f, -0.10f, 0.10f, -0.70f, -0.35f)),
        // Guard Flechette (Pierce)
        ["Thrust"] = new(new(1.3f, 0.10f, 1.7f, 0.40f, 0f), new(1.55f, 0f, 0f, -0.15f, -0.15f)),
        ["Twin thrust"] = new(new(1.35f, 0.15f, 1.6f, -0.30f, 0f), new(1.5f, 0.05f, 0f, 0.20f, -0.15f)),
        ["Driving lunge"] = new(new(1.2f, 0.10f, 1.9f, 0.60f, 0.10f), new(1.6f, 0f, 0f, -0.30f, -0.35f)),
        // Shadow Needle (Jab): heights set per jab below
        ["Gut stab"] = new(new(0.8f, 0.20f, 1.8f, 0.50f, 0f), new(1.0f, 0f, 0.05f, -0.40f, -0.30f)),
        // Iron Maul one-handed (Blunt)
        ["Bash"] = new(new(1.2f, 1.00f, 0.8f, 0.90f, 0f), new(1.2f, -0.50f, 0.2f, -0.80f, -0.05f)),
        ["Backhand"] = new(new(1.2f, -0.60f, 0.8f, -0.80f, 0f), new(1.3f, 1.00f, 0.2f, 0.80f, -0.05f)),
        ["Overhead"] = new(new(3.0f, 0.10f, 0.9f, 0f, 0.20f, true), new(0.1f, 0f, 0.1f, 0f, -0.40f, true)),
        // unarmed
        ["Punch"] = new(new(1.3f, 0.10f, 1.8f, 0.30f, 0f), new(1.5f, 0f, 0f, -0.20f, -0.05f)),
        ["Cross"] = new(new(1.2f, 0.20f, 1.6f, -0.40f, 0f), new(1.5f, -0.10f, 0f, 0.40f, -0.10f)),
        ["Kick"] = new(new(0.6f, 0.60f, 1.0f, 0.30f, 0.20f), new(0.4f, 0.80f, 0.6f, -0.20f, 0.30f)),
    };
    static readonly float[] JabHeights = { 1.1f, 1.5f, 1.85f };
    int _jabN;
    public string MoveKey { get; private set; } = "";
    public bool OffHandFlare { get; private set; }

    /// <summary>The step's key-pose upper body, or false to fall back to the generic swing (Tight grip, unknown steps).</summary>
    bool StepPose(Remiris.Combat.StanceCombat cb, CombatPhase phase, float f)
    {
        string name = cb.LastStepName ?? "";
        if (cb.Grip == Grip.Tight || name.Length == 0) { MoveKey = ""; return false; }
        MovePose mp;
        if (name == "Jab")
        {
            if (phase == CombatPhase.Windup && _lastPhaseStep != CombatPhase.Windup) _jabN++;
            float h = JabHeights[_jabN % JabHeights.Length];
            mp = new(new(h - 0.25f, 0.15f, 1.6f, 0.25f, 0f), new(h, 0.05f, 0.05f, -0.15f, -0.05f));
        }
        else if (!Moves.TryGetValue(name, out mp)) { MoveKey = ""; return false; }
        _lastPhaseStep = phase;
        MoveKey = name;
        var rest = new Key(0.3f, 0.15f, 0.6f, 0f, 0f, mp.Windup.TwoHands);
        bool finisher = cb.CurrentStep.Finisher;
        float hang = 4f / 60f;
        Key k = phase switch
        {
            CombatPhase.Windup => Lerp(rest, mp.Windup, Ease(finisher ? Mathf.Clamp(f / Mathf.Max(0.05f, 1f - hang / Mathf.Max(0.05f, cb.PhaseLength)), 0f, 1f) : f)),
            CombatPhase.Active => Lerp(mp.Windup, mp.Strike, Ease(f)),
            _ => Lerp(mp.Strike, rest, Ease(f)),
        };
        Pose = $"move-{name.ToLowerInvariant().Replace(' ', '-')}-{phase.ToString().ToLowerInvariant()}";
        Set(Joint.ShRX, k.ShX); Set(Joint.ShRZ, k.ShZ); Set(Joint.ElR, k.El);
        Set(Joint.SpineY, k.Twist); Set(Joint.SpineX, _target[Joint.SpineX] + k.Lean);
        if (k.TwoHands) { Set(Joint.ShLX, k.ShX); Set(Joint.ShLZ, -k.ShZ); Set(Joint.ElL, k.El); }
        else { Set(Joint.ShLX, 0.7f); Set(Joint.ElL, 1.2f); Set(Joint.ShLZ, -0.35f); }   // the free hand out for balance
        OffHandFlare = cb.CurrentWeave != null || cb.WeavePending;
        if (OffHandFlare && !k.TwoHands)
        {   // power-hand press: the off hand flares forward, palm out, and the next step becomes the art
            Set(Joint.ShLX, 1.7f); Set(Joint.ElL, 0.1f); Set(Joint.ShLZ, -0.45f);
        }
        return true;
    }
    CombatPhase _lastPhaseStep = CombatPhase.Idle;

    static Key Lerp(Key a, Key b, float t) => new(Mathf.Lerp(a.ShX, b.ShX, t), Mathf.Lerp(a.ShZ, b.ShZ, t), Mathf.Lerp(a.El, b.El, t),
        Mathf.Lerp(a.Twist, b.Twist, t), Mathf.Lerp(a.Lean, b.Lean, t), a.TwoHands || b.TwoHands);
}
