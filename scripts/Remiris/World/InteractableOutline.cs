using Godot;

namespace Remiris.World;

/// <summary>White hull on an interactable while it is highlighted. The copy is inflated by about 2 screen px
/// and shifted just behind the source, so the rim is the full silhouette from the front and from a 3/4 view.</summary>
public partial class InteractableOutline : Node3D
{
    public const string NodeName = "InteractOutline";

    public bool Highlighted { get; private set; }
    public int HullCount => GetChildCount();
    public Material HullMaterial => GetChildCount() > 0 && GetChild(0) is MeshInstance3D mi ? mi.MaterialOverride : null;

    Node3D _host;
    StandardMaterial3D _mat;

    public static InteractableOutline Attach(Node3D host)
    {
        var found = host.GetNodeOrNull<InteractableOutline>(NodeName);
        if (found != null) return found;
        var node = new InteractableOutline { Name = NodeName, Visible = false, _host = host };
        host.AddChild(node);
        node._mat = new StandardMaterial3D
        {
            AlbedoColor = Colors.White,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        foreach (var mesh in host.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (mesh is not MeshInstance3D mi || mi.Mesh == null) continue;
            if (mi.GetParent() is InteractableOutline) continue;
            node.AddChild(new MeshInstance3D
            {
                Name = "Hull",
                Mesh = mi.Mesh,
                Transform = host.GlobalTransform.AffineInverse() * mi.GlobalTransform,
                MaterialOverride = node._mat,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                ExtraCullMargin = 2f,
            });
        }
        return node;
    }

    public static void Set(Node3D host, bool on) => Attach(host).SetHighlighted(on);

    public void SetHighlighted(bool on)
    {
        Highlighted = on;
        Visible = on;
    }

    public override void _Process(double _)
    {
        if (!Highlighted || _host == null || HullCount == 0) return;
        var cam = GetViewport()?.GetCamera3D();
        if (cam == null) return;
        float dist = Mathf.Max(0.35f, cam.GlobalPosition.DistanceTo(_host.GlobalPosition));
        float height = Mathf.Max(2f, GetViewport().GetVisibleRect().Size.Y);
        float px = 2f * dist * Mathf.Tan(Mathf.DegToRad(cam.Fov) * 0.5f) / height * 4f;
        float radius = 0.2f;
        foreach (var child in GetChildren())
            if (child is MeshInstance3D mi && mi.Mesh != null)
                radius = Mathf.Max(radius, mi.Mesh.GetAabb().Size.Length() * 0.5f);
        float grow = (radius + px) / radius;
        foreach (var child in GetChildren())
            if (child is MeshInstance3D mi)
                mi.Scale = Vector3.One * grow;
        Vector3 away = (_host.GlobalPosition - cam.GlobalPosition).Normalized();
        Position = _host.ToLocal(_host.GlobalPosition + away * 0.004f);
    }
}
