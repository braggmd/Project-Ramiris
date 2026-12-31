using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Debugging;

/// <summary>12/31: the bot in the porter's lanes and on the fifth street (Levels/PorterLane.cs, FifthCart.cs), with the player's own buttons.
/// --porter-way=follow|take|loud|lag, --cart-way=pin|blade|fire|fight.</summary>
public sealed partial class FightBot
{
    static string Way(string flag, string usual) => OS.GetCmdlineUserArgs().Where(a => a.StartsWith(flag + "=")).Select(a => a[(flag.Length + 1)..]).LastOrDefault(usual);
    public string PorterWay = Way("--porter-way", "follow"), CartWay = Way("--cart-way", "pin");
    float _duckRest; bool _cartGo;

    /// <summary>Low or standing, by the crouch button.</summary>
    void Low(PlayerController p, bool low, float dt)
    {
        if (_duckRest > 0f) { _duckRest -= dt; if (_duckRest < 0.3f) Hold(InputActions.Duck, false); return; }
        if (p.CrouchLatched != low) { Hold(InputActions.Duck, true); _duckRest = 0.4f; }
    }

    bool LaneWalk(Campaign c, PlayerController p, ref List<EnemyAI> foes, float dt)
    {
        if (c.Lane is not { Live: true, Won: false } r || !GodotObject.IsInstanceValid(r)) return false;
        if ((_placeNote -= dt) <= 0f) { _placeNote = 5f; Note($"  porter {r.Seconds:0}s: he is at {r.PorterAlong:0}, the bot at {r.MeAlong:0}, sure {r.Sure:0.0}{(r.Stopped ? r.Looking ? ", looking" : ", stopped" : "")}"); }
        if (r.Spotted) { if (p.CrouchLatched) { Low(p, false, dt); return true; } foes = r.Mates.Append(r.Porter).Where(e => GodotObject.IsInstanceValid(e) && !e.Health.IsDead).OrderBy(e => e.GlobalPosition.DistanceTo(p.GlobalPosition)).ToList(); return false; }
        if (PorterWay == "lag") { Hold(InputActions.MoveForward, false); return true; }
        float at = r.PorterAlong, me = r.MeAlong; var him = r.Porter.GlobalPosition; float d = him.DistanceTo(p.GlobalPosition);
        if (PorterWay == "loud") { if (d > 2.5f) { Go(p, him, 0.5f, dt); return true; } foes = new() { r.Porter }; return false; }
        if (PorterWay == "take")
        {   // close in low while his back is turned, and one blow
            float next = PorterLane.Lamps.Where(l => l > at).Select(l => l - at).DefaultIfEmpty(99f).First(); bool chance = d < 9f && next > (d - 1.8f) / 0.5f * Constants.PorterPace * 0.8f;
            if (!chance && !(d < 2.6f && !r.Looking)) goto behind;
            Low(p, true, dt);
            if (d > 2f) { Go(p, him, 0.5f, dt, d > 14f); return true; }
            foes = new() { r.Porter }; return false;
        }
        behind:
        // follow: ten to eighteen metres behind, and down behind the nearest stack whenever he stops
        if (r.Stopped)
        {
            var (s, side) = PorterLane.Stacks.Where(k => k.s < at - 4f).OrderBy(k => Mathf.Abs(k.s - 1.5f - me)).First(); var hide = r.W(r.Beside(s - 1.4f, side)); Low(p, true, dt);
            if (hide.DistanceTo(p.GlobalPosition) < 6f) Go(p, hide, 0.25f, dt, false); else Hold(InputActions.MoveForward, false); return true;
        }
        Low(p, false, dt); if (at - me > (PorterWay == "take" ? 7f : 13f)) Go(p, r.W(r.Along(me + 3f)), 0.4f, dt, false); else Hold(InputActions.MoveForward, false);
        return true;
    }

    bool CartWalk(Campaign c, PlayerController p, ref List<EnemyAI> foes, float dt)
    {
        if (c.Fifth is not { Live: true, Won: false } r || !GodotObject.IsInstanceValid(r)) { _cartGo = false; return false; }
        if ((_placeNote -= dt) <= 0f) { _placeNote = r.Alarm ? 5f : 1f; Note($"  cart {r.Seconds:0}s: bot {r.L(p).Snapped(0.1f)} {(p.CrouchLatched ? "low" : "up")} noise {p.NoiseRadius:0.0} {r.Who} looks {r.NextLook(0):0.0}/{r.NextLook(1):0.0}, at {r.CartAlong:0} of {FifthCart.GrateAt:0}, pin {r.Pin:0.0}, sure {r.Sure:0.0}{(r.Alarm ? ", alarm" : "")}, {r.Everyone.Count()} up"); }
        var me = p.GlobalPosition; var cart = r.W(new(0f, 0f, -r.CartAlong));
        if (r.Alarm)
        {
            Hold(InputActions.Use, false); if (p.CrouchLatched) { Low(p, false, dt); return true; }
            foes = r.Everyone.OrderBy(e => (e.Errand != null ? -6f : 0f) + e.GlobalPosition.DistanceTo(me)).ToList();
            if (foes.Count > 0 && r.Burning && (cart - me).Length() < Constants.CartSmoke + 0.8f) { Go(p, cart + (me - cart).Normalized() * (Constants.CartSmoke + 2.5f), 0.4f, dt); return true; }   // not in the smoke
            if (foes.Count > 0 && foes[0].GlobalPosition.DistanceTo(me) > 5f) { Go(p, foes[0].GlobalPosition, 2f, dt); return true; }
            return false;
        }
        if (CartWay == "fight") { var e = r.Everyone.OrderBy(x => x.GlobalPosition.DistanceTo(me)).First(); if (e.GlobalPosition.DistanceTo(me) > 2.5f) { Go(p, e.GlobalPosition, 0.5f, dt); return true; } foes = new() { e }; return false; }
        if (CartWay == "fire")
        {
            if (cart.DistanceTo(me) > 11f) { Go(p, cart, 1f, dt, false); return true; }
            Throw(p, Polarity.Thermal, cart + Vector3.Up * 0.9f, dt, 0.3f, 1.1f); return true;
        }
        // jog up behind a stack while the man at the tail looks ahead; once near enough, one go: a jog, then low, in behind the load, and round to the pin
        bool H(int i) => i < r.Hooks.Count && GodotObject.IsInstanceValid(r.Hooks[i]) && !r.Hooks[i].Health.IsDead;
        float tail = H(0) ? r.NextLook(0) : 9f, front = H(1) ? r.NextLook(1) : 9f, mine = -r.L(p).Z, off = r.CartAlong - mine; bool blade = CartWay == "blade" && r.Quiet == 0;
        if (off < 3.2f || tail > 4f && off < 11.5f) _cartGo = true; else if (tail <= 0f && off > 5f) _cartGo = false;
        Hold(InputActions.Use, false);
        if (!_cartGo)
        {
            var hide = FifthCart.Stacks.Where(k => k.s < r.CartAlong - 4f && k.s - 1.4f > mine - 0.6f).OrderBy(k => k.s).Cast<(float s, float side)?>().LastOrDefault(k => (k.Value.s - mine) / 6f < tail - 0.7f || Mathf.Abs(k.Value.s - 1.4f - mine) < 0.7f);
            bool far = hide is { } q && r.W(r.Beside(q.s - 1.4f, q.side)).DistanceTo(me) > 1.2f; Low(p, !far, dt);
            if (hide is { } n) Go(p, r.W(r.Beside(n.s - 1.4f, n.side)), 0.25f, dt, false); else Hold(InputActions.MoveForward, false); return true;
        }
        Low(p, off < 7.6f, dt);
        if (blade) { var h = r.Hooks[0].GlobalPosition; if (h.DistanceTo(me) < 1.9f) { foes = new() { r.Hooks[0] }; return false; } Go(p, h, 0.5f, dt, false); return true; }
        if (off > 3f || r.Pin <= 0f && front < 1.9f && tail > 0.3f) { Go(p, r.W(new(-0.2f, 0f, -r.CartAlong + 2f)), 0.25f, dt, false); return true; }
        if (Go(p, r.W(r.PinAt), 0.45f, dt, false) || r.W(r.PinAt).DistanceTo(me) < 0.9f) Hold(InputActions.Use, true);
        return true;
    }
}
