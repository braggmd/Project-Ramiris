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

    static bool JobDone(string id) => StoryFlags.Has($"breakin.{id}.done");
    /// <summary>The jobs still to do, the small ones first.</summary>
    public static IEnumerable<BreakIn> OpenJobs => BreakIn.All.Where(d => d.Job && !JobDone(d.Id)).Select(d => BreakIn.Of(d.Id)).Where(b => b != null);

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
        if (CurrentJob is { } b)
        {
            if (!IsInstanceValid(b)) { CurrentJob = null; CurrentBreakIn = null; return; }
            if (_died) { JobRetry(_gen, b); return; }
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
            if (_jobHinted.Add(next.D.Id)) Say(next.D.Hint);
        }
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
        Deeds.Note("breakin_" + id, b.D.District, b.Seen ? Deeds.Know.Known : Deeds.Know.Secret);
        Purse.Earn(b.D.Pay, "job " + id);
        JobsPlayed++;
        GD.Print($"[break-in] {id} way={b.WayIn} seen={b.Seen} down={b.Down}/{b.Foes.Count} bell={(b.RopeCut ? "cut" : b.RungBy)} beast={b.BeastLoose}");
        Say(StoryDraft.JobWon(id).Replace("{n}", b.D.Pay.ToString()));
        b.End(all: false);
        CurrentJob = null; CurrentBreakIn = null;
        if (Ui != null) Ui.Prompt = "";
    }

    /// <summary>A quest check the player meets by doing a job: the quest run waits for it instead of setting it.</summary>
    bool JobCheck(string check) => check.Contains("breakin.tally_house.done") && WorldHere() && BreakIn.Of("tally_house") != null;

    /// <summary>The story waits here while the player robs the Counting house in their own way: marks on every open job.</summary>
    async Task WaitForJobs(int g)
    {
        int marked = -1;
        while (Alive(g) && !JobDone("tally_house"))
        {
            if (_skip) { _skip = false; LeaveJob(); break; }   // (then the caller sets the check, and says so)
            var open = OpenJobs.ToList();
            if (open.Count != marked)
            {
                marked = open.Count; ClearMarkers();
                foreach (var b in open) Marker(b.W(b.D.Front), new Color(b.D.Leave ? "#E07A5F" : "#F2C94C"), b.D.Name);
            }
            Objective = CurrentJob is { } j && IsInstanceValid(j) ? j.D.GoalText : StoryDraft.JobsLeft(open.Count);
            await Frame();
        }
        ClearMarkers();
    }
}
