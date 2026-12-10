using System;

namespace Remiris.Audio;

/// <summary>Sound pass 12/10: what the first two hours sound like, scene by scene. The campaign says which scene the
/// player is in (<see cref="Scene"/>); the sound bed (SoundManager) and the layered score (MusicLayers) follow it before
/// any map region. Scenes and what they carry (placeholders until real files land in res://audio/amb and audio/music):
///  * title: dusk wind, far bells and crickets; the title theme (major, slow), quiet. No narrator voice (Oriid 12/04).
///  * festival: the crowd, chimes and bells; the festival theme (major, dance-like) always on, never resting.
///  * festival_attack (from the speech in the crawl gap): fire, far screams and wind; the same theme gone minor, held
///    at least at tense so the escape never falls silent.
///  * lockdown: an empty city, wind and shutters (night: crickets, owls); a sparse minor theme.
///  * shelter (the slice rooms, shelter to Observatory): a hearth, a low murmur; the warm shelter theme.
///  * lab_pyre / lab_hoarfrost: the labyrinth's own bed; its own motif (motif_pyre, motif_hoarfrost). The labyrinth
///    silence rule stands: music only in a Trial or the Keeper fight.
/// Anything else ("" or an unknown scene) leaves the map regions in charge. PROTOTYPE.</summary>
public static class SceneSound
{
    /// <summary>The campaign sets this; "" = no scene (the map decides).</summary>
    public static Func<string> Scene = () => "";

    public static readonly string[] All = { "title", "festival", "festival_attack", "lockdown", "shelter", "lab_pyre", "lab_hoarfrost" };

    public static bool Known(string scene) => Array.IndexOf(All, scene) >= 0;

    /// <summary>The scene's bed id (lockdown has a day and a night bed), or "" for no scene.</summary>
    public static string BedFor(string scene, bool night) => scene switch
    {
        "lockdown" => night ? "amb_lockdown_night" : "amb_lockdown_day",
        _ when Known(scene) => "amb_" + scene,
        _ => "",
    };

    /// <summary>The scene's music theme (a LoopSynth style), or "" for no scene.</summary>
    public static string ThemeFor(string scene) => scene switch
    {
        "title" => "title",
        "festival" => "festival",
        "festival_attack" => "festival_fall",
        "lockdown" => "lockdown",
        "shelter" => "shelter",
        "lab_pyre" => "motif_pyre",
        "lab_hoarfrost" => "motif_hoarfrost",
        _ => "",
    };

    /// <summary>The lowest music step the scene holds (MusicRules 0-6). The Festival plays its band the whole time;
    /// the attack keeps the escape tense. 0 = the normal rules (silence clock included).</summary>
    public static int FloorStep(string scene) => scene switch
    {
        "festival" => 2,
        "festival_attack" => 3,
        _ => 0,
    };

    public static bool IsLabyrinth(string scene) => scene.StartsWith("lab_");
    /// <summary>Town scenes read as town for the music (MusicRules' InTown).</summary>
    public static bool IsTown(string scene) => scene is "festival" or "festival_attack" or "lockdown" or "shelter";

    /// <summary>The surface underfoot when the element grid has no cell there: the scene's usual ground.</summary>
    public static string GroundFor(string scene) => scene switch
    {
        "shelter" => "wood",
        "lab_pyre" => "stone",
        "lab_hoarfrost" => "snow",
        _ => "stone",
    };
}
