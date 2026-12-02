using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.AI;

/// <summary>
/// Stuck hints for the Festival run (offload §8.10). A stuck signal is N game overs, or M minutes, since the last checkpoint
/// (both F3 tunables, [GUESS] 3 and 4). Tier 1, the world tell, is a soft light column over the goal. The companion line and
/// the journal sketch tiers need written lines and art, so they are open hooks (Tier stays at 1 until they exist). The direct
/// hint (the goal's own label) shows only when Settings > Direct hints is on; Gentle (off) is the default.
/// </summary>
public partial class StuckHints : Node3D
{
    public PrologueDirector Director;
    public int FailsSinceCheckpoint { get; private set; }
    public float SecondsSinceCheckpoint { get; private set; }
    public bool Stuck { get; private set; }
    public bool BeaconShown => _beacon != null && _beacon.Visible;
    public string DirectHint { get; private set; } = "";
    MeshInstance3D _beacon;
    StandardMaterial3D _mat;
    float _pulse, _alpha;

    public override void _Ready()
    {
        Name = "StuckHints";
        _mat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(1f, 0.88f, 0.55f, 0f),
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        _beacon = new MeshInstance3D
        {
            Name = "Beacon",
            Visible = false,
            MaterialOverride = _mat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Mesh = new CylinderMesh { TopRadius = 0.25f, BottomRadius = 0.9f, Height = Constants.StuckBeaconHeight, CapTop = false, CapBottom = false },
        };
        AddChild(_beacon);
        if (Director == null) return;
        Director.RunStarted += _ => Reset();
        Director.CheckpointSaved += _ => Reset();
        Director.GameOverShown += _ => FailsSinceCheckpoint++;
    }

    public void Reset() { FailsSinceCheckpoint = 0; SecondsSinceCheckpoint = 0f; Stuck = false; DirectHint = ""; _alpha = 0f; if (_beacon != null) _beacon.Visible = false; }

    /// <summary>Count a game over without a director (tests).</summary>
    public void NoteFail() => FailsSinceCheckpoint++;

    public override void _Process(double delta) => Step((float)delta);

    public void Step(float d)
    {
        bool running = Director == null || (Director.Active && !Director.Completed);
        if (!running) { if (_beacon.Visible) _beacon.Visible = false; return; }
        SecondsSinceCheckpoint += d;
        bool stuck = FailsSinceCheckpoint >= Mathf.RoundToInt(LiveTuning.Get("hints.fails", Constants.StuckHintFails))
                     || SecondsSinceCheckpoint >= LiveTuning.Get("hints.minutes", Constants.StuckHintMinutes) * 60f;
        if (stuck && !Stuck && Director != null)
        {
            DirectHint = GameOptions.DirectHints && !string.IsNullOrEmpty(Director.GoalLabel) ? $"Hint: make for {Director.GoalLabel}." : "";
            if (DirectHint != "") Director.Child?.Post(DirectHint);
        }
        Stuck = stuck;
        _beacon.Visible = stuck;
        if (!stuck) return;
        if (Director != null) _beacon.GlobalPosition = Director.GoalPos + Vector3.Up * (Constants.StuckBeaconHeight * 0.5f);
        _pulse += d;
        _alpha = Mathf.Min(0.28f, _alpha + d * 0.2f);   // fades in, then breathes
        var c = _mat.AlbedoColor;
        c.A = _alpha * (0.8f + 0.2f * Mathf.Sin(_pulse * 2f));
        _mat.AlbedoColor = c;
    }
}
