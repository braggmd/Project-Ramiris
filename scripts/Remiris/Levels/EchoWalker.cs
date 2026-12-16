using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;
using Remiris.Core;
using Remiris.Player;

namespace Remiris.Levels;

/// <summary>v9.0 M5: a room's Echo, the pale figures of the King who walked it before. One per room that has an
/// "echo" in its block-out. It waits for the file's "after" ("on entry", or "first cast or 60 s": the player's first
/// cast in the room, or that many seconds after entering), then walks the echo path at walking pace, shows the beat as
/// a subtitle line, and fades out at the end. A room's echo with no path (fork rooms, open sites) walks a short line
/// across the room. Two figures when the beat names two ("the two", "they"). "sets" is set as a story flag when it ends;
/// every room's echo seen sets labyrinth.&lt;name&gt;.echo.seen. The cutscene the beat names (lab_hoar_echo) is the game
/// thread's: Started carries the room for it.</summary>
public partial class EchoWalker : Node3D
{
    public Blockout Level;
    public BlockoutData.Room Room;
    public enum State { Waiting, Walking, Done }
    public State Now { get; private set; } = State.Waiting;
    public float Delay { get; private set; } = -1f;   // seconds after entry (or -1: on entry)
    public bool WaitsForCast { get; private set; }
    public readonly List<Vector3> Path = new();
    public readonly List<Node3D> Figures = new();
    public static event System.Action<EchoWalker> Started, Ended;
    /// <summary>The talk id played when a follow-echo starts. Empty for every other echo.</summary>
    public string PlayedTalk { get; private set; } = "";
    float _t, _walked, _length, _fade = 1f;
    bool _entered, _cast;

    static readonly StandardMaterial3D Glow = new()
    {
        AlbedoColor = new Color(0.9f, 0.95f, 1f, 0.45f),
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        EmissionEnabled = true,
        Emission = new Color("#DDEBFF"),
        EmissionEnergyMultiplier = 1.2f,
    };

    public static List<EchoWalker> AttachAll(Blockout b)
    {
        var list = new List<EchoWalker>();
        foreach (var r in b.Data.AllRooms.Where(r => r.HasEcho && (r.Echo.Count >= 2 || r.EchoBeat != "")))
        {
            var e = new EchoWalker { Name = "Echo_" + r.Id, Level = b, Room = r };
            e.Setup();
            b.AddChild(e);
            list.Add(e);
        }
        return list;
    }

    void Setup()
    {
        var after = Room.EchoAfter.ToLowerInvariant();
        var m = Regex.Match(after, @"(\d+(\.\d+)?)\s*s");
        if (m.Success) Delay = float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        WaitsForCast = after.Contains("cast");
        var pts = Room.Echo.Count >= 2 ? Room.Echo.ToList()
            : Room.Open ? new List<Vector3> { new(-2f, 0, -Room.Radius * 0.6f), new(0, 0, 0), new(2f, 0, Room.Radius * 0.6f) }
            : new List<Vector3> { new(0, 0, 1.5f), new(0, 0, Mathf.Min(Room.L - 1.5f, 12f)) };
        Path.AddRange(pts.Select(p => Blockout.Local(Room, p) + Vector3.Up * 0.05f));
        for (int i = 1; i < Path.Count; i++) _length += Path[i].DistanceTo(Path[i - 1]);
        bool two = Regex.IsMatch(Room.EchoBeat, @"\b(the two|they|two figures|she|both)\b", RegexOptions.IgnoreCase);
        for (int i = 0; i < (two ? 2 : 1); i++)
        {
            var f = new Node3D { Name = "Figure" + i, Visible = false };
            if (Remiris.Art.ProxyArt.On) EchoBody(f, i);
            else
            {
                var body = new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.28f, Height = 1.8f }, MaterialOverride = Glow };
                f.AddChild(body);
                body.Position = Vector3.Up * 0.9f;
            }
            f.AddChild(new OmniLight3D { Name = "EchoLight", LightColor = new Color("#BFD8FF"), LightEnergy = 2.2f, OmniRange = 12f, Position = Vector3.Up * 1.6f });
            AddChild(f);
            Figures.Add(f);
        }
    }

    /// <summary>v10 art: the echo is a person, not a capsule: the game's own human figure (it walks by its own speed),
    /// every part in the pale echo glow. The figure faces +Z along its path; the rig faces -Z, so it turns under a holder.</summary>
    static void EchoBody(Node3D f, int i)
    {
        var hold = new Node3D { Name = "EchoBody", Rotation = new Vector3(0f, Mathf.Pi, 0f) };
        f.AddChild(hold);
        var rig = Remiris.Characters.HumanRig.MakeNpc(hold, i == 0 ? 1.8f : 1.68f, new Remiris.Characters.HumanRig.Look { Skirt = i == 1 ? new Color("#DDEBFF") : null });
        foreach (var m in rig.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
        {
            m.MaterialOverride = Glow;
            m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
    }

    public override void _Ready()
    {
        Level.RoomEntered += OnEntered;
        var caster = Level.Player != null && IsInstanceValid(Level.Player) ? Level.Player.FindChildren("*", "", true, false).OfType<Remiris.Field.PolarityCaster>().FirstOrDefault() : null;
        if (caster != null) caster.OnCast += (_, _, _, _, _) => { if (Level.CurrentRoom == Room.Id) Cast(); };
    }

    public override void _ExitTree() { if (Level != null) Level.RoomEntered -= OnEntered; }

    void OnEntered(string room) { if (room == Room.Id) _entered = true; }

    /// <summary>The player cast in this room (the caster hook calls it; tests can too).</summary>
    public void Cast() => _cast = true;

    /// <summary>Start walking now, whatever the trigger.</summary>
    public void Begin()
    {
        if (Now != State.Waiting) return;
        Now = State.Walking;
        _walked = 0f; _fade = 1f;
        foreach (var f in Figures) f.Visible = true;
        Place();
        if (Room.EchoBeat != "" && DevFlag.On) Level.Player?.Post("Echo: " + Room.EchoBeat);   // story lane 12/10: the beat is a build note, dev text only
        Started?.Invoke(this);
        if (Room.Follow) PlayTalk(Remiris.Core.StoryFlags.Has("pyre_store_burned") ? "lab_pyre_echo_burned" : "lab_pyre_echo");
        else if (Regex.Match(Room.EchoBeat, @"\blab_[a-z_]+_echo\b") is { Success: true } named) PlayTalk(named.Value);   // story lane 12/10: the talk the beat names (lab_hoar_echo at the Fork)
        else if (Regex.Match(Room.EchoSets, @"^labyrinth\.([a-z]+)\.echo") is { Success: true } last) PlayTalk(EchoTalkFor(last.Groups[1].Value));   // the labyrinth's last echo plays its talk
    }

    /// <summary>The echo talk's id for a labyrinth: lab_volt_echo, lab_hoar_echo, lab_dawn_echo.</summary>
    public static string EchoTalkFor(string lab) => "lab_" + (lab switch { "hoarfrost" => "hoar", "dawnlight" => "dawn", _ => lab }) + "_echo";

    void PlayTalk(string talk)
    {
        PlayedTalk = talk;
        var errs = new System.Collections.Generic.List<string>();
        var script = Remiris.Story.Dialogue.Load(talk, errs);
        if (script == null) return;
        // story lane 12/10: every line of the talk, one at a time on the subtitle bar while he walks and waits
        _lines.Clear(); _lineT = 0f;
        var id = script.StartNow;
        for (int guard = 0; guard < 32 && id is { Length: > 0 } && script.Nodes.TryGetValue(id, out var node); guard++)
        {
            if (node.Line is { Length: > 0 })   // 12/13: a paragraph plays as subtitle-sized pieces
                foreach (var piece in Remiris.Story.Dialogue.Sentences(node.Line))
                    _lines.Add(node.Who is { Length: > 0 } w && w != "Narration" ? $"{w}: {piece}" : piece);
            id = node.Next;
        }
        LinesShown = 0;
        ShowNextLine();
        Remiris.Story.Dialogue.RaiseEnded(talk);
    }

    readonly List<string> _lines = new();
    float _lineT;
    /// <summary>How many of the follow talk's lines have been shown so far.</summary>
    public int LinesShown { get; private set; }
    public int LineCount => _lines.Count;
    void ShowNextLine()
    {
        if (LinesShown >= _lines.Count) return;
        var line = _lines[LinesShown++];
        Level.Player?.Post(line);
        Remiris.Story.CombatBarks.SubtitleLine(line);
        _lineT = 0f;
    }

    public override void _PhysicsProcess(double delta) => Step((float)delta);

    public void Step(float d)
    {
        if (LinesShown < _lines.Count && (_lineT += d) >= Remiris.Shared.Constants.SubtitleSeconds) ShowNextLine();
        switch (Now)
        {
            case State.Waiting:
                if (!_entered) return;
                _t += d;
                bool go = WaitsForCast ? _cast || (Delay >= 0f && _t >= Delay) : _t >= Mathf.Max(0f, Delay) + LevelTuning.EchoOnEntryDelay;
                if (go) Begin();
                break;
            case State.Walking:
                if (_walked < _length)
                {
                    _walked += LevelTuning.EchoWalkSpeed * d;
                    Place();
                }
                if (_walked >= _length)
                {
                    if (Room.Follow && PlayerDistance() > Remiris.Shared.Constants.EchoFollowMeters) { Place(); break; }
                    _fade -= d / LevelTuning.EchoFadeSeconds;
                    foreach (var f in Figures) f.Scale = Vector3.One * Mathf.Max(0.05f, _fade);
                    if (_fade <= 0f) Finish();
                }
                break;
        }
    }

    float PlayerDistance()
    {
        if (Level?.Player == null || !IsInstanceValid(Level.Player) || Figures.Count == 0) return 999f;
        return Level.Player.GlobalPosition.DistanceTo(Figures[0].GlobalPosition);
    }

    void Finish()
    {
        Now = State.Done;
        foreach (var f in Figures) f.Visible = false;
        if (Room.EchoSets.Split(' ', System.StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() is { } flag) StoryFlags.Set(flag);   // "labyrinth.pyre.echo when he fades..." sets the first word
        if (Level.Echoes.All(e => e.Now == State.Done) && Level.Data.Labyrinth != "") StoryFlags.Set($"labyrinth.{Level.Data.Labyrinth}.echo.seen");
        Ended?.Invoke(this);
    }

    /// <summary>Figures along the path, the second one a step behind and to the side.</summary>
    void Place()
    {
        for (int i = 0; i < Figures.Count; i++)
        {
            var (at, dir) = Along(Mathf.Max(0f, _walked - i * 1.2f));
            var side = dir.Cross(Vector3.Up) * (i == 0 ? 0f : 0.9f);
            Figures[i].Position = at + side;
            if (dir.LengthSquared() > 0.01f) Figures[i].Rotation = new Vector3(0, Mathf.Atan2(dir.X, dir.Z), 0);
        }
    }

    (Vector3 at, Vector3 dir) Along(float dist)
    {
        for (int i = 1; i < Path.Count; i++)
        {
            float seg = Path[i].DistanceTo(Path[i - 1]);
            if (dist <= seg || i == Path.Count - 1)
                return (Path[i - 1].Lerp(Path[i], seg < 0.01f ? 1f : Mathf.Min(1f, dist / seg)), ((Path[i] - Path[i - 1]) with { Y = 0 }).Normalized());
            dist -= seg;
        }
        return (Path[0], Vector3.Back);
    }
}
