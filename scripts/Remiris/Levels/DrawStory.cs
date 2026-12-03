using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>The Deep Warren's room scripts (story thread, vault 1a4fcd8: scripts/deep_warren, PLAY_WHEN.md) on the Draw
/// kit's events, once each (LevelBeats). The mouth, the door, the exit and the elder are the campaign's; the Last
/// Listener's beats are the keeper seat's (KeeperArena). Beats for pieces the greybox does not have yet (a loose prop to
/// pull, the Warden's Thrum ward, the Reeling hook, a Thrum pulse in r5) wait for those hooks. [DRAFT - Claude]</summary>
public partial class DrawKit
{
    public LevelBeats Beats { get; private set; }

    static bool Party(string who) => StoryFlags.Has($"comp.{who}.state=party") || StoryFlags.Has($"companion.{who}.recruited");

    void StoryTick()
    {
        if (Beats == null) { Beats = new LevelBeats { Name = "DrawBeats", Player = () => P }; AddChild(Beats); }
        for (int i = 1; i <= 6; i++) if (Level.Entered.Contains($"draw_r{i}")) Beats.Play($"dw_r{i}");
        if (Level.Entered.Contains("draw_r2")) { if (Party("saiya")) Beats.Play("dw_r2_saiya", "Saiya"); if (Party("rhen")) Beats.Play("dw_r2_rhen", "Rhen"); }
        if (Level.States.Contains("r1_seam.landed")) Beats.Play("dw_r1_land");
        if (Misses > 0) Beats.Play("dw_r1_wrong");
        if (Loops > 0) Beats.Play("dw_r3_loop");
        if (Face > 0) Beats.Play("dw_r4_floor");
        if (Drops > 0) Beats.Play("dw_r5_lost");
        if (StonesLifted >= 1 && Level.Entered.Contains("draw_r6") && (GreatHold > 0f || Level.States.Contains("r6_small.stair"))) Beats.Play("dw_r6_together", "Listener guide");
    }
}
