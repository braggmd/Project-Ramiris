using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Characters;
using Remiris.Feedback;
using Remiris.Player;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Field;

/// <summary>v9 powers pass: the link between powers and the blade. A power leaves a mark on a foe (burning, charged,
/// dazzled, chilled, wet); the next weapon hit on that foe spends or spreads the mark for a payoff and hands a little
/// energy back. Powers set up, melee cashes in, and the refund pays for the next cast.
/// Frozen keeps its own older rule (a heavy hit shatters it, FieldChemistry.ShatterFrozen).
/// Everything here is PROTOTYPE [GUESS]: Claude's design, not signed off by Oriid.</summary>
public static class PowerSync
{
    public sealed record Payoff(string Id, string Name, Polarity Power, string Does);

    /// <summary>Checked in this order; the first mark found on the foe is the one that pays.</summary>
    public static readonly IReadOnlyList<(string Status, Payoff Pay)> Table = new List<(string, Payoff)>
    {
        (StatusIds.Charged, new("discharge", "Discharge", Polarity.Electrostatic, "spends every charge stack for burst damage and arcs one stack to foes close by")),
        (StatusIds.Burn,    new("flare",     "Flare",     Polarity.Thermal,       "extra damage and the fire jumps to foes close by")),
        (StatusIds.Dazzled, new("blindside", "Blindside", Polarity.Luminous,      "a blinded foe cannot brace: heavy extra damage, the dazzle ends")),
        (StatusIds.Chilled, new("crack",     "Crack",     Polarity.Kinetic,       "extra damage and the chill starts over")),
        (StatusIds.Wet,     new("splash",    "Splash",    Polarity.Aqua,          "soaks foes close by, ready for Volt or Hoarfrost")),
    };

    /// <summary>v9 powers depth pass: the two powers that had no sync strike. Draw's mark is its grip (a foe caught in a
    /// pull or a field); Thrum's is the rattle. Checked after the marks above.</summary>
    public static readonly Payoff Slam = new("slam", "Slam", Polarity.Gravitational, "a foe caught in Draw's grip is driven into the ground: heavy extra damage and it is knocked down");
    public static readonly Payoff Ring = new("ring", "Ring", Polarity.Resonant, "a rattled foe rings like a bell: extra damage and the rattle passes to foes close by");

    static readonly Dictionary<ulong, ulong> GripUntil = new();
    /// <summary>Draw has hold of this foe for a moment (called while a pull or field is moving it).</summary>
    public static void Grip(StatusHost h)
    {
        if (h == null || !h.Living || h.IsAlly) return;
        GripUntil[h.GetInstanceId()] = Time.GetTicksMsec() + (ulong)(Constants.DrawGripSeconds * 1000f);
    }
    public static bool Gripped(StatusHost h) => h != null && GripUntil.TryGetValue(h.GetInstanceId(), out var t) && Time.GetTicksMsec() < t;

    public static int Strikes { get; private set; }
    public static string Last { get; private set; } = "";
    public static float LastBonus { get; private set; }
    public static int LastSpread { get; private set; }
    public static readonly Dictionary<string, int> Counts = new();
    public static void Reset() { GripUntil.Clear(); Strikes = 0; Last = ""; LastBonus = 0f; LastSpread = 0; Counts.Clear(); }

    static IEnumerable<StatusHost> FoesNear(StatusHost host, float radius) =>
        StatusHost.All.Where(h => h != host && GodotObject.IsInstanceValid(h) && h.IsInsideTree() && h.Living && !h.IsAlly
            && h.Body.GlobalPosition.DistanceTo(host.Body.GlobalPosition) <= radius).ToList();

    /// <summary>Thrum on a living foe rattles it: its guard is open for a while (see EnemyAI.PowerVulnerability).</summary>
    public static bool Rattle(StatusHost h)
    {
        if (h == null || !h.Living || h.IsAlly) return false;
        h.SetTimed(StatusIds.Detuned, 1, Constants.RattledDuration);
        return true;
    }

    /// <summary>12/29 perks (Systems/Builds): the mark stays on the foe after it pays (Twin Marks), and a payoff landed
    /// (player, foe, payoff id, the weapon hit's damage, charge stacks it had).</summary>
    public static System.Func<PlayerController, bool> KeepsMark;
    public static event System.Action<PlayerController, StatusHost, string, float, int> Struck;

    /// <summary>Called for every weapon hit the player lands. Returns the payoff id, or null when the foe had no mark.</summary>
    public static string Strike(PlayerController p, Node target, float dmg)
    {
        var host = StatusHost.FindOn(target);
        var hp = HealthComponent.FindOn(target);
        if (host == null || hp == null || hp.IsDead || !host.Living || host.IsAlly || host.Has(StatusIds.Frozen)) return null;
        Payoff pay = null;
        foreach (var (status, candidate) in Table) if (host.Has(status)) { pay = candidate; break; }
        if (pay == null && Gripped(host)) pay = Slam;
        if (pay == null && host.Has(StatusIds.Detuned)) pay = Ring;
        if (pay == null) return null;
        float bonus = 0f; int spread = 0;
        string markId = pay.Id switch { "discharge" => StatusIds.Charged, "blindside" => StatusIds.Dazzled, _ => null };   // the marks a strike spends
        int markStacks = host.Stacks(StatusIds.Charged);
        float markLeft = markId != null && host.Active.TryGetValue(markId, out var mark) ? mark.Remaining : 0f;
        int keepStacks = markId != null ? host.Stacks(markId) : 0;
        float radius = Constants.SyncStrikeRadius + Remiris.Story.Affinity.SyncRadiusAdd(pay.Power);
        switch (pay.Id)
        {
            case "discharge":
                int stacks = host.Stacks(StatusIds.Charged);
                host.Remove(StatusIds.Charged);
                bonus = dmg * Constants.SyncDischargePerStack * stacks;
                foreach (var f in FoesNear(host, radius)) { f.Apply(StatusIds.Charged); spread++; }
                break;
            case "flare":
                bonus = dmg * Constants.SyncFlareBonus;
                foreach (var f in FoesNear(host, radius)) { f.Apply(StatusIds.HeatWrite); spread++; }
                break;
            case "blindside":
                host.Remove(StatusIds.Dazzled);
                bonus = dmg * Constants.SyncBlindsideBonus;
                break;
            case "crack":
                bonus = dmg * Constants.SyncCrackBonus;
                host.SetTimed(StatusIds.Chilled, 1, StatusRules.Lookup(StatusIds.Chilled).Duration);
                break;
            case "slam":
                GripUntil.Remove(host.GetInstanceId());
                bonus = dmg * Constants.SyncSlamBonus;
                host.SetTimed(StatusIds.Stunned, 1, Constants.SyncSlamDown);
                if (host.Body is RigidBody3D rb) rb.ApplyCentralImpulse(Vector3.Down * rb.Mass * 6f);
                break;
            case "ring":
                bonus = dmg * Constants.SyncRingBonus;
                foreach (var f in FoesNear(host, radius)) { if (!f.Has(StatusIds.Detuned) && Rattle(f)) spread++; }
                break;
            case "splash":
                foreach (var f in FoesNear(host, radius)) { f.Apply(StatusIds.Wet); spread++; }
                break;
        }
        bonus *= Remiris.Story.Affinity.SyncBonusMult(pay.Power);
        if (bonus > 0f) hp.Damage(bonus, p);
        p?.Energy?.Restore(Constants.SyncStrikeRefund + Remiris.Story.Affinity.SyncRefundAdd(pay.Power));
        Remiris.Story.Affinity.NoteSync(pay.Power, p);
        if (KeepsMark?.Invoke(p) == true && !hp.IsDead)
        {
            if (markId != null && markLeft > 0.05f) host.SetTimed(markId, keepStacks, markLeft);   // only what was left of it
            else if (pay.Id == "slam") Grip(host);
        }
        Struck?.Invoke(p, host, pay.Id, dmg, markStacks);
        Strikes++; Last = pay.Id; LastBonus = bonus; LastSpread = spread;
        PowerFinishers.Open(pay.Power, host);
        Counts[pay.Id] = Counts.TryGetValue(pay.Id, out var n) ? n + 1 : 1;
        if (host.Body != null && host.Body.IsInsideTree())
        {
            var world = host.GetTree().CurrentScene ?? host.Body.GetParent();
            var col = PolarityVisuals.Color(pay.Power);
            DamageNumber.SpawnText(world, host.Body.GlobalPosition + Vector3.Up * 2.5f, "SYNC: " + pay.Name, col);
            PolarityFx.Ripples(world, host.Body.GlobalPosition + Vector3.Up * 0.9f, col, spread > 0 ? radius : 1.2f);
        }
        p?.Post($"Sync strike: {pay.Name}" + (bonus > 0f ? $" +{bonus:0}" : "") + (spread > 0 ? $", spread to {spread}" : ""));
        return pay.Id;
    }
}
