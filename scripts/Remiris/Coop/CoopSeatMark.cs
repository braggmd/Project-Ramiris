using Godot;

namespace Remiris.Coop;

/// <summary>v9 co-op (OPTION, playtest round 2 R4): each player carries their seat colour so two bodies on one dark
/// screen stay apart. A thin unshaded ring at the feet (reads with no light at all) and a small seat-tinted light just
/// behind and above the head, which edges the body and the floor around it in that colour. No shadow, short range: two
/// cheap lights, outside the fire light budget. The split rig puts them on when it binds and takes them off when it goes.
/// [DRAFT - Claude] Numbers are PROTOTYPE guesses.</summary>
public partial class CoopSeatMark : Node3D
{
    public const string NodeName = "CoopSeatMark";
    public const float RingInner = 0.42f, RingOuter = 0.52f, RingAlpha = 0.7f;
    public const float LightEnergy = 1.2f, LightRange = 3.2f;
    public static readonly Vector3 LightAt = new(0f, 2.1f, 0.6f);   // behind (+Z is the body's back) and above the head

    public Color Seat { get; private set; }
    public MeshInstance3D Ring { get; private set; }
    public OmniLight3D Light { get; private set; }

    public static CoopSeatMark Put(Node3D body, Color seat)
    {
        if (body == null || !GodotObject.IsInstanceValid(body)) return null;
        Take(body);
        var m = new CoopSeatMark { Name = NodeName, Seat = seat };
        var mat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = seat with { A = RingAlpha },
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            NoDepthTest = false,
        };
        m.Ring = new MeshInstance3D
        {
            Name = "Ring",
            Mesh = new TorusMesh { InnerRadius = RingInner, OuterRadius = RingOuter, Rings = 24, RingSegments = 6 },
            MaterialOverride = mat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Position = new Vector3(0f, 0.04f, 0f),
            Scale = new Vector3(1f, 0.12f, 1f),
        };
        m.AddChild(m.Ring);
        m.Light = new OmniLight3D
        {
            Name = "SeatLight", LightColor = seat, LightEnergy = LightEnergy, OmniRange = LightRange,
            ShadowEnabled = false, LightSpecular = 0.2f, Position = LightAt,
        };
        m.AddChild(m.Light);
        body.AddChild(m);
        return m;
    }

    /// <summary>Takes the mark off. `detach` also lifts it out at once (so a new one can take the name); the rig's
    /// exit only frees it, since the bodies may be leaving the tree in the same breath.</summary>
    public static void Take(Node3D body, bool detach = true)
    {
        if (body == null || !GodotObject.IsInstanceValid(body)) return;
        if (body.GetNodeOrNull(NodeName) is not Node old || old.IsQueuedForDeletion()) return;
        if (detach) body.RemoveChild(old);
        old.QueueFree();
    }

    public static CoopSeatMark On(Node3D body) => body != null && GodotObject.IsInstanceValid(body) ? body.GetNodeOrNull<CoopSeatMark>(NodeName) : null;
}
