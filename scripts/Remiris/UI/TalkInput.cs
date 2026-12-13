using Godot;
using Remiris.Core;
using Remiris.Player;
using Remiris.Systems;

namespace Remiris.UI;

/// <summary>Starting a talk with someone. v10 inbox ruling (12/09, RAM-14): the talk ring replaces the old start. Hold the
/// left trigger (right mouse) to focus, then A (key 4) to Talk; a quick E (pad X, Use) still starts a talk as a shortcut.
/// R1 is block only again (it no longer opens a talk out of a fight; Oriid direct 12/02's R1 start is retired).
/// The caller asks only while someone is in reach; then holding focus opens the ring and the hands, jump and hotkeys wait.</summary>
public static class TalkInput
{
    public const string Glyph = "[E]";

    public static bool JustPressed(PlayerController p)
    {
        if (p != null && GodotObject.IsInstanceValid(p)) p.MarkTalkTarget();
        if (TalkRing.FocusHeld(p)) return TalkRing.ReadPick(TalkRing.MainCast) == TalkRing.Pick.Talk;   // every pick (tier 3 offers all four)
        return Input.IsActionJustPressed(InputActions.Use);
    }
}
