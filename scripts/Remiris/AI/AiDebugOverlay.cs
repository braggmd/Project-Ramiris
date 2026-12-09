using Godot;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>F5 overlay. F2 &gt; AI owns the same toggle. Cones and brain labels stay off until asked.
/// v9 AI r11d (v10 alpha): developer only. F5 does nothing in a player's game (Remiris.Core.DevFlag: launch with
/// -- --dev). Shows the director's phase and tension, each player's attack turns, and the stealth alarm level.</summary>
public partial class AiDebugOverlay : CanvasLayer
{
    public static AiDebugOverlay Live { get; private set; }
    Label _label;

    public static bool IsShown => Live != null && GodotObject.IsInstanceValid(Live) && Live.Visible;
    public static string Shown => IsShown ? Live._label?.Text ?? "" : "";

    public static void Toggle()
    {
        if (!Remiris.Core.DevFlag.On) return;   // a player never sees it
        Ensure();
        Live.Visible = !Live.Visible;
    }

    public static void SetShown(bool on)
    {
        Ensure();
        Live.Visible = on;
    }

    static void Ensure()
    {
        if (Live != null && GodotObject.IsInstanceValid(Live)) return;
        Live = new AiDebugOverlay { Name = "AiDebugOverlay" };
        var tree = Engine.GetMainLoop() as SceneTree;
        tree?.Root.AddChild(Live);
    }

    public override void _Ready()
    {
        Layer = 80;
        _label = new Label
        {
            Text = "AI debug",
            Position = new Vector2(24f, 72f),
        };
        _label.AddThemeFontSizeOverride("font_size", 18);
        _label.AddThemeColorOverride("font_color", new Color(0.95f, 0.92f, 0.8f));
        AddChild(_label);
    }

    public override void _Process(double _)
    {
        if (_label == null) return;
        var sb = new System.Text.StringBuilder();
        sb.Append("AI debug\n");
        sb.Append($"agents {AiRegistry.All.Count}\nclaims {AiClaims.Open.Count}\nsquads {AiSquads.All.Count}");
        sb.Append($"\nfield squads {Squads.All.Count} routs {Squads.Routs} escaped {Squads.Escaped}\n{PacingDirector.Fight.Readout}");   // v9 AI director
        AppendTurns(sb);
        Node focus = null;
        if (DebugSettings.AiFocusId != 0)
        {
            var tree = GetTree();
            if (tree != null)
                foreach (var n in tree.GetNodesInGroup("enemy"))
                    if (n is Node node && (ulong)node.GetInstanceId() == DebugSettings.AiFocusId) { focus = node; break; }
            if (focus == null)
                foreach (var n in tree.GetNodesInGroup("yard"))
                    if (n is Node node && (ulong)node.GetInstanceId() == DebugSettings.AiFocusId) { focus = node; break; }
        }
        if (focus is EnemyAI e)
        {
            sb.Append($"\nSELECTED {e.Def.Name}");
            sb.Append($"\nstate {e.State}");
            sb.Append($"\nband {LiveBrain.TagOf(e)}");
            sb.Append($"\norder {LiveBrain.OrderOf(e)}");
            sb.Append("\n").Append(Morale.Of(e).Readout);
            var sq = Squads.Of(e);
            sb.Append($"\nside {Factions.Of(e)} squad {(sq == null ? "none" : sq.Id + (sq.Leader == e ? " (leads)" : ""))} slot {Squads.SlotOf(e)?.ToString("0.0") ?? "-"}{(Squads.IsFeral(e) ? " FERAL" : "")}{(Squads.IsRouted(e) ? " ROUTED" : "")}");
        }
        else if (focus != null)
            sb.Append($"\nSELECTED {focus.Name}");
        if (DebugSettings.AiAllCompact)
        {
            sb.Append("\nALL");
            int shown = 0;
            foreach (var n in GetTree().GetNodesInGroup("enemy"))
            {
                if (n is not EnemyAI other || shown >= 8) continue;
                sb.Append($"\n{other.Def.Name} {LiveBrain.TagOf(other)}");
                shown++;
            }
        }
        var log = AiDecisionLog.Newest;
        if (log != "") sb.Append("\nlog ").Append(log);
        _label.Text = sb.ToString();
    }

    /// <summary>r11d: per player, the attack turns in use against the budget (the director's Peak or Breather moves the
    /// budget), the foes on them, and the stealth level where they stand.</summary>
    void AppendTurns(System.Text.StringBuilder sb)
    {
        var tree = GetTree();
        if (tree == null) return;
        foreach (var a in Remiris.Coop.PlayableRoster.All)
        {
            if (a?.Body is not Node3D body || !IsInstanceValid(body)) continue;
            int on = 0;
            foreach (var n in tree.GetNodesInGroup("enemy"))
                if (n is EnemyAI e && IsInstanceValid(e) && e.State != AiState.Dead && e.Target?.Body == body) on++;
            sb.Append($"\n{body.Name}: turns {AttackTickets.InUse(tree, body, null):0.0}/{AttackTickets.Budget(body):0.0} foes {on} {StealthWorld.Readout(body.GlobalPosition)}");
        }
    }
}
