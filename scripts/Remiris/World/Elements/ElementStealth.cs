using Godot;
using Remiris.Shared;
using Remiris.Systems;

namespace Remiris.World;

/// <summary>v9 world chemistry (OPTION, 12/04): the elements feeding the stealth layer (StealthWorld, AI round 7).
/// - Smoke and steam: a veil thick enough (ElementSmoke.Blocks) breaks a foe's line of sight like mist (Blocked "smoke").
/// - A Shadow's pool of dark on the ground hides like a Shroud (StealthWorld.Shrouded reads ElementWorld.InDark).
/// - Fire is light: burning grid cells, burning houses, trees and stacks, and lit field lamps light a spot at night;
///   a doused lamp or a raid fire put out goes dark (StealthWorld.LitNow; LevelChemistryVerge turns raid lights off).
/// - Thrum is loud: a player's Thrum cast is a noise lure (WorldNoise kind "thrum") that Thralls and handlers walk to.
/// - Rain and wind mask every world noise the way they mask footsteps (WorldNoise.Emit x Weather.HearMultAt); fog and
///   mist keep cutting sight through Weather.SightMultAt and Detection.MistBlocks.
/// Numbers are PROTOTYPE.</summary>
public static class ElementStealth
{
    public static float ThrumLure = 16f, ThrumGap = 0.5f;
    public static int Veils { get; private set; }
    public static int Lures { get; private set; }
    static ulong _lastLureMs;
    static bool _installed;

    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        Remiris.AI.Perception.SightVeil = Veiled;
        ElementWorld.Cast += OnCast;
    }

    /// <summary>Perception.SightVeil: smoke or steam between the eye and the target.</summary>
    public static bool Veiled(Vector3 eye, Vector3 at)
    {
        if (ElementSmoke.Clouds.Count == 0 || !ElementSmoke.Blocks(eye, at)) return false;
        Veils++;
        return true;
    }

    /// <summary>A Thrum cast by a player rings out: foes in earshot come to look (at most one lure every ThrumGap).</summary>
    public static void OnCast(Vector3 at, Polarity pol, Node src)
    {
        if (pol != Polarity.Resonant || !GrammarNotebook.ByPlayer(src)) return;
        ulong now = Time.GetTicksMsec();
        if (now - _lastLureMs < (ulong)(ThrumGap * 1000f)) return;
        _lastLureMs = now;
        if (Engine.GetMainLoop() is not SceneTree tree) return;
        Lures++;
        Remiris.AI.WorldNoise.Emit(tree, at, ThrumLure, "thrum");
    }
}
