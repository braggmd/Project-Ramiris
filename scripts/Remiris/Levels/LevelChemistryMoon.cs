using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9 world chemistry (OPTION, 12/03): the false moon's opening halls (moon_prison_blockout, story scripts
/// vault Claude/scripts/moon_halls/, art kit False_moon_halls_kit_v1), read from what the level already builds:
/// - the cold door hall: pale Inheritance stone underfoot (nothing burns, freezes or soaks there; other powers' casts
///   "light briefly and die");
/// - the Cult's scaffold: every catwalk is black iron, and the frame is one piece of metal bolted through the stone, so a
///   shock on any walk charges every walk and shocks whoever stands on them, the player too (mh_h2_iron). The floor is
///   stone and stays dry. The two sludge pools are real sludge: Aqua washes them clean for good (the kit's cleanse and
///   the ground's agree both ways), fire burns them off for a while (the slow lifts while it burns and lies in ash, then
///   the black comes back), and thralls wading them come out oiled, so a lit pool takes them with it;
/// - the long ramp: the last thin seep along the right wall from z 40 to 60, which Aqua washes for good.
/// The crack in hall 2 stays the kit's: it cannot be cleansed, only pushed back.</summary>
public partial class LevelChemistry
{
    public sealed class Walk { public string Id; public readonly List<Vector3> Points = new(); public bool Charged; }
    public readonly List<Walk> Catwalks = new();
    public int MoonPainted { get; private set; }
    public BossArenaChemistry DoorArena { get; private set; }
    float _moonT;

    void Moon(MoonKit k)
    {
        var d = Level.Data;
        if (d.RoomById("moon_hall1") is { } h1)
        {
            var c = Level.World(h1, new Vector3(0, 0.02f, h1.L * 0.5f));
            ElementWorld.Paint(c, new Vector2(h1.W - 0.5f, h1.L - 0.5f), Surface.Ancient, outdoors: false);
            MoonPainted++;
        }
        foreach (var r in d.AllRooms)
            foreach (var o in r.Objects.Where(o => o.Kind == "catwalk" && o.To != null))
            {
                var w = new Walk { Id = o.Id };
                var a = Level.World(r, o.Pos); var b = Level.World(r, o.To.Value);
                float width = o.Num("width", 2f), len = a.DistanceTo(b);
                int steps = Mathf.Max(1, Mathf.CeilToInt(len / 0.5f));
                for (int i = 0; i <= steps; i++)
                {
                    var p = a.Lerp(b, i / (float)steps);
                    ElementWorld.Paint(p, new Vector2(width, width), Surface.Metal, outdoors: false);
                    w.Points.Add(p);
                }
                Catwalks.Add(w);
                MoonPainted++;
            }
        // the door landing: Cassius's arena chemistry (runnels, pillars, the priests' crafts) on the room as built
        if (d.RoomById("moon_door_landing") is { } dl) { DoorArena = BossArenaChemistry.DoorLanding(Level, dl); MoonPainted++; }
        if (d.RoomById("moon_hall2") is { } h2)
        {
            // the scaffold floor: plain stone between the pools (stops stray sparks reading as "nothing here")
            var c = Level.World(h2, new Vector3(0, 0.01f, h2.L * 0.5f));
            ElementWorld.Paint(c, new Vector2(h2.W - 0.5f, h2.L - 0.5f), Surface.Stone, outdoors: false);
        }
        foreach (var p in k.Pools.Where(p => !p.Crack))
        {
            float side = p.Node.Radius * 1.414f;
            ElementWorld.Paint(p.At with { Y = p.At.Y + 0.02f }, new Vector2(side, side), Surface.Sludge, outdoors: false);
            MoonPainted++;
        }
        k.PoolCleansed += p =>
        {
            // the kit washed it (an Aqua cast on the pool): the ground runs clear too
            for (int i = 0; i < 3; i++) ElementWorld.ApplyStimulusAt(p.At + Vector3.Up * 0.05f, Stimulus.Wet, 1f, p.Node.Radius);
        };
        if (d.RoomById("moon_hall3") is { } h3 && h3.Objects.FirstOrDefault(o => o.Kind == "ramp" && o.To != null) is { } ramp
            && h3.Objects.FirstOrDefault(o => o.Id == "h3_seep") is { } seep)
        {
            var a = ramp.Pos; var b = ramp.To.Value;
            float z0 = seep.Pos.Z, z1 = seep.To?.Z ?? z0 + 20f;
            for (float z = z0; z <= z1; z += 1f)
            {
                float y = Mathf.Lerp(a.Y, b.Y, (z - a.Z) / (b.Z - a.Z));
                ElementWorld.Paint(Level.World(h3, new Vector3(seep.Pos.X, y + 0.02f, z)), new Vector2(1.5f, 1f), Surface.Sludge, outdoors: false);
            }
            MoonPainted++;
        }
    }

    /// <summary>The iron frame and the pools, every 0.1 s (tests call it with their own step).</summary>
    public void MoonTick(MoonKit k, float d)
    {
        if ((_moonT += d) < 0.1f) return;
        _moonT = 0f;
        // one frame: a walk that just took a charge passes it to every walk that has none
        foreach (var w in Catwalks)
        {
            bool now = w.Points.Any(p => ElementWorld.Grid.At(p) is { Charge: > 0f, Now: Surface.Metal });
            bool fresh = now && !w.Charged;
            w.Charged = now;
            if (!fresh) continue;
            foreach (var o in Catwalks.Where(o => o != w && !o.Charged))
            {
                ElementWorld.ApplyStimulusAt(o.Points[o.Points.Count / 2], Stimulus.Shock, 1f, 0.8f, Level);
                o.Charged = true;
            }
        }
        foreach (var p in k.Pools.Where(p => !p.Crack && !p.Cleansed))
        {
            var cells = ElementWorld.Grid.In(p.At + Vector3.Up * 0.05f, 1.2f);
            if (cells.Count == 0) continue;
            if (cells.Any(c => c.Cleaned)) { k.Cleanse(p); continue; }
            // burning, or burnt to ash and not yet seeped back: the black is gone for now
            if (cells.Any(c => c.Burning || c.Base == Surface.Sludge && c.Now == Surface.Ash))
            {
                p.BurntOff = 0.5f;
                p.Node.Visible = false;
            }
        }
    }
}
