namespace Remiris.Core;

/// <summary>Input Map action names (GODOT_TRANSFER.md §1). Bound in project.godot by gen_project.py (keyboard, mouse and
/// Xbox / PlayStation joypad). InputBindings describes them as data for a later remap screen.</summary>
public static class InputActions
{
    public const string MoveForward = "MoveForward";
    public const string MoveBack = "MoveBack";
    public const string MoveLeft = "MoveLeft";
    public const string MoveRight = "MoveRight";
    public const string LookLeft = "LookLeft";             // right stick (mouse look is handled as motion)
    public const string LookRight = "LookRight";
    public const string LookUp = "LookUp";
    public const string LookDown = "LookDown";
    public const string Jump = "Jump";
    public const string Duck = "Duck";
    public const string Sprint = "Sprint";
    /// <summary>Left Ctrl / RB, in combat only: tap = timed parry, hold = block. Out of combat it does not make you quiet.
    /// Crouch (C, or a double tap of RB) is the quiet move. Reversed by Oriid direct, Nov 14, 2026.
    /// Also cancels a rock throw while aiming, and is the kid's grab skill check.</summary>
    public const string Stealth = "Stealth";
    public const string Context = Stealth;
    /// <summary>LMB / LT = the LEFT hand's slot (weapon, power or usable item).</summary>
    public const string HandLeft = "HandLeft";
    /// <summary>RMB / RT = the RIGHT hand's slot (weapon, power or usable item).</summary>
    public const string HandRight = "HandRight";
    /// <summary>v4 names kept as aliases.</summary>
    public const string Attack = HandLeft;
    public const string PolarityCast = HandRight;
    public const string PolaritySide = "PolaritySide";     // v6.2.10: MMB / G / D-pad down = polarity swap (D-pad down also reverses the wheel cycle)
    public const string PairNext = "PairNext";             // v5.7: mouse wheel up = next power for the right hand (Alt: left)
    public const string PairPrev = "PairPrev";             // v5.7: mouse wheel down
    public const string LeftHandMod = "LeftHandMod";       // Alt: the mouse wheel acts on the left hand
    public const string PolarityRadial = "PolarityRadial"; // hold R / LB (v6 t75u; D-pad up now unbound): power wheel
    /// <summary>v7.1: no default pad button. D-pad up installs a magazine and does not open this. Keyboard Z holds the hotkey wheel.</summary>
    public const string HotkeyWheelToggle = "HotkeyWheelToggle";
    public const string HotkeyRadial = "HotkeyRadial";     // v6.2.10: hold Z (keyboard). D-pad down is polarity swap.
    public const string Dodge = "Dodge";                   // v5.7: Q / pad B - tap + direction = dodge, hold + trigger = two-hand
    public static string Hotkey(int i) => $"Hotkey{i}";    // v5.7: keys 1-9 (stance keys 1-4 removed)
    public const string Embodied = "Embodied";             // v6.2.10: F, or R1 + Triangle. D-pad right cycles the right hand.
    public const string LockOn = "LockOn";                 // T / R3 (v6 t75u; kid too)
    /// <summary>v6 (Oriid t75u, supersedes t74u): a tap of the stealth key (RB / Left Ctrl) while a weapon or power charge
    /// is held cancels it at no cost.</summary>
    public const string ChargeCancel = Stealth;

    public const string Settings = "Settings";             // v5.1: F4 (also a button in the F2 menu)
    public const string Use = "Use";                       // E / pad X: pick up, or install a spare magazine. D-pad up installs only.
    // v5.7: the kid uses the SAME scheme as adults. Old child-only names stay as aliases for the hand / context actions:
    public const string ChildAttack = HandRight;            // the sword goes in the right hand
    public const string Block = Stealth;                    // tap = parry, Defense + hold = guard
    public const string Throw = HandLeft;                   // rocks go in the left hand: hold = aim, release = throw
    public const string Debug = "Debug";                   // v6.2.6: F9 debug HUD on/off (was F3; refill: F2 menu)
    public const string DebugGodmode = "DebugGodmode";     // v7.2: F1 toggles the Debug Godmode preset. The F2 row uses the same call.
    public const string TuningPowers = "TuningPowers";     // v6.2.6: F3 opens live Tuning → Powers tab (keyboard only)
    public const string DebugMenu = "DebugMenu";           // F2 (v5.6: pad Start is Pause)
    public const string ToggleHelp = "ToggleHelp";
    public const string ReleaseMouse = "ReleaseMouse";     // v5.6: Pause / back (Esc / pad Start)
    public const string Pause = ReleaseMouse;
    public const string Inventory = "Inventory";           // Tab, or L1 + Triangle while the power wheel is held open (v6.2.10)
    public const string ToggleShake = "ToggleShake";       // F7
    public const string Prologue = "Prologue";             // v5.2: F8 start / stop the powerless-child Prologue in the plaza
    public const string LoadPlaza = "LoadPlaza";           // No key. F5 is the AI debug view.
    /// <summary>v7.5 AI debug view. F5. Pressing it does not load a scene.</summary>
    public const string AiDebugView = "AiDebugView";
    public const string LoadTestYard = "LoadTestYard";     // F6
    /// <summary>v7.4 test-room manager. F10, and the controller Select / Back / View buttons. Not Start (that is pause).</summary>
    public const string Manager = "Manager";
    /// <summary>Festival public spare. Y. Not E (E stays pickup).</summary>
    public const string Spare = "Spare";
    /// <summary>Festival public spare, on screen as Finish. K.</summary>
    public const string MercyKill = "MercyKill";
    /// <summary>v9 front end: the map (M) and the journal (J), remappable now (they were fixed keys).</summary>
    public const string Map = "Map";
    public const string Journal = "Journal";
}
