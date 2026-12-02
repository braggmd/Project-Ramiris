using System.Collections.Generic;
using Godot;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>
/// A paper model of the adult's jump, used to prove a King's Trial course can be finished before anyone plays it.
/// It reads the same Constants the movement code does: jump speed, gravity, the heavier fall, run and sprint speed, and
/// the one extra mid-air jump. It is deliberately a little pessimistic (no hold boost, no coyote time, no wall-run height).
/// </summary>
public static class TrialReach
{
    public readonly record struct Step(string Name, Vector3 Top, Vector2 Size, bool NeedsWall);
    public readonly record struct Link(string From, string To, float Gap, float Rise, float Reach, bool Ok, string How);

    /// <summary>Peak height of one tap jump, metres.</summary>
    public static float Apex => Constants.JumpSpeed * Constants.JumpSpeed / (2f * Constants.Gravity);

    /// <summary>Seconds in the air for a jump that ends <paramref name="rise"/> metres above the takeoff. Negative when it cannot get that high.</summary>
    public static float AirTime(float rise, int extraJumps)
    {
        float peak = Apex * (1 + extraJumps);
        if (rise > peak) return -1f;
        float up = Constants.JumpSpeed / Constants.Gravity * (1 + extraJumps);
        float down = Mathf.Sqrt(2f * (peak - rise) / (Constants.Gravity * Constants.JumpFallGravityMult));
        return up + down;
    }

    /// <summary>How far a jump carries at <paramref name="speed"/>, landing <paramref name="rise"/> metres higher.</summary>
    public static float Distance(float rise, float speed, int extraJumps)
    {
        float t = AirTime(rise, extraJumps);
        return t < 0f ? 0f : t * speed;
    }

    /// <summary>Edge-to-edge gap between two box tops on the ground plane.</summary>
    public static float Gap(Step a, Step b)
    {
        float dx = Mathf.Max(0f, Mathf.Abs(a.Top.X - b.Top.X) - (a.Size.X + b.Size.X) * 0.5f);
        float dz = Mathf.Max(0f, Mathf.Abs(a.Top.Z - b.Top.Z) - (a.Size.Y + b.Size.Y) * 0.5f);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    /// <summary>Check every step-to-step link of a course. A link passes when the gap fits inside the margin of the easiest
    /// move that makes it: a running jump, then a sprint jump, then a sprint jump with the extra mid-air jump, then a wall-run.</summary>
    public static List<Link> Check(IReadOnlyList<Step> steps)
    {
        var links = new List<Link>();
        int extra = Constants.JumpDoubleEnabled > 0f ? (int)Constants.JumpDoubleCount : 0;
        for (int i = 1; i < steps.Count; i++)
        {
            var a = steps[i - 1]; var b = steps[i];
            float gap = Gap(a, b), rise = b.Top.Y - a.Top.Y;
            float run = Distance(rise, Constants.RunSpeed, 0) * Constants.TrialReachMargin;
            float sprint = Distance(rise, Constants.SprintSpeed, 0) * Constants.TrialReachMargin;
            float dbl = Distance(rise, Constants.SprintSpeed, extra) * Constants.TrialReachMargin;
            float wall = b.NeedsWall ? Constants.SprintSpeed * Constants.WallRunDuration * Constants.TrialReachMargin : 0f;
            bool stepOk = rise <= Constants.TrialMaxStepUp;
            string how = !stepOk ? "too tall" : gap <= run ? "running jump" : gap <= sprint ? "sprint jump" : gap <= dbl ? "sprint + extra jump" : gap <= wall ? "wall-run" : "out of reach";
            float reach = Mathf.Max(Mathf.Max(run, sprint), Mathf.Max(dbl, wall));
            links.Add(new Link(a.Name, b.Name, gap, rise, reach, stepOk && how != "out of reach", how));
        }
        return links;
    }
}
