using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>
/// A small in-engine cutscene player (offload §6: cutscenes are in-engine, short to medium). A cutscene is a JSON file in
/// <c>data/cutscenes/</c>: actors placed around an anchor, then a list of shots (camera move, optional line, optional sound).
/// Nobody has to compile to change a shot, a line or a timing. Hold Jump to skip. Every shot writes a SessionLog beat.
/// Staging and words in the shipped files are [DRAFT - Claude] until Oriid and Luna replace them.
/// </summary>
public partial class Cutscene : Node3D
{
    public const string Folder = "res://data/cutscenes/";

    public sealed class Actor
    {
        public string Id = "", Kind = "human", Label = "";
        public Vector3 Pos; public float Yaw, Height = 1.76f;
        public string Shirt = "", Pants = "", Hair = "";
        public int Count = 1; public Vector3 Step;   // Count > 1 lays a row: Pos + Step * n
    }

    public sealed class Shot
    {
        public float Seconds = 3f, Fov = 60f;
        public Vector3 From, To, Look;
        public string LookActor = "", Who = "", Line = "", Sound = "", Answer = "";
        public bool HasTo;
        /// <summary>Story lane 12/10: actors laid on the ground from this shot on ("down"), and actors gone black with
        /// corruption from this shot on ("dark").</summary>
        public readonly List<string> Down = new(), Dark = new();
    }

    public sealed class Script
    {
        public string Id = "", Title = "", Anchor = "plaza_center";
        public bool Draft = true;
        /// <summary>Story lane 12/10: "locked_first_view": true. Holding Jump cannot skip it on a first playthrough (a New
        /// Game+ run can). Tests and the dev skip still end it.</summary>
        public bool LockedFirstView;
        public readonly List<Actor> Actors = new();
        public readonly List<Shot> Shots = new();
        public float Seconds => Shots.Sum(s => s.Seconds);
    }

    public static Cutscene Instance { get; private set; }
    /// <summary>Stage frames a level registers (v9.0 slice): a cutscene whose anchor is "stage:&lt;id&gt;", or whose id is
    /// mapped in StageOf, plays its file positions through that frame instead of the plaza centre. The Festival course registers
    /// its Dais so festival_speech and cs_p_cascade land on the course's dais (see FestivalStages.cs).</summary>
    public static readonly Dictionary<string, Transform3D> Stages = new();
    /// <summary>Cutscene id to stage id, while a level that holds that stage is loaded.</summary>
    public static readonly Dictionary<string, string> StageOf = new();
    /// <summary>The frame this run plays in (file positions times this).</summary>
    public Transform3D Frame { get; private set; } = Transform3D.Identity;
    /// <summary>--cutscene=id: play this one as soon as the plaza is up.</summary>
    public static string Pending;
    /// <summary>--cutscene-hold=N: jump to shot N (1-based) and freeze half way through it, for staging and screenshots. 0 = off.</summary>
    public static int HoldShot;
    public Script Data { get; private set; }
    public int ShotIndex { get; private set; } = -1;
    public bool Playing { get; private set; }
    public bool Skipped { get; private set; }
    public int ShotsPlayed { get; private set; }
    public int LinesShown { get; private set; }
    public int AnswersShown { get; private set; }
    public string LineShown => _line?.Text ?? "";
    public int ActorBodies => _actors.Values.Sum(l => l.Count);
    /// <summary>Art staging (12/04): the actors by id, and how far through the current shot we are (0..1).</summary>
    public IReadOnlyDictionary<string, List<Node3D>> Actors => _actors;
    public float ShotFraction { get; private set; }
    /// <summary>The art thread's staging for this cutscene (set, light, bodies, beats), or null when it has none.</summary>
    public Remiris.Art.CutsceneStage Stage { get; private set; }
    /// <summary>Tests: end the cutscene on the next frame, as the held button would.</summary>
    public void DebugSkip() => _skipNow = true;

    Camera3D _cam, _prev;
    CanvasLayer _ui;
    Label _line, _hint;
    PlayerController _player;
    Vector3 _anchor;
    float _hold;
    bool _skipNow;
    readonly Dictionary<string, List<Node3D>> _actors = new();
    readonly List<Node3D> _hidden = new();
    bool _hudWas, _lockWas, _restored;

    // ------------------------------------------------------------------ data
    public static IEnumerable<string> Ids()
    {
        using var d = DirAccess.Open(Folder);
        if (d == null) yield break;
        foreach (var f in d.GetFiles().OrderBy(x => x))
        {
            var n = f.EndsWith(".remap") ? f[..^6] : f;
            if (n.EndsWith(".json")) yield return n[..^5];
        }
    }

    /// <summary>Read and check a cutscene file. <paramref name="errors"/> lists every problem in plain words.</summary>
    public static Script Load(string id, List<string> errors)
    {
        var path = Folder + id + ".json";
        if (!FileAccess.FileExists(path)) { errors.Add($"{id}: no file at {path}"); return null; }
        using var f = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        return Parse(id, f?.GetAsText() ?? "", errors);
    }

    public static Script Parse(string id, string text, List<string> errors)
    {
        JsonDocument doc;
        try { doc = JsonDocument.Parse(text, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }); }
        catch (JsonException e) { errors.Add($"{id}: not valid JSON ({e.Message})"); return null; }
        using (doc)
        {
            var r = doc.RootElement;
            var s = new Script { Id = Str(r, "id", id), Title = Str(r, "title", id), Anchor = Str(r, "anchor", "plaza_center") };
            if (r.TryGetProperty("draft", out var dr) && dr.ValueKind == JsonValueKind.False) s.Draft = false;
            if (r.TryGetProperty("locked_first_view", out var lf) && lf.ValueKind == JsonValueKind.True) s.LockedFirstView = true;
            if (s.Id != id) errors.Add($"{id}: \"id\" says \"{s.Id}\" but the file is named {id}.json");
            if (s.Anchor is not ("plaza_center" or "player" or "world") && !s.Anchor.StartsWith("stage:")) errors.Add($"{id}: anchor \"{s.Anchor}\" is not plaza_center, player, world or stage:<id>");
            if (r.TryGetProperty("actors", out var acts) && acts.ValueKind == JsonValueKind.Array)
                foreach (var a in acts.EnumerateArray())
                {
                    var x = new Actor
                    {
                        Id = Str(a, "id", ""),
                        Kind = Str(a, "kind", "human"),
                        Label = Str(a, "label", ""),
                        Pos = Vec(a, "pos"),
                        Yaw = Num(a, "yaw", 0f),
                        Height = Num(a, "height", 1.76f),
                        Shirt = Str(a, "shirt", ""),
                        Pants = Str(a, "pants", ""),
                        Hair = Str(a, "hair", ""),
                        Count = (int)Num(a, "count", 1f),
                        Step = Vec(a, "step"),
                    };
                    if (x.Id.Length == 0) errors.Add($"{id}: an actor has no \"id\"");
                    if (s.Actors.Any(o => o.Id == x.Id)) errors.Add($"{id}: actor id \"{x.Id}\" is used twice");
                    if (x.Kind is not ("human" or "robed" or "thrall")) errors.Add($"{id}: actor \"{x.Id}\" kind \"{x.Kind}\" is not human, robed or thrall");
                    if (x.Count < 1 || x.Count > Constants.CutsceneMaxRow) errors.Add($"{id}: actor \"{x.Id}\" count {x.Count} is outside 1-{Constants.CutsceneMaxRow}");
                    s.Actors.Add(x);
                }
            if (!r.TryGetProperty("shots", out var shots) || shots.ValueKind != JsonValueKind.Array || shots.GetArrayLength() == 0)
                errors.Add($"{id}: needs a non-empty \"shots\" list");
            else
            {
                int n = 0;
                foreach (var h in shots.EnumerateArray())
                {
                    n++;
                    var x = new Shot
                    {
                        Seconds = Num(h, "seconds", 3f),
                        Fov = Num(h, "fov", 60f),
                        From = Vec(h, "from"),
                        To = Vec(h, "to"),
                        HasTo = h.TryGetProperty("to", out _),
                        Look = Vec(h, "look"),
                        LookActor = Str(h, "look_actor", ""),
                        Who = Str(h, "who", ""),
                        Line = Str(h, "line", ""),
                        Sound = Str(h, "sound", ""),
                        Answer = Str(h, "answer", ""),
                    };
                    if (x.Seconds < 0.2f || x.Seconds > Constants.CutsceneMaxShotSeconds) errors.Add($"{id}: shot {n} lasts {x.Seconds} s (allowed 0.2-{Constants.CutsceneMaxShotSeconds})");
                    if (x.Fov < 20f || x.Fov > 110f) errors.Add($"{id}: shot {n} fov {x.Fov} is outside 20-110");
                    if (!h.TryGetProperty("from", out _)) errors.Add($"{id}: shot {n} has no camera \"from\"");
                    if (x.LookActor.Length > 0 && s.Actors.All(a => a.Id != x.LookActor)) errors.Add($"{id}: shot {n} looks at \"{x.LookActor}\", which is not an actor");
                    if (x.LookActor.Length == 0 && !h.TryGetProperty("look", out _)) errors.Add($"{id}: shot {n} needs \"look\" or \"look_actor\"");
                    if (x.Sound.Length > 0 && !Remiris.Audio.AudioCatalog.Tones.ContainsKey(x.Sound)) errors.Add($"{id}: shot {n} sound \"{x.Sound}\" is not in AudioCatalog");
                    foreach (var (key, list) in new[] { ("down", x.Down), ("dark", x.Dark) })
                        if (h.TryGetProperty(key, out var ids) && ids.ValueKind == JsonValueKind.Array)
                            foreach (var a in ids.EnumerateArray())
                            {
                                string aid = a.GetString() ?? "";
                                if (s.Actors.All(o => o.Id != aid)) errors.Add($"{id}: shot {n} \"{key}\" names \"{aid}\", which is not an actor");
                                list.Add(aid);
                            }
                    if (x.Line.Contains("combo", System.StringComparison.OrdinalIgnoreCase)) errors.Add($"{id}: shot {n} says \"combo\"; player text says \"sync\"");
                    s.Shots.Add(x);
                }
            }
            if (s.Seconds > Constants.CutsceneMaxSeconds) errors.Add($"{id}: runs {s.Seconds:0.0} s, over the {Constants.CutsceneMaxSeconds} s cap");
            return s;
        }
    }

    static string Str(JsonElement e, string k, string d) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : d;
    static float Num(JsonElement e, string k, float d) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? (float)v.GetDouble() : d;
    static Vector3 Vec(JsonElement e, string k)
    {
        if (!e.TryGetProperty(k, out var v) || v.ValueKind != JsonValueKind.Array || v.GetArrayLength() != 3) return Vector3.Zero;
        return new Vector3((float)v[0].GetDouble(), (float)v[1].GetDouble(), (float)v[2].GetDouble());
    }

    // ------------------------------------------------------------------ playing
    /// <summary>Play a cutscene under <paramref name="root"/>. Returns when it ends or is skipped. Null script = nothing happens.</summary>
    public static async Task<Cutscene> Play(Node root, PlayerController player, string id)
    {
        var errors = new List<string>();
        var data = Load(id, errors);
        if (data == null || errors.Count > 0)
        {
            foreach (var e in errors) GD.PushWarning("[cutscene] " + e);
            player?.Post(errors.Count > 0 ? "Cutscene has errors: " + errors[0] : "No such cutscene: " + id);
            return null;
        }
        if (Instance != null && IsInstanceValid(Instance)) Instance.Finish();
        var c = new Cutscene { Name = "Cutscene_" + id, Data = data, _player = player };
        root.AddChild(c);
        await c.Run();
        return c;
    }

    public override void _EnterTree() => Instance = this;
    public override void _ExitTree() { if (Instance == this) Instance = null; Restore(); }

    async Task Run()
    {
        Playing = true;
        Remiris.Diagnostics.FlightRecorder.Note("cutscene", "start " + Data.Id);
        _anchor = Data.Anchor switch
        {
            "player" when _player != null => _player.GlobalPosition,
            _ => Vector3.Zero,
        };
        string stage = Data.Anchor.StartsWith("stage:") ? Data.Anchor["stage:".Length..] : StageOf.TryGetValue(Data.Id, out var so) ? so : "";
        Frame = stage != "" && Stages.TryGetValue(stage, out var sf) ? sf : new Transform3D(Basis.Identity, _anchor);
        BuildActors();
        Stage = Remiris.Art.CutsceneStage.Begin(this);   // art staging (12/04): set, light, bodies; may re-block the shots
        BuildUi();
        _prev = GetViewport().GetCamera3D();
        _cam = new Camera3D { Name = "CutsceneCam" };
        AddChild(_cam);
        _cam.MakeCurrent();
        if (_player != null) { _lockWas = _player.CutsceneLock; _player.CutsceneLock = true; if (_player.Hud != null) { _hudWas = _player.Hud.Visible; _player.Hud.Visible = false; } }
        HideWorldLabels();
        Remiris.Debugging.SessionLog.Beat("cutscene." + Data.Id + ".start", 0f);
        float total = 0f;
        for (int i = HoldShot > 0 ? Mathf.Min(HoldShot, Data.Shots.Count) - 1 : 0; i < Data.Shots.Count && !Skipped; i++)
        {
            ShotIndex = i; ShotsPlayed++;
            var s = Data.Shots[i];
            Remiris.Debugging.SessionLog.Beat($"cutscene.{Data.Id}.shot{i + 1}", total);
            if (s.Sound.Length > 0) Remiris.Audio.AudioHooks.Play(s.Sound);
            _line.Text = s.Line.Length == 0 ? "" : (s.Who.Length > 0 ? s.Who + ": " : "") + s.Line;
            if (s.Line.Length > 0) LinesShown++;
            ShotChanges(s);
            float t = 0f;
            bool answered = s.Answer.Length == 0;
            while (t < s.Seconds && !Skipped)
            {
                if (!IsInsideTree()) return;
                float dt = (float)GetProcessDeltaTime();
                t += dt; total += dt;
                if (HoldShot > 0) t = Mathf.Min(t, s.Seconds * 0.5f);   // frozen for staging: still shows the line, still skippable
                ShotFraction = Mathf.Clamp(t / s.Seconds, 0f, 1f);
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(t / s.Seconds, 0f, 1f));
                var from = Frame * (s.HasTo ? s.From.Lerp(s.To, k) : s.From);
                var look = s.LookActor.Length > 0 && _actors.TryGetValue(s.LookActor, out var la) && la.Count > 0
                    ? la[0].GlobalPosition + Vector3.Up * 1.5f : Frame * s.Look;
                _cam.GlobalPosition = from;
                if ((look - from).LengthSquared() > 0.01f) _cam.LookAt(look, Vector3.Up);
                _cam.Fov = s.Fov;
                if (!answered && t >= s.Seconds * Constants.CutsceneAnswerAt)
                {   // the crowd answers the line (a second, quieter caption)
                    answered = true; AnswersShown++;
                    _line.Text += "\n" + s.Answer;
                    Remiris.Audio.AudioHooks.Play("story_card");
                }
                _hold = !Locked && Input.IsActionPressed(Remiris.Core.InputActions.Jump) ? _hold + dt : 0f;
                _hint.Modulate = new Color(1, 1, 1, 0.45f + 0.55f * Mathf.Clamp(_hold / Constants.CutsceneSkipHold, 0f, 1f));
                if (_hold >= Constants.CutsceneSkipHold || _skipNow) Skipped = true;
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
        }
        Remiris.Debugging.SessionLog.Beat("cutscene." + Data.Id + (Skipped ? ".skipped" : ".end"), total);
        Finish();
    }

    /// <summary>A first-playthrough lock (locked_first_view): no hold-to-skip.</summary>
    public bool Locked => Data != null && Data.LockedFirstView && !StoryFlags.All.Any(f => f.StartsWith("ngplus."));

    /// <summary>Story lane 12/10: lay down and darken the actors a shot names.</summary>
    void ShotChanges(Shot s)
    {
        foreach (var id in s.Down)
            if (_actors.TryGetValue(id, out var bodies))
                foreach (var b in bodies) { b.Rotation = new Vector3(-Mathf.Pi * 0.5f, b.Rotation.Y, 0f); b.Position += Vector3.Up * 0.18f; }
        if (s.Dark.Count == 0) return;
        _darkMat ??= new StandardMaterial3D { AlbedoColor = new Color(0.05f, 0.04f, 0.05f), Roughness = 0.35f, Metallic = 0.2f };
        foreach (var id in s.Dark)
            if (_actors.TryGetValue(id, out var bodies))
                foreach (var b in bodies)
                    foreach (var g in b.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>()) g.MaterialOverride = _darkMat;
    }
    StandardMaterial3D _darkMat;

    void Finish()
    {
        if (!Playing) return;
        Playing = false;
        Remiris.Diagnostics.FlightRecorder.Note("cutscene", "end " + Data?.Id);
        Restore();
        QueueFree();
    }

    void Restore()
    {
        if (_restored) return;
        _restored = true;
        if (_player != null && IsInstanceValid(_player)) { _player.CutsceneLock = _lockWas; if (_player.Hud != null && _hudWas) _player.Hud.Visible = true; _hudWas = false; }
        foreach (var n in _hidden) if (IsInstanceValid(n)) n.Visible = true;
        _hidden.Clear();
        if (_prev != null && IsInstanceValid(_prev) && _prev.IsInsideTree()) _prev.MakeCurrent();
        _prev = null;
    }

    /// <summary>Signs and name tags float through a shot. Hide the ones showing (not our own actors'), and put them back after.</summary>
    void HideWorldLabels()
    {
        foreach (var n in GetTree().Root.FindChildren("*", "Label3D", true, false))
            if (n is Label3D lab && lab.Visible && !IsAncestorOf(lab)) { lab.Visible = false; _hidden.Add(lab); }
    }

    void BuildActors()
    {
        foreach (var a in Data.Actors)
        {
            var list = new List<Node3D>();
            for (int n = 0; n < a.Count; n++)
            {
                var node = new Node3D { Name = a.Id + (a.Count > 1 ? "_" + n : "") };
                AddChild(node);
                node.GlobalPosition = Frame * (a.Pos + a.Step * n);
                {   // the yaw through the frame (a stage frame may be mirrored, so turn the facing, not the angle)
                    float yr = Mathf.DegToRad(a.Yaw);
                    var fw = Frame.Basis * new Vector3(-Mathf.Sin(yr), 0f, -Mathf.Cos(yr));
                    node.Rotation = new Vector3(0, Mathf.Atan2(-fw.X, -fw.Z), 0);
                }
                if (a.Kind == "thrall") BuildThrall(node, false);
                else
                {
                    var look = HumanRig.CastLook(a.Id) ?? new HumanRig.Look();   // the named cast keep their looks (12/09)
                    bool cast = HumanRig.CastLook(a.Id) != null;
                    if (!cast && a.Kind == "robed") { look.Shirt = new Color("#55555C"); look.Pants = new Color("#3C3C42"); look.Skirt = new Color("#4A4A52"); look.Hair = new Color("#2A2A2E"); }
                    if (!cast && a.Shirt.Length > 0) look.Shirt = new Color(a.Shirt);
                    if (!cast && a.Pants.Length > 0) look.Pants = new Color(a.Pants);
                    if (!cast && a.Hair.Length > 0) look.Hair = new Color(a.Hair);
                    HumanRig.MakeNpc(node, a.Height, look);
                }
                if (a.Label.Length > 0 && n == 0)
                    node.AddChild(new Label3D { Text = a.Label, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 32, PixelSize = 0.004f, OutlineSize = 8, Position = new Vector3(0, a.Height + 0.4f, 0), Modulate = new Color(1f, 0.9f, 0.9f, 0.85f) });
                list.Add(node);
            }
            _actors[a.Id] = list;
        }
    }

    /// <summary>A crouched placeholder Thrall: dark hunched body, pale eyes. Stand-in until the cutscene can pose real ones.</summary>
    internal static void BuildThrall(Node3D node, bool silhouette)
    {
        if (!silhouette && Remiris.Art.ProxyArt.On && Remiris.Combat.CombatAnim.LoadModel("cult_thrall_anims.glb") is { } model)
        {   // v10 art: the fighting Thrall's own body (cult_thrall), hunched on its idle loop; the model faces +Z, the actor -Z
            Remiris.Art.ProxyArt.Toon(model); Remiris.Art.ProxyArt.Mark(model);
            model.Name = Remiris.Art.ProxyArt.LookName;
            node.AddChild(model); model.Rotation = new Vector3(0f, Mathf.Pi, 0f);
            Remiris.Art.ProxyArt.LoopIdle(model);
            return;
        }
        var dark = new StandardMaterial3D { AlbedoColor = new Color("#1E1A1C"), Roughness = 0.9f };
        node.AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.32f, Height = 1.1f }, MaterialOverride = dark, Position = new Vector3(0, 0.55f, 0), RotationDegrees = new Vector3(55, 0, 0) });
        node.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.2f, Height = 0.4f }, MaterialOverride = dark, Position = new Vector3(0, 0.8f, -0.45f) });
        if (silhouette) return;
        var eye = new StandardMaterial3D { AlbedoColor = new Color("#E8E0C8"), EmissionEnabled = true, Emission = new Color("#E8E0C8"), EmissionEnergyMultiplier = 1.5f };
        foreach (float x in new[] { -0.07f, 0.07f })
            node.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.03f, Height = 0.06f }, MaterialOverride = eye, Position = new Vector3(x, 0.84f, -0.63f) });
    }

    void BuildUi()
    {
        _ui = new CanvasLayer { Layer = 45 };
        AddChild(_ui);
        foreach (bool top in new[] { true, false })
        {
            var bar = new ColorRect { Color = Colors.Black };
            bar.SetAnchorsPreset(top ? Control.LayoutPreset.TopWide : Control.LayoutPreset.BottomWide);
            bar.CustomMinimumSize = new Vector2(0, 72);
            if (top) bar.OffsetBottom = 72; else bar.OffsetTop = -72;
            _ui.AddChild(bar);
        }
        _line = new Label { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _line.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        _line.OffsetTop = -190; _line.OffsetBottom = -84; _line.OffsetLeft = 120; _line.OffsetRight = -120;
        _line.AddThemeFontSizeOverride("font_size", 26);
        _line.AddThemeColorOverride("font_outline_color", Colors.Black);
        _line.AddThemeConstantOverride("outline_size", 8);
        _ui.AddChild(_line);
        _hint = new Label { Text = (Data.Draft ? StoryDraft.Tag + "   " : "") + (Locked ? "" : "Hold Jump to skip"), HorizontalAlignment = HorizontalAlignment.Right };
        _hint.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        _hint.OffsetTop = -52; _hint.OffsetBottom = -16; _hint.OffsetRight = -24;
        _hint.AddThemeFontSizeOverride("font_size", 16);
        _ui.AddChild(_hint);
    }
}
