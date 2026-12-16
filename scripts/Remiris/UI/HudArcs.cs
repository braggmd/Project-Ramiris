using System.Collections.Generic;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Field;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.UI;

/// <summary>
/// Camera and HUD lane (12/16): two wordless direction cues on a ring around the middle of the view.
///   Hurt arc    a blow lands: a short blood-red arc on the side it came from (ahead = top of the ring, behind = bottom),
///               fading over HurtArcSeconds. It turns with the view, so it keeps pointing at whoever struck.
///   Threat arc  a foe within ThreatArcRange is winding up a blow where the view can't see it (behind, or off the edge):
///               a thinner bone-pale arc on that side, amber when the blow can't be blocked, growing with the wind-up
///               (the same clock as the ground ring and the foe's glint). Nothing is drawn for a foe that is on screen.
/// Quiet rule: both are gone when nothing is happening. No words, no numbers. Reduce flashes: no widening pop, same fade.
/// The hurt arc hides with Settings > INTERFACE > health bars off. [DRAFT - Claude, PROTOTYPE numbers]
/// </summary>
public partial class HudArcs : Control
{
    public static bool HurtOn = true, ThreatOn = true;
    public static readonly Color HurtColour = new("#C24A3A"), ThreatColour = new("#E6DFCF"), PerilColour = new("#E0A23C");

    struct Hurt { public Vector3 From; public Node3D Source; public float T; public float Weight; }
    readonly List<Hurt> _hurts = new();
    readonly List<(float angle, float k, bool peril)> _threats = new();
    PlayerController _p;
    Remiris.Characters.HealthComponent _wired;   // the HUD is built before the fighter's own parts: listen once they exist

    public int HurtsShown { get; private set; }
    public int HurtsNow => _hurts.Count;
    public int ThreatsNow => _threats.Count;
    /// <summary>Screen angle of the newest hurt arc: 0 = ahead (top), +pi/2 = right, pi = behind (bottom).</summary>
    public float LastHurtAngle { get; private set; } = float.NaN;
    public float LastThreatAngle { get; private set; } = float.NaN;
    public bool LastThreatPeril { get; private set; }
    /// <summary>The ring's radius in pixels (tests and the HUD probe).</summary>
    public float RingRadius => Mathf.Min(Size.X, Size.Y) * 0.31f;

    public void Bind(PlayerController p)
    {
        _p = p;
        Name = "HudArcs";
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        TreeExiting += () => { if (_wired != null && IsInstanceValid(_wired)) _wired.OnDamaged -= OnHurt; };
    }

    void OnHurt(float amount, Node source)
    {
        if (!HurtOn || amount < Constants.HurtArcMinDamage || _p == null) return;
        Node3D src = source as Node3D;
        for (var n = source; src == null && n != null; n = n.GetParent()) src = n as Node3D;
        if (src == null || src == _p || !IsInstanceValid(src) || !src.IsInsideTree()) return;
        float w = Mathf.Clamp(amount / Mathf.Max(1f, _p.Health.MaxHealth) * 4f, 0.35f, 1f);
        _hurts.Add(new Hurt { From = src.GlobalPosition, Source = src, T = 0f, Weight = w });
        if (_hurts.Count > 6) _hurts.RemoveAt(0);
        HurtsShown++;
        LastHurtAngle = AngleTo(src.GlobalPosition);
    }

    /// <summary>Where a world point sits round the fighter, as the view sees it: 0 ahead, + to the right, pi behind.</summary>
    public float AngleTo(Vector3 world)
    {
        var cam = _p?.Cam?.Camera;
        if (cam == null) return 0f;
        var to = world - _p.GlobalPosition; to.Y = 0f;
        if (to.LengthSquared() < 0.0001f) return 0f;
        var fwd = -cam.GlobalBasis.Z; fwd.Y = 0f;
        var right = cam.GlobalBasis.X; right.Y = 0f;
        if (fwd.LengthSquared() < 0.0001f) return 0f;
        return Mathf.Atan2(to.Dot(right.Normalized()), to.Dot(fwd.Normalized()));
    }

    public override void _Process(double delta)
    {
        if (_p == null || !IsInstanceValid(_p)) return;
        if (_wired == null && _p.Health != null) { _wired = _p.Health; _wired.OnDamaged += OnHurt; }
        if (_wired == null) return;
        float d = (float)delta;
        bool any = _hurts.Count > 0 || _threats.Count > 0;
        for (int i = _hurts.Count - 1; i >= 0; i--)
        {
            var h = _hurts[i];
            h.T += d;
            if (h.Source != null && IsInstanceValid(h.Source) && h.Source.IsInsideTree()) h.From = h.Source.GlobalPosition;
            if (h.T >= Constants.HurtArcSeconds) _hurts.RemoveAt(i); else _hurts[i] = h;
        }
        _threats.Clear();
        var cam = _p.Cam?.Camera;
        if (ThreatOn && cam != null && !_p.Health.IsDead)
        {
            var view = GetViewportRect().Size;
            foreach (var n in GetTree().GetNodesInGroup("enemy"))
            {
                if (n is not EnemyAI e || !e.TellOn || e.State == AiState.Dead || !e.IsVisibleInTree()) continue;
                if (e.GlobalPosition.DistanceTo(_p.GlobalPosition) > Constants.ThreatArcRange) continue;
                var ap = LockOn.AimPoint(e);
                bool off = cam.IsPositionBehind(ap);
                if (!off) { var sp = cam.UnprojectPosition(ap); off = sp.X < 0f || sp.Y < 0f || sp.X > view.X || sp.Y > view.Y; }
                if (!off) continue;
                float a = AngleTo(e.GlobalPosition);
                _threats.Add((a, e.TellK, e.TellPeril));
                LastThreatAngle = a; LastThreatPeril = e.TellPeril;
            }
        }
        if (any || _threats.Count > 0) QueueRedraw();
    }

    public override void _Draw()
    {
        if (_p == null) return;
        var c = Size * 0.5f;
        float r = RingRadius, px = Mathf.Max(1f, Size.Y / 720f);
        bool calm = GameOptions.ReduceFlashes;
        foreach (var t in _threats)
        {
            float half = Mathf.DegToRad(9f + 9f * t.k);
            var col = t.peril ? PerilColour : ThreatColour;
            col.A = Constants.ThreatArcAlpha * (0.35f + 0.65f * t.k);
            Arc(c, r * 1.06f, t.angle, half, col, 2.5f * px);
        }
        if (!AccessOptions.HudVitals) return;
        foreach (var h in _hurts)
        {
            float k = h.T / Constants.HurtArcSeconds;
            float a = AngleTo(h.From);
            float pop = calm ? 0f : Mathf.Max(0f, 1f - h.T / 0.12f);
            float half = Mathf.DegToRad(16f + 10f * h.Weight + 6f * pop);
            var col = HurtColour; col.A = (1f - k * k) * (0.55f + 0.4f * h.Weight);
            Arc(c, r, a, half, col, (4f + 4f * h.Weight) * px);
        }
    }

    void Arc(Vector2 centre, float radius, float angle, float half, Color col, float width)
    {
        // screen angle: 0 = top, clockwise
        float mid = angle - Mathf.Pi * 0.5f;
        DrawArc(centre, radius, mid - half, mid + half, 20, col, width, true);
        // soft ends: two short fainter tails
        var tail = col; tail.A *= 0.35f;
        DrawArc(centre, radius, mid - half * 1.5f, mid - half, 8, tail, width * 0.6f, true);
        DrawArc(centre, radius, mid + half, mid + half * 1.5f, 8, tail, width * 0.6f, true);
    }
}
