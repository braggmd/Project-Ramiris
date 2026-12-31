using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Beast tribe kits and the foe counters pass (12/04). Tag: tribes.</summary>
public partial class CoreLoopTest
{
    async Task TribesTests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 8);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.Health.GodMode = true;
        var fwd = (-P.GlobalBasis.Z with { Y = 0f }).Normalized();

        async Task<EnemyAI> Beast(string tribe, float dist, float yaw = Mathf.Pi)
        {
            var e = EnemyAI.Spawn(_main, "beast", P.GlobalPosition + fwd * dist, yaw, null, "eco:beast_" + tribe);
            await Frames(3);
            e.Freeze_(true);
            return e;
        }
        float Hit(EnemyAI e, Node src) { e.Health.SetCurrent(e.Health.MaxHealth); return e.Health.Damage(10f, src); }

        // ---- data: four kits, each with a peril and a counter, and no two foes share a counter
        var plain = await Beast("hollowhorn", 30f);
        var bt = BeastTribe.Of(plain);
        bool kits = BeastKits.Table.Count == 4 && BeastKits.Table.Values.All(k => k.Any(m => m.Peril != Peril.None))
            && BeastKits.Table.Values.SelectMany(k => k.Select(m => m.Peril)).Where(p => p != Peril.None).Distinct().Count() == 3;
        bool counters = BeastKits.Counters.Count >= 7 && BeastKits.Counters.Values.Distinct().Count() == BeastKits.Counters.Count;
        bool attached = bt != null && bt.Tribe == Tribe.Hollowhorn && plain.KitNow.Any(m => m.Id == "drag_charge")
            && Mathf.IsEqualApprox(plain.Health.MaxHealth, EnemyDefs.Get("beast").MaxHealth * Constants.HollowhornHealth);
        var untagged = EnemyAI.Spawn(_main, "beast", P.GlobalPosition + fwd * 34f, 0f);
        await Frames(2);
        bool generic = BeastTribe.Of(untagged) == null && untagged.KitNow.Any(m => m.Id == "charge");
        plain.QueueFree(); untagged.QueueFree();
        Check(kits && counters && attached && generic, "tribes Four Beast tribe kits each carry a peril (sweep, thrust, grab between them); every foe's counter is its own; the tag picks the tribe and an untagged beast keeps the old kit",
            $"kits={kits} counters={counters} attached={attached} generic={generic}", "tribes");

        // ---- Hollowhorn: a sidestepped charge sticks its horns; chilled, it trips
        var hh = await Beast("hollowhorn", 5f);
        bt = BeastTribe.Of(hh);
        hh.Freeze_(false); hh.DebugClearMoveCooldowns(); hh.ForceMoveId = "drag_charge"; hh.Enter(AiState.Windup);
        for (int i = 0; i < 90 && !hh.Leapt; i++) await Frame();   // 12/31: it has gone, and can't turn any more
        P.Movement.Teleport(home + fwd.Cross(Vector3.Up) * 8f, 0f);   // the sidestep
        for (int i = 0; i < 160 && bt.Stuck == 0; i++) await Frame();
        bool stuck = bt.Stuck == 1;
        await Frames(10);
        P.Movement.Teleport(home, 0f);
        hh.Host.Apply(StatusIds.Chilled);
        float hot = Hit(hh, P);
        hh.Host.Remove(StatusIds.Chilled); hh.Host.Remove(StatusIds.Frozen);
        float cold0 = Hit(hh, P);
        hh.Host.Apply(StatusIds.Chilled);
        for (int i = 0; i < 120 && hh.State != AiState.Circle && hh.State != AiState.Chase; i++) await Frame();
        hh.DebugClearMoveCooldowns(); hh.ForceMoveId = "drag_charge"; hh.Enter(AiState.Windup);
        for (int i = 0; i < 120 && bt.Trips == 0; i++) { if (!hh.Host.Has(StatusIds.Chilled)) hh.Host.Apply(StatusIds.Chilled); await Frame(); }
        bool trips = bt.Trips == 1;
        Check(stuck && trips && hot > cold0 * 1.3f, "tribes Hollowhorn: sidestep the drag-hoof charge and its horns stick fast; Hoarfrost makes it trip on the charge and take more",
            $"stuck={bt.Stuck} trips={bt.Trips} chilled={hot:0.0} plain={cold0:0.0}", "tribes");
        hh.QueueFree();
        await Frames(2);

        // ---- Stiltwing: under the legs it can only kick and hits land harder; Thrum buckles it
        var sw = await Beast("stiltwing", 1.0f);
        bt = BeastTribe.Of(sw);
        float under = Hit(sw, P);
        sw.GlobalPosition = P.GlobalPosition + fwd * 2.8f; await Frames(1);
        float far = Hit(sw, P);
        sw.GlobalPosition = P.GlobalPosition + fwd * 1.0f; await Frames(1);
        sw.DebugClearMoveCooldowns();
        bool onlyKick = Enumerable.Range(0, 12).Select(_ => { sw.DebugClearMoveCooldowns(); return sw.DebugPickMove()?.Id; }).All(id => id == "knee_kick");
        sw.Host.SetTimed(StatusIds.Detuned, 1, Constants.RattledDuration);   // as Thrum rattles a foe (PowerSync.Rattle)
        await Frames(2);
        bool buckles = bt.Buckles == 1 && sw.ForcedStunLeft > 1f;
        Check(under > far * 1.25f && onlyKick && buckles, "tribes Stiltwing: close in under the legs, where it can only kick and takes more; Thrum buckles it",
            $"under={under:0.0} far={far:0.0} onlyKick={onlyKick} buckles={bt.Buckles} stun={sw.ForcedStunLeft:0.0}", "tribes");
        sw.QueueFree();
        await Frames(2);

        // ---- Rimeback: frost in front, soft behind, immune to cold; fire melts the frost; linger behind and the antlers rattle
        var rb = await Beast("rimeback", 2.0f, Mathf.Pi);   // facing the player
        bt = BeastTribe.Of(rb);
        float front = Hit(rb, P);
        rb.SetYawForTest(0f); await Frames(1);   // turned away
        float back = Hit(rb, P);
        rb.Host.Apply(StatusIds.Chilled);
        await Frames(2);
        bool coldProof = !rb.Host.Has(StatusIds.Chilled) && rb.TurnMult < 0.5f;
        bool pickedRattle = false;
        for (int i = 0; i < 200 && !pickedRattle; i++)
        {
            await Frame();
            if (bt.BehindT >= Constants.RimebackRattleAfter) { rb.DebugClearMoveCooldowns(); pickedRattle = rb.DebugPickMove()?.Id == "spine_rattle"; }
        }
        rb.SetYawForTest(Mathf.Pi); await Frames(1);
        rb.Host.Apply(StatusIds.Heated);
        await Frames(1);
        float melted = Hit(rb, P);
        Check(back > front * 1.8f && coldProof && pickedRattle && bt.Melts == 1 && melted > front * 1.6f,
            "tribes Rimeback: frost-armoured in front and soft behind, slow to turn and cold-proof; linger behind and the spine rattles; Pyre melts the frost",
            $"front={front:0.0} back={back:0.0} coldProof={coldProof} rattle={pickedRattle} melts={bt.Melts} melted={melted:0.0}", "tribes");
        // 12/30: a blow on the frosted front never stops its swing; one from behind does, and so does one on a melted front
        var rm = await Beast("rimeback", 2.0f, Mathf.Pi);
        rm.DebugForceWindup(); EnemyAI.TakePosture(rm, 5f, P, false, Vector3.Zero); int frosted = rm.Flinches; bool swings = rm.State == AiState.Windup;
        rm.SetYawForTest(0f); await Frames(1); rm.DebugForceWindup(); EnemyAI.TakePosture(rm, 5f, P, false, Vector3.Zero); int behind = rm.Flinches;
        rm.SetYawForTest(Mathf.Pi); await Frames(1); rm.Host.Apply(StatusIds.Heated); await Frames(1);
        rm.DebugForceWindup(); EnemyAI.TakePosture(rm, 5f, P, false, Vector3.Zero); int thawed = rm.Flinches;
        Check(frosted == 0 && swings && behind == 1 && thawed == 2, "tribes Rimeback: a blow on its frosted front never stops its swing; from behind, or once the frost melts, it does",
            $"frosted={frosted} swings={swings} behind={behind} thawed={thawed}", "tribes");
        rm.QueueFree();
        rb.QueueFree();
        await Frames(2);

        // ---- Brinejaw: wet from the sea and quick; it slows as it dries; Volt drops it
        var bj = await Beast("brinejaw", 3f);
        bt = BeastTribe.Of(bj);
        bool wet = bj.Host.Has(StatusIds.Wet) && bj.TribeSpeed > 1f;
        bj.Host.Remove(StatusIds.Wet);
        bt.DebugDry(Constants.BrinejawDrySeconds);
        await Frames(2);
        bool slow = bj.TribeSpeed < 0.7f && bt.Dryness >= 0.99f;
        bj.Host.Apply(StatusIds.Charged);
        await Frames(2);
        float shocked = Hit(bj, P);
        bool shock = bt.Shocks == 1 && bj.ForcedStunLeft > 1f;
        bj.Host.SetTimed(StatusIds.Wet, 1, 5f);
        await Frames(2);
        bool rewet = bt.Dryness < 0.05f && bj.TribeSpeed > 1f;
        Check(wet && slow && shock && rewet, "tribes Brinejaw: quick while wet, slow and clumsy once dry (Aqua wets it again); Volt drops it",
            $"wet={wet} slow={slow} speed={bj.TribeSpeed:0.00} shocks={bt.Shocks} stun={bj.ForcedStunLeft:0.0} rewet={rewet} hit={shocked:0.0}", "tribes");
        bj.QueueFree();
        await Frames(2);

        // ---- the v2 bodies (art 12/04): the kit drives the body's own clips, salt crust and frost
        var bjb = await Beast("brinejaw", 6f);
        bt = BeastTribe.Of(bjb);
        bjb.Freeze_(false);
        bjb.Host.Remove(StatusIds.Wet);
        bt.DebugDry(Constants.BrinejawDrySeconds);
        await Frames(3);
        var look = bt.Look;
        int crust = look == null ? 0 : look.FindChildren("dry_crust_*", "", true, false).OfType<Node3D>().Count(n => n.Visible);
        bool dryClip = bt.LastClip == "dry";
        bjb.QueueFree();
        var swb = await Beast("stiltwing", 6f);
        var bts = BeastTribe.Of(swb);
        swb.Host.SetTimed(StatusIds.Detuned, 1, Constants.RattledDuration);
        await Frames(2);
        bool buckleClip = bts.LastClip == "buckle";
        bool bodyOk = look == null || crust >= 3;
        Check(dryClip && buckleClip && bodyOk, "tribes The v2 bodies follow the kit: a dried Brinejaw shows its salt crust and dry idle, a Thrum buckle plays the buckle",
            $"dry={dryClip} buckle={buckleClip} look={(look != null)} crust={crust}", "tribes");
        swb.QueueFree();
        await Frames(2);

        // ---- Skirler under a roof; the Cultist's parry reel
        var sk = EnemyAI.Spawn(_main, "skirler", P.GlobalPosition + fwd * 2.5f, Mathf.Pi);
        await Frames(3); sk.Freeze_(true);
        bool rakeOpen = Enumerable.Range(0, 30).Any(_ => { sk.DebugClearMoveCooldowns(); return sk.DebugPickMove()?.Id is "rake" or "dive"; });
        var roof = new StaticBody3D { Name = "TestRoof" };
        roof.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(8f, 0.3f, 8f) } });
        _main.AddChild(roof); roof.GlobalPosition = P.GlobalPosition + Vector3.Up * 4f;
        await Frames(20);
        bool covered = EnemyRole.Roofed(P) && Enumerable.Range(0, 30).All(_ => { sk.DebugClearMoveCooldowns(); return sk.DebugPickMove()?.Id is not ("rake" or "dive"); });
        roof.QueueFree(); sk.QueueFree();
        var cu = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + fwd * 2f, Mathf.Pi);
        await Frames(3);
        cu.Parried(1f);
        bool reel = cu.CultistReels == 1 && cu.CounterOpenT >= Constants.CultistParryReel - 0.01f;
        cu.QueueFree();
        Check(rakeOpen && covered && reel, "tribes Skirlers rake and dive from above, but not at a fighter under a roof; a parried Cultist reels wide open",
            $"rakeOpen={rakeOpen} covered={covered} reel={reel}", "tribes");
        // ---- bounty kinds (quests thread 0013) all have a fighting body; a plain boss body stands tougher
        string[] bountyKinds = { "thrall_hulk", "thrall_hulk_claw", "thrall_hulk_shield", "binder", "skirler", "thrall_pack", "thrall_warden", "cultist",
            "cult_adept", "beast_rimeback", "beast_stiltwing", "beast_hollowhorn", "beast_brinejaw", "wl_grey_wolf", "wl_rat" };
        var missing = bountyKinds.Where(k => !EnemyDefs.Table.ContainsKey(Remiris.Story.EncounterStage.BodyFor(k).def)).ToList();
        bool ratKit = FoeMoves.Table.ContainsKey("wl_rat");
        Check(missing.Count == 0 && ratKit, "tribes Every bounty kind has a fighting body (canal rats included, with a bite and a leap)",
            $"missing={string.Join(",", missing)} ratKit={ratKit}", "tribes");
        // ---- the Workshop tell art (art thread's UI pass): an ordinary windup shows the amber ring plate and mark, a perilous one the crimson
        var tf = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + fwd * 2.2f, Mathf.Pi);
        await Frames(3);
        tf.DebugClearMoveCooldowns(); tf.ForceMoveId = "slash"; tf.Enter(AiState.Windup);
        await Frames(4);
        var artRing = tf.GetNodeOrNull<MeshInstance3D>("FeelTellArt");
        var mark = tf.GetNodeOrNull<Sprite3D>("FeelMark");
        var disc = tf.GetNodeOrNull<MeshInstance3D>("FeelTell");
        bool ordArt = artRing != null && artRing.Visible && mark != null && mark.Visible && disc != null && !disc.Visible
            && (artRing.MaterialOverride as StandardMaterial3D)?.AlbedoTexture?.ResourcePath.EndsWith("tell_ring_ordinary_256.png") == true;
        for (int i = 0; i < 90 && tf.State != AiState.Recover; i++) await Frame();
        for (int i = 0; i < 120 && tf.State != AiState.Circle && tf.State != AiState.Chase; i++) await Frame();
        tf.DebugClearMoveCooldowns(); tf.ForceMoveId = "thrust"; tf.Enter(AiState.Windup);
        await Frames(4);
        bool perArt = artRing != null && artRing.Visible && (artRing.MaterialOverride as StandardMaterial3D)?.AlbedoTexture?.ResourcePath.EndsWith("tell_ring_perilous_256.png") == true
            && mark?.Texture?.ResourcePath.EndsWith("tell_mark_perilous_64.png") == true;
        tf.QueueFree();
        bool artIn = ResourceLoader.Exists(EnemyAI.TellArtDir + "tell_ring_ordinary_256.png");
        Check(!artIn || ordArt && perArt, "tribes With the Workshop tell art in the build, windups show its amber ring and mark, perilous ones the crimson double ring and diamond",
            $"artIn={artIn} ordinary={ordArt} perilous={perArt}", "tribes");
        await Frames(3);
        P.Health.GodMode = false;
    }
}
