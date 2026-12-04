using System.Linq;
using Godot;
using Remiris.Shared;

namespace Remiris.Feedback;

/// <summary>[DRAFT - Claude, combat 12/04] Hit feedback for the elements thread's co-op combos (ElementCombos, coop-sea
/// patch 0001): when two friendly casters' powers meet on one spot, the combo lands like a finisher. Glue at boot:
/// ElementCombos.Combo += (r, at, a, b) => ComboFeedback.Fire(r.Name, r.Setup, r.Finish, at, a, b);
///   - a short hit-stop (ComboStop) and a "combo" rumble on both casters' pads, camera trauma for every seat near it;
///   - an impact in each power's colour, and the name popped as "SYNC: name" over the spot;
///   - foes caught in it (ComboReach) flinch: a posture blow (ComboPosture) from the finisher's caster, so a combo
///     feeds the break bar like a sync string does. The reaction's own damage stays the world's.
/// The Combo signal (wheel) reads this too: a combo that lands on a spot a Combo call marked counts as Answered.</summary>
public static class ComboFeedback
{
    public static int Fired { get; private set; }
    public static int FoesRocked { get; private set; }
    public static int Answered { get; private set; }
    public static string LastName { get; private set; } = "";
    /// <summary>The spot the last Combo call marked (the wheel sets it), and when.</summary>
    public static Vector3? CalledSpot;
    public static double CalledAt;

    public static void Fire(string name, Polarity setup, Polarity finish, Vector3 at, Node setter, Node finisher)
    {
        var tree = (finisher ?? setter)?.GetTree() ?? Engine.GetMainLoop() as SceneTree;
        if (tree == null) return;
        Fired++; LastName = name;
        var world = tree.CurrentScene ?? tree.Root;
        WorldFreeze.Trigger(tree, Constants.ComboStop);
        HitFx.PolarityImpact(world, at, Vector3.Up, setup, false, 1f);
        HitFx.PolarityImpact(world, at + Vector3.Up * 0.4f, Vector3.Up, finish, false, 1f);
        bool answered = CalledSpot is Vector3 c && c.DistanceTo(at) <= Constants.ComboReach && Time.GetTicksMsec() / 1000.0 - CalledAt <= 10.0;
        if (answered) { Answered++; CalledSpot = null; }
        DamageNumber.SpawnText(world, at + Vector3.Up * 2.2f, (answered ? "ANSWERED. SYNC: " : "SYNC: ") + name, PolarityVisuals.Color(finish));
        foreach (var p in Remiris.Coop.CoopWorld.Seats(tree))
        {
            if (p == null || !GodotObject.IsInstanceValid(p)) continue;
            if (p == setter || p == finisher) CombatJuice.Rumble(p, "combo");
            if (p.GlobalPosition.DistanceTo(at) <= 20f) p.Cam?.AddTrauma(Constants.ComboTrauma);
        }
        var by = finisher as Node3D ?? setter as Node3D;
        foreach (var e in tree.GetNodesInGroup("enemy").OfType<Remiris.AI.EnemyAI>().ToList())
        {
            if (!GodotObject.IsInstanceValid(e) || e.Health == null || e.Health.IsDead) continue;
            if ((e.GlobalPosition with { Y = at.Y }).DistanceTo(at) > Constants.ComboReach) continue;
            e.AddPosture(Constants.ComboPosture, by);
            FoesRocked++;
        }
        Remiris.Audio.AudioHooks.Play("combo_land", at);
    }
}
