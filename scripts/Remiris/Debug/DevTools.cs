using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Debugging;

/// <summary>
/// Launch switches that let a person or an AI agent look at the running game without playing it by hand (docs/dev/).
///   --shot=PATH            save one PNG of the screen, then quit (needs a display; use scripts/dev/shot.sh on a server)
///   --shot-after=SECONDS   wait this long first (default Constants.DevShotAfterSeconds)
///   --shot-clean           hide the HUD, cards and menus in the picture
///   --shot-fast            draw only the last half second before the picture (no GPU: several times sooner; run Godot with --fixed-fps 60)
///   --dump-state=PATH      write the game state as JSON, then quit (works headless)
///   --dump-after=SECONDS   wait this long first (default Constants.DevDumpAfterSeconds)
///   --dev                  show the developer-only bits in normal play (Remiris.Core.DevFlag; also REMIRIS_DEV=1)
///   --open-ui=SCREEN       with --shot: open pause, pack, map, skills, foci, casts, notebook or inventory a second before the picture
///   --new-game             start as NEW GAME does (the Festival opening), for pictures of the first minutes
///   --save-bot[=REPORT]    with --new-game: save, fight-save, quick save, wait, boss Retreat, Remember and Clean load, checked
///   --crash-bot[=REPORT]   with --new-game: visit, talk to and rough-handle every person through the chapters, list errors and hitches
///   --campaign-bot         finish every campaign objective and pick the first option on every card
///   --bot-hold-cards       with --campaign-bot: leave the first card or talk up (pictures)
///   --cutscene=ID          play data/cutscenes/ID.json in the plaza
///   --export-story=PATH    write every story card and bark as an editable override file, then quit
///   --cutscene-hold=N      with --cutscene: jump to shot N and freeze there (for staging and pictures)
///   --clock=HOUR           start the city clock at this hour (0-24), e.g. --chapter=3 --clock=22
///   --weather=KIND         hold the weather: clear, rain, fog or storm
///   --labyrinth-gating     a power cannot be cast until its labyrinth (King's Trial) is cleared
///   --wards                trial: Cult casters wear a power ward; a clean parry gives a free cast
///   --director             turns on the street director trial and its overlay on the Ring (Act 3 board)
///   --access-test          systems 12/02: the ACCESS settings tab, Voice / Interface buses, trigger rebinding, toggles; quits 0 or 1
///   --validate-data        check every cutscene and story override file, print the problems, quit with 0 or 1
///   --stay                 with --shot or --dump-state: do not quit afterwards
/// All of them go after "--" on the godot command line, next to --chapter=, --trial= and --lockdown.
/// </summary>
public static class DevTools
{
    public static string ShotPath = "", DumpPath = "";
    public static bool ShotFast, ShotClean;
    public static float ShotAfter = Constants.DevShotAfterSeconds, DumpAfter = Constants.DevDumpAfterSeconds;
    public static bool Toon;
    public static int ToonConverted;
    static float _toonT;
    static bool _toonDusk;
    public static bool Bot, Stay, OverlayOn;
    /// <summary>--open-ui=pause|pack|map|skills|notebook|inventory: open that screen a second before --shot (pictures of menus in play).</summary>
    public static string OpenUi = "";
    static bool _uiOpened;
    /// <summary>--bot-hold-cards: with --campaign-bot, walk on but leave the first talk or card up (for pictures of it).</summary>
    public static bool HoldCards;
    public static int BotSteps { get; private set; }
    static float _t, _botT;
    static bool _shotDone, _dumpDone, _validate;
    static CanvasLayer _overlay;
    static Label _overlayText;

    public static void Boot(SceneTree tree)
    {
        Remiris.Levels.PyreKit.Register();
        FightBot.Boot();   // v10: --fight-bot plays the quest route's fights
        BlockBot.Boot();    // 12/30: --block-bot plays the rebuilt blocks from dead to full
        BlockShots.Boot();  // 12/30: --block-shots=DIR takes the same pictures of every rebuilt block and break-in
        NightBot.Boot();    // 12/30: --night-bot crosses the patrolled streets after curfew
        StreetBot.Boot();   // 12/29: --street-bot fights the street packs one by one
        PadWalk.Boot();   // 12/16: --pad-walk plays New Game's Festival with a controller only
        CrashBot.Boot();   // v10 crash hunt (12/11): --crash-bot handles every person roughly through New Game
        SaveBot.Boot();   // 12/13 saves lane: --save-bot runs every save and load path through real reloads
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            if (a.StartsWith("--shot=")) ShotPath = a.Substring(7);
            if (a == "--shot-fast") ShotFast = true;
            if (a == "--shot-clean") ShotClean = true;
            if (a.StartsWith("--shot-after=") && float.TryParse(a.Substring(13), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var s)) ShotAfter = s;
            if (a.StartsWith("--dump-state=")) DumpPath = a.Substring(13);
            if (a.StartsWith("--dump-after=") && float.TryParse(a.Substring(13), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d)) DumpAfter = d;
            if (a == "--campaign-bot") Bot = true;
            if (a.StartsWith("--open-ui=")) OpenUi = a["--open-ui=".Length..];
            if (a == "--bot-hold-cards") HoldCards = true;
            if (a == "--stay") Stay = true;
            if (a == "--validate-data") _validate = true;
            if (a == "--access-test") Remiris.Tests.AccessibilityTest.Start(tree);
            if (a == "--labyrinth-gating") Labyrinths.Gating = true;
            if (a == "--director") StreetDirector.Enabled = true;
            if (a == "--law") Law.Enabled = true;
            if (a == "--toon") Toon = true;
            if (a == "--ending-places") Campaign.EndingsAtPlaces = true;
            if (a == "--no-ending-places") Campaign.EndingsAtPlaces = false;   // design audit 12/16: places are on by default
            if (a == "--labyrinth-rooms") Campaign.LabyrinthRooms = true;
            if (a.StartsWith("--quest-skip-to=")) Campaign.QuestSkipTo = a["--quest-skip-to=".Length..];
            if (a.StartsWith("--slice-from=")) Campaign.QuestFrom = a["--slice-from=".Length..];
            if (a == "--slice") Campaign.QuestRoute = Campaign.SliceRingRoute;   // 12/29: the two-hour slice
            if (a == "--slice-next") { Campaign.QuestRoute = Campaign.SliceNextRoute; if (Campaign.QuestFrom.Length == 0) Campaign.QuestFrom = Campaign.SliceNextFrom; }   // 12/30: the first job after the oath
            if (a == "--quest-campaign") Campaign.QuestRoute = "slice_v1";
            if (a == "--quest-demo") Campaign.QuestDemoPace = Constants.QuestDemoCardSeconds;
            if (a.StartsWith("--quest-demo=") && float.TryParse(a["--quest-demo=".Length..], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var qd)) Campaign.QuestDemoPace = qd;
            if (a.StartsWith("--quest-campaign=")) Campaign.QuestRoute = a["--quest-campaign=".Length..];
            if (a == "--wards") Remiris.AI.EnemyWard.Enabled = true;
            if (a.StartsWith("--clock=") && float.TryParse(a.Substring(8), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float hr)) Remiris.World.CityClock.StartOverride = (int)(hr * 60f);
            if (a.StartsWith("--weather=") && System.Enum.TryParse<Remiris.World.WeatherKind>(a.Substring(10), true, out var wk)) Remiris.World.Weather.Forced = wk;
            if (a.StartsWith("--zone=") && System.Enum.TryParse<Remiris.World.ClimateZone>(a.Substring(7), true, out var cz)) Remiris.World.Weather.ForcedZone = cz;   // v9 weather: stage a climate zone
            if (a == "--no-world-weather") Remiris.World.Weather.WorldOn = false;
            if (a == "--no-sound-runtime") Remiris.Audio.SoundManager.AutoOn = false;
            if (a.StartsWith("--export-story=")) { bool ok = ExportStory(a.Substring(15)); GD.Print(ok ? "[story] exported" : "[story] export FAILED"); tree.Quit(ok ? 0 : 1); }
            if (a.StartsWith("--cutscene-hold=") && int.TryParse(a.Substring(16), out var hs)) Cutscene.HoldShot = hs;
            if (a.StartsWith("--cutscene=")) { Cutscene.Pending = a.Substring(11); SceneSwitcher_LoadPlaza(); }
        }
        if (_validate)
        {
            var errors = ValidateData();
            foreach (var e in errors) GD.PrintErr("[data] " + e);
            GD.Print($"[data] {(errors.Count == 0 ? "OK" : errors.Count + " problem(s)")}: {Cutscene.Ids().Count()} cutscene file(s), {StoryDraft.OverrideCount} story override(s)");
            tree.Quit(errors.Count == 0 ? 0 : 1);
        }
    }

    static void SceneSwitcher_LoadPlaza() => Remiris.Core.SceneSwitcher.Instance?.CallDeferred(Remiris.Core.SceneSwitcher.MethodName.Load, Remiris.Core.SceneSwitcher.PlazaPath);

    /// <summary>Every problem in the data files a non-coder can edit. Empty = all good.</summary>
    public static List<string> ValidateData()
    {
        var errors = new List<string>();
        foreach (var id in Cutscene.Ids()) Cutscene.Load(id, errors);
        foreach (var id in Dialogue.Ids()) Dialogue.Load(id, errors);
        foreach (var id in BossData.Ids()) BossData.Load(id, errors);
        errors.AddRange(Remiris.Systems.SystemsData.Validate());
        QuestLog.Load(errors);
        EndingPlaces.Load(errors);
        errors.AddRange(QuestText.Load());
        errors.AddRange(StoryFeeds.Load());
        var sliceRoute = QuestData.LoadRoute("slice_v1", new List<string>());
        if (sliceRoute != null) foreach (var q in sliceRoute.Quests) if (QuestText.For(q) == null) errors.Add($"journal text: slice quest {q} has no entry in data/text/journal*.json");
        var questIds = new HashSet<string>(QuestLog.All.Keys); var talkIds = new HashSet<string>(Dialogue.Ids());
        foreach (var route in QuestData.Ids(QuestData.RouteFolder)) QuestData.LoadRoute(route, errors, questIds, talkIds);
        foreach (var route in Remiris.Coop.CoopRoute.Names()) Remiris.Coop.CoopRoute.Load(route, errors);   // v9 co-op QA routes
        errors.AddRange(StoryDraft.LoadOverrides());
        errors.AddRange(StoryLint.Check());
        return errors;
    }

    const float PilotStep = 1f / 60f;
    static float _pilotT;
    public static void Tick(SceneTree tree, float dt)
    {
        _t += dt;
        CitySurvey.Tick(tree, dt); BlockWays.Tick(tree, dt); CityWalk.Tick(tree, dt); CityTraps.Tick(tree, dt); DayBot.Tick(tree, dt); DayBot.Tick(tree, dt);
        // needs --fixed-fps 60, or undrawn frames pass too fast to count; GPU particles would not advance while it is off
        if (ShotFast && ShotPath.Length > 0) RenderingServer.RenderLoopEnabled = _t >= ShotAfter - 0.5f;
        if (ShotClean && ShotPath.Length > 0 && _t >= ShotAfter - 0.2f) foreach (var n in tree.Root.FindChildren("*", "CanvasLayer", true, false)) if (n is CanvasLayer c) c.Visible = false;
        if (OpenUi != "" && !_uiOpened && _t >= ShotAfter - 1.2f && FindPlayer(tree) is { } up)
        {
            _uiOpened = true;
            var pm = up.PauseUi;
            switch (OpenUi)
            {
                case "pause": pm?.Open(); break;
                case "pack": pm?.Open(); pm?.OpenPack(); break;
                case "block": pm?.BlockUi?.Open(up, "tallow_lane", "n2"); break;   // with --block-demo=N
                case "map":   // --map-look=dustveil or --map-look=dustveil/kiln_court: up close
                    pm?.Open(); pm?.MapUi?.Open();
                    if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--map-look="))?["--map-look=".Length..].Split('/') is { } look) pm?.MapUi?.Look(look[0], look.Length > 1 ? look[1] : "");
                    break;
                case "skills": pm?.Open(); pm?.SkillsUi?.Open(); break;
                case "casts": pm?.Open(); pm?.SkillsUi?.Open(); pm?.SkillsUi?.OpenFoci(); pm?.SkillsUi?.FociUi?.OpenCast(); break;
                case "foci": pm?.Open(); pm?.SkillsUi?.Open(); pm?.SkillsUi?.OpenFoci(); break;
                case "notebook": pm?.Open(); pm?.NotebookUi?.Open(); break;
                case "inventory": up.Hud?.Inventory?.Open(); break;
            }
        }
        if (Cutscene.Pending != null && tree.CurrentScene?.GetNodeOrNull("Signs") != null && Remiris.Levels.PlazaBoot.Instance != null)
        {
            var id = Cutscene.Pending; Cutscene.Pending = null;
            _ = Cutscene.Play(tree.CurrentScene, FindPlayer(tree), id);
        }
        if (Bot) BotTick(dt);
        // 12/31: a person's hands don't get quicker on a faster screen, so the bot moves 60 times a second at most
        _pilotT += dt;
        if (_pilotT >= PilotStep * 0.98f) { FightBot.Active?.Tick(tree, Mathf.Max(PilotStep, dt)); _pilotT = Mathf.Clamp(_pilotT - PilotStep, 0f, PilotStep * 0.9f); }
        StreetBot.Active?.Tick(tree, dt);
        BlockBot.Active?.Tick(tree, dt);
        BlockShots.Active?.Tick(tree, dt);
        NightBot.Active?.Tick(tree, dt);
        PadWalk.Active?.Tick(tree, dt);
        CrashBot.Active?.Tick(tree, dt);
        SaveBot.Active?.Tick(tree, dt);
        if (OverlayOn || _overlay != null) OverlayTick(tree);
        // --toon (old name): the art kit's grounded material look (12/09, no toon bands) and dusk light, put on whatever scene is running, re-applied as things spawn
        if (Toon && tree.CurrentScene != null)
        {
            _toonT -= dt;
            if (_toonT <= 0f)
            {
                _toonT = 1f;
                ToonConverted += Remiris.Art.ToonKit.Apply(tree.CurrentScene);
                if (!_toonDusk) { Remiris.Art.ToonKit.UseDusk(tree.CurrentScene); _toonDusk = true; }
            }
        }
        // 12/29: --shot-fast draws nothing until just before the picture (a machine with no graphics card spends its time on
        // frames nobody sees). Needs --fixed-fps 60, and is not for pictures of GPU particles, which only move on drawn frames.
        if (ShotPath.Length > 0 && !_shotDone && _t >= ShotAfter)
        {
            _shotDone = true;
            var err = SaveShot(tree, ShotPath);
            GD.Print(err == Error.Ok ? $"[shot] saved {ShotPath}" : $"[shot] FAILED ({err}); a picture needs a display, see scripts/dev/shot.sh");
            if (!Stay && DumpPath.Length == 0) tree.Quit(err == Error.Ok ? 0 : 1);
        }
        if (DumpPath.Length > 0 && !_dumpDone && _t >= DumpAfter && (ShotPath.Length == 0 || _shotDone))
        {
            _dumpDone = true;
            bool ok = WriteState(tree, DumpPath);
            GD.Print(ok ? $"[state] wrote {DumpPath}" : $"[state] FAILED to write {DumpPath}");
            if (!Stay) tree.Quit(ok ? 0 : 1);
        }
    }

    public static bool ExportStory(string path)
    {
        using var f = FileAccess.Open(path, FileAccess.ModeFlags.Write);
        if (f == null) return false;
        f.StoreString(StoryDraft.ExportJson());
        return true;
    }

    // ------------------------------------------------------------------ screenshot
    public static Error SaveShot(SceneTree tree, string path)
    {
        var img = tree.Root.GetTexture()?.GetImage();
        if (img == null || img.IsEmpty()) return Error.Unavailable;
        var dir = path.GetBaseDir();
        if (dir.Length > 0) DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(dir));
        return img.SavePng(path);
    }

    // ------------------------------------------------------------------ state dump
    public static bool WriteState(SceneTree tree, string path)
    {
        var dir = path.GetBaseDir();
        if (dir.Length > 0) DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(dir));
        using var f = FileAccess.Open(path, FileAccess.ModeFlags.Write);
        if (f == null) return false;
        f.StoreString(StateJson(tree));
        return true;
    }

    /// <summary>The whole game state a reviewer needs, as one JSON object. Field list: docs/dev/STATE_DUMP.md.</summary>
    public static string StateJson(SceneTree tree)
    {
        var p = FindPlayer(tree);
        var c = Campaign.Instance;
        var ld = LockdownDay1.Instance;
        var cs = Cutscene.Instance;
        var o = new Dictionary<string, object>
        {
            ["schema"] = 1,
            ["build"] = Remiris.Core.GameTitle.Build,
            ["seconds"] = System.Math.Round(_t, 2),
            ["fps"] = Engine.GetFramesPerSecond(),
            ["scene"] = tree.CurrentScene?.SceneFilePath ?? "",
            ["player"] = p == null ? null : new Dictionary<string, object>
            {
                ["pos"] = V(p.GlobalPosition),
                ["health"] = p.Health?.Current ?? 0f,
                ["max_health"] = p.Health?.MaxHealth ?? 0f,
                ["child"] = p.ChildMode,
                ["cutscene_lock"] = p.CutsceneLock,
            },
            ["campaign"] = c == null || !GodotObject.IsInstanceValid(c) ? null : new Dictionary<string, object>
            {
                ["chapter"] = c.Chapter,
                ["objective"] = c.Objective,
                ["finished"] = c.Finished,
                ["ending"] = c.Ending,
                ["deaths"] = c.Deaths,
                ["seal_integrity"] = c.SealIntegrity,
                ["card_open"] = c.Ui?.CardOpen ?? false,
                ["card_title"] = c.Ui?.CardTitle ?? "",
                ["enemies"] = c.Enemies.Where(e => GodotObject.IsInstanceValid(e)).Select(e => new Dictionary<string, object>
                {
                    ["id"] = e.Def?.Id ?? "",
                    ["name"] = e.Name.ToString(),
                    ["pos"] = V(e.GlobalPosition),
                    ["health"] = e.Health?.Current ?? 0f,
                }).ToList(),
            },
            ["lockdown"] = ld == null || !GodotObject.IsInstanceValid(ld) ? null : new Dictionary<string, object> { ["phase"] = ld.Phase.ToString() },
            ["cutscene"] = cs == null || !GodotObject.IsInstanceValid(cs) ? null : new Dictionary<string, object>
            {
                ["id"] = cs.Data.Id,
                ["shot"] = cs.ShotIndex + 1,
                ["shots"] = cs.Data.Shots.Count,
                ["line"] = cs.LineShown,
            },
            ["tracks"] = new Dictionary<string, object>
            {
                ["priests_down"] = Campaign.PriestsDown(),
                ["trials_done"] = Campaign.TrialsDone(),
                ["grammar_pct"] = Campaign.GrammarPct(),
            },
            ["bot_steps"] = BotSteps,
            ["flags"] = Remiris.Core.StoryFlags.All.ToList(),
        };
        return JsonSerializer.Serialize(o, new JsonSerializerOptions { WriteIndented = true });
    }

    static float[] V(Vector3 v) => new[] { Mathf.Round(v.X * 100f) / 100f, Mathf.Round(v.Y * 100f) / 100f, Mathf.Round(v.Z * 100f) / 100f };

    public static PlayerController FindPlayer(SceneTree tree) =>
        Remiris.Coop.PlayableRoster.Seat1(tree) ?? tree.CurrentScene?.FindChildren("*", "CharacterBody3D", true, false).OfType<PlayerController>().FirstOrDefault();

    // ------------------------------------------------------------------ campaign bot
    /// <summary>Plays the campaign with no hands: closes each card with its first option and finishes each objective.
    /// It proves the chapters chain to an ending; it says nothing about whether a fight is fair.</summary>
    static void BotTick(float dt)
    {
        var c = Campaign.Instance;
        if (c == null || !GodotObject.IsInstanceValid(c) || c.Finished) return;
        _botT += dt;
        if (_botT < Constants.DevBotStepSeconds) return;
        _botT = 0f;
        BotSteps++;
        if (c.Ui != null && c.Ui.CardOpen) { if (!HoldCards) c.Ui.Choice = 0; }
        else c.DebugComplete();
        var ld = LockdownDay1.Instance;
        if (ld != null && GodotObject.IsInstanceValid(ld) && ld.CampaignOwned && ld.Phase != LockdownDay1.DayPhase.Ended) ld.ForceEnd("household.none");
    }

    // ------------------------------------------------------------------ story overlay (F2 row)
    public static void SetOverlay(SceneTree tree, bool on)
    {
        OverlayOn = on;
        if (!on && _overlay != null) { if (GodotObject.IsInstanceValid(_overlay)) _overlay.QueueFree(); _overlay = null; _overlayText = null; }
        if (on) OverlayTick(tree);
    }

    public static string OverlayText => _overlayText != null && GodotObject.IsInstanceValid(_overlayText) ? _overlayText.Text : "";

    static void OverlayTick(SceneTree tree)
    {
        if (!OverlayOn) return;
        if (_overlay == null || !GodotObject.IsInstanceValid(_overlay))
        {
            _overlay = new CanvasLayer { Layer = 60, Name = "StoryOverlay" };
            tree.Root.AddChild(_overlay);
            _overlayText = new Label { Position = new Vector2(12, 120) };
            _overlayText.AddThemeFontSizeOverride("font_size", 14);
            _overlayText.AddThemeColorOverride("font_outline_color", Colors.Black);
            _overlayText.AddThemeConstantOverride("outline_size", 6);
            _overlay.AddChild(_overlayText);
        }
        var p = FindPlayer(tree);
        var c = Campaign.Instance;
        var sb = new StringBuilder("STORY OVERLAY (F2 to turn off)\n");
        if (p != null) sb.Append($"pos {p.GlobalPosition.X:0.0}, {p.GlobalPosition.Y:0.0}, {p.GlobalPosition.Z:0.0}   hp {p.Health?.Current:0}/{p.Health?.MaxHealth:0}\n");
        if (c != null && GodotObject.IsInstanceValid(c))
        {
            sb.Append($"chapter {c.Chapter}   enemies {c.Enemies.Count(e => GodotObject.IsInstanceValid(e))}   deaths {c.Deaths}   seal {c.SealIntegrity}\n");
            sb.Append($"objective: {c.Objective}\n");
        }
        var ld = LockdownDay1.Instance;
        if (ld != null && GodotObject.IsInstanceValid(ld)) sb.Append($"lockdown phase {ld.Phase}\n");
        sb.Append($"priests {Campaign.PriestsDown()}/6   trials {Campaign.TrialsDone()}/7   grammar {Campaign.GrammarPct()}%\n");
        var flags = Remiris.Core.StoryFlags.All.ToList();
        sb.Append($"flags ({flags.Count}), newest last:\n  " + string.Join("\n  ", flags.TakeLast(10)));
        _overlayText.Text = sb.ToString();
    }

    /// <summary>Tests: put every switch back.</summary>
    public static void Reset()
    {
        Cutscene.HoldShot = 0; ShotPath = DumpPath = ""; Bot = Stay = HoldCards = false; _t = _botT = 0f; _shotDone = _dumpDone = false; BotSteps = 0;
        ShotAfter = Constants.DevShotAfterSeconds; DumpAfter = Constants.DevDumpAfterSeconds;
    }
}
