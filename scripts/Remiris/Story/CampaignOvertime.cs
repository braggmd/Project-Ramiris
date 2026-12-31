using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>12/31 [DRAFT - Claude]: Overtime (q_main_sc_4_07, enc_4_07), ridden on the outskirts road (Levels/OutskirtsRace.cs) between Rhen's two talks. Only
/// when every priest but Cassius is dead (World Frame III item 25); otherwise the quest is passed over. A farm about to go is a question from Rhen, never a
/// defeat (Oriid card 12/13). Any farm let go loses Overtime, and a district pays (Oriid card 12/02). Kept: ws overtime (won or lost), overtime.rite.1-3
/// (saved or lost), overtime_lost, overtime_district; flag overtime.walk (which of Rhen's words are said).</summary>
public partial class Campaign
{
    public const string OvertimeQuest = "q_main_sc_4_07", OvertimeTalk = "a4_overtime", OvertimeFight = "enc_4_07", OvertimeAsk = "a4_overtime_farm";
    public OutskirtsRace Outskirts { get; private set; }
    public static bool OvertimeDue() => PriestsDown() >= PriestCount;
    Vector3 _otHome; float _otYaw;

    /// <summary>The road is there while Rhen speaks: the horse, the bike and the first dark windows.</summary>
    async Task OvertimeOpens(int g)
    {
        _otHome = _kid.GlobalPosition; _otYaw = _kid.Rotation.Y; StoryFlags.Set("overtime.walk"); await RaiseOutskirts(g);
    }
    async Task RaiseOutskirts(int g)
    {
        CloseOutskirts(); ClearEnemies(); await CoverForBuild(g, "outskirts"); if (!Alive(g)) return;
        FreeWaiter(); ClearMarkers();
        var r = Outskirts = OutskirtsRace.Raise(_root, Center + WorldHome.Lift + new Vector3(0f, 60f, -15800f), _kid);
        r.Tell = Say; r.Prompt = line => { if (Ui != null) Ui.Prompt = line; };
        r.SpawnFoe = (def, where, tag) => { var e = EnemyAI.Spawn(_root, def, where, 0f, null, tag); Enemies.Add(e); HookThrallHits(e, def); return e; };
        await Frame(); await Frame(); if (!Alive(g)) return;
        _kid.RespawnAt(r.W(OutskirtsRace.StartAt + Vector3.Up * 0.05f), 0f); _kid.SetReturnPoint(_otHome, _otYaw); Remiris.UI.LoadVeil.LiftWhenSettled("outskirts");
    }

    async Task OvertimeRide(int g)
    {
        if (Outskirts == null || !IsInstanceValid(Outskirts)) { _otHome = _kid.GlobalPosition; _otYaw = _kid.Rotation.Y; StoryFlags.Set("overtime.walk"); await RaiseOutskirts(g); }   // a save made during the ride comes back to it
        if (!Alive(g)) return;
        var r = Outskirts; int leg = 0; float ahead = 0f; bool again = false, onBike = false; System.Collections.Generic.Queue<(int farm, bool saved)> news = new(); r.Resolved = (farm, saved) => news.Enqueue((farm, saved));
        await Scene(g, "gf_cas_ot_start", "Cassius Thorne"); if (!Alive(g)) return;
        r.Begin(0);
        while (Alive(g))
        {
            if (again) { _kid.RespawnAt(r.Bike.GlobalPosition + new Vector3(1.2f, 0.05f, 0f), _kid.Rotation.Y); r.Again(); if (onBike) r.Bike.Mount(_kid); again = false; }   // 12/31: out of the stone first; without it the ride never went on after a defeat
            _kid.Health.Heal(_kid.Health.MaxHealth); StoryAwareness.NewFight(_kid); Fighting = true; _died = false; HuntAll = false;
            while (Alive(g) && !_died && IsInstanceValid(r) && (r.Live || r.Lapsed))
            {
                if (_skip) { _skip = false; r.DebugBreak(); }
                Objective = string.Format(StoryDraft.OtGoal[Mathf.Min(r.Leg, 2)], r.WindowsLit); leg = r.Leg;
                while (news.Count > 0 && Alive(g)) { var (farm, saved) = news.Dequeue(); await FarmSettled(g, r, farm, saved); }
                if (r.Lapsed && Alive(g))
                {
                    StoryFlags.Clear("overtime.again"); StoryFlags.Clear("ch5.overtime.ahead"); StoryFlags.Clear("scene." + OvertimeAsk); bool mounted = r.Bike.Ridden; await Scene(g, OvertimeAsk, "Rhen Windmane"); if (!Alive(g) || !IsInstanceValid(r)) return;
                    if (StoryFlags.Has("overtime.again")) { StoryFlags.Clear("overtime.again"); if (StoryFlags.Has("ch5.overtime.ahead")) ahead = Constants.OtAhead; r.Ahead(ahead); r.Again(); if (mounted && !r.Bike.Ridden) r.Bike.Mount(_kid); OvertimeAgains++; } else r.LetGo();
                }
                await Frame();
            }
            while (news.Count > 0 && Alive(g)) { var (farm, saved) = news.Dequeue(); await FarmSettled(g, r, farm, saved); }
            Fighting = false; if (!Alive(g) || !IsInstanceValid(r)) return;
            GD.Print($"[overtime] done={r.Done} leg={leg} saved={r.Saved} rammed={r.Ridden} agains={OvertimeAgains} springs={r.Springs} caught={r.Caught} dodged={r.Dodged} shed={r.Shed} outrun={r.Outrun} snags={r.Snags}/{r.Spun} bumps={r.Bike.Bumps} hp={_kid.Health.Current:0} t={r.Seconds:0}s");
            if (r.Done) break;
            onBike = true; await StoneWait(g); if (!Alive(g)) return; DefeatRules.NewFight(); Restarts++; _died = false; again = true;   // the same stretch, from its beginning
        }
        if (!Alive(g)) return;
        r.Bike.Dismount(); await Scene(g, "gf_cas_ot_end", "Cassius Thorne"); if (!Alive(g)) return;
        bool won = r.Saved == r.Farms.Count; WorldState.Set("overtime", won ? "won" : "lost"); if (!won) { WorldState.Set("overtime_lost", 1); WorldState.Set("overtime_district", Remiris.Systems.DistrictPrice.OvertimeEndDistrict); }
        if (Encounters.Get(OvertimeFight) != null && !Encounters.Over(OvertimeFight)) Encounters.Report(OvertimeFight, "won");
        await Scene(g, won ? "a4_overtime_won" : "a4_overtime_lost", "Rhen Windmane"); if (!Alive(g)) return;
        ClearEnemies(); await CoverForBuild(g, "outskirts"); if (Alive(g)) { _kid.RespawnAt(_otHome + Vector3.Up * 0.05f, _otYaw); _kid.SetReturnPoint(_otHome + Vector3.Up * 0.05f, _otYaw); }
        CloseOutskirts(); Remiris.UI.LoadVeil.LiftWhenSettled("outskirts"); await Frame();
    }
    /// <summary>Times a stretch was ridden again because a farm was about to go (tests, the bot).</summary>
    public int OvertimeAgains { get; private set; }

    /// <summary>The first farm either way has its scene; after that a line is enough, and the road goes on.</summary>
    async Task FarmSettled(int g, OutskirtsRace r, int farm, bool saved)
    {
        Say(saved ? StoryDraft.OtSaved[farm] : StoryDraft.OtLost[farm]);
        CombatBarks.ResetSpeakerGap(null); if (r.Cassius != null && IsInstanceValid(r.Cassius)) CombatBarks.Boss("archon_cassius", saved ? "ot_saved" : "ot_lost", r.Cassius);
        await Task.CompletedTask;
    }
    void CloseOutskirts() { if (Outskirts != null && IsInstanceValid(Outskirts)) { Outskirts.Bike?.Dismount(false); Outskirts.QueueFree(); } Outskirts = null; }
}
