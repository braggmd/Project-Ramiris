using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>v9 combat round 2: enemies fight back. Per-family attack kits with tells, perilous attacks (thrust, sweep,
/// grab), chains, flanking and punishing openings. Thralls stay mindless. Tag: foemoves.</summary>
public partial class CoreLoopTest
{
    async Task FoeMoveTests()
    {
        ReleaseAll();
        var at = new Vector3(-40f, 0.05f, 40f);
        await Place(at, 0f, 10);
        P.CombatOverride = () => true;
        P.Health.SetCurrent(P.Health.MaxHealth);

        // ---- the data: each fighting family has its own kit, at least one perilous move, and no shared ids
        var fams = new[] { "cultist", "beast", "skirler", "binder" };
        bool kits = fams.All(f => FoeMoves.Table.TryGetValue(f, out var k) && k.Length >= 2 && k.Select(m => m.Id).Distinct().Count() == k.Length);
        bool perils = fams.Where(f => f != "skirler").All(f => FoeMoves.Table[f].Any(m => m.Peril != Peril.None));
        bool kinds = FoeMoves.Table.Values.SelectMany(k => k).Select(m => m.Peril).Distinct().Count() == 4;
        bool noThrall = FoeMoves.Table.Keys.All(k => !k.StartsWith("thrall"));
        Check(kits && perils && kinds && noThrall,
            "foemoves every fighting family has its own attack kit; cultist, beast and binder carry perilous moves of all three kinds; thralls have no kit",
            $"kits={kits} perils={perils} kinds={kinds} noThrall={noThrall}", "foemoves");

        var foe = EnemyAI.Spawn(_main, "cultist", at + new Vector3(0f, 0.05f, -1.4f), 0f);
        foe.PostureOverride = true;   // v10 RAM-12: fodder has no bar; this checks the elite meter
        await Frames(3);
        foe.Target = P;
        float Hp() => P.Health.Current;
        Vector3 dir = (P.GlobalPosition - foe.GlobalPosition).Normalized();

        async Task Wind(EnemyAI e, string id) { e.ForceMoveId = id; e.Enter(AiState.Windup); await Frame(); }

        // ---- a perilous thrust smashes through a block, but a parry deflects it and rocks its posture
        await Wind(foe, "thrust");
        bool thrustTell = foe.CurrentPeril == Peril.Thrust && foe.CurMove?.Id == "thrust";
        int bf0 = P.PerilBlockFails; float hp0 = Hp();
        P.DebugGuard(true, false); P.TakeHit(10f, dir, foe);
        bool smashed = P.PerilBlockFails == bf0 + 1 && Hp() < hp0 - 5f;
        P.Health.SetCurrent(P.Health.MaxHealth);
        await Wind(foe, "thrust");
        int df0 = P.Deflects; float post0 = foe.Posture; hp0 = Hp();
        P.DebugGuard(true, true); P.TakeHit(10f, dir, foe);
        bool deflected = P.Deflects == df0 + 1 && foe.Posture > post0 + 1f && Mathf.IsEqualApprox(Hp(), hp0);
        Check(thrustTell && smashed && deflected,
            "foemoves a lunging thrust is perilous: blocking it fails (it smashes through), parrying it is a DEFLECT that rocks the foe's posture",
            $"tell={thrustTell} smashed={smashed} deflected={deflected} posture={post0:0}->{foe.Posture:0}", "foemoves");

        // ---- a leg sweep goes past a parry and under a block; an ordinary slash is still blocked
        P.Health.SetCurrent(P.Health.MaxHealth);
        foe.Enter(AiState.Recover); await Frame();
        await Wind(foe, "leg_sweep");
        int pf0 = P.PerilParryFails; hp0 = Hp();
        P.DebugGuard(true, true); P.TakeHit(10f, dir, foe);
        bool sweptParry = P.PerilParryFails == pf0 + 1 && Hp() < hp0 - 5f;
        await Wind(foe, "slash");
        int gb0 = P.GuardBlocks; bf0 = P.PerilBlockFails;
        P.DebugGuard(true, false); P.TakeHit(10f, dir, foe);
        bool slashBlocked = foe.CurrentPeril == Peril.None && P.GuardBlocks == gb0 + 1 && P.PerilBlockFails == bf0;
        Check(sweptParry && slashBlocked,
            "foemoves a leg sweep cannot be parried (dodge it), while an ordinary slash is still blocked",
            $"sweptParry={sweptParry} slashBlocked={slashBlocked}", "foemoves");

        // ---- a binder's seize: a grab that lands holds the player
        P.Health.SetCurrent(P.Health.MaxHealth);
        var binder = EnemyAI.Spawn(_main, "binder", at + new Vector3(1.4f, 0.05f, 0f), 0f);
        await Frames(3);
        binder.Target = P;
        await Wind(binder, "dive");
        int gr0 = P.GrabsTaken;
        P.DebugGuard(true, false); P.TakeHit(8f, -dir, binder);
        bool seized = binder.CurrentPeril == Peril.Grab && P.GrabsTaken == gr0 + 1 && P.StaggerT >= Constants.FoeGrabHold - 0.05f;
        Check(seized, "foemoves a binder's dive is a grab: a block does not stop it and it holds the player a moment",
            $"peril={binder.CurrentPeril} grabs={P.GrabsTaken - gr0} stagger={P.StaggerT:0.00}", "foemoves");
        binder.Enter(AiState.Recover);
        await Frames((int)(Constants.FoeGrabHold * 60) + 5);

        // ---- a turtling player draws perilous moves; a player out of reach draws gap-closers
        foe.Enter(AiState.Recover); await Frame();
        var keep = foe.GlobalPosition;
        foe.GlobalPosition = P.GlobalPosition + new Vector3(0f, 0f, -0.9f);   // inside plain reach: no gap-closer bias
        int Perilous(bool turtle)
        {
            int n = 0;
            foe.DebugClearMoveCooldowns();
            for (int i = 0; i < 400; i++) { P.DebugGuard(turtle, false, turtle ? 2f : 0f); if (foe.DebugPickMove()?.Peril != Peril.None) n++; }
            return n;
        }
        int calm = Perilous(false), turtled = Perilous(true);
        foe.GlobalPosition = keep;
        Check(turtled > calm * 1.5f,
            "foemoves a player who hides behind a block draws the perilous moves (anti-turtle)",
            $"perilous picks calm={calm}/400 turtling={turtled}/400", "foemoves");

        // ---- chains: a two-cut strikes twice without a full recovery
        P.Health.SetCurrent(P.Health.MaxHealth);
        bool inv = P.Invulnerable;
        int ch0 = foe.ChainsStarted;
        await Wind(foe, "two_cut");
        for (int i = 0; i < 90 && foe.ChainsStarted == ch0; i++) { P.Health.SetCurrent(P.Health.MaxHealth); await Frame(); }
        Check(foe.ChainsStarted == ch0 + 1, "foemoves a Two-cut chains into a quick follow-up strike",
            $"chains={foe.ChainsStarted - ch0} state={foe.State}", "foemoves");
        P.Health.SetCurrent(P.Health.MaxHealth);

        // ---- group: two foes on the same side spread out; thralls do not
        var mate = EnemyAI.Spawn(_main, "cultist", at + new Vector3(0.2f, 0.05f, -1.6f), 0f);
        var thrall = EnemyAI.Spawn(_main, "thrall", at + new Vector3(-0.2f, 0.05f, -1.6f), 0f);
        await Frames(3);
        mate.Target = P; thrall.Target = P;
        foe.Enter(AiState.Circle); mate.Enter(AiState.Circle); thrall.Enter(AiState.Circle);
        await Frame();
        float tFoe = foe.DebugFlankTangent(), tMate = mate.DebugFlankTangent();
        bool spread = tFoe != 0f || tMate != 0f;
        Check(spread, "foemoves two foes circling from the same side split up to come from different sides",
            $"tangents foe={tFoe} mate={tMate}", "foemoves");

        // ---- punish: a whiffed swing invites a close foe in; a thrall never reads it
        P.Stamina.Refill();
        int punished0 = mate.Punishes;   // the mate may jump on the opening in its own tick (it sees past the other foe since the 12/10 sight fix)
        bool swung = false;
        for (int f = 0; f < 60 && !swung; f++) { P.AimAt(P.GlobalPosition + new Vector3(0f, 1f, 6f)); swung = P.Combat.TryAttack(); if (!swung) await Frame(); }
        bool open = await WaitPhase(CombatPhase.Recover, 90);
        bool punish = open && P.Combat.LastResult == "Whiff" && (mate.Punishes > punished0 || mate.DebugPunishOpening());
        bool thrallNo = !thrall.DebugPunishOpening() && FoeMoves.For(thrall.Def) == null;
        Check(punish && thrallNo, "foemoves a whiffed swing is an opening a nearby foe jumps on; thralls stay mindless and never read it",
            $"open={open} result={P.Combat.LastResult} punish={punish} thrallNo={thrallNo}", "foemoves");

        foe.QueueFree(); mate.QueueFree(); thrall.QueueFree(); binder.QueueFree();
        P.CombatOverride = null;
        P.Health.SetCurrent(P.Health.MaxHealth);
        ReleaseAll();
        await Frames(5);
    }
}
