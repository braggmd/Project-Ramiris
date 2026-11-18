using System.Threading.Tasks;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V5Comfort()
    {
        var mode = StealthTuning.Mode;
        StealthTuning.Mode = Difficulty.Harsh;
        GameOptions.ResetDefaults();
        bool defaults = GameOptions.ShakeAmount == 1f && !GameOptions.HeadBob && !GameOptions.MotionBlur && !GameOptions.ReduceFlashes
                        && GameOptions.HoldBlock && GameOptions.HoldWheels && GameOptions.Subtitles && !GameOptions.GrabAssist
                        && GrabRules.SkillZoneDeg == 50f && GameOptions.DifficultyLine.Contains("Harsh");
        GameOptions.GrabAssist = true;
        bool wider = GrabRules.SkillZoneDeg == 50f + Constants.GrabAssistZone;
        StealthTuning.Mode = Difficulty.Easier;
        bool easierStillSeparate = GrabRules.SkillZoneDeg == 80f + Constants.GrabAssistZone;
        GameOptions.GrabAssist = false;
        bool easierBase = GrabRules.SkillZoneDeg == 80f;
        StealthTuning.Mode = mode;
        GameOptions.ResetDefaults();
        Check(defaults && wider && easierStillSeparate && easierBase,
            "v7.5 S5 Comfort defaults stay off except subtitles and the hold toggles. Grab assist is separate from Easier",
            $"defaults={defaults} assist={wider} easier={easierStillSeparate} base={easierBase}", "debug");
        await Frames(1);
    }
}
