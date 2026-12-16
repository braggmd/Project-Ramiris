using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Story;

namespace Remiris.Debugging;

/// <summary>
/// 12/16 pad play-through: New Game's Festival course played with a controller and nothing else. Nothing in the bot
/// family walks the Festival (they skip it beat by beat), so this one does: the left stick steers the child toward the
/// next beat (camera-relative, as a player would push it), cards and talks are answered with the south button, and
/// the stair fight is fought (stick and buttons) or lost. It writes what a pad player would trip on: beats it could not
/// reach by stick (and where it stuck), seconds per beat, on-screen text that names keyboard or mouse keys while the pad
/// is in use, and cards the south button did not answer.
///   godot --headless --path . --fixed-fps 60 -- --new-game --pad-walk[=REPORT.txt]
/// </summary>
public sealed class PadWalk
{
    public static PadWalk Active;
    public string ReportPath = "";
    readonly List<string> _lines = new();
    readonly HashSet<string> _kbText = new();
    readonly Dictionary<string, float> _beatAt = new();
    float _t, _beatT, _bestD = 1e9f, _stuckT, _cardT, _scanT, _southT;
    string _target = "", _quest = "", _card = "";
    int _cards, _cardsForced, _stucks;
    bool _done, _south;

    public static void Boot()
    {
        foreach (var a in OS.GetCmdlineUserArgs())
            if (a == "--pad-walk" || a.StartsWith("--pad-walk="))
                Active = new PadWalk { ReportPath = a.StartsWith("--pad-walk=") ? a["--pad-walk=".Length..] : "" };
    }

    void Note(string s) { _lines.Add(s); GD.Print("[pad-walk] " + s); }

    static void Axis(JoyAxis axis, float v) => Input.ParseInputEvent(new InputEventJoypadMotion { Device = 0, Axis = axis, AxisValue = v });
    static void Button(JoyButton b, bool down) => Input.ParseInputEvent(new InputEventJoypadButton { Device = 0, ButtonIndex = b, Pressed = down });

    /// <summary>Words a pad player should never be told to press.</summary>
    static readonly string[] KeyboardWords = { "WASD", "mouse", "Mouse", "LMB", "RMB", "MMB", "Shift", "Ctrl", "Space", "Spacebar", "Esc", "Tab ", "[E]", "[F]", "[Q]", "[R]", "key ", " keys", "click", "Click" };

    public void Tick(SceneTree tree, float dt)
    {
        if (_done) return;
        _t += dt;
        var c = Campaign.Instance;
        var p = tree.GetFirstNodeInGroup("player") as PlayerController;
        if (_t > 1f) InputDevice.Force = InputDevice.Kind.Xbox;
        if ((_scanT += dt) >= 0.5f) { _scanT = 0f; ScanText(tree); }
        if (_south) { if ((_southT += dt) > 0.08f) { Button(JoyButton.A, false); _south = false; } }
        if (c == null || !GodotObject.IsInstanceValid(c) || p == null) { if (_t > 120f) Finish("no campaign after 120 s"); return; }

        var q = Remiris.Systems.QuestCampaign.Current;
        if (q != _quest) { Note($"quest now {q} (at {_t:0} s, Festival {(FestivalCourse.Live != null ? "open" : "closed")}, next beat {FestivalCourse.Live?.NextBeat})"); _quest = q; }
        // cards: the south button, as a pad player answers them
        if (c.Ui != null && c.Ui.CardOpen)
        {
            string card = c.Ui.CardTitle + "|" + c.Ui.CardBody + "|" + c.Ui.WheelUp;
            if (card != _card) { _card = card; _cardT = 0f; if (_cards++ < 400) Note($"card: {(c.Ui.WheelUp ? "[wheel] " : "")}{Short(c.Ui.CardTitle)}: {Short(c.Ui.CardBody)}"); }
            Axis(JoyAxis.LeftX, 0f); Axis(JoyAxis.LeftY, 0f);
            _cardT += dt;
            if (_cardT >= 0.7f && !_south && Mathf.PosMod(_cardT, 0.7f) < dt * 1.5f) { Button(JoyButton.A, true); _south = true; _southT = 0f; }
            if (_cardT >= 6f) { _cardsForced++; Note($"card not answered by the south button in 6 s: '{Short(c.Ui.CardTitle)}' / '{Short(c.Ui.CardBody)}'"); c.Ui.Choice = 0; _cardT = 0f; }
            return;
        }
        _cardT = 0f; _card = "";

        var course = FestivalCourse.Live;
        if (course == null || !GodotObject.IsInstanceValid(course))
        {
            if (_beatAt.Count > 0) Finish("the Festival is over");
            else if (_t > 300f) Finish("no Festival course in 300 s");
            return;
        }
        if (course.Done) { Finish("the course is done"); return; }

        // the stair fight: square up and swing (a pad player mashing X); a loss is the expected road
        if (course.StairFighting && course.StairPack is { } pack && GodotObject.IsInstanceValid(pack))
        {
            Steer(p, pack.GlobalPosition, 1.4f);
            if (Mathf.PosMod(_t, 0.4f) < dt) { Button(JoyButton.X, true); }
            else if (Mathf.PosMod(_t, 0.4f) > 0.15f) Button(JoyButton.X, false);
            return;
        }

        string next = course.NextBeat;
        if (next != _target)
        {
            if (_target.Length > 0) { _beatAt[_target] = _beatT; Note($"reached {_target} in {_beatT:0.0} s (at {_t:0} s)"); }
            _target = next; _beatT = 0f; _bestD = 1e9f; _stuckT = 0f;
        }
        if (next.Length == 0) { Steer(p, course.W(237f, -75f, 2f), 1f); return; }   // every beat met: up the stair to the gate room
        _beatT += dt;
        var b = course.Beats.First(x => x.Data.Id == next);
        var at = course.W(b.At.X, b.At.Y, 0.1f);
        float d = (p.GlobalPosition - at).Slide(Vector3.Up).Length();
        if (p.CutsceneLock) { _stuckT = 0f; _bestD = 1e9f; }   // a scene holds the body: not the walk's fault
        else if (d < _bestD - 0.5f) { _bestD = d; _stuckT = 0f; }
        else if ((_stuckT += dt) >= 10f)
        {
            _stucks++; _stuckT = 0f; _bestD = 1e9f;
            Note($"STUCK going to {next}: {d:0.0} m short at {course.Frame(p.GlobalPosition)} (course frame); put there by hand [{Why(p)}]");
            p.TeleportTo(at, p.Rotation.Y);
            return;
        }
        // a player who meets a wall slides along it: past 1.5 s without gain, push 70 degrees off the line, alternating sides
        float off = _stuckT > 1.5f ? (((int)((_stuckT - 1.5f) / 2f)) % 2 == 0 ? 1.2f : -1.2f) : 0f;
        Steer(p, at, b.Radius * 0.5f, off);
    }

    /// <summary>The left stick toward a point, read through the camera's yaw as a player pushes it.</summary>
    /// <summary>What holds the body still, if anything (a stuck walk is either the walker's straight line or this).</summary>
    static string Why(PlayerController p) =>
        $"lock={p.CutsceneLock} menu={p.MenuOpen} pause={p.PauseOpen} down={p.Downed} dead={p.Health?.IsDead} stone={Remiris.Characters.Petrify.IsStone(p)} stagger={p.StaggerT:0.0} stun={p.StunT:0.0} grabbed={p.Grabbed} stick={Input.GetJoyAxis(0, JoyAxis.LeftX):0.0},{Input.GetJoyAxis(0, JoyAxis.LeftY):0.0}";

    static void Steer(PlayerController p, Vector3 at, float stop, float turn = 0f)
    {
        var to = (at - p.GlobalPosition).Slide(Vector3.Up).Rotated(Vector3.Up, turn);
        if (to.Length() <= stop) { Axis(JoyAxis.LeftX, 0f); Axis(JoyAxis.LeftY, 0f); return; }
        var cam = p.Cam?.Camera;
        var fwd = cam != null ? (-cam.GlobalBasis.Z).Slide(Vector3.Up).Normalized() : Vector3.Forward;
        var right = cam != null ? cam.GlobalBasis.X.Slide(Vector3.Up).Normalized() : Vector3.Right;
        var dir = to.Normalized();
        float x = dir.Dot(right), y = -dir.Dot(fwd);
        var v = new Vector2(x, y);
        if (v.Length() > 0.01f) v = v.Normalized();
        Axis(JoyAxis.LeftX, v.X); Axis(JoyAxis.LeftY, v.Y);
    }

    void ScanText(SceneTree tree)
    {
        if (InputDevice.Current == InputDevice.Kind.Keyboard) return;
        foreach (var n in Walk(tree.Root))
        {
            string text = n switch { Label l when l.IsVisibleInTree() => l.Text, RichTextLabel r when r.IsVisibleInTree() => r.GetParsedText(), Label3D l3 when l3.IsVisibleInTree() => l3.Text, _ => null };
            if (string.IsNullOrWhiteSpace(text)) continue;
            foreach (var w in KeyboardWords)
                if (text.Contains(w)) { var key = $"{w}: {Short(text)}"; if (_kbText.Add(key)) Note($"keyboard words on screen with a pad in hand ({n.Name}): {Short(text)}"); break; }
        }
    }

    static IEnumerable<Node> Walk(Node n)
    {
        yield return n;
        foreach (var c in n.GetChildren()) foreach (var x in Walk(c)) yield return x;
    }

    static string Short(string s) { s = (s ?? "").Replace('\n', ' '); return s.Length > 110 ? s[..110] + "..." : s; }

    void Finish(string why)
    {
        if (_done) return;
        _done = true;
        Axis(JoyAxis.LeftX, 0f); Axis(JoyAxis.LeftY, 0f); Button(JoyButton.A, false); Button(JoyButton.X, false);
        var course = FestivalCourse.Live;
        Note($"done ({why}): {_t:0} s, beats reached {_beatAt.Count}, stuck {_stucks}, cards {_cards} (forced {_cardsForced}), keyboard texts {_kbText.Count}, stair={(course?.StairFightEnd ?? "?")}");
        if (ReportPath.Length > 0) System.IO.File.WriteAllLines(ReportPath, _lines);
        (Engine.GetMainLoop() as SceneTree)?.Quit();
    }
}
