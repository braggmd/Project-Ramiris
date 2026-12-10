using Godot;

namespace Remiris.AI;

/// <summary>Plan phase 2 (12/10): a beaten foe shakes a few loose glints free (collectibles design: "from fodder").
/// Fodder gives Collectibles.FodderMin..Max; a Warden gives twice the most. Only foes a player beat count.</summary>
public partial class EnemyAI
{
    /// <summary>Off in places that must not drop anything (set by tests or scripted scenes).</summary>
    public static bool GlintsOff;
    Node _lastHitBy;
    bool _glintHooked;

    void ShakeGlints()
    {
        if (GlintsOff || !IsInsideTree() || _lastHitBy is not Remiris.Player.PlayerController) return;
        Remiris.Systems.Collectibles.Load();
        int n = Kind == ThrallKind.Warden ? Remiris.Systems.Collectibles.FodderMax * 2
            : (int)GD.RandRange(Remiris.Systems.Collectibles.FodderMin, Remiris.Systems.Collectibles.FodderMax);
        Remiris.Levels.Glint.Shake(GetParent(), GlobalPosition, n);
    }

    /// <summary>Remembers who hit last (called from _Ready's hooks through HookGlints).</summary>
    void HookGlints()
    {
        if (_glintHooked) return;
        _glintHooked = true;
        Health.OnDamaged += (_, src) => { if (src != null) _lastHitBy = src; };
    }
}
