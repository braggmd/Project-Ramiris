using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Field;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>
/// Stages a quest encounter (data/encounters/enc_*.json, quest structure thread) [DRAFT - Claude, PROTOTYPE numbers]:
/// spawns its waves round a centre, runs its win rule and reports the end through <see cref="Encounters.Report"/>
/// (flags encounter.&lt;id&gt;.won / lost / spared).
///   Kinds    the fight-pass names map onto bodies: herald / paviser are the Warden ranks, cult_adept / raider /
///            sparring_partner are cultists (tagged), beast_&lt;tribe&gt; is the beast body in that tribe's look,
///            wl_&lt;animal&gt; is that wild animal, roused.
///   Waves    the first comes at once; each later one when the earlier ones are down to EncounterNextWaveAt foes.
///            "herald_alive": the wave rides a Herald's horn (no Herald left, no wave). Other plain-word cues
///            (hive_struck, mains_out) wait for <see cref="Cue"/>.
///   Chains   chained_to herald / paviser / warden, or a captain's id: that Hulk is chained to that body.
///   Captain  role duel: the named Warden fights (it talks first, then an honour duel); its spare ends the fight
///            as "spared". Role watch: it is not on the field (captains watch and leave in Act 2).
///   Win      all_down, boss_down (every foe marked boss, else the dueling captain), survive (SurviveSeconds),
///            protect (<see cref="Protect"/> and <see cref="Kept"/> must live; the foes all down), spar (break a sparring partner's guard or
///            take it under 40%; the player going under 15% loses, no death), reach (the player gets to <see cref="Goal"/>).
///   Lost     the player dies, or the protected one does.
///   Ward     NG+ marks some foes Ward n (Encounters.Remix): 1 = one shell, more = an adapting ward that re-forms n-1 times.
///   Talk     qd_&lt;enc&gt;_in as the fight starts, qd_&lt;enc&gt;_after on won / spared (story thread), when the file exists
///            and its need holds; handed to <see cref="PlayTalk"/> (short, never blocks the fight).
/// </summary>
public partial class EncounterStage : Node
{
    public Encounters.Def Def { get; private set; }
    public string Id => Def?.Id ?? "";
    PlayerController _p;
    Vector3 _centre;
    public readonly List<EnemyAI> Spawned = new();
    public readonly List<EnemyAI> Bosses = new();
    readonly List<(Encounters.Wave wave, bool done)> _pending = new();
    readonly HashSet<string> _cues = new();
    public EnemyAI Captain { get; private set; }
    public int WavesSpawned { get; private set; }
    public string Outcome { get; private set; } = "";
    public bool Ended => Outcome.Length > 0;
    /// <summary>protect: the health that must hold (a civilian, a cart). Null = the rule falls back to all_down.</summary>
    public HealthComponent Protect;
    /// <summary>reach: where the player must get to.</summary>
    public Vector3? Goal;
    public float SurviveSeconds = Constants.EncounterSurviveSeconds;
    float _t;
    /// <summary>Plays a short quest line by its dialogue id (the scene owner sets it; null = only logged in <see cref="Talks"/>).</summary>
    public static Action<string> PlayTalk;
    public readonly List<string> Talks = new();
    void Talk(string suffix)
    {
        var id = $"qd_{Id}_{suffix}";
        if (!Dialogue.Ids().Contains(id) || !Dialogue.Playable(id)) return;
        Talks.Add(id);
        PlayTalk?.Invoke(id);
    }

    /// <summary>The fight-pass kind → (EnemyDef id, spawn tag).</summary>
    public static (string def, string tag) BodyFor(string kind) => kind switch
    {
        "herald" => ("thrall_herald", ""),
        "paviser" => ("thrall_paviser", ""),
        "cult_adept" => ("cultist", "adept"),
        "raider" => ("cultist", "raider"),
        "sparring_partner" => ("cultist", "spar"),
        "retainer" => ("cultist", "retainer"),
        // NG+ fresh joiners (NgPlus freshJoins) until they have bodies of their own
        "echo_thrall" => ("thrall", "echo"),
        "thunderhoof_bull_2" => ("wl_thunderhoof", "eco:thunderhoof"),
        "celestial_shard" => ("thrall", "celestial_shard"),   // a house's sworn guard: the human body until it has its own
        "wl_grey_wolf" => ("wl_wolf", "eco:gray_wolf"),
        "wl_bear" => ("wl_bear", "eco:brown_bear"),
        _ when kind.StartsWith("beast_") => ("beast", "eco:" + kind),
        _ when kind.StartsWith("wl_") => (kind, "eco:" + kind[3..]),
        _ => (kind, ""),
    };

    // ---- 12/29 awareness: a fight may open with its foes unwarned (Story/StoryAwareness.cs)
    public Vector3 Centre => _centre;
    /// <summary>12/30: the shelves this fight is about (an encounter with "protect": "inkward_shelves"), or null.</summary>
    public ShelfWatch Shelves { get; private set; }
    /// <summary>12/30: who or what the fight's "protect" word names (Story/Charges.cs), or null.</summary>
    public Charges Kept { get; private set; }
    /// <summary>The foes were set on watch round <see cref="Centre"/> instead of round the player.</summary>
    public bool Watching { get; private set; }
    /// <summary>Somebody has seen the player (always true for a fight that opened the old way). Stays true.</summary>
    public bool Hot { get; private set; } = true;
    /// <summary>Getting here with nobody hunting the player wins too.</summary>
    public Vector3? Slip { get; private set; }
    /// <summary>The player got past without the fight being fought out.</summary>
    public bool Slipped { get; private set; }
    float _calm;

    public static EncounterStage Begin(Node root, string id, Vector3 centre, PlayerController p)
    {
        var d = Encounters.Get(id);
        return d == null ? null : Begin(root, d, centre, p);
    }

    /// <summary>12/30: a fight taken up again at one of its elite turns (<see cref="Turn"/>).</summary>
    public static EncounterStage BeginAt(Node root, Encounters.Def d, Vector3 centre, PlayerController p, int turn) => Begin(root, d, centre, p, false, null, turn);
    /// <summary>12/30: the last wave that waited for an empty field and got one. A defeat after it is taken up again from there
    /// (<see cref="BeginAt"/>), not from the first wave. 0 = none, or a captain's duel, which is always fought whole.</summary>
    public int Turn { get; private set; }

    /// <summary>The fight's group stands watch and does not know the player is near.</summary>
    public static EncounterStage BeginWatch(Node root, Encounters.Def d, Vector3 camp, PlayerController p, Vector3? slip = null) => Begin(root, d, camp, p, true, slip);

    /// <summary>A bounty or roadside fight: its foes are unwarned when the player is still far enough off to choose.</summary>
    public static EncounterStage BeginNear(Node root, string id, Vector3 at, PlayerController p)
    {
        var d = Encounters.Get(id);
        if (d == null) return null;
        bool far = p != null && (p.GlobalPosition - at) is var v && new Vector2(v.X, v.Z).Length() >= Constants.WatchDistanceMin;
        return Begin(root, d, at, p, far && StoryAwareness.Watches(d));
    }

    public static EncounterStage Begin(Node root, Encounters.Def d, Vector3 centre, PlayerController p, bool watch = false, Vector3? slip = null, int turn = 0)
    {
        var s = new EncounterStage { Name = "Encounter_" + d.Id, Def = d, _p = p, _centre = centre, Watching = watch, Hot = !watch, Slip = slip };
        root.AddChild(s);
        Remiris.AI.AiNav.EnsureAround(s, centre);   // v9 AI r10: a navigation mesh round the fight (off the main thread)
        var waves = Encounters.Plan(d.Id);
        s.Turn = turn < waves.Count ? turn : 0;
        foreach (var w in waves) s._pending.Add((w, s._pending.Count < s.Turn));
        OnBegan?.Invoke(s, centre);   // the element setup round the fight (Levels/EncounterChemistry, OPTION 12/04)
        s.Shelves = ShelfWatch.Attach(s, p);
        s.Kept = Charges.Attach(s, p);
        if (Encounters.CaptainPresent(d) && d.CaptainRole == "duel") s.SpawnCaptain();
        s.SpawnNext(force: true);
        if (!watch) s.Talk("in");   // on watch: the line waits until they see the player
        return s;
    }

    /// <summary>A plain-word stage cue from the scene (hive_struck, mains_out).</summary>
    public void Cue(string cue) => _cues.Add(cue);

    /// <summary>The captain's duel kit (CaptainDuel), when the captain is one of the three.</summary>
    public CaptainDuel Duel { get; private set; }
    bool _sparedBefore;
    void SpawnCaptain()
    {
        _sparedBefore = StoryFlags.Has($"warden.{Def.CaptainWarden}.spared_player");
        var body = CaptainDuel.BodyFor(Def.CaptainWarden);   // combat 12/04: Hessa a Herald, Korrund a Paviser
        var c = EnemyAI.Spawn(GetParent(), body, Ring(0f, Constants.EncounterSpawnRadius * 0.6f), 0f, null, "captain");
        c.WardenId = Def.CaptainWarden;
        if (Def.CaptainWarden is "ysgar" or "hessa" or "korrund") Duel = CaptainDuel.Attach(c, Def.CaptainWarden, CaptainDuel.IsLast(Def.Id, Def.CaptainWarden));
        if (Def.CaptainBested && !CaptainDuel.IsLast(Def.Id, Def.CaptainWarden)) c.HoldForLastDuel();   // 12/16: this early meeting ends with the captain bested, not dead
        c.SetMeta("kind", body); c.SetMeta("boss", "true");
        if (Def.CaptainWarden is "ysgar" or "hessa" or "korrund") c.SetMeta("captain", Def.CaptainWarden);   // quests thread Loot keys the captains' drops
        Captain = c; Engage(c);
        c.BeginTalk(Constants.EncounterCaptainTalk);
        Spawned.Add(c);
    }

    Vector3 Ring(float k, float r)
    {
        float a = k * Mathf.Tau;
        return _centre + new Vector3(Mathf.Sin(a) * r, 0.05f, -Mathf.Cos(a) * r);
    }

    void Engage(EnemyAI e)
    {
        e.Target = _p;
        e.TakesTurns = !e.Def.IsThrall && !e.HasMeta("boss");   // v10 polish: as in the campaign (thralls share the attack token; a boss never waits)
        e.Sense.Awareness = 1f; e.Sense.LastKnown = _p.GlobalPosition; e.Sense.HasLastKnown = true; e.Sense.SinceSeen = 0f;
        if (e.Temper != WildTemper.None) e.Provoke();
        else e.Enter(AiState.Chase);
    }

    /// <summary>On watch: one in three walks a round of the camp, the rest stand looking different ways.</summary>
    void Watch(EnemyAI e, int n, int total)
    {
        e.TakesTurns = !e.Def.IsThrall && !e.HasMeta("boss");
        float at = (float)n / total;
        bool walks = total > 1 && n % 3 == 0;
        var post = walks ? Enumerable.Range(0, 4).Select(i => Ring(at + i * 0.25f, Constants.WatchRing)) : new[] { Ring(at, Constants.WatchRing * 0.8f) };
        var outward = Ring(at, 1f) - _centre;
        e.StandWatch(_p, post, Mathf.Atan2(-outward.X, -outward.Z) + (n % 2 == 0 ? 0.9f : -0.9f));
    }

    /// <summary>Has anyone seen the player? Has the player got past?</summary>
    void WatchTick(float d)
    {
        bool hunted = Live(Spawned).Any(e => e.Hunting);
        if (!Hot && hunted)
        {
            Hot = true;
            Talk("in");
            AiDecisionLog.Note("stealth", $"{Id}: seen");
        }
        _calm = hunted ? 0f : _calm + d;
        if (Slip is not { } s || _calm < Constants.SlipQuietSeconds) return;
        if (new Vector2(_p.GlobalPosition.X - s.X, _p.GlobalPosition.Z - s.Z).Length() > Constants.SlipReach) return;
        Slipped = true;
        StoryFlags.Set($"encounter.{Id}.slipped");
        AiDecisionLog.Note("stealth", $"{Id}: slipped past");
        End("won");
    }

    IEnumerable<EnemyAI> Live(IEnumerable<EnemyAI> list) => list.Where(e => e != null && IsInstanceValid(e) && !e.Health.IsDead && !e.HasMeta(OwnMeta));
    /// <summary>12/30: an animal the fight goes on round (Encounters.Foe.Own). It is nobody's to beat and nobody's to wait for.</summary>
    public const string OwnMeta = "own_business";
    /// <summary>Beaten: down, or an animal that has had enough and run.</summary>
    static bool Beaten(EnemyAI e) => e.Temper != WildTemper.None && e.BrokeOff;

    /// <summary>Spawns the next waves that are due. A wave with a cue waits for it; herald_alive rides the Heralds' horns.</summary>
    /// <summary>A wave's "when": it comes once every foe on the field is down.</summary>
    public const string FieldClear = "field_clear";
    void SpawnNext(bool force = false)
    {
        for (int i = 0; i < _pending.Count; i++)
        {
            var (w, done) = _pending[i];
            if (done) continue;
            if (w.When == "herald_alive")
            {   // the Heralds' horns call it: the first Herald alive that has not been given a wave carries it
                var herald = Live(Spawned).FirstOrDefault(e => e.Rank == WardenRank.Herald && e.WaveCaller == null);
                if (herald == null) { if (!Live(Spawned).Any(e => e.Rank == WardenRank.Herald) && WavesSpawned > 0) _pending[i] = (w, true); continue; }
                var wave = w;
                herald.WavesLeft = 1;
                herald.WaveCaller = (h, n) => IsInstanceValid(this) && IsInsideTree() ? SpawnWave(wave, h.GlobalPosition) : new List<EnemyAI>();   // 12/16 route run: a Herald outliving its stage (a skipped or won fight) blew its horn into a freed stage
                _pending[i] = (w, true);
                continue;
            }
            int live = Live(Spawned).Count(e => !Beaten(e) && (e.Rank != WardenRank.Herald || e.WaveCaller == null));
            if (w.When == FieldClear)
            {   // 12/16 bot tuning: an elite wave that waits for an empty field (elites duel; the thinning rule stacked them)
                if (!force && Live(Spawned).Any(e => e.Rank == WardenRank.Herald && e.WaveCaller != null && e.WavesLeft != 0)) return;   // 1/1: nor before a Herald's horn: the Hulk came first, then the horn put four more round it
                if (!force && live > 0) return;
                SpawnWave(w, null);
                _pending[i] = (w, true);
                if (Captain == null) { Turn = i; Breath(); }
                return;
            }
            if (w.When.Length > 0 && Encounters.IsCue(w.When) && !_cues.Contains(w.When)) continue;
            if (!force && live > Constants.EncounterNextWaveAt) return;
            SpawnWave(w, null);
            _pending[i] = (w, true);
            force = false;
            if (i == 0) continue;   // the first wave and any cue-free follow-up wait for the fight to thin
            return;
        }
    }

    /// <summary>12/31: a defeat here is taken up again at this turn with full health, so whoever won their way to it with one point left was worse off
    /// than whoever fell. A breath, up to a share of their health, for everybody still standing.</summary>
    void Breath()
    {
        foreach (var p in GetTree().GetNodesInGroup("player").OfType<PlayerController>().Append(_p).Distinct())
            if (p != null && IsInstanceValid(p) && !p.Health.IsDead) p.Health.Heal(Mathf.Max(0f, p.Health.MaxHealth * Constants.TurnBreath - p.Health.Current));
    }

    List<EnemyAI> SpawnWave(Encounters.Wave w, Vector3? near)
    {
        WavesSpawned++;
        var made = new List<EnemyAI>();
        int total = Math.Max(1, w.Foes.Sum(f => f.Count));
        int n = 0;
        foreach (var f in w.Foes)
            for (int k = 0; k < f.Count; k++)
            {
                var (def, tag) = BodyFor(f.Kind);
                if (!EnemyDefs.Table.ContainsKey(def)) { GD.PushWarning($"[encounter] {Id}: no body for {f.Kind}"); continue; }
                var at = near is Vector3 h ? h + new Vector3(Mathf.Sin(n * 2.4f) * 2.5f, 0.05f, Mathf.Cos(n * 2.4f) * 2.5f)
                    : Ring((WavesSpawned * 0.37f + (float)n / total) % 1f, Hot ? Constants.EncounterSpawnRadius : WavesSpawned == 1 ? Constants.WatchRing : Constants.WatchWaveRing);
                if (f.At is { } spot) at = _centre + new Vector3(spot.X, 0.05f, spot.Y);
                n++;
                var e = EnemyAI.Spawn(GetParent(), def, at, 0f, null, tag);
                e.SetMeta("kind", f.Kind);   // quests thread Loot: drops key by the encounter's foe kind
                if (f.Boss) e.SetMeta("boss", "true");
                Spawned.Add(e); made.Add(e);
                if (f.Boss) { Bosses.Add(e); BossScale(e); }
                if (f.ChainedTo.Length > 0) Chain(e, f.ChainedTo);
                if (WardOf?.Invoke(f) is Polarity wp) EnemyWard.Attach(e, wp, 2);   // a ward named in the encounter file (quests thread: Provings, bounties)
                else if (f.Ward > 0 && !f.Boss) GiveWard(e, f.Ward, n);
                EnemyCaster.AttachRank(e, f.CastPower, k);
                if (f.Own) { e.SetMeta(OwnMeta, "true"); e.Target = null; }
                else if (Hot) Engage(e); else Watch(e, n, total);
            }
        // a wave's Warden ranks lead its plain thralls (the pack link; thralls never flee)
        // AI r9: a captain's own pack follows the captain when the wave has no Warden of its own; Hulks are led too (a fallen
        // leader unchains them: berserk)
        var lead = made.FirstOrDefault(e => e.Kind == EnemyAI.ThrallKind.Warden && e != Captain)   // a Herald leads before the captain
                   ?? (Captain != null && IsInstanceValid(Captain) && !Captain.Health.IsDead ? Captain : null);
        if (lead != null)
            foreach (var e in made.Where(e => e != lead && e.Kind is EnemyAI.ThrallKind.PackHunter or EnemyAI.ThrallKind.Hulk))
            Morale.Link(e, lead);
        return made;
    }

    /// <summary>The power an encounter file names as this foe's ward ("ward": "&lt;power&gt;"), wired by the quests glue to
    /// Encounters.Foe.WardPower. Null: none named.</summary>
    public static Func<Encounters.Foe, Polarity?> WardOf;

    /// <summary>A plain body standing as a fight's boss (a bounty's nest mother or queen) is tougher and bigger. The story
    /// bosses have their own runners and are left alone.</summary>
    static void BossScale(EnemyAI e)
    {
        if (e.GetNodeOrNull("BossRunner") != null) return;
        bool heavy = e.Kind is Remiris.AI.EnemyAI.ThrallKind.Hulk or Remiris.AI.EnemyAI.ThrallKind.Warden;   // quests balance sim 12/04: a boss Hulk at x2.5 cost a whole health bar on Harsh
        float mult = heavy ? Constants.EncounterBossHealthHeavy : Constants.EncounterBossHealth;
        e.Health.Rescale(e.Health.MaxHealth * mult);
        if (e.Def.Id == "beast") { e.PoiseOverride = Constants.StreetLeadPoise; e.PostureTakenMult = Constants.StreetLeadPostureTaken; }   // 12/31: a light string held a boss beast in its windup for the whole fight
        if (e.HasMeta("coop_base_hp")) e.SetMeta("coop_base_hp", (float)e.GetMeta("coop_base_hp") * mult);   // co-op: leaving keeps the boss share
        if (e.GetNodeOrNull<Node3D>("Look") is { } look) look.Scale *= Constants.EncounterBossSize;
        e.AddToGroup("encounter_boss");
    }

    /// <summary>NG+ (quests thread, Encounters.Remix): Ward 1 = one fixed shell; more = an adapting ward that re-forms
    /// Ward - 1 times. Only a ward the player can answer with a power they hold; none held, no ward.</summary>
    static void GiveWard(EnemyAI e, int ward, int n)
    {
        if (!EnemyWard.Enabled) return;
        var all = EnemyWard.Answers.Keys.ToArray();
        if (EnemyWard.Answerable(all[n % all.Length], Labyrinths.Holds) is not Polarity power) return;
        var w = EnemyWard.Attach(e, power, ward > 1 ? 3 : 2);
        if (ward > 1) w.ReformMax = ward - 1;
    }

    void Chain(EnemyAI e, string to)
    {
        var lead = to switch
        {
            "herald" => Live(Spawned).FirstOrDefault(x => x.Rank == WardenRank.Herald),
            "paviser" => Live(Spawned).FirstOrDefault(x => x.Rank == WardenRank.Paviser),
            "warden" => Live(Spawned).FirstOrDefault(x => x.Kind == EnemyAI.ThrallKind.Warden && x.Rank == WardenRank.Warden),
            _ => Live(Spawned).FirstOrDefault(x => x.WardenId == to),
        };
        if (lead != null) { e.ChainedTo = lead; e.Lead = lead; }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Ended || _p == null || !IsInstanceValid(_p)) return;
        float d = (float)delta;
        _t += d;
        SpawnNext();
        if (Watching) WatchTick(d);
        if (Ended) return;
        if (_p.Health.IsDead) { End("lost"); return; }
        if (Shelves is { Lost: true }) { End("lost"); return; }
        if (Captain != null && !_sparedBefore && !string.IsNullOrEmpty(Def.CaptainWarden) && StoryFlags.Has($"warden.{Def.CaptainWarden}.spared_player")) { End("spared"); return; }   // 12/16: only a spare in this fight (a captain met again has spent its mercy)
        if (Captain != null && IsInstanceValid(Captain) && Captain.Bested) { End("won"); return; }   // 12/16: the honour duel is won; it calls the pack off
        bool wavesLeft = _pending.Any(p => !p.done) || Live(Spawned).Any(e => e.WaveCaller != null && e.WavesLeft != 0);
        bool allDown = !wavesLeft && Live(Spawned).All(Beaten);
        switch (Def.Win)
        {
            case "boss_down":
            {
                var bosses = Bosses.Count > 0 ? Bosses : Captain != null ? new List<EnemyAI> { Captain } : null;
                if (bosses == null ? allDown : bosses.All(b => !IsInstanceValid(b) || b.Health.IsDead)) End("won");
                break;
            }
            case "survive": if (_t >= SurviveSeconds || allDown) End("won"); break;
            case "protect":
                if (Protect != null && (Protect.IsDead || !IsInstanceValid(Protect)) || Kept is { Lost: true }) { End("lost"); break; }
                if (allDown) End("won");
                break;
            case "spar":
            {
                if (_p.Health.Current < _p.Health.MaxHealth * Constants.EncounterSparLoseAt)
                {   // a spar never kills: the player yields, and is set back on their feet
                    _p.Health.SetCurrent(_p.Health.MaxHealth * Constants.EncounterSparLoseAt);
                    End("lost"); break;
                }
                var partners = Live(Spawned).Where(e => e.Tag == "spar").ToList();
                if (Spawned.Any(e => e.Tag == "spar") && (partners.Count == 0 || partners.All(e => e.PostureBroken || e.Health.Current < e.Health.MaxHealth * Constants.EncounterSparWinAt)))
                {
                    foreach (var e in partners) { e.Freeze_(true); e.Enter(AiState.Idle); }   // it yields
                    End("won");
                }
                break;
            }
            case "reach":
                if (Goal is Vector3 g && new Vector2(_p.GlobalPosition.X - g.X, _p.GlobalPosition.Z - g.Z).Length() <= Constants.EncounterReachRadius) End("won");
                else if (Goal == null && allDown) End("won");
                break;
            default: if (allDown) End("won"); break;
        }
    }

    /// <summary>A gate's guards (GateFights): a win or a spare sets gate.&lt;GateId&gt;.forced.</summary>
    public string GateId = "";
    /// <summary>Stage the fight without reporting it as its encounter (the Back Way forcing a gate uses the reckoning's guards).</summary>
    public bool Quiet;

    void End(string outcome)
    {
        if (Ended) return;
        Outcome = outcome;
        Kept?.Settle(outcome != "lost");
        if (!Quiet && !(outcome != "lost" && Encounters.Over(Id))) Encounters.Report(Id, outcome);
        if (outcome != "lost" && GateId.Length > 0) StoryFlags.Set($"gate.{GateId}.forced");
        if (outcome != "lost") Talk("after");
        OnEnded?.Invoke(this, outcome);
    }

    /// <summary>The stage ended: (stage, outcome).</summary>
    public static event Action<EncounterStage, string> OnEnded;
    /// <summary>A fight is starting at this centre (before its first wave).</summary>
    public static event Action<EncounterStage, Vector3> OnBegan;
}
