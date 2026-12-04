using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>Sea creatures against the elements (OPTION, 12/04, [DRAFT - Claude], PROTOTYPE numbers), for the Azure
/// Expanse's charged fauna (ecology.json; bodies by the art thread):
/// - sea creatures swim, so deep water never drowns them, and the water-bound ones (koi, reef warden, veil phantom, abyssal
///   siren, trench behemoth) never leave it: the strand is a refuge from them. The barnacle hulk walks both;
/// - luminous koi: current through their water stuns them and they float up (catch them by hand); any power cast into
///   the water near them scatters the shoal;
/// - reef warden: an Aqua cast near it calms it for WardenCalmSeconds (ecology: "Aqua answer calms it");
/// - barnacle hulk: a rock until struck: it sleeps until a power lands within HulkWakeReach or someone steps on it;
/// - veil phantom: its Dawnlight core is a fixed ward (Dawnlight does nothing to it); a Shadow's dark on it puts the
///   ward out and it hangs stunned PhantomDarkSeconds;
/// - abyssal siren: a Thrum cast within SirenBreakReach breaks its song (stunned SirenBreakSeconds);
/// - the deep swallows current (ElementSea), so a Volt cast in deep water only reaches what is close.
/// The trench behemoth is a set piece (its fight's own thread); here it only swims and stays in the water.</summary>
public partial class LevelChemistry
{
    public static float KoiScatterReach = 12f, KoiStunSeconds = 5f, WardenCalmReach = 8f, WardenCalmSeconds = 60f;
    public static float HulkWakeReach = 3f, HulkStepReach = 1.5f, PhantomDarkReach = 4f, PhantomDarkSeconds = 3f;
    public static float SirenBreakReach = 10f, SirenBreakSeconds = 2f;
    public int KoiStunned { get; private set; }
    public int WardensCalmed { get; private set; }
    public int HulksWoken { get; private set; }
    public int WardsOut { get; private set; }
    public int SongsBroken { get; private set; }

    static readonly HashSet<string> SeaSwimmers = new() { "luminous_koi", "reef_warden", "veil_phantom", "abyssal_siren", "trench_behemoth", "barnacle_hulk" };
    public static bool IsSeaCreature(string creature) => SeaSwimmers.Contains(creature ?? "");
    /// <summary>Never leaves the water.</summary>
    public static bool WaterBound(string creature) => IsSeaCreature(creature) && creature != "barnacle_hulk";

    readonly Dictionary<Node3D, float> _seaCalm = new();
    readonly HashSet<Node3D> _hulkAwake = new();
    readonly List<(Vector3 at, Polarity pol, Node src, bool shadow)> _seaCasts = new();

    public bool SeaCalmed(Node3D body) => _seaCalm.TryGetValue(body, out var t) && t > 0f;
    public bool HulkAwake(Node3D body) => _hulkAwake.Contains(body);

    void OnSeaCast(Vector3 at, Polarity pol, Node src) { if (_seaCasts.Count < 16) _seaCasts.Add((at, pol, src, pol == Polarity.Luminous && ElementWorld.ShadowSide(src))); }

    static bool InWater(Vector3 p) => ElementWorld.CellAt(p) is { Now: Surface.Water } || ElementWorld.CellAt(p + Vector3.Down) is { Now: Surface.Water };

    /// <summary>True when the sea rules hold this creature this frame (BeastTick skips it).</summary>
    bool SeaHold(RegionKit.Wild w, float d)
    {
        var body = w.Body;
        if (w.Creature == "reef_warden" && _seaCalm.TryGetValue(body, out var t))
        {
            if ((t -= d) > 0f) { _seaCalm[body] = t; return true; }
            _seaCalm.Remove(body);
        }
        if (w.Creature == "barnacle_hulk" && !_hulkAwake.Contains(body))
        {
            foreach (var s in SeatNodes())
                if (Flat(s.GlobalPosition - body.GlobalPosition).Length() <= HulkStepReach) { Wake(body); break; }
            return !_hulkAwake.Contains(body);
        }
        return false;
    }

    void Wake(Node3D hulk) { if (_hulkAwake.Add(hulk)) HulksWoken++; }

    void SeaTick(RegionKit k, float d)
    {
        foreach (var (at, pol, src, shadow) in _seaCasts)
            foreach (var w in k.Wilds.ToList())
            {
                if (!Live(w) || w.Foe != null || !IsSeaCreature(w.Creature)) continue;
                var body = w.Body;
                float dist = body.GlobalPosition.DistanceTo(at);
                switch (w.Creature)
                {
                    case "luminous_koi" when dist <= KoiScatterReach && InWater(at) && pol != Polarity.Electrostatic:
                        Bolt(k, w, at, 3f, cause: src);
                        break;
                    case "reef_warden" when pol == Polarity.Aqua && dist <= WardenCalmReach:
                        if (!SeaCalmed(body)) WardensCalmed++;
                        _seaCalm[body] = WardenCalmSeconds;
                        break;
                    case "barnacle_hulk" when dist <= HulkWakeReach:
                        Wake(body);
                        break;
                    case "veil_phantom" when shadow && dist <= PhantomDarkReach:
                        Host(w)?.SetTimed(StatusIds.Stunned, 1, PhantomDarkSeconds); WardsOut++;
                        break;
                    case "abyssal_siren" when pol == Polarity.Resonant && dist <= SirenBreakReach:
                        Host(w)?.SetTimed(StatusIds.Stunned, 1, SirenBreakSeconds); SongsBroken++;
                        break;
                }
            }
        _seaCasts.Clear();

        // koi in live water: stunned, they float up to the surface
        foreach (var w in k.Wilds)
        {
            if (!Live(w) || w.Creature != "luminous_koi") continue;
            var host = Host(w);
            var p = w.Body.GlobalPosition;
            if (host != null && !host.Has(StatusIds.Stunned) && (ElementWorld.Electrified(p) || ElementWorld.Electrified(p + Vector3.Down)))
            {
                host.SetTimed(StatusIds.Stunned, 1, KoiStunSeconds); KoiStunned++;
                if ((ElementWorld.CellAt(p) ?? ElementWorld.CellAt(p + Vector3.Down)) is { } c) w.Body.GlobalPosition = p with { Y = c.Top };
                w.Body.SetMeta("catchable", true);
            }
            else if (host != null && !host.Has(StatusIds.Stunned) && w.Body.HasMeta("catchable")) w.Body.RemoveMeta("catchable");
        }
        foreach (var gone in _seaCalm.Keys.Where(n => !IsInstanceValid(n)).ToList()) _seaCalm.Remove(gone);
        _hulkAwake.RemoveWhere(n => !IsInstanceValid(n));
    }
}
