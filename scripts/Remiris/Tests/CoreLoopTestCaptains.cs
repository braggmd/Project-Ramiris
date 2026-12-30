using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>combat 12/04: the three Warden captains as recurring rivals. Tag: captains.</summary>
public partial class CoreLoopTest
{
    async Task CaptainTests()
    {
        ReleaseAll();
        StoryFlags.ClearPrefix("warden.");
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 8);
        P.Health.SetCurrent(P.Health.MaxHealth);
        var fwd = (-P.GlobalBasis.Z with { Y = 0f }).Normalized();

        // ---- Ysgar's crook: a perilous sweep that drags the player in front of him; step out of reach and it misses
        var y = CaptainDuel.Spawn(_main, "ysgar", P.GlobalPosition + fwd * 4f, P, last: false, talk: 0f);
        var yb = y.Body;
        await Frames(3);
        yb.Freeze_(true); yb.Target = P;
        y.DebugHook();
        Peril seen = Peril.None;
        for (int i = 0; i < 90 && y.HookPulls == 0; i++) { y.Step(1f / 60f); if (yb.BossPeril != Peril.None) seen = yb.BossPeril; await Frame(); }
        float dist = (P.GlobalPosition - yb.GlobalPosition) with { Y = 0f } is var v ? v.Length() : 99f;
        bool pulled = y.Hooks == 1 && y.HookPulls == 1 && seen == Peril.Sweep && dist < 2f;
        await Frames(60);
        var awayDir = ((P.GlobalPosition - yb.GlobalPosition) with { Y = 0f }).Normalized();
        P.GlobalPosition = (yb.GlobalPosition + awayDir * 4f) with { Y = P.GlobalPosition.Y };
        await Frames(2);
        y.DebugHook(); y.Step(1f / 60f);
        P.GlobalPosition = (yb.GlobalPosition + awayDir * 9f) with { Y = P.GlobalPosition.Y };
        for (int i = 0; i < 90 && y.Hooks < 3; i++) { y.Step(1f / 60f); await Frame(); }
        bool missed = y.Hooks >= 2 && y.HookPulls == 1;
        Check(pulled && missed && y.Played.Contains("challenge") && y.Played.Contains("hook"),
            "captains Ysgar's crook-halberd: a perilous sweep tell, then it drags the player in front of him; out of reach it misses",
            $"hooks={y.Hooks} pulls={y.HookPulls} tell={seen} dist={dist:0.0} played={string.Join(",", y.Played)}", "captains");
        yb.QueueFree(); await Frames(3);
        P.Health.SetCurrent(P.Health.MaxHealth);

        // ---- Hessa: a Herald whose horn brings waves; when the horn is spent she drops it and fights as a Warden
        await Place(home, 0f, 4);
        var h = CaptainDuel.Spawn(_main, "hessa", P.GlobalPosition + fwd * 7f, P, last: true, talk: 0f);
        var hb = h.Body;
        await Frames(3);
        hb.Freeze_(true); hb.Target = P;
        bool herald = hb.Rank == WardenRank.Herald && hb.WavesLeft == Constants.HessaWaves;
        var wave = hb.WaveCaller(hb, 1).ToList();
        bool called = wave.Count == 2 && h.Played.Contains("horn");
        hb.WavesLeft = 0; h.Step(1f / 60f);
        bool alone = h.HornDropped && hb.Rank == WardenRank.Warden && h.Played.Contains("drop_horn");
        Check(herald && called && alone, "captains Hessa calls her pack with the horn, then drops it and fights alone as a Warden",
            $"herald={herald} wave={wave.Count} alone={alone} played={string.Join(",", h.Played)}", "captains");
        foreach (var w in wave) if (IsInstanceValid(w)) w.QueueFree();
        // her last duel with a struck-first record: no proof, the cold line
        StoryFlags.Set("warden.hessa.struck_first");
        hb.Health.Damage(hb.Health.Current + 10f, P);
        await Frames(2);
        bool cold = !StoryFlags.Has("warden.hessa.proved_wrong") && h.LastLine.StartsWith("As I said") && StoryFlags.Has("warden.hessa.dead");
        Check(cold && hb.LastDuel, "captains A captain's last duel is to the death, and its last line follows the record (Hessa struck first: \"As I said. Your kind.\")",
            $"last={hb.LastDuel} line={h.LastLine} proved={StoryFlags.Has("warden.hessa.proved_wrong")}", "captains");
        await Frames(3);

        // ---- Korrund: a Paviser; blows on his shield make him brace; at a gate his clock runs and the wall holds
        await Place(home, 0f, 4);
        var k = CaptainDuel.Spawn(_main, "korrund", P.GlobalPosition + fwd * 3f, P, last: false, talk: 0f);
        var kb = k.Body;
        k.HoldSeconds = 1f;
        await Frames(3);
        kb.Freeze_(true); kb.Target = P;
        float hp0 = kb.Health.Current;
        kb.Health.Damage(100f, P);
        for (int i = 0; i < 80; i++) { k.Step(1f / 60f); await Frame(); }
        bool wall = kb.Rank == WardenRank.Paviser && kb.PaviseBlocks >= 1 && hp0 - kb.Health.Current < 50f && k.Braces == 1 && k.Played.Contains("brace");
        bool held = k.Held && StoryFlags.Has("warden.korrund.held");
        Check(wall && held, "captains Korrund's tower shield turns a frontal blow and he braces; at a district gate the wall holds when his clock runs out",
            $"pavise={kb.PaviseBlocks} lost={hp0 - kb.Health.Current:0.0} braces={k.Braces} held={held}", "captains");
        kb.QueueFree(); await Frames(3);

        // ---- Ysgar's last duel with a clean record: he names the player, and falling gives his cloth (worthy)
        StoryFlags.ClearPrefix("warden.ysgar");
        bool lastTable = CaptainDuel.IsLast("enc_1_12", "ysgar") && CaptainDuel.IsLast("enc_2_11", "korrund") && CaptainDuel.IsLast("enc_4_04", "hessa") && !CaptainDuel.IsLast("enc_4_06", "ysgar");   // Oriid 12/16: Ysgar and Korrund die in their first duels
        var kLast = CaptainDuel.Spawn(_main, "korrund", P.GlobalPosition + fwd * 14f, P, last: true, talk: 0f); var kGate = CaptainDuel.Spawn(_main, "korrund", P.GlobalPosition + fwd * 18f, P, talk: 0f);
        Check(kLast.Body.BlowScale < kGate.Body.BlowScale && kLast.Body.Health.MaxHealth < kGate.Body.Health.MaxHealth, "captains Korrund's only duel at the house door is tuned for one player: softer blows, a little less health than at a gate", $"blow={kLast.Body.BlowScale} hp={kLast.Body.Health.MaxHealth:0}/{kGate.Body.Health.MaxHealth:0}", "captains");
        kLast.Body.QueueFree(); kGate.Body.QueueFree();
        var y2 = CaptainDuel.Spawn(_main, "ysgar", P.GlobalPosition + fwd * 5f, P, last: true, talk: 0f);
        await Frames(3);
        y2.Body.Freeze_(true); y2.Body.Target = P; y2.Step(1f / 60f);
        string open = y2.OpenLine;
        y2.Body.Health.Damage(y2.Body.Health.Current + 10f, P);
        await Frames(2);
        bool worthy = StoryFlags.Has("warden.ysgar.worthy") && y2.LastLine.StartsWith("Wear it") && open.StartsWith("Look at me when you do it");   // a first meeting that is also the last opens with the meeting line
        Check(lastTable && worthy, "captains Ysgar's only duel (his last, at the Second Cascade) on a clean record: he opens with the meeting line and falls giving his cloth (warden.ysgar.worthy)",
            $"table={lastTable} open={open} line={y2.LastLine} worthy={StoryFlags.Has("warden.ysgar.worthy")}", "captains");
        StoryFlags.ClearPrefix("warden.");
        P.Health.SetCurrent(P.Health.MaxHealth);
        await Frames(3);
    }
}
