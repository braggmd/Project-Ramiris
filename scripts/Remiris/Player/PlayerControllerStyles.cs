using Godot;
using Remiris.Combat;
using Remiris.Shared;
using Remiris.Core;

namespace Remiris.Player;

/// <summary>Combat overhaul (Oriid playtest 12/10) [DRAFT - Claude], the player's side:
///   - Strike: Triangle / Y alone (not with L1, R1 or D-pad down, which keep their chords), keyboard X or mouse back button.
///     Tap = the kit's primary style (fists, or a kick between weapon swings); hold and release = the secondary style's art.
///   - Swap styles: D-pad down + Triangle / Y, keyboard B.
///   - Attack magnet: a swing or strike turns the fighter (the model, not the camera) to the nearest foe close in front, so
///     a swing a little off the foe lands. Lock-on aims at the lock target.
///   - River Step's passive window after a dodge or a parry.</summary>
public partial class PlayerController
{
    public const string StrikeAction = "Strike";
    public const string StyleSwapAction = "StyleSwap";
    public int StyleSwapsHere { get; private set; }
    public int MagnetTurns { get; private set; }
    public float RiverOpenT { get; private set; }
    bool _strikeWas, _swapWas;
    int _dodgesSeen = -1, _parriesSeen = -1;

    /// <summary>Adds the keyboard actions if project.godot lacks them (older saves of the input map).</summary>
    public static void EnsureStyleActions()
    {
        if (!InputMap.HasAction(StrikeAction))
        {
            InputMap.AddAction(StrikeAction, 0.2f);
            InputMap.ActionAddEvent(StrikeAction, new InputEventKey { PhysicalKeycode = Key.X });
            InputMap.ActionAddEvent(StrikeAction, new InputEventMouseButton { ButtonIndex = MouseButton.Xbutton1 });
        }
        if (!InputMap.HasAction(StyleSwapAction))
        {
            InputMap.AddAction(StyleSwapAction, 0.2f);
            InputMap.ActionAddEvent(StyleSwapAction, new InputEventKey { PhysicalKeycode = Key.B });
        }
    }

    void StylesSetup()
    {
        EnsureStyleActions();
        Combat.AttackerHeight = () => ChildMode ? 1.2f : 1.8f;
        Combat.StyleDamageMult = () => RiverOpenT > 0f && Kit.Primary.Id == MartialStyles.River.Id ? Constants.RiverDamageMult : 1f;
        Combat.OnSwing += AttackMagnet;
    }

    void StylesTick(float d, bool blocked)
    {
        TechTick(d);
        if (GuardPressure > 0f) GuardPressure = Mathf.Max(0f, GuardPressure - d / Constants.GuardPressureDrain);
        // River Step: a dodge or a parry opens a short window
        int dodges = Movement?.Dodges ?? 0;
        if (_dodgesSeen >= 0 && (dodges != _dodgesSeen || Parries != _parriesSeen)) RiverOpenT = Constants.RiverWindow;
        _dodgesSeen = dodges; _parriesSeen = Parries;
        if (RiverOpenT > 0f) RiverOpenT = Mathf.Max(0f, RiverOpenT - d);
        if (Combat.Phase == CombatPhase.Idle) { Combat.AimDir = null; Combat.AimGap = -1f; }

        bool chord = JoyDown(JoyButton.RightShoulder) || JoyDown(JoyButton.LeftShoulder);
        bool y = JoyDown(JoyButton.Y);
        bool keyStrike = IsSeat1 && Input.IsActionPressed(StrikeAction);
        bool keySwap = IsSeat1 && Input.IsActionPressed(StyleSwapAction);
        bool swap = (y && DownMod) || keySwap;
        if (swap && !_swapWas && !blocked) SwapStyles();
        _swapWas = swap;
        bool strikeHeld = !blocked && !swap && !DownMod && ((y && !chord) || keyStrike);
        if (StanceMode.SheathedFor(Seat) || Embodied.Intangible || ChildMode && !DebugSettings.KidHasPowers && !StrikesForChild) strikeHeld = false;
        if (blocked && Combat.StrikeCharging) { Combat.StrikeInput(false, d); _strikeWas = false; return; }
        if (strikeHeld || _strikeWas) Combat.StrikeInput(strikeHeld, d);
        _strikeWas = strikeHeld;
    }

    /// <summary>The kid fights with the blade only (canon); set true to let the child strike too (tests, later design).</summary>
    public static bool StrikesForChild;

    public void SwapStyles()
    {
        Kit.Swap();
        StyleSwapsHere++;
        Post($"Style: {Kit.Primary.Name} (art: {Kit.Secondary.ArtName})");
        Remiris.Audio.AudioHooks.Play("polarity_select");
    }

    /// <summary>On every swing: face the lock target, or the nearest foe close in front (the model turns, the camera stays).</summary>
    void AttackMagnet()
    {
        Node3D best = null;
        if (Lock.Locked && Lock.Target != null && IsInstanceValid(Lock.Target)) best = Lock.Target;
        else
        {
            var fwd = -GlobalBasis.Z; fwd.Y = 0f; fwd = fwd.Normalized();
            float bestScore = float.MaxValue;
            foreach (var n in GetTree().GetNodesInGroup("enemy"))
            {
                if (n is not Node3D e || !IsInstanceValid(e) || Remiris.Characters.HealthComponent.FindOn(e) is not { IsDead: false }) continue;
                var to = e.GlobalPosition - GlobalPosition; to.Y = 0f;
                float dist = to.Length();
                if (dist > Constants.AttackMagnetRange || dist < 0.05f || Mathf.Abs(e.GlobalPosition.Y - GlobalPosition.Y) > 2f) continue;
                float ang = Mathf.RadToDeg(fwd.AngleTo(to / dist));
                if (ang > Constants.AttackMagnetAngle) continue;
                float score = dist + ang * 0.03f;
                if (score < bestScore) { bestScore = score; best = e; }
            }
        }
        if (best == null) { Combat.AimDir = null; Combat.AimGap = -1f; return; }
        var dir = best.GlobalPosition - GlobalPosition; dir.Y = 0f;
        if (dir.LengthSquared() < 0.01f) { Combat.AimDir = null; Combat.AimGap = -1f; return; }
        Combat.AimDir = dir.Normalized();
        Combat.AimGap = dir.Length() - ((best as Remiris.AI.EnemyAI)?.Def.Radius ?? 0.4f);   // fightfeel 12/16: the magnet step closes a small gap
        MagnetTurns++;
    }

    /// <summary>The yaw the model should hold while a swing is aimed (null = no aim).</summary>
    float? AimYaw => Combat?.AimDir is Vector3 a && Combat.Phase != CombatPhase.Idle ? Mathf.Atan2(-a.X, -a.Z) : null;

    // ---- combat feel pass 2: a foe blow's damage type against the raised guard (AI/EnemyAIStyles.cs)
    /// <summary>Blunt pressure on the guard (each blocked blunt blow adds about 1; drains over time).</summary>
    public float GuardPressure { get; private set; }
    public int GuardBatterBreaks { get; private set; }
    public DamageType LastBlockedType { get; private set; }

    /// <summary>Scales a blocked blow by its type; a blunt blow that fills the pressure breaks the guard.
    /// True when the guard broke (the blow is spent on that).</summary>
    bool GuardAnswers(Remiris.AI.EnemyAI foe, ref float damage)
    {
        var t = foe.StrikeType;
        LastBlockedType = t;
        damage *= Remiris.AI.FoeStyles.BlockThrough(t);
        if (t != DamageType.Blunt) return false;
        GuardPressure += foe.GuardPressureAdd;
        if (GuardPressure < Constants.GuardPressureBreak) return false;
        GuardPressure = 0f; GuardBatterBreaks++;
        Health.Damage(damage, foe);
        BreakGuard();
        Post("Guard battered open!");
        return true;
    }
}
