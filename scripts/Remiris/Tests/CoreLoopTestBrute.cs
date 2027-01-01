using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>Oriid 12/03: the Hulk as an armoured brute against the grown player. Tag: brute.</summary>
public partial class CoreLoopTest
{
    async Task BruteTests()
    {
        ReleaseAll();
        var home = new Vector3(-60f, 0.05f, -60f);
        await Place(home, 0f, 8);
        P.Health.SetCurrent(P.Health.MaxHealth);
        float Hp() => P.Health.Current;
        EnemyAI Hulk(Vector3 off)
        {
            var h = EnemyAI.Spawn(_main, "thrall_hulk", home + off, Mathf.Pi);
            return h;
        }

        // ---- armour: the front plate turns most of a hit, the back core takes extra
        var h = Hulk(new Vector3(0f, 0f, -2.5f));
        await Frames(3);
        h.Target = P; h.Enter(AiState.Chase); h.DebugHandCooldown(999f);
        h.Freeze_(true);
        await Frames(2);
        float m0 = h.Health.Current;
        h.Health.Damage(100f, P);
        float front = m0 - h.Health.Current;
        await Place(home + new Vector3(0f, 0f, -5f), 0f, 1);
        float m1 = h.Health.Current;
        h.Health.Damage(100f, P);
        float back = m1 - h.Health.Current;
        Check(Mathf.Abs(front - 100f * Constants.BruteFrontMult) < 1f && Mathf.Abs(back - 100f * Constants.BruteBackMult) < 1f && h.ArmourDeflects == 1 && h.WeakSpotHits == 1,
            "brute A Hulk's front is plate (a hit does little) and its back a soft core (a hit does more)",
            $"front={front:0} back={back:0} clangs={h.ArmourDeflects} weak={h.WeakSpotHits}", "brute");

        // ---- slow turn: step behind it and it takes a while to come round
        h.Freeze_(false);
        float yaw0 = h.Rotation.Y;
        await Frames(20);
        var toP = (P.GlobalPosition - h.GlobalPosition) with { Y = 0f };
        float off = Mathf.RadToDeg(h.Forward.AngleTo(toP));
        Check(off > 90f, "brute It turns slowly, so a player who gets behind it has a moment at its back",
            $"after 1/3 s it still faces {off:0} deg away", "brute");
        h.QueueFree();
        await Frames(2);

        // ---- the smash: close in, an ordinary tell (raised arms), then a heavy blow
        await Place(home, 0f, 4);
        P.Health.SetCurrent(P.Health.MaxHealth);
        h = Hulk(new Vector3(0f, 0f, -2.2f));
        await Frames(3);
        h.Target = P; h.Enter(AiState.Chase); h.DebugHandCooldown(999f);
        for (int i = 0; i < 60 && h.Brute != EnemyAI.BrutePhase.SmashWind; i++) { await Frame(); }
        await Frames(3);
        bool ordinary = h.Brute == EnemyAI.BrutePhase.SmashWind && h.TellsShown > 0 && !h.PerilTellShown;
        float hp0 = Hp();
        for (int i = 0; i < 70 && h.BruteHits == 0; i++) { P.GlobalPosition = home; await Frame(); }
        Check(ordinary && h.BruteHits == 1 && Hp() <= hp0 - Constants.BruteSmashDamage * 0.5f, "brute Close in, it winds up an overhead smash with an ordinary tell, then lands a heavy blow",
            $"ordinary={ordinary} hits={h.BruteHits} dmg={hp0 - Hp():0}", "brute");
        h.QueueFree();
        await Frames(2);

        // ---- two swings blocked in a row break the guard; a missed swing is followed by a stamp
        await Place(home, 0f, 4);
        P.Health.SetCurrent(P.Health.MaxHealth);
        h = Hulk(new Vector3(0f, 0f, -2.2f));
        await Frames(3);
        h.Target = P; h.Enter(AiState.Chase); h.DebugHandCooldown(999f);
        int gb0 = P.GuardBreaks;
        Input.ActionPress(Remiris.Core.InputActions.Stealth);   // hold the guard (in combat the context button blocks)
        for (int i = 0; i < 420 && h.GuardsBroken == 0; i++) { P.GlobalPosition = home; await Frame(); }
        Input.ActionRelease(Remiris.Core.InputActions.Stealth);
        bool guardBroke = h.GuardsBroken == 1 && P.GuardBreaks == gb0 + 1;
        for (int i = 0; i < 300 && h.Brute != EnemyAI.BrutePhase.SmashWind; i++) { P.GlobalPosition = home; await Frame(); }
        var phaseAtStep = h.Brute;
        await Place(home + new Vector3(2.6f, 0f, 1.2f), 0f, 1);   // step out of the swing's arc but stay close
        for (int i = 0; i < 90 && h.Stamps == 0; i++) await Frame();
        Check(guardBroke && h.Stamps == 1, "brute Two of its glove swings blocked in a row break the guard; a swing that misses is followed by a stamp",
            $"guardsBroken={h.GuardsBroken} playerBreaks={P.GuardBreaks - gb0} stamps={h.Stamps} phaseAtStep={phaseAtStep} now={h.Brute}", "brute");
        h.QueueFree();
        await Frames(2);

        // ---- the charge: from range, a perilous tell; a block does not hold it; afterwards it is winded and open
        await Place(home, 0f, 4);
        P.Health.SetCurrent(P.Health.MaxHealth);
        h = Hulk(new Vector3(0f, 0f, -10f));
        await Frames(3);
        // a stand-in for the world's structure ram (ElementWorld.Ram): it counts calls and says one structure was in the way
        int ramCalls = 0;
        var ramWas = EnemyAI.RamWorld;
        EnemyAI.RamWorld = (at, dir, force, src) => { ramCalls++; return 1; };
        h.Target = P; h.Enter(AiState.Chase); h.DebugHandCooldown(999f);
        for (int i = 0; i < 300 && h.Brute != EnemyAI.BrutePhase.ChargeWind; i++) { await Frame(); }
        await Frames(3);
        bool peril = h.Brute == EnemyAI.BrutePhase.ChargeWind && h.PerilTellShown;
        hp0 = Hp();
        for (int i = 0; i < 150 && h.Brute != EnemyAI.BrutePhase.Winded; i++) { P.DebugGuard(true, false); await Frame(); }
        P.DebugGuard(false, false);
        bool smashedThrough = h.BruteHits >= 1 && Hp() < hp0 - Constants.BruteChargeDamage * 0.5f;
        float m2 = h.Health.Current;
        var toH = (h.GlobalPosition - P.GlobalPosition) with { Y = 0f };
        h.Health.Damage(100f, P);
        bool open = h.Brute == EnemyAI.BrutePhase.Winded && Mathf.Abs(m2 - h.Health.Current - 100f * Constants.BruteOpenMult) < 1f;
        Check(peril && smashedThrough && open, "brute From range it scrapes and snorts, then charges (a perilous sweep) that a block does not stop; a finished charge leaves it winded and open from any side",
            $"peril={peril} hits={h.BruteHits} dmg={hp0 - Hp():0} winded={h.Brute} open={open}", "brute");
        EnemyAI.RamWorld = ramWas;
        Check(ramCalls >= 2 && h.ChargeRams == h.ChargeRamTries && h.ChargeRams >= 2,
            "brute The charge rams the structures in its line through the world's Ram (a few times a second, along the charge)",
            $"calls={ramCalls} rams={h.ChargeRams} tries={h.ChargeRamTries}", "brute");
        h.QueueFree();
        await Frames(2);
        P.Health.SetCurrent(P.Health.MaxHealth);

        // ---- 1/1: berserk (its Warden fell), its one swing is there for a person to read and to answer
        var said = new System.Collections.Generic.List<string>();
        async Task<(float warn, float hurt, bool ring, float rest)> Berserk(string how, float late)
        {   // late: seconds before the blow at which the player first moves
            await Place(home, 0f, 4); P.Health.SetCurrent(P.Health.MaxHealth);
            var b = Hulk(new Vector3(0f, 0f, -6f)); await Frames(3);
            b.Target = P; b.SnapLeash();
            for (int i = 0; i < 240 && b.State != AiState.Windup; i++) await Frame();
            float hp = Hp(), warn = 0f, rest = 0f; bool ring = true, moved = false; var side = P.GlobalTransform.Basis.X with { Y = 0f };
            while (b.State == AiState.Windup && warn < 3f)
            {
                if (warn > 0.05f) ring &= b.TellOn && !b.TellPeril;
                if (how != "stand" && b.WindupLeft <= late)
                {
                    if (how is "walk aside" or "walk back") { Input.ActionPress(how == "walk aside" ? Remiris.Core.InputActions.MoveLeft : Remiris.Core.InputActions.MoveBack); moved = true; }
                    else if (!moved) { moved = true; Input.ActionPress(Remiris.Core.InputActions.MoveLeft); Input.ActionPress(Remiris.Core.InputActions.Dodge); }
                    else if (how == "dodge") Input.ActionRelease(Remiris.Core.InputActions.Dodge);
                }
                await Frame(); warn += 1f / 60f;
            }
            await Frames(8); ReleaseAll(); float hurt = hp - Hp();
            for (int i = 0; i < 300 && b.State != AiState.Windup; i++) { if (how == "stand") { P.GlobalPosition = home; P.Health.SetCurrent(P.Health.MaxHealth); } await Frame(); rest += 1f / 60f; }
            said.Add($"{how}@{late:0.00}: warn {warn:0.00} hurt {hurt:0} ring {ring} next after {rest:0.00}");
            b.QueueFree(); await Frames(4);
            return (warn, hurt, ring, rest);
        }
        var stand = await Berserk("stand", 0f);
        var d1 = await Berserk("dodge", 0.25f); var d2 = await Berserk("dodge", 0.15f);
        var w1 = await Berserk("walk aside", 0.45f); var w2 = await Berserk("walk aside", 0.3f); var w3 = await Berserk("walk back", 0.45f); var w4 = await Berserk("walk back", 0.3f);
        Check(stand.warn >= 0.8f && stand.ring && stand.hurt > 20f && stand.rest >= 0.5f && d1.hurt <= 0f && w1.hurt <= 0f && w3.hurt <= 0f,
            "brute A berserk Hulk shows its tell through the whole windup, leaves time to answer it by stepping away or dodging, and rests between swings", string.Join("; ", said), "brute");
        P.Health.SetCurrent(P.Health.MaxHealth);
    }
}
