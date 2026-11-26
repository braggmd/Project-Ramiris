using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Audio;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V75AiMenu()
    {
        DebugSettings.Reset();
        LiveTuning.Reset("ai.live_brain");
        AiDecisionLog.Clear();
        var menu = P.DebugUi;
        bool rows = menu.Buttons.ContainsKey("aioverlay") && menu.Buttons.ContainsKey("thrall")
                    && menu.Buttons.ContainsKey("warden") && menu.Buttons.ContainsKey("pack")
                    && menu.Buttons.ContainsKey("hulk") && menu.Buttons.ContainsKey("ailive")
                    && menu.Buttons.ContainsKey("aioff") && menu.Buttons.ContainsKey("aiignore")
                    && menu.Buttons.ContainsKey("aimorale") && menu.Buttons.ContainsKey("ailapse")
                    && menu.Buttons.ContainsKey("aiyieldspare") && menu.Buttons.ContainsKey("aiduel")
                    && menu.Buttons.ContainsKey("airally") && menu.Buttons.ContainsKey("aiburst");
        bool stubs = menu.Buttons["aip5"].Disabled && menu.Buttons["aip6"].Disabled && menu.Buttons["aip7"].Disabled
                     && menu.Buttons["airecord"].Disabled && menu.Buttons["aiscrub"].Disabled
                     && menu.Buttons["airally"].Disabled && menu.Buttons["aiencircle"].Disabled
                     && menu.Buttons["aifocus"].Disabled && menu.Buttons["airegroup"].Disabled
                     && !menu.Buttons["aiduel"].Disabled && !menu.Buttons["aiflank"].Disabled
                     && !menu.Buttons["aiburst"].Disabled && !menu.Buttons["airetreat"].Disabled;
        var foe = menu.SpawnEnemy("handler");
        YardActor.PlaceRoster(P.GetParent(), P);
        await Frames(3);
        bool hidden = foe != null && !foe.ConeDrawn && !LiveBrain.TagDrawn(foe);
        int yards = 0;
        bool yardOff = true;
        foreach (var n in P.GetParent().FindChildren("*", "", true, false))
            if (n is YardActor y) { yards++; if (y.TagDrawn) yardOff = false; }
        DebugSettings.AiFocusId = (ulong)foe.GetInstanceId();
        AiDebugOverlay.SetShown(true);
        menu.ForceMorale();
        menu.ForceMorale();
        await Frames(2);
        bool full = foe.ConeDrawn && LiveBrain.TagDrawn(foe) && AiDebugOverlay.IsShown
                    && LiveBrain.BandOf(foe) == MoraleBand.Defensive;
        menu.ForceOrder("duel");
        bool logged = AiDecisionLog.Count >= 1 && AiDecisionLog.Newest.Contains("duel")
                      && !AiDecisionLog.TryRecord() && !AiDecisionLog.TryScrub(0);
        var hunter = menu.SpawnEnemy("thrall_pack");
        await Frames(2);
        bool lapse = menu.ForceLapse() && LiveBrain.LapseOf(hunter) == "scatter";
        var warden = menu.SpawnEnemy("thrall_warden");
        await Frames(1);
        bool noWarden = !menu.ForceLapse() && LiveBrain.LapseOf(warden) != "scatter";
        LiveTuning.Set("ai.live_brain", 0f, "menu");
        var before = LiveBrain.BandOf(foe);
        menu.ForceMorale();
        menu.ForceOrder("flank");
        bool quiet = !LiveBrain.Enabled && LiveBrain.BandOf(foe) == before && !menu.ForceLapse() && !menu.ForceYield(YieldChoice.Spare);
        LiveTuning.Reset("ai.live_brain");
        DebugSettings.AiOff = true;
        var still = foe.State;
        await Frames(8);
        bool frozen = foe.State == still;
        DebugSettings.AiOff = false;
        DebugSettings.AiIgnorePlayer = true;
        await Frames(4);
        bool ignored = !foe.Sense.Sees && foe.Sense.Awareness < 0.05f;
        DebugSettings.AiIgnorePlayer = false;
        AiDebugOverlay.SetShown(false);
        DebugSettings.AiFocusId = 0;
        DebugSettings.AiAllCompact = false;
        if (foe != null && GodotObject.IsInstanceValid(foe)) foe.QueueFree();
        if (hunter != null && GodotObject.IsInstanceValid(hunter)) hunter.QueueFree();
        if (warden != null && GodotObject.IsInstanceValid(warden)) warden.QueueFree();
        Check(rows && stubs && hidden && yards > 0 && yardOff && full && logged && lapse && noWarden && quiet && frozen && ignored,
            "v7.5 N7 F2 AI menu selects one agent, forces live-brain actions, and leaves P5 to P7 as stubs",
            $"rows={rows} stubs={stubs} hidden={hidden} yard={yardOff} full={full} log={logged} lapse={lapse} warden={noWarden} quiet={quiet} frozen={frozen} ignore={ignored}", "ai");
    }
}
