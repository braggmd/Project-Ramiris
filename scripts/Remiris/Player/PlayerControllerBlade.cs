using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Audio;
using Remiris.Core;
using Remiris.Items;

namespace Remiris.Player;

/// <summary>v5.5 child short blade (taken from the fallen King's Guard): LMB / RB light attack, hold RMB / LT to block
/// (half speed), press block just before a lunge lands = parry (the director resolves blocks / parries on the hit).</summary>
public partial class PlayerController
{
    // ---- v5.5 sludge corruption (after any Thrall grab): 3 s, violet burn, slight slow; no hit. DoT hook off in child mode.
    public float CorruptedT { get; private set; }
    public int Corruptions { get; private set; }
    public bool Corrupted => CorruptedT > 0f;
    MeshInstance3D _burn;
    public void Corrupt(float seconds)
    {
        CorruptedT = Mathf.Max(CorruptedT, seconds); Corruptions++;
        AudioHooks.Play("sludge_burn");
    }
    /// <summary>Damage the DoT hook has dealt (0 in the Prologue: child mode applies only the slow).</summary>
    public float CorruptionDotDealt { get; private set; }
    public void ClearCorruption() { CorruptedT = 0f; if (_burn != null) _burn.Visible = false; }
    void CorruptionTick(float d)
    {
        if (CorruptedT > 0f)
        {
            CorruptedT = Mathf.Max(0f, CorruptedT - d);
            if (StealthTuning.CorruptedDotOn(ChildMode))
            {   // DoT hook (adult game, later): burn health while corrupted
                var hc = Health;
                if (hc != null) { hc.Damage(StealthTuning.CorruptedDotPerSec * d); CorruptionDotDealt += StealthTuning.CorruptedDotPerSec * d; }
            }
        }
        if (_burn == null)
        {
            var vis = GetNodeOrNull<Node3D>("Visual"); if (vis == null) return;
            _burn = new MeshInstance3D
            {
                Name = "SludgeBurn",
                Mesh = new CapsuleMesh { Radius = 0.48f, Height = 1.95f },
                Visible = false,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color(0.55f, 0.2f, 0.9f, 0.32f),
                    EmissionEnabled = true,
                    Emission = new Color(0.6f, 0.2f, 1f),
                    EmissionEnergyMultiplier = 1.6f,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
                }
            };
            _burn.Position = new Vector3(0, 0.95f, 0);
            vis.AddChild(_burn);
        }
        _burn.Visible = CorruptedT > 0f && Mathf.PosMod(CorruptedT, 0.22f) > 0.06f;
    }

    public bool HasBlade => ChildMode && (Inventory?.CountOf(ItemDatabase.GuardBlade) ?? 0) > 0;
    /// <summary>v5.7: guarding = in combat, Defense, context (LB / Ctrl) held. Set in ContextTick.</summary>
    public bool IsBlocking { get; private set; }
    public float SinceBlockPress { get; private set; } = 99f;
    public int BladeSwings { get; private set; }
    public int BladeHits { get; private set; }
    public int BladeKills { get; private set; }
    public EnemyAI LastBladeTarget { get; private set; }
    public int CounterKills { get; private set; }
    public int Counters { get; private set; }   // v5.6: every counter hit (kill or not)
    public float BlockHeldFor { get; private set; }
    public event System.Action<PlayerController> BladeTaken;
    public bool SwingActive => _swingT >= 0f;
    /// <summary>v10 fight bot find: any blade in motion, the child's guard blade or a grown player's weapon string (its
    /// Active frames). SwingActive alone is the child's swing, so grown players could never put out a brazier or lamp
    /// or cut a strand. World pieces a blade acts on read this.</summary>
    public bool BladeInMotion => SwingActive || Combat?.Phase == Remiris.Shared.CombatPhase.Active;
    float _swingT = -1f, _swingCd;
    bool _swingResolved;
    MeshInstance3D _bladeMesh;

    public string BladePrompt => ChildMode && !PickupsLocked && GuardCorpse.Instance != null && IsInstanceValid(GuardCorpse.Instance) && GuardCorpse.Instance.InReach(GlobalPosition)
        ? "E  take the fallen knight's sword" : "";

    bool TryTakeBlade()
    {
        var c = GuardCorpse.Instance;
        if (PickupsLocked || c == null || !IsInstanceValid(c) || !c.InReach(GlobalPosition)) return false;
        if (!Inventory.TryAdd(ItemDatabase.Create(ItemDatabase.GuardBlade))) { PickupRefusals++; Post(Inventory.LastFail); return false; }
        c.Take();
        // v5.7: the sword goes into the right hand slot (RT / RMB swings it)
        var blade = Inventory.Items.FirstOrDefault(p => p.Item.Def.Id == ItemDatabase.GuardBlade)?.Item;
        if (blade != null) Inventory.EquipTo(blade, Remiris.Inventory.EquipSlot.RightHand);
        AudioHooks.Play("blade_take");
        Post("You take the fallen knight's sword.");
        BladeTaken?.Invoke(this);
        return true;
    }

    public void DropBlade() { while (Inventory != null && Inventory.TakeOne(ItemDatabase.GuardBlade)) { } IsBlocking = false; }

    void BladeTick(float d, bool menu, bool stag)
    {
        CorruptionTick(d);
        if (_bladeMesh == null)
        {
            var vis = GetNodeOrNull<Node3D>("Visual");
            if (vis != null)
            {
                _bladeMesh = new MeshInstance3D
                {
                    Name = "ChildBlade",
                    Mesh = new BoxMesh { Size = new Vector3(0.05f, 0.02f, 0.55f) },
                    MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.78f, 0.8f, 0.84f), Metallic = 0.9f, Roughness = 0.25f },
                    Visible = false
                };
                vis.AddChild(_bladeMesh);
            }
        }
        // v5.7: block / parry come from the context button (PlayerControllerV57.ContextTick); the swing from the hand slot
        if (_swingCd > 0f) _swingCd -= d;
        if (_swingT >= 0f)
        {
            _swingT += d;
            if (!_swingResolved && _swingT >= StealthTuning.BladeHitDelay) { _swingResolved = true; ResolveSwing(); }
            if (_swingT >= StealthTuning.BladeSwingTime) _swingT = -1f;
        }
        if (_bladeMesh != null)
        {
            _bladeMesh.Visible = HasBlade;
            float s = SwingActive ? Mathf.Clamp(_swingT / StealthTuning.BladeSwingTime, 0f, 1f) : 0f;
            _bladeMesh.Position = IsBlocking ? new Vector3(0f, 1.15f, -0.45f) : new Vector3(0.38f, 0.85f, -0.25f);
            _bladeMesh.Rotation = IsBlocking ? new Vector3(0, Mathf.Pi / 2f, 0) : new Vector3(-0.3f + s * 1.8f, s * -1.4f, 0);
        }
    }

    /// <summary>v5.7: the kid's blade in its hand slot: press = swing (canon blade numbers).</summary>
    public bool ChildBladeAttack()
    {
        if (!HasBlade || Grabbed || CutsceneLock || StaggerT > 0f || StunT > 0f || _swingCd > 0f || IsBlocking || Hidden) return false;
        _swingT = 0f; _swingResolved = false; _swingCd = StealthTuning.BladeSwingTime; BladeSwings++;
        AudioHooks.Play("swing");
        return true;
    }

    void ResolveSwing()
    {
        var fwd = -GlobalBasis.Z; fwd.Y = 0f; fwd = fwd.Normalized();
        // v5.7: the blade breaks a lamp in its reach / arc
        foreach (var l in BreakableLamp.All.ToArray())
        {
            if (!IsInstanceValid(l) || l.Broken) continue;
            var lt = l.HitPoint - (GlobalPosition + Vector3.Up * Movement.CapHeight * 0.6f);
            var flat = new Vector3(lt.X, 0, lt.Z);
            if (lt.Length() <= StealthTuning.BladeReach + 0.6f && (flat.LengthSquared() < 0.01f || Mathf.RadToDeg(fwd.AngleTo(flat)) <= StealthTuning.BladeArcDeg))
                l.BreakFromHit(GetTree(), "blade");
        }
        var best = GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>()
            .Where(e => IsInstanceValid(e) && e.State != AiState.Dead && !e.Dormant)
            .Select(e => (e, to: new Vector3(e.GlobalPosition.X - GlobalPosition.X, 0, e.GlobalPosition.Z - GlobalPosition.Z)))
            .Where(x => x.to.Length() <= StealthTuning.BladeReach + x.e.Def.Radius && Mathf.RadToDeg(fwd.AngleTo(x.to)) <= StealthTuning.BladeArcDeg)
            .OrderBy(x => x.to.Length()).FirstOrDefault();
        if (best.e == null) return;
        var e = best.e;
        bool hulk = e.Kind == EnemyAI.ThrallKind.Hulk;
        bool warden = e.Kind == EnemyAI.ThrallKind.Warden;
        if (!hulk && e.CounterOpenT > 0f)
        {   // v5.6 (Oriid): the counter (first hit inside a parry stun) kills a Pack Hunter outright; any other Thrall
            // (Warden) takes CounterDamageMult x the blade hit (104 on a Warden) and is NOT killed outright.
            e.CounterOpenT = 0f;
            Counters++; LastBladeTarget = e; BladeHits++;
            AudioHooks.Play("hit_slash", e.GlobalPosition);
            bool instant = e.Kind == EnemyAI.ThrallKind.PackHunter ? StealthTuning.ParryCounterKillsHunter
                         : warden && StealthTuning.ParryCounterKillsWarden;
            if (instant) e.Health.Damage(e.Health.MaxHealth * 10f, this);
            else e.Health.Damage(StealthTuning.BladeDamage * (warden ? StealthTuning.BladeWardenMult : 1f) * StealthTuning.CounterDamageMult, this);
            if (e.State == AiState.Dead || e.Health.IsDead) { BladeKills++; CounterKills++; Post("COUNTER - it falls!"); return; }
            Post("COUNTER! It's still standing - parry again.");
            e.BladeStruck(best.to.Normalized() * StealthTuning.BladeKnockback, StealthTuning.BladeStagger);
            return;
        }
        e.Health.Damage(StealthTuning.BladeDamage * (hulk ? StealthTuning.BladeHulkMult : warden ? StealthTuning.BladeWardenMult : 1f), this);
        BladeHits++; LastBladeTarget = e;
        AudioHooks.Play("hit_slash", e.GlobalPosition);
        if (e.State == AiState.Dead || e.Health.IsDead) { BladeKills++; return; }
        if (!hulk) e.BladeStruck(best.to.Normalized() * StealthTuning.BladeKnockback, StealthTuning.BladeStagger);
    }
}
