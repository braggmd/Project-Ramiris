using Godot;
using Remiris.Core;
using Remiris.Systems;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] quests thread 12/04: the Proving stone in a cleared labyrinth's Keeper hall. Use it to fight
/// the Proving (<see cref="LabyrinthPlan"/>): three waves that teach the power in a fight. Dark and silent until the
/// labyrinth is cleared; the first win pays, later runs are practice. One run at a time.</summary>
public partial class ProvingKit : SiteKit
{
    public string Lab => Level.Data.Labyrinth;
    public Vector3 StoneAt { get; private set; }
    public Node Running { get; private set; }
    public int Starts { get; private set; }
    CsgBox3D _stone;
    bool _told;

    public static ProvingKit AttachTo(Blockout b) =>
        b.Data.Keeper != null && b.Data.Labyrinth != "" && LabyrinthPlan.Of(b.Data.Labyrinth) != null ? Attach<ProvingKit>(b) : null;

    protected override void Build()
    {
        var k = Level.Data.Keeper;
        var centre = Level.Arena != null ? Level.Arena.Centre : Level.World(k, Vector3.Zero);
        StoneAt = centre + Level.GlobalBasis.X * Mathf.Max(3f, k.Radius - 2.5f);
        _stone = Block("ProvingStone", StoneAt, new Vector3(0.8f, 1.1f, 0.8f), LabyrinthPlan.ProvingOpen(Lab) ? Lit : Dead);
    }

    public bool Busy => Running != null && IsInstanceValid(Running) && !(Running is BountyStage s && s.Ended);

    protected override void Tick(float d)
    {
        bool open = LabyrinthPlan.ProvingOpen(Lab);
        if (_stone != null) _stone.Material = open ? Lit : Dead;
        if (!open || Busy || !Near(StoneAt, 2.2f)) { if (!Near(StoneAt, 2.2f)) _told = false; return; }
        if (!_told) { _told = true; Say(StoryFlags.Has($"labyrinth.{Lab}.proving") ? "The Proving stone. Use it to fight it again, for practice." : "The Proving stone. Use it to prove the power in a fight."); }
        if (UsePressed) Begin();
    }

    /// <summary>Start the Proving now (tests call it).</summary>
    public bool Begin()
    {
        if (Busy || !LabyrinthPlan.ProvingOpen(Lab)) return false;
        Running = LabyrinthPlan.StartProving(Level, Lab, Level.Arena != null ? Level.Arena.Centre : StoneAt, P);
        if (Running == null) return false;
        Starts++;
        return true;
    }
}
