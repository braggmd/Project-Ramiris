using Godot;

namespace Remiris.AI;

/// <summary>F3 overlay skeleton. F5 (AiDebugView) toggles it. It does not load a scene.</summary>
public partial class AiDebugOverlay : CanvasLayer
{
    public static AiDebugOverlay Live { get; private set; }
    Label _label;

    public static void Toggle()
    {
        if (Live == null)
        {
            Live = new AiDebugOverlay { Name = "AiDebugOverlay" };
            var tree = Engine.GetMainLoop() as SceneTree;
            tree?.Root.AddChild(Live);
        }
        else Live.Visible = !Live.Visible;
    }

    public override void _Ready()
    {
        Layer = 80;
        _label = new Label
        {
            Text = "AI debug\nregistry, tokens, claims, relations\n(skeleton)",
            Position = new Vector2(16f, 16f),
        };
        AddChild(_label);
    }

    public override void _Process(double _)
    {
        if (_label == null) return;
        _label.Text = $"AI debug\nagents {AiRegistry.All.Count}\nclaims {AiClaims.Open.Count}\nsquads {AiSquads.All.Count}";
    }
}
