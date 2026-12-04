using Godot;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.AI;

/// <summary>v9 AI round 3 (12/04): a minded cultist reads the ground (the magic thread's <see cref="ElementSense"/>).
/// Standing in fire, live water, live metal or steam, it steps out. Standing in a set-up the player can use on it
/// (a pool or wet ground, oil or sludge, ice) while it hunts, it steps onto clean ground before it closes.
/// Thralls are mindless and walk through all of it; a Warden holds its ground (it never turns). Off with ai.hazard = 0.</summary>
public partial class EnemyAI
{
    public int HazardSteps { get; private set; }
    public int SetupSteps { get; private set; }
    public string LastHazardStep { get; private set; } = "";
    float _hazLookT, _hazStepT;
    Vector3 _hazTo;
    public Vector3 HazardStepTo => _hazTo;
    public float HazardStepT => _hazStepT;

    public static bool HazardSenseOn => Remiris.Tuning.LiveTuning.Get("ai.hazard", 1f) > 0.5f;

    const ElementSense.Hazards Setup = ElementSense.Hazards.LiveWater | ElementSense.Hazards.Sludge | ElementSense.Hazards.Ice | ElementSense.Hazards.Wet;

    /// <summary>True while it is stepping off bad ground (the rest of the brain waits this frame).</summary>
    bool HazardTick(float d)
    {
        if (Factions.Of(this) != WorldSide.Cult || Blind || !HazardSenseOn || Dormant || _frozenByDirector || Holding) return false;
        float sf = SpeedFactor;
        if (State is AiState.Windup or AiState.Strike or AiState.Stunned or AiState.Staggered or AiState.Dead) { _hazStepT = 0f; return false; }
        if (_hazStepT > 0f)
        {
            _hazStepT -= d;
            MoveTo(_hazTo, Def.ChaseSpeed * sf);
            if (Flat(_hazTo - GlobalPosition).Length() < 0.4f) _hazStepT = 0f;
            return true;
        }
        if ((_hazLookT -= d) > 0f) return false;
        _hazLookT = Constants.AiHazardLook;
        var here = ElementSense.HazardsAt(GlobalPosition);
        bool harmful = (here & ElementSense.Harmful) != 0;
        bool hunting = State is AiState.Chase or AiState.Search or AiState.Circle or AiState.Approach or AiState.Recover;
        var setup = here & Setup;
        if (setup == ElementSense.Hazards.Wet && Weather.Active && Weather.StateAt(GlobalPosition).Wet) setup = 0;   // rain: no dry ground to find
        bool trap = !harmful && setup != 0 && hunting && Target?.Body != null && IsInstanceValid(Target.Body)
                    && Flat(Target.Body.GlobalPosition - GlobalPosition).Length() <= Constants.AiSetupWary;
        if (!harmful && !trap) return false;
        var bad = harmful ? ElementSense.Harmful : ElementSense.Harmful | setup;
        if (!CleanSpot(bad, out var to)) return false;
        _hazTo = to; _hazStepT = 1.6f;
        if (harmful) HazardSteps++; else SetupSteps++;
        LastHazardStep = harmful ? "off " + (here & ElementSense.Harmful) : "out of " + setup;
        AiDecisionLog.Note("hazard", Name + " steps " + LastHazardStep);
        if (HasToken) AttackToken.Release(this);
        MoveTo(_hazTo, Def.ChaseSpeed * sf);
        return true;
    }

    /// <summary>The nearest clean ground in 8 directions at 1.5, 3 and 4.5 m, biased toward its prey when hunting.</summary>
    bool CleanSpot(ElementSense.Hazards bad, out Vector3 to)
    {
        to = GlobalPosition;
        var lean = Target?.Body != null && IsInstanceValid(Target.Body) ? Flat(Target.Body.GlobalPosition - GlobalPosition) : Vector3.Zero;
        float best = float.MaxValue; bool found = false;
        for (int ring = 1; ring <= 3 && !found; ring++)
            for (int i = 0; i < 8; i++)
            {
                var dir = Vector3.Forward.Rotated(Vector3.Up, Mathf.Tau * i / 8f);
                var p = GlobalPosition + dir * (1.5f * ring);
                if ((ElementSense.HazardsAt(p) & bad) != 0 || (ElementSense.HazardsAt(p + dir * 0.75f) & bad) != 0) continue;   // clear of the edge
                float score = -dir.Dot(lean.LengthSquared() > 0.01f ? lean.Normalized() : Vector3.Zero);
                if (score < best) { best = score; to = p + dir * 0.5f; found = true; }
            }
        return found;
    }
}
