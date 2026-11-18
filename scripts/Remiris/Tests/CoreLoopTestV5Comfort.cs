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
        bool harshOff = !Constants.GrabAssistOnHarsh && !GameOptions.GrabAssist && GrabRules.SkillZoneDeg == 50f;
        bool defaults = GameOptions.ShakeAmount == 1f && !GameOptions.HeadBob && !GameOptions.MotionBlur && !GameOptions.ReduceFlashes
                        && GameOptions.HoldBlock && GameOptions.HoldWheels && GameOptions.Subtitles
                        && harshOff && GameOptions.DifficultyLine.Contains("Harsh");
        GameOptions.GrabAssist = true;
        bool wider = GrabRules.SkillZoneDeg == 50f + Constants.GrabAssistZone;
        StealthTuning.Mode = Difficulty.Easier;
        bool easierOn = Constants.GrabAssistOnEasier && GameOptions.GrabAssist
                        && GrabRules.SkillZoneDeg == 80f + Constants.GrabAssistZone;
        GameOptions.GrabAssist = false;
        bool easierBase = GrabRules.SkillZoneDeg == 80f;
        StealthTuning.Mode = mode;
        GameOptions.ResetDefaults();
        Check(defaults && wider && easierOn && easierBase,
            "v7.5 S5 Grab assist defaults off on Harsh and on on Easier. The two flips live in Constants",
            $"defaults={defaults} assist={wider} easierOn={easierOn} base={easierBase}", "debug");
        await Frames(1);
    }
}
