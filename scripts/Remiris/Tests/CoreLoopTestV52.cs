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
        Check(new[] { "child", "festival", "cultist", "beast", "clearenemies" }.All(k => dm.Buttons.ContainsKey(k)),
            "v5.2 F2 menu: Child mode, Festival (New Game), Spawn cultist, Spawn beast, Clear enemies", string.Join(",", dm.Buttons.Keys.Where(k => k is "child" or "festival" or "cultist" or "beast" or "clearenemies")));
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
        Check(InputMap.HasAction(InputActions.Prologue) && InputMap.ActionGetEvents(InputActions.Prologue).OfType<InputEventKey>().Any(k => k.PhysicalKeycode == Key.F8),
            "v5.2 F8 = Prologue child (input map + rebind table)", string.Join(",", InputMap.ActionGetEvents(InputActions.Prologue).Select(x => x.AsText())));

        // ---- Part 2 in the plaza: F2 spawns cycle the EnemySpawn markers
        var spawnMarkers = _main.GetNode("Markers").GetChildren().OfType<Node3D>().Where(n => n.Name.ToString().StartsWith("EnemySpawn_")).Select(n => n.GlobalPosition).ToList();
        var s1 = P.DebugUi.SpawnEnemy("cultist"); var s2 = P.DebugUi.SpawnEnemy("beast");
        await Frames(2);
        bool onMarkers = spawnMarkers.Any(m => Flat(m - s1.GlobalPosition).Length() < 0.6f) && spawnMarkers.Any(m => Flat(m - s2.GlobalPosition).Length() < 0.6f)
                         && Flat(s1.GlobalPosition - s2.GlobalPosition).Length() > 5f;
        Check(onMarkers, "v5.2 E16. In the plaza, F2 spawns appear at the EnemySpawn markers (cycling)", $"{s1.GlobalPosition} / {s2.GlobalPosition}");
    }
}
