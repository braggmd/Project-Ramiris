using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>
/// The campaign after the Festival: Lockdown Day 1, then Acts 1-5 and an ending (offload §6 frame, LOCKED; every word and
/// encounter is [DRAFT - Claude], see <see cref="StoryDraft"/>). All of it runs in the Lumen Ring plaza, which stands in for
/// every cell until the real districts exist. Each chapter autosaves at its start (choke points restart just before the
/// action, WF3). Story flags are the interface: campaign.* keys are [GUESS] keys, listed in the build plan doc.
/// </summary>
public partial class Campaign : Node3D
{
    public static readonly string[] Order = { "lockdown", "1.1", "1.2", "1.3", "2.1", "2.2", "3", "4", "5", "end" };
    public const string FlagChapter = "campaign.chapter.";
    public const string FlagPriestDead = "campaign.priest.dead.";
    public const string FlagPriestSpared = "campaign.priest.spared.";
    public const string FlagTrial = "campaign.trial.";
    public const string FlagGrammar = "campaign.grammar.";
    public const string FlagEnding = "campaign.ending.";
    public const int GrammarFragments = 10;

    public static Campaign Instance { get; private set; }
    public static string PendingChapter;
    public string Chapter { get; private set; } = "";
    public string Objective { get; private set; } = "";
    public string Ending { get; private set; } = "";
    public bool Finished { get; private set; }
    public int Deaths { get; private set; }
    public int SealIntegrity { get; private set; } = 100;
    public float DefendGate { get; private set; }
    public readonly List<EnemyAI> Enemies = new();
    public StoryUi Ui { get; private set; }

    PlayerController _kid;
    Node _root;
    int _gen;
    bool _skip, _died;
    float _huntT;
    Vector3 _gatePos;
    readonly List<Node3D> _markers = new();

    // ------------------------------------------------------------------ entry points
    public static Campaign Begin(Node root, PlayerController kid, string chapter)
    {
        if (Instance != null && IsInstanceValid(Instance)) Instance.Shutdown();
        var pd = PrologueDirector.Instance;
        if (pd != null && IsInstanceValid(pd) && pd.Active) pd.Stop(true);
        var c = new Campaign { Name = "Campaign", _kid = kid, _root = root };
        root.AddChild(c);
        c.RunFrom(System.Array.IndexOf(Order, chapter) < 0 ? "1.1" : chapter);
        return c;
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
        if (Instance == this) Instance = null;
        _gen++;
        if (_kid != null && IsInstanceValid(_kid)) { _kid.DeathOverride = null; _kid.CutsceneLock = false; }
    }

    public void Shutdown() { _gen++; ClearEnemies(); ClearMarkers(); LockdownDay1.Instance?.QueueFree(); QueueFree(); }

    public override void _Ready()
    {
        Ui = new StoryUi();
        AddChild(Ui);
        if (_kid != null) _kid.DeathOverride = OnKidDied;
    }

    bool OnKidDied()
    {
        if (!Fighting) return false;   // outside a fight the normal respawn runs
        _died = true; Deaths++;
        return true;
    }

    bool Fighting;
    bool Alive(int g) => g == _gen && IsInstanceValid(this) && IsInsideTree();

    /// <summary>Tests and F2: finish the current objective as if the player did it.</summary>
    public void DebugComplete() => _skip = true;

    async void RunFrom(string chapter)
    {
        int g = ++_gen;
        await Frame();
        for (int i = System.Array.IndexOf(Order, chapter); i >= 0 && i < Order.Length; i++)
        {
            if (!Alive(g)) return;
            Chapter = Order[i];
            StoryFlags.Set(FlagChapter + Chapter);
            Autosave();
            await Play(Chapter, g);
        }
        if (Alive(g)) Finished = true;
    }

    async Task Play(string ch, int g)
    {
        switch (ch)
        {
            case "lockdown": await Lockdown(g); break;
            case "1.1": await Act1Errands(g); break;
            case "1.2": await Act1Awakening(g); break;
            case "1.3": await Act1Cascade(g); break;
            case "2.1": await Act2Crane(g); break;
            case "2.2": await Act2Assault(g); break;
            case "3": await Act3Board(g); break;
            case "4": await Act4Seal(g); break;
            case "5": await Act5Door(g); break;
            case "end": await EndingCards(g); break;
        }
    }

    // ------------------------------------------------------------------ chapters
    async Task Lockdown(int g)
    {
        SetChild(true);
        var ld = LockdownDay1.Begin(_root, _kid);
        ld.CampaignOwned = true;
        while (Alive(g) && IsInstanceValid(ld) && !(ld.Phase == LockdownDay1.DayPhase.Ended && !ld.CardOpen))
        {
            if (_skip) { _skip = false; ld.ForceEnd(LockdownDay1.FlagNone); }
            await Frame();
        }
        if (IsInstanceValid(ld)) ld.QueueFree();
    }

    public static string Household()
    {
        foreach (var k in new[] { "household.brin", "household.pell", "household.rook", LockdownDay1.FlagNomad, LockdownDay1.FlagNone })
            if (StoryFlags.Has(k)) return k;
        return LockdownDay1.FlagNone;
    }

    async Task Act1Errands(int g)
    {
        SetChild(true);
        Place(Center + new Vector3(2f, 0f, 30f));
        await Card(g, "1.1." + Household());
        await Card(g, "1.1.objective");
        var drops = new[] { GatePoint("Sign_Citadel", 9f), GatePoint("Sign_Crown", 9f), GatePoint("Sign_Dustveil", 9f) };
        await Collect(g, drops, "Errands: deliver the parcels", new Color("#F2C26B"));
        if (!Alive(g)) return;
        await Card(g, "1.1.seasons");
        SetChild(false);
    }

    async Task Act1Awakening(int g)
    {
        SetChild(false);
        await Card(g, "1.2.intro");
        Place(Center + new Vector3(2f, 0f, 24f));
        await Reach(g, Center + Vector3.Up * DaisTop, DaisTop > 0f ? 8.5f : 4f, StoryDraft.Get("1.2.objective_core").Body, new Color("#9FD8FF"));
        if (!Alive(g)) return;
        StoryFlags.Set("campaign.awakened");
        await Card(g, "1.2.awaken");
        await Card(g, "1.2.objective_fight");
        await Fight(g, "Threads of Power: put down the Thralls", () => new[]
        {
            Spawn("thrall", Center + new Vector3(8f, 0, -6f)), Spawn("thrall", Center + new Vector3(-8f, 0, -6f)),
            Spawn("thrall", Center + new Vector3(0f, 0, -10f)),
        });
        await Card(g, "1.2.done");
    }

    async Task Act1Cascade(int g)
    {
        SetChild(false);
        await Card(g, "1.3.intro");
        await Card(g, "1.3.objective");
        await Survive(g, Constants.CampaignCascadeSeconds, "The Second Cascade: hold the plaza", i =>
            Spawn(i % 3 == 2 ? "thrall_pack" : "thrall", Ring(i * 1.7f, 24f)));
        if (!Alive(g)) return;
        await Fight(g, "The Second Cascade: bring down the Warden", () => new[]
        {
            Boss("thrall_warden", Ring(0.5f, 14f), "Warden", 1f), Spawn("thrall_pack", Ring(0.9f, 16f)), Spawn("thrall_pack", Ring(0.1f, 16f)),
        });
        await Card(g, "1.3.done");
    }

    async Task Act2Crane(int g)
    {
        SetChild(false);
        await Card(g, "2.1.intro");
        await Card(g, "2.1.objective");
        var gate = GatePoint("Sign_Veinworks", 6f);
        await Reach(g, gate + (Center - gate).Normalized() * 10f, 4f, "Smoke on the Crane Line: go to the Veinworks gate", new Color("#E05050"));
        await PriestFight(g, "veyl", gate, allowSpare: false);
        await Card(g, "2.1.priest_down");
    }

    async Task Act2Assault(int g)
    {
        SetChild(false);
        await Card(g, "2.2.intro");
        await Card(g, "2.2.objective");
        var gate = GatePoint("Sign_Citadel", 6f);
        while (Alive(g))
        {
            bool held = await Defend(g, gate, "The Assault: hold the Citadel gate");
            if (held || !Alive(g)) break;
            await Card(g, "2.2.fail");
        }
        await Card(g, "2.2.done");
    }

    async Task Act3Board(int g)
    {
        SetChild(false);
        if (!StoryFlags.Has("campaign.board.seen")) { await Card(g, "3.intro"); StoryFlags.Set("campaign.board.seen"); }
        await Card(g, "3.board");
        var hunts = new (string id, string sign)[] { ("orrin", "Sign_Dustveil"), ("maud", "Sign_Warrenrow"), ("ilse", "Sign_Crown"), ("bram", "Sign_Processional") };
        var bell = GatePoint("Sign_Citadel", 14f);
        while (Alive(g))
        {
            ClearMarkers();
            var spots = new List<(Node3D m, string kind, int idx)>();
            for (int i = 0; i < hunts.Length; i++)
                if (!PriestResolved(hunts[i].id)) spots.Add((Marker(GatePoint(hunts[i].sign, 10f), new Color("#E05050"), StoryDraft.Priests.First(p => p.Id == hunts[i].id).Name), "hunt", i));
            for (int i = 0; i < StoryDraft.Trials.Length; i++)
                if (!StoryFlags.Has(FlagTrial + i)) spots.Add((Marker(TrialStart(i), new Color("#F2C94C"), StoryDraft.Trials[i]), "trial", i));
            for (int i = 0; i < GrammarFragments; i++)
                if (!StoryFlags.Has(FlagGrammar + i)) spots.Add((Marker(GrammarPoint(i), new Color("#7FB8FF"), "", 0.35f), "grammar", i));
            spots.Add((Marker(bell, new Color("#FFFFFF"), "Citadel bell"), "bell", 0));
            Objective = $"The Open Board: priests {PriestsDown()}/6 · trials {TrialsDone()}/7 · Field Grammar {GrammarPct()}%";
            // free roam until the player walks into something
            (Node3D m, string kind, int idx) hit = default;
            while (Alive(g) && hit.m == null)
            {
                if (_skip) { _skip = false; hit = spots.Last(); break; }
                foreach (var s in spots)
                {
                    float r = s.kind == "grammar" ? 1.6f : 2.4f;
                    if (Flat(s.m.GlobalPosition - _kid.GlobalPosition) > r) continue;
                    if (s.kind == "grammar") { hit = s; break; }
                    Ui.Prompt = s.kind == "bell" ? "[E] Ring the bell" : s.kind == "trial" ? "[E] Start the trial" : "[E] Confront the priest";
                    if (Input.IsActionJustPressed(InputActions.Use)) { hit = s; break; }
                }
                if (hit.m == null && spots.All(s => Flat(s.m.GlobalPosition - _kid.GlobalPosition) > 2.4f)) Ui.Prompt = "";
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
                    break;
                case "trial": await Trial(g, hit.idx); break;
                case "hunt":
                    var (id, sign) = hunts[hit.idx];
                    await Card(g, "3.priest." + id);
                    await PriestFight(g, id, GatePoint(sign, 4f), allowSpare: true);
                    break;
                case "bell":
                    int pick = await Card(g, "3.lever", "Ring it (start Act 4)", "Not yet");
                    if (pick == 0) { ClearMarkers(); return; }
                    break;
            }
        }
    }

    async Task Act4Seal(int g)
    {
        SetChild(false);
        int spared = StoryDraft.Priests.Count(p => StoryFlags.Has(FlagPriestSpared + p.Id));
        int alive = StoryDraft.Priests.Count(p => p.Id != "cassius" && !PriestResolved(p.Id));
        SealIntegrity = Mathf.Clamp(100 - spared * Constants.CampaignSealPerSpared - alive * Constants.CampaignSealPerAlive, 0, 100);
        await Card(g, "4.intro");
        if (spared > 0)
        {   // LOCKED (Oriid 11/30): spared priests die in the Act 4 seal-break
            foreach (var p in StoryDraft.Priests.Where(p => StoryFlags.Has(FlagPriestSpared + p.Id))) StoryFlags.Set(FlagPriestDead + p.Id);
            await Card(g, "4.spared_die");
        }
        await Card(g, "4.objective");
        await Fight(g, "The Seal Clock: break Wade Merrick's line", () =>
        {
            var list = new List<EnemyAI> { Boss("thrall_hulk", Ring(0.2f, 12f), "Wade Merrick", Constants.CampaignMerrickHealthMult) };
            for (int i = 0; i < 3; i++) list.Add(Spawn("cultist", Ring(1f + i * 1.9f, 16f)));
            for (int i = 0; i < 2; i++) list.Add(Spawn("beast", Ring(2.5f + i * 2.1f, 18f)));
            return list.ToArray();
        });
        StoryFlags.Set("campaign.merrick.down");
        await Card(g, "4.done");
    }

    async Task Act5Door(int g)
    {
        SetChild(false);
        await Card(g, "5.intro");
        await Card(g, "5.objective");
        await PriestFight(g, "cassius", Center + new Vector3(0, DaisTop, -3f), allowSpare: false);
    }

    async Task EndingCards(int g)
    {
        Ending = EndingFor(PriestsDown(), TrialsDone(), GrammarPct());
        StoryFlags.Set(FlagEnding + Ending);
        var tally = $"\n\nCult leaders down {PriestsDown()}/6   King's Trials {TrialsDone()}/7   Field Grammar {GrammarPct()}%";
        await Card(g, "end." + Ending, tally);
        if (Ending != "bad") await Card(g, "epilogue");
        await Card(g, "credits");
    }

    /// <summary>The LOCKED ending matrix (canon §9, offload §2.4). Cassius always falls at the Act 5 door.
    /// Best: Trials 100% and Grammar 100%. Good: Cult destroyed and (Trials 80%+ or Grammar 60%+). Temp: 1-3 leaders alive and
    /// the same bars. Bad: anything else.</summary>
    public static string EndingFor(int leadersDown, int trials, int grammarPct)
    {
        bool bars = trials * 100 >= 80 * 7 || grammarPct >= 60;
        int alive = 6 - leadersDown;
        if (trials >= 7 && grammarPct >= 100) return "best";
        if (alive == 0 && bars) return "good";
        if (alive is >= 1 and <= 3 && bars) return "temp";
        return "bad";
    }

    public static int PriestsDown() => StoryDraft.Priests.Count(p => StoryFlags.Has(FlagPriestDead + p.Id));
    public static int TrialsDone() => Enumerable.Range(0, 7).Count(i => StoryFlags.Has(FlagTrial + i));
    public static int GrammarPct() => Enumerable.Range(0, GrammarFragments).Count(i => StoryFlags.Has(FlagGrammar + i)) * 100 / GrammarFragments;
    static bool PriestResolved(string id) => StoryFlags.Has(FlagPriestDead + id) || StoryFlags.Has(FlagPriestSpared + id);

    // ------------------------------------------------------------------ objective helpers
    async Task<int> Card(int g, string key, params string[] options) => await CardText(g, key, "", options);
    async Task<int> Card(int g, string key, string extra) => await CardText(g, key, extra);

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

    async Task Collect(int g, Vector3[] pts, string objective, Color col)
    {
        ClearMarkers();
        var left = pts.Select(p => Marker(p, col, "")).ToList();
        while (Alive(g) && left.Count > 0)
        {
            Objective = $"{objective} ({pts.Length - left.Count}/{pts.Length})";
            if (_skip) { _skip = false; break; }
            var near = left.FirstOrDefault(m => Flat(m.GlobalPosition - _kid.GlobalPosition) < 2.2f);
            if (near != null) { left.Remove(near); near.QueueFree(); _markers.Remove(near); Remiris.Audio.AudioHooks.Play("pickup"); }
            await Frame();
        }
        ClearMarkers();
    }

    async Task Fight(int g, string objective, System.Func<EnemyAI[]> spawn)
    {
        var start = _kid.GlobalPosition;
        while (Alive(g))
        {
            Objective = objective;
            ClearEnemies();
            var wave = spawn();
            Fighting = true; _died = false;
            while (Alive(g) && !_died && Enemies.Any(e => IsInstanceValid(e) && !e.Health.IsDead))
            {
                if (_skip) { _skip = false; foreach (var e in Enemies.Where(IsInstanceValid)) e.Health.Damage(1e6f); break; }
                Objective = $"{objective} ({Enemies.Count(e => IsInstanceValid(e) && !e.Health.IsDead)} left)";
                await Frame();
            }
            Fighting = false;
            if (!_died) break;
            await Retry(g, start);
        }
        ClearEnemies();
    }

    async Task Survive(int g, float seconds, string objective, System.Func<int, EnemyAI> spawnOne)
    {
        var start = _kid.GlobalPosition;
        while (Alive(g))
        {
            ClearEnemies();
            Fighting = true; _died = false;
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
            Fighting = false;
            if (!_died) break;
            await Retry(g, start);
        }
        ClearEnemies();
    }

    /// <summary>Beasts walk at the gate; each one that touches it chips the gate. True if the gate held.</summary>
    async Task<bool> Defend(int g, Vector3 gate, string objective)
    {
        ClearEnemies(); ClearMarkers();
        Marker(gate, new Color("#FFFFFF"), "Citadel gate");
        DefendGate = 100f; _gatePos = gate;
        Fighting = true; _died = false;
        float t = 0f, next = 0f; int n = 0; bool held = true;
        var outward = (gate - Center).Normalized();
        var right = outward.Cross(Vector3.Up);
        while (Alive(g) && t < Constants.CampaignDefendSeconds)
        {
            if (_skip) { _skip = false; break; }
            if (_died) { _died = false; _kid.RespawnAt(gate - outward * 4f + Vector3.Up * 0.05f, 0f); }
            float d = (float)GetProcessDeltaTime();
            t += d; next -= d;
            if (next <= 0f && Enemies.Count(e => IsInstanceValid(e) && !e.Health.IsDead) < Constants.CampaignWaveCap)
            {
                var from = Center - outward * 30f + right * ((n % 5) - 2) * 4f;
                var e = Spawn(n % 4 == 3 ? "cultist" : "beast", from);
                if (n % 4 != 3) { e.Tag = "gate"; Callable.From(() => { if (IsInstanceValid(e)) e.DebugGoTo(gate); }).CallDeferred(); }
                n++; next = Constants.CampaignWaveEvery;
            }
            foreach (var e in Enemies.Where(e => IsInstanceValid(e) && !e.Health.IsDead).ToList())
                if (Flat(e.GlobalPosition - gate) < 2.5f) { DefendGate -= Constants.CampaignGateHitPerBeast; e.Health.Damage(1e6f); }
            if (DefendGate <= 0f) { held = false; break; }
            Objective = $"{objective} · gate {Mathf.Max(0, DefendGate):0}% · {Mathf.CeilToInt(Constants.CampaignDefendSeconds - t)} s";
            await Frame();
        }
        Fighting = false;
        ClearEnemies(); ClearMarkers();
        return held;
    }

    async Task PriestFight(int g, string id, Vector3 at, bool allowSpare)
    {
        var p = StoryDraft.Priests.First(x => x.Id == id);
        var start = _kid.GlobalPosition;
        while (Alive(g))
        {
            ClearEnemies();
            var boss = Boss("cultist", at, p.Name, id == "cassius" ? Constants.CampaignCassiusHealthMult : Constants.CampaignPriestHealthMult);
            for (int i = 0; i < (id == "cassius" ? 3 : 2); i++) Spawn(i == 2 ? "beast" : "cultist", at + new Vector3(i * 3f - 1.5f, 0f, 2.5f));
            Fighting = true; _died = false;
            bool spareOffered = false;
            while (Alive(g) && !_died && IsInstanceValid(boss) && !boss.Health.IsDead)
            {
                if (_skip) { _skip = false; boss.Health.Damage(1e6f); break; }
                Objective = $"{p.Name}, {p.Post}";
                if (allowSpare && !spareOffered && boss.Health.Current <= boss.Health.MaxHealth * 0.25f)
                {
                    spareOffered = true;
                    boss.Freeze_(true);
                    int pick = await Card(g, "3.priest_down", "Finish it", "Spare the priest");
                    if (pick == 1) { StoryFlags.Set(FlagPriestSpared + id); boss.QueueFree(); await Card(g, "3.priest_spared"); break; }
                    boss.Health.Damage(1e6f);
                    break;
                }
                await Frame();
            }
            Fighting = false;
            if (_died) { await Retry(g, start); continue; }
            break;
        }
        if (!StoryFlags.Has(FlagPriestSpared + id)) StoryFlags.Set(FlagPriestDead + id);
        ClearEnemies();
    }

    async Task Trial(int g, int i)
    {
        await Card(g, "3.trial");
        var course = TrialCourse(i);
        float limit = Constants.CampaignTrialSeconds;
        float t = 0f; int idx = 0;
        ClearMarkers();
        var ring = Marker(course[0], new Color("#F2C94C"), "1");
        while (Alive(g) && idx < course.Length && t < limit)
        {
            if (_skip) { _skip = false; idx = course.Length; break; }
            t += (float)GetProcessDeltaTime();
            if (Flat(course[idx] - _kid.GlobalPosition) < 2.4f)
            {
                idx++;
                Remiris.Audio.AudioHooks.Play("pickup");
                ring.QueueFree(); _markers.Remove(ring);
                if (idx < course.Length) ring = Marker(course[idx], new Color("#F2C94C"), (idx + 1).ToString());
            }
            Objective = $"{StoryDraft.Trials[i]}: ring {Mathf.Min(idx + 1, course.Length)}/{course.Length} · {Mathf.Max(0f, limit - t):0.0} s";
            await Frame();
        }
        ClearMarkers();
        if (idx >= course.Length) { StoryFlags.Set(FlagTrial + i); await Card(g, "3.trial_done"); }
        else await Card(g, "3.trial_fail");
    }

    async Task Retry(int g, Vector3 at)
    {
        ClearEnemies();
        await Card(g, "retry.down");
        _kid.RespawnAt(at + Vector3.Up * 0.05f, _kid.Rotation.Y);
        _died = false;
    }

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

    Vector3 TrialStart(int i) => Clear(Ring(i * Mathf.Tau / 7f + 0.2f, 20f));

    Vector3[] TrialCourse(int i)
    {
        float a0 = i * Mathf.Tau / 7f + 0.2f, dir = i % 2 == 0 ? 1f : -1f;
        return Enumerable.Range(1, 5).Select(k => Clear(Ring(a0 + dir * k * 0.42f, 20f + (k % 2 == 0 ? 8f : -6f)))).ToArray();
    }

    Vector3 GrammarPoint(int i) => Clear(Ring(i * 2.39996f + 0.7f, 10f + (i * 7 % 23)));

    /// <summary>Nudge a ground point out of fountains, crates and posts: a 0.7 m sphere at chest height must hit nothing.</summary>
    Vector3 Clear(Vector3 p)
    {
        var space = GetWorld3D()?.DirectSpaceState;
        if (space == null) return p;
        var shape = new SphereShape3D { Radius = 0.7f };
        var q = new PhysicsShapeQueryParameters3D { Shape = shape, CollideWithAreas = false };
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

    void Place(Vector3 feet) { if (_kid != null && IsInstanceValid(_kid)) _kid.RespawnAt(feet + Vector3.Up * 0.05f, 0f); }

    void SetChild(bool on)
    {
        if (!_homeSet && _kid != null) { _home = _kid.GlobalPosition; _homeSet = true; }
        if (_kid != null && IsInstanceValid(_kid)) _kid.SetChildMode(on);
    }

    void Lock(bool on)
    {
        if (_kid == null || !IsInstanceValid(_kid)) return;
        _kid.CutsceneLock = on;
        Input.MouseMode = on || !_kid.CanCapture ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
    }

    EnemyAI Spawn(string def, Vector3 at)
    {
        var e = EnemyAI.Spawn(_root, def, at.Y > 0.5f ? at : Clear(at), 0f, tag: "campaign");
        Enemies.Add(e);
        if (EnemyDefs.Get(def).IsThrall)
            e.OnAttackLanded += (en, _) =>
            {
                if (_kid == null || !IsInstanceValid(_kid)) return;
                var to = _kid.GlobalPosition - en.GlobalPosition; to.Y = 0f;
                float dmg = en.Kind == EnemyAI.ThrallKind.Hulk ? Constants.CampaignHulkHit : Constants.CampaignThrallHit;
                _kid.TakeHit(dmg, to.Normalized() * 6f + Vector3.Up * 2f, en);
            };
        if (_kid != null) Callable.From(() => { if (IsInstanceValid(e) && IsInstanceValid(_kid)) e.DebugGoTo(_kid.GlobalPosition); }).CallDeferred();
        return e;
    }

    EnemyAI Boss(string def, Vector3 at, string name, float healthMult)
    {
        var e = Spawn(def, at);
        e.AddChild(new Label3D
        {
            Text = name,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 44,
            PixelSize = 0.004f,
            OutlineSize = 10,
            Position = new Vector3(0, EnemyDefs.Get(def).Height + 0.7f, 0),
            Modulate = new Color(1f, 0.75f, 0.6f),
        });
        Callable.From(() =>
        {
            if (!IsInstanceValid(e)) return;
            e.Health.MaxHealth *= healthMult;
            e.Health.Heal(e.Health.MaxHealth);
        }).CallDeferred();
        return e;
    }

    void ClearEnemies()
    {
        foreach (var e in Enemies) if (IsInstanceValid(e)) e.QueueFree();
        Enemies.Clear();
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

    public override void _Process(double delta)
    {
        // campaign enemies are an army on the hunt: they always know roughly where the player is (stealth is the Festival's)
        _huntT -= (float)delta;
        if (Fighting && _huntT <= 0f && _kid != null && IsInstanceValid(_kid))
        {
            _huntT = 0.5f;
            foreach (var e in Enemies)
            {
                if (!IsInstanceValid(e) || e.Health.IsDead) continue;
                if (e.Tag == "gate")
                {   // beasts march on the gate and only turn on the player when he is in their way
                    if (e.State is not (AiState.Chase or AiState.Windup or AiState.Strike or AiState.Recover or AiState.Circle or AiState.Approach)) e.DebugGoTo(_gatePos);
                    continue;
                }
                e.Sense.Awareness = 1f; e.Sense.LastKnown = _kid.GlobalPosition; e.Sense.HasLastKnown = true;
                if (e.State is AiState.Idle or AiState.Patrol or AiState.Suspicious or AiState.GiveUp) e.DebugGoTo(_kid.GlobalPosition);
            }
        }
        if (Ui != null) Ui.ObjectiveText = Objective == "" ? "" : Objective;
    }

    void Autosave()
    {
        if (_kid == null || !IsInstanceValid(_kid)) return;
        if (SaveSystem.SaveCampaign(Chapter, _kid)) Remiris.UI.Toasts.Show(Remiris.UI.Toasts.Kind.Saving);
    }
}

/// <summary>The campaign's card, objective line and prompt. Cards carry the [DRAFT - Claude] tag.</summary>
public partial class StoryUi : CanvasLayer
{
    public int Choice = -1;
    public bool CardOpen => _panel.Visible;
    public string CardTitle => _title.Text;
    public string CardBody => _body.Text;
    public string ObjectiveText { get => _objective.Text; set => _objective.Text = value; }
    public string Prompt { get => _prompt.Text; set => _prompt.Text = value; }
    PanelContainer _panel;
    Label _title, _body, _objective, _prompt;
    VBoxContainer _buttons;

    public override void _Ready()
    {
        Layer = 41;
        _panel = new PanelContainer { Visible = false };
        var box = new StyleBoxFlat { BgColor = new Color(0.06f, 0.06f, 0.08f, 0.95f), BorderColor = new Color("#C9A44A") };
        box.SetBorderWidthAll(2); box.SetContentMarginAll(22); box.SetCornerRadiusAll(6);
        _panel.AddThemeStyleboxOverride("panel", box);
        _panel.SetAnchorsPreset(Control.LayoutPreset.Center);
        _panel.OffsetLeft = -360; _panel.OffsetRight = 360; _panel.OffsetTop = -190; _panel.OffsetBottom = 190;
        AddChild(_panel);
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 12);
        _panel.AddChild(col);
        _title = L(28, new Color(1f, 0.92f, 0.75f));
        _body = L(19, new Color(0.9f, 0.9f, 0.87f));
        _body.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _body.CustomMinimumSize = new Vector2(660, 0);
        var tag = L(13, new Color(0.75f, 0.58f, 0.3f));
        tag.Text = StoryDraft.Tag;
        _buttons = new VBoxContainer();
        _buttons.AddThemeConstantOverride("separation", 6);
        col.AddChild(_title); col.AddChild(_body); col.AddChild(tag); col.AddChild(_buttons);
        _objective = L(18, new Color(1f, 0.9f, 0.65f));
        _objective.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _objective.OffsetLeft = -420; _objective.OffsetRight = 420; _objective.OffsetTop = 52; _objective.OffsetBottom = 82;
        _objective.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(_objective);
        _prompt = L(20, new Color(1f, 0.95f, 0.85f));
        _prompt.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        _prompt.OffsetTop = -170; _prompt.OffsetBottom = -140; _prompt.OffsetLeft = -400; _prompt.OffsetRight = 400;
        _prompt.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(_prompt);
    }

    static Label L(int size, Color c)
    {
        var l = new Label();
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", c);
        l.AddThemeColorOverride("font_outline_color", Colors.Black);
        l.AddThemeConstantOverride("outline_size", 4);
        return l;
    }

    public void Open(string title, string body, string[] options)
    {
        Choice = -1;
        _title.Text = title; _body.Text = body;
        foreach (var c in _buttons.GetChildren()) c.QueueFree();
        for (int i = 0; i < options.Length; i++)
        {
            int idx = i;
            var b = new Button { Text = $"{i + 1}. {options[i]}", Alignment = HorizontalAlignment.Left };
            b.AddThemeFontSizeOverride("font_size", 19);
            b.Pressed += () => Choice = idx;
            _buttons.AddChild(b);
            if (i == 0) Callable.From(() => { if (IsInstanceValid(b)) b.GrabFocus(); }).CallDeferred();
        }
        _panel.Visible = true;
    }

    public void Close() { _panel.Visible = false; }

    public override void _Input(InputEvent e)
    {
        if (!_panel.Visible || e is not InputEventKey { Pressed: true, Echo: false } k) return;
        int idx = k.PhysicalKeycode switch { Key.Key1 => 0, Key.Key2 => 1, Key.Key3 => 2, Key.E => -2, _ => -1 };
        if (idx == -2) idx = 0;
        if (idx >= 0 && idx < _buttons.GetChildCount()) { Choice = idx; GetViewport().SetInputAsHandled(); }
    }
}
