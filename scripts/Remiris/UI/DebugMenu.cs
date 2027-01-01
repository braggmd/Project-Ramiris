using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Field;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.UI;

/// <summary>
/// F2 (Start on a pad) debug overlay. Frees the mouse while open; gameplay input is gated like the inventory.
/// Every toggle writes <see cref="DebugSettings"/> (static, survives scene loads) or calls the player directly, and every
/// button is also a public method so the tests drive the same code paths.
/// </summary>
public partial class DebugMenu : CanvasLayer
{
    public static readonly string[] PlazaCheckpoints = { "Checkpoint_PlazaStart", "Checkpoint_PostAwaken", "Checkpoint_Dais", "Checkpoint_PrologueCP1", "Checkpoint_PrologueCP2" };
    public static readonly string[] YardCheckpoints = { "Checkpoint_YardSpawn", "Checkpoint_YardElements", "Checkpoint_YardTemperature", "Checkpoint_YardParkour", "Checkpoint_YardClimb" };
    public static readonly float[] TimeScales = { 0.25f, 0.5f, 1f, 2f };
    /// <summary>Checkpoint to jump to once the other scene has loaded.</summary>
    public static string PendingCheckpoint;

    PlayerController _p;
    PanelContainer _panel;
    ScrollContainer _scroll;
    Label _status;
    readonly Dictionary<string, Button> _buttons = new();
    readonly List<Label3D> _hiddenWorldLabels = new();
    bool _worldLabelsHidden;
    /// <summary>v6.2.10: upper middle-right (the marked F2 region on a 16:9 frame). Fractions, not a pixel lock.</summary>
    public const float RegionLeft = 0.45f, RegionTop = 0.11f, RegionRight = 0.72f, RegionBottom = 0.60f;
    public bool IsOpen => _panel != null && _panel.Visible;

    public Rect2 PanelRect => _panel?.GetGlobalRect() ?? new Rect2();
    public bool ContainsScreenPoint(Vector2 p) => IsOpen && PanelRect.Grow(2f).HasPoint(p);

    public bool CloseFrontPopup() => false;
    public int Spawned { get; private set; }
    public IReadOnlyDictionary<string, Button> Buttons => _buttons;

    public void Setup(PlayerController p) => _p = p;

    public override void _Process(double delta)
    {
        HideWorldLabels(IsOpen);
        if (!IsOpen || TuningPanel.Instance != null && TuningPanel.Instance.IsOpen) return;
        MenuScroll.Tick(_scroll, Input.GetJoyAxis(0, JoyAxis.RightY), (float)delta);
    }

    /// <summary>World labels draw through a menu. Hide them while F2 is open, then put back the ones that were showing.</summary>
    void HideWorldLabels(bool hide)
    {
        if (hide == _worldLabelsHidden) return;
        _worldLabelsHidden = hide;
        if (hide)
        {
            var root = GetTree()?.Root;
            if (root == null) return;
            foreach (var n in root.FindChildren("*", "Label3D", true, false))
                if (n is Label3D lab && lab.Visible)
                {
                    lab.Visible = false;
                    _hiddenWorldLabels.Add(lab);
                }
        }
        else
        {
            foreach (var lab in _hiddenWorldLabels)
                if (GodotObject.IsInstanceValid(lab)) lab.Visible = true;
            _hiddenWorldLabels.Clear();
        }
    }
    /// <summary>The level the player lives in (main.tscn / plaza root), also when a test harness hosts it.</summary>
    Node LevelRoot => _p?.Owner ?? _p?.GetParent() ?? GetTree().CurrentScene;

    public override void _Ready()
    {
        Layer = 30;
        ProcessMode = ProcessModeEnum.Always;
        _panel = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop, ClipContents = true };
        var sb = new StyleBoxFlat { BgColor = new Color(0.04f, 0.04f, 0.07f, 1f), BorderColor = PolarityVisuals.SealGold };
        sb.SetBorderWidthAll(2); sb.SetContentMarginAll(10);
        _panel.AddThemeStyleboxOverride("panel", sb);
        _panel.AnchorLeft = RegionLeft; _panel.AnchorTop = RegionTop; _panel.AnchorRight = RegionRight; _panel.AnchorBottom = RegionBottom;
        _panel.OffsetLeft = 8; _panel.OffsetTop = 8; _panel.OffsetRight = -8; _panel.OffsetBottom = -8;
        AddChild(_panel);
        _scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
        _scroll.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _panel.AddChild(_scroll);
        var vb = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; vb.AddThemeConstantOverride("separation", 6);
        _scroll.AddChild(vb);
        var title = new Label { Text = "DEBUG  (F2 / Start to close)" };
        title.AddThemeFontSizeOverride("font_size", 18); title.Modulate = PolarityVisuals.SealGold;
        vb.AddChild(title);

        Section(vb, "Players");
        Row(vb, ("P1: you", () => { }, "coop_p1"), ("P2: empty (AI stand-in)", () => { }, "coop_p2"),
            ("Swap: needs a second body (WS1)", () => { }, "coop_swap"));
        if (_buttons.TryGetValue("coop_swap", out var swap))
        {
            swap.Disabled = true;
            swap.Modulate = new Color(0.42f, 0.42f, 0.46f);
        }

        Section(vb, "AI");
        Row(vb, ("AI overlay (F5)", () => Remiris.AI.AiDebugOverlay.Toggle(), "aioverlay"),
            ("Cones: off", () => { DebugSettings.AiCones = !DebugSettings.AiCones; }, "aiconess"),
            ("Brain labels: off", () => { DebugSettings.AiBrainLabels = !DebugSettings.AiBrainLabels; }, "aibrain"),
            ("Yard labels: off", () => { DebugSettings.AiYardLabels = !DebugSettings.AiYardLabels; }, "aiyard"),
            ("All compact: off", () => { DebugSettings.AiAllCompact = !DebugSettings.AiAllCompact; }, "aicompact"));
        Row(vb, ("AI off", () => { DebugSettings.AiOff = !DebugSettings.AiOff; }, "aioff"),
            ("Ignore player", () => { DebugSettings.AiIgnorePlayer = !DebugSettings.AiIgnorePlayer; }, "aiignore"),
            ("Select nearest", () => SelectNearestEnemy(), "aiselect"));
        Row(vb, ("Spawn Thrall", () => SpawnEnemy("thrall"), "thrall"),
            ("Spawn Warden", () => SpawnEnemy("thrall_warden"), "warden"),
            ("Spawn Pack Hunter", () => SpawnEnemy("thrall_pack"), "pack"),
            ("Spawn Hulk", () => SpawnEnemy("thrall_hulk"), "hulk"));
        Row(vb, ("Force morale", () => ForceMorale(), "aimorale"),
            ("Force lapse", () => ForceLapse(), "ailapse"),
            ("Yield spare", () => ForceYield(Remiris.AI.YieldChoice.Spare), "aiyieldspare"),
            ("Yield disarm", () => ForceYield(Remiris.AI.YieldChoice.Disarm), "aiyielddisarm"),
            ("Yield kill", () => ForceYield(Remiris.AI.YieldChoice.Kill), "aiyieldkill"));
        Row(vb, ("Duel tell", () => ForceOrder("duel"), "aiduel"),
            ("Flank", () => ForceOrder("flank"), "aiflank"),
            ("Rally", () => ForceOrder("rally"), "airally"),
            ("Encircle", () => ForceOrder("encircle"), "aiencircle"),
            ("Focus", () => ForceOrder("focus"), "aifocus"),
            ("Regroup", () => ForceOrder("regroup"), "airegroup"),
            ("Harsh burst", () => ForceOrder("burst"), "aiburst"),
            ("Retreat heal", () => ForceOrder("retreat"), "airetreat"));
        Row(vb, ("P5 (later)", () => { }, "aip5"), ("P6 (later)", () => { }, "aip6"), ("P7 (later)", () => { }, "aip7"),
            ("Record (after P6)", () => { }, "airecord"), ("Scrub (after P6)", () => { }, "aiscrub"));
        foreach (var key in new[] { "airally", "aiencircle", "aifocus", "airegroup", "aip5", "aip6", "aip7", "airecord", "aiscrub" })
            if (_buttons.TryGetValue(key, out var stub))
            {
                stub.Disabled = true;
                stub.Modulate = new Color(0.42f, 0.42f, 0.46f);
            }

        Section(vb, "Testing");
        Row(vb, ("Debug Godmode", () => ToggleGodmode(), "godmode"), ("Refill", () => _p?.DebugRefill(), "refill"),
            ("Reset player", () => ResetPlayer(), "resetplayer"), ("Reset bots", () => ResetBots(), "resetbots"), ("Reset world", () => ResetWorld(), "resetworld"));
        Row(vb, ("Roster", () => Remiris.AI.YardActor.PlaceRoster(LevelRoot, _p), "yard74"), ("Bandages", () => _p?.GiveBandages(), "bandage74"),
            ("Max Ramiri Crystal", () => _p?.GiveRamirisCrystal(), "ramiris"),
            ("Child Ramiri Crystal", () => _p?.GiveRamirisCrystal(true), "ramiris_child"),
            ("God mode", () => SetGod(!DebugSettings.GodMode), "god"), ("Unlimited powers", () => SetUnlimited(!DebugSettings.UnlimitedPowers), "powers"),
            ("Infinite stamina", () => SetInfiniteStamina(!DebugSettings.InfiniteStamina), "stamina"), ("Noclip / fly", () => SetNoclip(!DebugSettings.Noclip), "noclip"));
        Row(vb, ("Child mode", () => SetChildMode(!(_p?.ChildMode ?? false)), "child"), ("Difficulty: Harsh", () => CycleDifficulty(), "difficulty"),
            ("HUD on/off", () => ToggleHud(), "hud"), ("Debug HUD (F9)", () => DebugSettings.DebugHud = !DebugSettings.DebugHud, "debughud"));
        Section(vb, "Less used");
        Row(vb, ("Settings... (F4)", () => OpenSettings(), "settings"), ("Open Tuning panel", () => OpenTuning(), "tuning"), ("Spawn dummy", () => SpawnDummy(), "dummy"));
        Row(vb, ("Zone + collision draw", () => SetDebugDraw(!DebugSettings.ZoneDebugDraw), "draw"), ("Sight lines: off", () => SetSightLines(!DebugSettings.SightLines), "sightlines"), ("FPS", () => DebugSettings.ShowFps = !DebugSettings.ShowFps, "fps"));
        Row(vb, ("Spawn cultist", () => SpawnEnemy("cultist"), "cultist"), ("Spawn beast", () => SpawnEnemy("beast"), "beast"),
            ("Spawn handler", () => SpawnEnemy("handler"), "handler"), ("Spawn skirler", () => SpawnEnemy("skirler"), "skirler"), ("Spawn binder", () => SpawnEnemy("binder"), "binder"), ("Clear enemies", () => ClearEnemies(), "clearenemies"),
            ("Spawn teacher", () => Remiris.Debugging.Dbg.Spawn("teacher", (_p?.GlobalPosition ?? Vector3.Zero) + (-(_p?.GlobalBasis.Z ?? Vector3.Forward)) * 3f), "teacher"),
            ("Reset arena", () => Remiris.Debugging.Dbg.Reset("arena"), "resetarena"));
        Row(vb, ("Kid has powers: off", () => SetKidPowers(!DebugSettings.KidHasPowers), "kidpowers"),
            ("Kid adult parkour: off", () => SetKidParkour(!DebugSettings.KidAdultParkour), "kidparkour"),
            ("Debug kit: off", () => SetDebugKit(!DebugSettings.DebugKit), "debugkit"));
        Row(vb, ("default 10s", () => SetEmbodiedDuration(0f), "emb0"), ("5s", () => SetEmbodiedDuration(5f), "emb5"),
            ("30s", () => SetEmbodiedDuration(30f), "emb30"), ("infinite", () => DebugSettings.InfiniteEmbodied = !DebugSettings.InfiniteEmbodied, "embinf"));
        Row(vb, TimeScales.Select(t => ($"x{t}", (Action)(() => SetTimeScale(t)), $"time{t}")).ToArray());
        Row(vb, ("Festival (New Game)", () => Remiris.Story.Campaign.Request(_p, "festival"), "festival"), ("Lockdown, Day 1", () => Remiris.Story.LockdownDay1.Request(_p), "lockdown"));
        Row(vb, ("Act 1 (Ch 1-2)", () => Remiris.Story.Campaign.Request(_p, "1.1"), "act1"), ("Act 2 (Ch 3)", () => Remiris.Story.Campaign.Request(_p, "2.1"), "act2"),
            ("Act 3 (Ch 4)", () => Remiris.Story.Campaign.Request(_p, "3"), "act3"), ("Act 4 (Ch 5)", () => Remiris.Story.Campaign.Request(_p, "4"), "act4"),
            ("Act 5 (Ch 5)", () => Remiris.Story.Campaign.Request(_p, "5"), "act5"), ("Skip objective", () => Remiris.Story.Campaign.Instance?.DebugComplete(), "skipobj"));
        Row(vb, Remiris.Story.Cutscene.Ids().Select(id => ($"Cutscene: {id}", (Action)(() => PlayCutscene(id)), $"cut_{id}")).ToArray());
        Row(vb, ("Story overlay", () => Remiris.Debugging.DevTools.SetOverlay(GetTree(), !Remiris.Debugging.DevTools.OverlayOn), "storyoverlay"),
            ("Save screenshot", () => DevShot(), "devshot"), ("Dump state", () => DevDump(), "devdump"), ("Export story text", () => DevExportStory(), "devstory"),
            ("Check data files", () => DevValidate(), "devvalidate"));
        Row(vb, ("Lunge stun: chance", () => CycleStun(), "stunmode"),
            ("Kill nearest Warden", () => KillNearestWarden(), "killwarden"), ("Noise ring: Auto", () => CycleNoiseRing(), "noisering"),
            ($"Give rocks ({StealthTuning.RockCarryMax})", () => GiveRocks(), "rocks3"), ("Inspect: chance", () => CycleInspect(), "inspect"));
        Row(vb, Remiris.Debugging.ScenarioRunner.AllIds().Select(id => ($"Scenario: {id}", (Action)(() => RunScenario(id)), $"scn_{id}")).ToArray());
        Section(vb, "Element pairs (lock / unlock)");
        Row(vb, Enum.GetValues<ElementPair>().Select(pair => ($"{Elements.Family(pair)}", (Action)(() => TogglePair(pair)), $"pair{pair}")).ToArray());
        Section(vb, "Teleports");
        Row(vb, ("Test room 300 m", () => TeleportTestRoom(), "testroom"));
        Row(vb, PlazaCheckpoints.Select(n => (n.Replace("Checkpoint_", "Plaza: "), (Action)(() => Teleport(n)), n)).ToArray());
        Row(vb, YardCheckpoints.Select(n => (n.Replace("Checkpoint_Yard", "Yard: "), (Action)(() => Teleport(n)), n)).ToArray());
        Row(vb, ("40 m debug room", () => GoDebugRoom(), "debugroom"), ("Room: hub", () => Teleport("Checkpoint_DbgHub"), "Checkpoint_DbgHub"), ("Room: duel ring", () => Teleport("Checkpoint_DbgDuel"), "Checkpoint_DbgDuel"));
        _status = new Label(); _status.AddThemeFontSizeOverride("font_size", 12); _status.Modulate = new Color(0.8f, 0.85f, 0.9f);
        vb.AddChild(_status);

        if (PendingCheckpoint != null) CallDeferred(MethodName.ConsumePending);
        Callable.From(WireNav).CallDeferred();
    }

    /// <summary>Menus overhaul 12/11 (Oriid: "rewire F2 and F3 for controller ... D-pad skips and cycles"). Left / right cycle
    /// round a row; up / down step to the row above or below (wrapping top to bottom); L1 / R1 skip a whole section.</summary>
    void WireNav()
    {
        var rows = _rowList.Where(r => r.Count > 0).ToList();
        for (int r = 0; r < rows.Count; r++)
        {
            var row = rows[r];
            var up = rows[(r - 1 + rows.Count) % rows.Count][0];
            var down = rows[(r + 1) % rows.Count][0];
            for (int i = 0; i < row.Count; i++)
            {
                var b = row[i];
                if (!b.IsInsideTree()) continue;
                b.FocusNeighborLeft = row[(i - 1 + row.Count) % row.Count].GetPath();
                b.FocusNeighborRight = row[(i + 1) % row.Count].GetPath();
                b.FocusNeighborTop = up.GetPath();
                b.FocusNeighborBottom = down.GetPath();
            }
        }
    }

    /// <summary>The section that holds the focused button (-1 none).</summary>
    public int FocusedSection
    {
        get
        {
            var f = GetViewport()?.GuiGetFocusOwner();
            int row = _rowList.FindIndex(r => r.Contains(f as Button));
            if (row < 0) return -1;
            int s = 0;
            for (int i = 0; i < _sectionStarts.Count; i++) if (_sectionStarts[i] <= row) s = i;
            return s;
        }
    }
    public int SectionCount => _sectionStarts.Count;

    /// <summary>Focus the first button of the section <paramref name="dir"/> away (wraps).</summary>
    public void SkipSection(int dir)
    {
        if (_sectionStarts.Count == 0) return;
        int cur = Math.Max(0, FocusedSection);
        for (int k = 1; k <= _sectionStarts.Count; k++)
        {
            int s = Mathf.PosMod(cur + dir * k, _sectionStarts.Count);
            int end = s + 1 < _sectionStarts.Count ? _sectionStarts[s + 1] : _rowList.Count;
            for (int r = _sectionStarts[s]; r < end; r++)
                if (_rowList[r].FirstOrDefault(b => b.IsVisibleInTree() && !b.Disabled) is { } first) { first.GrabFocus(); return; }
        }
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen || e is not InputEventJoypadButton jb || !jb.Pressed || jb.IsEcho()) return;
        if (TuningPanel.Instance != null && TuningPanel.Instance.IsOpen) return;
        if (Input.IsJoyButtonPressed(jb.Device, JoyButton.LeftShoulder) && Input.IsJoyButtonPressed(jb.Device, JoyButton.RightShoulder)) return;   // the L1 + R1 chords
        if (jb.ButtonIndex == JoyButton.RightShoulder) { SkipSection(1); GetViewport().SetInputAsHandled(); }
        else if (jb.ButtonIndex == JoyButton.LeftShoulder) { SkipSection(-1); GetViewport().SetInputAsHandled(); }
    }

    readonly List<List<Button>> _rowList = new();
    readonly List<int> _sectionStarts = new();
    void Section(Container vb, string name)
    {
        _sectionStarts.Add(_rowList.Count);
        var l = new Label { Text = name.ToUpperInvariant() };
        l.AddThemeFontSizeOverride("font_size", 12); l.Modulate = new Color(0.65f, 0.7f, 0.8f);
        vb.AddChild(l);
    }

    void Row(Container vb, params (string label, Action act, string key)[] items)
    {
        var hb = new HFlowContainer(); hb.AddThemeConstantOverride("h_separation", 6); hb.AddThemeConstantOverride("v_separation", 4);
        foreach (var (label, act, key) in items)
        {
            var b = new Button { Text = label, FocusMode = Control.FocusModeEnum.All };
            b.AddThemeFontSizeOverride("font_size", 13);
            b.Pressed += () => { act(); Refresh(); };
            b.AddThemeStyleboxOverride("focus", MenuNav.Frame());   // 12/11: the focused button wears the gold frame
            b.AddThemeColorOverride("font_focus_color", UiKit.Gold);
            hb.AddChild(b);
            _buttons[key] = b;
        }
        vb.AddChild(hb);
        _rowList.Add(hb.GetChildren().OfType<Button>().ToList());
    }

    public void Toggle()
    {
        _panel.Visible = !_panel.Visible;
        if (_panel.Visible) { Refresh(); _buttons.Values.FirstOrDefault()?.GrabFocus(); }   // pads navigate with the D-pad + A
    }

    public void Refresh()
    {
        void Mark(string k, bool on) { if (_buttons.TryGetValue(k, out var b)) b.Modulate = on ? new Color(1f, 0.85f, 0.45f) : Colors.White; }
        Mark("godmode", DebugSettings.GodmodePreset);
        if (_buttons.TryGetValue("godmode", out var gm)) gm.Text = "Debug Godmode";
        Mark("god", DebugSettings.GodMode); Mark("powers", DebugSettings.UnlimitedPowers); Mark("stamina", DebugSettings.InfiniteStamina);
        Mark("draw", DebugSettings.ZoneDebugDraw); Mark("sightlines", DebugSettings.SightLines); Mark("fps", DebugSettings.ShowFps); Mark("debughud", DebugSettings.DebugHud); Mark("noclip", DebugSettings.Noclip);
        if (_buttons.TryGetValue("sightlines", out var sl)) sl.Text = $"Sight lines: {(DebugSettings.SightLines ? "ON" : "off")}";
        if (_buttons.TryGetValue("aiconess", out var cones)) cones.Text = $"Cones: {(DebugSettings.AiCones ? "ON" : "off")}";
        if (_buttons.TryGetValue("aibrain", out var brain)) brain.Text = $"Brain labels: {(DebugSettings.AiBrainLabels ? "ON" : "off")}";
        if (_buttons.TryGetValue("aiyard", out var yard)) yard.Text = $"Yard labels: {(DebugSettings.AiYardLabels ? "ON" : "off")}";
        if (_buttons.TryGetValue("aicompact", out var compact)) compact.Text = $"All compact: {(DebugSettings.AiAllCompact ? "ON" : "off")}";
        if (_buttons.TryGetValue("aioff", out var aioff)) aioff.Text = $"AI off: {(DebugSettings.AiOff ? "ON" : "off")}";
        if (_buttons.TryGetValue("aiignore", out var ignore)) ignore.Text = $"Ignore player: {(DebugSettings.AiIgnorePlayer ? "ON" : "off")}";
        Mark("aiconess", DebugSettings.AiCones); Mark("aibrain", DebugSettings.AiBrainLabels); Mark("aiyard", DebugSettings.AiYardLabels);
        Mark("aicompact", DebugSettings.AiAllCompact); Mark("aioff", DebugSettings.AiOff); Mark("aiignore", DebugSettings.AiIgnorePlayer);
        Mark("aioverlay", Remiris.AI.AiDebugOverlay.IsShown);
        Mark("embinf", DebugSettings.InfiniteEmbodied); Mark("hud", _p?.Hud != null && !_p.Hud.Visible);
        Mark("child", _p?.ChildMode ?? false);
        Mark("emb0", DebugSettings.EmbodiedDurationOverride <= 0f); Mark("emb5", DebugSettings.EmbodiedDurationOverride == 5f); Mark("emb30", DebugSettings.EmbodiedDurationOverride == 30f);
        foreach (var t in TimeScales) Mark($"time{t}", Mathf.IsEqualApprox(DebugSettings.TimeScale, t));
        if (_p != null) foreach (var pair in Enum.GetValues<ElementPair>())
            {
                Mark($"pair{pair}", !_p.Caster.PairUnlocked(pair));
                _buttons[$"pair{pair}"].Text = $"{Elements.Family(pair)}: {(_p.Caster.PairUnlocked(pair) ? "unlocked" : "LOCKED")}";
            }
        if (_buttons.TryGetValue("kidpowers", out var kp)) kp.Text = $"Kid has powers: {(DebugSettings.KidHasPowers ? "ON" : "off")}";
        if (_buttons.TryGetValue("debugkit", out var dk)) dk.Text = $"Debug kit: {(DebugSettings.DebugKit ? "ON" : "off")}";
        if (_buttons.TryGetValue("kidparkour", out var kk)) kk.Text = $"Kid adult parkour: {(DebugSettings.KidAdultParkour ? "ON" : "off")}";
        if (_buttons.TryGetValue("difficulty", out var db)) db.Text = $"Difficulty: {StealthTuning.Mode}";
        if (_buttons.TryGetValue("noisering", out var nb)) nb.Text = $"Noise ring: {Remiris.Core.GameSettings.Describe("noise_ring")}";
        if (_buttons.TryGetValue("inspect", out var ib)) ib.Text = $"Inspect: {(StealthTuning.ForceInspect == null ? "chance" : StealthTuning.ForceInspect.Value ? "always" : "never")}";
        Mark("difficulty", StealthTuning.Mode != StealthTuning.Difficulties[0].Id);
        _status.Text = $"Sprint {Remiris.Core.GameSettings.Describe("sprint_mode")}  Embodiment {Remiris.Core.GameSettings.Describe("embodied_mode")}  primary {Remiris.Core.GameSettings.PrimaryHand}\n" + $"Embodied {(DebugSettings.InfiniteEmbodied ? "infinite" : DebugSettings.EmbodiedDurationOverride > 0 ? $"{DebugSettings.EmbodiedDurationOverride:0}s" : "10s")}" +
                       $"   time x{DebugSettings.TimeScale}   spawned {Spawned}   enemies {EnemiesSpawned}\nCollision draw only shows shapes created after it is switched on (Godot limit).";
    }

    // ---------------------------------------------------------------- actions (public for tests)
    /// <summary>v5.5: Harsh (default) / Easier - the same setting as the Settings row (saved).</summary>
    public void CycleDifficulty() => Remiris.Core.GameSettings.SetIndex("difficulty",
        (System.Array.FindIndex(StealthTuning.Difficulties, x => x.Id == StealthTuning.Mode) + 1) % StealthTuning.Difficulties.Length);
    public void CycleNoiseRing() => Remiris.Core.GameSettings.SetIndex("noise_ring", (Remiris.Core.GameSettings.NoiseRingMode + 1) % 3);
    public void CycleInspect() => StealthTuning.ForceInspect = StealthTuning.ForceInspect == null ? true : StealthTuning.ForceInspect.Value ? false : null;
    public void GiveRocks() => _p?.GiveRocks(StealthTuning.RockCarryMax);

    /// <summary>v5.7 Child mode options: the kid casts (off by default).</summary>
    public void SetKidPowers(bool on) { DebugSettings.KidHasPowers = on; _p?.Post($"Kid has powers: {(on ? "ON" : "off")}"); Refresh(); }
    /// <summary>PROTOTYPE [GUESS]. F2 <c>DebugKit</c>. On loads <see cref="Inventory.InventoryComponent.LoadDebugKit"/> now and at the next start.</summary>
    public void SetDebugKit(bool on)
    {
        DebugSettings.DebugKit = on;
        if (on) _p?.Inventory.LoadDebugKit();
        _p?.Post($"Debug kit: {(on ? "ON" : "off")}");
        Refresh();
    }
    /// <summary>v5.7 Child mode options: adult parkour for the kid body.</summary>
    void PlayCutscene(string id)
    {
        if (GetTree().CurrentScene?.GetNodeOrNull("Signs") == null) { Remiris.Story.Cutscene.Pending = id; _p?.Post("Loading the Lumen Ring..."); SceneSwitcher.Instance?.Load(SceneSwitcher.PlazaPath); return; }
        if (IsOpen) Toggle();
        _ = Remiris.Story.Cutscene.Play(GetTree().CurrentScene, _p, id);
    }
    void DevShot() { string path = $"user://dev/shot_{Time.GetDatetimeStringFromSystem().Replace(":", "").Replace("-", "")}.png"; if (IsOpen) Toggle(); Callable.From(async () => { await ToSignal(GetTree().CreateTimer(0.3), SceneTreeTimer.SignalName.Timeout); var e = Remiris.Debugging.DevTools.SaveShot(GetTree(), path); _p?.Post(e == Error.Ok ? "Saved " + ProjectSettings.GlobalizePath(path) : "Screenshot failed: " + e); }).CallDeferred(); }
    void DevDump() { const string path = "user://dev/state.json"; _p?.Post(Remiris.Debugging.DevTools.WriteState(GetTree(), path) ? "Wrote " + ProjectSettings.GlobalizePath(path) : "State dump failed"); }
    void DevExportStory() { const string path = "user://story_export.json"; _p?.Post(Remiris.Debugging.DevTools.ExportStory(path) ? "Wrote " + ProjectSettings.GlobalizePath(path) : "Story export failed"); }
    void DevValidate() { var e = Remiris.Debugging.DevTools.ValidateData(); _p?.Post(e.Count == 0 ? "Data files OK" : $"{e.Count} problem(s): {e[0]}"); foreach (var x in e) GD.PrintErr("[data] " + x); }

    public void SetKidParkour(bool on) { DebugSettings.KidAdultParkour = on; _p?.ApplyKidParkour(); _p?.Post($"Kid adult parkour: {(on ? "ON" : "off")}"); Refresh(); }

    /// <summary>v5.4 lore test: kill the Warden nearest the player (its chained Hulk breaks the leash and rampages).</summary>
    public void KillNearestWarden()
    {
        if (_p == null) return;
        var w = GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>().Where(e => e.Kind == EnemyAI.ThrallKind.Warden && e.State != AiState.Dead)
            .OrderBy(e => e.GlobalPosition.DistanceTo(_p.GlobalPosition)).FirstOrDefault();
        if (w == null) { _p.Post("No Warden alive"); return; }
        w.Health.Damage(1e6f, _p);
        _p.Post($"Killed {w.Name} - its Hulk breaks the chain");
    }

    struct GodmodeSnap
    {
        public bool God, Unlimited, Stamina, Embodied, Child;
        public float EmbodiedDur, Stam, Energy, Mag;
        public int Spares;
    }
    static GodmodeSnap _godSnap;

    /// <summary>F1 and the F2 row. The same call either way. Turning it off restores the temporary cheats and the body, and leaves pairs unlocked.</summary>
    public void ToggleGodmode()
    {
        if (DebugSettings.GodmodePreset) DisableGodmode();
        else EnableGodmode();
        Refresh();
    }

    void EnableGodmode()
    {
        if (DebugSettings.GodmodePreset || _p == null) return;
        _godSnap = new GodmodeSnap
        {
            God = DebugSettings.GodMode,
            Unlimited = DebugSettings.UnlimitedPowers,
            Stamina = DebugSettings.InfiniteStamina,
            Embodied = DebugSettings.InfiniteEmbodied,
            EmbodiedDur = DebugSettings.EmbodiedDurationOverride,
            Child = _p.ChildMode,
            Stam = _p.Stamina.Current,
            Energy = _p.Energy.Energy,
            Mag = _p.Energy.MagazineCharge,
            Spares = _p.Energy.SpareMagazines,
        };
        DebugSettings.GodmodePreset = true;
        DebugSettings.GodMode = true;
        DebugSettings.UnlimitedPowers = true;
        DebugSettings.InfiniteStamina = true;
        DebugSettings.InfiniteEmbodied = true;
        _p.Stamina.Refill();
        _p.Energy.DebugFillHeld();
        if (_p.ChildMode) _p.SetChildMode(false);
        foreach (var pair in Enum.GetValues<ElementPair>())
            _p.Caster.SetPairLocked(pair, false);
        _p.Post("Debug Godmode ON");
    }

    void DisableGodmode()
    {
        if (!DebugSettings.GodmodePreset || _p == null) return;
        DebugSettings.GodmodePreset = false;
        DebugSettings.GodMode = _godSnap.God;
        DebugSettings.UnlimitedPowers = _godSnap.Unlimited;
        DebugSettings.InfiniteStamina = _godSnap.Stamina;
        DebugSettings.InfiniteEmbodied = _godSnap.Embodied;
        DebugSettings.EmbodiedDurationOverride = _godSnap.EmbodiedDur;
        _p.Stamina.DebugSet(_godSnap.Stam);
        _p.Energy.DebugRestoreHeld(_godSnap.Energy, _godSnap.Mag, _godSnap.Spares);
        if (_p.ChildMode != _godSnap.Child) _p.SetChildMode(_godSnap.Child);
        _p.Post("Debug Godmode OFF");
    }

    public void SetGod(bool on) { DebugSettings.GodMode = on; _p?.Post($"God mode {(on ? "ON" : "OFF")}"); }
    public void SetUnlimited(bool on) { DebugSettings.UnlimitedPowers = on; _p?.Post($"Unlimited powers {(on ? "ON" : "OFF")}"); }
    public void SetInfiniteStamina(bool on) { DebugSettings.InfiniteStamina = on; if (on) _p?.Stamina.Refill(); }
    public void SetTimeScale(float t) { DebugSettings.TimeScale = t; Engine.TimeScale = t; _p?.Post($"Time x{t}"); }
    public void SetNoclip(bool on) { DebugSettings.Noclip = on; _p?.Post($"Noclip {(on ? "ON - Space up, C down" : "OFF")}"); }
    public void SetEmbodiedDuration(float s) { DebugSettings.EmbodiedDurationOverride = s; DebugSettings.InfiniteEmbodied = false; }
    public void OpenSettings() { if (_p != null) CallDeferred(MethodName.DeferredSettings); }
    public void OpenTuning() { _p?.TuningUi?.Open(); if (IsOpen) Toggle(); }
    void DeferredSettings() { if (_p != null && !_p.SettingsOpen) _p.ToggleSettings(); }
    public void ToggleHud() { if (_p?.Hud != null) _p.Hud.Visible = !_p.Hud.Visible; }
    public void SetDebugDraw(bool on)
    {
        DebugSettings.ZoneDebugDraw = on;
        GetTree().DebugCollisionsHint = on;
    }
    /// <summary>v7.1 world lines. Default off. They draw the last sight result. They do not decide it.</summary>
    public void SetSightLines(bool on) { DebugSettings.SightLines = on; _p?.Post($"Sight lines {(on ? "ON" : "off")}"); }
    public void TogglePair(ElementPair pair)
    {
        bool lockIt = _p.Caster.PairUnlocked(pair);
        _p.Caster.SetPairLocked(pair, lockIt);
        _p.Post($"{Elements.Family(pair)} pair {(lockIt ? "locked" : "unlocked")}");
    }

    public Node3D SpawnDummy()
    {
        if (_p == null) return null;
        var d = EngineCalls.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<Node3D>();
        Spawned++;
        d.Name = $"SpawnedDummy{Spawned}";
        var fwd = -_p.GlobalBasis.Z; fwd.Y = 0f;
        var scene = LevelRoot;
        scene.AddChild(d);
        d.GlobalPosition = _p.GlobalPosition + fwd.Normalized() * 3f + Vector3.Up * 0.05f;
        _p.Post($"Spawned {d.Name}");
        return d;
    }

    // ---------------------------------------------------------------- v5.2 Prologue / enemy AI
    public int EnemiesSpawned { get; private set; }
    int _spawnCycle;
    public void SetChildMode(bool on) => _p?.SetChildMode(on);
    /// <summary>v6: play one scenario in game (same runner as headless; results posted on screen).</summary>
    public void RunScenario(string id) { Remiris.Debugging.ScenarioRunner.PendingInGame = id; GetTree().ChangeSceneToFile(Remiris.Debugging.ScenarioRunner.ScenePath); }
    /// <summary>v6: load the Debug Room (hub + duel ring).</summary>
    public void GoDebugRoom() { PendingCheckpoint = "Checkpoint_DbgHub"; if (SceneSwitcher.Instance != null) SceneSwitcher.Instance.Load(Remiris.Debugging.DebugRoom.ScenePath); else GetTree().ChangeSceneToFile(Remiris.Debugging.DebugRoom.ScenePath); }
    /// <summary>v5.3: lunge stun = chance (40 %, always when sprinting) -> always -> never -> chance.</summary>
    public void CycleStun()
    {
        GrabRules.ForceStun = GrabRules.ForceStun == null ? true : GrabRules.ForceStun == true ? false : null;
        string t = GrabRules.ForceStun == null ? "chance" : GrabRules.ForceStun == true ? "always" : "never";
        if (_buttons.TryGetValue("stunmode", out var b)) b.Text = $"Lunge stun: {t}";
        _p?.Post($"Lunge stun: {t}");
    }

    /// <summary>Plaza: cycles the four EnemySpawn_* markers. Yard (or a level without them): 6 m in front of the player.</summary>
    public EnemyAI SpawnEnemy(string defId)
    {
        if (_p == null) return null;
        var scene = LevelRoot;
        var spawns = (scene.GetNodeOrNull("Markers")?.GetChildren() ?? new Godot.Collections.Array<Node>())
            .OfType<Node3D>().Where(n => n.Name.ToString().StartsWith("EnemySpawn_")).ToList();
        Vector3 at; float yaw;
        if (spawns.Count > 0)
        {
            var m = spawns[_spawnCycle++ % spawns.Count];
            at = m.GlobalPosition;
            var to = _p.GlobalPosition - at; yaw = Mathf.Atan2(-to.X, -to.Z);
        }
        else
        {
            var fwd = -_p.GlobalBasis.Z; fwd.Y = 0f; fwd = fwd.Normalized();
            at = _p.GlobalPosition + fwd * 6f;
            yaw = Mathf.Atan2(fwd.X, fwd.Z);
        }
        var e = EnemyAI.Spawn(scene, defId, at, yaw);
        e.Target = _p;
        DebugSettings.AiFocusId = (ulong)e.GetInstanceId();
        EnemiesSpawned++;
        _p.Post($"Spawned {e.Def.Name} ({(spawns.Count > 0 ? "spawn marker" : "in front of you")})");
        return e;
    }

    public EnemyAI FocusedEnemy()
    {
        if (DebugSettings.AiFocusId == 0) return null;
        foreach (var n in GetTree().GetNodesInGroup("enemy"))
            if (n is EnemyAI e && (ulong)e.GetInstanceId() == DebugSettings.AiFocusId) return e;
        return null;
    }

    public void SelectNearestEnemy()
    {
        if (_p == null) return;
        EnemyAI best = null;
        float bd = 1e9f;
        foreach (var n in GetTree().GetNodesInGroup("enemy"))
            if (n is EnemyAI e && e.State != AiState.Dead)
            {
                float d = e.GlobalPosition.DistanceTo(_p.GlobalPosition);
                if (d < bd) { bd = d; best = e; }
            }
        if (best != null) DebugSettings.AiFocusId = (ulong)best.GetInstanceId();
    }

    int _moraleStep;

    public void ForceMorale()
    {
        var e = FocusedEnemy();
        if (e == null) return;
        _moraleStep = (_moraleStep + 1) % 4;
        (float seen, float own) = _moraleStep switch
        {
            0 => (1.4f, 1f),
            1 => (1.0f, 1f),
            2 => (0.7f, 1f),
            _ => (0.2f, 1f),
        };
        Remiris.AI.LiveBrain.SetScare(e, seen, own, 0f);
    }

    public bool ForceLapse()
    {
        var e = FocusedEnemy();
        if (e == null) return false;
        return Remiris.AI.LiveBrain.ForceLapse(e);
    }

    public bool ForceYield(Remiris.AI.YieldChoice choice)
    {
        var e = FocusedEnemy();
        if (e == null) return false;
        return Remiris.AI.LiveBrain.Offer(e, choice);
    }

    public void ForceOrder(string order)
    {
        var e = FocusedEnemy();
        if (e == null) return;
        Remiris.AI.LiveBrain.Command(e, order);
    }

    public int ClearEnemies()
    {
        int n = 0;
        foreach (var e in GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>())
            if (!e.Def.IsThrall && !e.IsHandler) { e.QueueFree(); n++; }
        _p?.Post($"Cleared {n} enemies");
        return n;
    }

    /// <summary>Jump to a named Checkpoint_* marker; loads the plaza or the yard first when it lives in the other scene.</summary>
    public bool Teleport(string checkpoint)
    {
        var scene = LevelRoot;
        var marker = scene?.FindChild(checkpoint, true, false) as Node3D;
        if (marker != null && _p != null)
        {
            _p.TeleportTo(marker.GlobalPosition, marker.GlobalRotation.Y);
            _p.Post($"Teleported to {checkpoint.Replace("Checkpoint_", "")}");
            return true;
        }
        var path = checkpoint == "TestRoomPad" ? SceneSwitcher.TestGroundsPath
            : PlazaCheckpoints.Contains(checkpoint) ? SceneSwitcher.PlazaPath
            : checkpoint.StartsWith("Checkpoint_Dbg") ? Remiris.Debugging.DebugRoom.ScenePath
            : SceneSwitcher.YardPath;
        PendingCheckpoint = checkpoint;
        if (SceneSwitcher.Instance != null) SceneSwitcher.Instance.Load(path); else GetTree().ChangeSceneToFile(path);
        return false;
    }

    /// <summary>Load the enclosed 300 m test room and stand on its setup pad.</summary>
    public bool TeleportTestRoom()
    {
        var room = LevelRoot?.GetNodeOrNull<Remiris.Debugging.TestRoom>("TestRoom");
        if (room != null && room.GetNodeOrNull("Shell") != null)
        {
            PendingCheckpoint = null;
            room.ResetPlayer();
            _p?.Post("Test room");
            return true;
        }
        PendingCheckpoint = "TestRoomPad";
        if (SceneSwitcher.Instance != null) SceneSwitcher.Instance.Load(SceneSwitcher.TestGroundsPath);
        else GetTree().ChangeSceneToFile(SceneSwitcher.TestGroundsPath);
        return false;
    }

    public void ResetPlayer() => (LevelRoot?.GetNodeOrNull<Remiris.Debugging.TestRoom>("TestRoom") ?? Remiris.Debugging.TestRoom.Live)?.ResetPlayer();
    public int ResetBots() => (LevelRoot?.GetNodeOrNull<Remiris.Debugging.TestRoom>("TestRoom") ?? Remiris.Debugging.TestRoom.Live)?.ResetBots() ?? 0;
    public bool ResetWorld() => (LevelRoot?.GetNodeOrNull<Remiris.Debugging.TestRoom>("TestRoom") ?? Remiris.Debugging.TestRoom.Live)?.ResetWorld() ?? false;

    void ConsumePending()
    {
        var c = PendingCheckpoint; PendingCheckpoint = null;
        if (c == "TestRoomPad") { TeleportTestRoom(); return; }
        if (c != null) Teleport(c);
    }
}
