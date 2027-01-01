using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Debugging;

/// <summary>
/// v10 test tooling (12/09): a headless play bot that FIGHTS. The campaign bot (--campaign-bot) finishes every objective
/// by force, so it says nothing about fights. This one plays the quest route (slice_v1: the Festival, Act 1's rooms, the
/// Pyre labyrinth) and only skips what is not a fight: cards take their first option, walks and talks are skipped, but
/// whenever a grown player has foes on them it fights with the real inputs (lock on, close in, swing the string, parry an
/// ordinary or thrust tell, dodge a sweep or grab). In a labyrinth it goes to each room's foes before the walk is skipped.
/// It stops when the Pyre Keeper's fight is over (or at a time limit) and prints a report ([fight-bot] lines).
///   godot --headless --path . --fixed-fps 60 -- --chapter=1.1 --quest-campaign --fight-bot[=REPORT.json]
/// The child's Festival run is stealth, not a fight: the bot lets the course skip it.
/// </summary>
public sealed partial class FightBot
{
    public static FightBot Active;

    // ---- the report
    public int Fights, Kills, Deaths, Presses, Parries, Dodges, Skips, SkipsInFight, Teleports, Cards;
    /// <summary>Pacing meter (12/16): words on the cards the bot has clicked through (title and body), for a reading-time estimate.</summary>
    public int CardWords;
    public readonly ChapterClock Clock = new();
    public const float ReadWordsPerMinute = 200f;   // PROTOTYPE [GUESS]: an unhurried reader
    public float FightSeconds, DamageTaken, RunSeconds;
    public bool Done, ReachedPyre, KeeperDown, TimedOut;
    /// <summary>The Keeper fell to the bot's own blows (KeeperDown alone is also true when a stuck fight was skipped).</summary>
    /// <summary>The regression bar: reached Pyre, won its room fights by hand, no fight skipped but a boss given up on
    /// (that loss is reported, not hidden), inside the time limit. Winning the Keeper is reported as keeper_fought.</summary>
    public bool Passed => Walks ? StoryDone && !TimedOut && WalkStucks.Count == 0 && SkipsInFight == BossesGivenUp : UntilFlag.Length > 0 ? (UntilFlag == UntilFinished ? StoryDone : StoryFlags.Has(UntilFlag)) && Kills > 0 && !TimedOut && SkipsInFight == BossesGivenUp
                                                 && (DuelSaved.Length == 0 || DuelSaveSafe && DuelReplayed.Length > 0 && BossKills.Any(b => b.StartsWith(DuelSaved)))
                                               : ReachedPyre && KeeperDown && Kills > 0 && !TimedOut && SkipsInFight == BossesGivenUp;
    /// <summary>12/13: play New Game's own route (Chapters 1 and 2: the trial duel, the writ, the warehouse job) and stop
    /// once this story flag is set, e.g. --fight-bot-until=quest.main_ch2_first_job.done.</summary>
    public string UntilFlag = "";
    /// <summary>--fight-bot-until=finished: play on until the campaign says the story is over (an ending, or the After).</summary>
    public const string UntilFinished = "finished";
    public bool StoryDone;
    /// <summary>Story fights the bot gave up on (with --fight-bot-until): the places a player at this level hits a wall.</summary>
    public readonly List<string> Walls = new();
    /// <summary>12/16: times the fall line caught the player, with the goal at the time and where they last stood.</summary>
    public readonly List<string> Falls = new();
    int _fellSeen;
    string _deathObj = "";
    int _deathsAtObj;
    /// <summary>Bosses (named set-piece foes) that fell to the bot's own blows, by name.</summary>
    public readonly List<string> BossKills = new();
    public bool KeeperFought => KeeperDown && KillsByKind.ContainsKey("thrall_warden");
    public string ReportPath = "";
    public float TimeLimit = Constants.FightBotTimeLimit;
    public readonly List<string> Lines = new();
    public readonly Dictionary<string, int> KillsByKind = new();

    bool _inFight;
    float _skipT, _cardT, _pressT, _fightT, _lastHp = -1f;
    bool _wasDead;
    HealthComponent _hooked;
    bool _deathHooked;
    int _deathsAtBoss;
    public int BossesGivenUp;
    readonly Dictionary<string, float> _hurtBy = new();
    readonly HashSet<ulong> _counted = new();
    readonly Dictionary<ulong, (int all, int cut)> _windSeen = new();   // foe -> blows it began, and how many of them were stopped
    readonly Dictionary<ulong, int> _answered = new();   // foe -> the windup count it was answered on
    int _dodgeFrames, _lastHits;
    float _stuckT, _bestGap = 99f, _roomWaitT;
    public int Unsticks;
    string _lastRoom = "";
    readonly HashSet<string> _held = new();

    public const string KeeperFlag = "keeper.keeper_cinder_warden";

    public static void Boot()
    {
        foreach (var a in OS.GetCmdlineUserArgs())
            if (a.StartsWith("--fight-bot-skill=") && float.TryParse(a["--fight-bot-skill=".Length..], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var sk)) Skill = Mathf.Clamp(sk, 0f, 1f);
            else if (a.StartsWith("--keeper-bot=")) { Active = new FightBot { ReportPath = KeeperReportPath(), KeeperQueue = KeeperList(a["--keeper-bot=".Length..]) }; }
            else if (a.StartsWith("--party-bot=")) { Active = new FightBot { ReportPath = KeeperReportPath(), PartyQueue = a["--party-bot=".Length..].Split(',').ToList() }; }
            else if (a.StartsWith("--foe-bot=")) { Active = new FightBot { ReportPath = KeeperReportPath(), FoeQueue = a["--foe-bot=".Length..].Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList() }; }
            else if (a == "--slice-bot" || a.StartsWith("--slice-bot="))
            {   // 12/29: the slice walked end to end (FightBotSlice.cs)
                Active = new FightBot { ReportPath = a.StartsWith("--slice-bot=") ? a["--slice-bot=".Length..] : "", Walks = true, UntilFlag = UntilFinished, TimeLimit = Constants.SliceBotTimeLimit };
                Campaign.ReadBotWants();
                Campaign.QuestRoute = OS.GetCmdlineUserArgs().Contains("--slice-next") ? Campaign.SliceNextRoute : Campaign.SliceRingRoute;
                foreach (var b in OS.GetCmdlineUserArgs()) if (b == "--slice-lane") Active.Lane = true; else if (b == "--slice-direct") Active.Direct = true; else if (b == "--slice-duels") Active.DuelsOn = true; else if (b == "--slice-patient") Active.Patient = true; else if (b == "--slice-morning") Active.Morning = true; else if (b.StartsWith("--volt-sites=")) Active.VoltSites = b["--volt-sites=".Length..].Split(',', System.StringSplitOptions.RemoveEmptyEntries); else if (b.StartsWith("--chamber-way=")) Active.ChamberWay = b["--chamber-way=".Length..]; else if (b.StartsWith("--mon-way=")) Active.MonWay = b["--mon-way=".Length..]; else if (b.StartsWith("--cause-way=")) Active.CauseWay = b["--cause-way=".Length..]; else if (b.StartsWith("--drill-way=")) Active.DrillWay = b["--drill-way=".Length..]; else if (b.StartsWith("--vault-way=")) Active.VaultWay = b["--vault-way=".Length..]; else if (b.StartsWith("--spine-way=")) Active.SpineWay = b["--spine-way=".Length..]; else if (b.StartsWith("--slice-ways=")) Active.Ways.AddRange(b["--slice-ways=".Length..].Split(','));
            }
            else if (a == "--fight-bot" || a.StartsWith("--fight-bot="))
            {
                Active = new FightBot { ReportPath = a.StartsWith("--fight-bot=") ? a["--fight-bot=".Length..] : "" };
                Campaign.ReadBotWants();
                foreach (var b in OS.GetCmdlineUserArgs()) if (b.StartsWith("--fight-bot-until=")) Active.UntilFlag = b["--fight-bot-until=".Length..]; else if (b.StartsWith("--ride-way=")) Active.RideWay = b["--ride-way=".Length..]; else if (b.StartsWith("--door-way=")) Active.DoorWay = b["--door-way=".Length..]; else if (b.StartsWith("--sick-way=")) Active.SickWay = b["--sick-way=".Length..]; else if (b.StartsWith("--yard-way=")) Active.YardWay = b["--yard-way=".Length..]; else if (b.StartsWith("--ring-way=")) { Active.RingWay = b["--ring-way=".Length..]; Remiris.Story.Campaign.DebugRingAll = Active.RingWay == "all"; } else if (b.StartsWith("--scaffold-way=")) Active.ScaffoldWay = b["--scaffold-way=".Length..]; else if (b.StartsWith("--gate-way=")) { var gw = b["--gate-way=".Length..].Split(":"); Active.GateWay = gw[0]; if (gw.Length > 1) Remiris.Story.Campaign.DGateForced = gw[1]; }
                foreach (var b in OS.GetCmdlineUserArgs()) if (b.StartsWith("--fight-bot-seconds=") && float.TryParse(b["--fight-bot-seconds=".Length..], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lim)) Active.TimeLimit = lim;   // 12/16: a whole New Game runs past the default limit
                if (Campaign.QuestRoute.Length == 0 && Active.UntilFlag.Length == 0) Campaign.QuestRoute = "slice_v1";
            }
    }

    void Hold(string action, bool on)
    {
        if (on) { if (_held.Add(action)) Input.ActionPress(action); }
        else if (_held.Remove(action)) Input.ActionRelease(action);
    }
    public IEnumerable<string> HeldNames => _held;
    public void ReleaseAll() { foreach (var a in _held.ToList()) Hold(a, false); }

    static bool Alive(EnemyAI e) => e != null && GodotObject.IsInstanceValid(e) && e.IsInsideTree() && e.Health != null && !e.Health.IsDead && !e.Dormant && e.Visible && !e.IsQueuedForDeletion();
    static bool Hostile(EnemyAI e) => Factions.Of(e) is not (WorldSide.Townsfolk or WorldSide.Wild) || e.Target?.Body is PlayerController && !e.Blind;   // (a watch guard with nothing against the player is no foe)

    /// <summary>A boss stays the fight wherever it stands (the bot walks off to a brazier and back).</summary>
    static bool Boss(EnemyAI e) => e.GetNodeOrNull("BossRunner") != null;

    /// <summary>A named foe (a story boss carries its name over its head), else null.</summary>
    static string Named(EnemyAI e) => e.HasMeta(Campaign.StoryBossMeta) ? e.GetMeta(Campaign.StoryBossMeta).AsString() : Boss(e) ? e.Name.ToString() : null;

    /// <summary>12/13 (with --fight-bot-until): two seconds into the first named duel the bot saves, which must write the
    /// moment before the fight, then loads that save; the duel must come round again and be won by hand.</summary>
    public string DuelSaved = "", DuelReplayed = "";
    public bool DuelSaveSafe;

    /// <summary>Foes that are on the player now.</summary>
    /// <summary>12/16: a story fight's own foes count wherever they stand (a fight begun 20 m from the player, after a
    /// route fight had drawn the bot off, was skipped as "nobody in reach" with the Ring hub's packs standing nearer).</summary>
    static bool StoryFoe(EnemyAI e) => Campaign.Instance is { } c && GodotObject.IsInstanceValid(c) && c.Fighting && c.Enemies.Contains(e);

    /// <summary>12/16: the Celestial's tier-1 puppet cannot be beaten; its games run while the ending places are walked, so the
    /// bot walks on (a skip commits the first place that answers) instead of swinging at it forever.</summary>
    static bool PuppetGame(EnemyAI e) => Campaign.Instance?.Celestial is { } cf && GodotObject.IsInstanceValid(cf) && cf.Now is Remiris.Story.CelestialFight.Phase.Tier1 or Remiris.Story.CelestialFight.Phase.Done && cf.Body == e;   // (satisfied, it stands and watches the climb)
    static List<EnemyAI> FoesOn(SceneTree tree, PlayerController p) => tree.GetNodesInGroup("enemy").OfType<EnemyAI>()
        .Where(e => Alive(e) && Hostile(e) && !PuppetGame(e) && !LeftAlone(e) && !BehindWall(e, p) && (Boss(e) || StoryFoe(e) || e.GlobalPosition.DistanceTo(p.GlobalPosition) <= Constants.FightBotRange && Mathf.Abs(e.GlobalPosition.Y - p.GlobalPosition.Y) < 6f))
        .OrderBy(e => e.GlobalPosition.DistanceSquaredTo(p.GlobalPosition)).ToList();

    string _questNoted = "", _fightNamed = "";
    static bool HuntsFirst => OS.GetCmdlineUserArgs().Contains("--fight-bot-hunts");
    public void Tick(SceneTree tree, float dt)
    {
        if (Done) return;
        if (KeeperQueue != null) { KeeperTick(tree, dt); return; }
        if (PartyQueue != null) { PartyTick(tree, dt); return; }
        if (FoeQueue != null) { FoeTick(tree, dt); return; }
        RunSeconds += dt;
        if (Campaign.Instance is { } ch) ch.DebugHuntsFirst = HuntsFirst;   // every tick: a load makes a new campaign, and the bot rang the bell past the priest it had saved in front of
        if (Campaign.Instance is { } cq && Remiris.Systems.QuestCampaign.Current is { Length: > 0 } nowQ && nowQ != _questNoted) { _questNoted = nowQ; Note($"quest {nowQ}"); }
        if (Clock.Tick(RunSeconds, FightSeconds, Fights, Deaths, CardWords, Cards) is { } spent) Note(spent);
        var c = Campaign.Instance;
        var p = DevTools.FindPlayer(tree);
        if (c == null || !GodotObject.IsInstanceValid(c) || p == null) return;
        if (c.Level != null && GodotObject.IsInstanceValid(c.Level) && c.Level.Data?.Labyrinth == "pyre") ReachedPyre = true;
        if (StoryFlags.Has(KeeperFlag)) KeeperDown = true;
        SetStory();
        if (c.Finished) StoryDone = true;
        if (UntilFlag.Length > 0) { if (StoryFlags.Has(UntilFlag) && !c.Fighting && !StoryFlags.All.Any(f => f.StartsWith(Campaign.DueKey)) || c.Finished) { Finish(tree, "reached " + UntilFlag); return; } }
        else if (KeeperDown && !c.Fighting || c.Finished || c.QuestRunDone) { Finish(tree, "keeper down or route done"); return; }
        if (RunSeconds >= TimeLimit) { TimedOut = true; Finish(tree, "time limit"); return; }

        // falls out of the world (a hole in a floor, a spot placed over nothing): say where from
        if (p.FellOut != _fellSeen) { _fellSeen = p.FellOut; Falls.Add($"{c.Objective}: last stood at {p.LastFellFrom.Snapped(0.1f)}"); Note($"  FELL out of the world ({c.Objective}); last stood at {p.LastFellFrom.Snapped(0.1f)}, now at {p.GlobalPosition.Snapped(0.1f)}"); }
        // deaths and damage taken
        bool dead = p.Health.IsDead;
        if (_hooked != p.Health) { _hooked = p.Health; p.Health.OnDamaged += (amt, src) => { var bm = (src as EnemyAI)?.GetNodeOrNull<BossRunner>("BossRunner")?.Moves; var k = $"{(src as EnemyAI)?.Def.Id ?? src?.Name ?? "none"}/{(bm != null ? "boss " + (bm.Current?.Id ?? "own blow") : p.Health.LastKind.ToString())}"; _hurtBy[k] = _hurtBy.GetValueOrDefault(k) + amt; if (bm != null && bm.ReelLeft > 0f && amt > 0f) Note($"  HIT BY A REELING BOSS: {k} {amt:0}, {bm.ReelLeft:0.0} s of the reel left"); }; }
        if (dead && !_wasDead)
        {
            Deaths++;
            foreach (var bf in p.GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>().Where(x => x.GetNodeOrNull<Remiris.Story.BossRunner>("BossRunner") != null)) Note($"  the boss stood at {bf.Health.Current:0} of {bf.Health.MaxHealth:0} after {_fightT:0} s, wards broken {bf.GetNodeOrNull<BossRunner>("BossRunner")?.Moves?.Breaks}, moves {string.Join(" ", bf.GetNodeOrNull<BossRunner>("BossRunner")?.Moves?.Used.Select(u => u.Key + ":" + u.Value) ?? System.Array.Empty<string>())}");
            Note($"died [hurt {DamageTaken:0} so far] ({c.Objective}) at {p.GlobalPosition.Snapped(0.1f)}; hurt by {string.Join(", ", _hurtBy.OrderByDescending(h => h.Value).Select(h => $"{h.Key} {h.Value:0}"))}");
            _hurtBy.Clear();
        }
        _wasDead = dead;
        if (_lastHp >= 0f && p.Health.Current < _lastHp && !p.ChildMode) DamageTaken += _lastHp - p.Health.Current;
        _lastHp = p.Health.Current;

        // kills (any foe that falls while the bot fights counts once; a body can leave the enemy group as it dies, so the
        // death itself is heard)
        if (!_deathHooked)
        {
            _deathHooked = true;
            HealthComponent.AnyDeath += (h, _) =>
            {
                if (Active != this || Done || !_inFight || h?.GetParent() is not EnemyAI e || !_counted.Add(e.GetInstanceId())) return;
                Kills++; var k = e.Def.Id; KillsByKind[k] = KillsByKind.GetValueOrDefault(k) + 1;
                if (Named(e) is { } nm) { BossKills.Add($"{nm} ({k})"); Note($"  boss down by hand: {nm} ({k})"); }
            };
        }

        // cards: the first option, after a short read
        if (c.Ui != null && c.Ui.CardOpen)
        {
            ReleaseAll();
            if ((_cardT += dt) >= 0.3f) { _cardT = 0f; CardWords += (c.Ui.CardTitle + " " + c.Ui.CardBody).Split(new[] { ' ', '\n', '\t' }, System.StringSplitOptions.RemoveEmptyEntries).Length; c.Ui.Choice = Mathf.Max(0, c.RoutePick); Cards++; }
            return;
        }
        _cardT = 0f;

        var foes = p.ChildMode || dead ? new List<EnemyAI>() : FoesOn(tree, p);
        // a story fight (any foes) that beat the bot this many times on the same objective: record it and move on
        string obj = System.Text.RegularExpressions.Regex.Replace(c.Objective ?? "", @"\s*\(\d+ left\)| · .*", "");
        if (obj != _deathObj) { _deathObj = obj; _deathsAtObj = Deaths; }
        if (UntilFlag.Length > 0 && foes.Count > 0 && !foes.Any(Boss) && Deaths - _deathsAtObj >= Constants.FightBotBossLives)
        {
            Note($"  gave up on '{obj}' after {Constants.FightBotBossLives} defeats at Soul level {Remiris.Skills.SoulProgress.Level}, hp {p.Health.MaxHealth:0} (counted as a skip in a fight)");
            Walls.Add($"{obj} ({string.Join(", ", foes.GroupBy(f => f.Def.Id).Select(g => g.Count() + " " + g.Key))} on the bot at once)");
            BossesGivenUp++; _deathsAtObj = Deaths; Skips++; SkipsInFight++; ReleaseAll(); c.DebugComplete();
            return;
        }
        if (foes.Count > 0 && foes.Any(Boss) && Deaths - _deathsAtBoss >= Constants.FightBotBossLives)
        {   // a boss that beat the bot this many times: record the loss and move the story on (a counted skip)
            Note($"  gave up on the {foes.First(Boss).Def.Id} after {Constants.FightBotBossLives} defeats (counted as a skip in a fight)");
            BossesGivenUp++; _deathsAtBoss = Deaths; Skips++; SkipsInFight++; ReleaseAll(); c.DebugComplete();
            return;
        }
        if (!dead && !p.IsStone && !p.Downed && (TowerWalk(c, p, dt) || MoonWalk(c, p, ref foes, dt) || RideWalk(c, p, ref foes, dt) || SpineWalk(c, p, ref foes, dt) || ChamberWalk(c, p, ref foes, dt) || VaultWalk(c, p, ref foes, dt) || MonWalk(c, p, ref foes, dt) || DrillWalk(c, p, ref foes, dt) || CauseWalk(c, p, ref foes, dt) || DoorWalk(c, p, ref foes, dt) || SickWalk(c, p, ref foes, dt) || YardWalk(c, p, ref foes, dt) || GateWalk(c, p, ref foes, dt) || RingWalk(c, p, ref foes, dt) || ScaffoldWalk(c, p, ref foes, dt) || LaneWalk(c, p, ref foes, dt) || CartWalk(c, p, ref foes, dt) || VoltWalk(c, p, foes, dt))) { _skipT = 0f; _fightIdleT = 0f; return; }
        if (foes.Count > 0)
        {
            _fightIdleT = 0f;
            _walker?.Release(); _rejoin = true;   // the walk lets go of the buttons before the fight takes them
            if (!foes.Any(Boss)) _deathsAtBoss = Deaths;
            if (!_inFight) { _inFight = true; Fights++; _fightT = 0f; _windSeen.Clear(); Note($"pace before fight {Fights}: cards={Cards} words={CardWords} reading about {CardWords / ReadWordsPerMinute:0.0} min (cards only; walking and staged scenes not counted)"); Note($"teaching before fight {Fights}: stage {Remiris.Story.KitTeaching.Stage} ({Remiris.Story.KitTeaching.StageNames[Remiris.Story.KitTeaching.Stage]}), fight cards shown={Remiris.Story.CombatPrompts.Shown}, last={Remiris.Story.CombatPrompts.LastId}, kept back so far={Remiris.Story.KitTeaching.Held} ({Remiris.Story.KitTeaching.LastHeld}) clock={Remiris.Story.KitTeaching.Clock:0}s seen={string.Join(",", Remiris.Core.StoryFlags.All.Where(f => f.StartsWith("prompt.")).Select(f => f[7..]))}"); Note($"fight {Fights} [hurt {DamageTaken:0} so far]: {string.Join(", ", foes.GroupBy(f => f.Def.Id).Select(g => g.Count() + " " + g.Key))} ({c.Objective}) me at {p.GlobalPosition.Snapped(0.1f)}, first foe at {foes[0].GlobalPosition.Snapped(0.1f)}"); }
            // 12/31: fights that run into each other are one to the count; say when the next one takes over (the Second Cascade was hidden inside a road fight)
            if (c.Fighting && c.FightObjective != _fightNamed) { _fightNamed = c.FightObjective; if (_fightT > 0f) Note($"  still fighting [hurt {DamageTaken:0} so far], now: {_fightNamed}"); }
            _fightT += dt; FightSeconds += dt;
            if (UntilFlag.Length > 0 && DuelSaved.Length == 0 && _fightT > 2f && !Remiris.Systems.QuestCampaign.Current.StartsWith("q_lab_") && foes.Select(Named).FirstOrDefault(n => n != null) is { } duel)
            {   // save mid-duel, then load it: the save is the moment before the fight, and the duel comes round again
                DuelSaved = duel;
                string why = SaveSystem.SaveHere("slot3");
                var sv = SaveSystem.Read("slot3");
                DuelSaveSafe = why == "" && sv?.Kind == "safe" && SaveSystem.LastNote == SaveRules.SafeMoment;
                Note($"  saved mid-duel with {duel}: kind={sv?.Kind} note='{SaveSystem.LastNote}' why='{why}' at {sv?.Checkpoint}; loading it");
                ReleaseAll(); p.Lock?.Release("fight bot: reload"); _inFight = false;
                SaveSystem.Load("slot3", tree);
                return;
            }
            if (DuelSaved.Length > 0 && DuelReplayed.Length == 0 && foes.Select(Named).Contains(DuelSaved)) { DuelReplayed = DuelSaved; Note($"  {DuelSaved} came round again after the load"); }
            if (CelestialRules(c, p, dt)) return;
            Pilot(p, foes, dt);
            return;
        }
        if (_inFight)
        {
            _inFight = false; ReleaseAll(); p.Lock?.Release("fight bot: fight over");
            var left = tree.GetNodesInGroup("enemy").OfType<EnemyAI>().Where(e => GodotObject.IsInstanceValid(e) && e.Health != null && !e.Health.IsDead)
                .OrderBy(e => e.GlobalPosition.DistanceSquaredTo(p.GlobalPosition)).FirstOrDefault();
            Note($"  over in {_fightT:0.0} s [hurt {DamageTaken:0} so far] foe windups {_windSeen.Values.Sum(v => v.all)}, stopped {_windSeen.Values.Sum(v => v.cut)}" + (left == null ? "" : $" (nearest standing: {left.Def.Id} at {left.GlobalPosition.DistanceTo(p.GlobalPosition):0.0} m, dy {left.GlobalPosition.Y - p.GlobalPosition.Y:0.0}, visible={left.Visible}, dormant={left.Dormant}, state={left.State}, side={Factions.Of(left)})"));
        }

        // a labyrinth's rooms: go to the next room's foes before the walk is skipped
        if (!p.ChildMode && c.Level != null && GodotObject.IsInstanceValid(c.Level) && c.Level != c.Moon && c.Level != c.Tower)
        {
            // the first room (in the level's order) that still has foes standing: stand at its door, as walking in would
            var room = c.Level.Data.Rooms.FirstOrDefault(r => c.Level.FoesByRoom.TryGetValue(r.Id, out var l) && l.Any(e => Alive(e) && Hostile(e)));
            if (room != null && room.Id == _lastRoom)
            {   // at its door already: give the room a moment, then step up to its nearest foe
                if ((_roomWaitT += dt) < 1.5f) return;
                var e0 = c.Level.FoesByRoom[room.Id].Where(Alive).OrderBy(e => e.GlobalPosition.DistanceSquaredTo(p.GlobalPosition)).First();
                var dir = (p.GlobalPosition - e0.GlobalPosition) with { Y = 0f };
                p.GlobalPosition = ClearSpotNear(p, e0, 4f);
                p.Velocity = Vector3.Zero; _roomWaitT = 0f; Teleports++;
                Note($"  up to the {e0.Def.Id} in {room.Id} (foe at {e0.GlobalPosition.Snapped(0.1f)}, door at {c.Level.Entry(room.Id).Snapped(0.1f)}, me at {p.GlobalPosition.Snapped(0.1f)})");
                return;
            }
            if (room != null)
            {
                _lastRoom = room.Id;
                p.GlobalPosition = c.Level.Entry(room.Id) + Vector3.Up * 0.3f;
                p.Velocity = Vector3.Zero;
                Teleports++; Note($"to room {room.Id} ({string.Join(", ", c.Level.FoesByRoom[room.Id].Where(Alive).Select(e => e.Def.Id))})");
                _roomWaitT = 0f;
                return;
            }
        }

        // 12/29: the slice bot walks to where the story waits, and into the break-ins, before anything is skipped
        if (Walks && SliceWalk(c, p, dt)) { _skipT = 0f; return; }

        // nothing to fight: move the story on (never while the player is stone or downed: that is a fight's restart)
        ReleaseAll();
        if (p.Health.IsDead || p.IsStone || p.Downed) { _skipT = 0f; return; }
        // a story fight with nobody in reach: wait it out (foes still on their way) before a skip, which is counted
        if (c.Fighting && (_fightIdleT += dt) < Constants.FightBotStuckSeconds * 2f) return;
        if ((_skipT += dt) >= Constants.FightBotSkipEvery)
        {
            _skipT = 0f; _fightIdleT = 0f; Skips++;
            if (c.Fighting)
            {   // a story fight whose foes never came in reach: say where they are
                SkipsInFight++;
                var standing = tree.GetNodesInGroup("enemy").OfType<EnemyAI>().Where(e => GodotObject.IsInstanceValid(e) && e.Health != null && !e.Health.IsDead).ToList();
                Note($"  skipped a fight with nobody in reach ({c.Objective}) me at {p.GlobalPosition.Snapped(0.1f)}; standing: {string.Join(", ", standing.Take(6).Select(e => $"{e.Def.Id} at {e.GlobalPosition.Snapped(0.1f)} dormant={e.Dormant} visible={e.Visible} side={Factions.Of(e)}"))}");
            }
            c.DebugComplete();
        }
    }

    /// <summary>One frame of fighting with the player's own buttons.</summary>
    /// <summary>Tests: fight one foe with the bot's hands (the Festival stair fight's skilled and careless players).</summary>
    public void PilotFor(PlayerController p, List<EnemyAI> foes, float dt) => Pilot(p, foes, dt);
    public void PilotFor(PlayerController p, EnemyAI foe, float dt) => Pilot(p, new List<EnemyAI> { foe }, dt);

    public void WalkTo(PlayerController p, Vector3 at, float dt) => Steer(p, at, 0.2f, dt, false);
    public void StopSwing() => Hold(InputActions.HandLeft, false);
    public void SwingAt(PlayerController p, Vector3 at, float reach, float dt) => Steer(p, at, reach, dt);

    void Pilot(PlayerController p, List<EnemyAI> foes, float dt)
    {
        CastRelease();
        foreach (var e in foes) _windSeen[e.GetInstanceId()] = (e.Windups, e.WindupsInterrupted);
        // stuck check: no hit landed and no ground gained for a while -> put the fighter beside its target (and say so)
        var near = foes[0];
        _guardMan = near;
        float gap = near.GlobalPosition.DistanceTo(p.GlobalPosition);
        int hits = p.Combat?.HitsLanded ?? 0;
        if (hits != _lastHits || gap < _bestGap - 0.5f) { _lastHits = hits; _bestGap = gap; _stuckT = 0f; }
        else if ((_stuckT += dt) >= Constants.FightBotStuckSeconds)
        {
            _stuckT = 0f; _bestGap = 99f; Unsticks++;
            var dir = (p.GlobalPosition - near.GlobalPosition) with { Y = 0f };
            p.GlobalPosition = ClearSpotNear(p, near, 2f);
            p.Velocity = Vector3.Zero;
            Note($"  unstuck beside {near.Def.Id}, against {InTheWay(p)} (gap was {gap:0.0} m, child={p.ChildMode}, locked={p.Lock?.Locked} drop={p.Lock?.LastDrop}, inCombat={p.InCombat}, hits={hits}, L={p.Inventory?.Equipped(Remiris.Inventory.EquipSlot.LeftHand)?.Def.Id} R={p.Inventory?.Equipped(Remiris.Inventory.EquipSlot.RightHand)?.Def.Id} weapon={p.Combat?.WeaponName} phase={p.Combat?.Phase} presses={Presses} swings={p.Combat?.SwingsStarted} dy={near.GlobalPosition.Y - p.GlobalPosition.Y:0.0} foeState={near.State} yawGap={Mathf.RadToDeg(Mathf.Wrap(Mathf.Atan2(-(near.GlobalPosition - p.GlobalPosition).X, -(near.GlobalPosition - p.GlobalPosition).Z) - p.GlobalRotation.Y, -Mathf.Pi, Mathf.Pi)):0} last={p.Combat?.LastResult})");
        }
        // 12/16: a double toll rings twice ("dodge twice, on each bell"): the second dodge, a beat after the first
        if (_secondDodgeT > 0f && (_secondDodgeT -= dt) <= 0f && _dodgeFrames <= 0)
        {
            if (_rng.Randf() <= Skill)
            {
                Hold(InputActions.MoveForward, false); Hold(InputActions.HandLeft, false);
                _dodgeDir = InputActions.MoveBack;
                Hold(_dodgeDir, true); Hold(InputActions.Dodge, true); _dodgeFrames = 6; Dodges++; BossDodges++;
                return;
            }
            Missed++;
        }
        // 12/16: a ground wave ("jump on the downbeat"): jump as the wave's edge reaches the feet, not at the end of the
        // windup (the wave rolls out at BossWaveSpeed, so a far player jumped too early and landed into it)
        if (_dodgeFrames <= 0 && foes.FirstOrDefault(Boss) is { } wb && wb.GetNodeOrNull<BossRunner>("BossRunner")?.Moves is { } wm)
        {
            if (wm.WaveRadius < 0f) _waveJumped = false;
            else if (!_waveJumped)
            {
                float waveGap = (p.GlobalPosition with { Y = 0f }).DistanceTo(wb.GlobalPosition with { Y = 0f }) - wm.WaveRadius;
                if (waveGap <= Constants.BossWaveSpeed * Constants.FightBotWaveJumpLead + 0.5f && p.IsOnFloor())
                {
                    _waveJumped = true;
                    if (_rng.Randf() <= Skill) { Hold(InputActions.Jump, true); _dodgeDir = InputActions.Jump; _dodgeFrames = 4; Dodges++; BossDodges++; return; }
                    Missed++;
                }
            }
        }
        // a boss's tell (BossMoves): its file says how to meet each move (Defend), so read it as a player reads the tell
        if (_dodgeFrames <= 0 && BossTell(p, foes, out var bossMove, out float bossLeft))
        {
            if (bossLeft <= (bossMove.dodge ? Constants.FightBotDodgeLead : Constants.FightBotParryLead))
            {
                _bossAnswered = true;
                if (_rng.Randf() > Skill) { Missed++; goto noAnswer; }   // a player who misreads this one
                Hold(InputActions.MoveForward, false); Hold(InputActions.HandLeft, false);
                if (foes.FirstOrDefault(Boss) is { } bf) FaceTo(p, bf.GlobalPosition);   // a dodge is read off the facing: square up first
                if (bossMove.jump) { Hold(InputActions.Jump, true); _dodgeDir = InputActions.Jump; _dodgeFrames = 4; Dodges++; BossDodges++; }
                else if (bossMove.dodge)
                {
                    _dodgeDir = bossMove.side ? InputActions.MoveLeft : InputActions.MoveBack;
                    Hold(_dodgeDir, true); Hold(InputActions.Dodge, true); _dodgeFrames = 6; Dodges++; BossDodges++;
                    if (foes.FirstOrDefault(Boss)?.GetNodeOrNull<BossRunner>("BossRunner")?.Moves?.Current?.Kind == "double_toll")
                        _secondDodgeT = bossLeft + Constants.BellTollGap - Constants.FightBotDodgeLead;
                }
                else { Hold(InputActions.Context, true); Parries++; BossParries++; }
                return;
            }
            if (bossMove.dodge && bossMove.keepAway) { Hold(InputActions.MoveForward, false); Hold(InputActions.HandLeft, false); return; }   // don't walk into a slam
        }
        noAnswer: ;
        // answer a tell from a foe close enough to land it
        var threat = foes.Where(e => e.State == AiState.Windup && e.GlobalPosition.DistanceTo(p.GlobalPosition) <= e.Def.AttackReach + 1.6f)
                         .OrderBy(e => e.WindupLen - e.StateTime).FirstOrDefault();
        Hold(InputActions.Context, false);
        if (_dodgeFrames > 0) { _dodgeFrames--; if (_dodgeFrames == 0) { Hold(InputActions.Dodge, false); Hold(InputActions.MoveBack, false); Hold(_dodgeDir, false); } return; }
        // 12/30: a foe's cast about to land where the player stands: out of the ring (a misread one is stood in)
        foreach (var c in EnemyCaster.All)
        {
            if (!c.Casting || c.WindupLeft > Constants.FightBotDodgeLead || c.GetParent() is not EnemyAI ce || (p.GlobalPosition - (EnemyCaster.AroundCaster(c.Power) ? ce.GlobalPosition : c.Mark)) .Length() > c.Radius) continue;
            if (_castSeen.TryGetValue(c.GetInstanceId(), out var cn) && cn == c.Casts) continue;
            _castSeen[c.GetInstanceId()] = c.Casts;
            if (_rng.Randf() > Skill) { Missed++; continue; }
            Hold(InputActions.MoveForward, false); Hold(InputActions.HandLeft, false);
            _dodgeDir = InputActions.MoveBack; Hold(_dodgeDir, true); Hold(InputActions.Dodge, true); _dodgeFrames = 6; Dodges++;
            return;
        }
        if (BruteTick(p, foes, dt)) { _stuckT = 0f; return; }   // a Hulk: its hand, its back (FightBotFoes.cs)
        if (threat != null && (!_answered.TryGetValue(threat.GetInstanceId(), out var w) || w != threat.Windups))
        {
            float left = threat.WindupLen - threat.StateTime;
            var peril = threat.CurrentPeril;
            bool due = peril is Peril.Sweep or Peril.Grab ? left <= Constants.FightBotDodgeLead : left <= Constants.FightBotParryLead;
            if (due && Skill < 1f && _rng.Randf() > Skill) { _answered[threat.GetInstanceId()] = threat.Windups; Missed++; due = false; }   // a player who misreads this one
            if (due && peril is Peril.Sweep or Peril.Grab && left <= Constants.FightBotDodgeLead)
            {
                _answered[threat.GetInstanceId()] = threat.Windups;
                Hold(InputActions.MoveForward, false); Hold(InputActions.HandLeft, false);
                Hold(InputActions.MoveBack, true); Hold(InputActions.Dodge, true); _dodgeFrames = 6; Dodges++;
                return;
            }
            if (due && peril is not (Peril.Sweep or Peril.Grab) && left <= Constants.FightBotParryLead)
            {
                _answered[threat.GetInstanceId()] = threat.Windups;
                Hold(InputActions.HandLeft, false);
                Hold(InputActions.Context, true); Parries++;   // released next frame: a tap
                return;
            }
        }

        // powers: a ward a held power answers, the bells, the live posts (FightBotPowers.cs)
        if (PowerTick(p, foes.FirstOrDefault(Boss), dt))
        {   // 12/31: walking up to cast counts as standing still when no ground is won (it pushed against a piece of the Linesman's yard for ever)
            if (!_held.Contains(InputActions.MoveForward) || p.Velocity.Slide(Vector3.Up).Length() > 1f) _stuckT = 0f;
            return;
        }

        // a Keeper whose ward is fed by lit braziers: put the braziers out first (a swing beside one), as the fight teaches
        var target = foes[0];
        var runner = foes.Select(f => f.GetNodeOrNull<BossRunner>("BossRunner")).FirstOrDefault(r => r != null && r.Ward is { Up: true } && r.Lit > 0);
        if (runner != null)
        {
            var b = runner.Braziers.Where(x => GodotObject.IsInstanceValid(x) && x.Lit).OrderBy(x => x.GlobalPosition.DistanceSquaredTo(p.GlobalPosition)).First();
            if (b != _brazier) { _brazier = b; _brazierT = 0f; Note($"  for the brazier at {b.GlobalPosition.Snapped(0.1f)} ({runner.Lit} lit)"); }
            if ((_brazierT += dt) >= Constants.FightBotStuckSeconds)
            {   // could not reach it on foot (a wall, the Warden in the way): stand beside it
                var off = (p.GlobalPosition - b.GlobalPosition) with { Y = 0f };
                p.GlobalPosition = b.GlobalPosition + (off.LengthSquared() > 0.01f ? off.Normalized() : Vector3.Back) * 1.2f + Vector3.Up * 0.3f;
                p.Velocity = Vector3.Zero; _brazierT = 0f; Unsticks++;
            }
            _stuckT = 0f;
            Steer(p, b.GlobalPosition, Constants.BrazierReach * 0.6f, dt);
            return;
        }
        _brazier = null;
        // lock on to the nearest foe and close in
        if (p.Lock != null && p.Lock.Target != target) { p.Lock.Targets.Clear(); p.Lock.Targets.Add(target); }
        if ((target.Rank == WardenRank.Paviser || BeastTribe.Of(target)?.Tribe == Tribe.Rimeback) && !target.PostureBroken && target.State is not (AiState.Stunned or AiState.Recover) && RoundTheWall(p, target, dt)) return;
        Steer(p, target.GlobalPosition, Constants.FightBotStrikeRange + target.Def.Radius, dt);
    }

    /// <summary>12/30: a pavise eats what lands on its front, so a player who reads it walks round to the open side (skill = how often).</summary>
    readonly Dictionary<ulong, int> _castSeen = new();
    float _wallT; bool _wallRead, _wallBait; float _wallSide = 1f;
    bool RoundTheWall(PlayerController p, EnemyAI foe, float dt)
    {
        var off = (p.GlobalPosition - foe.GlobalPosition) with { Y = 0f };
        if (off.Length() > 4.5f || off.LengthSquared() < 0.01f) return false;
        if ((_wallT -= dt) <= 0f) { _wallT = 2.5f; _wallRead = _rng.Randf() <= Skill; _wallBait = !_wallBait; _wallSide = _rng.Randf() < 0.5f ? 1f : -1f; }
        if (!_wallRead || foe.Forward.Dot(off.Normalized()) < 0.2f) return false;
        if (_stuckT > Constants.FightBotStuckSeconds * 0.4f) return false;   // 12/31: he never swung and the two stood there for ever: hit the shield, as anybody would
        // 12/31: he turns as fast as you walk, so every other time stand in reach and wait for his swing: it is parried, or he is open after it
        if (_wallBait) { Steer(p, foe.GlobalPosition, Constants.FightBotStrikeRange + foe.Def.Radius, dt, false); return true; }
        Steer(p, foe.GlobalPosition + off.Normalized().Rotated(Vector3.Up, 0.9f * _wallSide) * (foe.Def.Radius + 1.5f), 0.2f, dt, false);
        return true;
    }

    Brazier _brazier; float _brazierT, _fightIdleT;
    bool _bossAnswered;
    string _dodgeDir = InputActions.MoveBack;
    public int BossParries, BossDodges, BossTells, Missed;
    /// <summary>--fight-bot-skill=0..1: the share of boss tells the bot answers (1 = every one, on time). Below 1 it plays
    /// like a player who misreads some.</summary>
    public static float Skill = 1f;
    /// <summary>--fight-bot-seed=N: the same player on another day (12/31). Without it every run rolls the same.</summary>
    static ulong SeedArg() => OS.GetCmdlineUserArgs().Where(a => a.StartsWith("--fight-bot-seed="))
        .Select(a => ulong.TryParse(a["--fight-bot-seed=".Length..], out var n) ? n : 12345).DefaultIfEmpty(12345UL).First();
    readonly RandomNumberGenerator _rng = new() { Seed = SeedArg() };

    /// <summary>A boss in its windup whose move would reach the player, not answered yet. dodge: the file says dodge only, or
    /// the move is unblockable; side: a rush (step off its line); keepAway: a slam (don't walk into it). Moves that deal no
    /// damage (drink, relight) are a chance to hit, not a threat.</summary>
    bool BossTell(PlayerController p, List<EnemyAI> foes, out (bool dodge, bool side, bool jump, bool keepAway) how, out float left)
    {
        how = default; left = 0f;
        var e = foes.FirstOrDefault(Boss);
        var mv = e?.GetNodeOrNull<BossRunner>("BossRunner")?.Moves;
        if (mv == null || mv.Now != BossMoves.Step.Windup || mv.Current == null) { _bossInWindup = false; return false; }
        if (!_bossInWindup) { _bossInWindup = true; _bossAnswered = false; BossTells++; }   // a new windup
        var m = mv.Current;
        if (_bossAnswered || m.Damage <= 0f || m.Kind == "wave") return false;   // a wave is met as it arrives (above)
        float reach = (m.Kind is "rush" or "gap_close" or "stampede" ? m.Range + 2f : m.Range + 1.5f) + e.Def.Radius;
        if (e.GlobalPosition.DistanceTo(p.GlobalPosition) > reach) return false;
        // the file's own advice: parry when it says so (and the move can be parried), jump a sweep it says to jump, and
        // otherwise get out of the way (sideways off a line or a spot, back out of a ring or a slam)
        string d = (m.Defend ?? "").ToLowerInvariant();
        bool parry = !m.Unblockable && (d.Contains("parry") || d.Contains("block"));
        bool jump = !parry && d.Contains("jump");
        bool side = m.Kind is "rush" or "gap_close" or "stampede" or "lance" || d.Contains("aside") || d.Contains("off the spot") || d.Contains("line");
        how = (!parry, side, jump, m.Kind is "slam_fire" or "slam" or "crown" || d.Contains("leave the ring"));
        left = mv.WindupLeft;
        return true;
    }
    bool _bossInWindup;
    float _secondDodgeT;
    bool _waveJumped;


    static void FaceTo(PlayerController p, Vector3 at)
    {
        var to = (at - p.GlobalPosition) with { Y = 0f };
        if (to.LengthSquared() > 0.01f) p.Rotation = new Vector3(0f, Mathf.Atan2(-to.X, -to.Z), 0f);
    }

    /// <summary>Turn toward a point as a stick would, walk in until within reach, then tap the weapon hand (the string's
    /// buffer carries the follow-ups). The lock drops when the camera loses sight; the bot still faces its mark.</summary>
    EnemyAI _guardMan; int _guardSeen = -1; bool _guardWait;
    void Steer(PlayerController p, Vector3 at, float reach, float dt, bool swing = true)
    {
        var to = (at - p.GlobalPosition) with { Y = 0f };
        if (to.LengthSquared() > 0.01f)
        {
            float want = Mathf.Atan2(-to.X, -to.Z), have = p.GlobalRotation.Y;
            float diff = Mathf.Wrap(want - have, -Mathf.Pi, Mathf.Pi);
            p.RotateY(Mathf.Clamp(diff, -Constants.FightBotTurnRate * dt, Constants.FightBotTurnRate * dt));
        }
        bool close = to.Length() <= reach;
        if (swing && _guardMan is { } gm && GodotObject.IsInstanceValid(gm) && gm.GuardUp)
        {   // 12/30: a raised guard: a player who reads it holds the string and waits for the answer
            if (_guardSeen != gm.GuardsRaised) { _guardSeen = gm.GuardsRaised; _guardWait = _rng.Randf() <= Skill; }
            if (_guardWait) swing = false;
        }
        // 1/1: on a walk it turns first and goes after: running while it turned, it circled a near spot for ever
        bool turning = !swing && to.LengthSquared() > 0.01f && Mathf.Abs(Mathf.Wrap(Mathf.Atan2(-to.X, -to.Z) - p.GlobalRotation.Y, -Mathf.Pi, Mathf.Pi)) > 0.8f;
        Hold(InputActions.MoveForward, !close && !turning);
        _pressT -= dt;
        if (swing && close && _pressT <= 0f)
        {
            if (_held.Contains(InputActions.HandLeft)) Hold(InputActions.HandLeft, false);
            else { Hold(InputActions.HandLeft, true); Presses++; }
            _pressT = Constants.FightBotPressEvery;
        }
        else if (!close) Hold(InputActions.HandLeft, false);
    }

    /// <summary>A spot this far from the foe with a clear line to it and floor under it (tries eight directions, the player's
    /// side first), so a stand-in step never lands behind a wall.</summary>
    static Vector3 ClearSpotNear(PlayerController p, EnemyAI foe, float dist)
    {
        var space = p.GetWorld3D().DirectSpaceState;
        var eye = foe.GlobalPosition + Vector3.Up * 1.0f;
        var first = (p.GlobalPosition - foe.GlobalPosition) with { Y = 0f };
        float a0 = first.LengthSquared() > 0.01f ? Mathf.Atan2(first.X, first.Z) : 0f;
        var ex = new Godot.Collections.Array<Rid> { p.GetRid(), foe.GetRid() };
        for (int i = 0; i < 8; i++)
        {
            float a = a0 + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * Mathf.Pi / 4f;
            var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            var to = eye + dir * (dist + 0.6f);
            var q = PhysicsRayQueryParameters3D.Create(eye, to); q.Exclude = ex;
            if (space.IntersectRay(q).Count > 0) continue;
            var spot = eye + dir * dist;
            var down = PhysicsRayQueryParameters3D.Create(spot, spot + Vector3.Down * 3f); down.Exclude = ex;
            var floor = space.IntersectRay(down);
            if (floor.Count == 0) continue;
            return (Vector3)floor["position"] + Vector3.Up * 0.3f;
        }
        var back = first.LengthSquared() > 0.01f ? first.Normalized() : Vector3.Back;
        return foe.GlobalPosition + back * dist + Vector3.Up * 0.3f;
    }

    void Note(string s) { Lines.Add(s); GD.Print("[fight-bot] " + s); }

    public string Summary => $"fights={Fights} kills={Kills} deaths={Deaths} fightSeconds={FightSeconds:0} damageTaken={DamageTaken:0} presses={Presses} parries={Parries} dodges={Dodges} "
        + $"skips={Skips} skipsInFight={SkipsInFight} teleports={Teleports} unsticks={Unsticks} cards={Cards} restarts={Campaign.Instance?.Restarts ?? 0} firstDeath={StoryFlags.Has(Campaign.FlagFirstDeath)} pyre={ReachedPyre} keeperDown={KeeperDown} keeperFought={KeeperFought} passed={Passed} bossesGivenUp={BossesGivenUp} bossTells={BossTells} bossParries={BossParries} bossDodges={BossDodges} timedOut={TimedOut} runSeconds={RunSeconds:0} "
        + $"bosses by hand: {string.Join(", ", BossKills)} until={UntilFlag} duel={DuelSaved} safe={DuelSaveSafe} replayed={DuelReplayed} "
        + $"kills by kind: {string.Join(", ", KillsByKind.Select(k => k.Value + " " + k.Key))}";

    void Finish(SceneTree tree, string why)
    {
        Done = true; ReleaseAll();
        if (Walks) SliceReport();
        else foreach (var l in Clock.Lines) Note(l);
        Note($"garbage: {GcPacer.Waits} waits, mean {GcPacer.WaitMs / System.Math.Max(1, GcPacer.Waits):0.00} ms, worst {GcPacer.WorstWaitMs:0.0} ms"); Note($"done ({why}): {Summary}");
        if (ReportPath.Length > 0)
        {
            var report = new Godot.Collections.Dictionary
            {
                ["fights"] = Fights, ["kills"] = Kills, ["deaths"] = Deaths, ["fight_seconds"] = FightSeconds, ["damage_taken"] = DamageTaken,
                ["presses"] = Presses, ["parries"] = Parries, ["dodges"] = Dodges, ["skips"] = Skips, ["skips_in_fight"] = SkipsInFight,
                ["teleports"] = Teleports, ["unsticks"] = Unsticks, ["cards"] = Cards, ["reached_pyre"] = ReachedPyre, ["keeper_down"] = KeeperDown, ["restarts"] = Campaign.Instance?.Restarts ?? 0, ["first_death"] = StoryFlags.Has(Campaign.FlagFirstDeath), ["keeper_fought"] = KeeperFought, ["passed"] = Passed, ["bosses_given_up"] = BossesGivenUp, ["boss_tells"] = BossTells, ["boss_parries"] = BossParries, ["boss_dodges"] = BossDodges, ["timed_out"] = TimedOut,
                ["chapters"] = new Godot.Collections.Array(Clock.Lines.Select(l => (Variant)l).ToArray()), ["run_seconds"] = RunSeconds, ["until"] = UntilFlag, ["story_done"] = StoryDone, ["walls"] = new Godot.Collections.Array(Walls.Select(l => (Variant)l).ToArray()), ["falls"] = new Godot.Collections.Array(Falls.Select(l => (Variant)l).ToArray()), ["ending"] = Campaign.Instance?.Ending ?? "", ["duel_saved"] = DuelSaved, ["duel_save_safe"] = DuelSaveSafe, ["duel_replayed"] = DuelReplayed, ["boss_kills"] = new Godot.Collections.Array(BossKills.Select(l => (Variant)l).ToArray()), ["log"] = new Godot.Collections.Array(Lines.Select(l => (Variant)l).ToArray()),
            };
            using var f = Godot.FileAccess.Open(ReportPath, Godot.FileAccess.ModeFlags.Write);
            f?.StoreString(EngineCalls.Json(report, "  "));
            tree.Quit(Passed ? 0 : 1);
        }
    }
}
