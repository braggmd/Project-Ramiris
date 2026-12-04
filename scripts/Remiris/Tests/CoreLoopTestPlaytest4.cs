using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Playtest round 4 combat fixes (12/04). Tag: pt4.</summary>
public partial class CoreLoopTest
{
    async Task Playtest4Tests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 8);
        var fwd = (-P.GlobalBasis.Z with { Y = 0f }).Normalized();
        var foe = EnemyAI.Spawn(_main, "thrall", P.GlobalPosition + fwd * 5f, Mathf.Pi);
        foe.Health.MaxHealth = 2000f; foe.Health.Heal(2000f);
        await Frames(3); foe.Freeze_(true);

        // burn ticks: one number a second, not one a tick
        int spawned0 = Remiris.Feedback.DamageNumber.Spawned, dot0 = foe.DotNumbers;
        foe.Host.SetTimed(StatusIds.Burn, 1, 2.6f);
        float hp0 = foe.Health.Current;
        await Frames(150);
        int numbers = Remiris.Feedback.DamageNumber.Spawned - spawned0, dots = foe.DotNumbers - dot0;
        bool burned = foe.Health.Current < hp0 - 1f;
        Check(burned && dots >= 1 && numbers <= dots + 1, "pt4 Burn ticks on a foe add up into one damage number a second (no swarm of small numbers)",
            $"burned={hp0 - foe.Health.Current:0.0} numbers={numbers} dotNumbers={dots}", "pt4");
        foe.Host.Remove(StatusIds.Burn);

        // status words one per line; a bark sits above them
        foe.Host.SetTimed(StatusIds.Charged, 1, 5f); foe.Host.SetTimed(StatusIds.Wet, 1, 5f);
        await Frames(2);
        int lines = foe.Host.LabelLines;
        Remiris.Story.CombatBarks.Bubble_(foe, "My arm. I can't lift my arm.");
        float barkY = foe.GetNodeOrNull<Label3D>("Bark")?.Position.Y ?? 0f;
        Check(lines == 2 && barkY > foe.Host.LabelTop, "pt4 Status words stack one per line, and a foe's bark sits above them",
            $"lines={lines} top={foe.Host.LabelTop:0.00} bark={barkY:0.00}", "pt4");

        // a floating word over a warded foe dims its ward label for a moment
        var w = EnemyWard.Attach(foe, Polarity.Aqua, 2);
        await Frames(2);
        Remiris.Feedback.DamageNumber.SpawnText(_main, foe.GlobalPosition + Vector3.Up * 2.5f, "SYNC splash", Colors.White);
        await Frames(10);
        bool ducked = w.Ducked && (foe.GetNodeOrNull<Label3D>("WardLabel")?.Modulate.A ?? 1f) < 0.6f;
        await Frames(120);
        bool back = !w.Ducked && (foe.GetNodeOrNull<Label3D>("WardLabel")?.Modulate.A ?? 0f) > 0.9f;
        Check(ducked && back, "pt4 A word floating over a warded foe dims the ward label, which comes back after", $"ducked={ducked} back={back}", "pt4");
        foe.QueueFree();
        await Frames(2);
    }
}
