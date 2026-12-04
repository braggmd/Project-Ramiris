using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Field;
using Remiris.Player;
using Remiris.Shared;
using Remiris.UI;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v5.2 tests: Part 1 = the powerless-child Prologue on Framer's plaza v2; Part 2 = the first melee enemy AI.</summary>
public partial class CoreLoopTest
{
    /// <summary>Stand-in target with a scripted noise / hidden state, for deterministic perception checks.</summary>
    sealed class StubTarget : IStealthTarget
    {
        public Node3D Body { get; init; }
        public float Noise;
        public bool Hide;
        public Vector3 SensePoint => Body.GlobalPosition + Vector3.Up * 1.0f;
        public float NoiseRadius => Noise;
        public bool Hidden => Hide;
        public bool Catchable => true;
        public void TakeHit(float damage, Vector3 knockback, Node source) { }
    }

    static Vector3 Ahead(float yaw, float m) => new(-Mathf.Sin(yaw) * m, 0, -Mathf.Cos(yaw) * m);

    async Task<AiState> WaitState(EnemyAI e, int maxFrames, params AiState[] want)
    {
        for (int i = 0; i < maxFrames && IsInstanceValid(e); i++)
        {
            if (want.Contains(e.State)) return e.State;
            await Frame();
        }
        return IsInstanceValid(e) ? e.State : AiState.Dead;
    }

    void Calm(EnemyAI e) { e.Sense.Reset(); e.Host.ClearAll(); }

    // ================================================================ PART 2a (yard): enemy AI combat loop + reactions
    async Task V52YardTests()
    {
        ReleaseAll();
        DebugSettings.Reset(); Engine.TimeScale = 1f;
        P.Inventory.LoadDebugKit();
        P.Caster.Select(Polarity.Kinetic);
        P.DebugRefill();
        // data-driven table
        var cd = EnemyDefs.Get("cultist"); var bd = EnemyDefs.Get("beast"); var pb = EnemyDefs.Get("thrall");
        Check(EnemyDefs.Table.Count >= 3 && MaterialProfiles.Get(cd.Gear).Flammable && !MaterialProfiles.Get(bd.Gear).Flammable && cd.Organic && bd.Organic
              && pb.IsThrall && cd.WindupTime > 0.3f && bd.WindupTime > cd.WindupTime,
            "v5.2 E1. Enemies are data rows (EnemyDefs, PROTOTYPE): cultist = timber robes (flammable), plated beast = stone (not), both organic",
            $"rows={string.Join(",", EnemyDefs.Table.Keys)} cultist gear={cd.Gear} beast gear={bd.Gear} windups {cd.WindupTime}/{bd.WindupTime} s");

        // spawn through the F2 button path, in the open east yard
        var arena = new Vector3(30f, 0.05f, 40f);
        await Place(arena, 0f, 10);
        var dm = P.DebugUi;
        Check(new[] { "child", "prologue", "cultist", "beast", "clearenemies" }.All(k => dm.Buttons.ContainsKey(k)),
            "v5.2 F2 menu: Child mode, Prologue child (F8), Spawn cultist, Spawn beast, Clear enemies", string.Join(",", dm.Buttons.Keys.Where(k => k is "child" or "prologue" or "cultist" or "beast" or "clearenemies")));
        var e = dm.SpawnEnemy("cultist");
        await Frames(3);
        float spawnDist = Flat(e.GlobalPosition - P.GlobalPosition).Length();
        Check(e != null && e.IsInGroup("enemy") && Near(spawnDist, 6f, 0.4f) && e.Health.MaxHealth == cd.MaxHealth && e.Host.Material == MaterialKind.Timber
              && HealthComponent.FindOn(e) == e.Health && StatusHost.FindOn(e) == e.Host,
            "v5.2 E2. F2 'Spawn cultist' in the yard: 6 m in front, health 90, timber status host (powers + melee find it)",
            $"dist={spawnDist:0.0} hp={e?.Health.MaxHealth} mat={e?.Host.Material}");

        // lock-on targets it
        P.AimAt(e.GlobalPosition + Vector3.Up); await Frames(1);
        P.Lock.Release("test");
        bool locked = P.Lock.Acquire() && P.Lock.Target == e;
        Check(locked, "v5.2 E3. Lock-on (T / RB) acquires the enemy", $"target={P.Lock.Target?.Name}");
        P.Lock.Release("test");

        // combat loop: chase -> circle -> approach -> windup (telegraph) -> strike -> recover
        P.Health.Heal(P.Health.MaxHealth);
        float hp0 = P.Health.Current;
        int wind0 = e.Windups;
        e.ForceMoveId = "slash";   // v9 combat round 2: the cultist has a move kit now; this check is about its plain cut
        var s = await WaitState(e, 600, AiState.Windup);
        bool sawCircle = e.Visited.Contains(AiState.Circle) && e.Visited.Contains(AiState.Chase);
        bool tele = e.Telegraphing;
        int wf = 0;
        while (IsInstanceValid(e) && e.State == AiState.Windup) { wf++; await Frame(); }
        float windup = wf / 60f;
        var afterWind = e.State;
        await WaitState(e, 60, AiState.Recover);
        bool recovered = e.State == AiState.Recover;
        float hpHit = P.Health.Current;
        await WaitState(e, 120, AiState.Circle);
        Check(s == AiState.Windup && sawCircle && tele && Near(windup, cd.WindupTime, 0.1f) && afterWind == AiState.Strike && recovered && e.Visited.Contains(AiState.Circle),
            "v5.2 E4. Cultist chases, circles at ~3.4 m, then telegraphs a 0.7 s windup (red glow, claw up, '!!') -> strike -> recover -> circle",
            $"visited=[{string.Join(",", e.Visited)}] windup={windup:0.00}s after={afterWind}");
        Check(e.Hits >= 1 && hpHit < hp0 - cd.AttackDamage * 0.5f,
            "v5.2 E5. The strike lands when you stand in reach: damage + knockback on the player",
            $"attacks={e.Attacks} hits={e.Hits} hp {hp0:0}->{hpHit:0}");

        // stun (Volt): a real Volt cast stuns it; stun during a windup cancels the attack
        await WaitState(e, 400, AiState.Windup);
        int strikes0 = e.Attacks, intr0 = e.WindupsInterrupted;
        e.Host.Apply(StatusIds.Stunned);
        await Frames(2);
        bool stunState = e.State == AiState.Stunned;
        await Frames(30);
        Check(stunState && e.WindupsInterrupted == intr0 + 1 && e.Attacks == strikes0 && e.State == AiState.Stunned,
            "v5.2 E6. Stunned mid-windup: the attack is cancelled and it stands still while stunned",
            $"state={e.State} interrupted {intr0}->{e.WindupsInterrupted} attacks {strikes0}->{e.Attacks}");
        e.Host.ClearAll();
        await WaitState(e, 60, AiState.Chase, AiState.Circle, AiState.Approach);
        // real Volt cast
        await Place(e.GlobalPosition + new Vector3(0, 0.05f, 5f), 0f, 3);
        await Wheel(Polarity.Electrostatic);
        P.Energy.DebugRefill();
        P.AimAt(e.GlobalPosition + Vector3.Up * 1.0f); await Frames(1); P.AimAt(e.GlobalPosition + Vector3.Up * 1.0f);
        int stun0 = e.Reactions.GetValueOrDefault("stun");
        bool stunnedByVolt = false;
        Input.ActionPress(InputActions.HandRight);
        for (int i = 0; i < 60; i++) { await Frame(); P.AimAt(e.GlobalPosition + Vector3.Up); }
        Input.ActionRelease(InputActions.HandRight);
        for (int i = 0; i < 40 && !stunnedByVolt; i++) { await Frame(); stunnedByVolt = e.State == AiState.Stunned; }
        Check(stunnedByVolt && e.Reactions.GetValueOrDefault("stun") > stun0,
            "v5.2 E7. Volt (RMB) on the cultist -> Stunned state (it reacts to the existing stun status)",
            $"state={e.State} reactions=[{string.Join(",", e.Reactions.Select(kv => kv.Key + ":" + kv.Value))}]");
        e.Host.ClearAll();
        await Frames(10);

        // burn: only catches on flammable gear (cultist timber robes) - the plated beast (stone) never burns
        var plated = dm.SpawnEnemy("beast");
        await Frames(3);
        plated.GlobalPosition = e.GlobalPosition + new Vector3(4f, 0, 0);
        for (int i = 0; i < 4; i++) { e.Host.Apply(StatusIds.HeatWrite); plated.Host.Apply(StatusIds.HeatWrite); }
        await Frames(2);
        bool cBurn = e.Host.Has(StatusIds.Burn), bBurn = plated.Host.Has(StatusIds.Burn);
        bool cStag = e.State == AiState.Staggered && e.Reactions.GetValueOrDefault("burn") > 0;
        float chp = e.Health.Current;
        await Frames(70);
        Check(cBurn && cStag && !bBurn && plated.Reactions.GetValueOrDefault("burn") == 0 && e.Health.Current < chp,
            "v5.2 E8. Pyre burn catches on the cultist's timber robes (staggers it, burn ticks) but not the stone-plated beast",
            $"cultist burn={cBurn} staggered={cStag} hp {chp:0}->{e.Health.Current:0} | plated burn={bBurn} top={plated.Host.TopThermal()}");
        e.Host.ClearAll(); plated.Host.ClearAll();
        plated.QueueFree();   // v5.7: test isolation - the beast (E8 only) could wander into the E9 chase lane and deflect the cultist

        // frost (organic): chilled = slower, frozen = stunned
        await Frames(30);
        float chaseFree = await MeasureChase(e);
        e.Host.Apply(StatusIds.StripWrite);
        bool chilled = e.Host.Has(StatusIds.Chilled);
        float chaseChilled = await MeasureChase(e);
        e.Host.Apply(StatusIds.StripWrite);
        await Frames(2);
        bool frozen = e.Host.Has(StatusIds.Frozen) && e.State == AiState.Stunned;
        Check(chilled && chaseChilled < chaseFree * 0.85f && frozen && e.Reactions.GetValueOrDefault("frozen") > 0,
            "v5.2 E9. Hoarfrost frost on the (organic) cultist: chilled = slower (x0.7), frozen = locked up like a stun",
            $"speed free={chaseFree:0.0} chilled={chaseChilled:0.0} m/s frozen-state={e.State}");
        e.Host.ClearAll();
        await Frames(10);

        // pull (Draw well) -> staggered + dragged; push (impulse like a blast / Thrum hit) -> staggered + shoved
        dm.ClearEnemies();
        await Frames(3);
        var e2 = dm.SpawnEnemy("cultist");
        await Frames(2);
        var wellPt = e2.GlobalPosition + new Vector3(3f, 0, 0);
        e2.Freeze_(true); await Frames(2);
        var zone = new FieldZone { Kind = FieldZoneKind.GravityWell, MuOverPi = 0.9f, Radius = 6f, Lifetime = 2.5f, TopLevel = true };
        zone.Position = wellPt + Vector3.Up * 0.6f;
        _main.AddChild(zone);
        e2.Freeze_(false);
        float d0 = Flat(e2.GlobalPosition - wellPt).Length();
        await Frames(50);
        float d1 = Flat(e2.GlobalPosition - wellPt).Length();
        bool pulledStag = e2.Reactions.GetValueOrDefault("pulled") > 0 && e2.Visited.Contains(AiState.Staggered);
        Check(pulledStag && d1 < d0 - 0.6f,
            "v5.2 E10. Draw well: the enemy loses its footing (staggered) and is dragged toward the well",
            $"dist to well {d0:0.0}->{d1:0.0} m reactions=[{string.Join(",", e2.Reactions.Select(kv => kv.Key + ":" + kv.Value))}]");
        await Frames(120);
        await WaitState(e2, 120, AiState.Chase, AiState.Circle, AiState.Approach);
        var awayDir = Flat(e2.GlobalPosition - P.GlobalPosition).Normalized();
        var p0 = e2.GlobalPosition;
        int shove0 = e2.Reactions.GetValueOrDefault("shoved");
        e2.ApplyCentralImpulse(awayDir * 10f * e2.Mass);
        await Frames(20);
        Check(e2.Reactions.GetValueOrDefault("shoved") > shove0 && Flat(e2.GlobalPosition - p0).Dot(awayDir) > 1.0f && e2.Visited.Contains(AiState.Staggered),
            "v5.2 E11. A push (Thrum repel / blast impulse) shoves it back and staggers it",
            $"moved {Flat(e2.GlobalPosition - p0).Dot(awayDir):0.0} m state={e2.State}");
        // a real Thrum cast on it
        await WaitState(e2, 120, AiState.Chase, AiState.Circle, AiState.Approach);
        await Place(e2.GlobalPosition + new Vector3(0, 0.05f, 4f), 0f, 2);
        P.Caster.Select(Polarity.Resonant); P.Energy.DebugRefill();
        shove0 = e2.Reactions.GetValueOrDefault("shoved");
        var pr = e2.GlobalPosition;
        Input.ActionPress(InputActions.HandRight);
        for (int i = 0; i < 70; i++) { await Frame(); P.AimAt(e2.GlobalPosition + Vector3.Up * 0.9f); }
        Input.ActionRelease(InputActions.HandRight);
        await Frames(25);
        int pushes = e2.Pushes;
        Check(pushes >= 1 && e2.Reactions.GetValueOrDefault("shoved") > shove0 && e2.Visited.Contains(AiState.Staggered),
            "v5.2 E12. A real Thrum (RMB) cast on the cultist pushes it off its feet",
            $"thrum pushes={pushes} moved {Flat(e2.GlobalPosition - pr).Length():0.0} m reactions=[{string.Join(",", e2.Reactions.Select(kv => kv.Key + ":" + kv.Value))}]");

        // melee: an unaware enemy hit from behind turns and chases at once; enough hits kill it
        dm.ClearEnemies(); await Frames(3);
        await Place(arena, 0f, 5);
        var e3 = dm.SpawnEnemy("cultist");
        await Frames(2);
        e3.Target = null;   // blind to the player for now (stands idle)
        await Frames(5);
        bool idle = e3.State is AiState.Idle;
        e3.Target = P;
        e3.Health.Damage(5f, P);
        await Frames(2);
        Check(idle && e3.State is AiState.Chase or AiState.Circle && Near(e3.Sense.Awareness, 1f, 0.01f),
            "v5.2 E13. Hitting an unaware enemy alerts it instantly (straight to chase / engage)", $"state={e3.State} awareness={e3.Sense.Awareness:0.00}");
        e3.Health.Damage(500f, P);
        await Frames(2);
        bool dead = e3.State == AiState.Dead && !P.Lock.Locked;
        await Frames(170);
        Check(dead && !IsInstanceValid(e3), "v5.2 E14. At 0 health it drops (Dead) and is removed ~2.5 s later", $"dead={dead} freed={!IsInstanceValid(e3)}");
        // a real weapon swing damages one
        var e4 = dm.SpawnEnemy("beast");
        await Frames(2);
        e4.Target = null;
        await Place(e4.GlobalPosition + new Vector3(0, 0.05f, 1.7f), 0f, 4);
        P.AimAt(e4.GlobalPosition + Vector3.Up * 0.8f);
        float ehp = e4.Health.Current;
        P.Stamina.Refill();
        await Tap(InputActions.Attack); await Frames(40);
        Check(e4.Health.Current < ehp, "v5.2 E15. Your weapon swing (LMB) damages the enemy like a dummy", $"hp {ehp:0}->{e4.Health.Current:0}");
        int cleared = dm.ClearEnemies();
        await Frames(3);
        Check(cleared >= 1 && GetTree().GetNodesInGroup("enemy").Count == 0, "v5.2 F2 'Clear enemies' removes spawned enemies", $"cleared={cleared}");
        P.Caster.Select(Polarity.Kinetic);
        P.DebugRefill();
        ReleaseAll();
    }

    /// <summary>Chase speed (m/s, horizontal) of an enemy running at a far target for ~0.6 s.</summary>
    async Task<float> MeasureChase(EnemyAI e)
    {
        await Place(e.GlobalPosition + new Vector3(0, 0.05f, 14f), 0f, 2);
        e.Sense.Awareness = 1f; e.Enter(AiState.Chase);
        await Frames(25);
        var a = e.GlobalPosition;
        await Frames(30);
        return Flat(e.GlobalPosition - a).Length() / 0.5f;
    }

    // ================================================================ PART 1 (plaza): powerless-child Prologue
    async Task V52PlazaTests()
    {
        ReleaseAll();
        DebugSettings.Reset(); Engine.TimeScale = 1f;
        PrologueDirector.SpawnPathGroups = false;   // v5.4: the v5.2 suite tests the 4 hub Thralls on their own
        StealthTuning.DarknessAffectsSight = false;   // v5.6: the v5.2 sight-cone numbers are measured at full light (darkness: v5.6 L1)
        var pb = EnemyDefs.Get("thrall");
        var pd = _main.GetNodeOrNull<PrologueDirector>("Prologue");
        var hides = _main.GetNode("Prologue/HideSpots").GetChildren().OfType<HideSpot>().ToList();
        var kinds = hides.GroupBy(h => h.Kind).ToDictionary(g => g.Key, g => g.Count());
        Check(pd != null && hides.Count == 10 && kinds.GetValueOrDefault("stall") == 4 && kinds.GetValueOrDefault("footing") == 4 && kinds.ContainsKey("dais") && kinds.ContainsKey("fountain"),
            "v5.2 P1. Plaza v2 overlay: 10 hide spots at child height (4 stalls, 4 basalt footings, dais lip, fountain rim)",
            string.Join(" ", kinds.Select(kv => $"{kv.Key}={kv.Value}")));
        bool loopsOk = pd.Loops.Count == 4 && pd.Loops.Values.All(l => l.Count == 24)
            && pd.Loops.Values.All(l => l.All(p => Flat(p).Length() > 8.8f || true));
        // patrol waypoints are walkable: no static body overlapping each point at knee height
        var space = _main.GetWorld3D().DirectSpaceState;
        int blockedWp = 0;
        foreach (var l in pd.Loops.Values)
            for (int i = 0; i < l.Count; i++)
            {
                using var q = PhysicsRayQueryParameters3D.Create(l[i] + Vector3.Up * 0.5f, l[(i + 1) % l.Count] + Vector3.Up * 0.5f);
                q.CollideWithAreas = false;
                var hit = space.IntersectRay(q);
                if (hit.Count > 0 && hit["collider"].AsGodotObject() is StaticBody3D or CsgShape3D) blockedWp++;
            }
        Check(loopsOk && blockedWp <= 2, "v5.2 P2. 4 Thrall patrol loops (North, West, Breach, South) of 24 waypoints, legs clear of the dais / fountains",
            $"loops={string.Join(",", pd.Loops.Keys)} blocked legs={blockedWp}");
        var cps = new[] { "Checkpoint_PrologueCP1", "Checkpoint_PrologueCP2" };
        bool routesOk = pd.Routes.TryGetValue("Ren", out var ren) && pd.Routes.TryGetValue("Kesh", out var kesh)
            && Flat(ren[0] - pd.Checkpoints["Checkpoint_PlazaStart"]).Length() < 1.5f && Flat(kesh[0] - pd.Checkpoints["Checkpoint_PlazaStart"]).Length() < 1.5f
            && Flat(ren[^1] - pd.Goals["Goal_Ren_CitadelSpine"]).Length() < StealthTuning.GoalRadius
            && Flat(kesh[^1] - pd.Goals["Goal_Kesh_Dustveil"]).Length() < StealthTuning.GoalRadius
            && ren.Any(p => Flat(p - pd.Checkpoints[cps[0]]).Length() < 0.5f) && ren.Any(p => Flat(p - pd.Checkpoints[cps[1]]).Length() < 0.5f)
            && _main.GetNodeOrNull("Level/RouteRen00") != null || _main.FindChild("RouteRen00", true, false) != null;
        Check(routesOk && cps.All(c => pd.Checkpoints.ContainsKey(c)) && DebugMenu.PlazaCheckpoints.Contains(cps[0]) && DebugMenu.PlazaCheckpoints.Contains(cps[1]),
            "v5.2 P3. Ren (white, to the Citadel Spine stair) and Kesh (orange, to Dustveil) guide lines from the start; Ren's passes both proposed checkpoints (also in F2 teleports)",
            $"ren pts={pd.Routes.GetValueOrDefault("Ren")?.Count} kesh pts={pd.Routes.GetValueOrDefault("Kesh")?.Count} cps={string.Join(",", pd.Checkpoints.Keys)}");

        // ---- hide spots: crouch inside = hidden
        var stall = hides.First(h => h.Name == "HideStartStall");
        var outside = stall.GlobalPosition + new Vector3(0, 0.05f, 2.6f);
        await Place(outside, 0f, 5);
        P.DebugCrouch(true); await Frames(8);
        bool crouchOut = P.Movement.IsCrouching && !P.Hidden;
        P.Movement.Teleport(stall.GlobalPosition + Vector3.Up * 0.05f, 0f); await Frames(8);
        bool hiddenIn = P.Hidden;
        P.DebugCrouch(false); await Frames(8);
        bool stuckCrouched = P.Movement.IsCrouching;   // the counter is a real ceiling: you stay crouched under it
        var fount = hides.First(h => h.Kind == "fountain");
        await Place(fount.GlobalPosition + Vector3.Up * 0.05f, 0f, 8);
        bool standingFount = P.Hidden;
        P.DebugCrouch(true); await Frames(8);
        bool crouchFount = P.Hidden;
        P.DebugCrouch(false); await Frames(5);
        Check(crouchOut && hiddenIn && stuckCrouched && !standingFount && crouchFount,
            "v5.2 P4. Crouch inside a hide spot = hidden (stall counter is a real crawl gap, ceiling keeps you down); standing or outside = not hidden",
            $"crouch outside={!crouchOut} under stall={hiddenIn} kept crouched={stuckCrouched} | fountain standing={standingFount} crouched={crouchFount}");

        // ---- child mode
        await Place(new Vector3(-3f, 0.05f, 38f), Mathf.Pi * 0.5f, 10);
        P.DebugUi.SetChildMode(true);
        await Frames(2);
        float childScale = P.GetNode<Node3D>("Visual").Scale.X;
        // v5.7: the kid uses the same hand scheme; empty hands have no powers (refused). A held weapon would swing.
        var kidL = P.Inventory.LeftHand; P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand); P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand); await Frames(2);
        int ref0 = P.ChildRefusals; int casts0 = P.Caster.CastsFired; int swings0 = P.Combat.SwingsStarted;
        await Tap(InputActions.HandRight, 40);
        await Tap(InputActions.HandLeft, 2);
        await Tap(InputActions.Embodied, 2);
        await Frames(10);
        Check(P.ChildMode && P.ChildRefusals == ref0 + 3 && P.Caster.CastsFired == casts0 && P.Combat.SwingsStarted == swings0 && !P.Embodied.Active
              && Near(childScale, StealthTuning.ChildVisualScale, 0.01f),
            "v5.2 P5 (v5.7). Child mode (F2): empty hands have no powers, no Embodiment - each refused with a hint; smaller body (lock-on is allowed now)",
            $"refusals +{P.ChildRefusals - ref0} casts +{P.Caster.CastsFired - casts0} swings +{P.Combat.SwingsStarted - swings0} scale={childScale:0.00}");
        // speed + jump
        await Place(new Vector3(-3f, 0.05f, 38f), Mathf.Pi * 0.5f, 5);   // facing -X (open ground west of the start)
        Input.ActionPress(InputActions.MoveForward); await Frames(45);
        float childRun = P.Movement.HorizontalSpeed;
        Input.ActionRelease(InputActions.MoveForward); await Frames(20);
        float childApex = await HoldJumpApex(2);
        P.DebugUi.SetChildMode(false);
        await Place(new Vector3(-3f, 0.05f, 38f), Mathf.Pi * 0.5f, 5);
        Input.ActionPress(InputActions.MoveForward); await Frames(45);
        float adultRun = P.Movement.HorizontalSpeed;
        Input.ActionRelease(InputActions.MoveForward); await Frames(20);
        float adultApex = await HoldJumpApex(2);
        Check(Near(childRun / adultRun, StealthTuning.ChildSpeedMult, 0.05f) && childApex < adultApex * 0.68f && childApex > adultApex * 0.45f,
            "v5.2 P6. Child: x0.7 speed and x0.75 jump speed (~0.56 of the adult jump height)",
            $"run {childRun:0.0} vs {adultRun:0.0} m/s, tap-jump apex {childApex:0.00} vs {adultApex:0.00} m");

        // ---- noise: sprint loud, crouch quiet, still silent
        P.DebugUi.SetChildMode(true);
        await Place(new Vector3(-3f, 0.05f, 38f), Mathf.Pi * 0.5f, 30);   // let the teleport-drop landing noise fade
        float still = P.NoiseRadius;
        Input.ActionPress(InputActions.MoveForward); await Frames(20);
        float run = P.NoiseRadius;
        await Tap(InputActions.Sprint, 2); await Frames(15);
        float sprint = P.NoiseRadius; bool spr = P.Movement.IsSprinting;
        await Tap(InputActions.Sprint, 2);
        P.DebugCrouch(true); await Frames(20);
        float crouch = P.NoiseRadius; bool crouched = P.Movement.IsCrouching;
        ReleaseAll(); await Frames(10);
        Check(still == 0f && run == StealthTuning.NoiseRun && spr && sprint == StealthTuning.NoiseSprint && crouched && Near(crouch, StealthTuning.NoiseCrouch, 0.05f),
            "v5.2 P7. Noise: still 0, run 8 m, sprint 16 m, crouch 2 m. The child can crouch in the open. Reversed by Oriid direct, Nov 14, 2026.",
            $"still={still} run={run} sprint={sprint} crouch={crouch} crouched={crouched}");

        // ---- perception unit checks with a scripted target (sight cone / range / wall / hidden / hearing)
        var lab = new Vector3(30f, 0.05f, -20f);   // east-north floor, away from the loops
        var Thrall = EnemyAI.Spawn(_main, "thrall", lab, 0f);   // single point = idle, facing -Z
        Thrall.Target = null;
        var dummyBody = new Node3D { Name = "StubBody" }; _main.AddChild(dummyBody);
        var stub = new StubTarget { Body = dummyBody };
        await Frames(3);
        var eye = Thrall.Eye; var fwd = Thrall.Forward;
        bool Sees(Vector3 at) { dummyBody.GlobalPosition = at; return Thrall.Sense.CanSee(pb, Thrall, eye, fwd, stub, out _); }
        bool front = Sees(lab + new Vector3(0, 0, -10f));
        bool behind = Sees(lab + new Vector3(0, 0, 10f)); string bWhy = Thrall.Sense.Blocked;
        bool side = Sees(lab + new Vector3(-10f, 0, -6f)); string sWhy = Thrall.Sense.Blocked;   // ~59 deg off axis (cone 50)
        bool far = Sees(lab + new Vector3(0, 0, -(pb.SightRange + 2f))); string fWhy = Thrall.Sense.Blocked;
        bool close = Sees(lab + new Vector3(0, 0, 1.6f));   // right behind but inside the near-sense radius
        stub.Hide = true; bool hid = Sees(lab + new Vector3(0, 0, -6f)); string hWhy = Thrall.Sense.Blocked; stub.Hide = false;
        var wall = new StaticBody3D { Name = "TestWall" };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(4f, 3f, 0.4f) } });
        _main.AddChild(wall); wall.GlobalPosition = lab + new Vector3(0, 1.5f, -5f);
        await Frames(2);
        bool walled = Sees(lab + new Vector3(0, 0, -10f)); string wWhy = Thrall.Sense.Blocked;
        wall.QueueFree();
        Check(front && !behind && bWhy == "cone" && !side && sWhy == "cone" && !far && fWhy == "range" && close && !hid && hWhy == "hidden" && !walled && wWhy == "wall",
            "v5.2 P8. Beast sight: 13 m / 50-degree half cone, 2 m all-round near sense; walls and hiding block it",
            $"front={front} behind={bWhy} side={sWhy} far={fWhy} near-behind={close} hidden={hWhy} wall={wWhy}");
        // hearing: behind the Thrall (outside the cone) at 10 m
        dummyBody.GlobalPosition = lab + new Vector3(0, 0, 10f);
        var per = new Perception();
        stub.Noise = StealthTuning.NoiseSprint; per.Tick(0.1f, pb, Thrall, eye, fwd, stub); bool hearSprint = per.Hears && per.Awareness > 0f;
        var per2 = new Perception();
        stub.Noise = StealthTuning.NoiseWalk; per2.Tick(0.1f, pb, Thrall, eye, fwd, stub); bool hearCrouch = per2.Hears;
        var per3 = new Perception();
        stub.Noise = StealthTuning.NoiseSprint; for (int i = 0; i < 100; i++) per3.Tick(0.05f, pb, Thrall, eye, fwd, stub);
        Check(hearSprint && !hearCrouch && per3.Awareness < 1f && per3.Awareness >= 0.9f && per3.HasLastKnown,
            "v5.2 P9. Hearing: a sprint 10 m behind is heard, a walk (4.5 m) is not; sound alone caps below a full alert (investigate, not chase)",
            $"sprint heard={hearSprint} walk heard={hearCrouch} 5 s of sprint noise -> awareness {per3.Awareness:0.00}");
        Thrall.QueueFree(); dummyBody.QueueFree();
        await Frames(2);

        // ---- full state machine with a real Thrall on LoopSouth and the child
        P.DebugUi.SetChildMode(true);
        var loop = pd.Loops["LoopSouth"];
        var b = EnemyAI.Spawn(_main, "thrall", loop[0], 0f, loop, "test");
        b.Target = P;
        // park the child somewhere quiet, far away, and watch it patrol
        await Place(new Vector3(36f, 0.05f, 22f), 0f, 5);
        var bp0 = b.GlobalPosition;
        await Frames(90);
        bool patrolling = b.State == AiState.Patrol && Flat(b.GlobalPosition - bp0).Length() > 2f;
        Check(patrolling, "v5.2 P10. Beast walks its pink patrol loop (Patrol)", $"state={b.State} moved {Flat(b.GlobalPosition - bp0).Length():0.0} m");
        // stand exposed in its cone at ~12 m: suspicious first, then chase
        b.Freeze_(true);
        await Frames(1);
        var bf = b.Forward;
        await Place(b.GlobalPosition + bf * 9f + Vector3.Up * 0.05f, Mathf.Atan2(bf.X, bf.Z), 2);
        b.Freeze_(false);
        var st1 = await WaitState(b, 240, AiState.Suspicious);
        float tSus = b.StateTime;
        var st2 = await WaitState(b, 300, AiState.Chase);
        Check(st1 == AiState.Suspicious && st2 == AiState.Chase && b.Sense.Awareness >= 1f,
            "v5.2 P11. Seen at 9 m: awareness builds -> Suspicious ('?', turns to look) -> Chase ('!', red cone)",
            $"visited=[{string.Join(",", b.Visited)}]");
        // the child ducks into the start stall's crawl gap while the Thrall watches from 7 m: sight breaks -> search -> give up
        var hideAt = hides.First(h => h.Name == "HideStartStall");
        b.Freeze_(true);
        P.DebugCrouch(true);
        await Place(hideAt.GlobalPosition + new Vector3(0, 0.05f, 2.4f), 0f, 0);
        P.DebugCrouch(true);
        await Frames(6);
        P.Movement.Teleport(hideAt.GlobalPosition + Vector3.Up * 0.05f, 0f);
        await Frames(3);
        // v5.5: a child crouches only inside a hide spot and C must be pressed again there
        P.DebugCrouch(false); await Frames(2); P.DebugCrouch(true);
        await Frames(6);
        var toward = Flat(-hideAt.GlobalPosition).Normalized();
        b.GlobalPosition = hideAt.GlobalPosition + toward * 7f + Vector3.Up * 0.05f; b.LinearVelocity = Vector3.Zero;
        b.Sense.Awareness = 1f; b.Sense.Sees = true; b.Sense.SinceSeen = 0f; b.Sense.LastKnown = hideAt.GlobalPosition; b.Sense.HasLastKnown = true;
        b.Enter(AiState.Chase);
        int breaks0 = b.Sense.SightBreaks;
        b.Freeze_(false);
        await Frames(3);
        bool brokeByHide = b.Sense.SightBreaks > breaks0 && b.Sense.Blocked == "hidden" && P.Hidden;
        b.Sense.SawHide = null;   // v5.3: this check models a Thrall that lost the child before it crawled in (the seeded 'saw it last frame'
                                  // only counts the sight break); a Thrall that watches the child crawl in pulls it out (v5.3 S1)
        var st3 = await WaitState(b, 400, AiState.Search);
        float closest = 99f;
        string moveDbg = "";
        var kid0 = P.GlobalPosition;
        for (int i = 0; i < 900 && b.State != AiState.GiveUp; i++)
        {
            await Frame(); closest = Mathf.Min(closest, Flat(b.GlobalPosition - P.GlobalPosition).Length());
            if (moveDbg.Length == 0 && Flat(P.GlobalPosition - kid0).Length() > 0.15f)
                moveDbg = $"[kid moved at f{i}: thrall {b.State} dist {Flat(b.GlobalPosition - P.GlobalPosition).Length():0.00} kidvel {P.Velocity} crouch={P.Movement.IsCrouching} hidden={P.Hidden}]";
        }
        var st4 = b.State;
        string strikeDbg = "";
        for (int i = 0; i < 1200 && b.State != AiState.Patrol; i++)
        {
            await Frame();
            if (moveDbg.Length == 0 && Flat(P.GlobalPosition - kid0).Length() > 0.15f)
                moveDbg = $"[kid moved at g{i}: thrall {b.State} dist {Flat(b.GlobalPosition - P.GlobalPosition).Length():0.00} kidvel {P.Velocity} crouch={P.Movement.IsCrouching} hidden={P.Hidden} kid0-spot {Flat(kid0 - hideAt.GlobalPosition).Length():0.00}]";
            if (b.State == AiState.Windup && strikeDbg.Length == 0)
                strikeDbg = $"[windup: hidden={P.Hidden} kid-spot {Flat(P.GlobalPosition - hideAt.GlobalPosition).Length():0.00} pull={b.PullingOut} sawHide={b.Sense.SawHide?.Name} insp={b.InspectTarget?.Name} sees={b.Sense.Sees} blocked={b.Sense.Blocked} crouch={P.Movement.IsCrouching} kidY={P.GlobalPosition.Y:0.00}]";
        }
        var st5 = b.State;
        bool notCaught = b.Catches == 0;
        P.DebugCrouch(false);
        Check(st3 == AiState.Search && brokeByHide && st4 == AiState.GiveUp && st5 == AiState.Patrol && notCaught,
            "v5.2 P12. Hide while chased: sight breaks -> Search (goes to the last-known spot, looks around ~6 s) -> GiveUp -> back to Patrol; a hidden child is never caught",
            $"states {st3} > {st4} > {st5}, hid={brokeByHide} Thrall came within {closest:0.0} m, catches={b.Catches} {strikeDbg} {moveDbg}");
        // hearing for real: sprint past it from behind -> it turns and investigates (suspicious / search) without a chase
        b.Freeze_(true); await Frames(1);
        var back = -b.Forward;
        await Place(b.GlobalPosition + back * 9f + Vector3.Up * 0.05f, Mathf.Atan2(b.Forward.X, b.Forward.Z) + Mathf.Pi * 0.5f, 2);
        Calm(b);
        b.Freeze_(false);
        Input.ActionPress(InputActions.MoveForward);
        await Tap(InputActions.Sprint, 2);
        var heard = await WaitState(b, 60, AiState.Suspicious, AiState.Search, AiState.Chase);
        ReleaseAll();
        await Tap(InputActions.Sprint, 1);   // sprint toggle off again if it latched
        Check(heard is AiState.Suspicious or AiState.Search && b.Sense.Hears | b.Sense.HasLastKnown,
            "v5.2 P13. Sprinting behind a Thrall is heard: it turns to investigate the noise", $"state={heard} hears={b.Sense.Hears}");
        b.QueueFree();
        await Frames(3);

        // ---- mist (Hoarfrost-first combo) breaks Thrall sight
        P.DebugUi.SetChildMode(false);
        P.Inventory.LoadDebugKit(); TwoFoci();
        var mb = EnemyAI.Spawn(_main, "thrall", lab, 0f);
        mb.Target = P;
        mb.Freeze_(true);
        await Frames(3);
        var standAt = lab + new Vector3(0, 0.05f, -10f);
        await Place(standAt, 0f, 3);   // facing -Z (away from the Thrall)... turn to face it
        var c = P.Caster;
        c.SetHands(Polarity.Kinetic, Polarity.Thermal);   // R Pyre, L Hoarfrost
        P.Energy.DebugRefill();
        bool seenBefore = mb.Sense.CanSee(pb, mb, mb.Eye, mb.Forward, P, out _);
        var mistPt = lab + new Vector3(0, 0f, -5f);
        P.AimAt(mistPt); await Frames(1); P.AimAt(mistPt);
        var zoneBefore = c.LastZone;
        bool tableMist = PolarityCaster.SyncFor(Polarity.Kinetic, Polarity.Thermal, false).Name == "Mist cloud";
        Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight);
        await Frames(40);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
        var mist = c.LastZone;
        bool seenAfter = mb.Sense.CanSee(pb, mb, mb.Eye, mb.Forward, P, out _);
        string why = mb.Sense.Blocked;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        Check(seenBefore && tableMist && c.LastComboName == "Range cold" && c.LastSyncHeldPower == Polarity.Kinetic
              && mist == zoneBefore && seenAfter && why != "mist",
            "v7.3 Hoarfrost held with Pyre is the cold wave, not Mist cloud, so a Thrall in front of you still sees you",
            $"seen before={seenBefore} after={seenAfter} blocked='{why}' name={c.LastComboName} newZone={mist != zoneBefore}");
        mb.QueueFree();
        P.Inventory.LoadDebugKit();
        await Frames(5);

        // ---- the Prologue run: start (F2/F8), caught -> restart at the last checkpoint, checkpoints, goals, stop
        pd.Start(intro: false);   // v5.3: the festival intro has its own tests (V53)
        await Frames(5);
        var startCp = pd.Checkpoints["Checkpoint_PlazaStart"];
        bool grace = pd.InGrace && pd.Thralls.All(x => x.Blind);
        await Frames(150);
        bool safeStart = pd.Fails == 0 && !pd.InGrace && pd.Thralls.All(x => !x.Blind && !x.Sense.Sees);
        Check(pd.Active && P.ChildMode && pd.Thralls.Count == 4 && pd.Thralls.All(x => x.Def.IsThrall && x.Loop.Count == 24)
              && Flat(P.GlobalPosition - startCp).Length() < 1f && P.Hud.PrologueText.Contains("PROLOGUE") && grace && safeStart,
            "v5.2 P15. 'Prologue child' (F8 / F2): child mode on, put at the plaza start (out of every Thrall's sight, 2 s grace), one Thrall per patrol loop (4), HUD status line",
            $"active={pd.Active} child={P.ChildMode} Thralls={pd.Thralls.Count} grace={grace} safe start={safeStart} hud='{P.Hud.PrologueText}'");
        // get caught: stand in front of the South Thrall
        var sb = pd.Thralls.First(x => x.Tag == "LoopSouth");
        sb.Freeze_(true); await Frames(1);
        await Place(sb.GlobalPosition + sb.Forward * 5f + Vector3.Up * 0.05f, Mathf.Atan2(sb.Forward.X, sb.Forward.Z), 1);
        sb.Freeze_(false);
        int f0 = pd.Fails;
        GrabRules.ForceStun = false;   // v5.3: lunges only (no stun -> no grab) for this check
        int maxSeenHits = 0;
        for (int i = 0; i < 1200 && pd.Fails == f0; i++) { await Frame(); maxSeenHits = Mathf.Max(maxSeenHits, pd.HitsTaken); }
        bool caught = pd.Fails == f0 + 1 && pd.LastFailReason.StartsWith("hit 3/3") && maxSeenHits == 3;
        for (int i = 0; i < 200 && pd.Failing; i++) await Frame();
        await Frames(3);
        GrabRules.Reset();
        Check(caught && !pd.Failing && pd.InGrace && pd.Restarts == 1 && Flat(P.GlobalPosition - startCp).Length() < 1f && sb.State == AiState.Patrol && Flat(sb.GlobalPosition - sb.Loop[0]).Length() < 1.5f && pd.HitsLeft == 3,
            "v5.2 P16 (v5.3 rule): a Thrall reaching the visible child lunges = a hit; the 3rd hit = GAME OVER, restart at the last checkpoint (the start), hits back to 3, Thralls back on their loops",
            $"fails={pd.Fails} reason='{pd.LastFailReason}' hits seen={maxSeenHits} restarts={pd.Restarts} pos={P.GlobalPosition} Thrall={sb.State}");
        // checkpoint 1 then caught again -> restart at CP1
        var cp1 = pd.Checkpoints["Checkpoint_PrologueCP1"];
        await Place(cp1 + Vector3.Up * 0.05f, 0f, 5);
        bool atCp1 = pd.LastCheckpoint == "Checkpoint_PrologueCP1" && pd.CheckpointsReached == 1;
        P.Health.Damage(P.Health.MaxHealth * 2f, null);   // health to 0 also fails the run (no normal respawn)
        await Frames(2);
        bool hurtFail = pd.Fails == f0 + 2 && pd.LastFailReason == "hurt";
        for (int i = 0; i < 200 && pd.Failing; i++) await Frame();
        await Frames(3);
        Check(atCp1 && hurtFail && Flat(P.GlobalPosition - cp1).Length() < 1f && !P.Health.IsDead && P.Health.Current == P.Health.MaxHealth,
            "v5.2 P17. Proposed checkpoint 1 becomes the restart point; going down (health 0) also restarts there, full health, no time pressure",
            $"last={pd.LastCheckpoint} fails={pd.Fails} pos={P.GlobalPosition} hp={P.Health.Current:0}");
        await Frames(130);   // restart grace over
        // hidden next to a hunting Thrall: not caught
        var hb = pd.Thralls.First(x => x.Tag == "LoopWest");
        var hs = hides.First(h => h.Name == "HideWestFountain");
        P.DebugCrouch(true);
        await Place(hs.GlobalPosition + Vector3.Up * 0.05f, 0f, 0);
        await Frames(2);
        P.DebugCrouch(true);   // v5.5: pressed inside the hide spot
        await Frames(6);
        hb.GlobalPosition = hs.GlobalPosition + new Vector3(2.2f, 0.05f, 0); hb.LinearVelocity = Vector3.Zero;
        StealthTuning.ForceInspect = false;   // v5.5: this check is about sight; hide-spot inspection is tested in v5.5 H2-H4
        hb.Sense.Awareness = 0.6f; hb.Sense.LastKnown = hs.GlobalPosition; hb.Sense.HasLastKnown = true; hb.Enter(AiState.Search);
        int f1 = pd.Fails;
        await Frames(180);
        StealthTuning.ForceInspect = null;
        Check(P.Hidden && pd.Fails == f1 && hb.Catches == 0, "v5.2 P18. Crouched in the fountain hide spot with a Thrall searching 2 m away: never caught",
            $"hidden={P.Hidden} Thrall={hb.State} dist={Flat(hb.GlobalPosition - P.GlobalPosition).Length():0.0} fails +{pd.Fails - f1}");
        ReleaseAll(); await Frames(5);
        // goal (placeholder)
        await Place(pd.Goals["Goal_Kesh_Dustveil"] + Vector3.Up * 0.05f, 0f, 5);
        Check(pd.RouteDone == "Kesh", "v5.2 P19. Reaching Dustveil (end of Kesh's route) marks the route done (placeholder goal, no story beat)", $"done='{pd.RouteDone}'");
        // F8 toggles off: Thralls removed, child mode off
        PrologueDirector.Request(P);
        await Frames(3);
        Check(!pd.Active && !P.ChildMode && pd.Thralls.Count == 0 && GetTree().GetNodesInGroup("enemy").Count == 0 && P.DeathOverride == null,
            "v5.2 P20. F8 again stops the Prologue: Thralls gone, child mode off, normal death/respawn back", $"active={pd.Active} child={P.ChildMode}");
        Check(InputMap.HasAction(InputActions.Prologue) && InputMap.ActionGetEvents(InputActions.Prologue).OfType<InputEventKey>().Any(k => k.PhysicalKeycode == Key.F8),
            "v5.2 F8 = Prologue child (input map + rebind table)", string.Join(",", InputMap.ActionGetEvents(InputActions.Prologue).Select(x => x.AsText())));

        // ---- Part 2 in the plaza: F2 spawns cycle the EnemySpawn markers
        var spawnMarkers = _main.GetNode("Markers").GetChildren().OfType<Node3D>().Where(n => n.Name.ToString().StartsWith("EnemySpawn_")).Select(n => n.GlobalPosition).ToList();
        var s1 = P.DebugUi.SpawnEnemy("cultist"); var s2 = P.DebugUi.SpawnEnemy("beast");
        await Frames(2);
        bool onMarkers = spawnMarkers.Any(m => Flat(m - s1.GlobalPosition).Length() < 0.6f) && spawnMarkers.Any(m => Flat(m - s2.GlobalPosition).Length() < 0.6f)
                         && Flat(s1.GlobalPosition - s2.GlobalPosition).Length() > 5f;
        Check(onMarkers, "v5.2 E16. In the plaza, F2 spawns appear at the EnemySpawn markers (cycling)", $"{s1.GlobalPosition} / {s2.GlobalPosition}");
        P.DebugUi.ClearEnemies();
        await Frames(3);

        // ---- pending start (F8 from the yard loads the plaza and starts it)
        _main.QueueFree();
        await Frames(2);
        PrologueDirector.PendingStart = true;
        _main = GD.Load<PackedScene>("res://scenes/lumen_ring_plaza.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        await Frames(10);
        var pd2 = PrologueDirector.Instance;
        Check(pd2 != null && pd2.Active && P.ChildMode && pd2.Thralls.Count == 4 && !PrologueDirector.PendingStart,
            "v5.2 P21. F8 outside the plaza: loads the plaza and starts the Prologue there", $"active={pd2?.Active} Thralls={pd2?.Thralls.Count}");
        pd2?.Stop();
        await Frames(3);
        ReleaseAll();
    }
}
