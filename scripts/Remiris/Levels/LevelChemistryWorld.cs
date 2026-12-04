using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9 world chemistry in the open world (OPTION, 12/03), read from world_blockout.json's region data:
/// - every wood (the Groves and north woods above the lake, the Crowns, the Veil, the elder canopy) has a forest floor of
///   dry litter that burns (one fire still stops at ElementTuning.MaxBurning cells and FieldFireReach from its start);
/// - the snowy foothills of the ice range: snowfields at their feet, and cold country round them (ice lasts 1.6x, fuel
///   catches at 0.6x);
/// - the Azure coast: the sea off the beach is water (a spark carries along it), Saltmouth's quay is planks;
/// - towns: houses are timber and their roofs thatch (timber) resting on them, a trader's stall is cloth; all of it is
///   people's property, so the law hears of it (PropertyLaw); raider camps are not, and each holds two crates of stolen
///   storm crystals that blow;
/// - storms: lightning strikes near the player every StormEvery seconds, and favours tall timber and metal;
/// - fear: wildlife bolts from fire within FearReach and from strikes within StrikeFear (herds stampede, birds flush:
///   LevelChemistryWild); raiders and cultists back off a fire right beside them and duck a close strike. Thralls never flee.
/// Weather and time of day act on the ground through ElementWorld.Climate.</summary>
public partial class LevelChemistry
{
    public const string WorldPath = "res://data/levels/world_blockout.json";
    public static float DrawnMetalChance = 0.35f;
    public static float StormEvery = 25f, FearReach = 9f, StrikeFear = 40f, RaiderFireReach = 4f;
    public int Woods { get; private set; }
    public int Towns { get; private set; }
    public int CrystalCrates { get; private set; }
    public int Strikes { get; private set; }
    public int Scared { get; private set; }
    public readonly List<(Vector2 at, float r)> ColdZones = new();
    public readonly List<Breakable> Property = new();
    float _fearT, _stormT = 8f;
    readonly Random _rng = new(4242);

    JsonElement _region;
    bool _hasRegion;

    /// <summary>The ground first (forest floors, snowfields, sea, quay), so the kit's fields and lakes painted after
    /// them sit on top where they overlap (the last region painted wins).</summary>
    void OpenWorldGround(RegionKit k)
    {
        JsonElement region;
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(WorldPath));
            region = doc.RootElement.GetProperty("region").Clone();
        }
        catch (Exception e) { GD.PushWarning($"[LevelChemistry] world region: {e.Message}"); return; }
        _region = region; _hasRegion = true;

        Vector3 G(float x, float z) => Level.ToGlobal(new Vector3(x, 0f, z));
        Rect2 R(float x0, float z0, float x1, float z1)
        {
            var a = G(x0, z0); var b = G(x1, z1);
            return new Rect2(Mathf.Min(a.X, b.X), Mathf.Min(a.Z, b.Z), Mathf.Abs(b.X - a.X), Mathf.Abs(b.Z - a.Z));
        }
        float ground = G(0, 0).Y;

        // forest floors
        if (region.TryGetProperty("woods", out var woods))
            foreach (var w in woods.EnumerateArray())
            {
                var at = w.GetProperty("at"); float x = at[0].GetSingle(), z = at[1].GetSingle(), r = w.GetProperty("r").GetSingle() * 0.7071f;
                ElementWorld.Grid.PaintRegion(R(x - r, z - r, x + r, z + r), ground + 0.02f, Surface.Brush);
                Woods++; Painted++;
            }
        // the snowy foothills: snowfields round their feet and cold country
        if (region.TryGetProperty("hills", out var hills))
        {
            var snow = hills.EnumerateArray().Where(h => h.TryGetProperty("snow", out var sn) && sn.ValueKind == JsonValueKind.True).ToList();
            foreach (var h in snow)
            {
                var at = h.GetProperty("at"); float x = at[0].GetSingle(), z = at[1].GetSingle(), r = h.GetProperty("r").GetSingle();
                var c = G(x, z);
                ColdZones.Add((new Vector2(c.X, c.Z), r * 1.6f));
                ElementWorld.Grid.PaintRegion(R(x - r * 1.4f, z - r * 1.4f, x + r * 1.4f, z + r * 1.4f), ground + 0.02f, Surface.Snow);
                Painted++;
            }
            if (ColdZones.Count > 0)
            {
                var zones = ColdZones.ToArray();
                ElementWorld.Grid.ColdAt = (x, z) => zones.Any(q => (q.at - new Vector2(x, z)).LengthSquared() <= q.r * q.r);
            }
        }
        // the Azure coast: the sea from the shore out, and Saltmouth's quay
        float coast = region.TryGetProperty("coastZ", out var cz) ? cz.GetSingle() : 2100f;
        ElementWorld.Grid.PaintRegion(R(-1500f, coast + 40f, 1700f, coast + 400f), ground - 0.2f, Surface.Water);
        ElementWorld.Grid.PaintRegion(R(110f, coast + 10f, 190f, coast + 40f), ground + 0.3f, Surface.Planks);
        // the sea's own rules (ElementSea): deep past 120 m out, the strand floods at high water, spray over the shore
        ElementSea.AddCoast(new ElementSea.Coast(R(-1500f, coast + 40f, 1700f, coast + 400f), R(-1500f, coast + 120f, 1700f, coast + 400f),
            R(-1500f, coast + 15f, 110f, coast + 40f), R(-1500f, coast, 1700f, coast + 40f), ground - 0.2f));
        Painted += 2;
    }

    void OpenWorld(RegionKit k)
    {
        if (!_hasRegion) return;
        // towns: timber houses with thatch on them, a cloth stall; the people's property
        foreach (var st in k.Settlements.Where(s => s.State != "burned"))
        {
            for (int i = 0; i < st.Houses.Count; i++)
            {
                var house = Add(st.Houses[i], StructMat.Timber, owned: true, hp: 160f);
                Property.Add(house);
                if (k.FindChild($"Roof_{st.Id}_{i}", true, false) is Node3D roof)
                {
                    var rb = Add(roof, StructMat.Timber, owned: true, hp: 40f);
                    rb.SupportedBy.Add(house);
                    Property.Add(rb);
                }
            }
            if (k.FindChild($"TraderStall_{st.Id}", true, false) is Node3D stall) Property.Add(Add(stall, StructMat.Cloth));
            Towns++;
        }
        // raider camps: stolen storm crystals by the tents
        foreach (var c in k.Camps.Where(c => !c.Wiped))
            for (int i = 0; i < 2; i++)
            {
                var crate = new CsgBox3D { Name = $"CrystalCrate_{c.Party}_{i}", Size = new Vector3(1f, 1f, 1f), UseCollision = true, Material = BlockMat(StructMat.Crystal) };
                k.AddChild(crate);
                crate.GlobalPosition = c.At + Level.GlobalBasis * new Vector3(12f + i * 1.3f, 0.5f, -14f);
                Remiris.Art.ProxyCity.Fit(crate, crate.Size, "OW_crate_storm_crystal", new Vector3(1.22f, 0.9f, 0.92f), crate);   // v9 art swap (DRAFT)
                crate.AddChild(new Breakable { Name = "Breakable", Mat = StructMat.Crystal, Owned = false });
                CrystalCrates++; Structures++;
            }
    }

    void WorldTick(RegionKit k, float d)
    {
        WildTick(k, d);
        VergeTick(k, d);
        if ((_fearT += d) >= 0.5f) { _fearT = 0f; FireFear(k); }
        if (Remiris.Field.WeatherHooks.Thunderstorm && Weather.Active && (_stormT -= d) <= 0f)
        {
            _stormT = StormEvery * (0.6f + 0.8f * (float)_rng.NextDouble());
            // any seat: in co-op the storm follows both players
            var seats = Remiris.Coop.CoopWorld.Seats(GetTree(), Level.Player).Where(IsInstanceValid).ToList();
            if (seats.Count > 0) StrikeNear(k, seats[_rng.Next(seats.Count)].GlobalPosition);
        }
    }

    /// <summary>One lightning strike somewhere within 50 m of a point: half the time it finds the tallest timber or metal
    /// within 45 m of where it fell (a lightning rod). Returns where it struck.</summary>
    public Vector3 StrikeNear(RegionKit k, Vector3 near)
    {
        float a = (float)_rng.NextDouble() * Mathf.Tau, r = 10f + 40f * (float)_rng.NextDouble();
        var at = near + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
        at.Y = Level.ToGlobal(Vector3.Zero).Y + 0.05f;
        // drawn metal draws lightning: a player in the open with the blade out is struck now and then (sheathe it)
        var p = Level.Player;
        if (p != null && IsInstanceValid(p) && !Remiris.Player.StanceMode.Sheathed && p.GlobalPosition.DistanceTo(near) < 50f && _rng.NextDouble() < DrawnMetalChance)
        {
            at = p.GlobalPosition + Vector3.Up * 1.6f;
            Strike(k, at);
            return at;
        }
        if (_rng.NextDouble() < 0.5)
        {
            var rod = Breakable.All.Where(b => !b.Broken && b.IsInsideTree() && b.Mat is StructMat.Timber or StructMat.Metal && b.DistanceTo(at) < 45f)
                .OrderByDescending(b => b.Bounds().Size.Y).FirstOrDefault();
            if (rod != null) at = rod.Center + Vector3.Up * rod.Bounds().Size.Y * 0.5f;
        }
        Strike(k, at);
        return at;
    }

    public void Strike(RegionKit k, Vector3 at)
    {
        Strikes++;
        Remiris.Field.WeatherHooks.RequestSkyStrike(at, 1f);
        ScareFrom(k, at, StrikeFear, 8f, 15f, 1.5f, strike: true);
        StormFlush(k, at);
    }

    void FireFear(RegionKit k)
    {
        if (ElementWorld.Grid.BurningCount <= 0) return;
        foreach (var w in k.Wilds.ToList())
        {
            if (w.Body == null || !IsInstanceValid(w.Body)) continue;
            // away from the middle of the fire in reach (not just one cell of it)
            Vector3 sum = Vector3.Zero; int n = 0; Node by = null;
            foreach (var c in ElementWorld.Grid.In(w.Body.GlobalPosition, FearReach)) if (c.Burning) { sum += c.Center; n++; if (by == null && c.By != null && IsInstanceValid(c.By)) by = c.By; }
            if (n > 0 && !(n == 1 && (sum with { Y = 0 }).DistanceTo(w.Body.GlobalPosition with { Y = 0 }) < 1f)) Bolt(k, w, sum / n, 8f, cause: by, fire: true);
            else if (Host(w)?.Has(StatusIds.Burn) == true) Bolt(k, w, w.Body.GlobalPosition - Heading(w) * 2f, 4f, burning: true);
        }
        foreach (var n in GetTree().GetNodesInGroup("enemy"))
        {
            if (n is not EnemyAI e || !IsInstanceValid(e) || e.SpookedNow || k.Wilds.Any(w => w.Foe == e)) continue;
            var fire = ElementWorld.Grid.In(e.GlobalPosition, RaiderFireReach).FirstOrDefault(c => c.Burning);
            if (fire != null) { e.Spook(fire.Center, 2f); if (e.SpookedNow) Scared++; }
        }
    }

    void ScareFrom(RegionKit k, Vector3 at, float wildReach, float wildSeconds, float foeReach, float foeSeconds, bool strike = false)
    {
        foreach (var w in k.Wilds.ToList())
            if (w.Body != null && IsInstanceValid(w.Body) && w.Body.GlobalPosition.DistanceTo(at) <= wildReach) Bolt(k, w, at, wildSeconds, strike: strike);
        foreach (var n in GetTree().GetNodesInGroup("enemy"))
            if (n is EnemyAI e && IsInstanceValid(e) && !k.Wilds.Any(w => w.Foe == e) && e.GlobalPosition.DistanceTo(at) <= foeReach)
            { e.Spook(at, foeSeconds); if (e.SpookedNow) Scared++; }
    }

}
