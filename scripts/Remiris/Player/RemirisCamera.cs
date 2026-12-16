using Godot;
using Remiris.Shared;

namespace Remiris.Player;

/// <summary>Third-person boom: pivot (pitch) → SpringArm3D → Camera3D. Yaw lives on the body (GODOT_TRANSFER.md §5).</summary>
public partial class RemirisCamera : Node3D
{
    [Export] public float MinPitch = -1.2f;
    [Export] public float MaxPitch = 0.9f;

    public SpringArm3D Arm { get; private set; }
    public Camera3D Camera { get; private set; }
    public float Pitch { get; private set; }

    /// <summary>Camera shake (trauma model: offset ∝ trauma²). Off when FeedbackSettings.ShakeEnabled is false.</summary>
    public float Trauma { get; private set; }
    public float LastTraumaAdded { get; private set; }
    public float ShakeOffset => Camera == null ? 0f : new Vector2(Camera.HOffset, Camera.VOffset).Length();
    float _shakeT;

    float _punchT;
    public int FinisherPunches { get; private set; }
    /// <summary>Degrees the finisher punch takes off the field of view now: in fast, out slow. It only narrows the
    /// view; yaw and pitch stay with the player and follow look, so the punch never swings the camera.</summary>
    public float FovPunch
    {
        get
        {
            if (_punchT <= 0f) return 0f;
            float total = Remiris.Shared.Constants.JuiceFinisherFovSeconds, k = 1f - _punchT / total;
            float shape = k < 0.2f ? k / 0.2f : 1f - (k - 0.2f) / 0.8f;
            return Remiris.Shared.Constants.JuiceFinisherFov * Mathf.Clamp(shape, 0f, 1f);
        }
    }
    /// <summary>A finisher lands: a short punch-in. Off with camera shake (reduced motion).</summary>
    public void FinisherPunch()
    {
        if (!Remiris.Feedback.FeedbackSettings.ShakeEnabled || Remiris.Core.GameOptions.ShakeAmount <= 0f) return;
        _punchT = Remiris.Shared.Constants.JuiceFinisherFovSeconds; FinisherPunches++;
    }

    public void AddTrauma(float amount)
    {
        LastTraumaAdded = amount;
        if (!Remiris.Feedback.FeedbackSettings.ShakeEnabled) return;
        Trauma = Mathf.Clamp(Trauma + amount, 0f, 1f);
    }

    public override void _Process(double delta)
    {
        if (Camera == null) return;
        RenderSmooth((float)delta);
        TickBodyFade((float)delta);
        if (_punchT > 0f) _punchT = Mathf.Max(0f, _punchT - (float)delta);
        Camera.Fov = Remiris.Core.GameOptions.Fov - FovPunch + SpeedFov((float)delta);   // v5.6 Settings > Camera > Field of view (default 72); feel polish: a finisher's punch-in
        if (Remiris.Combat.HitStop.Left > 0f) return;
        TickChildView((float)delta);
        if (!Remiris.Feedback.FeedbackSettings.ShakeEnabled) Trauma = 0f;
        Trauma = Mathf.Max(0f, Trauma - Remiris.Feedback.FeedbackCatalog.TraumaDecay * (float)delta);
        _shakeT += (float)delta * Remiris.Feedback.FeedbackCatalog.ShakeFrequency;
        float s = Trauma * Trauma * Remiris.Feedback.FeedbackSettings.ShakeIntensity * Remiris.Core.GameOptions.ShakeAmount;
        Camera.HOffset = Remiris.Feedback.FeedbackCatalog.ShakeMaxOffset * s * Mathf.Sin(_shakeT * 1.13f + 0.4f);
        Camera.VOffset = Remiris.Feedback.FeedbackCatalog.ShakeMaxOffset * s * Mathf.Sin(_shakeT * 0.87f + 2.1f);
        Camera.Rotation = new Vector3(0f, 0f, Remiris.Feedback.FeedbackCatalog.ShakeMaxRoll * s * Mathf.Sin(_shakeT * 0.71f + 1.3f));
    }

    public void Setup(CollisionObject3D body)
    {
        Arm = GetNode<SpringArm3D>("SpringArm3D");
        Camera = Arm.GetNode<Camera3D>("Camera3D");
        Arm.SpringLength = Constants.CameraBoomLength;
        Arm.AddExcludedObject(body.GetRid());
        // v10 polish (12/09, playtest camera clipping): a sphere, not a thin ray, so the near plane never pokes through a wall
        Arm.Shape = new SphereShape3D { Radius = Constants.CameraProbeRadius };
        _owner = body;
        _adultHeight = Position.Y; _adultArm = Arm.Position; _baseH = Position.Y;
        _visual = body.GetNodeOrNull<Node3D>("Visual");
        ProcessPhysicsPriority = 1000;   // the shoulder probe and the tick record run after everything that moves the body
        AddChild(new CameraTickStart { Rig = this, Name = "TickStart" });
    }

    // ---- v5.3 child view: the rig drops to child eye height and the boom shortens (eases over ~0.5 s)
    public bool ChildView { get; private set; }
    public float RigHeight => _baseH;
    public float BoomLength => Arm?.SpringLength ?? 0f;
    float _adultHeight = 1.55f; Vector3 _adultArm = new(0.75f, 0.3f, 0f);
    public void SetChildView(bool on) => ChildView = on;
    // ---- v5.5 chase presentation: when a Thrall spots the kid the boom pulls back and lifts for ~1.2 s to show the pursuer
    public float PullBackT { get; private set; }
    public float PullBackLength { get; private set; }
    public int PullBacks { get; private set; }
    public bool PullingBack => PullBackT > 0f;
    /// <summary>0..1..0 envelope of the pull-back (eases out, holds, eases back).</summary>
    public float PullBackAmount => PullBackLength <= 0f || PullBackT <= 0f ? 0f : Mathf.Clamp(Mathf.Min((PullBackLength - PullBackT) / 0.2f, PullBackT / 0.35f), 0f, 1f);
    public void PullBack(float seconds) { PullBackLength = seconds; PullBackT = seconds; PullBacks++; }
    void TickChildView(float d)
    {
        if (Arm == null) return;
        float k = 1f - Mathf.Exp(-Remiris.AI.StealthTuning.CamLerpRate * d);
        if (PullBackT > 0f) PullBackT = Mathf.Max(0f, PullBackT - d);
        float pb = PullBackAmount;
        float wantH = (ChildView ? Remiris.AI.StealthTuning.ChildCamHeight : _adultHeight) + pb * Remiris.AI.StealthTuning.ChasePullBackLift;
        float wantB = (ChildView ? Remiris.AI.StealthTuning.ChildCamBoom : Constants.CameraBoomLength) + pb * Remiris.AI.StealthTuning.ChasePullBackBoom;
        if (pb > 0f) k = Mathf.Max(k, 1f - Mathf.Exp(-14f * d));   // the pull-back reads fast
        var wantArm = ChildView ? _adultArm * new Vector3(0.8f, 0.6f, 1f) : _adultArm;
        wantArm.Y *= 1f - PathLow;   // 12/16: under a lintel or a low ceiling the boom drops to head height
        wantArm.X = wantArm.X * ShoulderRoom * PathRoom + LockSide * ShoulderRoom * PathRoom;   // v10 polish: a wall at the shoulder pulls the boom in over the head; 12/16: so does a blocked shoulder line (a door jamb), and a locked foe at arm's length moves it a little wider
        _baseH = Mathf.Lerp(_baseH, wantH, k);
        Arm.SpringLength = Mathf.Lerp(Arm.SpringLength, wantB, k);
        float kIn = Mathf.Max(k, 1f - Mathf.Exp(-Constants.CameraPathIn * 1.5f * d));   // 12/16: moving in (toward the head) is quick, so the boom's sphere is clear of a jamb or a lintel before it gets there
        var ap = Arm.Position;
        Arm.Position = new Vector3(Mathf.Lerp(ap.X, wantArm.X, Mathf.Abs(wantArm.X) < Mathf.Abs(ap.X) ? kIn : k), Mathf.Lerp(ap.Y, wantArm.Y, wantArm.Y < ap.Y ? kIn : k), Mathf.Lerp(ap.Z, wantArm.Z, k));
        float speed = _owner is CharacterBody3D body ? new Vector3(body.Velocity.X, 0f, body.Velocity.Z).Length() : 0f;
        _bob = Remiris.Core.GameOptions.HeadBob && speed > 0.4f ? Mathf.Sin(Time.GetTicksMsec() / 1000f * 8f) * 0.03f : 0f;
        Position = new Vector3(0f, _baseH + _bob, 0f) + _renderLocal;
    }
    float _baseH = 1.55f, _bob;
    CollisionObject3D _owner;

    // ---- v10 polish (12/09, playtest: the camera clipped in fights): bodies never shove the boom in, and a wall beside the
    // shoulder pulls the over-the-shoulder offset in, so the boom never starts inside a wall.
    /// <summary>0..1 share of the shoulder offset there is room for (1 = clear).</summary>
    public float ShoulderRoom { get; private set; } = 1f;
    /// <summary>Bodies the boom looks through: foes, companions, the other player.</summary>
    public int BodiesIgnored { get; private set; }
    float _excludeT, _roomRaw = 1f;
    public override void _PhysicsProcess(double delta)
    {
        if (Arm == null || _owner == null || !IsInsideTree()) return;
        EndTick();
        if ((_excludeT -= (float)delta) <= 0f) { _excludeT = Constants.CameraExcludeRefresh; RefreshExclusions(); }
        var space = GetWorld3D()?.DirectSpaceState;
        if (space == null) return;
        var from = GlobalPosition;
        var to = GlobalTransform * new Vector3(_adultArm.X + Constants.CameraProbeRadius, Arm.Position.Y, Arm.Position.Z);
        var q = PhysicsRayQueryParameters3D.Create(from, to);
        q.Exclude = _excluded;
        var hit = space.IntersectRay(q);
        float room = 1f;
        if (hit.Count > 0)
        {
            float d = from.DistanceTo((Vector3)hit["position"]) - Constants.CameraProbeRadius - (TightSpots ? Constants.CameraShoulderMargin : 0f);   // 12/16: a hair clear of the wall, or the boom's sphere starts touching it and the boom collapses (a 1.8 m corridor put the camera on the fighter's head)
            room = Mathf.Clamp(d / Mathf.Max(0.01f, _adultArm.X), 0f, 1f);
        }
        _roomRaw = room;
        ShoulderRoom = room < ShoulderRoom ? room : Mathf.Lerp(ShoulderRoom, room, 1f - Mathf.Exp(-6f * (float)delta));   // in at once, out softly
        ProbePath(space, (float)delta);
    }
    Godot.Collections.Array<Rid> _excluded = new();
    /// <summary>Foes, companions and the other player don't count as walls for the boom (a foe walking between no longer
    /// snaps the camera onto the back of the player's head).</summary>
    public void RefreshExclusions()
    {
        if (Arm == null || _owner == null) return;
        Arm.ClearExcludedObjects();
        _excluded = new Godot.Collections.Array<Rid> { _owner.GetRid() };
        Arm.AddExcludedObject(_owner.GetRid());
        int n = 0;
        foreach (var g in new[] { "enemy", "ally", "player" })
            foreach (var node in GetTree().GetNodesInGroup(g))
                if (node is CollisionObject3D co && co != _owner) { Arm.AddExcludedObject(co.GetRid()); _excluded.Add(co.GetRid()); n++; }
        BodiesIgnored = n;
    }

    public void AddPitch(float dp) => SetPitch(Pitch + dp);

    public void SetPitch(float p)
    {
        Pitch = Mathf.Clamp(p, MinPitch, MaxPitch);
        Rotation = new Vector3(Pitch, Rotation.Y, 0f);
    }
}
