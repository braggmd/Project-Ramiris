using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Godot;

namespace Remiris.Systems;

/// <summary>
/// One boss fight as read from the schema-v2 "fight" block of data/bosses/&lt;id&gt;.json (Boss fights v1, systems thread
/// 12/02, DRAFT). For the Celestial, pass the tier ("tier2" or "tier3") to read tier2Moves/tier2Phases.
/// </summary>
public sealed class FightPlan
{
    public sealed record Move(string Id, string Name, string Kind, float Windup, float Active, float Recover, float Damage, float Range,
        float Cooldown, int FromStage, bool Unblockable, string TellSight, string TellSound);
    public sealed record Phase(int Stage, string Trigger, string Ward, string AddMove, string[] Also, string Bark, string ArenaChange,
        float HealthTo, Dictionary<string, string> WardIf);

    public string BossId = "", Part = "";
    public readonly List<Move> Moves = new();
    public readonly List<Phase> Phases = new();
    public float RangeMin = 2f, RangeMax = 5f, Aggression = 0.5f;
    public int AttackTokens = 1;
    public bool Stationary, Silent;
    public string DuringReform = "";
    /// <summary>Boss heal per re-form wait read from the duringReform text ("rings a bell that heals 5%").</summary>
    public float ReformHeal;
    public sealed record Hook(string Id, int Count, string Does);
    public readonly List<Hook> Hooks = new();
    /// <summary>Trial of Kindness: this many landed casts of <see cref="HealPower"/> calm it (pass); killing it fails.</summary>
    public int HealCasts;
    public string HealPower = "";
    public bool KillFails;
    /// <summary>Health fraction where the fight stops for a story beat, and what it is: "spare" (Wade kneels), "finisher"
    /// (Cassius stops and says the player's name), "stalemate" (Celestial tier 3), "walk_away" (Wade's first meeting).</summary>
    public float StopAt = -1f;
    public string StopKind = "";
    public float StopPause;
    /// <summary>The last move fires when health reaches 0 (Celestial tier 2 pull_down).</summary>
    public string AtZeroMove = "";

    public const string Folder = "res://data/bosses/";

    public static FightPlan Load(string bossId, List<string> errs, string part = "", string meeting = "")
    {
        string path = Folder + bossId + ".json";
        if (!Godot.FileAccess.FileExists(path)) { errs.Add($"fight {bossId}: no file"); return null; }
        return Parse(bossId, Godot.FileAccess.GetFileAsString(path), errs, part, meeting);
    }

    public static FightPlan Parse(string bossId, string json, List<string> errs, string part = "", string meeting = "")
    {
        var plan = new FightPlan { BossId = bossId, Part = part };
        string where = part.Length > 0 ? $"fight {bossId} ({part})" : $"fight {bossId}";
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            if (!doc.RootElement.TryGetProperty("fight", out var f)) { errs.Add(where + ": no \"fight\" block"); return null; }
            string movesKey = part.Length > 0 ? part + "Moves" : "moves", phasesKey = part.Length > 0 ? part + "Phases" : "phases";
            if (!f.TryGetProperty(movesKey, out var ms) || ms.ValueKind != JsonValueKind.Array) { errs.Add($"{where}: no \"{movesKey}\""); return null; }
            foreach (var m in ms.EnumerateArray())
            {
                float N(string k, float d = 0f) => m.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetSingle() : d;
                string S(string k) => m.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
                string sight = "", sound = "";
                if (m.TryGetProperty("tell", out var t) && t.ValueKind == JsonValueKind.Object)
                {
                    if (t.TryGetProperty("sight", out var a)) sight = a.GetString() ?? "";
                    if (t.TryGetProperty("sound", out var b)) sound = b.GetString() ?? "";
                }
                bool unb = m.TryGetProperty("unblockable", out var u) && u.ValueKind == JsonValueKind.True;
                plan.Moves.Add(new Move(S("id"), S("name"), S("kind"), N("windup"), N("active"), N("recover"), N("damage"), N("range"),
                    N("cooldown", 0f), (int)N("fromStage"), unb, sight, sound));
            }
            if (f.TryGetProperty(phasesKey, out var ps) && ps.ValueKind == JsonValueKind.Array)
                foreach (var p in ps.EnumerateArray())
                {
                    string S(string k) => p.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
                    var also = p.TryGetProperty("also", out var al) && al.ValueKind == JsonValueKind.Array ? al.EnumerateArray().Select(x => x.GetString()).ToArray() : Array.Empty<string>();
                    var wardIf = new Dictionary<string, string>();
                    if (p.TryGetProperty("wardIf", out var wi) && wi.ValueKind == JsonValueKind.Object) foreach (var kv in wi.EnumerateObject()) wardIf[kv.Name] = kv.Value.GetString();
                    float healthTo = p.TryGetProperty("healthTo", out var ht) && ht.ValueKind == JsonValueKind.Number ? ht.GetSingle() : -1f;
                    plan.Phases.Add(new Phase(p.TryGetProperty("stage", out var st) ? st.GetInt32() : plan.Phases.Count, S("trigger"), S("ward"), S("addMove"), also, S("bark"), S("arenaChange"), healthTo, wardIf));
                }
            if (f.TryGetProperty("ai", out var ai) && ai.ValueKind == JsonValueKind.Object)
            {
                if (ai.TryGetProperty("preferredRange", out var pr) && pr.ValueKind == JsonValueKind.Array && pr.GetArrayLength() == 2)
                { plan.RangeMin = pr[0].GetSingle(); plan.RangeMax = pr[1].GetSingle(); }
                if (ai.TryGetProperty("aggression", out var ag)) plan.Aggression = ag.GetSingle();
                if (ai.TryGetProperty("attackTokens", out var tk)) plan.AttackTokens = tk.GetInt32();
                plan.Stationary = ai.TryGetProperty("stationary", out var sta) && sta.ValueKind == JsonValueKind.True;
                plan.Silent = ai.TryGetProperty("silent", out var si) && si.ValueKind == JsonValueKind.True;
                if (ai.TryGetProperty("duringReform", out var dr)) { plan.DuringReform = dr.GetString() ?? ""; if (Regex.IsMatch(plan.DuringReform, @"heals \d+\s*%")) plan.ReformHeal = Pct(plan.DuringReform, 0f); }
                // story beats written as text in the data: "at 10% he kneels" (spare), "at 10% he stops attacking for 3 s" (finisher)
                if (ai.TryGetProperty("spare", out var sp)) { plan.StopKind = "spare"; plan.StopAt = Pct(sp.GetString(), 0.10f); }
                if (ai.TryGetProperty("lowHealth", out var lh)) { plan.StopKind = "finisher"; plan.StopAt = Pct(lh.GetString(), 0.10f); plan.StopPause = Secs(lh.GetString(), 3f); }
            }
            if (f.TryGetProperty("hooks", out var hk) && hk.ValueKind == JsonValueKind.Array)
                foreach (var h in hk.EnumerateArray())
                    plan.Hooks.Add(new Hook(h.GetProperty("id").GetString(), h.TryGetProperty("count", out var hc) ? hc.GetInt32() : 1, h.TryGetProperty("does", out var hd) ? hd.GetString() : ""));
            if (f.TryGetProperty("healable", out var hl) && hl.ValueKind == JsonValueKind.Object)
            {
                plan.HealCasts = hl.TryGetProperty("casts", out var hc2) ? hc2.GetInt32() : 0;
                plan.HealPower = hl.TryGetProperty("power", out var hp2) ? hp2.GetString() : "";
                plan.KillFails = hl.TryGetProperty("killFails", out var kf) && kf.ValueKind == JsonValueKind.True;
            }
            if (meeting.Length > 0 && f.TryGetProperty("meetings", out var mt))
                foreach (var m in mt.EnumerateArray())
                    if (m.GetProperty("id").GetString() == meeting && m.TryGetProperty("endsAt", out var ea) && ea.GetSingle() > 0f)
                    { plan.StopKind = "walk_away"; plan.StopAt = ea.GetSingle(); }
            if (part == "tier3" && plan.Phases.Count > 0 && plan.Phases[^1].HealthTo > 0f) { plan.StopKind = "stalemate"; plan.StopAt = plan.Phases[^1].HealthTo; }
            if (part == "tier2" && plan.Phases.Count > 0 && plan.Phases[^1].AddMove.Length > 0 && plan.Phases[^1].HealthTo < 0f) plan.AtZeroMove = plan.Phases[^1].AddMove;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException) { errs.Add($"{where}: {ex.Message}"); return null; }
        plan.Check(errs, where);
        return plan;
    }

    static float Pct(string s, float d) { var m = Regex.Match(s ?? "", @"(\d+)\s*%"); return m.Success ? float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) / 100f : d; }
    static float Secs(string s, float d) { var m = Regex.Match(s ?? "", @"(\d+(?:\.\d+)?)\s*s\b"); return m.Success ? float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : d; }

    public Move MoveById(string id) => Moves.FirstOrDefault(m => m.Id == id);

    void Check(List<string> errs, string where)
    {
        if (Moves.Count == 0) errs.Add(where + ": no moves");
        foreach (var m in Moves)
        {
            if (m.Id.Length == 0) errs.Add(where + ": a move has no id");
            if (m.Windup < 0f || m.Active < 0f || m.Recover < 0f) errs.Add($"{where}: {m.Id} has a negative timing");
            if (m.Damage > 0f && m.Windup < 0.25f) errs.Add($"{where}: {m.Id} hurts with a windup under 0.25 s (every big move needs a tell and a pause)");
        }
        foreach (var p in Phases)
        {
            if (p.AddMove.Length > 0 && MoveById(p.AddMove) == null) errs.Add($"{where}: stage {p.Stage} adds unknown move {p.AddMove}");
            foreach (var a in p.Also) if (MoveById(a) == null) errs.Add($"{where}: stage {p.Stage} also lists unknown move {a}");
            if (!(p.Trigger == "start" || p.Trigger.StartsWith("ward_break_") || p.Trigger.StartsWith("health_"))) errs.Add($"{where}: stage {p.Stage} trigger \"{p.Trigger}\" is not start, ward_break_N or health_X");
        }
        for (int i = 1; i < Phases.Count; i++) if (Phases[i].Stage != Phases[i - 1].Stage + 1) errs.Add($"{where}: stages are not in order");
    }
}

/// <summary>
/// Runs a <see cref="FightPlan"/> as a pure state machine (systems thread 12/02, DRAFT). The boss node (game thread's
/// BossRunner) calls <see cref="Tick"/> every frame with what it sees, plays the move it is told to, and reports ward
/// breaks with <see cref="WardBroken"/>. Rules from the doc: phases follow the ward (or health for the Celestial), never
/// attack during a ward re-form wait, every move has its windup, cooldowns hold, at most <c>AttackTokens</c> moves at once,
/// and the story beats (spare, finisher pause, stalemate, walk away) stop the fight. No nodes, no randomness beyond a seed.
/// </summary>
public sealed class FightDriver
{
    public enum Step { Idle, Windup, Active, Recover, Stopped }

    public readonly FightPlan Plan;
    public int Stage { get; private set; }
    public int WardBreaks { get; private set; }
    public Step State { get; private set; } = Step.Idle;
    public FightPlan.Move Current { get; private set; }
    public float StepLeft { get; private set; }
    public bool Stopped => State == Step.Stopped;
    public string StopKind { get; private set; } = "";
    public float PauseLeft { get; private set; }
    public readonly HashSet<string> Pool = new();
    public readonly Dictionary<string, int> Used = new();
    readonly Dictionary<string, float> _cool = new();
    readonly Random _rng;
    bool _zeroFired;

    /// <summary>A move begins its windup (play the tells now). Arg: the move.</summary>
    public event Action<FightPlan.Move> MoveStarted;
    /// <summary>The move's hit window opens: apply damage to whatever is in range.</summary>
    public event Action<FightPlan.Move> MoveActive;
    /// <summary>A new stage: change the ward (phase.Ward, "reform_rule" = EnemyWard.Adapt), play the bark and arena change.</summary>
    public event Action<FightPlan.Phase> PhaseChanged;
    /// <summary>A story beat stopped the fight: "spare", "finisher", "stalemate", "walk_away" or "done".</summary>
    public event Action<string> FightStopped;

    public FightDriver(FightPlan plan, int seed = 1)
    {
        Plan = plan; _rng = new Random(seed);
        EnterStage(0);
    }

    public static FightDriver For(string bossId, List<string> errs, string part = "", string meeting = "", int seed = 1)
    {
        var p = FightPlan.Load(bossId, errs, part, meeting);
        return p == null ? null : new FightDriver(p, seed);
    }

    void EnterStage(int stage)
    {
        Stage = stage;
        foreach (var p in Plan.Phases.Where(p => p.Stage <= stage))
        {
            if (p.AddMove.Length > 0) Pool.Add(p.AddMove);
            foreach (var a in p.Also) Pool.Add(a);
        }
        // moves no phase lists are always on from their fromStage (e.g. Cassius's ward_turn)
        foreach (var m in Plan.Moves) if (m.FromStage <= stage && !Plan.Phases.Any(p => p.AddMove == m.Id || p.Also.Contains(m.Id))) Pool.Add(m.Id);
        if (Plan.AtZeroMove.Length > 0) Pool.Remove(Plan.AtZeroMove);
        var ph = Plan.Phases.FirstOrDefault(p => p.Stage == stage);
        if (ph != null) PhaseChanged?.Invoke(ph);
    }

    /// <summary>The boss's ward broke: the next ward_break_N stage begins.</summary>
    public void WardBroken()
    {
        if (Stopped) return;
        WardBreaks++;
        var next = Plan.Phases.FirstOrDefault(p => p.Trigger == "ward_break_" + WardBreaks);
        if (next != null && next.Stage > Stage) { Interrupt(); EnterStage(next.Stage); }
    }

    void Interrupt() { if (State is Step.Windup) { State = Step.Idle; Current = null; } }

    /// <summary>One frame. <paramref name="distance"/> to the target in metres, <paramref name="health"/> 0-1, whether the
    /// ward is re-forming (no attacks), and how many attack tokens the boss holds right now. Returns the move playing, or null.</summary>
    public FightPlan.Move Tick(float dt, float distance, float health, bool reforming = false)
    {
        foreach (var k in _cool.Keys.ToList()) _cool[k] = Mathf.Max(0f, _cool[k] - dt);
        CalmLeft = Mathf.Max(0f, CalmLeft - dt); StunLeft = Mathf.Max(0f, StunLeft - dt);
        if (StunLeft > 0f && !Stopped) { if (State == Step.Windup) { State = Step.Idle; Current = null; } return null; }
        if (Stopped) { PauseLeft = Mathf.Max(0f, PauseLeft - dt); return null; }

        // health stages (Celestial), then story beats
        var hp = Plan.Phases.FirstOrDefault(p => p.Stage == Stage + 1 && p.Trigger.StartsWith("health_")
            && float.TryParse(p.Trigger[7..], NumberStyles.Float, CultureInfo.InvariantCulture, out var at) && health <= at);
        if (hp != null) { Interrupt(); EnterStage(hp.Stage); }
        if (Plan.StopAt > 0f && health <= Plan.StopAt) { Stop(Plan.StopKind, Plan.StopPause); return null; }
        if (health <= 0f)
        {
            if (Plan.AtZeroMove.Length > 0 && !_zeroFired) { _zeroFired = true; Begin(Plan.MoveById(Plan.AtZeroMove)); }
            else if (State == Step.Idle) { Stop(Plan.KillFails ? "failed" : "done", 0f); return null; }
        }

        if (State != Step.Idle)
        {
            StepLeft -= dt;
            if (StepLeft <= 0f)
            {
                switch (State)
                {
                    case Step.Windup: State = Step.Active; StepLeft = Current.Active; MoveActive?.Invoke(Current); break;
                    case Step.Active: State = Step.Recover; StepLeft = Current.Recover; break;
                    default:
                        State = Step.Idle; Current = null;
                        if (_zeroFired) { Stop("done", 0f); return null; }
                        break;
                }
            }
            return Current;
        }
        if (health <= 0f || CalmLeft > 0f) return null;
        if (reforming && !_wasReforming) { ReformStarted?.Invoke(Plan.DuringReform, Plan.ReformHeal); }
        _wasReforming = reforming;
        var pick = Pick(distance, reforming);
        if (pick != null) Begin(pick);
        return Current;
    }

    void Begin(FightPlan.Move m)
    {
        Current = m; State = Step.Windup; StepLeft = Mathf.Max(0.01f, m.Windup);
        _cool[m.Id] = m.Cooldown;
        Used[m.Id] = Used.TryGetValue(m.Id, out var n) ? n + 1 : 1;
        MoveStarted?.Invoke(m);
    }

    void Stop(string kind, float pause)
    {
        State = Step.Stopped; Current = null; StopKind = kind; PauseLeft = pause;
        FightStopped?.Invoke(kind);
    }

    static readonly HashSet<string> AnyRange = new() { "gap_close", "pull", "summon", "area", "arena", "buff", "debuff", "guard", "teleport", "reposition", "wave", "pattern", "copy", "projectiles", "beam" };

    /// <summary>Picks a ready move: in range (or one that closes the gap or works at any range), not cooling down, unlocked
    /// for this stage. Moves the boss has not used yet in this stage are favoured so every phase shows its new move.</summary>
    /// <summary>During a ward re-form wait the boss repositions or summons and never swings (doc rule): only these kinds.</summary>
    public static readonly HashSet<string> ReformKinds = new() { "reposition", "teleport", "summon", "guard", "buff" };

    FightPlan.Move Pick(float distance, bool reforming = false)
    {
        if (_rng.NextDouble() > Mathf.Clamp(Plan.Aggression + 0.3f, 0.1f, 1f)) return null;
        var ready = Plan.Moves.Where(m => Pool.Contains(m.Id) && m.FromStage <= Stage && (!_cool.TryGetValue(m.Id, out var c) || c <= 0f)
            && (!reforming || ReformKinds.Contains(m.Kind))
            && (m.Range <= 0f || distance <= m.Range || AnyRange.Contains(m.Kind))).ToList();
        if (ready.Count == 0) return null;
        var fresh = ready.Where(m => !Used.ContainsKey(m.Id)).ToList();
        var freshClose = fresh.Where(m => m.Range > 0f && distance <= m.Range && !AnyRange.Contains(m.Kind)).ToList();   // a close move only gets its chance up close
        var from = freshClose.Count > 0 ? freshClose : fresh.Count > 0 ? fresh : ready;
        return from[_rng.Next(from.Count)];
    }

    /// <summary>Landed casts of the heal power so far (Trial of Kindness).</summary>
    public int HealsLanded { get; private set; }
    /// <summary>A cast landed on the boss. On a healable Trial beast, the heal power counts toward calming it.</summary>
    public void CastLanded(string power)
    {
        if (Stopped || Plan.HealCasts <= 0 || power != Plan.HealPower) return;
        HealsLanded++;
        if (HealsLanded >= Plan.HealCasts) Stop("calmed", 0f);
    }
    /// <summary>How much slower the healable beast moves and winds up after the casts landed so far (10% each).</summary>
    public float HealSlow => Plan.HealCasts > 0 ? Mathf.Min(0.6f, 0.1f * HealsLanded) : 0f;

    // ------------------------------------------------------------------ re-form wait, ward picks, arena hooks

    /// <summary>A re-form wait began: what the boss does (the data's duringReform text) and the share of health it heals.</summary>
    public event Action<string, float> ReformStarted;
    bool _wasReforming;
    /// <summary>Seconds left where the boss does not attack (Drowned Mercy calmed by a cleansed basin).</summary>
    public float CalmLeft { get; private set; }
    /// <summary>Seconds left stunned by an arena hook (a bell rung on the beat).</summary>
    public float StunLeft { get; private set; }

    /// <summary>The ward the new stage should wear after <paramref name="lastBreaker"/> (a power name: Pyre, Volt...):
    /// the authored wardIf pick when there is one, else the stage's ward ("reform_rule" = EnemyWard.Adapt, a power, "none",
    /// "celestial"). The game still checks the player can answer it and re-picks if not.</summary>
    public string NextWard(string lastBreaker)
    {
        var ph = Plan.Phases.FirstOrDefault(p => p.Stage == Stage);
        if (ph == null) return "none";
        if (lastBreaker != null && ph.WardIf.TryGetValue("after" + lastBreaker, out var w)) return w;
        return ph.Ward.Length == 0 ? "none" : ph.Ward;
    }

    public int HookCount(string id) => Plan.Hooks.FirstOrDefault(h => h.Id == id)?.Count ?? 0;
    readonly Dictionary<string, int> _hookLive = new();
    /// <summary>How many of an arena hook still work (nodes live, basins uncleansed). Starts at the data's count.</summary>
    public int Live(string id) => _hookLive.TryGetValue(id, out var n) ? n : HookCount(id);
    public void SetLive(string id, int n) => _hookLive[id] = Math.Clamp(n, 0, HookCount(id));

    /// <summary>Linesman: 4 or more live nodes make his ward re-form 3 s faster.</summary>
    public float ReformSecondsDelta => HookCount("node") > 0 && Live("node") >= 4 ? -3f : 0f;
    /// <summary>Linesman: a wet floor (channels not frozen) carries line_whip 4 m further.</summary>
    public float RangeBonus(string moveId) => moveId == "line_whip" && Live("water_channel") > 0 ? 4f : 0f;
    /// <summary>Linesman: with 4+ live nodes his strikes chain along the rails.</summary>
    public bool StrikesChain => HookCount("node") > 0 && Live("node") >= 4;

    readonly List<float> _bellsThisBar = new();
    /// <summary>Bellwright: a bell struck with Thrum. On the beat it stuns him 1 s; all four rung inside one bar
    /// (72 bpm, 4 beats = 3.33 s) open a 4 s stagger. Returns the stun given.</summary>
    public float RingBell(bool onBeat, float time)
    {
        if (!onBeat || HookCount("bell") == 0) return 0f;
        const float bar = 4f * 60f / 72f;
        _bellsThisBar.RemoveAll(t => time - t > bar);
        _bellsThisBar.Add(time);
        float stun = _bellsThisBar.Count >= HookCount("bell") ? 4f : 1f;
        if (stun >= 4f) _bellsThisBar.Clear();
        StunLeft = Mathf.Max(StunLeft, stun);
        return stun;
    }

    /// <summary>Drowned Mercy: a basin cleansed (Aqua held 4 s): she is calm for 6 s, her sore burst goes once all are clean,
    /// and each cleansed basin takes 10% off her health (the mixed path). Returns the health share to remove.</summary>
    public float CleanseBasin()
    {
        if (HookCount("basin") == 0 || Live("basin") == 0) return 0f;
        SetLive("basin", Live("basin") - 1);
        CalmLeft = 6f;
        if (Live("basin") == 0) Pool.Remove("sore_burst");
        return 0.10f;
    }
    /// <summary>Drowned Mercy: every basin cleansed means she rests instead of dying (Kindness +2 in the story).</summary>
    public bool CleansedAll => HookCount("basin") > 0 && Live("basin") == 0;

    bool _echoUsedThisWait;
    /// <summary>King's Shadow: standing beside the First King's echo during a re-form wait heals the player 10%, once per wait.</summary>
    public float EchoHeal(bool reforming, bool besideEcho)
    {
        if (!reforming) { _echoUsedThisWait = false; return 0f; }
        if (!besideEcho || _echoUsedThisWait || HookCount("the_echo") == 0) return 0f;
        _echoUsedThisWait = true; return 0.10f;
    }
    /// <summary>King's Shadow: Dawnlight answers wear his ward 1.5x inside a light well.</summary>
    public float WardWearMult(string power, bool inWell) => inWell && power == "Dawnlight" && HookCount("light_well") > 0 ? 1.5f : 1f;

    // ------------------------------------------------------------------ self-test

    /// <summary>Plays every fight in data/bosses headless: all stages reached, each stage's new move used, no move before its
    /// stage, cooldowns hold, nothing starts during a re-form wait, and the story beats stop the fight where the data says.</summary>
    public static List<string> Validate()
    {
        var errs = new List<string>();
        var runs = new List<(string id, string part, string meeting, string expectStop)>
        {
            ("archon_cassius", "", "", "finisher"), ("army_wade", "", "seal_break_duel", "spare"), ("army_wade", "", "shepherd_pens", "walk_away"),
            ("celestial", "tier2", "", "done"), ("celestial", "tier3", "", "stalemate"),
            ("trial_pyre", "", "", "done"), ("trial_hoarfrost", "", "", "done"), ("trial_volt", "", "", "done"), ("trial_aqua", "", "", "failed"),
            ("trial_thrum", "", "", "done"), ("trial_draw", "", "", "done"), ("trial_dawnlight", "", "", "done"),
            ("keeper_linesman", "", "", "done"), ("keeper_drowned_mercy", "", "", "done"), ("keeper_bellwright", "", "", "done"), ("keeper_kings_shadow", "", "", "done"),
        };
        foreach (var (id, part, meeting, expect) in runs)
        {
            var e = new List<string>();
            var plan = FightPlan.Load(id, e, part, meeting);
            errs.AddRange(e);
            if (plan == null) continue;
            string tag = $"fight self-test {id}{(part.Length > 0 ? " " + part : "")}{(meeting.Length > 0 ? " " + meeting : "")}";
            var d = new FightDriver(plan, 7);
            var startedInReform = 0; var early = new List<string>(); var stopped = "";
            var lastStart = new Dictionary<string, float>(); var coolBroken = new List<string>();
            var stageNew = new Dictionary<int, string>();
            foreach (var p in plan.Phases) if (p.AddMove.Length > 0 && p.AddMove != plan.AtZeroMove) stageNew[p.Stage] = p.AddMove;
            var usedAtStage = new HashSet<string>();
            float t = 0f, health = 1f; bool reforming = false; float reformLeft = 0f;
            int maxStage = plan.Phases.Count == 0 ? 0 : plan.Phases.Max(p => p.Stage);
            d.MoveStarted += m =>
            {
                if (reforming && !ReformKinds.Contains(m.Kind)) startedInReform++;
                if (m.FromStage > d.Stage) early.Add(m.Id);
                if (lastStart.TryGetValue(m.Id, out var ls) && t - ls < m.Cooldown - 0.05f) coolBroken.Add(m.Id);
                lastStart[m.Id] = t;
                usedAtStage.Add(d.Stage + ":" + m.Id);
            };
            d.FightStopped += k => stopped = k;
            bool wardFight = plan.Phases.Any(p => p.Trigger.StartsWith("ward_break_"));
            const float dt = 0.05f;
            for (int i = 0; i < 20000 && !d.Stopped; i++, t += dt)
            {
                float dist = 1.5f + 7.5f * Mathf.Abs(Mathf.Sin(t * 0.6f));   // the boss closes in and backs off
                if (reforming) { reformLeft -= dt; if (reformLeft <= 0f) reforming = false; }
                // the player wears the boss down; on a ward fight a ward breaks every 25 s, then 7 s of re-form wait
                if (wardFight && d.WardBreaks < maxStage) { if (t > 25f * (d.WardBreaks + 1)) { d.WardBroken(); reforming = true; reformLeft = 7f; } }
                else health -= dt / 60f;
                d.Tick(dt, dist, Mathf.Max(0f, health), reforming);
            }
            if (d.Stage != maxStage) errs.Add($"{tag}: reached stage {d.Stage} of {maxStage}");
            foreach (var (st, mv) in stageNew) if (!usedAtStage.Contains(st + ":" + mv)) errs.Add($"{tag}: stage {st} never used its new move {mv}");
            if (startedInReform > 0) errs.Add($"{tag}: {startedInReform} move(s) started during a ward re-form");
            if (early.Count > 0) errs.Add($"{tag}: used before its stage: {string.Join(", ", early.Distinct())}");
            if (coolBroken.Count > 0) errs.Add($"{tag}: cooldown broken: {string.Join(", ", coolBroken.Distinct())}");
            if (stopped != expect) errs.Add($"{tag}: ended \"{stopped}\", expected \"{expect}\"");
            if (plan.AtZeroMove.Length > 0 && !d.Used.ContainsKey(plan.AtZeroMove)) errs.Add($"{tag}: {plan.AtZeroMove} did not fire at 0 health");
        }
        errs.AddRange(HookTests());
        errs.AddRange(CelestialTimeStop.Validate());
        return errs;
    }

    static List<string> HookTests()
    {
        var errs = new List<string>(); var e = new List<string>();
        var lin = FightDriver.For("keeper_linesman", e);
        if (lin != null)
        {
            if (lin.ReformSecondsDelta != -3f || lin.RangeBonus("line_whip") != 4f) errs.Add("hooks self-test: the Linesman's live nodes and wet floor do nothing");
            lin.SetLive("node", 3); lin.SetLive("water_channel", 0);
            if (lin.ReformSecondsDelta != 0f || lin.RangeBonus("line_whip") != 0f || lin.StrikesChain) errs.Add("hooks self-test: knocking out nodes and freezing the channels did not help");
            lin.WardBroken();
            if (lin.NextWard("Volt") != "Thermal" || lin.NextWard("Pyre") != "reform_rule") errs.Add($"hooks self-test: wardIf after Volt gave {lin.NextWard("Volt")}");
        }
        var bell = FightDriver.For("keeper_bellwright", e);
        if (bell != null)
        {
            if (bell.RingBell(false, 0f) != 0f || bell.RingBell(true, 0f) != 1f) errs.Add("hooks self-test: a bell on the beat does not stun 1 s");
            bell.RingBell(true, 0.8f); bell.RingBell(true, 1.6f);
            if (bell.RingBell(true, 2.5f) != 4f) errs.Add("hooks self-test: four bells in one bar did not stagger 4 s");
            if (bell.Tick(0.1f, 3f, 1f) != null) errs.Add("hooks self-test: the Bellwright attacked while staggered");
            if (Mathf.Abs(bell.Plan.ReformHeal - 0.05f) > 0.001f) errs.Add("hooks self-test: the Bellwright's re-form heal is not 5%");
        }
        var ta = FightDriver.For("trial_aqua", e);
        if (ta != null)
        {
            for (int i = 0; i < 5; i++) ta.CastLanded("Aqua");
            ta.CastLanded("Pyre");
            if (ta.Stopped) errs.Add("hooks self-test: the Sludge Mercy calmed before six Aqua casts");
            ta.CastLanded("Aqua");
            if (ta.StopKind != "calmed") errs.Add("hooks self-test: six Aqua casts did not calm the Sludge Mercy");
        }
        var dm = FightDriver.For("keeper_drowned_mercy", e);
        if (dm != null)
        {
            float off = 0f; for (int i = 0; i < 5; i++) off += dm.CleanseBasin();
            if (!dm.CleansedAll || Mathf.Abs(off - 0.5f) > 0.01f || dm.CalmLeft != 6f || dm.Tick(0.1f, 2f, 1f) != null) errs.Add("hooks self-test: cleansing the basins did not calm and weaken her");
        }
        var ks = FightDriver.For("keeper_kings_shadow", e);
        if (ks != null)
        {
            if (ks.EchoHeal(true, true) != 0.1f || ks.EchoHeal(true, true) != 0f) errs.Add("hooks self-test: the echo healed more than once a wait");
            ks.EchoHeal(false, false);
            if (ks.EchoHeal(true, true) != 0.1f) errs.Add("hooks self-test: the echo did not heal again in the next wait");
            if (ks.WardWearMult("Dawnlight", true) != 1.5f || ks.WardWearMult("Pyre", true) != 1f) errs.Add("hooks self-test: light wells do not favour Dawnlight");
        }
        errs.AddRange(e);
        return errs;
    }
}

/// <summary>
/// Celestial tiers 2 and 3 happen outside time [Oriid Direct - 16:23 - 12/02/2026] (celestial.json fight.timeStop).
/// Pure rules the game calls: a perfect dodge freezes the attack 1.5 s (3 s cooldown); once per stage the hit that would
/// drop the player below 20% is undone; ultimates chain without the Embodiment meter, round robin over held powers; frozen
/// people take no harm. Tier 2 only: flight.
/// </summary>
public sealed class CelestialTimeStop
{
    public const float FreezeSeconds = 1.5f, FreezeCooldown = 3f, UndoBelow = 0.2f;
    public readonly int Tier;
    public float FrozenLeft { get; private set; }
    float _cool;
    readonly HashSet<int> _undoneStages = new();
    readonly List<string> _chain = new();
    public CelestialTimeStop(int tier) { Tier = tier; }

    public bool Flight => Tier == 2;
    public static bool HarmsFrozenPeople => false;

    public void Tick(float dt) { FrozenLeft = Mathf.Max(0f, FrozenLeft - dt); _cool = Mathf.Max(0f, _cool - dt); }

    /// <summary>A dodge inside the parry window: the incoming attack stops in the air. True if it froze.</summary>
    public bool PerfectDodge()
    {
        if (_cool > 0f) return false;
        FrozenLeft = FreezeSeconds; _cool = FreezeCooldown; return true;
    }

    /// <summary>A hit lands. Returns the damage to apply: 0 if this is the one undone hit of the stage.</summary>
    public float Hit(int stage, float playerHealth, float damage)
    {
        if (FrozenLeft > 0f) return 0f;
        if (playerHealth - damage < UndoBelow && !_undoneStages.Contains(stage)) { _undoneStages.Add(stage); return 0f; }
        return damage;
    }
    public bool UndoSpent(int stage) => _undoneStages.Contains(stage);

    /// <summary>Ultimates need no meter here, but each held power is used once before any repeats.</summary>
    public bool CanUltimate(string power, IReadOnlyCollection<string> held)
    {
        if (!held.Contains(power)) return false;
        if (held.All(_chain.Contains)) _chain.Clear();
        return !_chain.Contains(power);
    }
    public void UsedUltimate(string power) { if (!_chain.Contains(power)) _chain.Add(power); }

    public static List<string> Validate()
    {
        var errs = new List<string>();
        var t = new CelestialTimeStop(2);
        if (!t.Flight || new CelestialTimeStop(3).Flight) errs.Add("time-stop self-test: flight is for tier 2 only");
        if (!t.PerfectDodge() || t.Hit(0, 1f, 20f) != 0f) errs.Add("time-stop self-test: a perfect dodge did not freeze the attack");
        t.Tick(1.6f);
        if (t.PerfectDodge()) errs.Add("time-stop self-test: froze again inside the 3 s cooldown");
        t.Tick(2f);
        if (t.Hit(0, 0.3f, 0.15f) != 0f || !t.UndoSpent(0) || t.Hit(0, 0.3f, 0.15f) == 0f) errs.Add("time-stop self-test: the undo did not save the player once per stage");
        if (t.Hit(1, 0.3f, 0.15f) != 0f) errs.Add("time-stop self-test: a new stage did not give a fresh undo");
        var held = new[] { "pyre", "volt" };
        if (!t.CanUltimate("pyre", held)) errs.Add("time-stop self-test: the first ultimate was refused");
        t.UsedUltimate("pyre");
        if (t.CanUltimate("pyre", held) || !t.CanUltimate("volt", held)) errs.Add("time-stop self-test: the ultimate chain did not go round robin");
        t.UsedUltimate("volt");
        if (!t.CanUltimate("pyre", held)) errs.Add("time-stop self-test: the chain did not start over");
        return errs;
    }
}
