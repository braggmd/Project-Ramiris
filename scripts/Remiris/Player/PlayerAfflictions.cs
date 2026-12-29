using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Player;

public partial class PlayerController
{
    /// <summary>v9: movement multiplier from marks foes put on the player (chilled). 1 = none.</summary>
    public float AfflictionSpeedMult = 1f;
    /// <summary>A Binder's grip: the player can still turn and strike, but barely move.</summary>
    public float HoldSpeedMult = 1f;
    public PlayerAfflictions Afflictions => GetNodeOrNull<PlayerAfflictions>("PlayerAfflictions") ?? PlayerAfflictions.Attach(this);
}

/// <summary>v9 powers pass, step 3: what each power does when a foe lands it on the player. Mirrors what the player's
/// powers do to foes, so the player learns one set of rules.
///   Pyre       burning: damage over time. A dodge roll or getting wet puts it out
///   Hoarfrost  chilled: slowed for a while
///   Volt       a jolt: brief stagger and it drains energy. Worse when the player is wet
///   Dawnlight  dazzled: the screen whites out and fades back
///   Draw       pulled toward the caster, into reach
///   Thrum      shoved back hard; a raised guard is broken open
///   Aqua       soaks the player (sets up Volt) while the caster's allies are healed
/// A dodge roll's safe frames avoid all of it. PROTOTYPE [GUESS] numbers in Constants.</summary>
public partial class PlayerAfflictions : Node
{
    public float BurnT { get; private set; }
    public float ChillT { get; private set; }
    public float DazzleT { get; private set; }
    public float WetT { get; private set; }
    public int Landed { get; private set; }
    public int Avoided { get; private set; }
    public string Last { get; private set; } = "";
    public float BurnDamageDealt { get; private set; }
    public bool Burning => BurnT > 0f;
    public bool Chilled => ChillT > 0f;
    public bool Dazzled => DazzleT > 0f;
    public bool Wet => WetT > 0f;
    /// <summary>12/29: soaks the clothes for a while with no other effect (Rain Child: your own Aqua cast).</summary>
    public void Soak(float seconds) => WetT = Mathf.Max(WetT, seconds);
    /// <summary>Oriid 12/03 wasp: Binder venom. Each sting adds a stack (up to BinderVenomMaxStacks) and refreshes the
    /// clock; it burns health per stack and a full load slows. Rolling does not shake it; it wears off.</summary>
    public int VenomStacks { get; private set; }
    /// <summary>Bound (a Binder's sting): the legs barely answer for a moment (the player has no element host).</summary>
    public float BoundT { get; private set; }
    public bool Bound => BoundT > 0f;
    public void Bind(float seconds) { BoundT = Mathf.Max(BoundT, seconds); _p?.Post("BOUND"); Apply(); }
    public float VenomT { get; private set; }
    public float VenomDamageDealt { get; private set; }
    float _venomTick;
    public void Envenom(int stacks = 1)
    {
        if (_p == null || _p.Health.IsDead) return;
        VenomStacks = Mathf.Min(Constants.BinderVenomMaxStacks, VenomStacks + stacks);
        VenomT = Constants.BinderVenomSeconds * (1f - Remiris.Combat.SmithHooks.WornOf(_p, "venom_short"));
        Landed++; Last = "Venom";
        _p.Post(VenomStacks >= Constants.BinderVenomMaxStacks ? "VENOM x3: slowed" : $"VENOM x{VenomStacks}");
        Apply();
    }
    /// <summary>0..1 strength of the white-out right now.</summary>
    public float DazzleAlpha => Mathf.Clamp(DazzleT / Constants.FoeDazzleTime, 0f, 1f) * Constants.FoeDazzleWhiteout;

    PlayerController _p;
    ColorRect _white;
    float _burnTick;

    public static PlayerAfflictions Attach(PlayerController p)
    {
        var a = new PlayerAfflictions { Name = "PlayerAfflictions", _p = p };
        p.AddChild(a);
        var layer = new CanvasLayer { Layer = 60, Name = "DazzleLayer" };
        a.AddChild(layer);
        a._white = new ColorRect { Color = new Color(1f, 0.98f, 0.9f, 0f), MouseFilter = Control.MouseFilterEnum.Ignore };
        a._white.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(a._white);
        return a;
    }

    public void Clear() { BurnT = ChillT = DazzleT = WetT = 0f; VenomT = 0f; VenomStacks = 0; BoundT = 0f; Apply(); }
    /// <summary>Put out a burn (Aqua's water body, rain later).</summary>
    public void Douse() { BurnT = 0f; Apply(); }

    /// <summary>A foe's cast lands on the player. Returns false when the player's dodge frames avoided it.</summary>
    public bool Hit(Polarity power, Node3D source, float strength = 1f)
    {
        if (_p == null || _p.Health.IsDead) return false;
        if (_p.Invulnerable || DebugSettings.GodMode) { Avoided++; _p.Post("Dodged!"); return false; }
        var from = source != null && IsInstanceValid(source) ? source.GlobalPosition : _p.GlobalPosition + Vector3.Forward;
        var away = _p.GlobalPosition - from; away.Y = 0f;
        away = away.LengthSquared() < 0.01f ? Vector3.Back : away.Normalized();
        float guard = _p.IsBlocking ? Constants.FoeCastGuardMult : 1f;   // a raised guard shortens every mark
        strength *= 1f - Remiris.Combat.SmithHooks.WornOf(_p, "cast_guard");   // smith work: armour against casts
        Landed++; Last = Elements.Name(power);
        switch (power)
        {
            case Polarity.Thermal:
                _p.TakeHit(Constants.FoePyreDamage * strength, away * 2f + Vector3.Up, source);
                if (Wet) { WetT = 0f; _p.Post("The fire hisses out on your wet clothes"); }
                else if (_p.Embodied != null && _p.Embodied.Fireproof) _p.Post("The fire dies on your water body");
                else { BurnT = Constants.FoeBurnTime * guard; _p.Post("BURNING: roll to put it out"); }
                break;
            case Polarity.Kinetic:
                _p.TakeHit(Constants.FoeFrostDamage * strength, away * 1.5f, source);
                ChillT = Constants.FoeChillTime * guard * (Wet ? Constants.FoeWetChillMult : 1f) * (1f - Remiris.Combat.SmithHooks.WornOf(_p, "chill_resist"));
                BurnT = 0f;
                _p.Post(Wet ? "FROZEN STIFF: you were wet" : "CHILLED: you are slowed");
                break;
            case Polarity.Electrostatic:
                strength *= 1f - Remiris.Combat.SmithHooks.WornOf(_p, "shock_resist");   // smith work (sea): Volt hits land softer and jolt less
                guard *= 1f - Remiris.Combat.SmithHooks.WornOf(_p, "shock_resist");
                _p.TakeHit(Constants.FoeVoltDamage * strength, away * 1.5f + Vector3.Up, source);
                _p.Stagger(Constants.FoeVoltStagger * guard * (Wet ? Constants.FoeWetVoltMult : 1f), Vector3.Zero);
                _p.Energy?.TrySpendEnergy(Mathf.Min(_p.Energy.Energy, Constants.FoeVoltDrain * strength));
                _p.Post(Wet ? "SHOCKED: the water carried it" : "JOLTED: energy drained");
                break;
            case Polarity.Luminous:
                _p.TakeHit(Constants.FoeDawnDamage * strength, Vector3.Zero, source);
                DazzleT = Constants.FoeDazzleTime * guard;
                _p.Post("DAZZLED");
                break;
            case Polarity.Gravitational:
                _p.ApplyKnockback(-away * Constants.FoeDrawPull * strength + Vector3.Up * 2f);
                _p.Post("PULLED IN");
                break;
            case Polarity.Resonant:
                bool guarding = _p.IsBlocking;
                _p.TakeHit(Constants.FoeThrumDamage * strength, away * Constants.FoeThrumShove * strength + Vector3.Up * 3f, source);
                if (guarding) _p.BreakGuard(); else _p.Post("SHOVED BACK");
                break;
            case Polarity.Aqua:
                WetT = Constants.FoeWetTime;
                BurnT = 0f;
                StatusHost.FindOn(_p)?.Apply(StatusIds.Wet);
                _p.Post("SOAKED: Volt and Hoarfrost will bite harder");
                break;
        }
        Apply();
        return true;
    }

    void Apply()
    {
        if (_p == null) return;
        _p.AfflictionSpeedMult = (Chilled ? Constants.FoeChillSpeedMult : 1f)
            * (VenomStacks >= Constants.BinderVenomMaxStacks ? Constants.BinderVenomFullSlow : 1f) * (Bound ? Constants.BinderBoundSlow : 1f);
        if (_white != null) _white.Color = new Color(1f, 0.98f, 0.9f, DazzleAlpha);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_p == null || !IsInstanceValid(_p)) return;
        float d = (float)delta;
        if (_p.Health.IsDead) { Clear(); return; }
        if (BurnT > 0f)
        {
            if (_p.Invulnerable) { BurnT = 0f; _p.Post("You roll the fire out"); }
            else
            {
                BurnT -= d; _burnTick += d;
                if (_burnTick >= 0.5f) { _burnTick = 0f; BurnDamageDealt += _p.Health.Damage(Constants.FoeBurnPerSecond * 0.5f, null); }
            }
        }
        if (BoundT > 0f) BoundT -= d;
        if (VenomT > 0f)
        {
            VenomT -= d; _venomTick += d;
            if (_venomTick >= 0.5f) { _venomTick = 0f; VenomDamageDealt += _p.Health.Damage(Constants.BinderVenomPerSecond * VenomStacks * 0.5f, null); }
            if (VenomT <= 0f) VenomStacks = 0;
        }
        if (ChillT > 0f) ChillT -= d;
        if (DazzleT > 0f) DazzleT -= d;
        if (WetT > 0f) WetT -= d;
        Apply();
    }
}

public partial class PlayerController
{
    /// <summary>v9 M1: open the player's guard for a while. Block stamina is gone (Oriid 11/30), so a guard breaks only
    /// when something says so: today a foe's Thrum cast, later enemy posture attacks.</summary>
    public void BreakGuard(float seconds = -1f)
    {
        GuardBrokenT = Mathf.Max(GuardBrokenT, (seconds > 0f ? seconds : LiveTuning.Get("combat.guard_break_stun", Constants.GuardBreakStun)) * (1f - Remiris.Combat.SmithHooks.WornOf(this, "guard_break_resist")));
        IsBlocking = false; GuardBreaks++;
        Remiris.Audio.AudioHooks.Play("player_posture_break");   // sound pass 12/10
        Remiris.Story.CombatBarks.Companion("player_broken");   // v9 combat voice
        Post("GUARD BROKEN");
    }
    public int GuardBreaks { get; private set; }

    /// <summary>Tests: grant dodge safe frames without rolling.</summary>
    public void DebugIFrames(float seconds) => IFrameT = seconds;
}
