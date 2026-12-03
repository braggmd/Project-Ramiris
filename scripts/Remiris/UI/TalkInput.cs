using Godot;
using Remiris.Core;
using Remiris.Player;

namespace Remiris.UI;

/// <summary>Starting a talk with someone (Oriid direct, 12/02/2026): the button that is lock-on or block in a fight, R1 on a
/// pad, starts a conversation out of combat. E / pad X (Use) still works. In combat R1 stays block and stored charge
/// (canon.md:238, :244-247), so it never opens a talk while the player is fighting.</summary>
public static class TalkInput
{
    public const string Glyph = "[R1 / E]";

    public static bool JustPressed(PlayerController p)
    {
        if (Input.IsActionJustPressed(InputActions.Use)) return true;
        bool fighting = p != null && GodotObject.IsInstanceValid(p) && p.InCombat;
        return !fighting && Input.IsActionJustPressed(InputActions.Block);
    }
}
