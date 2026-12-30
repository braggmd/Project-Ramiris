using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Player;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Story;

/// <summary>v9 AI (12/04, DRAFT - Claude): the companion's head, on top of the combat thread's roles (CompanionCombat).
///  * Honour: while a Warden talks or duels the player in an honour duel, the companion never touches it or its pack
///    (a companion blow ends the duel and rallies the pack, EnemyAIElite). It stands off on the player's side of the
///    ring and says so once. A spared Warden walking off (Leaving) and routed Pack Hunters are let go.
///  * Targets: the role's pick (CompanionCombat.RolePick), held for a moment so it does not flicker; a foe winding up on
///    the player close by comes first (Wade parries those already).
///  * Place: out of the fight, a slot beside and a little behind the player; in it, never in the player's swing cone
///    (Wade excepted: he is the wall), never on fire, live water or steam, never more than CompanionSight from the player.
///  * Set-ups (magic thread's ElementSense.Exploits): Rhen's Volt springs a wet pack or a pool foes stand in (never with
///    the player in the same water); Kaelin's Thrum drops a cracked span on foes or shoves one on ice. Saiya and Wade
///    (no powers) call a span or crystal over the foe; the player's own set-ups (wet/Volt, dry fuel/Pyre, frozen, metal)
///    are the story thread's v2 callouts (CompanionCombatCallouts.WatchV2), one owner per call.
///  * Tandem: marks go on the player's lock target when there is one, and "tandem ready" is only called when the player
///    has the energy for a weave art.
/// Lines: data/text/companion_combat.json, plus data/text/companion_tactics.json for the new calls (Wade's are gestures).</summary>
public partial class CompanionCombat
{
    public int StandOffs { get; private set; }
    public int SetupsSprung { get; private set; }
    public int SetupCalls { get; private set; }
    public int TargetSwitches { get; private set; }
    public string LastSetup { get; private set; } = "";
    public bool StandingOff { get; private set; }
    float _holdT, _setupCd = 2f, _callCd, _scanCd;
    bool _standSaid;

    // ------------------------------------------------------------------ honour and who may be struck
    /// <summary>A Warden in an honour duel (or its talk) with the player near: it and its pack are not ours to strike.</summary>
    public static EnemyAI DuelNear(Node3D at)
    {
        if (at == null || !at.IsInsideTree()) return null;
        foreach (var n in at.GetTree().GetNodesInGroup("enemy"))
            if (n is EnemyAI w && IsInstanceValid(w) && w.Kind == EnemyAI.ThrallKind.Warden && w.HonourDuel && (w.Dueling || w.Talking)
                && !w.Health.IsDead && Flat(w.GlobalPosition - at.GlobalPosition).Length() <= Constants.CompanionSight * 1.5f)
                return w;
        return null;
    }

    /// <summary>Foes the companion leaves alone: the duel's Warden and pack, a spared Warden leaving with its pack, routed hunters.</summary>
    public bool Excluded(EnemyAI e)
    {
        if (Squads.IsRouted(e)) return true;
        var w = e.Kind == EnemyAI.ThrallKind.Warden ? e : e.Lead as EnemyAI ?? Morale.Of(e).Warden;
        if (w == null || !IsInstanceValid(w) || w.Kind != EnemyAI.ThrallKind.Warden) return false;
        if (w.Leaving) return true;
        return w.HonourDuel && (w.Dueling || w.Talking);
    }

    /// <summary>No target and a duel on: stand off on the player's side of the ring, facing it. True while standing off.</summary>
    bool StandOffTick(PlayerController p, float d)
    {
        var w = DuelNear(p);
        StandingOff = w != null;
        if (w == null) { _standSaid = false; return false; }
        if (!_standSaid) { _standSaid = true; StandOffs++; }
        // one voice for the duel: the story thread's v2 events (Foes() leaves the duel out, so WatchV2 never sees it)
        _wardensSeen.Add(w);
        if (w.Talking && _challenged.Add(w)) { if (CombatBarks.Callout(Who, "warden_challenge", Me)) LastCallout = "warden_challenge"; }
        else if (w.Dueling && !SayOnce("warden_duel_hold") && !_saidThisFight.Contains("warden_duel_hold") && !_saidThisFight.Contains("duel_stand_off")) SayOnce("duel_stand_off");
        var mid = (p.GlobalPosition + w.GlobalPosition) * 0.5f;
        var side = Flat(p.GlobalPosition - w.GlobalPosition);
        if (side.LengthSquared() < 0.01f) side = Vector3.Back;
        side = side.Normalized();
        var goal = mid + side * Constants.CompanionStandOff + side.Cross(Vector3.Up) * 2f;
        MoveToward(Clean(goal), d, 1f);
        Face(mid);
        return true;
    }

    // ------------------------------------------------------------------ targets
    /// <summary>The role's pick, held CompanionTargetHold seconds; a foe winding up on the player close by comes first.</summary>
    EnemyAI ChooseTarget(PlayerController p, float d)
    {
        var foes = Foes().ToList();
        if (foes.Count == 0) return null;
        if (Who != "wade")
            foreach (var e in foes)
                if (e.State == AiState.Windup && e.Target?.Body == p && Flat(e.GlobalPosition - Me.GlobalPosition).Length() <= Constants.CompanionThreatReach)
                    return Switch(e);
        _holdT -= d;
        if (Target != null && Live(Target) && foes.Contains(Target) && _holdT > 0f) return Target;
        _holdT = Constants.CompanionTargetHold;
        return Switch(RolePick(foes));
    }

    EnemyAI Switch(EnemyAI e) { if (e != Target && Target != null) TargetSwitches++; return e; }

    // ------------------------------------------------------------------ place
    /// <summary>Where to stand, bent by the rules: out of the player's swing cone, off hazards, inside the leash.</summary>
    Vector3 PlaceGoal(Vector3 goal, PlayerController p)
    {
        var pp = p.GlobalPosition;
        var rel = Flat(goal - pp);
        if (Who != "wade" && rel.Length() < Constants.CompanionSwingClear)
        {
            var fwd = p.FacingForward;
            if (rel.LengthSquared() < 0.01f) rel = -fwd;
            if (rel.Normalized().Dot(fwd) > 0.5f)
            {   // in front of the player, inside their swing: step out to their side
                var sideways = fwd.Cross(Vector3.Up) * (Flat(Me.GlobalPosition - pp).Dot(fwd.Cross(Vector3.Up)) >= 0f ? 1f : -1f);
                goal = (OldPlace ? null : RoundFoe(pp, fwd, sideways)) ?? pp + sideways * Constants.CompanionSwingClear + fwd * 0.5f;
                rel = Flat(goal - pp);
            }
        }
        if (rel.Length() > Constants.CompanionSight) goal = pp + rel.Normalized() * Constants.CompanionSight;
        if (Who == "wade") return Clean(goal);
        var ahead = p.FacingForward;
        return Clean(goal, at => { var r = Flat(at - pp); return r.Length() < Constants.CompanionSwingClear && r.LengthSquared() > 0.01f && r.Normalized().Dot(ahead) > 0.5f; });
    }

    /// <summary>12/30: out of the player's swing and still in reach of the foe, on the side she is on. Stepping out to the player's side
    /// alone left her 3.9 m from a foe 3.7 m in front of them: past her own reach, so she stood there and never struck.</summary>
    /// <summary>Party bot only (Debug/FightBotParty.cs): stand where she stood before that, to compare.</summary>
    internal static bool OldPlace;
    Vector3? RoundFoe(Vector3 pp, Vector3 fwd, Vector3 sideways)
    {
        if (Target == null || !IsInstanceValid(Target)) return null;
        var at = Target.GlobalPosition; var near = Flat(pp - at);
        near = near.LengthSquared() > 0.01f ? near.Normalized() : -fwd;
        var across = near.Cross(Vector3.Up); if (across.Dot(sideways) < 0f) across = -across;
        for (int deg = 15; deg <= 180; deg += 15)
        {
            float a = Mathf.DegToRad(deg);
            var spot = at + (near * Mathf.Cos(a) + across * Mathf.Sin(a)) * R.Reach; var rel = Flat(spot - pp);
            if (rel.Length() >= Constants.CompanionSwingClear || rel.LengthSquared() > 0.01f && rel.Normalized().Dot(fwd) <= 0.5f) return spot;
        }
        return null;
    }

    /// <summary>The nearest spot to <paramref name="goal"/> with a little room from fire, live water and steam. r10: a goal
    /// clean by its own cell let her stop a hand short of it, on the burning cell next door. 12/30: stepping straight
    /// away from a spreading fire could put her in the player's swing, so a spot that is <paramref name="bad"/> is passed over
    /// for one further round the fire; with none to be had, the fire still counts for more.</summary>
    static Vector3 Clean(Vector3 goal, System.Func<Vector3, bool> bad = null)
    {
        if (ElementSense.Nearest(goal, HazardRoom) is not { } hz) return goal;
        var away = Flat(goal - hz.at); away = away.LengthSquared() > 0.01f ? away.Normalized() : Vector3.Back;
        if (bad != null)
            foreach (float turn in new[] { 0f, 45f, -45f, 90f, -90f, 135f, -135f })
                for (int r = 1; r <= 3; r++) { var at = goal + away.Rotated(Vector3.Up, Mathf.DegToRad(turn)) * (1.5f * r); if (!bad(at) && ElementSense.Nearest(at, HazardRoom) == null) return at; }
        for (int r = 1; r <= 4; r++) { var at = goal + away * (1.5f * r); if (ElementSense.Nearest(at, HazardRoom) == null) return at; }
        return goal;
    }
    const float HazardRoom = 1.2f;   // from a hazard cell's centre: about half a metre clear of its edge

    /// <summary>Out of a fight: a slot beside and a little behind the player (Wade on the right, the rest on the left).</summary>
    public int SlotYields { get; private set; }

    public Vector3 FollowSlot()
    {
        var p = Player;
        if (p == null || !IsInstanceValid(p)) return Me.GlobalPosition;
        var fwd = p.FacingForward; var right = -fwd.Cross(Vector3.Up);
        float side = Who == "wade" ? 1f : -1f;
        var slot = p.GlobalPosition + right * side * 1.6f - fwd * 1.1f;
        // r8 co-op: the other player standing in her slot: she takes the other side
        foreach (var a in Remiris.Coop.PlayableRoster.All)
            if (a?.Body is PlayerController o && o != p && IsInstanceValid(o) && Flat(o.GlobalPosition - slot).Length() < 1.4f)
            { slot = p.GlobalPosition - right * side * 1.6f - fwd * 1.1f; SlotYields++; break; }
        return Clean(slot);
    }

    void MoveToward(Vector3 goal, float d, float speedMult)
    {
        var me = Me.GlobalPosition;
        var to = Flat(goal - me);
        if (to.Length() <= 0.15f) return;
        var step = to.Normalized() * Mathf.Min(to.Length(), Constants.CompanionSpeed * speedMult * d);
        Me.GlobalPosition = new Vector3(me.X + step.X, Mathf.Lerp(me.Y, goal.Y, Mathf.Min(1f, d * 6f)), me.Z + step.Z);
    }

    void Face(Vector3 at)
    {
        var face = Flat(at - Me.GlobalPosition);
        if (face.LengthSquared() > 0.01f) Me.LookAt(Me.GlobalPosition + face.Normalized(), Vector3.Up);
    }

    // ------------------------------------------------------------------ set-ups
    /// <summary>Every CompanionSetupEvery: spring a set-up the world offers (Rhen, Kaelin), or call one for the player.</summary>
    void SetupTick(PlayerController p, float d)
    {
        _setupCd -= d; _callCd -= d; _scanCd -= d;
        bool spring = _setupCd <= 0f && Who is "rhen" or "kaelin", calls = _callCd <= 0f && Who is "saiya" or "wade";
        if (!spring && !calls || Target == null || _scanCd > 0f) return;
        _scanCd = 0.5f;
        var foes = Foes().ToList();
        foreach (var t in foes.OrderBy(e => e == Target ? 0 : 1).Take(4))
        {
            var host = StatusHost.FindOn(t);
            foreach (var x in ElementSense.Exploits(t.GlobalPosition, 6f, host))
            {
                if (spring && Who == "rhen" && x.Kind == "shock_water" && !PlayerInWater(p, x.At))
                {
                    int caught = foes.Count(o => Flat(o.GlobalPosition - x.At).Length() <= Constants.CompanionShockReach);
                    if (caught < 2 && t != Target) continue;
                    ElementWorld.ApplyElementAt(x.At, Polarity.Electrostatic, 1f, Constants.CompanionShockReach, Me);
                    foreach (var o in foes.Where(o => Flat(o.GlobalPosition - x.At).Length() <= Constants.CompanionShockReach))
                        StatusHost.FindOn(o)?.SetTimed(StatusIds.Stunned, 1, Constants.TandemStunSeconds * 0.5f);
                    Sprung("shock_water", p); return;
                }
                if (spring && Who == "kaelin" && x.Kind is "drop_cracked" or "shove_on_ice")
                {
                    ElementWorld.ApplyElementAt(x.At, Polarity.Resonant, 1.2f, 1.5f, Me);
                    if (x.Kind == "shove_on_ice") { var push = Flat(t.GlobalPosition - Me.GlobalPosition); EnemyAI.TakePosture(t, t.PostureMax * 0.35f, Me, false, push.LengthSquared() > 0.01f ? push.Normalized() * 4f : Vector3.Zero); }
                    Sprung(x.Kind, p); return;
                }
                if (calls)
                {
                    // one owner per call: the story thread's v2 callouts (WatchV2) call wet/Volt, dry fuel or oil/Pyre, frozen
                    // and metal; the head only adds what they don't read: a cracked span or a crystal over the foe
                    if (x.Kind is not ("detonate_crystal" or "drop_cracked" or "drop_burning")) continue;
                    if (!SayOnce("setup_drop")) continue;
                    _callCd = Constants.CompanionSetupCallGap; SetupCalls++; LastSetup = "setup_drop";
                    return;
                }
            }
        }
    }

    void Sprung(string kind, PlayerController p)
    {
        _setupCd = Constants.CompanionSetupEvery; _power = Mathf.Max(_power, 2f);
        SetupsSprung++; LastSetup = kind; Powers++;
        Say("setup_sprung");
    }

    /// <summary>The player stands in the water a shock would run through (never shock them with the pack).</summary>
    static bool PlayerInWater(PlayerController p, Vector3 pool)
        => Flat(p.GlobalPosition - pool).Length() <= Constants.CompanionShockReach + 2f
           && (ElementSense.HazardsAt(p.GlobalPosition) & (ElementSense.Hazards.Wet | ElementSense.Hazards.LiveWater | ElementSense.Hazards.DeepWater)) != 0;

    public static bool PlayerHas(PlayerController p, Polarity power)
        => p?.Caster != null && p.PowersAllowed && (p.Caster.CastPower(Remiris.Field.Hand.Left) == power || p.Caster.CastPower(Remiris.Field.Hand.Right) == power);

    // ------------------------------------------------------------------ tandem
    /// <summary>The player has the energy for a weave art (the tandem's other half).</summary>
    /// <summary>The player can weave right now: the weave window in their string is open (StanceCombat.WeaveOpen, combat 0034)
    /// and they have the energy for it.</summary>
    public static bool PlayerCanWeave(PlayerController p) => p?.Energy != null && p.PowersAllowed && p.Combat != null && p.Combat.WeaveOpen
                                                            && p.Energy.Energy >= p.Energy.PoolCost(Constants.WeaveEnergyCost);

    /// <summary>The player's lock target when it is a live foe in the fight, else the given one.</summary>
    EnemyAI PlayerFocusOr(PlayerController p, EnemyAI fallback)
        => p?.Lock?.Target is EnemyAI e && Live(e) && !Excluded(e) && e.Target != null ? e : fallback;
}
