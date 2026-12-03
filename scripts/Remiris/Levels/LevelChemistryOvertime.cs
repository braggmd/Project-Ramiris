using System.Linq;
using Godot;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9 world chemistry (OPTION, 12/03): Overtime's road (overtime_blockout, OvertimeKit). The wagon road is a
/// rutted mud track (3 m) with grass verges (3 m each side, open sky), and each Cult wagon is timber carrying lamp oil.
/// Besides the kit's own rules (any power cast at a wagon, or ramming it, puts it in the ditch):
/// - Hoarfrost on the track skins the mud with ice: a wagon that reaches it slews into the ditch;
/// - Pyre in the verge grass runs along the road: horses will not pass a fire within 2 m of the track (3.5 m of the wagon) and the wagon
///   goes over; a burning wagon goes over too;
/// - Aqua on the track soaks the mud: wagons bog to half speed while they cross wet mud.
/// Pyre on the bare mud fizzles. Seat-aware for free: it reads the ground, not who made it.</summary>
public partial class LevelChemistry
{
    public int OvertimePainted { get; private set; }
    public float OvertimeBog { get; private set; }
    /// <summary>Horses balk at fire this close to the wagon (the track is 3 m: the near verge, 2 m in). PROTOTYPE</summary>
    public const float VergeFireReach = 3.5f;

    void Overtime(OvertimeKit k)
    {
        if (k.Road.Count < 2) return;
        for (int i = 1; i < k.Road.Count; i++)
        {
            var a = k.Road[i - 1]; var b = k.Road[i];
            var side = (b - a).Normalized().Cross(Vector3.Up);
            int steps = Mathf.Max(1, Mathf.CeilToInt(a.DistanceTo(b) / 1f));
            for (int s = 0; s <= steps; s++)
            {
                var p = a.Lerp(b, s / (float)steps) + Vector3.Up * 0.02f;
                ElementWorld.Paint(p + side * 3f, new Vector2(3f, 3f), Surface.Grass, outdoors: true);
                ElementWorld.Paint(p - side * 3f, new Vector2(3f, 3f), Surface.Grass, outdoors: true);
                ElementWorld.Paint(p, new Vector2(3f, 3f), Surface.Mud, outdoors: true);
            }
            OvertimePainted++;
        }
        foreach (var w in k.Wagons)
            if (w.Body != null) Add(w.Body, StructMat.Timber, owned: false);
    }

    void OvertimeTick(OvertimeKit k, float d)
    {
        if (!k.Racing) return;
        for (int i = 0; i < k.Wagons.Count; i++)
        {
            var w = k.Wagons[i];
            if (w.Stopped || w.Through || w.Body == null || !IsInstanceValid(w.Body)) continue;
            var feet = w.Body.GlobalPosition + Vector3.Down * 1.1f;
            var under = ElementWorld.CellAt(feet) ?? ElementWorld.CellAt(feet + Vector3.Down * 0.3f);
            bool burning = ElementWorld.FindBreakable(w.Body) is { Burning: true };
            bool fire = ElementWorld.Grid.In(feet, VergeFireReach).Any(c => c.Burning);
            if (under is { Now: Surface.Ice } || fire || burning) { k.StopWagon(i); continue; }
            if (under is { Now: Surface.Mud } && under.IsWet) { w.S -= LevelTuning.WagonSpeed * 0.5f * d; OvertimeBog += d; }
        }
    }
}
