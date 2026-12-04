using Godot;
using Remiris.Shared;

namespace Remiris.Combat;

/// <summary>[DRAFT - Claude, combat 12/04] Where combat reads the smith's works (quests patch 0019, data/economy/smith_work.json
/// "effects"). Set at boot where SmithWork is in: Value = SmithWork.Value; Worn = SmithWork.WornValue. Until then every
/// effect reads 0 and nothing changes. Weapon effects: swing (swing time x(1-v)), posture (x(1+v)), finisher (x(1+v)),
/// poison_on_hit (chance a hit poisons an unwarded foe), wet_bonus (x(1+v) on a Wet foe), pyre_long (Pyre burn x(1+v) when
/// woven). Worn effects: venom_short (venom on you x(1-v)), chill_resist (chill x(1-v)), guard_break_resist (a broken
/// guard's stun x(1-v)), cast_guard (cast damage x(1-v)), shock_resist (Volt on you x(1-v)), stealth (your noise radius
/// x(1-v)); ward_wear (ward wear from your blows x(1+v)). Data-only for now, nothing to act on: heavy_stamina (no heavy
/// stamina cost since Oriid 11/30), scream_resist (the Skirler's scream doesn't stagger), interrupt (a hit always breaks
/// the siren's song), reveal (no hidden-foe outline yet).</summary>
public static class SmithHooks
{
    public static System.Func<string, string, float> Value = (_, _) => 0f;
    public static System.Func<string, int, float> Worn = (_, _) => 0f;

    public static float Of(Remiris.Items.ItemDefinition w, string effect) => w == null ? 0f : Mathf.Clamp(Value(w.Id, effect), 0f, 1f);
    public static float WornOf(Node who, string effect) => who is Remiris.Player.PlayerController p ? Mathf.Clamp(Worn(effect, p.Seat), 0f, 0.9f) : 0f;

    /// <summary>poison_on_hit: a slow poison on an unwarded foe (dps for a while; a fresh one refreshes it).</summary>
    public static bool Poison(Node target, Node by)
    {
        if (target is not Remiris.AI.EnemyAI e || e.Health == null || e.Health.IsDead) return false;
        if (Remiris.AI.EnemyWard.Of(e) is { Up: true }) return false;
        var v = e.GetNodeOrNull<SmithVenom>("SmithVenom");
        if (v == null) { v = new SmithVenom { Name = "SmithVenom", By = by }; e.AddChild(v); }
        v.Left = Constants.SmithPoisonSeconds;
        return true;
    }
}

public partial class SmithVenom : Node
{
    public float Left;
    public Node By;
    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        Left -= d;
        if (GetParent() is not Remiris.AI.EnemyAI e || Left <= 0f || e.Health.IsDead) { QueueFree(); return; }
        e.Health.Damage(Constants.SmithPoisonDps * d, e);   // a tick: shown as one number a second
    }
}
