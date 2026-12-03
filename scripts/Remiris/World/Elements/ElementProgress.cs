using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Systems;

namespace Remiris.World;

/// <summary>v9 world chemistry (OPTION, 12/03): the element world's part in the Field Grammar notebook and the element
/// achievements (data/platform/achievements.json group Elements).
/// - Pages: Systems.GrammarNotebook stays the one page store (grammar.page.&lt;id&gt;; it already maps ElementWorld events to
///   world pages). This node hooks it everywhere (not only in a campaign), fills the 18 power pages from the cross
///   reactions (ComboGlyphs.SyncFired, by reaction name in status.json), fills the body pages the events can't see (wet and
///   stunned, frozen, steam, oiled and burning foes near a player), and fills material pages (grammar.mat.&lt;id&gt;) on their
///   unlock or with the first page filed under them.
/// - Achievements (achievement.&lt;id&gt; through Systems.Achievements): steam, conduct, metal, shatter, brittle, wildfire,
///   black_ice, sludge, flash, glyphs, rain_chain (grammar_ten is GrammarNotebook's).
/// - Seats: "the player" is any seat (co-op player 2 counts the same as player 1), both for who caused it and who is near.
/// My readings where the data leaves room: "one fight" for Black Ice is 60 s without a new fall; a foe "knocked down" on
/// ice is a foe stunned or frozen on ice a player made; Wildfire is a foe burning on grass or brush a player's fire spread
/// to; Lost in the Steam is a player standing in steam a player made (or a Steam Veil).</summary>
public partial class ElementProgress : Node
{
    public static ElementProgress Instance { get; private set; }
    public const float FightGap = 60f;
    public const string MatPrefix = "grammar.mat.";
    static float Near_ => GrammarNotebook.Reach;

    /// <summary>Page id to its material page (from the notebook's materials list).</summary>
    public static readonly Dictionary<string, string> MaterialOf = new();
    public static readonly Dictionary<string, string> PowerPageByName = new(System.StringComparer.OrdinalIgnoreCase);
    static bool _loaded;

    readonly Dictionary<ulong, double> _iceFalls = new();
    double _lastFall = -1e9, _steamMadeAt = -1e9, _clock;
    float _tick;
    /// <summary>Tests: where the players stand when there are no player bodies.</summary>
    public List<Vector3> PlayersOverride;

    public override void _EnterTree() => Instance = this;
    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
        ElementWorld.Reacted -= OnReacted;
        Remiris.Skills.ComboGlyphs.SyncFired -= OnSync;
        GrammarNotebook.Filled -= OnFilled;
    }

    public override void _Ready()
    {
        Load();
        GrammarNotebook.Hook();
        GrammarNotebook.PlayerAt = () => Players().Cast<Vector3?>().FirstOrDefault();
        GrammarNotebook.SeatsAt = Players;
        ElementWorld.Reacted += OnReacted;
        Remiris.Skills.ComboGlyphs.SyncFired += OnSync;
        GrammarNotebook.Filled += OnFilled;
    }

    public static void Load()
    {
        if (_loaded) return;
        _loaded = true;
        if (FileAccess.FileExists(GrammarNotebook.Path))
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(GrammarNotebook.Path));
            foreach (var m in doc.RootElement.GetProperty("materials").EnumerateArray())
                foreach (var p in m.GetProperty("pages").EnumerateArray()) MaterialOf[p.GetString()] = m.GetProperty("id").GetString();
        }
        const string status = "res://data/text/status.json";
        if (FileAccess.FileExists(status))
        {
            using var s = JsonDocument.Parse(FileAccess.GetFileAsString(status));
            foreach (var r in s.RootElement.GetProperty("reactions").EnumerateObject())
                if (r.Value.TryGetProperty("name", out var n)) PowerPageByName[n.GetString()] = r.Name;
        }
    }

    static void OnFilled(GrammarNotebook.Page p) { if (MaterialOf.TryGetValue(p.Id, out var mat)) Mat(mat); }
    public static void Mat(string id) { if (!StoryFlags.Has(MatPrefix + id)) StoryFlags.Set(MatPrefix + id); }
    public static void Achieve(string id) { if (!StoryFlags.Has(Achievements.Prefix + id)) Achievements.Note(id); }

    // ------------------------------------------------------------------ who and where (every seat)
    public List<Vector3> Players()
    {
        if (PlayersOverride != null) return PlayersOverride;
        // once per physics frame: element events come in bursts (a fire lighting dozens of cells in one tick)
        ulong frame = Engine.GetPhysicsFrames();
        if (frame == _seatsFrame && _seats != null) return _seats;
        _seatsFrame = frame;
        var tree = GetTree();
        _seats = tree == null ? new() : Remiris.Coop.CoopWorld.Seats(tree).Where(p => GodotObject.IsInstanceValid(p) && p.IsInsideTree()).Select(p => p.GlobalPosition).ToList();
        return _seats;
    }
    List<Vector3> _seats;
    ulong _seatsFrame = ulong.MaxValue;
    bool Near(Vector3 at) => Players().Any(p => p.DistanceTo(at) <= Near_);
    static bool ByPlayer(Node n) => GrammarNotebook.ByPlayer(n);

    static IEnumerable<StatusHost> Foes() => StatusHost.All.Where(h => GodotObject.IsInstanceValid(h) && !h.IsAlly && h.Living && h.Body != null && h.Body.IsInsideTree());
    static ElementCell Under(StatusHost h) => ElementWorld.Grid.At(h.Body.GlobalPosition) ?? ElementWorld.Grid.At(h.Body.GlobalPosition + Vector3.Down);

    // ------------------------------------------------------------------ world events: achievements and materials
    void OnReacted(ElementEvent e)
    {
        bool by = ByPlayer(e.Source) || e.Subject is ElementCell { By: { } b0 } && ByPlayer(b0);
        if (!by && !Near(e.At)) return;
        var cell = e.Subject as ElementCell;
        var piece = e.Subject as Breakable;
        switch (e.Kind)
        {
            case ElementEventKind.Electrify when cell != null:
                if (by && cell.Now == Surface.Water && Foes().Count(f => Under(f) is { Charge: > 0f, Now: Surface.Water }) >= 3) Achieve("conduct");
                if (by && Foes().Any(f => Under(f) is { Charge: > 0f, Now: Surface.Metal })) Achieve("metal");
                if (by && ElementWorld.Raining && Foes().Any(f => Under(f) is { Charge: > 0f, Outdoors: true } u && u.Now is not (Surface.Water or Surface.Metal))) Achieve("rain_chain");
                break;
            case ElementEventKind.Freeze: Mat("mat_ice"); break;
            case ElementEventKind.Ignite when cell != null:
                if (cell.Base is Surface.Grass or Surface.Brush) Mat("mat_grass");
                if (cell.Base == Surface.Sludge) Mat("mat_oil");
                break;
            case ElementEventKind.Cleanse: if (by) Achieve("sludge"); break;
            case ElementEventKind.Steam:
                Mat("mat_steam");
                _steamMadeAt = _clock;
                break;
            case ElementEventKind.Shatter: if (e.Subject is StatusHost { IsAlly: false }) Achieve("shatter"); break;
            case ElementEventKind.Overcharge: Mat("mat_crystal"); break;
            case ElementEventKind.GlyphGlow: Mat("mat_old_stone"); if (by) Achieve("glyphs"); break;
            case ElementEventKind.StructureIgnite when piece is { Mat: StructMat.Timber or StructMat.Cloth }: Mat("mat_timber"); break;
            case ElementEventKind.StructureBreak when piece != null:
                if (piece.Mat is StructMat.Timber or StructMat.Cloth) Mat("mat_timber");
                if (piece.Mat == StructMat.Stone && piece.Cracked) Mat("mat_stone");
                if (piece.Mat == StructMat.Metal) { Mat("mat_metal"); if (piece.Brittle > 0f) Achieve("brittle"); }
                break;
        }
        if (cell?.Base == Surface.Water && e.Kind is ElementEventKind.Electrify or ElementEventKind.Freeze or ElementEventKind.Douse or ElementEventKind.Steam) Mat("mat_water");
        if (cell?.Now == Surface.Metal || piece?.Mat == StructMat.Metal && e.Kind is ElementEventKind.Brittle or ElementEventKind.Electrify) Mat("mat_metal");
        if (cell?.Base == Surface.Sludge) Mat("mat_sludge");
    }

    void OnSync(string name, bool heavy, Remiris.Skills.ComboDef def)
    {
        if (!PowerPageByName.TryGetValue(name, out var id)) return;
        GrammarNotebook.Fill(id);
        if (id == "steam_veil") { Achieve("steam"); Mat("mat_steam"); }
    }

    // ------------------------------------------------------------------ bodies near any seat (every 0.25 s)
    public override void _PhysicsProcess(double delta) => Step((float)delta);

    public void Step(float d)
    {
        _clock += d;
        if ((_tick += d) < 0.25f) return;
        _tick = 0f;
        var seats = Players();
        if (seats.Count == 0) return;
        if (ElementWorld.Raining) Mat("mat_rain");
        foreach (var me in seats)
        {
            var here = ElementWorld.Grid.At(me);
            if (here?.Now == Surface.Mud) Mat("mat_mud");
            if (here?.Base == Surface.Sludge || ElementWorld.Grid.In(me, 6f).Any(c => c.Now == Surface.Sludge)) Mat("mat_sludge");
            if (here is { Steam: > 0f } && _clock - _steamMadeAt < 10.0) Achieve("steam");
        }
        foreach (var f in Foes())
        {
            var at = f.Body.GlobalPosition;
            if (!seats.Any(s => s.DistanceTo(at) <= Near_)) continue;
            var u = Under(f);
            if ((f.Has(StatusIds.Stunned) || f.Has(StatusIds.Charged)) && f.Has(StatusIds.Wet)) GrammarNotebook.Fill("wet_volt");
            if (f.Has(StatusIds.Frozen) && (f.Has(StatusIds.Wet) || u?.Base == Surface.Water)) GrammarNotebook.Fill("wet_hoarfrost");
            if (f.Has(StatusIds.Steam)) GrammarNotebook.Fill("burning_aqua");
            if (f.Has(StatusIds.Oil)) Mat("mat_oil");
            if (f.Has(StatusIds.Burn) && f.Has(StatusIds.Oil)) { GrammarNotebook.Fill("oil_pyre"); Achieve("flash"); }
            if (f.Has(StatusIds.Burn) && u is { Burning: true, Base: Surface.Grass or Surface.Brush, By: { } by } && ByPlayer(by)) Achieve("wildfire");
            // a foe down (stunned or frozen) on ice a player made counts toward Black Ice once per fight
            if (u is { Now: Surface.Ice, By: { } iceBy } && ByPlayer(iceBy) && (f.Has(StatusIds.Stunned) || f.Has(StatusIds.Frozen)))
            {
                if (_clock - _lastFall > FightGap) _iceFalls.Clear();
                if (_iceFalls.TryAdd(f.GetInstanceId(), _clock)) _lastFall = _clock;
                if (_iceFalls.Count >= 3) Achieve("black_ice");
            }
        }
    }
}
