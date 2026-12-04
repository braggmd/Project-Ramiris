using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Audio;
using Remiris.Core;
using Remiris.Items;
using Remiris.Player;
using Remiris.UI;

namespace Remiris.AI;

/// <summary>
/// v5.6: the Calm Festival section before the cutscene (walk, look, talk; no task goal), the attack trigger, lights /
/// darkness hookup, the attack crowd at flee start, threat stings (seen / chased / searched), checkpoint auto save and
/// save-load resume. Numbers / lines: FestivalTuning + StealthTuning.
/// </summary>
public partial class PrologueDirector
{
    /// <summary>Pending start (F8 / New Game) goes to the Calm Festival first (false = old v5.5 start at the cutscene).</summary>
    public static bool PendingFestival = true;
    /// <summary>Spawn the attack crowd when the flee starts after the cutscene (tests may switch it off).</summary>
    public static bool AttackCrowdEnabled = true;
    /// <summary>Set only around the <see cref="PublicSpareBeat"/> debug jump's Start, so its flee spawns the attack crowd too.</summary>
    public bool SpareJumpCrowd;
    public float PlayTime { get; set; }

    // ---- festival state
    public Node3D FestivalRoot { get; private set; }
    public readonly List<FestivalNpc> FestivalWalkers = new();
    public readonly Dictionary<string, FestivalNpc> StopNpcs = new();
    public readonly List<(FestivalNpc a, FestivalNpc b, string[] lines)> FestivalPairs = new();
    public FestStop ChatStop { get; private set; }
    public int ChatLine { get; private set; }
    public string FestLine { get; private set; } = "";
    public int ChatsFinished { get; private set; }
    public int Barks { get; private set; }
    public int PairLines { get; private set; }
    public int Murmurs { get; private set; }
    public bool ChatterOn { get; private set; }
    public float AttackLeadT { get; private set; } = -1f;
    public bool AttackLeadIn => Phase == RunPhase.Festival && AttackLeadT >= 0f;
    public string AttackCause { get; private set; } = "";
    public float AllStopsT { get; private set; } = -1f;
    public int FestivalsPlayed { get; private set; }
    public AttackCrowd Crowd { get; private set; }
    float _chatT, _nearT, _pairT, _murmurT, _tuneT, _chimeT;
    int _pairIdx;
    FestStop _nearStop;

    public static IEnumerable<string> FestFlags => FestivalTuning.Stops.Select(s => s.Flag);
    public int StopsVisited => FestivalTuning.Stops.Count(s => StoryFlags.Has(s.Flag));
    public bool TutorialThrallUp => Tutorial is BladeTutorialStep.BlockLunge or BladeTutorialStep.Parry or BladeTutorialStep.DriveBack && TutorialThrall != null && IsInstanceValid(TutorialThrall) && TutorialThrall.State != AiState.Dead;
    public string LocationLine => Phase == RunPhase.Festival ? "Festival Prologue · Lumen Ring plaza · the Equinox festival"
        : $"Festival Prologue · {Pretty(LastCheckpoint)} · fleeing to the Citadel Spine";

    // ---- threat stings
    public int StingsSeen { get; private set; }
    public int StingsChase { get; private set; }
    public int StingsSearch { get; private set; }
    float _stSeenCd, _stSearchCd;
    bool _wasChased;
    readonly Dictionary<EnemyAI, AiState> _prevState = new();

    void V56Hook(bool on)
    {
        EnemyAI.SearchStarted -= OnSearchStarted;
        CheckpointSaved -= OnCheckpointAutoSave;
        if (!on) { if (LightSystem.Root != null && GetParent() != null && LightSystem.Root == GetParent()) LightSystem.Clear(); AttackToken.Reset(); return; }
        EnemyAI.SearchStarted += OnSearchStarted;
        CheckpointSaved += OnCheckpointAutoSave;
    }

    void V56Ready()
    {
        CallDeferred(MethodName.BuildWorldV56);
        if (SaveSystem.Pending != null) { PendingStart = false; CallDeferred(MethodName.ApplyPendingLoad); }
    }

    void BuildWorldV56()
    {
        if (!IsInsideTree()) return;
        LightSystem.Build(GetParent());
        FestivalDressing.Build(GetParent());
    }

    void V56Start()
    {
        AttackToken.Reset();
        StingsSeen = StingsChase = StingsSearch = 0; _wasChased = false; _prevState.Clear();
        if (!LightSystem.Active && IsInsideTree()) BuildWorldV56();
    }

    void V56Stop()
    {
        if (_speechRunning && Remiris.Story.Cutscene.Instance is { } cs && IsInstanceValid(cs)) cs.DebugSkip();
        ClearFestival();
        ClearAttackCrowd();
        AttackToken.Reset();
        if (Child != null && IsInstanceValid(Child)) Child.PickupsLocked = false;
    }

    // ================================================================== Calm Festival
    void BeginFestival()
    {
        Phase = RunPhase.Festival; FestivalsPlayed++;
        SpeechPlayed = false;
        AttackLeadT = -1f; AttackCause = ""; AllStopsT = -1f; ChatStop = null; FestLine = ""; ChatterOn = true;
        Barks = 0; PairLines = 0; Murmurs = 0; ChatsFinished = 0; _nearT = 0f; _pairT = 0f; _pairIdx = 0;
        _murmurT = 0f; _tuneT = 0.5f; _chimeT = 1f;
        StoryFlags.ClearPrefix("fest.");
        foreach (var b in AllEnemies) if (IsInstanceValid(b)) b.SetDormant(true);
        SetRunPickupsVisible(false);
        Child.PickupsLocked = true; Child.CutsceneLock = false;
        BuildFestivalCrowd();
        SetDummies(false);
        Card("THE EQUINOX FESTIVAL", "The Lumen Ring, the night of the rite. Walk, look around, talk to people (E). The rite begins at the dais.", 5f);
        Child.Post("The Equinox Festival - walk around, E to talk. The rite starts at the dais.");
    }

    /// <summary>Tests: open the Calm Festival, including the fest.* clear, without a full plaza boot.</summary>
    public void DebugBeginFestival(PlayerController child)
    {
        Child = child;
        BeginFestival();
    }

    public static void DebugKeep(PrologueDirector prev)
    {
        if (prev != null && GodotObject.IsInstanceValid(prev)) Instance = prev;
    }

    /// <summary>The plaza's training dummies (dev props by the dais) are out of the Festival.</summary>
    void SetDummies(bool on)
    {
        // v10 clean-up: the plaza's floating district names (the Signs, still used as positions) stay off in the Festival too
        if (!on && Remiris.Art.ProxyArt.On && GetParent()?.GetNodeOrNull<Node3D>("Signs") is { } signs)
            foreach (var c in signs.GetChildren()) if (c is Label3D l) l.Visible = false;
        if (!on) Remiris.Story.Campaign.HidePlazaMarkers(GetParent());   // v10 clean-up: no guard-post pillars or start disc in the Festival
        if (GetParent()?.GetNodeOrNull<Node3D>("Dummies") is not { } d) return;
        d.Visible = on; d.ProcessMode = on ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled;
    }

    void SetRunPickupsVisible(bool on)
    {
        foreach (var r in RouteRocks) if (IsInstanceValid(r)) r.Visible = on;
        if (Corpse != null && IsInstanceValid(Corpse)) Corpse.Visible = on;
    }

    void BuildFestivalCrowd()
    {
        ClearFestival();
        FestivalRoot = new Node3D { Name = "FestivalCrowd" };
        AddChild(FestivalRoot);
        foreach (var s in FestivalTuning.Stops)
        {
            var n = FestivalNpc.Make(FestivalRoot, s.Look, s.At, s.Yaw);
            n.Name = "Stop_" + s.Id;
            StopNpcs[s.Id] = n;
            if (s.Sign != "")
            {
                var l = new Label3D { Text = s.Sign, FontSize = 40, PixelSize = 0.005f, Billboard = BaseMaterial3D.BillboardModeEnum.FixedY, Modulate = new Color("#E8C98A"), OutlineSize = 8, Position = new Vector3(0, 2.75f, 0) };
                n.AddChild(l);
            }
        }
        foreach (var (look, loop) in FestivalTuning.Walkers)
        {
            var pts = loop.Select(v => new Vector3(v.X, 0, v.Y)).ToList();
            var n = FestivalNpc.Make(FestivalRoot, look, pts[0]);
            n.Loop = pts;
            FestivalWalkers.Add(n);
        }
        foreach (var (a, b, at, lines) in FestivalTuning.Pairs)
        {
            var pa = FestivalNpc.Make(FestivalRoot, a, new Vector3(at.X - 0.65f, 0, at.Y), -Mathf.Pi / 2f);
            var pb = FestivalNpc.Make(FestivalRoot, b, new Vector3(at.X + 0.65f, 0, at.Y), Mathf.Pi / 2f);
            pa.Name = $"Pair{FestivalPairs.Count}A"; pb.Name = $"Pair{FestivalPairs.Count}B";
            FestivalPairs.Add((pa, pb, lines));
        }
    }

    void ClearFestival()
    {
        SetDummies(true);
        if (FestivalRoot != null && IsInstanceValid(FestivalRoot)) FestivalRoot.QueueFree();
        FestivalRoot = null; FestivalWalkers.Clear(); StopNpcs.Clear(); FestivalPairs.Clear();
        ChatStop = null; FestLine = "";
        foreach (var l in BreakableLamp.All) if (IsInstanceValid(l)) l.FlickerOverride = -1f;
    }

    public IEnumerable<FestivalNpc> FestivalNpcs => FestivalWalkers.Concat(StopNpcs.Values).Concat(FestivalPairs.SelectMany(p => new[] { p.a, p.b })).Where(IsInstanceValid);

    void FestivalTick(float d)
    {
        RunTime += d;
        if (AttackLeadT >= 0f) { AttackLeadTick(d); return; }
        var feet = Child.GlobalPosition;
        foreach (var n in FestivalNpcs) n.Tick(d);
        // barks as the kid passes (not from someone in a chat)
        foreach (var n in FestivalWalkers) if (n.TryBark(feet, ChatStop == null)) Barks++;
        // pairs talk to each other (line by line, both ways)
        _pairT -= d;
        if (_pairT <= 0f && FestivalPairs.Count > 0)
        {
            _pairT = FestivalTuning.PairLineTime;
            foreach (var (a, b, lines) in FestivalPairs)
            {
                int k = _pairIdx % lines.Length;
                (k % 2 == 0 ? a : b).Say(lines[k], FestivalTuning.PairLineTime * 0.95f);
                PairLines++;
            }
            _pairIdx++;
        }
        // ambience: chatter bed, festival tune, the chime-seller's chimes
        _murmurT -= d; _tuneT -= d; _chimeT -= d;
        if (_murmurT <= 0f) { _murmurT = FestivalTuning.ChatterEvery; Murmurs++; AudioHooks.Play("crowd_murmur"); }
        if (_tuneT <= 0f) { _tuneT = 4f; AudioHooks.Play("festival_tune"); }
        if (_chimeT <= 0f && StopNpcs.TryGetValue("tovik", out var tv)) { _chimeT = 3.2f; AudioHooks.Play("equinox_chime", tv.GlobalPosition + Vector3.Up * 2f); }
        ChatTick(d, feet);
        // the attack trigger: the dais area by Brin, or the soft timer after all four stops
        if (Flat(feet - FestivalTuning.DaisTriggerCenter).Length() <= FestivalTuning.DaisTriggerRadius) { BeginAttack("dais"); return; }
        if (StopsVisited >= FestivalTuning.Stops.Length && ChatStop == null)
        {
            if (AllStopsT < 0f) AllStopsT = 0f;
            AllStopsT += d;
            if (AllStopsT >= FestivalTuning.SoftTimerAfterAllStops) BeginAttack("timer");
        }
    }

    void ChatTick(float d, Vector3 feet)
    {
        bool use = Input.IsActionJustPressed(InputActions.Use);
        if (ChatStop != null)
        {
            _chatT -= d;
            if (use || _chatT <= 0f) AdvanceChat();
            return;
        }
        var near = FestivalTuning.Stops.Where(s => StopNpcs.ContainsKey(s.Id) && Flat(feet - StopNpcs[s.Id].GlobalPosition).Length() <= FestivalTuning.ChatRadius)
            .OrderBy(s => Flat(feet - StopNpcs[s.Id].GlobalPosition).Length()).FirstOrDefault();
        if (near != _nearStop) { _nearStop = near; _nearT = 0f; }
        if (near == null) return;
        _nearT += d;
        if (use || (!StoryFlags.Has(near.Flag) && _nearT >= FestivalTuning.ChatAutoStart)) StartChat(near.Id);
    }

    /// <summary>Walk-up chat at a stop (E, or standing close for ChatAutoStart s the first time).</summary>
    public bool StartChat(string id)
    {
        var s = FestivalTuning.Stops.FirstOrDefault(x => x.Id == id);
        if (s == null || Phase != RunPhase.Festival || AttackLeadT >= 0f) return false;
        ChatStop = s; ChatLine = 0; _chatT = FestivalTuning.ChatLineTime;
        ShowChatLine();
        return true;
    }
    void ShowChatLine()
    {
        FestLine = ChatStop.Lines[ChatLine];
        if (StopNpcs.TryGetValue(ChatStop.Id, out var n))
        {
            n.Say(FestLine[(FestLine.IndexOf(':') + 1)..].Trim(), FestivalTuning.ChatLineTime);
            var to = Flat(Child.GlobalPosition - n.GlobalPosition);
            if (to.LengthSquared() > 0.01f) n.Rotation = new Vector3(0, Mathf.Atan2(-to.X, -to.Z), 0);
        }
    }
    public void AdvanceChat()
    {
        if (ChatStop == null) return;
        ChatLine++; _chatT = FestivalTuning.ChatLineTime;
        if (ChatLine < ChatStop.Lines.Length) { ShowChatLine(); return; }
        StoryFlags.Set(ChatStop.Flag); ChatsFinished++;
        if (StopNpcs.TryGetValue(ChatStop.Id, out var n)) n.Hush();
        ChatStop = null; FestLine = ""; _nearT = -999f;
    }
    /// <summary>Tests: run a whole chat.</summary>
    public void FinishChat(string id) { if (StartChat(id)) while (ChatStop != null) AdvanceChat(); }

    /// <summary>The Festival ends: lamps flicker, the chatter cuts, then the existing cutscene plays.</summary>
    public void BeginAttack(string cause)
    {
        if (Phase != RunPhase.Festival || AttackLeadT >= 0f) return;
        AttackLeadT = 0f; AttackCause = cause; ChatterOn = false; ChatStop = null; FestLine = "";
        foreach (var n in FestivalNpcs) n.Hush();
        AudioHooks.Play("lamp_flicker");
        Child.CutsceneLock = true;
        Child.Post("The lamps gutter. The chatter dies.");
    }

    readonly RandomNumberGenerator _flickRng = new() { Seed = 5607 };
    void AttackLeadTick(float d)
    {
        AttackLeadT += d;
        foreach (var l in BreakableLamp.All)
            if (IsInstanceValid(l)) l.FlickerOverride = _flickRng.Randf() < 0.25f ? 0.05f : _flickRng.RandfRange(0.3f, 1f);
        foreach (var n in FestivalNpcs) n.Tick(0f);   // everyone freezes (no walking, no barks)
        if (AttackLeadT < FestivalTuning.AttackLeadIn) return;
        if (_speechRunning) return;
        if (SpeechLeadIn && !SpeechPlayed) { PlaySpeech(); return; }
        EndAttackLead();
    }

    void EndAttackLead()
    {
        ClearFestival();
        SetRunPickupsVisible(true);
        Child.PickupsLocked = false;
        AttackLeadT = -1f;
        BeginCutscene();
    }

    /// <summary>v9 M1: the Festival speech (data/cutscenes/festival_speech.json, [DRAFT - Claude]) plays between the lamps guttering
    /// and the attack. The automated suite turns it off so the older Festival checks keep their timing.</summary>
    public static bool SpeechLeadIn = true;
    public bool SpeechPlayed { get; private set; }
    public bool SpeechRunning => _speechRunning;
    bool _speechRunning;
    async void PlaySpeech()
    {
        _speechRunning = true; SpeechPlayed = true;
        ClearFestival();   // the crowd in the scene is the cutscene's own cast
        await Remiris.Story.Cutscene.Play(GetParent(), Child, "festival_speech");
        _speechRunning = false;
        if (!IsInsideTree() || Phase != RunPhase.Festival || AttackLeadT < 0f) return;
        Child.CutsceneLock = true;
        EndAttackLead();
    }

    string FestivalStatus()
        => $"FESTIVAL  stops {StopsVisited}/{FestivalTuning.Stops.Length}  ({string.Join(" ", FestivalTuning.Stops.Select(s => StoryFlags.Has(s.Flag) ? s.Id : "-"))})"
           + (AllStopsT >= 0f ? $"  rite in {Mathf.Max(0f, FestivalTuning.SoftTimerAfterAllStops - AllStopsT):0} s" : "")
           + $"  |  dais {Flat(Child.GlobalPosition - FestivalTuning.DaisTriggerCenter).Length():0} m" + (AttackLeadT >= 0f ? "  |  THE LAMPS FLICKER" : "");

    /// <summary>HUD prompt in the festival: "E  talk to ..." when a stop is in reach.</summary>
    public string FestivalPrompt
    {
        get
        {
            if (Phase != RunPhase.Festival || ChatStop != null || AttackLeadT >= 0f || Child == null) return "";
            var feet = Child.GlobalPosition;
            var s = FestivalTuning.Stops.FirstOrDefault(x => StopNpcs.ContainsKey(x.Id) && Flat(feet - StopNpcs[x.Id].GlobalPosition).Length() <= FestivalTuning.ChatRadius);
            return s == null ? "" : $"talk to {s.Name}";
        }
    }

    // ================================================================== attack crowd
    void V56FleeStart(bool fromCutscene)
    {
        ClearAttackCrowd();
        if ((fromCutscene || SpareJumpCrowd) && AttackCrowdEnabled)
        {
            Crowd = new AttackCrowd { Name = "AttackCrowd" };
            AddChild(Crowd);
            var posts = GetParent().GetNodeOrNull("Markers")?.GetChildren().OfType<Node3D>().Where(m => m.Name.ToString().StartsWith("GuardPost")).Select(m => m.GlobalPosition).ToList() ?? new();
            var kid = SpareJumpCrowd ? PublicSpareBeat.DownedSpotGuess : Child.GlobalPosition;   // the spare jump moves the kid after this
            posts = posts.OrderByDescending(p => Flat(p - kid).Length()).ToList();   // the duels happen away from the kid's start
            Crowd.Begin(this, posts, CrowdSpots);
        }
        if (Phase == RunPhase.Flee) CallDeferred(MethodName.AutoSaveNow);
    }
    void ClearAttackCrowd()
    {
        if (Crowd != null && IsInstanceValid(Crowd)) { Crowd.QueueFree(); foreach (var e in Crowd.Engaged) if (IsInstanceValid(e)) { e.EngagedGuard = null; e.Blind = false; } }
        Crowd = null;
    }

    // ================================================================== threat stings
    void OnSearchStarted(EnemyAI e)
    {
        if (!Active || Phase != RunPhase.Flee || _stSearchCd > 0f) return;
        _stSearchCd = 2.5f; StingsSearch++;
        AudioHooks.Play("sting_search");
    }

    /// <summary>Called from V55Tick's caller each flee frame: seen (a Thrall turns Suspicious), chased (the first chase).</summary>
    void ThreatTick(float d)
    {
        if (_stSeenCd > 0f) _stSeenCd -= d;
        if (_stSearchCd > 0f) _stSearchCd -= d;
        bool chased = false;
        int busy = 0;
        foreach (var e in AllEnemies)
        {
            if (!IsInstanceValid(e) || e.Dormant) continue;
            var s = e.State;
            _prevState.TryGetValue(e, out var was);
            if (s == AiState.Suspicious && was != AiState.Suspicious && e.Def.IsThrall && !e.OnGuardDuty && _stSeenCd <= 0f)
            { _stSeenCd = 1.5f; StingsSeen++; AudioHooks.Play("sting_seen"); }
            if (s == AiState.Chase && !e.OnGuardDuty) chased = true;
            if (e.Def.IsThrall && s is AiState.Windup or AiState.Strike && !(e.Kind == EnemyAI.ThrallKind.PackHunter && e.HasToken == false)) busy++;
            _prevState[e] = s;
        }
        if (chased && !_wasChased) { StingsChase++; AudioHooks.Play("sting_chase"); }
        _wasChased = chased;
        if (busy > AttackToken.MaxConcurrent) AttackToken.MaxConcurrent = busy;
    }

    // ================================================================== saves
    void OnCheckpointAutoSave(PrologueDirector _) => AutoSaveNow();
    public void AutoSaveNow()
    {
        if (!Active || Phase != RunPhase.Flee) return;
        if (SaveSystem.AutoSave(this)) { Toasts.Show(Toasts.Kind.Saving); Toasts.Show(Toasts.Kind.Checkpoint); }
    }

    void ApplyPendingLoad()
    {
        var s = SaveSystem.Pending;
        SaveSystem.Pending = null;
        if (s == null) return;
        Remiris.Systems.SaveV2.AfterRead(s);   // lifts an older save to v2 before its flags load
        if (System.Enum.TryParse<Difficulty>(s.Difficulty, out var diff)) StealthTuning.Mode = diff;
        if (s.Phase == "campaign")
        {   // [DRAFT - Claude] campaign: resume at the saved chapter start
            StoryFlags.Load(s.Flags);
            var kid = FindChild();
            if (kid == null) return;
            Remiris.Story.Campaign.Begin(GetParent(), kid, s.Checkpoint);
            Loads++;
            return;
        }
        bool fest = s.Phase == "festival";
        Start(intro: s.Phase == "cutscene", festival: fest);   // a save made mid-cutscene replays the cutscene
        if (!Active) return;
        StoryFlags.Load(s.Flags);
        PublicSpareBeat.SyncLoaded(this);
        PlayTime = s.PlayTime;
        if (s.Phase == "flee")
        {
            if (Checkpoints.ContainsKey(s.Checkpoint)) LastCheckpoint = s.Checkpoint;
            HitsLeft = Mathf.Clamp(s.HitsLeft, 1, StealthTuning.ChildMaxHits);
            for (int i = 0; i < s.Rocks; i++) Child.Inventory.TryAdd(ItemDatabase.Create(ItemDatabase.DebrisRock));
            if (s.HasBlade) { Child.Inventory.TryAdd(ItemDatabase.Create(ItemDatabase.GuardBlade)); if (Corpse != null && IsInstanceValid(Corpse)) Corpse.Take(); }
        }
        Remiris.Shared.SaveFlags.EarlyPowers = s.EarlyPowers;   // v6 cult-path hook
        PlaythroughSeed.Restore(s.SeedHex, PlaythroughSeed.ParseMap(s.SeedResolved), (s.SeedOverrides ?? "").Split(',', System.StringSplitOptions.RemoveEmptyEntries), s.SeedSource);
        Child.RespawnAt(new Vector3(s.X, s.Y, s.Z) + Vector3.Up * 0.05f, s.Yaw);
        Loads++;
        Child.Post($"Loaded {(s.Slot == SaveSystem.Checkpoint ? "the checkpoint" : s.Slot.Replace("slot", "slot "))} - {s.Location}");
    }
    public static int Loads { get; private set; }
}
