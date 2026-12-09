using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Systems;

namespace Remiris.World;

/// <summary>v9 world chemistry (OPTION, 12/04): first-time hints. Each world rule is taught once per save (story flag
/// hint.elem.&lt;id&gt;) on the prompt card line, the first time a player meets it: wet things dry before they burn, salt water
/// swallows a spark, smoke hides you, water and metal carry a shock, ice holds, rain douses, wind carries fire, a drawn
/// blade in a storm, drought, fire dying on mud, dark arenas, the tide. Words are in data/text/element_hints.json
/// [DRAFT - Claude]; the rule each fires on is here. A hint also fills its Field Grammar page when it has one.
/// Co-op: any seat meeting the rule counts; the card goes to that seat. Off in the test runners and scenarios
/// (<see cref="Enabled"/>), and quiet while clips record (CombatPrompts.Muted).</summary>
public partial class ElementHints : Node
{
    public const string Path = "res://data/text/element_hints.json", Prefix = "hint.elem.";
    public sealed record Hint(string Id, string Text, string Page);
    public static readonly Dictionary<string, Hint> All = new();
    public static bool Enabled = true;
    public static int Shown { get; private set; }
    public static string LastId { get; private set; } = "";
    public static string LastText { get; private set; } = "";
    /// <summary>Tests: seat positions (no player bodies needed); hints then show with no card.</summary>
    public static List<Vector3> SeatsOverride;
    static bool _loaded;
    float _tick;

    public static void Load()
    {
        All.Clear(); _loaded = true;
        if (!FileAccess.FileExists(Path)) return;
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(Path));
        foreach (var h in doc.RootElement.GetProperty("hints").EnumerateArray())
        {
            string S(string k) => h.TryGetProperty(k, out var v) ? v.GetString() ?? "" : "";
            All[S("id")] = new Hint(S("id"), S("text"), S("page"));
        }
    }

    static readonly HashSet<string> _seenNow = new();
    static int _seenVer = -1;
    /// <summary>Seen this save. Cached against StoryFlags.Version, so the per-event checks in a fire allocate nothing.</summary>
    public static bool Seen(string id)
    {
        if (_seenVer != StoryFlags.Version)
        {
            if (!_loaded) Load();
            _seenVer = StoryFlags.Version; _seenNow.Clear();
            foreach (var k in All.Keys) if (StoryFlags.Has(Prefix + k)) _seenNow.Add(k);
        }
        return _seenNow.Contains(id);
    }

    /// <summary>Teach a rule once. False if unknown, seen, or hints are off.</summary>
    public static bool Show(string id, Node3D seat = null)
    {
        if (!_loaded) Load();
        if (!Enabled || Seen(id) || !All.TryGetValue(id, out var h)) return false;
        StoryFlags.Set(Prefix + id);
        if (h.Page.Length > 0) GrammarNotebook.Fill(h.Page);
        Shown++; LastId = id; LastText = h.Text;
        if (!Remiris.Story.CombatPrompts.Muted && (seat ?? FirstSeat()) is Node3D s)
        {
            if (s.GetNodeOrNull<Remiris.Story.CombatPromptWatch>("CombatPromptWatch") is { } w) w.Display(h.Text);
            else if (s is Remiris.Player.PlayerController p) p.Post(h.Text);
        }
        return true;
    }

    public override void _EnterTree()
    {
        if (!_loaded) Load();   // parse now, not in the middle of the first big fire
        ElementWorld.Reacted += OnReacted;
        ElementWorld.Cast += OnCast;
    }

    public override void _ExitTree()
    {
        ElementWorld.Reacted -= OnReacted;
        ElementWorld.Cast -= OnCast;
    }

    static Node3D FirstSeat() => SeatNodes().FirstOrDefault();

    static List<Node3D> SeatNodes()
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return new();
        return Remiris.Coop.CoopWorld.Seats(tree).Where(p => GodotObject.IsInstanceValid(p) && p.IsInsideTree()).Cast<Node3D>().ToList();
    }

    static ulong _seatsFrame = ulong.MaxValue;
    static List<Vector3> _seats;
    /// <summary>Seat positions, once per physics frame.</summary>
    static List<Vector3> Seats()
    {
        if (SeatsOverride != null) return SeatsOverride;
        ulong f = Engine.GetPhysicsFrames();
        if (f != _seatsFrame || _seats == null) { _seatsFrame = f; _seats = SeatNodes().Select(n => n.GlobalPosition).ToList(); }
        return _seats;
    }

    static Node3D SeatNear(Vector3 at, float reach)
    {
        if (SeatsOverride != null) return null;
        return SeatNodes().Where(n => n.GlobalPosition.DistanceTo(at) <= reach).OrderBy(n => n.GlobalPosition.DistanceTo(at)).FirstOrDefault();
    }

    static bool Near(Vector3 at, float reach = 14f) => Seats().Any(s => s.DistanceTo(at) <= reach);

    /// <summary>A power landed: who cast it, and what it landed on.</summary>
    public static void OnCast(Vector3 at, Polarity pol, Node src)
    {
        if (!Enabled || Seen("wet_dries_first") && Seen("salt_volt") && Seen("mud_stops_fire")) return;
        if (!GrammarNotebook.ByPlayer(src) && SeatsOverride == null) return;
        var seat = src as Node3D;
        var cells = ElementWorld.Grid.In(at, 1.2f).ToList();
        switch (pol)
        {
            case Polarity.Thermal when cells.Any(c => c.Wet > 0f && c.Now is Surface.Grass or Surface.Brush or Surface.Planks or Surface.Cloth):
                Show("wet_dries_first", seat); break;
            case Polarity.Electrostatic when ElementWorld.Grid.SeaDepth != null && ElementWorld.Grid.SeaDepth(at.X, at.Z) > 0:
                Show("salt_volt", seat); break;
            case Polarity.Thermal when cells.Count > 0 && cells.All(c => c.Now is Surface.Mud or Surface.Stone or Surface.None or Surface.Ash):
                Show("mud_stops_fire", seat); break;
        }
    }

    static void OnReacted(ElementEvent e)
    {
        if (!Enabled) return;
        // fires light cells by the hundred in one tick: a seen rule costs one flag lookup and nothing else
        string id = e.Kind switch { ElementEventKind.Electrify => "water_carries", ElementEventKind.Freeze => "ice_holds", ElementEventKind.Ember => "wind_carries_fire", ElementEventKind.Douse => "rain_douses", _ => null };
        if (id == null || Seen(id)) return;
        bool mine = GrammarNotebook.ByPlayer(e.Source);
        if (!mine && !Near(e.At)) return;
        switch (e.Kind)
        {
            case ElementEventKind.Electrify when ElementWorld.CellAt(e.At) is { } c && (c.Now is Surface.Water or Surface.Metal || c.Wet > 0f):
                Show("water_carries", SeatNear(e.At, 14f)); break;
            case ElementEventKind.Freeze when mine && ElementWorld.CellAt(e.At) is { Now: Surface.Ice }:
                Show("ice_holds", e.Source as Node3D); break;
            case ElementEventKind.Ember:
                Show("wind_carries_fire", SeatNear(e.At, 30f)); break;
            case ElementEventKind.Douse when ElementWorld.Raining && e.Source == null:
                Show("rain_douses", SeatNear(e.At, 20f)); break;
        }
    }

    public override void _PhysicsProcess(double delta) => Step((float)delta);

    /// <summary>The rules a seat meets by standing somewhere (every 0.5 s).</summary>
    public void Step(float d)
    {
        if (!Enabled || (_tick += d) < 0.5f) return;
        _tick = 0f;
        long t0 = Remiris.Playtest.FrameCost.Begin();
        try { Poll(); } finally { Remiris.Playtest.FrameCost.End(Remiris.Playtest.FrameCost.Elements, t0); }
    }

    void Poll()
    {
        var seats = Seats();
        if (seats.Count == 0) return;
        if (!Seen("smoke_hides")) foreach (var s in seats)
            if (ElementSmoke.DensityAt(s + Vector3.Up * 1.2f) >= 0.5f) { Show("smoke_hides", SeatNear(s, 0.5f)); break; }
        if (!Seen("rain_douses") && ElementWorld.Raining && seats.Any(s => ElementWorld.Grid.In(s, 20f).Any(c => c.Burning))) Show("rain_douses");
        if (ElementWorld.Grid.CatchScale >= 1f + ElementTuning.DroughtPerDay * 2f - 0.001f && Weather.Active) Show("drought");
        if (!Seen("sea_tide") && ElementSea.Flooded && seats.Any(s => ElementWorld.Grid.SeaDepth?.Invoke(s.X, s.Z) is 0 && ElementSea.Coasts.Any(c => c.Flat.HasPoint(new Vector2(s.X, s.Z))))) Show("sea_tide");
        if (!Seen("dark_needs_light") && Remiris.Levels.BossArenaChemistry.Active is { Dark: true } a && IsInstanceValid(a) && seats.Any(s => s.DistanceTo(a.Centre) <= a.Radius + 2f)) Show("dark_needs_light");
        if (Remiris.Field.WeatherHooks.Thunderstorm && Weather.Active && !Remiris.Player.StanceMode.Sheathed
            && Weather.Zone != ClimateZone.Indoors) Show("drawn_blade_storm");
    }
}
