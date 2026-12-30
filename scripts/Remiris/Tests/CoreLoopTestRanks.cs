using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>The Warden ranks from the story fight passes: the Paviser (pavise, post, orders its Hulks) and the Herald
/// (horn calls bring waves, a hit chokes the call, its death stops the waves and unchains its Hulk). Tag: ranks.</summary>
public partial class CoreLoopTest
{
    async Task RankTests()
    {
        ReleaseAll();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 8);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.Health.GodMode = true;
        var made = new List<EnemyAI>();
        async Task Clear() { foreach (var e in made) if (IsInstanceValid(e)) e.QueueFree(); made.Clear(); await Frames(3); await Place(home, 0f, 3); }
        EnemyAI Foe(string id, Vector3 off) { var e = EnemyAI.Spawn(_main, id, home + off, Mathf.Pi); made.Add(e); return e; }

        // ---- both are Wardens: they keep a mind and speak
        var pv = Foe("thrall_paviser", new Vector3(0f, 0f, -4f));
        var hd = Foe("thrall_herald", new Vector3(6f, 0f, -8f));
        await Frames(3);
        Check(pv.Kind == EnemyAI.ThrallKind.Warden && hd.Kind == EnemyAI.ThrallKind.Warden && pv.Rank == WardenRank.Paviser && hd.Rank == WardenRank.Herald,
            "ranks The Paviser and the Herald are Warden ranks (they keep a mind and the Pack Law)", $"pv={pv.Kind}/{pv.Rank} hd={hd.Kind}/{hd.Rank}", "ranks");
        hd.QueueFree();

        // ---- the pavise: from the front it turns most of a blow and keeps its break bar; from behind it takes the full blow
        pv.Freeze_(true);
        pv.Target = P; pv.Enter(AiState.Chase);
        await Frames(2);
        pv.Freeze_(true);
        var front = pv.GlobalPosition + pv.Forward * 2f;
        var back = pv.GlobalPosition - pv.Forward * 2f;
        var hitter = new Node3D(); _main.AddChild(hitter);
        hitter.GlobalPosition = front;
        float h0 = pv.Health.Current, p0 = pv.Posture;
        pv.Health.Damage(40f, hitter); pv.AddPosture(20f, hitter);
        float frontDmg = h0 - pv.Health.Current, frontPost = pv.Posture - p0;
        hitter.GlobalPosition = back;
        h0 = pv.Health.Current; p0 = pv.Posture;
        pv.Health.Damage(40f, hitter); pv.AddPosture(20f, hitter);
        float backDmg = h0 - pv.Health.Current, backPost = pv.Posture - p0;
        hitter.GlobalPosition = front; pv.Enter(AiState.Recover); h0 = pv.Health.Current;
        pv.Health.Damage(40f, hitter); float openDmg = h0 - pv.Health.Current;
        pv.Enter(AiState.Chase);
        hitter.QueueFree();
        Check(openDmg > backDmg * 0.6f, "ranks A Paviser gathering itself after a swing has its pavise down: bait the swing, then hit the front", $"open={openDmg:0.0} front={frontDmg:0.0} back={backDmg:0.0}", "ranks");
        Check(frontDmg < backDmg * 0.3f && frontPost < backPost * 0.5f && pv.PaviseBlocks >= 1,
            "ranks The Paviser's pavise turns most of a frontal blow and keeps its break bar; flank it",
            $"front dmg={frontDmg:0.0} posture={frontPost:0.0} back dmg={backDmg:0.0} posture={backPost:0.0} blocks={pv.PaviseBlocks}", "ranks");

        // ---- it holds its post: dragged away, it walks back
        pv.Freeze_(false);
        pv.Post = home + new Vector3(0f, 0f, -4f);
        await Place(home + new Vector3(0f, 0f, 14f), 0f, 3);   // the player far off, past the post
        pv.GlobalPosition = home + new Vector3(0f, 0.05f, 5f);
        pv.Target = P; pv.Sense.Awareness = 1f; pv.Enter(AiState.Chase);
        for (int i = 0; i < 240; i++) await Frame();
        float fromPost = new Vector2(pv.GlobalPosition.X - pv.Post.Value.X, pv.GlobalPosition.Z - pv.Post.Value.Z).Length();
        Check(fromPost <= Constants.PaviserHoldRadius + 1f, "ranks A Paviser holds its post: it never strays far from it, even to chase",
            $"fromPost={fromPost:0.0} radius={Constants.PaviserHoldRadius}", "ranks");
        await Clear();

        // ---- it orders its chained Hulk to charge; its death unchains the Hulk
        var pv2 = Foe("thrall_paviser", new Vector3(0f, 0f, -3f));
        var hk = Foe("thrall_hulk_shield", new Vector3(3f, 0f, -13f));
        await Frames(3);
        hk.ChainedTo = pv2;
        hk.DebugHandCooldown(999f);
        pv2.Target = P; hk.Target = P;
        pv2.Sense.Awareness = 1f; hk.Sense.Awareness = 1f;
        pv2.Enter(AiState.Chase); hk.Enter(AiState.Chase);
        await Frames(5);
        hk.DebugChargeCooldown(999f);   // only the Paviser's order sends it
        for (int i = 0; i < 60 * 6 && pv2.Orders == 0; i++) await Frame();
        bool ordered = pv2.Orders >= 1 && hk.OrderedCharges >= 1;
        int fell = 0; System.Action<EnemyAI, WardenRank> onFell = (_, r) => { if (r == WardenRank.Paviser) fell++; };
        EnemyAI.OnRankFell += onFell;
        pv2.Health.Damage(9999f, P);
        for (int i = 0; i < 30 && !hk.Unleashed; i++) await Frame();
        EnemyAI.OnRankFell -= onFell;
        Check(ordered && hk.Unleashed && fell == 1, "ranks A Paviser orders its chained Hulk to charge; its death unchains the Hulk and breaks the assault",
            $"orders={pv2.Orders} hulkOrdered={hk.OrderedCharges} unleashed={hk.Unleashed} fell={fell} hk={hk.State}/{hk.Brute} chain={(hk.ChainedTo == null ? "null" : IsInstanceValid(hk.ChainedTo) ? hk.ChainedTo.State.ToString() : "freed")} pvState={(IsInstanceValid(pv2) ? pv2.State.ToString() : "freed")} dist={hk.GlobalPosition.DistanceTo(P.GlobalPosition):0.0}", "ranks");
        await Clear();

        // ---- the Herald: its horn brings a wave linked to it; a hit during the horn chokes the call
        var h = Foe("thrall_herald", new Vector3(0f, 0f, -7f));
        var hk2 = Foe("thrall_hulk", new Vector3(4f, 0f, -12f));
        await Frames(3);
        hk2.ChainedTo = h; hk2.Freeze_(true);
        h.Target = P; h.Sense.Awareness = 1f; h.Enter(AiState.Chase);
        int asked = 0;
        h.WaveCaller = (herald, n) =>
        {
            asked++;
            var w = Foe("thrall_pack", herald.GlobalPosition + new Vector3(2f + n, 0f, -2f) - home);
            return new[] { w };
        };
        for (int i = 0; i < 60 * 8 && h.Calls == 0; i++) await Frame();
        bool waveCame = h.Calls == 1 && asked == 1 && made.Count(e => IsInstanceValid(e) && e.Def.Id == "thrall_pack" && Morale.Of(e).Warden == h) == 1;
        // the next call: hit it during the windup
        for (int i = 0; i < 60 * 20 && !h.Sounding; i++) await Frame();
        bool sounding = h.Sounding;
        h.Health.Damage(Constants.HeraldChokeDamage + 5f, P);
        for (int i = 0; i < 40 && h.CallsChoked == 0; i++) await Frame();
        bool choked = h.CallsChoked == 1 && h.Calls == 1;
        Check(waveCame && sounding && choked, "ranks A Herald's horn brings the next wave (linked to it); a hit during the horn chokes the call",
            $"calls={h.Calls} asked={asked} sounding={sounding} choked={h.CallsChoked} nowSounding={h.Sounding} st={h.State} hp={h.Health.Current:0} duel={h.Dueling} talk={h.Talking} elite={h.EliteOn}", "ranks");

        // ---- killing it stops the waves and unchains its Hulk
        hk2.Freeze_(false);
        h.Health.Damage(9999f, P);
        for (int i = 0; i < 30 && !hk2.Unleashed; i++) await Frame();
        int callsAtDeath = h.Calls;
        await Frames(60);
        Check(hk2.Unleashed && asked == callsAtDeath, "ranks Killing a Herald stops the waves and unchains its Hulk",
            $"unleashed={hk2.Unleashed} asked={asked} calls={callsAtDeath}", "ranks");
        await Clear();
        P.Health.GodMode = false;
    }
}
