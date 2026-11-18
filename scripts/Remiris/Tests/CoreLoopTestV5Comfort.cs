using System.Threading.Tasks;
using Godot;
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
        var menu = P.SettingsUi.Widgets;
        bool rowsGone = !menu.ContainsKey("head_bob") && !menu.ContainsKey("reduce_flashes") && !menu.ContainsKey("hold_block");
        bool rowsKept = menu.ContainsKey("shake_amount") && menu.ContainsKey("motion_blur") && menu.ContainsKey("hold_wheels")
                        && menu.ContainsKey("subtitles") && menu.ContainsKey("grab_assist");
        GameOptions.ReduceFlashes = true;
        float on = Remiris.UI.OverloadSeal.FlashAlpha(1f);
        GameOptions.ReduceFlashes = false;
        float off = Remiris.UI.OverloadSeal.FlashAlpha(1f);
        bool flashSafe = Mathf.IsEqualApprox(on, off) && Mathf.IsEqualApprox(on, 0.6f * Remiris.UI.OverloadSeal.SafeFlashScale);
        bool defaults = GameOptions.ShakeAmount == 1f && !GameOptions.MotionBlur
                        && GameOptions.HoldWheels && GameOptions.Subtitles
                        && harshOff && rowsGone && rowsKept && flashSafe && GameOptions.DifficultyLine.Contains("Harsh");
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
            "v7.5 S5 Head bob, reduce flashes, and hold-to-block are gone from settings. Flashes stay safe without a toggle. Grab assist stays off on Harsh and on on Easier",
            $"defaults={defaults} rows={rowsGone}/{rowsKept} flash={on:0.00}/{off:0.00} assist={wider} easierOn={easierOn} base={easierBase}", "debug");
        await Frames(1);
    }
}
