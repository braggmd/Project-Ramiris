using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>v5.4 tests: Thralls of the Unknown (rename, upright / all-fours pose), cult handlers (follow, alert, slower),
/// the grab rule (full-health-only escape, escape costs a hit, fatal grab + capture hook, no frequency limit), the
/// Dead-by-Daylight skill check (hit = 3 s Thrall stun, miss = game over), the city-centre cutscene (plays / E skips),
/// main-path danger (groups, handlers, hide spacing) and the Citadel stair exit still reachable.</summary>
public partial class CoreLoopTest
{
    static readonly Vector3 Arena54 = new(30f, 0.05f, 15f);

    static float DistToPath(List<Vector3> path, Vector3 p)
    {
        float best = 1e9f;
        for (int i = 0; i < path.Count - 1; i++)
        {
            var a = new Vector2(path[i].X, path[i].Z); var b = new Vector2(path[i + 1].X, path[i + 1].Z); var q = new Vector2(p.X, p.Z);
            var v = b - a; float t = Mathf.Clamp((q - a).Dot(v) / v.LengthSquared(), 0f, 1f);
            best = Mathf.Min(best, (q - (a + v * t)).Length());
        }
        return best;
    }

    /// <summary>All enemies frozen except the given ones.</summary>
    static void FreezeAllBut(PrologueDirector pd, params EnemyAI[] live)
    {
        foreach (var x in pd.AllEnemies) x.Freeze_(!live.Contains(x));
    }

    async Task V54Tests()
    {
        ReleaseAll();
        DebugSettings.Reset(); Engine.TimeScale = 1f; GrabRules.Reset();
        PrologueDirector.SpawnPathGroups = true;
        var pd = PrologueDirector.Instance;
        if (pd.Active) pd.Stop();
        await Frames(3);

        // ---- rename: beasts -> Thralls of the Unknown everywhere (code, UI, F2, README)
        var td = EnemyDefs.Get("thrall");
        bool noOld = !EnemyDefs.Table.ContainsKey("prologue_beast") && typeof(EnemyDef).GetProperty("PrologueBeast") == null && typeof(EnemyDef).GetProperty("IsThrall") != null
                     && System.Type.GetType("Remiris.AI.BeastAttack") == null && System.Type.GetType("Remiris.AI.ThrallAttack") != null;
        string readme = FileAccess.FileExists("res://README.md") ? FileAccess.GetFileAsString("res://README.md") : "";
        var dm = P.DebugUi;
        bool f2 = dm.Buttons.TryGetValue("prologue", out var fb) && fb.Text.Contains("Festival run") && !dm.Buttons.Values.Any(b => b.Text.ToLower().Contains("festival beast"));
        Check(td != null && td.Name == "Thrall of the Unknown" && td.IsThrall && noOld && readme.Contains("Thralls of the Unknown") && readme.Contains("v5.4") && f2,
            "v5.4 T1. Rename: the Festival enemies are Thralls of the Unknown in code (thrall def, IsThrall, ThrallAttack, pd.Thralls), UI, F2 and README (yard 'Plated beast' combat enemy unchanged)",
            $"def={td?.Name} oldGone={noOld} readme={readme.Contains("Thralls of the Unknown")} f2={f2} yard beast={EnemyDefs.Get("beast")?.Name}");

        // ---- Thrall placeholder: upright capsule + goat horns + sludge tint; all fours (lower, longer) to charge / lunge
        var t = EnemyAI.Spawn(_main, "thrall", Arena54 + new Vector3(0, 0, -8f), 0f);
        await Place(new Vector3(60f, 0.05f, 60f), 0f, 2);   // the child far out of its sight
        t.Target = P;
        await Frames(3);
        bool upright = t.Pose == EnemyAI.ThrallPose.Upright && t.UprightVisible && !t.AllFoursVisible;
        var up = t.GetNodeOrNull<Node3D>("Upright"); var four = t.GetNodeOrNull<Node3D>("AllFours");
        int horns = up?.GetChildren().OfType<MeshInstance3D>().Count(m => m.Mesh is CylinderMesh) ?? 0;
        var upBody = up?.GetChildren().OfType<MeshInstance3D>().FirstOrDefault(m => m.Mesh is CapsuleMesh);
        var fourBody = four?.GetChildren().OfType<MeshInstance3D>().FirstOrDefault(m => m.Mesh is CapsuleMesh);
        bool shapes = upBody != null && fourBody != null && fourBody.Position.Y < upBody.Position.Y - 0.2f && ((CapsuleMesh)fourBody.Mesh).Height > ((CapsuleMesh)upBody.Mesh).Height
                      && Mathf.Abs(fourBody.Rotation.X) > 1.4f && horns >= 2 && td.ColorHex == "#262130";
        t.Sense.LastKnown = t.GlobalPosition + new Vector3(0, 0, -6f); t.Sense.HasLastKnown = true; t.Sense.Awareness = 1f; t.Sense.SinceSeen = 0f;
        t.Enter(AiState.Chase);
        await Frames(2);
        bool charge = t.Pose == EnemyAI.ThrallPose.AllFours && t.AllFoursVisible && !t.UprightVisible;
        string chaseDbg = $"{t.State}/{t.Pose}/{t.AllFoursVisible}/{t.UprightVisible}";
        t.Enter(AiState.Windup); await Frames(1);
        bool lunge = t.Pose == EnemyAI.ThrallPose.AllFours;
        t.Enter(AiState.Patrol); await Frames(2);
        bool back = t.Pose == EnemyAI.ThrallPose.Upright && t.UprightVisible;
        Check(upright && shapes && charge && lunge && back && t.PoseSwitches >= 2,
            "v5.4 T2. Thrall placeholder: upright capsule with goat horns + dark sludge tint; pitches onto all fours (lower, longer capsule) to charge / lunge, back upright to walk",
            $"upright={upright} shapes={shapes} horns={horns} chase={charge} ({chaseDbg}) windup={lunge} back={back} switches={t.PoseSwitches}");
        t.QueueFree(); await Frames(2);

        // ---- the grab rule numbers (unchanged) + skill check tuning
        Check(GrabRules.LungeStunChance == 0.4f && GrabRules.StunWhenSprinting && GrabRules.ChildStunTime == 2f && StealthTuning.HitInvulnerable == 1.5f && StealthTuning.ChildMaxHits == 3
              && GrabRules.EscapeCostsHit && GrabRules.EscapeStunsThrall == 3f && GrabRules.SkillNeedleDegPerSec == 240f && GrabRules.SkillZoneDeg == 50f
              && typeof(GrabRules).GetField("EscapeUsedUntilCheckpoint") == null && !dm.Buttons.ContainsKey("escapecost"),
            "v5.4 R0. Numbers: 3 hits, 40 % stun (always when sprinting), 2 s stun, 1.5 s invulnerable; escape always costs a hit (no toggle), no once-per-checkpoint limit; skill check 240 deg/s needle (1.5 s sweep), 50 deg zone (~0.21 s)",
            $"stun={GrabRules.LungeStunChance} needle={GrabRules.SkillNeedleDegPerSec} zone={GrabRules.SkillZoneDeg} thrallStun={GrabRules.EscapeStunsThrall}");

        // ---- the run with main path danger
        pd.Start(intro: false);
        await Frames(4);
        var main = pd.Paths.GetValueOrDefault("Main");
        var groups = pd.Thralls.Where(x => x.Group != "").GroupBy(x => x.Group).ToList();
        int withHandlers = groups.Count(g => pd.Handlers.Any(h => h.Group == g.Key));
        bool nearPath = main != null && groups.All(g => pd.GroupLoops[g.Key].Any(p => DistToPath(main, p) < 8f));
        var goal = pd.GoalPos;
        bool pathEnds = main != null && main.Count >= 10 && Flat(main[0] - pd.Checkpoints["Checkpoint_PlazaStart"]).Length() < 2f && Flat(main[^1] - goal).Length() < 4f;
        float worstHide = 0f; int samples = 0;
        if (main != null)
            for (int i = 0; i < main.Count - 1; i++)
            {
                float L = Flat(main[i + 1] - main[i]).Length();
                for (float s = 0; s <= L; s += 2f, samples++)
                {
                    var p = main[i].Lerp(main[i + 1], s / L);
                    worstHide = Mathf.Max(worstHide, HideSpot.All.Where(h => IsInstanceValid(h)).Min(h => Flat(h.GlobalPosition - p).Length()));
                }
            }
        var pathHides = _main.GetNode("Prologue/PathHideSpots").GetChildren().OfType<HideSpot>().ToList();
        bool hidesOff = pathHides.Count >= 4 && pathHides.All(h => DistToPath(main, h.GlobalPosition) >= 2f);
        Check(groups.Count >= 4 && withHandlers >= 3 && nearPath && pd.Handlers.Count >= 4 && pd.Thralls.Count(x => x.Group == "") == 4 && pathEnds && worstHide <= 10.5f && hidesOff,
            "v5.4 D1. Main path danger (hub -> Citadel Spine stair): 4 Thrall groups on the main path, each escorted by a cult handler, the 4 hub loops kept; extra path hide spots, a hide spot within ~10 m of every point of the path",
            $"groups={groups.Count} ({string.Join(",", groups.Select(g => $"{g.Key}:{g.Count()}"))}) handlers={pd.Handlers.Count} hub={pd.Thralls.Count(x => x.Group == "")} pathHides={pathHides.Count} worst gap to a hide={worstHide:0.0} m over {samples} samples");
        bool hook = System.Enum.GetNames(typeof(RunPath)).Contains("Main") && PrologueDirector.PathGroups.ContainsKey(RunPath.Main) && pd.Path == RunPath.Main;
        Check(hook, "v5.4 D2. Hooks only: RunPath (Main built, alternates later via PathGroups + Prologue/Paths)",
            $"paths={string.Join(",", pd.Paths.Keys)}");
        var priests = PrologueDirector.CultLeaderSlots;
        bool sixPriests = priests.Length == 6
            && priests[0].Id == "cassius_thorne" && priests[0].IsHeadPriest && priests[0].Name == "Cassius Thorne"
            && priests.Count(s => s.IsHeadPriest) == 1
            && priests.Skip(1).Select(s => s.Id).SequenceEqual(new[] { "cult_priest_2", "cult_priest_3", "cult_priest_4", "cult_priest_5", "cult_priest_6" })
            && priests.Skip(1).All(s => s.Name == "" && !s.IsHeadPriest)
            && priests.All(s => s.Id != "wade_merrick" && PrologueDirector.CultLeaders.ContainsKey(s.Id))
            && !PrologueDirector.CultLeaders.ContainsKey("wade_merrick")
            && PrologueDirector.CultForcesLead == "wade_merrick";
        Check(sixPriests, "v5.4 D2b. Six Cult leaders, all priests: head priest is cassius_thorne (slot 0); cult_priest_2..6 unnamed; wade_merrick is not a leader slot; forces lead is wade_merrick",
            $"slots={string.Join(",", priests.Select(s => $"{s.Id}{(s.IsHeadPriest ? ":head" : "")}"))} forces={PrologueDirector.CultForcesLead}");

        // ---- handlers: slower, follow their group, spot the kid and alert their Thralls
        var hd = EnemyDefs.Get("handler");
        Check(hd != null && hd.PatrolSpeed < td.PatrolSpeed && hd.SearchSpeed < td.SearchSpeed && hd.ChaseSpeed < td.ChaseSpeed && !hd.IsThrall,
            "v5.4 C1. Cult handlers (low-ranking, hooded) are slower than Thralls", $"handler {hd?.PatrolSpeed}/{hd?.SearchSpeed}/{hd?.ChaseSpeed} vs Thrall {td.PatrolSpeed}/{td.SearchSpeed}/{td.ChaseSpeed}");
        for (int i = 0; i < 240 && pd.InGrace; i++) await Frame();
        await Place(new Vector3(60f, 0.05f, 60f), 0f, 2);   // child well out of the way while they patrol
        await Frames(240);
        float worstFollow = pd.Handlers.Max(h => h.Lead != null ? Flat(h.GlobalPosition - h.Lead.GlobalPosition).Length() : 99f);
        Check(worstFollow < 6.5f && pd.Handlers.All(h => h.Lead != null && h.Lead.Group == h.Group),
            "v5.4 C2. Handlers move with their Thrall group (escort ~3 m behind the lead Thrall)", $"worst handler-lead gap={worstFollow:0.0} m");
        var mh = pd.Handlers.First(h => h.Group == "GroupMarket");
        var mates = pd.Thralls.Where(x => x.Group == mh.Group).ToList();
        FreezeAllBut(pd, mates.Append(mh).ToArray());
        await Place(Arena54, Mathf.Pi, 2);   // facing +Z
        mh.GlobalPosition = Arena54 + new Vector3(0, 0.05f, -7f); mh.LinearVelocity = Vector3.Zero;
        mh.Sense.Reset(); mh.Enter(AiState.Patrol);
        for (int i = 0; i < mates.Count; i++) { mates[i].GlobalPosition = Arena54 + new Vector3(2f * i, 0.05f, 24f); mates[i].LinearVelocity = Vector3.Zero; mates[i].Sense.Reset(); mates[i].Enter(AiState.Patrol); }
        int a0 = pd.HandlerAlerts;
        for (int i = 0; i < 300 && mh.Alerts == 0; i++) await Frame();
        await Frames(2);
        bool alerted = mh.Alerts == 1 && pd.HandlerAlerts == a0 + 1 && mates.All(m => m.Alerted >= 1 && m.State == AiState.Chase && Flat(m.Sense.LastKnown - Arena54).Length() < 1.5f);
        var d0 = mates.Select(m => Flat(m.GlobalPosition - Arena54).Length()).ToList();
        await Frames(45);
        bool closing = mates.Select((m, i) => Flat(m.GlobalPosition - Arena54).Length() < d0[i] - 1f).All(x => x);
        Check(alerted && closing,
            "v5.4 C3. A handler that spots the kid alerts its Thralls: the group's Thralls (out of their own sight) charge at the spot",
            $"handler alerts={mh.Alerts} director alerts={pd.HandlerAlerts - a0} Thralls={string.Join(",", mates.Select(m => $"{m.State}/{m.Alerted}"))} closing={closing}");
        pd.Stop(); await Frames(3);

        // ---- the grab rule + skill check, with only one hub Thrall live
        PrologueDirector.SpawnPathGroups = false;
        pd.Start(intro: false); await Frames(3);
        int captured = 0; CaptureOutcome lastOut = (CaptureOutcome)(-1); EnemyAI capBy = null;
        pd.Captured += (by, o) => { captured++; lastOut = o; capBy = by; };

        // full health (3) -> stunning lunge (-> 2) -> grab -> skill check offered; a press in the ready time is ignored
        GrabRules.ForceStun = true; GrabRules.ForceZoneStart = 180f;
        var b1 = await ThrallAt(pd, Arena54);
        await WaitRun(pd, 500, () => pd.Grabbed || pd.Failing);
        bool offered = pd.Grabbed && pd.SkillActive && pd.StunFromHits == 3 && pd.HitsLeft == 2 && P.Hud.Skill.Visible && pd.SkillZoneStart == 180f;
        await TapF();
        bool readyIgnored = pd.Grabbed && pd.Fails == 0;
        Check(offered && readyIgnored, "v5.4 G1. Grabbed at FULL health (3 hits before the stunning lunge; the lunge itself costs 1): the skill check opens (ring, needle, zone; presses in the 0.35 s ready time ignored)",
            $"grabbed={pd.Grabbed} fromHits={pd.StunFromHits} hits={pd.HitsLeft} ring={P.Hud.Skill.Visible} zone={pd.SkillZoneStart}");
        // skill check hit: break free, costs a hit, the Thrall is stunned 3 s
        await SkillHit(pd);
        await Frames(1);
        bool freed = !pd.Grabbed && pd.Escapes == 1 && pd.HitsLeft == 1 && b1.State == AiState.Stunned && !P.Stunned && !P.Grabbed;
        int stunFrames = 0;
        for (int i = 0; i < 260 && b1.State == AiState.Stunned; i++) { await Frame(); stunFrames++; }
        float stunS = (stunFrames + 1) / 60f;
        Check(freed && stunS > 2.7f && stunS < 3.4f,
            "v5.4 G2. Skill check hit (F with the needle in the zone): break free and the grabbing Thrall is stunned for 3 s",
            $"freed={freed} Thrall stunned {stunS:0.00} s escapes={pd.Escapes}");
        Check(freed && pd.HitsTaken == 2 && pd.HitsLeft == 1,
            "v5.4 G3. A successful escape always costs a hit: 3 -> 2 (the stunning lunge) -> 1 (the escape)", $"hits={pd.HitsLeft} taken={pd.HitsTaken}");
        b1.Freeze_(true);
        await Frames(Mathf.CeilToInt(StealthTuning.HitInvulnerable * 60f) + 2);

        // damaged (2 hits before the stunning lunge) -> any grab is fatal: Captured hook fires, then game over
        pd.DebugSetHits(2);
        var b2 = await ThrallAt(pd, Arena54);
        int f0 = pd.Fails; bool prompt = false;
        for (int i = 0; i < 500 && pd.Fails == f0; i++) { await Frame(); prompt |= pd.Grabbed; }
        bool fatal = pd.Fails == f0 + 1 && !prompt && captured == 1 && lastOut == CaptureOutcome.GameOver && capBy == b2 && pd.Phase == RunPhase.GameOver
                     && PrologueDirector.FatalGrabOutcome == CaptureOutcome.GameOver && System.Enum.IsDefined(typeof(CaptureOutcome), "TakenAsCultSlave");
        Check(fatal, "v5.4 G4. Grabbed after taking any damage = death: no skill check, the Captured hook fires (CaptureOutcome.GameOver; TakenAsCultSlave reserved for the future branch), game over",
            $"fails +{pd.Fails - f0} prompt={prompt} captured={captured} outcome={lastOut} by={capBy?.Name} reason='{pd.LastFailReason}'");
        await WaitRun(pd, 200, () => !pd.Failing);
        await Frames(3);
        Check(pd.Phase == RunPhase.Flee && pd.HitsLeft == 3 && Flat(P.GlobalPosition - pd.Checkpoints[pd.LastCheckpoint]).Length() < 1f,
            "v5.4 G5. ...back to the last checkpoint with 3 hits", $"cp={pd.LastCheckpoint} hits={pd.HitsLeft}");

        // skill check miss: F outside the zone = game over (also a capture)
        GrabRules.ForceZoneStart = 250f;
        var b3 = await ThrallAt(pd, Arena54);
        await WaitRun(pd, 500, () => pd.Grabbed || pd.Failing);
        bool p3 = pd.Grabbed;
        for (int i = 0; i < 120 && pd.Grabbed && pd.NeedleDeg < 90f; i++) await Frame();
        int f1 = pd.Fails, c1 = captured, h1 = pd.HitsLeft;
        await TapF();
        await Frames(2);
        bool secondOpen = pd.Grabbed && pd.SkillAttempt == 2 && pd.HitsLeft == h1 - 1 && pd.Fails == f1;
        for (int i = 0; i < 120 && pd.Grabbed && pd.NeedleDeg < 90f; i++) await Frame();
        await TapF();
        await Frames(2);
        Check(p3 && secondOpen && pd.Fails == f1 + 1 && pd.SkillMisses >= 2 && pd.LastFailReason.StartsWith("missed the skill check") && captured == c1 + 1 && pd.Phase == RunPhase.GameOver,
            "v5.4 G6 (v5.5). Skill check miss (F outside the zone): the first miss costs a hit and opens a second check; missing that too = game over (through the capture hook)",
            $"prompt={p3} reason='{pd.LastFailReason}' misses={pd.SkillMisses} captured +{captured - c1}");
        await WaitRun(pd, 200, () => !pd.Failing);
        await Frames(3);
        GrabRules.Reset();
        pd.Stop(); await Frames(3);
        PrologueDirector.SpawnPathGroups = true;

        // ---- cutscene: plays (camera moves, Thralls burst from the breach, crowd scatters, captions), then the flee
        var playerCam = GetViewport().GetCamera3D();
        pd.Start();
        await Frames(3);
        var captions = new HashSet<string>(); var shots = new HashSet<int>();
        bool locked = P.CutsceneLock && pd.CutCam != null && pd.CutCam.Current && !P.Hud.MainHudVisible && P.Hud.LetterboxVisible;
        var cam0 = pd.CutCam.GlobalPosition; float camTravel = 0f; var lastCam = cam0;
        var breach = _main.GetNode<Node3D>("Markers/Cascade1Breach").GlobalPosition;
        bool emergedAllFours = false, crowdMoved = false;
        var crowdNode = pd.GetNodeOrNull<Node3D>("Crowd");
        var firstCrowd = crowdNode?.GetChildren().OfType<Node3D>().FirstOrDefault();
        var crowdStart = firstCrowd?.GlobalPosition ?? Vector3.Zero;
        var startPos = P.GlobalPosition;
        var introduced = new List<string>(); int leaders = 0; pd.CultLeaderIntroduced += (_, id) => { leaders++; introduced.Add(id); };
        var beatSeq = new List<PrologueDirector.CutsceneBeat>(); var beatCaptions = new Dictionary<PrologueDirector.CutsceneBeat, List<string>>();
        int fallenAtThorne = -1; bool emergedEarly = false, cmdEarly = false, cmdShown = false, cassiusStruck = false, wadeStruck = false;
        bool duelUpright = true, sterlingStruck = false, cultSeenBeforeTeleport = true, goneAfter = false, flashSeen = false; int duelM = 0, duelS = 0;
        Input.ActionPress(InputActions.MoveForward);
        for (int i = 0; i < 2300 && pd.Phase == RunPhase.Cutscene; i++)
        {
            await Frame();
            if (pd.CutCam != null) { camTravel += (pd.CutCam.GlobalPosition - lastCam).Length(); lastCam = pd.CutCam.GlobalPosition; }
            if (P.Hud.CaptionText != "") captions.Add(P.Hud.CaptionText);
            if (pd.Shot >= 0) shots.Add(pd.Shot);
            if (pd.Phase == RunPhase.Cutscene)
            {
                var bt = pd.Beat;
                if (beatSeq.Count == 0 || beatSeq[^1] != bt) { beatSeq.Add(bt); if (bt == PrologueDirector.CutsceneBeat.ThorneOverheard) fallenAtThorne = pd.GuardsFallen; }
                if (!beatCaptions.ContainsKey(bt)) beatCaptions[bt] = new List<string>();
                if (P.Hud.CaptionText != "") beatCaptions[bt].Add(P.Hud.CaptionText);
                emergedEarly |= pd.ThrallsEmerged && bt != PrologueDirector.CutsceneBeat.BreachChaos;
                if (pd.Actors.TryGetValue(PrologueDirector.CommanderId, out var cmdA))
                {
                    cmdEarly |= cmdA.Visible && bt < PrologueDirector.CutsceneBeat.CommanderArrives;
                    cmdShown |= cmdA.Visible && bt == PrologueDirector.CutsceneBeat.CommanderArrives;
                }
                if (bt == PrologueDirector.CutsceneBeat.CassiusKillsGuards && pd.Actors.TryGetValue("cassius_thorne", out var thA) && pd.Actors.TryGetValue("wade_merrick", out var wA))
                {
                    cassiusStruck |= Mathf.Abs(thA.GetNode<Node3D>("BladePivot").Rotation.Y) > 1f;
                    wadeStruck |= Mathf.Abs(wA.GetNode<Node3D>("BladePivot").Rotation.Y) > 1f;
                }
                if (bt == PrologueDirector.CutsceneBeat.MerrickDuelsSterling && pd.Actors.TryGetValue("wade_merrick", out var mD) && pd.Actors.TryGetValue(PrologueDirector.CommanderId, out var cD))
                {
                    duelUpright &= mD.Visible && cD.Visible && Mathf.Abs(mD.Rotation.Z) < 0.05f && Mathf.Abs(cD.Rotation.Z) < 0.05f && Mathf.Abs(mD.Rotation.X) < 0.05f && Mathf.Abs(cD.Rotation.X) < 0.05f;
                    sterlingStruck |= Mathf.Abs(cD.GetNode<Node3D>("BladePivot").Rotation.Y) > 1f;
                    duelM = pd.DuelStrikesMerrick; duelS = pd.DuelStrikesSterling;
                }
                if (bt < PrologueDirector.CutsceneBeat.CultTeleportsOut && bt >= PrologueDirector.CutsceneBeat.ThorneOverheard)
                    cultSeenBeforeTeleport &= pd.Actors["cassius_thorne"].Visible && pd.Actors["wade_merrick"].Visible && !pd.CultVanished;
                if (bt == PrologueDirector.CutsceneBeat.CultTeleportsOut && pd.CutsceneT > 23.8f)
                {
                    goneAfter = !pd.Actors["cassius_thorne"].Visible && !pd.Actors["wade_merrick"].Visible && pd.CultVanished && pd.Actors[PrologueDirector.CommanderId].Visible;
                    flashSeen |= pd.TeleportFlashes == 2;
                }
            }
            if (pd.CutsceneT > PrologueDirector.BurstTime + 2.2f && pd.CutsceneT < PrologueDirector.BurstTime + 5.2f)
            {
                var hub = pd.Thralls.Where(x => x.Group == "").ToList();
                emergedAllFours |= pd.ThrallsEmerged && hub.All(x => !x.Dormant && x.Visible && x.Pose == EnemyAI.ThrallPose.AllFours && Flat(x.GlobalPosition - breach).Length() < 20f && x.GlobalPosition.Y > -0.2f);
                if (firstCrowd != null && IsInstanceValid(firstCrowd)) crowdMoved |= Flat(firstCrowd.GlobalPosition - crowdStart).Length() > 3f;
            }
        }
        bool childStill = Flat(P.GlobalPosition - startPos).Length() < 0.3f;
        Input.ActionRelease(InputActions.MoveForward);
        await Frames(2);
        bool after = pd.Phase == RunPhase.Flee && !P.CutsceneLock && GetViewport().GetCamera3D() == playerCam && P.Hud.MainHudVisible && !P.Hud.LetterboxVisible && pd.CutCam == null
                     && pd.AllEnemies.All(x => !x.Dormant && x.Pose == EnemyAI.ThrallPose.Upright);
        Check(locked && shots.Count == PrologueDirector.ShotCount && camTravel > 30f && emergedAllFours && crowdMoved && childStill && after && pd.CutscenesPlayed >= 1 && pd.Actors.Count == 0,
            "v5.4 S1. Cutscene plays: letterbox, 11 scripted camera shots, Thralls burst from the Cascade breach on all fours, the crowd scatters, captions; child input locked; then the flee with the player camera back (actors cleared)",
            $"locked={locked} shots={shots.Count} cam travel={camTravel:0} m emerged={emergedAllFours} crowd={crowdMoved} childStill={childStill} after={after}");
        var B = PrologueDirector.CutsceneBeat.ChildHiding;
        var allBeats = System.Enum.GetValues<PrologueDirector.CutsceneBeat>().ToList();
        string Cap(PrologueDirector.CutsceneBeat b) => beatCaptions.TryGetValue(b, out var l) && l.Count > 0 ? l[^1] : "";
        bool capsOk = Cap(B).Contains("hide") && Cap(PrologueDirector.CutsceneBeat.CassiusKillsGuards).Contains("CASSIUS THORNE") && Cap(PrologueDirector.CutsceneBeat.CassiusKillsGuards).Contains("Archon")
                      && PrologueDirector.WadeCaption == "WADE MERRICK - Polemarch. He leads the Cult's forces."
                      && beatCaptions.GetValueOrDefault(PrologueDirector.CutsceneBeat.MerrickDuelsSterling, new()).Contains(PrologueDirector.WadeCaption)
                      && Cap(PrologueDirector.CutsceneBeat.ThorneOverheard) == PrologueDirector.ThorneLine && PrologueDirector.ThorneLine.Contains("Celestial will--")
                      && beatCaptions.GetValueOrDefault(PrologueDirector.CutsceneBeat.ThorneOverheard, new()).Any(c => c.Length < PrologueDirector.ThorneLine.Length)   // typed out, partial
                      && Cap(PrologueDirector.CutsceneBeat.CommanderArrives).StartsWith("COMMANDER ALDRIC ROWLAND STERLING")
                      && Cap(PrologueDirector.CutsceneBeat.ThorneCallsRetreat).Contains("behind schedule") && Cap(PrologueDirector.CutsceneBeat.ThorneCallsRetreat).StartsWith("CASSIUS THORNE")
                      && Cap(PrologueDirector.CutsceneBeat.WarningToSterling).Contains("The end is near") && Cap(PrologueDirector.CutsceneBeat.WarningToSterling).Contains("Sterling")
                      && Cap(PrologueDirector.CutsceneBeat.CultTeleportsOut).Contains("gone")
                      && beatCaptions.GetValueOrDefault(PrologueDirector.CutsceneBeat.BreachChaos, new()).Any(c => c.Contains("Citadel"));
        bool hooks = leaders == 1 && introduced.SequenceEqual(new[] { "cassius_thorne" }) && pd.CultLeadersIntroduced.SequenceEqual(new[] { "cassius_thorne" })
                     && !introduced.Contains(PrologueDirector.CultForcesLead) && PrologueDirector.CultLeaders["cassius_thorne"].name == "Cassius Thorne"
                     && PrologueDirector.CommanderName == "Commander Aldric Rowland Sterling"
                     && PrologueDirector.CommanderCaption == "Commander Aldric Rowland Sterling" && PrologueDirector.CommanderTitle.Contains("First King") && PrologueDirector.CommanderId == "kings_guard_commander";
        bool draw = duelM == 4 && duelS == 4 && duelUpright && sterlingStruck;
        Check(beatSeq.SequenceEqual(allBeats) && fallenAtThorne == 3 && cassiusStruck && !wadeStruck && !emergedEarly && !cmdEarly && cmdShown && capsOk && hooks && draw && cultSeenBeforeTeleport && goneAfter && flashSeen,
            "v5.4 S3. Opening beats run in order: the child hiding (over the shoulder) -> Cassius Thorne, the Archon, strikes down 3 King's Guards -> Cassius Thorne overheard, cut off mid-line -> Commander Aldric Rowland Sterling arrives -> Merrick and Sterling trade strikes to a draw (4 each, both standing) -> Thorne, behind schedule, calls the retreat -> they warn Sterling the end is near -> Thorne + Merrick teleport out (flash) -> Thralls pour from the Cascade breach -> flee; only Thorne (head priest) fills the cult-leader hook, Sterling the commander hook",
            $"beats=[{string.Join(" > ", beatSeq)}] guards fallen before Thorne={fallenAtThorne} cassiusStrike={cassiusStruck} wadeStrike={wadeStruck} duel M{duelM}/S{duelS} upright={duelUpright} thralls early={emergedEarly} commander early={cmdEarly}/shown={cmdShown} teleport: before={cultSeenBeforeTeleport} gone={goneAfter} flashes={flashSeen} captions ok={capsOk} [{string.Join(" | ", allBeats.Select(Cap))}] leaders={leaders} hooks={hooks}");
        pd.Stop(); await Frames(2);
        pd.Start(); await Frames(30);
        bool beat1 = pd.Beat == PrologueDirector.CutsceneBeat.ChildHiding && pd.Actors.Count > 0;
        Input.ActionPress(InputActions.Use); await Frames(2); Input.ActionRelease(InputActions.Use); await Frames(2);
        Check(beat1 && pd.Phase == RunPhase.Flee && pd.CutscenesSkipped >= 1 && pd.CutCam == null && GetViewport().GetCamera3D() == playerCam && !P.CutsceneLock && P.Hud.MainHudVisible
              && pd.Thralls.All(b => !b.Dormant && b.State == AiState.Patrol) && P.Hud.CardText.StartsWith("RUN. HIDE.") && pd.Actors.Count == 0,
            "v5.4 S2. E skips the cutscene (here in beat 1): straight to the flee, camera + HUD back, actors gone, every Thrall and handler on its loop",
            $"phase={pd.Phase} skipped={pd.CutscenesSkipped} cam back={GetViewport().GetCamera3D() == playerCam} actors={pd.Actors.Count}");
        // skipping mid-beat (Thorne speaking) still starts the gameplay: the kid can move, Thralls hunt, the exit counts
        pd.Stop(); await Frames(2);
        pd.Start(); await WaitRun(pd, 900, () => pd.Beat == PrologueDirector.CutsceneBeat.ThorneOverheard);
        bool midBeat = pd.Phase == RunPhase.Cutscene && pd.Beat == PrologueDirector.CutsceneBeat.ThorneOverheard;
        Input.ActionPress(InputActions.Use); await Frames(2); Input.ActionRelease(InputActions.Use); await Frames(2);
        var sp0 = P.GlobalPosition;
        Input.ActionPress(InputActions.MoveForward); await Frames(30); Input.ActionRelease(InputActions.MoveForward);
        bool moves = Flat(P.GlobalPosition - sp0).Length() > 1f;
        Check(midBeat && pd.Phase == RunPhase.Flee && moves && !P.CutsceneLock && pd.Actors.Count == 0 && pd.AllEnemies.All(b => !b.Dormant) && !pd.Completed,
            "v5.4 S4. Skipping mid-cutscene (during Thorne's line) still starts the gameplay: flee phase, the kid moves, Thralls + handlers active, actors cleared",
            $"skipped in {(midBeat ? "ThorneOverheard" : pd.Beat.ToString())} phase={pd.Phase} kid moved={moves} actors={pd.Actors.Count}");

        // ---- the exit (Citadel Spine stair gap, Thralls from the Cascade breach) is still reachable along the main path
        foreach (var x in pd.AllEnemies) x.SetDormant(true);   // walk test only: enemies out of the way
        var space = P.GetWorld3D().DirectSpaceState;
        int blocked = 0; var hitNames = new List<string>();
        for (int i = 0; i < main.Count - 1; i++)
        {
            using var q = PhysicsRayQueryParameters3D.Create(main[i] + Vector3.Up * 2.0f, main[i + 1] + Vector3.Up * 2.0f);
            q.Exclude = new Godot.Collections.Array<Rid> { P.GetRid() };
            var hit = space.IntersectRay(q);
            if (hit.Count > 0) { blocked++; hitNames.Add($"leg{i}:{((Node)(GodotObject)hit["collider"]).Name}@{(Vector3)hit["position"]}"); }
        }
        await Place(main[0] + Vector3.Up * 0.05f, 0f, 4);
        // win condition (Oriid I): only reaching safety at the stair gap wins; awakening does not end the run (Act I)
        int wins = 0; float winDist = -1f; System.Action<PrologueDirector> onWin = _ => { wins++; winDist = Flat(P.GlobalPosition - goal).Length(); };
        pd.RunCompleted += onWin;
        pd.NotifyAwakened(); await Frames(3);
        bool awakeNoEnd = !pd.Completed && pd.Phase == RunPhase.Flee && pd.AwakeningsIgnored == 1 && wins == 0;
        int wp = 1, frames = 0;
        Input.ActionPress(InputActions.MoveForward);
        for (; frames < 4200 && !pd.Completed && wp < main.Count; frames++)
        {
            var to = Flat(main[wp] - P.GlobalPosition);
            if (to.Length() < 1.0f) { wp++; continue; }
            P.Rotation = new Vector3(0, Mathf.Atan2(-to.X, -to.Z), 0);
            await Frame();
        }
        for (int i = 0; i < 300 && !pd.Completed; i++)
        {
            var to = Flat(goal - P.GlobalPosition); P.Rotation = new Vector3(0, Mathf.Atan2(-to.X, -to.Z), 0); await Frame();
        }
        Input.ActionRelease(InputActions.MoveForward);
        pd.RunCompleted -= onWin;
        bool cpsBeforeWin = pd.CheckpointsReached >= 2;
        Check(awakeNoEnd && wins == 1 && winDist >= 0f && winDist <= StealthTuning.GoalRadius + 0.6f && cpsBeforeWin
              && PrologueDirector.WinCardTitle.Contains("SAFETY") && PrologueDirector.WinCardTitle.Contains("CITADEL SPINE"),
            "v5.4 W1. Win condition: the Festival run completes only by surviving to the exit (Citadel Spine stair gap); awakening does not end it (Act I). Card: 'YOU REACHED SAFETY AT THE CITADEL SPINE'",
            $"awakening ended run={!awakeNoEnd} wins={wins} at {winDist:0.0} m from the exit (radius {StealthTuning.GoalRadius}) checkpoints passed={pd.CheckpointsReached} card='{PrologueDirector.WinCardTitle}'");
        Check(blocked == 0 && pd.Completed && pd.CheckpointsReached >= 2 && P.Hud.CardText.StartsWith(PrologueDirector.WinCardTitle),
            "v5.4 X1. The exit is still reachable: the main path from the start through checkpoints 1 + 2 to the Citadel Spine stair gap has no wall across any leg (rays at 2 m; the low stall counters / crates the line grazes are skirted) and walking it completes the run",
            $"blocked legs={blocked} [{string.Join(" ", hitNames)}] completed={pd.Completed} checkpoints={pd.CheckpointsReached} walked {frames / 60f:0} s");
        pd.Stop(); await Frames(2);
        GrabRules.Reset();
        ReleaseAll();
    }
}
