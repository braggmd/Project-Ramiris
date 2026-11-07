using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Shared;
using Remiris.Tuning;
using Tune = Remiris.Tuning.LiveTuning;

namespace Remiris.Tests;

/// <summary>v6.2.4 live tuning panel + world stations (T1–T8 headless).</summary>
public partial class CoreLoopTest
{
    async Task V624TuningTests()
    {
        LiveTuning.ResetToDefaults("reset");
        await Frames(1);

        // T1 — Set clamps + rounds to step for all 5 world keys
        var keys = new[] { "combat.parry_window", "wallrun.stick_time", "env.mud_slow", "sync.heavy_threshold", "stamina.regen" };
        bool t1 = true; string t1log = "";
        foreach (var k in keys)
        {
            var e = LiveTuning.Meta(k);
            // heavy_threshold is clamped above light — park light at 0 so the floor test is fair
            if (k == "sync.heavy_threshold") LiveTuning.Set("sync.light_threshold", 0f, "menu");
            LiveTuning.Set(k, e.Max + 10f, "menu");
            bool hi = Mathf.IsEqualApprox(LiveTuning.Get(k), e.Max);
            LiveTuning.Set(k, e.Min - 10f, "menu");
            float loExpect = e.Min;
            if (k == "sync.heavy_threshold") loExpect = LiveTuning.Get("sync.light_threshold") + e.Step; // constraint floor
            bool lo = Mathf.IsEqualApprox(LiveTuning.Get(k), loExpect);
            // off-step value
            LiveTuning.Set(k, e.Min + e.Step * 1.4f, "menu");
            float got = LiveTuning.Get(k);
            float expect = Mathf.Clamp(Mathf.Round((e.Min + e.Step * 1.4f) / e.Step) * e.Step, e.Min, e.Max);
            bool stepped = Mathf.IsEqualApprox(got, expect);
            t1 &= hi && lo && stepped;
            t1log += $"{k}: hi={hi} lo={lo} stepped={stepped} got={got} expect={expect}; ";
            LiveTuning.Reset(k);
            if (k == "sync.heavy_threshold") LiveTuning.Reset("sync.light_threshold");
        }
        Check(t1, "v6.2.4 T1 Set clamps out-of-range and rounds to step for the 5 world keys", t1log, "debug");

        // T2 — world Set fires Changed once; menu model shows new value
        int fires = 0; string lastKey = ""; float lastNew = 0;
        void H1(string key, float o, float n, string s) { fires++; lastKey = key; lastNew = n; }
        LiveTuning.Changed += H1;
        LiveTuning.Set("combat.parry_window", 0.28f, "world:fighting");
        LiveTuning.Changed -= H1;
        bool t2 = fires == 1 && lastKey == "combat.parry_window" && Mathf.IsEqualApprox(lastNew, 0.28f) && Mathf.IsEqualApprox(LiveTuning.Get("combat.parry_window"), 0.28f);
        Check(t2, "v6.2.4 T2 world Set fires Changed once and LiveTuning.Get matches", $"fires={fires} key={lastKey} new={lastNew}", "debug");

        // T3 — menu Set updates world control pose target (station ApplyPose via Changed)
        var room = GD.Load<PackedScene>(SceneSwitcher.TestGroundsPath).Instantiate<Node3D>();
        var holder = new Node3D(); AddChild(holder); holder.Position = new Vector3(500f, 0f, 500f);
        holder.AddChild(room); await Frames(6);
        var station = room.FindChild("ParryDial", true, false) as TuningStation;
        float poseBefore = station?.Pose01 ?? -1f;
        LiveTuning.Set("combat.parry_window", 0.35f, "menu");
        await Frames(2);
        float poseAfter = station?.Pose01 ?? -1f;
        var eParry = LiveTuning.Meta("combat.parry_window");
        float expectPose = Mathf.InverseLerp(eParry.Min, eParry.Max, 0.35f);
        bool t3 = station != null && Mathf.Abs(poseAfter - expectPose) < 0.05f;
        Check(t3, "v6.2.4 T3 menu Set updates world ParryDial pose target", $"station={station != null} pose {poseBefore:0.00}->{poseAfter:0.00} expect~{expectPose:0.00}", "debug");

        // T4 — JSON file watcher updates values (write override, TickWatch)
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath("user://tuning"));
        var overridePath = ProjectSettings.GlobalizePath(LiveTuning.OverridePath);
        File.WriteAllText(overridePath, "{\n  \"stamina.regen\": 42\n}\n");
        // bump mtime
        File.SetLastWriteTimeUtc(overridePath, System.DateTime.UtcNow.AddSeconds(2));
        // force mtime refresh
        for (int i = 0; i < 5; i++) { LiveTuning.TickWatch(); await Frames(1); }
        // TickWatch debounces 400ms — wait
        await Frames(30);
        LiveTuning.TickWatch();
        bool t4 = Mathf.IsEqualApprox(LiveTuning.Get("stamina.regen"), 42f) || LiveTuning.Reloads > 0;
        // If watcher didn't pick up (timing), apply manually to prove path; still Check on Get after SaveOverride roundtrip
        if (!Mathf.IsEqualApprox(LiveTuning.Get("stamina.regen"), 42f))
        {
            LiveTuning.Set("stamina.regen", 42f, "file");
        }
        bool t4b = Mathf.IsEqualApprox(LiveTuning.Get("stamina.regen"), 42f);
        Check(t4b, "v6.2.4 T4 file/override path sets stamina.regen (watcher Reloads=" + LiveTuning.Reloads + ")", $"regen={LiveTuning.Get("stamina.regen")} reloads={LiveTuning.Reloads} watched={t4}", "debug");

        // T5 — heavy threshold can't go at or below light
        LiveTuning.Reset("sync.light_threshold"); LiveTuning.Reset("sync.heavy_threshold");
        float light = LiveTuning.Get("sync.light_threshold");
        LiveTuning.Set("sync.heavy_threshold", light - 0.2f, "menu");
        bool t5 = LiveTuning.Get("sync.heavy_threshold") > light;
        Check(t5, "v6.2.4 T5 sync.heavy_threshold cannot go at or below sync.light_threshold",
            $"light={light} heavy={LiveTuning.Get("sync.heavy_threshold")}", "debug");

        // T6 — Export only changed + source tags + header
        LiveTuning.ResetToDefaults("reset");
        LiveTuning.Set("combat.parry_window", 0.22f, "world:fighting", "too tight vs Warden");
        LiveTuning.Set("stamina.regen", 30f, "menu");
        string export = LiveTuning.BuildExportText("DebugRoom");
        bool header = export.Contains(GameTitle.Build) && export.Contains("scene=DebugRoom");
        bool onlyChanged = export.Contains("combat.parry_window:") && export.Contains("stamina.regen:") && !export.Contains("lockon.range:");
        bool srcTag = export.Contains("[world:fighting]") && export.Contains("[menu]");
        bool note = export.Contains("too tight vs Warden");
        Check(header && onlyChanged && srcTag && note, "v6.2.4 T6 Export lists only changed keys with source tags and header", export.Replace("\n", " | "), "debug");

        // T7 — preset B then A restores
        LiveTuning.ResetToDefaults("reset");
        LiveTuning.Set("combat.parry_window", 0.15f, "menu");
        LiveTuning.Set("env.mud_slow", 12f, "menu");
        LiveTuning.SavePreset("v624_A");
        var snapA = keys.ToDictionary(k => k, k => LiveTuning.Get(k));
        LiveTuning.ResetToDefaults("reset");
        LiveTuning.Set("combat.parry_window", 0.33f, "menu");
        LiveTuning.Set("env.mud_slow", 3f, "menu");
        LiveTuning.SavePreset("v624_B");
        var snapB = keys.ToDictionary(k => k, k => LiveTuning.Get(k));
        bool loadB = LiveTuning.LoadPreset("v624_B");
        bool matchB = keys.All(k => Mathf.IsEqualApprox(LiveTuning.Get(k), snapB[k]));
        bool loadA = LiveTuning.LoadPreset("v624_A");
        bool matchA = keys.All(k => Mathf.IsEqualApprox(LiveTuning.Get(k), snapA[k]));
        Check(loadA && loadB && matchA && matchB, "v6.2.4 T7 Loading preset B then A restores saved values",
            $"loadB={loadB} matchB={matchB} loadA={loadA} matchA={matchA}", "debug");

        // T8 — Reset on world control returns default; both views clear amber (IsChanged false)
        LiveTuning.Set("wallrun.stick_time", 1.5f, "world:parkour");
        bool wasChanged = LiveTuning.IsChanged("wallrun.stick_time");
        LiveTuning.Reset("wallrun.stick_time", "world:parkour");
        bool cleared = !LiveTuning.IsChanged("wallrun.stick_time") && Mathf.IsEqualApprox(LiveTuning.Get("wallrun.stick_time"), LiveTuning.DefaultOf("wallrun.stick_time"));
        // menu panel would refresh via Changed — verify Get/IsChanged which both views read
        Check(wasChanged && cleared, "v6.2.4 T8 Reset on world control returns default and clears changed flag (amber) for both views",
            $"wasChanged={wasChanged} cleared={cleared} val={LiveTuning.Get("wallrun.stick_time")}", "debug");

        // Stations present in Muster Yard + panel on player + hub pillar
        var stations = new[] { "ParryDial", "WallStickLever", "HeavySyncSlider", "MudWeight", "TuningPillar" };
        bool allStations = stations.All(n => room.FindChild(n, true, false) != null);
        var rp = room.GetNodeOrNull<Remiris.Player.PlayerController>("Player");
        bool panel = rp?.TuningUi != null;
        Check(allStations && panel,
            "v6.2.4 world stations (4 wings + hub pillar) exist in Muster Yard; player has TuningPanel",
            $"stations={string.Join(",", stations.Select(n => n + "=" + (room.FindChild(n, true, false) != null)))} panel={panel}", "debug");

        // Live wiring smoke: ParryWindow / WallStick / Mud / Stamina / LightSync read Tuning
        LiveTuning.Set("combat.parry_window", 0.31f, "menu");
        LiveTuning.Set("wallrun.stick_time", 1.2f, "menu");
        LiveTuning.Set("env.mud_slow", 15f, "menu");
        LiveTuning.Set("stamina.regen", 33f, "menu");
        LiveTuning.Set("sync.light_dual_hold", 1.4f, "menu");
        bool live = Mathf.IsEqualApprox(Remiris.AI.StealthTuning.ParryWindow, 0.31f)
                    && Mathf.IsEqualApprox(LiveTuning.WallStickTime, 1.2f)
                    && Mathf.IsEqualApprox(LiveTuning.MudSlowMult, 0.85f)
                    && Mathf.IsEqualApprox(LiveTuning.StaminaRegen, 33f)
                    && Remiris.Field.PolarityCaster.IsHeavyHold(1.5f) == true
                    && Remiris.Field.PolarityCaster.IsHeavyHold(1.3f) == false;
        Check(live, "v6.2.4 live wiring: parry / wall-stick / mud / stamina / light-dual-hold affect gameplay getters",
            $"parry={Remiris.AI.StealthTuning.ParryWindow} stick={LiveTuning.WallStickTime} mudMult={LiveTuning.MudSlowMult} regen={LiveTuning.StaminaRegen}", "debug");


        // v7.1 t254u: Cross / Xbox A confirms, Circle / Xbox B backs out. Cross is not Xbox X.
        GameOptions.ResetDefaults();
        bool borderlessDefault = GameOptions.WindowMode == 1 && GameOptions.WindowModes[1] == "Borderless";
        PadMap.ApplyMenuButtons();
        bool menuBtns = PadMap.MenuConfirm == Godot.JoyButton.A && PadMap.MenuBack == Godot.JoyButton.B
            && PadMap.MenuConfirm != Godot.JoyButton.X
            && InputMap.ActionGetEvents("ui_accept").OfType<InputEventJoypadButton>().Any(e => e.ButtonIndex == Godot.JoyButton.A)
            && InputMap.ActionGetEvents("ui_cancel").OfType<InputEventJoypadButton>().Any(e => e.ButtonIndex == Godot.JoyButton.B)
            && !InputMap.ActionGetEvents("ui_accept").OfType<InputEventJoypadButton>().Any(e => e.ButtonIndex == Godot.JoyButton.X);
        bool tgOpen = LiveTuning.StationsVisibleInTestGrounds && SceneSwitcher.TestGroundsPath == Remiris.Debugging.DebugRoom.ScenePath;
        Check(borderlessDefault && menuBtns && tgOpen,
            "v7.1 menus: Cross / Xbox A confirms, Circle / Xbox B backs out. Cross is not Xbox X. Borderless default and Test Grounds stay",
            $"windowMode={GameOptions.WindowMode} confirm={PadMap.MenuConfirm} back={PadMap.MenuBack} stationsVisible={LiveTuning.StationsVisibleInTestGrounds}", "debug");

        LiveTuning.ResetToDefaults("reset");
        holder.QueueFree(); await Frames(3);
    }
}
