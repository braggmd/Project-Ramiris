using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>v9.0 slice: the Prologue's quest wiring on the Festival course, from the story thread's
/// vault Claude/story/Prologue_course_wiring_v1_OPTION.md (data Claude/scripts/cutscene_direction/prologue_course_v1.json).
///
/// 32 events named course.fest.&lt;beat&gt;.&lt;event&gt;, in route order. Each is raised once: it sets a flag of the same name and
/// one for its beat (course.fest.&lt;beat&gt;, which quest steps read), then raises CourseEvent(ev, talk, mode). A talk in "card"
/// or "stage" mode is a talk spot: with a campaign running the course only raises TalkSpot(id) and Campaign.Scene plays it;
/// with none the course plays it on its own card (TalkCard, through Dialogue.Session so the hooks still fire). Either way
/// Talked(id) is raised when Dialogue.Ended says it ended. "bark" lines are posted by the course (12/11: in the campaign too, on its subtitle line). A "stage" talk whose stage has a shot per node is spoken by the stage (FestivalStages StageTalk), not a card.
/// The Lockdown gate room stands at the top of the Citadel stair (spawn after_stair): pro_lockdown_gate plays there, and
/// when it ends Completed fires (the slice then loads slice_spaces at spawn shelter_cots).</summary>
public partial class FestivalCourse
{
    /// <summary>Every event in route order (the story thread's table).</summary>
    public static readonly string[] EventIds =
    {
        "course.fest.origin.enter", "course.fest.origin.door", "course.fest.origin.done",
        "course.fest.ring_entry.enter", "course.fest.lamp_tender.talk", "course.fest.stall_tag.enter",
        "course.fest.bell_game.talk", "course.fest.bell_game.hit", "course.fest.bell_game.miss3",
        "course.fest.dais.near", "course.fest.moon.look", "course.fest.crawl_gap.enter",
        "course.fest.cascade.start", "course.fest.cascade.control", "course.fest.cascade.crowd", "course.fest.cascade.east",
        "course.fest.hooded_alley.pull", "course.fest.dais_stone.near", "course.fest.lamp_row.enter", "course.fest.lamp_row.lit",
        "course.fest.bell_alley.enter", "course.fest.bell_alley.lured", "course.fest.grab_corner.grab", "course.fest.grab_corner.free",
        "course.fest.spare.enter", "course.fest.spare.wait", "course.fest.spare.lift", "course.fest.spare.take", "course.fest.spare.walk",
        "course.fest.spine_street.enter", "course.fest.citadel_stair.fight", "course.fest.citadel_stair.won", "course.fest.citadel_stair.lost", "course.fest.citadel_stair.bitten", "course.fest.lockdown_gate.enter",
    };

    public event Action<string, string, string> CourseEvent;   // event, talk, mode (card | stage | cutscene | bark | flag)
    public event Action<string> TalkSpot, Talked;
    public readonly List<string> Events = new();
    public readonly List<string> Barks = new();
    public readonly List<string> TalksStarted = new();
    /// <summary>True: the course plays its talks itself (no campaign running). Set in Build; tests may set it.</summary>
    public bool PlayTalks = true;
    public TalkCard Talk { get; private set; }
    StoryUi _ui;
    readonly Queue<string> _talkQueue = new();
    readonly HashSet<string> _talked = new();

    // event state
    float _originT, _bellMissT, _moonT, _litT, _waitT, _walkT = -1f, _controlT = -1f;
    int _bellMisses;
    bool _gateDone;

    /// <summary>Where each named spawn is (course file frame x, z, y) and the way it faces (degrees, 0 = north, 90 = east).</summary>
    public static readonly Dictionary<string, (Vector3 at, float faceDeg)> SpawnSpots = new()
    {
        ["fest_start_family"] = (new(60.7f, 0.1f, 10.2f), 190f),   // by the table, facing the door
        ["fest_start_orphan"] = (new(59.7f, 0.1f, 10.9f), 200f),   // by the fountain
        ["fest_start_escaped"] = (new(58.2f, 0.25f, 10.1f), 160f), // on the bedroll
        ["crawl_gap_mouth"] = (new(0f, 0.1f, 10.5f), 180f),        // after the Cascade, facing south
        ["after_stair"] = (new(232.5f, 2.2f, -75f), 90f),          // the Lockdown gate room, facing the gate
    };
    /// <summary>Course-local yaw for a compass heading (0 north, 90 east), as PlayerController.TeleportTo takes it.</summary>
    public static float Yaw(float faceDeg) { float r = Mathf.DegToRad(faceDeg); var d = F(Mathf.Sin(r), Mathf.Cos(r)); return Mathf.Atan2(-d.X, -d.Z); }
    public Vector3 SpawnPoint(string id) => SpawnSpots.TryGetValue(id, out var s) ? W(s.at.X, s.at.Z, s.at.Y) : Start;
    public float SpawnYaw(string id) => (SpawnSpots.TryGetValue(id, out var s) ? Yaw(s.faceDeg) : Mathf.Pi) + (IsInsideTree() ? GlobalRotation.Y : 0f);
    public Vector3 StartFor(string origin) => SpawnPoint("fest_start_" + (Array.IndexOf(Origins, origin) >= 0 ? origin : "family"));
    public float YawFor(string origin) => SpawnYaw("fest_start_" + (Array.IndexOf(Origins, origin) >= 0 ? origin : "family"));

    void BuildEvents(Node geo)
    {
        PlayTalks = !(Campaign.Instance != null && IsInstanceValid(Campaign.Instance));
        Talk = new TalkCard(TalkUi);
        Talk.AnchorFor = who => Pieces.TryGetValue(who.ToLowerInvariant().Replace(' ', '_'), out var n) && IsInstanceValid(n) && n.Visible ? n : null;
        Talk.Ended += OnCardEnded;
        // people the events need: the bell game's stall keeper, the Guard at the east spoke mouth, the Dais stone
        Person("bell_keeper", "bell_game", 6f, -13.6f, Npc);
        Person("east_guard", "cascade_run", 25f, 0f, Guard, 1.85f);
        Span(geo, "DaisStone", -9f, -7.8f, 10.6f, 11.8f, 0f, 0.9f, M("#9A8E78"));
        Piece("dais_stone", "talk_spot", F(-8.4f, 11.2f), "hooded_alley");
        BuildGateRoom(geo);
    }

    /// <summary>Once in the tree: the stage frames for the cutscene files and the named spawns on the level.</summary>
    void RegisterInTree()
    {
        RegisterStages();
        foreach (var kv in SpawnSpots) Level?.Spawns.TryAdd(kv.Key, (SpawnPoint(kv.Key), SpawnYaw(kv.Key)));
    }

    StoryUi TalkUi()
    {
        if (Campaign.Instance != null && IsInstanceValid(Campaign.Instance) && Campaign.Instance.Ui != null) return Campaign.Instance.Ui;
        if (_ui == null) { _ui = new StoryUi { Name = "FestivalUi" }; AddChild(_ui); }
        return _ui;
    }

    void BuildGateRoom(Node geo)
    {
        // the Lockdown gate room: a walled landing at the stair top (y 2.1), the gate shut on its east side
        Span(geo, "GateFloor", 230f, 243f, -81f, -69f, -0.5f, 2.1f, Stone);
        Span(geo, "GateWallN", 230f, 243f, -69.25f, -69f, 2.1f, 5.1f, Wall);
        Span(geo, "GateWallS", 230f, 243f, -81f, -80.75f, 2.1f, 5.1f, Wall);
        Span(geo, "LockdownGate", 242.75f, 243f, -80.75f, -69.25f, 2.1f, 6f, M("#3A3430"));
        Span(geo, "GateBrazier", 240f, 240.6f, -71.6f, -71f, 2.1f, 3.1f, Wood, false);
        geo.GetParent<Node3D>().AddChild(new OmniLight3D { Name = "GateLight", Position = F(240.3f, -71.3f, 3.4f), LightColor = new Color(Remiris.Art.LightPalette.Lamp), OmniRange = 9f });
        // The Gate Guard is a person in the stair cutscene (shots 8 to 10), not a level piece (12/03).
        Person("katrina", "lockdown_gate", 237f, -77.5f, M("#6A4A5A"), 1.7f, 2.1f);
        Piece("lockdown_gate", "talk_spot", F(236f, -75f, 2.1f), "lockdown_gate");
    }

    /// <summary>Raise an event once (see the class summary). Returns false when it was raised before.</summary>
    public bool Raise(string ev, string talk = "", string mode = "flag", string node = "")
    {
        if (Events.Contains(ev)) return false;
        Events.Add(ev);
        StoryFlags.Set(ev);
        StoryFlags.Set(ev[..ev.LastIndexOf('.')]);
        CourseEvent?.Invoke(ev, talk, mode);
        if (talk == "") return true;
        if (mode == "bark") Bark(talk, node);
        else if (mode == "stage" && AutoStages && Stages.Values.Any(st => st.Talk == talk)) StageTalk(talk);
        else if (mode is "card" or "stage") PlayTalk(talk);
        return true;
    }

    /// <summary>A talk spot: the campaign plays it when one runs, else the course's card (queued behind one already up).</summary>
    public void PlayTalk(string id)
    {
        TalksStarted.Add(id);
        if (!PlayTalks)
        {
            if (!_talked.Contains(id)) _spotOpen.Add(id);   // the campaign plays it; open until TalkEnded
            TalkSpot?.Invoke(id);
            if (Dialogue.Load(id, new List<string>()) == null) TalkEnded(id);   // no talk file yet: never wait on it
            return;
        }
        if (Talk.Running) { _talkQueue.Enqueue(id); return; }
        Talk.Start(id);
    }

    /// <summary>A positional line: the node's line (or the file's first), posted, never a card.</summary>
    public void Bark(string id, string node = "")
    {
        Barks.Add(node == "" ? id : id + "#" + node);
        var data = Dialogue.Load(id, new List<string>());
        if (data == null || !data.Nodes.TryGetValue(node != "" ? node : data.Start, out var n)) return;
        string line = (n.Who is "" or "Narration" ? "" : n.Who + ": ") + Dialogue.Session.FillDefaults(n.Line);
        LastBarkLine = line;
        // festival scenes lane 12/11: in the campaign (New Game) these lines were never shown; they go on its subtitle line
        if (PlayTalks) P?.Post(line);
        else TalkUi()?.Subtitle(line);
    }

    void OnCardEnded(string id)
    {
        TalkEnded(id);
        if (_talkQueue.Count > 0) Talk.Start(_talkQueue.Dequeue());
    }

    void OnDialogueEnded(string id) => TalkEnded(id);

    /// <summary>A talk ended (the course's card, the campaign's scene, or a missing file). Raised once per id.</summary>
    public void TalkEnded(string id)
    {
        _spotOpen.Remove(id);
        if (!_talked.Add(id)) return;
        if (id == "pro_ring_friend" && FriendWaits) { FriendWaits = false; _friendT = 0f; }   // the talk is over: now he runs
        Talked?.Invoke(id);
        if (id == "pro_ring_lamp" && StoryFlags.Has("fest.lit_wick")) LightWick();
        if (id == "pro_lockdown_gate") FinishRun();
        // pad play 12/16: a lost stair fight ends the Prologue in its own scene (the child wakes in the Citadel next morning,
        // Oriid 12/16), so there is no gate room to climb to: the night is over
        if (id == "pro_stair" && StoryFlags.Has(StairLostFlag)) FinishRun();
    }

    void LightWick()
    {
        if (WickLit) return;
        WickLit = true; _wickLight.Visible = true; StoryFlags.Set("fest.lit_wick");
        if (PlayTalks) P?.Post("The wick catches. Your first flame.");
    }

    void FinishRun()
    {
        if (Done) return;
        Done = true; StoryFlags.Set("fest.escape.done"); Completed?.Invoke();
    }

    bool Has(string ev) => Events.Contains(ev);
    bool Reached(string beat) => Beats.FirstOrDefault(b => b.Data.Id == beat) is { Reached: true };
    bool Near(Vector2 f, float x, float z, float r) => f.DistanceTo(new Vector2(x, z)) <= r;

    /// <summary>The events that are not beats: called from Step each frame (feet in the file frame).</summary>
    /// <summary>The child took the fallen Guard's short blade at the stair foot.</summary>
    public bool BladeTaken { get; private set; }

    void StepEvents(Vector3 feet, Vector2 f, float d, bool usePressed)
    {
        Talk?.Tick();
        StepStairFight(d);
        bool attacked = Reached(AttackBeat);
        // the fallen Guard's short blade at the stair foot: Use takes it into the pack (the same blade GuardCorpse gives on the plaza)
        if (usePressed && !BladeTaken && Pieces.TryGetValue("corpse_blade", out var cb) && IsInstanceValid(cb) && cb.Visible
            && feet.DistanceTo(cb.GlobalPosition) <= FestivalTuningLevels.UseReach)
        {
            BladeTaken = true; cb.Visible = false;
            P?.Inventory?.TryAdd(Remiris.Items.ItemDatabase.Create(Remiris.Items.ItemDatabase.GuardBlade));
            StoryFlags.Set("fest.took_guard_blade");
            if (PlayTalks) P?.Post("You take the fallen Guard's short blade.");
        }
        // the origin room
        _originT += d;
        if (Origin != "family" && _originT >= 3f) Raise("course.fest.origin.enter", "pro_origin_" + Origin, "card");
        if (Origin == "family" && usePressed && Pieces.TryGetValue("family_door", out var door) && feet.DistanceTo(door.GlobalPosition) <= FestivalTuningLevels.UseReach + 0.5f)
        { Raise("course.fest.origin.enter"); Raise("course.fest.origin.door", "pro_origin_family", "card"); }
        if (!Has("course.fest.origin.done") && f.Y < 5.6f && Mathf.Abs(f.X - 60f) < 10f) { Raise("course.fest.origin.enter"); Raise("course.fest.origin.done"); }
        // the calm Ring
        if (usePressed && Pieces.TryGetValue("lamp_tender", out var tender) && feet.DistanceTo(tender.GlobalPosition) <= FestivalTuningLevels.UseReach + 1f)
            Raise("course.fest.lamp_tender.talk", "pro_ring_lamp", "card");
        if (usePressed && Pieces.TryGetValue("bell_keeper", out var keeper) && feet.DistanceTo(keeper.GlobalPosition) <= FestivalTuningLevels.UseReach + 1f)
            Raise("course.fest.bell_game.talk", "pro_bell_game", "card");
        if (!attacked && Near(f, 6.8f, 14.5f, 8f)) Raise("course.fest.dais.near", "pro_ring_guard", "bark");
        if (!attacked && Near(f, 2f, -22f, 15f) && LookPitchDeg() > 35f) { _moonT += d; if (_moonT >= 2f) Raise("course.fest.moon.look", "pro_ring_stall", "bark"); } else _moonT = 0f;
        // after the Cascade: the hand-off barks, then the pull east
        if (_controlT >= 0f)
        {
            _controlT += d;
            if (_controlT >= 2f) Raise("course.fest.cascade.crowd", "pro_run_crowd", "bark");
            if (_controlT >= 4f) Raise("course.fest.cascade.east", "pro_run_east", "bark");
        }
        if (Has("course.fest.cascade.control") && Pieces.TryGetValue("dais_stone", out var stone) && feet.DistanceTo(stone.GlobalPosition) <= 4f)
            Raise("course.fest.dais_stone.near", "kf_fane_knife", "bark");
        // the escape
        if (Reached("lamp_row") && f.X > 40f && f.X < 92f && f.Y > 0f && LightAt(feet) >= 1f && Foes.Any(e => IsInstanceValid(e) && e.GlobalPosition.DistanceTo(feet) <= 15f))
        { _litT += d; if (_litT >= 3f) Raise("course.fest.lamp_row.lit", "pro_lamp_row_lit", "bark"); }
        else _litT = 0f;
        if (attacked && Near(f, 95f, -5f, 6f)) Raise("course.fest.bell_alley.enter", "pro_bell_alley", "bark");
        if (Grabbed && !Has("course.fest.grab_corner.free") && !Near(f, 95f, -28f, 4f)) GrabFreed();
        // the spare: 12 m round the stall
        bool inSpare = attacked && Near(f, 120f, -30f, 12f);
        if (inSpare && Raise("course.fest.spare.enter", "pro_spare", "bark", "pinned")) { StageCue?.Invoke("spare", "assist"); LightWindows(); }
        if (inSpare && Spare == "" && Near(f, 120f, -30f, 6f) && LiftHeld <= 0f) { _waitT += d; if (_waitT >= 12f) Raise("course.fest.spare.wait", "pro_spare_wait", "bark"); }
        if (Has("course.fest.spare.enter") && !inSpare && !Has("course.fest.spare.assist_off")) { Events.Add("course.fest.spare.assist_off"); StageCue?.Invoke("spare", "assist_off"); }
        if (LiftHeld >= 1f && Spare == "") Bark1("pro_spare_lift");
        if (_walkT >= 0f)
        {   // walked past: the line plays only if the child looks back within 5 s
            _walkT += d;
            if (_walkT <= 5f && LookingWest()) { Bark("pro_spare", "left"); _walkT = -1f; }
            else if (_walkT > 5f) _walkT = -1f;
        }
        if (attacked && f.X >= 130f) Raise("course.fest.spine_street.enter", "pro_spine_call", "bark");
        // the Lockdown gate room at the stair top
        if (!_gateDone && f.X >= 231.5f && f.X <= 243f && Mathf.Abs(f.Y + 75f) < 6f && ToLocal(feet).Y > 1.5f)
        {
            _gateDone = true;
            Raise("course.fest.lockdown_gate.enter", "pro_lockdown_gate", "card");
            if (PlayTalks && !Talk.Running && !_talkQueue.Contains("pro_lockdown_gate")) TalkEnded("pro_lockdown_gate");   // no talk file yet
        }
    }

    readonly HashSet<string> _bark1 = new();
    void Bark1(string id) { if (_bark1.Add(id)) Bark(id); }

    /// <summary>The built grab calls this when the child breaks free (the course also calls it once the child is 4 m clear).</summary>
    public void GrabFreed() => Raise("course.fest.grab_corner.free", "pro_grab_free", "bark");

    /// <summary>A rock landed: near the plaza bell without ringing it counts a miss (the third raises the miss bark).</summary>
    void RockLanded(Vector3 at, bool rang)
    {
        if (rang || !Pieces.TryGetValue("plaza_bell", out var bell) || bell.GlobalPosition.DistanceTo(at) > 8f) return;
        if (++_bellMisses >= 3) Raise("course.fest.bell_game.miss3", "pro_bell_miss", "bark");
    }

    float LookPitchDeg()
    {
        var cam = GetViewport()?.GetCamera3D();
        if (cam == null || cam == StageCam) return 0f;
        return Mathf.RadToDeg(Mathf.Asin(Mathf.Clamp(-cam.GlobalBasis.Z.Y, -1f, 1f)));
    }

    bool LookingWest()
    {
        var cam = GetViewport()?.GetCamera3D();
        if (cam == null || cam == StageCam) return false;
        var fwd = ToLocal(cam.GlobalPosition - cam.GlobalBasis.Z) - ToLocal(cam.GlobalPosition);
        return fwd.X < -0.5f;
    }

    readonly List<Node3D> _windows = new();
    void LightWindows()
    {
        for (int i = 0; i < _windows.Count; i++)
            if (i != 1) { _windows[i].Visible = true; }   // two of the three light, a face in each
    }
    public int WindowsLit => _windows.Count(w => w.Visible);
}
