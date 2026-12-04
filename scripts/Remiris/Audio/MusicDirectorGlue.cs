// v9 audio runtime glue (weather thread, 12/04, DRAFT). Drop into scripts/Remiris/Audio/ AFTER both the weather
// patch 0003 (MusicLayers) and the AI thread's encounter director patch are folded. It feeds the layered score:
//   * MusicLayers.Tension  <- EncounterDirector.Tension (0..1; Build < 0.4, Fight 0.4-0.75, Peak > 0.75)
//   * MusicLayers.Breather <- EncounterDirector.Now is Breather or Relax
//   * MusicLayers.Berserk  <- Squads.AnyBerserk (a Warden fell and its Hulks rage: the percussion doubles)
// When EncounterDirector.Enabled is false the score reads the game on its own (tension null).
using System.Runtime.CompilerServices;
using Remiris.AI;

namespace Remiris.Audio;

static class MusicDirectorGlue
{
    [ModuleInitializer]
    internal static void Wire()
    {
        // the director's Peak phase plays the big-fight music even when raw tension sits under 0.75 (AI thread 12/04)
        MusicLayers.Tension = () => !EncounterDirector.Enabled ? (float?)null
            : EncounterDirector.Now == EncounterDirector.Phase.Peak ? System.Math.Max(EncounterDirector.Tension, 0.76f) : EncounterDirector.Tension;
        MusicLayers.Breather = () => EncounterDirector.Enabled && EncounterDirector.Now is EncounterDirector.Phase.Breather or EncounterDirector.Phase.Relax;
        MusicLayers.Berserk = () => Squads.AnyBerserk;
    }
}
