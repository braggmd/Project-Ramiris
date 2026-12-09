using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>Story lane 12/09 [DRAFT - Claude]: the Warrenrow lanes (sl_lanes), the teen jobs of the other three households
/// (sc_1_05). Only the player's own household's pieces act.
///   Pell: the sealed ledger goes through the archive stacks (shelf rows). Running (above LanesHushSpeed) within
///     LanesHushReach of the archivist walks the player back to the stacks' door. The tax clerk pays at the far end.
///   Rook: the lockbox behind the Dustveil post. The cart bell rings every "bell" seconds and the Guard turns her back for
///     "turn" seconds; Use on the box then takes the parcel (quest.main_sc_1_05.parcel). Use while she watches sends the
///     player back to the lane's start. Rook pays at the lane's start.
///   Tovik: after his talk, the old man takes the player's arm and follows. The blue door is the wrong one; reaching the
///     green door with him close sets quest.main_sc_1_05.home, and his daughter pays.</summary>
public partial class SliceKit
{
    public Vector3 ArchivistAt { get; private set; }
    public Vector3 StacksDoor { get; private set; }
    public Vector3 LockboxAt { get; private set; }
    public Vector3 RookStart { get; private set; }
    public Vector3 BlueDoorAt { get; private set; }
    public Vector3 GreenDoorAt { get; private set; }
    public Node3D OldMan { get; private set; }
    public int Hushes { get; private set; }
    public int RookSeen { get; private set; }
    public bool GuardTurned => _bellT >= 0f && _bellT < _turnSeconds;
    public bool OldManFollowing { get; private set; }
    float _bellEvery = 10f, _turnSeconds = 3.5f, _bellClock, _bellT = -1f;
    bool _blueSaid;
    Node3D _postGuard;
    Vector3 _lastAt;

    void BuildLanes(BlockoutData.Room r, BlockoutData.Obj o, Vector3 at)
    {
        switch (o.Kind)
        {
            case "stacks":
            {
                StacksDoor = at;
                int rows = (int)o.Num("rows", 4f);
                for (int i = 0; i < rows; i++)
                {   // shelf rows across the lane, each with its gap on alternate sides
                    float x = i % 2 == 0 ? -1.2f : 1.2f;
                    Block($"Stack_{i}", at + Level.GlobalBasis * new Vector3(x, 0f, 2f + i * 4f), new Vector3(4.6f, 2.6f, 0.6f), Mat("#5A4632"));
                }
                break;
            }
            case "archivist":
                ArchivistAt = at;
                Block("Archivist", at, new Vector3(0.6f, 1.7f, 0.6f), Mat("#3A3A4A"), false);
                break;
            case "lockbox":
                LockboxAt = at;
                RookStart = Level.World(r, new Vector3(2f, 0f, 3f));
                _bellEvery = o.Num("bell", 10f); _turnSeconds = o.Num("turn", 3.5f);
                Block("Lockbox", at, new Vector3(0.8f, 0.6f, 0.6f), Mat("#4A3A28"));
                Block("DustveilPost", at + Level.GlobalBasis * new Vector3(-1.5f, 0f, 1.5f), new Vector3(2f, 3f, 2f), Mat("#7A6A5A"));
                _postGuard = Block("PostGuard", at + Level.GlobalBasis * new Vector3(0f, 0f, 3f), new Vector3(0.6f, 1.8f, 0.6f), Mat("#2E4A6B"), false);
                break;
            case "escort":
                OldMan = Block("OldMan", at, new Vector3(0.6f, 1.65f, 0.6f), Mat("#8A8070"), false);
                DressSpeaker((CsgBox3D)OldMan, "sl_shelter", "old_man");
                break;
            case "door_pair":
                BlueDoorAt = at + Level.GlobalBasis * new Vector3(-2.5f, 0f, 0f);
                GreenDoorAt = at + Level.GlobalBasis * new Vector3(2.5f, 0f, 0f);
                Block("BlueDoor", BlueDoorAt, new Vector3(1.4f, 2.4f, 0.3f), Mat("#3A5A9A"));
                Block("GreenDoor", GreenDoorAt, new Vector3(1.4f, 2.4f, 0.3f), Mat("#3A7A4A"));
                break;
        }
    }

    static string House => Campaign.HouseholdKey();

    /// <summary>Once a frame: the lanes. True when it moved the player (the frame is spent).</summary>
    bool TickLanes(float d)
    {
        var at = PlayerAt;
        float speed = d > 0f ? new Vector2(at.X - _lastAt.X, at.Z - _lastAt.Z).Length() / d : 0f;
        _lastAt = at;
        // Pell: the archivist hears running
        if (ArchivistAt != Vector3.Zero && House == "pell" && StoryFlags.Has("scene.a1_job_pell") && !StoryFlags.Has("scene.a1_job_pell_pay")
            && Near(ArchivistAt, LevelTuning.LanesHushReach) && speed > LevelTuning.LanesHushSpeed && speed < 50f)
        {
            Hushes++;
            Say(StoryDraft.Get("slice.stacks_hush").Body);
            Put(StacksDoor);
            _lastAt = StacksDoor;
            return true;
        }
        // Rook: the cart bell and the Guard's back
        if (LockboxAt != Vector3.Zero && House == "rook" && StoryFlags.Has("scene.a1_job_rook") && !StoryFlags.Has("quest.main_sc_1_05.parcel") && !StoryFlags.Has("quest.main_sc_1_05.job_paid"))
        {
            _bellClock += d;
            if (_bellClock >= _bellEvery) { _bellClock = 0f; _bellT = 0f; if (Near(LockboxAt, 15f)) Say(StoryDraft.Get("slice.rook_bell").Body); }
            if (_bellT >= 0f) { _bellT += d; if (_bellT >= _turnSeconds) _bellT = -1f; }
            if (_postGuard != null) _postGuard.Rotation = new Vector3(0f, GuardTurned ? Mathf.Pi : 0f, 0f);
            if (UsePressed && Near(LockboxAt, 1.8f))
            {
                if (GuardTurned) { StoryFlags.Set("quest.main_sc_1_05.parcel"); Say(StoryDraft.Get("slice.rook_taken").Body); }
                else { RookSeen++; Say(StoryDraft.Get("slice.rook_seen").Body); Put(RookStart); _lastAt = RookStart; }
                return true;
            }
        }
        // Tovik: walk the old man home
        if (OldMan != null && House == "tovik" && StoryFlags.Has("scene.a1_job_tovik") && !StoryFlags.Has("quest.main_sc_1_05.home"))
        {
            if (!OldManFollowing && Near(OldMan.GlobalPosition, 2.5f)) { OldManFollowing = true; Say(StoryDraft.Get("slice.tovik_follow").Body); }
            if (OldManFollowing)
            {
                var to = at - OldMan.GlobalPosition; to.Y = 0f;
                if (to.Length() > 1.5f) OldMan.GlobalPosition += to.Normalized() * Mathf.Min(LevelTuning.OldManSpeed * d, to.Length() - 1.5f);
                bool close = OldMan.GlobalPosition.DistanceTo(at) < 4f;
                if (!_blueSaid && close && Near(BlueDoorAt, 2f)) { _blueSaid = true; Say(StoryDraft.Get("slice.tovik_blue").Body); }
                if (close && Near(GreenDoorAt, 2f)) { StoryFlags.Set("quest.main_sc_1_05.home"); OldManFollowing = false; }
            }
        }
        return false;
    }
}
