using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Remiris.World;

/// <summary>One square metre of painted ground.</summary>
public sealed class ElementCell
{
    public int X, Z, Level;
    public float Top;                 // world height of the surface
    public Surface Base;              // what was painted
    public Surface Now;               // what it is right now (water may be ice, grass may be ash, snow may be mud)
    public bool Outdoors = true;      // rain reaches it
    public float Fuel;                // seconds of burning left
    public float Heat;                // 0..1, ignites at 1
    public bool Burning;
    public float Wet, Charge, Steam, IceLeft, Regrow;
    /// <summary>Heat and voltage (12/04): how hot the fire here burns (0.75 ordinary; colour by <see cref="Stimuli.FireTint"/>),
    /// and the level of the last shock through it (arc colour by <see cref="Stimuli.VoltTint"/>).</summary>
    public float Temp, Volt;
    /// <summary>Seconds left of the hum before a lightning strike (storm warning: the cell sparks, nothing is shocked yet).</summary>
    public float Hum;
    /// <summary>Grid time its dew was last dried off (dew comes back after ElementTuning.DewBack seconds).</summary>
    public double DewOff = -1e9;
    /// <summary>Seconds left of a Shadow's pool of dark here (hide in it; Dawnlight clears it).</summary>
    public float Dark;
    /// <summary>Grid time this cell went to sleep (only its regrow or thaw timer was left, or rain keeps it wet); -1 awake.</summary>
    internal double SleptAt = -1;
    /// <summary>Painted over or taken away while the ground's tick was still under way: the rest of the tick skips it.</summary>
    internal bool Gone;
    public Vector2 Push; public float PushT;   // a Force that fans this cell's fire one way
    public Vector3 Center => new((X + 0.5f) * ElementTuning.Cell, Top, (Z + 0.5f) * ElementTuning.Cell);
    public bool IsWet => Wet > 0f || Now == Surface.Water;
    /// <summary>Made on demand from a painted region (open-world fields): the view draws no tufts for it.</summary>
    public bool FromRegion;
    /// <summary>Where the fire burning here started (open-field fires die out FieldFireReach from it).</summary>
    public Vector2 Origin;
    /// <summary>Who lit the fire burning here (passed along as it spreads, so the law can blame an arsonist).</summary>
    public Node By;
    /// <summary>Seconds since water here froze (counts down from 1): anyone wading in it when it froze is locked in.</summary>
    public float FreshIce;
    /// <summary>How far Aqua has washed this sludge (1 = clean). Cleaned: it was sludge and runs clear now.</summary>
    public float Clean;
    public bool Cleaned;
    internal bool Idle => !Burning && Heat <= 0f && Wet <= 0f && Charge <= 0f && Steam <= 0f && IceLeft <= 0f && Regrow <= 0f && PushT <= 0f && Hum <= 0f && Dark <= 0f;
}

public enum ElementEventKind { Ignite, BurnOut, Douse, Steam, Freeze, Thaw, Shatter, Electrify, Condense, Regrow, Fan, StructureIgnite, StructureBreak, Detonate, GlyphGlow, Brittle, Overcharge, Cleanse, Fizzle, Ember, Crush, Hum }

/// <summary>Fizzle = a power stimulus landed and the built rules do nothing with it (fire on mud or metal, water on bare earth):
/// <see cref="ElementEvent.With"/> says which, so the notebook can write the lesson down.</summary>
public readonly record struct ElementEvent(ElementEventKind Kind, Vector3 At, int Cells = 1, Node Source = null, object Subject = null, Stimulus? With = null);

/// <summary>v9 world chemistry (12/03): the ground layer. A sparse grid of 1 m cells that level code paints with
/// surfaces (grass, brush, planks, water, metal ...). Stimuli change cells (heat lights grass, cold freezes water into a
/// walkable sheet, shock electrifies a whole connected pool), cells change each other (fire spreads to fuel, dries wet
/// fuel first, melts ice beside it) and only cells with something going on are ticked. Pure C#: no nodes, so the tests
/// drive it with <see cref="Step"/>. Bodies and structures are handled by <see cref="ElementWorld"/>.</summary>
public sealed class ElementGrid
{
    const float LevelHeight = 2.5f;
    readonly Dictionary<long, ElementCell> _cells = new();
    readonly HashSet<ElementCell> _active = new();
    readonly List<ElementCell> _scratch = new();
    float _acc;

    public bool Raining;
    /// <summary>Set when a grass or water cell changed look (the view rebuilds its static layers).</summary>
    public bool Dirty = true;
    // v9 perf pass (12/04): which 32-cell chunks changed look, so the view redraws those and not the whole field.
    // DirtyAll: everything (a paint, a clear, a restore). Dirty stays true whenever either is set.
    public bool DirtyAll = true;
    public readonly HashSet<long> DirtyChunks = new();
    public const int ChunkShift = 5;   // 32 cells
    public static long ChunkKey(int x, int z) => ((long)(x >> ChunkShift) << 32) ^ (uint)(z >> ChunkShift);
    readonly Dictionary<long, List<ElementCell>> _byChunk = new();
    static readonly List<ElementCell> NoCells = new();
    public IReadOnlyList<ElementCell> CellsInChunk(long key) => _byChunk.TryGetValue(key, out var l) ? l : NoCells;
    public IEnumerable<long> Chunks => _byChunk.Keys;
    void MarkDirty(ElementCell c) { Dirty = true; DirtyChunks.Add(ChunkKey(c.X, c.Z)); }
    void MarkAll() { Dirty = true; DirtyAll = true; }
    void Index(ElementCell c)
    {
        long k = ChunkKey(c.X, c.Z);
        if (!_byChunk.TryGetValue(k, out var l)) _byChunk[k] = l = new List<ElementCell>();
        l.Add(c);
    }
    void Unindex(ElementCell c) { if (_byChunk.TryGetValue(ChunkKey(c.X, c.Z), out var l)) l.Remove(c); }
    public int Count => _cells.Count;
    public IEnumerable<ElementCell> All => _cells.Values;
    public IReadOnlyCollection<ElementCell> Active => _active;
    public event Action<ElementEvent> Reacted;
    public int BurningCount { get; private set; }

    static long Key(int x, int z, int level) => ((long)(x & 0xFFFFF) << 40) | ((long)(z & 0xFFFFF) << 20) | (long)(level & 0xFFFFF);
    static int LevelOf(float y) => Mathf.FloorToInt(y / LevelHeight);
    static int Cx(float x) => Mathf.FloorToInt(x / ElementTuning.Cell);

    public void Clear() { TimeStopped = false; _held.Clear(); _sleepQ.Clear(); _rainSleep.Clear(); _now = 0; _wasRaining = false; _cells.Clear(); _byChunk.Clear(); DouseScale = 1f; DirtyChunks.Clear(); _active.Clear(); _scratch.Clear(); _at = 0; _regions.Clear(); _acc = 0f; MarkAll(); BurningCount = 0; CatchScale = DryScale = IceScale = 1f; Wind = Vector2.Zero; ColdAt = null; ColdEverywhere = false; Dew = 0f; _emberRng = new(9173); }

    /// <summary>A painted area too big to store cell by cell (open-world fields and lakes): its cells are made the first
    /// time anything touches them. Later regions win over earlier ones where they overlap.</summary>
    readonly List<(Rect2 xz, float top, Surface s, bool outdoors)> _regions = new();
    public int Regions => _regions.Count;
    // ---- climate (set by ElementWorld from the weather and the clock; 1 / zero = neutral, as in tests and labyrinths)
    /// <summary>How readily outdoor fuel catches (night dew lowers it, a dry noon raises it).</summary>
    public float CatchScale = 1f;
    /// <summary>12/30: inside the city a fire in the open burns its fuel this many times as fast: the fire carts and wells of the
    /// King's Works and fitted trades (CityWorks "fire_douse"; Levels/CityRail.cs keeps it up to date). 1 = nobody to put it out.</summary>
    public float DouseScale { get; private set; } = 1f;
    Vector2 _douseAt; float _douseR2;
    public void DouseIn(Vector3 centre, float radius, float scale) { _douseAt = new Vector2(centre.X, centre.Z); _douseR2 = radius * radius; DouseScale = radius > 0f ? Mathf.Max(1f, scale) : 1f; }
    public float DouseAt(Vector3 p) => DouseScale > 1f && new Vector2(p.X, p.Z).DistanceSquaredTo(_douseAt) <= _douseR2 ? DouseScale : 1f;
    /// <summary>How fast outdoor wet ground dries (sun raises it).</summary>
    public float DryScale = 1f;
    /// <summary>How long outdoor ice lasts.</summary>
    public float IceScale = 1f;
    /// <summary>Dew on outdoor grass and brush, 0..1 (the weather thread sets it: dawn and night under clear or misty skies,
    /// any fog). A quick Pyre only dries dewy fuel (a charged one lights it), and fire spreads slower into it.</summary>
    public float Dew;
    public bool Dewy(ElementCell c) => Dew > 0f && c.Outdoors && !c.Burning && c.Wet <= 0f && c.Now != Surface.Planks && Stimuli.Flammable(c.Now) && _now - c.DewOff > ElementTuning.DewBack;
    /// <summary>Wind over outdoor fire: direction (x, z) times strength 0..1. Fire runs downwind.</summary>
    public Vector2 Wind;
    /// <summary>Cold country (snowy foothills): ice lasts longer and fuel is slow to catch. Null = nowhere.</summary>
    public Func<float, float, bool> ColdAt;
    /// <summary>v9 weather: snow or a blizzard makes all outdoor ground cold country.</summary>
    public bool ColdEverywhere;
    bool Cold(ElementCell c) => ColdEverywhere && c.Outdoors || ColdAt != null && ColdAt(c.Center.X, c.Center.Z);

    /// <summary>Sea and coast (ElementSea): 0 not the sea, 1 shallow salt water, 2 deep. Null: no sea anywhere.</summary>
    public Func<float, float, int> SeaDepth;
    int Sea(ElementCell c) => SeaDepth == null || c.Base != Surface.Water || !c.FromRegion ? 0 : SeaDepth(c.Center.X, c.Center.Z);   // painted water (a ship's scuppers) is not the sea

    public void PaintRegion(Rect2 xz, float top, Surface s, bool outdoors = true) => _regions.Add((xz.Abs(), top, s, outdoors));

    /// <summary>The sea over a strand (ElementSea's tide): every painted cell in the rect is soaked and its fire put out.</summary>
    public int Soak(Rect2 xz, Node src = null)
    {
        int n = 0;
        xz = xz.Abs();
        foreach (var c in _cells.Values.Where(c => !c.FromRegion && xz.HasPoint(new Vector2(c.Center.X, c.Center.Z))).ToList())
        {
            if (c.Burning) { Extinguish(c, true); Emit(ElementEventKind.Douse, c, 1, src); n++; continue; }
            if (c.Now is Surface.Water or Surface.Ice) continue;
            c.Wet = Mathf.Max(c.Wet, ElementTuning.WetSeconds); c.Heat = 0f; Wake(c); n++;
        }
        return n;
    }

    /// <summary>Takes a painted region away again (a tide draining off a flat), with every cell made from it.</summary>
    public void ClearRegion(Rect2 xz, Surface s)
    {
        xz = xz.Abs();
        _regions.RemoveAll(r => r.s == s && r.xz.Equals(xz));
        foreach (var k in _cells.Where(kv => kv.Value.FromRegion && kv.Value.Base == s && xz.HasPoint(new Vector2(kv.Value.Center.X, kv.Value.Center.Z))).Select(kv => kv.Key).ToList())
        {
            var c = _cells[k];
            if (c.Burning) BurningCount--;
            _active.Remove(c); c.Gone = true;
            _cells.Remove(k);
            Unindex(c);
        }
        MarkAll();
    }

    /// <summary>Paint a rectangle of surface centred on <paramref name="center"/> (its Y is the surface height).
    /// Painting over a cell replaces it.</summary>
    public int Paint(Vector3 center, Vector2 size, Surface s, bool outdoors = true)
    {
        int n = 0;
        int x0 = Cx(center.X - size.X * 0.5f + 0.01f), x1 = Cx(center.X + size.X * 0.5f - 0.01f);
        int z0 = Cx(center.Z - size.Y * 0.5f + 0.01f), z1 = Cx(center.Z + size.Y * 0.5f - 0.01f);
        for (int x = x0; x <= x1; x++)
            for (int z = z0; z <= z1; z++)
            {
                var c = new ElementCell { X = x, Z = z, Level = LevelOf(center.Y + 0.05f), Top = center.Y, Base = s, Now = s, Outdoors = outdoors, Fuel = Stimuli.Fuel(s) };
                if (_cells.TryGetValue(Key(x, z, c.Level), out var old)) { if (old.Burning) BurningCount--; _active.Remove(old); old.Gone = true; if (old.SleptAt >= 0) { old.SleptAt = -1; Sleeping--; } Unindex(old); }
                _cells[Key(x, z, c.Level)] = c;
                Index(c);
                n++;
            }
        MarkAll();
        return n;
    }

    /// <summary>The cell if it has been painted or walked; it makes none.</summary>
    public ElementCell Peek(int x, int z, int level) => _cells.GetValueOrDefault(Key(x, z, level));
    ElementCell Get(int x, int z, int level)
    {
        if (_cells.TryGetValue(Key(x, z, level), out var c)) return c;
        if (_regions.Count == 0) return null;
        var p = new Vector2((x + 0.5f) * ElementTuning.Cell, (z + 0.5f) * ElementTuning.Cell);
        for (int i = _regions.Count - 1; i >= 0; i--)
        {
            var r = _regions[i];
            if (LevelOf(r.top + 0.05f) != level || !r.xz.HasPoint(p)) continue;
            c = new ElementCell { X = x, Z = z, Level = level, Top = r.top, Base = r.s, Now = r.s, Outdoors = r.outdoors, Fuel = Stimuli.Fuel(r.s), FromRegion = true };
            _cells[Key(x, z, level)] = c;
            Index(c);
            return c;
        }
        return null;
    }

    /// <summary>The cell a body standing at <paramref name="feet"/> is on (or wading in). Null = unpainted ground.</summary>
    public ElementCell At(Vector3 feet)
    {
        int x = Cx(feet.X), z = Cx(feet.Z), l = LevelOf(feet.Y);
        ElementCell best = null;
        float bestD = float.MaxValue;
        for (int dl = -1; dl <= 1; dl++)
        {
            var c = Get(x, z, l + dl);
            if (c == null) continue;
            float d = c.Top - feet.Y;              // + = surface above the feet (wading)
            if (d < -0.7f || d > (c.Base == Surface.Water ? 1.4f : 0.5f)) continue;
            if (Mathf.Abs(d) < bestD) { bestD = Mathf.Abs(d); best = c; }
        }
        return best;
    }

    /// <summary>Every cell whose centre is within <paramref name="radius"/> of the point (flat distance) and within 2 m up or down.</summary>
    public List<ElementCell> In(Vector3 p, float radius)
    {
        var list = new List<ElementCell>();
        int r = Mathf.CeilToInt(radius / ElementTuning.Cell);
        int cx = Cx(p.X), cz = Cx(p.Z), l = LevelOf(p.Y);
        for (int x = cx - r; x <= cx + r; x++)
            for (int z = cz - r; z <= cz + r; z++)
                for (int dl = -1; dl <= 1; dl++)
                {
                    var c = Get(x, z, l + dl);
                    if (c == null || Mathf.Abs(c.Top - p.Y) > 2f) continue;
                    var d = c.Center - p; d.Y = 0f;
                    if (d.Length() <= radius + 0.5f * ElementTuning.Cell) list.Add(c);
                }
        return list;
    }

    /// <summary>Neighbours on the same surface sheet: same level, or a level up or down within 0.8 m (slopes and steps).</summary>
    static readonly int[] Dx8 = { -1, -1, -1, 0, 0, 1, 1, 1 }, Dz8 = { -1, 0, 1, -1, 1, -1, 0, 1 };

    /// <summary>The neighbour one step over, on this level or the one just above or below (as Around).</summary>
    ElementCell Near(ElementCell c, int dx, int dz)
    {
        for (int k = 0; k < 3; k++)
        {
            int dl = k == 0 ? 0 : k == 1 ? -1 : 1;
            var n = Get(c.X + dx, c.Z + dz, c.Level + dl);
            if (n != null && Mathf.Abs(n.Top - c.Top) <= 0.8f) return n;
        }
        return null;
    }

    IEnumerable<(ElementCell c, bool diag, int dx, int dz)> Around(ElementCell c, bool diagonals = true)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
            {
                if (dx == 0 && dz == 0) continue;
                bool diag = dx != 0 && dz != 0;
                if (diag && !diagonals) continue;
                for (int k = 0; k < 3; k++)
                {
                    int dl = k == 0 ? 0 : k == 1 ? -1 : 1;   // the same level first: almost always the one
                    var n = Get(c.X + dx, c.Z + dz, c.Level + dl);
                    if (n != null && Mathf.Abs(n.Top - c.Top) <= 0.8f) { yield return (n, diag, dx, dz); break; }
                }
            }
    }

    internal void Wake(ElementCell c)
    {
        if (c.SleptAt >= 0) Rouse(c);
        _active.Add(c);
    }

    // ------------------------------------------------------------------ sleep (CPU pass 12/03)
    // A cell with nothing to do but count down its regrowth or thaw (a burnt field, a frozen lake), or that only stays
    // wet because it is raining, leaves the active set; its timers are settled from the grid clock when it wakes (a
    // neighbour, a power, the due time, or the rain stopping). Same results, a fraction of the ticks.
    double _now;
    bool _wasRaining;
    readonly PriorityQueue<ElementCell, double> _sleepQ = new();
    readonly List<ElementCell> _rainSleep = new();
    public int Sleeping { get; private set; }

    bool CanSleep(ElementCell c) => !c.Burning && c.Heat <= 0f && c.Charge <= 0f && c.Steam <= 0f && c.PushT <= 0f && c.FreshIce <= 0f
        && (c.Wet <= 0f || RainOn(c)) && (c.Regrow > 0f || c.IceLeft > 0f || c.Wet > 0f);

    void Sleep(ElementCell c)
    {
        _active.Remove(c);
        c.SleptAt = _now;
        Sleeping++;
        float due = Mathf.Min(c.Regrow > 0f ? c.Regrow : float.MaxValue, c.IceLeft > 0f ? c.IceLeft : float.MaxValue);
        if (due < float.MaxValue) _sleepQ.Enqueue(c, _now + due);
        if (c.Wet > 0f) _rainSleep.Add(c);
    }

    /// <summary>Before anything changes a cell's timers: settle them if it was asleep, and make it active.</summary>
    void Touch(ElementCell c) { if (c.SleptAt >= 0) { Rouse(c); _active.Add(c); } }

    void Rouse(ElementCell c)
    {
        float gone = (float)(_now - c.SleptAt);
        c.SleptAt = -1;
        Sleeping--;
        if (c.Regrow > 0f) c.Regrow = Mathf.Max(0.0001f, c.Regrow - gone);
        if (c.IceLeft > 0f) c.IceLeft = Mathf.Max(0.0001f, c.IceLeft - gone);
    }

    /// <summary>Seconds of regrowth (or thaw) a cell has left, asleep or awake.</summary>
    public float RegrowLeft(ElementCell c) => c.SleptAt >= 0 ? Mathf.Max(0f, c.Regrow - (float)(_now - c.SleptAt)) : c.Regrow;
    public float IceLeftOf(ElementCell c) => c.SleptAt >= 0 ? Mathf.Max(0f, c.IceLeft - (float)(_now - c.SleptAt)) : c.IceLeft;

    // ------------------------------------------------------------------ saved state (ElementLedger)
    /// <summary>Every cell that exists (painted, or made from a region when something touched it).</summary>
    public IEnumerable<ElementCell> Cells => _cells.Values;
    /// <summary>The cell at grid coordinates, made from a painted region if need be (null where nothing was painted).</summary>
    public ElementCell Cell(int x, int z, int level) => Get(x, z, level);

    /// <summary>Put a saved state back on a cell, quietly (no events): ash or mud that regrows in <paramref name="seconds"/>
    /// (0 = until restored), ice that thaws in <paramref name="seconds"/>, sludge washed clean, or the painted surface.</summary>
    public void Load(ElementCell c, Surface now, float seconds, bool cleaned = false)
    {
        Touch(c);
        if (c.Burning) { c.Burning = false; BurningCount--; }
        c.Heat = 0f; c.Wet = c.Charge = c.Steam = c.PushT = 0f;
        if (cleaned) { c.Base = c.Now = Surface.Water; c.Cleaned = true; c.Clean = 0f; c.Regrow = 0f; c.Fuel = 0f; }
        else if (now == c.Base) { c.Now = c.Base; c.Fuel = Stimuli.Fuel(c.Base); c.Regrow = 0f; c.IceLeft = 0f; }
        else if (now == Surface.Ice) { c.Now = Surface.Ice; c.IceLeft = seconds; c.FreshIce = 0f; }
        else { c.Now = now; c.Fuel = 0f; c.Regrow = seconds; }
        Wake(c); MarkDirty(c);
    }

    // ------------------------------------------------------------------ stopped time (the Celestial's tiers 2 and 3)
    /// <summary>Outside time: every cell as it stands is held (fire hangs unburning, steam hangs, water lies like glass)
    /// until a power touches it. A touched cell runs again, but a held neighbour never catches, melts or carries from it,
    /// so fire cannot spread across a stopped world and a shock stops at the first held cell.</summary>
    public bool TimeStopped { get; private set; }
    readonly HashSet<ElementCell> _held = new();
    public int HeldCount => _held.Count;
    public void StopTime() { TimeStopped = true; _held.Clear(); foreach (var c in _cells.Values) _held.Add(c); }
    public void StartTime() { TimeStopped = false; _held.Clear(); }
    public bool Held(ElementCell c) => TimeStopped && c != null && _held.Contains(c);
    void Emit(ElementEventKind k, ElementCell c, int n = 1, Node src = null) => Reacted?.Invoke(new ElementEvent(k, c.Center, n, src, c));

    bool RainOn(ElementCell c) => Raining && c.Outdoors;

    public bool Ignite(ElementCell c, Node src = null) => Ignite(c, src, null);

    bool Ignite(ElementCell c, Node src, ElementCell from)
    {
        if (c != null && from != null && c.FromRegion && from.Origin.DistanceTo(new Vector2(c.Center.X, c.Center.Z)) > ElementTuning.FieldFireReach) return false;
        if (c == null || c.Burning || !Stimuli.Flammable(c.Now) || c.IsWet || RainOn(c) && c.Now != Surface.Planks) return false;
        if (BurningCount >= ElementTuning.MaxBurning) return false;   // a fire can only get so big (budget and a natural stop in open fields)
        c.Burning = true;
        c.Heat = 1f;
        float fuelT = Stimuli.FuelTemp(c.Now);
        c.Temp = from != null ? Mathf.Lerp(from.Temp, fuelT, 0.35f) : Mathf.Max(fuelT, _igniteTemp);
        c.Origin = from != null ? from.Origin : new Vector2(c.Center.X, c.Center.Z);
        c.By = src ?? from?.By;
        if (c.Fuel <= 0f) c.Fuel = Stimuli.Fuel(c.Now);
        BurningCount++;
        Wake(c);
        Emit(ElementEventKind.Ignite, c, 1, src);
        return true;
    }

    void Extinguish(ElementCell c, bool wet)
    {
        if (c.Burning) BurningCount--;
        c.Burning = false; c.Heat = 0f;
        if (wet) c.Wet = Mathf.Max(c.Wet, ElementTuning.WetSeconds);
        Wake(c);
    }

    void Freeze(ElementCell c, float seconds)
    {
        Touch(c);
        if (c.Burning) Extinguish(c, false);
        if (c.Now == Surface.Water) c.FreshIce = 1f;
        if (c.Outdoors) seconds *= IceScale * (Cold(c) ? 1.6f : 1f);
        c.Now = Surface.Ice; c.IceLeft = Mathf.Max(c.IceLeft, seconds); c.Steam = 0f; c.Charge = 0f;
        Wake(c); MarkDirty(c);
    }

    /// <summary>Level setup: freezes the water cells in a painted rectangle (a glacier plug, a frozen channel) for the
    /// given seconds without locking anyone in. Heat still thaws them. Returns the cells frozen.</summary>
    public int FreezeRect(Vector3 center, Vector2 size, float seconds)
    {
        int n = 0;
        int x0 = Cx(center.X - size.X * 0.5f + 0.01f), x1 = Cx(center.X + size.X * 0.5f - 0.01f);
        int z0 = Cx(center.Z - size.Y * 0.5f + 0.01f), z1 = Cx(center.Z + size.Y * 0.5f - 0.01f);
        for (int x = x0; x <= x1; x++)
            for (int z = z0; z <= z1; z++)
            {
                var c = At(new Vector3((x + 0.5f) * ElementTuning.Cell, center.Y, (z + 0.5f) * ElementTuning.Cell));
                if (c == null || c.Now != Surface.Water) continue;
                Freeze(c, seconds); c.FreshIce = 0f; n++;
            }
        return n;
    }

    /// <summary>Sludge washed clean: the cell is clear water for good, and the flush loosens the sludge beside it.</summary>
    void Cleanse(ElementCell c, Node src)
    {
        var q = new Queue<ElementCell>();
        q.Enqueue(c);
        while (q.Count > 0)
        {
            var x = q.Dequeue();
            if (x.Cleaned) continue;
            Touch(x);
            if (x.Burning) Extinguish(x, false);
            x.Base = x.Now = Surface.Water; x.Cleaned = true; x.Clean = 0f; x.Regrow = 0f; x.Fuel = 0f; x.Heat = 0f;
            Wake(x); MarkDirty(x);
            Emit(ElementEventKind.Cleanse, x, 1, src);
            foreach (var (n, _, _, _) in Around(x, false))
                if (n.Base == Surface.Sludge && !n.Cleaned && (n.Clean += ElementTuning.CleanSpread) >= 1f) q.Enqueue(n);
        }
    }

    void Thaw(ElementCell c)
    {
        if (c.Now != Surface.Ice) return;
        c.Now = c.Base == Surface.Ice ? Surface.Water : c.Base;
        if (c.Base != Surface.Water && c.Base != Surface.Ice) c.Wet = Mathf.Max(c.Wet, ElementTuning.WetSeconds * 0.5f);
        c.IceLeft = 0f;
        Wake(c); MarkDirty(c);
    }

    // ------------------------------------------------------------------ stimuli
    /// <summary>A stimulus lands on the ground. Strength is about 0.5 for a light cast and 1 to 1.5 for a charged one.
    /// Returns how many cells changed.</summary>
    public int Apply(Vector3 at, Stimulus s, float strength, float radius, Vector3 dir = default, Node src = null)
    {
        var cells = In(at, radius);
        int changed = 0;
        if (TimeStopped) foreach (var c in cells) _held.Remove(c);   // a power's touch starts that cell's time
        foreach (var c in cells) Touch(c);
        switch (s)
        {
            case Stimulus.Heat:
                foreach (var c in cells)
                {
                    if (c.Now == Surface.Ice) { Thaw(c); c.Steam = ElementTuning.SteamSeconds * 0.5f; Emit(ElementEventKind.Thaw, c, 1, src); changed++; continue; }
                    if (c.Now == Surface.Water) { c.Steam = ElementTuning.SteamSeconds; Wake(c); Emit(ElementEventKind.Steam, c, 1, src); changed++; continue; }
                    if (c.Now == Surface.Snow) { c.Now = Surface.Mud; c.Regrow = ElementTuning.RegrowSeconds; Wake(c); MarkDirty(c); changed++; continue; }
                    if (c.Steam > 0f) c.Steam += 2f;
                    if (Stimuli.Flammable(c.Now) && !c.Burning)
                    {
                        // dew on the grass: a quick cast only dries it off (a little steam); a charged one goes through
                        if (strength < ElementTuning.DewBurn && Dewy(c)) { c.DewOff = _now; c.Steam = Mathf.Max(c.Steam, 1f); Wake(c); changed++; continue; }
                        // wet fuel has to dry first; heat this strong (a charged Pyre, lightning) boils it dry and goes on to light it
                        if (c.Wet > 0f) { c.Wet = strength >= ElementTuning.FlashDry ? 0f : Mathf.Max(0f, c.Wet - 12f * strength); c.Steam = Mathf.Max(c.Steam, 2f); Wake(c); changed++; if (strength < ElementTuning.FlashDry) continue; }
                        c.Heat += strength * 2f * Stimuli.Catch(c.Now);
                        Wake(c);
                        _igniteTemp = Stimuli.TempFromHeat(strength);
                        if (c.Heat >= 1f && Ignite(c, src)) changed++;
                        _igniteTemp = 0f;
                    }
                    else if (!c.Burning) { c.Heat = Mathf.Min(1f, c.Heat + strength * 0.5f); Wake(c); }
                }
                break;

            case Stimulus.Cold:
                foreach (var c in cells)
                {
                    if (c.Burning)
                    {
                        if (strength >= 0.5f) { Extinguish(c, false); Emit(ElementEventKind.Douse, c, 1, src); changed++; }
                        else c.Fuel *= 0.5f;
                        continue;
                    }
                    // steam condenses; over open water the same cast then goes on to freeze it
                    if (c.Steam > 0f) { c.Steam = 0f; c.Wet = Mathf.Max(c.Wet, ElementTuning.WetSeconds * 0.5f); Wake(c); Emit(ElementEventKind.Condense, c, 1, src); changed++; if (c.Now != Surface.Water) continue; }
                    // ice remembers who made it (Black Ice counts foes down on the player's own ice)
                    if (c.Now == Surface.Water)
                    {
                        // salt water resists frost: a quick cast does nothing on the sea, a charged one makes a short floe
                        int sea = Sea(c);
                        if (sea > 0 && strength < ElementSea.SaltFreeze) continue;
                        Freeze(c, ElementTuning.IceSeconds * (0.6f + 0.4f * Mathf.Min(1.5f, strength)) * (sea == 2 ? 0.33f : sea == 1 ? 0.5f : 1f)); c.By = src; changed++; continue;
                    }
                    if (c.Now == Surface.Ice) { c.IceLeft = Mathf.Max(c.IceLeft, ElementTuning.IceSeconds); continue; }
                    // wet ground and mud take a thin skin of ice: slick, and it cannot burn until it thaws
                    if (c.Wet > 0f || c.Now == Surface.Mud) { Freeze(c, ElementTuning.IceSeconds * 0.3f); c.By = src; changed++; continue; }
                    c.Heat = 0f;
                }
                if (changed > 0) Reacted?.Invoke(new ElementEvent(ElementEventKind.Freeze, at, changed, src));
                break;

            case Stimulus.Wet:
                foreach (var c in cells)
                {
                    // the Mender's sludge washes clean (ash left by burning it off washes away twice as fast)
                    if (c.Base == Surface.Sludge && (c.Now == Surface.Sludge || c.Now == Surface.Ash))
                    {
                        if (c.Burning) Extinguish(c, false);
                        c.Clean += ElementTuning.CleanPerCast * Mathf.Max(0.6f, strength) * (c.Now == Surface.Ash ? 2f : 1f);
                        if (c.Clean >= 1f) Cleanse(c, src); else Wake(c);
                        changed++;
                        continue;
                    }
                    if (c.Burning) { Extinguish(c, true); Emit(ElementEventKind.Douse, c, 1, src); changed++; continue; }
                    if (c.Now is Surface.Water or Surface.Ice) continue;
                    c.Wet = Mathf.Max(c.Wet, ElementTuning.WetSeconds); c.Heat = 0f;
                    Wake(c); changed++;
                }
                break;

            case Stimulus.Shock:
                // current enters what the spark touches: the nearest surface, not a pool a level below (a ship's
                // scuppers over the sea, a crypt under a floor)
                if (cells.Count > 0)
                {
                    float best = cells.Min(c => Mathf.Abs(c.Top - at.Y));
                    cells = cells.Where(c => Mathf.Abs(c.Top - at.Y) <= best + 0.6f).ToList();
                }
                changed = Electrify(cells, at, strength, src);
                break;

            case Stimulus.Force:
            {
                var flat = new Vector2(dir.X, dir.Z);
                if (flat.LengthSquared() < 0.01f) flat = Vector2.Zero; else flat = flat.Normalized();
                foreach (var c in In(at, radius + 1.5f))
                {
                    if (c.Steam > 0f) { c.Steam = 0f; Wake(c); changed++; }   // the push clears steam and mist
                    if (c.Burning && flat != Vector2.Zero)
                    {
                        c.Push = flat; c.PushT = 3f * Mathf.Max(0.5f, strength);
                        // the fire leans and jumps one or two cells downwind at once
                        for (int k = 1; k <= 2; k++)
                        {
                            var n = Get(c.X + Mathf.RoundToInt(flat.X * k), c.Z + Mathf.RoundToInt(flat.Y * k), c.Level);
                            if (n == null || !Stimuli.Flammable(n.Now) || n.Burning || n.IsWet) continue;
                            n.Heat += 0.6f * strength * Stimuli.Catch(n.Now);
                            Wake(n);
                            if (n.Heat >= 1f) Ignite(n, src, c);
                        }
                        changed++;
                    }
                }
                if (changed > 0) Reacted?.Invoke(new ElementEvent(ElementEventKind.Fan, at, changed, src));
                break;
            }

            case Stimulus.Blast:
                foreach (var c in cells)
                {
                    if (c.Burning && c.Now != Surface.Planks) { Extinguish(c, false); changed++; }
                    if (c.Steam > 0f) { c.Steam = 0f; changed++; }
                    if (c.Now == Surface.Ice) { Thaw(c); Emit(ElementEventKind.Shatter, c, 1, src); changed++; }
                }
                break;

            case Stimulus.Sound:
                if (strength < 0.8f) break;
                foreach (var c in cells)
                    if (c.Now == Surface.Ice && c.Base != Surface.Water) { Thaw(c); Emit(ElementEventKind.Shatter, c, 1, src); changed++; }   // thin skins ring apart; a frozen pond holds
                break;

            case Stimulus.Light:
                // light changes bodies (dazzle, reveal) and Inheritance glyphs; on the ground it clears a Shadow's dark and,
                // strong enough (a charged cast), sears the Cult's black sludge back to dry mud for a while
                foreach (var c in cells)
                {
                    if (c.Dark > 0f) { c.Dark = 0f; changed++; }
                    if (c.Now == Surface.Sludge && !c.Burning && strength >= ElementTuning.LightSear)
                    {
                        c.Now = Surface.Mud; c.Regrow = ElementTuning.RegrowSeconds; Wake(c); Dirty = true;
                        Emit(ElementEventKind.Cleanse, c, 1, src); changed++;
                    }
                }
                break;

            case Stimulus.Dark:
                // Shadow: small, ordinary flames go out (a hot blaze shrugs it off; burning sludge, the Cult's own, always
                // goes out), and the ground keeps a pool of dark for a while
                foreach (var c in cells)
                {
                    if (c.Burning && (c.Temp < ElementTuning.SnuffTemp || c.Base == Surface.Sludge)) { Extinguish(c, false); changed++; }
                    c.Dark = Mathf.Max(c.Dark, ElementTuning.DarkSeconds * Mathf.Clamp(strength, 0.6f, 1.5f));
                    Wake(c); changed++;
                }
                break;

            case Stimulus.Pull:
            {
                // Draw's well: steam is drawn off, flames lean in toward the well and reach one cell further toward it
                foreach (var c in In(at, radius + 1.5f))
                {
                    if (c.Steam > 0f) { c.Steam = 0f; Wake(c); changed++; }
                    if (!c.Burning) continue;
                    var to = new Vector2(at.X - c.Center.X, at.Z - c.Center.Z);
                    if (to.LengthSquared() < 0.25f) continue;
                    var flat = to.Normalized();
                    c.Push = flat; c.PushT = 3f * Mathf.Max(0.5f, strength);
                    var n = Get(c.X + Mathf.RoundToInt(flat.X), c.Z + Mathf.RoundToInt(flat.Y), c.Level);
                    if (n != null && Stimuli.Flammable(n.Now) && !n.Burning && !n.IsWet)
                    {
                        n.Heat += 0.6f * strength * Stimuli.Catch(n.Now);
                        Wake(n);
                        if (n.Heat >= 1f) Ignite(n, src, c);
                    }
                    changed++;
                }
                if (changed > 0) Reacted?.Invoke(new ElementEvent(ElementEventKind.Fan, at, changed, src));
                break;
            }
        }
        return changed;
    }

    /// <summary>Shock: every conductive cell touched starts a flood through the water body or metal run it belongs to.
    /// Wet ground carries it too, but only within 8 m of the hit. Ice does not conduct (a frozen pond is safe to cross).
    /// A strong shock on dry fuel lights it (lightning).</summary>
    int Electrify(List<ElementCell> seeds, Vector3 at, float strength, Node src)
    {
        var seen = new HashSet<ElementCell>();
        var q = new Queue<ElementCell>();
        bool Conductive(ElementCell c) => c.Now is Surface.Water or Surface.Metal || (c.Now != Surface.Ice && (c.Wet > 0f || RainOn(c)));
        foreach (var c in seeds)
        {
            if (Conductive(c)) { seen.Add(c); q.Enqueue(c); }
            else if (strength >= ElementTuning.ShockIgnite && Stimuli.Flammable(c.Now) && !c.IsWet && !RainOn(c)) Ignite(c, src);
        }
        int cap = ElementTuning.ChargeMaxCells;
        // the open sea spreads current thin: it carries SeaShallowReach through the shallows, SeaDeepReach out deep
        int seaAt = seeds.Count > 0 ? seeds.Max(Sea) : 0;
        float seaReach = seaAt == 2 ? ElementSea.SeaDeepReach : seaAt == 1 ? ElementSea.SeaShallowReach : float.MaxValue;
        while (q.Count > 0 && seen.Count < cap)
        {
            var c = q.Dequeue();
            c.Charge = ElementTuning.ChargeSeconds * Mathf.Max(0.6f, strength);
            c.Volt = strength;
            Wake(c);
            foreach (var (n, _, _, _) in Around(c, false))
            {
                if (seen.Contains(n) || !Conductive(n) || Held(n)) continue;
                bool body = n.Now is Surface.Water or Surface.Metal;
                if (!body && (n.Center - at).Length() > 8f) continue;
                if (seaReach < float.MaxValue && (n.Center - at).Length() > (Sea(n) == 2 ? ElementSea.SeaDeepReach : seaReach)) continue;
                seen.Add(n); q.Enqueue(n);
            }
        }
        if (seen.Count > 0)
        {
            var first = System.Linq.Enumerable.First(seen);
            Reacted?.Invoke(new ElementEvent(ElementEventKind.Electrify, first.Center, seen.Count, src, first));
        }
        return seen.Count;
    }

    // ------------------------------------------------------------------ time
    /// <summary>Advance the ground by <paramref name="dt"/> seconds (fixed 0.1 s ticks inside).</summary>
    /// <summary>The last Step moved the ground on, which is most of a frame's work here.</summary>
    public bool Ticked { get; private set; }

    // 12/31 CPU pass: a big fire's tick is shared out over the frames up to the next one, so no single frame carries all of
    // it. Every cell still gets exactly one turn a tick, in the same order; small ground finishes at once as before.
    int _at;          // how far the tick under way has come in _scratch
    float _share;     // work per frame while it is under way
    const float BurnCost = 8f, SmallTick = 500f;   // PROTOTYPE a burning cell looks at eight neighbours; under SmallTick a frame is never split
    bool Busy => _at < _scratch.Count;

    public void Step(float dt)
    {
        _acc += dt;
        Ticked = _acc >= ElementTuning.StepSeconds || Busy;
        bool shared = dt < ElementTuning.StepSeconds * 0.4f;   // long steps (tests, catch-up, a slow machine) do all of it
        if (_acc < ElementTuning.StepSeconds) { if (Busy) Turn(shared ? _share : float.MaxValue); return; }
        if (shared && _acc < ElementTuning.StepSeconds * 2f)
        {
            Turn(float.MaxValue);   // whatever the last tick left, first
            _acc -= ElementTuning.StepSeconds;
            Begin(ElementTuning.StepSeconds);
            int frames = Mathf.Max(1, Mathf.FloorToInt(ElementTuning.StepSeconds / dt * 0.7f));   // the frames left over are for the slow passes (ElementWorld.ShareFrame)
            _share = Mathf.Max(SmallTick, (_scratch.Count + BurningCount * BurnCost) / frames * 1.05f);
            Turn(_share);
            return;
        }
        int guard = 0;
        while (_acc >= ElementTuning.StepSeconds && guard++ < 20)
        {
            _acc -= ElementTuning.StepSeconds;
            Tick(ElementTuning.StepSeconds);
        }
    }

    void Tick(float h) { Turn(float.MaxValue); Begin(h); Turn(float.MaxValue); }

    /// <summary>Opens a tick: the clock moves on, sleepers due now wake, and every active cell is lined up for its turn.</summary>
    void Begin(float h)
    {
        _now += h;
        while (_sleepQ.TryPeek(out var due, out double at) && at <= _now)
        {
            _sleepQ.Dequeue();
            if (due.SleptAt >= 0) Wake(due);
        }
        if (_wasRaining && !Raining) { foreach (var c in _rainSleep) if (c.SleptAt >= 0) Wake(c); _rainSleep.Clear(); }
        _wasRaining = Raining;
        _scratch.Clear();
        _scratch.AddRange(_active);
        _at = 0;
    }

    /// <summary>Gives the next cells in line their turn, up to about <paramref name="work"/> cells' worth.</summary>
    void Turn(float work)
    {
        const float h = ElementTuning.StepSeconds;
        while (_at < _scratch.Count && work > 0f)
        {
            var c = _scratch[_at++];
            work -= c.Burning ? 1f + BurnCost : 1f;
            if (c.Gone) continue;
            if (TimeStopped && _held.Contains(c)) continue;
            if (c.Burning) TickFire(c, h);
            else if (c.Heat > 0f) c.Heat = Mathf.Max(0f, c.Heat - ElementTuning.CoolPerSec * h);

            if (c.Wet > 0f && !RainOn(c)) c.Wet = Mathf.Max(0f, c.Wet - h * (c.Outdoors ? DryScale : 1f));
            if (c.Charge > 0f) c.Charge = Mathf.Max(0f, c.Charge - h);
            if (c.Hum > 0f) c.Hum = Mathf.Max(0f, c.Hum - h);
            if (c.Dark > 0f) c.Dark = Mathf.Max(0f, c.Dark - h);
            if (c.Steam > 0f) c.Steam = Mathf.Max(0f, c.Steam - h * (RainOn(c) ? 2f : 1f));
            if (c.PushT > 0f) c.PushT = Mathf.Max(0f, c.PushT - h);
            if (c.FreshIce > 0f) c.FreshIce = Mathf.Max(0f, c.FreshIce - h);
            if (c.IceLeft > 0f)
            {
                c.IceLeft -= h;
                if (c.IceLeft <= 0f) { Thaw(c); Emit(ElementEventKind.Thaw, c); }
            }
            if (c.Regrow > 0f && !c.Burning)
            {
                c.Regrow -= h;
                if (c.Regrow <= 0f) { c.Regrow = 0f; c.Now = c.Base; c.Fuel = Stimuli.Fuel(c.Base); MarkDirty(c); Emit(ElementEventKind.Regrow, c); }
            }
            if (c.Idle) _active.Remove(c);
            else if (CanSleep(c)) Sleep(c);
        }
    }

    void TickFire(ElementCell c, float h)
    {
        bool rain = RainOn(c);
        c.Fuel -= h * (rain ? 1f / Mathf.Max(0.05f, ElementTuning.RainDouse) : 1f) * (DouseScale > 1f && c.Outdoors ? DouseAt(c.Center) : 1f);
        // its temperature settles to the fuel's, hotter in a wind, cooler in rain or as the fuel runs out (it sinks to red)
        float left = c.Fuel / Mathf.Max(0.1f, Stimuli.Fuel(c.Base));
        float target = Stimuli.FuelTemp(c.Base) + (c.Outdoors ? Wind.Length() * ElementTuning.WindTemp : 0f) - (rain ? 0.25f : 0f);
        if (left < 0.3f) target *= Mathf.Lerp(0.55f, 1f, left / 0.3f);
        c.Temp = Mathf.MoveToward(c.Temp, target, ElementTuning.TempRelax * h);
        float hot = Mathf.Max(1f, c.Temp / 0.75f);
        for (int i = 0; i < 8; i++)   // the eight neighbours, without an iterator (CPU pass: this is the hottest loop)
        {
            int dx = Dx8[i], dz = Dz8[i];
            bool diag = dx != 0 && dz != 0;
            var n = Near(c, dx, dz);
            if (n == null) continue;
            if (TimeStopped && _held.Contains(n)) continue;
            Touch(n);
            if (n.Now == Surface.Ice) { n.IceLeft -= h * 3f * hot * hot; Wake(n); continue; }   // fire melts ice beside it, a hot one fast
            if (n.Now == Surface.Snow && c.Temp >= ElementTuning.HotFire) { n.Now = Surface.Mud; n.Regrow = ElementTuning.RegrowSeconds; Wake(n); MarkDirty(n); continue; }   // and a hot one melts snow
            if (!Stimuli.Flammable(n.Now) || n.Burning) continue;
            float share = diag ? ElementTuning.DiagonalShare : 1f;
            // fire refinement (12/04): flames lean into the slope above them, so fire runs uphill and creeps down
            float rise = n.Top - c.Top;
            if (rise > 0.2f) share *= ElementTuning.UphillShare; else if (rise < -0.2f) share *= ElementTuning.DownhillShare;
            if (c.PushT > 0f)
            {
                float along = new Vector2(dx, dz).Normalized().Dot(c.Push);
                share *= along > 0.3f ? 2.5f : along < -0.3f ? 0.3f : 1f;
            }
            if (n.Outdoors)
            {
                float ws = Wind.Length();
                if (ws > 0.01f)
                {
                    float along = new Vector2(dx, dz).Normalized().Dot(Wind / ws);
                    share *= Mathf.Max(0.15f, 1f + ws * (along > 0.3f ? 1.5f : along < -0.3f ? -0.8f : 0f));
                }
                share *= CatchScale * (Cold(n) ? 0.6f : 1f) * (Dewy(n) ? 1f - ElementTuning.DewSlow * Dew : 1f);
            }
            if (n.Wet > 0f) { n.Wet = Mathf.Max(0f, n.Wet - ElementTuning.DryPerSecNearFire * share * hot * hot * h); Wake(n); continue; }
            if (RainOn(n)) continue;
            n.Heat += ElementTuning.SpreadHeat * Stimuli.Catch(n.Now) * share * hot * h;   // a hotter fire takes slow fuel (planks, sludge) faster
            Wake(n);
            if (n.Heat >= 1f) Ignite(n, null, c);
        }
        if (c.Outdoors && !rain) Embers(c, h);
        if (c.Fuel <= 0f)
        {
            c.Burning = false; BurningCount--;
            c.Fuel = 0f; c.Heat = 0.4f;
            c.Now = Surface.Ash; c.Regrow = c.Base == Surface.Planks ? 0f : c.Base == Surface.Sludge ? ElementTuning.SludgeReturnSeconds : ElementTuning.RegrowSeconds;   // burnt planks stay ash until restored
            MarkDirty(c);
            Emit(ElementEventKind.BurnOut, c);
        }
    }

    float _igniteTemp;   // the temperature the next Ignite starts at (set by a heat stimulus)
    System.Random _emberRng = new(9173);   // reseeded on Clear, so a fire plays the same after a reset

    /// <summary>Fire refinement (12/04): in a real wind a burning cell now and then throws an ember downwind, 2 to 5 m
    /// (more and farther the harder it blows), lighting dry fuel where it lands. So a fire jumps a road, a stream or a
    /// firebreak downwind, but never upwind or in still air. Ember-lit cells keep their fire's origin, so an open-field fire
    /// still stops at FieldFireReach.</summary>
    void Embers(ElementCell c, float h)
    {
        float ws = Wind.Length();
        if (ws < ElementTuning.EmberWind) return;
        if (_emberRng.NextDouble() >= ElementTuning.EmberRate * (ws / ElementTuning.EmberWind) * h) return;
        var down = Wind / ws;
        float ang = ((float)_emberRng.NextDouble() - 0.5f) * 0.7f;   // +-20 degrees
        var dir = down.Rotated(ang);
        float reach = ElementTuning.EmberMin + (float)_emberRng.NextDouble() * (ElementTuning.EmberMax - ElementTuning.EmberMin) * Mathf.Min(1f, ws / 1.5f);
        reach *= Mathf.Clamp(c.Temp / 0.85f, 1f, 1.5f);   // a hotter fire throws its embers farther
        var n = Near(c, Mathf.RoundToInt(dir.X * reach), Mathf.RoundToInt(dir.Y * reach));
        if (n == null || n.Burning || !Stimuli.Flammable(n.Now) || n.IsWet || RainOn(n) || !n.Outdoors) return;
        if (Ignite(n, null, c)) { Embered++; Emit(ElementEventKind.Ember, n); }
    }

    /// <summary>Cells lit by a wind-blown ember (all time).</summary>
    public int Embered { get; private set; }

    /// <summary>King's Restoration for the ground: every cell back to what was painted.</summary>
    public void RestoreAll()
    {
        foreach (var c in _cells.Values)
        {
            c.Now = c.Base; c.Fuel = Stimuli.Fuel(c.Base); c.Heat = 0; c.Burning = false; c.Wet = c.Charge = c.Steam = c.IceLeft = c.Regrow = c.PushT = 0f;
        }
        foreach (var c in _cells.Values) c.SleptAt = -1;
        _sleepQ.Clear(); _rainSleep.Clear(); Sleeping = 0;
        _active.Clear(); _scratch.Clear(); _at = 0; BurningCount = 0; MarkAll();
    }
}
