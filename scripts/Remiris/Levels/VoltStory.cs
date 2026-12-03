using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>Stormheart's room scripts (story thread, vault edc908b: scripts/stormheart, PLAY_WHEN.md) on the kit's own
/// events. Each plays once (LevelBeats). Beats for pieces this greybox does not have yet (shock down a root at a
/// thrall, the r4 adept's ward, the r5 crystal chain) wait for those pieces; the gate, Bree and the way out are the
/// campaign's. [DRAFT - Claude]</summary>
public partial class VoltKit
{
    public LevelBeats Beats { get; private set; }
    int _seenResets, _seenDrops, _seenStrikes, _seenIce;
    bool _seenSelf, _seenCut;

    static bool Party(string who) => StoryFlags.Has($"comp.{who}.state=party") || StoryFlags.Has($"companion.{who}.recruited");

    void MakeBeats()
    {
        Beats = new LevelBeats { Name = "VoltBeats", Player = () => P };
        AddChild(Beats);
    }

    void StoryTick()
    {
        if (Beats == null) return;
        for (int i = 1; i <= 6; i++)
            if (Level.Entered.Contains($"volt_r{i}") && !LevelBeats.Seen($"sv_r{i}")) { Beats.Play($"sv_r{i}"); break; }
        if (Level.Entered.Contains("volt_r4") && Party("saiya")) Beats.Play("sv_r4_saiya", "Saiya");
        if (Level.Entered.Contains("volt_r5") && Party("rhen")) Beats.Play("sv_r5_rhen", "Rhen");
        if (Level.States.Contains("v1_pylon.charged")) Beats.Play("sv_r1_open");
        if (_wireCut && !_seenCut) { _seenCut = true; Beats.Play("sv_r2_cut"); }
        if (BoardResets > _seenResets) { _seenResets = BoardResets; Beats.Play("sv_r3_reset"); }
        if (Level.States.Contains("v3_board.done")) Beats.Play("sv_r3_done");
        if (PlayerShocked && !_seenSelf) { _seenSelf = true; Beats.Play("sv_r4_self"); }
        if (_poolsFrozen > _seenIce) { _seenIce = _poolsFrozen; Beats.Play("sv_r4_ice"); }
        if (StrikesTaken > _seenStrikes) { _seenStrikes = StrikesTaken; Beats.Play("sv_r5_struck"); }
        if (CircuitDrops > _seenDrops) { _seenDrops = CircuitDrops; Beats.Play("sv_r6_drop"); }
        if (Level.States.Contains("v6_circuit.done")) Beats.Play("sv_r6_held");
    }
}
