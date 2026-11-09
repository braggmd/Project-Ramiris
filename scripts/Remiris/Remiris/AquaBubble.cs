using Godot;
using Remiris.Characters;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Field;

/// <summary>Wall first, then the Aqua bubble. A wall hit does not also drain the bubble.</summary>
public static class ShieldGate
{
    public static bool Hit(Node source, Node victim, float amount)
    {
        if (AquaWard.TryAbsorb(victim, amount)) return true;
        if (AquaWall.TryAbsorb(source, victim, amount)) return true;
        return AquaBubble.TryHit(source, victim, amount);
    }
}

/// <summary>
/// v7.3 Aqua embodiment bubble. A clear water sphere with a slightly larger line shell (the gap).
/// The shell stays up. A hit lights only a panel at the impact point. Prototype durability.
/// Not the stationary water wall, and not the painted hex texture from the shield board.
/// </summary>
public partial class AquaBubble : Node3D
{
    public static AquaBubble Live { get; private set; }
    public float Durability { get; private set; }
    public int Impacts { get; private set; }
    public bool ShellUp => _shell != null && _shell.Visible;
    public Vector3 LastImpact { get; private set; }

    PlayerController _owner;
    MeshInstance3D _shell;
    MeshInstance3D _flare;
    StandardMaterial3D _flareMat;
    float _flareT;
    const float Radius = 1.15f;
    const float ShellRadius = 1.32f;

    public static void Sync(PlayerController owner, bool on)
    {
        if (owner == null || !on || owner.Health.IsDead)
        {
            if (Live != null && GodotObject.IsInstanceValid(Live)) Live.QueueFree();
            Live = null;
            return;
        }
        if (Live != null && GodotObject.IsInstanceValid(Live) && Live._owner == owner) return;
        if (Live != null && GodotObject.IsInstanceValid(Live)) Live.QueueFree();
        Live = new AquaBubble { _owner = owner, Name = "AquaBubble" };
        owner.AddChild(Live);
        Live.Position = Vector3.Up * 0.9f;
    }

    public override void _Ready()
    {
        Durability = LiveTuning.Get("aqua.bubble_durability", Constants.AquaBubbleDurability);
        var water = new StandardMaterial3D
        {
            AlbedoColor = new Color(PolarityVisuals.Color(Polarity.Aqua), 0.16f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            EmissionEnabled = true,
            Emission = PolarityVisuals.Color(Polarity.Aqua),
            EmissionEnergyMultiplier = 0.35f,
            Roughness = 0.05f,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };
        AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = Radius, Height = Radius * 2f }, MaterialOverride = water });
        var shellMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(PolarityVisuals.Accent(Polarity.Aqua), 0.85f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            EmissionEnabled = true,
            Emission = PolarityVisuals.Accent(Polarity.Aqua),
        };
        _shell = new MeshInstance3D { Mesh = HexLines(ShellRadius), MaterialOverride = shellMat };
        AddChild(_shell);
        _flareMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(PolarityVisuals.Color(Polarity.Aqua), 0.85f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            EmissionEnabled = true,
            Emission = Colors.White,
        };
        _flare = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.22f, Height = 0.44f },
            MaterialOverride = _flareMat,
            Visible = false,
        };
        AddChild(_flare);
    }

    public override void _Process(double delta)
    {
        if (_flareT <= 0f) return;
        _flareT -= (float)delta;
        float k = Mathf.Clamp(_flareT / 0.45f, 0f, 1f);
        _flare.Visible = k > 0.02f;
        _flareMat.AlbedoColor = new Color(PolarityVisuals.Color(Polarity.Aqua), 0.35f + 0.6f * k);
    }

    public static bool TryHit(Node source, Node victim, float amount)
    {
        if (Live == null || !GodotObject.IsInstanceValid(Live) || Live._owner == null) return false;
        if (victim != Live._owner && victim != Live._owner.Health) return false;
        if (source is not Node3D from || from == Live._owner) return false;
        var center = Live.GlobalPosition;
        var dir = center - (from.GlobalPosition + Vector3.Up * 1.1f);
        if (dir.LengthSquared() < 0.01f) dir = Vector3.Forward;
        dir = dir.Normalized();
        Live.LastImpact = center + dir * Radius;
        Live.Impacts++;
        Live.Durability -= Mathf.Max(1f, amount);
        Live.Flash(Live.ToLocal(Live.LastImpact));
        if (Live.Durability <= 0f) { Live.QueueFree(); Live = null; }
        return true;
    }

    void Flash(Vector3 local)
    {
        _flare.Position = local;
        _flare.Visible = true;
        _flareT = 0.45f;
    }

    public override void _ExitTree()
    {
        if (Live == this) Live = null;
    }

    static ArrayMesh HexLines(float radius)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Lines);
        const int lat = 8, lon = 12;
        Vector3 At(int i, int j)
        {
            float a = Mathf.Pi * Mathf.Clamp(i, 0, lat) / lat;
            float b = Mathf.Tau * j / lon + (i % 2 == 0 ? 0f : Mathf.Tau / (lon * 2f));
            return new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b)) * radius;
        }
        for (int i = 0; i <= lat; i++)
            for (int j = 0; j < lon; j++)
            {
                st.SetColor(PolarityVisuals.Accent(Polarity.Aqua));
                st.AddVertex(At(i, j));
                st.AddVertex(At(i, j + 1));
                if (i >= lat) continue;
                st.AddVertex(At(i, j));
                st.AddVertex(At(i + 1, j));
            }
        return st.Commit();
    }
}
