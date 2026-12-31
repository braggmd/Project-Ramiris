using System.Linq;
using Godot;
using Remiris.Shared;

namespace Remiris.World;

/// <summary>v9 world chemistry: the autoload ("Elements" in project.godot). Steps the element world every physics
/// frame, owns the view, clears the ground when the scene changes, and listens to every power caster that enters the
/// tree, so each cast that lands also lands on the world (no edit to the casters).</summary>
public partial class ElementWorldNode : Node
{
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Pausable;
        AddChild(new ElementView { Name = "ElementView" });
        AddChild(new Remiris.Vfx.VfxDirector { Name = "Vfx" });
        AddChild(new Remiris.Field.WorldFlair { Name = "WorldFlair" });   // 12/13 flair: the moments the world changes under a power
        AddChild(new ElementAudio { Name = "ElementAudio" });
        AddChild(new ElementProgress { Name = "ElementProgress" });
        AddChild(new ElementHints { Name = "ElementHints" });   // first-time hints for the world rules (OPTION 12/04)
        GetTree().NodeAdded += OnNodeAdded;
        ElementLedger.Hook();
        ElementStealth.Install();
        ElementPalette.Hook();      // the ground redraws when the colour filter changes   // smoke veils, dark pools, fire light and Thrum lures feed the stealth layer (OPTION 12/04)
        ElementWorld.Reset();
    }

    void OnNodeAdded(Node n)
    {
        if (n is Remiris.Field.PolarityCaster caster) Bind(caster);
        // a new scene loaded from a file at the root: clear the ground before its children paint theirs
        else if (n.GetParent() == GetTree().Root && !string.IsNullOrEmpty(n.SceneFilePath) && n != this) ElementWorld.Reset();
    }

    /// <summary>Strength from the cast's charge: a tap is about 0.6, a full charge 1.5.</summary>
    public static float StrengthOf(float charge) => 0.6f + 0.9f * Mathf.Clamp(charge, 0f, 1f);

    public static void Bind(Remiris.Field.PolarityCaster caster)
    {
        caster.HearCasts(caster, (pol, charge, end, normal, hit) =>
        {
            if (!hit || !GodotObject.IsInstanceValid(caster)) return;
            Vector3 from = end;
            for (Node at = caster.GetParent(); at != null; at = at.GetParent())
                if (at is Node3D n3) { from = n3.GlobalPosition; break; }
            var dir = end - from;
            ElementWorld.ApplyElementAt(end + normal * 0.1f, pol, StrengthOf(charge), -1f, caster.GetParent(), dir.LengthSquared() > 0.01f ? dir.Normalized() : Vector3.Zero);
        });
    }

    public override void _PhysicsProcess(double delta) { long fc = Remiris.Playtest.FrameCost.Begin(); Timed_PhysicsProcess(delta); Remiris.Playtest.FrameCost.End(Remiris.Playtest.FrameCost.Elements, fc); }   // v9 perf pass: per-system meter
    void Timed_PhysicsProcess(double delta)
    {
        if (ElementWorld.AutoStep) ElementWorld.Step((float)delta);
    }
}

/// <summary>Paints the ground under it with a surface when it enters the tree, and draws a plain plate for it.
/// Size is metres on X and Z; the node's Y is the surface height. Water draws a translucent sheet.</summary>
public partial class ElementSurface : Node3D
{
    [Export] public Surface Kind = Surface.Grass;
    [Export] public Vector2 Size = new(4f, 4f);
    [Export] public bool Outdoors = true;
    [Export] public bool Draw = true;
    public static readonly System.Collections.Generic.List<ElementSurface> All = new();
    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);
    public void Repaint() => ElementWorld.Paint(GlobalPosition, Size, Kind, Outdoors);

    public override void _Ready()
    {
        Repaint();
        if (!Draw) return;
        var col = Kind switch
        {
            Surface.Grass => new Color(0.3f, 0.46f, 0.2f),
            Surface.Brush => new Color(0.6f, 0.5f, 0.28f),
            Surface.Planks => new Color(0.5f, 0.34f, 0.2f),
            Surface.Cloth => new Color(0.7f, 0.25f, 0.2f),
            Surface.Stone => new Color(0.5f, 0.48f, 0.45f),
            Surface.Ancient => new Color(0.85f, 0.82f, 0.72f),
            Surface.Metal => new Color(0.42f, 0.44f, 0.48f),
            Surface.Water => new Color(0.2f, 0.42f, 0.6f, 0.72f),
            Surface.Mud => new Color(0.32f, 0.24f, 0.17f),
            Surface.Snow => new Color(0.93f, 0.95f, 0.98f),
            Surface.Sludge => new Color(0.06f, 0.07f, 0.06f),
            _ => new Color(0.4f, 0.4f, 0.4f),
        };
        var m = new StandardMaterial3D { AlbedoColor = col, Roughness = Kind == Surface.Water ? 0.1f : 0.95f };
        if (col.A < 1f) m.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        AddChild(new MeshInstance3D { Name = "Plate", Mesh = new BoxMesh { Size = new Vector3(Size.X, 0.04f, Size.Y) }, Position = Vector3.Zero, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
}
