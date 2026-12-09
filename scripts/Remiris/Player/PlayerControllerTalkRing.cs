using Godot;

namespace Remiris.Player;

/// <summary>v10 inbox ruling (12/09, RAM-14): while the talk ring is open (focus held, someone in talking reach, out of a
/// fight) the triggers, jump, dodge and the 1-4 hotkeys belong to the ring. Whoever offers people to talk to marks the
/// player every frame someone is in reach (MarkTalkTarget); a frame without the mark, or letting go of focus, closes the
/// ring, and the hands come back (the held trigger is swallowed, so letting go never swings).</summary>
public partial class PlayerController
{
    ulong _talkTargetFrame = ulong.MaxValue;
    /// <summary>Someone the player can talk to is in reach this frame (the campaign's open play and talk waits call it).</summary>
    public void MarkTalkTarget() => _talkTargetFrame = Engine.GetProcessFrames();
    public bool TalkTargetNear => _talkTargetFrame != ulong.MaxValue && Engine.GetProcessFrames() - _talkTargetFrame <= 1;
    public bool TalkRingOpen => TalkTargetNear && Remiris.Systems.TalkRing.FocusHeld(this);
}
