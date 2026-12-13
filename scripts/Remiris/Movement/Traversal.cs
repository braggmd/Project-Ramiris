using Godot;
using Remiris.Shared;

namespace Remiris.Movement;

/// <summary>Traversal lane (12/10, Oriid direction 12/06: Jak and Sly movement). The player's marked-spot moves:
/// <list type="bullet">
/// <item>LEDGE: falling or jumping with the hands near a marked lip catches it. Left / right shimmies along it. Jump
/// climbs up and stands on top. Back + jump kicks away from the wall. Crouch lets go.</item>
/// <item>ROPE / RAIL: landing on one keeps the feet on its line. The stick walks along it (either way). Jump jumps off;
/// walking past an end steps off. Crouch drops.</item>
/// <item>SWING: jumping into a hanging rope or chain catches it. The stick pumps the swing. Jump lets go with the swing's
/// speed plus a lift (Jak). Crouch drops.</item>
/// </list>
/// While any of these runs, ParkourMovement does not tick (the player controller asks <see cref="Tick"/> first). It
/// works with the existing moves: a wall catch or a mantle is never interrupted, and a jump off a swing is an ordinary
/// airborne body afterwards (wall kick, wall catch and mantle all still work). Child body: ledges, ropes and swings
/// all work (marked spots only); the hang is shorter.</summary>
public sealed class Traversal
{
    public enum Mode { None, Hang, ClimbUp, Rope, Swing }

    public Mode Now { get; private set; } = Mode.None;
    public TraverseSpot Spot { get; private set; }
    /// <summary>Position along the spot's line (0-1) on a ledge or a rope.</summary>
    public float T { get; private set; }
    public Vector3 SwingVelocity => _swingVel;
    /// <summary>Counters for tests and the playtest log.</summary>
    public int Catches, ClimbUps, Swings, RopeWalks, LetGos;
    /// <summary>The pose the body shows ("hang", "shimmy", "climb_up", "rope", "swing"), "" when not traversing.</summary>
    public string Pose { get; private set; } = "";
    /// <summary>0..1 through the climb-up (pose clips).</summary>
    public float ClimbT => _climbT;
    public float Shimmy { get; private set; }   // -1..1 along the ledge this frame (pose)
    public float SwingLean { get; private set; } // the swing's lean along the body's forward (pose)

    readonly CharacterBody3D _body;
    readonly ParkourMovement _mv;
    TraverseSpot _last; float _regrab;
    Vector3 _hands, _swingVel, _climbFrom, _climbTo; float _climbT, _swingLen, _sway; int _tp;

    public Traversal(CharacterBody3D body, ParkourMovement mv) { _body = body; _mv = mv; }

    public bool Active => Now != Mode.None;
    float Drop => _mv.ChildBody ? Constants.HangDropChild : Constants.HangDropAdult;

    /// <summary>One physics step. Returns true while traversal owns the body this frame (skip the ordinary move tick).</summary>
    public bool Tick(float d, MoveInput input, bool allowed)
    {
        _regrab -= d;
        if (!allowed || Active && _mv.TeleportCount != _tp) { if (Active) LetGo(Vector3.Zero); return false; }
        switch (Now)
        {
            case Mode.Hang: HangStep(d, input); return true;
            case Mode.ClimbUp: ClimbStep(d); return true;
            case Mode.Rope: RopeStep(d, input); return true;
            case Mode.Swing: SwingStep(d, input); return true;
        }
        if (_mv.State is MoveState.Mantle or MoveState.WallCatch || _mv.IsRunningUp || input.Duck) return false;   // crouched: nothing is caught
        return TryCatch();
    }

    /// <summary>Lets go of whatever the player holds (a hit, a cutscene, a teleport).</summary>
    public void Release() { if (Active) LetGo(Vector3.Zero); }

    // ------------------------------------------------------------------ catching
    bool TryCatch()
    {
        if (_body.IsOnFloor() && _body.Velocity.Y <= 0.1f)
        {   // standing: only a rope under the feet is taken (walking onto a rail from its end)
            return TryRope(true);
        }
        var v = _body.Velocity;
        var feet = _body.GlobalPosition;
        var hands = feet + Vector3.Up * Drop;
        foreach (var s in TraverseSpot.All)
        {
            if (!GodotObject.IsInstanceValid(s) || !s.IsInsideTree() || (s == _last && _regrab > 0f)) continue;
            switch (s.Kind)
            {
                case TraverseKind.Ledge when v.Y <= 1.5f:
                {
                    var on = s.Closest(hands, out float t);
                    var outw = s.WorldOut;
                    var off = hands - on;
                    float across = (off with { Y = 0f }).Length();
                    float dy = hands.Y - on.Y;
                    if (across <= Constants.LedgeCatchReach && dy >= -Constants.LedgeCatchBelow && dy <= Constants.LedgeCatchAbove && off.Dot(outw) > -0.25f)
                    {
                        Begin(Mode.Hang, s); T = t; Catches++;
                        HangPlace();
                        return true;
                    }
                    break;
                }
                case TraverseKind.Swing:
                {
                    var top = s.WorldA; var bottom = top + Vector3.Down * s.Length;
                    var seg = bottom - top;
                    float t = Mathf.Clamp((hands - top).Dot(seg) / seg.LengthSquared(), 0.25f, 1f);
                    var on = top + seg * t;
                    if (hands.DistanceTo(on) <= Constants.SwingCatchReach)
                    {
                        Begin(Mode.Swing, s); Swings++;
                        // the hands slide down to the knot (Jak): the swing always has its full arc
                        _swingLen = Mathf.Max(1f, s.Length - 0.15f);
                        var hang = (on - top) with { Y = 0f };
                        _hands = top + (Vector3.Down * _swingLen + hang).Normalized() * _swingLen;
                        _swingVel = v; _swingVel -= (_hands - top).Normalized() * _swingVel.Dot((_hands - top).Normalized());
                        Place(_hands - Vector3.Up * Drop);
                        return true;
                    }
                    break;
                }
            }
        }
        return v.Y <= 0.5f && TryRope(false);
    }

    bool TryRope(bool standing)
    {
        var feet = _body.GlobalPosition;
        foreach (var s in TraverseSpot.All)
        {
            if (s.Kind != TraverseKind.Rope || !GodotObject.IsInstanceValid(s) || !s.IsInsideTree() || (s == _last && _regrab > 0f)) continue;
            var on = s.Closest(feet, out float t);
            if (standing && (t <= 0.01f || t >= 0.99f)) continue;   // standing past an end (on the crate it ties to): not on it
            float across = (feet - on with { Y = feet.Y }).Length();
            float dy = feet.Y - on.Y;
            if (across <= Constants.RopeCatchReach && dy >= -0.15f && dy <= (standing ? 0.3f : Constants.RopeCatchAbove))
            {
                Begin(Mode.Rope, s); T = t; RopeWalks++;
                Place(on + Vector3.Up * 0.02f);
                return true;
            }
        }
        return false;
    }

    void Begin(Mode m, TraverseSpot s)
    {
        _tp = _mv.TeleportCount;
        Now = m; Spot = s; _sway = 0f;
        _mv.TraversePose = Pose = m switch { Mode.Hang => "hang", Mode.Rope => "rope", Mode.Swing => "swing", _ => "" };
        _body.Velocity = Vector3.Zero;
    }

    void LetGo(Vector3 velocity)
    {
        if (Now == Mode.Swing) Spot?.ShowSwing(null);
        _last = Spot; _regrab = Constants.TraverseRegrab;
        Now = Mode.None; Spot = null; Pose = ""; _mv.TraversePose = ""; Shimmy = 0f; SwingLean = 0f;
        _body.Velocity = velocity;
        LetGos++;
    }

    void Place(Vector3 feet)
    {
        _body.GlobalPosition = feet;
        _body.Velocity = Vector3.Zero;
    }

    Vector3 Wish(MoveInput input)
    {
        var w = _body.GlobalBasis * new Vector3(input.Move.X, 0f, input.Move.Y);
        w.Y = 0f;
        return w.LengthSquared() > 1f ? w.Normalized() : w;
    }

    // ------------------------------------------------------------------ ledge
    void HangPlace()
    {
        var lip = Spot.At(T);
        Place(lip + Spot.WorldOut * Constants.HangOut - Vector3.Up * Drop);
    }

    void HangStep(float d, MoveInput input)
    {
        if (!GodotObject.IsInstanceValid(Spot)) { LetGo(Vector3.Zero); return; }
        var outw = Spot.WorldOut;
        var facing = -outw;
        var right = facing.Cross(Vector3.Up).Normalized();
        var along = (Spot.WorldB - Spot.WorldA); float len = along.Length(); along = len > 1e-4f ? along / len : right;
        // the stick reads against the camera (body basis), so "right" on screen moves right along the lip
        var wish = Wish(input);
        float side = wish.Dot(right);
        if (Mathf.Abs(side) < 0.25f) side = 0f;
        float dir = side * (along.Dot(right) >= 0f ? 1f : -1f);
        Shimmy = side;
        Pose = _mv.TraversePose = side != 0f ? "shimmy" : "hang";
        if (dir != 0f && len > 0.01f) T = Mathf.Clamp(T + dir * Constants.ShimmySpeed * d / len, 0f, 1f);
        HangPlace();
        if (input.Duck) { LetGo(Vector3.Zero); return; }
        if (input.JumpPressed)
        {
            if (wish.Dot(outw) > 0.5f)
            {   // back + jump: kick away from the wall
                LetGo(outw * Constants.LedgeKickOff + Vector3.Up * Constants.JumpSpeed * 0.75f);
                return;
            }
            var top = Spot.At(T) - outw * Constants.ClimbUpIn + Vector3.Up * 0.05f;
            if (Room(top))
            {
                Now = Mode.ClimbUp; _climbT = 0f; _climbFrom = _body.GlobalPosition; _climbTo = top;
                Pose = _mv.TraversePose = "climb_up";
            }
            else LetGo(Vector3.Up * Constants.JumpSpeed * 0.5f);   // a low ceiling: a hop off instead
        }
    }

    /// <summary>Room to stand at <paramref name="feet"/>: nothing solid from knee to head height.</summary>
    bool Room(Vector3 feet)
    {
        if (!_body.IsInsideTree()) return true;
        var space = _body.GetWorld3D().DirectSpaceState;
        float h = _mv.ChildBody ? 1.2f : 1.75f;
        var q = PhysicsRayQueryParameters3D.Create(feet + Vector3.Up * h, feet + Vector3.Up * 0.3f);
        q.Exclude = new Godot.Collections.Array<Rid> { _body.GetRid() };
        return space.IntersectRay(q).Count == 0;
    }

    void ClimbStep(float d)
    {
        _climbT += d / Constants.ClimbUpSeconds;
        float k = Mathf.Clamp(_climbT, 0f, 1f);
        // up first, then over the lip (a hand-over-hand pull, then a step in)
        float up = Mathf.Clamp(k / 0.65f, 0f, 1f), over = Mathf.Clamp((k - 0.45f) / 0.55f, 0f, 1f);
        var p = new Vector3(Mathf.Lerp(_climbFrom.X, _climbTo.X, over), Mathf.Lerp(_climbFrom.Y, _climbTo.Y, Mathf.Sin(up * Mathf.Pi * 0.5f)), Mathf.Lerp(_climbFrom.Z, _climbTo.Z, over));
        Place(p);
        if (k >= 1f) { ClimbUps++; LetGo(Vector3.Zero); }
    }

    // ------------------------------------------------------------------ rope / rail
    void RopeStep(float d, MoveInput input)
    {
        if (!GodotObject.IsInstanceValid(Spot)) { LetGo(Vector3.Zero); return; }
        var a = Spot.WorldA; var b = Spot.WorldB; float len = a.DistanceTo(b);
        var dir = len > 1e-4f ? (b - a) / len : Vector3.Forward;
        var flat = dir with { Y = 0f };
        var wish = Wish(input);
        float step = flat.LengthSquared() > 1e-4f ? wish.Dot(flat.Normalized()) : 0f;
        if (Mathf.Abs(step) < 0.2f) step = 0f;
        float t2 = T + step * Constants.RopeWalkSpeed * _mv.SpeedMultiplier * d / Mathf.Max(0.01f, len);
        if (input.JumpPressed) { LetGo(wish * Constants.RopeWalkSpeed + Vector3.Up * Constants.JumpSpeed); return; }
        if (input.Duck) { LetGo(Vector3.Zero); return; }
        if (t2 < 0f || t2 > 1f)
        {   // walked off an end: step onto whatever is there
            var end = t2 < 0f ? a : b;
            Place(end + (t2 < 0f ? -flat : flat).Normalized() * 0.45f + Vector3.Up * 0.05f);
            LetGo(Vector3.Zero);
            return;
        }
        T = t2;
        _sway += d * (step != 0f ? 5f : 2.2f);
        var p = Spot.At(T) + Vector3.Up * 0.02f;
        _body.GlobalPosition = p;
        _body.Velocity = Vector3.Zero;
        Shimmy = Mathf.Sin(_sway) * Constants.RopeSwayAmp / 0.06f;   // the pose's arm balance follows the sway
    }

    // ------------------------------------------------------------------ swing
    void SwingStep(float d, MoveInput input)
    {
        if (!GodotObject.IsInstanceValid(Spot)) { LetGo(Vector3.Zero); return; }
        var pivot = Spot.WorldA;
        var wish = Wish(input);
        _swingVel += Vector3.Down * Constants.Gravity * d;
        // pumping (Jak): holding the stick along the swing's line builds the swing each way; from a standstill it
        // starts the swing toward the stick
        float sp = _swingVel.Length();
        if (wish.LengthSquared() > 0.04f)
        {
            if (sp > 0.4f) { var vd = _swingVel / sp; float with = Mathf.Abs(wish.Dot(vd with { Y = 0f })); _swingVel += vd * with * Constants.SwingPump * d; }
            else _swingVel += wish * Constants.SwingPump * d;
        }
        _swingVel *= 1f - Constants.SwingDamp * d;
        if (_swingVel.Length() > Constants.SwingMaxSpeed) _swingVel = _swingVel.Normalized() * Constants.SwingMaxSpeed;
        var h = _hands + _swingVel * d;
        var r = h - pivot;
        if (r.LengthSquared() < 1e-4f) r = Vector3.Down;
        h = pivot + r.Normalized() * _swingLen;
        var radial = (h - pivot).Normalized();
        _swingVel -= radial * _swingVel.Dot(radial);   // the rope holds: no speed along it
        // never swing through a wall: a solid between the old hands and the new ones stops the swing there
        if (_body.IsInsideTree())
        {
            var q = PhysicsRayQueryParameters3D.Create(_hands - Vector3.Up * Drop * 0.5f, h - Vector3.Up * Drop * 0.5f);
            q.Exclude = new Godot.Collections.Array<Rid> { _body.GetRid() };
            if (_body.GetWorld3D().DirectSpaceState.IntersectRay(q).Count > 0) { h = _hands; _swingVel = -_swingVel * 0.3f; }
        }
        _hands = h;
        var fwd = -_body.GlobalBasis.Z with { Y = 0f };
        SwingLean = fwd.LengthSquared() > 1e-4f ? Mathf.Clamp((h - pivot).Normalized().Dot(fwd.Normalized()), -1f, 1f) : 0f;
        Place(_hands - Vector3.Up * Drop);
        Spot.ShowSwing(_hands);
        if (input.JumpPressed) { LetGo(_swingVel * Constants.SwingLetGoBoost + Vector3.Up * Constants.SwingLetGoUp); return; }
        if (input.Duck) { LetGo(_swingVel); return; }
    }
}
