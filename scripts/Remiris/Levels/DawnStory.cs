using System.Collections.Generic;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>The King's Tomb room scripts (story thread, vault 1a4fcd8: scripts/kings_tomb, PLAY_WHEN.md) on the Dawnlight
/// kit's events, once each (LevelBeats). The floor, the door and the way out are the campaign's; the King's Shadow beats
/// are ShadowFight's. Beats for hooks the greybox does not report yet (the light crossing the r1 glyph wall, a Dawnlight
/// cast at the r3 glyph, a Dawn cut, a full-charge Mend, crossing into the arena early) wait for them. [DRAFT - Claude]</summary>
public partial class DawnKit
{
    public LevelBeats Beats { get; private set; }
    float _pushSeen, _waitedWas;
    readonly HashSet<string> _roomsSeen = new();

    static bool Party(string who) => StoryFlags.Has($"comp.{who}.state=party") || StoryFlags.Has($"companion.{who}.recruited");

    void StoryTick(float d)
    {
        if (Beats == null) { Beats = new LevelBeats { Name = "DawnBeats", Player = () => P }; AddChild(Beats); }
        for (int i = 1; i <= 6; i++) if (Level.Entered.Contains($"dawn_r{i}")) Beats.Play($"ft_r{i}");
        if (Level.Entered.Contains("dawn_r2") && Party("lirael")) Beats.Play("ft_r2_lirael", "Lirael");
        if (Level.Entered.Contains("dawn_r6") && StoryFlags.Has("companion.wade.loyal")) Beats.Play("ft_r6_wade", "Wade");
        // pushed back by the dark for a moment in r1
        if (Level.Entered.Contains("dawn_r1") && Push.LengthSquared() > 0.01f && (_pushSeen += d) > 0.6f) Beats.Play("ft_r1_push");
        // the waiting room: a restart, then a whole cycle stood still
        if (Level.Entered.Contains("dawn_r2") && _waitedWas > 1f && Waited < _waitedWas - 0.5f) Beats.Play("ft_r2_fidget");
        _waitedWas = Waited;
        if (Level.States.Contains("d2_door.open")) { StoryFlags.Set("dawn_waited"); Beats.Play("ft_r2_open"); }
        if (Level.Entered.Contains("dawn_r3") && StoryFlags.Has("dawn.full")) Beats.Play("ft_r3_full");
        if (PoolsLit > 0) Beats.Play("ft_r4_pool");
        foreach (var power in RoomsDone) if (_roomsSeen.Add(power)) Beats.Play("ft_r5_" + power);
        if (EveryPowerDone) Beats.Play("ft_r5_done");
    }
}
