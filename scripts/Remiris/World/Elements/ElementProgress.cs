using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;

namespace Remiris.World;

/// <summary>v9 world chemistry (OPTION, 12/03): the element world fills the Field Grammar notebook and sets the element
/// achievements (data/platform/achievements.json group Elements; notebook data/text/field_grammar_notebook.json).
/// A notebook page fills (story flag grammar.page.&lt;id&gt;) the first time its reaction happens near the player (within
/// NearMetres) or by the player; a material page (grammar.mat.&lt;id&gt;) fills on its unlock. The 18 power pages fill from
/// ComboGlyphs.SyncFired (the cross reactions). Achievements set achievement.&lt;id&gt; through Systems.Achievements.
/// My readings where the data leaves room: "one fight" for Black Ice is 60 s without a new fall; a foe "knocked down" on
/// ice is a foe stunned or frozen on ice the player made; Wildfire is a foe burning on grass or brush the player's fire
/// spread to; Lost in the Steam is the player standing in steam they made (or a Steam Veil).</summary>
public partial class ElementProgress : Node
{
    public static ElementProgress Instance { get; private set; }
    public const float NearMetres = 15f, FightGap = 60f;
    public const string PagePrefix = "grammar.page.", MatPrefix = "grammar.mat.";
    public const string NotebookPath = "res://data/text/field_grammar_notebook.json";

    /// <summary>Page id to its material page (from the notebook's materials list).</summary>
    public static readonly Dictionary<string, string> MaterialOf = new();
    public static readonly Dictionary<string, string> PowerPageByName = new(System.StringComparer.OrdinalIgnoreCase);
    public static int PageCount { get; private set; }
    /// <summary>Pages filled this session (the HUD's "New page" toast can listen).</summary>
    public static event System.Action<string> PageFilled;

    readonly Dictionary<ulong, double> _iceFalls = new();
    double _lastFall = -1e9, _steamMadeAt = -1e9, _clock;
    float _tick;
    /// <summary>Tests: the player's position when there is no player body.</summary>
    public Vector3? PlayerOverride;

    public override void _EnterTree() => Instance = this;
    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
        ElementWorld.Reacted -= OnReacted;
        Remiris.Skills.ComboGlyphs.SyncFired -= OnSync;
    }

    public override void _Ready()
    {
        LoadNotebook();
        ElementWorld.Reacted += OnReacted;
        Remiris.Skills.ComboGlyphs.SyncFired += OnSync;
    }

    public static void LoadNotebook()
    {
        if (PageCount > 0 || !FileAccess.FileExists(NotebookPath)) return;
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(NotebookPath));
        var root = doc.RootElement;
        PageCount = root.GetProperty("pages").GetArrayLength();
        foreach (var m in root.GetProperty("materials").EnumerateArray())
            foreach (var p in m.GetProperty("pages").EnumerateArray()) MaterialOf[p.GetString()] = m.GetProperty("id").GetString();
        // power pages by their reaction name (status.json reactions: id -> name)
        const string status = "res://data/text/status.json";
        if (FileAccess.FileExists(status))
        {
            using var s = JsonDocument.Parse(FileAccess.GetFileAsString(status));
            foreach (var r in s.RootElement.GetProperty("reactions").EnumerateObject())
                if (r.Value.TryGetProperty("name", out var n)) PowerPageByName[n.GetString()] = r.Name;
        }
    }

    public static int PagesFound => StoryFlags.All.Count(f => f.StartsWith(PagePrefix));

    /// <summary>Fill a notebook page (and its material page); true the first time.</summary>
    public static bool Page(string id)
    {
        if (StoryFlags.Has(PagePrefix + id)) return false;
        StoryFlags.Set(PagePrefix + id);
        if (MaterialOf.TryGetValue(id, out var mat)) Mat(mat);
        PageFilled?.Invoke(id);
        if (PagesFound >= 10) Achieve("grammar_ten");
        return true;
    }

    public static void Mat(string id) { if (!StoryFlags.Has(MatPrefix + id)) StoryFlags.Set(MatPrefix + id); }

    public static void Achieve(string id)
    {
        if (!StoryFlags.Has(Remiris.Systems.Achievements.Prefix + id)) Remiris.Systems.Achievements.Note(id);
    }

    // ------------------------------------------------------------------ who and where
    Node3D PlayerBody => GetTree()?.GetFirstNodeInGroup("player") as Node3D;
    Vector3? PlayerAt => PlayerOverride ?? (PlayerBody is { } p && p.IsInsideTree() ? p.GlobalPosition : null);
    bool Near(Vector3 at) => PlayerAt is { } p && p.DistanceTo(at) <= NearMetres;
    static bool ByPlayer(Node n) => n != null && GodotObject.IsInstanceValid(n) && (Remiris.Story.PropertyLaw.ByPlayer(n) || n.IsInGroup("player"));
    bool Counts(ElementEvent e) => ByPlayer(e.Source) || e.Subject is ElementCell { By: { } by } && ByPlayer(by) || Near(e.At);

    static IEnumerable<StatusHost> Foes() => StatusHost.All.Where(h => GodotObject.IsInstanceValid(h) && !h.IsAlly && h.Living && h.Body != null && h.Body.IsInsideTree());
    static ElementCell Under(StatusHost h) => ElementWorld.Grid.At(h.Body.GlobalPosition) ?? ElementWorld.Grid.At(h.Body.GlobalPosition + Vector3.Down);

    // ------------------------------------------------------------------ world events
    void OnReacted(ElementEvent e)
    {
        bool by = ByPlayer(e.Source) || e.Subject is ElementCell { By: { } b0 } && ByPlayer(b0);
        if (!Counts(e)) return;
        var cell = e.Subject as ElementCell;
        var piece = e.Subject as Breakable;
        switch (e.Kind)
        {
            case ElementEventKind.Electrify when cell != null:
                if (cell.Now == Surface.Water) { Page("water_volt"); if (by && Foes().Count(f => Under(f) is { Charge: > 0f, Now: Surface.Water }) >= 3) Achieve("conduct"); }
                if (cell.Now == Surface.Metal || Foes().Any(f => Under(f) is { Charge: > 0f, Now: Surface.Metal }))
                {
                    Page("metal_volt");
                    if (by && Foes().Any(f => Under(f) is { Charge: > 0f, Now: Surface.Metal })) Achieve("metal");
                }
                if (ElementWorld.Raining)
                {
                    bool openWet = ElementWorld.Grid.Active.Any(c => c.Charge > 0f && c.Outdoors && c.Now is not (Surface.Water or Surface.Metal));
                    if (openWet) Page("rain_volt");
                    if (by && Foes().Any(f => Under(f) is { Charge: > 0f, Outdoors: true } u && u.Now is not (Surface.Water or Surface.Metal))) Achieve("rain_chain");
                }
                break;
            case ElementEventKind.Freeze:
                Mat("mat_ice");
                if (cell is { Base: Surface.Water } || e.Subject is StatusHost) Page("water_hoarfrost");
                else if (cell is { Base: Surface.Mud } || cell?.Wet > 0f && cell.Base == Surface.Mud) Page("mud_hoarfrost");
                break;
            case ElementEventKind.Thaw when cell != null: Page("ice_pyre"); break;
            case ElementEventKind.Ignite when cell != null:
                if (cell.Base is Surface.Grass or Surface.Brush) Page("grass_pyre");
                if (cell.Base == Surface.Sludge) { Page("sludge_pyre"); Mat("mat_oil"); }
                break;
            case ElementEventKind.Cleanse:
                Page("sludge_aqua");
                if (by) Achieve("sludge");
                break;
            case ElementEventKind.Condense: Page("steam_hoarfrost"); break;
            case ElementEventKind.Steam:
                Mat("mat_steam");
                if (cell is { Base: Surface.Water }) Mat("mat_water");
                if (by || Near(e.At)) _steamMadeAt = _clock;
                break;
            case ElementEventKind.Douse: if (cell is { Base: Surface.Water } || e.Subject is StatusHost) Page("burning_aqua"); break;
            case ElementEventKind.Shatter:
                Page("frozen_force");
                if (e.Subject is StatusHost { IsAlly: false }) Achieve("shatter");
                break;
            case ElementEventKind.Brittle: Page("metal_hoarfrost"); break;
            case ElementEventKind.Overcharge: Page("crystal_volt"); break;
            case ElementEventKind.GlyphGlow:
                Page("glyph_dawnlight");
                if (by) Achieve("glyphs");
                break;
            case ElementEventKind.StructureIgnite when piece is { Mat: StructMat.Timber or StructMat.Cloth }: Mat("mat_timber"); break;
            case ElementEventKind.StructureBreak when piece != null:
                if (piece.Mat is StructMat.Timber or StructMat.Cloth) Mat("mat_timber");
                if (piece.Mat == StructMat.Stone && piece.Cracked) Mat("mat_stone");
                if (piece.Mat == StructMat.Metal) { Mat("mat_metal"); if (piece.Brittle > 0f) Achieve("brittle"); }
                break;
        }
        if (cell?.Base == Surface.Water && e.Kind is ElementEventKind.Electrify or ElementEventKind.Freeze or ElementEventKind.Douse) Mat("mat_water");
        if (cell?.Now == Surface.Metal || piece?.Mat == StructMat.Metal && e.Kind is ElementEventKind.Brittle or ElementEventKind.Electrify) Mat("mat_metal");
    }

    void OnSync(string name, bool heavy, Remiris.Skills.ComboDef def)
    {
        if (!PowerPageByName.TryGetValue(name, out var id)) return;
        Page(id);
        if (id == "steam_veil") { Achieve("steam"); Mat("mat_steam"); }
    }

    // ------------------------------------------------------------------ bodies (every 0.25 s)
    public override void _PhysicsProcess(double delta) => Step((float)delta);

    public void Step(float d)
    {
        _clock += d;
        if ((_tick += d) < 0.25f) return;
        _tick = 0f;
        var me = PlayerAt;
        if (me == null) return;
        var here = ElementWorld.Grid.At(me.Value);
        if (ElementWorld.Raining) Mat("mat_rain");
        if (here?.Now == Surface.Mud) Mat("mat_mud");
        if (here?.Base == Surface.Sludge || ElementWorld.Grid.In(me.Value, 6f).Any(c => c.Now == Surface.Sludge)) Mat("mat_sludge");
        if (here is { Steam: > 0f } && _clock - _steamMadeAt < 10.0) Achieve("steam");
        foreach (var f in Foes())
        {
            if (f.Body.GlobalPosition.DistanceTo(me.Value) > NearMetres) continue;
            var u = Under(f);
            if (f.Has(StatusIds.Stunned) && f.Has(StatusIds.Wet) || f.Has(StatusIds.Charged) && f.Has(StatusIds.Wet)) Page("wet_volt");
            if (f.Has(StatusIds.Frozen) && (f.Has(StatusIds.Wet) || u?.Base == Surface.Water)) Page("wet_hoarfrost");
            if (f.Has(StatusIds.Steam)) Page("burning_aqua");
            if (f.Has(StatusIds.Oil)) Mat("mat_oil");
            if (f.Has(StatusIds.Burn) && f.Has(StatusIds.Oil)) { Page("oil_pyre"); Achieve("flash"); }
            if (f.Has(StatusIds.Burn) && u is { Burning: true, Base: Surface.Grass or Surface.Brush, By: { } by } && ByPlayer(by)) Achieve("wildfire");
            // a foe down (stunned or frozen) on ice the player made counts toward Black Ice once per fight
            if (u is { Now: Surface.Ice, By: { } iceBy } && ByPlayer(iceBy) && (f.Has(StatusIds.Stunned) || f.Has(StatusIds.Frozen)))
            {
                if (_clock - _lastFall > FightGap) _iceFalls.Clear();
                if (_iceFalls.TryAdd(f.GetInstanceId(), _clock)) _lastFall = _clock;
                if (_iceFalls.Count >= 3) Achieve("black_ice");
            }
        }
    }
}
