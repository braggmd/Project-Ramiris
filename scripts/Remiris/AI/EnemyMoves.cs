using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>How a perilous attack must be answered. None = block, parry or dodge. Thrust = it smashes through a block;
/// parry it (a deflect that rocks its posture) or dodge. Sweep = it goes under a block and past a parry: dodge or be out
/// of reach. Grab = only a dodge or distance; a grab that lands holds you a moment.</summary>
public enum Peril { None, Thrust, Sweep, Grab }

/// <summary>One enemy attack. Reach is added to the body's own reach; Lunge drives the body forward during the strike;
/// Chain = quick follow-up strikes without a full recovery; MinRange keeps gap-closers for when there is a gap;
/// Cooldown is per move. A Windup/Strike/Recover of 0 uses the body's own timing (EnemyDef).</summary>
public sealed record FoeMove(string Id, string Name, float Windup, float Strike, float Recover, float ReachAdd, float DmgMult,
    float KnockMult, Peril Peril, float Lunge, int Chain, float MinRange, float Weight, float Cooldown);

/// <summary>
/// v9 combat pass: enemy attack patterns [DRAFT - Claude, PROTOTYPE numbers]. Each fighting family gets a small kit with a
/// readable tell: a pale amber ring and "!" (cream glint at the end) for an ordinary attack; a crimson ring, a white diamond
/// and a sting for a perilous one (art thread's tell kit).
/// Thralls keep their mindless lunge (Oriid: corpse puppets) and are not in the table.
/// Families: cultist (Cult adepts, raiders and the Guard share the body), plated beast, skirler, binder (ape-snake:
/// Coil lash, a Crush, and Bind, a thrown coil that grabs from range; art thread's Enemy Tells Kit v2).
/// </summary>
public static class FoeMoves
{
    public static readonly Dictionary<string, FoeMove[]> Table = new()
    {
        ["cultist"] = new FoeMove[]
        {
            new("slash",    "Slash",          0f,    0f,    0f,    0.0f, 1.0f, 1.0f, Peril.None,   0.0f, 0, 0f,   3f, 0f),
            new("two_cut",  "Two-cut",        0.32f, 0.12f, 0.70f, 0.0f, 0.8f, 0.8f, Peril.None,   0.3f, 1, 0f,   2f, 2.5f),
            new("thrust",   "Lunging thrust", 0.75f, 0.20f, 0.90f, 1.4f, 1.4f, 1.3f, Peril.Thrust, 1.6f, 0, 1.4f, 1.5f, 4f),
            new("leg_sweep","Leg sweep",      0.70f, 0.18f, 0.90f, 0.3f, 1.1f, 0.6f, Peril.Sweep,  0.4f, 0, 0f,   1f, 6f),
        },
        ["beast"] = new FoeMove[]
        {
            new("gore",   "Gore",      0.45f, 0.18f, 0.70f, 0.0f, 1.0f, 1.2f, Peril.None,  0.3f, 0, 0f,   3f, 0f),
            new("toss",   "Head toss", 0.35f, 0.15f, 0.60f, 0.0f, 0.7f, 2.0f, Peril.None,  0.0f, 1, 0f,   1.5f, 3f),
            new("charge", "Charge",    0.90f, 0.35f, 1.10f, 3.0f, 1.6f, 2.2f, Peril.Sweep, 4.0f, 0, 2.5f, 2f, 5f),
        },
        ["skirler"] = new FoeMove[]
        {
            new("nip",  "Nip",  0.20f, 0.10f, 0.45f, 0.0f, 1.0f, 0.5f, Peril.None, 0.2f, 0, 0f,   3f, 0f),
            new("dive", "Dive", 0.45f, 0.20f, 0.80f, 2.2f, 1.3f, 1.0f, Peril.None, 2.6f, 0, 1.6f, 2f, 3f),
            // 12/04 foe counters pass: the wing rake drops from above with a scream (codex: "Look up. Fight under cover.").
            // Perilous sweep: no block or parry, dodge it. Under a roof neither the rake nor the dive can reach you.
            new("rake", "Wing rake", 0.60f, 0.20f, 0.90f, 1.4f, 1.4f, 1.0f, Peril.Sweep, 2.0f, 0, 1.2f, 1.6f, 5f),
        },
        ["binder"] = new FoeMove[]
        {
            // Oriid 12/03 wasp retune, tells per the story thread's codex (vault 18a6711): the wing buffet (amber, blockable);
            // the dive (a whine 0.6 s before; crimson, a perilous grab: it seizes and stings); the sting (the abdomen curls;
            // a perilous thrust that binds and carries venom). It hangs still for each windup, the one moment it stops jinking.
            new("buffet", "Wing buffet", 0.30f, 0.12f, 0.50f, 0.0f, 0.8f, 1.2f,  Peril.None,   0.2f, 1, 0f,   3f,   0f),
            new("dive",   "Dive",        0.60f, 0.20f, 0.80f, 2.4f, 0.6f, -1.5f, Peril.Grab,   3.0f, 0, 1.6f, 1.6f, 5f),
            new("sting",  "Sting",       0.65f, 0.15f, 0.85f, 1.2f, 1.4f, 0.6f,  Peril.Thrust, 2.8f, 0, 1.2f, 2.2f, 3.5f),
        },
        // v9 round 6 wildlife [DRAFT - Claude, PROTOTYPE numbers]. Small game has no kit (it only runs).
        ["wl_deer"] = new FoeMove[]
        {
            new("antler_rake", "Antler rake", 0f,    0f,    0f,    0.0f, 1.0f, 1.4f, Peril.None,  0.3f, 0, 0f,   3f, 0f),
            new("fore_strike", "Fore strike", 0.55f, 0.15f, 0.80f, 0.2f, 1.2f, 1.0f, Peril.None,  0.2f, 1, 0f,   1.5f, 4f),
        },
        ["wl_rat"] = new FoeMove[]
        {   // a swarm: each bite is small, they come from every side; the nest mother's leap is the one to dodge
            new("bite",  "Bite",  0f,    0f,    0f,    0.0f, 1.0f, 0.3f, Peril.None, 0.3f, 1, 0f,   3f, 0f),
            new("leap",  "Leap",  0.40f, 0.20f, 0.60f, 1.2f, 1.4f, 0.6f, Peril.None, 2.0f, 0, 1.4f, 1.5f, 3f),
        },
        ["wl_wolf"] = new FoeMove[]
        {
            new("snap",     "Snap",      0f,    0f,    0f,    0.0f, 1.0f, 0.8f, Peril.None,  0.3f, 1, 0f,   3f, 0f),
            new("leg_bite", "Leg bite",  0.55f, 0.15f, 0.80f, 0.3f, 1.2f, 0.5f, Peril.Sweep, 0.8f, 0, 0f,   1.5f, 5f),
            new("leap",     "Leap",      0.45f, 0.25f, 0.80f, 1.8f, 1.3f, 1.2f, Peril.None,  2.6f, 0, 2.2f, 2f, 3.5f),
        },
        ["wl_boar"] = new FoeMove[]
        {
            new("gore",     "Gore",      0f,    0f,    0f,    0.0f, 1.0f, 1.2f, Peril.None,   0.3f, 0, 0f,   3f, 0f),
            new("tusk_rip", "Tusk rip",  0.40f, 0.12f, 0.70f, 0.0f, 0.8f, 0.8f, Peril.None,   0.2f, 1, 0f,   2f, 3f),
            new("charge",   "Charge",    0.80f, 0.30f, 1.00f, 2.6f, 1.6f, 2.2f, Peril.Thrust, 3.6f, 0, 2.5f, 2f, 5f),
        },
        ["wl_bear"] = new FoeMove[]
        {
            new("swipe",     "Swipe",      0f,    0f,    0f,    0.0f, 1.0f, 1.2f, Peril.None,   0.2f, 0, 0f,   3f, 0f),   // roster pass: no chained second swipe (two in a second took half your health)
            new("rear_slam", "Rear slam",  1.00f, 0.25f, 1.20f, 0.4f, 1.6f, 2.0f, Peril.Thrust, 0.4f, 0, 0f,   1.5f, 5f),
            new("maul",      "Maul",       0.85f, 0.25f, 1.10f, 0.6f, 1.4f, -1.0f, Peril.Grab, 1.2f, 0, 0f,   1.2f, 7f),
            new("bluff",     "Bluff charge", 0.60f, 0.30f, 0.90f, 2.4f, 1.2f, 1.8f, Peril.None, 3.4f, 0, 3f, 1.5f, 6f),
        },
        ["wl_bison"] = new FoeMove[]
        {
            new("horn_hook", "Horn hook", 0f,    0f,    0f,    0.0f, 1.0f, 1.6f, Peril.None,  0.3f, 0, 0f,   3f, 0f),
            new("trample",   "Trample",   0.90f, 0.35f, 1.10f, 3.0f, 1.6f, 2.4f, Peril.Sweep, 4.4f, 0, 3f,   2f, 6f),
        },
        ["wl_thunderhoof"] = new FoeMove[]
        {
            new("horn_hook", "Horn hook",    0f,    0f,    0f,    0.0f, 1.0f, 1.6f, Peril.None,   0.3f, 0, 0f,   3f, 0f),
            new("stomp",     "Storm stomp",  0.85f, 0.20f, 1.00f, 0.6f, 1.3f, 1.4f, Peril.Thrust, 0.0f, 0, 0f,   1.5f, 5f),
            new("trample",   "Storm charge", 0.90f, 0.35f, 1.10f, 3.0f, 1.7f, 2.4f, Peril.Sweep,  4.6f, 0, 3f,   2f, 6f),
        },
        ["wl_windstrider"] = new FoeMove[]
        {
            new("hoof_kick",   "Hoof kick",   0f,    0f,    0f,    0.0f, 1.0f, 1.4f, Peril.None,   0.2f, 1, 0f,   3f, 0f),
            new("rear_strike", "Rear strike", 0.90f, 0.22f, 1.00f, 0.4f, 1.6f, 1.8f, Peril.Thrust, 0.3f, 0, 0f,   1.5f, 5f),
            new("gale_pass",   "Gale pass",   0.70f, 0.30f, 1.00f, 3.4f, 1.3f, 2.0f, Peril.Sweep,  5.0f, 0, 3f,   2f, 5f),
        },
    };

    public static FoeMove[] For(EnemyDef d) => d != null && Table.TryGetValue(d.Id, out var m) ? m : null;
    public static float LongestReach(EnemyDef d) => LongestReach(d, For(d));
    public static float LongestReach(EnemyDef d, FoeMove[] kit) => (kit?.Max(m => m.ReachAdd + m.Lunge * 0.6f) ?? 0f) + (d?.AttackReach ?? 0f);
}

public partial class EnemyAI
{
    public FoeMove CurMove { get; private set; }
    public Peril CurrentPeril => BossPeril != Peril.None ? BossPeril : State is AiState.Windup or AiState.Strike && CurMove != null ? CurMove.Peril : Peril.None;
    /// <summary>Set by a boss's fight moves (Story/BossMovesFight.cs) while a perilous move winds up and lands.</summary>
    public Peril BossPeril;
    /// <summary>Set by a boss's fight moves while an unblockable move winds up and lands: the tell shows as perilous.</summary>
    public bool BossUnblockable;
    /// <summary>Set by a boss's fight moves through a windup: seconds left and the whole windup, so the body's ring shows it.</summary>
    public float BossTellLeft, BossTellTotal;
    public int PerilousStarted { get; private set; }
    public int ChainsStarted { get; private set; }
    public int Punishes { get; private set; }
    public readonly Dictionary<string, int> MovesUsed = new();
    readonly Dictionary<string, float> _moveCd = new();
    int _chainLeft;
    bool _chaining;
    float _punishCd;

    /// <summary>Tests: the next windup uses this move.</summary>
    public string ForceMoveId;
    public FoeMove DebugPickMove() => PickMove();
    public void DebugClearMoveCooldowns() => _moveCd.Clear();
    public float DebugFlankTangent() => Target?.Body == null ? 0f : FlankTangent(Target.Body.GlobalPosition);
    public bool DebugPunishOpening() => PunishOpening();

    /// <summary>Choose the move for a new windup (null for thralls and foes without a kit). Weighted pick among moves off
    /// cooldown whose reach fits; a player who turtles behind a block draws perilous moves, a player out of plain reach
    /// draws the gap-closers.</summary>
    FoeMove PickMove()
    {
        var kit = KitNow;
        if (kit == null || Target?.Body == null) return null;
        if (ForceMoveId != null) { var f = kit.FirstOrDefault(m => m.Id == ForceMoveId); ForceMoveId = null; if (f != null) return f; }
        float r = Flat(Target.Body.GlobalPosition - GlobalPosition).Length();
        bool turtling = Target.Body is Remiris.Player.PlayerController p && p.IsBlocking && p.BlockHeldFor >= Constants.FoeAntiTurtleSeconds;
        var options = kit.Where(m => (!_moveCd.TryGetValue(m.Id, out var c) || c <= 0f) && r >= m.MinRange && (MoveWeight?.Invoke(m) ?? 1f) > 0f
                                     && r <= Def.AttackReach + m.ReachAdd + m.Lunge * 0.6f + 0.3f).ToList();
        if (options.Count == 0) return kit.FirstOrDefault(m => (MoveWeight?.Invoke(m) ?? 1f) > 0f) ?? kit[0];
        float W(FoeMove m) => m.Weight * (MoveWeight?.Invoke(m) ?? 1f) * (turtling && m.Peril != Peril.None ? 4f : 1f) * (r > Def.AttackReach + 0.2f && m.MinRange > 0f ? 3f : 1f)
                              * WoundWeight(m) * StyleWeight(m);   // combat overhaul: a hobbled foe stops lunging, a weakened arm stops gambling on big blows
        float total = options.Sum(W), roll = _rng.Randf() * total;
        foreach (var m in options) { roll -= W(m); if (roll <= 0f) return m; }
        return options[^1];
    }

    /// <summary>Called on entering Windup: picks the move (or keeps it for a chained follow-up) and returns the windup time.</summary>
    float BeginMoveWindup(float fallback)
    {
        if (_chaining) { _chaining = false; ChainsStarted++; Remiris.Audio.AudioHooks.Play("tell_chain", GlobalPosition); return Constants.FoeChainWindup; }
        CurMove = PickMove();
        if (CurMove == null) return Mathf.Max(Constants.FoeTellMin, fallback);   // roster pass 12/04: no tell shorter than a reaction
        _chainLeft = CurMove.Chain;
        _moveCd[CurMove.Id] = CurMove.Cooldown;
        MovesUsed[CurMove.Id] = MovesUsed.TryGetValue(CurMove.Id, out var n) ? n + 1 : 1;
        if (CurMove.Peril != Peril.None)
        {
            PerilousStarted++;
            Remiris.Audio.AudioHooks.Play(Remiris.Audio.SoundPass.PerilId(CurMove.Peril), GlobalPosition);   // audio thread: the perilous tell has its own horn
            Remiris.Core.CombatAssists.PerilousStarted(this);   // v9 round 5: slow-on-perilous and rumble assists
        }
        return Mathf.Max(CurMove.Peril != Peril.None ? Constants.FoePerilTellMin : Constants.FoeTellMin, CurMove.Windup > 0f ? CurMove.Windup : fallback);
    }

    float StrikeTimeNow => CurMove is { Strike: > 0f } m ? m.Strike : Def.StrikeTime;
    float RecoverTimeNow => (CurMove is { Recover: > 0f } m ? m.Recover : Def.RecoverTime) * (MoveRecoverScale?.Invoke(CurMove) ?? 1f);
    float WindupTimeNow => Mathf.Max(CurMove is { Peril: not Peril.None } ? Remiris.Shared.Constants.FoePerilTellMin : Remiris.Shared.Constants.FoeTellMin,   // roster pass 12/04: no tell shorter than a reaction
        CurMove is { Windup: > 0f } m ? m.Windup : Def.WindupTime) * Remiris.Core.CombatAssists.LeadMult * (Raging ? Remiris.Shared.Constants.WardenRageWindupMult : 1f);
    float ReachNow => Def.AttackReach + (CurMove?.ReachAdd ?? 0f) + (CurMove?.Lunge ?? 0f) * 0.6f;

    /// <summary>On entering Strike: a lunging move drives the body forward through the strike.</summary>
    void BeginMoveStrike()
    {
        if (CurMove == null || CurMove.Lunge <= 0f || Leapt) return;   // 12/31: a body that came in before the blow does not travel again
        var f = Forward; f.Y = 0f;
        float v = CurMove.Lunge / Mathf.Max(0.05f, CurMove.Strike);
        LinearVelocity = new Vector3(f.X * v, LinearVelocity.Y, f.Z * v);
        _lastSet = new Vector3(f.X * v, 0f, f.Z * v);   // its own lunge is not a shove (no self-stagger)
    }

    /// <summary>At the end of a strike: true = go straight into a quick follow-up instead of recovering.</summary>
    bool ChainOn()
    {
        if (CurMove == null || _chainLeft <= 0 || Target?.Body == null) return false;
        _chainLeft--; _chaining = true;
        return true;
    }

    void MovesTick(float d)
    {
        foreach (var k in _moveCd.Keys.ToList()) _moveCd[k] = Mathf.Max(0f, _moveCd[k] - d);
        if (_punishCd > 0f) _punishCd -= d;
    }

    /// <summary>Group behaviour: a circling foe spreads round the target with the others so they come from several sides.
    /// Returns the tangent sign to walk toward this foe's slot (0 = in its slot, hold).</summary>
    float FlankTangent(Vector3 targetPos)
    {
        if (Squads.TangentFor(this, targetPos, out float squadSign)) return squadSign;   // v9 AI 12/04: a led squad's slot first
        if (Def.IsThrall || !IsInsideTree()) return _circleDir;
        var ring = GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>()
            .Where(e => IsInstanceValid(e) && !e.Def.IsThrall && e.Target == Target && e.State is AiState.Circle or AiState.Approach or AiState.Windup or AiState.Strike or AiState.Recover)
            .OrderBy(e => e.GetInstanceId()).ToList();
        int n = ring.Count, i = ring.IndexOf(this);
        if (n < 2 || i < 0) return _circleDir;
        var me = Flat(GlobalPosition - targetPos);
        float anchor = Mathf.Atan2(Flat(ring[0].GlobalPosition - targetPos).X, Flat(ring[0].GlobalPosition - targetPos).Z);
        float want = anchor + Mathf.Tau * i / n, have = Mathf.Atan2(me.X, me.Z);
        float diff = Mathf.Wrap(want - have, -Mathf.Pi, Mathf.Pi);
        if (Mathf.Abs(diff) < 0.25f) return 0f;
        return diff > 0f ? 1f : -1f;
    }

    /// <summary>Group behaviour: a foe close by jumps on an opening (the player healing or caught recovering from a
    /// whiff) even if its own timer has not run out. Not thralls: they do not read openings.</summary>
    bool PunishOpening()
    {
        if (Def.IsThrall || _punishCd > 0f || Target?.Body is not Remiris.Player.PlayerController p) return false;
        bool open = p.HealCommitting || p.Combat.Phase == CombatPhase.Recover && p.Combat.LastResult == "Whiff";
        if (!open) return false;
        float r = Flat(p.GlobalPosition - GlobalPosition).Length();
        if (r > Def.EngageRange) return false;
        _punishCd = Constants.FoePunishCooldown; Punishes++;
        return true;
    }
}
