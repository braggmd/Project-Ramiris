using System.Collections.Generic;
using Godot;
using Remiris.Field;
using Remiris.Shared;

namespace Remiris.World;

/// <summary>
/// PROTOTYPE groundwork for a weather system (Oriid): a box volume that pushes body temperature toward hot or cold.
/// Containment is plain math on the box (no physics callbacks), so it is deterministic in tests. A translucent debug
/// volume shows when the F2 "zone debug draw" is on; the floor pad and sign are always visible.
/// </summary>
public partial class TemperatureZone : Node3D
{
    [Export] public bool Hot = true;
    [Export] public Vector3 Size = new(5f, 3f, 6f);
    /// <summary>The body temperature this zone pulls toward (deg C).</summary>
    public float Target => Hot ? Constants.BodyTempMax : Constants.BodyTempMin;

    public static readonly List<TemperatureZone> All = new();
    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);

    MeshInstance3D _debug;

    public override void _Ready()
    {
        AddToGroup("debug_zone");
        var c = Hot ? PolarityVisuals.Color(Polarity.Thermal) : PolarityVisuals.Color(Polarity.Kinetic);
        // floor pad (always on) + a soft light
        AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(Size.X, 0.04f, Size.Z) },
            Position = new Vector3(0, 0.02f, 0),
            MaterialOverride = PolarityFx.Glow(c, 0.6f, 0.55f)
        });
        var l = PolarityFx.Light(c, 1.2f, Mathf.Max(Size.X, Size.Z)); l.Position = new Vector3(0, Size.Y * 0.8f, 0); AddChild(l);
        AddChild(new Label3D
        {
            Text = Hot ? "HOT ZONE" : "COLD ZONE",
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 64,
            OutlineSize = 12,
            Modulate = c,
            Position = new Vector3(0, Size.Y + 0.4f, 0)
        });
        _debug = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = Size },
            Position = new Vector3(0, Size.Y / 2f, 0),
            MaterialOverride = PolarityFx.Glow(c, 0.4f, 0.12f, cullFront: true),
            Visible = false
        };
        AddChild(_debug);
    }

    public override void _Process(double delta) { if (_debug != null) _debug.Visible = DebugSettings.ZoneDebugDraw; }

    /// <summary>Feet position inside the box (origin = floor centre).</summary>
    public bool Contains(Vector3 worldPos)
    {
        var p = ToLocal(worldPos);
        return Mathf.Abs(p.X) <= Size.X / 2f && Mathf.Abs(p.Z) <= Size.Z / 2f && p.Y >= -0.5f && p.Y <= Size.Y;
    }
}
