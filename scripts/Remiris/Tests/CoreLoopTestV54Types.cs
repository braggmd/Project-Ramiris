using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>v5.4 Thrall types: Warden (sprint aggro, post / beat, deliberate windup, spear), Pack Hunter (packs of 2-3,
/// escorts a Warden, bite-hold through the shared grab rules), Hulk (boar-like, slow, tanky, heavy knockback); the mix
/// along the main path.</summary>
public partial class CoreLoopTest
{
    async Task<EnemyAI> PinThrall(PrologueDirector pd, EnemyAI b, Vector3 at)
    {
        for (int i = 0; i < 240 && (pd.InGrace || pd.Failing); i++) await Frame();
        FreezeAllBut(pd, b);
        await Place(at, 0f, 2);
        b.GlobalPosition = at + new Vector3(0, 0.05f, -2.2f); b.LinearVelocity = Vector3.Zero; b.Holding = false;
        b.Sense.Reset(); b.Sense.Awareness = 1f; b.Sense.LastKnown = at; b.Sense.HasLastKnown = true; b.Sense.SinceSeen = 0f;
        b.Enter(AiState.Chase);
        return b;
    }

    async Task V54TypesTests()
    {
        ReleaseAll();
        DebugSettings.Reset(); Engine.TimeScale = 1f; GrabRules.Reset();
        var pd = PrologueDirector.Instance;
        if (pd.Active) pd.Stop();
        await Frames(3);
        var basic = EnemyDefs.Get("thrall"); var wd = EnemyDefs.Get("thrall_warden"); var pk = EnemyDefs.Get("thrall_pack"); var hk = EnemyDefs.Get("thrall_hulk");

        // ---- mix along the main path
        PrologueDirector.SpawnPathGroups = true;
        pd.Start(intro: false);
        await Frames(4);
        var path = pd.Thralls.Where(x => x.Group != "").ToList();
        var kinds = path.Select(x => x.Kind).Distinct().ToList();
        var groups = path.GroupBy(x => x.Group).ToList();
        bool mixed = kinds.Contains(EnemyAI.ThrallKind.Warden) && kinds.Contains(EnemyAI.ThrallKind.PackHunter) && kinds.Contains(EnemyAI.ThrallKind.Hulk)
                     && groups.All(g => pd.Handlers.Any(h => h.Group == g.Key)) && path.All(x => x.Def.IsThrall);
        Check(mixed && wd.IsThrall && pk.IsThrall && hk.IsThrall,
            "v5.4 Y0. Thrall types on the Thrall base (Warden, Pack Hunter, Hulk) mixed along the main path, every group escorted by a cult handler",
            string.Join("  ", groups.Select(g => $"{g.Key}: {string.Join("+", g.Select(x => x.Kind))} + handler")));

        // ---- Pack Hunters: packs of 2-3, following a Warden as its escort or their own lead
        await Place(new Vector3(60f, 0.05f, 60f), 0f, 2);
        for (int i = 0; i < 240 && pd.InGrace; i++) await Frame();
        await Frames(300);
        var stallsWarden = path.First(x => x.Group == "GroupStalls" && x.Kind == EnemyAI.ThrallKind.Warden);
        var escort = path.Where(x => x.Group == "GroupStalls" && x.Kind == EnemyAI.ThrallKind.PackHunter).ToList();
        float escortGap = escort.Max(x => Flat(x.GlobalPosition - stallsWarden.GlobalPosition).Length());
        var pack = path.Where(x => x.Group == "GroupMarket").ToList();
        float packSpread = pack.SelectMany(a => pack.Select(b => Flat(a.GlobalPosition - b.GlobalPosition).Length())).Max();
        var packSizes = groups.Select(g => g.Count(x => x.Kind == EnemyAI.ThrallKind.PackHunter)).Where(n => n > 0).ToList();
        bool wardenMoved = stallsWarden.Loop.Count == 2;
        Check(escort.Count == 2 && escort.All(x => x.Lead == stallsWarden) && escortGap < 4.5f && pack.Count == 3 && pack.Count(x => x.Lead == pack[0]) == 2 && packSpread < 6.5f
              && packSizes.All(n => n >= 2 && n <= 3) && wardenMoved && pk.ChaseSpeed > basic.ChaseSpeed,
            "v5.4 Y1. Pack Hunters roam in packs of 2-3 (a pack of 3 on its own lead) and follow a Warden as its escort; faster than a basic Thrall",
            $"escort gap to Warden={escortGap:0.0} m, pack of {pack.Count} spread={packSpread:0.0} m, pack sizes={string.Join(",", packSizes)}, Warden beat={stallsWarden.Loop.Count} pts, chase {pk.ChaseSpeed} vs {basic.ChaseSpeed} m/s");
        pd.Stop(); await Frames(3);

        // ---- Warden: guard, deliberate (longer windup), spear stick, sprint aggro (provoke 10 m sprinting / 4 m otherwise)
        PrologueDirector.SpawnPathGroups = false;
        pd.Start(intro: false); await Frames(3);
        for (int i = 0; i < 240 && pd.InGrace; i++) await Frame();
        foreach (var x in pd.Thralls) x.Freeze_(true);
        var w = EnemyAI.Spawn(_main, "thrall_warden", Arena54, 0f);   // facing -Z; the kid stays behind it (+Z, out of its cone)
        w.Target = P;
        await Frames(3);
        bool spear = w.GetNodeOrNull("Upright/Spear") != null && w.GetNodeOrNull("AllFours/Spear") != null;
        await Place(Arena54 + new Vector3(0, 0, 7.5f), -Mathf.Pi / 2f, 30);
        bool calm = w.Provoked == 0 && w.State != AiState.Chase && !P.Movement.IsSprinting && Mathf.IsEqualApprox(w.ProvokeRadius, 4f);
        Input.ActionPress(InputActions.MoveForward); Input.ActionPress(InputActions.Sprint);
        bool sprinted = false; float atDist = 0f;
        for (int i = 0; i < 90 && w.Provoked == 0; i++) { await Frame(); sprinted |= P.Movement.IsSprinting; atDist = Flat(P.GlobalPosition - w.GlobalPosition).Length(); }
        ReleaseAll();
        bool provoked = w.Provoked == 1 && sprinted && w.State == AiState.Chase && atDist > 4.5f && atDist <= 10.05f;
        w.Freeze_(true); await Place(Arena54 + new Vector3(0, 0, 3.5f), 0f, 4);
        w.Sense.Reset(); w.Enter(AiState.Patrol); w.Freeze_(false);
        for (int i = 0; i < 30 && w.Provoked == 1; i++) await Frame();
        bool close = w.Provoked == 2;
        w.QueueFree(); await Frames(2);
        Check(calm && provoked && close && spear && wd.WindupTime >= 0.55f && wd.WindupTime > basic.WindupTime && wd.RecoverTime > basic.RecoverTime && wd.PatrolSpeed < basic.PatrolSpeed,
            "v5.4 Y2. Thrall Warden: spear stick, holds a post / short beat, deliberate attack (0.6 s windup vs 0.35); sprinting within 10 m provokes it even from behind, standing 7.5 m behind does not, within 4 m it always notices",
            $"calm={calm} provoked={provoked} at {atDist:0.0} m (sprinting={sprinted}) close={close} spear={spear} windup {wd.WindupTime}/{basic.WindupTime} s");
        pd.Stop(); await Frames(3);

        // ---- Pack Hunter bite-hold (CONFIRMED): the first Hunter to reach the kid bites and holds with no stun needed
        PrologueDirector.SpawnPathGroups = true;
        pd.Start(intro: false); await Frames(3);
        int captured = 0; pd.Captured += (by, o) => captured++;
        var hunters = pd.Thralls.Where(x => x.Kind == EnemyAI.ThrallKind.PackHunter).ToList();
        GrabRules.ForceBite = null; GrabRules.ForceStun = false; GrabRules.ForceZoneStart = 180f;   // the real rule, no stun from lunges
        var hA = await PinThrall(pd, hunters[0], Arena54);
        await WaitRun(pd, 400, () => pd.Grabbed || pd.Failing);
        bool bit = pd.Grabbed && pd.GrabSource == ThrallAttack.BiteHold && hA.LastAttackKind == ThrallAttack.BiteHold && pd.Stuns == 0 && !P.Stunned && pd.HitsLeft == 3 && pd.SkillActive && hA.Bites == 1;
        await SkillHit(pd);
        await Frames(1);
        Check(bit && !pd.Grabbed && pd.Escapes == 1 && pd.HitsLeft == 2 && hA.State == AiState.Stunned && hA.ForcedStunLeft > 2.5f,
            "v5.4 Y3. Bite without a stun (confirmed rule): the first Pack Hunter to reach an un-stunned kid bites and holds; at full health = the same Embodiment skill check; escape costs a hit (3 -> 2), the hunter is stunned 3 s",
            $"bite={bit} kind={hA.LastAttackKind} source={pd.GrabSource} stuns={pd.Stuns} childStunned={P.Stunned} hits={pd.HitsLeft} hunter={hA.State} stunLeft={hA.ForcedStunLeft:0.0}");
        hA.Freeze_(true);
        await Frames(Mathf.CeilToInt(StealthTuning.HitInvulnerable * 60f) + 2);
        var hB = await PinThrall(pd, hunters[1], Arena54);
        int f0 = pd.Fails, c0 = captured; bool prompt = false;
        for (int i = 0; i < 400 && pd.Fails == f0; i++) { await Frame(); prompt |= pd.Grabbed; }
        Check(pd.Fails == f0 + 1 && !prompt && captured == c0 + 1 && pd.LastFailReason.StartsWith("bitten and held") && pd.LastCapture == CaptureOutcome.GameOver,
            "v5.4 Y4. A bite-hold after any damage (2 hits) = fatal: the Captured hook fires, game over",
            $"reason='{pd.LastFailReason}' prompt={prompt} captured +{captured - c0}");
        await WaitRun(pd, 200, () => !pd.Failing);
        await Frames(3);
        var hC = await PinThrall(pd, hunters[2], Arena54);
        await WaitRun(pd, 400, () => pd.Grabbed || pd.Failing);
        bool held = pd.Grabbed && pd.HitsLeft == 3 && pd.GrabbedBy == hC;
        // the rest of the pack keeps attacking: a second, real Hunter reaches the held kid and lunges (not a second bite)
        var hD = hunters[3];
        hD.GlobalPosition = P.GlobalPosition + new Vector3(1.9f, 0.05f, 0.4f); hD.LinearVelocity = Vector3.Zero; hD.Freeze_(false);
        hD.Sense.Reset(); hD.Sense.Awareness = 1f; hD.Sense.LastKnown = P.GlobalPosition; hD.Sense.HasLastKnown = true; hD.Sense.SinceSeen = 0f;
        hD.Enter(AiState.Chase);
        await WaitRun(pd, 70, () => pd.HitsLeft < 3 || !pd.Grabbed);
        bool hitWhileHeld = held && pd.Grabbed && pd.HitsLeft == 2 && hD.LastAttackKind == ThrallAttack.Lunge && hD.Bites == 0;
        hD.Freeze_(true);
        await SkillHit(pd);
        await Frames(1);
        Check(hitWhileHeld && !pd.Grabbed && pd.HitsLeft == 1,
            "v5.4 Y5. Pack harshness: while the first Hunter holds the kid, the rest of the pack keeps attacking - the next Hunter lunges (3 -> 2, no second bite); the escape (judged at the bite: full) still works and costs a hit (-> 1)",
            $"held={held} second hunter kind={hD.LastAttackKind} bites={hD.Bites} hit while held={hitWhileHeld} hits={pd.HitsLeft}");
        hC.Freeze_(true);
        GrabRules.Reset();
        pd.Stop(); await Frames(3);

        // ---- Hulk: boar-like, slow, tanky; ANY hit = instant game over (readable windup to dodge)
        pd.Start(intro: false); await Frames(3);
        var hulk = pd.Thralls.First(x => x.Kind == EnemyAI.ThrallKind.Hulk);
        hulk.ChainedTo = null; hulk.Lead = null;   // free Hulk for the arena (leash tested below)
        bool tusks = hulk.GetNodeOrNull("Upright/Tusk0") != null && hulk.GetNodeOrNull("AllFours/Tusk1") != null && hulk.GetNodeOrNull("Upright/Collar") != null
                     && (hulk.GetNodeOrNull<Node3D>("AllFours/Body")?.Scale.X ?? 1f) > 1.2f;
        int fH = pd.Fails;
        await PinThrall(pd, hulk, Arena54);
        bool sawTell = false, rearUp = false;
        for (int i = 0; i < 400 && pd.Fails == fH; i++) { await Frame(); if (hulk.State == AiState.Windup) { sawTell |= hulk.TellVisible; rearUp |= hulk.UprightVisible; } }
        bool kill3 = pd.Fails == fH + 1 && pd.HulkKills == 1 && pd.LastFailReason.StartsWith("crushed by the Hulk");
        hulk.Freeze_(true);
        await WaitRun(pd, 200, () => !pd.Failing); await Frames(3);
        // through damage + hit invulnerability: a basic hit (3 -> 2), then the Hulk connects inside the blink window
        var bas = pd.Thralls.First(x => x.Kind == EnemyAI.ThrallKind.Basic);
        pd.ChildHit(bas, false); bool invuln = pd.InvulnT > 0f && pd.HitsLeft == 2;
        // v5.5 (Oriid): the post-hit invulnerability window DOES block a Hulk strike; once it closes, a Hulk hit kills
        int hb0 = pd.HulkBlockedByInvuln;
        bool blockedIn = !pd.ChildHit(hulk, true) && !pd.Failing && pd.HulkKills == 1 && pd.HitsLeft == 2 && pd.HulkBlockedByInvuln == hb0 + 1;
        for (int i = 0; i < 300 && pd.InvulnT > 0f; i++) await Frame();
        pd.ChildHit(hulk, true);
        bool killAfter = pd.Failing && pd.HulkKills == 2;
        bool killInvuln = invuln && blockedIn && killAfter;
        Check(kill3 && killInvuln && hk.MaxHealth > basic.MaxHealth * 2f && hk.ChaseSpeed < basic.ChaseSpeed && hk.PatrolSpeed < basic.PatrolSpeed && tusks,
            "v5.4 Y6. Thrall Hulk: boar-like (wide, low, tusks, iron collar), slower and much tankier; any Hulk hit = instant game over at 3 hits left; v5.5: the hit-invulnerability window blocks a Hulk strike, after it a Hulk hit kills",
            $"real strike at 3 hits: kill={kill3} reason='{pd.LastFailReason}'  inside blink: blocked={blockedIn}  after blink: kill={killAfter}  hp {hk.MaxHealth} vs {basic.MaxHealth}, chase {hk.ChaseSpeed} vs {basic.ChaseSpeed}, tusks+collar={tusks}");
        await WaitRun(pd, 200, () => !pd.Failing); await Frames(3);
        // dodge: the windup is readable (0.9 s, rears up, red reach ring) - step out of the ring and the strike misses
        int fD = pd.Fails, w0 = hulk.Windups, a0 = hulk.Attacks;
        hulk.Freeze_(false);
        await PinThrall(pd, hulk, Arena54);
        await WaitRun(pd, 300, () => hulk.State == AiState.Windup || pd.Failing);
        bool inWindup = hulk.State == AiState.Windup && hulk.TellVisible;
        float ringR = hulk.TellRadius;
        P.GlobalPosition = Arena54 + new Vector3(0, 0.05f, 4.5f); P.Velocity = Vector3.Zero;   // a dodge back out of the ring
        await WaitRun(pd, 120, () => hulk.State == AiState.Recover || pd.Failing);
        hulk.Freeze_(true);
        bool dodged = inWindup && pd.Fails == fD && hulk.Windups == w0 + 1 && hulk.Attacks == a0 + 1 && pd.HulkKills == 2;
        Check(dodged && sawTell && rearUp && hk.WindupTime >= 0.85f && hk.WindupTime > wd.WindupTime && ringR >= hk.AttackReach,
            "v5.4 Y7. Hulk windup is readable and dodgeable: 0.9 s (vs Warden 0.6, basic 0.35), it rears up and a red ground ring shows its reach; stepping out of the ring makes the strike miss",
            $"windup {hk.WindupTime} s, tell ring r={ringR:0.0} m seen={sawTell}, rears up={rearUp}, dodged={dodged} fails +{pd.Fails - fD}");
        pd.Stop(); await Frames(3);

        // ---- Warden stances (Halo-Elite placeholder): Offense advances; Defense holds, guards, reduced damage
        DebugSettings.GodMode = true;   // the kid can't be caught here (stance logic only)
        var ws = EnemyAI.Spawn(_main, "thrall_warden", Arena54, 0f);
        ws.Target = P; await Frames(2);
        await Place(Arena54 + new Vector3(0, 0, -5f), 0f, 2);
        ws.Sense.Awareness = 1f; ws.Sense.LastKnown = P.GlobalPosition; ws.Sense.HasLastKnown = true; ws.Sense.SinceSeen = 0f; ws.Enter(AiState.Chase);
        var s0 = ws.GlobalPosition; await Frames(20);
        bool offense = ws.Stance == EnemyAI.WardenStance.Offense && Flat(ws.GlobalPosition - s0).Length() > 0.3f;
        ws.Freeze_(true);
        await Place(ws.GlobalPosition + ws.Forward * 11.5f, 0f, 2);
        ws.Sense.LastKnown = P.GlobalPosition; ws.Sense.SinceSeen = 0f; ws.Freeze_(false);
        await Frames(10);
        var s1 = ws.GlobalPosition; await Frames(50);
        bool defenseFar = ws.Stance == EnemyAI.WardenStance.Defense && ws.State == AiState.Chase && Flat(ws.GlobalPosition - s1).Length() < 0.4f && ws.UprightVisible;
        await Place(ws.GlobalPosition + ws.Forward * 4.5f, 0f, 2);
        ws.Sense.LastKnown = P.GlobalPosition; ws.Sense.SinceSeen = 0f;
        await Frames(8);
        bool backToOffense = ws.Stance == EnemyAI.WardenStance.Offense;
        float hp0 = ws.Health.Current; ws.Health.Damage(40f, P); float dmgOff = hp0 - ws.Health.Current;
        await Frames(2);
        bool guardOnHit = ws.Stance == EnemyAI.WardenStance.Defense;
        float hp1 = ws.Health.Current; ws.Health.Damage(40f, P); float dmgDef = hp1 - ws.Health.Current;
        await Frames(Mathf.CeilToInt(StealthTuning.WardenGuardTime * 60f) + 20);
        bool recovers = ws.Stance == EnemyAI.WardenStance.Offense;
        Check(offense && defenseFar && backToOffense && guardOnHit && Mathf.IsEqualApprox(dmgOff, 40f) && dmgDef < dmgOff * 0.5f && recovers && ws.StanceSwitches >= 4,
            "v5.4 Y8. Warden stance switching: Offense advances (kid within 8 m); Defense when the kid is farther (holds, guards upright/crouched) and for 2.5 s after taking damage (35% damage); back to Offense after",
            $"offense advanced={offense} far->defense holds={defenseFar} near->offense={backToOffense} hit->defense={guardOnHit} dmg {dmgOff:0}/{dmgDef:0.0} recovers={recovers} switches={ws.StanceSwitches}");
        ws.QueueFree(); await Frames(2);
        DebugSettings.GodMode = false;

        // ---- Hulk leash (chained to its Warden, chain line) and the rampage when that Warden dies
        pd.Start(intro: false); await Frames(3);
        for (int i = 0; i < 240 && pd.InGrace; i++) await Frame();
        var lh = pd.Thralls.First(x => x.Kind == EnemyAI.ThrallKind.Hulk && x.Group == "GroupStair");
        var lw = lh.ChainedTo;
        bool chainedAll = pd.Thralls.Where(x => x.Kind == EnemyAI.ThrallKind.Hulk).All(x => x.ChainedTo != null && x.ChainedTo.Kind == EnemyAI.ThrallKind.Warden && x.ChainedTo.Group == x.Group);
        FreezeAllBut(pd, lh);
        lw.GlobalPosition = Arena54; lw.LinearVelocity = Vector3.Zero;
        lh.GlobalPosition = Arena54 + new Vector3(0, 0, 1.5f); lh.LinearVelocity = Vector3.Zero;
        await Place(Arena54 + new Vector3(0, 0, 13f), 0f, 2);
        lh.Sense.Awareness = 1f; lh.Sense.LastKnown = P.GlobalPosition; lh.Sense.HasLastKnown = true; lh.Sense.SinceSeen = 0f; lh.Enter(AiState.Chase);
        float maxD = 0f; bool chainOk = true;
        for (int i = 0; i < 150; i++)
        {
            await Frame();
            lh.Sense.LastKnown = P.GlobalPosition; lh.Sense.SinceSeen = 0f;
            float dd = Flat(lh.GlobalPosition - lw.GlobalPosition).Length(); maxD = Mathf.Max(maxD, dd);
            chainOk &= lh.ChainVisible && Mathf.Abs(lh.ChainLength - (lh.GlobalPosition - lw.GlobalPosition).Length()) < 0.4f;
        }
        bool leashed = lh.Leashed && maxD <= StealthTuning.HulkLeashRadius + 0.4f && maxD > StealthTuning.HulkLeashRadius - 1.5f && !lh.Unleashed;
        Check(chainedAll && leashed && chainOk && !lh.LooseChainVisible,
            "v5.4 Y9. Hulk leash: each Hulk is chained to its group's Warden; chasing the kid it stays within the 5 m leash radius, tethered by a visible chain line",
            $"all chained={chainedAll} max dist from Warden={maxD:0.0} m (leash {StealthTuning.HulkLeashRadius}) chain line={chainOk}");
        var wardenAt = lw.GlobalPosition;
        lw.Health.Damage(1e6f, P);   // its Warden dies
        await Frames(2);
        bool broke = lh.Unleashed && lh.Rampages == 1 && !lh.ChainVisible && lh.LooseChainVisible && lh.ChainedTo == null;
        await Frames(30);
        var r0 = lh.GlobalPosition; await Frames(30);
        float rampSpeed = Flat(lh.GlobalPosition - r0).Length() / 0.5f;
        float beyond = Flat(lh.GlobalPosition - wardenAt).Length();
        int fR = pd.Fails;
        await WaitRun(pd, 240, () => pd.Fails > fR);
        Check(broke && lh.RampageTarget != null && beyond > StealthTuning.HulkLeashRadius && rampSpeed > hk.ChaseSpeed * 1.15f,
            "v5.4 Y10. Hulk rampage: when its Warden dies the chain snaps (loose chain shown), the Hulk breaks the leash and charges the nearest target, faster than its normal chase",
            $"broke={broke} target={(lh.RampageTarget as Node)?.Name} {beyond:0.0} m from the Warden, speed {rampSpeed:0.0} m/s vs chase {hk.ChaseSpeed}; ran into the kid -> {(pd.Fails > fR ? pd.LastFailReason : "no catch in 4 s")}");
        pd.Stop(); await Frames(2);

        // ---- Oriid K: the Shadow Needle is Sera's Act I item - never in the Festival / Prologue
        P.Inventory.LoadDebugKit(); await Frames(2);
        int Needles() => P.Inventory.CountOf(Remiris.Items.ItemDatabase.ShadowNeedle) + (P.Inventory.LeftHand?.Def.Id == Remiris.Items.ItemDatabase.ShadowNeedle ? 1 : 0) + (P.Inventory.RightHand?.Def.Id == Remiris.Items.ItemDatabase.ShadowNeedle ? 1 : 0);
        int kitNeedles = Needles();
        pd.Start(intro: false); await Frames(3);
        int inRun = Needles(); int stashed = pd.ActIItemsStashed;
        pd.Stop(); await Frames(2);
        int after = Needles();
        Check(kitNeedles == 1 && inRun == 0 && stashed == 1 && after == 1,
            "v5.4 K1. Shadow Needle not in the Prologue (Sera gets it at the start of her Act I): the Festival run carries none (the dev test kit's copy is set aside and returned on Stop)",
            $"dev kit={kitNeedles} during the Festival run={inRun} (set aside {stashed}) after stop={after}");
        // ---- Oriid L: Heroic / Infamous = a running standing (stub), never a bool / one-time flag
        var flagMembers = typeof(PrologueDirector).Assembly.GetTypes().SelectMany(t => t.GetMembers(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly))
            .Where(m => (m.Name.Contains("Heroic") || m.Name.Contains("Infamous")) && (m is System.Reflection.FieldInfo f && f.FieldType == typeof(bool) || m is System.Reflection.PropertyInfo pi && pi.PropertyType == typeof(bool))).Select(m => m.DeclaringType?.Name + "." + m.Name).ToList();
        float st0 = P.Standing;
        P.Standing = 0f; P.ShiftStanding(0.7f); P.ShiftStanding(0.7f); float hi = P.Standing; P.ShiftStanding(-1.5f); float back = P.Standing; P.ShiftStanding(-5f); float lo = P.Standing; P.ShiftStanding(0.25f); float again = P.Standing;
        P.Standing = st0;
        Check(flagMembers.Count == 0 && Mathf.IsEqualApprox(hi, 1f) && Mathf.IsEqualApprox(back, -0.5f) && Mathf.IsEqualApprox(lo, -1f) && Mathf.IsEqualApprox(again, -0.75f),
            "v5.4 L1. Heroic / Infamous standing is a running value (stub float -1..1 that keeps shifting both ways, never locks); no bool / one-time Heroic or Infamous flag in the code",
            $"bool flags={flagMembers.Count} [{string.Join(",", flagMembers)}] standing 0 -> {hi:0.00} -> {back:0.00} -> {lo:0.00} -> {again:0.00}");
        GrabRules.Reset();
        PrologueDirector.SpawnPathGroups = true;
        ReleaseAll();
    }
}
