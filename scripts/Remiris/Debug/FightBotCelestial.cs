using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Player;
using Remiris.Story;

namespace Remiris.Debugging;

/// <summary>12/31: the last fight's own rules, for the fight bot: a mote's colour is answered with its power, the fold is waited out on a perch, and
/// the copy never finds anybody where they just were. True while the bot is busy with one of them.</summary>
public partial class FightBot
{
    int _celSide = 1; bool _celMiss, _celMoveOn; float _celT;
    bool CelestialRules(Campaign c, PlayerController p, float dt)
    {
        if (c.Celestial is not { } f || !GodotObject.IsInstanceValid(f) || f.Now is not (CelestialFight.Phase.Tier2 or CelestialFight.Phase.Tier3) || f.Moves is not { } mv || !GodotObject.IsInstanceValid(mv) || mv.Body is not { } body || !GodotObject.IsInstanceValid(body)) { return CelOver(); }
        string kind = mv.Now is BossMoves.Step.Windup or BossMoves.Step.Active ? mv.Current?.Kind ?? "" : "";
        if (kind is not ("sin_orbs" or "horizon_fold" or "mirror_flight")) return CelOver();
        if (!_celMoveOn) { _celMoveOn = true; _celT = 0f; _celSide = -_celSide; _celMiss = _rng.Randf() > Skill; ReleaseAll(); p.Lock?.Release("fight bot: the last fight's rules"); Note($"  the last fight: {kind}{(_celMiss ? ", not read" : "")}"); }
        _celT += dt;
        if (_celMiss) return false;   // the skill dice: this one it does not see through
        switch (kind)
        {
            case "sin_orbs" when mv.NextMote is { } pol: Throw(p, pol, body.GlobalPosition + Vector3.Up, dt, 0.12f, 0.55f); return true;
            case "horizon_fold":
                if (Remiris.Levels.BossArenaChemistry.Active is { } a && a.Props.Where(q => q.Kind == "perch").OrderBy(q => q.At.DistanceSquaredTo(p.GlobalPosition)).FirstOrDefault() is { } perch) { Go(p, perch.At, 1f, dt); return true; }
                return false;
            case "mirror_flight":
                var side = (p.GlobalPosition - body.GlobalPosition).Slide(Vector3.Up).Normalized().Cross(Vector3.Up) * _celSide;
                Go(p, p.GlobalPosition + side * 6f, 0.5f, dt); return true;
        }
        return false;
    }
    bool CelOver() { if (_celMoveOn) { _celMoveOn = false; _throwT = 0f; ReleaseAll(); } return false; }
}
