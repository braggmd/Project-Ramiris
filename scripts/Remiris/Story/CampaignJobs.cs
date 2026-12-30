using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Systems;

namespace Remiris.Story;

/// <summary>12/30 [DRAFT - Claude]: the jobs, buildings in the Ring and Warrenrow that hold something worth taking and that no
/// talk waits for (data/world/break_ins.json "job"). Any of them can be done at any time once the player is grown and down in the
/// city, in any order. The Counting house is the big one and each of the other three takes something away from it. The street
/// duels (Levels/StreetDuels.cs) are hung up here too. What a job left behind is kept as breakin.ID.done / .ghost / .loud and
/// ws breakin.ID.way / .down / .bell.</summary>
public partial class Campaign
{
    public BreakIn CurrentJob { get; private set; }
    public int JobsPlayed { get; private set; }
    bool _jobBack;
    readonly HashSet<string> _jobHinted = new();

    /// <summary>12/30, Chapter 3: what became of the buyer's book (talk ch3_market_book), and what it does to Dustveil. Pinned up, the
    /// stalkers' pay stops; with the Flame, two cloaks walk the district at night (street_dangers.json "goneWith"); sold back,
    /// it is money, a full squad again, and a street that knows.</summary>
    public static string MarketSettled()
    {
        if (StoryFlags.Has("ch3.book.settled")) return "";
        StoryFlags.Set("ch3.book.settled");
        if (StoryFlags.Has("ch3.book.pinned")) { Deeds.Note("roads_told", "dustveil", Deeds.Know.Known); return StoryDraft.BookPinned; }
        if (StoryFlags.Has("ch3.book.flame")) { Purse.Earn(Constants.BookFlamePay, "buyer's book"); return string.Format(StoryDraft.BookFlame, Constants.BookFlamePay); }
        if (StoryFlags.Has("ch3.book.sold")) { Purse.Earn(Constants.BookSoldPay, "buyer's book"); Deeds.Note("book_sold", "dustveil", Deeds.Know.Known); BreakIn.HireSquad("dust"); return string.Format(StoryDraft.BookSold, Constants.BookSoldPay); }
        return "";
    }

    static bool JobDone(string id) => StoryFlags.Has($"breakin.{id}.done");
    /// <summary>The jobs still to do, the small ones first.</summary>
    public static IEnumerable<BreakIn> OpenJobs => BreakIn.All.Where(d => d.Job && !JobDone(d.Id) && (d.After.Length == 0 || QuestCheck.Holds(d.After))).Select(d => BreakIn.Of(d.Id)).Where(b => b != null);

    BreakIn NearestJob() => OpenJobs.OrderBy(b => Flat(_kid.GlobalPosition - b.GlobalPosition)).FirstOrDefault();

    void RaiseDuels()
    {
        if (WorldHome.Kit is not { } k || StreetDuels.Instance is { } was && IsInstanceValid(was)) return;
        var s = StreetDuels.Attach(k, k.CityCentre, _kid, StreetFoe, () => Fighting || Talking || CurrentBreakIn is { Live: true } b && (b != CurrentJob || AtWork(b)));
        s.Tell = Say; s.DistrictAt = k.DistrictOf;
        s.Prompt = line => { if (Ui != null) Ui.Prompt = line; };
    }

    /// <summary>The player is in the place or has its people after them. A job that only stands awake up the street holds nothing up.</summary>
    static bool AtWork(BreakIn b) => IsInstanceValid(b) && (b.Inside || b.Foes.Any(BreakIn.Hunts));
    static bool DuelOn => StreetDuels.Instance is { } d && IsInstanceValid(d) && d.Sites.Any(s => s.Now is StreetDuels.Phase.Duel or StreetDuels.Phase.Brawl);

    void JobsTick()
    {
        if (_jobBack || _kid == null || !IsInstanceValid(_kid)) return;
        WadeGone();
        if (CurrentJob is { } b)
        {
            if (!IsInstanceValid(b)) { CurrentJob = null; CurrentBreakIn = null; return; }
            if (_died) { JobRetry(_gen, b); return; }
            if (b.D.Id == "cold_pens" && b.Reached) WadeOnTheHill(b);
            if (b.Finished) { JobWon(b); return; }
            if (Fighting || Talking || !WorldHere() || DuelOn && !AtWork(b) || Flat(_kid.GlobalPosition - b.GlobalPosition) > Constants.JobSleepReach) LeaveJob();
            else if (!b.Inside && !b.Foes.Any(BreakIn.Hunts) && NearestJob() is { } nearer && nearer != b) LeaveJob();   // two stand within a street of each other: the nearer one is awake
            return;
        }
        if (Fighting || Talking || DuelOn || _kid.ChildMode || CurrentBreakIn != null || _kid.Health.IsDead || !WorldHere()) return;
        if (NearestJob() is { } next && Flat(_kid.GlobalPosition - next.GlobalPosition) <= Constants.JobWakeReach)
        {
            next.SpawnFoe = (def, at, loop) =>
            {
                var e = EnemyAI.Spawn(_root, def, at, 0f, loop, next.D.Raiders ? "raider breakin" : "breakin");
                HookThrallHits(e, def);
                return e;
            };
            next.Prompt = line => { if (Ui != null) Ui.Prompt = line; };
            next.Tell = Say;
            _died = false;
            next.Begin(_kid);
            CurrentJob = CurrentBreakIn = next;
            string arrive = ((_jobHinted.Add(next.D.Id) ? next.D.Hint + " " : "") + next.ArriveLine()).Trim();
            if (arrive.Length > 0) Say(arrive);
        }
    }

    /// <summary>12/30: once they are cut loose, Wade stands on top of the hill (Katrina's talk: "I saw him there at the cold door"). He
    /// never speaks, and he raises no alarm.</summary>
    Node3D _hillWade; bool _wadeTold;
    public bool WadeSeen => _wadeTold;
    void WadeOnTheHill(BreakIn b)
    {
        if (_hillWade == null || !IsInstanceValid(_hillWade))
        {
            if (Stand("wade") is not { } w) return;
            _hillWade = w; _wadeTold = false;
            w.GlobalPosition = b.W(new Vector3(0f, b.D.Height + 0.02f, -9f));
        }
        var to = _kid.GlobalPosition - _hillWade.GlobalPosition; to.Y = 0f;
        if (to.LengthSquared() > 1f) _hillWade.LookAt(_hillWade.GlobalPosition + (_wadeTold ? -to : to), Vector3.Up);
        if (!b.Inside && !_wadeTold) { _wadeTold = true; Say(StoryDraft.ColdWade); }
    }
    void WadeGone()
    {
        if (_hillWade == null) return;
        if (IsInstanceValid(_hillWade))
        {
            if (CurrentJob is { } b && IsInstanceValid(b) && b.D.Id == "cold_pens" || Flat(_kid.GlobalPosition - _hillWade.GlobalPosition) < 45f) return;
            Speakers.Remove(_hillWade); _hillWade.QueueFree();
        }
        _hillWade = null;
    }

    /// <summary>Walked off, or the story wants the player: the place settles and starts fresh next time.</summary>
    void LeaveJob()
    {
        if (CurrentJob is { } b && IsInstanceValid(b)) b.End();
        CurrentJob = null; CurrentBreakIn = null;
        if (Ui != null) Ui.Prompt = "";
    }

    async void JobRetry(int g, BreakIn b)
    {
        _jobBack = true;
        try
        {
            await Retry(g, b.W(b.D.Front));
            if (Alive(g)) LeaveJob();
        }
        finally { _jobBack = false; }
    }

    void JobWon(BreakIn b)
    {
        string id = b.D.Id;
        WorldState.Set($"breakin.{id}.way", b.WayIn.Length > 0 ? b.WayIn : "none");
        WorldState.Set($"breakin.{id}.down", b.Down);
        WorldState.Set($"breakin.{id}.bell", b.RopeCut ? "cut" : b.RungBy.Length > 0 ? b.RungBy : "quiet");
        StoryFlags.Set($"breakin.{id}.done");
        StoryFlags.Set($"breakin.{id}." + (b.Seen ? "loud" : "ghost"));
        Deeds.Note("breakin_" + id, b.D.District, b.Seen || b.WatchHolds ? Deeds.Know.Known : Deeds.Know.Secret);
        if (b.D.Pay > 0) Purse.Earn(b.D.Pay, "job " + id);
        JobsPlayed++;
        GD.Print($"[break-in] {id} way={b.WayIn} seen={b.Seen} down={b.Down}/{b.Foes.Count} bell={(b.RopeCut ? "cut" : b.RungBy)} beast={b.BeastLoose}");
        foreach (var f in JobGives.GetValueOrDefault(id, System.Array.Empty<string>())) StoryFlags.Set(f);
        Say(StoryDraft.JobWon(id).Replace("{n}", b.D.Pay.ToString()));
        b.End(all: false);
        CurrentJob = null; CurrentBreakIn = null;
        if (Ui != null) Ui.Prompt = "";
    }

    /// <summary>A quest check the player meets by doing a job: the quest run waits for it instead of setting it.</summary>
    bool JobCheck(string check) => JobQuestOf(check) is { } q && WorldHere() && BreakIn.Of(q.Final) != null;

    /// <summary>A quest that waits on a house, the houses that bear on it, and what the player is told while it waits.</summary>
    public sealed record JobQuest(string Quest, string Final, string[] Houses, System.Func<int, string> Left);
    public static readonly JobQuest[] JobQuests =
    {
        new("q_tally_house", "tally_house", new[] { "weigh_house", "dye_yard", "pens", "tally_house" }, StoryDraft.JobsLeft),
        new("q_main_ch3_market", "buyers_rooms", new[] { "horn_loft", "toll_house", "buyers_rooms" }, StoryDraft.MarketLeft),
        new("q_main_sc_2_11", "cold_pens", new[] { "cold_pens" }, StoryDraft.ColdLeft),
    };
    static JobQuest JobQuestOf(string check) => JobQuests.FirstOrDefault(q => check.Contains($"breakin.{q.Final}.done"));
    /// <summary>What a robbed house leaves true, besides its own flags.</summary>
    static readonly Dictionary<string, string[]> JobGives = new() { ["horn_loft"] = new[] { "ch3.horns.found" }, ["toll_house"] = new[] { "ch3.roads.known", "labyrinth.volt.known" } };

    /// <summary>The story waits here while the player robs the house it is about in their own way: marks on every open house of this quest.</summary>
    async Task WaitForJobs(int g, JobQuest q)
    {
        int marked = -1;
        while (Alive(g) && !JobDone(q.Final))
        {
            if (_skip) { _skip = false; LeaveJob(); break; }   // (then the caller sets the check, and says so)
            var open = OpenJobs.Where(b => q.Houses.Contains(b.D.Id)).ToList();
            if (open.Count != marked)
            {
                marked = open.Count; ClearMarkers();
                foreach (var b in open) Marker(b.W(b.D.Front), new Color(b.D.Id == q.Final ? "#E07A5F" : "#F2C94C"), b.D.Name);
            }
            Objective = CurrentJob is { } j && IsInstanceValid(j) ? j.D.GoalText : q.Left(open.Count);
            await Frame();
        }
        ClearMarkers();
    }
}
