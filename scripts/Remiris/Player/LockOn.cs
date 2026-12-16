using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Characters;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Field;

/// <summary>
/// v5.1 basic lock-on (T / RB). Press: lock the living non-ally target nearest the centre of view (within 40 m and a
/// 30 deg cone, line of sight, not hidden in mist). Press again: release. While locked, casts aim at the target
/// (PolarityCaster.LockTarget), the Radiant Lightstep goes to it, and the view eases toward it (soft lock, the mouse
/// still works). The lock drops when the target dies, leaves 1.25 x range, is out of sight for 1 s, or vanishes into mist.
/// Built for multi-target later: Targets is a list (MaxTargets = 1 today) and Cycle() steps to the next candidate.
/// </summary>
public partial class LockOn : Node3D
{
    public int MaxTargets = 1;
    public readonly List<Node3D> Targets = new();
    public Node3D Target => Targets.Count > 0 ? Targets[0] : null;
    public bool Locked => Target != null;
    public int Locks { get; private set; }
    /// <summary>While Aqua is held, allies sort ahead of other NPCs.</summary>
    public bool PreferAllies { get; set; }
    /// <summary>0..1. Aqua uses this on non-allies so the magnet is weaker.</summary>
    public float NpcMagnet { get; set; } = 1f;
    /// <summary>While a Volt dual is held, only magnetic objects can be locked.</summary>
    public bool MagneticOnly { get; set; }
    public string LastDrop { get; private set; } = "";

    CharacterBody3D _owner;
    System.Func<Camera3D> _camera;
    Sprite3D _marker;
    float _markT;
    Vector3 _lastTargetAt;
    bool _lastTargetFoe;
    float _losLost;

    public void Setup(CharacterBody3D owner, System.Func<Camera3D> camera)
    {
        _owner = owner; _camera = camera;
        TopLevel = true;
        // camera and HUD lane (12/16; look brief: "UI simple, diegetic", wordless play HUD): the "[ LOCK ]" word is now a
        // small gold mark at the foe's centre, the same size on screen at any distance: a thin ring with four inward ticks.
        _marker = new Sprite3D
        {
            Name = "LockMark",
            Texture = MarkTexture(),
            Modulate = PolarityVisuals.SealGold,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            FixedSize = true,
            Shaded = false,
            PixelSize = Constants.LockMarkPixels / 720f / MarkTex * 2f * Mathf.Tan(Mathf.DegToRad(36f)),   // LockMarkPixels tall at 720p and the default view
            RenderPriority = 4,
            Visible = false,
        };
        AddChild(_marker);
    }

    const int MarkTex = 96;
    static ImageTexture _markTexture;
    /// <summary>The lock mark's picture: a thin ring with four ticks pointing in (drawn once, white; tinted by Modulate).</summary>
    public static ImageTexture MarkTexture()
    {
        if (_markTexture != null) return _markTexture;
        var img = Image.CreateEmpty(MarkTex, MarkTex, false, Image.Format.Rgba8);
        float c = (MarkTex - 1) * 0.5f, r = MarkTex * 0.40f;
        for (int y = 0; y < MarkTex; y++)
            for (int x = 0; x < MarkTex; x++)
            {
                float dx = x - c, dy = y - c, d = Mathf.Sqrt(dx * dx + dy * dy);
                float ring = Mathf.Clamp(1.6f - Mathf.Abs(d - r), 0f, 1f);
                // ticks: on the four diagonals the ring opens, on the four axes a short bar reaches in
                float ax = Mathf.Min(Mathf.Abs(dx), Mathf.Abs(dy));
                float tick = d > r * 0.55f && d < r ? Mathf.Clamp(2.2f - ax, 0f, 1f) : 0f;
                float diag = Mathf.Abs(Mathf.Abs(dx) - Mathf.Abs(dy));
                if (diag < MarkTex * 0.09f) ring = 0f;
                float a = Mathf.Max(ring, tick);
                img.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        return _markTexture = ImageTexture.CreateFromImage(img);
    }
    /// <summary>Tests and the HUD probe: the mark is a picture (no words) and where it is drawn.</summary>
    public bool MarkShown => _marker != null && _marker.Visible;
    public bool MarkWordless => _marker is Sprite3D { Texture: not null };
    public Vector3 MarkAt => _marker?.GlobalPosition ?? Vector3.Zero;

    /// <summary>The locked foe fell: the nearest other living foe in the fight (within LockRetargetRange of the fighter,
    /// LockRetargetCone of the view, in sight), closest to where the fallen one stood. Null = let go.</summary>
    Node3D NextAfterFall()
    {
        var cam = _camera(); if (cam == null) return null;
        var eye = cam.GlobalPosition; var fwd = -cam.GlobalBasis.Z;
        float cone = Mathf.DegToRad(Constants.LockRetargetCone);
        Node3D best = null; float bestD = float.MaxValue;
        foreach (var t in Candidates())
        {
            if (!t.IsInGroup("enemy")) continue;
            var ap = AimPoint(t);
            if (_owner.GlobalPosition.DistanceTo(t.GlobalPosition) > Constants.LockRetargetRange) continue;
            if (fwd.AngleTo(ap - eye) > cone || !HasLineOfSight(eye, t)) continue;
            float d = t.GlobalPosition.DistanceTo(_lastTargetAt);
            if (d < bestD) { bestD = d; best = t; }
        }
        return best;
    }

    /// <summary>Let go because the target fell; a foe's fall hands the lock on (Settings can turn this off later).</summary>
    void TargetDown()
    {
        Release("target down");
        if (!_lastTargetFoe || MagneticOnly || PreferAllies || !AutoRetarget) return;
        var next = NextAfterFall();
        if (next == null) return;
        Targets.Add(next); Locks++; Retargets++; _losLost = 0f; _markT = 0f;
    }
    /// <summary>Off = the old rule (a fallen target always lets the lock go).</summary>
    public static bool AutoRetarget = true;

    public static Vector3 AimPoint(Node3D t)
    {
        var h = StatusHost.FindOn(t);
        return t.GlobalPosition + Vector3.Up * (h != null ? Mathf.Max(0.6f, h.LabelHeight * 0.5f) : 1.0f);
    }

    IEnumerable<Node3D> Candidates()
    {
        if (MagneticOnly)
            return Magnetic.All.Where(m => GodotObject.IsInstanceValid(m) && m.IsInsideTree() && !m.Captured && m.Subject != null && m.Subject != _owner && m.Subject.IsInsideTree())
                .Select(m => m.Subject);
        return StatusHost.All.ToArray()
            .Where(h => h.IsInsideTree() && h.Body != null && h.Body != _owner && (PreferAllies || !h.IsAlly) && HealthComponent.FindOn(h.Body) is { IsDead: false }
                        && Shown(h.Body))
            .Select(h => h.Body);
    }

    /// <summary>Combat overhaul (Oriid 12/10: "no lock-on to empty space"): a hidden body (a culled crowd member, a despawned
    /// or not-yet-shown foe, a body whose model was turned off) is never a candidate.</summary>
    static bool Shown(Node3D b) => b.IsVisibleInTree() && (b is not Remiris.AI.EnemyAI e || e.State != Remiris.AI.AiState.Dead);

    bool HasLineOfSight(Vector3 eye, Node3D t)
    {
        if (!Detection.CanSee(eye, t)) return false;
        using var q = PhysicsRayQueryParameters3D.Create(eye, AimPoint(t));
        q.Exclude = new Godot.Collections.Array<Rid> { _owner.GetRid() };
        var hit = _owner.GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count == 0 || hit["collider"].AsGodotObject() == t;
    }

    /// <summary>Best candidates by angle from the view centre (plus a little distance), excluding `skip`.</summary>
    List<Node3D> Ranked(Node3D skip = null)
    {
        var cam = _camera();
        var eye = cam.GlobalPosition; var fwd = -cam.GlobalBasis.Z;
        float cone = Mathf.DegToRad(Constants.LockConeDeg);
        return Candidates().Where(t => t != skip)
            .Select(t => (t, to: AimPoint(t) - eye))
            .Where(x => x.to.Length() <= LiveTuning.LockRange && fwd.AngleTo(x.to) <= cone && HasLineOfSight(eye, x.t))
            .OrderBy(x => Rank(fwd, x.t, x.to))
            .Select(x => x.t).ToList();
    }

    float Rank(Vector3 fwd, Node3D t, Vector3 to)
    {
        float angle = fwd.AngleTo(to);
        bool ally = StatusHost.FindOn(t)?.IsAlly == true;
        // overhaul: a foe in view always beats a bystander, a dummy or a prop body
        if (!PreferAllies) return angle + to.Length() * 0.002f + (t.IsInGroup("enemy") ? 0f : Constants.LockNonFoePenalty);
        if (ally) return angle;
        return 8f + angle / Mathf.Max(0.05f, NpcMagnet);
    }

    public bool Toggle()
    {
        if (Locked) { Release("released"); return false; }
        return Acquire();
    }

    public bool Acquire()
    {
        Targets.Clear();
        foreach (var t in Ranked().Take(MaxTargets)) Targets.Add(t);
        if (Locked) { Locks++; _losLost = 0f; _markT = 0f; }
        return Locked;
    }

    /// <summary>Future multi-attack / target switching: step to the next best candidate.</summary>
    public bool Cycle()
    {
        var next = Ranked(Target).FirstOrDefault();
        if (next == null) return false;
        Targets.Clear(); Targets.Add(next); Locks++;
        return true;
    }

    public int Retargets { get; private set; }
    public int Switches { get; private set; }
    /// <summary>v6 (Oriid t75u): shift the lock to the nearest other target on screen in a direction (right stick flick
    /// or a hard mouse move). Picks the candidate whose screen offset from the current target is within 60 deg of the
    /// direction, nearest first. Screen y grows down, so pass the stick / mouse vector as-is.</summary>
    public bool SwitchToward(Vector2 dir)
    {
        if (!Locked || dir.LengthSquared() < 1e-4f) return false;
        var cam = _camera(); var eye = cam.GlobalPosition;
        if (cam.IsPositionBehind(AimPoint(Target))) return false;
        var from = cam.UnprojectPosition(AimPoint(Target));
        dir = dir.Normalized();
        Node3D best = null; float bestD = float.MaxValue;
        foreach (var t in Candidates())
        {
            if (t == Target) continue;
            var ap = AimPoint(t);
            if (cam.IsPositionBehind(ap) || eye.DistanceTo(ap) > LiveTuning.LockRange || !HasLineOfSight(eye, t)) continue;
            var off = cam.UnprojectPosition(ap) - from;
            if (off.Length() < 1f || Mathf.RadToDeg(off.AngleTo(dir) is var a ? Mathf.Abs(a) : 0f) > 60f) continue;
            if (off.Length() < bestD) { bestD = off.Length(); best = t; }
        }
        if (best == null) return false;
        Targets.Clear(); Targets.Add(best); Locks++; Switches++; _losLost = 0f;
        return true;
    }

    public void Release(string why) { if (Targets.Count > 0) LastDrop = why; Targets.Clear(); }

    public void Tick(float d)
    {
        if (Locked)
        {
            var t = Target;
            var eye = _camera().GlobalPosition;
            bool magnetic = Magnetic.Find(t) != null;
            if (IsInstanceValid(t) && t.IsInsideTree()) { _lastTargetAt = t.GlobalPosition; _lastTargetFoe = t.IsInGroup("enemy"); }
            if (!IsInstanceValid(t) || !t.IsInsideTree()) TargetDown();
            else if (MagneticOnly && !magnetic) Release("not magnetic");
            else if (!MagneticOnly && magnetic && HealthComponent.FindOn(t) == null) Release("not a body");
            else if (!magnetic && HealthComponent.FindOn(t) is not { IsDead: false }) TargetDown();
            else if (eye.DistanceTo(AimPoint(t)) > LiveTuning.LockRange * 1.25f) Release("out of range");
            else if (Detection.InMist(t.GlobalPosition + Vector3.Up) && eye.DistanceTo(AimPoint(t)) > LiveTuning.MistSeeThrough) Release("lost in mist");
            else
            {
                _losLost = HasLineOfSight(eye, t) ? 0f : _losLost + d;
                if (_losLost > Constants.LockLoseLosTime) Release("out of sight");
            }
        }
        _marker.Visible = Locked;
        if (Locked)
        {
            // the mark sits on the foe's centre (where casts and the view aim), closing in from a little wide when it takes hold
            _markT = Mathf.Min(1f, _markT + d * 6f);
            _marker.GlobalPosition = AimPoint(Target);
            float open = Remiris.Core.GameOptions.ReduceFlashes ? 1f : 1f + (1f - _markT) * (1f - _markT) * 0.8f;
            _marker.Scale = Vector3.One * open;
            var m = PolarityVisuals.SealGold; m.A = 0.55f + 0.4f * _markT;
            _marker.Modulate = m;
        }
        else _markT = 0f;
    }
}
