using System.Linq;
using Godot;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9 world chemistry (12/03): puts the element sandbox into the real block-outs, read from what the
/// level already builds (no level file changes):
/// - the open world (world_blockout): its grass fields burn (made cell by cell only where something touches them, and a
///   single fire stops growing past ElementTuning.MaxBurning cells), its lakes and ponds freeze, soak and carry shock,
///   and each raider camp's tents (cloth) and stockade (timber) burn and break;
/// - the Festival course: stall canvas, counters, the cart and barrel burn and break; the yard fountain holds water;
/// - the Pyre labyrinth: dry brush round every root and smoke bale, so a cast lights the brush and the fire walks to the
///   fuel by itself (the kit's roots and bales already burn from the heat status the burning ground gives them).
/// Puzzle pieces stay the kits' own; this only adds ground and structures around them. Attached by Blockout._Ready.</summary>
public partial class LevelChemistry : Node
{
    public Blockout Level;
    public int Painted { get; private set; }
    public int Structures { get; private set; }
    int _frames;

    public static LevelChemistry Attach(Blockout b)
    {
        var lc = new LevelChemistry { Name = "LevelChemistry", Level = b };
        b.AddChild(lc);
        return lc;
    }

    // wait two physics frames so the block-out's CSG collision exists for the floor rays
    public override void _PhysicsProcess(double delta)
    {
        if (_frames < 2) { if (++_frames == 2) Apply(); return; }
        TickPieces((float)delta);
        if (Level?.Kit is AquaKit ak) Tide(ak, (float)delta);
        if (Level?.Kit is RegionKit rk) WorldTick(rk, (float)delta);
        if (Level?.Kit is MoonKit mk) MoonTick(mk, (float)delta);
        if (Level?.Kit is OvertimeKit ok) OvertimeTick(ok, (float)delta);
        LabyrinthTick((float)delta);   // the labyrinths against the world rules (OPTION 12/04)
        // the Pyre kit's burning roots and bales light the brush round them (the brush already lights them through heat)
        if (Level?.Kit is PyreKit pk && (_tick += (float)delta) >= 0.5f)
        {
            _tick = 0f;
            foreach (var f in pk.Fuels)
            {
                if (f.Burnt || f.Node == null || !IsInstanceValid(f.Node)) continue;
                if (f.Left > 0f) ElementWorld.ApplyStimulusAt(f.Node.GlobalPosition, Stimulus.Heat, 1f, 1.2f, Level);
                // burning brush at a root's foot heats the root (its status host sits up in the root's shape, off the ground)
                else if (f.Host != null && !f.Cut && ElementWorld.Grid.In(f.Node.GlobalPosition, 1f).Any(c => c.Burning)) f.Host.Apply(StatusIds.HeatWrite, 1);
            }
        }
    }
    float _tick;

    public void Apply()
    {
        if (Level == null || !IsInstanceValid(Level)) return;
        if (Level.Kit is RegionKit world) World(world);
        if (Level.Kit is PyreKit pyre) Pyre(pyre);
        if (Level.Kit is MoonKit moon) Moon(moon);
        if (Level.Kit is OvertimeKit ot) Overtime(ot);
        if (Level.Course != null) Festival(Level.Course);
        Pieces();
        // v9 draw-call pass 3: every block-out (labyrinths, Keeper and boss arenas, the moon, Overtime) batches its static
        // scenery too, not only the open world (the Pyre labyrinth drew 2,700 calls a view unbatched)
        if (Level.Kit is not RegionKit) Remiris.World.WorldBatcher.Attach(Level);
        // build the world's effects now, behind the load, not on the first fire
        Remiris.Vfx.VfxDirector.Instance?.Prewarm();
        // put back what happened here before (saved in ws.chem.<place>)
        var d = Level.Data;
        ElementLedger.Enter(d.Scene.Length > 0 ? d.Scene : d.Labyrinth.Length > 0 ? d.Labyrinth : d.Name, Level);
    }

    /// <summary>The Festival escape course: stall canvas burns, wooden counters, stall backs, the cart and barrel are
    /// timber, and the yard fountain holds water. Nobody casts during the escape (the child has no power yet), so this
    /// is ground truth for later city scenes and for stray fire; course pieces only break if the world sets them alight.</summary>
    void Festival(FestivalCourse k)
    {
        var geo = k.GetNodeOrNull<Node3D>("Ground");
        if (geo == null) return;
        for (int i = 0; i < 6; i++)
        {
            var roof = geo.GetNodeOrNull<Node3D>($"StallRoof{i}");
            var counter = geo.GetNodeOrNull<Node3D>($"StallCounter{i}");
            var rb = roof != null ? Add(roof, StructMat.Cloth) : null;
            var cb = counter != null ? Add(counter, StructMat.Timber) : null;
            if (rb != null && cb != null) rb.SupportedBy.Add(cb);
        }
        foreach (var n in geo.GetChildren().OfType<Node3D>())
        {
            string name = n.Name.ToString();
            if (name.StartsWith("YardStall_")) Add(n, name.EndsWith("2") ? StructMat.Cloth : StructMat.Timber);
            else if (name is "StallBacks" or "CartDeck" or "Barrel" or "PebbleBowl") Add(n, StructMat.Timber);
        }
        if (geo.GetNodeOrNull<CsgCylinder3D>("Fountain") is { } f)
        {
            var c = f.GlobalPosition; float half = f.Radius * 0.7071f;
            ElementWorld.Grid.PaintRegion(new Rect2(c.X - half, c.Z - half, half * 2f, half * 2f), c.Y + f.Height * 0.5f - 0.1f, Surface.Water);
            Painted++;
        }
    }

    void World(RegionKit k)
    {
        OpenWorldGround(k);
        // v9 weather (12/04): the open world is on the map, so weather follows the climate zones; the clock and
        // the weather run here (Weather.WorldOn; the test runners turn it off so older checks keep clear skies)
        Remiris.World.Climate.MapNode = Level;
        // 12/16 world home: round the campaign's plaza the campaign owns the sky, the clock and the sound (it ticks its own)
        if (!k.Heart && Remiris.World.Weather.WorldOn && !Remiris.World.Weather.Active && Level.Player != null)
        {
            Remiris.World.Weather.Active = true;
            Remiris.World.Weather.Lead = Level.Player;
            Remiris.World.SkyDriver.Attach(Level, Level.Player, drive: true).OwnsWeather = true;
        }
        if (!k.Heart) Remiris.Audio.SoundManager.AttachWorld(Level, Level.Player);   // v9 audio runtime: region beds, weather beds, layered score
        // grass fields: the kit draws them as "Grass_<id>" flat blocks; the beach is sand
        foreach (var g in k.FindChildren("Grass_*", "", true, false).OfType<Node3D>())
        {
            if (g.Name.ToString().Contains("beach")) continue;
            if (RectOf(g) is not { } r) continue;
            ElementWorld.Grid.PaintRegion(r.rect, r.top, g.Name.ToString().Contains("reach") ? Surface.Brush : Surface.Grass);
            Painted++;
        }
        // standing water drawn as planes and discs ("Water_<id>"); rivers and the sea are left out for now
        foreach (var w in k.FindChildren("Water_*", "", true, false).OfType<MeshInstance3D>())
        {
            if (RectOf(w) is not { } r) continue;
            var rect = r.rect;
            if (w.Mesh is CylinderMesh)   // a disc: the square inside it
            {
                var c = rect.GetCenter(); var half = rect.Size * 0.5f * 0.7071f;
                rect = new Rect2(c - half, half * 2f);
            }
            ElementWorld.Grid.PaintRegion(rect, r.top, Surface.Water);
            Painted++;
        }
        // raider camps are nobody's property: burning them is no crime
        foreach (var t in k.FindChildren("Tent_*", "", true, false).OfType<Node3D>()) { Add(t, StructMat.Cloth, owned: false); }
        foreach (var s in k.FindChildren("Stockade_*", "", true, false).OfType<Node3D>()) { Add(s, StructMat.Timber, owned: false); }
        OpenWorld(k);
        Verge(k);   // the raid fires, ember beds and the Rabbit Folk valley (OPTION 12/04)
        Lucendra(k);
        Remiris.World.WorldBatcher.Attach(Level);   // v9 draw-call pass: merge the static scenery per chunk, HLOD per district (--no-batch turns it off)
    }

    void Pyre(PyreKit k)
    {
        var space = Level.GetWorld3D().DirectSpaceState;
        foreach (var f in k.Fuels)
        {
            if (f.Node == null || !IsInstanceValid(f.Node)) continue;
            var at = f.Node.GlobalPosition;
            using var q = PhysicsRayQueryParameters3D.Create(at + Vector3.Up * 0.05f, at + Vector3.Down * 12f);
            var hit = space.IntersectRay(q);
            float floor = hit.Count > 0 ? ((Vector3)hit["position"]).Y : at.Y;
            ElementWorld.Paint(new Vector3(at.X, floor + 0.02f, at.Z), new Vector2(4f, 4f), Surface.Brush, outdoors: false);
            Painted++;
        }
    }

    Breakable Add(Node3D n, StructMat m, bool owned = true, float hp = 0f)
    {
        if (ElementWorld.FindBreakable(n) is { } had) return had;
        var b = new Breakable { Name = "Breakable", Mat = m, Owned = owned, MaxHp = hp };
        n.AddChild(b);
        Structures++;
        return b;
    }

    /// <summary>World-space flat rectangle and top height of a flat block or plane.</summary>
    static (Rect2 rect, float top)? RectOf(Node3D n)
    {
        if (n is not VisualInstance3D v) return null;
        var b = n.GlobalTransform * v.GetAabb();
        if (b.Size.X * b.Size.Z < 1f) return null;
        return (new Rect2(b.Position.X, b.Position.Z, b.Size.X, b.Size.Z), b.End.Y);
    }
}
