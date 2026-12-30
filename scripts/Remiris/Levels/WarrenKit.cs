using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Levels;

/// <summary>v9.0: the Rabbit Folk valley and the Deep Warren (data/levels/rabbit_valley_blockout.json), off the
/// marked map past the warren gap, in front of the Draw labyrinth. Built on the region kit (open ground, peaks, signs,
/// talks); this kit adds the Warren (systems RabbitFolk.cs; vault Claude/story/Rabbit_Folk_access_v1_OPTION.md).
/// Three ways to the burrow mouth:
///   1. The Warrenkin gate: walking up plays RabbitFolk.GateTalks in order; the gate opens when RabbitFolk.Enter() lets
///      the player in. Refused (absolute evil), holding Use at the shut gate forces it (RabbitFolk.Force: the Warren is
///      hostile for good; the gate breaks).
///   2. Nim's run: Nim's lean-to plays rf_smuggler; once she is paid (rf.smuggler.paid, RabbitFolk.PaySmuggler) her
///      crack in the rock at the Peaks' foot takes the player along a forgotten run to beside the mouth.
///   3. The outer runs: a ledge past the gate wall's east end with three Listener posts. Moving faster than a walk
///      within their hearing, outside the storm's gusts (a 4 s gust every 12 s), is heard (rf.sneak.seen); reaching the
///      far end is RabbitFolk.Sneak(heard).
/// The burrow (Use): RabbitFolk.ArriveAtBurrow / Offer / TakeBurrow. The mouth's door to Draw opens only once a way in
/// was taken (labyrinth.rabbit_way); reaching it sets the place draw_gate (q_rf_smuggle / q_rf_sneak). Coming back from
/// Draw (rf.in_draw) the player stands at the mouth and RabbitFolk.Reckoning() plays (rf_reckoning, or a fight line).</summary>
public partial class WarrenKit : RegionKit
{
    public Vector3 GateAt { get; private set; }
    public CsgBox3D GateBody { get; private set; }
    public bool GateOpen { get; private set; }
    public readonly List<Vector3> Posts = new();
    public Vector3 NimTunnel { get; private set; }
    public Vector3 NimExit { get; private set; }
    public Vector3 BurrowAt { get; private set; }
    public float MouthZ { get; private set; }
    public float Hear { get; private set; } = 24f;
    public float RunSpeed { get; private set; } = 3.2f;
    float _gustEvery = 12f, _gustFor = 4f, _gustT;
    float _runsX0 = 160f, _runsX1 = 240f;
    public bool Gust => _gustT % _gustEvery >= _gustEvery - _gustFor;
    /// <summary>Tests set the clock of the gusts.</summary>
    public void SetGustClock(float t) => _gustT = t;
    public bool Heard { get; private set; }
    /// <summary>Elements 12/04 (LevelChemistryVerge): fire within a Listener post's hearing gives a sneak away, as being heard does.</summary>
    public void Alarm()
    {
        if (Heard) return;
        Heard = true;
        Say("Smoke on the runs. Somewhere above, a drum taps twice, then again.");
        Talk.Start("rf_sneak_heard");
    }
    public bool OnRuns { get; private set; }
    public string Route => WorldState.Get("rf.route");
    public string LastReckoning { get; private set; } = "";
    readonly Queue<string> _gateTalks = new();
    bool _gateAsked, _forceHeld;
    float _forceT;
    Vector3 _last;
    bool _haveLast, _arrived;
    float _hayT;

    protected override string DressName => "Warren";

    protected override void Build()
    {
        base.Build();
        string path = BlockoutData.Folder + Level.Data.Name + "_blockout.json";
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var w = doc.RootElement.GetProperty("region").GetProperty("warren");
        Vector3 P2(JsonElement a) => Level.ToGlobal(new Vector3(a[0].GetSingle(), 0, a[1].GetSingle()));
        var wall = w.GetProperty("gateWall");
        float x0 = wall[0][0].GetSingle(), x1 = wall[1][0].GetSingle(), z = wall[0][1].GetSingle();
        float g0 = w.GetProperty("gate")[0].GetSingle(), g1 = w.GetProperty("gate")[1].GetSingle();
        _runsX0 = w.GetProperty("runs")[0].GetSingle(); _runsX1 = w.GetProperty("runs")[1].GetSingle();
        var wallMat = Mat("#8A8A94");
        void Wall(float a, float b, string id) { if (b - a < 0.5f) return; Block("WarrenWall_" + id, Level.ToGlobal(new Vector3((a + b) * 0.5f, 0, z)), new Vector3(b - a, 9f, 3f), wallMat, true); }
        Wall(x0, g0, "west"); Wall(g1, _runsX0, "mid"); Wall(_runsX1, x1, "east");
        GateAt = Level.ToGlobal(new Vector3((g0 + g1) * 0.5f, 0, z));
        GateBody = Block("WarrenGate", GateAt, new Vector3(g1 - g0, 8f, 1.5f), Mat("#6A5A44"), true);
        // the runs are a ledge: a low rail each side so the way along it reads
        Block("RunsRailW", Level.ToGlobal(new Vector3(_runsX0, 0, z)), new Vector3(1f, 1f, 160f), wallMat, false);
        Block("RunsRailE", Level.ToGlobal(new Vector3(_runsX1, 0, z)), new Vector3(1f, 1f, 160f), wallMat, false);
        foreach (var p in w.GetProperty("posts").EnumerateArray())
        {
            var at = P2(p); Posts.Add(at);
            Block($"ListenerPost_{Posts.Count}", at, new Vector3(1.2f, 3.5f, 1.2f), Mat("#D8D0C0", 0.3f), true);
        }
        Hear = w.GetProperty("hear").GetSingle(); RunSpeed = w.GetProperty("runSpeed").GetSingle();
        _gustEvery = w.GetProperty("gustEvery").GetSingle(); _gustFor = w.GetProperty("gustFor").GetSingle();
        NimTunnel = P2(w.GetProperty("nimTunnel")); NimExit = P2(w.GetProperty("nimExit"));
        Block("NimCrack", NimTunnel, new Vector3(2f, 4f, 0.6f), Mat("#2A2A30"), false);
        BurrowAt = P2(w.GetProperty("burrow"));
        Block("BurrowDoor", BurrowAt, new Vector3(2f, 2.2f, 0.5f), Mat("#7A5A3A", 0.3f), false);
        MouthZ = w.GetProperty("mouthZ").GetSingle();
        PeopleBuild(Level.ToGlobal(new Vector3(0f, 0f, -260f)), GateAt, Level.GlobalBasis * Vector3.Forward);
        if (RabbitFolk.Read() != RabbitFolk.Pass.Hostile && StoryFlags.Has(Labyrinths.Prefix + "rabbit_way") && Route == "") OpenGate();
        else if (Route == "force") OpenGate();
        PlaceBuild();
    }

    void OpenGate()
    {
        GateOpen = true;
        if (GateBody != null && IsInstanceValid(GateBody)) { GateBody.UseCollision = false; GateBody.Visible = false; }   // the round door rolls aside: WarrenKitPlace
    }

    protected override bool DoorAllowed(LevelDoor dr)
    {
        if (dr.Level != "draw" || StoryFlags.Has(Labyrinths.Prefix + "rabbit_way")) return true;
        Say("A round door of old stone, shut from the inside. Nobody outside the Warren comes this way.");
        return false;
    }

    protected override void GoingThrough(LevelDoor dr)
    {
        if (dr.Level == "draw") StoryFlags.Set("rf.in_draw");
    }

    protected override void TickPlace(float d, Vector3 me)
    {
        _gustT += d;
        PeopleStep(d, me);
        PlaceStep(d);
        var local = Level.ToLocal(me);
        float step = _haveLast ? (me with { Y = 0 }).DistanceTo(_last with { Y = 0 }) / Mathf.Max(d, 1e-4f) : 0f;
        _last = me; _haveLast = true;
        // back from Draw: stand at the mouth and face what waits
        bool first = !_arrived; _arrived = true;
        if (first && StoryFlags.Has("rf.in_draw"))
        {
            StoryFlags.Clear("rf.in_draw");
            LastReckoning = RabbitFolk.Reckoning();
            if (LastReckoning.StartsWith("rf_reckoning")) Talk.Start("rf_reckoning");
            else if (LastReckoning.Length > 0) Say("The Warren waits at the mouth with nets and lamps out. " + LastReckoning + ".");
            if (P != null && IsInstanceValid(P)) P.TeleportTo(Level.ToGlobal(new Vector3(0, 0, MouthZ + 12f)) + Vector3.Up * 0.5f, 0f);
            return;
        }
        if (local.Z <= MouthZ + 8f) WorldState.Set("place", "draw_gate");
        // elements 12/04: the Warren on burnt winter hay (story 0006: rf_hay_gone when all four stacks are lost, else
        // rf_hay_lost); each sets its own told flag, so it plays once, on the next arrival at the mouth after a fire
        if (local.Z <= MouthZ + 20f && !Talk.Running && WorldState.GetInt("rf.hay.burned") > 0 && (_hayT -= d) <= 0f && (_hayT = 2f) > 0f)
            foreach (var hay in new[] { "rf_hay_gone", "rf_hay_lost" })
                if (Dialogue.Ids().Contains(hay) && Dialogue.Playable(hay)) { Talk.Start(hay); break; }
        // 3. the outer runs
        OnRuns = local.X >= _runsX0 && local.X <= _runsX1 && Mathf.Abs(local.Z) < 80f;
        if (OnRuns && !Heard && step > RunSpeed && !Gust && Posts.Any(p => (p with { Y = 0 }).DistanceTo(me with { Y = 0 }) <= Hear))
        {
            Heard = true;
            Say("A Listener's ears turn toward you. Somewhere above, a drum taps twice.");
            Talk.Start("rf_sneak_heard");
        }
        if (local.X >= _runsX0 - 10f && local.X <= _runsX1 + 10f && local.Z < -60f && !GateOpen && Route == "" && !StoryFlags.Has(Labyrinths.Prefix + "rabbit_way"))
        {
            RabbitFolk.Sneak(Heard);
            Say(Heard ? "You are past the runs, but they heard you. The Warren will be waiting." : "You are past the runs. Nobody heard a thing.");
        }
        if (Talk.Running) return;
        // 1. the gate: the read plays as you come up to it
        if (!GateOpen && Near(GateAt, 14f) && !_gateAsked)
        {
            _gateAsked = true;
            foreach (var t in RabbitFolk.GateTalks(WorldState.GetInt("act", 1))) if (FileAccess.FileExists("res://data/dialogue/" + t + ".json")) _gateTalks.Enqueue(t);
            if (_gateTalks.Count > 0) { Talk.Start(_gateTalks.Dequeue()); return; }
            GateRead();
        }
        // force the shut gate: hold Use for 2 s
        if (!GateOpen && _gateAsked && _gateTalks.Count == 0 && Near(GateAt, 5f) && UseHeld)
        {
            _forceT += d;
            if (_forceT >= 2f) { RabbitFolk.Force(); OpenGate(); Say("The gate gives. The Warren will not forget this."); }
        }
        else _forceT = 0f;
        // 2. Nim's run
        if (UsePressed && Near(NimTunnel, 3f))
        {
            if (Route == "smuggler") { P?.TeleportTo(NimExit + Vector3.Up * 0.5f, 0f); if (Feet != null) Feet = NimExit; Say("Nim leads you through a run so old the roots have grown into it. You come out by the burrow mouth."); }
            else Say("A crack in the rock, cold air breathing out of it. You'd never find the way without a guide.");
            return;
        }
        // the burrow
        if (UsePressed && Near(BurrowAt, 3f)) { UseBurrow(); return; }
    }

    void GateRead()
    {
        if (RabbitFolk.Enter()) { OpenGate(); Say("The gate swings open. The runs beyond are warm and smell of bread."); }
        else Say("The gate stays shut. There are other ways: Nim at the Peaks' foot, the high runs, or through the gate itself.");
    }

    public void UseBurrow()
    {
        if (Property.Owns(RabbitFolk.Burrow, RabbitFolk.BurrowPlace))
        {
            string lapsed = RabbitFolk.ArriveAtBurrow();
            if (lapsed != "") { Talk.Start(lapsed); return; }
            Say("Your burrow. Warm, round and quiet. Rest and save here.");
            return;
        }
        if (StoryFlags.Has("home." + RabbitFolk.Burrow + ".offered") && RabbitFolk.TakeBurrow()) { Say("The burrow is yours."); return; }
        string offer = RabbitFolk.Offer();
        if (offer != "") { Talk.Start(offer); return; }
        Say("A burrow door with no name on it. " + RabbitFolk.HomeBlock() + ".");
    }

    protected override void OnTalkEnded(string id)
    {
        base.OnTalkEnded(id);
        if (id == "rf_smuggler" && StoryFlags.Has("rf.smuggler.paid") && Route != "smuggler")
        {
            if (!RabbitFolk.PaySmuggler()) { StoryFlags.Clear("rf.smuggler.paid"); Say("Nim looks at your purse and laughs. \"Come back with the marks.\""); }
            else Say("Nim taps the rock at the Peaks' foot. \"The crack there. Mind your head.\"");
        }
        if (_gateAsked && !GateOpen && (id.StartsWith("rf_read_") || id == "rf_fame" || id == "a3_warrenkin"))
        {
            if (_gateTalks.Count > 0) Talk.Start(_gateTalks.Dequeue());
            else GateRead();
        }
        if (id == "rf_reckoning") RabbitFolk.Settled();
    }
}
