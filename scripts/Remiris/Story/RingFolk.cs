using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Characters;
using Remiris.World;

namespace Remiris.Story;

/// <summary>v9 (audit Phase D): people who keep hours. A small cast in the Ring during open play, each with a place
/// to be for each part of the day, and home (out of sight) at night apart from the Guard. Who they are and where
/// they stand is [DRAFT - Claude], kept in one table.</summary>
public partial class RingFolk : Node3D
{
    public sealed record Person(string Name, string Role, Color Shirt, Vector3? Dawn, Vector3? Day, Vector3? Dusk, Vector3? Night);

    /// <summary>Offsets from the plaza centre. Null = at home, not in the street.</summary>
    public static readonly Person[] Cast =
    {
        new("Hesper", "lamp trimmer", new Color("#C9A24A"), new(-10, 0, 14), null, new(8, 0, 12), new(0, 0, 20)),
        new("Old Marn", "bread seller", new Color("#B5754A"), new(12, 0, 20), new(12, 0, 20), new(12, 0, 20), null),
        new("Ysolde", "letter runner", new Color("#5A7FA8"), new(-4, 0, 26), new(14, 0, 8), new(-14, 0, 10), null),
        new("Dace", "Ring Guard", new Color("#2E4A6B"), new(0, 0, 30), new(-12, 0, 22), new(0, 0, 30), new(6, 0, 28)),
        new("Perrin", "Ring Guard", new Color("#2E4A6B"), null, new(10, 0, 28), new(-8, 0, 30), new(-6, 0, 28)),
        new("Tam", "street sweeper", new Color("#6E6A5A"), new(4, 0, 16), new(-6, 0, 12), null, null),
        new("Widow Ansel", "stall keeper", new Color("#7A4A6B"), null, new(-14, 0, 18), new(-14, 0, 18), null),
        new("Kip", "errand child", new Color("#8FA85A"), null, new(2, 0, 22), new(6, 0, 18), null),
        new("Garrow", "Ring smith", new Color("#4A3A2E"), new(16, 0, 14), new(16, 0, 14), new(16, 0, 14), null),   // [DRAFT - Claude] smith upgrades (Oriid card 12/03)
    };

    /// <summary>Who has something to say (data/dialogue file per name).</summary>
    public static readonly Dictionary<string, string> Talks = new() { ["Old Marn"] = "ring_marn", ["Dace"] = "ring_dace", ["Garrow"] = SmithTalk, ["Hesper"] = "ring_hesper", ["Widow Ansel"] = "ring_ansel" };   // 12/13: tier 2 regulars
    /// <summary>Talking to the smith opens the smith's catalog page, not a conversation.</summary>
    public const string SmithTalk = "@smith";

    /// <summary>The nearest person out in the street within reach who has something to say, or null.</summary>
    public Person NearestTalker(Vector3 at, float reach)
    {
        Person best = null; float bestD = reach;
        foreach (var (who, body, _) in _people)
        {
            if (!body.Visible || !Talks.ContainsKey(who.Name)) continue;
            var to = body.GlobalPosition - at; to.Y = 0f;
            if (to.Length() <= bestD) { bestD = to.Length(); best = who; }
        }
        return best;
    }

    /// <summary>The body standing in for a named person (the talk line floats over it), or null.</summary>
    public Node3D BodyOf(string name)
    {
        foreach (var (who, body, _) in _people) if (who.Name == name && IsInstanceValid(body) && body.Visible) return body;
        return null;
    }

    public static RingFolk Instance { get; private set; }
    readonly List<(Person who, Node3D body, HumanRig rig)> _people = new();
    Vector3 _center;
    public int OutNow => _people.Count(p => p.body.Visible);
    public IEnumerable<string> NamesOut => _people.Where(p => p.body.Visible).Select(p => p.who.Name);

    /// <summary>People the street director is steering; their daily walk waits.</summary>
    public readonly HashSet<string> Directed = new();
    public (Person who, Node3D body)? NearestOut(Vector3 at, float range, System.Func<Person, bool> only = null)
    {
        (Person who, Node3D body)? best = null; float bestD = range;
        foreach (var (who, body, _) in _people)
        {
            if (!body.Visible || (only != null && !only(who))) continue;
            var to = body.GlobalPosition - at; to.Y = 0f;
            if (to.Length() <= bestD) { bestD = to.Length(); best = (who, body); }
        }
        return best;
    }

    public static RingFolk Build(Node root, Vector3 center)
    {
        if (Instance != null && IsInstanceValid(Instance)) return Instance;
        var f = new RingFolk { Name = "RingFolk", _center = center };
        root.AddChild(f);
        return f;
    }

    // 12/29 body variety: the regulars wear the crowd's rigged bodies, each their own build and job outfit (DRAFT picks)
    static readonly Dictionary<string, (string job, bool woman, int variant)> Bodies = new()
    {
        ["Hesper"] = ("lamp_trimmer", true, 0), ["Old Marn"] = ("bread_seller", false, 1), ["Ysolde"] = ("letter_runner", true, 2), ["Dace"] = ("guard", false, 3),
        ["Perrin"] = ("guard", false, 4), ["Tam"] = ("sweeper", false, 5), ["Widow Ansel"] = ("stall_keeper", true, 0), ["Garrow"] = ("smith", false, 1),
    };
    static HumanRig Dress(Node3D body, Person p)
    {
        if (!SkinnedBody.On || !Bodies.TryGetValue(p.Name, out var b))
            return HumanRig.MakeNpc(body, p.Role == "errand child" ? 1.3f : 1.72f, new HumanRig.Look { Shirt = p.Shirt, Pants = new Color("#2A2A30") });
        var who = CrowdLooks.For(b.job, "lumen_ring", b.variant, b.woman);
        who.Look.Shirt = p.Shirt; who.Look.CrowdKey += "|" + p.Name;   // their own colour, so their own mesh
        var rig = HumanRig.MakeCrowd(body, who.Height, who.Look, who.Shape);
        rig.NpcStride = who.Stride; rig.NpcArmAmp = who.ArmAmp; rig.NpcHunch = who.Hunch; rig.NpcSway = who.Sway; rig.NpcCarry = who.Carry; rig.NpcIdleClip = who.Idle;
        return rig;
    }

    static Vector3? Spot(Person p, DayPart part) => part switch { DayPart.Dawn => p.Dawn, DayPart.Day => p.Day, DayPart.Dusk => p.Dusk, _ => p.Night };

    public override void _EnterTree() => Instance = this;
    public override void _ExitTree() { if (Instance == this) Instance = null; CityClock.PartChanged -= OnPart; }

    public override void _Ready()
    {
        foreach (var p in Cast)
        {
            var body = new Node3D { Name = "Folk_" + p.Name.Replace(" ", "") };
            AddChild(body);
            var rig = Dress(body, p);
            body.AddChild(new Label3D
            {
                Text = $"{p.Name}\n{p.Role}",
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                FontSize = 28,
                PixelSize = 0.005f,
                OutlineSize = 8,
                Position = new Vector3(0, 2.1f, 0),
                Modulate = new Color(1, 1, 1, 0.8f),
            });
            _people.Add((p, body, rig));
            var at = Spot(p, CityClock.Part);
            body.Visible = at != null;
            body.Position = _center + (at ?? p.Day ?? p.Dawn ?? Vector3.Zero);
        }
        CityClock.PartChanged += OnPart;
    }

    void OnPart(DayPart part)
    {
        foreach (var (who, body, _) in _people)
            if (Spot(who, part) != null && !body.Visible) body.Visible = true;   // steps out of the door; _Process walks them to their place
    }

    public override void _Process(double delta)
    {
        var part = CityClock.Part;
        foreach (var (who, body, _) in _people)
        {
            if (Directed.Contains(who.Name)) continue;
            var at = Spot(who, part);
            if (at == null) { body.Visible = false; continue; }
            var goal = _center + at.Value;
            var to = goal - body.GlobalPosition; to.Y = 0f;
            if (to.Length() < 0.15f) continue;
            var step = to.Normalized() * Mathf.Min(to.Length(), Remiris.Shared.Constants.RingFolkWalkSpeed * (float)delta);
            body.GlobalPosition += step;
            body.LookAt(body.GlobalPosition + to.Normalized(), Vector3.Up);
        }
    }
}
