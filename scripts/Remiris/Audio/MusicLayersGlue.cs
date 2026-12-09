// v9 audio runtime glue (weather thread, 12/04, DRAFT). Drop into scripts/Remiris/Audio/ AFTER both the weather
// patch 0003 (MusicLayers) and the AI thread's encounter director patch are folded. It feeds the layered score:
//   * MusicLayers.Tension  <- PacingDirector.Fight.Tension (0..1; Build < 0.4, Fight 0.4-0.75, Peak > 0.75)
//   * MusicLayers.Breather <- PacingDirector.Fight.Now is Breather or Relax
//   * MusicLayers.Berserk  <- Squads.AnyBerserk (a Warden fell and its Hulks rage: the percussion doubles)
// When PacingDirector.Fight.Enabled is false the score reads the game on its own (tension null).
using System.Runtime.CompilerServices;
using Remiris.AI;

namespace Remiris.Audio;

static class MusicLayersGlue
{
    [ModuleInitializer]
    internal static void Wire()
    {
        // the director's Peak phase plays the big-fight music even when raw tension sits under 0.75 (AI thread 12/04)
        MusicLayers.Tension = () => !PacingDirector.Fight.Enabled ? (float?)null
            : PacingDirector.Fight.Now == PacingDirector.Fight.Phase.Peak ? System.Math.Max(PacingDirector.Fight.Tension, 0.76f) : PacingDirector.Fight.Tension;
        MusicLayers.Breather = () => PacingDirector.Fight.Enabled && PacingDirector.Fight.Now is PacingDirector.Fight.Phase.Breather or PacingDirector.Fight.Phase.Relax;
        MusicLayers.Berserk = () => Squads.AnyBerserk;
    }
}
