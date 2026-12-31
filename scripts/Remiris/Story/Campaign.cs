using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Levels;

namespace Remiris.Story;

/// <summary>
/// The campaign after the Festival: Lockdown Day 1, then Acts 1-5 and an ending (offload §6 frame, LOCKED; every word and
/// encounter is [DRAFT - Claude], see <see cref="StoryDraft"/>). All of it runs in the Lumen Ring plaza, which stands in for
/// every cell until the real districts exist. Each chapter autosaves at its start (choke points restart just before the
/// action, WF3). Story flags are the interface: campaign.* keys are [GUESS] keys, listed in the build plan doc.
/// </summary>
public partial class Campaign : Node3D
{
    public static readonly string[] Order = { "festival", "lockdown", "1.1", "1.2", "1.3", "2.1", "2.2", "3", "4", "5", "end" };
    public const string FlagChapter = "campaign.chapter.";
    public const string FlagPriestDead = "campaign.priest.dead.";
    public const string FlagPriestSpared = "campaign.priest.spared.";
    public const string FlagTrial = "campaign.trial.";
    public const string FlagGrammar = "campaign.grammar.";
    public const string FlagEnding = "campaign.ending.";
    public const int GrammarFragments = 10;

    public static Campaign Instance { get; private set; }
    public static string PendingChapter;
    /// <summary>The New Game origin the title picked (family, orphan, escaped), set as WorldState "origin" when the campaign starts.</summary>
    public static string PendingOrigin;
    /// <summary>--trial=N: open the Act 3 board and go straight into King's Trial N (0-6).</summary>
    public static int PendingTrial = -1;
    /// <summary>--road=LAB: play that labyrinth's road fight first (a tool for pictures and tuning).</summary>
    public static string PendingRoad = "";
    public string Chapter { get; private set; } = "";
    string _objective = "";
    public string Objective { get => _objective; private set { _objective = value; Remiris.Debug.PromptTrail.Goal(value); } }
    public string Ending { get; private set; } = "";
    public bool Finished { get; private set; }
    public int Deaths { get; private set; }
    public int SealIntegrity { get; private set; } = 100;
    public readonly List<EnemyAI> Enemies = new();
    public StoryUi Ui { get; private set; }
    public StoryJournal Journal { get; private set; }
    public readonly List<Node3D> Speakers = new();

    PlayerController _kid;
    /// <summary>The player the campaign runs (saves read it).</summary>
    public PlayerController Kid => _kid;
    Node _root;
    int _gen;
    bool _skip, _died;
    float _huntT;
    readonly List<Node3D> _markers = new();

    // ------------------------------------------------------------------ entry points
    public static Campaign Begin(Node root, PlayerController kid, string chapter)
    {
        if (Instance != null && IsInstanceValid(Instance)) Instance.Shutdown();
        HidePlazaTestProps(root);
        var c = new Campaign { Name = "Campaign", _kid = kid, _root = root };
        // v10 (12/09, found by the fight bot): the story starts with weapons drawn. Only the test grounds armed the stance, so a
        // player in the story pressed attack at the Pyre's first foes and got "Weapons sheathed". The Controls tab still toggles it.
        Remiris.Player.StanceMode.ArmCombat();
        root.AddChild(c);
        c.BuildWorldHome();   // 12/16: the open world stands round the plaza (Story/CampaignWorld.cs)
        c.RunFrom(ChapterId(chapter));
        return c;
    }

    /// <summary>v10 art (12/04): the plaza's training dummies (and their health labels) are test props; the story never
    /// shows them. The prologue hides them for the Festival; from Lockdown Day 1 and the campaign on they stay hidden.
    /// The prologue's floor guides (patrol-loop dashes, group rings, route lines, path chevrons, the dais trigger ring)
    /// belong to the Festival escape and go too; the Lumen conduits stay. With the art set on, the plaza's floating
    /// district names (the Signs, still used as positions) stop drawing, as on the regions.</summary>
    public static void HidePlazaTestProps(Node root)
    {
        if (root?.GetNodeOrNull<Node>("Glow") is { } glow)
            foreach (var c in glow.GetChildren())
                if (c is CsgBox3D g && IsFloorGuide(g.Name)) g.Visible = false;
        HidePlazaMarkers(root);
        if (Remiris.Art.ProxyArt.On && root?.GetNodeOrNull<Node3D>("Signs") is { } signs)
            foreach (var c in signs.GetChildren()) if (c is Label3D l) l.Visible = false;
        if (root?.GetNodeOrNull<Node3D>("Dummies") is not { } d) return;
        d.Visible = false; d.ProcessMode = ProcessModeEnum.Disabled;
    }
    /// <summary>v10 clean-up: the plaza's layout markers a player should never see: the glowing cyan guard-post pillars (guards
    /// stand at the Markers/GuardPost* points, not these) and the white start disc where the player spawns. The batcher
    /// rebuilds its chunk without a source that is hidden, so this works after the merge too.</summary>
    public static void HidePlazaMarkers(Node root)
    {
        if (root?.GetNodeOrNull<Node>("Glow") is not { } glow) return;
        foreach (var c in glow.GetChildren())
            if (c is GeometryInstance3D g && IsLayoutMarker(g.Name)) g.Visible = false;
    }
    public static bool IsLayoutMarker(string name) => name.StartsWith("GuardPost") && name.EndsWith("Pillar") || name == "ObserverStartDisc";

    /// <summary>The prologue's floor guide strips under the plaza's Glow node (by the names the scene gives them).</summary>
    public static bool IsFloorGuide(string name) =>
        name.StartsWith("Loop") || name.StartsWith("Group") || name.StartsWith("Route") || name.StartsWith("MainPathChevron") || name.StartsWith("DaisTriggerDash");

    /// <summary>A chapter id from F2 or --chapter: an id in Order, or an act number that has chapters ("2" is 2.1). Anything
    /// else logs an error and starts at 1.1.</summary>
    public static string ChapterId(string chapter)
    {
        if (string.IsNullOrEmpty(chapter)) return "1.1";
        if (System.Array.IndexOf(Order, chapter) >= 0 || chapter == "after") return chapter;
        if (chapter.StartsWith("quest:") && chapter.Length > 6) return chapter;   // story lane 12/10: a save made inside an act on quest files
        if (System.Array.IndexOf(Order, chapter + ".1") >= 0) return chapter + ".1";
        GD.PushError($"[campaign] unknown chapter '{chapter}'; starting at 1.1. Chapters: {string.Join(", ", Order)}");
        return "1.1";
    }

    /// <summary>F2 / --chapter: load the plaza and start the campaign at a chapter.</summary>
    public static void Request(PlayerController p, string chapter)
    {
        var plaza = p?.GetTree().CurrentScene?.GetNodeOrNull("Signs") != null;
        if (plaza && p != null) { Begin(p.GetTree().CurrentScene, p, chapter); return; }
        PendingChapter = chapter;
        p?.Post("Loading the Lumen Ring...");
        SceneSwitcher.Instance?.Load(SceneSwitcher.PlazaPath);
    }

    public override void _EnterTree() => Instance = this;
    public override void _ExitTree()
    {
        if (Instance == this) { Instance = null; Remiris.Audio.SceneSound.Scene = () => ""; Labyrinths.Gating = false; Remiris.World.Weather.Reset(); EnemyWard.Enabled = false; EnemyWard.Holds = _ => true; EnemyWard.Favoured = () => null; }
        _gen++;
        LeaveJob();
        if (RunRoute.Length > 0 && Remiris.Systems.QuestCampaign.Enabled) Remiris.Systems.QuestCampaign.Stop();   // 12/13: the quest driver this run started ends with it (left on, it kept moving QuestLog.Act for whatever came next)
        CloseOathHall(); CloseSpine(); CloseChamber(); CloseVaults(); CloseMonastery(); CloseDrill(); CloseCauseway(); ClosePlazaDoor(); CloseSick(); CloseCastleYard(); CloseDGate(); CloseCoreRing(); CloseScaffold(); CloseOutskirts();
        if (SliceLevel != null && IsInstanceValid(SliceLevel)) SliceLevel.QueueFree();
        if (FestivalLevel != null && IsInstanceValid(FestivalLevel)) FestivalLevel.QueueFree();
        if (Level != null && IsInstanceValid(Level)) Level.QueueFree();
        Remiris.UI.RemirisHud.HideStamina = false;
        Remiris.UI.RemirisHud.HideVitals = false;
        RestoreShadowNeedle();
        if (QuestRoute.Length > 0) Remiris.Systems.WorldTime.Enabled = false;
        if (_kid != null && IsInstanceValid(_kid)) { _kid.DeathOverride = null; _kid.CutsceneLock = false; }
    }

    public void Shutdown() { _gen++; CloseMoon(); Remiris.World.CitySky.End(); if (Companion.Instance != null && IsInstanceValid(Companion.Instance)) Companion.Instance.QueueFree(); ClearEnemies(); ClearMarkers(); LockdownDay1.Instance?.QueueFree(); QueueFree(); }

    static void NotebookToast(Remiris.Systems.GrammarNotebook.Page p)
    {
        var c = Instance;
        if (c != null && IsInstanceValid(c) && c._kid != null && IsInstanceValid(c._kid)) c._kid.Post("New page: " + p.Title);
    }

    public override void _Ready()
    {
        Ui = new StoryUi();
        AddChild(Ui);
        Remiris.Systems.GrammarNotebook.Hook();
        Remiris.Systems.Codex.Hook();
        Remiris.Systems.GrammarNotebook.Filled -= NotebookToast; Remiris.Systems.GrammarNotebook.Filled += NotebookToast;
        Journal = new StoryJournal { Owner = this };
        AddChild(Journal);
        if (_kid != null) { _kid.DeathOverride = OnKidDied; Remiris.Systems.Growth.Apply(_kid); }
        Remiris.Systems.Knowledge.Hook(); Remiris.Systems.Vessel.Install(); Remiris.Systems.Meters.Hook();   // 12/13: the knowledge ledger, the Echo, City standing
    }

    bool OnKidDied()
    {
        if (!Fighting && CurrentBreakIn is not { Live: true }) return false;   // outside a fight (or a break-in) the normal respawn runs
        _died = true; Deaths++;
        return true;
    }

    // Fighting lives in CampaignSaves.cs (12/13: turning it on keeps the safe snapshot)
    bool Alive(int g) => g == _gen && IsInstanceValid(this) && IsInsideTree();

    /// <summary>Tests and F2: finish the current objective as if the player did it.</summary>
    public void DebugComplete() => _skip = true;

    async void RunFrom(string chapter)
    {
        WorldState.Hook(); MigratePriestFlags();
        // sound pass 12/10: the bed and the score run from the first scene (they used to start only at Act 3's city)
        Remiris.Audio.SceneSound.Scene = SoundScene;
        if (_root != null && _kid != null) Remiris.Audio.SoundManager.AttachWorld(_root, _kid, () => Fighting && !Unseen, () => Talking);
        Labyrinths.Gating = true;   // in the campaign a power arrives with its labyrinth
        if (WardsInCampaign) { EnemyWard.Enabled = true; EnemyWard.Holds = Labyrinths.Holds; EnemyWard.Favoured = () => Affinity.Leaning() is Polarity lean && Affinity.Points(lean) > 0 ? lean : null; }
        CatchUpLabyrinths(chapter);
        CatchUpFlame(chapter);
        int g = ++_gen;
        await Frame();
        LiftVeilSoon(g);   // festival scenes lane 12/11: the loading cover lifts once the start is built and drawn
        if (QuestRoute.Length > 0) { await QuestRun(g); return; }
        if (chapter == "after") { await After(g); if (Alive(g)) Finished = true; return; }   // 12/13: a jump to the After chapter
        int from = System.Array.IndexOf(Order, chapter);
        bool resume = chapter.StartsWith("quest:");   // a save made inside an act on quest files resumes there, whatever the switch says
        while (Alive(g))
        {   // story lane 12/10: acts on quest files (Act 1, Act 2); the chapter code takes over after the last one
            var (route, firstQuest) = resume ? (ActRouteOf(chapter[6..]), chapter[6..]) : QuestActStart.GetValueOrDefault(chapter, ("", ""));
            if (route.Length == 0) break;
            Chapter = chapter;
            if (!resume) StoryFlags.Set(FlagChapter + chapter);
            bool oldFlame = resume && OldFlameSave(firstQuest);
            resume = false;
            await QuestRun(g, route, firstQuest);
            if (!Alive(g)) return;
            chapter = ActHandBack[route];
            if (oldFlame) { chapter = "quest:" + FlameBackTo; resume = true; }   // an old save: back to the Vow, where the oath used to sit
            from = System.Array.IndexOf(Order, chapter);
        }
        for (int i = from; i >= 0 && i < Order.Length; i++)
        {
            if (!Alive(g)) return;
            Chapter = Order[i];
            StoryFlags.Set(FlagChapter + Chapter);
            QuestLog.Act = ActOf(Chapter);
            if (int.TryParse(QuestLog.Act, out int actNo)) WorldState.Set("act", actNo);   // talk files read ws.act>=N
            if (QuestLog.Loaded) QuestLog.Refresh();
            Autosave();
            await Play(Chapter, g);
            ClearSpeakers();
        }
        if (Alive(g)) Finished = true;
    }

    // ------------------------------------------------------------------ the campaign from quest files (v9 slice)
    /// <summary>--quest-campaign[=route]: the campaign follows a quest route (systems QuestCampaign) instead of the chapter
    /// code. Each step's talks play as story scenes; a labyrinth quest runs its rooms; anything no scene or level can
    /// meet yet is set by force and listed in <see cref="QuestForced"/>, so the gaps stay visible. Off by default.</summary>
    public static string QuestRoute = "";
    public int QuestTalksPlayed { get; private set; }
    public int QuestChoicesOffered { get; private set; }
    public bool QuestRunDone { get; private set; }
    public readonly List<string> QuestForced = new();
    public readonly List<string> QuestOrder = new();
    static readonly string[] OriginNames = { "family", "orphan", "escaped" };

    /// <summary>Dev: --quest-skip-to=QUEST plays the route by itself (first option, every beat skipped) until that quest
    /// is the current one, then hands over. For pictures and for testers who want to start part way in.</summary>
    public static string QuestSkipTo = "";
    bool _skipReached;
    async void AutoSkipTo(int g, string quest)
    {
        for (int i = 0; Alive(g) && !_skipReached && Remiris.Systems.QuestCampaign.Enabled && !Remiris.Systems.QuestCampaign.Finished; i++)
        {
            if (Ui != null && Ui.CardOpen) Ui.Choice = 0;
            else if (i % 3 == 2) _skip = true;
            await Frame();
        }
    }

    /// <summary>Seconds each card stays up when the game plays itself for a capture (--quest-demo). 0 = a person plays.</summary>
    public static float QuestDemoPace;
    /// <summary>Plays the route with no hands on it, at a pace a viewer can read: each card waits, then takes its first
    /// option; walks and fights are passed after a short look. For video captures only.</summary>
    async void AutoDemo(int g)
    {
        float card = 0f, idle = 0f;
        while (Alive(g) && Remiris.Systems.QuestCampaign.Enabled && !Remiris.Systems.QuestCampaign.Finished)
        {
            float d = (float)GetProcessDeltaTime();
            if (Ui != null && Ui.CardOpen)
            {
                idle = 0f; card += d;
                if (card >= QuestDemoPace) { card = 0f; Ui.Choice = 0; }
            }
            else
            {
                card = 0f; idle += d;
                if (idle >= QuestDemoPace * Constants.QuestDemoIdleFactor) { idle = 0f; _skip = true; }
            }
            await Frame();
        }
    }

    readonly List<Remiris.Items.ItemInstance> _questNeedles = new();
    /// <summary>The Shadow Needle is a dev test kit, not a quest seed. A quest run takes it out and puts it back on close.</summary>
    void StripShadowNeedle()
    {
        var inv = _kid?.Inventory;
        if (inv == null) return;
        const string id = Remiris.Items.ItemDatabase.ShadowNeedle;
        foreach (var slot in new[] { Remiris.Inventory.EquipSlot.LeftHand, Remiris.Inventory.EquipSlot.RightHand })
            if (inv.Equipped(slot)?.Def.Id == id) inv.Unequip(slot);
        foreach (var pl in inv.Items.Where(x => x.Item.Def.Id == id).ToList())
            if (inv.Remove(pl.Item)) _questNeedles.Add(pl.Item);
    }
    void RestoreShadowNeedle()
    {
        var inv = _kid?.Inventory;
        // Only a Needle the quest run took out is put back. A Cleaver-only start gains none.
        if (inv == null) { _questNeedles.Clear(); return; }
        foreach (var it in _questNeedles)
            if (inv.CountOf(Remiris.Items.ItemDatabase.ShadowNeedle) == 0) inv.TryAdd(it);
        _questNeedles.Clear();
    }

    /// <summary>Story lane 12/10 (audit gap 1): every act runs from quest files (routes act1 to act5). The old chapter code was
    /// removed once the full suite passed with them; git history keeps it.</summary>
    public const string Act1Route = "act1", Act2Route = "act2", Act3Route = "act3", Act4Route = "act4", Act5Route = "act5";
    /// <summary>12/29: the two-hour slice, Lumen Ring and Warrenrow (data/tests/routes/slice_ring.json; --slice).</summary>
    public const string SliceRingRoute = "slice_ring";
    /// <summary>12/30: the slice's second part, the first job after the oath (data/tests/routes/slice_next.json; --slice-next). The
    /// route holds the first part too, so everything before the oath counts as done.</summary>
    public const string SliceNextRoute = "slice_next", SliceNextFrom = "q_main_ch3_orders";
    static bool Sliced(string route) => route is SliceRingRoute or SliceNextRoute;
    /// <summary>Where each chapter starts on its act's route. A later start counts the quests before it as done.</summary>
    public static readonly Dictionary<string, (string Route, string Quest)> QuestActStart = new()
    {
        ["festival"] = (Act1Route, "q_main_sc_p_01"),
        ["lockdown"] = (Act1Route, "q_main_sc_1_01"),
        ["1.1"] = (Act1Route, "q_main_sc_1_02"),
        ["1.2"] = (Act1Route, "q_main_sc_1_06"),
        ["1.3"] = (Act1Route, "q_main_sc_1_12"),
        ["2.1"] = (Act2Route, "q_main_sc_2_01"),
        ["2.2"] = (Act2Route, "q_main_sc_2_14"),
        ["3"] = (Act3Route, "q_main_sc_3_01"),
        ["4"] = (Act4Route, "q_main_sc_4_01"),
        ["5"] = (Act5Route, "q_main_sc_5_03"),
    };
    /// <summary>The chapters' fights, played around their talk when an act runs from quest files, so the act keeps them.</summary>
    /// <summary>Tests: a talk has a fight before or after it.</summary>
    public static bool HasSetPiece(string talk) => SetPieces.ContainsKey(talk);
    static readonly Dictionary<string, (System.Func<Campaign, int, Task> Before, System.Func<Campaign, int, Task> After)> SetPieces = new()
    {
        ["a1_choke2_moment"] = ((c, g) => c.CascadeHold(g), (c, g) => c.CascadeWarden(g)),
        // 12/16 design audit: the first fight the player wins sits in the teen job, before whichever household pays
        ["a1_job_brin_pay"] = ((c, g) => c.TeenJobFight(g), null),
        ["a1_job_pell_pay"] = ((c, g) => c.TeenJobFight(g), null),
        ["a1_job_rook_pay"] = ((c, g) => c.TeenJobFight(g), null),
        ["a1_job_tovik_pay"] = ((c, g) => c.TeenJobFight(g), null),
        ["ch2_job_inside"] = (null, (c, g) => c.NightShift(g)),
        [PorterTalk] = (null, (c, g) => c.PorterTail(g)),   // 12/31: the chandlers' porter, and the cart on the fifth street (CampaignLanes.cs)
        [CartTalk] = (null, (c, g) => c.CartRun(g)),
        ["a2_mender_sickbed"] = ((c, g) => c.DigsFight(g), null),   // 12/13 Chapter 3 pacing pass: six talk quests in a row had no fight   // 12/13 Ch1-2 slice pass: Chapter 2 opened on four talks in a row with no fight
        [OathTalk] = ((c, g) => c.EnterOathHall(g), null),   // 12/30: sworn in the great hall (CampaignOath.cs), not in the street
        ["ch1_writ"] = ((c, g) => c.TrialDuel(g), null),   // 12/13 Chapter 1 trial: one duel before the man in the Guard coat is cornered
        ["a2_winter_brin"] = ((c, g) => c.CraneIntro(g), null),
        ["a2_winter_pell"] = ((c, g) => c.CraneIntro(g), null),
        ["a2_winter_rook"] = ((c, g) => c.CraneIntro(g), null),
        ["a2_winter_tovik"] = ((c, g) => c.CraneIntro(g), null),
        ["a2_crane_runner"] = (null, (c, g) => c.CraneYard(g)),
        [ChamberTalk] = ((c, g) => c.ChamberOpens(g), (c, g) => c.ChamberTrial(g)),   // 12/30: the Preview Chamber (CampaignChamber.cs)
        [VaultTalk] = ((c, g) => c.VaultsOpen(g), (c, g) => c.VaultsRun(g)),   // 12/30: the three vaults (CampaignVaults.cs)
        [MonasteryTalk] = (null, (c, g) => c.MonasteryNight(g)),   // 12/31: the night at Saiya's monastery, if the player went at once (CampaignMonastery.cs)
        [DrillTalk] = ((c, g) => c.DrillOpens(g), (c, g) => c.DrillRun(g)),   // 12/31: the drill yard on the Crown Terraces (CampaignDrill.cs)
        [WadeTalk] = ((c, g) => c.CausewayRun(g), null),   // 12/31: the causeway across the Old Castle's pond (CampaignCauseway.cs)
        [SpineTalk] = ((c, g) => c.SpineOpens(g), (c, g) => c.SpineHold(g)),   // 12/30: the road below the gate (CampaignSpine.cs)
        ["a3_scout_groves"] = (null, (c, g) => c.ScoutFight(g)),   // read-through 12/10: the scouts on the roads to Kaelin and Lirael (pacing fix P1)
        ["a3_scout_veil"] = (null, (c, g) => c.ScoutFight(g)),
        ["a3_bell_push_post"] = ((c, g) => c.BellPush(g), null),   // the bell plaza stair held for three pushes before the Vow (pacing fix P2)
        [CastleTalk] = (null, async (c, g) => { await c.CastleMorning(g); if (c.Alive(g)) await c.Act4Clock(g); }),   // 12/31: the first bell, in the Old Castle's yard (CampaignCastleYard.cs)
        [DGateTalk] = (null, (c, g) => c.DGateHold(g)),   // 12/31: the gate Aldric had nobody left for (CampaignDistrictGate.cs)
        [SickTalk] = (null, (c, g) => c.SickNight(g)),   // 12/31: the infected street and Hessa's last duel (CampaignInfected.cs)
        [DoorTalk] = ((c, g) => c.SealFight(g), (c, g) => c.SealBreaks(g)),   // 12/31: the plaza door (CampaignPlazaDoor.cs)
        [OvertimeTalk] = ((c, g) => c.OvertimeOpens(g), (c, g) => c.OvertimeRide(g)),   // 12/31: the outskirts road on the hover bike (CampaignOvertime.cs)
        ["a5_accounts"] = (null, async (c, g) => await c.TombOpens(g)),
        ["a5_cassius"] = ((c, g) => c.CassiusApproach(g), (c, g) => c.CassiusFight(g)),
        ["after_job_cell"] = (null, (c, g) => c.AfterCell(g)),   // 12/13 After chapter (CampaignAfter.cs)
        ["after_job_dark"] = (null, (c, g) => c.AfterDark(g)),
        ["after_echo"] = (null, (c, g) => c.AfterEcho(g)),
    };
    /// <summary>The chapter that follows each act on quest files.</summary>
    public static readonly Dictionary<string, string> ActHandBack = new() { [Act1Route] = "2.1", [Act2Route] = "3", [Act3Route] = "4", [Act4Route] = "5", [Act5Route] = "end", [AfterRoute] = "done" };
    /// <summary>The act route a saved quest belongs to (the latest act route that holds it, else act1).</summary>
    public static string ActRouteOf(string quest)
        => new[] { AfterRoute, Act5Route, Act4Route, Act3Route, Act2Route }.FirstOrDefault(r => QuestData.LoadRoute(r, new List<string>(), null)?.Quests.Contains(quest) == true) ?? Act1Route;
    /// <summary>Act 3's quests the Open Board serves in the player's own order; the bell ends the board.</summary>
    public static readonly HashSet<string> BoardQuests = new() { "q_lab_draw", "q_hunt_shepherd", "q_hunt_almoner", "q_hunt_mender", "q_hunt_reader", "q_hunt_chandler" };
    /// <summary>Board quests left undone when the bell rang (marked failed, not forced).</summary>
    public readonly List<string> QuestLeft = new();
    /// <summary>The campaign's priest flags (varn, kessel) under the hunt names the quest files check (almoner, shepherd).</summary>
    static void SyncHuntFlags()
    {
        foreach (var p in StoryDraft.Priests)
        {
            string h = HuntOf(p.Id);
            if (h == p.Id) continue;
            if (StoryFlags.Has(FlagPriestDead + p.Id) && !StoryFlags.Has(FlagPriestDead + h)) StoryFlags.Set(FlagPriestDead + h);
            if (StoryFlags.Has(FlagPriestSpared + p.Id) && !StoryFlags.Has(FlagPriestSpared + h)) StoryFlags.Set(FlagPriestSpared + h);
        }
    }
    /// <summary>The route this run follows: QuestRoute for a --quest-campaign run, act1 when the acts run from quest files.</summary>
    public string RunRoute { get; private set; } = "";
    bool SliceRoute => RunRoute == Remiris.Systems.QaRunner.SliceRoute;
    public bool PyreExitPlayed { get; private set; }

    /// <summary>--slice-from=QUEST: start a --quest-campaign route part way in (the quests before count as done).</summary>
    public static string QuestFrom = "";
    Task QuestRun(int g) => QuestRun(g, QuestRoute, QuestFrom);
    async Task QuestRun(int g, string route, string startAt)
    {
        RunRoute = route;
        // the body's age at the start: a child for the Prologue; a start past the Awakening (or in Act 2) is an adult
        var order = (QuestData.LoadRoute(route, new List<string>(), null)?.Quests ?? System.Array.Empty<string>()).ToList();
        if (startAt.Length > 0 && !order.Contains(startAt))
        {   // "ch1_writ" is enough; a name the route lacks used to count every quest as done and end the run at once
            var full = "q_main_" + startAt;
            if (!order.Contains(full)) GD.PushError($"[quest campaign] {route} has no quest '{startAt}'; starting from its first");
            startAt = order.Contains(full) ? full : "";
        }
        int at = startAt.Length > 0 ? order.IndexOf(startAt) : 0;
        bool Past(string q) => route is Act2Route or Act3Route or Act4Route or Act5Route or AfterRoute || order.IndexOf(q) >= 0 && at > order.IndexOf(q);
        if (Past("q_main_sc_1_04") || Sliced(route)) StoryFlags.Set("aging.teen");    // the years are behind
        if (Sliced(route) && Past("q_lab_pyre")) { StoryFlags.Set(FlagTrial + 0); Labyrinths.ClearTrial(0); }
        if (route == SliceNextRoute && Past("q_lab_volt")) { int volt = System.Array.FindIndex(Labyrinths.All, l => l.Id == "volt"); StoryFlags.Set(FlagTrial + volt); Labyrinths.ClearTrial(volt); }
        if (Past("q_main_sc_1_06")) StoryFlags.Set("aging.adult");   // the Awakening is behind
        if (route == SliceNextRoute && Past("q_main_ch4_oath") && !StoryFlags.Has("scene.vf_oath")) foreach (var f in new[] { "scene.vf_oath", "veiled_flame.sworn", "quest.faction_veiled_flame.oath", "flame.armor.yours" }) StoryFlags.Set(f);
        if (Past("q_main_ch1_writ")) StoryFlags.Set(StoryChapters.FlagRemember);   // 12/13: a start past Chapter 1 (a chapter jump) has had the dream
        if (!StoryFlags.Has("aging.teen") && !StoryFlags.Has("aging.adult")) { SetChild(true); AgeStage.Set(Age.Child); }
        SyncAge();
        void Quest(string q) { if (q.Length > 0) QuestOrder.Add(q); }
        Remiris.Systems.QuestCampaign.QuestChanged += Quest;
        if (startAt.Length > 0 && QuestData.LoadRoute(route, new List<string>(), null) is { } r)
        {   // a chapter start part way in: the quests before it count as done (no force entry: the chapter jump chose this)
            if (!QuestLog.Loaded) QuestLog.Load(new List<string>());
            foreach (var q in r.Quests.TakeWhile(q => q != startAt)) if (QuestLog.State(q) is not ("done" or "failed"))
            {
                QuestLog.ForceDone(q);
                if ((Sliced(route) || Remiris.Debugging.FightBot.Active != null) && QuestLog.All.TryGetValue(q, out var behind)) Remiris.Skills.SoulProgress.GrantQuest(q, Remiris.Systems.QuestRewards.XpFor(behind));   // 12/30: what those quests would have taught, or the later fights meet a level 1 soul
            }
        }
        if (startAt == OvertimeQuest) foreach (var pr in StoryDraft.Priests.Where(x => x.Id != "cassius")) StoryFlags.Set(FlagPriestDead + pr.Id);   // 12/31: a jump to the ride is a run where it is due
        foreach (var e in Remiris.Systems.QuestCampaign.Start(route)) GD.PushWarning("[quest campaign] " + e);
        StoryFeeds.Hook();
        if (Remiris.Systems.QuestCampaign.Current.Length > 0 && QuestOrder.Count == 0) QuestOrder.Add(Remiris.Systems.QuestCampaign.Current);
        var labsRun = new HashSet<int>();
        int stuck = 0;
        if (QuestSkipTo.Length > 0) { AutoSkipTo(g, QuestSkipTo); _kid.HelpVisible = false; }
        else if (QuestDemoPace > 0f) { AutoDemo(g); _kid.HelpVisible = false; }
        // the first hour (the slice and Act 1) keeps the goal line bare; from Act 2 on the vitals, stamina and boss bars show as they did in the chapters
        // audit 12/16: the bars come on at the Awakening (both Keeper fights had none); only the Prologue and the child's days stay bare
        _bareRoute = route is not (Act2Route or Act3Route or Act4Route or Act5Route or AfterRoute);
        bool bareHud = BareHud(_bareRoute, StoryFlags.Has("campaign.awakened") || StoryFlags.Has("aging.adult"));
        Remiris.UI.RemirisHud.HideStamina = bareHud;
        Remiris.UI.RemirisHud.HideVitals = bareHud;
        StripShadowNeedle();
        Remiris.Systems.WorldTime.Enabled = true;   // systems KI-4: dawn, weather and day-part hooks run in the quest campaign
        if (WorldState.GetInt("quest_campaign.started") == 0)
        {   // the Equinox Festival is a morning (story: sc_p_02); a fresh route starts the clock there
            WorldState.Set("quest_campaign.started", 1);
            if (Remiris.World.CityClock.StartOverride == null) Remiris.World.CityClock.SkipTo(Constants.QuestCampaignStartHour);   // (--clock=HOUR stages another)
        }
        bool skipCourse = QuestSkipTo.Length > 0 && !QuestSkipTo.StartsWith("q_main_sc_p_")
                          || !Remiris.Systems.QuestCampaign.Current.StartsWith("q_main_sc_p_");   // story lane 12/10: a later chapter start
        if (!skipCourse) OpenFestival(g);
        if (!skipCourse) await NgWake(g);   // 12/13: a New Game+ run opens on the wake line
        if (PendingRoad.Length > 0) { string r0 = PendingRoad; PendingRoad = ""; await RoadFight(g, r0); if (!Alive(g)) return; }
        bool board = route == Act3Route, boardRun = false;
        if (board)
        {   // story lane 12/10: Act 3 opens as the chapter did (the city's clock, crowds and law; the board's intro once)
            CloseSliceRooms();
            SyncHuntFlags();
            await Act3Open(g);
            if (!Alive(g)) return;
        }
        if (route == Act4Route)
        {   // story lane 12/10: Act 4 opens as the chapter did (the seal's strength, the act's card)
            CloseSliceRooms();
            await Act4Open(g);
            if (!Alive(g)) return;
        }
        if (route == Act5Route)
        {   // story lane 12/10: Act 5 opens as the chapter did (the act's card; what the last scenes read)
            CloseSliceRooms();
            await Act5Open(g);
            if (!Alive(g)) return;
        }
        for (int guard = 0; guard < 4000 && Alive(g) && Remiris.Systems.QuestCampaign.Enabled && !Remiris.Systems.QuestCampaign.Finished; guard++)
        {
            string quest = Remiris.Systems.QuestCampaign.Current;
            if (quest == QuestSkipTo) _skipReached = true;   // checked here, between talks, so the hand-over is clean
            Chapter = "quest:" + quest;
            foreach (var (ch, st) in QuestActStart) if (st.Route == route && st.Quest == quest) StoryFlags.Set(FlagChapter + ch);   // the chapter this quest begins
            if (!(quest.StartsWith("q_main_sc_p_") && FestivalLevel?.Course is { Done: false })) Objective = Remiris.Systems.QuestTracker.Objective(quest);   // the player's tracked quest, else this one
            SyncAge();
            TitleChapter();
            _questsThisRun.Add(quest);
            if (StoryFlags.Has("scene.vf_oath") && StoryFlags.Has("flame.armor.yours") && !StoryFlags.Has("flame.armor.worn")) WearFlameAfterOath();   // however the oath played
            if (await VillainBeat(g)) { if (!Alive(g)) break; continue; }   // 12/16 audit job 17: Cassius once a chapter
            if (board && BoardQuests.Contains(quest) && !boardRun)
            {   // the Open Board serves its quests in the player's order until the bell; what is left then is failed, not forced
                boardRun = true;
                await Act3Roam(g);
                if (!Alive(g)) break;
                SyncHuntFlags();
                QuestLog.Refresh();
                foreach (var b in Remiris.Systems.QuestCampaign.Route.Quests.Where(BoardQuests.Contains))
                    if (QuestLog.State(b) is not ("done" or "failed") && QuestLog.All.TryGetValue(b, out var bq) && !bq.Steps.Last().Done.All(QuestCheck.Holds))
                    { QuestLog.Leave(b); QuestLeft.Add(b); }
                Remiris.Systems.QuestCampaign.Poke();
                continue;
            }
            if (await MoonQuest(g, quest)) { if (!Alive(g)) break; Remiris.Systems.QuestCampaign.Poke(); stuck = 0; continue; }   // 12/31: the final gate and Cassius's door are in the moon prison (CampaignMoon.cs)
            if (!Alive(g)) break;
            if (StoryFlags.All.Any(f => f.StartsWith(DueKey)))
            {   // 12/13: a save made between a talk and its fight (the boss door) plays the fight first
                TryPlacePending(quest);
                await RunDueSetPieces(g);
                if (!Alive(g)) break;
                Remiris.Systems.QuestCampaign.Poke();
                continue;
            }
            if (quest.StartsWith("q_main_sc_p_") && FestivalLevel != null)
            {
                TryPlacePending(quest);   // 12/13: a save made on the Festival course comes back on its spot
                if (await AdvanceFestival(g)) { guard--; continue; }   // pad play 12/16: a frame of the player walking the course is not a stuck loop (4000 frames threw a person out at about 67 s)
            }
            else if (FestivalLevel != null) CloseFestival();
            if (quest == OvertimeQuest && !OvertimeDue() && !StoryFlags.Has("scene." + OvertimeTalk)) { QuestLog.Leave(quest); Remiris.Systems.QuestCampaign.Poke(); continue; }   // 12/31: a priest still lives, so Cassius has no need to walk out there himself
            await EnterSliceRooms(g, quest);
            if (!Alive(g)) break;
            if (HubDue(route)) OpenRingHub();   // design audit 12/16: back from Pyre on the plaza, the Ring is a hub
            TryPlacePending(quest);   // 12/13: a save made in free play comes back on its spot
            var talks = Remiris.Systems.QuestCampaign.NextTalks().Where(Remiris.Systems.QuestCampaign.ForThisPlayer).ToList();
            if (talks.Count > 0)
            {
                string pick = talks[0];
                KeepStoryHour(pick);   // 12/30: an hour the talk's own words fix (midnight at the Old Castle)
                var either = Alternatives(pick);
                if (!either.Any(t => StoryFlags.Has("scene." + t)) && LastTalkOf(quest, either))
                {   // 12/16 audit: the quest's own encounter, in front of its last talk
                    // world home: fought where the talk is (Dustveil's handler fight ran in the plaza before the walk there)
                    if (WorldHere() && RouteEncounters(quest, "before").Any())
                    {
                        await WalkToPlace(g, quest, "");
                        if (!Alive(g)) break;
                    }
                    await PlayRouteEncounters(g, quest, "before");
                    if (!Alive(g)) break;
                }
                if (await WalkToTalk(g, either))
                {   // the talk has a place in the slice rooms: the player walked there and the room played it
                    if (!Alive(g)) break;
                    QuestTalksPlayed++; QuestTalksWalked++;
                    Remiris.Systems.QuestCampaign.Poke();
                    if (Remiris.Systems.QuestCampaign.Current != quest) { await PlayRouteEncounters(g, quest, ""); if (!Alive(g)) break; }
                    stuck = 0;
                    continue;
                }
                if (!Alive(g)) break;
                if (either.Count > 1)
                {   // one check, several talks: the player's own choice (origin night, which door to knock on)
                    QuestChoicesOffered++;
                    string card = either.All(t => OriginNames.Any(o => t.EndsWith("_" + o))) ? "quest.choose_origin" : either.All(t => t.StartsWith("a1_door_")) ? "quest.choose_door" : "quest.choose";
                    int c = await CardText(g, card, "", either.Select(StoryDraft.TalkChoiceName).ToArray());
                    if (!Alive(g)) break;
                    pick = either[Mathf.Clamp(c, 0, either.Count - 1)];
                    foreach (var o in OriginNames) if (pick.EndsWith("_" + o)) WorldState.Set("origin", o);
                }
                if (pick.StartsWith("a1_skip_")) await TheYears(g);   // story lane 12/09: the three frames and the montage first
                if (!Alive(g)) break;
                if (!StoryFlags.Has("scene." + pick) && BreakInFor(pick) is { } breakIn) await PlayBreakIn(g, breakIn);   // 12/29 slice: the talk is inside a place with several ways in
                else if (!StoryFlags.Has("scene." + pick) && BreakInTalks.TryGetValue(pick, out var broken) && WorldHere() && Remiris.Levels.BreakIn.Of(broken) is { } known) await BackToBreakIn(g, known);   // got in already (a save loaded before the duel): the talk is still in there
                else if (!StoryFlags.Has("scene." + pick) && !StayTalks.Contains(pick)) await WalkToPlace(g, quest, pick);   // 12/13: a talk in another district waits at its gate
                if (!Alive(g)) break;
                KeepStoryHour(pick);
                if (!StoryFlags.Has("scene." + pick) && SetPieces.TryGetValue(pick, out var piece) && piece.Before != null) await piece.Before(this, g);   // story lane 12/10: the chapter's fight around its talk
                if (!Alive(g)) break;
                bool firstTime = !StoryFlags.Has("scene." + pick);
                bool due = firstTime && SetPieces.TryGetValue(pick, out var after) && after.After != null;
                if (due) StoryFlags.Set(DueKey + pick);   // 12/13: until it is won, a save comes back to this fight
                var stand = TalkBodies.TryGetValue(pick, out var standWho) ? Stand(standWho, TalkFirstLook.GetValueOrDefault(pick)) : null;   // 12/13: the speaker stands in the scene
                await Scene(g, pick, "");
                if (stand != null && IsInstanceValid(stand)) { Speakers.Remove(stand); stand.QueueFree(); }
                FreeWaiter();
                if (pick == "ch3_market_book" && MarketSettled() is { Length: > 0 } settled) Say(settled);
                if (pick == OathTalk) { WearFlameAfterOath(); await LeaveOathHall(g); }   // Oriid 12/16: the plates from the end of Chapter 2 on
                if (pick == "ch5_flame_muster" && StoryFlags.Has("flame.armor.worn")) _kid?.Rig?.WearFlame();   // 12/13: the sworn player puts on their own Flame suit
                if (!Alive(g)) break;
                if (due) await RunDueSetPieces(g);
                if (!Alive(g)) break;
                QuestTalksPlayed++;
                if (!StoryFlags.Has("scene." + pick)) { StoryFlags.Set("scene." + pick); QuestForced.Add($"{quest}: talk {pick} " + (Godot.FileAccess.FileExists("res://data/dialogue/" + pick + ".json") ? "is not for this run (its need is unmet)" : "has no file")); }
                Remiris.Systems.QuestCampaign.Poke();
                if (Remiris.Systems.QuestCampaign.Current != quest) { await PlayRouteEncounters(g, quest, ""); if (!Alive(g)) break; }   // 12/16: its "after" fight (and a "before" one its talks never reached)
                stuck = 0;
                continue;
            }
            if (!quest.StartsWith("q_lab_") && QuestLog.State(quest) == "active" && await PlayQuestEncounters(g, quest))
            {   // 12/13: a quest with no talk plays its encounters before its last check is set
                if (!Alive(g)) break;
                Remiris.Systems.QuestCampaign.Poke();
            }
            var open = Remiris.Systems.QuestCampaign.NonTalkChecks();
            if (open.Count == 0 && QuestLog.State(quest) != "active" && QuestLog.All.TryGetValue(quest, out var qd))
                open = qd.Heard.Concat(qd.Start).Where(c => !QuestCheck.Holds(c)).ToList();
            int lab = quest.StartsWith("q_lab_") ? System.Array.FindIndex(Labyrinths.All, l => "q_lab_" + l.Id == quest) : -1;
            if (lab >= 0 && !boardRun && QuestLog.State(quest) == "active" && labsRun.Add(lab))
            {
                if (Labyrinths.All[lab].Id == "pyre") await LeaveSliceRooms(g);
                else CloseSliceRooms();   // story lane 12/10: past the slice, no oven door to walk to
                if (!Alive(g)) break;
                await RoomsLabyrinth(g, lab);
                if (!Alive(g)) break;
                if (Labyrinths.All[lab].Id == "pyre" && !SliceRoute) { await SliceEnd(g, demo: false); PyreExitPlayed = true; }   // out onto the Crowns at dusk, then on
                Remiris.Systems.QuestCampaign.Poke();
                continue;
            }
            if (open.Count > 0)
            {
                // A person following the Pyre Echo sets labyrinth.pyre.echo by reaching him. A headless skip still forces it, and says so.
                if (open.All(c => c.Contains("labyrinth.pyre.echo")) && !_skip) { await Frame(); guard--; continue; }   // waiting on the player, not stuck
                if (open.All(JobCheck) && !_skip)
                {   // 12/30: the player robs it when and how they like (CampaignJobs.cs)
                    var job = JobQuestOf(open[0]);
                    await WaitForJobs(g, job);
                    if (!Alive(g)) break;
                    if (JobDone(job.Final)) { Remiris.Systems.QuestCampaign.Poke(); guard--; continue; }
                }
                foreach (var c in open)
                {
                    if (!_skip && c.Contains("labyrinth.pyre.echo")) continue;
                    QuestCheck.Force(c); QuestForced.Add($"{quest}: {c}");
                }
                Remiris.Systems.QuestCampaign.Poke();
                continue;
            }
            Remiris.Systems.QuestCampaign.Poke();
            await Frame();
            if (Remiris.Systems.QuestCampaign.Current == quest && ++stuck > 3)
            {   // nothing left to play or set, yet the quest will not close: close it and say so
                QuestLog.ForceDone(quest); QuestForced.Add($"{quest}: closed by force");
                Remiris.Systems.QuestCampaign.Poke(); stuck = 0;
            }
        }
        Remiris.Systems.QuestCampaign.QuestChanged -= Quest;
        if (!Alive(g)) return;
        SyncAge();
        QuestRunDone = Remiris.Systems.QuestCampaign.Finished;
        Objective = "";
        GD.Print($"[slice] reached={(QuestRunDone ? "yes" : "no")} forced={QuestForced.Count}");
        foreach (var f in QuestForced) GD.Print("[slice] " + f);
        if (!SliceRoute && RunRoute != QuestRoute)
        {   // story lane 12/10: an act on quest files hands back to the chapter code, as the chapter it replaced would
            Remiris.Systems.QuestCampaign.Stop();
            Remiris.UI.RemirisHud.HideStamina = false;
            Remiris.UI.RemirisHud.HideVitals = false;
            RestoreShadowNeedle();
            return;
        }
        if (QuestRunDone && !PyreExitPlayed && !Sliced(RunRoute)) await SliceEnd(g);   // (the ring slice ends on the oath, wherever it was started)
        if (QuestRunDone && Remiris.Platform.DemoBuild.IsDemo && Remiris.Platform.PlatformHub.Cfg.DemoEndCard.Length > 0) { await CardRaw(g, StoryDraft.Get("quest.route_end").Title, Remiris.Platform.PlatformHub.Cfg.DemoEndCard); Finished = true; }
        else if (QuestRunDone && RunRoute == SliceNextRoute) { await Card(g, StoryFlags.Has("quest.main_sc_3_12.done") ? "slice.end_causeway" : StoryFlags.Has("quest.main_sc_3_11.done") ? "slice.end_drill" : StoryFlags.Has("quest.main_sc_3_05.done") ? "slice.end_monastery" : StoryFlags.Has("quest.main_sc_3_02.done") ? "slice.end_vaults" : StoryFlags.Has("scene." + SpineTalk) ? "slice.end_spine" : StoryFlags.Has("scene.a2_who_you_house") ? "slice.end_cold" : "slice.end_market"); Autosave(); Finished = true; }
        else if (QuestRunDone && RunRoute == SliceRingRoute) { await Card(g, StoryFlags.Has("veiled_flame.sworn") ? "slice.end_sworn" : "slice.end_walked"); Autosave(); Finished = true; }
        else if (QuestRunDone) { await Card(g, "quest.route_end", QuestForced.Count > 0 ? $"\n\n{QuestForced.Count} step(s) were set by the game because their scene is not built yet." : ""); Finished = true; }
    }

    /// <summary>With the quest campaign, Act 1 is walked in the levels thread's slice rooms (shelter, Muster Stair, relief
    /// hall, shrine, temple, Observatory). Off means every talk plays where the player stands.</summary>
    public static bool QuestRooms = true;
    public Remiris.Levels.Blockout SliceLevel { get; private set; }
    /// <summary>The Festival course while the prologue quests are the ones running. Freed when the course ends.</summary>
    public Remiris.Levels.Blockout FestivalLevel { get; private set; }
    readonly Queue<string> _festTalks = new();
    public int QuestTalksWalked { get; private set; }
    /// <summary>Speakers in the slice rooms that wore the "..." story mark while the story wanted them (Ch1-2 slice pass 12/13).</summary>
    public int QuestSpotsMarked { get; private set; }
    Remiris.Levels.SliceKit _sliceKit;
    Vector3 _sliceHome;
    bool _toPyre;

    /// <summary>Festival scenes lane 12/11: the loading cover (UI/LoadVeil) lifts a frame after RunFrom's first frame, by
    /// when the quest run has built the Festival course (OpenFestival runs before its first await) and put the player there.</summary>
    async void LiftVeilSoon(int g)
    {
        await Frame();
        Remiris.UI.LoadVeil.LiftWhenSettled(FestivalLevel != null ? "festival" : "campaign");
    }

    void OpenFestival(int g, bool toShelter = true)
    {
        if (!Alive(g) || FestivalLevel != null) return;
        FestivalLevel = Remiris.Levels.Blockout.Build(_root, "festival", Center + WorldHome.Lift + new Vector3(0f, 60f, -6000f), _kid, false);
        var course = FestivalLevel?.Course;
        if (course == null) { CloseFestival(); return; }
        string origin = WorldState.Get("origin");
        _kid.RespawnAt(course.StartFor(origin), course.YawFor(origin));
        course.TalkSpot += id => { if (!_festTalks.Contains(id)) _festTalks.Enqueue(id); };
        WireFirstDeath(course);   // v10 job 5: the first death, by origin
        course.Completed += () => { if (StoryFlags.Has(Remiris.Levels.FestivalCourse.StairLostFlag)) DropOptionalFestivalTalks(); CloseFestival(); if (toShelter) OpenShelterVeiled(g); };
    }

    /// <summary>The Festival's story beats (the origin night, the speech, the Cascade, the hooded child) play on the course
    /// itself as stages; their talk cards only close their quests. Read by tests and the drop below.</summary>
    public static readonly string[] FestivalStoryTalks = { "pro_origin_", "pro_speech", "pro_cascade", "pro_hooded", "pro_stair" };
    public static bool FestivalStoryTalk(string id) => FestivalStoryTalks.Any(t => t.EndsWith("_") ? id.StartsWith(t) : id == t);
    public const string FestivalDroppedPrefix = "fest.dropped.";
    /// <summary>Festival talks that hold a choice the story keeps (the spare: the first major choice): never dropped.</summary>
    public static readonly HashSet<string> FestivalChoiceTalks = new() { "pro_spare" };
    /// <summary>Talks the last lost stair fight dropped (tests count them with the talks played).</summary>
    public static int FestivalTalksDropped { get; private set; }

    /// <summary>Oriid 12/17 (card: drop optional talks): a lost stair fight ends the night, and the child wakes in the
    /// Citadel. Festival talks not met by then (ring stalls, dais knights, the bell game, and a night card whose stage
    /// already played, like the Cascade's or a family door never opened) are dropped rather than played afterwards where
    /// the player stands, out of order. The spare's choice still plays (it is the first major choice). The story beats after the night (the wake, first light, the first death) are
    /// later quests and still play. Each dropped talk is closed (scene.ID, so quests that read it go on) and recorded
    /// (fest.dropped.ID). Origin alternatives are left alone. Returns the talks dropped.</summary>
    public static List<string> DropOptionalFestivalTalks()
    {
        var dropped = new List<string>();
        if (!QuestLog.All.Keys.Any(k => k.StartsWith("q_main_sc_p_"))) QuestLog.Load(new List<string>());
        foreach (var q in QuestLog.All.Values.Where(q => q.Id.StartsWith("q_main_sc_p_")))
            foreach (var st in q.Steps)
                foreach (var check in st.Done)
                    foreach (var alt in check.Split('|'))
                    {
                        if (!alt.StartsWith("scene:")) continue;
                        var id = alt[6..];
                        if (id.StartsWith("pro_origin_") && st.Done.Any(c => c.Split('|').Any(a => a.StartsWith("scene:pro_origin_") && a != alt && StoryFlags.Has("scene." + a[6..])))) continue;   // another origin's opening played
                        if (id.StartsWith("pro_origin_") && id != "pro_origin_" + WorldState.Get("origin") && WorldState.Get("origin") != "") continue;   // not this player's origin
                        if (id == "pro_stair" || FestivalChoiceTalks.Contains(id) || StoryFlags.Has("scene." + id)) continue;
                        StoryFlags.Set("scene." + id); StoryFlags.Set(FestivalDroppedPrefix + id);
                        dropped.Add(id);
                    }
        FestivalTalksDropped = dropped.Count;
        if (dropped.Count > 0) { QuestLog.Refresh(); Remiris.Systems.QuestCampaign.Poke(); }
        return dropped;
    }

    /// <summary>One beat of the Festival course. A raised talk plays as a scene, which sets scene.* without a force entry.
    /// A skip moves to the next unreached beat so a headless run can finish the course.</summary>
    async Task<bool> AdvanceFestival(int g)
    {
        if (FestivalLevel == null || !IsInstanceValid(FestivalLevel)) return false;
        var course = FestivalLevel.Course;
        if (course == null || course.Done) { CloseFestival(); if (QuestRoute.Length > 0) await OpenShelterVeiledTask(g); return false; }
        if (_firstDeathDue) { await FirstDeath(g); return true; }
        if (_festTalks.Count > 0)
        {
            var id = _festTalks.Dequeue();
            if (Godot.FileAccess.FileExists(Remiris.Story.Dialogue.Folder + id + ".json")) await Scene(g, id, "");
            course.TalkEnded(id);
            QuestTalksPlayed++;
            return true;
        }
        if (_skip)
        {
            _skip = false;
            var next = course.Beats.FirstOrDefault(b => !b.Reached);
            var at = next != null ? course.W(next.At.X, next.At.Y, 0.2f) : course.W(236f, -75f, 2.2f);
            _kid.RespawnAt(at, 0f);
            course.Step(at, 0.5f, false);
            course.Step(at, 0.5f, false);
        }
        Objective = course.GoalNow;
        await Frame();
        return FestivalLevel != null;
    }

    void CloseFestival()
    {
        if (FestivalLevel != null && IsInstanceValid(FestivalLevel)) FestivalLevel.QueueFree();
        FestivalLevel = null;
        _festTalks.Clear();
    }

    // ---- crash hunt 12/11 (Oriid: "it hits a snag and just stops running"; "Don't show the player the game loading"): building
    // the shelter rooms or a labyrinth took one 1.8-2.2 s frame on the cloud box, in plain view. The loading cover goes up
    // first, is drawn, then the build runs, and the cover lifts once the new place has settled.
    /// <summary>Tests: builds done under the loading cover.</summary>
    public int VeiledBuilds { get; private set; }
    async Task CoverForBuild(int g, string why)
    {
        Remiris.UI.LoadVeil.Cover(GetTree(), why);
        VeiledBuilds++;
        await Frame(); await Frame();   // the cover is on screen before the long frame
    }
    async void OpenShelterVeiled(int g) => await OpenShelterVeiledTask(g);
    async Task OpenShelterVeiledTask(int g)
    {
        if (SliceLevel != null) return;
        await CoverForBuild(g, "shelter");
        if (!Alive(g)) { Remiris.UI.LoadVeil.LiftWhenSettled("shelter"); return; }
        OpenShelterFromCourse();
        Remiris.UI.LoadVeil.LiftWhenSettled("shelter");
    }

    void OpenShelterFromCourse()
    {
        if (SliceLevel != null) return;
        SliceLevel = Remiris.Levels.Blockout.Build(_root, "slice_spaces", Center + WorldHome.Lift + new Vector3(0f, 60f, -3000f), _kid, false);
        _sliceKit = SliceLevel.Kit as Remiris.Levels.SliceKit;
        if (_sliceKit != null) { _sliceKit.ToPyre += () => _toPyre = true; _sliceKit.Rested += () => { TakeRest("shelter_shrine"); Autosave(); }; }   // story lane 12/09: the shrine rests and saves (12/16: and sets a rest flag)
        if (SliceLevel.SpawnAt("shelter_cots", out var at, out var yaw)) _kid.RespawnAt(at, yaw);
    }

    /// <summary>The Act 1 quests walked in the slice rooms (shelter to Observatory). Later Act 1 quests play where the player stands.</summary>
    public static readonly HashSet<string> SliceRoomQuests = new() { "q_main_sc_1_01", "q_main_sc_1_02", "q_main_sc_1_03", "q_main_sc_1_04", "q_main_sc_1_05", "q_main_sc_1_06" };
    void CloseSliceRooms()
    {
        if (SliceLevel != null && IsInstanceValid(SliceLevel)) SliceLevel.QueueFree();
        SliceLevel = null; _sliceKit = null;
    }

    async Task EnterSliceRooms(int g, string quest)
    {
        if (!QuestRooms || SliceLevel != null || !SliceRoomQuests.Contains(quest)) return;
        // 12/31: straight from the Festival the player still stands at the end of that course, up in its pocket: home is the plaza then
        // (it used to be kept as home, and after the Pyre the player was put back into thin air)
        _sliceHome = Mathf.Abs(_kid.GlobalPosition.Y - Center.Y) > 200f || Flat(_kid.GlobalPosition - Center) > 2500f ? Center + Vector3.Up * 0.05f : _kid.GlobalPosition;
        await CoverForBuild(g, "rooms");
        if (!Alive(g) || SliceLevel != null) { Remiris.UI.LoadVeil.LiftWhenSettled("rooms"); return; }
        SliceLevel = Remiris.Levels.Blockout.Build(_root, "slice_spaces", Center + WorldHome.Lift + new Vector3(0f, 60f, -3000f), _kid, false);
        await Frame(); await Frame();
        Remiris.UI.LoadVeil.LiftWhenSettled("rooms");
        if (!Alive(g) || !IsInstanceValid(SliceLevel)) return;
        _sliceKit = SliceLevel.Kit as Remiris.Levels.SliceKit;
        if (_sliceKit != null) { _sliceKit.ToPyre += () => _toPyre = true; _sliceKit.Rested += () => { TakeRest("shelter_shrine"); Autosave(); }; }   // story lane 12/09: the shrine rests and saves (12/16: and sets a rest flag)
        var first = SliceLevel.Data.Rooms.FirstOrDefault();
        if (first != null) _kid.RespawnAt(SliceLevel.Entry(first.Id), Mathf.Pi);   // face into the room
    }

    /// <summary>Leaving for the labyrinth: the player goes through the Observatory's oven door (or a skip stands in).</summary>
    async Task LeaveSliceRooms(int g)
    {
        if (SliceLevel == null) return;
        Objective = StoryDraft.Get("quest.to_pyre").Body;
        while (Alive(g) && IsInstanceValid(SliceLevel) && !_toPyre)
        {
            if (_skip && Cutscene.Instance != null && IsInstanceValid(Cutscene.Instance) && Cutscene.Instance.Playing) { _skip = false; Cutscene.Instance.DebugSkip(); }
            else if (_skip) { _skip = false; _toPyre = true; }
            await Frame();
        }
        if (IsInstanceValid(SliceLevel)) SliceLevel.QueueFree();
        SliceLevel = null; _sliceKit = null;
        if (Alive(g)) { _kid.GlobalPosition = _sliceHome; _kid.Velocity = Vector3.Zero; }
        await Frame();
    }
    /// <summary>Where the player is put down after the slice rooms (tests).</summary>
    public Vector3 SliceHome => _sliceHome;

    /// <summary>Ch1-2 slice pass (12/13): the first time the story crosses into a chapter, its name comes up as a line
    /// ("Chapter 2: The Writ"), once per playthrough. Before (the Festival and the years) gets no line.</summary>
    public const string FlagChapterTitled = "chapter.titled.";
    public string LastChapterTitle { get; private set; } = "";
    void TitleChapter()
    {
        string ch = Remiris.Story.StoryChapters.Current;
        if (ch == Remiris.Story.StoryChapters.Before || StoryFlags.Has(FlagChapterTitled + ch)) return;
        StoryFlags.Set(FlagChapterTitled + ch);
        LastChapterTitle = Remiris.Story.StoryChapters.Label(ch);
        if (LastChapterTitle.Length > 0) Ui?.Subtitle(LastChapterTitle);
    }

    /// <summary>True when one of these talks has a speaker standing in the slice rooms and it has now been played there.</summary>
    async Task<bool> WalkToTalk(int g, List<string> either)
    {
        if (_sliceKit == null || !IsInstanceValid(_sliceKit)) return false;
        bool Open(Remiris.Levels.SliceKit.Spot s) => either.Contains(s.Talk) && !s.Done && (s.Need.Length == 0 || Dialogue.Session.Met(s.Need)) && (s.When != "night" || _sliceKit.IsNight());
        bool stone = either.Contains("a1_awaken") && _sliceKit.StoneAt != Vector3.Zero;
        if (!stone && !_sliceKit.Spots.Any(Open)) return false;
        var marks = new Dictionary<Remiris.Levels.SliceKit.Spot, Label3D>();
        void Mark()
        {   // Ch1-2 slice pass (12/13): the speaker the story wants now wears the same "..." as a speaker who comes to you
            foreach (var s in _sliceKit.Spots)
            {
                bool want = Open(s) && !_sliceKit.Talk.Running && s.Body != null && IsInstanceValid(s.Body);
                if (want && !marks.ContainsKey(s))
                {
                    var m = new Label3D { Name = "StoryMark", Text = "...", Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 64, PixelSize = 0.004f, OutlineSize = 10, Position = new Vector3(0f, 1.55f, 0f), Modulate = new Color(1f, 0.85f, 0.4f) };
                    s.Body.AddChild(m); marks[s] = m; QuestSpotsMarked++;
                }
                else if (!want && marks.Remove(s, out var gone) && IsInstanceValid(gone)) gone.QueueFree();
            }
        }
        try
        {
            while (Alive(g) && IsInstanceValid(_sliceKit) && !either.Any(t => StoryFlags.Has("scene." + t)))
            {
                Mark();
                if (_skip && Cutscene.Instance != null && IsInstanceValid(Cutscene.Instance) && Cutscene.Instance.Playing) { _skip = false; Cutscene.Instance.DebugSkip(); }
                else if (_skip)
                {
                    _skip = false;
                    if (_sliceKit.Talk.Running) _sliceKit.Talk.Through();
                    else if (stone) { _kid.GlobalPosition = _sliceKit.StoneAt + new Vector3(0f, 0.3f, -1.5f); _kid.Velocity = Vector3.Zero; _sliceKit.Talk.Start("a1_awaken"); }
                    else if (_sliceKit.Spots.FirstOrDefault(Open) is { } s) { _kid.GlobalPosition = s.At + new Vector3(0f, 0.3f, -1.2f); _kid.Velocity = Vector3.Zero; }
                    else return false;
                }
                await Frame();
            }
        }
        finally { foreach (var m in marks.Values) if (IsInstanceValid(m)) m.QueueFree(); }
        return Alive(g) && either.Any(t => StoryFlags.Has("scene." + t));
    }

    /// <summary>The talks that share one either-or check with this talk, limited to those meant for this player.</summary>
    static List<string> Alternatives(string talk)
    {
        var step = Remiris.Systems.QuestCampaign.Step;
        if (step == null) return new() { talk };
        foreach (var check in step.Done)
        {
            var sides = check.Split('|').Select(x => x.Trim()).Where(x => x.StartsWith("scene:") || x.StartsWith("talked:")).Select(x => x[(x.IndexOf(':') + 1)..]).ToList();
            if (sides.Count > 1 && sides.Contains(talk))
            {   // story lane 12/10: only the sides this run can play (the edge talks are for the absolutes); none: the first, listed as not for this run
                var ok = sides.Where(Remiris.Systems.QuestCampaign.ForThisPlayer).ToList();
                var play = ok.Where(Dialogue.Playable).ToList();
                // 12/16 route run: a household's own talk (a2_winter_brin ...) once the door is chosen; no card of raw talk ids
                if (HouseholdKey() is var hk && hk != "none" && play.FirstOrDefault(t => t.EndsWith("_" + hk)) is string mine
                    && play.All(t => HouseholdKeys.Any(k => t.EndsWith("_" + k)))) return new() { mine };
                return play.Count > 0 ? play : ok.Take(1).ToList();
            }
        }
        return new() { talk };
    }

    bool _bareRoute;
    /// <summary>Audit 12/16: the first route hides health, stamina and boss bars only until the Awakening.</summary>
    public static bool BareHud(bool firstRoute, bool awakened) => firstRoute && !awakened;

    /// <summary>The body follows the story's age flags (the time skip and the Awakening set them in their talks).</summary>
    void SyncAge()
    {
        if (StoryFlags.Has("aging.adult") && !StoryFlags.Has("campaign.awakened")) StoryFlags.Set("campaign.awakened");   // the Awakening is behind
        if (_bareRoute && Remiris.UI.RemirisHud.HideVitals && StoryFlags.Has("campaign.awakened")) { Remiris.UI.RemirisHud.HideVitals = false; Remiris.UI.RemirisHud.HideStamina = false; }   // audit 12/16: bars on from the Awakening
        if (StoryFlags.Has("aging.adult") && AgeStage.Current != Age.Adult) AgeStage.Set(Age.Adult);
        else if (StoryFlags.Has("aging.teen") && AgeStage.Current == Age.Child) AgeStage.Set(Age.Teen);
        bool child = AgeStage.Current == Age.Child;
        if (_kid != null && IsInstanceValid(_kid) && _kid.ChildMode != child) SetChild(child);
        if (StoryFlags.Has("campaign.awakened")) EnsureRamiriCrystal(_kid);
    }

    public static int RamiriCrystalsGiven;
    /// <summary>12/16 audit B4: past the Awakening the player's powers draw on the Ramiri pool alone. Without a Ramiri crystal
    /// in the crystal slot the old element magazines (30 a power, four spares, nothing in the story refills them) refused
    /// every cast once they ran dry. The Awakening seats the crystal; a chapter jump, an old save or NG+ gets it here too.</summary>
    public static bool EnsureRamiriCrystal(PlayerController p)
    {
        if (p == null || !IsInstanceValid(p) || p.Inventory == null || p.Energy == null) return false;
        var inv = p.Inventory;
        if (inv.EquippedMagazine?.Def != null && inv.EquippedMagazine.Def.Ramiris) return false;
        float part = p.Energy.MaxEnergy > 0f ? p.Energy.Energy / p.Energy.MaxEnergy : 1f;
        var held = inv.Items.Select(x => x.Item).FirstOrDefault(i => i?.Def != null && i.Def.Ramiris);
        if (held != null) { if (!inv.EquipTo(held, Remiris.Inventory.EquipSlot.Magazine)) return false; }
        else inv.ForceEquip(Remiris.Items.ItemDatabase.Create(Remiris.Items.ItemDatabase.RamirisMax), Remiris.Inventory.EquipSlot.Magazine);
        p.Energy.Restore(part * p.Energy.MaxEnergy);   // the same share of the deeper pool
        RamiriCrystalsGiven++;
        return true;
    }

    async Task Play(string ch, int g)
    {
        switch (ch)
        {
            case "end": await EndingCards(g); break;
        }
    }

    // ------------------------------------------------------------------ chapters
    public static string Household()
    {
        foreach (var k in new[] { "household.brin", "household.pell", "household.rook", "household.tovik", LockdownDay1.FlagNomad, LockdownDay1.FlagNone })
            if (StoryFlags.Has(k)) return k;
        return LockdownDay1.FlagNone;
    }

    // The chapters' set pieces, shared with the acts on quest files (SetPieces): the same fights either way.
    async Task CascadeHold(int g)
    {
        bool fifth = StoryFlags.Has(CartFlag + "stopped");   // 12/31: the cart that never came: one grate in five stays shut
        await Survive(g, Constants.CampaignCascadeSeconds, "The Second Cascade: hold the plaza", i =>
            fifth && i % 5 == 4 ? null : Spawn(i % 3 == 2 ? "thrall_pack" : "thrall", FoeRing(_kid.GlobalPosition, i * 1.7f, 24f)));
        if (!Alive(g)) return;
        ClearEnemies();
    }
    /// <summary>12/16 design audit job 17: the Cascade's Warden is Ysgar, the First Fang, met here (enc_1_12: talk, honour
    /// duel, bested not killed). A run where he is already dead or the file is missing keeps the old nameless Warden.</summary>
    async Task CascadeWarden(int g)
    {
        if (Encounters.Get(CascadeCaptainFight) is { } d && Encounters.CaptainPresent(d) && !Encounters.Over(d.Id))
        {
            await StageFight(g, d);
            if (Alive(g)) Encounters.Report(d.Id, "won");
        }
        else
            await Fight(g, "The Second Cascade: bring down the Warden", () => new[]
            {
                Boss("thrall_warden", Ring(0.5f, 14f), "Warden", 1f, "warden"), Spawn("thrall_pack", Ring(0.9f, 16f)), Spawn("thrall_pack", Ring(0.1f, 16f)),
            });
        await Card(g, "1.3.done");
    }
    public const string CascadeCaptainFight = "enc_1_12";

    /// <summary>12/13 Chapter 1 trial (Oriid's chapter map card): one duel that shows the player can fight. The Cult paymaster
    /// who hands the Guardsman his coin stands between the player and the cellar; the writ talk follows (ch1_writ).</summary>
    async Task TrialDuel(int g)
    {
        // 12/29 slice: the duel is in the cellar itself when the player has just got into it
        var cellar = Remiris.Levels.BreakIn.Of("guardhouse");
        bool inCellar = cellar != null && StoryFlags.Has("breakin.guardhouse.done") && Flat(_kid.GlobalPosition - cellar.GlobalPosition) < cellar.D.Radius;
        await Fight(g, "Under the guardhouse: bring down the paymaster", () => 
        {   // 12/31: he stood on the handler's body, which has no blow at all, so the duel never tested anybody. Now he fights as the streets' elites do.
            var e = Boss("cultist", inCellar ? cellar.W(cellar.D.Goal + new Vector3(-2.2f, 0.05f, -2.2f)) : Ring(0.5f, 10f), "The paymaster", Constants.CampaignTrialDuelHealthMult, "paymaster");
            Remiris.Levels.StreetDangers.Tough(e, 1f);
            return new[] { e };
        });
    }

    public const string TeenFightDone = "ch1.teen_fight.done";
    public EnemyAI TeenFootpad { get; private set; }
    /// <summary>Design audit 12/16 [DRAFT - Claude]: the teen job ends on the first fight the player can win. A footpad
    /// steps out for the job's pay as the player comes to collect it: one ordinary foe, the household's practice cleaver.
    /// Like every defeat in the city he turns to stone and is back on his feet in a day. Runs once per save.</summary>
    async Task TeenJobFight(int g)
    {
        if (!Alive(g) || StoryFlags.Has(TeenFightDone) || _kid == null || !IsInstanceValid(_kid)) return;
        StoryFlags.Set(TeenFightDone);
        if (_kid.Combat != null && _kid.Combat.Weapon == null)
        {   // a run that skipped the years still gets the household's cleaver
            var blade = Remiris.Items.ItemDatabase.Create(Remiris.Items.ItemDatabase.StreetCleaver);
            if (_kid.Inventory.TryAdd(blade)) { _kid.Inventory.EquipTo(blade, Remiris.Inventory.EquipSlot.LeftHand); _kid.Combat.ApplyWeapon(blade.Def); }
        }
        var fwd = -_kid.GlobalBasis.Z; fwd.Y = 0f;
        fwd = fwd.LengthSquared() > 0.01f ? fwd.Normalized() : Vector3.Forward;
        var at = _kid.GlobalPosition;
        await Fight(g, "A footpad wants the job's pay: put him down", () =>
        {
            var e = TeenFootpad = Spawn("cultist", Clear(at + fwd * Constants.TeenFightDistance));
            e.AddChild(new Label3D
            {
                Text = "Footpad", Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 36, PixelSize = 0.004f, OutlineSize = 8,
                Position = new Vector3(0, 2.2f, 0), Modulate = new Color(0.95f, 0.9f, 0.8f),
            });
            return new[] { e };
        });
        StoryFlags.Set("ch1.teen_fight.won");
        GD.Print($"[teen-fight] won at {Time.GetTicksMsec() / 1000f:0.0}s room={_sliceKit?.Name}");
    }

    /// <summary>Ch1-2 slice pass (12/13): the Cult's night shift at House Veyra's warehouse, when the player came in by the coal
    /// door or forced the crates. The sealed order (a day's wait) skips it: the crates had already gone.</summary>
    async Task NightShift(int g)
    {
        if (StoryFlags.Has("ch2.job.seal") || StoryFlags.Has("breakin.vein_warehouse.ghost")) return;   // 12/30: got in unseen, nobody comes
        var at = _kid.GlobalPosition;
        // in the warehouse itself they come at the player from the loading hall, not out of its walls
        var store = Remiris.Levels.BreakIn.Of("vein_warehouse");
        if (store != null && Flat(at - store.GlobalPosition) < store.D.Radius)
        {
            await Fight(g, "The night shift: put down the carters", () => new[] { new Vector3(2f, 0.05f, 2.4f), new Vector3(-1.5f, 0.05f, 3f), new Vector3(2f, 0.05f, -2f) }.Select(q => Spawn("cultist", store.W(q))).ToArray());
            return;
        }
        await Fight(g, "The night shift: put down the carters", () => new[]
        {
            Spawn("cultist", at + new Vector3(5f, 0f, 6f)), Spawn("cultist", at + new Vector3(-5f, 0f, 6f)), Spawn("cultist", at + new Vector3(0f, 0f, 10f)),
        });
    }

    /// <summary>Chapter 3 pacing pass (12/13): the way down under the Warrenrow digs to the Mender's lab is held by what he
    /// makes. Fight under the low roof, where the flock can't dive.</summary>
    async Task DigsFight(int g)
    {
        // 12/31: the captives from the Mender's lab (enc_2_10 "protect") stand in this fight, and the talk after it says how they came through
        var at = _kid.GlobalPosition; Charges keep = null;
        await Fight(g, "Under the digs: get past the Mender's flock", () =>
        {
            keep = KeepThrough(keep, "enc_2_10", at);
            return new[] { Spawn("skirler", at + new Vector3(6f, 0f, 6f)), Spawn("skirler", at + new Vector3(-6f, 0f, 6f)), Spawn("thrall", at + new Vector3(0f, 0f, 10f)),
                Spawn("thrall_hulk", at + new Vector3(3f, 0f, 11f)) };   // 12/31: a flock with its big one, not a pair; nothing comes from behind (one whole-game bot in four gave up here)
        });
        if (keep == null || !IsInstanceValid(keep)) return;
        if (Alive(g)) keep.Settle(true); else keep.QueueFree();
    }
    /// <summary>The people an encounter file names, standing through a fight the campaign builds by hand. Called at the start of every
    /// try: whoever is still up stays, and after a try that lost them all they stand there again.</summary>
    Charges KeepThrough(Charges keep, string enc, Vector3 middle)
    {
        string word = Charges.WordOf(Encounters.Get(enc));
        if (word.Length == 0 || keep != null && IsInstanceValid(keep) && !keep.Lost) return keep;
        if (keep != null && IsInstanceValid(keep)) keep.QueueFree();
        keep = Charges.Raise(_root, enc, word, middle, _kid, () => Enemies.Where(IsInstanceValid), () => Fighting);
        if (keep != null) keep.Tell = line => Say(line);
        return keep;
    }

    bool _craneIntro;
    Task CraneIntro(int g) => _craneIntro ? Task.CompletedTask : CraneIntroOnce(g);
    async Task CraneIntroOnce(int g)
    {
        _craneIntro = true;
        await Talk(g, "Dockhand", "2.1.intro", Center + new Vector3(4f, 0f, 26f), new HumanRig.Look { Shirt = new Color("#6B5A3A"), Pants = new Color("#3A3A3A") });
    }
    async Task CraneYard(int g)
    {
        await Card(g, "2.1.objective");
        var a = GoTo("crane_yard");
        await Fight(g, "Pens on the Crane Line: clear the yard", () => new[]
        {
            Spawn("cultist", a.W(new Vector3(-8f, 0.05f, 4f))), Spawn("cultist", a.W(new Vector3(8f, 0.05f, 2f))), Spawn("thrall", a.W(new Vector3(0f, 0.05f, -4f))),
            Spawn("cultist", a.W(new Vector3(0f, 0.05f, 6f))), Spawn("thrall", a.W(new Vector3(4f, 0.05f, -5f))),   // 12/31: three of them never touched an average player
        });
        await Card(g, "2.1.pens");   // story lane 12/10 read-through: Kessel is not here; he walks behind the Choke 3 assault and is hunted in Act 3 (q_hunt_shepherd)
        GoHome();
    }

    /// <summary>Act 3's city comes alive (clock, weather, crowds, law, sound) and the board's intro plays once.
    /// Story lane 12/10: split from the board so the act3 route can open the act before its story talks.</summary>
    async Task Act3Open(int g)
    {
        SetChild(false);
        // open play: the city clock runs, weather comes and goes, people keep hours
        Remiris.World.Weather.Active = true;
        Remiris.World.SkyDriver.Attach(_root, _kid);
        RingFolk.Build(_root, Center);
        StreetDirector.Attach(_root, _kid, () => Fighting || Talking);
        if (Law.Enabled && Law.Current == null) Law.Attach(this, _kid).Notice += line => Ui?.Subtitle(line);
        Remiris.City.CityLife.AttachIfEnabled(_root, _kid, Center, "lumen_ring", () => Fighting || Talking);   // v9.0 M4 city life, --city-life
        Remiris.Systems.CityWorks.LookAll(_root);   // integration glue: the funded works stand in the city at their stage
        Remiris.Audio.SoundManager.AttachWorld(_root, _kid, () => Fighting && !Unseen, () => Talking);   // v9 audio runtime
        if (!StoryFlags.Has("campaign.board.seen"))
        {
            GoHome();
            await Talk(g, "Guard archivist", "3.intro", Center + new Vector3(4f, 0f, 26f), new HumanRig.Look { Shirt = new Color("#4A3A5A"), Pants = new Color("#2A2A30"), Hair = new Color("#C8C8C8") });
            await Converse(g, "board_archivist", "Guard archivist");
            await Scene(g, "a3_six_faces", "Guard captain");
            StoryFlags.Set("campaign.board.seen");
        }
    }

    /// <summary>The Open Board: free roam between the hunts, the trials, Field Grammar and the Citadel bell, until the bell rings.</summary>
    async Task Act3Roam(int g)
    {
        await Card(g, "3.board");
        if (!StoryFlags.Has("companion.kaelin.asked") && !Companion.Recruited)
        {
            StoryFlags.Set("companion.kaelin.asked");
            await Converse(g, "companion_recruit", Companion.DisplayName);
        }
        Companion.SpawnBeside(_root, _kid);
        if (PendingTrial >= 0) { int t0 = PendingTrial; PendingTrial = -1; await BoardTrial(g, t0); }
        var hunts = new (string id, string sign)[] { ("kessel", "Sign_Veinworks"), ("varn", "Sign_Dustveil"), ("ondrak", "Sign_Warrenrow"), ("saur", "Sign_Crown"), ("ruhl", "Sign_Processional") };   // the Vestal was cut (Oriid card, 12/02/2026 17:07 ET)
        var bell = GatePoint("Sign_Citadel", 14f);
        while (Alive(g))
        {
            ClearMarkers();
            var spots = new List<(Node3D m, string kind, int idx)>();
            for (int i = 0; i < hunts.Length; i++)
                if (!PriestResolved(hunts[i].id)) spots.Add((Marker(GatePoint(hunts[i].sign, 10f), new Color("#E05050"), StoryDraft.Priests.First(p => p.Id == hunts[i].id).Name), "hunt", i));
            for (int i = 0; i < StoryDraft.Trials.Length; i++)
                if ((!StoryFlags.Has(FlagTrial + i) || StoryFlags.Has(BoardBegun(i)) || Labyrinths.All[i].Id == "draw" && !StoryFlags.Has(DrawHeard)) && Labyrinths.Known(Labyrinths.All[i])) spots.Add((Marker(TrialStart(i), new Color("#F2C94C"), StoryDraft.Trials[i]), "trial", i));
            for (int i = 0; i < GrammarFragments; i++)
                if (!StoryFlags.Has(FlagGrammar + i)) spots.Add((Marker(GrammarPoint(i), new Color("#7FB8FF"), "Field Grammar", 0.35f), "grammar", i));
            spots.Add((Marker(bell, new Color("#FFFFFF"), "Citadel bell"), "bell", 0));
            string board = $"The Open Board: priests {PriestsDown()}/{PriestCount} · trials {TrialsDone()}/7 · Field Grammar {GrammarPct()}%";
            if (GrammarPct() < Constants.EndingGrammarNeed) board += "\n" + GrammarWords("3.grammar_goal");   // 12/16: where and how, and why it matters
            Objective = board;
            // free roam until the player walks into something
            (Node3D m, string kind, int idx) hit = default;
            while (Alive(g) && hit.m == null)
            {
                if (_skip)
                {   // bots and tests: the asked-for hunt, else Field Grammar up to the seal's need (12/16: bot runs reach a good ending), else the bell
                    _skip = false;
                    hit = (DebugSpareNext || DebugHuntsFirst) && spots.Any(x => x.kind == "hunt") ? spots.First(x => x.kind == "hunt")
                        : GrammarPct() < Constants.EndingGrammarNeed && spots.Any(x => x.kind == "grammar") ? spots.First(x => x.kind == "grammar")
                        : spots.Last();
                    break;
                }
                foreach (var s in spots)
                {
                    float r = s.kind == "grammar" ? 1.6f : 2.4f;
                    if (Flat(s.m.GlobalPosition - _kid.GlobalPosition) > r) continue;
                    if (s.kind == "grammar") { hit = s; break; }
                    Ui.Prompt = s.kind == "bell" ? "[E] Ring the bell" : s.kind == "trial" ? "[E] Go into the labyrinth" : "[E] Confront the priest";
                    if (Input.IsActionJustPressed(InputActions.Use)) { hit = s; break; }
                }
                if (hit.m == null && spots.All(s => Flat(s.m.GlobalPosition - _kid.GlobalPosition) > 2.4f))
                {
                    Ui.Prompt = "";
                    if (Companion.SoulWaiting)
                    {   // the oath-bound soul gathers where the Ring's light does; the player can see it from anywhere on the plaza
                        var soulAt = Center + Vector3.Up * (DaisTop + 1.2f);
                        if (_soul == null || !IsInstanceValid(_soul)) _soul = SoulMarker(soulAt);
                        if (Flat(soulAt - _kid.GlobalPosition) <= Constants.SoulClaimRadius)
                        {
                            Ui.Prompt = $"[E] Claim {Companion.DisplayName}'s soul";
                            if (Input.IsActionJustPressed(InputActions.Use) || DebugClaimSoul)
                            {
                                DebugClaimSoul = false; Ui.Prompt = "";
                                Companion.ClaimSoul(_root, _kid);
                                StoryFlags.Set("companion.kaelin.returned"); Records.Keep("oath_kaelin");
                                _soul.QueueFree(); _soul = null; SoulsClaimed++;
                                await Card(g, "companion.returned");
                            }
                        }
                    }
                    RingSeat2Tick();   // plan job 8: the partner has the ring too (Greet and Antagonise; talks stay seat 1's)
                    if (RingTalkTick() is { } talkTo) { Ui.Prompt = ""; await FolkTalk(g, talkTo); }
                }
                if (StreetDirector.Instance != null && IsInstanceValid(StreetDirector.Instance) && StreetDirector.Instance.TakeTalk())
                {   // a street moment the player walked into: the next unseen Lumen Ring scene from the story's library
                    var ev = StreetEvents.FirstOrDefault(e => !StoryFlags.Has("scene." + e.Id) && (!e.NightOnly || Remiris.World.CityClock.Part == Remiris.World.DayPart.Night));
                    if (ev.Id != null) await Scene(g, ev.Id, ev.Speaker);
                }
                bool ours = !Remiris.World.CitySky.Running;   // 12/30: over the open city the sky runs both already
                if (ours ? Remiris.World.CityClock.Tick((float)GetProcessDeltaTime()) : Remiris.World.CitySky.MinuteTurned)
                    Objective = $"{board}\n{Remiris.World.CityClock.Label} · {Remiris.World.Weather.Label}";
                if (ours) Remiris.World.Weather.Tick((float)GetProcessDeltaTime());
                await Frame();
            }
            Ui.Prompt = "";
            if (!Alive(g)) return;
            switch (hit.kind)
            {
                case "grammar":
                    StoryFlags.Set(FlagGrammar + hit.idx);
                    _kid.Post($"Field Grammar {GrammarPct()}%");
                    Remiris.Audio.AudioHooks.Play("pickup");
                    if (GrammarPct() == 10) await Card(g, "3.grammar");
                    if (GrammarPct() % 30 == 0) await FeedAffinity(g);
                    break;
                case "trial":
                    bool had = StoryFlags.Has(FlagTrial + hit.idx);
                    await BoardTrial(g, hit.idx);
                    if (!Alive(g)) return;
                    if (!had && StoryFlags.Has(FlagTrial + hit.idx))
                    {
                        await FeedAffinity(g);
                        if (!StoryFlags.Has(Labyrinths.Prefix + "rabbit_way") && Labyrinths.All.Where(d => d.How == Labyrinths.Found.MapAfterSecond).All(d => Labyrinths.Cleared(d.Id)))
                        {   // placeholder until the Rabbit Folk exist in the build: word of the hidden one reaches the player
                            StoryFlags.Set(Labyrinths.Prefix + "rabbit_way");
                            await Card(g, "3.rabbit_way");
                        }
                    }
                    break;
                case "hunt":
                    var (id, sign) = hunts[hit.idx];
                    await Card(g, "3.priest." + id);
                    if (!await HuntTrail(g, id, sign)) break;   // 12/16: the hunt's seed, trail and first face before the stand
                    string where = id switch { "varn" => "cistern", "ruhl" => "cistern", "ondrak" => "crane_yard", "kessel" => "crane_yard", _ => "" };
                    var back = _kid.GlobalPosition;
                    if (where == "") await PriestFight(g, id, GatePoint(sign, 4f), allowSpare: true);
                    else
                    {
                        var ar = GoTo(where); await PriestFight(g, id, ar.W(ar.Goal), allowSpare: true);
                        if (StoryFlags.Has(FlagPriestDead + id)) await Scene(g, "a3_stand_" + id, StoryDraft.Priests.First(x => x.Id == id).Name);   // the Stand: what is done with what the priest leaves
                        Place(back + new Vector3(0, 0, 2f));
                    }
                    if (Companion.CanWalkBeside && !Companion.OathSworn && !StoryFlags.Has("companion.kaelin.oath_asked"))
                    {   // after the first hunt together
                        StoryFlags.Set("companion.kaelin.oath_asked");
                        await Converse(g, "companion_oath", Companion.DisplayName);
                    }
                    break;
                case "bell":
                    if (GrammarPct() < Constants.EndingGrammarNeed) Ui.Subtitle(GrammarWords("3.grammar_short"));   // 12/16: the cost said before the bell, not found at the moon
                    int pick = await Card(g, "3.lever", "Ring it (start Chapter 5)", "Not yet");
                    if (pick == 0) { ClearMarkers(); return; }
                    break;
            }
        }
    }

    /// <summary>Act 4 opens: the companion beside the player, the seal's strength from Act 3's hunts, the act's card.
    /// Story lane 12/10: split so the act4 route and the chapter share the same pieces.</summary>
    async Task Act4Open(int g)
    {
        SetChild(false);
        Companion.SpawnBeside(_root, _kid);
        int spared = StoryDraft.Priests.Count(p => StoryFlags.Has(FlagPriestSpared + p.Id));
        int alive = StoryDraft.Priests.Count(p => p.Id != "cassius" && !PriestResolved(p.Id));
        SealIntegrity = Mathf.Clamp(100 - spared * Constants.CampaignSealPerSpared - alive * Constants.CampaignSealPerAlive, 0, 100);
        await Card(g, "4.intro");
    }

    /// <summary>The Clock starts: the living priests move near the core, the spared ones kneel and die in the seal-break.</summary>
    async Task Act4Clock(int g)
    {
        int spared = StoryDraft.Priests.Count(p => StoryFlags.Has(FlagPriestSpared + p.Id));
        int alive = StoryDraft.Priests.Count(p => p.Id != "cassius" && !PriestResolved(p.Id));
        if (alive > 0) await Scene(g, "mb_clock_hunts", "");   // the Clock starts while priests live
        if (spared > 0) await Scene(g, "mb_clock_kneel", "");
        if (spared > 0)
        {   // LOCKED (Oriid 11/30): spared priests die in the Act 4 seal-break
            foreach (var p in StoryDraft.Priests.Where(p => StoryFlags.Has(FlagPriestSpared + p.Id))) StoryFlags.Set(FlagPriestDead + p.Id);
            await Card(g, "4.spared_die");
        }
    }

    /// <summary>Read-through 12/10: a Cult scout squad shuts a road (Act 3, before Kaelin and Lirael).</summary>
    async Task ScoutFight(int g)
    {
        var at = _kid.GlobalPosition;
        await Fight(g, "Cult scouts: clear the road", () => new[]
        {
            Spawn("cultist", at + new Vector3(6f, 0f, 5f)), Spawn("cultist", at + new Vector3(-6f, 0f, 5f)), Spawn("cultist", at + new Vector3(0f, 0f, 9f)),
        });
    }

    /// <summary>Read-through 12/10: the Cult pushes the bell plaza stair before the Vow; hold it.</summary>
    async Task BellPush(int g)
    {
        await Survive(g, Constants.CampaignCascadeSeconds, "The bell stair: hold until the pushes stop", i =>
            Spawn(i % 3 == 2 ? "cultist" : "thrall", FoeRing(_kid.GlobalPosition, i * 1.7f, 24f)));   // 12/31: they came to the plaza while the player stood up at the Citadel
        if (!Alive(g)) return;
        ClearEnemies();
    }

    /// <summary>Act 5 opens: the companion, the act's card, and what the last scenes read (evil run, priests alive, best ready).
    /// Story lane 12/10: split so the act5 route and the chapter share the same pieces.</summary>
    async Task Act5Open(int g)
    {
        SetChild(false);
        Companion.SpawnBeside(_root, _kid);
        await Card(g, "5.intro");
        // what the last scenes read (design audit 12/16: one ending rule, Story/EndingRule.cs): the evil run is Oriid's gate,
        // and Best needs all seven trials, Field Grammar 100 and the labyrinths' own steps
        EndingRule.Stamp(TrialsDone(), GrammarPct(), Labyrinths.BestReady);
        if (WorldState.GetInt("seal_break.priests_alive", -1) < 0) WorldState.Set("seal_break.priests_alive", PriestCount - PriestsDown());
    }

    /// <summary>The tomb opens after the accounts; its card shows while the tomb is not yet walked. Returns its labyrinth index.</summary>
    async Task<int> TombOpens(int g)
    {
        StoryFlags.Set(Labyrinths.Prefix + "tomb_open");
        StoryFlags.Set(Labyrinths.Prefix + "dawnlight.known");   // 12/16: the accounts' card is how the player hears of the tomb (q_lab_dawnlight's heard check)
        // story thread, 12/02/2026: Dawnlight opens the moon gate, so the tomb is on the road to the end (Draw stays optional)
        int tomb = System.Array.FindIndex(Labyrinths.All, d => d.How == Labyrinths.Found.FirstKingsTomb);
        if (tomb >= 0 && !StoryFlags.Has(FlagTrial + tomb)) await Card(g, "5.tomb");
        return tomb;
    }

    Arena _cassiusAt;
    /// <summary>The way to the core, where Cassius waits.</summary>
    async Task CassiusApproach(int g)
    {
        await Card(g, "5.objective");
        if (!MoonUp) _cassiusAt = GoTo("core");
    }

    /// <summary>The door: Cassius at the core. No spare (canon).</summary>
    async Task CassiusFight(int g)
    {
        if (MoonUp) { await PriestFight(g, "cassius", MoonAt(LandingRoom, new Vector3(0f, 0f, 18f)), allowSpare: false); if (Alive(g) && MoonUp) Moon.OpenDoor("c_door"); return; }   // 12/31: on the door landing, where the level puts him
        _cassiusAt ??= GoTo("core");
        await PriestFight(g, "cassius", _cassiusAt.W(_cassiusAt.Goal), allowSpare: false);
        _cassiusAt = null;
    }

    /// <summary>OPTION (story thread, from Oriid's 12/02/2026 ruling: no ending menu): after Cassius the player walks to one of
    /// the five places and acts there, while the Celestial's tier 1 plays around them. On by default since the design audit
    /// (12/16, job 9: the finale was dev-switch only); --no-ending-places goes back to the tally card.</summary>
    public static bool EndingsAtPlaces = true;
    public string DebugEndingPlace = "", DebugEndingGroup = "";
    public int EndingRefusals { get; private set; }
    async Task MoonPlaces(int g)
    {
        var errs = new List<string>();
        if (!EndingPlaces.Loaded) EndingPlaces.Load(errs);
        if (!EndingPlaces.Loaded) return;
        if (EndingPlaces.Chosen.Length > 0) { if (StoryFlags.Has(FlagCelestialOwed)) await CelestialAgain(g); return; }   // 12/31: a save made during the last fight comes back to it
        // the Unmaking's two arrival triggers: every Ring district lost, or four priests alive at the seal break with Overtime lost
        if (EndingRun.UnmakingCause() is { Length: > 0 } early) { EndingRun.Unmaking(early); return; }
        if (MoonOn && await OpenMoon(g, WindowRoom)) { TryPlacePending("end"); await MoonWindow(g); return; }   // 12/31: the window room itself
        if (!Alive(g)) return;
        await Scene(g, Remiris.Systems.Virtues.SevenSeen() && StoryFlags.Has("ending.best_ready") ? "a5_final_king" : "a5_moon", "Companion");
        ClearMarkers();
        var home = _kid.GlobalPosition;
        BeginCelestial(home + _kid.GlobalBasis * new Vector3(0f, 0f, -4f));   // design audit 12/16: the puppet plays while the places are walked
        var spots = new List<(EndingPlaces.Place place, Vector3 at)>();
        for (int i = 0; i < EndingPlaces.All.Count; i++)
        {
            float ang = Mathf.Tau * i / EndingPlaces.All.Count;
            var at = home + new Vector3(Mathf.Sin(ang), 0f, -Mathf.Cos(ang)) * 12f;
            spots.Add((EndingPlaces.All[i], at));
            Marker(at, new Color("#F2E9C8"), EndingPlaces.All[i].Id.Replace('_', ' '));
        }
        bool anyAnswers = EndingPlaces.All.Any(EndingPlaces.Answers);
        Objective = StoryDraft.Get(anyAnswers ? "5.moon_places" : "5.moon_none").Body;
        float waited = 0f;
        while (Alive(g) && EndingPlaces.Chosen.Length == 0)
        {
            // the third trigger: nothing answers, and the player has tried a place or waited two minutes
            waited += (float)GetProcessDeltaTime();
            if (!anyAnswers && (EndingRefusals > 0 || waited >= UnmakingWait)) { EndingRun.Unmaking("window"); break; }
            (EndingPlaces.Place place, Vector3 at)? near = null;
            foreach (var s in spots) if (Flat(s.at - _kid.GlobalPosition) <= 2.5f) near = s;
            if (DebugEndingPlace.Length > 0) { near = spots.FirstOrDefault(s => s.place.Id == DebugEndingPlace); }
            else if (_skip)
            {
                _skip = false; near = spots.FirstOrDefault(s => EndingPlaces.Answers(s.place) && s.place.Groups.Length == 0); DebugEndingPlace = near?.place?.Id ?? "";
                if (near?.place == null && !anyAnswers) { EndingRun.Unmaking("window"); break; }   // a skip with nothing answering: no two-minute wait
            }
            Ui.Prompt = near?.place != null ? $"E: {near.Value.place.Id.Replace('_', ' ')}" : "";
            if (near?.place != null && (Input.IsActionJustPressed(InputActions.Use) || DebugEndingPlace.Length > 0))
            {
                var place = near.Value.place;
                string got = EndingPlaces.Act(place.Id, DebugEndingGroup);
                DebugEndingPlace = "";
                if (got == null)
                {
                    EndingRefusals++;
                    Celestial?.StepTaken();   // each try at a place that will not answer: one more of the puppet's games
                    if (EndingPlaces.RefusalIsTalk(place)) await Converse(g, place.Refusal, "");
                    else Ui.Subtitle(EndingPlaces.LastRefusal);
                }
                else EndingRun.Commit();
            }
            await Frame();
        }
        Ui.Prompt = "";
        ClearMarkers();
        if (Alive(g)) await FinishCelestial(g, home);   // the committed ending's route: sealed, the Unmaking, or tiers 2 and 3
    }

    async Task EndingCards(int g)
    {
        if (EndingsAtPlaces) await MoonPlaces(g);
        if (!Alive(g)) return;
        Ending = EndingPlaces.Chosen.Length > 0 ? EndingPlaces.Chosen
            : EndingRule.Word(PriestCount - PriestsDown(), StoryFlags.Has(EndingRule.FlagBestReady), GrammarPct(), EndingRule.EvilRun);
        StoryFlags.Set(FlagEnding + Ending);
        // no place used (the matrix fallback): name the cycle ending from the matrix, so the Epilogue files still read it
        if (EndingRun.Cycle.Length == 0)
        {
            if (Ending == "bad") EndingRun.Unmaking(EndingRun.UnmakingCause(noPlaceAnswered: true));
            else { WorldState.Set("ending", Ending); EndingRun.Commit(); }
        }
        string cycle = EndingRun.Cycle;
        StoryFlags.Set(FlagEnding + cycle);
        var tally = $"\n\nCult leaders down {PriestsDown()}/{PriestCount}   King's Trials {TrialsDone()}/7   Field Grammar {GrammarPct()}%";
        await Card(g, "end." + Ending, tally);
        bool epilogue = false;
        foreach (var id in EndingRun.Sequence(cycle))
        {
            if (id.StartsWith("cs_")) { EndingFiles.Add(id); PlayEndingCutscene?.Invoke(id); continue; }
            if (!epilogue && id.StartsWith("ep_")) { epilogue = true; await LeaveMoon(g); if (!Alive(g)) return; await Card(g, "epilogue"); }
            int before = StoryScenesPlayed;
            await Scene(g, id, id.StartsWith("ep_afterlight") ? "Lamp-tender" : id == "ep_evening" ? "Evening" : "");
            if (StoryScenesPlayed > before || StoryFlags.Has("scene." + id)) EndingFiles.Add(id);
        }
        await LeaveMoon(g);
        if (EndingRun.Credits(cycle)) await Card(g, "credits");
        KeepSoul(cycle);   // 12/13: every ending that rebirths leaves its soul for the title's NEW LIFE
        if (Alive(g) && OpensAfter(cycle)) await After(g);   // 12/13: the After chapter (CampaignAfter.cs)
    }
    /// <summary>The ending files this run reached, in order (talks played and cutscenes started).</summary>
    public readonly List<string> EndingFiles = new();
    /// <summary>The cutscene player's hook (the cutscene thread's runner); null in tests and the slice.</summary>
    public static System.Action<string> PlayEndingCutscene;
    public static float UnmakingWait = 120f;

    /// <summary>The ending word from a tally (the journal's forecast and tests). Design audit 12/16: no longer its own matrix;
    /// it asks the one ending rule (Story/EndingRule.cs) with Best read as seven trials and Field Grammar 100. Cassius always
    /// falls at the Act 5 door.</summary>
    public static string EndingFor(int leadersDown, int trials, int grammarPct)
        => EndingRule.Word(PriestCount - leadersDown, trials >= 7 && grammarPct >= 100, grammarPct, EndingRule.EvilRun);

    /// <summary>Cassius plus five priests. PriestCount is 5: Cassius is not counted. He falls at the Act 5 door.</summary>
    public static int PriestCount => StoryDraft.Priests.Count(p => p.Id != "cassius");
    public static int PriestsDown() => StoryDraft.Priests.Count(p => p.Id != "cassius" && StoryFlags.Has(FlagPriestDead + p.Id));


    string _labScene = "";

    /// <summary>Sound pass 12/10: the scene the player is in, for the sound bed and the score (Audio/SceneSound).</summary>
    public string SoundScene()
    {
        if (_labScene.Length > 0) return Remiris.Audio.SceneSound.Known(_labScene) ? _labScene : "";
        if (FestivalLevel != null && IsInstanceValid(FestivalLevel) && FestivalLevel.Course is { } c) return c.Attacked ? "festival_attack" : "festival";
        if (LockdownDay1.Instance != null && IsInstanceValid(LockdownDay1.Instance)) return "lockdown";
        if (SliceLevel != null && IsInstanceValid(SliceLevel)) return "shelter";
        return "";
    }

    /// <summary>walk the labyrinth's rooms from its block-out file (story thread's level design, co-op thread's loader)
    /// in place of the ring course. The power comes inside (Pyre: the source lamp; others: the level's own grant flag), the
    /// Keeper waits at the level's Keeper spot. Off by default; --labyrinth-rooms turns it on.</summary>
    public static bool LabyrinthRooms;
    public Remiris.Levels.Blockout Level { get; private set; }
    public int RoomsWalked { get; private set; }
    async Task RoomsLabyrinth(int g, int i)
    {   // sound pass 12/10 (rebased on the quest-file route): every way into a labyrinth sets its bed and motif and rings the door
        _labScene = "lab_" + Labyrinths.All[i].Id;
        Remiris.Audio.Stingers.Play("labyrinth_door");
        LabSceneSet++;
        try { await RoomsLabyrinthInner(g, i); } finally { _labScene = ""; }
    }

    /// <summary>Tests: how many times a labyrinth set its sound scene.</summary>
    public int LabSceneSet { get; private set; }
    /// <summary>The labyrinth sound scene in force now ("" outside one).</summary>
    public string LabScene => _labScene;

    /// <summary>A labyrinth begun from the Open Board: its rooms, for every one of them (12/31; the old course of gold rings is gone).
    /// Until the trip is over the board keeps its mark, so a game saved between the power and the Keeper can go back in.</summary>
    async Task BoardTrial(int g, int i)
    {
        string begun = BoardBegun(i); StoryFlags.Set(begun);
        await RoomsLabyrinth(g, i);
        if (Alive(g)) StoryFlags.Clear(begun);
    }
    static string BoardBegun(int i) => $"labyrinth.{Labyrinths.All[i].Id}.board";
    public Task DebugBoardTrial(int i) => BoardTrial(_gen, i);
    public const string DrawHeard = "labyrinth.draw.keeper";
    async Task RoomsLabyrinthInner(int g, int i)
    {
        var lab = Labyrinths.All[i];
        await LabRoadIn(g, i);   // story lane 12/10: the road in
        Remiris.Levels.PyreKit.Register();
        var home = _kid.GlobalPosition;
        await RoadFight(g, lab.Id);
        if (!Alive(g)) return;
        await CoverForBuild(g, "labyrinth " + lab.Id);
        if (!Alive(g)) { Remiris.UI.LoadVeil.LiftWhenSettled("labyrinth"); return; }
        var level = Remiris.Levels.Blockout.Build(_root, lab.Id, Center + WorldHome.Lift + new Vector3(0f, 60f, 3000f + 800f * i), _kid);
        Level = level;
        level.RoomEntered += _ => RoomsWalked++;
        await Frame(); await Frame();
        var first = level.Data.Rooms.FirstOrDefault();
        if (first != null) _kid.GlobalPosition = level.Entry(first.Id);
        _kid.Velocity = Vector3.Zero;
        Remiris.UI.LoadVeil.LiftWhenSettled("labyrinth " + lab.Id);
        bool granted = false; string goal;
        if (level.Kit is Remiris.Levels.PyreKit pyre) pyre.SourceTook += () => granted = true;
        var (keeperAt, _) = level.KeeperSpot;
        Objective = $"{StoryDraft.Trials[i]}: {StoryDraft.LabFind(lab.Id)}, then the way through";
        while (Alive(g) && IsInstanceValid(level))
        {
            if (_skip) { _skip = false; granted = true; (level.Kit as Remiris.Levels.VoltKit)?.DropFence(); _kid.GlobalPosition = keeperAt + level.GlobalBasis * new Vector3(0f, 0.5f, -10f); _kid.Velocity = Vector3.Zero; }   // 12/16: on the entry side, as a walk in arrives (the far side is outside the Rime Bride's round hall: the skip dropped the player down the shaft's outside)
            if (!StoryFlags.Has(FlagTrial + i) && (granted || StoryFlags.Has("power." + lab.Id)))
            {   // the power is taken inside the labyrinth
                StoryFlags.Set(FlagTrial + i);
                Labyrinths.ClearTrial(i);
                if (lab.Id == "pyre") await Scene(g, "lf_pyre_first_hand", "Narration");   // story lane 12/10: the hand from the stone gives the flame over
                await PowerCard(g, i);
                Objective = $"{StoryDraft.Trials[i]}: find the way through";
            }
            if (StoryFlags.Has(FlagTrial + i) && level.Kit is Remiris.Levels.SiteKit { Goal.Length: > 0 } sk && Objective != (goal = $"{StoryDraft.Trials[i]}: {sk.Goal}")) Objective = goal;
            if (StoryFlags.Has(FlagTrial + i) && Flat(keeperAt - _kid.GlobalPosition) <= 14f && Mathf.Abs(keeperAt.Y - _kid.GlobalPosition.Y) < 6f) break;
            await Frame();
        }
        if (Alive(g)) StoryFlags.Set($"labyrinth.{lab.Id}.walk");   // the rooms are walked once the Keeper's hall is reached
        if (Alive(g)) await KeeperFight(g, i, keeperAt);
        if (Alive(g) && lab.Id == "draw")
        {   // 12/30: her labyrinth ends with her story, so nobody is taken away before they have sat down
            Objective = $"{StoryDraft.Trials[i]}: sit with the Last Listener";
            while (Alive(g) && IsInstanceValid(level) && !StoryFlags.Has(DrawHeard)) { if (_skip) { _skip = false; StoryFlags.Set(DrawHeard); } await Frame(); }
            while (Alive(g) && IsInstanceValid(level) && level.Arena is { Sitting: true }) await Frame();
        }
        if (Alive(g)) await LabWayOut(g, i);   // story lane 12/10: the way out, after the Keeper's last words
        if (!Alive(g)) return;
        _kid.GlobalPosition = home; _kid.Velocity = Vector3.Zero;
        _kid.SetReturnPoint(home + Vector3.Up * 0.05f, _kid.Rotation.Y);   // 12/16: not the Keeper hall's entry, which is about to go
        if (IsInstanceValid(level)) level.QueueFree();
        Level = null;
    }

    /// <summary>The labyrinth's Keeper, a tier 3 beast run from data/bosses. Fought with the power just won.</summary>
    public static readonly Dictionary<string, (string Boss, string Scene, string Speaker)> Keepers = new()
    {
        ["pyre"] = ("keeper_cinder_warden", "lab_pyre_keeper", "The Cinder Warden"),
        ["hoarfrost"] = ("keeper_rime_bride", "lab_hoar_keeper", "The Rime Bride"),
        ["volt"] = ("keeper_linesman", "lab_volt_keeper", "The Linesman"),
        ["dawnlight"] = ("keeper_kings_shadow", "lab_dawn_keeper", "The King's Shadow"),
        ["aqua"] = ("keeper_drowned_mercy", "lab_aqua_keeper", "The Drowned Mercy"),   // v9 combat round 4
        ["thrum"] = ("keeper_bellwright", "lab_thrum_keeper", "The Bellwright"),
    };
    public BossRunner Keeper { get; private set; }
    public Remiris.Levels.LinesmanFight Linesman { get; private set; }
    public int KeepersFought { get; private set; }
    public Task DebugKeeperFight(int i) => KeeperFight(_gen, i);
    /// <summary>Each Keeper's arena script on its own hall (the campaign's Keeper fight and the fight bot's Keeper mode).
    /// Returns the Linesman's fight when it is the volt hall.</summary>
    public static Remiris.Levels.LinesmanFight AttachKeeperFight(Remiris.Levels.Blockout level, BossRunner keeper)
    {
        Remiris.Levels.LinesmanFight linesman = null;
        if (level?.Arena is { } ar && IsInstanceValid(ar) && ar.Which == "volt") linesman = Remiris.Levels.LinesmanFight.Attach(ar, keeper);
        if (level?.Arena is { } da && IsInstanceValid(da) && da.Which == "dawnlight") Remiris.Levels.ShadowFight.Attach(da, keeper);
        if (level?.Kit is Remiris.Levels.AquaKit aq && IsInstanceValid(aq)) Remiris.Levels.MercyFight.Attach(aq, aq, keeper);   // v9 combat round 4
        if (level?.Arena is { } ta && IsInstanceValid(ta) && ta.Which == "thrum") Remiris.Levels.BellFight.Attach(ta, keeper);
        if (level?.Arena is { } pa && IsInstanceValid(pa) && pa.Which == "pyre") Remiris.Levels.PyreFight.Attach(pa, keeper);   // combat 12/04
        if (level?.Arena is { } ha && IsInstanceValid(ha) && ha.Which == "hoarfrost") Remiris.Levels.RimeFight.Attach(ha, keeper);
        return linesman;
    }
    async Task KeeperFight(int g, int i, Vector3? spot = null)
    {
        if (!EnemyWard.Enabled || !Keepers.TryGetValue(Labyrinths.All[i].Id, out var k)) return;
        var errs = new List<string>();
        var data = BossData.Load(k.Boss, errs);
        if (data == null || errs.Count > 0 || data.NoFight || StoryFlags.Has("keeper." + data.Id)) return;
        _kid.Health.Heal(_kid.Health.MaxHealth);   // 12/31: the shrine at the Keeper's door (a player walked in with 3 health left from the rooms before)
        await Scene(g, k.Scene, k.Speaker);
        await Scene(g, "bf_" + data.Id.Replace("keeper_", "") + "_intro", k.Speaker);   // v9 combat voice: the Keeper's two-line intro, first time only
        if (i > 0)
        {   // story lane 12/10: the Keeper reads the player's heart (not at Pyre: the first two hours stay as they are), then a companion's word
            var band = Remiris.Systems.HeartBands.Band;
            if (band is "good" or "absolute_good") await Scene(g, "bs_" + k.Boss + "_pre_good", k.Speaker);
            else if (band is "evil" or "absolute_evil") await Scene(g, "bs_" + k.Boss + "_pre_evil", k.Speaker);
            if (LabStory.TryGetValue(Labyrinths.All[i].Id, out var st)) foreach (var id in st.PreFight) await Scene(g, id, "");
        }
        if (BossCards.Get(data.Id) is { Title.Length: > 0 } bc) await CardRaw(g, bc.Title, (bc.Subtitle.Length > 0 ? bc.Subtitle + "\n\n" : "") + bc.Line);   // story lane 12/09: the title card
        var at = spot ?? _kid.GlobalPosition + _kid.GlobalBasis * new Vector3(0f, 0f, -12f);
        await Fight(g, $"{data.Name}: break its ward, then bring it down", () =>
        {
            var e = Boss(data.Body, at, data.Name, 1f, data.Id);
            Keeper = BossRunner.Attach(e, data, _kid, Labyrinths.Holds);
            Linesman = AttachKeeperFight(Level, Keeper) ?? Linesman;
            if (Level?.Arena is { } ka && IsInstanceValid(ka)) { ka.PlaceDais(at, _kid.GlobalPosition); ka.Wake(); }   // the Keeper's dais: its sigil lights
            if (i == 0) FirstSurgeWatch(g, Keeper);
            return new[] { e };
        });
        if (!Alive(g)) return;
        if (Level?.Arena is { } fa && IsInstanceValid(fa)) fa.Fell();   // the sigil goes out
        KeepersFought++;
        StoryFlags.Set("keeper." + data.Id);
        foreach (var f in data.OnWin) StoryFlags.Set(f);
        await Scene(g, "bs_" + k.Boss + "_defeat", k.Speaker);
        if (BossCards.Get(data.Id) is { Defeat.Length: > 0 } bd && Ui != null) Ui.Subtitle(bd.Defeat);   // story lane 12/09: the narration's defeat line
        if (StoryFlags.Has("scene." + FirstSurgeTalk)) await Scene(g, "emb_first_after", "");
        await Scene(g, $"lf_{Labyrinths.All[i].Id}_keeper_after", k.Speaker);
    }

    /// <summary>Story lane 12/10: each labyrinth's road in (keeper of the gate, the door, a companion at the door) and way
    /// out (what the power leaves, the exit, a companion after, the gatekeeper back home). Each talk's own file-level need
    /// decides whether it plays (known, keeper, cleared, a companion in the party), and each plays once.</summary>
    public static readonly Dictionary<string, (string[] In, string[] PreFight, string[] Out)> LabStory = new()
    {
        ["hoarfrost"] = (new[] { "hf_hermit", "hf_door" }, new string[0], new[] { "hf_exit", "hf_edda", "hf_cutters_back" }),
        ["volt"] = (new[] { "sv_watcher", "sv_door", "sv_door_rhen", "a2_volt_rhen_door", "sv_door_saiya" }, new string[0], new[] { "sv_load", "sv_exit", "sv_saiya_after", "sv_bree" }),
        ["aqua"] = (new[] { "as_keeper_marro", "as_door", "as_door_rhen", "as_door_saiya" }, new[] { "a2_aqua_mercy_saiya", "as_mercy_saiya" }, new[] { "as_mercy_fought", "as_exit", "as_saiya_after", "as_marro" }),
        ["thrum"] = (new[] { "ic_woodward", "ic_door", "ic_door_lirael" }, new[] { "ic_bell_lirael" }, new[] { "ic_weld", "ic_exit", "ic_lirael_after", "ic_hesk" }),
        ["draw"] = (new[] { "dw_mouth", "dw_door" }, new string[0], new[] { "dw_exit", "dw_elder" }),
        ["dawnlight"] = (new[] { "ft_floor", "ft_door", "ft_door_saiya" }, new string[0], new[] { "lab_dawn_end", "a5c_kaelin_tomb", "ft_shroud", "ft_exit", "ft_saiya_after" }),
    };
    async Task LabRoadIn(int g, int i)
    {
        if (!LabStory.TryGetValue(Labyrinths.All[i].Id, out var st)) return;
        foreach (var id in st.In) if (Alive(g)) await Scene(g, id, "");
    }
    public const string TombStairFight = "enc_5_01";
    /// <summary>12/30: the fight written for the road to a labyrinth, and the place it happens (Story/ArenasRoad.cs). They were
    /// written long ago and never played, because a labyrinth quest skips its encounters. Near = the player walks up the road and
    /// the fight starts this close to it; 0 = it starts where the player arrives (its foes have not seen them yet).</summary>
    public static readonly Dictionary<string, (string Fight, string Place, float Near)> RoadFights = new()
    {
        ["pyre"] = ("enc_1_07", "berry_slope", 0f),
        ["hoarfrost"] = ("enc_1_10", "frozen_tarn", 19f),
        ["aqua"] = ("enc_2_04a", "tide_flats", 0f),
        ["draw"] = ("enc_3_07a", "warren_mouth", 17f),
        ["dawnlight"] = (TombStairFight, "tomb_stair", 0f),
    };
    /// <summary>12/30: story fights that happen in a room of their own, not where the player stood when the talk ended.</summary>
    public static readonly Dictionary<string, string> FightRooms = new() { ["enc_3_09"] = "archive" };
    /// <summary>Played once: a save made inside the labyrinth does not come back to it. The caller puts the player back.</summary>
    async Task RoadFight(int g, string lab)
    {
        if (!RouteEncountersOn || !RoadFights.TryGetValue(lab, out var r) || Encounters.Over(r.Fight) || Encounters.Get(r.Fight) is not { } d) return;
        await FightAt(g, d, r.Place, r.Near);
        if (!Alive(g)) return;
        Encounters.Report(d.Id, "won");
        RouteEncountersPlayed++;
    }
    /// <summary>Take the player to a place built for this fight, in its own light, and play it there.</summary>
    async Task FightAt(int g, Encounters.Def d, string place, float near)
    {
        string was = Location;
        var a = GoTo(place);
        for (int i = 0; i < 12 && Alive(g); i++) await Frame();   // the new floor and walls must be in the physics space before the guard is placed
        var light = RoadLight.Raise(a, place);   // after the wait: the city's own sky has been put away by now
        try { await OnRoad(g, d, near, a); }
        finally { if (light != null && IsInstanceValid(light)) { light.GetParent()?.RemoveChild(light); light.QueueFree(); } }
        Location = was;
    }
    async Task OnRoad(int g, Encounters.Def d, float near, Arena a)
    {
        if (d.Goal.Length > 0) Say(d.Goal);
        if (near > 0f && a.Camp is { } camp)
        {
            var at = a.W(camp);
            ClearMarkers(); Marker(a.W(a.Goal), new Color("#F2C94C"), "");
            while (Alive(g) && Flat(at - _kid.GlobalPosition) > near)
            {
                Objective = d.Title;
                if (_skip) { _skip = false; _kid.GlobalPosition = at + (_kid.GlobalPosition - at).Normalized() * (near - 0.5f) + Vector3.Up * 0.3f; _kid.Velocity = Vector3.Zero; break; }
                await Frame();
            }
            ClearMarkers();
        }
        if (Alive(g)) await StageFight(g, d, a);
    }
    async Task LabWayOut(int g, int i)
    {
        if (!LabStory.TryGetValue(Labyrinths.All[i].Id, out var st)) return;
        foreach (var id in st.Out)
        {
            if (!Alive(g)) return;
            if (id == "hf_edda" && !StoryFlags.Has("hoar_lantern_delivered")) continue;
            await Scene(g, id, "");
        }
    }

    /// <summary>The first Embodiment happens to the player before they choose it (story thread, emb_first_surge): at the
    /// Cinder Warden, when its ward first turns or the player drops under 30% health, whichever comes first, once per save.
    /// The power floods in at no cost and the talk plays with the fight held still.</summary>
    public const string FirstSurgeTalk = "emb_first_surge";
    public int FirstSurges { get; private set; }
    async void FirstSurgeWatch(int g, BossRunner keeper)
    {
        while (Alive(g) && IsInstanceValid(keeper) && IsInstanceValid(keeper.Body) && !keeper.Body.Health.IsDead && !StoryFlags.Has("scene." + FirstSurgeTalk))
        {
            bool turned = keeper.Ward != null && keeper.Ward.Reforms >= 1;
            bool hurt = _kid.Health.Current > 0f && _kid.Health.Current < _kid.Health.MaxHealth * Constants.FirstSurgeHealthFraction;
            if (turned || hurt)
            {
                FirstSurges++;
                var held = Enemies.Where(IsInstanceValid).ToList();
                foreach (var e in held) e.Freeze_(true);
                if (!_kid.Embodied.Active) { _kid.Energy.Restore(Remiris.Tuning.LiveTuning.EmbodiedEnergyCost); _kid.Embodied.TryActivate(_kid.Energy, Labyrinths.All[0].Power); }
                await Scene(g, FirstSurgeTalk, "");
                foreach (var e in held) if (IsInstanceValid(e)) e.Freeze_(false);
                return;
            }
            await Frame();
        }
    }

    public int PowerCardsShown { get; private set; }
    /// <summary>Pyre power card icon (Framer option A, the plain wheel Kenaz). Swap this one line to try another file.</summary>
    public const string PyreCardIcon = "res://textures/v61/wheel/hud_item_icon_pyre_futhark_128.png";
    async Task PowerCard(int g, int i)
    {
        PowerCardsShown++;
        Ui.CardIconPath = Labyrinths.All[i].Power == Polarity.Thermal ? PyreCardIcon : "";
        await Card(g, "labyrinth.power", $"\n\n{Affinity.Name(Labyrinths.All[i].Power)} is yours. ({Labyrinths.ClearedCount}/7 labyrinths)");
    }

    /// <summary>Starting part way through (a chapter jump or an older save): the labyrinths the story would already
    /// have walked the player through count as cleared, and so does any Trial the save already holds.</summary>
    public static void CatchUpLabyrinths(string chapter)
    {
        for (int i = 0; i < Labyrinths.All.Length; i++) if (StoryFlags.Has(FlagTrial + i)) Labyrinths.ClearTrial(i);
        int at = System.Array.IndexOf(Order, chapter);
        if (at > System.Array.IndexOf(Order, "1.2")) { StoryFlags.Set(FlagTrial + 0); Labyrinths.ClearTrial(0); }
        if (at > System.Array.IndexOf(Order, "2.1")) { StoryFlags.Set(FlagTrial + 1); Labyrinths.ClearTrial(1); }
    }

    /// <summary>Oriid 12/16 (Flame card, option A): the Test and oath end Chapter 2 and the plates are worn from Chapter 3.
    /// A chapter jump past Chapter 2 (2.1 on) starts sworn, in the plates, on the Test's mercy road, unless the save already
    /// made the choice (sworn or walked out of the hall).</summary>
    public static void CatchUpFlame(string chapter)
    {
        int at = System.Array.IndexOf(Order, chapter);
        // a save inside a later act's quests (an old save from before 12/16 that had not reached the Test yet) counts as past Chapter 2
        if (chapter.StartsWith("quest:") && ActRouteOf(chapter[6..]) != Act1Route) at = System.Array.IndexOf(Order, "2.1");
        if (at < System.Array.IndexOf(Order, "2.1") || StoryFlags.Has("quest.main_ch4_oath.done") || StoryFlags.Has("scene.vf_oath")) return;
        foreach (var f in FlameSwornFlags) StoryFlags.Set(f);
    }
    /// <summary>The Flame quests that moved from late Chapter 4 (Act 3) to the end of Chapter 2 on 12/16.</summary>
    public static readonly string[] FlameQuests = { "q_main_ch4_flame_errand", "q_main_ch4_flame_test", "q_main_ch4_oath" };
    /// <summary>Where an old save goes after it finishes the Test and oath: the quest that followed the oath on the old route.</summary>
    public const string FlameBackTo = "q_main_sc_3_13";
    /// <summary>A save made before 12/16 inside the Flame quests while they sat late in Chapter 4: it plays them where it
    /// stands (they now sit on the Chapter 2 route), then goes back to the Vow instead of replaying Chapters 3 and 4.
    /// Told apart from a new save by Chapter 4's opening quest being done.</summary>
    public static bool OldFlameSave(string quest)
        => System.Array.IndexOf(FlameQuests, quest) >= 0 && QuestLog.State("q_main_sc_3_01") == "done" && QuestLog.State(FlameBackTo) != "done";
    public static readonly string[] FlameSwornFlags =
    {
        "flame.writ.offered", "flame.writ.taken", "veiled_flame.invited", "veiled_flame.test_on", "fl_flame.refused", "veiled_flame.test_passed",
        "quest.faction_veiled_flame.oath", "veiled_flame.sworn", "flame.armor.yours", "flame.armor.worn",
    };

    /// <summary>After the oath: a player who knelt puts the plates on (worn from Chapter 3 on, under the cloak).</summary>
    void WearFlameAfterOath()
    {
        if (!StoryFlags.Has("flame.armor.yours")) return;
        StoryFlags.Set("flame.armor.worn");
        _kid?.Rig?.WearFlame();
    }

    public static void MigratePriestFlags()
    {
        foreach (var (old, now) in StoryDraft.OldPriestIds)
            foreach (var prefix in new[] { FlagPriestDead, FlagPriestSpared })
                if (StoryFlags.Has(prefix + old)) { StoryFlags.Set(prefix + now); StoryFlags.Clear(prefix + old); }
    }
    public static int TrialsDone() => Enumerable.Range(0, 7).Count(i => StoryFlags.Has(FlagTrial + i));
    public static int GrammarPct() => Enumerable.Range(0, GrammarFragments).Count(i => StoryFlags.Has(FlagGrammar + i)) * 100 / GrammarFragments;
    static bool PriestResolved(string id) => StoryFlags.Has(FlagPriestDead + id) || StoryFlags.Has(FlagPriestSpared + id);

    // ------------------------------------------------------------------ objective helpers
    Node3D _soul;
    public bool DebugClaimSoul;
    public int SoulsClaimed { get; private set; }
    Node3D SoulMarker(Vector3 at)
    {
        var m = new Node3D { Name = "CompanionSoul" };
        _root.AddChild(m);
        m.GlobalPosition = at;
        var glow = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.95f, 0.8f, 0.8f), EmissionEnabled = true, Emission = new Color("#FFF1C9"), EmissionEnergyMultiplier = 2.5f, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        m.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.28f, Height = 0.56f }, MaterialOverride = glow });
        m.AddChild(new OmniLight3D { LightColor = new Color("#FFF1C9"), LightEnergy = 2.5f, OmniRange = 7f });
        m.AddChild(new Label3D { Text = Companion.DisplayName + "'s soul", Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 30, PixelSize = 0.006f, OutlineSize = 8, Position = new Vector3(0, 0.7f, 0), NoDepthTest = true });
        return m;
    }

    /// <summary>Tests: talk to this Ring person as soon as the player is beside them.</summary>
    public string DebugTalkTo = "";
    /// <summary>The Ask list open beside someone (tier 2 and up), or null.</summary>
    public List<Remiris.Systems.TalkRing.Question> AskOpen { get; private set; }
    string _askTalk = "", _askWho = "";
    public string LastRingLine { get; private set; } = "";

    /// <summary>v10 inbox ruling (12/09, RAM-14 / RAM-42): the talk ring on the Ring's folk during open play. Anyone out in
    /// the street within reach can be focused (hold LT / right mouse): Greet and Antagonise for everyone, Ask for
    /// secondary people with a talk file, Talk for the primary cast. A quick E still opens a talker's full talk (or the
    /// smith's page: trade stays on interact). Returns the name to hold a full talk with, or null.</summary>
    string RingTalkTick()
    {
        var near = RingFolk.Instance?.NearestOut(_kid.GlobalPosition, Remiris.Systems.TalkRing.Reach);
        if (near == null) { AskOpen = null; return null; }
        var (who, body) = near.Value;
        string name = who.Name;
        if (DebugTalkTo == name) { DebugTalkTo = ""; return RingFolk.Talks.ContainsKey(name) ? name : null; }
        _kid.MarkTalkTarget();
        Remiris.Story.CombatPrompts.Show(_kid, Remiris.Systems.TalkRing.TeachCard);   // taught with the first teach-once card (RAM-42)
        bool hasTalk = RingFolk.Talks.TryGetValue(name, out var talkId);
        int tier = Remiris.Systems.TalkRing.TierOf(name);
        if (!Remiris.Systems.TalkRing.FocusHeld(_kid))
        {
            AskOpen = null;
            Ui.Prompt = Remiris.Systems.TalkRing.HintFor(name, hasTalk);
            if (Remiris.Systems.TalkRing.CrowdBark(name, null, Remiris.Systems.TalkRing.KindOf(who.Role), "lumen_ring") is { Length: > 0 } bark) Say(bark);   // 12/13: the crowd's opinion, out loud
            return hasTalk && Input.IsActionJustPressed(InputActions.Use) ? name : null;
        }
        Ui.Anchor = body;
        if (AskOpen != null && _askWho == name)
        {   // the small Ask list beside them: the first three picks choose a question, Talk (A / 4) goes back to the ring
            Ui.Prompt = name + "   " + string.Join("   ", AskOpen.Select((q, i) => $"[{i + 1}] {q.Text}"));
            var pick = Remiris.Systems.TalkRing.ReadPick(Remiris.Systems.TalkRing.MainCast);
            int qi = pick switch { Remiris.Systems.TalkRing.Pick.Greet => 0, Remiris.Systems.TalkRing.Pick.Antagonise => 1, Remiris.Systems.TalkRing.Pick.Ask => 2, _ => -1 };
            if (qi >= 0 && qi < AskOpen.Count) { Say(Remiris.Systems.TalkRing.Answer(_askTalk, AskOpen[qi])); AskOpen = null; }
            else if (pick == Remiris.Systems.TalkRing.Pick.Talk) AskOpen = null;
            return null;
        }
        Ui.Prompt = Remiris.Systems.TalkRing.PromptFor(name, tier);
        switch (Remiris.Systems.TalkRing.ReadPick(tier))
        {
            case Remiris.Systems.TalkRing.Pick.Greet: Say(Remiris.Systems.TalkRing.Greet(name, Remiris.Systems.TalkRing.KindOf(who.Role))); break;
            case Remiris.Systems.TalkRing.Pick.Antagonise:
                var r = Remiris.Systems.TalkRing.Antagonise(name, Remiris.Systems.TalkRing.KindOf(who.Role), body.GlobalPosition);
                Say(r.ReactionLine.Length > 0 ? $"{r.Line}  {r.ReactionLine}" : r.Line);
                break;
            case Remiris.Systems.TalkRing.Pick.Ask:
                var qs = hasTalk && talkId != RingFolk.SmithTalk ? Remiris.Systems.TalkRing.AskOf(talkId) : new List<Remiris.Systems.TalkRing.Question>();
                if (qs.Count == 0) Say(Remiris.Systems.TalkRing.AskEmpty);
                else { AskOpen = qs; _askTalk = talkId; _askWho = name; }
                break;
            case Remiris.Systems.TalkRing.Pick.Talk:
                if (hasTalk) return name;
                break;
        }
        return null;
    }
    /// <summary>Plan job 8 (12/09): co-op seat 2's talk ring among the Ring's folk, on its own HUD and pad. Greet and
    /// Antagonise for everyone; Ask and Talk stay with seat 1, who leads conversations.</summary>
    void RingSeat2Tick()
    {
        foreach (var node in GetTree().GetNodesInGroup("player"))
        {
            if (node is not PlayerController p2 || p2.Seat == 0 || !IsInstanceValid(p2) || p2.InCombat || p2.Hud == null) continue;
            var near = RingFolk.Instance?.NearestOut(p2.GlobalPosition, Remiris.Systems.TalkRing.Reach);
            if (near == null) continue;
            var (who, body) = near.Value;
            p2.MarkTalkTarget();
            if (!Remiris.Systems.TalkRing.FocusHeld(p2)) { p2.Hud.SetRingPrompt(Remiris.Systems.TalkRing.HintFor(who.Name, false)); continue; }
            p2.Hud.SetRingPrompt(Remiris.Systems.TalkRing.PromptFor(who.Name, Remiris.Systems.TalkRing.Crowd));
            switch (Remiris.Systems.TalkRing.ReadPick(Remiris.Systems.TalkRing.Crowd, p2.Seat))
            {
                case Remiris.Systems.TalkRing.Pick.Greet: Say(Remiris.Systems.TalkRing.Greet(who.Name, Remiris.Systems.TalkRing.KindOf(who.Role))); break;
                case Remiris.Systems.TalkRing.Pick.Antagonise:
                    var r = Remiris.Systems.TalkRing.Antagonise(who.Name, Remiris.Systems.TalkRing.KindOf(who.Role), body.GlobalPosition);
                    Say(r.ReactionLine.Length > 0 ? $"{r.Line}  {r.ReactionLine}" : r.Line);
                    break;
            }
        }
    }
    void Say(string line) { LastRingLine = line ?? ""; if (!string.IsNullOrEmpty(line)) Ui.Subtitle(line); }
    async Task FolkTalk(int g, string name)
    {
        if (RingFolk.Talks.TryGetValue(name, out var t) && t == RingFolk.SmithTalk) { await SmithVisit(g); return; }
        if (name == "Old Marn" && StoryFlags.Has(Records.PromisePrefix + "pay_marn.made") && !StoryFlags.Has(Records.PromisePrefix + "pay_marn.kept")
            && Remiris.World.CityClock.Day > WorldState.GetInt("marn.day", int.MaxValue))
        {   // came back another day: the debt is paid
            Records.Keep("pay_marn"); Standing.Add("shelter", 1);
            await Card(g, "folk.marn_paid");
            return;
        }
        bool owed = StoryFlags.Has(Records.PromisePrefix + "pay_marn.made");
        await Converse(g, RingFolk.Talks[name], name);
        if (name == "Old Marn" && !owed && StoryFlags.Has(Records.PromisePrefix + "pay_marn.made")) WorldState.Set("marn.day", Remiris.World.CityClock.Day);
    }

    public int ConversationsHeld { get; private set; }
    public string LastConversationPath { get; private set; } = "";
    /// <summary>Run a data/dialogue conversation on the story card. {speaker} and {household} are filled in.</summary>
    /// <summary>12/30: the answer the route file names for the card that is up (-1: none). The bots give it; a player never sees it.</summary>
    public int RoutePick { get; private set; } = -1;
    string RouteGoto = "";
    async Task Converse(int g, string id, string speaker)
    {
        if (!Alive(g)) return;
        var errors = new List<string>();
        var data = Dialogue.Load(id, errors);
        if (data == null || errors.Count > 0) { foreach (var e in errors) GD.PushWarning("[dialogue] " + e); return; }
        var s = new Dialogue.Session(data, new Dictionary<string, string> { ["speaker"] = speaker, ["household"] = Standing.HouseholdGroup() });
        var frozen = TalkFreeze.Hold(GetTree());   // 12/11 audit: every foe in the tree holds still under a talk, not only the campaign's
        try { await ConverseLines(g, id, speaker, s); }
        finally { TalkFreeze.Release(frozen); RoutePick = -1; }
    }

    async Task ConverseLines(int g, string id, string speaker, Dialogue.Session s)
    {
        Talking = true;
        // plan job 8 (12/09): the main cast and companions talk on the wheel, framed in a two-shot
        s.Shown = n => { if (NodeCues.TryGetValue(id + ":" + n.Id, out var cue)) cue(this); };   // 12/13: scene cues on a line
        bool wheel = Remiris.Systems.TalkRing.TierOf(speaker) >= Remiris.Systems.TalkRing.MainCast && WheelOn;
        var shot = wheel ? TwoShot(SpeakerBody(speaker)) : null;
        while (Alive(g) && !s.Done)
        {
            // dialogue overhaul (Oriid 12/13): the whole beat on one card (up to three paragraphs), then back to the player
            var beat = s.TakeBeat();
            if (s.Done) break;
            var opts = s.Options;
            bool told = s.Who.Length == 0 || s.Who == "Narration";   // narration is not speech: no quote marks; the card shows the draft tag itself
            string shownLine = StoryUi.BeatText(beat, told ? "" : s.Who);
            LastBeat = beat;
            RouteGoto = Remiris.Systems.QuestCampaign.Route?.Choices.GetValueOrDefault(id)?.GetValueOrDefault(s.Current?.Id ?? "") ?? "";
            var said = Enumerable.Range(0, opts.Count).Where(i => !opts[i].Interrupt || opts.All(o => o.Interrupt)).ToList();   // interrupts never sit on the list or wheel
            int pick = -1;
            // 12/13: anyone who speaks can be cut in on (the list as well as the wheel), while their beat is on screen
            if (!told && said.Count < opts.Count && Remiris.Systems.TalkWheel.InterruptOf(opts) is { } intr)
            {   // the line plays; for a moment the player can cut in
                Wheel.ShowInterrupt(Remiris.Systems.TalkWheel.ShortOf(opts[intr.index]), intr.window);
                Ui.Anchor = SpeakerBody(s.Who);
                Ui.Open(s.Who, shownLine, System.Array.Empty<string>());
                Lock(true);
                while (Alive(g) && Wheel.InterruptOpen && !_skip && Ui.Choice < 0) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                Ui.Choice = -1;
                Ui.Close();
                if (Wheel.InterruptTaken) { Interrupts++; pick = intr.index; }
            }
            if (pick < 0 && wheel && !told && said.Count >= 2)
            {
                var sub = said.Select(i => opts[i]).ToList();
                var spokes = Remiris.Systems.TalkWheel.Arrange(sub);
                RoutePick = RouteGoto.Length > 0 ? said.FindIndex(i => opts[i].Goto == RouteGoto) : -1;
                Wheel.Open(s.Who, shownLine, spokes);
                Ui.Choice = -1; Ui.WheelUp = true;
                Lock(true);
                while (Alive(g) && Wheel.Choice < 0)
                {
                    if (_skip) { _skip = false; Wheel.Choice = 0; }
                    if (Ui.Choice >= 0) { Wheel.Choice = Mathf.Clamp(Ui.Choice, 0, said.Count - 1); Ui.Choice = -1; }   // auto runs answer the card as before
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                }
                Wheel.Close(); Ui.WheelUp = false;
                if (!Alive(g)) { Talking = false; EndTwoShot(shot); return; }
                pick = said[Wheel.Choice]; WheelPicks++;
            }
            if (pick < 0)
            {
                RoutePick = RouteGoto.Length > 0 ? said.FindIndex(i => opts[i].Goto == RouteGoto) : -1;
                Ui.Anchor = told ? null : SpeakerBody(s.Who);   // style C over the speaker, else style B (lower third)
                Ui.Open(told ? "" : s.Who, shownLine, said.Count == 0 ? new[] { "Continue" } : said.Select(i => StoryUi.ReplyText(opts[i])).ToArray());
                Lock(true);
                bool held = TalkLocked(id);   // story lane 12/10: the first death's talk can't be clicked through on a first playthrough
                float shownFor = 0f;
                while (Alive(g) && Ui.Choice < 0)
                {
                    if (_skip) { _skip = false; Ui.Choice = 0; break; }
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    shownFor += (float)GetProcessDeltaTime();
                    if (held && Ui.Choice >= 0 && shownFor < Constants.LockedLineSeconds) { Ui.Choice = -1; LockedPressesHeld++; }
                }
                if (!Alive(g)) { Talking = false; EndTwoShot(shot); return; }
                pick = said.Count == 0 ? 0 : said[Ui.Choice];
                Ui.Close();
            }
            if (BotWants.TryGetValue(id, out var want))
                for (int i = 0; i < opts.Count; i++) if (opts[i].Set.Contains(want)) { pick = i; break; }   // a play bot steering one talk
            s.Choose(pick);
        }
        EndTwoShot(shot);
        Talking = false; StreetDirector.Note("talk");
        Lock(false);
        ConversationsHeld++; LastConversationPath = string.Join(">", s.Path);
    }

    /// <summary>12/13 play bots: talk id -> a flag the bot wants that talk to set (its option that sets it is taken
    /// whatever was pressed). --bot-want=after_echo:after.go_back makes a bot go back for New Game+.</summary>
    public static readonly Dictionary<string, string> BotWants = new();
    public static void ReadBotWants()
    {
        foreach (var a in OS.GetCmdlineUserArgs())
            if (a.StartsWith("--bot-want=") && a["--bot-want=".Length..].Split(':') is { Length: 2 } kv) BotWants[kv[0]] = kv[1];
    }

    /// <summary>Tests: the paragraphs of the card shown last.</summary>
    public List<Dialogue.Session.Para> LastBeat { get; private set; } = new();
    /// <summary>Plan job 8: the main cast's wheel (off: everyone talks on the plain list, for tests of old talks).</summary>
    public static bool WheelOn = true;
    public int WheelPicks { get; private set; }
    public int Interrupts { get; private set; }
    Remiris.UI.TalkWheelUi _wheel;
    public Remiris.UI.TalkWheelUi Wheel { get { if (_wheel == null || !IsInstanceValid(_wheel)) { _wheel = new Remiris.UI.TalkWheelUi { Name = "TalkWheel" }; AddChild(_wheel); } return _wheel; } }
    public Camera3D TwoShotCam { get; private set; }

    /// <summary>The two-shot: over the player's shoulder onto the speaker, both in frame (null when there is no body).</summary>
    Camera3D TwoShot(Node3D other)
    {
        if (other == null || !IsInstanceValid(other) || _kid == null || !IsInstanceValid(_kid) || !_kid.IsInsideTree()) return null;
        var a = _kid.GlobalPosition; var b = other.GlobalPosition;
        var dir = (b - a) with { Y = 0 }; if (dir.LengthSquared() < 0.01f) dir = Vector3.Forward; dir = dir.Normalized();
        var side = dir.Cross(Vector3.Up).Normalized();
        var cam = new Camera3D { Name = "TwoShot", Fov = 50f };
        _kid.GetParent().AddChild(cam);
        cam.GlobalPosition = a - dir * 1.6f + side * 0.85f + Vector3.Up * 1.75f;
        var look = b + Vector3.Up * 1.5f - side * 0.25f;
        if (cam.GlobalPosition.DistanceTo(look) > 0.1f) cam.LookAt(look, Vector3.Up);
        cam.MakeCurrent();
        TwoShotCam = cam;
        return cam;
    }
    void EndTwoShot(Camera3D cam)
    {
        if (cam == null) return;
        if (IsInstanceValid(cam)) cam.QueueFree();
        TwoShotCam = null;
        if (_kid != null && IsInstanceValid(_kid) && _kid.Cam?.Camera != null) _kid.Cam.Camera.MakeCurrent();
    }

    public Remiris.UI.SmithPage SmithUi { get; private set; }
    /// <summary>The smith's catalog page; returns when the player leaves it.</summary>
    async Task SmithVisit(int g)
    {
        if (SmithUi == null || !IsInstanceValid(SmithUi)) { SmithUi = new Remiris.UI.SmithPage { Name = "SmithPage" }; AddChild(SmithUi); await Frame(); }
        SmithUi.Open(_kid);
        while (Alive(g) && SmithUi.IsOpen) { if (_skip) { _skip = false; SmithUi.Close(); } await Frame(); }
    }

    /// <summary>12/16 design audit job 17 (villains are absent: Cassius had no lines from the Festival to the last hour). One
    /// Cassius scene a chapter, played once the quest named here is done in this run, with him standing in front of the
    /// player. Chapter 5 already has his own scenes (the seal, the shadow gate, the hall).</summary>
    public static readonly (string After, string Talk)[] VillainBeats =
    {
        ("q_lab_pyre", "cas_ch1_pyre"),              // Chapter 1: on the road out of the Pyre
        ("q_main_ch2_first_job", "cas_ch2_crates"),  // Chapter 2: the loft over House Veyra's empty crates
        ("q_main_sc_2_11", "cas_ch3_lane"),          // Chapter 3: across the lane from the player's people
        ("q_main_sc_3_05", "a4c_rooftop"),           // Chapter 4: the roof (the villain pass's scene, never played before)
    };
    public const string CassiusName = "Cassius Thorne";
    readonly HashSet<string> _questsThisRun = new();
    public int VillainBeatsPlayed { get; private set; }

    /// <summary>Plays the first villain beat that is due: its quest was played in this run (a chapter jump does not replay
    /// the chapters it skipped) and is done, and the scene has not played.</summary>
    async Task<bool> VillainBeat(int g)
    {
        foreach (var (after, talk) in VillainBeats)
        {
            if (StoryFlags.Has("scene." + talk) || !_questsThisRun.Contains(after) || QuestLog.State(after) != "done") continue;
            if (!Godot.FileAccess.FileExists("res://data/dialogue/" + talk + ".json")) continue;
            var stand = Stand(CassiusName);
            await Scene(g, talk, "");
            if (stand != null && IsInstanceValid(stand)) { Speakers.Remove(stand); stand.QueueFree(); }
            if (!StoryFlags.Has("scene." + talk)) StoryFlags.Set("scene." + talk);
            VillainBeatsPlayed++;
            return true;
        }
        return false;
    }

    /// <summary>12/13 lane C: talks whose speaker stands in front of the player in their cast look while the cards play
    /// (Dame Ysra Vale in her Flame armor, cloak thrown back).</summary>
    public static readonly Dictionary<string, string> TalkBodies = new()
    {
        ["ch1_writ"] = "Dame Ysra Vale",
        ["ch2_after_cascade"] = "Dame Ysra Vale",
        ["ch3_after_spine"] = "Dame Ysra Vale",
        ["ch4_flame_errand"] = "Dame Ysra Vale",
        ["fl_flame_surrendered"] = "Veiled knight",
        ["ch4_flame_verdict"] = "Dame Ysra Vale",
        ["vf_oath"] = "Dame Ysra Vale",
        ["ch5_flame_muster"] = "Dame Ysra Vale",
        ["ch5_flame_holds"] = "Dame Ysra Vale",
    };

    /// <summary>Talks whose standing speaker starts in another look (Vale hooded in the cellar doorway, before she throws the cloak back).</summary>
    public static readonly Dictionary<string, string> TalkFirstLook = new() { ["ch1_writ"] = "Veiled knight" };

    /// <summary>12/13: cues played as a line goes onto a card, keyed "talk:node".</summary>
    public static readonly Dictionary<string, System.Action<Campaign>> NodeCues = new()
    {
        ["vf_oath:kneel"] = c => c.Hall?.Kneel(),
        ["ch1_writ:cloak"] = c => c.Restyle("Dame Ysra Vale"),   // the figure in the doorway throws the cloak back: the Flame armor shows
    };

    /// <summary>Rebuild a standing speaker's body in their cast look where they stand.</summary>
    public void Restyle(string who, string lookId = null)
    {
        if (SpeakerBody(who) is not { } npc || !Speakers.Contains(npc)) return;
        foreach (var ch in npc.GetChildren()) if (ch is HumanRig) { npc.RemoveChild(ch); ch.QueueFree(); }
        HumanRig.MakeNpc(npc, HumanRig.CastHeight(who, 1.76f), HumanRig.CastLook(lookId ?? who) ?? new HumanRig.Look());
    }

    /// <summary>A still body for <paramref name="who"/> a few steps in front of the player, facing them, in the cast look.</summary>
    public Node3D Stand(string who, string lookId = null)
    {
        if (_kid == null || !IsInstanceValid(_kid) || SpeakerBody(who) is { } there && Speakers.Contains(there)) return null;
        var npc = new Node3D { Name = "Speaker" };
        npc.SetMeta("who", who);
        AddChild(npc);
        var fwd = -_kid.GlobalBasis.Z; fwd.Y = 0f;
        npc.GlobalPosition = Clear(_kid.GlobalPosition + (fwd.LengthSquared() > 0.01f ? fwd.Normalized() : Vector3.Forward) * 2.4f);
        var to = _kid.GlobalPosition - npc.GlobalPosition; to.Y = 0f;
        if (to.LengthSquared() > 0.01f) npc.LookAt(npc.GlobalPosition + to, Vector3.Up);
        HumanRig.MakeNpc(npc, HumanRig.CastHeight(who, 1.76f), HumanRig.CastLook(lookId ?? who) ?? new HumanRig.Look());
        Speakers.Add(npc);
        return npc;
    }

    /// <summary>The body in the scene that stands for <paramref name="who"/> (a campaign speaker or a Ring person), or null.</summary>
    Node3D SpeakerBody(string who)
    {
        foreach (var n in Speakers)
            if (IsInstanceValid(n) && n.HasMeta("who") && (string)n.GetMeta("who") == who) return n;
        return RingFolk.Instance != null && IsInstanceValid(RingFolk.Instance) ? RingFolk.Instance.BodyOf(who) : null;
    }

    async Task<int> Card(int g, string key, params string[] options) => await CardText(g, key, "", options);
    async Task<int> Card(int g, string key, string extra) => await CardText(g, key, extra);

    /// <summary>Lumen Ring street scenes the director can lead into on the Act 3 plaza ([DRAFT - Claude], vault Claude/scripts/street_events).</summary>
    public static readonly (string Id, string Speaker, bool NightOnly)[] StreetEvents =
    {
        ("ev_lumen_race", "Ring child", false), ("ev_lumen_horn", "Stall-keeper", false),
        ("ev_lumen_preacher", "Grey-robed speaker", false), ("ev_lumen_lamp", "Lamplighter", true),
    };
    public bool Talking { get; private set; }
    public int StoryScenesPlayed { get; private set; }
    public string LastStoryScene { get; private set; } = "";
    static HashSet<string> _dialogueIds;
    /// <summary>brin, pell, rook, or none (the nomad path counts as none for the home scenes).</summary>
    static readonly string[] HouseholdKeys = { "brin", "pell", "rook", "tovik" };
    public static string HouseholdKey() => Household() switch { "household.brin" => "brin", "household.pell" => "pell", "household.rook" => "rook", "household.tovik" => "tovik", _ => "none" };
    static string HouseholdParent() => HouseholdKey() switch { "brin" => "Brin Calder", "pell" => "Esen Pell", "rook" => "Rook Vane", "tovik" => "Tovik Reed", _ => "Shelter elder" };
    /// <summary>Plays a story thread conversation if its file exists (data/dialogue, [DRAFT - Claude]); once per run.</summary>
    async Task Scene(int g, string id, string speaker)
    {
        _dialogueIds ??= new HashSet<string>(Dialogue.Ids());
        if (!Alive(g) || !_dialogueIds.Contains(id) || StoryFlags.Has("scene." + id)) return;
        if (!Dialogue.Playable(id)) return;   // file-level need unmet (or the file fails its check)
        StoryFlags.Set("scene." + id);
        StoryScenesPlayed++; LastStoryScene = id;
        Remiris.Playtest.PlaytestLog.BeatStart(id);
        await Converse(g, id, speaker);
        Remiris.Playtest.PlaytestLog.BeatEnd(id);
        if (QuestLog.Loaded) QuestLog.Refresh();
    }
    /// <summary>Oriid chose wards for adepts and priests (12/02). Tests that time old fights can switch them off.</summary>
    public static bool WardsInCampaign = true;
    /// <summary>Lockdown Day 1 closes the Prologue; Act 1 opens at the temple after the time skip (Oriid, Nov 2; card 12/03/2026).</summary>
    public static string ActOf(string chapter) => chapter switch { "lockdown" => "prologue", "end" => "epilogue", _ => chapter.Split('.')[0] };

    async Task<int> CardText(int g, string key, string extra, params string[] options)
    {
        if (!Alive(g)) return -1;
        var c = StoryDraft.Get(key);
        Ui.Open(c.Title, c.Body + extra, options.Length == 0 ? new[] { "Continue" } : options);
        Lock(true);
        var frozen = Enemies.Where(IsInstanceValid).ToList();
        foreach (var e in frozen) e.Freeze_(true);   // nobody swings while a card is up
        while (Alive(g) && Ui.Choice < 0)
        {
            if (_skip) { _skip = false; Ui.Choice = 0; }
            await Frame();
        }
        int pick = Ui.Choice;
        Ui.Close();
        Ui.CardIconPath = "";
        Lock(false);
        foreach (var e in frozen) if (IsInstanceValid(e)) e.Freeze_(false);
        return pick;
    }

    async Task Reach(int g, Vector3 p, float r, string objective, Color col)
    {
        ClearMarkers();
        Objective = objective;
        Marker(p, col, "");
        while (Alive(g) && Flat(p - _kid.GlobalPosition) > r)
        {
            if (_skip) { _skip = false; break; }
            await Frame();
        }
        ClearMarkers();
    }


    /// <summary>The goal line of the last fight that started (tests: another scene may own the goal line by the time they look).</summary>
    public string FightObjective { get; private set; } = "";
    async Task Fight(int g, string objective, System.Func<EnemyAI[]> spawn)
    {
        FightObjective = objective;
        var start = _kid.GlobalPosition;
        while (Alive(g))
        {
            Objective = objective;
            ClearEnemies();
            var wave = spawn();
            StoryAwareness.NewFight(_kid);
            Fighting = true; _died = false;
            while (Alive(g) && !_died && Enemies.Any(e => IsInstanceValid(e) && !e.Health.IsDead))
            {
                if (_skip) { _skip = false; foreach (var e in Enemies.Where(IsInstanceValid)) e.Health.Damage(1e6f); break; }
                Objective = $"{objective} ({Enemies.Count(e => IsInstanceValid(e) && !e.Health.IsDead)} left)";
                RescueFallen(start);
                await Frame();
            }
            Fighting = false;
            if (!_died) { BossWon(); break; }
            await Retry(g, start);
        }
        ClearEnemies();
    }

    async Task Survive(int g, float seconds, string objective, System.Func<int, EnemyAI> spawnOne)
    {
        FightObjective = objective;
        var start = _kid.GlobalPosition;
        while (Alive(g))
        {
            ClearEnemies();
            Fighting = true; _died = false; HuntAll = true;
            float t = 0f, next = 0f; int n = 0;
            while (Alive(g) && !_died && t < seconds)
            {
                if (_skip) { _skip = false; break; }
                float d = (float)GetProcessDeltaTime();
                t += d; next -= d;
                if (next <= 0f && Enemies.Count(e => IsInstanceValid(e) && !e.Health.IsDead) < Constants.CampaignWaveCap)
                { spawnOne(n++); next = Constants.CampaignWaveEvery; }
                Objective = $"{objective} ({Mathf.CeilToInt(seconds - t)} s)";
                await Frame();
            }
            Fighting = false; HuntAll = false;
            if (!_died) break;
            await Retry(g, start);
        }
        ClearEnemies();
    }

    /// <summary>v9 M1: seconds left to run down a withdrawing priest (0 = nobody is withdrawing).</summary>
    public float WithdrawLeft { get; private set; }
    public int Withdrawals { get; private set; }
    /// <summary>Tests and the campaign bot: let the withdrawing priest get away now.</summary>
    public bool DebugLetGo;
    /// <summary>Tests: the next skip on a priest who can withdraw makes them withdraw and get away.</summary>
    public bool DebugSpareNext;
    /// <summary>Bots: every open priest hunt before anything else on the Open Board (--fight-bot-hunts).</summary>
    public bool DebugHuntsFirst;

    /// <summary>The campaign's priest ids to the hunt names the story files use (gf_&lt;hunt&gt;_*).</summary>
    public static string HuntOf(string priest) => priest switch { "varn" => "almoner", "ondrak" => "mender", "saur" => "chandler", "ruhl" => "reader", "kessel" => "shepherd", _ => priest };
    Remiris.Levels.LevelBeats _fightBeats;
    /// <summary>A gf_* fight beat, posted line by line while the fight goes on (the story card would stop the fight).</summary>
    void FightBeat(string who, string tail)
    {
        if (_fightBeats == null || !IsInstanceValid(_fightBeats)) { _fightBeats = new Remiris.Levels.LevelBeats { Name = "FightBeats", Player = () => _kid }; AddChild(_fightBeats); }
        _fightBeats.Play($"gf_{who}_{tail}");
    }
    public System.Collections.Generic.IReadOnlyList<string> FightBeatsPlayed => _fightBeats?.Played ?? new System.Collections.Generic.List<string>();

    public static BossData PriestData(string id, bool allowSpare) { var d = FinaleData(id); if (d != null && !allowSpare) d.WithdrawAt = 0f; return d; }
    /// <summary>How many stand with Cassius on this try (the first is 1): one fewer after a defeat, never without the adept.</summary>
    public static int CassiusEscorts(int tries) => Mathf.Clamp(Constants.CassiusEscortsFirst + 1 - tries, 1, Constants.CassiusEscortsFirst);
    /// <summary>12/31: most of what a lost try cut out of Cassius is still open on the next (percent of his health, up to a limit), so a hard finale wears down.</summary>
    public const string CassiusHurtKey = "boss.archon_cassius.hurt";
    public static int CassiusKeeps(int before, float gone) => Mathf.Clamp(Mathf.Max(before, before + Mathf.RoundToInt((gone * 100f - before) * Constants.CassiusHurtKept)), 0, Constants.CassiusHurtMost);
    /// <summary>12/31: the priest breaks off and lets go of the called: thralls and Binders, who have no will of their own, stand where they are, and cultists
    /// run. What is left is the pursuit, not a second fight (test bots kept falling after they had won). A Warden keeps a mind, never runs and fights on
    /// (Oriid 12/04). Returns how many stopped.</summary>
    public int LetGo(EnemyAI boss)
    {
        int n = 0;
        foreach (var e in GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>())
        {
            if (e == boss || e.Health.IsDead || Remiris.AI.Factions.IsWarden(e) || Remiris.AI.Factions.Of(e) == Remiris.AI.WorldSide.Townsfolk || Flat(e.GlobalPosition - boss.GlobalPosition) > Constants.PriestLetGoReach || Mathf.Abs(e.GlobalPosition.Y - boss.GlobalPosition.Y) > 20f) continue;
            if (Remiris.AI.Factions.MayFlee(e)) { var m = Morale.Of(e); m.Fleeing = true; m.BrokenLeft = Mathf.Max(m.BrokenLeft, Constants.PriestWithdrawWindow); }
            else e.StunFor(Constants.PriestWithdrawWindow);
            n++;
        }
        return n;
    }
    async Task PriestFight(int g, string id, Vector3 at, bool allowSpare)
    {
        WithdrawLeft = 0f;
        var p = StoryDraft.Priests.First(x => x.Id == id);
        var start = _kid.GlobalPosition;
        // design audit 12/16 (job 9): the priest or Cassius fights on their own boss file (hunt_*, archon_cassius) through the
        // boss driver; the old renamed cultist stays only as the fallback when the file will not load
        var data = PriestData(id, allowSpare);   // 12/31: whoever may not break off must not be shielded for it (they stood at a quarter for ever)
        float withdrawAt = data != null && data.WithdrawAt > 0f ? data.WithdrawAt : Constants.PriestWithdrawAt;
        _kid.Health.Heal(_kid.Health.MaxHealth);   // 12/31: as at the door of every other built fight (the hall outside the Almoner's left a player half dead in front of her)
        while (Alive(g))
        {
            ClearEnemies();
            BossRunner runner = null;
            var boss = data != null ? FinaleBoss(data, id, p.Name, at, out runner)
                : Boss("cultist", at, p.Name, id == "cassius" ? Constants.CampaignCassiusHealthMult : Constants.CampaignPriestHealthMult, id);
            float hurt = id == "cassius" ? WorldState.GetInt(CassiusHurtKey) / 100f : 0f;
            if (hurt > 0f) { var him = boss; Callable.From(() => { if (IsInstanceValid(him)) him.Health.SetCurrent(him.Health.MaxHealth * (1f - hurt)); }).CallDeferred(); }   // after the boss file has set his health, which is a frame late too
            if (id == "cassius" && (hurt > 0f || BossRunner.CassiusStep(data))) Say(hurt > 0f ? StoryDraft.CassiusHurt : StoryDraft.OtStep);
            // 12/31 (bots: an average hand lost to him three times over): those who fell at the door on an earlier try don't rise with him
            int with = id == "cassius" ? CassiusEscorts(runner?.Tries ?? 1) : (runner?.Tries ?? 1) > 1 ? 1 : 2;
            for (int i = 0; i < with; i++)
            {
                var escort = Spawn(i == 2 ? "beast" : id == "ondrak" && i == 1 ? "binder" : "cultist", at + new Vector3(i * 3f - 1.5f, 0f, 2.5f));
                if (i == 0 && StoryDraft.PriestPowers.TryGetValue(id, out var ep))
                {
                    EnemyCaster.Attach(escort, ep.First, Constants.FoeAdeptStrength).Cooldown = Constants.FoeCastCooldown;   // one adept echoes the priest
                    // Oriid's tiers: the adept is tier 2 (one fixed ward), the priest is tier 3 (the ward turns against how you fight)
                    if (EnemyWard.Enabled && EnemyWard.Answerable(ep.First, Labyrinths.Holds) is Polarity wardPower) { EnemyWard.Attach(escort, wardPower, 2); if (runner?.Ward == null) EnemyWard.Attach(boss, wardPower, 3); }
                }
            }
            if (id == "ondrak") for (int i = 0; i < 3; i++) Spawn("skirler", at + new Vector3(i * 2.5f - 2.5f, 0f, 6f));   // the Mender fields his own lines
            Fighting = true; _died = false;
            bool spareOffered = false;
            FightBeat(HuntOf(id), "arena");
            while (Alive(g) && !_died && IsInstanceValid(boss) && !boss.Health.IsDead)
            {
                if (_skip)
                {
                    _skip = false;
                    if (allowSpare && DebugSpareNext && !spareOffered)
                    {   // tests: hurt the priest into withdrawing, then let them go
                        DebugSpareNext = false; DebugLetGo = true;
                        boss.Health.SetCurrent(Mathf.Min(boss.Health.Current, boss.Health.MaxHealth * withdrawAt * 0.8f));   // set, not hit: a boss file's wards and resists would soak the test's blow
                    }
                    else { boss.Health.Damage(1e6f); break; }
                }
                if (WithdrawLeft <= 0f) Objective = $"{p.Name}, {p.Post}";
                if (allowSpare && !spareOffered && boss.Health.Current <= boss.Health.MaxHealth * withdrawAt)
                {   // v9 M1 (Oriid 12/02): no spare prompt. A hurt priest breaks off and withdraws; the choice is the pursuit.
                    spareOffered = true; Withdrawals++;
                    FightBeat(HuntOf(id), "withdraw");
                    WithdrawLeft = Constants.PriestWithdrawWindow;
                    LetGo(boss);
                    Ui.Subtitle(StoryDraft.Get("3.priest_withdraws").Body.Replace("{name}", p.Name));
                    Remiris.Audio.AudioHooks.Play("boss_phase");
                }
                if (WithdrawLeft > 0f)
                {
                    WithdrawLeft -= (float)GetProcessDeltaTime();
                    boss.Health.GodMode = false;   // the file's own withdraw shields the priest; the story's pursuit lets you run them down
                    var m = Morale.Of(boss); m.Fleeing = true; m.BrokenLeft = Mathf.Max(m.BrokenLeft, 1f);
                    Objective = $"{p.Name} is withdrawing. Run them down, or let them go ({Mathf.CeilToInt(WithdrawLeft)})";
                    if (WithdrawLeft <= 0f || DebugLetGo)
                    {
                        DebugLetGo = false; WithdrawLeft = 0f;
                        StoryFlags.Set(FlagPriestSpared + id); boss.QueueFree();
                        await Card(g, "3.priest_spared");
                        break;
                    }
                }
                await Frame();
            }
            Fighting = false; WithdrawLeft = 0f;
            if (!Alive(g)) return;   // left mid-duel: nobody fell
            if (_died)
            {
                if (id == "cassius" && IsInstanceValid(boss)) WorldState.Set(CassiusHurtKey, CassiusKeeps(WorldState.GetInt(CassiusHurtKey), 1f - boss.Health.Current / boss.Health.MaxHealth));
                await Retry(g, start); continue;
            }
            BossWon();
            break;
        }
        if (!StoryFlags.Has(FlagPriestSpared + id)) StoryFlags.Set(FlagPriestDead + id);
        ClearEnemies();
    }

    /// <summary>v9 M2: the upgrade pick is gone (Oriid card 12/02/2026). A crown, or a run of Field Grammar pages, feeds
    /// the power the player leans on most. Old saves keep the upgrade ranks they already hold.</summary>
    async Task FeedAffinity(int g)
    {
        var (fed, rankUp) = Affinity.Crown(_kid);
        if (fed.Length == 0) return;
        await Card(g, "affinity.crown", $"\n\n{fed} answers." + (rankUp.Length > 0 ? $" {rankUp}." : ""));
    }


    /// <summary>A speaker stands in the world; walk up and press E to hear them (the card). They stay until the chapter ends.</summary>
    async Task Talk(int g, string who, string cardKey, Vector3 at, HumanRig.Look look)
    {
        if (!Alive(g)) return;
        var npc = new Node3D { Name = "Speaker" };
        npc.SetMeta("who", who);
        AddChild(npc);
        if (Flat(at - _kid.GlobalPosition) > 12f)
        {   // a speaker far off is easy to miss: they come to you instead
            var fwd = -_kid.GlobalBasis.Z; fwd.Y = 0f;
            at = _kid.GlobalPosition + (fwd.LengthSquared() > 0.01f ? fwd.Normalized() : Vector3.Forward) * 4f;
        }
        npc.GlobalPosition = Clear(at);
        var to = _kid.GlobalPosition - npc.GlobalPosition; to.Y = 0f;
        if (to.LengthSquared() > 0.01f) npc.LookAt(npc.GlobalPosition + to, Vector3.Up);   // the rig faces -Z: turn it to the player
        HumanRig.MakeNpc(npc, 1.76f, look);
        npc.AddChild(new Label3D
        {
            Text = who,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 36,
            PixelSize = 0.004f,
            OutlineSize = 8,
            Position = new Vector3(0, 2.15f, 0),
            Modulate = new Color(0.95f, 0.95f, 1f),
        });
        var bang = new Label3D { Text = "...", Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 64, PixelSize = 0.004f, OutlineSize = 10, Position = new Vector3(0, 2.45f, 0), Modulate = new Color(1f, 0.85f, 0.4f) };
        npc.AddChild(bang);
        Speakers.Add(npc);
        Objective = $"Talk to {who}";
        while (Alive(g))
        {
            if (_skip) { _skip = false; break; }
            bool near = Flat(npc.GlobalPosition - _kid.GlobalPosition) < 2.6f;
            Ui.Prompt = near ? $"{Remiris.UI.TalkInput.Glyph} Talk to {who}" : "";
            if (near && Remiris.UI.TalkInput.JustPressed(_kid)) break;
            await Frame();
        }
        Ui.Prompt = "";
        if (IsInstanceValid(bang)) bang.QueueFree();
        Objective = "";
        Ui.Anchor = IsInstanceValid(npc) ? npc : null;   // style C: the line floats over the speaker
        await Card(g, cardKey);
    }

    void ClearSpeakers()
    {
        foreach (var n in Speakers) if (IsInstanceValid(n)) n.QueueFree();
        Speakers.Clear();
    }

    /// <summary>v10 job 5 (Oriid card 12/06, "instant nearby restart"): the stone stands for DefeatRestartSeconds, then the
    /// player wakes at the fight's start point as if they had been waiting there. The fight resets; nothing is lost.
    /// (Before: a "You Went Down" card the player had to close.)</summary>
    async Task Retry(int g, Vector3 at)
    {
        await StoneWait(g);
        ClearEnemies();
        _kid.RespawnAt(at + Vector3.Up * 0.05f, _kid.Rotation.Y);
        Remiris.Story.DefeatRules.NewFight();
        Restarts++;
        _died = false;
        await MaybeRetreat(g, at);   // 12/13: after enough boss defeats, Retreat to the door (Oriid's 12/13 notes)
    }

    /// <summary>The stone's few seconds (frames, so a headless run at fixed fps sees the same wait).</summary>
    async Task StoneWait(int g)
    {
        for (float t = 0f; t < Constants.DefeatRestartSeconds && Alive(g); t += (float)GetProcessDeltaTime()) await Frame();
    }

    /// <summary>Quick restarts after a defeat this run (tests, the fight bot).</summary>
    public int Restarts { get; private set; }

    // ------------------------------------------------------------------ world helpers
    Vector3 Center => Signs() != null ? Vector3.Zero : _home;
    Vector3 _home;
    float DaisTop => _root?.FindChild("EquinoxDais", true, false) != null ? 1.5f : 0f;
    bool _homeSet;
    Node3D Signs() => _root?.GetNodeOrNull<Node3D>("Signs");

    Vector3 GatePoint(string sign, float inset)
    {
        var s = Signs()?.GetNodeOrNull<Node3D>(sign);
        if (s == null)
        {
            int h = Mathf.Abs(sign.GetHashCode()) % 6;
            return Center + new Vector3(Mathf.Cos(h) * 12f, 0f, Mathf.Sin(h) * 12f);
        }
        var flat = new Vector3(s.GlobalPosition.X, 0f, s.GlobalPosition.Z);
        return flat - flat.Normalized() * inset;
    }

    Vector3 Ring(float angle, float r) => Center + new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r) * (Signs() != null ? 1f : 0.5f);

    /// <summary>12/31: where a foe of a street fight comes in: on the plaza its ring, anywhere else in the city a point round
    /// <paramref name="at"/> on open ground of the same height (nearer in, then turned, when a wall or a cliff is in the way).</summary>
    Vector3 FoeRing(Vector3 at, float angle, float r)
        => WorldHome.Kit == null || WorldHome.Away || Flat(at - Center) <= Constants.PlazaFightZone && Mathf.Abs(at.Y - Center.Y) < 3f ? Ring(angle, r) : StreetRing(at, angle, r);
    public static Vector3 StreetRing(Vector3 at, float angle, float r)
    {
        for (int turn = 0; turn < 8; turn++)
            for (float d = r; d >= Constants.FoeRingNear; d -= 4f)
            {
                float a = angle + turn * Mathf.Tau / 8f;
                var c = GroundUnder(at + new Vector3(Mathf.Cos(a) * d, 3f, Mathf.Sin(a) * d), 10f);
                if (Mathf.Abs(c.Y - at.Y) < 1.5f && !StreetBlocked(c, 0.9f) && OpenWay(at, c)) return c;
            }
        return at + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 3f;
    }

    /// <summary>Floor of about one height all the way between two points, and no wall across it.</summary>
    static bool OpenWay(Vector3 from, Vector3 to)
    {
        int steps = Mathf.CeilToInt(from.DistanceTo(to) / 2f);
        float y = from.Y;
        for (int i = 1; i < steps; i++)
        {
            var p = from.Lerp(to, i / (float)steps);
            var c = GroundUnder(p with { Y = y + 2f }, 6f);
            if (Mathf.Abs(c.Y - y) > 0.8f || StreetBlocked(c, 0.5f)) return false;
            y = c.Y;
        }
        return true;
    }

    Vector3 TrialStart(int i) => Clear(Ring(i * Mathf.Tau / 7f + 0.2f, 20f));

    static string GrammarWords(string key) => StoryDraft.Get(key).Body.Replace("{need}", Constants.EndingGrammarNeed.ToString()).Replace("{pct}", GrammarPct().ToString());
    Vector3 GrammarPoint(int i) => Clear(Ring(i * 2.39996f + 0.7f, 10f + (i * 7 % 23)));

    /// <summary>Nudge a ground point out of fountains, crates and posts: a 0.7 m sphere at chest height must hit nothing.</summary>
    Vector3 Clear(Vector3 p)
    {
        var space = GetWorld3D()?.DirectSpaceState;
        if (space == null) return p;
        var shape = new SphereShape3D { Radius = 0.7f };
        using var q = new PhysicsShapeQueryParameters3D { Shape = shape, CollideWithAreas = false };
        if (_kid != null) q.Exclude = new Godot.Collections.Array<Rid> { _kid.GetRid() };
        var outward = Flat(p - Center) > 0.1f ? new Vector3(p.X - Center.X, 0, p.Z - Center.Z).Normalized() : Vector3.Forward;
        for (int k = 0; k < 8; k++)
        {
            float off = (k + 1) / 2 * 1.5f * (k % 2 == 1 ? 1f : -1f);   // 0, +1.5, -1.5, +3, -3 ...
            var c = p + outward * off;
            q.Transform = new Transform3D(Basis.Identity, c + Vector3.Up * 1.0f);
            if (space.IntersectShape(q, 1).Count == 0) return c;
        }
        return p;
    }

    /// <summary>Travel to a code-built arena (a short fade card is the "journey").</summary>
    public Arena GoTo(string kind, float yaw = 0f)
    {
        var a = Arena.Get(_root, kind);
        if (_kid != null && IsInstanceValid(_kid))
        {
            _kid.RespawnAt(a.W(a.Spawn) + Vector3.Up * 0.05f, yaw);
            _kid.SetReturnPoint(a.W(a.Spawn) + Vector3.Up * 0.05f, yaw);   // 12/16: a fall off this arena (the Ramiri core is a platform over the dark) wakes here, not back in the plaza with the fight still on
        }
        Location = Arena.Title(kind);
        _kid?.Post(Location);
        return a;
    }

    public void GoHome()
    {
        Location = "Lumen Ring";
        Place(Center + new Vector3(2f, 0f, 30f));
    }

    public string Location { get; private set; } = "Lumen Ring";

    void Place(Vector3 feet) { if (_kid != null && IsInstanceValid(_kid)) { _kid.RespawnAt(feet + Vector3.Up * 0.05f, 0f); _kid.SetReturnPoint(feet + Vector3.Up * 0.05f, 0f); } }

    void SetChild(bool on)
    {
        if (!_homeSet && _kid != null) { _home = _kid.GlobalPosition; _homeSet = true; }
        if (_kid != null && IsInstanceValid(_kid)) { _kid.SetChildMode(on); if (on) StashKidBlades(); else ReturnKidBlades(); }
    }

    /// <summary>Menus overhaul 12/11 (Oriid playtest: "let's not start the kid out with sword"). The story's child carries no
    /// weapon: whatever blades the pack started with go into keeping (out of the hands and the grid) and come back when the
    /// body grows up. A blade the child takes in play (the fallen guard's) stays theirs.</summary>
    readonly List<Remiris.Items.ItemInstance> _kidStash = new();
    public int KidStashCount => _kidStash.Count;
    void StashKidBlades()
    {
        var inv = _kid?.Inventory;
        if (inv == null) return;
        static bool Blade(Remiris.Items.ItemInstance i) => i != null && i.Def.Category == Remiris.Items.ItemCategory.Weapon && i.Def.Id != Remiris.Items.ItemDatabase.GuardBlade;
        if (inv.TwoHandedEquipped && inv.TwoHandFrom is { } from) inv.TwoHand(from);
        foreach (var hand in new[] { Remiris.Inventory.EquipSlot.LeftHand, Remiris.Inventory.EquipSlot.RightHand })
            if (inv.Equipped(hand) is { } held && Blade(held)) { if (!_kidStash.Contains(held)) _kidStash.Add(held); inv.ForceEquip(null, hand); }
        foreach (var it in inv.Items.Select(p => p.Item).Where(Blade).ToList()) { inv.Remove(it); if (!_kidStash.Contains(it)) _kidStash.Add(it); }
    }
    void ReturnKidBlades()
    {
        var inv = _kid?.Inventory;
        if (inv == null || _kidStash.Count == 0) return;
        bool first = inv.EquippedWeapon == null;
        foreach (var it in _kidStash)
        {
            if (first) { inv.ForceEquip(it, Remiris.Inventory.InventoryComponent.WeaponSlot); first = false; }
            else inv.TryAdd(it);
        }
        _kidStash.Clear();
    }

    void Lock(bool on)
    {
        if (_kid == null || !IsInstanceValid(_kid)) return;
        _kid.CutsceneLock = on;
        Input.MouseMode = on || !_kid.CanCapture ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
    }

    int _cultistsSpawned;
    public int CultistBarks { get; private set; }
    public string LastCultistBark { get; private set; } = "";

    /// <summary>A thrall's blows land on the player (their damage lives here, not on the foe). Shared by story fights and the hub.</summary>
    void HookThrallHits(EnemyAI e, string def)
    {
        e.TakesTurns = !EnemyDefs.Get(def).IsThrall;   // thralls already share the attack token
        if (EnemyDefs.Get(def).IsThrall)
            e.OnAttackLanded += (en, _) =>
            {
                if (_kid == null || !IsInstanceValid(_kid)) return;
                var to = _kid.GlobalPosition - en.GlobalPosition; to.Y = 0f;
                float dmg = en.Def.ThrallHit * en.BlowScale
                            * Remiris.Systems.DifficultyRows.FoeDamageMult(!_kid.ChildMode);   // 12/04 balance sim: thrall blows follow the mode and NG+ like every other foe
                _kid.TakeHit(dmg, to.Normalized() * 6f + Vector3.Up * 2f, en);
            };
    }

    EnemyAI Spawn(string def, Vector3 at)
    {
        var e = EnemyAI.Spawn(_root, def, at.Y > 0.5f ? at : Clear(at), 0f, tag: "campaign");
        Enemies.Add(e);
        HookThrallHits(e, def);
        if (_kid != null) Callable.From(() => { if (IsInstanceValid(e) && IsInstanceValid(_kid)) e.DebugGoTo(_kid.GlobalPosition); }).CallDeferred();
        if (def == "cultist" && ++_cultistsSpawned % 2 == 1)
        {   // v9 M1: every other cultist says why they are here, once, when first hurt. Idealists; none of them yield.
            bool said = false;
            e.Health.OnDamaged += (amt, _) =>
            {
                if (said || amt <= 0f || !IsInstanceValid(e) || e.Health.IsDead || !e.IsInsideTree()) return;
                said = true; CultistBarks++;
                LastCultistBark = StoryDraft.CultistBarks[(CultistBarks - 1) % StoryDraft.CultistBarks.Length];
                Remiris.Feedback.DamageNumber.SpawnText(_root, e.GlobalPosition + Vector3.Up * (e.Def.Height + 1.9f), LastCultistBark, new Color("#E8D9C0"));
            };
        }
        return e;
    }

    /// <summary>A named boss: more health, a look of its own, a health bar and two phases (barks, speed, reinforcements).</summary>
    public const string StoryBossMeta = "story_boss";
    EnemyAI Boss(string def, Vector3 at, string name, float healthMult, string key)
    {
        BossDoor(key, name, at);   // 12/13: the safe save at the door, the first time this boss appears
        var e = Spawn(def, at);
        e.SetMeta(StoryBossMeta, name);   // 12/13: bots and the run log know a story boss by its name
        e.TakesTurns = false;   // a boss never waits its turn
        var d = EnemyDefs.Get(def);
        e.AddChild(new Label3D
        {
            Text = name,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 44,
            PixelSize = 0.004f,
            OutlineSize = 10,
            Position = new Vector3(0, d.Height * BossScale(key) + 0.8f, 0),
            Modulate = new Color(1f, 0.75f, 0.6f),
        });
        Dress(e, key, d.Height);
        Callable.From(() =>
        {
            if (!IsInstanceValid(e)) return;
            e.Health.MaxHealth *= healthMult;
            e.Health.Heal(e.Health.MaxHealth);
        }).CallDeferred();
        Bosses.Add(new BossState { Enemy = e, Key = key, Name = name });
        if (StoryDraft.PriestPowers.TryGetValue(key, out var pw)) EnemyCaster.Attach(e, pw.First);   // v9: priests cast
        return e;
    }

    public sealed class BossState { public EnemyAI Enemy; public string Key, Name; public int Phase; }
    public readonly List<BossState> Bosses = new();

    static float BossScale(string key) => key switch { "cassius" => 1.08f, "merrick" => 1.15f, "warden" => 1.1f, _ => 1f };

    /// <summary>Boss looks from primitives (placeholders until real models): Cassius's scarlet eyes (canon) and dark mantle,
    /// Merrick's plates and banner pole, a coloured hood per priest, a spiked crown on the Warden.</summary>
    static void Dress(EnemyAI e, string key, float h)
    {
        float sc = BossScale(key);
        foreach (var c in e.GetChildren())
            if (c is Node3D n && n is not (Label3D or Light3D or CollisionShape3D) && !n.Name.ToString().StartsWith("Feel")) n.Scale *= sc;
        StandardMaterial3D M(string hex, float emit = 0f) => new() { AlbedoColor = new Color(hex), EmissionEnabled = emit > 0f, Emission = new Color(hex), EmissionEnergyMultiplier = emit };
        // v10 art: a boss wearing its own model needs no primitive hood, crown or mantle over it (the light stays)
        bool art = Remiris.Art.ProxyArt.On && (Remiris.Art.ProxyArt.FoeLook(e.Def.Id, e.Tag) != null || Remiris.Art.ProxyArt.Bosses.ContainsKey(key));
        void Add(Mesh mesh, Material mat, Vector3 pos, Vector3 rot = default) { if (!art) e.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = mat, Position = pos, Rotation = rot }); }
        float top = h * sc;
        switch (key)
        {
            case "cassius":
                Add(new SphereMesh { Radius = 0.035f, Height = 0.07f }, M("#FF2020", 4f), new Vector3(-0.06f, top - 0.2f, -0.17f));
                Add(new SphereMesh { Radius = 0.035f, Height = 0.07f }, M("#FF2020", 4f), new Vector3(0.06f, top - 0.2f, -0.17f));
                Add(new CylinderMesh { TopRadius = 0.25f, BottomRadius = 0.55f, Height = top * 0.7f }, M("#1A1016"), new Vector3(0, top * 0.4f, 0.08f));
                e.AddChild(new OmniLight3D { LightColor = new Color("#FF3030"), LightEnergy = 1.2f, OmniRange = 3f, Position = new Vector3(0, top, 0) });
                break;
            case "merrick":
                Add(new BoxMesh { Size = new Vector3(1.1f, 0.5f, 0.15f) }, M("#5A5A62"), new Vector3(0, top * 0.75f, 0.45f));
                Add(new BoxMesh { Size = new Vector3(0.9f, 0.12f, 0.9f) }, M("#5A5A62"), new Vector3(0, top * 0.95f, 0));
                Add(new CylinderMesh { TopRadius = 0.03f, BottomRadius = 0.03f, Height = 2.6f }, M("#3A2A1A"), new Vector3(0.4f, top + 0.6f, 0.4f));
                Add(new BoxMesh { Size = new Vector3(0.7f, 0.5f, 0.02f) }, M("#7A1010", 0.6f), new Vector3(0.78f, top + 1.6f, 0.4f));
                break;
            case "warden":
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.Tau / 5f;
                    Add(new CylinderMesh { TopRadius = 0f, BottomRadius = 0.05f, Height = 0.3f }, M("#D8C890", 1f), new Vector3(Mathf.Cos(a) * 0.16f, top + 0.12f, Mathf.Sin(a) * 0.16f));
                }
                break;
            default:   // priests: a tall hood in a colour of their own
                string hex = key switch { "kessel" => "#6A5030", "varn" => "#8A8A92", "ruhl" => "#4A3A6A", "saur" => "#C9A24A", "ondrak" => "#2A5A4A", _ => "#444" };
                Add(new CylinderMesh { TopRadius = 0.02f, BottomRadius = 0.2f, Height = 0.55f }, M(hex), new Vector3(0, top + 0.1f, 0.02f));
                Add(new CylinderMesh { TopRadius = 0.22f, BottomRadius = 0.42f, Height = top * 0.55f }, M(hex), new Vector3(0, top * 0.3f, 0));
                break;
        }
    }

    void BossTick()
    {
        BossState shown = null;
        foreach (var b in Bosses)
        {
            if (!IsInstanceValid(b.Enemy) || b.Enemy.Health.IsDead) continue;
            shown ??= b;
            float f = b.Enemy.Health.Current / Mathf.Max(1f, b.Enemy.Health.MaxHealth);
            int want = f <= Constants.BossPhaseAt2 ? 2 : f <= Constants.BossPhaseAt1 ? 1 : 0;
            if (want <= b.Phase) continue;
            b.Phase = want;
            b.Enemy.BossSpeed = Mathf.Pow(Constants.BossPhaseSpeed, want);
            if (want == 2 && StoryDraft.PriestPowers.TryGetValue(b.Key, out var pw2)) EnemyCaster.Attach(b.Enemy, pw2.Hurt);
            Remiris.Audio.AudioHooks.Play("boss_phase");
            Remiris.Feedback.WorldFreeze.Trigger(GetTree(), 0.18f);
            _kid?.Cam?.AddTrauma(0.5f);
            if (StoryDraft.HasBark(b.Key)) { var bark = StoryDraft.Bark(b.Key); Ui.Subtitle(want == 1 ? bark.Item1 : bark.Item2); }
            var at = b.Enemy.GlobalPosition;
            string add = b.Key is "warden" or "kessel" or "ondrak" ? "thrall" : b.Key == "merrick" ? "beast" : "cultist";
            for (int i = 0; i < want; i++) Spawn(add, at + new Vector3(i * 2.5f - 1.25f, 0f, 3f));
        }
        // The red boss bar is a floating bar. The slice switch hides it; the fight still tracks health.
        if (Remiris.UI.RemirisHud.HideVitals) Ui.Boss("", 0f, 0);
        else Ui.Boss(shown?.Name ?? "", shown == null ? 0f : shown.Enemy.Health.Current / Mathf.Max(1f, shown.Enemy.Health.MaxHealth), shown?.Phase ?? 0);
    }

    internal void ClearEnemies()
    {
        Bosses.Clear();
        foreach (var e in Enemies) if (IsInstanceValid(e)) e.QueueFree();
        Enemies.Clear();
        // 12/31: the foes a boss calls up go with the fight too (a priest's Hulk stayed on through every defeat, and the next try met two)
        if (IsInsideTree()) foreach (var e in GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>()) if (e.Tag == "summoned" && !e.IsQueuedForDeletion()) e.QueueFree();
        if (YardKnight != null && IsInstanceValid(YardKnight)) YardKnight.QueueFree();   // a yard cut short leaves no sparring knight behind
    }

    Node3D Marker(Vector3 at, Color c, string label, float radius = 0.7f)
    {
        var m = new Node3D { Name = "Marker" };
        AddChild(m);
        m.GlobalPosition = at;
        var mat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(c, 0.35f),
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        m.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = radius * 0.4f, BottomRadius = radius, Height = 10f, CapTop = false, CapBottom = false },
            MaterialOverride = mat,
            Position = new Vector3(0, 5f, 0),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        m.AddChild(new OmniLight3D { LightColor = c, LightEnergy = 1.5f, OmniRange = 5f, Position = new Vector3(0, 1.2f, 0) });
        if (label != "")
            m.AddChild(new Label3D
            {
                Text = label,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                FontSize = 40,
                PixelSize = 0.004f,
                OutlineSize = 8,
                Position = new Vector3(0, 2.6f, 0),
                Modulate = new Color(1f, 0.95f, 0.85f),
                NoDepthTest = false,
            });
        _markers.Add(m);
        return m;
    }

    void ClearMarkers()
    {
        foreach (var m in _markers) if (IsInstanceValid(m)) m.QueueFree();
        _markers.Clear();
    }

    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();

    SignalAwaiter Frame() => ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

    /// <summary>A timed stand (hold the plaza, hold the gate): the attackers keep coming at the player.</summary>
    public bool HuntAll { get; private set; }

    public override void _Process(double delta)
    {
        if (Ui != null && IsInstanceValid(Ui)) BossTick();
        ZoneTick((float)delta);   // 12/13: zones, their autosaves and play time
        WorldTick((float)delta);   // 12/16: the world put away under pocket places; closed districts turn the player back
        JobsTick();   // 12/30: the houses anyone can rob (CampaignJobs.cs)
        SkyTick((float)delta);   // 12/30: day, night and weather over the open city
        // 12/29: story foes use their own eyes and ears (StoryAwareness); only story bosses, captains and a held gate's
        // attackers are told where the player is
        if (Fighting && !Unseen && !HuntAll && _kid != null && IsInstanceValid(_kid)) StoryAwareness.Tick(Enemies, _kid, (float)delta);
        _huntT -= (float)delta;
        if (Fighting && _huntT <= 0f && _kid != null && IsInstanceValid(_kid))
        {
            _huntT = 0.5f;
            foreach (var e in Enemies)
            {
                if (!IsInstanceValid(e) || e.Health.IsDead) continue;
                if (e.HasMeta("spine")) continue;   // the road below the Spine gate tells its own (Levels/SpineRoad.cs)
                if (!HuntAll && !StoryAwareness.AlwaysKnows(e)) continue;
                e.Sense.Awareness = 1f; e.Sense.LastKnown = _kid.GlobalPosition; e.Sense.HasLastKnown = true;
                if (e.State is AiState.Idle or AiState.Patrol or AiState.Suspicious or AiState.GiveUp) e.DebugGoTo(_kid.GlobalPosition);
            }
        }
        if (Ui != null) Ui.ObjectiveText = Objective == "" ? "" : Objective;
    }

    void Autosave()
    {
        if (_kid == null || !IsInstanceValid(_kid) || Fighting) return;   // 12/13: never into a fight
        Remiris.Systems.SaveV2.BeforeWrite();   // systems thread: save format v2 stamps the version and registry
        if (SaveSystem.SaveCampaign(Chapter, _kid)) Remiris.UI.Toasts.Show(Remiris.UI.Toasts.Kind.Saving);
    }
}
