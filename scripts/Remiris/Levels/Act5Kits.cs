using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>v9.0 M5: one talk shown as cards, line by line, for block-out kits (the Campaign's own Converse is
/// async and owned by the game thread). Lines whose speaker is not present can be skipped; the speaker can be swapped.</summary>
public sealed class TalkCard
{
    public Dialogue.Session Session { get; private set; }
    public string Id { get; private set; } = "";
    public bool Running => Session != null && !Session.Done;
    /// <summary>Who spoke each card shown, in order (tests).</summary>
    public readonly List<string> Shown = new();
    public event Action<string> Ended;
    readonly Func<StoryUi> _ui;
    string _as = "";
    Func<string, bool> _skip = _ => false;

    public TalkCard(Func<StoryUi> ui) => _ui = ui;
    /// <summary>Optional: the body in the scene for a speaker's name, so the line floats over them (style C).</summary>
    public Func<string, Node3D> AnchorFor;

    PlayerController _who;
    bool _hadLock, _holding, _exitHooked;

    List<Remiris.AI.EnemyAI> _frozen;

    void TakeLock()
    {
        if (_holding) return;
        var ui = _ui();
        if (ui == null || !ui.IsInsideTree()) return;
        if (!_exitHooked) { ui.TreeExiting += ReleaseLock; _exitHooked = true; }
        _frozen ??= TalkFreeze.Hold(ui.GetTree());   // 12/11: nobody swings while the card is up
        _who = ui.GetTree().GetFirstNodeInGroup("player") as PlayerController;
        if (_who == null || !GodotObject.IsInstanceValid(_who)) return;
        _hadLock = _who.CutsceneLock;
        _who.CutsceneLock = true;
        _holding = true;
    }

    void ReleaseLock()
    {
        if (_frozen != null) { TalkFreeze.Release(_frozen); _frozen = null; }
        if (!_holding) return;
        if (_who != null && GodotObject.IsInstanceValid(_who)) _who.CutsceneLock = _hadLock;
        _holding = false;
    }

    /// <summary>Start talk <paramref name="id"/>. <paramref name="speakerAs"/> replaces the file's first speaker's name;
    /// <paramref name="skip"/> drops lines by speaker (a companion who is not here). The player's cutscene lock is set
    /// for the card and put back to whatever it was when the card closes.</summary>
    public bool Start(string id, string speakerAs = "", Func<string, bool> skip = null)
    {
        var errors = new List<string>();
        var data = Dialogue.Load(id, errors);
        if (data == null || errors.Count > 0) { Ended?.Invoke(id); return false; }
        Id = id; _as = speakerAs ?? ""; _skip = skip ?? (_ => false);
        Session = new Dialogue.Session(data);
        TakeLock();
        Show();
        return true;
    }

    string _first = "";
    void Show()
    {
        if (_first == "") { while (Session.Current != null && Session.Options.Count == 0 && _skip(Session.Who)) Session.Choose(0); if (Session.Current != null) _first = Session.Who; }
        // dialogue overhaul (12/13): the whole beat on one card; lines by someone who is not here are passed over
        Session.BeatStops = n => n.Id == "w";   // a5m_gate: the bell starts on its own card
        var beat = Session.TakeBeat(Dialogue.Session.BeatMax, _skip);
        if (beat.Count == 0) { ReleaseLock(); _ui().Close(); Ended?.Invoke(Id); return; }
        string As(string w) => _as != "" && w == _first ? _as : w;
        beat = beat.Select(p => new Dialogue.Session.Para(As(p.Who), p.Line)).ToList();
        foreach (var p in beat) if (!Shown.Contains(p.Who) || Shown[^1] != p.Who) Shown.Add(p.Who);
        string who = beat[^1].Who;
        var opts = Session.Options;
        _ui().Anchor = who == "Narration" ? null : AnchorFor?.Invoke(who);
        _ui().Open(who == "Narration" ? "" : who, StoryUi.BeatText(beat, who) + (Session.Data.Draft ? "\n\n[color=#b08a3a]" + StoryDraft.Tag + "[/color]" : ""),
            opts.Count == 0 ? new[] { "Go on" } : opts.Select(StoryUi.ReplyText).ToArray());
    }

    /// <summary>Once a frame: takes the card's choice when there is one.</summary>
    public void Tick()
    {
        if (!Running || _ui().Choice < 0) return;
        Pick(_ui().Choice);
    }

    /// <summary>Choose option <paramref name="i"/> (0 = go on). Tests call it.</summary>
    public void Pick(int i)
    {
        if (!Running) return;
        _ui().Choice = -1;
        Session.Choose(i);
        Show();
    }

    /// <summary>12/11 audit: the kit that owns this card is leaving (its level was freed, the scene changed) while the
    /// card is up. Close the card, give the player back, thaw the foes, and end the talk without its effects, so no card
    /// is left on screen with nothing behind it.</summary>
    public void Abort()
    {
        if (!Running) { ReleaseLock(); return; }
        Session = null;
        ReleaseLock();
        var ui = _ui();
        if (ui != null && GodotObject.IsInstanceValid(ui)) ui.Close();
        Aborts++;
    }
    public static int Aborts { get; private set; }

    /// <summary>Go on through every line, picking option <paramref name="i"/> wherever there is a choice.</summary>
    public void Through(int i = 0) { for (int n = 0; n < 50 && Running; n++) Pick(i); }
}

/// <summary>Shared by the Act 4 and Act 5 kits: the card UI.</summary>
public abstract partial class ActKit : SiteKit
{
    public StoryUi Ui { get; private set; }
    public TalkCard Talk { get; private set; }

    protected StoryUi Card()
    {
        if (Campaign.Instance != null && IsInstanceValid(Campaign.Instance) && Campaign.Instance.Ui != null) return Campaign.Instance.Ui;
        if (Ui == null) { Ui = new StoryUi { Name = "ActUi" }; AddChild(Ui); }
        return Ui;
    }

    protected void Put(Vector3 world)
    {
        if (Feet != null) Feet = world;
        else if (P != null && IsInstanceValid(P)) { P.Velocity = Vector3.Zero; P.TeleportTo(world, P.GlobalRotation.Y); }
    }

    protected void MakeTalk() { Talk = new TalkCard(Card); Talk.Ended += OnTalkEnded; }

    /// <summary>12/11 audit: a kit freed mid-talk takes its card with it (the campaign's card UI outlives the kit).</summary>
    public override void _ExitTree() { Talk?.Abort(); base._ExitTree(); }
    protected abstract void OnTalkEnded(string id);

    /// <summary>A plain body (no CSG) for parts built in the hundreds: the tower's stair, the course's markers.</summary>
    protected StaticBody3D Slab(string name, Transform3D at, Vector3 size, Material mat, bool collide = true)
    {
        var body = new StaticBody3D { Name = name };
        AddChild(body);
        body.GlobalTransform = at;
        body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = mat });
        if (collide) body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        return body;
    }
}

// ============================================================================ Act 5: the ring tower
/// <summary>v9.0 M5: Act 5's start, ring_tower_blockout.json [Oriid via card - 17:21 - 12/02/2026: the ring-shaped
/// tower on the walled island castle is the real moon gate].
///   The court: walk up to the Flame's head (Ysra; Brother Wren if she is dead; Hesk if both are) and a5m_island plays;
///     "Open it." sets moon.gate_opened and the tower door opens.
///   The tower: a ramp climbs the inside wall (TowerTurnRise a turn), with a landing every 16 m. Above the walls it is in pieces
///     that hang in the dark, a jump apart (12/31; the look is in RingTowerPlace.cs). Falling off lands the player on the last landing reached (never a death). Halfway,
///     a5m_climb plays with only the companions who are here.
///   The top: a ring of white stone standing on nothing. Use it: a5m_gate. "Step through." sets moon.entered and raises
///     ToMoon (the scene loads moon_prison); "Wait." first starts the city's bell counting below.</summary>
public partial class RingTowerKit : ActKit
{
    public Vector3 Centre { get; private set; }
    public float Base { get; private set; }
    public float Rise { get; private set; } = 120f;
    public float TowerTop { get; private set; }
    public readonly List<Vector3> Landings = new();
    public Vector3 Checkpoint { get; private set; }
    public Vector3 GateAt { get; private set; }
    public Vector3 FlameAt { get; private set; }
    public int Segments { get; private set; }
    /// <summary>The pieces of the stair above the walls: the middle of each one's top, and its size.</summary>
    public readonly List<(Transform3D At, Vector3 Size)> Hung = new();
    /// <summary>The way up as a body takes it (Debug/StepWalker): the bot and the tests walk it.</summary>
    public readonly List<(Vector3 At, string Act)> Way = new();
    public Vector3 MoonAt { get; private set; }
    public CsgBox3D FlameBody { get; private set; }
    public int Falls { get; private set; }
    public bool ClimbHeard { get; private set; }
    public bool Beyond { get; private set; }
    public int Bells { get; private set; }
    readonly List<(Transform3D At, Vector3 Size)> _treads = new();
    bool _belling;
    float _bellT;
    public event Action ToMoon;
    /// <summary>The Flame's head who opens the tower. The game thread can replace the death flags (guesses).</summary>
    public Func<string> Opener = () => !StoryFlags.Has("ysra.dead") ? "Dame Ysra Vale" : !StoryFlags.Has("wren.dead") ? "Brother Wren" : "Hesk";
    /// <summary>Whether a companion is with the player (by display name).</summary>
    public Func<string, bool> WithPlayer = who => Campaign.Along(who.Split(' ')[0].ToLowerInvariant());

    static readonly StandardMaterial3D Stone = Mat("#B8B2A6"), White = Mat("#F2F0EA", 0.6f), MoonMat = Mat("#E6D49A", 1.5f);

    protected override void Build()
    {
        MakeTalk();
        var tower = Room("rt_tower");
        var stair = Obj("rt_stair");
        if (tower == null || stair == null) return;
        Rise = stair.Num("rise", 120f);
        float every = stair.Num("landingEvery", 30f);
        Centre = Level.World(tower, stair.Pos);
        Base = Centre.Y;
        TowerTop = Base + tower.H;
        FlameAt = ObjAt("rt_flame");
        FlameBody = Block("Flame", FlameAt, new Vector3(0.6f, 1.8f, 0.6f), Mat("#C8A04A", 0.4f), false);
        // the central column, as high as the walls
        var column = new CsgCylinder3D { Name = "Column", Radius = LevelTuning.StairInner - 0.1f, Height = tower.H + 4.5f, Sides = 18, Material = Stone, UseCollision = true };
        AddChild(column); column.GlobalPosition = Centre + Vector3.Up * column.Height * 0.5f; if (LookOn) NotDrawn(column);
        // the ramp: segments round the wall, flat for a landing every `every` metres
        float rm = (LevelTuning.StairInner + LevelTuning.StairOuter) * 0.5f, width = LevelTuning.StairOuter - LevelTuning.StairInner;
        float da = Mathf.Tau / LevelTuning.StairSegmentsPerTurn, dh = LevelTuning.TowerTurnRise / LevelTuning.StairSegmentsPerTurn;
        float a = -Mathf.Pi * 0.5f, h = 0f, next = every, whole = Mathf.Min(Rise, stair.Num("wholeTo", Rise));
        int flat = 0;
        while ((h < whole - 0.001f || flat > 0) && Segments < 2000)
        {
            float rise = flat > 0 ? 0f : Mathf.Min(dh, whole - h);
            if (flat > 0) flat--;
            Way.Add((Point(a, h, rm + 0.6f), "via"));
            Segment(a, h, da, rise, rm, width);
            a += da; h += rise;
            if (rise > 0f && h >= next - 0.001f && h < Rise - 0.001f) { flat = LevelTuning.LandingSegments; Landings.Add(Point(a + da * flat * 0.5f, h, rm)); next += every; }
        }
        // the pieces: each a jump from the last, further out, further apart and higher as the pull weakens
        int pieces = Mathf.RoundToInt(stair.Num("pieces", 0f)); float r = rm, half = 0f, sum = 0f;
        for (int i = 0; i < pieces; i++) sum += Mathf.Lerp(LevelTuning.PieceStepNear, LevelTuning.PieceStepFar, i / (pieces - 1f));
        for (int i = 0; i < pieces; i++)
        {
            float t = i / (pieces - 1f), gap = Mathf.Lerp(LevelTuning.PieceGapNear, LevelTuning.PieceGapFar, t), was = r; bool last = i == pieces - 1, rest = i == pieces / 2 - 1;
            float mine = last ? LevelTuning.GateHalf : rest ? LevelTuning.PieceLong * 0.75f : LevelTuning.PieceLong * 0.5f;
            Way.Add((Point(a + (i == 0 ? -3f : 0f) / r, h, r), "stand"));   // where the run-up starts
            r = Mathf.Lerp(rm, LevelTuning.PieceOut, (i + 1f) / pieces); h += Mathf.Lerp(LevelTuning.PieceStepNear, LevelTuning.PieceStepFar, t) * (Rise - whole) / sum;
            a += (half + gap + mine) / ((was + r) * 0.5f); half = mine;
            var at = Point(a, h, r); var size = new Vector3(last ? LevelTuning.GateHalf * 2f : rest ? LevelTuning.PieceWide * 1.4f : LevelTuning.PieceWide, LevelTuning.PieceThick, mine * 2f);
            var basis = new Basis(Vector3.Up, Mathf.Atan2(-Mathf.Sin(a), Mathf.Cos(a)));   // its long side runs the way the stair does
            Hung.Add((new Transform3D(basis, at), size));
            Slab($"Piece_{i}", new Transform3D(basis, at + Vector3.Down * LevelTuning.PieceThick * 0.5f), size, last ? White : Stone);
            Way.Add((Point(a - (mine - 1.1f) / r, h, r), "spring"));
            if (rest || last) Landings.Add(at);
        }
        var top = Landings[^1]; var ahead = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
        GateAt = top + ahead * 2.5f;
        var ring = new CsgTorus3D { Name = "RingGate", InnerRadius = 1.8f, OuterRadius = 2.4f, Sides = 24, RingSides = 8, Material = White, UseCollision = false };
        AddChild(ring);
        ring.GlobalTransform = new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(ahead.X, ahead.Z)) * new Basis(Vector3.Right, Mathf.Pi * 0.5f), GateAt + Vector3.Up * 2.4f);
        Add("rt_gate", "ring_gate", GateAt, 2.5f, null, ring);
        // the second moon, very close above the tower, straight ahead through the ring
        MoonAt = GateAt + ahead * 190f + Vector3.Up * 24f;
        var moon = new CsgSphere3D { Name = "SecondMoon", Radius = 60f, RadialSegments = 24, Rings = 12, Material = MoonMat, UseCollision = false };
        AddChild(moon);
        moon.GlobalPosition = MoonAt;
        if (StoryFlags.Has("moon.climb_heard")) ClimbHeard = true;
        PlaceBuild(ring, moon);
        Checkpoint = Level.Entry("rt_tower");
    }

    Vector3 Point(float a, float h, float r) => Centre + new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r);

    void Segment(float a, float h, float da, float rise, float rm, float width)
    {
        float run = rm * da;
        float tilt = Mathf.Atan2(rise, run);
        float mid = a + da * 0.5f;
        var radial = new Vector3(Mathf.Cos(mid), 0, Mathf.Sin(mid));
        var tangent = new Vector3(-Mathf.Sin(mid), 0, Mathf.Cos(mid));
        var z = (tangent * Mathf.Cos(tilt) + Vector3.Up * Mathf.Sin(tilt)).Normalized();
        var y = z.Cross(radial).Normalized();
        var x = y.Cross(z);
        var centre = Point(mid, h + rise * 0.5f, rm) - y * 0.2f;
        var at = new Transform3D(new Basis(x, y, z), centre); var size = new Vector3(width, 0.4f, Mathf.Sqrt(run * run + rise * rise) + 0.15f);
        Slab($"Stair_{Segments}", at, size, Stone); _treads.Add((at, size));
        Segments++;
    }

    /// <summary>The ramp's walking height at a point (the nearest segment's top), for tests.</summary>
    public float? StairY(Vector3 world)
    {
        using var q = PhysicsRayQueryParameters3D.Create(world + Vector3.Up * 1.5f, world + Vector3.Down * 3f);
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count > 0 ? ((Vector3)hit["position"]).Y : null;
    }

    protected override void Tick(float d)
    {
        Talk.Tick();
        if (Talk is { Running: true, Id: "a5m_gate" } && Talk.Session.Current?.Id == "w") _belling = true;
        // the bell, counting down below, once the player waits
        if (_belling) { _bellT += d; if (_bellT >= LevelTuning.BellEvery) { _bellT = 0f; Bells++; Say(Bells == 1 ? "Far below, the city's bell." : $"The bell again. {Bells}."); } }
        PlaceTick(d);
        if (Talk.Running) return;
        // the court
        if (!StoryFlags.Has("moon.gate_opened") && Near(FlameAt, LevelTuning.TalkReach)) Talk.Start("a5m_island", Opener());
        if (Level.Data.RoomById("rt_tower") == null) return;
        var me = PlayerAt;
        Beyond = me.Y > TowerTop + 2f;
        // the landings, and the fall guard
        foreach (var l in Landings)
            if ((me with { Y = 0 }).DistanceTo(l with { Y = 0 }) < 3.5f && Mathf.Abs(me.Y - l.Y) < 2f && l.Y > Checkpoint.Y + 0.5f) Checkpoint = l;
        bool falling = Feet != null || P == null || !IsInstanceValid(P) || P.Velocity.Y < -6f;
        if (Checkpoint.Y > Base + 1f && falling && me.Y < Checkpoint.Y - LevelTuning.FallCatch)
        {
            Falls++;
            Put(Checkpoint + Vector3.Up * 0.3f);
            Say("You land on the last landing, hard. The stair is still there.");
        }
        // halfway
        if (!ClimbHeard && me.Y - Base >= Rise * 0.5f - 0.1f && me.Y - Base < Rise + 5f && (me with { Y = 0 }).DistanceTo(Centre with { Y = 0 }) < 20f && (Feet != null || P is not { } pc || pc.IsOnFloor()))
        {
            ClimbHeard = true;
            StoryFlags.Set("moon.climb_heard");
            Talk.Start("a5m_climb", "", who => who != "Narration" && !WithPlayer(who));
        }
        // the gate
        if (!StoryFlags.Has("moon.entered") && Near(GateAt, 2.5f) && Mathf.Abs(me.Y - GateAt.Y) < 2f && UsePressed) Talk.Start("a5m_gate");
    }

    protected override void OnTalkEnded(string id)
    {
        switch (id)
        {
            case "a5m_island" when StoryFlags.Has("moon.gate_opened"):
                Level.SetState("moon.gate_opened");
                Level.OpenDoor("rt_tower_door");
                break;
            case "a5m_gate" when StoryFlags.Has("moon.entered"):
                _belling = false;
                ToMoon?.Invoke();
                break;
        }
    }

    /// <summary>A body that walks it: it comes to a stand at an edge before it jumps.</summary>
    public Remiris.Debugging.StepWalker Walker(PlayerController p, int from = 0) => new(Way.Skip(from)) { High = 0.9f, ActDone = act => act != "stand" || (p.Velocity with { Y = 0f }).Length() < 0.6f && p.IsOnFloor() };
    /// <summary>The place on the way up a body starts again from after a fall.</summary>
    public int WayFrom(Vector3 at) { int best = 0; for (int i = 0; i < Way.Count; i++) if (Way[i].Act != "spring" && Way[i].At.DistanceSquaredTo(at) < Way[best].At.DistanceSquaredTo(at)) best = i; return best; }

    /// <summary>A save made on the way up: the highest landing under the player is the one a fall leads back to.</summary>
    public void TakeUp(Vector3 at) { foreach (var l in Landings) if (l.Y < at.Y + 1f && l.Y > Checkpoint.Y + 0.5f) Checkpoint = l; }

    /// <summary>Use pressed at the gate (tests).</summary>
    public void UseGate() => Talk.Start("a5m_gate");
}

// ============================================================================ Act 4: Overtime
/// <summary>v9.0 M5: Overtime, overtime_blockout.json (sc_4_07). Only if every priest but Cassius is dead.
///   Rhen at the Lumen Ring's bike line plays a4_overtime ("Ride." sets overtime). Use the hover bike: the race starts and
///   the Cult's cargo wagons set off from the village toward the city gate (WagonSpeed). The bike: forward speeds up to
///   BikeSpeed, back brakes, left and right steer; walls bounce it back. Stop a wagon with any power cast at it, or by
///   ramming it faster than RamSpeed; it goes in the ditch. Every wagon stopped: won (ws.overtime=won, a4_overtime_won).
///   A wagon reaching the gate line first offers the ride again (a4_overtime_again; 12/13 no-fail rule, Oriid card), and
///   letting it go is lost [Oriid via card - 17:20 - 12/02/2026: a district pays]. The end district's lamps
///   go dark in the Ring, ws.overtime_lost and ws.overtime_district are set, and a4_overtime_lost plays (the game thread's
///   end-of-talk hook starts the District Price).</summary>
public partial class OvertimeKit : ActKit
{
    public sealed class Wagon { public Node3D Body; public float S; public bool Stopped, Through; }
    public readonly List<Wagon> Wagons = new();
    /// <summary>The wagons' road, from the village to the gate line (world points).</summary>
    public readonly List<Vector3> Road = new();
    public float RoadLength { get; private set; }
    /// <summary>The district the road ends in: the game's DistrictPrice.OvertimeEndDistrict unless the file names one.</summary>
    public string EndsIn { get; private set; } = Remiris.Systems.DistrictPrice.OvertimeEndDistrict;
    public Vector3 BikeAt { get; private set; }
    public Vector3 RhenAt { get; private set; }
    public bool Riding { get; private set; }
    public bool Racing { get; private set; }
    public float Speed { get; private set; }
    public float Yaw { get; private set; }
    public float RaceTime { get; private set; }
    public string Result { get; private set; } = "";
    public int Bounces { get; private set; }
    public readonly List<CsgBox3D> Lamps = new();
    Node3D _bike;

    protected override void Build()
    {
        MakeTalk();
        const string path = BlockoutData.Folder + "overtime_blockout.json";
        int count = 3;
        if (FileAccess.FileExists(path))
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            if (doc.RootElement.TryGetProperty("overtime", out var ot))
            {
                if (ot.TryGetProperty("endsIn", out var e)) EndsIn = e.GetString();
                if (ot.TryGetProperty("wagons", out var w)) count = w.GetInt32();
            }
        }
        RhenAt = ObjAt("ot_rhen");
        Block("Rhen", RhenAt, new Vector3(0.6f, 1.8f, 0.6f), Mat("#8A6A4A", 0.2f), false);
        BikeAt = ObjAt("ot_bike");
        _bike = Block("HoverBike", BikeAt + Vector3.Up * 0.4f, new Vector3(1f, 0.6f, 2.4f), Copper, false);
        // obstacles
        foreach (var r in Level.Data.Rooms)
            foreach (var o in r.Objects.Where(o => o.Kind == "obstacle"))
                Block("Obstacle_" + o.Id, Level.World(r, o.Pos), o.Size ?? new Vector3(2, 1, 2), Bark);
        // the end district's lamps, far side of the Ring
        var lampsAt = ObjAt("ot_lamps");
        for (int i = 0; i < 7; i++) Lamps.Add(Block($"DistrictLamp_{i}", lampsAt + Level.GlobalBasis * new Vector3(-9f + i * 3f, 3f, 0), new Vector3(0.5f, 0.5f, 0.5f), Lit, false));
        var label = new Label3D { Name = "DistrictName", Text = EndsIn[..1].ToUpperInvariant() + EndsIn[1..], FontSize = 64, PixelSize = 0.01f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled };
        AddChild(label);
        label.GlobalPosition = lampsAt + Vector3.Up * 5f;
        label.Visible = Remiris.Core.DevFlag.On;   // v10 polish (12/09): no floating district names in a player's game
        // the road: the village's wagon start, back through every room's centre line, to the gate line
        var start = ObjAt("ot_wagons");
        var finish = ObjAt("ot_finish");
        Road.Add(start);
        foreach (var r in Level.Data.Rooms.Reverse<BlockoutData.Room>().Where(r => r.Id is not "ot_ring" and not "ot_gate"))
        {
            var a = Level.World(r, new Vector3(0, 0, r.L)); var b = Level.World(r, Vector3.Zero);
            if (Level.ToLocal(a).Z < Level.ToLocal(start).Z) Road.Add(a);
            Road.Add(b);
        }
        Road.Add(finish);
        for (int i = 1; i < Road.Count; i++) RoadLength += Road[i - 1].DistanceTo(Road[i]);
        for (int i = 0; i < count; i++)
        {
            var body = Block($"Wagon_{i}", start, new Vector3(2.4f, 2.2f, 4f), Sludge, true);
            var w = new Wagon { Body = body, S = -i * LevelTuning.WagonGap };
            Wagons.Add(w);
            int k = i;
            Add($"wagon_{i}", "wagon", start, 3f, (_, _) => StopWagon(k), body);
        }
        PlaceWagons();
        Yaw = Level.GlobalRotation.Y + Mathf.Pi;   // facing out of the Ring, up the road
    }

    /// <summary>A point on the road, <paramref name="s"/> metres from the village (clamped).</summary>
    public Vector3 RoadAt(float s)
    {
        s = Mathf.Clamp(s, 0f, RoadLength);
        for (int i = 1; i < Road.Count; i++)
        {
            float seg = Road[i - 1].DistanceTo(Road[i]);
            if (s <= seg) return Road[i - 1].Lerp(Road[i], seg < 0.001f ? 0f : s / seg);
            s -= seg;
        }
        return Road[^1];
    }

    void PlaceWagons()
    {
        foreach (var w in Wagons.Where(w => !w.Stopped))
        {
            var at = RoadAt(w.S);
            w.Body.GlobalPosition = at + Vector3.Up * 1.1f;
            Pieces.First(p => p.Node == w.Body).At = at;
        }
    }

    public bool StopWagon(int i)
    {
        if (!Racing || i < 0 || i >= Wagons.Count || Wagons[i].Stopped || Wagons[i].Through) return false;
        var w = Wagons[i];
        w.Stopped = true;
        w.Body.GlobalPosition += Level.GlobalBasis * new Vector3(4f, -0.6f, 0);
        w.Body.RotationDegrees = w.Body.RotationDegrees with { Z = 25f };
        Say(Wagons.Count(x => x.Stopped) == Wagons.Count ? "The last wagon goes over into the ditch." : "A wagon goes over into the ditch.");
        if (Wagons.All(x => x.Stopped)) Finish(true);
        return true;
    }

    /// <summary>Get on the bike (Use beside it). The wagons set off.</summary>
    public bool Mount()
    {
        if (Riding || Result != "" || !Near(BikeAt, LevelTuning.TalkReach)) return false;
        Riding = Racing = true;
        Speed = 0f;
        Put(BikeAt + Vector3.Up * LevelTuning.BikeHover);
        if (StartCassius()) { Say("The bike lifts under you. Out on the old road, the lights are going out one farm at a time."); return true; }
        Say("The bike lifts under you. Somewhere out on the old road, wagons are rolling.");
        return true;
    }

    /// <summary>One slice of riding: throttle -1..1 (back brakes), steer -1..1 (right is +). Tests call it.</summary>
    public Vector3 Ride(float throttle, float steer, float d)
    {
        if (!Riding) return PlayerAt;
        Speed = throttle > 0f ? Mathf.Min(LevelTuning.BikeSpeed, Speed + LevelTuning.BikeAccel * throttle * d)
              : throttle < 0f ? Mathf.Max(0f, Speed + LevelTuning.BikeBrake * throttle * d)
              : Mathf.Max(0f, Speed - LevelTuning.BikeDrag * d);
        Yaw -= steer * LevelTuning.BikeTurn * d;
        var fwd = new Vector3(-Mathf.Sin(Yaw), 0, -Mathf.Cos(Yaw));
        var from = PlayerAt;
        var to = from + fwd * Speed * d;
        if (IsInsideTree() && Speed > 0.1f)
        {
            using var q = PhysicsRayQueryParameters3D.Create(from + Vector3.Up * 0.3f, to + Vector3.Up * 0.3f + fwd * 1.2f);
            if (P != null && IsInstanceValid(P)) q.Exclude = new Godot.Collections.Array<Rid> { P.GetRid() };
            var hit = GetWorld3D().DirectSpaceState.IntersectRay(q);
            if (hit.Count > 0)
            {
                var wagon = Wagons.FindIndex(w => hit["collider"].AsGodotObject() == w.Body);
                if (CassiusWalks && hit["collider"].AsGodotObject() == Cassius && Speed >= LevelTuning.RamSpeed && BreakKneel()) { Speed *= 0.3f; to = from; }
                else if (wagon >= 0 && Speed >= LevelTuning.RamSpeed) StopWagon(wagon);
                else { Bounces++; Speed *= 0.3f; Yaw += Mathf.Pi; to = from; }
            }
        }
        if (Feet != null) Feet = to;
        else if (P != null && IsInstanceValid(P)) { P.Velocity = Vector3.Zero; P.GlobalPosition = to; P.Rotation = P.Rotation with { Y = Yaw }; }
        if (_bike != null) { _bike.GlobalPosition = to + Vector3.Down * 0.3f; _bike.Rotation = new Vector3(0, Yaw, 0); }
        return to;
    }

    void Finish(bool won)
    {
        if (Result != "") return;
        Racing = false;
        if (won)
        {
            Result = "won";
            WorldState.Set("overtime", Result);
            Say("Every wagon's in the ditch.");
            Talk.Start("a4_overtime_won");
            return;
        }
        // Cassius on the road (OvertimeCassius): his rites are the story's beat, so that loss stands as it was.
        if (CassiusWalks) { Lose(); return; }
        // 12/13 no-fail rule (Oriid card 12/13): a wagon at the gate offers the ride again before the district pays.
        Retries++;
        Say("A wagon reaches the gate. The gate guard hasn't opened it yet.");
        Talk.Start(AgainTalk);
    }

    public const string AgainTalk = "a4_overtime_again", AgainFlag = "overtime.again";
    /// <summary>How many times a wagon reached the gate and the ride was offered again.</summary>
    public int Retries { get; private set; }

    /// <summary>The player let it go: the wagon gets in and the end district pays (Oriid card 12/02).</summary>
    void Lose()
    {
        Result = "lost";
        WorldState.Set("overtime", Result);
        WorldState.Set("overtime_lost", 1);
        WorldState.Set("overtime_district", EndsIn);
        foreach (var l in Lamps) l.Material = Dead;
        Say("A wagon rolls in under the gate. Down in the city, " + EndsIn + "'s lamps go out.");
        Talk.Start("a4_overtime_lost");
    }

    /// <summary>Ride it again: the wagons go back to the village, the player stands by the bike.</summary>
    void Rerun()
    {
        Riding = Racing = false;
        Speed = 0f; RaceTime = 0f;
        Yaw = Level.GlobalRotation.Y + Mathf.Pi;
        for (int i = 0; i < Wagons.Count; i++)
        {
            var w = Wagons[i];
            w.S = -i * LevelTuning.WagonGap; w.Stopped = w.Through = false;
            w.Body.RotationDegrees = w.Body.RotationDegrees with { Z = 0f };
        }
        PlaceWagons();
        if (_bike != null) { _bike.GlobalPosition = BikeAt + Vector3.Up * 0.4f; _bike.Rotation = Vector3.Zero; }
        if (Feet != null) Feet = BikeAt;
        else Put(BikeAt);
        Say("Back at the bike. The wagons are rolling again from the village.");
    }

    protected override void Tick(float d)
    {
        Talk.Tick();
        if (Talk.Running) return;
        if (!StoryFlags.Has("overtime") && Result == "" && Near(RhenAt, LevelTuning.TalkReach)) { Talk.Start("a4_overtime"); return; }
        if (!Riding && UsePressed) Mount();
        if (Racing)
        {
            RaceTime += d;
            if (CassiusWalks) { CassiusTick(d); return; }
            foreach (var w in Wagons.Where(w => !w.Stopped))
            {
                w.S += LevelTuning.WagonSpeed * d;
                if (w.S >= RoadLength && !w.Through) { w.Through = true; Finish(false); }
            }
            PlaceWagons();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (!Riding || Feet != null || P == null || !IsInstanceValid(P)) return;
        float Axis(string neg, string pos) => (InputMap.HasAction(pos) && Input.IsActionPressed(pos) ? 1f : 0f) - (InputMap.HasAction(neg) && Input.IsActionPressed(neg) ? 1f : 0f);
        Ride(Axis(InputActions.MoveBack, InputActions.MoveForward), Axis(InputActions.MoveLeft, InputActions.MoveRight), (float)delta);
    }

    protected override void OnTalkEnded(string id)
    {
        if (id is "a4_overtime_won" or "a4_overtime_lost") Riding = false;
        if (id == AgainTalk)
        {
            if (StoryFlags.Has(AgainFlag)) { StoryFlags.Clear(AgainFlag); Rerun(); }
            else Lose();
        }
    }
}
