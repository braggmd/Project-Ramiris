using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>Story lane 12/09 [DRAFT - Claude]: the slice rooms' Act 1 gaps (vault Claude/plan/Vertical_slice_Festival_to_Pyre_v1_OPTION.md).
///   The Lamplighters' roofs (sl_roofs, Brin's teen job sc_1_05): a packed street with the King's Guard in the crowd's one
///     gap (shoving past plays a1_job_warned and reports disorder: law level 1 only warns), and the runner child's roof way
///     (a ladder, roofs with gaps, a drop by the gate post, where a1_job_brin_pay plays).
///   The road west (after sc_1_06): the Ring line platform's car rides to the west gate once labyrinth.pyre.known is set;
///     the gate sergeant, the Crowns road at dusk with its optional fog cart meeting, then the Observatory.
///   The Awakening plays cs_1_awakening before its talk, and the oven door plays cs_1_pyre_gate before Pyre, when a real
///     player is here (tests that drive the kit by Feet skip the cutscenes).
///   The shrine's talk rests the player: Rested is raised (the campaign autosaves).</summary>
public partial class SliceKit
{
    /// <summary>Rooms of the slice that are open sky (no ceiling).</summary>
    public static readonly HashSet<string> OpenSky = new() { "sl_roofs", "sl_lanes", "sl_west_rail", "sl_west_gate", "sl_crowns_road" };
    /// <summary>Tests can turn the story cutscenes off.</summary>
    public static bool Cutscenes = true;
    public bool CutsceneBusy { get; private set; }
    public Vector3 RailCarAt { get; private set; }
    public int Rides { get; private set; }
    public int RoofsBuilt { get; private set; }
    public int CrowdBuilt { get; private set; }
    public int Warnings { get; private set; }
    public event Action Rested, Rode;
    string _railTo = "", _railNeed = "";
    float _rideT = -1f;

    void BuildAct1(BlockoutData.Room r, BlockoutData.Obj o, Vector3 at)
    {
        if (o.Kind is "stacks" or "archivist" or "lockbox" or "escort" or "door_pair") { BuildLanes(r, o, at); return; }
        switch (o.Kind)
        {
            case "crowd_wall":
            {   // people shoulder to shoulder across the street, one gap where the Guard stands
                var size = o.Size ?? new Vector3(6f, 2f, 1.2f);
                float gap = o.Num("gap", 1.2f);
                for (float x = -size.X * 0.5f + 0.3f; x <= size.X * 0.5f + 0.31f; x += 0.7f)
                {
                    if (Mathf.Abs(x) < gap * 0.5f + 0.3f) continue;
                    var b = Block($"Crowd_{o.Id}_{CrowdBuilt}", at + Level.GlobalBasis * new Vector3(x, 0f, 0f), new Vector3(0.6f, 1.8f, 0.6f), Mat("#7A6A5A"));
                    DressSpeaker(b, "sl_muster", $"{o.Id}_{CrowdBuilt}");
                    CrowdBuilt++;
                }
                // the street's side wall: the crowd fills from the wall to the divider
                Block($"Divider_{o.Id}", Level.World(r, new Vector3(0f, 0f, 9f)) + Level.GlobalBasis * new Vector3(0f, 0f, 12.5f), new Vector3(0.4f, 2.2f, 25f), Mat("#8A7A62"));
                break;
            }
            case "roof_run":
            {   // the Lamplighters' ladder, then roofs and gaps toward the gate post
                int n = (int)o.Num("count", 6f);
                float rise = o.Num("rise", 3f), gap = o.Num("gap", 1.4f);
                int steps = Mathf.CeilToInt(rise / 0.25f);
                for (int i = 0; i < steps; i++)
                    Block($"Ladder_{o.Id}_{i}", at + Level.GlobalBasis * new Vector3(0f, 0f, i * 0.35f), new Vector3(2f, (i + 1) * 0.25f, 0.37f), Mat("#6A5A44"));
                float z = steps * 0.35f + 0.2f;
                float len = Mathf.Max(2.5f, (30f - z - gap * (n - 1)) / n);
                for (int i = 0; i < n; i++)
                {
                    float h = rise + (i % 2) * 0.4f;
                    Block($"Roof_{o.Id}_{i}", at + Level.GlobalBasis * new Vector3(0f, 0f, z + len * 0.5f), new Vector3(5.5f, h, len), Mat(i % 2 == 0 ? "#8A5A44" : "#7A4E3C"));
                    z += len + gap;
                    RoofsBuilt++;
                }
                break;
            }
            case "rail_car":
            {
                RailCarAt = at;
                _railTo = o.Str("to"); _railNeed = o.Str("opensWhen");
                Block("RailTrack", at, new Vector3(1.6f, 0.1f, 28f), Mat("#3A3A40"), false);
                Block("RailCar", at, new Vector3(2.4f, 2.2f, 5f), Mat("#6B4A2E"));
                break;
            }
        }
    }

    /// <summary>Plays a story cutscene, then goes on. Without a real player (tests driving Feet) it goes on at once.</summary>
    async void CutsceneThen(string id, Action then)
    {
        if (Cutscenes && Feet == null && P != null && IsInstanceValid(P) && P.IsInsideTree() && Godot.FileAccess.FileExists($"res://data/cutscenes/{id}.json"))
        {
            CutsceneBusy = true;
            await Cutscene.Play(GetTree().CurrentScene ?? this, P, id);
            CutsceneBusy = false;
        }
        if (IsInstanceValid(this)) then();
    }

    /// <summary>Once a frame, before the oven door: the rail ride. True while the ride holds the frame.</summary>
    bool TickAct1(float d)
    {
        if (TickLanes(d)) return true;
        if (_rideT >= 0f)
        {
            _rideT += d;
            if (_rideT < Constants.RailRideSeconds) return true;
            _rideT = -1f;
            if (Level.SpawnAt("sl_gate_rail_stop", out var stop, out var yaw)) { if (Feet != null) Feet = stop; else if (P != null && IsInstanceValid(P)) P.TeleportTo(stop, yaw); }
            if (P != null && IsInstanceValid(P)) P.CutsceneLock = false;
            Rides++;
            Rode?.Invoke();
            return true;
        }
        if (UsePressed && RailCarAt != Vector3.Zero && Near(RailCarAt, 3.5f))
        {
            if (_railNeed.Length > 0 && !StoryFlags.Has(_railNeed)) { Say(StoryDraft.Get("slice.rail_wait").Body); return true; }
            Say(StoryDraft.Get("slice.rail_ride").Body);
            if (P != null && IsInstanceValid(P)) P.CutsceneLock = true;
            _rideT = 0f;
            return true;
        }
        return false;
    }

    /// <summary>Tests: finish a ride now.</summary>
    public void DebugRideNow() { if (_rideT >= 0f) _rideT = Constants.RailRideSeconds; }

    void Act1TalkEnded(string id)
    {
        switch (id)
        {
            case "a1_job_brin" or "a1_job_pell" or "a1_job_rook" or "a1_job_tovik":
                StoryFlags.Set("scene." + id);   // opens the guard and the gate post even outside a quest run
                Say(StoryDraft.Get("slice.roofs_note").Body);
                break;
            case "a1_job_warned":
                Warnings++;
                Remiris.Systems.LawDriver.Report("disorder", "civic_heart", Remiris.World.CityClock.Day, guardSaw: true);
                break;
            case "a1_job_shrine":
                Rested?.Invoke();
                break;
        }
    }

    /// <summary>The King's Guard in the crowd only stops the player during the job.</summary>
    void OpenAct1Spots()
    {
        foreach (var s in Spots.Where(s => s.Talk == "a1_job_warned")) s.Open = () => !StoryFlags.Has("scene.a1_job_brin_pay");
    }
}
