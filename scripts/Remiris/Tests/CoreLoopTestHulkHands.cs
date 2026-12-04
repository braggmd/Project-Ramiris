using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>Oriid 12/04: the Hulk's left hand changes the fight (open hand, crushing claw, shield). Tag: hulkhands.</summary>
public partial class CoreLoopTest
{
    async Task HulkHandTests()
    {
        ReleaseAll();
        var home = new Vector3(-60f, 0.05f, 40f);
        await Place(home, 0f, 6);
        P.Health.SetCurrent(P.Health.MaxHealth);
        async Task<EnemyAI> Hulk(string id, Vector3 off)
        {
            var h = EnemyAI.Spawn(_main, id, home + off, Mathf.Pi);
            await Frames(3);
            h.Target = P; h.Enter(AiState.Chase);
            return h;
        }
        async Task WaitHand(EnemyAI h, int frames = 360) { for (int i = 0; i < frames && h.Brute != EnemyAI.BrutePhase.HandWind; i++) { P.GlobalPosition = home; await Frame(); } }
        async Task WaitDone(EnemyAI h) { for (int i = 0; i < 90 && h.Brute == EnemyAI.BrutePhase.HandWind; i++) await Frame(); }

        // ---- open hand: a perilous grab and throw; a dodge to its left side slips it, and a miss leaves a pause
        var b = await Hulk("thrall_hulk", new Vector3(0f, 0f, -2.2f));
        await WaitHand(b);
        bool grabTell = b.Hand == EnemyAI.HulkHand.Bare && b.Brute == EnemyAI.BrutePhase.HandWind;
        await Frames(2);
        bool perilGrab = b.CurrentPeril == Peril.Grab;
        float hp0 = P.Health.Current;
        await WaitDone(b);
        bool thrown = b.Throws == 1 && P.Health.Current < hp0;
        await Frames(40);
        // the next reach: step to its left (its left is the player's right when facing it)
        await WaitHand(b, 420);
        var left = -b.Forward.Cross(Vector3.Up);
        P.GlobalPosition = b.GlobalPosition + left * 1.8f + b.Forward * 0.6f;
        await WaitDone(b);
        bool slipped = b.Throws == 1 && b.Brute == EnemyAI.BrutePhase.Winded && b.BruteOpen;
        Check(grabTell && perilGrab && thrown && slipped, "hulkhands Open hand: a perilous grab and throw; stepping to its left slips it and leaves it open in a pause",
            $"tell={grabTell} grab={perilGrab} throws={b.Throws} slipped={slipped} phase={b.Brute}", "hulkhands");
        b.QueueFree(); await Frames(2);

        // ---- claw: two clacks, then a snap that crushes a guard; a missed snap jams it open
        await Place(home, 0f, 2);
        P.Health.SetCurrent(P.Health.MaxHealth);
        var c = await Hulk("thrall_hulk_claw", new Vector3(0f, 0f, -2.2f));
        await WaitHand(c);
        int gb0 = P.GuardBreaks;
        Input.ActionPress(Remiris.Core.InputActions.Stealth);
        for (int i = 0; i < 90 && c.Snaps == 0; i++) { P.GlobalPosition = home; await Frame(); }
        Input.ActionRelease(Remiris.Core.InputActions.Stealth);
        bool crushed = c.Snaps == 1 && P.GuardBreaks == gb0 + 1;
        await Frames(30);
        await WaitHand(c, 420);
        await Place(home + new Vector3(0f, 0f, 4f), 0f, 1);   // back out of reach
        for (int i = 0; i < 90 && c.Jams == 0; i++) await Frame();
        float m0 = c.Health.Current;
        c.Health.Damage(100f, P);
        bool jammedOpen = c.Jams == 1 && c.Brute == EnemyAI.BrutePhase.Jammed && Mathf.Abs(m0 - c.Health.Current - 100f * Constants.BruteOpenMult) < 1f;
        Check(crushed && jammedOpen, "hulkhands Crushing claw: its snap crushes a raised guard; a missed snap jams the claw and leaves it open",
            $"snaps={c.Snaps} guardBreaks={P.GuardBreaks - gb0} jams={c.Jams} phase={c.Brute} open={jammedOpen}", "hulkhands");
        c.QueueFree(); await Frames(2);

        // ---- shield: a wall from the front; the side gets through; Pyre heats the iron until it drops
        await Place(home, 0f, 2);
        P.Health.SetCurrent(P.Health.MaxHealth);
        var s = await Hulk("thrall_hulk_shield", new Vector3(0f, 0f, -3f));
        s.Freeze_(true);
        await Frames(2);
        float f0 = s.Health.Current; s.Health.Damage(100f, P); float front = f0 - s.Health.Current;
        await Place(home + new Vector3(3f, 0f, -3f), 0f, 1);
        float s0 = s.Health.Current; s.Health.Damage(100f, P); float side = s0 - s.Health.Current;
        var sh = Remiris.World.StatusHost.FindOn(s);
        for (int k = 0; k < 4; k++) sh?.Apply(Remiris.World.StatusIds.HeatWrite);   // a Pyre cast's heat
        s.Freeze_(false);
        await Place(home, 0f, 1);
        for (int i = 0; i < 30 && !s.ShieldDropped; i++) await Frame();
        bool dropped = s.ShieldDropped;
        Check(front <= 100f * Constants.HulkShieldFrontMult + 1f && side >= 99f && s.ShieldBlocks >= 1 && dropped,
            "hulkhands Shield: from the front it is a wall, the open side takes the hit, and Pyre heats the iron until it drops",
            $"front={front:0} side={side:0} blocks={s.ShieldBlocks} dropped={dropped} host={string.Join(",", sh?.Active.Keys ?? (System.Collections.Generic.IEnumerable<string>)new string[0])}", "hulkhands");
        s.QueueFree(); await Frames(2);

        // ---- Oriid 12/04: the Cult's corruption keeps its beasts off cultists: a masterless Hulk rams a thrall, never a cultist
        await Place(home + new Vector3(0f, 0f, 60f), 0f, 2);
        var loose = EnemyAI.Spawn(_main, "thrall_hulk", home + new Vector3(0f, 0f, -20f), 0f);
        var cultist = EnemyAI.Spawn(_main, "cultist", home + new Vector3(1.5f, 0f, -22f), 0f);
        var thrall = EnemyAI.Spawn(_main, "thrall", home + new Vector3(-6f, 0f, -24f), 0f);
        await Frames(3);
        cultist.Freeze_(true); thrall.Freeze_(true);
        loose.SnapLeash();
        await Frames(10);
        bool kin = cultist.CultKin && !thrall.CultKin && loose.RampageTarget == thrall;
        Check(kin, "hulkhands A masterless Hulk never turns on a cultist (the Cult's corruption), only on thralls or the player",
            $"target={(loose.RampageTarget as Node)?.Name} cultist={cultist.Name} thrall={thrall.Name}", "hulkhands");
        foreach (var e in new[] { loose, cultist, thrall }) e.QueueFree();
        await Frames(2);
        P.Health.SetCurrent(P.Health.MaxHealth);
    }
}
