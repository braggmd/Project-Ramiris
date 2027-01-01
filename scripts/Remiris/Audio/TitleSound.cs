using Godot;

namespace Remiris.Audio;

/// <summary>Sound pass 12/10: the title screen was silent. Now the live dusk scene has its air (amb_title: wind, far
/// bells, crickets) and the title theme plays quietly under the menu (drone, soft orchestra and the line in the title's
/// major key), fading in over <see cref="FadeIn"/> s. Narration stays text only (Oriid 12/04): no voice here.
/// Off in the test runners (SoundManager.AutoOn). PROTOTYPE.</summary>
public partial class TitleSound : Node
{
    public const float FadeIn = 2.5f, BedDb = -6f, MusicDb = -9f;
    public static readonly string[] Stems = { "drone", "orchestra_soft", "line" };
    float _t;
    AudioStreamPlayer _bed;
    readonly System.Collections.Generic.List<AudioStreamPlayer> _music = new();
    public float Level => Mathf.Clamp(_t / FadeIn, 0f, 1f);

    public static TitleSound Attach(Node owner)
    {
        if (!SoundManager.AutoOn || owner == null) return null;
        var t = new TitleSound { Name = "TitleSound", ProcessMode = ProcessModeEnum.Always };
        owner.AddChild(t);
        return t;
    }

    public override void _Ready()
    {
        Remiris.Core.GameOptions.EnsureBuses();
        string amb = AudioServer.GetBusIndex("Ambience") >= 0 ? "Ambience" : "Master", mus = AudioServer.GetBusIndex("Music") >= 0 ? "Music" : "Master";
        _bed = new AudioStreamPlayer { Name = "Bed", Bus = amb, Stream = LoopSynth.Bed(SceneSound.BedFor("title", false)), VolumeDb = -80f };
        AddChild(_bed); _bed.Play();
        string theme = SceneSound.ThemeFor("title");
        foreach (var s in Stems)
        {
            var a = new AudioStreamPlayer { Name = s, Bus = mus, Stream = LoopSynth.Stem(theme, s, Remiris.Systems.MusicRules.BeatSeconds, Remiris.Systems.MusicRules.BeatsPerBar), VolumeDb = -80f };
            AddChild(a); a.Play(); _music.Add(a);
        }
    }

    public override void _Process(double delta)
    {
        _t += (float)delta;
        float k = Level;
        if (k <= 0.001f) return;
        Remiris.Core.EngineCalls.Volume(_bed, Mathf.LinearToDb(k) + BedDb);
        foreach (var a in _music) Remiris.Core.EngineCalls.Volume(a, Mathf.LinearToDb(k) + MusicDb);
    }
}
