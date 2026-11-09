using System;
using Godot;

namespace Remiris.Characters;

/// <summary>Damage / heal / death. Node on the body (GODOT_TRANSFER.md: signals instead of component events if needed — both are provided).</summary>
public partial class HealthComponent : Node
{
    [Signal] public delegate void DamagedEventHandler(float amount, float remaining);
    [Signal] public delegate void DiedEventHandler();

    [Export] public float MaxHealth = 100f;
    [Export] public bool GodMode = false;

    public float Current { get; private set; }
    public bool IsDead { get; private set; }
    public float TotalDamageTaken { get; private set; }
    public int DeathCount { get; private set; }

    /// <summary>Optional incoming-damage multiplier (e.g. Defensive stance).</summary>
    public Func<float> IncomingMultiplier;
    /// <summary>When true, damage is ignored entirely (debug god mode, Luminous Embodied intangible).</summary>
    public Func<bool> Invulnerable;
    public float TotalHealed { get; private set; }
    public int DamageIgnored { get; private set; }

    public event Action<HealthComponent> OnDeath;
    public event Action<float, Node> OnDamaged;
    public event Action<float> OnHealed;

    public override void _Ready() => Current = MaxHealth;

    /// <summary>When set, a true result swallows this hit. Used by the Aqua wall so a crossing attack is blocked once.</summary>
    public static System.Func<Node, Node, float, bool> Intercept;

    public float Damage(float amount, Node source = null)
    {
        if (IsDead || amount <= 0f) return 0f;
        var body = GetParent();
        if (source != null && body != null && (Intercept?.Invoke(source, body, amount) ?? false)) { DamageIgnored++; return 0f; }
        if (GodMode || (Invulnerable?.Invoke() ?? false)) { DamageIgnored++; return 0f; }
        float mult = IncomingMultiplier?.Invoke() ?? 1f;
        float applied = Mathf.Min(Current, amount * mult);
        Current -= applied;
        TotalDamageTaken += applied;
        OnDamaged?.Invoke(applied, source);
        EmitSignal(SignalName.Damaged, applied, Current);
        if (Current <= 0f)
        {
            IsDead = true;
            DeathCount++;
            OnDeath?.Invoke(this);
            EmitSignal(SignalName.Died);
        }
        return applied;
    }

    /// <summary>Returns the HP actually restored.</summary>
    public float Heal(float amount)
    {
        if (IsDead || amount <= 0f) return 0f;
        float before = Current;
        Current = Mathf.Min(MaxHealth, Current + amount);
        float gained = Current - before;
        TotalHealed += gained;
        if (gained > 0f) OnHealed?.Invoke(gained);
        return gained;
    }

    /// <summary>Set HP directly (spawn damaged, tests). Clamped to (0, Max].</summary>
    public void SetCurrent(float hp) { if (!IsDead) Current = Mathf.Clamp(hp, 1f, MaxHealth); }

    public void Revive()
    {
        IsDead = false;
        Current = MaxHealth;
    }

    /// <summary>Find a HealthComponent on a body (direct child named HealthComponent, else first child of that type).</summary>
    public static HealthComponent FindOn(Node n)
    {
        if (n == null) return null;
        var h = n.GetNodeOrNull<HealthComponent>("HealthComponent");
        if (h != null) return h;
        foreach (var c in n.GetChildren())
            if (c is HealthComponent hc) return hc;
        return null;
    }
}
