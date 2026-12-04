using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Audio;
using Remiris.Core;
using Remiris.Items;
using Remiris.Player;
using Remiris.Shared;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>v5.6 Festival + menus: title, difficulty, settings, pause + saves, HUD kit v3.2, Calm Festival, lights, attack
/// crowd, attack token, threat stings, Oriid's v5.6 answers (bindings, guard engagers, save anywhere, Warden balance, the
/// edge-triggered grab check). Runs in the plaza after the v5.5 block (or alone with --v56-only).</summary>
public partial class CoreLoopTest
{
    Vector3 FwdK() { var f = -P.GlobalBasis.Z; f.Y = 0f; return f.LengthSquared() > 0.01f ? f.Normalized() : Vector3.Forward; }
    async Task JoyBtn(Godot.JoyButton b, bool pressed) { Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = b, Pressed = pressed, Device = 0 }); await Frames(1); }
    static bool PadOn(string action, Godot.JoyButton b) => InputMap.ActionGetEvents(action).OfType<InputEventJoypadButton>().Any(e => e.ButtonIndex == b);
    static bool KeyOn(string action, Key k) => InputMap.ActionGetEvents(action).OfType<InputEventKey>().Any(e => e.PhysicalKeycode == k || e.Keycode == k);

    async Task CalmKid(PrologueDirector pd)
    {
        for (int i = 0; i < 400 && (pd.Failing || pd.Invulnerable || P.Stunned || P.StaggerT > 0f || pd.Grabbed); i++) await Frame();
    }

    async Task<bool> ParryV56(PrologueDirector pd, EnemyAI th)
    {
        await CalmKid(pd);
        th.GlobalPosition = P.GlobalPosition + FwdK() * 1.3f + Vector3.Up * 0.05f; th.LinearVelocity = Vector3.Zero;
        int pa = pd.Parries;
        Input.ActionPress(InputActions.Block); await Frames(3);
        pd.DebugLunge(th);
        await Frames(2);
        Input.ActionRelease(InputActions.Block); await Frames(2);
        return pd.Parries == pa + 1;
    }
    async Task<float> StrikeV56(EnemyAI th)
    {
        float hp = th.Health.Current;
        th.GlobalPosition = P.GlobalPosition + FwdK() * 1.2f + Vector3.Up * 0.05f; th.LinearVelocity = Vector3.Zero;
        await Tap(InputActions.ChildAttack, 2); await Frames(30);
        return hp - th.Health.Current;
    }

    async Task V56Tests()
    {
        ReleaseAll();
        DebugSettings.Reset(); Engine.TimeScale = 1f; GrabRules.Reset(); GameSettings.ResetDefaults(); InputDevice.Reset();
        StealthTuning.Mode = Difficulty.Harsh;
        SaveSystem.DeleteAll(); StoryFlags.Clear();
        var pd = PrologueDirector.Instance;
        if (pd.Active) pd.Stop();
        PrologueDirector.SpawnPathGroups = true;
        await Frames(3);

        // ================================================================ title + difficulty
        TitleScreen.DryRun = true;
        var title = GD.Load<PackedScene>("res://scenes/title.tscn").Instantiate<TitleScreen>();
        AddChild(title); await Frames(4);
        title.RefreshButtons();
        bool mainScene = (string)ProjectSettings.GetSetting("application/run/main_scene") == "res://scenes/title.tscn";
        var texts = new[] { title.NewGame, title.Continue, title.Load, title.Settings, title.Quit }.Select(b => b?.Text ?? "").ToArray();
        Check(mainScene && GameTitle.Name == "Dawn of Romance" && texts[0].ToUpper().Contains("NEW GAME") && texts[1].ToUpper().Contains("CONTINUE")
              && texts[2].ToUpper().Contains("LOAD") && texts[3].ToUpper().Contains("SETTINGS") && texts[4].ToUpper().Contains("QUIT") && title.Continue.Disabled,
            "v5.6 T1. Title screen 'Dawn of Romance' is the main scene: New Game, Continue, Load, Settings, Quit (Continue greyed with no saves)",
            $"main={mainScene} buttons=[{string.Join(" | ", texts)}] continue disabled={title.Continue.Disabled}");
        title.NewGame.EmitSignal(BaseButton.SignalName.Pressed); await Frames(2);
        var dp = title.Difficulty;
        bool dpOpen = dp != null && dp.Visible && dp.PlateButtons.Count == 3 && dp.Selected == 0 && DifficultyPicker.Plates[0].diff == Difficulty.Harsh
                      && DifficultyPicker.Plates[2].diff == null && dp.PlateButtons[2].Disabled;
        dp?.Move(1); dp?.Move(1);   // the reserved slot is skipped / not selectable
        int afterMove = dp?.Selected ?? -1;
        if (dp != null) { while (dp.Selected != 1) dp.Move(dp.Selected < 1 ? 1 : -1); dp.Confirm(); }
        await Frames(2);
        bool handStep = title.Handed != null && title.Handed.Visible && title.LastRequest == "";   // v9: the weapon hand comes second
        title.Handed?.Confirm();
        await Frames(2);
        bool easier = StealthTuning.Mode == Difficulty.Easier && title.LastRequest == "new" && PrologueDirector.PendingFestival;
        Check(dpOpen && afterMove != 2 && easier && handStep,
            "v5.6 T2. New Game opens the difficulty pick: Harsh (default), Easier, a disabled Reserved slot; picking starts the Festival",
            $"open={dpOpen} selected after 2 moves={afterMove} mode={StealthTuning.Mode} request={title.LastRequest}");
        StealthTuning.Mode = Difficulty.Harsh; GameSettings.Handedness = null; GameSettings.PrimaryHand = Remiris.Field.Hand.Right; GameSettings.Save();
        title.QueueFree(); TitleScreen.DryRun = false; PrologueDirector.PendingStart = false;
        await Frames(3);

        // ================================================================ settings
        var sm = P.SettingsUi;
        sm.Open(); await Frames(2);
        bool tabs = SettingsMenu.TabNames.SequenceEqual(new[] { "CONTROLS", "CAMERA", "AUDIO", "DISPLAY", "SAVES", "ACCESS", "COMBAT", "DEBUG" }) && sm.Tab == "CONTROLS";
        var fov = sm.Widgets.TryGetValue("fov", out var fw) ? fw as UiSlider : null;
        bool fovOk = fov != null && Near(fov.Min, 60f, 0.01f) && Near(fov.Max, 90f, 0.01f) && Near(GameOptions.Fov, 72f, 0.01f);
        GameOptions.Set(() => GameOptions.Fov = 84f); await Frames(3);
        float camFov = P.Cam.Camera.Fov;
        bool sepSens = sm.Widgets.ContainsKey("mouse_sens") && sm.Widgets.ContainsKey("stick_sens") && sm.Widgets.ContainsKey("invert_mouse") && sm.Widgets.ContainsKey("invert_pad");
        // Framer's controls mock v1.1: sensitivity + invert rows live on the Controls tab, with the stealth note
        bool onControls = sm.Widgets["mouse_sens"].GetParent()?.GetParent() == sm.Widgets["invert_pad"].GetParent()?.GetParent()
                          && sm.ControlsNote != null && sm.ControlsNote.Text.Contains("RB (R1)");
        GameOptions.Set(() => { GameOptions.MouseSens = 1.5f; GameOptions.StickSens = 0.75f; GameOptions.InvertYPad = true; GameOptions.VolMusic = 0.25f; GameOptions.AutoSave = false; });
        var cfg = new ConfigFile(); GameOptions.Write(cfg);
        GameOptions.ResetDefaults();
        GameOptions.Read(cfg);
        bool round = Near(GameOptions.MouseSens, 1.5f, 0.001f) && Near(GameOptions.StickSens, 0.75f, 0.001f) && GameOptions.InvertYPad && !GameOptions.InvertYMouse
                     && Near(GameOptions.VolMusic, 0.25f, 0.001f) && !GameOptions.AutoSave && Near(GameOptions.Fov, 84f, 0.01f);
        GameOptions.EnsureBuses(); GameOptions.Apply(GetTree());
        bool buses = GameOptions.Buses.All(b => AudioServer.GetBusIndex(b) >= 0) && GameOptions.BusDb("Music") < GameOptions.BusDb("Effects");
        bool display = GameOptions.WindowModes.Length == 3 && GameOptions.Resolutions.Length >= 3 && sm.Widgets.ContainsKey("vsync") && sm.Widgets.ContainsKey("brightness") && sm.Widgets.ContainsKey("autosave");
        GameOptions.ResetDefaults(); GameOptions.Apply(GetTree()); GameSettings.Save();
        sm.Close(); await Frames(2);
        Check(tabs && fovOk && Near(camFov, 84f, 0.5f) && sepSens && onControls && round && buses && display,
            "v5.6 S1. Settings (Framer tabs): Controls (mouse / controller sensitivity, invert Y each, stealth note, rebinds), Camera FOV 60-90 (72), Audio buses, Display, Saves auto-save; saved to user://",
            $"tabs={tabs} fov ok={fovOk} cam fov after 84={camFov:0.0} sens rows={sepSens} on Controls={onControls} round-trip={round} buses={buses} display={display}");

        // ================================================================ bindings (Oriid v5.6)
        // v5.7 (Oriid final): LB / Left Ctrl = context (stealth out of combat); the sword = the right hand slot (RT / RMB);
        // Embodied moved off LB to D-pad right / F; the grab skill check = LB / Ctrl or F / D-pad right (only mid-grab)
        bool stealthPad = PadOn(InputActions.Stealth, Godot.JoyButton.RightShoulder) && KeyOn(InputActions.Stealth, Key.Ctrl);   // v6 t75u: RB
        bool attackPad = InputActions.ChildAttack == InputActions.HandRight && InputMap.ActionGetEvents(InputActions.HandRight).OfType<InputEventJoypadMotion>().Any(e => e.Axis == Godot.JoyAxis.TriggerRight);
        bool embodiedKey = KeyOn(InputActions.Embodied, Key.F) && !PadOn(InputActions.Embodied, Godot.JoyButton.DpadRight) && !PadOn(InputActions.Embodied, Godot.JoyButton.LeftShoulder) && !PadOn(InputActions.Embodied, Godot.JoyButton.Y);
        bool lockOnRB = PadOn(InputActions.LockOn, Godot.JoyButton.RightStick) && PadOn(InputActions.PolarityRadial, Godot.JoyButton.LeftShoulder) && !PadOn(InputActions.HotkeyWheelToggle, Godot.JoyButton.DpadUp);   // v6.2.10: D-pad up unbound
        Check(stealthPad && attackPad && embodiedKey && lockOnRB,
            "v5.6 K1 (v7.1). Pad: stealth key = RB (Left Ctrl); the sword = RT; Embodied is F on the keyboard (R1 + Triangle on a pad, not D-pad right); lock-on R3; power wheel LB; D-pad up is not the hotkey wheel",
            $"stealth RB={stealthPad} sword RT={attackPad} embodied key only={embodiedKey} R3 lock / LB wheel={lockOnRB}");

        // ---- the kid holds LB: silent, no refusal. v5.7 bug fix: an ADULT holding LB now stealths too (Embodied left LB)
        pd.Start(intro: false); await Frames(4);
        FreezeAllBut(pd);
        await CalmKid(pd);
        int ref0 = P.ChildRefusals;
        Input.ActionPress(InputActions.Stealth); await Frames(6);
        bool kidLB = !P.StealthHeld && !P.IsBlocking && P.ChildRefusals == ref0;
        Input.ActionRelease(InputActions.Stealth); await Frames(3);
        pd.Stop(); await Frames(3);
        P.DebugUi.SetChildMode(false); await Frames(2);
        await JoyBtn(Godot.JoyButton.RightShoulder, true); await Frames(Constants.PadChordWindowFrames + 2);
        bool adultLB = !P.StealthHeld && !P.IsBlocking && !P.Embodied.Active;
        await JoyBtn(Godot.JoyButton.RightShoulder, false); await Frames(4);
        Input.ActionPress(InputActions.Stealth); Input.ActionPress(InputActions.Embodied); await Frames(4);
        bool adultBoth = !P.StealthHeld && P.Embodied.Active;
        Input.ActionRelease(InputActions.Stealth); Input.ActionRelease(InputActions.Embodied); await Frames(4);
        if (P.Embodied.Active) { await Tap(InputActions.Embodied, 1); await Frames(3); }
        Check(kidLB && adultLB && adultBoth,
            "v5.6 K2. Holding RB / Left Ctrl does not start a silent hold and does not embody. Quiet movement is crouch. Reversed by Oriid direct, Nov 14, 2026.",
            $"kid key quiet={kidLB} adult pad={adultLB} adult with Embodied held={adultBoth}");

        // ================================================================ HUD kit v3.2: last-used device prompts + skill-check key layer
        var kinds = new[] { InputDevice.Kind.Keyboard, InputDevice.Kind.Xbox, InputDevice.Kind.PlayStation };
        var missing = new List<string>();
        foreach (var a in InputDevice.PromptButtons.Keys) foreach (var k in kinds) if (!ResourceLoader.Exists(InputDevice.PromptPath(a, k))) missing.Add(InputDevice.PromptId(a, k));
        foreach (var k in kinds) if (!ResourceLoader.Exists(InputDevice.SkillKeyPath(k))) missing.Add("key " + k);
        bool oldGone = !ResourceLoader.Exists("res://textures/hud/hud_prompt_stealth_R1.png") && !ResourceLoader.Exists("res://textures/hud/hud_prompt_throw_LMB.png");
        InputDevice.Note(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.A, Pressed = true, Device = 0 });
        bool toPad = InputDevice.Current != InputDevice.Kind.Keyboard;
        InputDevice.Note(new InputEventJoypadMotion { Axis = Godot.JoyAxis.LeftX, AxisValue = 0.1f, Device = 0 });
        bool noiseIgnored = InputDevice.Current != InputDevice.Kind.Keyboard;
        InputDevice.Note(new InputEventKey { Keycode = Key.W, PhysicalKeycode = Key.W, Pressed = true });
        bool toKb = InputDevice.Current == InputDevice.Kind.Keyboard;
        InputDevice.Force = InputDevice.Kind.Xbox; string kx = P.Hud.Skill.KeyLayer, px = InputDevice.PromptId("pickup");
        InputDevice.Force = InputDevice.Kind.PlayStation; string kp = P.Hud.Skill.KeyLayer, hp2 = P.Hud.Skill.HintText;
        InputDevice.Force = null;
        bool layers = kx.EndsWith("key_xbox_RB.png") && kp.EndsWith("key_ps_R1.png") && px == "pickup_xbox_X" && hp2.Contains("R1") && P.Hud.Skill.KeyLayer.EndsWith("key_kb_F.png");
        bool ps = InputDevice.IsPlayStationName("PS5 Controller") && InputDevice.IsPlayStationName("Sony DualSense") && !InputDevice.IsPlayStationName("Xbox Series Controller");
        Check(missing.Count == 0 && oldGone && toPad && noiseIgnored && toKb && ps && layers,
            "v5.6 H1. HUD kit v3.2: every prompt has kb / xbox / ps art (hud_prompt_<action>_<dev>_<button>), the skill ring key layer swaps F / RB / R1 (v6), and prompts follow the last-used device",
            $"missing=[{string.Join(", ", missing)}] ring key xbox='{kx.GetFile()}' ps='{kp.GetFile()}' pickup xbox='{px}' old v3.1 prompts removed={oldGone} pad press -> pad={toPad} stick noise ignored={noiseIgnored} key -> kb={toKb} ps names={ps}");

        // ================================================================ the Calm Festival
        StoryFlags.Clear();
        pd.Start(intro: false, festival: true); await Frames(6);
        bool fest = pd.Phase == RunPhase.Festival && pd.StopNpcs.Count == FestivalTuning.Stops.Length && pd.FestivalWalkers.Count >= 6 && pd.FestivalPairs.Count >= 2;
        Check(fest && P.PickupsLocked && P.Rocks == 0 && !P.HasBlade && pd.AllEnemies.All(e => !IsInstanceValid(e) || e.Dormant),
            "v5.6 F1. New Game starts the Calm Festival: 4 walk-up stops, walkers on loops, talking pairs; the kid has no weapon or rocks, no Thrall is awake",
            $"phase={pd.Phase} stops={pd.StopNpcs.Count} walkers={pd.FestivalWalkers.Count} pairs={pd.FestivalPairs.Count} pickups locked={P.PickupsLocked} rocks={P.Rocks} blade={P.HasBlade}");
        // walkers move, barks happen near the kid, pairs talk, the chatter bed plays
        var w0 = pd.FestivalWalkers[0]; var wp0 = w0.GlobalPosition;
        int barks0 = pd.Barks;
        for (int i = 0; i < 240; i++)
        {
            if (i % 20 == 0) { var w = pd.FestivalWalkers[(i / 20) % pd.FestivalWalkers.Count]; P.Movement.Teleport(w.GlobalPosition + new Vector3(1.2f, 0.05f, 0f), 0f); }
            await Frame();
        }
        bool walked = Flat(w0.GlobalPosition - wp0).Length() > 1f;
        Check(walked && pd.Barks > barks0 && pd.PairLines > 0 && pd.Murmurs > 0 && pd.Phase == RunPhase.Festival,
            "v5.6 F2. Festival life: NPCs walk their loops, bark as the kid passes, pairs talk, the crowd chatter bed plays",
            $"walker moved {Flat(w0.GlobalPosition - wp0).Length():0.0} m; barks +{pd.Barks - barks0} pair lines={pd.PairLines} murmurs={pd.Murmurs}");
        // walk-up chats set flags (Brin Calder, Pell clerk, Rook runner, Tovik's chime-seller)
        var brin = pd.StopNpcs["brin"];
        await Place(brin.GlobalPosition + new Vector3(0f, 0.05f, -1.4f), 0f, 4);
        string talkPrompt = pd.FestivalPrompt;
        for (int i = 0; i < 120 && pd.ChatStop == null && !StoryFlags.Has("fest.brin"); i++) await Frame();
        bool autoChat = pd.ChatStop?.Id == "brin";
        await Place(new Vector3(0f, 0.05f, -2f), 0f, 3);
        foreach (var s in FestivalTuning.Stops) pd.FinishChat(s.Id);
        bool flags = FestivalTuning.Stops.All(s => StoryFlags.Has(s.Flag)) && pd.StopsVisited == 4;
        Check(talkPrompt.Contains("Brin") && autoChat && flags && pd.Phase == RunPhase.Festival,
            "v5.6 F3. Walk-up chats: 'talk to Watch-Sergeant Brin Calder' prompt, the chat starts on approach, and each of the 4 stops sets its story flag",
            $"prompt='{talkPrompt}' auto chat={autoChat} flags={string.Join(",", StoryFlags.All)}");
        // soft timer after all 4 stops
        float allT = 0f;   // (--fixed-fps 60 ignores Engine.TimeScale, so wait it out: 20 s = 1200 frames)
        for (int i = 0; i < 1500 && !pd.AttackLeadIn && pd.Phase == RunPhase.Festival; i++) { await Frame(); allT = pd.AllStopsT; }
        bool timer = pd.AttackLeadIn && pd.AttackCause == "timer" && !pd.ChatterOn;
        await Frames(2);
        bool flicker = BreakableLamp.All.Any(l => IsInstanceValid(l) && l.FlickerOverride >= 0f);
        bool locked = P.CutsceneLock;
        for (int i = 0; i < 400 && pd.Phase == RunPhase.Festival; i++) await Frame();
        Check(timer && flicker && locked && pd.Phase == RunPhase.Cutscene,
            "v5.6 F4. After all 4 stops a soft timer fires: the lamps flicker, the chatter cuts, then the attack cutscene plays",
            $"cause={pd.AttackCause} after {allT:0.0} s lead-in={timer} flicker={flicker} kid locked={locked} phase={pd.Phase}");
        // dais trigger
        pd.Start(intro: false, festival: true); await Frames(4);
        await Place(FestivalTuning.DaisTriggerCenter + new Vector3(0f, 0.1f, -1f), 0f, 6);
        Check(pd.AttackLeadIn && pd.AttackCause == "dais",
            "v5.6 F5. Reaching the dais area starts the attack early (no task goal needed)", $"lead-in={pd.AttackLeadIn} cause={pd.AttackCause} stops visited={pd.StopsVisited}");
        await FestivalSpeechCheck(pd);

        // ================================================================ lights
        bool lum = LightSystem.Luminous.Count == LightSystem.LuminousSpots.Length && LightSystem.Luminous.All(l => l.Kind == LampKind.Luminous);
        var spot = LightSystem.LuminousSpots[0];
        bool litAtLamp = LightSystem.Lit(new Vector3(spot.X, 0f, spot.Y));
        var dark = LightSystem.ShadowPools.Count > 0 ? LightSystem.ShadowPools[0].at : new Vector3(60f, 0f, 60f);
        float darkLevel = LightSystem.LevelAt(dark);
        float sightDark = LightSystem.SightRangeMult(dark);
        bool gas = BreakableLamp.All.Any(l => IsInstanceValid(l) && l.Kind == LampKind.Gas);
        Check(lum && litAtLamp && gas && LightSystem.ShadowPools.Count > 0 && darkLevel < 0.5f && sightDark < 1f,
            "v5.6 L1. Lamp sheet lights: gas and luminous lamps, shadow pools at the hide spots; a kid in the dark is seen at a shorter range",
            $"luminous={LightSystem.Luminous.Count} lit at lamp={litAtLamp} gas={gas} shadow pools={LightSystem.ShadowPools.Count} dark level={darkLevel:0.00} sight x{sightDark:0.00}");

        // ================================================================ attack crowd (item 8) + guard engagers (Oriid)
        bool defaults = StealthTuning.GuardEngagers.SequenceEqual(new[] { "thrall_hulk", "thrall_warden" }) && StealthTuning.GuardEngagersDefault.SequenceEqual(StealthTuning.GuardEngagers);
        for (int i = 0; i < 300 && pd.Phase == RunPhase.Festival; i++) await Frame();
        await Frames(10);
        await Tap(InputActions.Use, 1);   // E skips the cutscene -> the flee (from the cutscene: the attack crowd starts)
        for (int i = 0; i < 60 && pd.Phase != RunPhase.Flee; i++) await Frame();
        await Frames(30);
        var crowd = pd.Crowd;
        bool crowdUp = crowd != null && IsInstanceValid(crowd) && crowd.Guards.Count > 0 && crowd.Civilians.Count > 0;
        bool engagedRight = crowd != null && crowd.Engaged.Count > 0 && crowd.Engaged.All(e => e.Kind is EnemyAI.ThrallKind.Hulk or EnemyAI.ThrallKind.Warden);
        bool pawnsHunt = pd.AllEnemies.Where(e => IsInstanceValid(e) && e.Kind is EnemyAI.ThrallKind.Basic or EnemyAI.ThrallKind.PackHunter).All(e => !e.OnGuardDuty);
        Check(defaults && crowdUp && engagedRight && pawnsHunt,
            "v5.6 C1. Attack crowd: guards hold the circle; the tougher enemies that fight them are Hulks and Wardens (default list); the Thrall pawns hunt the kid",
            $"engagers=[{string.Join(",", StealthTuning.GuardEngagers)}] guards={crowd?.Guards.Count} civilians={crowd?.Civilians.Count} engaged=[{string.Join(",", crowd?.Engaged.Select(e => e.Def.Id) ?? new string[0])}] pawns free={pawnsHunt}");
        for (int i = 0; i < 1500 && crowd != null && IsInstanceValid(crowd) && (crowd.Escaped + crowd.CiviliansFallen < 2 || crowd.Guards.Sum(g => g.BlowsTaken + g.BlowsDealt) == 0); i++) await Frame();
        bool fled = crowd != null && IsInstanceValid(crowd) && (crowd.Escaped + crowd.CiviliansFallen) >= 2 && crowd.ScreamsNear + crowd.ScreamsFar > 0
                    && crowd.Guards.Sum(g => g.BlowsTaken + g.BlowsDealt) > 0;
        Check(fled, "v5.6 C2. Civilians run for the exits (some fall), placeholder screams play, guards and enemies trade blows",
            $"escaped={crowd?.Escaped} fallen={crowd?.CiviliansFallen} screams near={crowd?.ScreamsNear} far={crowd?.ScreamsFar} guard blows={crowd?.Guards.Sum(g => g.BlowsTaken + g.BlowsDealt)}");

        // ================================================================ attack token + threat stings
        AttackToken.Reset();
        var e1 = EnemyAI.Spawn(_main, "thrall", P.GlobalPosition + new Vector3(30f, 0.05f, 30f), 0f);
        var e2 = EnemyAI.Spawn(_main, "thrall", P.GlobalPosition + new Vector3(31f, 0.05f, 30f), 0f);
        await Frames(3);
        bool t1 = AttackToken.TryTake(e1);
        e1.DebugForceWindup();
        bool t2 = AttackToken.TryTake(e2);
        AttackToken.Release(e1);
        bool t3 = AttackToken.TryTake(e2);
        e1.QueueFree(); e2.QueueFree(); AttackToken.Reset();
        Check(t1 && !t2 && t3 && AttackToken.Enabled,
            "v5.6 A1. Attack token: only one Thrall attacks the kid at a time (a second waits until the first lets go; Pack Hunter bite-holds exempt)",
            $"first={t1} second while first busy={t2} second after release={t3}");
        bool stings = new[] { "sting_seen", "sting_chase", "sting_search" }.All(id => AudioCatalog.Tones.ContainsKey(id));
        Check(stings, "v5.6 A2. Threat stings (placeholder tones): seen, chased, searched", $"catalog has all 3={stings}; seen={pd.StingsSeen} chase={pd.StingsChase} search={pd.StingsSearch}");

        // ================================================================ saves (Oriid: anywhere, anytime, no danger or combat lock)
        bool noRun = SaveRules.Why(null) == SaveRules.NoRun;
        bool locksOff = !SaveRules.LockInCombat && !SaveRules.LockInCutscene && !SaveRules.LockWhenGrabbed;
        pd.Start(intro: true); await Frames(4);
        bool cutOk = pd.Phase == RunPhase.Cutscene && SaveRules.Why(pd) == SaveRules.Ok && SaveSystem.SaveManual(pd, "slot2") == "";
        var cutSave = SaveSystem.Read("slot2");
        pd.Start(intro: false); await Frames(4);
        foreach (var x in pd.AllEnemies) x.Freeze_(true);
        var chaser = EnemyAI.Spawn(_main, "thrall", P.GlobalPosition + FwdK() * 4f + Vector3.Up * 0.05f, 0f);
        chaser.Target = P; await Frames(2);
        chaser.Sense.Awareness = 1f; chaser.Sense.LastKnown = P.GlobalPosition; chaser.Sense.HasLastKnown = true; chaser.Sense.SinceSeen = 0f;
        chaser.Enter(AiState.Chase);
        bool sawCombat = false, alwaysOk = true;
        for (int i = 0; i < 300 && !sawCombat; i++)
        {
            await Frame();
            if (SaveRules.CombatStates.Contains(chaser.State)) { sawCombat = true; alwaysOk &= SaveRules.Why(pd) == SaveRules.Ok; }
        }
        StoryFlags.Set("fest.brin");
        string why = SaveSystem.SaveManual(pd, "slot1");
        var s1 = SaveSystem.Read("slot1");
        chaser.QueueFree(); await Frames(2);
        Check(noRun && locksOff && cutOk && cutSave?.Phase == "cutscene" && sawCombat && alwaysOk && why == "" && s1 != null && s1.Flags.Contains("fest.brin") && FileAccess.FileExists(SaveSystem.ThumbPath("slot1")),
            "v5.6 V1. Manual save anywhere, anytime: during a chase / combat and during the cutscene (no danger or combat lock); only 'nothing to save' outside a run",
            $"no-run refusal={noRun} locks off={locksOff} cutscene save={cutOk} ({cutSave?.Phase}) combat seen={sawCombat} save ok in combat={alwaysOk} why='{why}' flags=[{string.Join(",", s1?.Flags ?? new List<string>())}] thumb={FileAccess.FileExists(SaveSystem.ThumbPath("slot1"))}");
        // grabbed: still saves
        await CalmKid(pd);
        GrabRules.ForceZoneStart = 300f;
        var biter = EnemyAI.Spawn(_main, "thrall_pack", P.GlobalPosition + FwdK() * 1.1f + Vector3.Up * 0.05f, 0f);
        biter.Freeze_(true); await Frames(2);
        pd.DebugSetHits(StealthTuning.ChildMaxHits);
        pd.DebugAttack(biter, ThrallAttack.BiteHold); await Frames(2);
        bool grabbedSave = pd.Grabbed && SaveSystem.SaveManual(pd, "slot3") == "";
        Check(grabbedSave, "v5.6 V2. Manual save works while grabbed too (no lock of any kind)", $"grabbed={pd.Grabbed} saved={SaveSystem.Exists("slot3")} last refusal='{SaveSystem.LastRefusal}'");
        pd.Stop(); biter.QueueFree(); GrabRules.Reset(); await Frames(3);

        // ---- pause menu: Save Game enabled mid-run, slot screen (1 checkpoint + 3 manual, thumbnails), checkpoint toasts
        pd.Start(intro: false); await Frames(4);
        foreach (var x in pd.AllEnemies) x.Freeze_(true);
        int toastS = Toasts.Shown[Toasts.Kind.Saving], toastC = Toasts.Shown[Toasts.Kind.Checkpoint];
        GameOptions.AutoSave = true;
        pd.AutoSaveNow(); await Frames(2);
        bool cpToast = SaveSystem.Exists(SaveSystem.Checkpoint) && Toasts.Shown[Toasts.Kind.Saving] > toastS && Toasts.Shown[Toasts.Kind.Checkpoint] > toastC;
        var pm = P.PauseUi;
        pm.Open(); await Frames(2);
        bool saveEnabled = pm.IsOpen && !pm.SaveGame.Disabled && pm.SaveRefusal == "";
        pm.Slots.Open(SaveSlotsScreen.Mode.Save); await Frames(2);
        // v5.7 (Oriid demo notes): Save mode lists only slots 1-3; the checkpoint row is not listed (was: 4 rows, row 0 refused)
        int slotCount = pm.Slots.VisibleRows;
        bool cpRefused = !pm.Slots.CheckpointRowShown;
        pm.Slots.Activate(2);
        bool saved2 = pm.Slots.Status.Contains("slot 2") && SaveSystem.Exists("slot2");
        bool thumbs = pm.Slots.Thumbs.Count == 4 && pm.Slots.Thumbs.Skip(1).Count(t => t.Texture != null) >= 2;
        pm.Slots.Close(); pm.Close(); await Frames(2);
        bool resumed = !GetTree().Paused && !pm.IsOpen;
        Check(cpToast && saveEnabled && slotCount == 3 && cpRefused && saved2 && thumbs && resumed,
            "v5.6 V3 (v5.7 update). Pause > Save Game: 3 manual slots with thumbnails (no checkpoint row in Save); 'Saving…' and 'Checkpoint' toasts on auto save",
            $"toasts={cpToast} save enabled={saveEnabled} rows={slotCount} checkpoint row hidden={cpRefused} slot 2 saved={saved2} thumbs={thumbs} resumed={resumed}");
        // load round-trip (dry run: the save is staged and applied to a fresh run)
        var data = SaveSystem.Read("slot1");
        SaveSystem.Pending = data;
        pd.Stop(); await Frames(2);
        pd.Call("ApplyPendingLoad"); await Frames(4);
        bool loaded = pd.Active && pd.Phase == RunPhase.Flee && StoryFlags.Has("fest.brin") && Flat(P.GlobalPosition - new Vector3(data.X, 0, data.Z)).Length() < 1.5f;
        Check(loaded, "v5.6 V4. Loading a manual save restores the run phase, position and story flags", $"active={pd.Active} phase={pd.Phase} flags={string.Join(",", StoryFlags.All)}");

        // ================================================================ Oriid: the grab check is edge-triggered (LB shared with stealth)
        pd.Stop(); await Frames(2);
        pd.Start(intro: false); await Frames(4);
        FreezeAllBut(pd);
        await CalmKid(pd);
        GrabRules.ForceZoneStart = 120f;
        var g1 = EnemyAI.Spawn(_main, "thrall_pack", P.GlobalPosition + FwdK() * 1.1f + Vector3.Up * 0.05f, 0f);
        g1.Freeze_(true); await Frames(2);
        pd.DebugSetHits(StealthTuning.ChildMaxHits);
        int esc0 = pd.Escapes, miss0 = pd.SkillMisses;
        Input.ActionPress(InputActions.Stealth); Input.ActionPress(InputActions.Embodied); await Frames(3);   // LB held before the grab
        pd.DebugAttack(g1, ThrallAttack.BiteHold); await Frames(1);
        bool grabbed1 = pd.Grabbed && !pd.SkillArmed;
        bool stealthOff = !P.StealthHeld;
        bool passedZone = false;
        for (int i = 0; i < 200 && pd.Grabbed && pd.NeedleDeg < 330f; i++) { await Frame(); passedZone |= pd.NeedleInZone; }
        bool heldNothing = pd.Grabbed && pd.Escapes == esc0 && pd.SkillMisses == miss0 && pd.SkillAttempt == 1 && passedZone && pd.SkillHeldIgnored > 0;
        string hint = P.Hud.Skill.HintText;
        Input.ActionRelease(InputActions.Stealth); Input.ActionRelease(InputActions.Embodied);
        Check(grabbed1 && stealthOff && heldNothing && hint.Contains("release"),
            "v5.6 G1. LB held through a grab never passes or fails the skill check by itself (the needle sweeps through the zone; stealth ends while grabbed)",
            $"grabbed={grabbed1} stealth off={stealthOff} needle passed zone={passedZone} escapes +{pd.Escapes - esc0} misses +{pd.SkillMisses - miss0} held frames ignored={pd.SkillHeldIgnored} hint='{hint}'");
        // the needle runs out -> the second check (Oriid rule); released now, a timed fresh press breaks free
        for (int i = 0; i < 200 && pd.Grabbed && pd.SkillAttempt == 1; i++) await Frame();
        bool second = pd.Grabbed && pd.SkillAttempt == 2 && pd.SkillArmed;
        for (int i = 0; i < 300 && pd.Grabbed && !pd.NeedleInZone; i++) await Frame();
        await Frames(2);
        Input.ActionPress(InputActions.Embodied); Input.ActionPress(InputActions.Stealth); await Frames(1);
        Input.ActionRelease(InputActions.Embodied); Input.ActionRelease(InputActions.Stealth); await Frames(2);
        bool escaped = !pd.Grabbed && pd.Escapes == esc0 + 1;
        Check(second && escaped, "v5.6 G2. Released, then a fresh timed LB press inside the window breaks free",
            $"second check armed={second} escaped={escaped} escapes={pd.Escapes}");
        // a fresh press (not held from before) still works on the first check
        g1.QueueFree(); GrabRules.Reset(); pd.Stop(); await Frames(3);

        // ================================================================ Oriid: Warden balance (parry + counter is not a kill)
        pd.Start(intro: false); await Frames(4);
        FreezeAllBut(pd);
        if (!P.HasBlade) P.Inventory.TryAdd(ItemDatabase.Create(ItemDatabase.GuardBlade));
        { var bl = P.Inventory.Items.FirstOrDefault(i => i.Item.Def.Id == ItemDatabase.GuardBlade)?.Item; if (bl != null) P.Inventory.EquipTo(bl, Remiris.Inventory.EquipSlot.RightHand); }   // v5.7: sword in the right hand
        P.CombatOverride = () => true;   // v5.7: frozen Thralls don't pursue - in combat, LB taps parry
        await Frames(2);
        StealthTuning.Mode = Difficulty.Harsh;
        var wd = EnemyAI.Spawn(_main, "thrall_warden", P.GlobalPosition + FwdK() * 1.3f + Vector3.Up * 0.05f, 0f);
        wd.Blind = true; wd.Freeze_(true); await Frames(3);
        wd.DebugSetStance(EnemyAI.WardenStance.Defense);
        bool hp260 = Near(wd.Health.MaxHealth, 260f, 0.01f);
        bool p1 = await ParryV56(pd, wd);
        bool brokeDefense = wd.Stance == EnemyAI.WardenStance.Offense && wd.GuardBrokenT > 0f;
        float c1 = await StrikeV56(wd);
        bool survives = !wd.Health.IsDead && wd.State != AiState.Dead && Near(wd.Health.Current, 260f - 104f, 0.6f);
        Check(hp260 && p1 && brokeDefense && Near(c1, 104f, 0.6f) && survives,
            "v5.6 W1. A Warden SURVIVES one parry-counter: the parry stuns 1.5 s and breaks its Defense stance, the counter does 2x (104 of 260)",
            $"hp max={wd.Health.MaxHealth} parried={p1} defense broken={brokeDefense} counter dmg={c1:0.0} hp left={wd.Health.Current:0.0}");
        // outside the stun Defense still takes x0.35
        wd.CounterOpenT = 0f; wd.GuardBrokenT = 0f; wd.DebugSetStance(EnemyAI.WardenStance.Defense);
        float hpBefore = wd.Health.Current;
        float defHit = await StrikeV56(wd);
        wd.Health.SetCurrent(hpBefore);
        Check(Near(defHit, 52f * StealthTuning.WardenDefenseDamageMult, 0.6f),
            "v5.6 W2. Outside the stun, Defense stance still cuts a blade hit to x0.35 (18 of 52)", $"defense hit={defHit:0.0}");
        // 2 parry-counters + 1 normal hit kill it
        wd.Health.SetCurrent(wd.Health.MaxHealth); wd.DebugSetStance(EnemyAI.WardenStance.Offense);
        var dmg = new List<float>(); bool aliveBeforeLast = false;
        await ParryV56(pd, wd); dmg.Add(await StrikeV56(wd));
        await ParryV56(pd, wd); dmg.Add(await StrikeV56(wd));
        aliveBeforeLast = !wd.Health.IsDead && Near(wd.Health.Current, 52f, 0.6f);
        if (IsInstanceValid(wd) && !wd.Health.IsDead) dmg.Add(await StrikeV56(wd));
        bool wDead = !IsInstanceValid(wd) || wd.Health.IsDead || wd.State == AiState.Dead;
        Check(aliveBeforeLast && wDead && dmg.Count == 3 && Near(dmg[0], 104f, 0.6f) && Near(dmg[1], 104f, 0.6f),
            "v5.6 W3. A Warden dies to 2 parry-counters (104 + 104) + 1 normal hit (52) = 260",
            $"hits=[{string.Join(", ", dmg.Select(x => x.ToString("0.0")))}] alive at 52 before the last={aliveBeforeLast} dead={wDead}");
        if (IsInstanceValid(wd)) wd.QueueFree();
        // a Pack Hunter still dies to one counter
        var hu = EnemyAI.Spawn(_main, "thrall_pack", P.GlobalPosition + FwdK() * 1.3f + Vector3.Up * 0.05f, 0f);
        hu.Blind = true; hu.Freeze_(true); await Frames(3);
        int ck = P.CounterKills;
        bool hp = await ParryV56(pd, hu);
        await StrikeV56(hu);
        bool hunterDead = (!IsInstanceValid(hu) || hu.Health.IsDead || hu.State == AiState.Dead) && P.CounterKills == ck + 1;
        Check(hp && hunterDead && StealthTuning.ParryCounterKillsHunter && !StealthTuning.ParryCounterKillsWarden && Near(StealthTuning.CounterDamageMult, 2f, 0.001f),
            "v5.6 W4. The counter instant-kill stays for Pack Hunters only: a Hunter still dies to 1 counter",
            $"parried={hp} hunter dead={hunterDead} counter kills +{P.CounterKills - ck}");
        if (IsInstanceValid(hu)) hu.QueueFree();
        P.CombatOverride = null;

        // ================================================================ Festival spare debug jump spawns the attack crowd (claude/festival-spare-polish)
        bool crowdFlag = Remiris.Shared.Constants.SpareJumpAttackCrowd && PrologueDirector.AttackCrowdEnabled;
        pd.StartSpareJump(true); await Frames(30);
        var jc = pd.Crowd;
        bool jumpCrowd = jc != null && IsInstanceValid(jc) && jc.Guards.Count > 0 && jc.Civilians.Count > 0 && pd.Phase == RunPhase.Flee && !pd.SpareJumpCrowd
                         && Flat(P.GlobalPosition - PublicSpareBeat.DownedSpotGuess).Length() < 4f;
        pd.StartSpareJump(false); await Frames(5);
        bool quietJump = (pd.Crowd == null || !IsInstanceValid(pd.Crowd)) && pd.Phase == RunPhase.Flee;
        Check(crowdFlag && jumpCrowd && quietJump,
            "spare jump: the F2 / --festival-spare jump spawns the attack crowd like the full flow (guards + civilians), the kid lands at the spare spot; --spare-quiet keeps the quiet plaza",
            $"tunable={crowdFlag} crowd={jumpCrowd} guards={jc?.Guards.Count} civilians={jc?.Civilians.Count} kid->spot={Flat(P.GlobalPosition - PublicSpareBeat.DownedSpotGuess).Length():0.0} quiet={quietJump}", "mercy");

        // ================================================================ debug HUD hidden by default (F3)
        bool dbgOff = !DebugSettings.DebugHud;
        pd.Stop(); await Frames(3);
        ReleaseAll(); Engine.TimeScale = 1f; GrabRules.Reset(); InputDevice.Reset(); StealthTuning.Mode = Difficulty.Harsh;
        Check(dbgOff, "v5.6 D1. The debug HUD (enemy labels, prologue status, FPS) is hidden by default (F3 toggles, F2 = debug menu)", $"debug hud={DebugSettings.DebugHud}");
        SaveSystem.DeleteAll(); StoryFlags.Clear();
    }
}
