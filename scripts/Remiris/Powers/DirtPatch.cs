using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.World;

/// <summary>
/// v6 (Oriid A-4): a dirt patch. Aqua on it turns it to MUD; fire dries mud back to dirt. Mud slows the player and enemies
/// (Constants.MudSlowMult, 7.5 % - canon range 5-10 %). It dries over time at a rate set by the ambient temperature, and
/// doesn't dry while it's raining (WeatherHooks.Raining) or while it is still being wetted (MudStillWetHold after a spray).
/// Square patch, Size x Size metres, centred on the node; "dirt" = only these patches count (SK-N28 open).
/// </summary>
public partial class DirtPatch : Node3D
{
    [Export] public float Size = 4f;
    /// <summary>Ambient temperature (deg C) here; null = Ground.AmbientC.</summary>
    public float? AmbientC;
    public float Wetness { get; private set; }
    public bool IsMud => Wetness >= Constants.MudAt;
    public int MuddyCount { get; private set; }
    public int DriedByFire { get; private set; }
    public float SinceWetted { get; private set; } = 99f;
    public static readonly List<DirtPatch> All = new();
    MeshInstance3D _mesh;
    StandardMaterial3D _mat;
    static readonly Color DirtCol = new("#7A5A3A"), MudCol = new("#3B2A1C");

    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);

    public override void _Ready()
    {
        _mat = new StandardMaterial3D { AlbedoColor = DirtCol, Roughness = 1f };
        _mesh = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(Size, 0.04f, Size) }, MaterialOverride = _mat, Position = new Vector3(0, 0.02f, 0) };
        AddChild(_mesh);
        var l = new Label3D { Text = "DIRT", FontSize = 40, OutlineSize = 8, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Position = new Vector3(0, 0.6f, 0), Name = "Tag" };
        AddChild(l);
    }

    public bool Contains(Vector3 p)
    {
        var l = p - GlobalPosition;
        return Mathf.Abs(l.X) <= Size / 2f && Mathf.Abs(l.Z) <= Size / 2f && l.Y > -1f && l.Y < 2.5f;
    }
    bool Touches(Vector3 p, float r)
    {
        var l = p - GlobalPosition;
        return Mathf.Abs(l.X) <= Size / 2f + r && Mathf.Abs(l.Z) <= Size / 2f + r && Mathf.Abs(l.Y) < 2.5f + r;
    }

    public void Soak(float amount = -1f)
    {
        bool was = IsMud;
        Wetness = Mathf.Clamp(Wetness + (amount < 0f ? Constants.MudWetnessPerSpray : amount), 0f, 1f);
        SinceWetted = 0f;
        if (!was && IsMud) MuddyCount++;
        Refresh();
    }
    public void Dry()
    {
        if (IsMud) DriedByFire++;
        Wetness = 0f; Refresh();
    }

    /// <summary>Wetness lost per second now (0 while raining or still being wetted).</summary>
    public float DryRate
    {
        get
        {
            if (WeatherHooks.Raining || SinceWetted < Constants.MudStillWetHold) return 0f;
            float c = AmbientC ?? Ground.AmbientC;
            return Mathf.Max(Constants.MudMinDryRate, Constants.MudDryRatePer10C * c / 10f);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        SinceWetted += d;
        if (Wetness > 0f) { Wetness = Mathf.Max(0f, Wetness - DryRate * d); Refresh(); }
    }

    void Refresh()
    {
        if (_mat == null) return;
        _mat.AlbedoColor = DirtCol.Lerp(MudCol, Mathf.Clamp(Wetness / Constants.MudAt, 0f, 1f));
        _mat.Roughness = IsMud ? 0.35f : 1f;
        if (GetNodeOrNull<Label3D>("Tag") is { } t) t.Text = IsMud ? "MUD" : "DIRT";
    }

    public static int SoakAt(Vector3 p, float r) { int n = 0; foreach (var d in All.ToArray()) if (IsInstanceValid(d) && d.IsInsideTree() && d.Touches(p, r)) { d.Soak(); n++; } return n; }
    public static int DryAt(Vector3 p, float r) { int n = 0; foreach (var d in All.ToArray()) if (IsInstanceValid(d) && d.IsInsideTree() && d.Touches(p, r) && d.Wetness > 0f) { d.Dry(); n++; } return n; }
    public static bool MudAt(Vector3 p) { foreach (var d in All) if (IsInstanceValid(d) && d.IsInsideTree() && d.IsMud && d.Contains(p)) return true; return false; }   // a loop: every foe asks every frame
}

/// <summary>v6: ground effects that change movement (mud, Black Ice) and the ambient temperature mud dries by.</summary>
public static class Ground
{
    public static float AmbientC = Constants.DefaultAmbientC;
    /// <summary>v9 M5: extra slow zones a level adds (moon sludge pools). Each returns a multiplier at a point (1 = none).</summary>
    public static readonly List<System.Func<Vector3, float>> Slows = new();
    /// <summary>Movement multiplier at a point for the player (mud and any level slow zones).</summary>
    public static float PlayerSpeedAt(Vector3 p)
    {
        float m = DirtPatch.MudAt(p) ? LiveTuning.MudSlowMult : 1f;
        foreach (var s in Slows) m *= s(p);
        return m;
    }
    /// <summary>Movement multiplier at a point for enemies (mud and Black Ice).</summary>
    public static float EnemySpeedAt(Vector3 p) => PlayerSpeedAt(p) * (Remiris.Field.AquaField.OnBlackIce(p) ? LiveTuning.BlackIceSlowMult : 1f);
    /// <summary>v9 M5: the player's gravity scale for the level they are in (the moon prison is lighter: jump x1.3 means
    /// gravity / 1.3). 1 = normal.</summary>
    public static float GravityScale = 1f;
    public static void Reset() { AmbientC = Constants.DefaultAmbientC; }
}
