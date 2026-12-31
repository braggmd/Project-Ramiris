using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Story;
using Remiris.Tuning;

namespace Remiris.Levels;

/// <summary>v9.0 M5: the Festival escape beat script (data/levels/festival_blockout.json) as one walkable
/// grey-box course, so every beat can be played in order and the missing pieces exist before they move onto the built
/// plaza. The file places beats in words ("x=95, z=-5..-30"), so the placement table is here (Spots), in the file's frame:
/// metres from the Lumen pillar, +x east toward the Citadel, +z north. North is Godot -Z, as on the plaza (FestivalDressing).
/// The game thread keeps the order and distances when it moves the pieces onto lumen_ring_plaza.tscn.
///
/// Built and working here (status "Missing" or "Partial" in the file):
/// - origin_family: the player's origin space (WorldState "origin", the New Game pick), on the same spot off the east spoke:
///   family = the flat (8 x 6 x 3, one door, the parent); orphan = the Warrenrow shelter yard (open sky, the fountain,
///   three stalls with the rope stall third, the names wall by the gate, the shelter kid); escaped = the Dustveil hiding
///   room (5 x 5.5 x 2.4, one door, the tally wall with fifteen marks, the last one pale, nobody else). The move picture
///   shows after 5 s without moving; leaving raises DoorTalk("pro_origin_&lt;origin&gt;").
/// - ring_entry: a friend at x=40 shouts and runs to the halo stair.
/// - lamp_tender: the tender and a held-out wick; Use lights it (fest.wick.lit), the player's first fire.
/// - stall_tag: six stall roofs at 1.1 m, 2.5 m apart, three children at tag (one on a roof).
/// - bell_game: a bell on a 2.2 m post, a bowl of pebbles 6 m off, a guard who turns to look when it rings.
/// - crawl_gap: the gap under the dais front edge; entering it raises CrawlEntered, moving in it counts StillBreaks.
/// - hooded_alley: the cart crawl space (a hide spot); at x=32 a hand pulls the player in (HoodedPull) and a Thrall walks
///   past on a fixed path.
/// - lamp_row: ten south lamps go out one by one as the player enters; the north side stays lit. Darkness is real:
///   the course feeds the game's Perception.LightLevelAt while it is loaded. Two Thralls walk the lit side.
/// - bell_alley: a 2 m alley; the bell in a side niche on the lamp row (x=103, z=-3, story ruling); a rock on it walks
///   the Thrall at the alley mouth out and away from the route (WorldNoise "bell").
/// - grab_corner: the blind corner; one Thrall waits behind it and ScriptedGrab is raised for the built grab assist.
/// - the_spare: the pinned runner; hold Use 2 s on the frame (lift), Use on the satchel (take), or walk on (past).
///   Sets WorldState "heart.major.01" and StoryFlags fest.spare.&lt;choice&gt;.
/// - spine_street: a Handler, two Thralls, a rain barrel hide spot, a shadow path and a bell.
/// - citadel_stair: the corpse blade spot, a Pack Hunter and the stair; the top raises Completed.
/// Cutscenes, talks and the built grab stay with the game thread: this course raises events for them.</summary>
public partial class FestivalCourse : Node3D
{
    public Blockout Level;
    PlayerController P => Level?.Player;

    public sealed class BeatSpot
    {
        public BlockoutData.Beat Data;
        public Vector2 At;          // file frame (x east, z north)
        public float Radius;
        public bool Reached;
    }

    /// <summary>Where each beat sits (file frame) and how close counts as reaching it. From each beat's "where".</summary>
    public static readonly Dictionary<string, (Vector2 at, float radius)> Spots = new()
    {
        ["origin_family"] = (new(60f, 9f), 4f),      // "a family flat off the east spoke street, about 60 m from the pillar"
        ["ring_entry"] = (new(40f, 0f), 5f),         // "east spoke street into the plaza (from x=60 to x=30)"
        ["lamp_tender"] = (new(20f, 25f), 4f),       // "foot of the halo stair (x=20, z=25)"
        ["stall_tag"] = (new(0f, -22f), 8f),         // "stall rows south of the pillar (x=-10..15, z=-15..-30)"
        ["bell_game"] = (new(12f, -12f), 6f),        // "bell post by the stall rows (x=12, z=-12)"
        ["crawl_gap"] = (new(0f, 13f), 1.6f),        // "under the Dais front edge (x=0, z=12)"
        ["cascade_run"] = (new(20f, 0f), 6f),        // "plaza east half (x=0..40)"
        ["hooded_alley"] = (new(32f, -20f), 1.6f),   // "stall alley at x=30..40, z=-20"; the pull trigger is at x=32
        ["lamp_row"] = (new(42f, 0f), 5f),           // "east spoke street, x=40..90"
        ["bell_alley"] = (new(95f, -6f), 3f),        // "a narrow alley off the lamp row (x=95, z=-5..-30), 2 m wide"
        ["grab_corner"] = (new(95f, -28f), 2f),      // "blind corner at the alley's end (x=95, z=-30)"
        ["the_spare"] = (new(120f, -30f), 5f),       // "a collapsed stall on the cross street (x=120, z=-30)"
        ["spine_street"] = (new(132f, -31f), 5f),    // "the street up to the Citadel approach (x=130..220)"
        ["citadel_stair"] = (new(225f, -75f), 4f),   // "foot of the Citadel Spine stair (x=225, z=-75)"
    };

    /// <summary>Canon 12/03 (Oriid): the Citadel is a castle on a raised hill WEST of the plaza. The file frame keeps its
    /// numbers (+x toward the Citadel) and the course is mirrored onto the map: file +x runs world west.</summary>
    public const float Mirror = -1f;
    /// <summary>File frame (x toward the Citadel, y up, z north) to the course's local frame (north is -Z, Citadel west).</summary>
    public static Vector3 F(float x, float z, float y = 0f) => new(Mirror * x, y, -z);
    public Vector3 W(float x, float z, float y = 0f) => ToGlobal(F(x, z, y));
    /// <summary>A world point back to the file frame (x, z).</summary>
    public Vector2 Frame(Vector3 world) { var l = ToLocal(world); return new Vector2(Mirror * l.X, -l.Z); }

    public readonly List<BeatSpot> Beats = new();
    public event Action<string> BeatReached;
    public event Action<string> DoorTalk, CrawlEntered, HoodedPull, ScriptedGrab, SpareChosen, CutsceneCue;
    public event Action Completed;
    /// <summary>Sound pass 12/10: the attack has begun (the crawl gap's speech is where the Festival falls).</summary>
    public bool Attacked => Beats.FirstOrDefault(b => b.Data.Id == AttackBeat) is { Reached: true };
    public string NextBeat => Beats.FirstOrDefault(b => !b.Reached)?.Data.Id ?? "";
    public readonly Dictionary<string, Node3D> Pieces = new();
    public readonly List<EnemyAI> Foes = new();
    public bool SpawnFoes = true;

    // state the tests read
    public bool MovePromptShown { get; private set; }
    public bool WickLit { get; private set; }
    public int BellRings { get; private set; }
    public string LastBell { get; private set; } = "";
    public bool GuardLooked { get; private set; }
    public int StillBreaks { get; private set; }
    public bool Pulled { get; private set; }
    public bool Grabbed { get; private set; }
    public string Spare { get; private set; } = "";
    public float LiftHeld { get; private set; }
    public int LampsOut => _southLamps.Count(l => !l.Visible);
    public bool Done { get; private set; }
    /// <summary>The player's origin: family, orphan or escaped (WorldState "origin"; family when unset).</summary>
    public string Origin { get; private set; } = "family";
    public static readonly string[] Origins = { "family", "orphan", "escaped" };
    public int TallyMarks { get; private set; }
    /// <summary>Where the run starts: the origin's own start mark (OriginStarts), facing the door.</summary>
    public Vector3 Start => StartFor(Origin);
    public float StartYaw => YawFor(Origin);

    readonly List<OmniLight3D> _southLamps = new(), _northLamps = new();
    readonly List<(Node3D body, string id)> _bells = new();
    Node3D _friend, _guard, _wickLight, _frame, _satchel;
    EnemyAI _alleyThrall, _cornerThrall;
    float _idleT, _lampT, _friendT = -1f;
    bool _moved, _useWas, _rowStarted, _pullThrallOut, _seenFeet;
    /// <summary>The beat that starts the attack (the speech cutscene in the crawl gap): escape beats wait for it.</summary>
    public const string AttackBeat = "crawl_gap";
    /// <summary>12/16 audit job 10: the play beats the speech waits for (the lamp tender, the stall tag, the bell game).</summary>
    public static readonly string[] PlayBeats = { "lamp_tender", "stall_tag", "bell_game" };
    /// <summary>Off for a course built to test the escape alone.</summary>
    public static bool SpeechGate = true;
    public int PlayBeatsReached => Beats.Count(b => b.Reached && PlayBeats.Contains(b.Data.Id));
    /// <summary>The crawl gap does not start the speech yet. Never true when the course lacks the play beats, so nothing can strand.</summary>
    public bool SpeechGated => SpeechGate && !Attacked && PlayBeatsReached < Mathf.Min(Remiris.Shared.Constants.FestivalSpeechPlayBeats, Beats.Count(b => PlayBeats.Contains(b.Data.Id)));
    public int GateHints { get; private set; }
    float _gateHintT;
    /// <summary>[DRAFT - Claude] 12/31: the goal line follows the night. It could say "Get to the Festival" until the child was in the
    /// Citadel, because it waited for quests whose talks a player may walk past.</summary>
    public string GoalNow
    {
        get
        {
            string last = Beats.LastOrDefault(b => b.Reached)?.Data.Id ?? "";
            if (StairFightEnd.Length > 0) return "Climb the stair to the Citadel gate.";
            if (StairFighting || last == "citadel_stair") return "Fight the Pack Hunter on the stair. Guard just before it bites.";
            if (last == "the_spare" && Spare == "") return "A cult runner is pinned under the stall. Lift it, take the satchel, or walk past.";
            return last switch
            {
                "" or "origin_family" => "Get to the Festival before the horn.",
                "the_spare" or "spine_street" => "Run up the street to the Citadel stair.",
                "grab_corner" => "Keep going up the cross street, to the Citadel.",
                "bell_alley" => "Get through the narrow alley without being caught.",
                "lamp_row" => "Follow the lamp row away from the plaza. The dark side hides you.",
                "hooded_alley" => "Get out of the plaza, along the row of lamps.",
                "crawl_gap" or "cascade_run" => "Run from the grates. Hide in the alley behind the stalls.",
                _ => SpeechGated ? "Enjoy the Festival: the lamp tender, the stalls, the bell post."
                    : "Crawl under the front of the stage to see the speech.",
            };
        }
    }

    void GateHint(float d)
    {
        if ((_gateHintT -= d) > 0f) return;
        _gateHintT = Remiris.Shared.Constants.FestivalGateHintEvery;
        GateHints++;
        P?.Post($"Nothing is happening on the dais yet. See the Festival first: the lamp tender, the stalls, the bell post ({PlayBeatsReached}/{Remiris.Shared.Constants.FestivalSpeechPlayBeats}).");
    }
    Vector3 _lastFeet;
    Func<Vector3, float> _oldLight;

    // ------------------------------------------------------------------ materials
    static StandardMaterial3D M(string hex, float emit = 0f, float alpha = 1f)
    {
        var m = new StandardMaterial3D { AlbedoColor = new Color(hex) { A = alpha }, Roughness = 0.85f };
        if (alpha < 1f) m.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        if (emit > 0f) { m.EmissionEnabled = true; m.Emission = new Color(hex); m.EmissionEnergyMultiplier = emit; }
        return m;
    }
    static readonly StandardMaterial3D Stone = M("#7E776C"), Street = M("#5C5650"), Wall = M("#4A4038"), Wood = M("#6B4E33"), Iron = M(FestivalTuningLevels.IronAlbedo), BrassPave = M(FestivalTuningLevels.BrassPaving), Curb = M(FestivalTuningLevels.FlagCurb);
    static readonly StandardMaterial3D Canvas = M("#8E3A2E"), Brass = M("#C9A24A", 0.4f), Npc = M("#C9B48A"), Friend = M("#5E9A6A"), Guard = M("#1F2B4A"),
        Mark = M("#F2C26B", 0.6f, 0.45f), Shadow = M("#1A1A22", 0f, 0.5f);

    public static FestivalCourse Make(Blockout b)
    {
        var c = new FestivalCourse { Name = "FestivalCourse", Level = b, SpawnFoes = b.SpawnFoes };
        b.AddChild(c);
        c.Build();
        return c;
    }

    // ------------------------------------------------------------------ helpers
    CsgBox3D Box(Node parent, string name, Vector3 local, Vector3 size, Material mat, bool collide = true)
    {
        var b = new CsgBox3D { Name = name, Size = size, Material = mat, UseCollision = collide };
        parent.AddChild(b);
        b.Position = local;
        return b;
    }
    /// <summary>A box by its file-frame footprint: x0..x1 east, z0..z1 north, y0..y1 up.</summary>
    CsgBox3D Span(Node parent, string name, float x0, float x1, float z0, float z1, float y0, float y1, Material mat, bool collide = true) =>
        Box(parent, name, F((x0 + x1) * 0.5f, (z0 + z1) * 0.5f, (y0 + y1) * 0.5f), new Vector3(Mathf.Abs(x1 - x0), y1 - y0, Mathf.Abs(z1 - z0)), mat, collide);
    /// <summary>A 0.06 m brass joint on the paving. Along X when z1 is omitted, else along Z.</summary>
    void BrassSeam(Node geo, string name, float x0, float x1, float z, float z1 = float.NaN)
    {
        float w = FestivalTuningLevels.BrassLineWidth;
        if (float.IsNaN(z1)) Span(geo, name, x0, x1, z - w * 0.5f, z + w * 0.5f, 0.001f, 0.02f, BrassPave, false);
        else Span(geo, name, x0 - w * 0.5f, x0 + w * 0.5f, z, z1, 0.001f, 0.02f, BrassPave, false);
    }
    Node3D Piece(string id, string kind, Vector3 local, string beat)
    {
        var n = new Node3D { Name = "Piece_" + id };
        AddChild(n);
        n.Position = local;
        n.SetMeta("id", id); n.SetMeta("kind", kind); n.SetMeta("beat", beat);
        n.AddToGroup("blockout_obj");
        Pieces[id] = n;
        if (Blockout.ShowLabels) n.AddChild(new Label3D { Text = $"{id}\n{kind}", FontSize = 24, PixelSize = 0.006f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Position = Vector3.Up * 2.4f });
        return n;
    }
    Node3D Person(string id, string beat, float x, float z, Material mat, float h = 1.75f, float y = 0f)
    {
        var n = Piece(id, "npc", F(x, z, y), beat);
        var c = new CsgCylinder3D { Name = "Body", Radius = h * 0.17f, Height = h, Sides = 10, Material = mat, UseCollision = true };
        n.AddChild(c);
        c.Position = Vector3.Up * h * 0.5f;
        DressPerson(n, id, h);   // v10 art: a body in place of the cylinder (FestivalPeople.cs)
        return n;
    }
    OmniLight3D Lamp(Node parent, string name, float x, float z, string hex = "#FFB866")
    {
        Span(parent, name + "Post", x - 0.08f, x + 0.08f, z - 0.08f, z + 0.08f, 0f, 3.2f, Wall, false);
        var headMat = new StandardMaterial3D { AlbedoColor = new Color(FestivalTuningLevels.LampHead), EmissionEnabled = true, Emission = new Color(FestivalTuningLevels.LampHead), EmissionEnergyMultiplier = 4f };
        var head = new MeshInstance3D { Name = name + "Head", Mesh = new SphereMesh { Radius = 0.18f, Height = 0.36f }, MaterialOverride = headMat };
        parent.AddChild(head);
        head.Position = F(x, z, 3.25f);
        var fin = new MeshInstance3D { Name = name + "Finial", Mesh = new CylinderMesh { TopRadius = 0.015f, BottomRadius = 0.04f, Height = 0.12f }, MaterialOverride = Iron, Position = new Vector3(0, 0.28f, 0) };
        head.AddChild(fin);
        var l = new OmniLight3D { Name = name, LightColor = new Color(FestivalTuningLevels.LampColor), LightEnergy = LiveTuning.Get("festival.lamp_energy", FestivalTuningLevels.LampEnergy), OmniRange = LiveTuning.Get("festival.lamp_range", FestivalTuningLevels.LampLightRange) };
        parent.AddChild(l);
        l.Position = F(x, z, 3.3f);
        DressLamp(parent, name, l);   // v10 art: the kit's lamp post
        return l;
    }
    Node3D Bell(string id, string beat, float x, float z, float y)
    {
        var n = Piece(id, "bell", F(x, z, y), beat);
        var body = new StaticBody3D { Name = "Bell" };
        n.AddChild(body);
        body.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = 0.28f } });
        body.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.28f, Height = 0.5f }, MaterialOverride = Brass });
        _bells.Add((n, id));
        return n;
    }
    HideSpot Hide(string name, float x, float z, string kind, float radius)
    {
        var h = new HideSpot { Name = name, Kind = kind, Radius = radius };
        AddChild(h);
        h.Position = F(x, z);
        return h;
    }
    EnemyAI Foe(string def, string tag, float x, float z, float faceDeg, params Vector2[] loop)
    {
        if (!SpawnFoes && tag != "stair_pack") return null;   // 12/16: the stair's beast comes even when the course's foes are off
        var feet = W(x, z, 0.05f);
        var e = EnemyAI.Spawn(this, def, feet, Mathf.DegToRad(Mirror * faceDeg) + GlobalRotation.Y, loop.Length > 0 ? loop.Select(p => W(p.X, p.Y, 0.05f)) : null, "festival:" + tag);
        Foes.Add(e);
        return e;
    }

    // ------------------------------------------------------------------ build
    void Build()
    {
        foreach (var b in Level.Data.Beats)
        {
            var (at, rad) = Spots.TryGetValue(b.Id, out var s) ? s : (Vector2.Zero, 3f);
            if (!Spots.ContainsKey(b.Id)) Level.Data.Errors.Add($"festival: no spot for beat \"{b.Id}\" (add it to FestivalCourse.Spots)");
            Beats.Add(new BeatSpot { Data = b, At = at, Radius = rad });
        }
        var geo = new Node3D { Name = "Ground" };
        AddChild(geo);
        // the plaza: a 50 m disc round the Lumen pillar, the dais north of it
        var plaza = new CsgCylinder3D { Name = "Plaza", Radius = 50f, Height = 0.5f, Sides = 48, Material = Stone, UseCollision = true };
        geo.AddChild(plaza);
        plaza.Position = Vector3.Down * 0.25f;
        var pillar = new CsgCylinder3D { Name = "LumenPillar", Radius = 1.5f, Height = 14f, Sides = 16, Material = M("#E8D9A8", 0.5f), UseCollision = true };
        geo.AddChild(pillar);
        pillar.Position = Vector3.Up * 7f;
        // streets: the east spoke (x 45..100, z -5..5), the cross street (x 96..134, z -34..-26), the spine (to the stair)
        Span(geo, "EastSpoke", 45f, 100f, -5f, 5f, -0.5f, 0f, Street);
        float curb = FestivalTuningLevels.FlagCurbH;
        Span(geo, "EastCurbN", 45f, 100f, 5f - curb * 0.5f, 5f + curb * 0.5f, 0f, curb, Curb, false);
        Span(geo, "EastCurbS", 45f, 100f, -5f - curb * 0.5f, -5f + curb * 0.5f, 0f, curb, Curb, false);
        BrassSeam(geo, "EastSpokeBrass0", 45f, 100f, -2f);
        BrassSeam(geo, "EastSpokeBrass1", 45f, 100f, 2f);
        BrassSeam(geo, "PlazaBrassE", 3f, 22f, 0f);
        BrassSeam(geo, "PlazaBrassW", -22f, -3f, 0f);
        BrassSeam(geo, "PlazaBrassN", 0f, 0f, 3f, 22f);
        BrassSeam(geo, "PlazaBrassS", 0f, 0f, -22f, -3f);
        Span(geo, "CrossStreet", 96f, 136f, -34f, -26f, -0.5f, 0f, Street);
        var spine = new CsgBox3D { Name = "SpineStreet", Size = new Vector3(8f, 0.5f, 0f), Material = Street, UseCollision = true };
        {
            var a = F(132f, -30f, -0.25f); var b2 = F(222f, -75f, -0.25f);
            spine.Size = new Vector3(8f, 0.5f, a.DistanceTo(b2) + 4f);
            geo.AddChild(spine);
            spine.Transform = new Transform3D(Basis.LookingAt((b2 - a).Normalized(), Vector3.Up), (a + b2) * 0.5f);
        }
        var o = WorldState.Get("origin");
        Origin = Array.IndexOf(Origins, o) >= 0 ? o : "family";
        switch (Origin)
        {
            case "orphan": BuildOrphan(geo); break;
            case "escaped": BuildEscaped(geo); break;
            default: BuildFamily(geo); break;
        }
        // ring entry: the friend who races to the lamps
        _friend = Person("ring_friend", "ring_entry", 40f, 2f, Friend, 1.1f);
        BuildPlaza(geo);
        BuildPlay(geo);   // traversal lane 12/10: the kids' play corner (FestivalPlay.cs)
        BuildHoodedAlley(geo);
        BuildLampRow(geo);
        BuildBellAlley(geo);
        BuildSpare(geo);
        BuildSpine(geo);
        if (!System.Linq.Enumerable.Contains(OS.GetCmdlineUserArgs(), "--no-festival-houses")) BuildStreets(geo);   // v10 art: houses along the escape's streets (FestivalStreets.cs); --no-festival-houses to compare
        BuildStages(geo);
        BuildEvents(geo);
        BuildUnderfloor(geo);   // festival scenes lane 12/11: ground under the whole course (FestivalFolk.cs)
        DressRooms(geo);   // v10 art: the start rooms, the plaza stalls and the gate room (FestivalRooms.cs)
        foreach (var b in Beats)
        {
            var mark = Piece("beat_" + b.Data.Id, "beat", F(b.At.X, b.At.Y, 0.02f), b.Data.Id);
            mark.AddChild(new MeshInstance3D { Name = "Ring", Mesh = new TorusMesh { InnerRadius = b.Radius - 0.08f, OuterRadius = b.Radius }, MaterialOverride = Mark, Visible = Blockout.ShowLabels });
        }
    }

    void BuildFamily(Node geo)
    {
        // the flat: 8 m along the street (x 56..64), 6 m deep (z 6..12), 3 m high, one door in the south wall onto the street
        Span(geo, "FlatFloor", 56f, 64f, 5f, 12f, -0.5f, 0f, Wood);
        Span(geo, "FlatWallN", 55.75f, 64.25f, 12f, 12.25f, 0f, 3f, Wall);
        Span(geo, "FlatWallW", 55.75f, 56f, 5.75f, 12.25f, 0f, 3f, Wall);
        Span(geo, "FlatWallE", 64f, 64.25f, 5.75f, 12.25f, 0f, 3f, Wall);
        Span(geo, "FlatWallS_L", 55.75f, 59.4f, 5.75f, 6f, 0f, 3f, Wall);
        Span(geo, "FlatWallS_R", 60.6f, 64.25f, 5.75f, 6f, 0f, 3f, Wall);
        Span(geo, "FlatRoof", 55.75f, 64.25f, 5.75f, 12.25f, 3f, 3.25f, Wall);
        Span(geo, "FlatTable", 61.5f, 63f, 9.5f, 11f, 0f, 0.8f, Wood);
        Piece("family_door", "door_talk", F(60f, 6f), "origin_family");
        Person("parent", "origin_family", 59f, 7.2f, Npc);
        geo.GetParent<Node3D>().AddChild(new OmniLight3D { Name = "FlatLight", Position = F(60f, 9f, 2.6f), LightColor = new Color(Remiris.Art.LightPalette.Lamp), OmniRange = 7f });
    }

    void BuildOrphan(Node geo)
    {
        // the Warrenrow shelter yard: 12 x 9 m, open to the sky, 2.4 m walls, a gate in the south wall onto the street
        Span(geo, "YardFloor", 54f, 66f, 5f, 14f, -0.5f, 0f, Stone);
        Span(geo, "YardWallN", 53.75f, 66.25f, 14f, 14.25f, 0f, 2.4f, Wall);
        Span(geo, "YardWallW", 53.75f, 54f, 5.75f, 14.25f, 0f, 2.4f, Wall);
        Span(geo, "YardWallE", 66f, 66.25f, 5.75f, 14.25f, 0f, 2.4f, Wall);
        Span(geo, "YardWallS_L", 53.75f, 59.2f, 5.75f, 6f, 0f, 2.4f, Wall);
        Span(geo, "YardWallS_R", 60.8f, 66.25f, 5.75f, 6f, 0f, 2.4f, Wall);
        // the fountain in the middle, and three stalls counted from it along the east wall: the rope stall is the third
        var fountain = new CsgCylinder3D { Name = "Fountain", Radius = 1.1f, Height = 0.7f, Sides = 16, Material = Stone, UseCollision = true };
        geo.AddChild(fountain);
        fountain.Position = F(58f, 10f, 0.35f);
        for (int i = 0; i < 3; i++)
        {
            float z = 12.5f - i * 2.4f;
            Span(geo, $"YardStall_{i}", 63.6f, 65.8f, z - 0.9f, z + 0.9f, 0f, 1.1f, i == 2 ? Canvas : Wood);
        }
        Span(geo, "RopePost", 63.3f, 63.5f, 7.4f, 7.6f, 0f, 1.8f, Wood, false);
        Piece("rope_stall", "rope_stall", F(63f, 7.7f), "origin_family");
        // the names on the wall by the gate (those who did not make the stair)
        Span(geo, "NamesWall", 56f, 58.8f, 6f, 6.1f, 0.6f, 1.9f, M("#8A7E68"), false);
        Piece("names_wall", "names_wall", F(57.4f, 6.4f, 1.2f), "origin_family");
        Piece("orphan_gate", "door_talk", F(60f, 6f), "origin_family");
        Person("shelter_kid", "origin_family", 61f, 8f, Npc, 1.3f);
        geo.GetParent<Node3D>().AddChild(new OmniLight3D { Name = "YardLight", Position = F(60f, 10f, 3.2f), LightColor = new Color(Remiris.Art.LightPalette.Lamp), OmniRange = 9f });
    }

    void BuildEscaped(Node geo)
    {
        // the Dustveil hiding room: 5 x 5.5 m, 2.4 m high, one door in the south wall, no one else
        Span(geo, "HideFloor", 57.5f, 62.5f, 5f, 11.5f, -0.5f, 0f, Wood);
        Span(geo, "HideWallN", 57.25f, 62.75f, 11.5f, 11.75f, 0f, 2.4f, Wall);
        Span(geo, "HideWallW", 57.25f, 57.5f, 5.75f, 11.75f, 0f, 2.4f, Wall);
        Span(geo, "HideWallE", 62.5f, 62.75f, 5.75f, 11.75f, 0f, 2.4f, Wall);
        Span(geo, "HideWallS_L", 57.25f, 59.4f, 5.75f, 6f, 0f, 2.4f, Wall);
        Span(geo, "HideWallS_R", 60.6f, 62.75f, 5.75f, 6f, 0f, 2.4f, Wall);
        Span(geo, "HideRoof", 57.25f, 62.75f, 5.75f, 11.75f, 2.4f, 2.65f, Wall);
        Span(geo, "HideBedroll", 57.7f, 58.7f, 9f, 11.2f, 0f, 0.15f, Canvas);
        // the tally beside the door, on the inside of the south wall: fourteen marks and a fifteenth, still pale
        var dark = M("#2A231C"); var pale = M("#D8CDB4", 0.2f);
        TallyMarks = 15;
        for (int i = 0; i < TallyMarks; i++)
        {
            float x = 61f + i % 5 * 0.12f + i / 5 * 0.4f;
            Span(geo, $"Tally_{i}", x, x + 0.03f, 6f, 6.04f, 1.0f, 1.35f, i == TallyMarks - 1 ? pale : dark, false);
        }
        Piece("tally_wall", "tally", F(61.6f, 6.4f, 1.2f), "origin_family");
        Piece("escaped_door", "door_talk", F(60f, 6f), "origin_family");
        geo.GetParent<Node3D>().AddChild(new OmniLight3D { Name = "HideLight", Position = F(59f, 9f, 2.1f), LightColor = new Color("#9AB0C8"), LightEnergy = 0.5f, OmniRange = 5f });
    }

    void BuildPlaza(Node geo)
    {
        // the halo stair foot, the lamp tender and the wick
        Span(geo, "HaloStairStep", 18f, 22f, 26.5f, 29f, 0f, 0.4f, Stone);
        Person("lamp_tender", "lamp_tender", 21f, 25f, Npc);
        var wick = Piece("wick", "wick", F(20.2f, 24.6f, 1.1f), "lamp_tender");
        Box(wick, "Wick", Vector3.Zero, new Vector3(0.06f, 0.5f, 0.06f), Wood, false);
        _wickLight = new OmniLight3D { Name = "Flame", LightColor = new Color(Remiris.Art.LightPalette.Lamp), LightEnergy = 1.2f, OmniRange = 4f, Visible = false, Position = Vector3.Up * 0.3f };
        wick.AddChild(_wickLight);
        // stall rows south of the pillar: six canvas roofs at child-ledge height (1.1 m), 2.5 m apart centre to centre
        for (int i = 0; i < 6; i++)
        {
            float x = -10f + i * 2.5f, z = -22f;
            var roof = Span(geo, $"StallRoof{i}", x - 1f, x + 1f, z - 1f, z + 1f, 1.0f, 1.1f, Canvas);
            roof.SetMeta("stall_roof", true);
            Pieces[$"stall_roof_{i}"] = roof;
            Span(geo, $"StallCounter{i}", x - 0.9f, x + 0.9f, z - 0.9f, z - 0.6f, 0f, 0.9f, Wood, true);
        }
        Person("tag_child_0", "stall_tag", -8f, -19f, Friend, 1.1f);
        Person("tag_child_1", "stall_tag", -3f, -25f, Friend, 1.1f);
        Person("tag_child_2", "stall_tag", -2.5f, -22f, Friend, 1.1f, 1.1f);   // already on a roof
        // the bell game: bell 2.2 m up on a post, pebbles in a bowl 6 m off, a guard who looks over
        Span(geo, "BellPost", 11.9f, 12.1f, -12.1f, -11.9f, 0f, 2.6f, Wood);
        Bell("plaza_bell", "bell_game", 12f, -12.35f, 2.2f);
        Span(geo, "PebbleBowl", 5.6f, 6.4f, -12.4f, -11.6f, 0f, 0.5f, Wood);
        for (int i = 0; i < 3; i++) { var r = RockPickup.Make(F(6f + (i - 1) * 0.18f, -12f, 0.6f), 300 + i); AddChild(r); }
        _guard = Person("plaza_guard", "bell_game", 18f, -12f, Guard, 1.85f);
        // the dais: front edge at z=12, a 3 x 0.8 x 2 m crawl space under it (the speech cutscene starts on entry)
        var dais = Span(geo, "Dais", -6f, 6f, 12f, 20f, 0f, 1.4f, Stone);
        var gap = new CsgBox3D { Name = "CrawlGap", Operation = CsgShape3D.OperationEnum.Subtraction, Size = new Vector3(3f, 0.8f, 2f) };
        dais.AddChild(gap);
        gap.Position = new Vector3(0f, -0.7f + 0.4f, 3f);   // dais centre z=16 (north); the gap spans z 12..14, y 0..0.8
        Piece("crawl_gap", "crawl_space", F(0f, 13f), "crawl_gap");
        // the cascade run: built grates (markers) and the first Thrall's spot
        foreach (var (x, z, i) in new[] { (10f, 2f, 0), (22f, 6f, 1), (30f, -4f, 2) })
        {
            Span(geo, $"Grate{i}", x - 1f, x + 1f, z - 1f, z + 1f, 0f, 0.03f, Shadow, false);
            // 12/09 (RAM-57a): a burst grate throws cold light upward, never the Lumen hue
            geo.GetParent<Node3D>().AddChild(new OmniLight3D { Name = $"GrateLight{i}", Position = F(x, z, 0.25f), LightColor = new Color(Remiris.Art.LightPalette.Grate), LightEnergy = 0.55f, OmniRange = 4.5f });
        }
        Piece("cascade_thrall_turn", "scripted_turn", F(20f, 0f), "cascade_run");
    }

    void BuildHoodedAlley(Node geo)
    {
        // between the stall backs (z -18.5) and a wall (z -21.5), x 28..42; the cart at x=35 with the crawl space under it
        Span(geo, "StallBacks", 28f, 42f, -18.5f, -18.2f, 0f, 2.2f, Wood);
        Span(geo, "AlleyWall", 28f, 42f, -21.8f, -21.5f, 0f, 3.5f, Wall);
        Span(geo, "CartDeck", 34f, 36f, -20.75f, -19.25f, 0.8f, 1.0f, Wood);
        foreach (var (x, z) in new[] { (34.1f, -20.65f), (35.9f, -20.65f), (34.1f, -19.35f), (35.9f, -19.35f) })
            Span(geo, "CartWheel", x - 0.06f, x + 0.06f, z - 0.06f, z + 0.06f, 0f, 0.8f, Wood, false);
        Hide("CartHide", 35f, -20f, "cart", 1.0f);
        Piece("hooded_pull", "trigger", F(32f, -20f), "hooded_alley");
    }

    void BuildLampRow(Node geo)
    {
        for (int i = 0; i < 10; i++)
        {
            float x = 40f + i * 5.5f;
            _southLamps.Add(Lamp(geo, $"SouthLamp{i}", x, -4.4f));
            _northLamps.Add(Lamp(geo, $"NorthLamp{i}", x + 2.7f, 4.4f));
        }
        Piece("shadow_path", "path", F(65f, -3f), "lamp_row");
        Piece("lit_path", "path", F(65f, 3f), "lamp_row");
        // the course's light: lit inside any visible lamp's pool, dark elsewhere on the streets (the plaza stays lit)
        _oldLight = Perception.LightLevelAt;
        Perception.LightLevelAt = LightAt;
    }

    void BuildBellAlley(Node geo)
    {
        // a 2 m alley south off the lamp row at x=95 (x 94..96), z -5..-30; the far wall holds the bell; at the end it turns
        // east, round a blind corner, onto the cross street
        Span(geo, "BellAlleyFloor", 94f, 96f, -31f, -5f, -0.5f, 0f, Street);
        Span(geo, "BellAlleyWallW", 93.7f, 94f, -31.5f, -5f, 0f, 4f, Wall);
        Span(geo, "BellAlleyWallE", 96f, 96.3f, -26f, -5f, 0f, 4f, Wall);
        Span(geo, "BellAlleyEnd", 93.7f, 96.3f, -31.8f, -31.5f, 0f, 4f, Wall);
        Span(geo, "CornerBlock", 96.3f, 99f, -26f, -25.7f, 0f, 4f, Wall);   // the corner the camera cannot see round
        // story thread ruling (12/02/2026): the bell is in a side niche on the lamp row, 8 m past the alley mouth, off the
        // player's line; ringing it walks the Thrall out of the alley and away from the route
        Span(geo, "BellNiche", 102f, 104f, -5.6f, -5.3f, 0f, 3.2f, Wall);
        Bell("alley_bell", "bell_alley", 103f, -3f, 2.2f);
        Piece("grab_corner", "scripted_grab", F(97.5f, -29f), "grab_corner");
    }

    void BuildSpare(Node geo)
    {
        // the collapsed stall frame with the Cult runner under it, and the satchel beside him
        _frame = Piece("spare_frame", "lift", F(120f, -30f), "the_spare");
        Box(_frame, "Frame", new Vector3(0, 0.35f, 0), new Vector3(2.4f, 0.12f, 1.2f), Wood, true).RotationDegrees = new Vector3(0, 0, 12f);
        Person("cult_runner", "the_spare", 120.4f, -30.6f, M("#6B3A2A"), 0.5f);   // pinned: drawn lying down
        _satchel = Piece("spare_satchel", "take", F(118.6f, -29.2f, 0.15f), "the_spare");
        Box(_satchel, "Satchel", Vector3.Zero, new Vector3(0.4f, 0.3f, 0.2f), M("#8A6A3A"), false);
    }

    void BuildSpine(Node geo)
    {
        Hide("RainBarrel", 160f, -43f, "barrel", 1.1f);
        var barrel = new CsgCylinder3D { Name = "Barrel", Radius = 0.45f, Height = 1.1f, Sides = 10, Material = Wood, UseCollision = true };
        geo.AddChild(barrel);
        barrel.Position = F(160.8f, -43.6f, 0.55f);
        Piece("spine_shadow", "path", F(175f, -48f), "spine_street");
        Span(geo, "SpineBellPost", 189.9f, 190.1f, -57.6f, -57.4f, 0f, 2.6f, Wood);
        Bell("spine_bell", "spine_street", 190f, -57.8f, 2.2f);
        for (int i = 0; i < 4; i++) Lamp(geo, $"SpineLamp{i}", 140f + i * 22f, -34f - i * 11f + 4.5f);
        // the Citadel Spine stair: five steps up east from x=222
        for (int i = 0; i < 6; i++) Span(geo, $"SpineStair{i}", 222f + i * 0.8f, 230f, -79f, -71f, -0.5f, 0.35f * (i + 1), Stone);
        Piece("corpse_blade", "pickup", F(224f, -73.5f, 0.1f), "citadel_stair");
        Piece("cs_p_citadel_stair", "cutscene", F(229f, -75f, 2.1f), "citadel_stair");
        BuildCitadel(geo);
    }

    /// <summary>Canon 12/03 (Oriid, 06:57 12/02): the Citadel is a big castle on a raised hill west of the plaza, a bit north,
    /// looking over the Ring. Backdrop massing only [DRAFT - Claude]: the climb from the stair is a cutscene, so the hill has
    /// no collision. Art reference: Oriid's own 3D build.</summary>
    void BuildCitadel(Node geo)
    {
        var hillAt = new Vector2(310f, -110f);
        const float hillH = 38f, top = hillH;
        var hill = new CsgCylinder3D { Name = "CitadelHill", Radius = 72f, Height = hillH, Sides = 28, Cone = false, Material = M("#5F6A4E"), UseCollision = false };
        geo.AddChild(hill);
        hill.Position = F(hillAt.X, hillAt.Y, hillH * 0.5f);
        var cap = new CsgCylinder3D { Name = "CitadelHillCrown", Radius = 55f, Height = 6f, Sides = 28, Material = M("#6E6A5E"), UseCollision = false };
        geo.AddChild(cap);
        cap.Position = F(hillAt.X, hillAt.Y, top + 3f);
        // the road up the hill face, toward the stair
        Span(geo, "CitadelRamp", 232f, 262f, -82f, -74f, 0f, 1.2f, Stone, false);
        var curtain = new CsgCylinder3D { Name = "CitadelCurtain", Radius = 48f, Height = 14f, Sides = 8, Material = M("#9A9284"), UseCollision = false };
        geo.AddChild(curtain);
        curtain.Position = F(hillAt.X, hillAt.Y, top + 6f + 7f);
        curtain.AddChild(new CsgCylinder3D { Name = "Inner", Operation = CsgShape3D.OperationEnum.Subtraction, Radius = 45f, Height = 16f, Sides = 8 });
        for (int i = 0; i < 8; i++)
        {
            float a = Mathf.Tau * i / 8f + Mathf.Pi / 8f;
            var t = new CsgCylinder3D { Name = $"CitadelTower{i}", Radius = 5f, Height = 24f, Sides = 12, Material = M("#A39A8A"), UseCollision = false };
            geo.AddChild(t);
            t.Position = F(hillAt.X + Mathf.Cos(a) * 48f, hillAt.Y + Mathf.Sin(a) * 48f, top + 6f + 12f);
        }
        Span(geo, "CitadelKeep", hillAt.X - 14f, hillAt.X + 14f, hillAt.Y - 12f, hillAt.Y + 12f, top + 6f, top + 46f, M("#B0A796"), false);
        var spire = new CsgCylinder3D { Name = "CitadelSpire", Radius = 6f, Height = 30f, Sides = 12, Cone = true, Material = M("#5A4A3A"), UseCollision = false };
        geo.AddChild(spire);
        spire.Position = F(hillAt.X, hillAt.Y, top + 46f + 15f);
        var lit = new OmniLight3D { Name = "CitadelWindows", LightColor = new Color(Remiris.Art.LightPalette.Window), OmniRange = 40f, LightEnergy = 2f };
        geo.AddChild(lit);
        lit.Position = F(hillAt.X - 16f, hillAt.Y, top + 30f);
        // v9 art swap: the proxy castle over the massing (gate toward the stair, east)
        var grey = new System.Collections.Generic.List<GeometryInstance3D> { curtain, spire };
        foreach (var n in geo.FindChildren("Citadel*", "", false, false))
            if (n is GeometryInstance3D g && n.Name != "CitadelHill" && n.Name != "CitadelRamp") grey.Add(g);
        if (Remiris.Art.ProxyLevel.Citadel(geo as Node3D, F(hillAt.X, hillAt.Y, top + 6f), 100f, grey) is Node3D castle)
            castle.Rotation = new Vector3(0f, Mirror * -Mathf.Pi * 0.5f, 0f);
    }

    // ------------------------------------------------------------------ play
    /// <summary>The Festival course in play, if one is (Oriid 12/09: the Festival is played alone; co-op opens at Lockdown).</summary>
    public static FestivalCourse Live { get; private set; }

    public override void _Ready()
    {
        Live = this;
        if (GetNodeOrNull<WorldEnvironment>("WorldEnvironment") == null) FestivalTuningLevels.AttachNight(this);
        if (SpawnFoes) CallDeferred(MethodName.SpawnAll);
        else if (StairFightOn && IsInstanceValid(P)) CallDeferred(MethodName.SpawnStair);   // 12/16: New Game builds the course without its stealth foes; the stair fight still needs its beast
        if (IsInstanceValid(P)) P.SetChildMode(true);
        WorldNoise.Emitted += OnNoise;
        Dialogue.Ended += OnDialogueEnded;
        RegisterInTree();
    }

    public override void _ExitTree()
    {
        if (Live == this) Live = null;
        Talk?.Abort();   // 12/11 audit: no card left up when the course is freed mid-talk
        if (_foesFrozen) { _foesFrozen = false; foreach (var e in Foes) if (IsInstanceValid(e)) e.Freeze_(false); }
        SetFolkPrompt("");
        UnregisterStages();
        Dialogue.Ended -= OnDialogueEnded;
        WorldNoise.Emitted -= OnNoise;
        if (_oldLight != null && Perception.LightLevelAt == LightAt) Perception.LightLevelAt = _oldLight;
    }

    void SpawnAll()
    {
        // lamp row: two Thralls on the lit (north) side
        Foe("thrall", "row_a", 55f, 3f, 90f, new(48f, 3f), new(80f, 3f));
        Foe("thrall", "row_b", 75f, 3f, -90f, new(85f, 3f), new(58f, 3f));
        // bell alley: one Thrall in the mouth, facing in (south)
        _alleyThrall = Foe("thrall", "alley_mouth", 95f, -6.5f, 0f);
        // grab corner: one Thrall round the corner, out of the camera's sight
        _cornerThrall = Foe("thrall_warden", "corner", 98f, -29.5f, 90f);
        // spine street: a Handler and two Thralls
        Foe("handler", "spine_handler", 170f, -48f, 0f, new(160f, -40f), new(185f, -55f));
        Foe("thrall", "spine_a", 150f, -38f, 0f, new(145f, -35f), new(165f, -46f));
        Foe("thrall", "spine_b", 200f, -63f, 0f, new(195f, -60f), new(212f, -70f));
        SpawnStair();
    }

    /// <summary>The stair: one Pack Hunter (the Prologue's first fight). Spawned even when the course's other foes are off.</summary>
    void SpawnStair()
    {
        if (_stairPack != null && IsInstanceValid(_stairPack)) return;
        _stairPack = Foe("thrall_pack", "stair_pack", 223f, -72f, -90f);
    }

    /// <summary>Lit (1) inside a visible lamp's pool or on the plaza, 0 on a dark street.</summary>
    public float LightAt(Vector3 world)
    {
        var f = Frame(world);
        if (f.Length() < 48f) return 1f;
        foreach (var l in _southLamps.Concat(_northLamps))
            if (l.Visible && IsInstanceValid(l) && (l.GlobalPosition with { Y = world.Y }).DistanceTo(world) <= FestivalTuningLevels.LitRadius) return 1f;
        return 0f;
    }

    void OnNoise(WorldNoise.NoiseEvent e)
    {
        if (e.Kind != "rock") return;
        bool rang = false;
        foreach (var (body, id) in _bells)
            if (IsInstanceValid(body) && body.GlobalPosition.DistanceTo(e.At) <= FestivalTuningLevels.BellHitReach) { Ring(id); rang = true; }
        if (!rang)   // 12/09 coaching reader: a rock that lands near a bell without ringing it is a try that failed
            foreach (var (body, id) in _bells)
                if (IsInstanceValid(body) && body.GlobalPosition.DistanceTo(e.At) <= CoachMissReach) Remiris.Systems.Coaching.Failed(id == "alley_bell" ? "lure" : "throw");
        RockLanded(e.At, rang);
    }

    /// <summary>A rock (or a test) rings a bell: the noise carries, the plaza guard looks, Thralls come to look.</summary>
    /// <summary>A rock this close to a bell that didn't ring it counts as a miss for the coaching nudge.</summary>
    public static float CoachMissReach = 6f;
    public void Ring(string id)
    {
        var bell = _bells.FirstOrDefault(b => b.id == id).body;
        if (bell == null) return;
        BellRings++; LastBell = id;
        if (id == "alley_bell") Raise("course.fest.bell_alley.lured");
        WorldNoise.Emit(GetTree(), bell.GlobalPosition with { Y = GlobalPosition.Y }, FestivalTuningLevels.BellNoiseRadius, "bell");
        if (id == "plaza_bell")
        {
            if (_guard != null) { var d = bell.GlobalPosition - _guard.GlobalPosition; _guard.Rotation = new Vector3(0, Mathf.Atan2(d.X, d.Z), 0); GuardLooked = true; }
            StoryFlags.Set("fest.bell_rung");
            Raise("course.fest.bell_game.hit", "pro_bell_game", "bark", "ring");
            P?.Post("Ding! The stall-keeper tosses you a sweet.");
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (StagePlaying != null) StageStep((float)delta);
        if (P == null || !IsInstanceValid(P)) { Talk?.Tick(); return; }
        CatchFall((float)delta);   // festival scenes lane 12/11: off the edge puts the child back where they last stood
        Step(P.GlobalPosition, (float)delta, InputMap.HasAction(InputActions.Use) && Input.IsActionPressed(InputActions.Use));
    }

    /// <summary>One step with the player at this world point (tests drive it directly).</summary>
    /// <summary>12/16 pad play-through: the first move prompt names only the device in hand.</summary>
    public static string MovePrompt => Remiris.UI.Keys.Pad ? "Move: left stick.  Look: right stick." : "Move: WASD.  Look: mouse.";

    public void Step(Vector3 feet, float d, bool use)
    {
        var f = Frame(feet);
        bool usePressed = use && !_useWas;
        _useWas = use;
        if (!_seenFeet) { _seenFeet = true; _lastFeet = feet; }
        // beats reached. The calm beats come in any order; the escape's (after the speech in the crawl gap) only once
        // the attack has begun, since the flat and the lamp row share the east spoke street.
        int attack = Beats.FindIndex(b => b.Data.Id == AttackBeat);
        bool attacked = attack < 0 || Beats[attack].Reached;
        for (int i = 0; i < Beats.Count; i++)
        {
            var b = Beats[i];
            if (attack >= 0 && i > attack && !attacked) continue;
            if (i == attack && !b.Reached && SpeechGated)
            {   // 12/16 audit job 10: the speech waits for the Festival's three play beats (the calm could be skipped in three minutes)
                if (f.DistanceTo(b.At) <= b.Radius) GateHint(d);
                continue;
            }
            if (!b.Reached && f.DistanceTo(b.At) <= b.Radius)
            {
                b.Reached = true;
                StoryFlags.Set("fest.beat." + b.Data.Id);
                BeatReached?.Invoke(b.Data.Id);
                OnBeat(b.Data.Id);
                if (i == attack) attacked = true;
            }
        }
        // origin: the move picture after 5 s without moving
        if (!_moved) { if (feet.DistanceTo(_lastFeet) > 0.3f) _moved = true; else { _idleT += d; if (_idleT >= FestivalTuningLevels.MovePromptSeconds && !MovePromptShown) { MovePromptShown = true; P?.Post(MovePrompt); } } }
        // the friend runs to the halo stair once the race is called
        if (_friendT >= 0f && _friend != null && !TalkOpen)
        {   // festival scenes lane 12/11: a talk or a stage beat on screen holds him where he is
            _friendT += d;
            var to = W(20f, 27f);
            var dir = (to - _friend.GlobalPosition) with { Y = 0 };
            if (dir.Length() > 0.3f) { FaceTo(_friend, _friend.GlobalPosition + dir); _friend.GlobalPosition += dir.Normalized() * Mathf.Min(dir.Length(), FestivalTuningLevels.FriendSpeed * d); }
            else if (FriendArrivedAt < 0f) { FriendArrivedAt = _friendT; FaceTo(_friend, feet); }
        }
        StepRaceEnd(feet);
        // the crawl gap: moving in it during the speech breaks the stillness
        if (Beats.FirstOrDefault(b => b.Data.Id == "crawl_gap") is { Reached: true } && Mathf.Abs(f.X) < 1.5f && f.Y > 11.9f && f.Y < 14.1f)
        {
            float speed = (feet - _lastFeet).Length() / Mathf.Max(d, 0.001f);
            if (speed > FestivalTuningLevels.StillSpeed) { if (StillBreaks == 0) { Remiris.Systems.Coaching.Say("hold_still"); P?.Post("Keep still: let go of the stick."); } StillBreaks++; }
        }
        // the lamp row goes dark one lamp at a time
        if (_rowStarted && LampsOut < _southLamps.Count)
        {
            _lampT += d;
            if (_lampT >= FestivalTuningLevels.LampOutGap) { _lampT = 0f; LampOut(_southLamps[LampsOut]); }
        }
        // the spare: hold Use on the frame, Use on the satchel, or walk on
        if (Spare == "" && Beats.FirstOrDefault(b => b.Data.Id == "the_spare") is { Reached: true })
        {
            if (use && _frame != null && feet.DistanceTo(_frame.GlobalPosition) <= FestivalTuningLevels.UseReach)
            {
                LiftHeld += d;
                if (LiftHeld >= FestivalTuningLevels.LiftSeconds) Choose("lift");
            }
            else LiftHeld = 0f;
            if (Spare == "" && usePressed && _satchel != null && feet.DistanceTo(_satchel.GlobalPosition) <= FestivalTuningLevels.UseReach) Choose("take");
            if (Spare == "" && f.X > 120f && f.DistanceTo(new Vector2(120f, -30f)) > 12f) Choose("past");
        }
        // the top of the Citadel stair
        StepEvents(feet, f, d, usePressed);
        StepFolk(feet, usePressed);   // festival scenes lane 12/11: talk prompts and the talk ring on the Festival's people
        StepGrates(d);
        _lastFeet = feet;
    }

    void OnBeat(string id)
    {
        switch (id)
        {
            case "origin_family": break;
            case "ring_entry":
                // festival scenes lane 12/11: Tam stops, turns to the child and calls the race; he runs only once the talk is over
                FriendWaits = true; FaceTo(_friend, _lastFeet);
                DoorTalk?.Invoke("pro_origin_" + Origin); Raise("course.fest.ring_entry.enter", "pro_ring_friend", "card");
                Remiris.Systems.Coaching.Mark("sprint");   // 12/09 coaching reader: the friend's card already calls the race; it counts as taught
                break;
            case "crawl_gap": CrawlEntered?.Invoke("sc_p_03"); CutsceneCue?.Invoke("sc_p_03"); Raise("course.fest.crawl_gap.enter", "pro_speech", "stage"); if (AutoStages) PlayStage("speech"); break;
            case "hooded_alley":
                Pulled = true; HoodedPull?.Invoke("pro_hooded"); Raise("course.fest.hooded_alley.pull", "pro_hooded", "stage");
                P?.TeleportTo(W(35f, -20f, 0.05f), P.Rotation.Y);
                if (SpawnFoes && !_pullThrallOut) { _pullThrallOut = true; Foe("thrall", "hooded_walker", 29f, -21.15f, 90f, new(29f, -21.15f), new(42f, -21.15f)); }
                break;
            case "lamp_row": _rowStarted = true; Raise("course.fest.lamp_row.enter", "pro_lamp_row", "bark"); break;
            case "stall_tag": Raise("course.fest.stall_tag.enter", "pro_stall_tag", "card"); Remiris.Systems.Coaching.Mark("climb"); break;   // the tag card says it
            case "grab_corner":
                Grabbed = true; ScriptedGrab?.Invoke("grab_corner"); Raise("course.fest.grab_corner.grab"); Remiris.Systems.Coaching.Say("grab");
                if (_cornerThrall != null && IsInstanceValid(_cornerThrall)) _cornerThrall.GlobalPosition = W(96.5f, -28.6f, 0.05f);
                break;
            case "citadel_stair":
                Remiris.Systems.Coaching.Say("parry");
                // audit 12/16: the blade and the Pack Hunter are a fight the child plays first; the bite and Wade follow it (StepStairFight)
                if (StairFightOn && _stairPack != null && IsInstanceValid(_stairPack) && _stairPack.Health is { IsDead: false } && (P != null || StairFightForce)) BeginStairFight();
                else StairBite();
                break;
        }
    }

    // ------------------------------------------------------------------ the stair fight (audit 12/16)
    EnemyAI _stairPack;
    public EnemyAI StairPack => _stairPack;
    /// <summary>Off: reaching the stair foot plays the bite at once, as before (tests and skips).</summary>
    public bool StairFightOn = true;
    /// <summary>Tests: run the fight without a player on the course.</summary>
    public bool StairFightForce;
    public bool StairFighting { get; private set; }
    /// <summary>The child's blows that landed on the stair's Pack Hunter, and how the fight ended: "won" (the child
    /// killed it) or a loss: "hurt" (the child is down), "left" (ran from it), "time" (a stuck fight), "gone" (the foe
    /// was removed without dying).</summary>
    public int StairHits { get; private set; }
    public string StairFightEnd { get; private set; } = "";
    public bool StairWon => StairFightEnd == "won";
    float _stairT, _stairFoeHp;
    System.Func<float, Node, bool> _stairGuardWas;
    bool _stairGuarded;

    /// <summary>Oriid 12/16: the stair fight is the Prologue's Elden Ring first fight. The child can win it with skill
    /// (or a strong New Game Plus body) and meets Wade; losing is the expected road: the bite turns the child to stone
    /// and the game picks up the next morning at the Citadel. The child cannot die here: a killing blow is a loss.</summary>
    void BeginStairFight()
    {
        StairFighting = true; _stairT = 0f; StairHits = 0; _stairFoeHp = _stairPack.Health.Current;
        StoryFlags.Clear(StairWonFlag); StoryFlags.Clear(StairLostFlag);
        if (P?.Health != null)
        {
            _stairGuardWas = P.Health.LethalGuard; _stairGuarded = true;
            P.Health.LethalGuard = (_, _) => StairFighting;   // a killing blow leaves 1 health and ends the fight as a loss
        }
        // a course thrall's blow on the child does nothing by itself (stealth: being caught is the cost); here it bites
        _stairPack.OnAttackLanded += StairBlow;
        // a duel, not fodder: a break bar instead of a reel on every blow, so a child can't swing it to death; the
        // child's blows land light (it is a grown beast), harder for a strong New Game Plus body
        _stairPostureWas = _stairPack.PostureOverride; _stairPack.PostureOverride = true;
        _stairPack.PoiseOverride = float.MaxValue; _stairPack.PostureTakenMult = FestivalTuningLevels.StairPostureTaken;
        _stairPack.BladeProof = true; _stairPack.Sense.ForceSight = true; _stairPack.SetMeta(LiveBrain.FreeMeta, true);   // a plain cut doesn't stagger it: the opening comes from a parry (its counter cuts deep)
        _stairPack.Health.HitCap = _stairPack.Health.MaxHealth * FestivalTuningLevels.StairCounterShare * StairNgPlusEdge;
        _stairSourceWas = _stairPack.Health.SourceMultiplier;
        _stairPack.Health.SourceMultiplier = src => (src == P ? FestivalTuningLevels.StairChildBlowMult * StairNgPlusEdge : 1f) * (_stairSourceWas?.Invoke(src) ?? 1f);
        Raise("course.fest.citadel_stair.fight");
    }

    /// <summary>`--stair-win`: the bots take the win road (they lose by default: the child never fights in a bot run).</summary>
    public static bool BotWinsStair = OS.GetCmdlineUserArgs().Contains("--stair-win");
    /// <summary>A strong New Game Plus body: the child's blows on the stair's Pack Hunter land harder and its bites
    /// less, per run past the first (Oriid 12/16: "beat it early by skill, or with a strong New Game Plus character").</summary>
    public static float StairNgPlusEdge => 1f + Mathf.Min(FestivalTuningLevels.StairNgPlusMaxEdge, FestivalTuningLevels.StairNgPlusPerRun * Mathf.Max(0, Remiris.Systems.NgPlus.RunNow()));
    /// <summary>Blows the Pack Hunter landed on the child in this fight.</summary>
    public int StairBites { get; private set; }

    void StairBlow(EnemyAI e, ThrallAttack kind)
    {
        if (!StairFighting || P == null || !IsInstanceValid(P)) return;
        StairBites++;
        var to = P.GlobalPosition - e.GlobalPosition; to.Y = 0f;
        float dmg = FestivalTuningLevels.StairBiteDamage * Remiris.Systems.DifficultyRows.FoeDamageMult(false) / StairNgPlusEdge;
        P.TakeHit(dmg, (to.LengthSquared() > 0.01f ? to.Normalized() : Vector3.Forward) * 4f + Vector3.Up * 1.5f, e);
    }

    bool? _stairPostureWas;
    System.Func<Node, float> _stairSourceWas;

    public const string StairWonFlag = "fest.stair.won", StairLostFlag = "fest.stair.lost";

    /// <summary>--stair-trace: half-second lines on the stair beast (distance, freeze, talk, state).</summary>
    public static bool StairTrace => System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--stair-trace") >= 0;
    void StepStairFight(float d)
    {
        if (!StairFighting) return;
        _stairT += d;
        if (BotWinsStair && _stairT > 1f && _stairPack?.Health is { IsDead: false } h) h.Damage(h.MaxHealth * 2f, P);   // bots: told to take the win road
        bool gone = _stairPack == null || !IsInstanceValid(_stairPack) || _stairPack.Health == null;
        bool killed = !gone && _stairPack.Health.IsDead;
        if (!gone && !killed)
        {
            float hp = _stairPack.Health.Current;
            if (hp < _stairFoeHp - 0.01f) StairHits++;
            _stairFoeHp = hp;
        }
        if (StairTrace && (int)(_stairT * 2f) != (int)((_stairT - d) * 2f) && !gone)
            GD.Print($"[stair-trace] t={_stairT:0.0} dist={(P != null ? P.GlobalPosition.DistanceTo(_stairPack.GlobalPosition) : -1f):0.0} frozen={FoesFrozen} talk={TalkOpen} spots={string.Join(",", OpenSpots)} state={_stairPack.State} me={(P != null ? P.GlobalPosition : Vector3.Zero):0.0} it={_stairPack.GlobalPosition:0.0} sees={_stairPack.Sense.Sees} waits={_stairPack.TokenWaits}");
        float mine = P?.Health != null ? P.Health.Current / Mathf.Max(1f, P.Health.MaxHealth) : 1f;
        // ran from it: away from the stair foot AND from the beast (chasing it about the stair is still the fight)
        bool left = P != null && IsInstanceValid(P) && Frame(P.GlobalPosition).DistanceTo(Spots["citadel_stair"].at) > Spots["citadel_stair"].radius + FestivalTuningLevels.StairFightLeash
            && (gone || killed || P.GlobalPosition.DistanceTo(_stairPack.GlobalPosition) > FestivalTuningLevels.StairFightLeash * 2.5f);
        string end = killed ? "won" : gone ? "gone" : mine <= FestivalTuningLevels.StairFightHurt || (P?.Health?.Current ?? 2f) <= 1.01f ? "hurt"
            : left ? "left" : _stairT >= FestivalTuningLevels.StairFightSeconds ? "time" : "";
        if (end == "") return;
        EndStairFight(end);
    }

    /// <summary>Ends the fight with an outcome ("won" or a loss) and plays the stair scene for it. Tests and the bots'
    /// --stair-win use this too.</summary>
    public void EndStairFight(string end)
    {
        if (!StairFighting) return;
        StairFighting = false; StairFightEnd = end;
        if (_stairGuarded && P?.Health != null) P.Health.LethalGuard = _stairGuardWas;
        _stairGuarded = false;
        if (_stairPack != null && IsInstanceValid(_stairPack))
        {
            _stairPack.OnAttackLanded -= StairBlow;
            _stairPack.PostureOverride = _stairPostureWas; _stairPack.PoiseOverride = null; _stairPack.PostureTakenMult = 1f; _stairPack.BladeProof = false; _stairPack.Sense.ForceSight = false; _stairPack.RemoveMeta(LiveBrain.FreeMeta);
            if (_stairPack.Health != null) _stairPack.Health.HitCap = 0f;
            if (_stairPack.Health != null) _stairPack.Health.SourceMultiplier = _stairSourceWas;
        }
        StoryFlags.Set(end == "won" ? StairWonFlag : StairLostFlag);
        Raise(end == "won" ? "course.fest.citadel_stair.won" : "course.fest.citadel_stair.lost");
        GD.Print($"[stair-fight] {end} after {_stairT:0.0}s, {StairHits} blows landed");
        if (end != "won" && _stairPack != null && IsInstanceValid(_stairPack)) _stairPack.SetPhysicsProcess(false);   // the scene takes it from here
        StairBite();
    }

    void StairBite()
    {
        CutsceneCue?.Invoke("cs_p_citadel_stair");
        if (Raise("course.fest.citadel_stair.bitten", "", "cutscene")) PlayTalk("pro_stair");
    }

    /// <summary>12/31: what the child did on the street is the answer. The runner's card used to come up a second time once the child
    /// had woken in the shelter, and could be answered the other way. The card's own option is taken here, with all it records
    /// (heart, road, the first major choice), and the card counts as played.</summary>
    internal static void SettleSpareTalk(string choice, bool always = false)
    {
        if (StoryFlags.Has("scene.pro_spare") || !always && !Remiris.Systems.QuestCampaign.Enabled) return;
        if (Dialogue.Load("pro_spare", new System.Collections.Generic.List<string>()) is not { } data) return;
        var run = new Dialogue.Session(data); string flag = choice switch { "lift" => "fest.mercy.public", "take" => "fest.took_satchel", _ => "fest.mercy.left" };
        for (int guard = 0; guard < 8 && run.Current != null; guard++) run.Choose(Mathf.Max(0, run.Options.FindIndex(o => o.Set.Contains(flag))));
        StoryFlags.Set("scene.pro_spare");
    }

    public void Choose(string choice)
    {
        if (Spare != "") return;
        Spare = choice;
        // the talk's own flags (story ruling 12/03): the game records major choice 1 from them
        StoryFlags.Set(choice switch { "lift" => "fest.mercy.public", "take" => "fest.took_satchel", _ => "fest.mercy.left" });
        switch (choice)
        {
            case "lift": Raise("course.fest.spare.lift", "pro_spare", "bark", "helped"); if (_frame != null) _frame.Position += Vector3.Up * 0.4f; if (AutoStages) PlayStage("spare_lift"); break;
            case "take": Raise("course.fest.spare.take", "pro_spare", "bark", "took"); StoryFlags.Set("item.fest_bread_stamp"); if (AutoStages) PlayStage("spare_take"); break;
            default: Raise("course.fest.spare.walk"); _walkT = 0f; break;
        }
        SettleSpareTalk(choice);
        SpareChosen?.Invoke(choice);
        if (choice == "lift" && _frame != null) _frame.RotationDegrees = new Vector3(0, 0, 70f);
        if (choice == "take" && _satchel != null) _satchel.Visible = false;
    }
}

/// <summary>Festival course numbers. From festival_blockout.json where it gives them; the rest PROTOTYPE [GUESS].</summary>
public static class FestivalTuningLevels
{
    public const float StairBiteDamage = 20f;     // PROTOTYPE [GUESS] Oriid 12/16: one Pack Hunter blow on the child in the stair fight (before the mode)
    public const float StairChildBlowMult = 0.2f; // PROTOTYPE [GUESS]: the child's blade on the stair's Pack Hunter (a 140-health grown beast fell in 2-3 child swings)
    public const float StairPostureTaken = 0.4f;  // PROTOTYPE [GUESS]: break bar a child's blow fills on it (parries fill the rest)
    public const float StairCounterShare = 0.2f;  // PROTOTYPE [GUESS]: a parry's counter takes at most this share (it killed a Pack Hunter outright): about five clean parries win
    public const float StairNgPlusPerRun = 0.6f;  // PROTOTYPE [GUESS]: each New Game Plus run: the child's blows x(1+this), its bites /(1+this)
    public const float StairNgPlusMaxEdge = 1.5f; // PROTOTYPE [GUESS]: cap on that edge (x2.5)
    public const float StairFightHurt = 0.15f;    // PROTOTYPE [GUESS] Oriid 12/16: the child loses the stair fight at this share of health (no death here)
    public const float StairFightLeash = 5f;      // PROTOTYPE [GUESS]: running this far past the stair foot's ring is a loss too
    public const float StairFightSeconds = 150f;  // PROTOTYPE [GUESS]: a fight still going after this long ends as a loss (stuck AI guard, not a timer the player feels)
    public const float MovePromptSeconds = 5f;   // origin_family: ShowOnce after 5 s of no stick input
    public const float LiftSeconds = 2f;         // the_spare: lift (hold, 2 s)
    public const float FriendSpeed = 4.5f;       // PROTOTYPE [GUESS]. The friend runs to the halo stair.
    public const float UseReach = 1.8f;          // PROTOTYPE [GUESS].
    public const float RaceCallReach = 3.5f;     // PROTOTYPE [GUESS]. Festival scenes lane 12/11: Tam calls the race this close to the halo stair.
    public const float FallCatchDepth = 6f;      // PROTOTYPE [GUESS]. Metres under the course before the child is put back.
    public const float StillSpeed = 0.6f;        // PROTOTYPE [GUESS]. Faster than this in the crawl gap breaks stillness.
    public const float LampOutGap = 0.6f;        // PROTOTYPE [GUESS]. One south lamp goes out every 0.6 s.
    public const float LampRange = 7f;           // PROTOTYPE [GUESS]. Sight pool. The lamp mesh uses LampLightRange.
    public const float LampLightRange = 9f;      // PROTOTYPE [GUESS]. Street lamp OmniLight range.
    public const float LampEnergy = 2f;          // PROTOTYPE [GUESS].
    public const string LampColor = "#FFB866";   // PROTOTYPE [GUESS].
    public const string LampHead = "#F1D0A0";    // PROTOTYPE [GUESS]. The colour the lantern should read as.
    public const string LampHeadAlbedo = "#D7AE82"; // PROTOTYPE [GUESS]. Filmic lifts an unshaded head; this lands near LampHead.
    public const float LampHeadEmission = 1.2f;  // PROTOTYPE [GUESS]. Emission on the lantern head.
    public const string SkyTop = "#141C33";      // PROTOTYPE [GUESS].
    public const string SkyHorizon = "#3A4A66";  // PROTOTYPE [GUESS].
    public const string GroundHorizon = "#2A2A30"; // PROTOTYPE [GUESS].
    public const string GroundBottom = "#17171C"; // PROTOTYPE [GUESS].
    public const string AmbientColor = "#2E4468"; // PROTOTYPE [GUESS]. Plaza C is #243656.
    public const float AmbientEnergy = 0.8f;     // PROTOTYPE [GUESS]. Plaza C is 0.55.
    public const string MoonColor = "#9BB4D0";   // PROTOTYPE [GUESS].
    public const float MoonEnergy = 0.35f;       // PROTOTYPE [GUESS]. Plaza C is 0.24.
    public const string FogColor = "#1C2A40";    // PROTOTYPE [GUESS].
    public const float FogDensity = 0.004f;      // PROTOTYPE [GUESS]. Plaza C is 0.0035.
    public const float PyreRoomEnergy = 1.3f;    // PROTOTYPE [GUESS]. Was 0.9.
    public const float LitRadius = 3.5f;         // PROTOTYPE [GUESS]. A lamp's pool for sight (half its range).
    public const float BellHitReach = 0.9f;      // PROTOTYPE [GUESS]. A rock landing this close rings the bell.
    public const float BellNoiseRadius = 26f;    // PROTOTYPE [GUESS]. Reaches the alley mouth from the far wall.

    /// <summary>Night sky, cool ambient, moon and fog for a block-out that has no plaza WorldEnvironment.</summary>
    public const string PyreAmbient = "#3A2E28"; // PROTOTYPE [GUESS]. Keeps a Pyre room from reading as the night sky.
    public const float PyreAmbientEnergy = 1.15f; // PROTOTYPE [GUESS]. Was 0.95. Near walls stay the slate they are.
    public const string GroundFillColor = "#4A3C30"; // PROTOTYPE [GUESS]. Lifts flagstone shadow toward #3A2E22.
    public const float GroundFillEnergy = 0.34f; // PROTOTYPE [GUESS].
    public const float SkyCurve = 0.28f;         // PROTOTYPE [GUESS]. Was 0.6.
    public const float SkyEnergy = 0.52f;        // PROTOTYPE [GUESS]. Was 0.40. 0.40 read too dark.
    public const float GlowIntensity = 0.4f;     // PROTOTYPE [GUESS]. Lamp bloom on the festival sky.
    public const float GlowBloom = 0.15f;        // PROTOTYPE [GUESS].
    public const string IronAlbedo = "#3A3E4A";  // PROTOTYPE [GUESS]. Lamp posts.
    public const string BrassPaving = "#967848"; // PROTOTYPE [GUESS]. Joints in the flagstone.
    public const float BrassLineWidth = 0.06f;  // PROTOTYPE [GUESS]. Metres.
    public const float OvenMouthW = 0.7f;        // PROTOTYPE [GUESS].
    public const float OvenMouthH = 0.9f;        // PROTOTYPE [GUESS].
    public const float OvenRimW = 1.0f;          // PROTOTYPE [GUESS].
    public const float OvenRimH = 1.2f;          // PROTOTYPE [GUESS].
    public const float OvenMouthEmission = 1.5f; // PROTOTYPE [GUESS].
    public const string PyreForeFillColor = "#FFB070"; // PROTOTYPE [GUESS]. Warm fill for the entry walls.
    public const float PyreForeFillEnergy = 0.85f; // PROTOTYPE [GUESS].
    public const float PyreForeFillRange = 8f;   // PROTOTYPE [GUESS]. Metres. Stops short of the oven mouth.
    public const float PyreForeFillAbove = 1.8f; // PROTOTYPE [GUESS]. Metres above the entry step.
    public const float PyreForeFillBehind = 1.25f; // PROTOTYPE [GUESS]. Metres behind the child, toward the camera.
    public const string PyreRightFillColor = "#FFB070"; // PROTOTYPE [GUESS].
    public const float PyreRightFillEnergy = 0.42f; // PROTOTYPE [GUESS].
    public const float PyreRightFillRange = 5.5f; // PROTOTYPE [GUESS]. Metres.
    public const float PyreRightOffWall = 0.45f; // PROTOTYPE [GUESS]. Metres in from the right wall's inner face.
    public const float PyreRightAbove = 1.55f; // PROTOTYPE [GUESS]. Metres above the entry step.
    public const float PyreRightCam = 0.6f; // PROTOTYPE [GUESS]. Metres toward the camera from the child's hip.
    public const string FlagA = "#6A5847"; // PROTOTYPE [GUESS].
    public const string FlagB = "#5B4E41"; // PROTOTYPE [GUESS].
    public const string FlagC = "#746054"; // PROTOTYPE [GUESS].
    public const string FlagD = "#7A6B58"; // PROTOTYPE [GUESS].
    public const string FlagJoint = "#3A2E22"; // PROTOTYPE [GUESS].
    public const string FlagCurb = "#2B2D3A"; // PROTOTYPE [GUESS].
    public const float FlagStoneMin = 0.45f; // PROTOTYPE [GUESS]. Metres.
    public const float FlagStoneMax = 0.85f; // PROTOTYPE [GUESS]. Metres.
    public const float FlagJointMin = 0.02f; // PROTOTYPE [GUESS]. Metres.
    public const float FlagJointMax = 0.04f; // PROTOTYPE [GUESS]. Metres.
    public const float FlagPoolRadius = 2.8f; // PROTOTYPE [GUESS]. Metres.
    public const float FlagPoolGain = 1.16f; // PROTOTYPE [GUESS]. Albedo multiplier under a lamp.
    public const float FlagRoughLo = 0.40f; // PROTOTYPE [GUESS].
    public const float FlagRoughHi = 0.50f; // PROTOTYPE [GUESS].
    public const float FlagCurbH = 0.08f; // PROTOTYPE [GUESS]. Metres. Height and width of the slate curb.
    public static void AttachNight(Node3D host, bool pyre = false)
    {
        if (host.GetNodeOrNull<WorldEnvironment>("WorldEnvironment") != null) return;
        var skyMat = new ProceduralSkyMaterial
        {
            SkyTopColor = new Color(SkyTop), SkyHorizonColor = new Color(SkyHorizon),
            GroundHorizonColor = new Color(GroundHorizon), GroundBottomColor = new Color(GroundBottom),
        };
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = new Sky { SkyMaterial = skyMat },
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(AmbientColor),
            AmbientLightEnergy = LiveTuning.Get("festival.ambient_energy", AmbientEnergy),
            FogEnabled = true,
            FogLightColor = new Color(FogColor),
            FogDensity = LiveTuning.Get("festival.fog_density", FogDensity),
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
            SsaoEnabled = true,   // 12/09 grounded look: contact shade so props and people sit on the street
            GlowEnabled = false,
        };
        host.AddChild(new WorldEnvironment { Name = "WorldEnvironment", Environment = env });
        host.AddChild(new DirectionalLight3D
        {
            Name = "DuskSun", LightColor = new Color(MoonColor), ShadowEnabled = true,
            LightEnergy = LiveTuning.Get("festival.moon_energy", MoonEnergy),
            RotationDegrees = new Vector3(-42f, 150f, 0f),
        });
        if (!pyre)
            host.AddChild(new DirectionalLight3D
            {
                Name = "GroundFill", LightColor = new Color(GroundFillColor), ShadowEnabled = false,
                LightEnergy = LiveTuning.Get("festival.ground_fill", GroundFillEnergy),
                RotationDegrees = new Vector3(-75f, 20f, 0f),
            });
    }
}
