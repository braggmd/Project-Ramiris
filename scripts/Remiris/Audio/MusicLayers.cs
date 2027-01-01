using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Audio;

/// <summary>v9 audio runtime (12/04, weather thread): the layered score. It replaced the first three-mood music
/// director (removed in the v10 clean-up).
///  * Every stem of the region's theme (music.json themes, story thread's cue sheet v2) plays in sync the whole time,
///    four bars looping; the layers only move volumes, and changes land on the beat.
///  * The step (MusicRules 0-6) comes from what the game reads (MusicRules.Target) and, when the AI thread's encounter
///    director is wired (<see cref="Tension"/>, <see cref="Breather"/>), from its tension: Build lifts calm to tense,
///    Fight is combat, Peak is the big fight; a breather lets the music fall back to the region's calm.
///  * Combat extras (cue sheet v2): pressure while a foe's posture is over 60% (off under 40%); a posture break cuts to
///    the drone for one beat, then the 'open' stem; a finisher slams on the next downbeat; a boss phase swells choir
///    and motif for four bars; danger and heartbeat at low health; 'last' when one foe is left of a big fight; a
///    berserk squad (<see cref="Berserk"/>) doubles the percussion.
///  * MusicRules' smoother and silence clock still decide how fast it falls and when calm music rests.
/// Stems are LoopSynth placeholders until res://audio/music/&lt;theme&gt;_&lt;stem&gt; files exist. PROTOTYPE.</summary>
public partial class MusicLayers : Node
{
    public static bool AutoOn = true;
    public static MusicLayers Current { get; private set; }

    // ------------------------------------------------------------------ hooks (glue files set these)
    /// <summary>The AI director's tension 0..1, or null when there is no director.</summary>
    public static Func<float?> Tension = () => null;
    /// <summary>The AI director is in a breather (its Breather or Relax phase).</summary>
    public static Func<bool> Breather = () => false;
    /// <summary>A squad has gone berserk (its Warden died and the Hulks rage).</summary>
    public static Func<bool> Berserk = () => false;
    /// <summary>A story scene owns the music.</summary>
    public Func<bool> Held = () => false;
    /// <summary>The game says a fight is on (campaign Fighting); the foes nearby are read as well.</summary>
    public Func<bool> Fighting = () => false;

    public PlayerController Player;
    public string Theme { get; private set; } = "";
    public int Step { get; private set; }
    public int Target { get; private set; }
    public string Why { get; private set; } = "";
    public bool Pressure { get; private set; }
    public bool Berserking { get; private set; }
    public int Beats { get; private set; }
    public string LastEvent { get; private set; } = "";
    public readonly List<string> Events = new();
    public readonly Dictionary<string, float> Level = new();
    public readonly Dictionary<string, float> Want = new();

    readonly Dictionary<string, AudioStreamPlayer> _p = new();
    AudioStreamPlayer _slam, _doubled;
    readonly MusicRules.Smoother _smooth = new();
    readonly MusicRules.SilenceClock _silence = new();
    float _beatT, _cutT, _openT, _bossT, _hitsT = 99f;
    bool _slamDue, _plays = true;
    int _mostFoes;
    static readonly Queue<string> _cues = new();

    public static MusicLayers Attach(Node root, PlayerController p, Func<bool> fighting = null, Func<bool> held = null)
    {
        if (Current != null && IsInstanceValid(Current)) { Current.Player = p; return Current; }
        var m = new MusicLayers { Name = "MusicLayers", Player = p, ProcessMode = ProcessModeEnum.Always };
        if (fighting != null) m.Fighting = fighting;
        if (held != null) m.Held = held;
        root.AddChild(m);
        return m;
    }

    /// <summary>Gameplay calls this for an event the layers answer: "finisher", "boss_phase", "posture_break".</summary>
    public static void Cue(string ev) { if (Current != null) _cues.Enqueue(ev); }

    public override void _EnterTree() { Current = this; AudioHooks.Played += OnPlayed; }
    public override void _ExitTree() { if (Current == this) Current = null; AudioHooks.Played -= OnPlayed; _cues.Clear(); }

    void OnPlayed(string id)
    {
        if (id == "posture_break" || id == "boss_phase") _cues.Enqueue(id);
        if (SoundManager.ClassOf(id) == "hits") _hitsT = 0f;
    }

    public override void _Ready()
    {
        Remiris.Core.GameOptions.EnsureBuses();
        string bus = AudioServer.GetBusIndex("Music") >= 0 ? "Music" : "Master";
        foreach (var s in LoopSynth.Stems) { var a = new AudioStreamPlayer { Name = s, Bus = bus, VolumeDb = -80f }; AddChild(a); _p[s] = a; Level[s] = 0f; }
        _doubled = new AudioStreamPlayer { Name = "percussion_x2", Bus = bus, VolumeDb = -80f, PitchScale = 2f }; AddChild(_doubled);
        _slam = new AudioStreamPlayer { Name = "Slam", Bus = bus, Stream = SlamStream() }; AddChild(_slam);
        SetTheme(MusicRules.Theme("lucendra"));
    }

    // ------------------------------------------------------------------ pure rules

    /// <summary>The step with the AI director's tension folded in. No tension (null): the game's own read stands.
    /// Build (above <see cref="Constants.MusicTensionBuild"/>) lifts calm to tense; a fight follows the tension
    /// (Peak = the big fight); a breather drops a non-fight back to the region's calm.</summary>
    public static int StepFor(int read, float? tension, bool breather, bool fighting)
    {
        if (read == 0) return 0;   // a scene, a death, a quiet labyrinth: the rule wins
        if (tension is not float t) return read;
        if (fighting || read >= 5) return t >= Constants.MusicTensionPeak ? 6 : Math.Max(read, 5);
        if (breather) return Math.Min(read, 2);
        if (t >= Constants.MusicTensionFight) return Math.Max(read, 4);
        if (t >= Constants.MusicTensionBuild) return Math.Max(read, 3);
        return read;
    }

    /// <summary>Pressure hysteresis: on over 60% posture, off under 40%.</summary>
    public static bool PressureNext(bool on, float posture) =>
        on ? posture >= Constants.MusicPressureOff : posture >= Constants.MusicPressureOn;

    /// <summary>Stem targets (0..1) for a step and the combat extras.</summary>
    public static Dictionary<string, float> Mix(int step, bool pressure, bool open, bool cut, bool boss, float health, bool last, Dictionary<string, float> into = null)
    {
        var o = into ?? new Dictionary<string, float>();
        foreach (var s in LoopSynth.Stems) o[s] = 0f;
        var st = MusicRules.Steps.FirstOrDefault(x => x.N == step);
        if (st != null) foreach (var s in st.Stems) if (o.ContainsKey(s)) o[s] = 1f;
        if (step >= 4)
        {
            if (pressure) o["pressure"] = 1f;
            if (open) { o["open"] = 1f; o["brass"] = Math.Min(o["brass"], 0.4f); }
            if (health < Constants.MusicLowHealth) o["danger"] = 0.8f;
            if (health < Constants.MusicHeartbeatHealth) o["heartbeat"] = 1f;
            if (last) o["last"] = 1f;
        }
        if (boss) { o["choir"] = 1f; o["motif"] = 1f; }
        if (cut) foreach (var k in LoopSynth.Stems) o[k] = k == "drone" ? 1f : 0f;
        return o;
    }

    // ------------------------------------------------------------------ runtime

    public override void _Process(double delta) { long fc = Remiris.Playtest.FrameCost.Begin(); Timed_Process(delta); Remiris.Playtest.FrameCost.End(Remiris.Playtest.FrameCost.Audio, fc); }   // v9 perf pass: per-system meter
    void Timed_Process(double delta) => Tick((float)delta);

    void SetTheme(string theme)
    {
        if (theme == Theme) return;
        Theme = theme;
        float beat = MusicRules.BeatSeconds; int bpb = MusicRules.BeatsPerBar;
        foreach (var (s, a) in _p) { a.Stop(); a.Stream = LoopSynth.Stem(theme, s, beat, bpb); }
        _doubled.Stop(); _doubled.Stream = _p["percussion"].Stream;
        foreach (var a in _p.Values) a.Play();
        _doubled.Play();
        _beatT = 0f;
    }

    Vector3 ListenerAt() => Player != null && IsInstanceValid(Player) && Player.IsInsideTree() ? Player.GlobalPosition : Vector3.Zero;

    public void Tick(float d)
    {
        // theme: the region's (the city's theme in Lucendra)
        var sm = SoundManager.Current;
        string region = sm?.Region ?? "city";
        string lab = Player != null && IsInstanceValid(Player) && Player.IsInsideTree() ? Remiris.Levels.Blockout.LabyrinthNear(ListenerAt()) : "";   // inside a labyrinth: its motif (RAM-39, 12/09)
        string sceneTheme = SceneSound.ThemeFor(region);   // sound pass 12/10: the first two hours' scenes
        string theme = sceneTheme != "" ? sceneTheme : lab != "" ? MusicRules.Theme(lab) : region is "city" or "" ? MusicRules.Theme("lucendra") : region == "labyrinth" ? Theme : MusicRules.Theme(region);
        if (theme != Theme) { SetTheme(theme); _silence.Arrived(); }

        // read the game
        _hitsT += d;
        // v9 perf pass: the game is read ten times a second (a scan of the foes); the beat, cues and fades run every frame
        _readT -= d;
        if (_readT <= 0f) { _readT = ReadEvery; _sense = Read(out _posture, out _foes, out _health); }
        var sense = _sense; float posture = _posture, health = _health; int foes = _foes;
        int read = MusicRules.Target(sense);
        bool fighting = sense.Fighting || sense.HitsRecent;
        float? tens = Tension();
        Target = StepFor(read, tens, Breather(), fighting);
        int floor = SceneSound.FloorStep(region);
        if (floor > 0 && !Held()) Target = Math.Max(Target, floor);
        _tension = tens;
        bool held = Held();
        int stepWas = Step;
        Step = _smooth.Tick(d, Target, held);
        _plays = _silence.Plays(d, Step) || floor > 0;   // a scene with a floor never rests (the Festival's band)
        if (stepWas >= 5 && Step < 5) Note("fight_end");
        if (Step >= 5) _mostFoes = Math.Max(_mostFoes, foes); else if (Step <= 2) _mostFoes = 0;
        Pressure = PressureNext(Pressure, posture);
        if (Pressure && !_wasPressure) Note("posture_rising");
        _wasPressure = Pressure;
        Berserking = Step >= 5 && Berserk();

        // cues land on the beat
        _beatT += d;
        bool onBeat = false;
        while (_beatT >= MusicRules.BeatSeconds) { _beatT -= MusicRules.BeatSeconds; Beats++; onBeat = true; }
        while (_cues.Count > 0)
        {
            string ev = _cues.Dequeue();
            switch (ev)
            {
                case "posture_break": _cutT = MusicRules.BeatSeconds; _openT = Constants.MusicOpenSeconds; Note("posture_break"); break;
                case "finisher": _slamDue = true; Note("finisher"); break;
                case "boss_phase": _bossT = Constants.MusicBossSwellBars * MusicRules.BarSeconds; Note("boss_phase"); break;
            }
        }
        if (_slamDue && onBeat && Beats % MusicRules.BeatsPerBar == 0) { _slamDue = false; _slam.Play(); Slams++; }
        _cutT = Mathf.Max(0f, _cutT - d);
        if (_cutT <= 0f) _openT = Mathf.Max(0f, _openT - d);
        _bossT = Mathf.Max(0f, _bossT - d);

        bool last = Step >= 5 && _mostFoes >= 3 && foes == 1;
        var mix = Mix(Step, Pressure, _openT > 0f && _cutT <= 0f, _cutT > 0f, _bossT > 0f, health, last, _mix);
        foreach (var (s, a) in _p)
        {
            float want = held || !_plays ? 0f : mix[s];
            Want[s] = want;
            Level[s] = Mathf.MoveToward(Level[s], want, d / (_cutT > 0f ? 0.05f : Constants.MusicStemFade));
            Remiris.Core.EngineCalls.Volume(a, Level[s] <= 0.001f ? -80f : Mathf.LinearToDb(Level[s]) - 6f + SoundFeel.StingDip);   // sound feel 12/16: the layers dip under a stinger
        }
        float dbl = Berserking && !held ? 1f : 0f;
        Level["percussion_x2"] = Mathf.MoveToward(Level.GetValueOrDefault("percussion_x2"), dbl, d / Constants.MusicStemFade);
        Remiris.Core.EngineCalls.Volume(_doubled, Level["percussion_x2"] <= 0.001f ? -80f : Mathf.LinearToDb(Level["percussion_x2"]) - 8f + SoundFeel.StingDip);
    }

    bool _wasPressure;
    public const float ReadEvery = 0.1f;
    float _readT, _posture, _health = 1f;
    int _foes;
    MusicRules.Sense _sense;
    readonly Dictionary<string, float> _mix = new();
    public int Slams { get; private set; }
    /// <summary>Seconds to the next beat (stingers land on it).</summary>
    public float ToNextBeat => Mathf.Max(0f, MusicRules.BeatSeconds - _beatT);

    void Note(string ev) { LastEvent = ev; Events.Add(ev); if (Events.Count > 32) Events.RemoveAt(0); }

    /// <summary>What the game knows: foes on you or looking for you, hits in the last 4 s, a boss or Warden fight, the
    /// night outside the city, a warrant; plus the engaged foes' highest posture fraction and the player's health.</summary>
    MusicRules.Sense Read(out float posture, out int foes, out float health)
    {
        var s = new MusicRules.Sense();
        posture = 0f; foes = 0; health = 1f;
        var at = Player != null && IsInstanceValid(Player) && Player.IsInsideTree() ? Player.GlobalPosition : Vector3.Zero;
        if (Player?.Health != null && Player.Health.MaxHealth > 0f) health = Player.Health.Current / Player.Health.MaxHealth;
        bool big = false;
        if (IsInsideTree())
            foreach (var n in GetTree().GetNodesInGroup("enemy"))
            {
                if (n is not EnemyAI e || !IsInstanceValid(e) || e.Health == null || e.Health.IsDead) continue;
                if (e.GlobalPosition.DistanceTo(at) > Constants.MusicHearRange) continue;
                if (e.State is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Windup or AiState.Strike or AiState.Recover)
                {
                    s.FoeHuntingNear = true; foes++;
                    if (e.State is AiState.Windup or AiState.Strike or AiState.Circle or AiState.Recover) s.Fighting = true;
                    if (e.Kind is EnemyAI.ThrallKind.Warden or EnemyAI.ThrallKind.Hulk) big = true;
                    if (e.PostureMax > 0f) posture = Mathf.Max(posture, e.Posture / e.PostureMax);
                }
                else if (e.State is AiState.Suspicious or AiState.Search) s.Suspicious = true;
            }
        if (Fighting()) s.Fighting = true;
        s.HitsRecent = _hitsT < 4f;
        s.BigFight = s.Fighting && (big || foes >= 5);
        s.Wanted = StreetDirector.Wanted ? 1 : 0;
        var region = SoundManager.Current?.Region ?? "city";
        s.InTown = region is "city" or "old_castle" || SceneSound.IsTown(region);
        s.Night = CityClock.Part == DayPart.Night;
        s.InLabyrinth = region == "labyrinth" || SceneSound.IsLabyrinth(region);
        s.TrialOrBoss = s.InLabyrinth && s.BigFight;
        s.SceneHeld = Held();
        Why = s.Fighting ? "a fight" : s.FoeHuntingNear ? "a foe on you" : s.Suspicious ? "a foe looking" : s.InTown ? "town" : "quiet";
        return s;
    }

    /// <summary>The finisher's downbeat slam: a low hit with a brass stab (placeholder).</summary>
    static AudioStreamWav SlamStream()
    {
        int n = (int)(1.2f * LoopSynth.Rate);
        var o = new float[n]; var rng = new Random(77); double ph = 0, ph2 = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)LoopSynth.Rate, f = Mathf.Lerp(110f, 38f, Mathf.Min(1f, t * 6f));
            ph += f / LoopSynth.Rate; ph2 += 146.8f / LoopSynth.Rate;
            float boom = Mathf.Sin((float)(ph - Math.Floor(ph)) * Mathf.Tau) * Mathf.Exp(-t * 4f);
            float stab = ((float)(ph2 - Math.Floor(ph2)) < 0.5f ? 0.5f : -0.5f) * Mathf.Exp(-t * 3f) * Mathf.Min(1f, t * 80f);
            float noise = (float)(rng.NextDouble() * 2 - 1) * Mathf.Exp(-t * 25f);
            o[i] = (boom * 0.8f + stab * 0.35f + noise * 0.4f) * 0.8f;
        }
        return LoopSynth.Wav(o);
    }

    float? _tension;
    public string OverlayText() =>
        $"music: step {Step} (target {Target}: {Why}{(_tension is float tn ? $" | tension {tn:0.00}" : "")}) theme {Theme}{(Pressure ? " pressure" : "")}{(Berserking ? " berserk" : "")} last {LastEvent}";
}
