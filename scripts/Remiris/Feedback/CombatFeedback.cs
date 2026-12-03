using Godot;
using Remiris.Audio;
using Remiris.Items;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Feedback;

/// <summary>
/// Wires gameplay events to feedback: hit sparks per weapon class, polarity impact sparks, camera trauma scaled to hit
/// weight / cast, hitstop on heavy hits, audio hooks. Damage numbers + hit flash live on the dummy (any damage source).
/// The overload vignette is drawn by the HUD (UI/OverloadVignette). Numbers in FeedbackCatalog (PROTOTYPE).
/// </summary>
public partial class CombatFeedback : Node
{
    PlayerController _p;
    public int MeleeEvents { get; private set; }
    public int CastEvents { get; private set; }
    public float LastHitstop { get; private set; }

    Node World => GetTree().CurrentScene ?? _p.GetParent();

    public void Setup(PlayerController p)
    {
        _p = p;
        AudioHooks.Attach(p.GetTree());
        p.Combat.OnSwing += () => AudioHooks.Play("swing");
        p.Combat.OnHitDetail += OnMeleeHit;
        p.Caster.OnCast += OnCast;
        p.Caster.OnCastRefused += _ => AudioHooks.Play("cast_refused");
        p.Energy.OnOverloadStateChanged += s => { var id = FeedbackCatalog.OverloadAudio(s); if (id != null) AudioHooks.Play(id); };
        p.Energy.OnOverloadDump += () => p.Cam.AddTrauma(FeedbackCatalog.OverloadDumpTrauma);
        p.Health.OnDamaged += (amt, src) => { p.Cam.AddTrauma(FeedbackCatalog.PlayerHurtTrauma); AudioHooks.Play("player_hurt"); };
        p.Inventory.WeaponChanged += _ => AudioHooks.Play("equip");
        p.Inventory.MagazineChanged += _ => AudioHooks.Play("equip");
        p.Inventory.ConsumableUsed += (_, _) => AudioHooks.Play("consume");
    }

    void OnMeleeHit(Node target, float dmg, Vector3 point, Vector3 dir)
    {
        MeleeEvents++;
        var cls = _p.Combat.Weapon?.Class ?? WeaponClass.None;
        bool heavy = dmg >= FeedbackCatalog.HeavyHitDamage || _p.Combat.LastHitWasFinisher;   // v9: a finisher always lands heavy
        HitFx.Melee(World, point, dir, cls, heavy);
        _p.Cam.AddTrauma(FeedbackCatalog.MeleeTraumaFor(cls, dmg));
        AudioHooks.Play(AudioCatalog.HitId(cls), point);
        if (heavy) AudioHooks.Play("hit_heavy");
        LastHitstop = FeedbackCatalog.HitstopFor(cls, dmg);
        if (_p.Combat.LastHitWasFinisher) LastHitstop = Mathf.Max(LastHitstop, FeedbackCatalog.HitstopBase);
        if (_p.Combat.CurrentWeave is Polarity wp) HitFx.PolarityImpact(World, point, -dir, wp, false, 0.6f);   // the weave's element at the blade
        if (LastHitstop > 0f) Hitstop.Trigger(GetTree(), LastHitstop);
        Remiris.Combat.HitStop.BeginKind(heavy ? "heavy" : "light");   // v9 feel pass: every contact holds the swing 2 to 3 frames
        ContactStops++;
    }
    public int ContactStops { get; private set; }

    void OnCast(Polarity p, float charge, Vector3 end, Vector3 normal, bool hit)
    {
        CastEvents++;
        _p.Cam.AddTrauma((FeedbackCatalog.CastTraumaBase + FeedbackCatalog.CastTraumaCharge * charge) * FeedbackCatalog.CastWeight[p]);
        AudioHooks.Play(AudioCatalog.CastId(p));
        if (hit) HitFx.PolarityImpact(World, end, normal, p, false, charge);
    }
}
