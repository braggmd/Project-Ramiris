using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Azure Expanse charged fauna fights (12/04). Tag: fauna.</summary>
public partial class CoreLoopTest
{
    async Task FaunaTests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 8);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.Health.GodMode = true;
        var fwd = (-P.GlobalBasis.Z with { Y = 0f }).Normalized();

        async Task<EnemyAI> Fauna(string creature, float dist, float yaw = Mathf.Pi)
        {
            var e = EnemyAI.Spawn(_main, EnemyAI.Wildlife[creature].Def, P.GlobalPosition + fwd * dist, yaw, null, "eco:" + creature);
            await Frames(3);
            e.Freeze_(true);
            return e;
        }
        float Hit(EnemyAI e, Node src) { e.Health.SetCurrent(e.Health.MaxHealth); return e.Health.Damage(10f, src); }
        string[] fighters = { "reef_warden", "azure_drake", "abyssal_siren", "trench_behemoth", "veil_phantom", "barnacle_hulk" };

        // ---- data: six kits, each with a peril; counters their own; koi bolts; the sky whale is never a fight
        bool kits = FaunaKits.Table.Count == 6 && FaunaKits.Table.Values.All(k => k.Any(m => m.Peril != Peril.None));
        bool counters = FaunaKits.Counters.Count == 6 && FaunaKits.Counters.Values.Concat(BeastKits.Counters.Values).Distinct().Count() == 6 + BeastKits.Counters.Count;
        bool rows = fighters.All(c => EnemyAI.Wildlife.ContainsKey(c)) && EnemyAI.Wildlife["luminous_koi"].Temper == WildTemper.Skittish && !EnemyAI.Wildlife.ContainsKey("sky_whale");
        bool attachAll = true;
        foreach (var c in fighters)
        {
            var e = await Fauna(c, 30f);
            attachAll &= FaunaFight.Of(e) != null && e.KitNow.SequenceEqual(FaunaKits.Table[e.Def.Id]);
            e.QueueFree();
        }
        await Frames(2);
        Check(kits && counters && rows && attachAll, "fauna Six charged fauna fight with their own kits, each with a perilous move and its own counter; the koi bolts and the sky whale is never hunted",
            $"kits={kits} counters={counters} rows={rows} attach={attachAll}", "fauna");

        // ---- Reef warden: Aqua calms it; Volt staggers it and it takes more
        var rw = await Fauna("reef_warden", 4f);
        var ff = FaunaFight.Of(rw);
        float rwPlain = Hit(rw, P);
        rw.Host.SetTimed(StatusIds.Wet, 1, 5f); await Frames(2);
        bool calmed = ff.Calmed == 1;
        rw.Host.Remove(StatusIds.Wet);
        rw.Host.Apply(StatusIds.Charged); await Frames(2);
        float rwShock = Hit(rw, P);
        Check(calmed && rw.ForcedStunLeft > 0.3f && rwShock > rwPlain * 1.3f, "fauna Reef warden: Aqua calms it; Volt staggers it and it takes more",
            $"calmed={ff.Calmed} stun={rw.ForcedStunLeft:0.0} volt={rwShock:0.0} plain={rwPlain:0.0}", "fauna");
        rw.QueueFree(); await Frames(2);

        // ---- Azure drake: dodge the dive, strike the climb; Hoarfrost grounds the dive
        var dr = await Fauna("azure_drake", 5f);
        ff = FaunaFight.Of(dr);
        float drPlain = Hit(dr, P);
        dr.Freeze_(false); dr.DebugClearMoveCooldowns(); dr.ForceMoveId = "dive"; dr.Enter(AiState.Windup);
        await Frames(8);
        P.Movement.Teleport(home + fwd.Cross(Vector3.Up) * 8f, 0f);   // the dodge
        for (int i = 0; i < 400 && ff.Climbs == 0; i++) await Frame();
        float climbHit = dr.State == AiState.Recover ? Hit(dr, P) : 0f;
        dr.Freeze_(true);
        P.Movement.Teleport(home, 0f);
        dr.Host.Apply(StatusIds.Chilled);
        bool noDive = Enumerable.Range(0, 16).All(_ => { dr.DebugClearMoveCooldowns(); return dr.DebugPickMove()?.Id != "dive"; });
        Check(ff.Climbs == 1 && climbHit > drPlain * 1.4f && noDive, "fauna Azure drake: dodge the perilous dive and strike as it climbs; Hoarfrost stiffens its wings so it cannot dive",
            $"climbs={ff.Climbs} climbHit={climbHit:0.0} plain={drPlain:0.0} noDive={noDive}", "fauna");
        dr.QueueFree(); await Frames(2);

        // ---- Abyssal siren: a hit breaks the song; Thrum silences it
        var si = await Fauna("abyssal_siren", 6f);
        ff = FaunaFight.Of(si);
        si.Freeze_(false); si.DebugClearMoveCooldowns(); si.ForceMoveId = "song"; si.Enter(AiState.Windup);
        await Frames(10);
        bool singing = si.State == AiState.Windup && si.CurMove?.Id == "song" && si.CurrentPeril == Peril.Grab;
        si.Health.Damage(5f, P);
        await Frames(2);
        bool broke = ff.SongsBroken == 1 && si.ForcedStunLeft > 0.5f;
        si.Freeze_(true);
        float siPlain = Hit(si, P);
        si.Host.SetTimed(StatusIds.Detuned, 1, Constants.RattledDuration); await Frames(2);
        float siThrum = Hit(si, P);
        bool noSong = Enumerable.Range(0, 16).All(_ => { si.DebugClearMoveCooldowns(); return si.DebugPickMove()?.Id != "song"; });
        Check(singing && broke && noSong && siThrum > siPlain * 1.3f, "fauna Abyssal siren: its perilous song pulls you in, a hit while it sings breaks it, and Thrum silences it",
            $"singing={singing} broken={ff.SongsBroken} stun={si.ForcedStunLeft:0.0} noSong={noSong} thrum={siThrum:0.0} plain={siPlain:0.0}", "fauna");
        si.QueueFree(); await Frames(2);

        // ---- Trench behemoth: it never moves; the bite is on a beat; Dawnlight blinds it
        var tb = await Fauna("trench_behemoth", 7f);
        ff = FaunaFight.Of(tb);
        var at = tb.GlobalPosition;
        tb.Freeze_(false);
        await Frames(90);
        bool rooted = tb.GlobalPosition.DistanceTo(at) < 0.3f;
        tb.Freeze_(true);
        bool beat = Mathf.IsEqualApprox(tb.Def.CooldownMin, tb.Def.CooldownMax);
        float tbPlain = Hit(tb, P);
        tb.Host.SetTimed(StatusIds.Dazzled, 1, 4f); await Frames(2);
        float tbBlind = Hit(tb, P);
        bool gape = FaunaKits.Table["wl_trench_behemoth"].First(m => m.Id == "gape_bite").Windup >= 1.8f;
        Check(rooted && beat && gape && tbBlind > tbPlain * 1.3f && tb.ForcedStunLeft > 0.3f, "fauna Trench behemoth: it never moves and bites on a fixed beat after a long gape; Dawnlight blinds it",
            $"rooted={rooted} beat={beat} gape={gape} blind={tbBlind:0.0} plain={tbPlain:0.0} stun={tb.ForcedStunLeft:0.0}", "fauna");
        tb.QueueFree(); await Frames(2);

        // ---- Veil phantom: a fixed Dawnlight ward; Pyre burns it
        var vp = await Fauna("veil_phantom", 5f);
        var ward = EnemyWard.Of(vp);
        bool warded = ward != null && ward.Power == Polarity.Luminous && ward.Answered(Polarity.Thermal) && !ward.Answered(Polarity.Aqua);
        float vpPlain = Hit(vp, P);
        vp.Host.SetTimed(StatusIds.Burn, 1, 3f); await Frames(1);
        float vpBurn = Hit(vp, P);
        Check(warded && vpBurn > vpPlain * 1.3f, "fauna Veil phantom: its Dawnlight ward is fixed (Draw or Pyre answers it) and Pyre burns it",
            $"warded={warded} burn={vpBurn:0.0} plain={vpPlain:0.0}", "fauna");
        vp.QueueFree(); await Frames(2);

        // ---- Barnacle hulk: the shell turns blades; claws up opens the underside; Thrum cracks the shell
        var bh = await Fauna("barnacle_hulk", 2f);
        ff = FaunaFight.Of(bh);
        float shell = Hit(bh, P);
        bh.DebugClearMoveCooldowns(); bh.ForceMoveId = "pinch"; bh.Enter(AiState.Windup);
        await Frames(1);
        float under = Hit(bh, P);
        bh.Enter(AiState.Circle);
        bh.Host.SetTimed(StatusIds.Detuned, 1, Constants.RattledDuration); await Frames(2);
        float cracked = Hit(bh, P);
        Check(ff.ShellDeflects >= 1 && under > shell * 3f && ff.Cracks == 1 && cracked > shell * 3f, "fauna Barnacle hulk: the shell turns blades until it raises its claws (the underside opens); Thrum cracks the shell",
            $"shell={shell:0.0} under={under:0.0} cracked={cracked:0.0} cracks={ff.Cracks}", "fauna");
        bh.QueueFree(); await Frames(2);
        P.Health.GodMode = false;
    }
}
