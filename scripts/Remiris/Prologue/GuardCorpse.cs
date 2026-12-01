using Godot;

namespace Remiris.AI;

/// <summary>v5.5: a fallen King's Guard (royal blue + gold, graybox) lying beside the main path before checkpoint 1, with
/// its short blade on the ground. E takes the blade (Dark Cloud 2 opening: Monica takes a knight's sword) and starts the
/// combat + block tutorial.</summary>
public partial class GuardCorpse : Node3D
{
    public static GuardCorpse Instance { get; private set; }
    public bool BladeTaken { get; private set; }
    MeshInstance3D _blade, _glint;
    public Vector3 BladePos => _blade != null ? _blade.GlobalPosition : GlobalPosition;

    public override void _EnterTree() => Instance = this;
    public override void _ExitTree() { if (Instance == this) Instance = null; }

    public static GuardCorpse Make(Vector3 feet, float yaw)
    {
        var c = new GuardCorpse { Name = "FallenKingsGuard" };
        c.Position = feet; c.Rotation = new Vector3(0, yaw, 0);
        var blue = new StandardMaterial3D { AlbedoColor = new Color(0.12f, 0.2f, 0.55f), Roughness = 0.7f };
        var gold = new StandardMaterial3D { AlbedoColor = new Color(0.85f, 0.68f, 0.25f), Metallic = 0.7f, Roughness = 0.35f };
        var steel = new StandardMaterial3D { AlbedoColor = new Color(0.75f, 0.77f, 0.8f), Metallic = 0.9f, Roughness = 0.25f };
        var skin = new StandardMaterial3D { AlbedoColor = new Color(0.62f, 0.5f, 0.42f) };
        // lying on its side along +X
        var body = new MeshInstance3D { Name = "Body", Mesh = new CapsuleMesh { Radius = 0.26f, Height = 1.7f }, MaterialOverride = blue };
        body.Position = new Vector3(0, 0.24f, 0); body.Rotation = new Vector3(0, 0, Mathf.Pi / 2f);
        c.AddChild(body);
        var sash = new MeshInstance3D { Name = "Sash", Mesh = new BoxMesh { Size = new Vector3(0.12f, 0.5f, 0.54f) }, MaterialOverride = gold };
        sash.Position = new Vector3(0.1f, 0.26f, 0); c.AddChild(sash);
        var head = new MeshInstance3D { Name = "Head", Mesh = new SphereMesh { Radius = 0.15f, Height = 0.3f }, MaterialOverride = skin };
        head.Position = new Vector3(0.98f, 0.2f, 0.05f); c.AddChild(head);
        var helm = new MeshInstance3D { Name = "Helm", Mesh = new CylinderMesh { TopRadius = 0.12f, BottomRadius = 0.17f, Height = 0.2f }, MaterialOverride = steel };
        helm.Position = new Vector3(1.08f, 0.22f, 0.05f); helm.Rotation = new Vector3(0, 0, Mathf.Pi / 2f); c.AddChild(helm);
        c._blade = new MeshInstance3D { Name = "ShortBlade", Mesh = new BoxMesh { Size = new Vector3(0.06f, 0.02f, 0.6f) }, MaterialOverride = steel };
        c._blade.Position = new Vector3(0.2f, 0.03f, 0.75f); c._blade.Rotation = new Vector3(0, 0.6f, 0); c.AddChild(c._blade);
        var hilt = new MeshInstance3D { Name = "Hilt", Mesh = new BoxMesh { Size = new Vector3(0.22f, 0.04f, 0.04f) }, MaterialOverride = gold };
        c._blade.AddChild(hilt); hilt.Position = new Vector3(0, 0, 0.3f);
        c._glint = new MeshInstance3D
        {
            Name = "Glint",
            Mesh = new TorusMesh { InnerRadius = 0.38f, OuterRadius = 0.44f, Rings = 20, RingSegments = 4 },
            Visible = false,
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.92f, 0.6f, 0.6f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha }
        };
        c._glint.Position = c._blade.Position + Vector3.Up * 0.01f; c.AddChild(c._glint);
        return c;
    }

    public void SetHighlight(bool on)
    {
        if (_glint != null) _glint.Visible = on && !BladeTaken;
        Remiris.World.InteractableOutline.Set(this, on && !BladeTaken);
    }
    public bool InReach(Vector3 feet) => !BladeTaken && new Vector3(feet.X - BladePos.X, 0, feet.Z - BladePos.Z).Length() <= StealthTuning.BladePickupRadius && Mathf.Abs(feet.Y - BladePos.Y) < 1.2f;
    public void Take() { BladeTaken = true; if (_blade != null) _blade.Visible = false; SetHighlight(false); }
}
