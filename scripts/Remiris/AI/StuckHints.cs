using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.AI;

/// <summary>
/// Stuck hints for the Festival run (offload §8.10). A stuck signal is N game overs, or M minutes, since the last checkpoint
/// (both F3 tunables, [GUESS] 3 and 4). The ladder (vault: world tell, companion line, journal sketch, direct hint):
///   Tier 1  the world tell: a soft light column over the goal, as soon as the player is stuck
///   Tier 2  the companion line: a voice nearby names the goal, StuckHintVoiceAfter seconds later (draft lines)
///   Tier 3  the journal sketch: the journal gains a scrawled arrow, StuckHintSketchAfter seconds after that
///   Tier 4  the direct hint (the goal's own label), only when Settings > Direct hints is on; Gentle (off) is the default.
/// The highest tier reached is stored as the story flag hint.stage.<goal>.<tier>.
/// </summary>
public partial class StuckHints : Node3D
{
    public PrologueDirector Director;
    public int FailsSinceCheckpoint { get; private set; }
    public float SecondsSinceCheckpoint { get; private set; }
    public bool Stuck { get; private set; }
    public bool BeaconShown => _beacon != null && _beacon.Visible;
    public string DirectHint { get; private set; } = "";
    /// <summary>0 = not stuck. 1 world tell, 2 companion line, 3 journal sketch, 4 direct hint.</summary>
    public int Tier { get; private set; }
    public float StuckSeconds { get; private set; }
    public string VoiceLine { get; private set; } = "";
    /// <summary>The journal reads this: the sketch line for the current goal, or "" before tier 3.</summary>
    public static string Sketch { get; private set; } = "";
    public const string FlagPrefix = "hint.stage.";
    string Ctx => Director == null || string.IsNullOrEmpty(Director.GoalName) ? "goal" : Director.GoalName.ToLowerInvariant().Replace(' ', '_');
    void Reach(int tier) { if (tier <= Tier) return; Tier = tier; StoryFlags.Set($"{FlagPrefix}{Ctx}.{tier}"); }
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

    public void Reset() { Tier = 0; StuckSeconds = 0f; VoiceLine = ""; Sketch = ""; FailsSinceCheckpoint = 0; SecondsSinceCheckpoint = 0f; Stuck = false; DirectHint = ""; _alpha = 0f; if (_beacon != null) _beacon.Visible = false; }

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
            if (DirectHint != "") { Director.Child?.Post(DirectHint); Reach(4); }
        }
        Stuck = stuck;
        if (stuck)
        {
            StuckSeconds += d;
            Reach(1);
            string goal = Director?.GoalLabel ?? "the way out";
            if (Tier < 2 && StuckSeconds >= Constants.StuckHintVoiceAfter)
            {
                var voices = Remiris.Story.StoryDraft.HintVoices;
                VoiceLine = voices[FailsSinceCheckpoint % voices.Length].Replace("{goal}", goal);
                Director?.Child?.Post(VoiceLine);
                Reach(2);
            }
            if (Tier < 3 && StuckSeconds >= Constants.StuckHintVoiceAfter + Constants.StuckHintSketchAfter)
            {
                Sketch = Remiris.Story.StoryDraft.HintSketch.Replace("{goal}", goal);
                Director?.Child?.Post("Your journal has a new scrawl (J)");
                Reach(3);
            }
        }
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
