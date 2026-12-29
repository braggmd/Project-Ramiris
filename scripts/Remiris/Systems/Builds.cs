using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Feedback;
using Remiris.Field;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Systems;

/// <summary>The fruit perks that are rules (12/29, Oriid's direction: a perk changes how you play, strong mixes stay in).
/// Names and texts: tools/gen_fruit_tree.py ([DRAFT - Claude]); numbers: Constants.Perk*. Plain trades (Overclock, Quarry
/// Frame...) are only mods, read through FruitTree.Bonus. Each rule sits on one hook that a system already offers, so
/// anything using the normal calls gets the perks: PolarityCaster.ScalePower and RemirisEnergy.TrySpend for casts (built
/// casts too), StanceCombat.Landed for weapon hits, HealthComponent for harm, PowerSync for marks.
/// The tree is seat 1's, and a child has no perks.</summary>
public static class Builds
{
    /// <summary>Every perk with code here (the data's "rule" flag must agree; FruitTree.Validate checks).</summary>
    public static readonly HashSet<string> Rules = new()
    {
        "loose_grip.open_hand", "loose_grip.red_thread", "loose_grip.glass_edge", "tight_grip.overcommit", "tight_grip.aftershock",
        "dual_wield.echo_blade", "dual_wield.blood_tempo", "dual_wield.twin_marks", "guard_parry.returned_blow", "guard_parry.mirror_guard", "guard_parry.stand_fast",
        "pyre.kindling", "pyre.fever", "pyre.white_heat", "hoarfrost.cold_trail", "hoarfrost.still_heart", "hoarfrost.glass_winter",
        "volt.live_wire", "volt.storm_conductor", "dawnlight.white_out", "dawnlight.martyrs_lamp", "dawnlight.no_shadow",
        "draw.gather_in", "draw.shared_weight", "thrum.third_note", "thrum.loud_soul", "thrum.standing_wave",
        "aqua.overflow", "aqua.rain_child", "aqua.one_water", "stealth.first_blood", "stealth.vanish", "speech.dread_name",
        "study.know_thy_foe", "study.polymath",
    };
    public const string FoeStudyKey = "study.foe.";

    // ---------------------------------------------------------------- running state (seat 1; not saved: it is a fight's worth)
    /// <summary>Red Thread: kills on the thread now.</summary>
    public static int Thread { get; private set; }
    public static float UnseenT { get; private set; }
    public static bool StandFastSpent { get; private set; }
    public static bool StandFastReady { get; private set; }
    public static int Bursts { get; private set; }
    /// <summary>The powers cast so far toward Third Note.</summary>
    public static IReadOnlyList<Polarity> Notes => _notes;
    static readonly List<Polarity> _notes = new();
    static float _threadT, _stillFor, _stillCastT, _thirdT, _loudT, _calmT, _dodgeT, _waterT;
    static int _echo, _dodges = -1;
    static bool _sharing, _waving;
    static ulong _caughtOut;
    static readonly HashSet<ulong> _wired = new();
    static readonly List<(Vector3 at, float t)> _bursts = new();
    static PolarityCaster _caster;
    static bool _installed;

    static bool Has(string id) => Growth.HasPerk(id);
    /// <summary>The grown seat 1 player, who owns the tree; null for anyone else.</summary>
    static PlayerController Me(Node n) => n is PlayerController { Seat: 0, ChildMode: false } p ? p : null;
    /// <summary>Wet clothes (a foe's Aqua, your own with Rain Child), rain, or standing in water.</summary>
    public static bool Soaked(PlayerController p) => p.Afflictions.Wet || WeatherHooks.Raining || p.IsInsideTree() && ElementWorld.Grid.At(p.GlobalPosition) is { } c && (c.Now is Surface.Water || c.Wet > 0f);
    static bool TwoWeapons(PlayerController p) => p.Combat?.DualWield == true;
    static EnemyAI FoeOf(Node n) { for (; n != null; n = n.GetParent()) if (n is EnemyAI e) return e; return null; }
    /// <summary>A foe that hasn't noticed anyone.</summary>
    public static bool Unaware(EnemyAI e) => e != null && !e.Sense.Sees && e.Sense.Awareness < Constants.PerkUnawareBelow;

    static List<StatusHost> FoesNear(Vector3 at, float r, StatusHost not = null) => StatusHost.All.Where(h => h != not && GodotObject.IsInstanceValid(h)
        && h.IsInsideTree() && h.Living && !h.IsAlly && h.Body is not PlayerController && HealthComponent.FindOn(h.Body) is { IsDead: false }
        && h.Body.GlobalPosition.DistanceTo(at) <= r).ToList();
    static Node WorldOf(Node3D n) => n.GetTree().CurrentScene ?? n.GetParent();
    static void Show(Node3D at, string text, Polarity p) => DamageNumber.SpawnText(WorldOf(at), at.GlobalPosition + Vector3.Up * 2.3f, text, PolarityVisuals.Color(p));

    /// <summary>Forgets everything running (a new body, tests).</summary>
    public static void Reset()
    {
        Thread = 0; UnseenT = 0f; StandFastSpent = StandFastReady = false; Bursts = 0; _notes.Clear(); _bursts.Clear();
        _threadT = _stillFor = _stillCastT = _thirdT = _loudT = _calmT = _dodgeT = _waterT = 0f; _echo = 0; _dodges = -1;
    }

    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        StanceCombat.TargetMult = TargetMult;
        StanceCombat.NoFront = (c, n) => Me(c.Wielder) != null && Has("dawnlight.no_shadow") && StatusHost.FindOn(n) is { IsAlly: false } h && (h.Has(StatusIds.Dazzled) || h.Has(StatusIds.Revealed));
        StanceCombat.Landed += OnLanded;
        HealthComponent.LastWord = LastWord;
        HealthComponent.HealMult = h => Me(h.GetParent()) != null && Has("dawnlight.martyrs_lamp") ? Constants.PerkLampHeal : 1f;
        HealthComponent.Overhealed += (h, spare) => { if (Me(h.GetParent()) is { } p && Has("aqua.overflow")) p.Energy?.Restore(spare * Constants.PerkOverflow * p.Energy.PoolScale); };
        HealthComponent.TakenMult = h => Me(h.GetParent()) is { } p && Has("dual_wield.blood_tempo") && TwoWeapons(p) ? Constants.PerkTempoTaken : 1f;
        HealthComponent.Striking += (h, source) => { if (Me(source) != null) _caughtOut = FoeOf(h.GetParent()) is { } e && Unaware(e) ? e.GetInstanceId() : 0; };   // the blow itself wakes it: ask before
        HealthComponent.AnyDamage += OnDamage;
        HealthComponent.AnyDeath += OnDeath;
        RemirisEnergy.PowerCostMult = PowerCostMult;
        RemirisEnergy.OtherPrice = FeverPrice;
        RemirisEnergy.PayOther = (e, _, cost) => { if (e.GetParent() is PlayerController p) p.Health.SetCurrent(p.Health.Current - FeverHealth(cost)); };
        RemirisEnergy.CastPaid += OnCastPaid;
        PowerSync.KeepsMark = p => Me(p) != null && Has("dual_wield.twin_marks") && TwoWeapons(p);
        PowerSync.Struck += OnSyncStruck;
        EnemyAI.GuardBroke += OnGuardBroke;
        EnemyAI.AmbushBonus = p => Me(p) != null && Has("stealth.first_blood") ? Constants.PerkFirstBlood : 1f;   // on top of the ambush every player has
        EnemyAI.Ambushed += (foe, _) => { if (Has("stealth.first_blood") && foe.Target?.Body is PlayerController { Seat: 0 }) Show(foe, "FIRST BLOOD", Polarity.Luminous); };
    }

    // ---------------------------------------------------------------- weapon hits
    static float TargetMult(StanceCombat c, Node n)
    {
        if (Me(c.Wielder) is not { } p) return 1f;
        float m = 1f;
        if (Thread > 0 && Has("loose_grip.red_thread")) m *= 1f + Constants.PerkThreadPerKill * Thread;
        if (Has("loose_grip.glass_edge") && c.Weapon != null && c.Grip == Grip.Loose && !c.DualWield) m *= Constants.PerkGlassEdge;
        if (Has("hoarfrost.glass_winter") && StatusHost.FindOn(n) is { } h && (h.Has(StatusIds.Chilled) || h.Has(StatusIds.Frozen))) m *= Constants.PerkGlassWinter;
        if (StandFastReady) m *= Constants.PerkStandFastHit;
        m *= PolymathMult;
        if (FoeOf(n) is { } foe)
        {
            if (Has("study.know_thy_foe")) m *= 1f + Constants.PerkFoeStudy * Math.Min(Constants.PerkFoeStudyMax, Studied(foe));
        }
        return m;
    }
    public static int Studied(EnemyAI foe) => WorldState.GetInt(FoeStudyKey + foe.Def.Id);
    /// <summary>Polymath: a share for every line of the tree that holds a fruit.</summary>
    public static float PolymathMult => Has("study.polymath") ? 1f + Constants.PerkPolymath * Growth.FruitTaken.Select(id => id[..id.IndexOf('.')]).Distinct().Count() : 1f;

    static void OnLanded(StanceCombat c, Node n, float applied)
    {
        if (Me(c.Wielder) is not { } p || !p.IsInsideTree()) return;
        StandFastReady = false;
        var hp = HealthComponent.FindOn(n); var host = StatusHost.FindOn(n);
        if (host is { IsAlly: true }) return;
        if (c.DualWield)
        {
            if (Has("dual_wield.blood_tempo")) p.Health.Heal(Constants.PerkTempoHeal);
            if (Has("dual_wield.echo_blade") && ++_echo % Constants.PerkEchoEvery == 0) hp?.Damage(applied, p);
        }
        if (Has("pyre.white_heat")) SetAlight(host);
        if (n is not Node3D body) return;
        if (c.CurrentMaulSwing == StanceCombat.MaulSwing.Heavy && c.LastHeavyCharge >= Constants.PerkFullCharge && Has("tight_grip.aftershock"))
        {
            foreach (var h in FoesNear(body.GlobalPosition, Constants.PerkAftershockRadius, host))
            { HealthComponent.FindOn(h.Body)?.Damage(applied * Constants.PerkAftershockShare, p); PowerSync.Rattle(h); }
            PowerSync.Rattle(host);
            PolarityFx.Ripples(WorldOf(body), body.GlobalPosition + Vector3.Up * 0.2f, PolarityVisuals.Color(Polarity.Resonant), Constants.PerkAftershockRadius);
        }
        if (c.CurrentStep.Finisher && Has("draw.gather_in"))
        {
            foreach (var h in FoesNear(p.GlobalPosition, Constants.PerkGatherRadius))
            {
                PowerSync.Grip(h);
                if (h.Body is not RigidBody3D rb || rb.Freeze || (h.Body as EnemyAI)?.HeavyBody == true) continue;   // a Hulk is held, not thrown
                var to = p.GlobalPosition - rb.GlobalPosition; to.Y = 0f;
                if (to.Length() < 1.8f) continue;
                var v = to.Normalized() * Constants.PerkGatherSpeed + Vector3.Up * 2f;
                if (rb is EnemyAI e) e.Hauled(v, Constants.PerkGatherReel); else { rb.Sleeping = false; rb.LinearVelocity = v; }
            }
            PolarityFx.Ripples(WorldOf(p), p.GlobalPosition + Vector3.Up * 0.9f, PolarityVisuals.Color(Polarity.Gravitational), Constants.PerkGatherRadius);
        }
    }

    static void SetAlight(StatusHost h)
    {
        if (h == null || !h.Living || h.IsAlly) return;
        h.Apply(StatusIds.HeatWrite);
        if (!h.Has(StatusIds.Wet)) h.SetTimed(StatusIds.Burn, Math.Max(1, h.Stacks(StatusIds.Burn)), Constants.PerkBurnSeconds);   // a soaked foe only steams dry
    }

    static void OnSyncStruck(PlayerController pc, StatusHost host, string pay, float dmg, int stacks)
    {
        if (pay != "discharge" || Me(pc) is not { } p || !Has("volt.storm_conductor") || host.Body == null) return;
        var hit = FoesNear(host.Body.GlobalPosition, Constants.PerkConductorRadius, host).Where(h => h.Has(StatusIds.Charged)).ToList();
        foreach (var h in hit)
        {
            int n = h.Stacks(StatusIds.Charged);
            h.Remove(StatusIds.Charged);
            HealthComponent.FindOn(h.Body)?.Damage(dmg * Constants.PerkConductorPerStack * n, p, DamageKind.Shock);
            PolarityFx.Arc(WorldOf(h.Body), host.Body.GlobalPosition + Vector3.Up * 1.1f, h.Body.GlobalPosition + Vector3.Up * 1.1f, PolarityVisuals.Color(Polarity.Electrostatic));
        }
        if (hit.Count > 0) Show(host.Body, $"CONDUCTOR x{hit.Count}", Polarity.Electrostatic);
    }

    static void OnGuardBroke(EnemyAI e)
    {
        if (_waving || !Has("thrum.standing_wave") || !e.IsInsideTree()) return;
        _waving = true;
        try
        {
            foreach (var h in FoesNear(e.GlobalPosition, Constants.PerkWaveRadius).Where(h => h.Body != e && h.Has(StatusIds.Detuned)))
                if (h.Body is EnemyAI o && !o.PostureBroken && o.GetNodeOrNull("BossRunner") == null) o.ForceBreak(0f);   // a boss breaks only by its own fight
        }
        finally { _waving = false; }
    }

    // ---------------------------------------------------------------- harm and death
    static void OnDamage(HealthComponent hp, float amount, Node source)
    {
        var body = hp.GetParent();
        if (Me(body) != null) { if (source != null && source != body && Thread > 0) { Thread = 0; Me(body).Post("The red thread is cut."); } return; }
        if (_sharing || Me(source) is not { } p || !Has("draw.shared_weight") || body is not Node3D b || !b.IsInsideTree() || StatusHost.FindOn(body) is not { } host || !PowerSync.Gripped(host)) return;
        _sharing = true;
        try { foreach (var h in FoesNear(b.GlobalPosition, 40f, host).Where(PowerSync.Gripped)) HealthComponent.FindOn(h.Body)?.Damage(amount * Constants.PerkSharedWeight, p); }
        finally { _sharing = false; }
    }

    static void OnDeath(HealthComponent hp, Node source)
    {
        if (hp.GetParent() is not Node3D body || !body.IsInsideTree() || body is PlayerController || StatusHost.FindOn(body) is not { } host || host.IsAlly) return;
        if (host.Has(StatusIds.Burn) && Has("pyre.kindling") && _caster != null) _bursts.Add((body.GlobalPosition, Constants.PerkKindlingBeat));   // whoever dealt the last blow
        if (Me(source) is not { } p) return;
        if (Has("loose_grip.red_thread")) { Thread++; _threadT = Constants.PerkThreadSeconds; Show(body, $"THREAD {Thread}", Polarity.Thermal); }
        if (FoeOf(body) is not { } foe) return;
        if (Has("study.know_thy_foe") && Studied(foe) < Constants.PerkFoeStudyMax) WorldState.Set(FoeStudyKey + foe.Def.Id, Studied(foe) + 1);
        if (Has("stealth.vanish") && _caughtOut == foe.GetInstanceId()) { UnseenT = Math.Max(UnseenT, Constants.PerkVanishSeconds); p.Post("No one saw. You are gone."); }
        if (Has("speech.dread_name") && p.Combat.Phase == CombatPhase.Active && p.Combat.IsFinishing)
            foreach (var h in FoesNear(body.GlobalPosition, Constants.PerkDreadRadius, host))
                if (h.Body is EnemyAI { Kind: EnemyAI.ThrallKind.None, HasPosture: false } c)
                {   // only Cultists have nerves to lose: thralls are mindless and a Warden never runs (Oriid 12/04)
                    var m = Morale.Of(c); m.Add(-100f); m.Fleeing = true; m.BrokenLeft = Math.Max(m.BrokenLeft, Constants.PerkDreadSeconds);
                }
    }

    static bool LastWord(HealthComponent hp, Node source)
    {
        if (StandFastSpent || Me(hp.GetParent()) is not { } p || !Has("guard_parry.stand_fast")) return false;
        StandFastSpent = StandFastReady = true; _calmT = 0f;
        p.Post("You stand fast. Strike.");
        return true;
    }

    /// <summary>Kindling: a burning body bursts.</summary>
    static void Burst(PlayerController p, Vector3 at)
    {
        Bursts++;
        PolarityFx.Burst(WorldOf(p), at + Vector3.Up * 0.8f, Polarity.Thermal, false, Constants.PerkKindlingRadius * 0.6f);
        foreach (var h in FoesNear(at, Constants.PerkKindlingRadius)) { SetAlight(h); HealthComponent.FindOn(h.Body)?.Damage(Constants.PerkKindlingDamage, p, DamageKind.Fire); }   // lit first, so a foe the burst kills bursts too
    }

    // ---------------------------------------------------------------- the player's guard and body (PlayerController asks)
    public static bool NoBlock(PlayerController p) => Me(p) != null && Has("loose_grip.glass_edge") && p.CurrentGrip == Grip.Loose && !p.DualWielding && p.Combat?.Weapon != null;
    public static bool Braced(PlayerController p) => Me(p) != null && Has("tight_grip.overcommit") && (p.Combat.MaulCharging || p.Combat.Phase == CombatPhase.Windup && p.Combat.CurrentMaulSwing == StanceCombat.MaulSwing.Heavy);
    /// <summary>Mirror Guard: a block pays Ramiri or stops nothing.</summary>
    public static bool BlockHolds(PlayerController p) => Me(p) == null || !Has("guard_parry.mirror_guard") || p.Energy.TrySpendEnergy(Constants.PerkMirrorBlock);
    public static void Parried(PlayerController pc, Node source, float damage)
    {
        if (Me(pc) is not { } p) return;
        if (Has("guard_parry.mirror_guard")) p.Energy.Restore(Constants.PerkMirrorGain * p.Energy.PoolScale);
        if (Has("guard_parry.returned_blow") && source is Node3D foe && StatusHost.FindOn(foe) is not { IsAlly: true })
        {
            HealthComponent.FindOn(foe)?.Damage(damage * Constants.PerkReturnedBlow, p);
            if (foe.IsInsideTree()) Show(foe, "RETURNED", Polarity.Resonant);
        }
    }
    /// <summary>Hidden from every foe's eyes for now (Vanish, White Out). They search where they last saw you.</summary>
    public static bool Unseen(PlayerController p) => UnseenT > 0f && Me(p) != null;
    public static float Noise(PlayerController p, float n)
    {
        if (Me(p) == null) return n;
        if (_loudT > 0f) return Math.Max(n, Constants.PerkLoudRadius);
        return n > 0f && Has("aqua.rain_child") && Soaked(p) ? 0f : n;
    }
    public static float NoticeMult() => _stillFor >= Constants.PerkStillSeconds ? Constants.PerkStillNotice : 1f;
    /// <summary>Open Hand: this weave lands on the string's last hit.</summary>
    public static bool FreeWeave(PlayerController p) => Me(p) != null && Has("loose_grip.open_hand") && p.Combat.NextIsLast;

    // ---------------------------------------------------------------- casts
    /// <summary>What every power costs (streams, weaves and Embodiment too).</summary>
    public static float CostMult(RemirisEnergy e) => Has("aqua.rain_child") && Me(e.GetParent()) is { } p ? (Soaked(p) ? Constants.PerkSoakedCost : Constants.PerkDryCost) : 1f;
    static bool ThirdNote(Polarity p) => _notes.Count == 2 && !_notes.Contains(p) && Has("thrum.third_note");
    static float PowerCostMult(RemirisEnergy e, Polarity p)
    {
        if (Me(e.GetParent()) == null) return 1f;
        if (ThirdNote(p)) return 0f;
        float m = 1f;
        if (p is Polarity.Kinetic or Polarity.Aqua && Has("pyre.white_heat")) m *= Constants.PerkOpposedCost;
        if (p == Polarity.Thermal && Has("hoarfrost.glass_winter")) m *= Constants.PerkOpposedCost;
        return m;
    }
    /// <summary>Fever's price reads the cast's plain cost, so what other perks do to Pyre's Ramiri price never reaches it.
    /// That is on purpose: Fever is the way round Glass Winter.</summary>
    static float FeverHealth(float cost) => ThirdNote(Polarity.Thermal) ? 0f : cost * Constants.PerkFeverHealth;
    static string FeverPrice(RemirisEnergy e, Polarity p, float cost)
    {
        if (p != Polarity.Thermal || Me(e.GetParent()) is not { } pc || !Has("pyre.fever")) return null;
        return pc.Health.Current - FeverHealth(cost) >= 1f ? "" : "The fever has nothing left to burn.";
    }
    static void OnCastPaid(RemirisEnergy e, Polarity p)
    {
        if (Me(e.GetParent()) is not { } pc) return;
        if (_stillFor >= Constants.PerkStillSeconds) { _stillCastT = Constants.PerkCastWindow; _stillFor = 0f; }
        if (ThirdNote(p)) { _thirdT = Constants.PerkCastWindow; _notes.Clear(); pc.Post("Third note!"); }
        else { _notes.Remove(p); _notes.Add(p); if (_notes.Count > 2) _notes.RemoveAt(0); }
        if (Has("thrum.loud_soul")) _loudT = Constants.PerkLoudSeconds;
        if (p == Polarity.Luminous && Has("dawnlight.white_out")) _white = true;   // the beam and the step pay but raise no OnCast
        if (p == Polarity.Aqua && Has("aqua.rain_child")) pc.Afflictions.Soak(Constants.PerkSoakSeconds);
    }
    public static float PowerMult(PolarityCaster c)
    {
        if (Me(c.GetParent()) is not { } p) return 1f;
        float m = PolymathMult;
        if (_stillCastT > 0f) m *= Constants.PerkStillCast;
        if (_thirdT > 0f) m *= Constants.PerkThirdNote;
        if (Has("dawnlight.martyrs_lamp") && p.Health != null) m *= 1f + Constants.PerkLampMax * (1f - Mathf.Clamp(p.Health.Current / Math.Max(1f, p.Health.MaxHealth), 0f, 1f));
        return m;
    }
    static void OnCast(Polarity pol, float charge, Vector3 end, Vector3 normal, bool hit)
    {
        if (_caster == null || !GodotObject.IsInstanceValid(_caster) || Me(_caster.GetParent()) is not { } p) return;
        if (Has("thrum.loud_soul")) _loudT = Constants.PerkLoudSeconds;
        if (pol == Polarity.Luminous && Has("dawnlight.white_out")) { _whiteAt = end; _white = true; }
    }
    static bool _white; static Vector3? _whiteAt; static int _teleports;
    /// <summary>White Out, the frame after a Dawnlight cast: where its beam ended, or where its step put you.</summary>
    static void WhiteOut(PlayerController p)
    {
        _white = false;
        var at = p.Movement.TeleportCount != _teleports ? p.GlobalPosition : _whiteAt ?? p.Caster.LastHitPoint;
        _whiteAt = null;
        foreach (var h in FoesNear(at, Constants.PerkWhiteOutRadius)) h.Apply(StatusIds.Dazzled);
        UnseenT = Math.Max(UnseenT, Constants.PerkWhiteOutSeconds);
    }

    // ---------------------------------------------------------------- every frame (SystemsBoot)
    static void Down(ref float t, float d) { if (t > 0f) t = Math.Max(0f, t - d); }
    public static void Tick(float d)
    {
        if (Growth.FruitTaken.Length == 0) return;   // nothing taken, nothing to run
        PlayerController p = null;
        if (_caster != null && GodotObject.IsInstanceValid(_caster) && _caster.GetParent() is PlayerController had && had.IsInsideTree()) p = had;
        else if (Engine.GetMainLoop() is SceneTree tree)
            foreach (var n in tree.GetNodesInGroup("player")) if (n is PlayerController { Seat: 0 } q && GodotObject.IsInstanceValid(q) && q.Caster != null) { p = q; break; }
        if (p == null) return;
        if (p.Caster != _caster)
        {   // a new body: wire its casts once and start clean
            _caster = p.Caster; Reset();
            if (_wired.Add(_caster.GetInstanceId())) _caster.OnCast += OnCast;
        }
        if (Me(p) == null) return;
        if (_threadT > 0f) { _threadT -= d; if (_threadT <= 0f) Thread = 0; }
        if (UnseenT > 0f) UnseenT = Math.Max(0f, UnseenT - d);
        Down(ref _stillCastT, d); Down(ref _thirdT, d); Down(ref _loudT, d);
        _stillFor = Has("hoarfrost.still_heart") && p.Movement.HorizontalSpeed < 0.3f && p.IsOnFloor() ? _stillFor + d : 0f;
        _calmT = p.InCombat ? 0f : _calmT + d;
        if (_calmT >= Constants.PerkFightGap) StandFastSpent = StandFastReady = false;
        DodgeTick(p, d);
        if (_white) WhiteOut(p);
        _teleports = p.Movement.TeleportCount;
        for (int i = _bursts.Count - 1; i >= 0; i--)
        {
            var b = _bursts[i]; b.t -= d;
            if (b.t > 0f) { _bursts[i] = b; continue; }
            _bursts.RemoveAt(i); Burst(p, b.at);
        }
        _waterT -= d;
        if (_waterT <= 0f) { _waterT = 0.2f; if (Has("aqua.one_water")) ShareMarks(p); }
    }

    static readonly HashSet<ulong> _brushed = new();
    static void DodgeTick(PlayerController p, float d)
    {
        int n = p.Movement.Dodges;
        if (_dodges >= 0 && n != _dodges)
        {
            _dodgeT = Constants.DodgeTime + 0.1f; _brushed.Clear();
            if (Has("hoarfrost.cold_trail")) HeatWave.SpawnCold(WorldOf(p), p.GlobalPosition, Constants.PerkColdTrailRadius).Life = Constants.PerkColdTrailSeconds;
        }
        _dodges = n;
        if (_dodgeT <= 0f) return;
        _dodgeT -= d;
        if (!Has("volt.live_wire")) return;
        foreach (var h in FoesNear(p.GlobalPosition, Constants.PerkLiveWireReach)) if (_brushed.Add(h.GetInstanceId())) h.Apply(StatusIds.Charged);
    }

    static readonly string[] SharedMarks = { StatusIds.Charged, StatusIds.Chilled, StatusIds.Dazzled, StatusIds.Detuned };
    /// <summary>One Water: a mark passes between soaked foes with only the time it has left, so sharing never makes one last
    /// longer; but a foe whose mark was spent takes it back from a neighbour that still holds it.</summary>
    static void ShareMarks(PlayerController p)
    {
        var wet = FoesNear(p.GlobalPosition, 40f).Where(h => h.Has(StatusIds.Wet)).ToList();
        if (wet.Count < 2) return;
        foreach (var id in SharedMarks)
        {
            var from = wet.Where(h => h.Active.TryGetValue(id, out var e) && !e.Permanent && e.Remaining > 0.1f).ToList();
            if (from.Count == 0) continue;
            foreach (var to in wet)
            {
                if (to.Has(id)) continue;
                var near = from.FirstOrDefault(f => f.Body.GlobalPosition.DistanceTo(to.Body.GlobalPosition) <= Constants.PerkOneWaterRadius);
                if (near != null) to.SetTimed(id, near.Stacks(id), near.Active[id].Remaining);
            }
        }
    }
}
