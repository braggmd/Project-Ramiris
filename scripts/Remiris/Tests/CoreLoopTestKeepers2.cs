using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 combat round 3: the Rime Bride and the Linesman on the posture fight system. Tag: keepers2.</summary>
public partial class CoreLoopTest
{
    async Task Keepers2Tests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home + new Vector3(0f, 0f, 2.2f), 0f, 10);
        P.Health.SetCurrent(P.Health.MaxHealth);

        // ---- the Rime Bride's fight file
        var errs = new List<string>();
        var bride = BossData.Load("keeper_rime_bride", errs);
        bool dataOk = errs.Count == 0 && bride.Moves.Count == 5 && bride.MaxStage == 3 && bride.PostureBreaksWard
            && bride.PerilOf("ice_lance") == Peril.Thrust && bride.PerilOf("frost_veil") == Peril.Sweep && bride.PerilOf("mirror_step") == Peril.None;
        Check(dataOk, "keepers2 the Rime Bride's fight file: five moves on four ward stages, a perilous lance (thrust) and veil (sweep), and a posture break cracks her ward",
            $"errs={string.Join(";", errs)} moves={bride?.Moves.Count} stages={bride?.MaxStage}", "keepers2");

        var body = EnemyAI.Spawn(_main, bride.Body, home, 0f);
        await Frames(3);
        body.Freeze_(true);
        var run = BossRunner.Attach(body, bride, P, _ => true);
        await Frames(4);
        var mv = run.Moves;
        var cur = mv;
        async Task RunMove(string id) { cur.DebugStart(id); for (int i = 0; i < 240 && cur.Now != BossMoves.Step.Recover; i++) await Frame(); }
        async Task Swing() { await RunString(3); await Frames(90); }

        // ---- mirror step: one string comes back blockable; the same string twice comes back unblockable and harder
        await Place(home + new Vector3(0f, 0f, 2.2f), 0f, 3);
        await Swing();
        int rep1 = mv.Repeats();
        await Place(home + new Vector3(0f, 0f, 2.2f), 0f, 3);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.DebugGuard(true, false, 1f);
        await RunMove("mirror_step");
        bool blockable = !mv.LastEchoUnblockable;
        float hpBlocked = P.Health.Current;
        ReleaseAll(); P.DebugGuard(false, false);
        await Frames(30);
        await Swing();
        int rep2 = mv.Repeats();
        await Place(home + new Vector3(0f, 0f, 2.2f), 0f, 3);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.DebugGuard(true, false, 1f);
        await RunMove("mirror_step");
        bool white = mv.LastEchoUnblockable;
        float hpWhite = P.Health.Current;
        ReleaseAll(); P.DebugGuard(false, false);
        Check(rep1 == 1 && rep2 == 2 && blockable && white && hpWhite < hpBlocked && mv.LastTell.StartsWith("Echo"),
            "keepers2 Mirror step echoes the player's last string: one string comes back blockable, the same string twice in a row comes back unblockable and lands through the guard",
            $"rep1={rep1} rep2={rep2} blockable={blockable} white={white} hp blocked={hpBlocked:0} white={hpWhite:0} tell={mv.LastTell}", "keepers2");
        await Frames(30);

        // ---- ice lance: perilous thrust tell in the windup, and the floor along the line freezes
        ElementWorld.Paint(home + new Vector3(0f, 0f, 4.5f), new Vector2(3f, 9f), Surface.Water, false);   // the hall's meltwater
        await Place(home + new Vector3(0f, 0f, 6f), 0f, 3);
        mv.DebugStart("ice_lance");
        bool perilShown = false;
        for (int i = 0; i < 120 && mv.Now != BossMoves.Step.Recover; i++) { if (mv.Now == BossMoves.Step.Windup && body.CurrentPeril == Peril.Thrust) perilShown = true; await Frame(); }
        int iced = ElementWorld.Grid.All.Count(c => c.Now == Surface.Ice && c.Center.DistanceTo(home) < 10f);
        await Frames(60);
        bool cleared = body.CurrentPeril == Peril.None;
        Check(perilShown && iced >= 3 && cleared, "keepers2 Ice lance shows the crimson thrust tell in its windup, freezes the floor along its line, and the tell clears after",
            $"peril={perilShown} iced={iced} cleared={cleared}", "keepers2");

        // ---- copy cast: she throws the player's last power back at where they stood
        ElementWorld.Reset();
        ElementWorld.Paint(home + new Vector3(4f, 0f, 4f), new Vector2(6f, 6f), Surface.Grass, false);
        mv.SeeCast(Polarity.Thermal);
        await Place(home + new Vector3(4f, 0f, 4f), 0f, 3);
        await RunMove("copy_cast");
        int burning = ElementWorld.Grid.All.Count(c => c.Burning && c.Center.DistanceTo(home + new Vector3(4f, 0f, 4f)) < 4f);
        Check(mv.CopiedPower == Polarity.Thermal && burning >= 2 && mv.LastTell.Contains("your own"),
            "keepers2 Copy cast throws the player's own last power back at the spot they stood on",
            $"copied={mv.CopiedPower} burning={burning} tell={mv.LastTell}", "keepers2");
        body.QueueFree();
        await Frames(5);
        ElementWorld.Reset();

        // ---- the Linesman: posts come from the level's arena (here a test ring of six)
        var lines = BossData.Load("keeper_linesman", errs = new List<string>());
        var lb = EnemyAI.Spawn(_main, lines.Body, home, 0f);
        await Frames(3);
        lb.Freeze_(true);
        var lr = BossRunner.Attach(lb, lines, P, _ => true);
        await Frames(4);
        var lm = lr.Moves;
        cur = lm;
        var live = new bool[] { true, true, true, true, true, true };
        Vector3 PostAt(int i) { float a = Mathf.Tau * i / 6f; return home + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 9f; }
        lm.Posts = () => Enumerable.Range(0, 6).Select(i => (PostAt(i), live[i])).ToList();
        int mendCalls = 0; lm.MendHook = () => mendCalls++;
        bool kinds = errs.Count == 0 && lines.Moves.Select(m => m.Kind).SequenceEqual(new[] { "whip", "teleport", "mend", "surge" }) && lines.PostureBreaksWard;

        // ring surge: on a live rail it hits; cut a post at either end and that rail is safe
        var railMid = (PostAt(1) + PostAt(2)) * 0.5f;
        await Place(railMid, 0f, 3);
        P.Health.SetCurrent(P.Health.MaxHealth);
        await RunMove("ring_surge");
        bool hit = lm.SurgeHits == 1 && P.Health.Current < P.Health.MaxHealth;
        await Frames(90);
        live[2] = false;
        P.Health.SetCurrent(P.Health.MaxHealth);
        await RunMove("ring_surge");
        bool safe = lm.SurgeSafe == 1 && P.Health.Current >= P.Health.MaxHealth - 0.01f;
        Check(kinds && hit && safe, "keepers2 Ring surge hurts only along rails between two live posts: a cut post makes a safe gap",
            $"kinds={kinds} errs={string.Join(";", errs)} hits={lm.SurgeHits} safe={lm.SurgeSafe}", "keepers2");
        await Frames(90);

        // arc jump: he lands by the live post nearest the player
        live[2] = true;
        await Place(PostAt(3) + (PostAt(3) - home).Normalized() * 1.5f, 0f, 3);
        await RunMove("arc_jump");
        float fromPost = lb.GlobalPosition.DistanceTo(PostAt(3));
        Check(lm.Jumps == 1 && fromPost < 2.5f, "keepers2 Arc jump lands him by the live post nearest the player",
            $"jumps={lm.Jumps} fromPost={fromPost:0.0}", "keepers2");
        await Frames(90);

        // switch flip asks the level to mend; the line whip dies on ice
        await RunMove("switch_flip");
        await Frames(60);
        await Place(lb.GlobalPosition + new Vector3(0f, 0f, 3f), 0f, 3);
        ElementWorld.Paint(P.GlobalPosition, new Vector2(3f, 3f), Surface.Ice, false);
        await Frames(2);
        P.Health.SetCurrent(P.Health.MaxHealth);
        await RunMove("line_whip");
        bool iceStops = lm.WhipIced == 1 && P.Health.Current >= P.Health.MaxHealth - 0.01f;
        Check(mendCalls == 1 && lm.Mends == 1 && iceStops, "keepers2 Switch flip starts the level's mend, and a line whip at a player on ice dies in the ice",
            $"mendCalls={mendCalls} mends={lm.Mends} iced={lm.WhipIced} hp={P.Health.Current:0}", "keepers2");
        lb.QueueFree();
        ElementWorld.Reset();
        await Frames(5);
    }
}
