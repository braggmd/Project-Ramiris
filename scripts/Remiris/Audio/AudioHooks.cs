using System;
using System.Collections.Generic;
using Godot;

namespace Remiris.Audio;

/// <summary>
/// Simple audio hook layer: AudioHooks.Play("id", position?) everywhere in gameplay. Streams are generated once from
/// AudioCatalog and cached; a small pool of 2D / 3D players plays them. PROTOTYPE placeholder tones.
/// </summary>
public partial class AudioHooks : Node
{
    public const int MixRate = 22050;
    static AudioHooks _inst;
    static readonly Dictionary<string, AudioStreamWav> _cache = new();
    public static readonly Dictionary<string, int> PlayCount = new();
    public static string LastId { get; private set; } = "";
    public static int Missing { get; private set; }
    public static int TotalPlays { get; private set; }
    public static event Action<string> Played;
    /// <summary>12/04: a sound with where it played (null: not positional), for the sound captions.</summary>
    public static event Action<string, Vector3?> PlayedAt;

    readonly List<AudioStreamPlayer> _p2 = new();
    readonly List<AudioStreamPlayer3D> _p3 = new();
    AudioStreamPlayer _music;

    /// <summary>Sound pass 12/10: a stinger on the Music bus (one at a time: a new one replaces the last).</summary>
    public static bool PlayMusic(AudioStream s, float db)
    {
        if (s == null || !IsInstanceValid(_inst) || !_inst.IsInsideTree() || _inst._music == null) return false;
        _inst._music.Bus = AudioServer.GetBusIndex("Music") >= 0 ? "Music" : "Master";
        _inst._music.Stream = s; _inst._music.VolumeDb = db; _inst._music.Play();
        return true;
    }
    public static SceneTree Tree => IsInstanceValid(_inst) && _inst.IsInsideTree() ? _inst.GetTree() : null;
    int _n2, _n3;

    public static void Attach(SceneTree tree)
    {
        if (IsInstanceValid(_inst)) return;
        _inst = new AudioHooks { Name = "AudioHooks", ProcessMode = ProcessModeEnum.Always };
        tree.Root.CallDeferred(Node.MethodName.AddChild, _inst);
    }

    public override void _Ready()
    {
        Remiris.Core.GameOptions.EnsureBuses();
        for (int i = 0; i < 12; i++) { var a = new AudioStreamPlayer(); AddChild(a); _p2.Add(a); }   // sound pass 12/10: 12, footsteps share the pool
        _music = new AudioStreamPlayer { Name = "Sting" }; AddChild(_music);
        for (int i = 0; i < 8; i++) { var a = new AudioStreamPlayer3D { UnitSize = 6f, MaxDistance = 60f }; AddChild(a); _p3.Add(a); }
    }

    public static int Count(string id) => PlayCount.TryGetValue(id, out var n) ? n : 0;

    /// <summary>Silent placeholder. Counts the event and plays nothing, so a missing tone does not warn.</summary>
    public static void Placeholder(string id)
    {
        PlayCount[id] = Count(id) + 1;
        LastId = id;
        TotalPlays++;
        Played?.Invoke(id);
    }

    /// <summary>Tests: the volume (dB) of the last sound played.</summary>
    public static float LastVolumeDb { get; private set; }
    public static void Play(string id, Vector3? at = null) => Play(id, at, 1f, 0f);

    /// <summary>Sound pass 12/10: with a pitch (footstep variety) and a volume offset in dB (a stealthy step is softer).</summary>
    public static void Play(string id, Vector3? at, float pitch, float extraDb)
    {
        if (!AudioCatalog.Tones.TryGetValue(id, out var spec)) { Missing++; GD.PushWarning($"AudioHooks: no catalog entry '{id}'"); return; }
        PlayCount[id] = Count(id) + 1; LastId = id; TotalPlays++; LastBus = BusFor(spec);
        Played?.Invoke(id);
        PlayedAt?.Invoke(id, at);
        if (!IsInstanceValid(_inst) || !_inst.IsInsideTree()) return;
        var stream = StreamAny(id);
        float vol = spec.VolumeDb + extraDb;
        if (System.Array.IndexOf(Remiris.Core.CombatAssists.TellSoundIds, id) >= 0)
        {   // Tell sounds (combat options): the warning tones have their own volume, apart from the rest of the effects
            if (Remiris.Core.CombatAssists.TellSounds <= 0.001f) return;
            vol += Mathf.LinearToDb(Remiris.Core.CombatAssists.TellSounds);
        }
        LastVolumeDb = vol;
        if (spec.Positional && at.HasValue)
        {
            var pl = _inst._p3[_inst._n3++ % _inst._p3.Count];
            pl.Stream = stream; pl.VolumeDb = vol; pl.PitchScale = pitch; pl.Bus = BusFor(spec); pl.GlobalPosition = at.Value; pl.Play();
        }
        else
        {
            var pl = _inst._p2[_inst._n2++ % _inst._p2.Count];
            pl.Stream = stream; pl.VolumeDb = vol; pl.PitchScale = pitch; pl.Bus = BusFor(spec); pl.Play();
        }
    }

    /// <summary>v5.6: route to the Settings volume bus (Music / Effects / Ambience) when it exists, else Master.</summary>
    public static string BusFor(ToneSpec spec) => AudioServer.GetBusIndex(spec.Bus) >= 0 ? spec.Bus : "Master";
    public static string LastBus { get; private set; } = "";

    public const string SfxFolder = "res://audio/sfx/";
    /// <summary>Off: every sound is the generated tone (tests that measure the tone switch it off).</summary>
    public static bool UseFiles = true;
    public static void ClearCache() { _cache.Clear(); _any.Clear(); }
    static readonly Dictionary<string, AudioStream> _any = new();

    /// <summary>Sound pass 12/10: what Play sends out. A compressed file (res://audio/sfx/&lt;id&gt;.ogg, the repo's
    /// rule for new audio) wins, then the .wav pack, then the generated tone.</summary>
    public static AudioStream StreamAny(string id)
    {
        if (_any.TryGetValue(id, out var a)) return a;
        string ogg = SfxFolder + id + ".ogg";
        a = UseFiles && ResourceLoader.Exists(ogg) ? ResourceLoader.Load<AudioStream>(ogg) : null;
        a ??= Stream(id);
        _any[id] = a;
        return a;
    }
    public static bool HasFile(string id) => ResourceLoader.Exists(SfxFolder + id + ".ogg") || ResourceLoader.Exists(SfxFolder + id + ".wav");
    public static AudioStreamWav Stream(string id)
    {
        if (_cache.TryGetValue(id, out var s)) return s;
        // v9: the placeholder pack (res://audio/sfx/<id>.wav, story thread 171f370); the generated tone stays the fallback
        string path = SfxFolder + id + ".wav";
        s = UseFiles && ResourceLoader.Exists(path) ? ResourceLoader.Load<AudioStreamWav>(path) : null;
        s ??= Generate(AudioCatalog.Tones[id], id.GetHashCode());
        _cache[id] = s;
        return s;
    }

    /// <summary>16-bit mono PCM: oscillator with linear pitch sweep, optional noise mix, attack + exponential decay.</summary>
    public static AudioStreamWav Generate(ToneSpec t, int seed = 1)
    {
        int n = Mathf.Max(1, (int)(t.Duration * MixRate));
        var data = new byte[n * 2];
        var rng = new Random(seed);
        double phase = 0;
        for (int i = 0; i < n; i++)
        {
            float time = i / (float)MixRate, k = i / (float)n;
            float f = Mathf.Lerp(t.FreqStart, t.FreqEnd, k);
            phase += f / MixRate;
            float ph = (float)(phase - Math.Floor(phase));
            float osc = t.Wave switch
            {
                Wave.Sine => Mathf.Sin(ph * Mathf.Tau),
                Wave.Square => ph < 0.5f ? 0.6f : -0.6f,
                Wave.Saw => (ph * 2f - 1f) * 0.7f,
                _ => (float)(rng.NextDouble() * 2 - 1),
            };
            if (t.NoiseMix > 0f && t.Wave != Wave.Noise) osc = Mathf.Lerp(osc, (float)(rng.NextDouble() * 2 - 1), t.NoiseMix);
            float env = (t.Attack > 0f ? Mathf.Min(1f, time / t.Attack) : 1f) * Mathf.Exp(-t.Decay * time) * (1f - k * k * 0.2f);
            short v = (short)Mathf.Clamp(osc * env * 0.8f * short.MaxValue, short.MinValue, short.MaxValue);
            data[i * 2] = (byte)(v & 0xFF); data[i * 2 + 1] = (byte)((v >> 8) & 0xFF);
        }
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = MixRate, Stereo = false, Data = data };
    }
}
