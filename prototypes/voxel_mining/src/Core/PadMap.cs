#nullable enable
namespace VoxelMining;

public enum PadAction
{
    None,
    Jump,
    Mine,
    Pack,
    Upgrades,
    Pause,
    BuySpeed,
    BuyRange,
    BuyHardness,
    BuyCapacity,
}

/// <summary>Steam Deck / Xbox-style pad. Tests drive this without a device.</summary>
public static class PadMap
{
    public const int ButtonA = 0;
    public const int ButtonX = 2;
    public const int ButtonY = 3;
    public const int ButtonStart = 6;
    public const int ButtonDpadUp = 11;
    public const int ButtonDpadDown = 12;
    public const int ButtonDpadLeft = 13;
    public const int ButtonDpadRight = 14;
    public const int AxisMoveX = 0;
    public const int AxisMoveY = 1;
    public const int AxisLookX = 2;
    public const int AxisLookY = 3;
    public const int AxisRt = 5;
    public const float StickDeadzone = 0.18f; // PROTOTYPE
    public const float LookSpeed = 2.6f; // PROTOTYPE
    public const float TriggerMine = 0.45f; // PROTOTYPE

    public static PadAction ActionForButton(int button) => button switch
    {
        ButtonA => PadAction.Jump,
        ButtonX => PadAction.Upgrades,
        ButtonY => PadAction.Pack,
        ButtonStart => PadAction.Pause,
        ButtonDpadUp => PadAction.BuySpeed,
        ButtonDpadRight => PadAction.BuyRange,
        ButtonDpadDown => PadAction.BuyHardness,
        ButtonDpadLeft => PadAction.BuyCapacity,
        _ => PadAction.None,
    };

    public static UpgradeId? Buy(PadAction action) => action switch
    {
        PadAction.BuySpeed => UpgradeId.Speed,
        PadAction.BuyRange => UpgradeId.Range,
        PadAction.BuyHardness => UpgradeId.Hardness,
        PadAction.BuyCapacity => UpgradeId.Capacity,
        _ => null,
    };

    public static bool Mine(float rightTrigger) => rightTrigger >= TriggerMine;

    public static float LookYaw(float stickX, float dt)
    {
        if (System.MathF.Abs(stickX) < StickDeadzone)
            return 0f;
        return -stickX * LookSpeed * dt;
    }

    public static float LookPitch(float stickY, float dt)
    {
        if (System.MathF.Abs(stickY) < StickDeadzone)
            return 0f;
        return stickY * LookSpeed * dt;
    }
}
