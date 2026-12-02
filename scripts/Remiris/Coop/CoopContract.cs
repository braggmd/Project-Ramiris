using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Remiris.Coop;

/// <summary>
/// WS0 co-op contract. Interfaces and save shapes only. No networking and no change to how the one local player plays.
/// WS1 debt, not touched here:
/// First-player lookups (GetFirstNodeInGroup / GetNodesInGroup / IsInGroup "player"):
///   scripts/Remiris/Remiris/VoltCasts.cs
///   scripts/Remiris/Remiris/AquaWard.cs
///   scripts/Remiris/Remiris/PyreCasts.cs
///   scripts/Remiris/Characters/HealthComponent.cs
///   scripts/Remiris/Debug/Dbg.cs
///   scripts/Remiris/Debug/SessionLog.cs
///   scripts/Remiris/AI/EnemyAI.cs (two sites)
///   scripts/Remiris/AI/LiveBrain.cs (two sites)
///   scripts/Remiris/AI/PrologueDirector.cs
///   scripts/Remiris/World/SoftBoundary.cs
///   scripts/Remiris/Tuning/TuningStation.cs
///   scripts/Remiris/Player/PlayerController.cs (AddToGroup only)
/// Per-player statics that still assume one body: Dbg's player lookup, PrologueDirector.Instance and its child,
/// SaveSystem.Pending, and the single StoryFlags set. guest.* is reserved and is split out only by SaveSchema.Migrate.
/// </summary>
public static class CoopContract
{
    public const int SlotCount = 4;
    /// <summary>Local split screen. There is no dialogue-session timeout. A later session may expose this as an optional setting. It stays off.</summary>
    public const bool DialogueTimeout = false;
}

/// <summary>One seat. Slot 0 is the local player. Slots 1 to 3 are empty until WS1.</summary>
public sealed class PlayerSlot
{
    public int Id { get; }
    public IPlayerInputSource Input { get; set; }
    public Camera3D Camera { get; set; }
    /// <summary>Null is one shared screen. A later pass may set a rect when slots are far apart. Not a fixed half-split.</summary>
    public Rect2? Viewport { get; set; }
    public CanvasLayer Hud { get; set; }
    public Node3D Body { get; set; }
    public bool Occupied => Body != null && GodotObject.IsInstanceValid(Body);

    public PlayerSlot(int id)
    {
        if (id < 0 || id >= CoopContract.SlotCount) throw new ArgumentOutOfRangeException(nameof(id));
        Id = id;
    }
}

/// <summary>Device-scoped input. Slot 0 wraps the existing keyboard and pad InputMap. Other devices are not wired.</summary>
public interface IPlayerInputSource
{
    int Slot { get; }
    /// <summary>-1 is the current shared keyboard and first-pad map. A later slot will pass a joy device id.</summary>
    int Device { get; }
    bool Pressed(StringName action);
    float Strength(StringName action);
}

public sealed class LocalInputSource : IPlayerInputSource
{
    public static readonly LocalInputSource Slot0 = new(0, -1);
    public int Slot { get; }
    public int Device { get; }

    public LocalInputSource(int slot, int device)
    {
        Slot = slot;
        Device = device;
    }

    public bool Pressed(StringName action) => Device < 0 && Input.IsActionPressed(action);
    public float Strength(StringName action) => Device < 0 ? Input.GetActionStrength(action) : 0f;
}

public static class PlayerSlots
{
    static readonly PlayerSlot[] _slots = { new(0), new(1), new(2), new(3) };
    public static PlayerSlot Local
    {
        get
        {
            var slot = _slots[0];
            if (slot.Body == null || !GodotObject.IsInstanceValid(slot.Body))
            {
                var body = PlayableRoster.Seat1(Engine.GetMainLoop() as SceneTree) as Node3D ?? (Engine.GetMainLoop() as SceneTree)?.GetFirstNodeInGroup("player") as Node3D;
                if (body is Remiris.Player.PlayerController player)
                    AttachLocal(player, player.Cam?.Camera, player.Hud);
                else if (body != null)
                    slot.Body = body;
            }
            slot.Input ??= LocalInputSource.Slot0;
            return slot;
        }
    }
    public static PlayerSlot Slot(int id) => id >= 0 && id < _slots.Length ? _slots[id] : null;

    public static void AttachLocal(Node3D body, Camera3D camera, CanvasLayer hud)
    {
        var slot = _slots[0];
        slot.Body = body;
        slot.Camera = camera;
        slot.Hud = hud;
        slot.Input ??= LocalInputSource.Slot0;
    }

    public static void ClearLocal(Node3D body)
    {
        if (_slots[0].Body == body) _slots[0].Body = null;
    }
}

/// <summary>Host-authoritative peer seam. ENet is the dev stand-in. Steam is the ship stand-in. Neither is implemented.</summary>
public interface ISessionTransport
{
    string Name { get; }
    bool IsHost { get; }
    bool Implemented { get; }
}

public sealed class ENetDevTransport : ISessionTransport
{
    public string Name => "enet";
    public bool IsHost => true;
    public bool Implemented => false;
}

public sealed class SteamShipTransport : ISessionTransport
{
    public string Name => "steam";
    public bool IsHost => true;
    public bool Implemented => false;
}

/// <summary>Future world-director difficulty hook. Not called by the game.</summary>
public interface IWorldDifficulty
{
    string Adapt(string hostDifficulty, int guests);
}

public sealed class UnwiredDifficulty : IWorldDifficulty
{
    public string Adapt(string hostDifficulty, int guests) => hostDifficulty;
}
