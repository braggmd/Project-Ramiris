#nullable enable
using Godot;

namespace VoxelMining;

public partial class PlayerController : CharacterBody3D
{
    Node3D _head = null!;
    Camera3D _camera = null!;
    Vector3 _flatForward = Vector3.Forward;
    Vector3 _gravityOrigin;
    Vector3 _home;
    System.Collections.Generic.List<Vector3> _attractors = new();
    Vector2 _look;
    float _pitch = -0.55f;
    float _fuel = Tuning.JetFuelMax;

    public Camera3D Camera => _camera;
    public float Fuel01 => _fuel / Tuning.JetFuelMax;
    public bool MenuOpen { get; set; }
    public bool Automation { get; set; }

    public override void _Ready()
    {
        _head = GetNode<Node3D>("Head");
        _camera = GetNode<Camera3D>("Head/Camera");
        CollisionLayer = 2;
        CollisionMask = 1;
        FloorSnapLength = 0.35f;
        FloorMaxAngle = Mathf.DegToRad(58f);
        FloorConstantSpeed = true;
        MotionMode = MotionModeEnum.Grounded;
        var tool = GetNodeOrNull<MeshInstance3D>("Head/Tool");
        if (tool != null)
        {
            tool.MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color(0.18f, 0.2f, 0.22f),
                Metallic = 0.6f,
                Roughness = 0.35f,
            };
        }
    }

    public void SetGravityOrigin(Vector3 worldPoint) => _gravityOrigin = worldPoint;

    public void SetAttractors(System.Collections.Generic.IReadOnlyList<Vector3> points)
    {
        _attractors = new System.Collections.Generic.List<Vector3>(points);
    }

    public void RememberHome() => _home = GlobalPosition;

    public void SetPitch(float radians) => _pitch = Mathf.Clamp(radians, -1.35f, 1.35f);

    public void Place(Vector3 feet, Vector3 lookAt, float pitch)
    {
        GlobalPosition = feet;
        Vector3 up = feet - _gravityOrigin;
        if (up.LengthSquared() < 0.01f)
            up = Vector3.Up;
        up = up.Normalized();
        Vector3 to = lookAt - (feet + up);
        Vector3 flat = to - up * to.Dot(up);
        if (flat.LengthSquared() < 1e-4f)
            flat = Vector3.Forward;
        _flatForward = flat.Normalized();
        _pitch = Mathf.Clamp(pitch, -1.35f, 1.35f);
        RememberHome();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseMotion motion && Input.MouseMode == Input.MouseModeEnum.Captured && !MenuOpen)
            _look += motion.Relative;
        if (e.IsActionPressed("ui_cancel"))
        {
            Input.MouseMode = Input.MouseMode == Input.MouseModeEnum.Captured
                ? Input.MouseModeEnum.Visible
                : Input.MouseModeEnum.Captured;
        }
        else if (e is InputEventMouseButton button && button.Pressed && button.ButtonIndex == MouseButton.Left
                 && Input.MouseMode != Input.MouseModeEnum.Captured && !MenuOpen && !Automation)
        {
            Input.MouseMode = Input.MouseModeEnum.Captured;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        Vector3 up = RadialUp();
        UpDirection = up;
        ApplyLook(up);
        AlignBody(up);
        if (Automation)
        {
            Velocity = Vector3.Zero;
            return;
        }

        float forward = Input.GetAxis("move_back", "move_forward");
        float strafe = Input.GetAxis("move_left", "move_right");
        if (Mathf.Abs(forward) < 0.01f && Mathf.Abs(strafe) < 0.01f)
        {
            if (Input.IsPhysicalKeyPressed(Key.W))
                forward += 1f;
            if (Input.IsPhysicalKeyPressed(Key.S))
                forward -= 1f;
            if (Input.IsPhysicalKeyPressed(Key.D))
                strafe += 1f;
            if (Input.IsPhysicalKeyPressed(Key.A))
                strafe -= 1f;
        }

        if (MenuOpen || Automation)
        {
            forward = 0f;
            strafe = 0f;
        }

        Vector3 right = _flatForward.Cross(up).Normalized();
        Vector3 wish = _flatForward * forward + right * strafe;
        if (wish.LengthSquared() > 1f)
            wish = wish.Normalized();

        Vector3 vel = Velocity;
        float vertical = vel.Dot(up);
        Vector3 tangent = vel - up * vertical;
        float blend = 1f - Mathf.Exp(-(IsOnFloor() ? 12f : 4f) * dt);
        tangent = tangent.Lerp(wish * Tuning.WalkSpeed, blend);

        bool jumpJust = Input.IsActionJustPressed("jump") || Input.IsPhysicalKeyPressed(Key.Space) && !_jumpWas;
        bool jumpHeld = Input.IsActionPressed("jump") || Input.IsPhysicalKeyPressed(Key.Space);
        _jumpWas = Input.IsPhysicalKeyPressed(Key.Space) || Input.IsActionPressed("jump");
        if (MenuOpen || Automation)
        {
            jumpJust = false;
            jumpHeld = false;
        }

        if (IsOnFloor())
        {
            _fuel = Tuning.JetFuelMax;
            if (jumpJust)
                vertical = Tuning.JumpSpeed;
            else if (vertical < 0f)
                vertical = -0.15f;
        }
        else
        {
            vertical -= Tuning.PlayerGravity * dt;
            if (jumpHeld && _fuel > 0f)
            {
                vertical += Tuning.JetAccel * dt;
                _fuel = Mathf.Max(0f, _fuel - dt);
            }
        }

        Velocity = tangent + up * vertical;
        MoveAndSlide();

        if (GlobalPosition.LengthSquared() > 80f * 80f)
        {
            GlobalPosition = _home;
            Velocity = Vector3.Zero;
        }
    }

    bool _jumpWas;

    Vector3 RadialUp()
    {
        if (_attractors.Count > 0)
        {
            float best = float.MaxValue;
            for (int i = 0; i < _attractors.Count; i++)
            {
                float d = GlobalPosition.DistanceSquaredTo(_attractors[i]);
                if (d < best)
                {
                    best = d;
                    _gravityOrigin = _attractors[i];
                }
            }
        }
        Vector3 from = GlobalPosition - _gravityOrigin;
        if (from.LengthSquared() < 0.25f)
            return Vector3.Up;
        return from.Normalized();
    }

    void ApplyLook(Vector3 up)
    {
        float joyX = Input.GetJoyAxis(0, JoyAxis.RightX);
        float joyY = Input.GetJoyAxis(0, JoyAxis.RightY);
        float dtLook = (float)GetPhysicsProcessDeltaTime();

        if (!MenuOpen && !Automation)
        {
            float yaw = -_look.X * Tuning.MouseSensitivity + PadMap.LookYaw(joyX, dtLook);
            _pitch = Mathf.Clamp(_pitch - _look.Y * Tuning.MouseSensitivity - PadMap.LookPitch(joyY, dtLook), -1.35f, 1.35f);
            if (Mathf.Abs(yaw) > 0f)
                _flatForward = _flatForward.Rotated(up, yaw);
        }
        _look = Vector2.Zero;
        _flatForward -= up * _flatForward.Dot(up);
        if (_flatForward.LengthSquared() < 1e-6f)
            _flatForward = up.Cross(Vector3.Right);
        if (_flatForward.LengthSquared() < 1e-6f)
            _flatForward = Vector3.Forward;
        _flatForward = _flatForward.Normalized();
    }

    void AlignBody(Vector3 up)
    {
        Vector3 right = _flatForward.Cross(up).Normalized();
        _flatForward = up.Cross(right).Normalized();
        GlobalBasis = new Basis(right, up, -_flatForward).Orthonormalized();
        _head.Rotation = new Vector3(_pitch, 0f, 0f);
    }
}
