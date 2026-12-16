using Godot;
using Remiris.Audio;
using Remiris.Items;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Feedback;

/// <summary>
/// Wires gameplay events to feedback: hit sparks per weapon class, polarity impact sparks, camera trauma scaled to hit
/// weight / cast, a local contact stop on every hit (CombatJuice), audio hooks. Damage numbers + hit flash live on the dummy (any damage source).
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
        Footsteps.AttachTo(p);   // sound pass 12/10: steps by surface
        OffscreenTell.AttachTo(p);   // fightfeel 12/16: Settings > Off-screen tells now draws its edge marks
        p.Combat.OnSwing += () => AudioHooks.Play(SoundPass.SwingId(p.Combat.Weapon?.Class ?? WeaponClass.None), p.GlobalPosition);   // sound pass 12/10: a whoosh per weapon family
        p.Combat.OnHitDetail += OnMeleeHit;
        p.Caster.OnCast += OnCast;
        p.Caster.OnCastRefused += _ => AudioHooks.Play("cast_refused");
        p.Energy.OnOverloadStateChanged += s => { var id = FeedbackCatalog.OverloadAudio(s); if (id != null) AudioHooks.Play(id); };
        p.Energy.OnOverloadDump += () => p.Cam.AddTrauma(FeedbackCatalog.OverloadDumpTrauma);
        p.Health.OnDamaged += (amt, src) => { p.Cam.AddTrauma(FeedbackCatalog.PlayerHurtTrauma); AudioHooks.Play("player_hurt"); if (amt > 0f) CombatJuice.Rumble(p, "hurt"); };
        p.Inventory.WeaponChanged += _ => AudioHooks.Play("equip");
        p.Inventory.MagazineChanged += _ => AudioHooks.Play("equip");
        p.Inventory.ConsumableUsed += (_, _) => AudioHooks.Play("consume");
    }

    void OnMeleeHit(Node target, float dmg, Vector3 point, Vector3 dir)
    {
        MeleeEvents++;
        // combat polish (12/11): the feel follows the blow's own damage type (a sword's thrust lands like a point, a kick
        // like a blow), and a head hit lands with a heavier stop
        var cls = Remiris.Combat.DamageTypes.FeelClass(_p.Combat.LastHitType);
        bool heavy = dmg >= FeedbackCatalog.HeavyHitDamage || _p.Combat.LastHitWasFinisher;   // v9: a finisher always lands heavy
        bool head = _p.Combat.LastHitPart == Remiris.Combat.BodyPart.Head;
        LastFeelClass = cls; if (head) HeadStops++;
        HitFx.Melee(World, point, dir, cls, heavy);
        _p.Cam.AddTrauma(FeedbackCatalog.MeleeTraumaFor(cls, dmg));
        AudioHooks.Play(AudioCatalog.HitId(cls), point);
        SoundFeel.Struck(target, point);   // sound feel 12/16: plate rings, wood knocks, thrall hide slaps (flesh adds nothing)
        if (heavy) AudioHooks.Play("hit_heavy");
        bool fin = _p.Combat.LastHitWasFinisher;
        if (_p.Combat.CurrentWeave is Polarity wp)
        {   // feel polish: the weave's element at the blade, hotter (fire) or brighter (Volt) the further into the string
            int len = _p.Combat.Weapon != null ? Remiris.Combat.WeaponMovesets.For(_p.Combat.Weapon).Length : 1;
            float t = fin ? 1f : len <= 1 ? 0f : Mathf.Clamp(_p.Combat.ComboStep / (float)(len - 1), 0f, 1f);
            CombatJuice.WeaveImpact(World, point, dir, wp, t);
            AudioHooks.Play(SoundPass.WeaveId(wp), point);   // sound pass 12/10: each of the seven powers lands with its own sound
            CombatJuice.Rumble(_p, "weave");
        }
        CombatJuice.Contact(GetTree(), cls, heavy || head, fin, _p.Combat.CurrentWeave);   // the one hit-stop for melee: a local contact stop per weapon class, weight and weave (v10 clean-up: no world freeze on top)
        LastHitstop = CombatJuice.LastStop;
        CombatJuice.Rumble(_p, fin ? "finisher" : heavy ? "heavy" : "hit_" + cls.ToString().ToLowerInvariant());
        if (fin) _p.Cam.FinisherPunch();
        if ((target as Remiris.AI.EnemyAI ?? target?.GetParentOrNull<Remiris.AI.EnemyAI>()) is { PostureBroken: true } broke && broke.GetInstanceId() != _lastBroken)
        {   // the guard gave: a deeper thump
            _lastBroken = broke.GetInstanceId();
            CombatJuice.Rumble(_p, "break");
        }
        ContactStops++;
    }
    public int ContactStops { get; private set; }
    public WeaponClass LastFeelClass { get; private set; }
    public int HeadStops { get; private set; }
    ulong _lastBroken;

    void OnCast(Polarity p, float charge, Vector3 end, Vector3 normal, bool hit)
    {
        CastEvents++;
        // v10 camera feel (Oriid 12/11): raising an arm to heal never shakes the view; water casts are gentle
        if (p != Polarity.Aqua) _p.Cam.AddTrauma((FeedbackCatalog.CastTraumaBase + FeedbackCatalog.CastTraumaCharge * charge) * FeedbackCatalog.CastWeight[p]);
        AudioHooks.Play(AudioCatalog.CastId(p));
        Stingers.FirstCast(p);   // sound pass 12/10: the power's motif the first time it is cast (music.json stingers)
        if (hit) HitFx.PolarityImpact(World, end, normal, p, false, charge);
    }
}
