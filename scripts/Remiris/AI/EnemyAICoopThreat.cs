using System.Collections.Generic;
using Godot;

namespace Remiris.AI;

/// <summary>v9 living world r8 (OPTION, 12/04): a foe's threat memory and its read of a kneeling reviver (CoopAi).</summary>
public partial class EnemyAI
{
    readonly Dictionary<Node3D, float> _threat = new();
    bool _threatHooked;
    float _threatLook;

    public float ThreatOf(Node3D body) => body != null && _threat.TryGetValue(body, out var t) ? t : 0f;

    /// <summary>Tests: note damage from a player as if it landed.</summary>
    public void NoteThreat(Node3D body, float amount) { if (body != null && amount > 0f) _threat[body] = ThreatOf(body) + amount; }

    /// <summary>From CoopRetarget each frame with two players in. True when it turned.</summary>
    bool ThreatTick(float d)
    {
        if (!_threatHooked && Health != null)
        {
            _threatHooked = true;
            Health.OnDamaged += (amt, src) => { if (CoopAi.DealtBy(src) is { } p) NoteThreat(p, amt); };
        }
        if (_threat.Count > 0)
            foreach (var k in new List<Node3D>(_threat.Keys))
            {
                _threat[k] *= Mathf.Max(0f, 1f - CoopAi.ThreatFade * d);
                if (_threat[k] < 0.5f || !IsInstanceValid(k)) _threat.Remove(k);
            }
        if ((_threatLook -= d) > 0f) return false;
        _threatLook = 0.25f;
        if (Target?.Body == null || State is AiState.Windup or AiState.Strike or AiState.Dead || Health == null || Health.IsDead) return false;
        float now = GlobalPosition.DistanceTo(Target.Body.GlobalPosition);
        // a minded foe goes for the one kneeling to revive
        if (Factions.Minded(this) && CoopAi.Reviver(GetTree()) is { } rev && rev != Target.Body && rev.ValidTarget
            && GlobalPosition.DistanceTo(rev.GlobalPosition) <= CoopAi.ReviverReach)
        { Target = rev; CoopAi.NoteReviverTurn(); return true; }
        // the one who hurt it most
        float mine = ThreatOf(Target.Body);
        foreach (var a in Remiris.Coop.PlayableRoster.All)
        {
            if (a?.Body == null || a.Body == Target.Body || !IsInstanceValid(a.Body) || !a.ValidTarget) continue;
            float t = ThreatOf(a.Body);
            if (t < CoopAi.ThreatFloor || t < mine * CoopAi.ThreatSwitch) continue;
            if (GlobalPosition.DistanceTo(a.Body.GlobalPosition) > now + CoopAi.ThreatReach) continue;
            Target = a; CoopAi.NoteThreatTurn();
            _retargetT = Shared.Constants.CoopRetargetEvery;   // give the turn a moment before the nearest-player rule looks again
            return true;
        }
        return false;
    }
}
