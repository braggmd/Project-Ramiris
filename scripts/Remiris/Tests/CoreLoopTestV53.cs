using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>v5.3 tests: the shared, origin-neutral Festival run (festival intro, 3 hits, lunge / stun / grab / escape,
/// game over + restart, checkpoints, exit), the child camera, the hide-spot pull-out and Thrall obstacle steering.</summary>
public partial class CoreLoopTest
{
    static readonly Vector3 Arena53 = new(30f, 0.05f, 15f);   // open east floor: no checkpoint, goal or hide spot near

    /// <summary>One Thrall (LoopSouth) live 2.2 m in front of the child at the arena, the rest frozen; grace waited out.</summary>
    async Task<EnemyAI> ThrallAt(PrologueDirector pd, Vector3 at, string tag = "LoopSouth")
    {
        for (int i = 0; i < 240 && (pd.InGrace || pd.Failing); i++) await Frame();
        var b = pd.Thralls.First(x => x.Tag == tag);
        foreach (var x in pd.Thralls) x.Freeze_(x != b);
        await Place(at, 0f, 2);   // yaw 0 = facing -Z, toward the Thrall
        b.GlobalPosition = at + new Vector3(0, 0.05f, -2.2f); b.LinearVelocity = Vector3.Zero;
        b.Holding = false;
        b.Sense.Reset(); b.Sense.Awareness = 1f; b.Sense.LastKnown = at; b.Sense.HasLastKnown = true; b.Sense.SinceSeen = 0f;
        b.Enter(AiState.Chase);
        return b;
    }

    async Task WaitRun(PrologueDirector pd, int frames, System.Func<bool> until)
    {
        for (int i = 0; i < frames && !until(); i++) await Frame();
    }

    /// <summary>v5.4: tap the Embodiment key (F) - the skill-check input.</summary>
    async Task TapF()
    {
        Input.ActionPress(InputActions.Embodied); await Frame(); Input.ActionRelease(InputActions.Embodied); await Frame();
    }

    /// <summary>v5.4: wait for the needle to be inside the zone, then press F.</summary>
    async Task SkillHit(PrologueDirector pd)
    {
        for (int i = 0; i < 200 && pd.Grabbed && !(pd.NeedleInZone && pd.NeedleDeg > pd.SkillZoneStart + 8f); i++) await Frame();
        await TapF();
    }

    async Task V53Tests()
    {
        StealthTuning.DarknessAffectsSight = true;   // v5.6 default back on (the v5.2 plaza block turns it off)
        ReleaseAll();
        DebugSettings.Reset(); Engine.TimeScale = 1f; GrabRules.Reset();
        PrologueDirector.SpawnPathGroups = false;   // v5.4: the v5.3 suite tests the hub Thralls on their own
        var pd = PrologueDirector.Instance;
        if (pd.Active) pd.Stop();
        await Frames(3);

        // ---- layout: neutral exit, festival dressing, F2 rows, no GrabMode left
        var exitM = _main.GetNodeOrNull<Node3D>("Markers/Goal_FestivalExit");
        int lanterns = _main.GetNode("Glow").GetChildren().Count(n => n.Name.ToString().StartsWith("FestivalLantern"));
        Check(exitM != null && pd.Goals.ContainsKey("Goal_FestivalExit") && pd.CrowdSpots.Count >= 30 && lanterns >= 60
              && _main.FindChild("FestivalExitSign", true, false) != null,
            "v5.3 F1. Plaza: neutral FESTIVAL EXIT gate (placeholder goal) past checkpoint 2, festival lantern strings, crowd markers",
            $"exit={exitM?.GlobalPosition} crowd={pd.CrowdSpots.Count} lanterns={lanterns}");
        var dm = P.DebugUi;
        Check(new[] { "stunmode", "handler", "skipintro", "hits3", "prologue" }.All(k => dm.Buttons.ContainsKey(k)) && !dm.Buttons.Keys.Any(k => k.Contains("grabmode") || k == "escapecost")
              && System.Type.GetType("Remiris.AI.GrabMode") == null,
            "v5.3 F2 menu (v5.4): Festival run (F8), Lunge stun chance/always/never, Spawn handler, Skip cutscene, Hits back to 3; GrabMode and the escape-cost toggle are gone (ruled)",
            string.Join(",", dm.Buttons.Keys.Where(k => k is "stunmode" or "handler" or "skipintro" or "hits3")));

        // ---- Thrall steering around plaza obstacles (fountain rim, dais)
        async Task<(float best, float t, int stuck)> Walk(Vector3 from, Vector3 to)
        {
            var nb = EnemyAI.Spawn(_main, "thrall", from, 0f);
            nb.Blind = true;
            await Frames(2);
            nb.DebugGoTo(to);
            float best = 99f; int f = 0;
            for (; f < 960; f++) { await Frame(); best = Mathf.Min(best, Flat(nb.GlobalPosition - to).Length()); if (best < 1.5f) break; }
            int st = nb.CircleSteers; nb.QueueFree(); await Frames(1);
            return (best, f / 60f, st);
        }
        var (fb, ft, fs) = await Walk(new Vector3(-27f, 0.05f, 2.5f), new Vector3(-12f, 0.05f, 2.5f));      // through the west fountain
        var (db, dt, ds) = await Walk(new Vector3(0f, 0.05f, -11.5f), new Vector3(0f, 0.05f, 11.5f));       // through the dais
        Check(fb < 1.5f && db < 1.5f && ft < 16f && dt < 16f,
            "v5.3 N1. Thralls steer around plaza obstacles (tangent routing round the dais / fountains / posts, feelers, stuck slide): across the west fountain and across the dais (past the Cascade conduit pinch) without getting stuck",
            $"fountain best={fb:0.0} m in {ft:0.0}s (tangent steers {fs}) | dais best={db:0.0} m in {dt:0.0}s (tangent steers {ds})");

        // ---- festival framing (v5.4): F8 -> the city-centre chaos cutscene -> flee
        float adultH = P.Cam.RigHeight;
        pd.Start();
        await Frames(4);
        bool fest = pd.Phase == RunPhase.Cutscene && pd.CrowdCount == pd.CrowdSpots.Count && pd.Thralls.Count == 4 && pd.Thralls.All(b => b.Dormant && !b.Visible)
                    && P.Hud.LetterboxVisible && P.Hud.CaptionText.Contains("Equinox Festival") && !P.Hud.Pips.Visible && P.ChildMode;
        Check(fest, "v5.3 F3 (v5.4). F8 starts the Festival run with the cutscene: crowd out, lanterns lit, Thralls not there yet, letterbox + caption",
            $"phase={pd.Phase} crowd={pd.CrowdCount} dormant={pd.Thralls.Count(b => b.Dormant)} caption='{P.Hud.CaptionText}'");
        await Frames(60);
        Check(P.Cam.RigHeight < StealthTuning.ChildCamHeight + 0.08f && P.Cam.BoomLength < StealthTuning.ChildCamBoom + 0.15f && adultH > 1.5f,
            "v5.3 C1. The camera lowers for the child (rig 1.55 -> 1.15 m, boom 3.5 -> 2.8 m, eased)", $"rig {adultH:0.00} -> {P.Cam.RigHeight:0.00} boom={P.Cam.BoomLength:0.00}");
        await WaitRun(pd, 2200, () => pd.CutsceneT > PrologueDirector.BurstTime + 1.1f);
        var breach = _main.GetNode<Node3D>("Markers/Cascade1Breach").GlobalPosition;
        bool attack = pd.Phase == RunPhase.Cutscene && pd.ThrallsEmerged && pd.Thralls.All(b => !b.Dormant && b.Visible && b.Blind && Flat(b.GlobalPosition - breach).Length() < 8f);
        await Frames(30);
        Check(attack && pd.CrowdCount > 0, "v5.3 F4 (v5.4). In the cutscene the 4 Thralls burst out of the Cascade breach (can't sense you), the crowd scatters",
            $"phase={pd.Phase} Thralls at breach={attack} crowd={pd.CrowdCount}");
        await WaitRun(pd, 600, () => pd.Phase == RunPhase.Flee);
        await Frames(2);
        Check(pd.Phase == RunPhase.Flee && pd.CrowdCount == 0 && P.Hud.CardText.StartsWith("RUN. HIDE.") && P.Hud.PipText == "3/3" && pd.HitsLeft == 3 && pd.GoalName == "Goal_FestivalExit",
            "v5.3 F5. Then the flee: 'RUN. HIDE.' card, 3 hit pips on the HUD, goal = the festival exit (Citadel Spine stair)",
            $"phase={pd.Phase} pips={P.Hud.PipText} goal={pd.GoalName} card='{P.Hud.CardText.Split('\n')[0]}'");
        pd.Stop(); await Frames(2);
        pd.Start(); await Frames(3);
        Input.ActionPress(InputActions.Use); await Frames(2); Input.ActionRelease(InputActions.Use); await Frames(2);
        Check(pd.Phase == RunPhase.Flee && pd.Thralls.All(b => !b.Dormant && b.State == AiState.Patrol), "v5.3 F6. E skips the cutscene straight to the flee (Thralls on their loops)", $"phase={pd.Phase}");

        // ---- lunge: 1 hit, knockback, stagger, invulnerability (no stun this time)
        GrabRules.ForceStun = false;
        var b1 = await ThrallAt(pd, Arena53);
        int h0 = pd.HitsTaken;
        await WaitRun(pd, 300, () => pd.HitsTaken > h0);
        b1.Freeze_(true);
        var afterHit = P.GlobalPosition;
        bool hit1 = pd.HitsLeft == 2 && b1.LastAttackKind == ThrallAttack.Lunge && pd.Grabs == 0 && pd.Invulnerable && P.StaggerT > 0f && P.BlinkT > 0f && !P.Stunned;
        await Frames(2);
        Check(hit1 && P.Hud.PipText == "2/3" && P.Hud.HitFlash > 0.1f && P.LastKnockback.Length() > 5f,
            "v5.3 H1. A Thrall lunge (0.35 s telegraph) connects = 1 hit: HUD pips 3 -> 2, red flash, knockback, stagger, ~1.5 s invulnerable (blink)",
            $"hits={pd.HitsLeft} kind={b1.LastAttackKind} inv={pd.InvulnT:0.00} stagger={P.StaggerT:0.00} knock={P.LastKnockback.Length():0.0} pips={P.Hud.PipText}");
        await Frames(12);
        bool staggerMoved = Flat(P.GlobalPosition - Arena53).Length() > 0.8f;
        bool ignored = !pd.ChildHit(b1, true) && pd.HitsLeft == 2 && pd.HitsIgnored >= 1;
        Check(staggerMoved && ignored, "v5.3 H2. While invulnerable, another hit is ignored (still 2)", $"moved {Flat(P.GlobalPosition - Arena53).Length():0.0} m, ignored={pd.HitsIgnored}");
        await Frames(Mathf.CeilToInt(StealthTuning.HitInvulnerable * 60f) + 2);
        bool landed = pd.ChildHit(b1, true) && pd.HitsLeft == 1;
        Check(landed && pd.Invulnerable, "v5.3 H3. After the invulnerability runs out, the next hit counts (2 -> 1)", $"hits={pd.HitsLeft}");

        // ---- 3rd hit = GAME OVER -> restart at the last checkpoint (the start), hits restored
        await Frames(Mathf.CeilToInt(StealthTuning.HitInvulnerable * 60f) + 2);
        int fails0 = pd.Fails;
        pd.ChildHit(b1, true);
        await Frames(2);
        bool over = pd.Fails == fails0 + 1 && pd.Phase == RunPhase.GameOver && pd.LastFailReason.StartsWith("hit 3/3") && P.Hud.CardText.StartsWith("GAME OVER") && pd.HitsLeft == 0;
        await WaitRun(pd, 200, () => !pd.Failing);
        await Frames(3);
        var startCp = pd.Checkpoints["Checkpoint_PlazaStart"];
        Check(over && pd.Phase == RunPhase.Flee && pd.HitsLeft == 3 && Flat(P.GlobalPosition - startCp).Length() < 1f && P.Hud.PipText == "3/3",
            "v5.3 H4. The 3rd hit = GAME OVER card, then restart at the last checkpoint (the start) with all 3 hits back",
            $"reason='{pd.LastFailReason}' phase={pd.Phase} hits={pd.HitsLeft} pos={P.GlobalPosition}");

        // ---- lunge can stun; only a stunned child is grabbed; grabbed at full hits = one escape
        GrabRules.ForceStun = true;
        var b2 = await ThrallAt(pd, Arena53);
        h0 = pd.HitsTaken; int g0 = pd.Grabs;
        await WaitRun(pd, 300, () => pd.HitsTaken > h0);
        bool stunned = P.Stunned && pd.Stuns == 1 && pd.StunFromHits == 3 && pd.HitsLeft == 2 && pd.Grabs == g0;
        await Frames(30);   // let the knockback land
        Input.ActionPress(InputActions.MoveForward); await Frames(20);
        float stunSpeed = P.Movement.HorizontalSpeed;
        Input.ActionRelease(InputActions.MoveForward);
        Check(stunned && stunSpeed < 1.0f, "v5.3 G1. A lunge hit can stun (40 % chance, always on a sprinting child; forced here): 1 hit + stunned, no movement",
            $"stunned={P.Stunned} stuns={pd.Stuns} hits={pd.HitsLeft} speed while stunned={stunSpeed:0.0}");
        await WaitRun(pd, 200, () => pd.Grabbed || pd.Fails > fails0 + 1);
        bool grabbed = pd.Grabbed && pd.Grabs == g0 + 1 && b2.LastAttackKind == ThrallAttack.Grab && b2.Holding && P.Grabbed && P.Hud.Skill.Visible;
        Check(grabbed && b1 != null, "v5.3 G2. Only a stunned child can be grabbed: the Thrall's next attack during the stun is a grab (unstunned, every attack is a lunge - H1: kind=Lunge, 0 grabs)",
            $"grabbed={pd.Grabbed} kind={b2.LastAttackKind} grabs={pd.Grabs}");
        await Frames(20);
        bool pinned = P.Grabbed && Flat(P.GlobalPosition - (b2.GlobalPosition + b2.Forward)).Length() < 0.4f;
        await SkillHit(pd);
        await Frames(2);
        Check(grabbed && pinned && !pd.Grabbed && pd.Escapes == 1 && pd.HitsLeft == 1 && !P.Stunned && b2.State == AiState.Stunned && pd.Fails == fails0 + 1,
            "v5.3 G3 (v5.4). Grabbed with full hits (3 before the stunning lunge): skill check - F in the zone = break free (costs 1 hit, the Thrall is stunned)",
            $"checks={pd.SkillChecks} escapes={pd.Escapes} hits={pd.HitsLeft} Thrall={b2.State}");
        b2.Freeze_(true);

        // ---- checkpoint: saves the restart point, hits stay, the escape comes back*
        await Frames(Mathf.CeilToInt(StealthTuning.HitInvulnerable * 60f));
        var cp1 = pd.Checkpoints["Checkpoint_PrologueCP1"];
        await Place(cp1 + Vector3.Up * 0.05f, 0f, 4);
        Check(pd.LastCheckpoint == "Checkpoint_PrologueCP1" && pd.HitsLeft == 1 && P.Hud.CardText.StartsWith("CHECKPOINT"),
            "v5.3 K1. Reaching a checkpoint saves it; hits stay at what you had (1), not refilled",
            $"last={pd.LastCheckpoint} hits={pd.HitsLeft}");

        // ---- grabbed at 2 or fewer hits = instant game over (no escape prompt)
        pd.DebugSetHits(2);
        var b3 = await ThrallAt(pd, Arena53);
        int f1 = pd.Fails; h0 = pd.HitsTaken; bool sawPrompt = false;
        for (int i = 0; i < 500 && pd.Fails == f1; i++) { await Frame(); sawPrompt |= pd.Grabbed; }
        bool instant = pd.Fails == f1 + 1 && !sawPrompt && pd.LastFailReason.StartsWith("grabbed") && pd.StunFromHits == 2 && P.Hud.CardText.StartsWith("GAME OVER");
        await WaitRun(pd, 200, () => !pd.Failing);
        await Frames(3);
        Check(instant && pd.HitsLeft == 3 && Flat(P.GlobalPosition - cp1).Length() < 1f,
            "v5.3 G4. Grabbed with 2 or fewer hits = GAME OVER at once (no escape), restart at the last checkpoint (checkpoint 1) with 3 hits",
            $"reason='{pd.LastFailReason}' prompt={sawPrompt} hits={pd.HitsLeft} pos={P.GlobalPosition}");

        // ---- v5.4: no escape limit - every grab at full health gets the skill check
        GrabRules.ForceStun = true;
        var b4 = await ThrallAt(pd, Arena53);
        await WaitRun(pd, 500, () => pd.Grabbed || pd.Failing);
        bool p1 = pd.Grabbed;
        await SkillHit(pd);
        await Frames(2);
        bool esc1 = p1 && !pd.Grabbed && pd.HitsLeft == 1;
        b4.Freeze_(true);
        await Frames(Mathf.CeilToInt(StealthTuning.HitInvulnerable * 60f) + 2);
        pd.DebugSetHits(3);
        var b5 = await ThrallAt(pd, Arena53, "LoopNorth");
        int f2 = pd.Fails; bool prompt2 = false;
        for (int i = 0; i < 500 && !prompt2 && pd.Fails == f2; i++) { await Frame(); prompt2 |= pd.Grabbed; }
        await SkillHit(pd);
        await Frames(2);
        Check(esc1 && prompt2 && pd.Fails == f2 && pd.Escapes >= 3,
            "v5.3 G5 (v5.4). No set escape frequency: grabbed again at full health (hits back to 3) = a second skill check, not a game over",
            $"first escape={esc1} second prompt={prompt2} escapes={pd.Escapes} fails={pd.Fails - f2}");
        b5.Freeze_(true);
        await Frames(Mathf.CeilToInt(StealthTuning.HitInvulnerable * 60f) + 2);
        pd.DebugSetHits(3);
        // the needle going round without a press = a miss = game over
        var b6 = await ThrallAt(pd, Arena53);
        await WaitRun(pd, 500, () => pd.Grabbed || pd.Failing);
        bool p3 = pd.Grabbed; int f3 = pd.Fails, sc3 = pd.SecondChecks;
        await WaitRun(pd, 450, () => pd.Fails > f3);
        Check(p3 && pd.Fails == f3 + 1 && pd.SecondChecks == sc3 + 1 && pd.LastFailReason.StartsWith("too slow"),
            "v5.3 G6 (v5.5). Not pressing F before the needle completes its sweep = a miss: the first costs a hit and opens a second check; letting that one run out too = GAME OVER (restart at the checkpoint)", $"second checks +{pd.SecondChecks - sc3} reason='{pd.LastFailReason}'");
        await WaitRun(pd, 200, () => !pd.Failing);
        await Frames(3);
        GrabRules.Reset();

        // ---- a Thrall that watches the child crawl into a hide spot pulls it out (a lunge hit)
        GrabRules.ForceStun = false;
        for (int i = 0; i < 240 && pd.InGrace; i++) await Frame();
        var hs = _main.GetNode<HideSpot>("Prologue/HideSpots/HideDaisLip");
        var toC = Vector3.Left;   // open floor west of the dais lip
        var b7 = pd.Thralls.First(x => x.Tag == "LoopWest");
        foreach (var x in pd.Thralls) x.Freeze_(x != b7);
        var outside = hs.GlobalPosition + toC * 2.2f + Vector3.Up * 0.05f;
        await Place(outside, Mathf.Atan2(toC.X, toC.Z), 2);
        b7.GlobalPosition = hs.GlobalPosition + toC * 5.5f + Vector3.Up * 0.05f; b7.LinearVelocity = Vector3.Zero;
        b7.Sense.Reset(); b7.Sense.Awareness = 1f; b7.Sense.LastKnown = outside; b7.Sense.HasLastKnown = true; b7.Sense.SinceSeen = 0f;
        b7.Enter(AiState.Chase);
        for (int i = 0; i < 60 && !b7.Sense.Sees; i++) await Frame();
        b7.Freeze_(true);
        bool sawFirst = b7.Sense.Sees;
        P.DebugCrouch(true); await Frames(6);
        P.Movement.Teleport(hs.GlobalPosition + Vector3.Up * 0.05f, 0f);
        // v5.5: the child crouches only inside the hide spot, so C is pressed again there
        await Frames(2); P.DebugCrouch(false); await Frames(1); P.DebugCrouch(true); await Frames(3);
        b7.Freeze_(false);
        await Frames(4);
        bool remembered = P.Hidden && b7.Sense.SawHide == hs;
        h0 = pd.HitsTaken;
        await WaitRun(pd, 400, () => pd.HitsTaken > h0);
        P.DebugCrouch(false);
        Check(sawFirst && remembered && pd.HitsTaken == h0 + 1 && b7.PullOuts == 1,
            "v5.3 S1. A Thrall that sees the child crawl into a hide spot remembers it and pulls the child out (lunge = 1 hit) - hiding only works unseen",
            $"saw={sawFirst} remembered={remembered} pullouts={b7.PullOuts} hits taken +{pd.HitsTaken - h0} Thrall={b7.State} dist={Flat(b7.GlobalPosition - P.GlobalPosition).Length():0.00} sawHide={b7.Sense.SawHide?.Name} windups={b7.Windups} attacks={b7.Attacks} inv={pd.Invulnerable} hidden={P.Hidden}");
        b7.Freeze_(true);
        GrabRules.Reset();
        await Frames(5);

        // ---- reach the exit = run complete (success card); goal hooks for the origin openings
        bool hook = pd.SetGoal("Goal_Kesh_Dustveil", "test goal") && pd.GoalName == "Goal_Kesh_Dustveil";
        pd.SetGoal("Goal_FestivalExit", "the festival exit");
        int done = 0; pd.RunCompleted += _ => done++;
        await Place(pd.GoalPos + Vector3.Up * 0.05f, 0f, 4);
        Check(pd.Completed && done == 1 && P.Hud.CardText.StartsWith(PrologueDirector.WinCardTitle) && pd.Thralls.All(b => b.Blind) && hook
              && PrologueDirector.OriginGoals.Count == 1 && PrologueDirector.OriginGoals.ContainsKey(RunOrigin.Neutral),
            "v5.3 R1. Reaching the festival exit completes the run: success card (time, hits taken, game overs), Thralls stand down; SetGoal / OriginGoals hooks ready for the origin openings (only Neutral built)",
            $"phase={pd.Phase} completed event={done} card='{P.Hud.CardText.Split('\n')[0]}' hook={hook}");
        int fC = pd.Fails;
        pd.ChildHit(pd.Thralls[0], true);
        Check(pd.Fails == fC && pd.Completed, "v5.3 R2. Once escaped, nothing can hit the child", $"phase={pd.Phase}");

        // ---- origin-neutral start goal resets; F8 stop restores the adult camera + hit routing
        pd.Start(intro: false); await Frames(2);
        bool neutral = pd.GoalName == "Goal_FestivalExit" && pd.Origin == RunOrigin.Neutral && pd.HitsLeft == 3 && pd.Escapes == 0;
        PrologueDirector.Request(P);
        await Frames(60);
        Check(neutral && !pd.Active && P.HitOverride == null && P.Cam.RigHeight > 1.45f && !P.Hud.Pips.Visible,
            "v5.3 R3. A new run starts origin-neutral with 3 hits; F8 stop: child camera back to adult height, hits routed to health again",
            $"neutral={neutral} rig={P.Cam.RigHeight:0.00} override={(P.HitOverride != null)}");
        GrabRules.Reset();
        PrologueDirector.SpawnPathGroups = true;
        ReleaseAll();
    }
}
