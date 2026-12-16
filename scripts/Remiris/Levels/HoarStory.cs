using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>The Ice Dungeon's room scripts (story thread, vault dbf88d2: scripts/hoarfrost, PLAY_WHEN.md) on the kit's and
/// level's events, once each (LevelBeats). The hermit, the door, the Rime Bride's beats, the exit, Edda and the cutters
/// are the campaign's. The first bridge over the r3 trench plays hf_r3_both (12/16). Frost on the r3 grille plays
/// hf_r3_gate and Hoarfrost breaking the r3 adept's ward plays hf_r3_ward (12/16). [DRAFT - Claude]</summary>
public partial class HoarfrostKit
{
    public LevelBeats Beats { get; private set; }
    int _respawnsSeen;
    static readonly System.Collections.Generic.Dictionary<int, string> EddaVoice = new() { [2] = "lf_hoarfrost_edda_1", [4] = "lf_hoarfrost_edda_2", [6] = "lf_hoarfrost_edda_3" };
    bool _wasHung;

    void StoryTick()
    {
        if (Level == null) return;
        if (Beats == null) { Beats = new LevelBeats { Name = "HoarBeats", Player = () => P }; AddChild(Beats); _respawnsSeen = Level.Respawns; }
        if (Level.Entered.Contains("hoar_guide")) Beats.Play("hf_doorway");
        for (int i = 1; i <= 6; i++)
        {
            string room = $"hoar_r{i}";
            if (!Level.Entered.Contains(room)) continue;
            Beats.Play($"hf_r{i}");
            if (i == 6 && Carrying) Beats.Play("hf_r6_onehand");   // story lane 12/10: after the room's own line
            // story lane 12/10: Edda's voice in the ice, only while her lantern is carried (rooms 2, 4 and 6)
            if (Carrying && EddaVoice.TryGetValue(i, out var voice)) Beats.Play(voice);
        }
        // a fall: the level put the player back at the room's stone
        if (Level.Respawns > _respawnsSeen)
        {
            _respawnsSeen = Level.Respawns;
            if (Level.Entered.Contains("hoar_r2")) Beats.Play("hf_r2_fall");
            else if (Level.Entered.Contains("hoar_r1")) Beats.Play("hf_r1_fall");
        }
        // the lantern on the hook (story flag hoar_lantern_hooked mirrors the kit's hoar_lantern_hung)
        bool hung = StoryFlags.Has("hoar_lantern_hung");
        if (hung) StoryFlags.Set("hoar_lantern_hooked"); else StoryFlags.Clear("hoar_lantern_hooked");
        if (_wasHung && !hung && Carrying) Beats.Play("hf_r4_back");
        _wasHung = hung;
        if (Shoves > 0) Beats.Play("hf_r5_shove");
        // 12/16: the first ice bridge over r3's warm trench (Fire and Ice: it holds for a breath)
        if (Bridges.Exists(b => b.Room?.Id == "hoar_r3")) Beats.Play("hf_r3_both");
        // 12/16: frost on r3's grille, and Hoarfrost breaking the adept's Aqua ward (the second ward, broken by the new power)
        if (GrilleBrittle) Beats.Play("hf_r3_gate");
        if (Level.FoesByRoom.TryGetValue("hoar_r3", out var r3)
            && r3.Exists(e => IsInstanceValid(e) && Remiris.AI.EnemyWard.Of(e) is { Up: false, LastBreaker: Remiris.Shared.Polarity.Kinetic }))
            Beats.Play("hf_r3_ward");
    }
}
