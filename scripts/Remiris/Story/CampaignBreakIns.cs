using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Levels;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Systems;

namespace Remiris.Story;

/// <summary>12/29, the two-hour slice [DRAFT - Claude]: story talks the player has to break in for (Levels/BreakIn.cs). The
/// talk plays where the thing is, once the player has got there by any way; how they did it is kept in the world state
/// (breakin.ID.way, breakin.ID.seen, breakin.ID.down) and in flags people read (breakin.ID.ghost: nobody saw;
/// breakin.ID.loud: seen). Without the open world the talks play as they did before.</summary>
public partial class Campaign
{
    /// <summary>Talk id to the place it happens in.</summary>
    public static readonly Dictionary<string, string> BreakInTalks = new() { ["ch1_writ"] = "guardhouse", ["vf_tithe_book"] = "soup_hall", ["ch2_job_inside"] = "vein_warehouse", ["ch2_tally"] = "vein_tally" };
    /// <summary>Talks that come to the player wherever the last one ended: a dream asks nobody to walk back to the Ring first.</summary>
    public static readonly HashSet<string> StayTalks = new() { "ch1_dream" };
    public BreakIn CurrentBreakIn { get; private set; }
    /// <summary>Where the story's mark on the ground stands now, if there is one (the slice bot walks to it).</summary>
    public Vector3? MarkAt => _markers.FirstOrDefault(IsInstanceValid)?.GlobalPosition;
    public int BreakInsPlayed { get; private set; }

    /// <summary>The buildings stand in the city from the start of the campaign.</summary>
    public static void RaiseBreakIns()
    {
        if (WorldHome.Kit is not { } k) return;
        foreach (var d in BreakIn.All)
        {
            if (BreakIn.Of(d.Id) != null) continue;
            MakeRoom(k, k.CityCentre + d.At, d.Radius);
            BreakIn.Build(k, d, k.CityCentre + Vector3.Up * Constants.BreakInFloorLift);
        }
    }

    /// <summary>City houses and street lamps standing on the footprint make way (as they do for the high streets).</summary>
    static void MakeRoom(RegionKit k, Vector3 at, float r)
    {
        foreach (var b in k.GetChildren().OfType<CsgBox3D>().Where(b => b.Name.ToString().StartsWith("CityHouse_") || b.Name.ToString().StartsWith("StreetHouse_")).ToList())
            if (Flat(b.GlobalPosition - at) < r + new Vector2(b.Size.X, b.Size.Z).Length() * 0.5f) { b.Name += "_Cleared"; b.QueueFree(); }
        foreach (var lamp in k.GetChildren().OfType<Node3D>().Where(n => n.Name.ToString().StartsWith("Streets_")).SelectMany(s => s.GetChildren().OfType<Node3D>()).Where(n => n.Name != "Paving").ToList())
            if (Flat(lamp.GlobalPosition - at) < r) lamp.QueueFree();
    }

    /// <summary>A break-in this talk still waits for (its place stands in the world, and it has not been done this run).</summary>
    /// <summary>With a Crown clerk's seal nobody breaks in: the steward holds the door (the talk still plays inside).</summary>
    public static bool WalksIn(string talk) => talk == "ch2_job_inside" && StoryFlags.Has("ch2.job.seal");
    BreakIn BreakInFor(string talk) => WalksIn(talk) ? null : BreakInTalks.TryGetValue(talk, out var id) && !StoryFlags.Has($"breakin.{id}.done") && WorldHere() ? BreakIn.Of(id) : null;

    /// <summary>The player has already got into this place: its talk waits inside, with nobody left on watch.</summary>
    async Task BackToBreakIn(int g, BreakIn b)
    {
        _atPlace = PlaceOf(Remiris.Systems.QuestCampaign.Current);
        if (Flat(_kid.GlobalPosition - b.GlobalPosition) <= b.D.Radius) return;
        FreeWaiter(); ClearMarkers();
        Marker(b.W(b.D.Front), new Color("#F2C94C"), b.D.Name);
        while (Alive(g) && IsInstanceValid(b) && (b.ToLocal(_kid.GlobalPosition) - b.D.Goal).Length() > b.D.GoalReach)
        {
            Objective = b.D.Go;
            if (_skip) { _skip = false; _kid.TeleportTo(b.W(b.D.Goal + new Vector3(0.6f, 0.1f, -0.6f)), _kid.Rotation.Y); break; }
            await Frame();
        }
        ClearMarkers();
    }

    async Task PlayBreakIn(int g, BreakIn b)
    {
        string id = b.D.Id;
        LeaveJob();   // 12/30: a house by the way settles while the story breaks in here
        FreeWaiter(); ClearMarkers();
        var front = b.W(b.D.Front);
        Marker(front, new Color("#F2C94C"), b.D.Name);
        CurrentBreakIn = b;
        b.SpawnFoe = (def, at, loop) =>
        {
            var e = EnemyAI.Spawn(_root, def, at, 0f, loop, "breakin");
            HookThrallHits(e, def);
            return e;
        };
        b.Prompt = line => { if (Ui != null) Ui.Prompt = line; };
        try
        {
            while (Alive(g) && IsInstanceValid(b))
            {
                // the walk there: the place fills as the player comes near, so its foes are not ticking across the city
                while (Alive(g) && !_skip && Flat(_kid.GlobalPosition - b.GlobalPosition) > Constants.BreakInWakeReach) { Objective = b.D.Go; await Frame(); }
                if (!Alive(g)) return;
                b.Begin(_kid);
                _died = false;
                if (!_skip) Say(b.D.Hint);
                bool away = false;
                while (Alive(g) && !_died && !b.Reached && !away)
                {
                    if (_skip) { _skip = false; _kid.TeleportTo(b.W(b.D.Goal + new Vector3(0.6f, 0.1f, -0.6f)), _kid.Rotation.Y); b.End(); break; }
                    if (b.Inside && _markers.Count > 0) ClearMarkers();
                    away = Flat(_kid.GlobalPosition - b.GlobalPosition) > Constants.BreakInSleepReach;   // walked off: it settles, and starts fresh next time
                    Objective = b.D.GoalText;
                    await Frame();
                }
                if (!Alive(g)) return;
                if (away) { b.End(); if (_markers.Count == 0) Marker(front, new Color("#F2C94C"), b.D.Name); continue; }
                if (!_died) break;
                await Retry(g, front);
            }
            if (!Alive(g)) return;
            string way = b.WayIn.Length > 0 ? b.WayIn : "skip";
            WorldState.Set($"breakin.{id}.way", way);
            WorldState.Set($"breakin.{id}.down", b.Down);
            StoryFlags.Set($"breakin.{id}.done");
            StoryFlags.Set($"breakin.{id}." + (b.Seen ? "loud" : "ghost"));
            BreakInsPlayed++;
            if (b.WayIn.Length > 0 || b.Seen) Deeds.Note("breakin_" + id, b.D.District, b.Seen ? Deeds.Know.Known : Deeds.Know.Secret);   // 12/30: the street hears of it, with a name or without
            GD.Print($"[break-in] {id} way={way} seen={b.Seen} down={b.Down}/{b.Foes.Count}");
            _atPlace = PlaceOf(Remiris.Systems.QuestCampaign.Current);
            if (id == "soup_hall" && Remiris.Systems.CityWorks.PlotsClear("tallow_lane") == 0) Say(StoryDraft.TallowLaneNear);
            if (IsInstanceValid(b) && b.Live) b.End(all: false);   // the calm ones have not noticed; whoever hunts the player still does
        }
        finally
        {
            ClearMarkers();
            CurrentBreakIn = null;
            if (Ui != null) Ui.Prompt = "";
        }
    }
}
