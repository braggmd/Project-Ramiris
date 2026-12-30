using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>
/// 12/13 saves lane (Oriid's 12/13 notes, DRAFT - Claude): how the campaign saves and comes back.
/// <list type="bullet">
/// <item>Never into a fight: when a fight starts the campaign keeps a snapshot of the moment before it
/// (<see cref="SafeSnapshot"/>). A save asked for mid-fight writes that snapshot; autosaves wait for the fight to end.</item>
/// <item>Zones: the first time the player walks into a level, district or room it becomes a respawn point and an autosave
/// (one of three rotating autosaves).</item>
/// <item>Exact reload: a save made in free play puts the player back on the spot they saved, once the quest it was made in
/// has built its place (<see cref="PendingPlace"/>).</item>
/// <item>Bosses: a safe save at the door when the boss first appears. After <see cref="Constants.RetreatAfterDefeats"/>
/// defeats the restart offers Retreat: back to the door, a little XP left in the statue, the fight waits until the player
/// walks back in. Winning gives the statue's XP back.</item>
/// </list>
/// </summary>
public partial class Campaign
{
    bool _fighting;
    /// <summary>A fight is running. Turning on takes the safe snapshot (the moment before the fight).</summary>
    public bool Fighting
    {
        get => _fighting;
        private set
        {
            if (value && !_fighting) TakeSafeSnapshot();
            _fighting = value;
        }
    }

    /// <summary>The campaign as it stood just before the current (or last) fight began.</summary>
    public SaveData SafeSnapshot { get; private set; }
    public Image SafeThumb { get; private set; }
    public int SafeSnapshots { get; private set; }

    void TakeSafeSnapshot()
    {
        if (_kid == null || !IsInstanceValid(_kid) || Chapter.Length == 0) return;
        SafeSnapshot = SaveSystem.BuildCampaign(Chapter, _kid, SaveSystem.Checkpoint, "safe", exact: true);
        SafeThumb = SaveSystem.GrabThumb();
        SafeSnapshots++;
    }

    // ------------------------------------------------------------------ zones
    /// <summary>The zone the player stands in: "level/room", the level's name, or "" in the plaza.</summary>
    public string Zone { get; private set; } = "";
    /// <summary>The zone as the slot line shows it.</summary>
    public string ZoneName { get; private set; } = "";
    public int ZoneSaves { get; private set; }
    public const string ZoneKey = "zone.seen.";
    float _zoneScan, _zoneWait = -1f;

    string ZoneNow(out string name)
    {
        name = "";
        foreach (var lvl in new[] { Level, SliceLevel, FestivalLevel })
        {
            if (lvl == null || !IsInstanceValid(lvl) || !lvl.IsInsideTree()) continue;
            string room = lvl.RoomAt(lvl.ToLocal(_kid.GlobalPosition));
            string id = lvl.Data.Name + (room.Length > 0 ? "/" + room : "");
            var r = room.Length > 0 ? lvl.Data.RoomById(room) : null;
            name = r != null && !string.IsNullOrEmpty(r.Name) ? r.Name : Remiris.Levels.WorldSaves.Pretty(room.Length > 0 ? room : lvl.Data.Name);
            return id;
        }
        return "";
    }

    void ZoneTick(float d)
    {
        if (_kid == null || !IsInstanceValid(_kid)) return;
        if (Chapter.Length > 0 && !GetTree().Paused) Remiris.Levels.WorldSaves.PlayTime += d;   // play time rides in campaign saves too
        _zoneScan -= d;
        if (_zoneScan <= 0f)
        {
            _zoneScan = 0.5f;
            var z = ZoneNow(out var name);
            if (z != Zone)
            {
                Zone = z; ZoneName = name;
                if (z.Length > 0 && WorldState.GetInt(ZoneKey + z) == 0) _zoneWait = Constants.ZoneSaveDelay;
            }
        }
        if (_zoneWait < 0f) return;
        _zoneWait -= d;
        if (_zoneWait > 0f || Fighting || Talking || _kid.CutsceneLock || Chapter.Length == 0) return;
        _zoneWait = -1f;
        if (Zone.Length == 0 || WorldState.GetInt(ZoneKey + Zone) != 0) return;
        WorldState.Set(ZoneKey + Zone, 1);   // a new zone: its respawn point, and an autosave
        _kid.SetReturnPoint(_kid.GlobalPosition + Vector3.Up * 0.05f, _kid.Rotation.Y);
        Remiris.Systems.SaveV2.BeforeWrite();
        if (SaveSystem.SaveCampaign(Chapter, _kid, SaveSystem.Checkpoint, kind: "zone", exact: true))
        { ZoneSaves++; Remiris.UI.Toasts.Show(Remiris.UI.Toasts.Kind.Saving); }
    }

    // ------------------------------------------------------------------ exact reload
    /// <summary>A loaded save's spot, put back once its quest has built its place. Null when there is none.</summary>
    public static (Vector3 At, float Yaw, string Chapter)? PendingPlace;
    public int PlacesRestored { get; private set; }

    /// <summary>Put the player back where the save was made, if it was made in this quest. A labyrinth quest starts its
    /// labyrinth over (the run builds it fresh), so the spot is dropped there; so is one in the oath's hall.</summary>
    void TryPlacePending(string quest)
    {
        if (PendingPlace is not { } pp) return;
        if (pp.Chapter != "quest:" + quest) { PendingPlace = null; return; }
        PendingPlace = null;
        if (quest.StartsWith("q_lab_") || quest == OathQuest && pp.At.Y > Center.Y + 40f || _kid == null || !IsInstanceValid(_kid) || pp.At.Y < -50f) return;
        _kid.RespawnAt(pp.At + Vector3.Up * 0.05f, pp.Yaw);
        _kid.SetReturnPoint(pp.At + Vector3.Up * 0.05f, pp.Yaw);
        PlacesRestored++;
    }

    // ------------------------------------------------------------------ set pieces after a talk
    /// <summary>A set piece that plays after its talk is due until it has been won. A save made between the talk and the
    /// fight (the boss door) would otherwise come back past the fight, since the talk's flag is already set.</summary>
    public const string DueKey = "setpiece.due.";
    async Task<bool> RunDueSetPieces(int g)
    {
        bool ran = false;
        foreach (var f in StoryFlags.All.Where(x => x.StartsWith(DueKey)).ToList())
        {
            string talk = f[DueKey.Length..];
            if (SetPieces.TryGetValue(talk, out var piece) && piece.After != null) { await piece.After(this, g); ran = true; }
            if (!Alive(g)) return ran;
            StoryFlags.Clear(f);
        }
        return ran;
    }

    // ------------------------------------------------------------------ boss door and retreat
    string _doorFor = "", _doorName = "";
    int _doorDefeats;
    Vector3 _doorBossAt;
    public int DoorSaves { get; private set; }
    public int Retreats { get; private set; }
    public const string StatueKey = "soul.statue.";
    /// <summary>Tests: the next retreat card takes Retreat (1) or Try again (0); -1 lets the card wait for the player.</summary>
    public static int DebugRetreatPick = -1;
    /// <summary>Tests: the wait at the door ends at once (as if the player walked back in).</summary>
    public static bool DebugWalkBack;

    /// <summary>A boss appears: the first time in this fight, write the safe save at the door.</summary>
    void BossDoor(string key, string name, Vector3 at)
    {
        if (_doorFor == key) return;
        _doorFor = key; _doorName = name; _doorDefeats = 0; _doorBossAt = at;
        if (Fighting || _kid == null || !IsInstanceValid(_kid) || Chapter.Length == 0) return;
        Remiris.Systems.SaveV2.BeforeWrite();
        if (SaveSystem.SaveCampaign(Chapter, _kid, SaveSystem.Checkpoint, kind: "door", exact: true)) DoorSaves++;
    }

    /// <summary>The boss fight was won: the door closes and the statue gives back what was left in it.</summary>
    void BossWon()
    {
        if (_doorFor.Length == 0) return;
        int xp = WorldState.GetInt(StatueKey + _doorFor);
        if (xp > 0)
        {
            Remiris.Skills.SoulProgress.Restore(Remiris.Skills.SoulProgress.Xp + xp);
            WorldState.Set(StatueKey + _doorFor, 0);
            Ui?.Subtitle(StoryDraft.Get("boss.statue_back").Body);
        }
        _doorFor = ""; _doorDefeats = 0;
    }

    /// <summary>After a defeat in a boss fight: once it has happened enough, offer Retreat. True when the player retreated
    /// (and has now walked back in, so the fight starts again).</summary>
    async Task<bool> MaybeRetreat(int g, Vector3 door)
    {
        if (_doorFor.Length == 0 || ++_doorDefeats < Constants.RetreatAfterDefeats) return false;
        var card = StoryDraft.Get("boss.retreat");
        Ui.Open(card.Title, card.Body.Replace("{name}", _doorName), new[] { "Try again", "Retreat" });
        Lock(true);
        while (Alive(g) && Ui.Choice < 0)
        {
            if (DebugRetreatPick >= 0) { Ui.Choice = DebugRetreatPick; DebugRetreatPick = -1; }
            else if (_skip) { _skip = false; Ui.Choice = 0; }
            await Frame();
        }
        int pick = Ui.Choice;
        Ui.Close();
        Lock(false);
        if (!Alive(g) || pick != 1) return false;
        // Retreat: a share of the XP toward the next level stays in the stone, the player stands at the door, the fight waits
        Retreats++; _doorDefeats = 0;
        float xp = Remiris.Skills.SoulProgress.Xp;
        int lvl = Remiris.Skills.SoulProgress.Level;
        float toward = Mathf.Max(0f, xp - Remiris.Systems.Vessel.XpFor(lvl));
        int left = Mathf.FloorToInt(toward * Constants.RetreatStatueShare);
        if (left > 0)
        {
            Remiris.Skills.SoulProgress.Restore(xp - left);
            WorldState.Set(StatueKey + _doorFor, WorldState.GetInt(StatueKey + _doorFor) + left);
        }
        ClearEnemies();
        _kid.RespawnAt(door + Vector3.Up * 0.05f, _kid.Rotation.Y);
        string back = StoryDraft.Get("boss.retreat_back").Body.Replace("{name}", _doorName);
        Objective = back;
        Fighting = false; HuntAll = false;
        float backAt = Mathf.Max(2f, Mathf.Min(Constants.RetreatBackRadius, Flat(_doorBossAt - door) - 3f));   // a step toward the boss
        while (Alive(g))
        {   // free to rest, save, change the kit; walking back toward the boss starts it again
            if (DebugWalkBack || _skip) { DebugWalkBack = false; _skip = false; break; }
            if (Flat(_doorBossAt - _kid.GlobalPosition) <= backAt) break;
            Objective = back;
            await Frame();
        }
        return Alive(g);
    }

    // ------------------------------------------------------------------ tests
    /// <summary>Tests: a fight starts or ends (the safe snapshot is taken on the way in).</summary>
    public void DebugFighting(bool on) => Fighting = on;
    /// <summary>Tests: a small boss fight right here (one Warden), so the door save, Retreat and the statue can be checked.</summary>
    public Task DebugBossFight(string key)
    {
        int g = _gen;
        var at = _kid.GlobalPosition + _kid.GlobalBasis * new Vector3(0f, 0f, -14f);
        return Fight(g, "Test boss", () => new[] { Boss("thrall_warden", at, "Test Warden", 1f, key) });
    }
}
