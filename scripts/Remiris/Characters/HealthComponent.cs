using System;
using Godot;

namespace Remiris.Characters;

/// <summary>v7.5 resistance is a multiplier per kind. 0 is immune.</summary>
public enum DamageKind { Generic, Fire, Cold, Shock, Force, Water }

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
    /// <summary>Per-source multiplier (a Hulk's armoured front and soft back).</summary>
    public Func<Node, float> SourceMultiplier;
    /// <summary>12/16: the most one blow can take (0 = no cap).</summary>
    public float HitCap;
    /// <summary>v7.5. Per-type multiplier. Missing types are 1. Zero is immune.</summary>
    public readonly System.Collections.Generic.Dictionary<DamageKind, float> Resistance = new();
    public float ResistanceOf(DamageKind kind) => Resistance.TryGetValue(kind, out var v) ? v : 1f;
    public void SetResistance(DamageKind kind, float multiplier) => Resistance[kind] = multiplier;
    /// <summary>When true, damage is ignored entirely (debug god mode, Luminous Embodied intangible).</summary>
    public Func<bool> Invulnerable;
    public float TotalHealed { get; private set; }
    /// <summary>The kind of the last hit taken (read inside OnDamaged).</summary>
    public DamageKind LastKind { get; private set; }
    public int DamageIgnored { get; private set; }

    public event Action<HealthComponent> OnDeath;
    /// <summary>v9 co-op C3: any death anywhere, with the node that landed the last hit (null for the world).</summary>
    public static event Action<HealthComponent, Node> AnyDeath;
    public event Action<float, Node> OnDamaged;
    /// <summary>v10 job 5: asked when a hit would kill. True leaves the body at 1 health, downed but not dead (the
    /// companion pull-up happens here, before death is confirmed).</summary>
    public Func<float, Node, bool> LethalGuard;
    public int LethalCaught { get; private set; }
    /// <summary>12/29 perks (Systems/Builds binds these): a second word on a killing blow, a share on healing, healing that
    /// had no room, and any damage anywhere (body, amount, who did it).</summary>
    public static Func<HealthComponent, Node, bool> LastWord;
    public static Func<HealthComponent, float> HealMult;
    public static event Action<HealthComponent, float> Overhealed;
    public static Func<HealthComponent, float> TakenMult;
    /// <summary>A blow is about to land (body, who swings), before anything reacts to it.</summary>
    public static event Action<HealthComponent, Node> Striking;
    public static event Action<HealthComponent, float, Node> AnyDamage;
    public event Action<float> OnHealed;

    public override void _Ready() => Current = MaxHealth;

    /// <summary>v9 co-op: change the maximum and keep the same fraction left (foes toughen when a second player joins).</summary>
    public void Rescale(float newMax)
    {
        if (newMax <= 0f) return;
        float frac = MaxHealth > 0f ? Current / MaxHealth : 1f;
        MaxHealth = newMax;
        if (!IsDead) Current = Mathf.Max(0.01f, newMax * frac);
    }

    /// <summary>When set, a true result swallows this hit. Used by the Aqua wall so a crossing attack is blocked once.</summary>
    public static System.Func<Node, Node, float, bool> Intercept;

    public float Damage(float amount, Node source = null) => Damage(amount, source, DamageKind.Generic);

    public float Damage(float amount, Node source, DamageKind kind)
    {
        if (IsDead || amount <= 0f) return 0f;
        var body = GetParent();
        Striking?.Invoke(this, source);
        if (source != null && body != null && (Intercept?.Invoke(source, body, amount) ?? false)) { DamageIgnored++; return 0f; }
        if (GodMode || (Invulnerable?.Invoke() ?? false)) { DamageIgnored++; return 0f; }
        float resist = ResistanceOf(kind);
        if (resist <= 0f) { DamageIgnored++; return 0f; }
        float mult = (IncomingMultiplier?.Invoke() ?? 1f) * (TakenMult?.Invoke(this) ?? 1f) * resist * (SourceMultiplier?.Invoke(source) ?? 1f);
        float applied = Mathf.Min(Current, amount * mult);
        if (HitCap > 0f) applied = Mathf.Min(applied, HitCap);   // 12/16: no single blow takes more than this (the stair's counter)
        // v10 job 5: a lethal hit a guard catches leaves the body downed at 1, not dead (the companion pull-up)
        if (Current - applied <= 0f && ((LethalGuard?.Invoke(applied, source) ?? false) || (LastWord?.Invoke(this, source) ?? false))) { applied = Mathf.Max(0f, Current - 1f); LethalCaught++; }
        Current -= applied;
        TotalDamageTaken += applied;
        LastKind = kind;
        OnDamaged?.Invoke(applied, source);
        EmitSignal(SignalName.Damaged, applied, Current);
        if (Remiris.Debugging.SessionLog.Enabled)
        {
            string who = body != null && body.IsInGroup("player") ? "player" : body?.Name.ToString() ?? "world";
            Remiris.Debugging.SessionLog.Hit(who, applied, kind.ToString(), Current, Current <= 0f, source?.Name.ToString() ?? "");
        }
        if (Current <= 0f)
        {
            IsDead = true;
            DeathCount++;
            OnDeath?.Invoke(this);
            AnyDeath?.Invoke(this, source);
            EmitSignal(SignalName.Died);
        }
        AnyDamage?.Invoke(this, applied, source);
        return applied;
    }

    /// <summary>Returns the HP actually restored.</summary>
    public float Heal(float amount)
    {
        if (IsDead || amount <= 0f) return 0f;
        amount *= HealMult?.Invoke(this) ?? 1f;
        float before = Current;
        Current = Mathf.Min(MaxHealth, Current + amount);
        float gained = Current - before;
        TotalHealed += gained;
        if (gained > 0f) OnHealed?.Invoke(gained);
        if (amount - gained > 0.001f) Overhealed?.Invoke(this, amount - gained);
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
    static readonly NodePath FindPath = "HealthComponent";   // v9 perf pass: cached, a string path makes a new NodePath each call
    public static HealthComponent FindOn(Node n)
    {
        if (n == null) return null;
        var h = n.GetNodeOrNull<HealthComponent>(FindPath);
        if (h != null) return h;
        foreach (var c in n.GetChildren())
            if (c is HealthComponent hc) return hc;
        return null;
    }
}
