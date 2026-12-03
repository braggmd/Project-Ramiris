using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Player;

namespace Remiris.AI;

/// <summary>v5.4 Festival run phases. Cutscene = the graybox city-centre chaos opening (replaced v5.3's Festival/Attack cards).</summary>
public enum RunPhase { Off, Cutscene, Flee, GameOver, Complete, Festival }

/// <summary>v5.4 hook: which way the kid runs from the hub to the Citadel. Only Main is built; alternates come later
/// (add a value, a Prologue/Paths/&lt;Name&gt; marker line in gen_plaza.py and its Thrall groups in PathGroups).</summary>
public enum RunPath { Main }

/// <summary>Who is running. Only Neutral is built (Oriid G: the shared, origin-neutral run first). The others are hooks
/// for the short origin openings that come next (Oriid A): Kesh -> his Dustveil hideout, Sera -> the helper she owes at a
/// Warrenrow debt-shelter, Ren (Loving Family) -> searches for the parents.</summary>
public enum RunOrigin { Neutral, Kesh, Sera, Ren }

/// <summary>v6: one origin's goal - the exit marker + label, plus side-route markers (marker -> route name) read by the goal check.</summary>
public sealed record OriginGoal(string marker, string label, (string marker, string route)[] RouteMarkers = null);

/// <summary>
/// v5.4 "Festival run" - the shared, origin-neutral powerless-child Prologue over the Lumen Ring plaza (Framer's plaza v2).
/// Lives on the plaza's "Prologue" node (gen_plaza.py: HideSpots/*, PathHideSpots/*, Patrols/Loop*/P**, Groups/Group*/P**,
/// Paths/Main/M**, Routes/Ren|Kesh/R**, Festival/Crowd/C**).
///   Cutscene - F8: graybox opening (~24 s, Oriid's beats): the child hiding in the city centre, Cassius Thorne strikes down three
///              King's Guards and is overheard (cut off), the King's Guard commander arrives and the rite fails, Wade and Sterling duel to a draw,
///              then Thralls pour from the Cascade breach and the crowd scatters. E skips.
///   Flee     - escape to the Citadel Spine stair gap (Goal_FestivalExit) along the main path, past Thrall groups escorted
///              by cult handlers. Checkpoints save the restart point (hits carry over).
///   Hits     - 3. A Thrall lunge = 1 hit (1.5 s invulnerable, knockback, stagger) and can stun (40 %, always when
///              sprinting); only a stunned child can be grabbed. Grabbed at FULL health (hits before the stunning lunge)
///              = a skill check (press F in the zone): success breaks free, costs a hit and stuns the Thrall 3 s; a miss,
///              or a grab after any damage = fatal (Captured hook -> game over). No limit on how often.
///   GameOver - 3rd hit / fatal grab / health 0: GAME OVER card, restart at the last checkpoint, hits restored.
///   Complete - success card at the exit (the only win: survive and reach safety at the Citadel Spine stair gap; not awakening). F8 stops / restarts.
/// </summary>
public partial class PrologueDirector : Node3D
{
    public static PrologueDirector Instance { get; private set; }
    /// <summary>Set before loading the plaza so the Prologue starts as soon as it is ready (F8 from the yard).</summary>
    public static bool PendingStart;
    public StuckHints Hints { get; private set; }

    public bool Active { get; private set; }
    /// <summary>Tests open BeginFestival on a throwaway director. Skip the plaza boot so lights and steer circles stay as they were.</summary>
    public bool DebugFestivalOnly;
    public RunPhase Phase { get; private set; } = RunPhase.Off;
    public bool Failing => _failT > 0f;
    public bool Completed => Phase == RunPhase.Complete;
    public int Fails { get; private set; }          // game overs
    public int Restarts { get; private set; }
    public int CheckpointsReached { get; private set; }
    public string LastCheckpoint { get; private set; } = "Checkpoint_PlazaStart";
    public string LastFailReason { get; private set; } = "";
    public string RouteDone { get; private set; } = "";
    public readonly List<EnemyAI> Thralls = new();
    public readonly Dictionary<string, List<Vector3>> Loops = new();
    public readonly Dictionary<string, List<Vector3>> Routes = new();
    public readonly Dictionary<string, Vector3> Checkpoints = new();
    public readonly Dictionary<string, Vector3> Goals = new();
    public readonly List<Vector3> CrowdSpots = new();
    public PlayerController Child { get; private set; }

    // ---- hits (Oriid H) + grab / escape (Oriid's grab ruling)
    public int HitsLeft { get; private set; } = StealthTuning.ChildMaxHits;
    public int HitsTaken { get; private set; }
    public int HitsIgnored { get; private set; }
    public int HulkKills { get; private set; }       // v5.4: instant game overs from a Hulk hit     // landed during invulnerability
    public float InvulnT { get; private set; }
    public bool Invulnerable => InvulnT > 0f;
    public int Stuns { get; private set; }
    public int Grabs { get; private set; }
    public int Escapes { get; private set; }
    public int SkillChecks { get; private set; }
    /// <summary>What started the current / last grab: Grab (a stunned kid) or BiteHold (Pack Hunter, no stun needed).</summary>
    public ThrallAttack GrabSource { get; private set; } = ThrallAttack.Grab;
    public float LastKnockback { get; private set; }
    public int SkillMisses { get; private set; }
    public EnemyAI GrabbedBy { get; private set; }
    public bool Grabbed => GrabbedBy != null;
    /// <summary>Hits the child had before the lunge that stunned it = "full health" for the escape rule (v5.3 reading, kept).</summary>
    public int StunFromHits { get; private set; }

    // ---- v5.4 skill check (Dead by Daylight style)
    public bool SkillActive => Grabbed;
    public float SkillT { get; private set; }
    public float SkillZoneStart { get; private set; }
    /// <summary>Needle angle in degrees clockwise from 12 o'clock (0 during the ready time).</summary>
    public float NeedleDeg => Mathf.Max(0f, SkillT - GrabRules.SkillReady) * GrabRules.SkillNeedleDegPerSec;
    public bool NeedleInZone => NeedleDeg >= SkillZoneStart && NeedleDeg <= SkillZoneStart + GrabRules.SkillZoneDeg;

    // ---- v5.4 capture hook (future story branch - NOT built)
    /// <summary>What a fatal grab leads to. Hook for the future alternate Prologue ending where the kid is taken as a cult
    /// slave: set this to TakenAsCultSlave and handle Captured once that branch exists. Today every outcome still routes to
    /// GameOver (back to the last checkpoint).</summary>
    public static CaptureOutcome FatalGrabOutcome = CaptureOutcome.GameOver;
    /// <summary>Fired on every fatal grab (grabbed after damage, or a missed skill check), before the game over.</summary>
    public event Action<EnemyAI, CaptureOutcome> Captured;
    public int Captures { get; private set; }
    public CaptureOutcome LastCapture { get; private set; }

    // ---- v5.4 main path danger: Thrall groups escorted by cult handlers
    public RunPath Path { get; private set; } = RunPath.Main;
    /// <summary>Thrall groups per path: group node under Prologue/Groups -> (member defs, handlers). The first Warden (or
    /// else the first Pack Hunter) leads; Pack Hunters trail it. Alternate paths add rows later.</summary>
    public static readonly Dictionary<RunPath, (string group, string[] members, int handlers)[]> PathGroups = new()
    {
        [RunPath.Main] = new[]
        {
            ("GroupStalls",   new[] { "thrall_warden", "thrall_pack", "thrall_pack" }, 1),   // Warden on a short beat, its 2-hunter escort
            ("GroupFountain", new[] { "thrall_warden", "thrall_hulk", "thrall_pack", "thrall_pack" }, 1),   // Warden + its chained Hulk + 2 hunters before CP1
            ("GroupMarket",   new[] { "thrall_pack", "thrall_pack", "thrall_pack" }, 1),     // a roaming pack of 3 before CP2
            ("GroupStair",    new[] { "thrall_warden", "thrall_hulk" }, 1),                  // Warden posted at the stair + its chained Hulk
        },
    };
    /// <summary>Tests: false = only the 4 hub Thralls (the v5.2 / v5.3 suites test the hub in isolation).</summary>
    public static bool SpawnPathGroups = true;
    public readonly Dictionary<string, List<Vector3>> GroupLoops = new();
    public readonly Dictionary<string, List<Vector3>> Paths = new();
    public readonly List<EnemyAI> Handlers = new();
    public IEnumerable<EnemyAI> AllEnemies => Thralls.Concat(Handlers);
    public int HandlerAlerts { get; private set; }

    // ---- Cult leaders (locked canon): six priests. Slot 0 is the head priest. The other five stay unnamed
    // (no invented names). Wade Merrick leads the Cult's forces and holds no priest rank, so he is not a slot.
    // CultLeaderIntroduced fires when the cutscene shows a priest who is actually in these slots.
    /// <summary>One of the six Cult leaders. Every leader is a priest. Unnamed slots keep an empty name.</summary>
    public readonly record struct CultPriestSlot(string Id, string Name, string Title, bool IsHeadPriest);
    public static readonly CultPriestSlot[] CultLeaderSlots =
    {
        new("cassius_thorne", "Cassius Thorne", "Archon of the Unknown, the head priest", true),
        new("cult_priest_2", "", "", false),
        new("cult_priest_3", "", "", false),
        new("cult_priest_4", "", "", false),
        new("cult_priest_5", "", "", false),
        new("cult_priest_6", "", "", false),
    };
    /// <summary>Names and titles for <see cref="CultLeaderSlots"/>. Wade Merrick is not an entry.</summary>
    public static IReadOnlyDictionary<string, (string name, string title)> CultLeaders { get; } =
        CultLeaderSlots.ToDictionary(s => s.Id, s => (s.Name, s.Title));
    /// <summary>Leads the Cult's forces. Not a priest and not one of <see cref="CultLeaderSlots"/>.</summary>
    public const string CultForcesLead = "wade_merrick";
    public event Action<PrologueDirector, string> CultLeaderIntroduced;
    public readonly List<string> CultLeadersIntroduced = new();
    // King's Guard commander (Oriid): Commander Aldric Rowland Sterling, a royal cousin of the First King's bloodline.
    public const string CommanderId = "kings_guard_commander";
    public static string CommanderName = "Commander Aldric Rowland Sterling";
    public const string CommanderTitle = "King's Guard Commander, royal cousin of the First King's bloodline";
    public static string CommanderCaption => string.IsNullOrEmpty(CommanderName) ? "King's Guard Commander" : CommanderName;
    // Act I (comment only, not built): opens after a time skip with the First King's temple visit.
    // Lore note (comment only, not built): any youth can approach the First King's tomb, but only some awaken; a kid who
    // does not awaken can show up later as a scholar.

    // ---- v5.4 cutscene
    public float CutsceneT { get; private set; }
    public const float CutsceneLength = 32f;
    public string Caption { get; private set; } = "";
    public int Shot { get; private set; } = -1;
    public bool ThrallsEmerged { get; private set; }
    public int CutscenesPlayed { get; private set; }
    public int CutscenesSkipped { get; private set; }
    public Camera3D CutCam { get; private set; }
    Camera3D _prevCam;
    /// <summary>v5.4 opening beats (Oriid): 1 the child hiding in the city centre, 2 Cassius Thorne kills three King's Guards,
    /// 3 the child overhears part of Cassius Thorne's goal (releasing the Celestial), 4 the King's Guard commander arrives and
    /// the attempt fails, 5 city-centre chaos: Thralls pour from the Cascade breach -> the flee to the Citadel.
    /// Then (Oriid, final): Merrick fights Sterling briefly to a draw as equals, Thorne (behind schedule) calls the retreat,
    /// they warn Sterling the end is near, and Thorne + Merrick teleport out - then the breach chaos and the run.</summary>
    public enum CutsceneBeat { ChildHiding, CassiusKillsGuards, ThorneOverheard, CommanderArrives, MerrickDuelsSterling, ThorneCallsRetreat, WarningToSterling, CultTeleportsOut, BreachChaos }
    public CutsceneBeat Beat { get; private set; }
    public readonly List<CutsceneBeat> BeatLog = new();
    public const float BurstTime = 25.0f;   // Thralls rise out of the breach
    public const string RetreatLine = "CASSIUS THORNE: \"We're behind schedule. Merrick - fall back!\"";
    public static string WarningLine => $"THORNE: \"Enjoy your king's peace while it lasts, {CommanderShort}. The end is near.\"";
    static string CommanderShort => string.IsNullOrEmpty(CommanderName) ? "Commander" : CommanderName.Split(' ')[^1];
    public int DuelStrikesMerrick { get; private set; }
    public int DuelStrikesSterling { get; private set; }
    public int TeleportFlashes { get; private set; }
    public bool CultVanished { get; private set; }
    public const string ThorneLine = "CASSIUS THORNE: \"...and when the seal breaks, the Celestial will--\"";
    /// <summary>Wade's own caption. The words stay. It is not the caption on the guard killings.</summary>
    public const string WadeCaption = "WADE MERRICK - Polemarch. He leads the Cult's forces.";
    /// <summary>The stage in the city centre (open floor north of the dais) where the killing happens.</summary>
    public static readonly Vector3 Stage = new(0f, 0f, -24f);
    public readonly Dictionary<string, Node3D> Actors = new();
    public int GuardsFallen { get; private set; }
    Node3D _actorRoot;
    static readonly Vector3 S = Stage;
    /// <summary>Shots: (start s, beat, from pos, to pos, from look, to look, caption).</summary>
    static readonly (float t, CutsceneBeat beat, Vector3 p0, Vector3 p1, Vector3 l0, Vector3 l1, string caption)[] Shots =
    {
        (0f,    CutsceneBeat.ChildHiding,        S + new Vector3(-1.9f, 1.15f, 9.4f), S + new Vector3(-1.7f, 1.05f, 8.7f), S + new Vector3(0, 1.0f, -1f), S + new Vector3(0.3f, 1.0f, -1.5f), "The Equinox Festival, the city centre. You hide behind the crates."),
        (3.5f,  CutsceneBeat.CassiusKillsGuards, S + new Vector3(8f, 2.6f, 3f), S + new Vector3(6f, 2.0f, 0.5f), S + new Vector3(0, 1f, -1.5f), S + new Vector3(-0.5f, 1f, -1.5f), "CASSIUS THORNE - Archon."),
        (9f,    CutsceneBeat.ThorneOverheard,    S + new Vector3(-1.8f, 1.1f, 8.6f), S + new Vector3(-1.5f, 1.05f, 7.9f), S + new Vector3(0, 1.4f, -3.5f), S + new Vector3(0, 1.4f, -3.5f), ThorneLine),
        (13.5f, CutsceneBeat.CommanderArrives,   S + new Vector3(-4f, 3.2f, 9f), S + new Vector3(-7f, 2.8f, 5f), S + new Vector3(-2f, 1f, -1f), S + new Vector3(-1f, 1f, -2f), "COMMANDER ALDRIC ROWLAND STERLING: \"Stand down!\" - the rite fails."),
        (15.5f, CutsceneBeat.MerrickDuelsSterling, S + new Vector3(-1.9f, 1.8f, 5.5f), S + new Vector3(1.2f, 1.7f, 5.0f), S + new Vector3(-1.7f, 1.1f, -0.2f), S + new Vector3(-1.7f, 1.1f, -0.2f), "Merrick meets Sterling - blade for blade, equals."),
        (19.5f, CutsceneBeat.ThorneCallsRetreat, S + new Vector3(4f, 2.2f, 1f), S + new Vector3(3f, 2.0f, -1f), S + new Vector3(0.8f, 1.3f, -6.5f), S + new Vector3(0.8f, 1.3f, -6.8f), RetreatLine),
        (21.5f, CutsceneBeat.WarningToSterling,  S + new Vector3(-4.6f, 2.1f, 2.4f), S + new Vector3(-4.1f, 2.0f, 1.8f), S + new Vector3(0.9f, 1.3f, -7f), S + new Vector3(0.9f, 1.3f, -7f), "(warning)"),
        (23.5f, CutsceneBeat.CultTeleportsOut,   S + new Vector3(-2f, 3f, 4f), S + new Vector3(-2f, 3.4f, 5f), S + new Vector3(0.9f, 1f, -7f), S + new Vector3(0.9f, 1f, -7f), "A flash - Thorne and Merrick are gone."),
        (24.5f, CutsceneBeat.BreachChaos,        new(20, 7, 18), new(15, 4.5f, 9), new(8.5f, 1, 1.5f), new(8.5f, 1.2f, 1.5f), "The Cascade breach tears open."),
        (27.5f, CutsceneBeat.BreachChaos,        new(26, 9, -10), new(-6, 10, -20), new(10, 0.5f, 8), new(4, 0.5f, 10), "Thralls of the Unknown pour into the city centre."),
        (29.7f, CutsceneBeat.BreachChaos,        new(-12, 8, 30), new(-4.5f, 2.4f, 36.5f), new(-2, 0.5f, 40), new(0, 0.9f, 41.5f), "Run. Get to the Citadel stair."),
    };

    // ---- goal + origin hooks
    public RunOrigin Origin { get; private set; } = RunOrigin.Neutral;
    public string GoalName { get; private set; } = "Goal_FestivalExit";
    public string GoalLabel { get; private set; } = "the festival exit";
    public Vector3 GoalPos { get; private set; }
    public float RunTime { get; private set; }
    /// <summary>v6: the route name for a side-goal marker, from the current origin's OriginGoals entry (null = not a route).</summary>
    public string RouteFor(string marker) { var g = OriginGoals.TryGetValue(Origin, out var o) ? o : OriginGoals[RunOrigin.Neutral]; foreach (var (m, r) in g.RouteMarkers ?? System.Array.Empty<(string, string)>()) if (m == marker) return r; return null; }
    /// <summary>Per-origin goal (marker, label). Only Neutral is filled; the origin openings add theirs (Oriid A).</summary>
    public static readonly Dictionary<RunOrigin, OriginGoal> OriginGoals = new()
    {
        // v6: the side-route markers live in the table (no hard-coded names in the goal check); the cult path adds its
        // own ending marker here later (e.g. ("Goal_Cult_Meeting", "Cult")).
        [RunOrigin.Neutral] = new("Goal_FestivalExit", "the festival exit", new[] { ("Goal_Ren_CitadelSpine", "Ren"), ("Goal_Kesh_Dustveil", "Kesh") }),
        // [RunOrigin.Kesh] = ("Goal_Kesh_Dustveil", "your Dustveil hideout"),          // later: Kesh's opening
        // [RunOrigin.Sera] = ("Goal_Sera_Warrenrow", "the Warrenrow debt-shelter"),    // later: Sera's opening
        // (Oriid K: no Shadow Needle here - Sera receives it at the start of her Act I, seeded by Act I, not the Prologue)
        // [RunOrigin.Ren]  = ("Goal_Ren_...", "find your parents"),                     // later: Ren's opening
    };
    public event Action<PrologueDirector> RunStarted, FleeStarted, CheckpointSaved, GameOverShown, RunCompleted;

    // ---- text card (graybox story beats)
    public string CardTitle { get; private set; } = "";
    public string CardBody { get; private set; } = "";
    public float CardT { get; private set; }
    public bool CardVisible => CardT > 0f && CardTitle != "";

    float _failT = -1f, _graceT, _phaseT;
    public bool InGrace => _graceT > 0f;
    Node3D _thrallRoot, _crowdRoot;
    readonly List<(MeshInstance3D m, Vector3 run)> _crowd = new();
    HideSpot _lastHide;
    readonly RandomNumberGenerator _rng = new() { Seed = 5303 };
    Vector3 _breach = new(8.5f, 0f, 1.5f);

    public override void _EnterTree() { Instance = this; V55Hook(true); V56Hook(true); }
    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
        if (!DebugFestivalOnly) EnemyAI.SteerCircles.Clear();
        V55Hook(false); V56Hook(false);
    }

    public override void _Ready()
    {
        if (DebugFestivalOnly) return;
        foreach (var loop in GetNodeOrNull("Patrols")?.GetChildren().OfType<Node3D>() ?? Enumerable.Empty<Node3D>())
            Loops[loop.Name] = loop.GetChildren().OfType<Node3D>().Select(m => m.GlobalPosition).ToList();
        foreach (var r in GetNodeOrNull("Routes")?.GetChildren().OfType<Node3D>() ?? Enumerable.Empty<Node3D>())
            Routes[r.Name] = r.GetChildren().OfType<Node3D>().Select(m => m.GlobalPosition).ToList();
        foreach (var g in GetNodeOrNull("Groups")?.GetChildren().OfType<Node3D>() ?? Enumerable.Empty<Node3D>())
            GroupLoops[g.Name] = g.GetChildren().OfType<Node3D>().Select(m => m.GlobalPosition).ToList();
        foreach (var pth in GetNodeOrNull("Paths")?.GetChildren().OfType<Node3D>() ?? Enumerable.Empty<Node3D>())
            Paths[pth.Name] = pth.GetChildren().OfType<Node3D>().Select(m => m.GlobalPosition).ToList();
        foreach (var c in GetNodeOrNull("Festival/Crowd")?.GetChildren().OfType<Node3D>() ?? Enumerable.Empty<Node3D>())
            CrowdSpots.Add(c.GlobalPosition);
        var markers = GetParent().GetNodeOrNull("Markers");
        if (markers != null)
            foreach (var m in markers.GetChildren().OfType<Node3D>())
            {
                string n = m.Name;
                if (n == "Checkpoint_PlazaStart" || n.StartsWith("Checkpoint_Prologue")) Checkpoints[n] = m.GlobalPosition;
                if (n.StartsWith("Goal_")) Goals[n] = m.GlobalPosition;
                if (n == "Cascade1Breach") _breach = m.GlobalPosition;
            }
        // v5.3 Thrall steering circles from the plaza geometry (round obstacles + small posts / props)
        var circles = new List<(Vector3, float)>();
        var level = GetParent().GetNodeOrNull("Level");
        if (level != null)
            foreach (var n in level.GetChildren())
            {
                if (n is CsgCylinder3D cy && cy.UseCollision && cy.Radius >= 0.5f && cy.Radius < 20f && cy.GlobalPosition.Y + cy.Height * 0.5f > 0.3f)
                    circles.Add((cy.GlobalPosition, cy.Radius));
                else if (n is CsgBox3D bx && bx.UseCollision && bx.Size.X < 2f && bx.Size.Z < 2f && bx.Size.Y > 2f)
                    circles.Add((bx.GlobalPosition, new Vector2(bx.Size.X, bx.Size.Z).Length() * 0.5f));
            }
        foreach (var n in GetParent().GetNodeOrNull("Props")?.GetChildren().OfType<Node3D>() ?? Enumerable.Empty<Node3D>())
            if (n.Name.ToString().Contains("Conduit") && n.GlobalPosition.Y < 0.5f) circles.Add((n.GlobalPosition, 0.9f));
        EnemyAI.SetSteerCircles(circles);
        _thrallRoot = new Node3D { Name = "Thralls" };
        AddChild(_thrallRoot);
        V56Ready();
        Hints = new StuckHints { Director = this };
        AddChild(Hints);
        if (PendingStart) { PendingStart = false; CallDeferred(MethodName.StartDeferred); }
        else if (Remiris.Story.Campaign.PendingChapter != null) { CallDeferred(MethodName.StartCampaign); }
        else if (Remiris.Story.LockdownDay1.Pending) { Remiris.Story.LockdownDay1.Pending = false; CallDeferred(MethodName.StartLockdown); }
    }

    void StartCampaign()
    {
        var ch = Remiris.Story.Campaign.PendingChapter; Remiris.Story.Campaign.PendingChapter = null;
        var kid = FindChild(); if (kid != null && ch != null) Remiris.Story.Campaign.Begin(GetParent(), kid, ch);
    }

    void StartLockdown() { var kid = FindChild(); if (kid != null) Remiris.Story.LockdownDay1.Begin(GetParent(), kid); }

    void StartDeferred()
    {
        if (PublicSpareBeat.JumpIn)
        {
            PublicSpareBeat.JumpIn = false;
            StartSpareJump(PublicSpareBeat.JumpCrowdWanted());
            return;
        }
        bool f = PendingFestival; PendingFestival = true; Start(festival: f);
    }

    /// <summary>The Festival spare debug jump: straight to the flee at the spare spot. <paramref name="crowd"/> spawns the attack crowd like the full flow.</summary>
    public void StartSpareJump(bool crowd)
    {
        SpareJumpCrowd = crowd;
        Start(intro: false);
        SpareJumpCrowd = false;
        PublicSpareBeat.PlaceKid(Child);
    }

    /// <summary>F8 / F2 button: toggle in the plaza, or load the plaza and start there.</summary>
    public static void Request(PlayerController p)
    {
        if (Instance != null && IsInstanceValid(Instance) && Instance.IsInsideTree())
        {
            if (Instance.Active) Instance.Stop(); else Instance.Start(festival: true);
            return;
        }
        PendingStart = true;
        p?.Post("Loading the plaza for the Festival run...");
        SceneSwitcher.Instance?.Load(SceneSwitcher.PlazaPath);
    }

    PlayerController FindChild() => GetTree().GetFirstNodeInGroup("player") as PlayerController
        ?? GetParent().GetNodeOrNull<PlayerController>("Player");

    // ------------------------------------------------------------------ goal hooks
    /// <summary>Hook for the origin openings: point the run at a named Goal_* marker.</summary>
    public bool SetGoal(string marker, string label)
    {
        if (!Goals.TryGetValue(marker, out var p)) return false;
        GoalName = marker; GoalLabel = label; GoalPos = p; return true;
    }
    /// <summary>Hook: an arbitrary goal point (e.g. a parent search spot later).</summary>
    public void SetGoal(Vector3 p, string name, string label) { GoalName = name; GoalLabel = label; GoalPos = p; }

    // ------------------------------------------------------------------ start / stop
    /// <param name="intro">false = skip the cutscene (straight to Flee, Thralls on their loops) - v5.2 behaviour / tests.</param>
    public void Start(bool intro = true, RunOrigin origin = RunOrigin.Neutral, bool festival = false)
    {
        Child = FindChild();
        if (Child == null) return;
        Stop(silent: true);
        StashActIItems();
        StashAdultGear();
        Active = true; Fails = 0; Restarts = 0; CheckpointsReached = 0; RouteDone = ""; LastFailReason = "";
        HitsLeft = StealthTuning.ChildMaxHits; HitsTaken = 0; HitsIgnored = 0; InvulnT = 0f; Stuns = 0; Grabs = 0; Escapes = 0;
        StunFromHits = 0; RunTime = 0f; SkillChecks = 0; SkillMisses = 0; Captures = 0; HandlerAlerts = 0;
        Origin = origin;
        var og = OriginGoals.TryGetValue(origin, out var g) ? g : OriginGoals[RunOrigin.Neutral];
        if (!SetGoal(og.marker, og.label)) SetGoal(OriginGoals[RunOrigin.Neutral].marker, OriginGoals[RunOrigin.Neutral].label);
        LastCheckpoint = "Checkpoint_PlazaStart";
        Child.SetChildMode(true);
        Child.DeathOverride = () => { if (!Active) return false; Fail("hurt"); return true; };
        Child.HitOverride = (dmg, kb, src) => { if (!Active) return false; if (Phase == RunPhase.Flee) ChildHit(src as Node3D, false); return true; };
        foreach (var (name, pts) in Loops)
        {
            if (pts.Count == 0) continue;
            var b = EnemyAI.Spawn(_thrallRoot, "thrall", pts[0], 0f, pts, name);
            b.Target = Child;
            b.OnAttackLanded += OnThrallAttack;
            Thralls.Add(b);
        }
        if (SpawnPathGroups) SpawnGroups(Path);
        PutChildAt(LastCheckpoint);
        V55Start();
        V56Start();
        RunStarted?.Invoke(this);
        if (festival) BeginFestival();
        else if (intro) BeginCutscene();
        else BeginFlee(card: false);
    }

    /// <summary>Spawn the Thrall groups (+ their cult handlers) along a path.</summary>
    void SpawnGroups(RunPath path)
    {
        if (!PathGroups.TryGetValue(path, out var plan)) return;
        foreach (var (group, defs, nHandlers) in plan)
        {
            if (!GroupLoops.TryGetValue(group, out var pts) || pts.Count == 0) continue;
            var members = new List<EnemyAI>();
            for (int i = 0; i < defs.Length; i++)
            {
                int start = i * pts.Count / Math.Max(1, defs.Length);
                var loop = pts;
                if (defs[i] == "thrall_warden" && pts.Count > 4 && Flat(pts[0] - pts[^1]).Length() < 3f)
                    loop = new List<Vector3> { pts[start], pts[(start + pts.Count / 2) % pts.Count] };   // a short beat across its loop
                var b = EnemyAI.Spawn(_thrallRoot, defs[i], loop == pts ? pts[start] : loop[0], 0f, loop, group);
                b.Name = $"{group}_{defs[i].Replace("thrall_", "")}{i}"; b.Group = group; b.LoopStart = loop == pts ? start : 0;
                b.Target = Child; b.OnAttackLanded += OnThrallAttack;
                Thralls.Add(b); members.Add(b);
            }
            // pack: hunters trail the group's Warden if it has one, else the first hunter leads the pack
            var lead = members.FirstOrDefault(m => m.Kind == EnemyAI.ThrallKind.Warden) ?? members.FirstOrDefault(m => m.Kind == EnemyAI.ThrallKind.PackHunter);
            int side = 1;
            foreach (var m in members)
                if (m.Kind == EnemyAI.ThrallKind.PackHunter && m != lead) { m.Lead = lead; m.FollowSide = side; side = -side; }
            // lore: each Hulk is chained to its group's Warden (leash radius, chain line; rampages if the Warden dies)
            var warden = members.FirstOrDefault(m => m.Kind == EnemyAI.ThrallKind.Warden);
            foreach (var m in members)
                if (m.Kind == EnemyAI.ThrallKind.Hulk && warden != null) { m.ChainedTo = warden; m.Lead = warden; m.FollowSide = 0; m.GlobalPosition = warden.GlobalPosition - warden.Forward * StealthTuning.PackFollowGap; }
            if (warden != null)
                foreach (var m in members)
                    if (m.Kind is EnemyAI.ThrallKind.PackHunter or EnemyAI.ThrallKind.Hulk) Morale.Link(m, warden);
            for (int i = 0; i < nHandlers; i++)
            {
                var hl = members.Count > 0 ? members[i % members.Count] : null;
                int start = hl != null && hl.Loop == pts ? (hl.LoopStart - 2 + pts.Count * 4) % pts.Count : 0;
                var h = EnemyAI.Spawn(_thrallRoot, "handler", pts[start], 0f, pts, group);
                h.Name = $"{group}_Handler{i}"; h.Group = group; h.LoopStart = start; h.Lead = hl;
                h.Target = Child; h.OnAlert += OnHandlerAlert;
                Handlers.Add(h);
            }
        }
    }

    /// <summary>A handler spotted the kid: its group's Thralls run at the spot (simple escort behaviour).</summary>
    void OnHandlerAlert(EnemyAI handler, Vector3 at)
    {
        if (!Active || Phase != RunPhase.Flee) return;
        HandlerAlerts++;
        int n = 0;
        foreach (var b in Thralls) if (IsInstanceValid(b) && b.Group == handler.Group && b.AlertTo(at)) n++;
        Child.Post($"A cult handler shouts - {n} Thrall{(n == 1 ? "" : "s")} coming!");
    }

    // ------------------------------------------------------------------ v5.4 cutscene (graybox)
    void BeginCutscene()
    {
        Phase = RunPhase.Cutscene; CutsceneT = 0f; Shot = -1; Caption = ""; ThrallsEmerged = false; CutscenesPlayed++;
        CardT = 0f; BeatLog.Clear(); Beat = CutsceneBeat.ChildHiding; GuardsFallen = 0; CultLeadersIntroduced.Clear();
        DuelStrikesMerrick = 0; DuelStrikesSterling = 0; TeleportFlashes = 0; CultVanished = false;
        foreach (var b in AllEnemies) b.SetDormant(true);
        BuildCrowd();
        BuildActors();
        Child.CutsceneLock = true;
        _prevCam = GetViewport().GetCamera3D();
        CutCam = new Camera3D { Name = "CutsceneCam", Fov = 62f, Far = 400f };
        AddChild(CutCam);
        CutCam.MakeCurrent();
        CutsceneTick(0f);
        Child.Post("Festival run - E skips the cutscene");
    }

    void EndCutscene()
    {
        Child.CutsceneLock = false;
        foreach (var b in Thralls) if (IsInstanceValid(b)) b.ForceAllFours = false;
        if (CutCam != null && IsInstanceValid(CutCam)) { CutCam.ClearCurrent(false); CutCam.QueueFree(); }
        CutCam = null;
        if (_prevCam != null && IsInstanceValid(_prevCam)) _prevCam.MakeCurrent();
        _prevCam = null; Caption = ""; Shot = -1;
        ClearActors();
    }

    static readonly float[] BurstAngles = { -0.7f, 0.9f, 1.6f, 2.1f };

    void CutsceneTick(float d)
    {
        CutsceneT += d;
        int shot = 0;
        for (int i = 0; i < Shots.Length; i++) if (CutsceneT >= Shots[i].t) shot = i;
        Shot = shot; Caption = Shots[shot].caption;
        // Wade's caption is unchanged and still shown, on his duel, not on the killings.
        if (Shots[shot].beat == CutsceneBeat.MerrickDuelsSterling && CutsceneT < Shots[shot].t + 0.8f) Caption = WadeCaption;
        if (BeatLog.Count == 0 || BeatLog[^1] != Shots[shot].beat)
        {
            BeatLog.Add(Shots[shot].beat);
            Remiris.Debugging.SessionLog.Beat(Shots[shot].beat.ToString(), CutsceneT);
        }
        Beat = Shots[shot].beat;
        if (Beat == CutsceneBeat.WarningToSterling) Caption = WarningLine;
        if (Beat == CutsceneBeat.CommanderArrives) Caption = $"{CommanderCaption.ToUpperInvariant()}: \"Stand down!\" - the rite fails.";
        if (Beat == CutsceneBeat.ThorneOverheard)
        {   // overheard, typed out and cut off mid-line
            int n = Mathf.Clamp(Mathf.CeilToInt((CutsceneT - Shots[shot].t - 0.3f) / 2.8f * ThorneLine.Length), 1, ThorneLine.Length);
            Caption = ThorneLine.Substring(0, n);
        }
        ActorsTick(d);
        float end = shot + 1 < Shots.Length ? Shots[shot + 1].t : CutsceneLength;
        float u = Mathf.Clamp((CutsceneT - Shots[shot].t) / (end - Shots[shot].t), 0f, 1f);
        u = u * u * (3f - 2f * u);
        if (CutCam != null)
        {
            var pos = Shots[shot].p0.Lerp(Shots[shot].p1, u);
            var look = Shots[shot].l0.Lerp(Shots[shot].l1, u);
            CutCam.GlobalPosition = pos;
            CutCam.LookAt(look, Vector3.Up);
        }
        // Thralls burst out of the breach (rising from under the floor, then charging out on all fours)
        const float burst = BurstTime;
        if (CutsceneT >= burst)
        {
            int i = 0;
            foreach (var b in Thralls.Where(x => x.Group == "").ToList())
            {
                if (!IsInstanceValid(b)) continue;
                float bt = CutsceneT - burst - i * 0.35f;
                float ang = BurstAngles[i % BurstAngles.Length];   // fan out away from the dais / fountain
                var dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                if (bt < 0f) { i++; continue; }
                if (b.Dormant) { b.SetDormant(false); b.Freeze_(true); b.GravityScale = 0f; b.Blind = true; b.Sense.Reset(); }
                b.ForceAllFours = true;
                float rise = Mathf.Clamp(bt / 0.6f, 0f, 1f);
                var flat = _breach + dir * (1.2f + Mathf.Clamp(bt - 0.6f, 0f, 2.6f) * 5.0f);   // charge ~14 m out, then hold
                b.GlobalPosition = new Vector3(flat.X, Mathf.Lerp(-1.8f, 0.05f, rise), flat.Z);
                b.LinearVelocity = Vector3.Zero;
                b.Rotation = new Vector3(0, Mathf.Atan2(-dir.X, -dir.Z), 0);
                i++;
            }
            ThrallsEmerged = true;
        }
        if (CutsceneT >= burst + 0.3f)
            foreach (var (m, run) in _crowd) if (IsInstanceValid(m)) m.GlobalPosition += run * 6.5f * d;   // the crowd scatters outward
        if (CutsceneT >= CutsceneLength) BeginFlee();
    }

    void BeginFlee(bool card = true)
    {
        bool fromCutscene = Phase == RunPhase.Cutscene;
        if (Phase == RunPhase.Cutscene) EndCutscene();
        Phase = RunPhase.Flee; _phaseT = 0f;
        ClearCrowd();
        foreach (var b in AllEnemies)
            if (IsInstanceValid(b)) { b.SetDormant(false); b.GravityScale = 1f; b.Freeze_(false); b.ForceAllFours = false; b.ResetToLoop(); }
        Grace();
        if (card) Card("RUN. HIDE.", $"Reach {GoalLabel} - the Citadel Spine stair gap. Crouch (C, or double tap RB) to move quietly, and crouch inside a green ring to hide. Stay still when a Thrall checks your spot.\nE picks up rocks - hold the rock hand's trigger to aim, release to throw. You can take {StealthTuning.ChildMaxHits} hits ({StealthTuning.Mode}).", StealthTuning.FleeCard);
        else CardT = 0f;
        V56FleeStart(fromCutscene);
        StoryFlags.SeeFestivalAttack();
        FleeStarted?.Invoke(this);
        Child.Post($"FESTIVAL RUN: no powers. Hide (crouch in green rings) and reach {GoalLabel}. F8 to stop.");
        PublicSpareBeat.Ensure(this);
    }

    /// <summary>E during the cutscene (or tests): straight to the flee.</summary>
    public void SkipIntro()
    {
        if (Phase == RunPhase.Cutscene) { CutscenesSkipped++; BeginFlee(); }
    }

    public void Stop(bool silent = false)
    {
        RestoreAdultGear();
        RestoreActIItems();
        ReleaseGrab();
        if (Phase == RunPhase.Cutscene) EndCutscene();
        V56Stop();
        foreach (var b in AllEnemies) if (IsInstanceValid(b)) b.QueueFree();
        Thralls.Clear(); Handlers.Clear();
        ClearCrowd();
        if (Active) V55Stop();
        _failT = -1f; CardT = 0f;
        if (Active && Child != null && IsInstanceValid(Child))
        {
            Child.SetChildMode(false);
            Child.DeathOverride = null; Child.HitOverride = null; Child.BlinkT = 0f; Child.ClearStun(); Child.CutsceneLock = false;
            if (!silent) Child.Post("Festival run stopped");
        }
        Active = false; Phase = RunPhase.Off;
    }

    // ---- Oriid K: the Shadow Needle is Sera's, given at the start of HER Act I - never in the Festival / Prologue. If the
    // dev sandbox test kit put one on the kid, it is taken out for the run and handed back when the run stops.
    readonly List<Remiris.Items.ItemInstance> _actIStash = new();
    public int ActIItemsStashed => _actIStash.Count;
    void StashActIItems()
    {
        var inv = Child?.Inventory; if (inv == null) return;
        foreach (var slot in new[] { Remiris.Inventory.EquipSlot.LeftHand, Remiris.Inventory.EquipSlot.RightHand })
            if (inv.Equipped(slot)?.Def.Id == Remiris.Items.ItemDatabase.ShadowNeedle) inv.Unequip(slot);
        foreach (var pl in inv.Items.Where(x => x.Item.Def.Id == Remiris.Items.ItemDatabase.ShadowNeedle).ToList())
            if (inv.Remove(pl.Item)) _actIStash.Add(pl.Item);
    }
    void RestoreActIItems()
    {
        var inv = Child?.Inventory;
        bool has = inv != null && (inv.CountOf(Remiris.Items.ItemDatabase.ShadowNeedle) > 0 || inv.LeftHand?.Def.Id == Remiris.Items.ItemDatabase.ShadowNeedle || inv.RightHand?.Def.Id == Remiris.Items.ItemDatabase.ShadowNeedle);
        if (inv != null && !has) foreach (var it in _actIStash) inv.TryAdd(it);   // (not if the kit was reloaded meanwhile)
        _actIStash.Clear();
    }

    // ---- v5.5: the kid carries none of the adult test gear (Street Cleaver, magazines, foci, consumables) in the Festival
    // run - only what it finds there (rocks, the King's Guard blade). Everything is set aside on Start, given back on Stop.
    readonly List<(Remiris.Items.ItemInstance item, Vector2I? pos, Remiris.Inventory.EquipSlot? slot)> _adultStash = new();
    public int AdultGearStashed => _adultStash.Count;
    void StashAdultGear()
    {
        var inv = Child?.Inventory; if (inv == null || _adultStash.Count > 0) return;
        foreach (var pl in inv.Items) _adultStash.Add((pl.Item, pl.Pos, null));
        if (inv.LeftHand != null) _adultStash.Add((inv.LeftHand, null, Remiris.Inventory.EquipSlot.LeftHand));
        if (inv.RightHand != null && inv.RightHand != inv.LeftHand) _adultStash.Add((inv.RightHand, null, Remiris.Inventory.EquipSlot.RightHand));
        if (inv.EquippedMagazine != null) _adultStash.Add((inv.EquippedMagazine, null, Remiris.Inventory.EquipSlot.Magazine));
        inv.Clear();
    }
    // Duke call, PROTOTYPE [GUESS]: Stop puts back the pack Start set aside. It does not load the debug kit.
    void RestoreAdultGear()
    {
        var inv = Child?.Inventory;
        if (inv == null || _adultStash.Count == 0) { _adultStash.Clear(); return; }
        inv.Clear();   // the run's rocks / blade go back to the festival
        foreach (var (it, pos, slot) in _adultStash)
        {
            if (slot != null) inv.ForceEquip(it, slot);
            else if (!inv.TryAdd(it, pos)) inv.TryAdd(it);
        }
        _adultStash.Clear();
    }

    void Card(string title, string body, float seconds) { CardTitle = title; CardBody = body; CardT = seconds; }

    // ------------------------------------------------------------------ hits, stun, grab, escape
    void OnThrallAttack(EnemyAI by, ThrallAttack kind)
    {
        if (!Active || Phase != RunPhase.Flee || Failing) return;
        if (by != null && by.Kind == EnemyAI.ThrallKind.Hulk) { ChildHit(by, true); return; }   // any Hulk hit = instant game over (even a grab)
        if (Grabbed)
        {   // v5.4: while one Thrall holds the kid (e.g. a Pack Hunter bite), the others' attacks still land as hits
            if (by != GrabbedBy) ChildHit(by, false);
            return;
        }
        if (kind == ThrallAttack.Grab && Child.Stunned) { OnGrab(by, false); return; }
        if (kind == ThrallAttack.BiteHold) { OnGrab(by, true); return; }   // v5.5: a bite-hold can't be blocked
        if (TryBlock(by)) return;   // v5.5 short blade: block / parry a lunge (never a Hulk - handled above)
        ChildHit(by, true);
    }

    /// <summary>Tests: route an attack as if the Thrall's strike had connected.</summary>
    public void DebugAttack(EnemyAI by, ThrallAttack kind) => OnThrallAttack(by, kind);

    public int HulkBlockedByInvuln { get; private set; }
    /// <summary>A lunge (or any enemy hit) connects: 1 hit, knockback, stagger, invulnerability; a lunge can stun.</summary>
    public bool ChildHit(Node3D from, bool lunge)
    {
        if (!Active || Phase != RunPhase.Flee || Failing) return false;
        if (from is EnemyAI hulkI && hulkI.Kind == EnemyAI.ThrallKind.Hulk && InvulnT > 0f)
        {   // v5.5 (Oriid): the post-hit invulnerability window DOES block a Hulk strike
            HitsIgnored++; HulkBlockedByInvuln++; return false;
        }
        if (from is EnemyAI hulk && hulk.Kind == EnemyAI.ThrallKind.Hulk)
        {   // v5.4 (Oriid): outside the invulnerability window any Hulk hit on the child is an instant game over, no matter
            // how many hits are left (so a Hulk hit after the window closes is deadly)
            HulkKills++; HitsTaken++;
            var awayH = Child.GlobalPosition - hulk.GlobalPosition; awayH.Y = 0f; awayH = awayH.LengthSquared() > 1e-4f ? awayH.Normalized() : Vector3.Back;
            Child.Stagger(StealthTuning.HitStagger, awayH * hulk.Def.AttackKnockback + Vector3.Up * 3f);
            LastKnockback = hulk.Def.AttackKnockback;
            GameOver($"crushed by the Hulk ({hulk.Name})");
            return true;
        }
        if (InvulnT > 0f) { HitsIgnored++; return false; }
        if (from != null && from == TutorialThrall && Tutorial != BladeTutorialStep.Done && HitsLeft <= 1)
        {   // v5.5 tutorial safety: the lone tutorial Warden can't take the last hit while it is teaching
            InvulnT = StealthTuning.HitInvulnerable; Child.BlinkT = InvulnT; Child.Stagger(StealthTuning.HitStagger, Vector3.Zero); return true;
        }
        bool sprinting = Child.Movement.IsSprinting;
        int before = HitsLeft;
        HitsLeft--; HitsTaken++;
        InvulnT = StealthTuning.HitInvulnerable; Child.BlinkT = InvulnT;
        bool stun = HitsLeft > 0 && lunge && (GrabRules.ForceStun ?? (GrabRules.StunWhenSprinting && sprinting || _rng.Randf() < GrabRules.LungeStunChance));
        var away = from != null ? Child.GlobalPosition - from.GlobalPosition : Child.GlobalBasis.Z;
        away.Y = 0f; away = away.LengthSquared() > 1e-4f ? away.Normalized() : Vector3.Back;
        float kb = stun ? GrabRules.StunKnockbackScale : 1f;   // a stunned child drops close by (inside grab reach)
        // v5.4: knockback by Thrall type (def AttackKnockback: Basic / Warden 6.5, Pack Hunter 4 light, Hulk 11 heavy)
        float kbBase = from is EnemyAI ea && ea.Def.IsThrall && ea.Def.AttackKnockback > 0f ? ea.Def.AttackKnockback : StealthTuning.HitKnockback;
        float up = StealthTuning.HitKnockUp * (kbBase / StealthTuning.HitKnockback);
        LastKnockback = kbBase * kb;
        Child.Stagger(StealthTuning.HitStagger, away * kbBase * kb + Vector3.Up * up * kb);
        Remiris.Audio.AudioHooks.Play("child_hit");
        if (HitsLeft <= 0) { GameOver($"hit {StealthTuning.ChildMaxHits}/{StealthTuning.ChildMaxHits}" + (from != null ? $" by {from.Name}" : "")); return true; }
        if (stun)
        {
            Child.Stun(GrabRules.ChildStunTime); Stuns++; StunFromHits = before;
            Child.Post($"Hit! STUNNED - {HitsLeft} hit{(HitsLeft == 1 ? "" : "s")} left. Thralls can grab you now!");
        }
        else Child.Post($"Hit! {HitsLeft} hit{(HitsLeft == 1 ? "" : "s")} left");
        return true;
    }

    void OnGrab(EnemyAI by, bool bite)
    {
        Grabs++;
        GrabSource = bite ? ThrallAttack.BiteHold : ThrallAttack.Grab;
        if (bite) StunFromHits = HitsLeft;   // a bite-hold comes without a stunning lunge: health is judged as it is now
        bool full = StunFromHits >= StealthTuning.ChildMaxHits;   // full health = the hits before the stunning lunge
        if (full)
        {   // the only gate is full health - no limit on how often
            GrabbedBy = by; by.Holding = true; Child.Grabbed = true;
            SkillT = 0f; SkillChecks++; SkillAttempt = 1;
            SkillArmed = !SkillKeyHeld;   // v5.6: a key already held when the grab starts does nothing until released
            SkillZoneStart = GrabRules.ForceZoneStart ?? _rng.RandfRange(GrabRules.SkillZoneMinStart, GrabRules.SkillZoneMaxStart);
            CardT = 0f;   // the HUD skill-check ring replaces the card
            Child.Post("Grabbed! Press F when the needle hits the white zone");
            Remiris.Audio.AudioHooks.Play("skill_warning");   // v5.5 warning tick as the check opens
            return;
        }
        FatalGrab(by, $"{(bite ? "bitten and held" : "grabbed")} by {by.Name} at {HitsLeft} hit{(HitsLeft == 1 ? "" : "s")}");
    }

    /// <summary>A grab the kid can't get out of. Fires the Captured hook (future cult-slave branch), then game over.</summary>
    void FatalGrab(EnemyAI by, string reason)
    {
        Captures++;
        Child.Corrupt(StealthTuning.CorruptedTime);
        LastCapture = FatalGrabOutcome;
        Captured?.Invoke(by, LastCapture);
        switch (LastCapture)
        {
            // case CaptureOutcome.TakenAsCultSlave:
            //     FUTURE story branch (not built): the alternate Prologue ending where the kid is taken as a cult slave.
            //     Until it exists it falls through to the game over below.
            default:
                GameOver(reason);
                break;
        }
    }

    /// <summary>Embodiment key (F / pad) during the skill check, or called by tests.</summary>
    public void SkillPress()
    {
        if (!Grabbed || SkillT < GrabRules.SkillReady) return;   // the needle hasn't started - ignored
        if (NeedleInZone) BreakFree();
        else SkillMiss("missed the skill check");
    }

    // ---- v5.6 (Oriid): LB is shared by the stealth hold and the grab check, so the check is EDGE-triggered: if LB / F is
    // already held when a check opens it does nothing until it is released and pressed again; only a fresh press inside
    // the window counts. Holding LB through a grab never passes or fails the check by itself.
    public bool SkillArmed { get; private set; } = true;
    public int SkillHeldIgnored { get; private set; }
    // v5.7: the check key is LB / Left Ctrl (context) or F / D-pad right (Embodied's button - the kid has no Embodied)
    static bool SkillKeyHeld => Input.IsActionPressed(InputActions.Embodied) || Input.IsActionPressed(InputActions.Stealth);
    void SkillInputTick()
    {
        bool held = SkillKeyHeld;
        if (!SkillArmed) { if (!held) SkillArmed = true; else SkillHeldIgnored++; return; }
        if (Input.IsActionJustPressed(InputActions.Embodied) || Input.IsActionJustPressed(InputActions.Stealth)) SkillPress();
    }

    /// <summary>1 = the first check of this grab, 2 = the second chance.</summary>
    public int SkillAttempt { get; private set; }
    public int SecondChecks { get; private set; }
    public int FreeEscapes { get; private set; }
    void SkillMiss(string why)
    {
        SkillMisses++;
        Remiris.Audio.AudioHooks.Play("skill_miss");
        var by = GrabbedBy;
        if (GrabRules.SecondChance && SkillAttempt < GrabRules.MaxSkillChecksPerGrab)
        {   // Oriid: first miss = 1 hit, then a second check
            HitsLeft--; HitsTaken++;
            if (HitsLeft <= 0) { FatalGrab(by, $"{why} - the miss cost the last hit - {by?.Name} held on"); return; }
            SkillAttempt++; SecondChecks++;
            SkillT = 0f;
            SkillArmed = !SkillKeyHeld;
            SkillZoneStart = GrabRules.ForceZoneStart ?? _rng.RandfRange(GrabRules.SkillZoneMinStart, GrabRules.SkillZoneMaxStart);
            Child.BlinkT = 0.4f;
            Child.Post($"Missed! -1 hit ({HitsLeft} left). LAST CHANCE - press F in the zone");
            Remiris.Audio.AudioHooks.Play("skill_warning");
            return;
        }
        FatalGrab(by, $"{why} - {by?.Name} held on");
    }

    void BreakFree()
    {
        var by = GrabbedBy;
        ReleaseGrab();
        Escapes++;
        Remiris.Audio.AudioHooks.Play("skill_hit");
        Child.Corrupt(StealthTuning.CorruptedTime);   // v5.5: the sludge burns even after a clean escape (no extra hit - FLAG)
        Child.ClearStun();
        if (IsInstanceValid(by)) by.StunFor(GrabRules.EscapeStunsThrall);
        bool second = SkillAttempt >= 2;
        if (second) FreeEscapes++;
        if (second ? GrabRules.SecondEscapeCostsHit : GrabRules.EscapeCostsHit) { HitsLeft--; HitsTaken++; }
        SkillAttempt = 0;
        InvulnT = StealthTuning.HitInvulnerable; Child.BlinkT = InvulnT;
        var away = IsInstanceValid(by) ? Child.GlobalPosition - by.GlobalPosition : Vector3.Back; away.Y = 0f;
        Child.Stagger(0.15f, (away.LengthSquared() > 1e-4f ? away.Normalized() : Vector3.Back) * StealthTuning.HitKnockback + Vector3.Up * StealthTuning.HitKnockUp);
        Card(second ? "BROKE FREE (second chance)!" : "BROKE FREE!", $"{HitsLeft} hit{(HitsLeft == 1 ? "" : "s")} left - the Thrall is stunned for {GrabRules.EscapeStunsThrall:0} s. RUN.", 1.6f);
        if (HitsLeft <= 0) GameOver("the escape cost the last hit");
    }

    void ReleaseGrab()
    {
        if (GrabbedBy != null && IsInstanceValid(GrabbedBy)) GrabbedBy.Holding = false;
        GrabbedBy = null; SkillT = 0f;
        if (Child != null && IsInstanceValid(Child)) Child.Grabbed = false;
    }

    // ------------------------------------------------------------------ game over / restart / complete
    /// <summary>v5.2 name kept: any run failure is a game over now.</summary>
    public void Fail(string reason) => GameOver(reason);

    public void GameOver(string reason)
    {
        if (!Active || Failing || Completed) return;
        ReleaseGrab();
        Fails++; LastFailReason = reason;
        Phase = RunPhase.GameOver;
        _failT = StealthTuning.GameOverDelay;
        foreach (var b in AllEnemies) if (IsInstanceValid(b)) b.Freeze_(true);
        Card("GAME OVER", $"{(reason == "hurt" ? "You went down" : reason)}.\nBack to {Pretty(LastCheckpoint)} - hits restored.", StealthTuning.GameOverDelay);
        Child.Post($"GAME OVER ({reason}) - back to {Pretty(LastCheckpoint)}");
        GameOverShown?.Invoke(this);
    }

    public void Restart()
    {
        _failT = -1f; Restarts++;
        HitsLeft = StealthTuning.ChildMaxHits; InvulnT = 0f; StunFromHits = 0;
        Phase = RunPhase.Flee;
        PutChildAt(LastCheckpoint);
        Child.ClearCorruption();
        foreach (var b in AllEnemies) if (IsInstanceValid(b)) { b.Holding = false; b.ResetToLoop(); b.Freeze_(false); }
        Grace();
    }

    // ---- v5.4 win condition (Oriid, answer I): the Festival run is won ONLY by surviving and reaching safety through the
    // Citadel Spine stair gap (the GoalPos check in _PhysicsProcess is the single call site of Complete()). It is NOT won by
    // awakening: awakening belongs to Act I, so nothing in the Festival / Prologue flow treats it as a win.
    // Hook (not built): Rebirth = plain NG+ with the Origin carried over - later.
    public const string WinCondition = "reach safety through the Citadel Spine stair gap";
    public const string WinCardTitle = "YOU REACHED SAFETY AT THE CITADEL SPINE";
    public int AwakeningsIgnored { get; private set; }
    /// <summary>Awakening does not end (or win) the Festival run - it belongs to Act I. Kept as a no-op hook so a future
    /// awakening event can be routed here and verified harmless.</summary>
    public void NotifyAwakened() { if (Active) AwakeningsIgnored++; }

    void Complete()
    {
        Phase = RunPhase.Complete;
        ReleaseGrab();
        foreach (var b in AllEnemies) if (IsInstanceValid(b)) { b.Blind = true; b.Sense.Reset(); b.Freeze_(true); }
        Card(WinCardTitle, $"You survived and reached safety through the stair gap ({GoalLabel}).\nTime {RunTime:0}s   hits taken {HitsTaken}   game overs {Fails}   escapes {Escapes}\nF8: stop  /  F8 again: replay\nE: continue the story (Lockdown, Day 1)", 8f);
        Child.Post("Festival run won - safe at the Citadel Spine");
        RunCompleted?.Invoke(this);
    }

    void Grace()
    {
        _graceT = StealthTuning.RestartGrace;
        foreach (var b in AllEnemies) if (IsInstanceValid(b)) { b.Blind = true; b.Sense.Reset(); }
    }

    void PutChildAt(string cp)
    {
        var p = Checkpoints.TryGetValue(cp, out var v) ? v : Child.GlobalPosition;
        float yaw = cp == "Checkpoint_PlazaStart" ? Mathf.Atan2(1f, 0.4f) : Mathf.Atan2(1f, 0f);
        Child.RespawnAt(p + Vector3.Up * 0.05f, yaw);
    }

    public static string Pretty(string cp) => cp switch
    {
        "Checkpoint_PlazaStart" => "the start",
        "Checkpoint_PrologueCP1" => "checkpoint 1",
        "Checkpoint_PrologueCP2" => "checkpoint 2",
        _ => cp,
    };

    /// <summary>Tests / F2: set the hit count directly.</summary>
    public void DebugSetHits(int n) { HitsLeft = Mathf.Clamp(n, 1, StealthTuning.ChildMaxHits); }

    // ------------------------------------------------------------------ festival dressing (runtime graybox)
    void BuildCrowd()
    {
        ClearCrowd();
        _crowdRoot = new Node3D { Name = "Crowd" };
        AddChild(_crowdRoot);
        var cols = new[] { "#B85A3C", "#C9A35A", "#5A7FA8", "#7A5A8C", "#5E8C5A", "#A8A090" };
        int i = 0;
        foreach (var at in CrowdSpots)
        {
            float h = i % 5 == 0 ? 1.15f : 1.65f + (i % 3) * 0.08f;   // a few children in the crowd
            var m = new MeshInstance3D
            {
                Mesh = new CapsuleMesh { Radius = 0.26f, Height = h },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(cols[i % cols.Length]), Roughness = 0.9f }
            };
            _crowdRoot.AddChild(m);
            m.GlobalPosition = at + Vector3.Up * (h * 0.5f);
            var flat = new Vector3(at.X, 0, at.Z);
            var run = flat.LengthSquared() > 0.01f ? flat.Normalized() : Vector3.Forward;
            _crowd.Add((m, run));
            i++;
        }
    }

    // ---- v5.4 opening actors (graybox capsules)
    Node3D Actor(string id, string label, string hex, float h, float r, Vector3 at, float yaw)
    {
        var root = new Node3D { Name = id };
        _actorRoot.AddChild(root);
        root.GlobalPosition = at; root.Rotation = new Vector3(0, yaw, 0);
        var body = new MeshInstance3D
        {
            Name = "Body",
            Mesh = new CapsuleMesh { Radius = r, Height = h },
            Position = new Vector3(0, h * 0.5f, 0),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(hex), Roughness = 0.7f }
        };
        root.AddChild(body);
        if (label != "") root.AddChild(new Label3D { Text = label, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 30, PixelSize = 0.006f, Position = new Vector3(0, h + 0.35f, 0), Modulate = new Color(1f, 0.95f, 0.85f), OutlineSize = 8 });
        Actors[id] = root;
        return root;
    }
    static void Accent(Node3D a, string name, Vector3 size, Vector3 pos, string hex, float metal = 0.3f)
        => a.AddChild(new MeshInstance3D { Name = name, Mesh = new BoxMesh { Size = size }, Position = pos, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(hex), Metallic = metal, Roughness = 0.4f } });
    static readonly Vector3[] GuardSpots = { S + new Vector3(-2.5f, 0, -1f), S + new Vector3(0f, 0, -2f), S + new Vector3(2.5f, 0, -1f) };
    static readonly float[] StrikeTimes = { 4.6f, 6.1f, 7.6f };
    static readonly float[] DuelTimes = { 15.8f, 16.25f, 16.7f, 17.15f, 17.6f, 18.05f, 18.5f, 18.95f };   // M, S, M, S ... (4 each)
    readonly List<(Node3D f, float born)> _flashes = new();
    void Flash(Vector3 at)
    {
        var f = new MeshInstance3D
        {
            Name = "TeleportFlash",
            Mesh = new SphereMesh { Radius = 0.5f, Height = 1f },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.8f, 0.6f, 1f, 0.7f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, EmissionEnabled = true, Emission = new Color(0.7f, 0.4f, 1f), EmissionEnergyMultiplier = 4f }
        };
        _actorRoot.AddChild(f); f.GlobalPosition = at;
        _flashes.Add((f, CutsceneT)); TeleportFlashes++;
    }

    void BuildActors()
    {
        ClearActors();
        _actorRoot = new Node3D { Name = "CutsceneActors" };
        AddChild(_actorRoot);
        // the child, crouched behind a crate stack (the camera looks over its shoulder)
        var kid = Actor("child_hiding", "", "#D9B07A", 1.0f, 0.22f, S + new Vector3(-1.2f, 0, 7.2f), 0f);
        Accent(_actorRoot.GetNode<Node3D>("child_hiding"), "Hood", new Vector3(0.3f, 0.2f, 0.3f), new Vector3(0, 0.95f, 0.02f), "#6B4A2E", 0f);
        var crate = new MeshInstance3D { Name = "HideCrates", Mesh = new BoxMesh { Size = new Vector3(1.3f, 0.95f, 0.8f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#8A6A44"), Roughness = 0.9f } };
        _actorRoot.AddChild(crate); crate.GlobalPosition = S + new Vector3(-0.6f, 0.47f, 6.1f);
        // three King's Guards in royal blue + gold
        for (int i = 0; i < 3; i++)
        {
            var g = Actor($"kings_guard_{i + 1}", "King's Guard", "#1F3A93", 1.8f, 0.3f, GuardSpots[i], Mathf.Pi);
            Accent(g, "Sash", new Vector3(0.64f, 0.14f, 0.64f), new Vector3(0, 1.05f, 0), "#D4AF37", 0.8f);
            Accent(g, "Helm", new Vector3(0.36f, 0.16f, 0.36f), new Vector3(0, 1.78f, 0), "#D4AF37", 0.8f);
            Accent(g, "Halberd", new Vector3(0.05f, 2.2f, 0.05f), new Vector3(0.38f, 1.1f, 0), "#9A9AA0", 0.8f);
        }
        // Wade Merrick: blood-red and black, a steel blade
        var m = Actor("wade_merrick", "Wade Merrick", "#7A1020", 1.95f, 0.32f, S + new Vector3(5f, 0, -5f), Mathf.Pi * 0.75f);
        Accent(m, "Mantle", new Vector3(0.7f, 0.25f, 0.7f), new Vector3(0, 1.55f, 0), "#151015", 0.1f);
        var blade = new Node3D { Name = "BladePivot", Position = new Vector3(0.35f, 1.1f, 0) }; m.AddChild(blade);
        Accent(blade, "Blade", new Vector3(0.06f, 0.06f, 1.2f), new Vector3(0, 0, -0.6f), "#D8DCE4", 0.9f);
        // Cassius Thorne: pale bone robes with a violet stole (the Archon of the Unknown)
        var t = Actor("cassius_thorne", "Cassius Thorne", "#E8E2D0", 2.0f, 0.34f, S + new Vector3(0f, 0, -7f), 0f);
        t.AddChild(new MeshInstance3D { Name = "Robe", Mesh = new CylinderMesh { TopRadius = 0.3f, BottomRadius = 0.6f, Height = 1.3f }, Position = new Vector3(0, 0.65f, 0), MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#D8D0BC") } });
        Accent(t, "Stole", new Vector3(0.18f, 1.0f, 0.72f), new Vector3(0, 1.25f, 0), "#5B2A86", 0.1f);
        var thBlade = new Node3D { Name = "BladePivot", Position = new Vector3(0.35f, 1.1f, 0) }; t.AddChild(thBlade);
        Accent(thBlade, "Blade", new Vector3(0.06f, 0.06f, 1.2f), new Vector3(0, 0, -0.6f), "#D8DCE4", 0.9f);
        // the King's Guard commander (UNNAMED - placeholder id): royal blue, gold, a red cape and plume
        var c = Actor(CommanderId, CommanderCaption, "#1A2F7A", 1.95f, 0.33f, S + new Vector3(-12f, 0, 2f), -Mathf.Pi / 2f);
        Accent(c, "Pauldrons", new Vector3(0.9f, 0.18f, 0.5f), new Vector3(0, 1.6f, 0), "#D4AF37", 0.8f);
        Accent(c, "Cape", new Vector3(0.7f, 1.3f, 0.06f), new Vector3(0, 1.0f, 0.36f), "#A01818", 0.0f);
        Accent(c, "Plume", new Vector3(0.08f, 0.35f, 0.3f), new Vector3(0, 2.05f, 0), "#A01818", 0.0f);
        var sword = new Node3D { Name = "BladePivot", Position = new Vector3(0.35f, 1.1f, 0) }; c.AddChild(sword);
        Accent(sword, "Blade", new Vector3(0.06f, 0.06f, 1.1f), new Vector3(0, 0, -0.55f), "#E8E4D8", 0.9f);
        c.Visible = false;
    }

    void ClearActors()
    {
        if (_actorRoot != null && IsInstanceValid(_actorRoot)) _actorRoot.QueueFree();
        _actorRoot = null; Actors.Clear(); _flashes.Clear();
    }

    static void Face(Node3D a, Vector3 at) { var to = at - a.GlobalPosition; to.Y = 0; if (to.LengthSquared() > 1e-4f) a.Rotation = new Vector3(0, Mathf.Atan2(-to.X, -to.Z), 0); }

    void ActorsTick(float d)
    {
        if (_actorRoot == null) return;
        float t = CutsceneT;
        var m = Actors["wade_merrick"]; var th = Actors["cassius_thorne"]; var cmd = Actors[CommanderId];
        var blade = m.GetNode<Node3D>("BladePivot");
        float swing = 0f;
        // beat 2: Cassius strikes each guard. Wade stays where he entered and does not swing.
        if (t < CutsceneBeatStart(CutsceneBeat.ThorneOverheard))
        {
            var cStart = S + new Vector3(0f, 0, -7f);
            var pos = cStart; float thSwing = 0f;
            for (int k = 0; k < 3; k++)
            {
                var from = k == 0 ? cStart : GuardSpots[k - 1] + new Vector3(0, 0, 1.0f);
                var front = GuardSpots[k] + new Vector3(0, 0, 1.0f);
                float st = StrikeTimes[k];
                if (t >= st - 0.45f) pos = from.Lerp(front, Mathf.Clamp((t - (st - 0.45f)) / 0.45f, 0f, 1f));
                if (t >= st && t < st + 0.3f) thSwing = Mathf.Sin((t - st) / 0.3f * Mathf.Pi) * 1.9f;
                var g = Actors[$"kings_guard_{k + 1}"];
                float fall = Mathf.Clamp((t - st - 0.08f) / 0.5f, 0f, 1f);
                g.Rotation = new Vector3(0, Mathf.Pi, fall * 1.5f);
                if (fall >= 1f && g.GetMeta("fallen", false).AsBool() == false) { g.SetMeta("fallen", true); GuardsFallen++; }
            }
            th.GlobalPosition = pos;
            int next = StrikeTimes.Count(x => x < t + 0.45f);
            Face(th, next < 3 ? GuardSpots[Mathf.Max(0, next)] : S + new Vector3(0, 0, -3.5f));
            th.GetNode<Node3D>("BladePivot").Rotation = new Vector3(0, -thSwing, 0);
        }
        var duelM = S + new Vector3(-1.0f, 0, -0.4f); var duelS = S + new Vector3(-2.5f, 0, 0.1f);
        var cBlade = cmd.GetNode<Node3D>("BladePivot"); float cSwing = 0f;
        if (t >= 13.5f && t < 15.5f)
        {   // beat 4: Merrick turns on the commander
            m.GlobalPosition = (GuardSpots[2] + new Vector3(0, 0, 1f)).Lerp(duelM, Mathf.Clamp((t - 13.8f) / 1.4f, 0f, 1f));
        }
        else if (t >= 15.5f && t < 19.5f)
        {   // beat 5: a short exchange of strikes - equals, neither wins (alternating, 4 each, both stay standing)
            var axis = (duelS - duelM).Normalized();
            float rock = 0f;
            for (int k = 0; k < DuelTimes.Length; k++)
            {
                float st = DuelTimes[k], u = (t - st) / 0.3f;
                if (u < 0f || u > 1f) continue;
                float sw = Mathf.Sin(u * Mathf.Pi) * 1.7f;
                if (k % 2 == 0) { swing = sw; cSwing = -0.6f * Mathf.Sin(u * Mathf.Pi); rock = 0.25f * Mathf.Sin(u * Mathf.Pi); }   // Merrick strikes, Sterling parries
                else { cSwing = sw; swing = -0.6f * Mathf.Sin(u * Mathf.Pi); rock = -0.25f * Mathf.Sin(u * Mathf.Pi); }          // Sterling strikes, Merrick parries
            }
            m.GlobalPosition = duelM + axis * rock;
            for (int k = 0; k < DuelTimes.Length; k++)
                if (t >= DuelTimes[k] && (k % 2 == 0 ? DuelStrikesMerrick : DuelStrikesSterling) <= k / 2)
                { if (k % 2 == 0) DuelStrikesMerrick++; else DuelStrikesSterling++; }
        }
        else if (t >= 19.5f)
        {   // beat 6-7: Thorne calls the retreat - Merrick falls back to his side, facing Sterling
            m.GlobalPosition = duelM.Lerp(S + new Vector3(1.4f, 0, -7.1f), Mathf.Clamp((t - 19.7f) / 1.3f, 0f, 1f));
        }
        if (t >= 13.5f) Face(m, cmd.GlobalPosition);
        blade.Rotation = new Vector3(0, -swing, 0);
        // beat 3: Thorne steps forward and speaks; beat 4: he recoils; 6-7: calls the retreat, warns Sterling
        if (t >= CutsceneBeatStart(CutsceneBeat.ThorneOverheard))
        {
            float tw = Mathf.Clamp((t - 9.0f) / 1.5f, 0f, 1f), tb = Mathf.Clamp((t - 14.0f) / 1.5f, 0f, 1f);
            th.GlobalPosition = (S + new Vector3(0, 0, -7f)).Lerp(S + new Vector3(0, 0, -3.5f), tw).Lerp(S + new Vector3(0.5f, 0, -7.5f), tb);
            Face(th, t < 14f ? S + new Vector3(0, 0, 4f) : cmd.GlobalPosition);
        }
        // beat 4: the commander runs in; beat 5 duels; then holds his ground
        cmd.Visible = t >= 13.5f;
        var cPos = (S + new Vector3(-12f, 0, 2f)).Lerp(S + new Vector3(-4f, 0, 0.5f), Mathf.Clamp((t - 13.5f) / 1.5f, 0f, 1f));
        if (t >= 15f) cPos = (S + new Vector3(-4f, 0, 0.5f)).Lerp(duelS, Mathf.Clamp((t - 15f) / 0.5f, 0f, 1f));
        if (t >= 15.5f && t < 19.5f) cPos = duelS + (m.GlobalPosition - duelM);   // gives ground as Merrick presses, presses as he gives
        cmd.GlobalPosition = cPos;
        Face(cmd, m.Visible ? m.GlobalPosition : th.GlobalPosition);
        cBlade.Rotation = new Vector3(0, -cSwing, 0);
        // beat 8: Thorne + Merrick teleport out (placeholder flash, then gone)
        if (t >= 23.6f && !CultVanished)
        {
            CultVanished = true;
            foreach (var a in new[] { th, m }) { Flash(a.GlobalPosition + Vector3.Up * 1f); a.Visible = false; }
        }
        foreach (var (f, born) in _flashes.ToList())
        {
            if (!IsInstanceValid(f)) { _flashes.Remove((f, born)); continue; }
            float age = t - born; float k = Mathf.Clamp(age / 0.7f, 0f, 1f);
            f.Scale = Vector3.One * (0.2f + 2.6f * Mathf.Sin(k * Mathf.Pi));
            if (k >= 1f) { f.Visible = false; }
        }
        // the head priest is shown here; Wade is on screen as forces lead and does not fill a leader slot
        if (t >= 9.2f) Introduce("cassius_thorne");
    }
    public static int ShotCount => Shots.Length;
    static float CutsceneBeatStart(CutsceneBeat b) => Shots.First(x => x.beat == b).t;
    void Introduce(string id)
    {
        if (System.Array.FindIndex(CultLeaderSlots, s => s.Id == id) < 0) return;
        if (CultLeadersIntroduced.Contains(id)) return;
        CultLeadersIntroduced.Add(id);
        CultLeaderIntroduced?.Invoke(this, id);
    }

    void ClearCrowd()
    {
        if (_crowdRoot != null && IsInstanceValid(_crowdRoot)) _crowdRoot.QueueFree();
        _crowdRoot = null; _crowd.Clear();
    }
    public int CrowdCount => _crowd.Count;

    // ------------------------------------------------------------------ tick
    public override void _PhysicsProcess(double delta)
    {
        if (!Active || Child == null || !IsInstanceValid(Child)) return;
        float d = (float)delta;
        if (CardT > 0f && !Grabbed) CardT -= d;
        PlayTime += d;
        if (Phase == RunPhase.Festival) { FestivalTick(d); return; }
        if (_failT > 0f) { _failT -= d; if (_failT <= 0f) Restart(); return; }
        if (Phase == RunPhase.Cutscene)
        {
            if (Input.IsActionJustPressed(InputActions.Use)) { SkipIntro(); return; }
            CutsceneTick(d);
            return;
        }
        if (Phase == RunPhase.Complete)
        {   // claude/lockdown-day1: the win card hands off to Act 1's first door
            if (Input.IsActionJustPressed(InputActions.Use) && Child != null) Remiris.Story.Campaign.Begin(GetParent(), Child, "lockdown");
            return;
        }
        RunTime += d;
        if (InvulnT > 0f) InvulnT -= d;
        V55Tick(d);
        ThreatTick(d);
        if (_graceT > 0f) { _graceT -= d; if (_graceT <= 0f) foreach (var b in AllEnemies) if (IsInstanceValid(b)) b.Blind = false; }
        if (Grabbed)
        {
            if (!IsInstanceValid(GrabbedBy)) { ReleaseGrab(); return; }
            Child.GlobalPosition = GrabbedBy.GlobalPosition + GrabbedBy.Forward * 1.0f + Vector3.Up * 0.05f;
            Child.Velocity = Vector3.Zero;
            SkillT += d;
            SkillInputTick();   // v5.6: edge-triggered (LB is shared with the stealth hold)
            if (!Grabbed) return;
            if (NeedleDeg >= 360f) SkillMiss("too slow - the needle went round");
            return;
        }
        var feet = Child.GlobalPosition;
        foreach (var (name, p) in Checkpoints)
        {
            if (name == "Checkpoint_PlazaStart" || name == LastCheckpoint) continue;
            if (Flat(feet - p).Length() <= StealthTuning.CheckpointRadius)
            {
                LastCheckpoint = name; CheckpointsReached++;
                Remiris.Debugging.SessionLog.Checkpoint(name, RunTime);
                Card("CHECKPOINT", $"{Pretty(name)} saved - hits stay at {HitsLeft}", 1.8f);
                Child.Post($"Reached {Pretty(name)} - you restart here (hits stay at {HitsLeft})");
                CheckpointSaved?.Invoke(this);
            }
        }
        if (RouteDone == "")
            foreach (var (name, p) in Goals)
                if (RouteFor(name) is string route && Flat(feet - p).Length() <= StealthTuning.GoalRadius)
                    RouteDone = route;   // v6: from OriginGoals (was hard-coded names)
        if (Flat(feet - GoalPos).Length() <= StealthTuning.GoalRadius) { Complete(); return; }
        var h = Child.Hidden ? HideSpot.At(feet) : null;
        if (h != null && h != _lastHide) h.NoteEntered();
        _lastHide = h;
    }

    static Vector3 Flat(Vector3 v) => new(v.X, 0, v.Z);

    /// <summary>HUD line while active.</summary>
    public string StatusLine()
    {
        if (!Active) return "";
        if (Phase == RunPhase.Cutscene) return "PROLOGUE  festival run - cutscene  (E: skip)";
        if (Phase == RunPhase.Festival) return FestivalStatus();
        int handlersUp = Handlers.Count(b => IsInstanceValid(b) && b.State is AiState.Chase or AiState.Suspicious);
        int alert = Thralls.Count(b => IsInstanceValid(b) && b.State is AiState.Chase or AiState.Windup);
        int sus = Thralls.Count(b => IsInstanceValid(b) && b.State is AiState.Suspicious or AiState.Search);
        string hid = Child.Grabbed ? "GRABBED" : Child.Stunned ? "STUNNED" : Child.Hidden ? "HIDDEN" : Child.Movement.IsCrouching ? "crouched" : "exposed";
        return $"PROLOGUE  {hid}  noise {Child.NoiseRadius:0} m  |  Thralls: {alert} chasing, {sus} searching, handlers alert {handlersUp}  |  goal: {GoalLabel} {Flat(Child.GlobalPosition - GoalPos).Length():0} m  |  restart: {Pretty(LastCheckpoint)}  game overs {Fails}"
             + (Completed ? "  |  ESCAPED" : "");
    }
}
