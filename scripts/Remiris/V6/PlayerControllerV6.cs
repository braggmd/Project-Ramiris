using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Skills;
using Remiris.World;

namespace Remiris.Player;

/// <summary>v6: use-based proficiency XP (Oriid Nov 3 / A-5). A swing earns Air XP; a landed hit adds the target's XP
/// (dummy / enemy / teacher). Casts earn XP for the power's glyph skill the same way. Only LEARNED skills gain XP.</summary>
public partial class PlayerController
{
    int _dualSwingAlt;
    public Hand LastXpHand { get; private set; } = Hand.Right;

    void WireV6Skills()
    {
        Skills.Skills.SyncHooks();
        LoadDefaultPowerHotkeys();   // v6.1
        if (PauseUi != null) CallDeferred(MethodName.WireSkillsPage);
        Combat.OnSwing += () =>
        {
            // dual wield alternates hands; otherwise the weapon is in the dominant hand
            LastXpHand = DualWielding ? (_dualSwingAlt++ % 2 == 0 ? Skills.Skills.DominantHand() : Other(Skills.Skills.DominantHand())) : Skills.Skills.DominantHand();
            Skills.Skills.OnUse(CurrentGrip, DualWielding, LastXpHand, XpSource.Air);
        };
        Combat.OnHit += (n, dmg) =>
        {
            var src = SourceOf(n);
            if (src == XpSource.Air) return;
            Skills.Skills.OnUse(CurrentGrip, DualWielding, LastXpHand, src);
        };
        Caster.OnCast += (p, charge, end, normal, hit) =>
        {
            var id = Skills.Skills.SkillForPower(p); if (id == null) return;
            var host = StatusHost.All.Where(h => h.IsInsideTree() && h.Body != null && h.Body != this).OrderBy(h => h.Body.GlobalPosition.DistanceTo(end)).FirstOrDefault();
            var src = host != null && host.Body.GlobalPosition.DistanceTo(end) < 1.5f ? SourceOf(host.Body) : XpSource.Air;
            Skills.Skills.Award(id, src, Caster.HandOf(p) ?? Skills.Skills.DominantHand());
        };
    }
    void WireSkillsPage() { if (PauseUi?.SkillsUi != null) PauseUi.SkillsUi.ActiveSkill = () => Skills.Skills.SkillForPower(Caster.Selected); }
    static Hand Other(Hand h) => h == Hand.Left ? Hand.Right : Hand.Left;
    public static XpSource SourceOf(Node n)
    {
        for (var x = n; x != null; x = x.GetParent())
        {
            if (x is TrainingDummy td) return td.IsTeacher ? XpSource.Teacher : XpSource.Dummy;
            if (x is EnemyAI || x.IsInGroup("enemy")) return XpSource.Enemy;
        }
        return XpSource.Air;
    }
}

/// <summary>v6 (Oriid t75u, Nov 4 6:28 PM): pad remap - lock-on magnet / switching and the stealth-key double tap.</summary>
public partial class PlayerController
{
    public Vector2 LockMouseAccum;
    float _lockSwitchCd, _lastStealthTap = -10f, _clock;
    public int StealthDoubleTaps { get; private set; }
    public bool HotkeyToggleOpen;
    float _dtHold = -1f;
    /// <summary>Double tap + HOLD the second tap = prone (Oriid t75u); release early = crouch.</summary>
    void ProneHoldTick(float d)
    {
        if (_dtHold < 0f) return;
        if (!Input.IsActionPressed(A(InputActions.Stealth))) { _dtHold = -1f; return; }
        _dtHold += d;
        if (_dtHold >= Constants.ProneHold) { _dtHold = -1f; GoProne(); }
    }

    void LockSwitchTick(float d, bool blocked)
    {
        _clock += d;
        ProneHoldTick(d);
        _lockSwitchCd = Mathf.Max(0f, _lockSwitchCd - d);
        LockMouseAccum *= Mathf.Max(0f, 1f - d / Constants.LockSwitchMouseWindow);   // only a HARD (fast) mouse move counts
        if (!Lock.Locked || blocked) { LockMouseAccum = Vector2.Zero; return; }
        if (_lockSwitchCd > 0f) return;
        var stick = Input.GetVector(A(InputActions.LookLeft), A(InputActions.LookRight), A(InputActions.LookUp), A(InputActions.LookDown));
        Vector2 dir = Vector2.Zero;
        if (stick.Length() >= Constants.LockSwitchStick) dir = stick;
        else if (LockMouseAccum.Length() >= Constants.LockSwitchMousePx) dir = LockMouseAccum;
        if (dir == Vector2.Zero) return;
        LockMouseAccum = Vector2.Zero;
        _lockSwitchCd = Constants.LockSwitchCooldown;
        if (Lock.SwitchToward(dir)) Post($"Lock -> {Lock.Target.Name}");
    }

    /// <summary>Double tap of the stealth key (RB / Left Ctrl) = crouch toggle (hold the 2nd tap = prone), out of combat (in combat taps parry).</summary>
    void StealthDoubleTap()
    {
        if (InCombat) { _lastStealthTap = -10f; return; }
        if (_clock - _lastStealthTap <= Constants.StealthDoubleTapWindow) { _lastStealthTap = -10f; ToggleCrouchLatch(); StealthDoubleTaps++; _dtHold = IsCrouchLatched ? 0f : -1f; }
        else _lastStealthTap = _clock;
    }
}
