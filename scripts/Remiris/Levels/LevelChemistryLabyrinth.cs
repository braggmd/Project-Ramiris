using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Characters;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>The labyrinths against the world rules (OPTION, 12/04, [DRAFT - Claude]).
/// - Overlay: data/levels/labyrinth_chem.json adds chem_* pieces to a labyrinth's rooms (room-local, the block-out's own
///   schema) without editing the block-out files, so other threads keep owning those.
/// - World to kit: any site kit's piece (Volt, Aqua, Thrum, Draw, Dawnlight) answers the world as it answers a cast. Fire
///   that reaches it counts as Pyre, live water or metal as Volt, fresh ice as Hoarfrost, iron rung beside it as Thrum.
///   So a puzzle can be solved by a chain: light the brush that burns to the root door, charge the pool that touches the
///   switch.
/// - Pyre's kit: a lit lamp warms what hangs by it, fire reaching a lamp lights it, Hoarfrost, Aqua or a Shadow cast at a
///   lit lamp puts it out; burning smoke bales fill the gallery with real smoke that hides you (it never chokes here, the
///   room's own rule pushes you back).
/// - Volt's storm gallery: the spot the next bolt falls on hums half a beat before, and the bolt is real (it lights brush
///   and charges the water it hits).</summary>
public partial class LevelChemistry
{
    public const string OverlayFile = "res://data/levels/labyrinth_chem.json";
    static Dictionary<string, Dictionary<string, List<BlockoutData.Obj>>> _overlay;
    public int OverlayPieces { get; private set; }
    public int KitHits { get; private set; }

    /// <summary>The overlay's objects for one labyrinth, by room id.</summary>
    public static Dictionary<string, List<BlockoutData.Obj>> Overlay(string labyrinth)
    {
        if (_overlay == null)
        {
            _overlay = new();
            var text = FileAccess.GetFileAsString(OverlayFile);
            if (!string.IsNullOrEmpty(text))
            {
                using var doc = JsonDocument.Parse(text, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
                foreach (var lab in doc.RootElement.EnumerateObject())
                {
                    if (lab.Name.StartsWith("_") || lab.Value.ValueKind != JsonValueKind.Object) continue;
                    var rooms = new Dictionary<string, List<BlockoutData.Obj>>();
                    foreach (var room in lab.Value.EnumerateObject())
                    {
                        if (room.Value.ValueKind != JsonValueKind.Array) continue;
                        var list = new List<BlockoutData.Obj>();
                        foreach (var x in room.Value.EnumerateArray()) list.Add(ReadObj(x));
                        rooms[room.Name] = list;
                    }
                    _overlay[lab.Name] = rooms;
                }
            }
        }
        return _overlay.TryGetValue(labyrinth, out var r) ? r : new();
    }

    static BlockoutData.Obj ReadObj(JsonElement x)
    {
        var o = new BlockoutData.Obj();
        foreach (var p in x.EnumerateObject())
        {
            switch (p.Name)
            {
                case "id": o.Id = p.Value.GetString() ?? ""; break;
                case "kind": o.Kind = p.Value.GetString() ?? ""; break;
                case "pos": o.Pos = V(p.Value); break;
                default:
                    if (p.Value.ValueKind == JsonValueKind.Array && p.Value.GetArrayLength() == 3 && p.Value[0].ValueKind == JsonValueKind.Number)
                        o.Points[p.Name] = new List<Vector3> { V(p.Value) };
                    else o.Raw[p.Name] = p.Value.ValueKind switch
                    {
                        JsonValueKind.String => p.Value.GetString() ?? "",
                        JsonValueKind.True => "true",
                        JsonValueKind.False => "false",
                        JsonValueKind.Number => p.Value.GetDouble().ToString(System.Globalization.CultureInfo.InvariantCulture),
                        _ => p.Value.GetRawText(),
                    };
                    break;
            }
        }
        return o;
    }
    static Vector3 V(JsonElement a) => new(a[0].GetSingle(), a[1].GetSingle(), a[2].GetSingle());

    /// <summary>Markers for this level's overlay pieces, placed in their rooms like the loader's own.</summary>
    IEnumerable<(BlockoutData.Obj, Node3D)> OverlayMarkers()
    {
        if (Level?.Data == null) yield break;
        var lab = Level.Data.Labyrinth != "" ? Level.Data.Labyrinth : Level.Data.Name;
        foreach (var (roomId, objs) in Overlay(lab))
        {
            var r = Level.Data.RoomById(roomId);
            if (r == null) continue;
            foreach (var o in objs)
            {
                var n = new Node3D { Name = "Chem_" + o.Id };
                Level.AddChild(n);
                n.Position = Blockout.Local(r, o.Pos);
                n.SetMeta("id", o.Id); n.SetMeta("kind", o.Kind); n.SetMeta("room", r.Id);
                if (o.Id != "" && !Level.Markers.ContainsKey(o.Id)) Level.Markers[o.Id] = n;
                OverlayPieces++;
                yield return (o, n);
            }
        }
    }

    // ------------------------------------------------------------------ the world answers the kits
    float _kitT;
    readonly Dictionary<(SiteKit.Piece, Polarity), float> _kitCool = new();
    bool _ringHooked;
    readonly List<Vector3> _rings = new();

    public void LabyrinthTick(float d)
    {
        if (Level?.Kit is SiteKit sk) WorldToKit(sk, d);
        if (Level?.Kit is PyreKit pk) PyreWorld(pk, d);
        if (Level?.Kit is VoltKit vk) StormGallery(vk, d);
    }

    void WorldToKit(SiteKit k, float d)
    {
        if (!_ringHooked) { _ringHooked = true; ElementSense.Alert += a => { if (a.Kind == ElementSense.AlertKind.Ring) _rings.Add(a.At); }; }
        foreach (var key in _kitCool.Keys.ToList()) if ((_kitCool[key] -= d) <= 0f) _kitCool.Remove(key);
        if ((_kitT += d) < 0.25f) return;
        _kitT = 0f;
        var rings = _rings.ToList(); _rings.Clear();
        foreach (var p in k.Pieces.ToList())
        {
            if (p.OnHit == null) continue;
            float reach = Mathf.Min(p.Reach, 1.5f);
            var cells = ElementWorld.Grid.In(p.At, reach);
            var near = Breakable.All.Where(b => !b.Broken && IsInstanceValid(b) && b.IsInsideTree() && b.DistanceTo(p.At) <= reach + 0.5f).ToList();
            if (cells.Any(c => c.Burning) || near.Any(b => b.Burning || b.Hot)) Answer(k, p, Polarity.Thermal);
            if (cells.Any(c => c.Charge > 0f && (c.Now is Surface.Water or Surface.Metal || c.Wet > 0f)) || near.Any(b => b.Charged > 0f)) Answer(k, p, Polarity.Electrostatic);
            if (cells.Any(c => c.FreshIce > 0f)) Answer(k, p, Polarity.Kinetic);
            if (rings.Any(r => r.DistanceTo(p.At) <= Mathf.Max(reach, 3f))) Answer(k, p, Polarity.Resonant);
        }
    }

    void Answer(SiteKit k, SiteKit.Piece p, Polarity pol)
    {
        if (_kitCool.ContainsKey((p, pol))) return;
        _kitCool[(p, pol)] = 1f;   // a burning or live piece answers once a second, like a held cast
        KitHits++;
        p.OnHit(pol, p.At);
    }

    // ------------------------------------------------------------------ Pyre's lamps and smoke against the world
    float _pyreT;
    bool _pyreHooked;

    void PyreWorld(PyreKit k, float d)
    {
        if (!_pyreHooked)
        {
            _pyreHooked = true;
            // frost, water or a Shadow's dark at a lit lamp puts it out (a fix for a wrong lamp without the blade)
            ElementWorld.Cast += (at, pol, src) =>
            {
                if (!IsInstanceValid(this) || !IsInstanceValid(k)) return;
                bool douse = pol is Polarity.Kinetic or Polarity.Aqua || pol == Polarity.Luminous && ElementWorld.ShadowSide(src);
                if (!douse) return;
                foreach (var l in k.Lamps) if (l.Lit && l.Node != null && IsInstanceValid(l.Node) && l.Node.GlobalPosition.DistanceTo(at) <= PyreLampReach) k.PutOut(l);
            };
        }
        if ((_pyreT += d) < 0.5f) return;
        _pyreT = 0f;
        foreach (var l in k.Lamps)
        {
            if (l.Node == null || !IsInstanceValid(l.Node)) continue;
            var at = l.Node.GlobalPosition;
            if (l.Lit) ElementWorld.ApplyStimulusAt(at, Stimulus.Heat, 0.6f, 0.6f, Level);   // a lit lamp warms what hangs by it
            else if (ElementWorld.Grid.In(at, 1f).Any(c => c.Burning) || Breakable.All.Any(b => b.Burning && !b.Broken && IsInstanceValid(b) && b.DistanceTo(at) <= 0.8f)) k.Light(l);
        }
        // the sealed store: fire on the oil at its foot holds heat on it (it blows after the kit's 3 s)
        foreach (var n in Level.Markers.Values)
            if (IsInstanceValid(n) && n.HasMeta("kind") && (string)n.GetMeta("kind") == "fuel_store_sealed"
                && ElementWorld.Grid.In(n.GlobalPosition, 2.5f).Any(c => c.Burning))
                foreach (var h in HostsUnder(n)) h.Apply(StatusIds.HeatWrite, 1);
        foreach (var f in k.Fuels)
            if (f.Kind == "fuel_smoke" && f.SmokeLeft > 0f && f.Node != null && IsInstanceValid(f.Node))
                ElementSmoke.Puff(f.Node.GlobalPosition + Vector3.Up * 1.5f, 0.35f, indoor: true, harmless: true);
    }
    public const float PyreLampReach = 1.6f;
    static IEnumerable<StatusHost> HostsUnder(Node n)
    {
        foreach (var c in n.GetChildren())
        {
            if (c is StatusHost h) yield return h;
            foreach (var g in HostsUnder(c)) yield return g;
        }
    }

    // ------------------------------------------------------------------ Volt's storm gallery: hum, then a real bolt
    int _stormWas = -1;
    bool _hummed;

    void StormGallery(VoltKit k, float d)
    {
        var r5 = Level.Data.RoomById("volt_r5");
        var o = Level.Data.AllRooms.SelectMany(r => r.Objects).FirstOrDefault(x => x.Id == "v5_strikes");
        if (r5 == null || o == null || !Level.Entered.Contains("volt_r5")) return;
        int spots = (int)o.Num("spots", 8f); float beat = o.Num("beatSeconds", 2f);
        Vector3 Spot(int i) => Level.World(r5, new Vector3(i % 2 == 0 ? -3f : 3f, 0, -r5.Radius * 0.8f + i * (r5.Radius * 1.6f / Mathf.Max(1, spots - 1))));
        if (!_hummed && k.BeatT >= beat * 0.6f)
        {
            _hummed = true;
            ElementWorld.StormWarn(Spot((k.Strike + 1 + spots) % spots) + Vector3.Up * 0.05f, beat * 0.4f);
        }
        if (k.Strike != _stormWas && k.Strike >= 0)
        {
            _stormWas = k.Strike; _hummed = false;
            var at = Spot(k.Strike) + Vector3.Up * 0.05f;
            ElementWorld.ApplyStimulusAt(at, Stimulus.Shock, 1.5f, 1.5f, Level);
            ElementWorld.ApplyStimulusAt(at, Stimulus.Heat, 1.2f, 0.8f, Level);
        }
    }
}
