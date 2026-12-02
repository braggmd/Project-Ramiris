using System;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Audio;

/// <summary>v9: first adaptive music hook (Oriid 12/02: follow what the player is doing, MGS2 as the baseline; systems
/// note vault Claude/systems/Audio_and_music_v1_OPTION.md). Three states for now: Calm, Caution, Combat. One stem per
/// state plays in sync the whole time; the director only moves their volumes, on the beat. Rising is quick, falling
/// waits about two bars per step so the music does not flicker. Stems are generated placeholder tones until real
/// music exists. Off by default: --music turns it on.</summary>
public partial class MusicDirector : Node
{
    public enum Mood { Calm, Caution, Combat }
    public static bool Enabled;
    public static MusicDirector Current { get; private set; }

    public Mood State { get; private set; } = Mood.Calm;
    /// <summary>What the game state asks for right now, before the hold and the beat.</summary>
    public Mood Wanted { get; private set; } = Mood.Calm;
    public string Why { get; private set; } = "quiet";
    public int Changes { get; private set; }
    public int Beats { get; private set; }
    /// <summary>A story scene or cutscene owns the music: every stem fades out and comes back on the beat after.</summary>
    public Func<bool> Held = () => false;
    public Func<bool> Fighting = () => false;
    public readonly float[] Level = new float[3];

    readonly AudioStreamPlayer[] _stems = new AudioStreamPlayer[3];
    PlayerController _p;
    float _beatT, _dropT;
    Mood _pending;

    public static MusicDirector Attach(Node root, PlayerController p, Func<bool> fighting = null, Func<bool> held = null)
    {
        var m = new MusicDirector { Name = "MusicDirector", _p = p };
        if (fighting != null) m.Fighting = fighting;
        if (held != null) m.Held = held;
        root.AddChild(m);
        return m;
    }

    public override void _EnterTree() => Current = this;
    public override void _ExitTree() { if (Current == this) Current = null; }

    public override void _Ready()
    {
        // placeholder stems: a low drone, a thin ticking pulse, a driving drum-like pulse. All one bar long and looped.
        float bar = Constants.MusicBeatSeconds * 4f;
        var specs = new[]
        {
            new ToneSpec(Wave.Sine, 110, 110, bar, -20f, 0.4f, 0.1f, Note: "music stem: calm drone", Bus: "Music"),
            new ToneSpec(Wave.Saw, 220, 233, bar, -22f, 0.05f, 0.4f, NoiseMix: 0.1f, Note: "music stem: caution strings", Bus: "Music"),
            new ToneSpec(Wave.Square, 82, 82, bar, -18f, 0.01f, 0.6f, NoiseMix: 0.35f, Note: "music stem: combat drive", Bus: "Music"),
        };
        for (int i = 0; i < 3; i++)
        {
            var wav = AudioHooks.Generate(specs[i], 40 + i);
            wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            wav.LoopEnd = wav.Data.Length / 2;
            _stems[i] = new AudioStreamPlayer { Name = "Stem" + (Mood)i, Stream = wav, Bus = AudioHooks.BusFor(specs[i]), VolumeDb = -80f };
            AddChild(_stems[i]);
            _stems[i].Play();
        }
        Level[0] = 1f;
    }

    /// <summary>Reads the game: a fight or a foe attacking means Combat; a foe hunting or suspicious, or a warrant, means Caution.</summary>
    public Mood Read()
    {
        if (Fighting()) { Why = "a fight"; return Mood.Combat; }
        var at = _p != null && IsInstanceValid(_p) ? _p.GlobalPosition : Vector3.Zero;
        bool hunted = false, wary = false;
        foreach (var n in GetTree().GetNodesInGroup("enemy"))
        {
            if (n is not EnemyAI e || !IsInstanceValid(e) || e.Health == null || e.Health.IsDead) continue;
            if (e.GlobalPosition.DistanceTo(at) > Constants.MusicHearRange) continue;
            if (e.State is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Windup or AiState.Strike or AiState.Recover) hunted = true;
            else if (e.State is AiState.Suspicious or AiState.Search) wary = true;
        }
        if (hunted) { Why = "a foe is on you"; return Mood.Combat; }
        if (wary) { Why = "a foe is looking for you"; return Mood.Caution; }
        if (StreetDirector.Wanted) { Why = "you are wanted"; return Mood.Caution; }
        Why = "quiet";
        return Mood.Calm;
    }

    public override void _Process(double delta) => Step((float)delta);

    public void Step(float d)
    {
        Wanted = Read();
        if (Wanted > State) { _pending = Wanted; _dropT = 0f; }                 // rising: straight there on the next beat
        else if (Wanted < State)
        {   // falling: hold about two bars, then one step down
            _dropT += d;
            _pending = _dropT >= Constants.MusicDropHold ? State - 1 : State;
        }
        else { _pending = State; _dropT = 0f; }

        _beatT += d;
        while (_beatT >= Constants.MusicBeatSeconds)
        {
            _beatT -= Constants.MusicBeatSeconds; Beats++;
            if (_pending != State)
            {
                bool up = _pending > State;
                State = _pending; Changes++; _dropT = 0f;
                if (up && State == Mood.Combat) AudioHooks.Play("sting_chase");
            }
        }

        bool held = Held();
        for (int i = 0; i < 3; i++)
        {
            float want = !held && i == (int)State ? 1f : 0f;
            float rate = d / (want > Level[i] ? Constants.MusicFadeUp : Constants.MusicFadeDown);
            Level[i] = Mathf.MoveToward(Level[i], want, rate);
            if (_stems[i] != null) _stems[i].VolumeDb = Level[i] <= 0.001f ? -80f : Mathf.LinearToDb(Level[i]) - 6f;
        }
    }

    public string OverlayText() => $"music: {State} (wants {Wanted}: {Why}) levels {Level[0]:0.0}/{Level[1]:0.0}/{Level[2]:0.0}";
}
