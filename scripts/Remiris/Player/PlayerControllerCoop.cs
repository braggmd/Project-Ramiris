using Godot;
using Remiris.Coop;

namespace Remiris.Player;

/// <summary>
/// C1 (v9 co-op, OPTION): the real player controller, once per seat. Seat 0 is the player the game always had.
/// Seat 1 reads its own copy of the InputMap (CoopInput), ignores the mouse and the other pad, and does not run the
/// once-per-world chores (debug manager, slow-motion, gym ticks). Set Seat before the node enters the tree.
/// </summary>
public partial class PlayerController
{
    /// <summary>0 = player 1, 1 = player 2. Set before AddChild.</summary>
    public int Seat;
    public bool IsSeat1 => Seat == 0;
    /// <summary>While set, the co-op camera owns this player's heading: the right stick turns that view (CoopTurn)
    /// and the body faces the view, so movement stays camera-relative as in the solo game.</summary>
    public System.Func<float> CoopYaw;
    /// <summary>Right-stick X for this seat while the co-op camera owns the heading. The rig reads and clears it.</summary>
    public float CoopTurn { get; private set; }
    public float TakeCoopTurn() { float t = CoopTurn; CoopTurn = 0f; return t; }

    /// <summary>C2 Steady: a partner clears this player's stagger, stun or grab. No revive (there is no downed state).</summary>
    public void Steadied() { StaggerT = 0f; ClearStun(); Grabbed = false; }

    /// <summary>C4 prep: with `--coop` (later a setting, on at the first Steam build) the solo game listens for a second
    /// pad's Start, so a Remote Play Together friend can drop in anywhere.</summary>
    void AttachDropIn()
    {
        if (GetParent()?.GetNodeOrNull("CoopSession") != null || !IsInsideTree()) return;
        GetParent().AddChild(CoopSession.Make(this));
    }

    /// <summary>Co-op revive: this seat's Use is held (or a test holds it).</summary>
    public bool CoopUseHeld => ScriptedUse || (InputMap.HasAction(A(Remiris.Core.InputActions.Use)) && Input.IsActionPressed(A(Remiris.Core.InputActions.Use)));
    public bool ScriptedUse;

    /// <summary>Co-op: a downed player 1 nobody revived goes through the solo game's respawn.</summary>
    public void BeginRespawn() { Post("You went down - respawning"); _respawnTimer = 2f; }

    /// <summary>The InputMap action this seat reads.</summary>
    StringName A(string action) => CoopInput.ActName(Seat, action);   // cached: no new StringName per input read

    /// <summary>Hold-to-show co-op HUD for this seat (Oriid 12/02 14:18 ET).</summary>
    public bool CoopHudHeld => InputMap.HasAction(A(Remiris.Shared.Constants.CoopHudAction)) && Input.IsActionPressed(A(Remiris.Shared.Constants.CoopHudAction));

    /// <summary>Mouse X in radians (positive turns right), added to the same turn the stick feeds.</summary>
    void CoopLookMouse(float radians) => CoopTurn -= radians / Mathf.Max(0.01f, Remiris.Shared.Constants.CoopTurnSpeed);

    /// <summary>Returns true when the co-op camera handled the look stick this frame.</summary>
    bool CoopLook(Vector2 look, float d)
    {
        if (CoopYaw == null) return false;
        CoopTurn -= look.X * d;   // same sense as the solo RotateY(-look.X)
        // v9 co-op QA: while locked on, or mid-swing, the body keeps the heading the lock gave it (lock-on facing,
        // soft face), as in solo; the view still turns. Otherwise the view owns the heading.
        if (Lock.Locked || Combat != null && Combat.Phase != Remiris.Shared.CombatPhase.Idle) return true;
        Rotation = new Vector3(Rotation.X, CoopYaw(), Rotation.Z);
        return true;
    }

    // ---- v9 co-op interaction wheel (OPTION). CoopInteract opens it while this seat holds the co-op HUD button.
    /// <summary>True while this seat's interaction wheel is open: the look stick (or the mouse) points at a wedge
    /// instead of turning the view, and the attack, dodge and power buttons rest.</summary>
    public bool CoopWheelOpen;
    /// <summary>Where this seat points on its wheel (length 0..1, screen sense: +X right, +Y down).</summary>
    public Vector2 CoopWheelAim;
    /// <summary>True when the wheel is pointed with the move stick (keyboard seat 2, or a stick-only pad): the body stands still.</summary>
    public bool CoopWheelOnMove { get; private set; }
    /// <summary>True while this seat's trade window is open: the body stands and the buttons work the window.</summary>
    public bool CoopTradeOpen;

    void CoopWheelStick(Vector2 look)
    {
        var move = Input.GetVector(A(Remiris.Core.InputActions.MoveLeft), A(Remiris.Core.InputActions.MoveRight), A(Remiris.Core.InputActions.MoveForward), A(Remiris.Core.InputActions.MoveBack));
        if (look.LengthSquared() > 0.09f) { CoopWheelAim = look.LimitLength(1f); CoopWheelOnMove = false; }
        else if (move.LengthSquared() > 0.09f) { CoopWheelAim = move.LimitLength(1f); CoopWheelOnMove = true; }
        else CoopWheelOnMove = false;
    }

    void CoopWheelMouse(Vector2 rel) => CoopWheelAim = (CoopWheelAim + rel / Remiris.Coop.CoopTuning.WheelMousePx).LimitLength(1f);
}

