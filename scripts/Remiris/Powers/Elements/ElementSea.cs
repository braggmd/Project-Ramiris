using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Remiris.World;

/// <summary>Sea and coast (OPTION, 12/04, [DRAFT - Claude], PROTOTYPE numbers), for the Azure Expanse and any coast a level
/// registers with <see cref="AddCoast"/>:
/// - tides: the sea rises and falls over <see cref="TideSeconds"/>; at high water the beach flat floods (a fire on the
///   strand is put out, sparks carry over it, frost makes a skin of sea ice) and at low water it drains again;
/// - spray: in a strong wind (a storm or a gale) the surf throws salt spray over the shore band: anyone on it is soaked,
///   fires there burn down and will not take, so a coastal fire wants a calm day;
/// - salt: sea water carries current, but the open sea spreads it thin: a shock reaches SeaShallowReach through the
///   shallows and only SeaDeepReach in deep water (the deep swallows it). Salt water also resists frost: a quick
///   Hoarfrost cast does nothing on the sea, a charged one makes a short-lived floe (half as long in the shallows, a
///   third out deep);
/// - deep water: past the coast's deep line; the grid and the beasts read it (land beasts flounder, sea beasts are at home).</summary>
public static class ElementSea
{
    /// <summary>One coast: the sea rect, the deep part of it, the tidal flat (beach that floods), the shore band the spray
    /// reaches, and the water's surface height. Rects are world x, z.</summary>
    public sealed record Coast(Rect2 Sea, Rect2 Deep, Rect2 Flat, Rect2 Spray, float Top);

    public const float TideSeconds = 720f;       // a full tide, low to high and back (12 game minutes)
    public const float FloodAt = 0.66f, DrainAt = 0.33f;
    public const float SeaShallowReach = 12f, SeaDeepReach = 5f;
    public const float SaltFreeze = 1.2f;        // the cast strength that freezes sea water at all
    public const float SprayWind = 0.9f;         // wind strength that throws spray (a storm 1, a gale 1.3)
    public const float SpraySeconds = 6f;        // how long spray keeps a body wet

    static readonly List<Coast> _coasts = new();
    public static IReadOnlyList<Coast> Coasts => _coasts;
    public static float TideT;
    public static bool Flooded { get; private set; }
    public static int Floods { get; private set; }
    public static int Sprayed { get; private set; }
    static float _sprayT;

    /// <summary>0 low water .. 1 high water.</summary>
    public static float Tide => 0.5f - 0.5f * Mathf.Cos(TideT * Mathf.Tau / TideSeconds);

    public static void AddCoast(Coast c) { _coasts.Add(c); Hook(); }
    public static void Reset() { _coasts.Clear(); Flooded = false; _sprayT = 0f; }

    static bool _hooked;
    static void Hook()
    {
        if (_hooked) return;
        _hooked = true;
        ElementWorld.Grid.SeaDepth = Depth;
    }

    /// <summary>0 not the sea, 1 shallow sea, 2 deep sea. The tidal flat counts as shallow while flooded.</summary>
    public static int Depth(float x, float z)
    {
        var p = new Vector2(x, z);
        foreach (var c in _coasts)
        {
            if (c.Deep.HasPoint(p)) return 2;
            if (c.Sea.HasPoint(p) || Flooded && c.Flat.HasPoint(p)) return 1;
        }
        return 0;
    }
    public static int Depth(Vector3 p) => Depth(p.X, p.Z);
    public static bool OnShore(Vector3 p) => _coasts.Any(c => c.Spray.HasPoint(new Vector2(p.X, p.Z)));

    /// <summary>The tide and the spray. ElementWorld.Step calls it.</summary>
    public static void Step(float dt)
    {
        if (_coasts.Count == 0) return;
        TideT += dt;
        float t = Tide;
        if (!Flooded && t >= FloodAt) SetFlood(true);
        else if (Flooded && t <= DrainAt) SetFlood(false);

        if ((_sprayT += dt) < 1f) return;
        _sprayT = 0f;
        if (ElementWorld.Grid.Wind.Length() < SprayWind) return;
        foreach (var c in _coasts)
        {
            foreach (var cell in ElementWorld.Grid.Active.Where(x => x.Burning && c.Spray.HasPoint(new Vector2(x.Center.X, x.Center.Z))).ToList())
                ElementWorld.ApplyStimulusAt(cell.Center, Stimulus.Wet, 0.6f, 0.5f);
            foreach (var h in StatusHost.All.ToArray())
            {
                if (!GodotObject.IsInstanceValid(h) || h.Body == null || !h.Body.IsInsideTree()) continue;
                var bp = h.Body.GlobalPosition;
                if (!c.Spray.HasPoint(new Vector2(bp.X, bp.Z))) continue;
                h.SetTimed(StatusIds.Wet, 1, SpraySeconds);
                Sprayed++;
            }
        }
    }

    /// <summary>High water over the flats (or low water off them). Tests call it to skip the wait.</summary>
    public static void SetFlood(bool on)
    {
        if (on == Flooded) return;
        Flooded = on;
        foreach (var c in _coasts)
        {
            if (on)
            {
                // the sea comes in over the strand: fires on it go out
                ElementWorld.Grid.Soak(c.Flat);
                ElementWorld.Grid.PaintRegion(c.Flat, c.Top, Surface.Water);
                Floods++;
            }
            else ElementWorld.Grid.ClearRegion(c.Flat, Surface.Water);
        }
    }
}
