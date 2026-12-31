using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Systems;

namespace Remiris.Story;

/// <summary>12/31 [DRAFT - Claude]: the end of Chapter 5 happens in the moon prison (data/levels/moon_prison_blockout.json, built for the
/// levels and never joined to the story). The final gate leads into its halls: the cold door, the Cult's scaffold with its own foes,
/// the long ramp. Cassius waits on the door landing, and the window room's five places are the real acts (Levels/EndingSpots.cs)
/// with the Celestial's fight round them (Levels/CelestialStart.cs), where there were five glowing marks and one key.
/// No story changed: the rooms, the order and the acts are the ones written in the level's file and ending_places.json.
/// --no-moon goes back to the core and the marks.</summary>
public partial class Campaign
{
    public static bool MoonOn = !OS.GetCmdlineUserArgs().Contains("--no-moon");
    public const string GateQuest = "q_main_sc_5_04", CassiusQuest = "q_main_sc_5_02", GateTalk = "ch5_flame_holds";
    public const string FlagMoonWalked = "labyrinth.moon.walked", FlagMoonWindow = "labyrinth.moon.window";
    public const string MoonName = "The moon prison";
    const string LandingRoom = "moon_door_landing", WindowRoom = "moon_last_room";
    /// <summary>What the companions say on the way in, by the hall it is said in. What is left over is said on the landing.</summary>
    static readonly Dictionary<string, string[]> MoonTalks = new()
    {
        ["moon_gate"] = new[] { "a5c_wade_gate" },
        ["moon_hall1"] = new[] { "a5c_saiya_hall" },
        ["moon_hall2"] = new[] { "a5c_rhen_hall" },
        ["moon_hall3"] = new[] { "a5c_kaelin_hall", "a5c_lirael_hall" },
    };
    public static readonly Dictionary<string, string> CompanionNames = new() { ["saiya"] = "Saiya", ["rhen"] = "Rhen Windmane", ["kaelin"] = "Kaelin Windreed", ["lirael"] = "Lirael Mossvein" };

    /// <summary>The moon prison while the story is in it (null outside).</summary>
    public Blockout Moon { get; private set; }
    public EndingSpots MoonSpots => Moon != null && IsInstanceValid(Moon) ? (Moon.Kit as MoonKit)?.Endings : null;
    bool MoonUp => Moon != null && IsInstanceValid(Moon);
    /// <summary>Tests and bots: rooms of the prison the player has been in this run.</summary>
    public readonly HashSet<string> MoonRooms = new();
    public int MoonBuilds { get; private set; }

    Vector3 MoonAt(string room, Vector3 local) => Moon.World(Moon.Data.RoomById(room), local);

    /// <summary>Raise the prison (once) and stand the player at the entry of a room.</summary>
    async Task<bool> OpenMoon(int g, string room)
    {
        if (MoonUp) return true;
        CloseSliceRooms();
        await CoverForBuild(g, "moon prison");
        if (!Alive(g)) { Remiris.UI.LoadVeil.LiftWhenSettled("moon prison"); return false; }
        CloseTower(); ClearMarkers(); ClearEnemies(); FreeWaiter();
        Moon = Blockout.Build(_root, "moon_prison", Center + WorldHome.Lift + new Vector3(0f, 60f, 9800f), _kid);
        MoonBuilds++;
        MoonLook.Raise(Moon);
        Level = Moon;
        _labScene = "lab_moon"; Location = MoonName;
        Moon.RoomEntered += r => MoonRooms.Add(r);
        await Frame(); await Frame();
        if (!Alive(g) || !MoonUp) return false;
        if (Moon.Kit is MoonKit { Starter: { } st }) st.Asleep = true;   // the Celestial wakes with the first act at a place, after the window has been seen
        if (room != "moon_gate") (Moon.Kit as MoonKit)?.LeaveOpen();
        StandInMoon(room);
        var c = Companion.Instance;
        if (c != null && IsInstanceValid(c)) c.GlobalPosition = _kid.GlobalPosition + new Vector3(1.6f, 0f, -1.2f);
        else Companion.SpawnBeside(_root, _kid);
        Remiris.UI.LoadVeil.LiftWhenSettled("moon prison");
        return true;
    }

    void StandInMoon(string room)
    {
        var at = Moon.Entry(room); float yaw = Moon.GlobalRotation.Y + Mathf.Pi;   // facing into the room
        _kid.RespawnAt(at + Vector3.Up * 0.05f, yaw);
        _kid.SetReturnPoint(at + Vector3.Up * 0.05f, yaw);
        _kid.Velocity = Vector3.Zero;
    }

    /// <summary>Back out of the prison, to the plaza.</summary>
    async Task LeaveMoon(int g)
    {
        if (!MoonUp) return;
        foreach (var n in _windowBodies.Values) if (IsInstanceValid(n)) { Speakers.Remove(n); n.QueueFree(); }
        _windowBodies.Clear();
        await CoverForBuild(g, "leaving the moon");
        if (Alive(g)) GoHome();
        CloseMoon();
        var c = Companion.Instance;
        if (Alive(g) && c != null && IsInstanceValid(c)) c.GlobalPosition = _kid.GlobalPosition + new Vector3(1.6f, 0f, 1.2f);
        Remiris.UI.LoadVeil.LiftWhenSettled("leaving the moon");
    }

    void CloseMoon()
    {
        CloseTower();
        if (MoonUp) { if (Level == Moon) Level = null; Moon.QueueFree(); }
        Moon = null;
        if (_labScene == "lab_moon") { _labScene = ""; Location = "Lumen Ring"; }
    }

    /// <summary>The two quests that happen in the prison. True when it moved the story on; false lets the quest's own talks play.</summary>
    async Task<bool> MoonQuest(int g, string quest)
    {
        if (!MoonOn || quest is not (GateQuest or CassiusQuest)) return false;
        if (quest == GateQuest && !StoryFlags.Has("scene." + GateTalk)) return false;   // the Flame's goodbye is said in the city
        if (!StoryFlags.Has(FlagMoonWalked) && !StoryFlags.Has(FlagPriestDead + "cassius"))
        {
            if (!await TowerClimb(g, quest) || !await OpenMoon(g, "moon_gate")) return true;
            TryPlacePending(quest);
            await MoonWalk(g);
            return true;
        }
        await OpenMoon(g, LandingRoom);
        return false;
    }

    /// <summary>From the gate to the door landing, on the player's own feet.</summary>
    async Task MoonWalk(int g)
    {
        var said = new HashSet<string>();
        StoryFlags.Set("labyrinth.moon.entered");
        bool hall2 = false;
        if (Encounters.Get(ScaffoldFight) != null && Moon.FoesByRoom.TryGetValue("moon_hall2", out var plain))
        {   // the scaffold brings its own people: the level's plain ones for the second hall step aside
            foreach (var e in plain) if (IsInstanceValid(e)) e.QueueFree();
            plain.Clear();
        }
        while (Alive(g) && MoonUp)
        {
            string room = Moon.CurrentRoom;
            Objective = StoryDraft.Get(room switch { "moon_hall1" => "5.moon_wall", "moon_hall2" => "5.moon_scaffold", "moon_hall3" => "5.moon_ramp", _ => "5.moon_gate" }).Body;
            if (_skip)
            {   // a skip passes a hall: its foes are gone, its door stands open
                _skip = false;
                foreach (var l in Moon.FoesByRoom.Values) foreach (var e in l) if (IsInstanceValid(e) && !e.Health.IsDead) e.Health.Damage(1e6f);
                (Moon.Kit as MoonKit)?.LeaveOpen();
                StandInMoon(LandingRoom);
                await Frame(); continue;
            }
            bool foesNear = Moon.FoesByRoom.TryGetValue(room, out var here) && here.Any(e => IsInstanceValid(e) && !e.Health.IsDead && e.Hunting);
            if (!foesNear && said.Add(room) && MoonTalks.TryGetValue(room, out var talks)) foreach (var t in talks) { await Scene(g, t, ""); if (!Alive(g) || !MoonUp) return; }
            else if (foesNear) said.Remove(room);
            if (room == "moon_hall2" && !foesNear && Encounters.Get(ScaffoldFight) != null && !Encounters.Over(ScaffoldFight))
            {   // the second hall is the Cult's scaffold with its hanging decks (CampaignScaffold.cs); its door leads out onto the ramp
                (Moon.Kit as MoonKit)?.LightScaffold(); Moon.ProcessMode = ProcessModeEnum.Disabled;
                await ScaffoldClimb(g);
                if (!Alive(g) || !MoonUp) return;
                Moon.ProcessMode = ProcessModeEnum.Inherit;
                StandInMoon("moon_hall3");
                await Frame(); await Frame(); continue;
            }
            if (!hall2 && room is "moon_hall3" or LandingRoom) { hall2 = true; StoryFlags.Set("labyrinth.moon.hall2"); if (Encounters.Get(ScaffoldFight) != null && !Encounters.Over(ScaffoldFight)) Encounters.Report(ScaffoldFight, "won"); }
            if (room == LandingRoom) break;
            await Frame();
        }
        if (!Alive(g) || !MoonUp) return;
        StoryFlags.Set(FlagMoonWalked);
        StoryFlags.Set("scene." + GateTalk);
        foreach (var t in QuestLog.All.TryGetValue(GateQuest, out var q) ? q.Talk : System.Array.Empty<string>())
        {   // what nobody was there to say is passed over, as the route does it; Cassius's words for a Shadow come here, at his feet
            await Scene(g, t, "");
            if (!Alive(g)) return;
            StoryFlags.Set("scene." + t);
        }
        if (QuestLog.Loaded) QuestLog.Refresh();
    }

    // ------------------------------------------------------------------ the window room
    readonly Dictionary<string, Node3D> _windowBodies = new();
    /// <summary>Tests and bots: where a companion stands in the window room.</summary>
    public Vector3? WindowBody(string id) => _windowBodies.TryGetValue(id, out var n) && IsInstanceValid(n) ? n.GlobalPosition : null;
    public static bool Along(string id) => StoryFlags.Has($"companion.{id}.oath") || StoryFlags.Has($"companion.{id}.recruited") || id == "saiya" && StoryFlags.Has("companion.saiya.met");
    static bool Sworn(string id) => StoryFlags.Has($"companion.{id}.oath") && !StoryFlags.Has($"companion.{id}.dead");

    /// <summary>The companions who came stand round the First King's stone: that is where the kneeling is done, and none of them is far
    /// from a talk. Saiya waits at the foot of the stair once its seven sockets are lit, if she is able to climb it.</summary>
    void StandAtWindow()
    {
        var walker = Companion.Instance;
        if (walker != null && IsInstanceValid(walker)) walker.QueueFree();   // the one who walked in takes her place with the rest
        var stone = MoonSpots.Spots["seal_stone"].At; int i = 0;
        foreach (var id in EndingRun.Companions.Where(Along))
        {
            var body = Stand(CompanionNames[id]);
            if (body == null) continue;
            float a = -0.9f + 0.6f * i++;
            body.GlobalPosition = stone + Moon.GlobalBasis * new Vector3(-Mathf.Cos(a), 0f, Mathf.Sin(a) - 0.4f).Normalized() * Constants.MoonStandRing;
            var to = stone - body.GlobalPosition; to.Y = 0f;
            body.LookAt(body.GlobalPosition - to, Vector3.Up);
            _windowBodies[id] = body;
        }
    }

    /// <summary>The window room until an act is committed: the view, then the five places as they are written, each with its own input.</summary>
    async Task MoonWindow(int g)
    {
        var spots = MoonSpots; var kit = Moon.Kit as MoonKit;
        Moon.OpenDoor("c_door");
        // through the door
        while (Alive(g) && MoonUp && Moon.CurrentRoom != WindowRoom)
        {
            Objective = StoryDraft.Get("5.moon_door").Body;
            if (_skip) { _skip = false; StandInMoon(WindowRoom); }
            await Frame();
        }
        if (!Alive(g) || !MoonUp) return;
        StoryFlags.Set(FlagMoonWindow);
        bool last = Virtues.SevenSeen() && StoryFlags.Has("ending.best_ready");
        if (last) spots.LightStair();
        await Scene(g, last ? "a5_final_king" : "a5_moon", "Companion");
        if (!Alive(g) || !MoonUp) return;
        ClearMarkers();
        StandAtWindow();
        string refused = "";
        void Refused(string talk) { EndingRefusals++; refused = talk; }
        spots.Refused += Refused;
        if (kit?.Starter is { } start) start.Asleep = false;
        bool anyAnswers = EndingPlaces.All.Any(EndingPlaces.Answers);
        int said = spots.RefusalsSaid; float waited = 0f; bool usedLast = true;
        while (Alive(g) && MoonUp && EndingPlaces.Chosen.Length == 0)
        {
            Celestial = kit?.Starter?.Fight ?? Celestial;
            waited += (float)GetProcessDeltaTime();
            if (spots.RefusalsSaid > said) { said = spots.RefusalsSaid; if (refused.Length == 0) EndingRefusals++; }
            if (refused.Length > 0) { string t = refused; refused = ""; await Converse(g, t, ""); if (!Alive(g)) return; continue; }
            if (!anyAnswers && (EndingRefusals > 0 || waited >= UnmakingWait)) { EndingRun.Unmaking("window"); break; }
            if (_skip || DebugEndingPlace.Length > 0)
            {   // tests and bots that skip: the named place, else the first that answers
                _skip = false;
                string id = DebugEndingPlace.Length > 0 ? DebugEndingPlace : EndingPlaces.All.FirstOrDefault(p => EndingPlaces.Answers(p) && p.Groups.Length == 0)?.Id ?? "";
                DebugEndingPlace = "";
                if (id.Length == 0 && !anyAnswers) { EndingRun.Unmaking("window"); break; }
                if (id.Length > 0 && EndingPlaces.Act(id, DebugEndingGroup) == null) { EndingRefusals++; if (EndingPlaces.Of(id) is { } p && EndingPlaces.RefusalIsTalk(p)) await Converse(g, p.Refusal, ""); }
                else if (id.Length > 0) EndingRun.Commit();
                await Frame(); continue;
            }
            bool use = Input.IsActionPressed(InputActions.Use), pressed = use && !usedLast; usedLast = use;
            Objective = StoryDraft.Get(anyAnswers ? "5.moon_places" : "5.moon_none").Body;   // 12/31: it said five places answer when none did, and the first touch ended the run
            Ui.Prompt = await WindowBodies(g, spots, pressed);
            await Frame();
        }
        if (IsInstanceValid(spots)) spots.Refused -= Refused;
        Ui.Prompt = "";
        Objective = "";
        if (!Alive(g) || !MoonUp) return;
        Celestial = kit?.Starter?.Fight ?? Celestial;
        if (Celestial == null || !IsInstanceValid(Celestial)) Celestial = kit?.Starter?.Wake();   // committed by a skip before it woke
        await FinishCelestial(g, _kid.GlobalPosition);
    }

    /// <summary>The companions at the window: the first press is a talk, the next asks a sworn one to kneel in the ring (or Saiya to
    /// climb). Returns the prompt for whatever is in reach.</summary>
    async Task<string> WindowBodies(int g, EndingSpots spots, bool pressed)
    {
        bool climb = spots.StairLit && Sworn("saiya") && StoryFlags.Has("saiya.mastered");
        if (climb && _windowBodies.TryGetValue("saiya", out var s) && IsInstanceValid(s)) s.GlobalPosition = spots.Spots["stair_of_seven"].At + Moon.GlobalBasis * new Vector3(3f, 0f, -1.5f);
        foreach (var (id, body) in _windowBodies.Where(b => IsInstanceValid(b.Value)).OrderBy(b => Flat(b.Value.GlobalPosition - _kid.GlobalPosition)).ToList())   // the nearest one answers, not the first on the list
        {
            if (!IsInstanceValid(body) || spots.CompanionInRing.Length > 0 && spots.CompanionInRing != id || Flat(body.GlobalPosition - _kid.GlobalPosition) > Constants.MoonTalkReach) continue;
            string name = CompanionNames[id].Split(' ')[0], talk = $"a5c_{id}_window";
            if (!StoryFlags.Has("scene." + talk))
            {
                if (pressed) await Scene(g, talk, CompanionNames[id]);
                return $"E: talk to {name}";
            }
            if (id == "saiya" && climb)
            {
                if (pressed) spots.GiveSaiyaTheLamp();
                return "E: give Saiya the First King's lamp";
            }
            if (!Sworn(id)) return "";
            if (spots.CompanionInRing == id)
            {
                if (pressed) { spots.CompanionStands(); body.GlobalPosition = spots.Spots["seal_stone"].At + (body.GlobalPosition - spots.Spots["seal_stone"].At).Normalized() * Constants.MoonStandRing; }
                return $"E: ask {name} to stand up";
            }
            if (pressed && spots.CompanionKneels(id)) body.GlobalPosition = spots.Spots["seal_stone"].At.Lerp(body.GlobalPosition, 0.6f);
            return $"E: ask {name} to kneel in the ring";
        }
        return spots.Hint();
    }
}
