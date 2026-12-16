using Godot;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>Combat feel (12/16, tag fightfeel) [DRAFT - Claude]: the shortest tell a body can show (for the probe) and the
/// fodder reel timer.</summary>
public partial class EnemyAI
{
    /// <summary>Seconds left of the reel a landed blow put this fodder foe in (0: none).</summary>
    public float HitReelLeft { get; private set; }
    public int Reels { get; private set; }

    /// <summary>Fodder only (no break bar): a landed blow stops the body for a beat. It cannot walk or start a swing until
    /// the reel ends, so a string reads as landing. Elites, Wardens, Hulks and bosses never come here (they have posture).</summary>
    void Reel()
    {
        if (State is AiState.Dead or AiState.Stunned) return;
        float t = Remiris.Tuning.LiveTuning.Get("combat.fodder_reel", Constants.FodderReelSeconds);
        if (t <= 0f) return;
        HitReelLeft = t; Reels++;
        React("reel", t);
    }

    void ReelTick(float d) { if (HitReelLeft > 0f) HitReelLeft = Mathf.Max(0f, HitReelLeft - d); }

    /// <summary>The shortest wind-up this body can show before a strike, with the game's floors applied.</summary>
    public float DebugShortestTell(out string which)
    {
        float Floor(FoeMove m) => Mathf.Max(m is { Peril: not Peril.None } ? Constants.FoePerilTellMin : Constants.FoeTellMin, m is { Windup: > 0f } ? m.Windup : Def.WindupTime);
        float lo = Floor(null); which = "body";
        var kit = KitNow;
        if (kit != null && kit.Length > 0)
        {
            lo = float.MaxValue;
            foreach (var m in kit) { float w = Floor(m); if (w < lo) { lo = w; which = m.Id; } }
        }
        return lo;
    }
}
