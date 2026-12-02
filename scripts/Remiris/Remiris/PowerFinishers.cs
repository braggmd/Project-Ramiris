using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Characters;
using Remiris.Feedback;
using Remiris.Player;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Field;

/// <summary>v9: finishers and ultimates (Oriid's card 12/02/2026: "Finishers and one ultimate each").
/// A sync strike opens a short window on the struck foe. Casting that same power inside the window is the
/// finisher: the cast is free and the foe takes a burst that leaves the power's mark on everything close.
/// While Embodied in that power the finisher becomes the power's ultimate, once per Embodiment: a far wider,
/// harder burst. Every name and number here is [DRAFT - Claude]; ultimate names follow data/powers drafts.</summary>
public static class PowerFinishers
{
    public sealed record Move(string Name, string Mark, string Does);
    public static readonly IReadOnlyDictionary<Polarity, Move> Finishers = new Dictionary<Polarity, Move>
    {
        [Polarity.Thermal] = new("Cinderburst", StatusIds.Burn, "the flare bursts and sets everything close alight"),
        [Polarity.Kinetic] = new("Shatterpoint", StatusIds.Chilled, "the crack runs outward and chills everything close"),
        [Polarity.Electrostatic] = new("Arc Lash", StatusIds.Charged, "the charge whips out to everything close"),
        [Polarity.Aqua] = new("Undertow", StatusIds.Wet, "a wave breaks over the foe and soaks everything close"),
        [Polarity.Resonant] = new("Deep Toll", StatusIds.Detuned, "one low note rattles everything close"),
        [Polarity.Gravitational] = new("Collapse", StatusIds.Stunned, "the grip folds inward and drops everything close"),
        [Polarity.Luminous] = new("Daybreak", StatusIds.Dazzled, "a burst of light dazzles everything close"),
    };
    public static readonly IReadOnlyDictionary<Polarity, Move> Ultimates = new Dictionary<Polarity, Move>
    {
        [Polarity.Thermal] = new("Kiln Heart", StatusIds.Burn, "the whole fight becomes a kiln"),
        [Polarity.Kinetic] = new("Whiteout", StatusIds.Frozen, "everything in sight freezes where it stands"),
        [Polarity.Electrostatic] = new("Stormcall", StatusIds.Charged, "lightning walks the whole field"),
        [Polarity.Aqua] = new("Deluge", StatusIds.Wet, "the flood comes through"),
        [Polarity.Resonant] = new("Choir", StatusIds.Detuned, "every foe rings at once"),
        [Polarity.Gravitational] = new("Event Horizon", StatusIds.Stunned, "everything is dragged to one point and dropped"),
        [Polarity.Luminous] = new("Light Lane", StatusIds.Dazzled, "a lane of daylight burns through the field"),
    };

    public static bool Enabled = true;
    public static Polarity? OpenPower { get; private set; }
    public static float OpenFor { get; private set; }
    public static int Finished { get; private set; }
    public static int UltimatesUsed { get; private set; }
    public static string Last { get; private set; } = "";
    public static int LastHit { get; private set; }
    static StatusHost _target;
    static int _ultAtActivation = -1;

    public static void Reset() { OpenPower = null; OpenFor = 0f; Finished = 0; UltimatesUsed = 0; Last = ""; LastHit = 0; _target = null; _ultAtActivation = -1; }

    /// <summary>A sync strike landed: the window opens on that foe for that power.</summary>
    public static void Open(Polarity power, StatusHost target)
    {
        if (!Enabled) return;
        OpenPower = power; OpenFor = Constants.FinisherWindow; _target = target;
    }

    public static void Tick(float d)
    {
        if (OpenPower == null) return;
        OpenFor -= d;
        if (OpenFor <= 0f) { OpenPower = null; _target = null; }
    }

    public static bool Ready(Polarity p) => Enabled && OpenPower == p && OpenFor > 0f;
    public static bool UltimateReady(PlayerController p, Polarity power) =>
        p?.Embodied != null && p.Embodied.Active && p.Embodied.Element == power && _ultAtActivation != p.Embodied.Activations;

    /// <summary>Called when a cast of this power is paid for. True: this cast is the finisher and costs nothing.</summary>
    public static bool TryFinish(PlayerController p, Polarity power)
    {
        if (!Ready(power)) return false;
        bool ult = UltimateReady(p, power);
        var move = ult ? Ultimates[power] : Finishers[power];
        float radius = ult ? Constants.UltimateRadius : Constants.FinisherRadius;
        float dmg = (ult ? Constants.UltimateDamage : Constants.FinisherDamage) * Remiris.Story.Affinity.SyncBonusMult(power);
        Vector3 at = _target != null && GodotObject.IsInstanceValid(_target) && _target.Body != null && _target.Body.IsInsideTree()
            ? _target.Body.GlobalPosition : p?.GlobalPosition ?? Vector3.Zero;
        int hit = 0;
        foreach (var h in StatusHost.All.ToList())
        {
            if (!GodotObject.IsInstanceValid(h) || !h.IsInsideTree() || !h.Living || h.IsAlly || h.Body == null) continue;
            if (h.Body.GlobalPosition.DistanceTo(at) > radius) continue;
            var hp = HealthComponent.FindOn(h.Body);
            if (hp == null || hp.IsDead) continue;
            hp.Damage(h == _target ? dmg : dmg * Constants.FinisherSplash, p);
            if (move.Mark == StatusIds.Stunned) h.SetTimed(StatusIds.Stunned, 1, Constants.SyncSlamDown);
            else if (move.Mark == StatusIds.Detuned) PowerSync.Rattle(h);
            else h.Apply(move.Mark);
            hit++;
        }
        if (ult) { UltimatesUsed++; _ultAtActivation = p.Embodied.Activations; } else Finished++;
        Last = move.Name; LastHit = hit;
        OpenPower = null; _target = null;
        if (p != null && p.IsInsideTree())
        {
            var world = p.GetTree().CurrentScene ?? p.GetParent();
            var col = PolarityVisuals.Color(power);
            DamageNumber.SpawnText(world, at + Vector3.Up * 2.8f, (ult ? "ULTIMATE: " : "FINISHER: ") + move.Name, col);
            PolarityFx.Ripples(world, at + Vector3.Up * 0.9f, col, radius);
            Remiris.Audio.AudioHooks.Play(ult ? "sting_chase" : "block");
            p.Post($"{(ult ? "Ultimate" : "Finisher")}: {move.Name}, {move.Does}");
        }
        return true;
    }
}
