using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>v9.0 slice: the Prologue's three cutscene stages as playable stage spaces on the Festival course,
/// with camera and actor marks from the cutscene direction finals (vault Claude/story/Cutscene_direction_finals_v1_OPTION.md).
///
/// - dais: the Dais speech (pro_speech, sc_p_03). The finals' camera rule: the camera never leaves the crawl gap at the Dais
///   front edge (x=0, z=12), lens 0.55 to 0.8 m, one cut to the nearest grate (node g). Eleven shots, one per talk node (a to
///   i_s2). The player is NOT locked: moving in the gap counts StillBreaks and shows the stealth-hold picture; the camera does
///   not follow. Cassius speaks from the west balcony rail and is on the Dais at node i.
/// - cascade: cs_p_cascade's seven shots per the finals (horn, grates, Cassius's line, three Guards, the fold). Locked.
/// - spare: a three-shot intro on the pinned runner (the finals have no section for it; house rules applied: child height,
///   dusk, no wound shown). Locked only for the intro; the choice is played by hand.
///
/// Marks are Marker3D nodes under "Stage_&lt;id&gt;" (group "stage_mark", meta kind camera|actor, meta fov on cameras), so the
/// game thread can move them onto lumen_ring_plaza.tscn with the rest of the course. Positions are in the course's file frame
/// (x east, z north, y up). StageCue(stage, node) fires as each shot starts, so the talk can advance in step.
/// The course also registers stage frames with Cutscene (Cutscene.Stages / StageOf), so festival_speech and cs_p_cascade
/// played by id land on this dais: the speech file's audience is on +z, the Cascade file's on -z (it is turned round).</summary>
public partial class FestivalCourse
{
    public sealed class StageShot
    {
        public string Node = "", LookMark = "", Note = "";
        public Vector3 From, To, Look, LookTo;   // file frame (x, y up, z north); To/LookTo zero = held
        public float Fov = 45f, FovTo, Seconds = 3f;
        public string[] Show = Array.Empty<string>(), Hide = Array.Empty<string>(), Fall = Array.Empty<string>();
    }

    public sealed class Stage
    {
        public string Id = "", Cutscene = "", Talk = "";
        public bool LockPlayer;
        public readonly List<StageShot> Shots = new();
        public readonly Dictionary<string, Marker3D> Marks = new();
        public readonly Dictionary<string, Node3D> Actors = new();
        public Node3D Root;
        public float Seconds => Shots.Sum(s => s.Seconds);
    }

    /// <summary>Play stages on their own when their beat is reached (crawl gap: dais then cascade; the spare: spare).</summary>
    public bool AutoStages = true;
    public readonly Dictionary<string, Stage> Stages = new();
    public event Action<string, string> StageCue;
    public event Action<string> StageEnded;
    public Stage StagePlaying { get; private set; }
    public int StageShotIndex { get; private set; } = -1;
    public string StageNode => StagePlaying != null && StageShotIndex >= 0 ? StagePlaying.Shots[StageShotIndex].Node : "";
    public Camera3D StageCam { get; private set; }
    public readonly List<string> StagesPlayed = new();
    /// <summary>Moves made in the gap during the Dais stage (the stealth-hold picture shows; the camera holds).</summary>
    public int StageHoldShown { get; private set; }

    float _stageT;
    Camera3D _stagePrev;
    bool _stageLockWas;
    Vector3 _stageFeet;

    static Vector3 V(float x, float z, float y) => new(x, y, z);
    static StageShot S(string node, float sec, float fov, Vector3 from, string look, float fovTo = 0f) =>
        new() { Node = node, Seconds = sec, Fov = fov, FovTo = fovTo, From = from, LookMark = look };
    static StageShot S(string node, float sec, float fov, Vector3 from, Vector3 look, Vector3 lookTo = default, Vector3 to = default) =>
        new() { Node = node, Seconds = sec, Fov = fov, From = from, Look = look, LookTo = lookTo, To = to };

    /// <summary>The camera spot in the crawl gap (the finals: x=0, z=12, lens 0.55 to 0.8 m). Just inside the front edge.</summary>
    public static readonly Vector3 GapLens = V(0f, 12.45f, 0.6f);

    // ------------------------------------------------------------------ build
    void BuildStages(Node geo)
    {
        // balconies for the Dais speech: west and east of the plaza, rails at 4 m (Cassius speaks from the west rail)
        foreach (var side in new[] { -1f, 1f })
        {
            string n = side < 0 ? "W" : "E";
            float x0 = side < 0 ? -24f : 21f, x1 = side < 0 ? -21f : 24f, rail = side < 0 ? -21f : 21f;
            Span(geo, "Balcony" + n, x0, x1, -4f, 8f, 3.8f, 4f, Wall);
            Span(geo, "BalconyRail" + n, rail - 0.1f, rail + 0.1f, -4f, 8f, 4f, 5f, Wood);
            Span(geo, "BalconyPost" + n + "0", x0 + 1.4f, x0 + 1.6f, -3.6f, -3.4f, 0f, 3.8f, Wall);
            Span(geo, "BalconyPost" + n + "1", x0 + 1.4f, x0 + 1.6f, 7.4f, 7.6f, 0f, 3.8f, Wall);
        }
        // the Dais steps on its east side, where the herald stands
        Span(geo, "DaisStep0", 6f, 7.6f, 13f, 16f, 0f, 0.45f, Stone);
        Span(geo, "DaisStep1", 6f, 6.8f, 13f, 16f, 0.45f, 0.9f, Stone);

        var dais = NewStage("speech", "festival_speech", "pro_speech", lockPlayer: false);
        StageMark(dais, "cam_gap", "camera", GapLens, 45f);
        Actor(dais, "cassius_balcony", V(-22.5f, 2f, 4f), 90f, M("#3A1418"), 1.92f);
        Actor(dais, "cassius_dais", V(0f, 13.4f, 1.4f), 180f, M("#3A1418"), 1.92f, visible: false);
        Actor(dais, "wade", V(2.6f, 10.6f, 0f), 0f, M("#2A2A30"), 1.88f);
        Actor(dais, "herald", V(6.9f, 14.5f, 0.45f), 270f, M("#1F3A7A"), 1.75f);
        Actor(dais, "guard_steps", V(-6.9f, 11.2f, 0f), 0f, Guard, 1.85f);
        Actor(dais, "vendor", V(3.5f, 7.5f, 0f), 0f, Npc, 1.7f);
        for (int i = 0; i < 4; i++)
        {
            Actor(dais, $"rank_w{i}", V(-22.4f, -2.5f + i * 3f, 4f), 90f, M("#55555C"), 1.8f);
            Actor(dais, $"rank_e{i}", V(22.4f, -2.5f + i * 3f, 4f), 270f, M("#55555C"), 1.8f);
        }
        StageMark(dais, "grate_near", "actor", V(10f, 2f, 0f));
        StageMark(dais, "cam_grate", "camera", V(8.8f, 3.2f, 0.15f), 28f);
        var bal = V(-22.5f, 2f, 5.6f);
        dais.Shots.AddRange(new[]
        {
            S("a", 3f, 45f, GapLens, V(-6f, 0f, 1.2f)),
            S("a_s2", 4f, 35f, GapLens, V(-12f, 2f, 1.6f), V(-22.5f, 2f, 5f)),
            S("b", 4.5f, 35f, GapLens, "cassius_balcony", 33.6f),
            S("c", 4f, 33.6f, GapLens, "cassius_balcony", 32.3f),
            S("d", 3f, 55f, GapLens, V(0f, -4f, 2.5f)),
            S("e", 4f, 32.3f, GapLens, "cassius_balcony", 31.3f),
            S("f", 3f, 55f, GapLens, V(0f, -4f, 2.2f)),
            S("g", 3f, 28f, V(8.8f, 3.2f, 0.15f), V(10f, 2f, 0f)),
            S("h", 3f, 31.3f, GapLens, "cassius_balcony", 30f),
            S("i", 2.5f, 45f, V(0f, 12.45f, 0.55f), bal, V(0f, 13.4f, 1.7f)),
            S("i_s2", 2.5f, 45f, V(0.8f, 12.45f, 0.7f), "herald"),
        });
        dais.Shots.First(s => s.Node == "i").Hide = new[] { "cassius_balcony" };
        dais.Shots.First(s => s.Node == "i").Show = new[] { "cassius_dais" };

        var cas = NewStage("cascade", "cs_p_cascade", "pro_cascade", lockPlayer: true);
        // placement per the story thread's wiring v1: the file's frame + (0, 0, 7.4), Dais front edge at (0, 12)
        Actor(cas, "guard_a", V(-3f, 9.4f, 0f), 90f, Guard, 1.85f);
        Actor(cas, "guard_b", V(3f, 9.4f, 0f), 270f, Guard, 1.85f);
        Actor(cas, "guard_c", V(0f, 7.9f, 0f), 180f, Guard, 1.85f);
        Actor(cas, "cassius", V(0f, 12.6f, 1.4f), 180f, M("#3A1418"), 1.92f, visible: false);
        Actor(cas, "herald_small", V(1.5f, 15f, 1.4f), 180f, M("#1F3A7A"), 1.75f, visible: false);
        StageMark(cas, "thralls", "actor", V(12f, 5.4f, 0f));
        StageMark(cas, "crowd", "actor", V(0f, -6f, 0f));
        StageMark(cas, "cam_crane", "camera", V(0f, -6f, 7f), 60f);
        cas.Shots.AddRange(new[]
        {
            S("1", 4f, 60f, V(0f, -6f, 7f), V(0f, 13f, 1.5f)),
            S("2", 3f, 40f, V(12f, 1.4f, 0.6f), V(12f, 5.4f, 0.1f)),
            S("3", 4f, 45f, V(-3f, 6.6f, 1.6f), "cassius"),
            S("4", 3f, 38f, V(-8f, 9.4f, 1.4f), "guard_a"),
            S("5", 2.5f, 38f, V(8f, 9.4f, 1.4f), "guard_b"),
            S("6", 2.5f, 38f, V(0f, 3.4f, 1.4f), "guard_c"),
            S("7", 4f, 70f, V(0f, -10f, 9f), V(0f, 12f, 1f)),
        });
        cas.Shots[2].To = V(-1f, 6.6f, 1.6f);           // slow drift 2 m over 4 s
        cas.Shots[0].Show = new[] { "cassius", "herald_small" };
        cas.Shots[1].Hide = new[] { "herald_small" };
        cas.Shots[3].Fall = new[] { "guard_a" };
        cas.Shots[4].Fall = new[] { "guard_b" };
        cas.Shots[5].Fall = new[] { "guard_c" };
        cas.Shots[6].Hide = new[] { "cassius" };        // the fold: he is gone

        // the spare plays in control (story wiring v1): the gameplay camera is only helped at 12 m (StageCue spare/assist and
        // spare/assist_off, mark cam_spare_assist, fov 50, runner screen-right at child height); two short marks after a choice
        var sp = NewStage("spare", "", "pro_spare", lockPlayer: false);
        StageMark(sp, "cam_spare_assist", "camera", V(124.5f, -27f, 0.9f), 50f);
        var lift = NewStage("spare_lift", "", "pro_spare", lockPlayer: true);
        lift.Shots.Add(S("helped", 2.5f, 45f, V(122.4f, -28.4f, 0.8f), V(120.4f, -30.6f, 1.2f)));
        var take = NewStage("spare_take", "", "pro_spare", lockPlayer: true);
        take.Shots.Add(S("took", 2f, 35f, V(119.4f, -28.6f, 0.9f), V(118.6f, -29.2f, 0.15f)));
        // set dressing: the ground lantern (the only amber), three windows on the north side, two light at 12 m with a face
        AddChild(new OmniLight3D { Name = "SpareLantern", Position = F(121f, -29.2f, 0.35f), LightColor = new Color(Remiris.Art.LightPalette.Lamp), LightEnergy = 0.9f, OmniRange = 5f });
        Span(geo, "SpareHouseN", 114f, 126f, -25.6f, -25f, 0f, 6f, Wall);
        for (int i = 0; i < 3; i++)
        {
            float x = 116.5f + i * 3.5f;
            var win = new Node3D { Name = $"SpareWindow{i}", Visible = false };
            AddChild(win);
            win.Position = F(x, -25.7f, 3.6f);
            win.AddChild(new CsgBox3D { Name = "Glow", Size = new Vector3(1.1f, 1.3f, 0.05f), Material = M("#FFB866", 0.8f) });
            var face = new CsgSphere3D { Name = "Face", Radius = 0.2f, Material = Npc, Position = new Vector3(0f, 0.1f, 0.1f) };
            win.AddChild(face);
            _windows.Add(win);
        }

        // camera marks for every shot start, so a level designer sees each lens in the editor
        foreach (var st in Stages.Values)
            for (int i = 0; i < st.Shots.Count; i++)
            {
                var s = st.Shots[i];
                var m = StageMark(st, $"shot_{s.Node}", "camera", s.From, s.Fov);
                var look = s.LookMark != "" && st.Marks.TryGetValue(s.LookMark, out var lm) ? lm.Position + Vector3.Up * 1.5f : F(s.Look.X, s.Look.Z, s.Look.Y);
                if ((look - m.Position).LengthSquared() > 0.01f) m.Transform = m.Transform.LookingAt(look, Vector3.Up);
            }
    }

    Stage NewStage(string id, string cutscene, string talk, bool lockPlayer)
    {
        var st = new Stage { Id = id, Cutscene = cutscene, Talk = talk, LockPlayer = lockPlayer, Root = new Node3D { Name = "Stage_" + id } };
        AddChild(st.Root);
        Stages[id] = st;
        return st;
    }

    Marker3D StageMark(Stage st, string id, string kind, Vector3 f, float fov = 0f)
    {
        var m = new Marker3D { Name = id };
        st.Root.AddChild(m);
        m.Position = F(f.X, f.Z, f.Y);
        m.SetMeta("kind", kind); m.SetMeta("stage", st.Id);
        if (fov > 0f) m.SetMeta("fov", fov);
        m.AddToGroup("stage_mark");
        st.Marks[id] = m;
        if (Blockout.ShowLabels) m.AddChild(new Label3D { Text = $"{st.Id}:{id}", FontSize = 20, PixelSize = 0.005f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Position = Vector3.Up * 0.3f });
        return m;
    }

    Node3D Actor(Stage st, string id, Vector3 f, float yawDeg, Material mat, float h, bool visible = true)
    {
        var mark = StageMark(st, id, "actor", f);
        mark.RotationDegrees = new Vector3(0f, Mirror * yawDeg, 0f);
        var body = new Node3D { Name = "Body_" + id, Visible = visible };
        mark.AddChild(body);
        var c = new CsgCylinder3D { Name = "Stand", Radius = h * 0.17f, Height = h, Sides = 10, Material = mat, UseCollision = false };
        body.AddChild(c);
        c.Position = Vector3.Up * h * 0.5f;
        st.Actors[id] = body;
        DressActor(body, id, h);   // v10 art: a body in place of the stand (FestivalPeople.cs)
        return body;
    }

    Vector3 LookAt(Stage st, StageShot s, float k)
    {
        if (s.LookMark != "" && st.Marks.TryGetValue(s.LookMark, out var m)) return m.GlobalPosition + Vector3.Up * 1.5f;
        var f = s.LookTo != Vector3.Zero ? s.Look.Lerp(s.LookTo, k) : s.Look;
        return W(f.X, f.Z, f.Y);
    }

    /// <summary>Stage frames for the cutscene files (see the class summary). Course-local offsets from the files' plaza frame.</summary>
    public static readonly Transform3D SpeechFrame = new(Basis.Identity, new Vector3(0f, 0f, -18.1f));
    /// <summary>cs_p_cascade: the file's z runs north here (story wiring v1: + (0, 0, 7.4)), so z flips; file x runs toward
    /// the Citadel, which the course mirror (canon 12/03) puts west.</summary>
    public static readonly Transform3D CascadeFrame = new(new Basis(Vector3.Right * Mirror, Vector3.Up, Vector3.Forward), new Vector3(0f, 0f, -7.4f));

    void RegisterStages()
    {
        Cutscene.Stages["festival_dais"] = GlobalTransform * SpeechFrame;
        Cutscene.Stages["festival_dais_cascade"] = GlobalTransform * CascadeFrame;
        Cutscene.StageOf["festival_speech"] = "festival_dais";
        Cutscene.StageOf["cs_p_cascade"] = "festival_dais_cascade";
    }

    void UnregisterStages()
    {
        if (Cutscene.StageOf.GetValueOrDefault("festival_speech") == "festival_dais") Cutscene.StageOf.Remove("festival_speech");
        if (Cutscene.StageOf.GetValueOrDefault("cs_p_cascade") == "festival_dais_cascade") Cutscene.StageOf.Remove("cs_p_cascade");
        Cutscene.Stages.Remove("festival_dais"); Cutscene.Stages.Remove("festival_dais_cascade");
        EndStage(false);
    }

    // ------------------------------------------------------------------ the stage's own lines
    // Festival scenes lane 12/11 (Oriid's playtest: the card stayed up after the scene had played). A "stage" talk whose
    // stage has one shot per talk node is no longer a card that waits for a button while the stage camera runs on its
    // own clock: the stage speaks it, each shot showing its node's line as a subtitle, and the talk ends with the stage
    // (scene.<id> set and Dialogue's end hooks run, as a played card would). Talks with no stage stay cards.
    string _stageTalk = "";
    public string StageTalkPlaying => _stageTalk;
    public string LastStageLine { get; private set; } = "";

    void StageTalk(string id)
    {
        TalksStarted.Add(id);
        _stageTalk = id;
    }

    void StageLine(string id, string node)
    {
        var data = Dialogue.Load(id, new List<string>());
        if (data == null || !data.Nodes.TryGetValue(node, out var n)) return;
        string line = (n.Who is "" or "Narration" ? "" : n.Who + ": ") + Dialogue.Session.FillDefaults(n.Line);
        LastStageLine = line;
        if (PlayTalks) P?.Post(line);
        else TalkUi()?.Subtitle(line);
    }

    void EndStageTalk()
    {
        string id = _stageTalk;
        _stageTalk = "";
        if (id == "") return;
        StoryFlags.Set("scene." + id);
        Dialogue.RaiseEnded(id);
        TalkEnded(id);
    }

    // ------------------------------------------------------------------ play
    /// <summary>Play a stage's shots on the stage camera. Returns false for an unknown stage.</summary>
    public bool PlayStage(string id)
    {
        if (!Stages.TryGetValue(id, out var st)) return false;
        EndStage(false);
        if (IsInsideTree() && GlobalTransform != Transform3D.Identity) RegisterStages();   // the level may have moved since build
        StagePlaying = st; StageShotIndex = -1; _stageT = 0f;
        StageCam ??= new Camera3D { Name = "StageCam" };
        if (StageCam.GetParent() == null) AddChild(StageCam);
        _stagePrev = GetViewport()?.GetCamera3D();
        StageCam.MakeCurrent();
        if (P != null && IsInstanceValid(P))
        {
            _stageFeet = P.GlobalPosition;
            if (st.LockPlayer) { _stageLockWas = P.CutsceneLock; P.CutsceneLock = true; }
        }
        foreach (var a in st.Actors) a.Value.Visible = a.Key is not ("cassius_dais" or "cassius");
        foreach (var a in st.Actors.Values) a.Rotation = Vector3.Zero;
        NextShot();
        return true;
    }

    void NextShot()
    {
        var st = StagePlaying;
        StageShotIndex++;
        _stageT = 0f;
        if (StageShotIndex >= st.Shots.Count) { EndStage(true); return; }
        var s = st.Shots[StageShotIndex];
        foreach (var id in s.Show) if (st.Actors.TryGetValue(id, out var a)) a.Visible = true;
        foreach (var id in s.Hide) if (st.Actors.TryGetValue(id, out var a)) a.Visible = false;
        PlaceCam(0f);
        if (st.Talk == _stageTalk) StageLine(st.Talk, s.Node);
        StageCue?.Invoke(st.Id, s.Node);
    }

    void PlaceCam(float k)
    {
        var st = StagePlaying; var s = st.Shots[StageShotIndex];
        var f = s.To != Vector3.Zero ? s.From.Lerp(s.To, k) : s.From;
        var from = W(f.X, f.Z, f.Y);
        StageCam.GlobalPosition = from;
        var look = LookAt(st, s, k);
        if ((look - from).LengthSquared() > 0.01f) StageCam.LookAt(look, Vector3.Up);
        StageCam.Fov = s.FovTo > 0f ? Mathf.Lerp(s.Fov, s.FovTo, k) : s.Fov;
        foreach (var id in s.Fall)   // the Guards fall without a sound: tip over in the shot's first second
            if (st.Actors.TryGetValue(id, out var a)) a.Rotation = new Vector3(Mathf.Lerp(0f, Mathf.Pi * 0.5f, Mathf.Clamp(k * s.Seconds, 0f, 1f)), 0f, 0f);
    }

    /// <summary>Advance the stage by d seconds (the course's physics step does this; tests call it directly).</summary>
    public void StageStep(float d)
    {
        if (StagePlaying == null) return;
        var s = StagePlaying.Shots[StageShotIndex];
        _stageT += d;
        // the Dais: the player is free; a move in the gap shows the stealth-hold picture and the camera holds
        if (!StagePlaying.LockPlayer && P != null && IsInstanceValid(P))
        {
            if (P.GlobalPosition.DistanceTo(_stageFeet) > 0.15f) { StageHoldShown++; P.Post("Stay still."); }
            _stageFeet = P.GlobalPosition;
        }
        PlaceCam(Mathf.SmoothStep(0f, 1f, Mathf.Clamp(_stageT / s.Seconds, 0f, 1f)));
        if (_stageT >= s.Seconds) NextShot();
    }

    void EndStage(bool finished)
    {
        var st = StagePlaying;
        if (st == null) return;
        StagePlaying = null; StageShotIndex = -1;
        if (st.LockPlayer && P != null && IsInstanceValid(P)) P.CutsceneLock = _stageLockWas;
        if (_stagePrev != null && IsInstanceValid(_stagePrev) && _stagePrev.IsInsideTree()) _stagePrev.MakeCurrent();
        else if (StageCam != null && IsInstanceValid(StageCam)) StageCam.ClearCurrent(true);
        _stagePrev = null;
        if (st.Talk == _stageTalk) EndStageTalk();
        foreach (var a in st.Actors) a.Value.Visible = a.Key is "cassius_balcony" or "wade" or "herald" or "guard_steps" or "vendor" || a.Key.StartsWith("rank_");
        if (!finished) return;
        StagesPlayed.Add(st.Id);
        StageEnded?.Invoke(st.Id);
        if (st.Id == "speech")
        {
            StoryFlags.Set("fest.heard_speech");
            Raise("course.fest.cascade.start", "cs_p_cascade", "cutscene");
            if (AutoStages) PlayStage("cascade");
        }
        if (st.Id == "cascade")
        {   // hand-off into play: the child at the crawl-gap mouth facing south, then the crowd's barks
            if (P != null && IsInstanceValid(P)) P.TeleportTo(SpawnPoint("crawl_gap_mouth"), SpawnYaw("crawl_gap_mouth"));
            Raise("course.fest.cascade.control", "pro_cascade", "bark");
            _controlT = 0f;
        }
        else if (st.Id == "cascade") foreach (var g in new[] { "guard_a", "guard_b", "guard_c" }) if (st.Actors.TryGetValue(g, out var a)) { a.Visible = true; a.Rotation = new Vector3(Mathf.Pi * 0.5f, 0f, 0f); }
    }
}
