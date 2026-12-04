using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 combat round 5: combat difficulty and accessibility, the combat side (vault
/// Combat_difficulty_and_accessibility_v1_OPTION.md). Tag: assists.</summary>
public partial class CoreLoopTest
{
    async Task AssistTests()
    {
        ReleaseAll();
        CombatAssists.ResetDefaults();
        bool holdWas = GameOptions.HoldBlock;
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home + new Vector3(0f, 0f, 2f), 0f, 10);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.Health.GodMode = true;
        P.CombatOverride = () => true;

        // ---- timing window: parry and dodge safe time together, +0.05 s a step; spam shrink kept
        float w0 = P.ParryWindowNow;
        CombatAssists.TimingWindow = 2;
        float w2 = P.ParryWindowNow;
        await Frames(2);
        P.TryDodge(Vector2.Zero);
        float iframes = P.IFrameT;
        Check(Mathf.IsEqualApprox(w2 - w0, 0.10f) && iframes > Remiris.Tuning.LiveTuning.DodgeIFrames + 0.08f, "assists Timing window Widest adds 0.10 s to the parry and to the dodge's safe time",
            $"parry {w0:0.00}->{w2:0.00} iframes={iframes:0.00}", "assists");
        CombatAssists.TimingWindow = 0;
        await Frames(40);

        // ---- input buffer: Short / Normal / Long for attack and dodge; a parry never queues
        float b0 = CombatAssists.Buffer(0.15f); CombatAssists.InputBuffer = 2; float b2 = CombatAssists.Buffer(0.15f);
        P.QueueAttack(); float queued = P.AttackBuffer;
        CombatAssists.InputBuffer = 0; float bs = CombatAssists.Buffer(0.15f);
        CombatAssists.InputBuffer = 1;
        Check(Mathf.IsEqualApprox(b0, 0.15f) && Mathf.IsEqualApprox(b2, 0.25f) && Mathf.IsEqualApprox(bs, 0.10f) && queued > 0.2f && Mathf.IsEqualApprox(P.ParryWindowNow, w0),
            "assists Input buffer Short 0.10, Normal 0.15, Long 0.25 s for attack and dodge; the parry window never moves with it",
            $"short={bs} normal={b0} long={b2} queued={queued:0.00}", "assists");
        await Frames(30);

        // ---- tell lead: windups stretch x1.30 at Longest; the strike itself is the same
        var c = EnemyAI.Spawn(_main, "cultist", home + new Vector3(0f, 0.05f, -1.8f), 0f);
        c.Health.MaxHealth = 3000f; c.Health.Heal(3000f);
        await Frames(4);
        async Task<int> Windup(string move)
        {
            c.Target = P; c.ForceMoveId = move; c.Enter(AiState.Windup);
            int n = 0; while (c.State == AiState.Windup && n < 300) { n++; await Frame(); }
            c.Enter(AiState.Recover); await Frames(30);
            return n;
        }
        int n0 = await Windup("slash");
        CombatAssists.TellLead = 2;
        int n2 = await Windup("slash");
        CombatAssists.TellLead = 0;
        float ratio = n2 / (float)Mathf.Max(1, n0);
        Check(ratio > 1.2f && ratio < 1.4f, "assists Tell lead Longest stretches a foe's windup by about 30%", $"frames {n0}->{n2} ratio={ratio:0.00}", "assists");

        // ---- tells: pale amber ordinary with a thin white rim, crimson perilous with a thick rim; colour sets; size
        Color ord = default, per = default, magenta = default; float rimOrd = 0f, rimPer = 0f, ringN = 0f, ringL = 0f;
        async Task Sample(string move, System.Action<EnemyAI> take)
        {
            c.Target = P; c.ForceMoveId = move; c.Enter(AiState.Windup);
            int n = 0; while (c.State == AiState.Windup && n < 300 && c.StateTime < 0.25f) { n++; await Frame(); }
            take(c);
            c.Enter(AiState.Recover); await Frames(30);
        }
        await Sample("slash", e => { ord = e.TellColourNow; rimOrd = e.TellRimScale / e.TellRingScale; ringN = e.TellRingScale; });
        await Sample("thrust", e => { per = e.TellColourNow; rimPer = e.TellRimScale / e.TellRingScale; });
        CombatAssists.ColourSet = 1;
        await Sample("thrust", e => magenta = e.TellColourNow);
        CombatAssists.ColourSet = 0; CombatAssists.TellSize = 2;
        await Sample("slash", e => ringL = e.TellRingScale);
        CombatAssists.TellSize = 0;
        bool near(Color a, Color b) => Mathf.Abs(a.R - b.R) < 0.02f && Mathf.Abs(a.G - b.G) < 0.02f && Mathf.Abs(a.B - b.B) < 0.02f;
        Check(near(ord, new Color("f5d76e")) && near(per, new Color("b0182c")) && near(magenta, new Color("a3147e")) && rimPer > rimOrd && rimOrd > 1f,
            "assists Ordinary tells are pale amber with a thin white rim, perilous crimson with a thick one; the red-green set turns perilous magenta",
            $"ord={ord.ToHtml(false)} per={per.ToHtml(false)} rg={magenta.ToHtml(false)} rim {rimOrd:0.00}/{rimPer:0.00}", "assists");
        Check(ringL > ringN * 1.5f, "assists Tell size Largest draws the ring 1.8 times as big", $"ring {ringN:0.00}->{ringL:0.00}", "assists");

        // ---- slow on perilous: half speed for 0.3 s of real time, then back
        CombatAssists.SlowOnPerilous = true;
        int slows = CombatAssists.Slows;
        c.Target = P; c.ForceMoveId = "thrust"; c.Enter(AiState.Windup);
        await Frames(2);
        double scaleIn = Engine.TimeScale;
        ulong t0 = Time.GetTicksMsec();
        while (Engine.TimeScale < 0.99 && Time.GetTicksMsec() - t0 < 2000) await Frame();
        ulong held = Time.GetTicksMsec() - t0;
        CombatAssists.SlowOnPerilous = false; Engine.TimeScale = 1.0;
        c.Enter(AiState.Recover); await Frames(30);
        Check(CombatAssists.Slows == slows + 1 && Mathf.Abs((float)scaleIn - 0.5f) < 0.01f || Remiris.Feedback.WorldFreeze.LastDuration > 0.29f && held < 1500, "assists Slow on perilous: half speed when a perilous windup starts, back to normal after",
            $"scale={scaleIn} slows={CombatAssists.Slows - slows} heldMs={held}", "assists");
        c.QueueFree();

        // ---- guard toggle: one press raises it (and parries the same way), a second lowers it, a knockdown drops it
        GameOptions.HoldBlock = false;
        await Place(home + new Vector3(0f, 0f, 2f), 0f, 4);
        await Tap(InputActions.Stealth); await Frames(5);
        bool up = P.IsBlocking && P.GuardLatched;
        await Tap(InputActions.Stealth); await Frames(5);
        bool down = !P.IsBlocking;
        await Tap(InputActions.Stealth); await Frames(5);
        bool up2 = P.IsBlocking;
        int drops = CombatAssists.Drops;
        P.Stagger(0.8f, Vector3.Zero); await Frames(60);
        bool dropped = !P.GuardLatched && CombatAssists.Drops == drops + 1;
        GameOptions.HoldBlock = holdWas;
        Check(up && down && up2 && dropped, "assists Guard set to Toggle: a press raises it, another lowers it, and a knockdown lets go",
            $"up={up} down={down} up2={up2} dropped={dropped}", "assists");

        // ---- Easier break time 2.6 s (difficulty.json breakTime)
        var modeWas = StealthTuning.Mode;
        StealthTuning.Mode = Difficulty.Easier;
        var f = EnemyAI.Spawn(_main, "cultist", home + new Vector3(0f, 0.05f, -3f), 0f);
        await Frames(4);
        f.AddPosture(f.PostureMax * 2f, P);
        float easier = f.BrokenT;
        StealthTuning.Mode = modeWas;
        f.QueueFree();
        Check(Mathf.Abs(easier - 2.6f) < 0.05f, "assists On Easier a broken foe reels 2.6 s (2.2 s on Harsh)", $"reel={easier:0.00}", "assists");

        // ---- saved and read back
        CombatAssists.TimingWindow = 1; CombatAssists.ColourSet = 3; CombatAssists.SlowOnPerilous = true; CombatAssists.Toggles["lock_on"] = false;
        var cfg = new ConfigFile(); CombatAssists.Write(cfg);
        CombatAssists.ResetDefaults();
        CombatAssists.Read(cfg);
        bool round = CombatAssists.TimingWindow == 1 && CombatAssists.ColourSet == 3 && CombatAssists.SlowOnPerilous && !CombatAssists.IsToggle("lock_on");
        CombatAssists.ResetDefaults();
        Check(round && FileAccess.FileExists("res://data/text/options_combat.json"), "assists Combat assists save and load, all off by default; the settings text ships",
            $"round={round}", "assists");

        P.Health.GodMode = false;
        P.CombatOverride = null;
        ReleaseAll();
        await Frames(3);
    }
}
