using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Combat;
using Remiris.Field;
using Remiris.Coop;
using Remiris.Core;
using Remiris.Items;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 co-op round 2 (OPTION): the combat round and world chemistry with two players: player 2's strings, posture,
/// weave arts and crouched casts, the ground acting on both, the law counting both, tandem moves, puzzle pieces and
/// Holm's yard for two. Tag: coop2.</summary>
public partial class CoreLoopTest
{
    async Task<string[]> RunStringAs(PlayerController who, int swings)
    {
        var names = new System.Collections.Generic.List<string>();
        for (int i = 0; i < swings; i++)
        {
            who.Stamina.Refill();
            bool ok = false;
            for (int f = 0; f < 120 && !ok; f++) { ok = who.Combat.TryAttack(); if (!ok) await Frame(); }
            if (!ok) break;
            names.Add(who.Combat.LastStepName);
            await Frame();
        }
        for (int i = 0; i < 200 && who.Combat.Phase != CombatPhase.Idle; i++) await Frame();
        return names.ToArray();
    }

    void EquipAs(PlayerController who, string id)
    {
        var inv = who.Inventory;
        if (inv.TwoHandedEquipped) inv.TwoHand(inv.TwoHandFrom.Value);
        var w = inv.Items.FirstOrDefault(i => i.Item.Def.Id == id)?.Item;
        if (w == null) { inv.TryAdd(ItemDatabase.Create(id)); w = inv.Items.FirstOrDefault(i => i.Item.Def.Id == id)?.Item; }
        inv.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        if (w != null) inv.EquipTo(w, Remiris.Inventory.EquipSlot.LeftHand);
        who.Combat.ApplyWeapon(w?.Def);
    }

    async Task CoopCombatTests()
    {
        if (P == null) return;
        ReleaseAll();
        bool unlimited = DebugSettings.UnlimitedPowers;
        DebugSettings.UnlimitedPowers = true;
        var spot = new Vector3(40f, 0.05f, 40f);   // the combat test floor
        await Place(spot, 0f, 10);
        var session = CoopSession.Make(P);
        session.GuestSavePath = "user://test_coop/guest_combat.json";
        AddChild(session);
        session.JoinNow();
        await Frames(5);
        var p2 = session.P2;
        p2.TeleportTo(spot + new Vector3(3f, 0f, 0f), 0f);
        await Frames(3);

        // ---- 1. player 2 fights with the whole combat round: a string, posture on a foe, a weave art, a crouched cast
        var foe = EnemyAI.Spawn(_main, "cultist", p2.GlobalPosition + new Vector3(0f, 0.05f, -1.3f), 0f);
        foe.PostureOverride = true;   // v10 RAM-12: fodder has no bar; this checks the elite meter
        await Frames(4); foe.Freeze_(true);
        foe.Health.MaxHealth = 5000f; foe.Health.Heal(99999f);
        EquipAs(p2, ItemDatabase.StreetCleaver);
        p2.AimAt(foe.GlobalPosition + Vector3.Up);
        await Frames(3);
        var str = await RunStringAs(p2, 3);
        float post = foe.Posture;
        await Frames(40);
        // the weave: power hand mid-string
        p2.Caster.Assign(Polarity.Thermal, Hand.Right, true); await Frames(2);
        int wh0 = p2.Combat.WeaveHits;
        p2.Combat.TryAttack(); await Frame();
        bool queued = p2.Combat.QueueWeave(Polarity.Thermal);
        for (int i = 0; i < 120 && p2.Combat.CurrentWeave != Polarity.Thermal; i++) { p2.Combat.TryAttack(); await Frame(); }
        string art = p2.Combat.LastStepName;
        for (int i = 0; i < 200 && p2.Combat.Phase != CombatPhase.Idle; i++) await Frame();
        await Frames(20);
        int weaveHits = p2.Combat.WeaveHits - wh0; float gap = p2.GlobalPosition.DistanceTo(foe.GlobalPosition);
        bool burning = foe.Host != null && (foe.Host.Has(StatusIds.Burn) || foe.Host.TopThermal() != null);
        // the crouched cast on seat 2's own hand action (p2_HandRight)
        p2.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand); p2.Combat.ApplyWeapon(null);
        var alt0 = p2.Caster.AltCastHeld;
        p2.Caster.AltCastHeld = () => true;
        p2.Energy.DebugRefill(); p2.Caster.CancelCharge();
        p2.Caster.Assign(Polarity.Electrostatic, Hand.Right, true); await Frames(3);
        foe.Host?.ClearAll();
        p2.AimAt(foe.GlobalPosition + Vector3.Up); await Frames(2);
        int f0 = p2.Caster.CastsFired;
        string p2Hand = CoopInput.Act(1, InputActions.HandRight);
        Input.ActionPress(p2Hand);
        for (int n = 0; n < 240 && p2.Caster.ChargeFor(Hand.Right) < 0.2f; n++) { p2.AimAt(foe.GlobalPosition + Vector3.Up); await Frame(); }
        Input.ActionRelease(p2Hand);
        bool chargedSeen = false;
        for (int i = 0; i < 60; i++) { chargedSeen |= foe.Host?.Has(StatusIds.Charged) ?? false; await Frame(); }
        string ab = p2.Caster.LastAbility;
        bool loaded = ab == "elec_load" && p2.Caster.CastsFired > f0 && chargedSeen;
        p2.Caster.AltCastHeld = alt0;
        Check(str.Length == 3 && str.Last() == "Cleave" && post > 0f && queued && art.StartsWith("Flame arc") && burning && loaded && P.Caster.CastsFired >= 0,
            "coop2 player 2 plays the whole combat round on their own seat: a three-step string fills a foe's posture, a weave mid-string becomes Flame arc and sets it alight, and a crouched cast on seat 2's own hand button fires Volt's Load",
            $"string={string.Join(">", str)} posture={post:0} weave={queued}/{art} hits={weaveHits} gap={gap:0.0} burning={burning} crouch={ab} loaded={loaded} charged={chargedSeen}", "coop2");

        // ---- 2. tandem moves: both players' weave arts on one foe inside the window
        TandemArts.Reset();
        double clock = 100.0; TandemArts.Now = () => clock;
        foe.Host?.ClearAll();
        int pairs = TandemArts.Pairs.Count, names = TandemArts.Pairs.Values.Select(r => r.Name).Distinct().Count();
        bool allPairs = WeaveArts.Table.Keys.SelectMany(a => WeaveArts.Table.Keys.Select(b => TandemArts.For(a, b))).All(r => r != null)
                        && TandemArts.Pairs.Values.All(r => !StoryLintHit(r.Name) && !StoryLintHit(r.Does));
        // one player twice: nothing
        var none1 = TandemArts.Note(Polarity.Kinetic, foe, P); clock += 0.2;
        var none2 = TandemArts.Note(Polarity.Resonant, foe, P);
        // frost from player 1, the note from player 2 inside the window: Shatterbell breaks its guard
        clock += 5.0;
        foe.AddPosture(-999f, P);
        var t1 = TandemArts.Note(Polarity.Kinetic, foe, P); clock += 0.5;
        var t2 = TandemArts.Note(Polarity.Resonant, foe, p2);
        bool shatter = t1 == null && t2?.Name == "Shatterbell" && foe.PostureBroken && TandemArts.Fired == 1;
        // the same foe again at once: on cooldown
        clock += 0.3;
        TandemArts.Note(Polarity.Kinetic, foe, P); clock += 0.2;
        bool cooled = TandemArts.Note(Polarity.Resonant, foe, p2) == null && TandemArts.Fired == 1;
        // too slow: past the window
        clock += 10.0;
        TandemArts.Note(Polarity.Aqua, foe, P); clock += CoopTuning.TandemWindow + 0.2;
        bool slow = TandemArts.Note(Polarity.Electrostatic, foe, p2) == null;
        // B1: through the real weave hit: player 1's Volt art then player 2's Aqua art makes a Live tide; a solo player's
        // two arts in a row make nothing; old marks are pruned
        clock += 10.0;
        int fired0 = TandemArts.Fired;
        WeaveArts.Apply(Polarity.Electrostatic, foe, P); clock += 0.3;
        WeaveArts.Apply(Polarity.Aqua, foe, p2);
        bool viaWeave = TandemArts.Last == "Live tide" && TandemArts.Fired == fired0 + 1;
        clock += 10.0;
        WeaveArts.Apply(Polarity.Electrostatic, foe, P); clock += 0.3;
        WeaveArts.Apply(Polarity.Aqua, foe, P);
        bool soloWeave = TandemArts.Fired == fired0 + 1;
        var dummies = Enumerable.Range(0, 70).Select(_ => new Node()).ToList();
        foreach (var d in dummies) AddChild(d);
        foreach (var d in dummies) TandemArts.Note(Polarity.Aqua, d, P);
        clock += 10.0; TandemArts.Note(Polarity.Aqua, foe, P);
        bool pruned = TandemArts.Tracked <= 66;
        foreach (var d in dummies) d.QueueFree();
        TandemArts.Now = () => Time.GetTicksMsec() / 1000.0;
        Check(viaWeave && soloWeave && pruned,
            "coop2 a real weave art notes the tandem: player 1's Volt art then player 2's Aqua art on one foe make Live tide, one player's two arts make nothing, and stale marks are pruned",
            $"weave={viaWeave} solo={soloWeave} pruned={pruned} (tracked {TandemArts.Tracked})", "coop2");
        Check(pairs == 21 && names == 21 && allPairs && none1 == null && none2 == null && shatter && cooled && slow,
            "coop2 tandem moves: every pair of the seven powers has its own (21) and the same power echoes; one player alone never makes one; Hoarfrost from one player and Thrum from the other inside the window is Shatterbell, which breaks the foe's guard; the same foe waits out a cooldown; too slow makes nothing",
            $"pairs={pairs}/{names} all={allPairs} solo={none1 == null && none2 == null} shatter={shatter} cooled={cooled} slow={slow} ({TandemArts.Last})", "coop2");

        // ---- 3. the ground acts on player 2 too, and player 2's damage to property is a crime
        ElementWorld.Reset();
        // player 2's own cast freezes the water they stand in, and the ice is slick under player 2's feet as it is under player 1's
        ElementWorld.Paint(p2.GlobalPosition, new Vector2(6f, 6f), Surface.Water);
        int changed = ElementWorld.ApplyElementAt(p2.GlobalPosition, Polarity.Kinetic, 1.5f, 1.5f, p2);
        bool p2Ice = changed > 0 && ElementWorld.Slippery(p2.GlobalPosition) && ElementWorld.GripAt(p2.GlobalPosition) < 1f;
        ElementWorld.Paint(p2.GlobalPosition + new Vector3(0f, 0f, 8f), new Vector2(4f, 4f), Surface.Grass);
        ElementWorld.ApplyElementAt(p2.GlobalPosition + new Vector3(0f, 0f, 8f), Polarity.Thermal, 1f, 0.6f, p2);
        bool groundLit = ElementWorld.Burning(p2.GlobalPosition + new Vector3(0f, 0f, 8f));
        bool p2Burn = p2Ice && groundLit;
        ElementWorld.Reset();
        var law = Law.Attach(this, P);
        await Frames(1);
        PropertyLaw.ResetArson();
        int c0 = PropertyLaw.Committed;
        var crateBody = new StaticBody3D { Name = "CoopCrate" };
        crateBody.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = Vector3.One } });
        AddChild(crateBody);
        crateBody.GlobalPosition = p2.GlobalPosition + new Vector3(1.5f, 0.5f, 0f);
        var crate = new Breakable { Name = "Breakable", Mat = StructMat.Timber, Owned = true };
        crateBody.AddChild(crate);
        await Frames(1);
        crate.Damage(9999f, p2);
        bool crime = PropertyLaw.Committed == c0 + 1 && PropertyLaw.ByPlayer(p2);
        law.QueueFree(); crateBody.QueueFree();
        Check(p2Burn && crime,
            "coop2 world chemistry treats player 2 like player 1: player 2's casts freeze water and light grass, the ice is slick under player 2's feet, and player 2 breaking owned property is a crime for the shared warrant",
            $"ice={p2Ice} lit={groundLit} crime={crime} ({PropertyLaw.LastCrime})", "coop2");

        // ---- 4. Holm's yard for two: player 2 coming near calls him, both get a practice blade, player 2's string counts
        StoryFlags.ClearPrefix("ob."); StoryFlags.ClearPrefix("scene.ob_"); StoryFlags.ClearPrefix("campaign.awakened");
        p2.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand); p2.Combat.ApplyWeapon(null);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand); P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand); P.Combat.ApplyWeapon(null);
        var c = Campaign.DebugIdle(GetTree().CurrentScene, P);
        StoryFlags.Set("act1.temple.called");   // Stone Day morning: the yard talk's need (set by earlier tests in a full run, not when coop2 runs alone)
        await Frames(3);
        var holmAt = new Vector3(100f, 0.05f, -70f);
        c.DebugYardAt(holmAt);
        await Frames(5);
        p2.TeleportTo(holmAt + new Vector3(-3f, 0.05f, 0f), 0f);
        P.TeleportTo(holmAt + new Vector3(-3f, 0.05f, 3f), 0f);
        for (int i = 0; i < 120 && !c.Ui.CardOpen; i++) await Frame();
        bool called = c.YardRunning;
        for (int i = 0; i < 30; i++) { if (c.Ui.CardOpen) c.Ui.Choice = 0; await Frames(2); }
        bool blades = P.Combat.Weapon != null && p2.Combat.Weapon != null && p2.HitOverride != null && P.HitOverride != null;
        var k = c.YardKnight;
        if (k != null) { p2.TeleportTo(k.GlobalPosition + new Vector3(0f, 0f, 1.3f), 0f); await Frames(2); p2.AimAt(k.GlobalPosition + Vector3.Up); }
        await RunStringAs(p2, 3);
        await Frames(5);
        for (int i = 0; i < 30; i++) { if (c.Ui.CardOpen) c.Ui.Choice = 0; await Frames(2); }
        bool p2String = c.YardLesson == "parry" && c.YardLessons == 1;
        bool twoTalk = StoryFlags.Has(CoopText.TwoFlag) && StoryFlags.Has("scene.ob_yard2_intro") && StoryFlags.Has("scene.ob_yard2_string") && !StoryFlags.Has("scene.ob_yard_intro");
        c.Shutdown();
        await Frames(3);
        p2.HitOverride = null; P.HitOverride = null;   // the yard was cut short (it restores both seats when it finishes)
        Check(called && blades && p2String && twoTalk,
            "coop2 Holm's yard takes two: player 2 coming near calls him, each player gets a practice blade and soft hits, and player 2's string completes the string lesson; with two in (flag coop.two) Holm speaks the two-player talk files",
            $"called={called} blades={blades} p2String={p2String} lesson={c.YardLesson} lessons={c.YardLessons} twoTalk={twoTalk}", "coop2");

        // ---- 5. labyrinth puzzles take either player: player 2 walking up to Volt's source wakes it, player 2's caster is hooked
        // to the pieces, and player 2 can carry Hoarfrost's lantern (their own off hand is taken, player 1's is not)
        StoryFlags.Clear("power.volt"); StoryFlags.ClearPrefix("hoar_");
        var origin = new Vector3(600f, 0f, 600f);
        var v = Remiris.Levels.Blockout.Build(this, "volt", origin, null, spawnFoes: false);
        v.Player = P;
        await Frames(3);
        var vk = (Remiris.Levels.VoltKit)v.Kit;
        var pylonRoom = v.Data.AllRooms.First(x => x.Objects.Any(o => o.Id == "v1_pylon"));
        var pylon = v.World(pylonRoom, pylonRoom.Objects.First(o => o.Id == "v1_pylon").Pos);
        P.TeleportTo(pylon + new Vector3(12f, 0.2f, 0f), 0f);   // a teleport of player 1 brings player 2 along, so player 2 goes second
        await Frames(3);
        p2.TeleportTo(pylon + Vector3.Back + Vector3.Up * 0.2f, 0f);
        await Frames(4);
        bool p2Source = StoryFlags.Has("power.volt") && vk.SeatCastersHooked == 1;
        string srcDbg = $"p2={p2.GlobalPosition} pylon={pylon} two={Remiris.Coop.CoopWorld.TwoIn(GetTree())}";
        v.QueueFree(); await Frames(2);
        var hoar = Remiris.Levels.Blockout.Build(this, "hoarfrost", origin, null, spawnFoes: false);
        hoar.Player = P;
        await Frames(3);
        var hk = (Remiris.Levels.HoarfrostKit)hoar.Kit;
        p2.TeleportTo(hk.Lantern.GlobalPosition + Vector3.Back * 0.8f, 0f);
        await Frames(1);
        bool p1Free0 = P.Caster.HandCanCast(P.Caster.SecondaryHand), p2Free0 = p2.Caster.HandCanCast(p2.Caster.SecondaryHand);
        hk.LanternCarrier = p2;
        bool took = hk.ToggleLantern() && hk.Carrying;
        bool p2Busy = !p2.Caster.HandCanCast(hk.LanternHand) && P.Caster.HandCanCast(P.Caster.SecondaryHand) == p1Free0;
        p2.TeleportTo(p2.GlobalPosition + Vector3.Right * 3f, 0f); await Frames(2);
        bool follows = hk.Lantern.GlobalPosition.DistanceTo(p2.GlobalPosition) < 2f;
        hk.ToggleLantern();
        bool p2Free = p2.Caster.HandCanCast(p2.Caster.SecondaryHand) == p2Free0 && !hk.Carrying && hk.LanternCarrier == null;
        hoar.QueueFree(); await Frames(2);
        StoryFlags.Clear("power.volt"); StoryFlags.ClearPrefix("hoar_");
        Check(p2Source && took && p2Busy && follows && p2Free,
            "coop2 labyrinth puzzles take either player: player 2 at Volt's pylon wakes the source and player 2's casts are hooked to the pieces; player 2 carries Hoarfrost's lantern in their own off hand (player 1's hands are untouched), it follows them, and setting it down frees the hand",
            $"source={p2Source} {srcDbg} (hooked {vk.SeatCastersHooked}) took={took} busy={p2Busy} follows={follows} free={p2Free}", "coop2");

        StoryFlags.ClearPrefix("ob."); StoryFlags.ClearPrefix("scene.ob_");
        foe.QueueFree();
        bool flagOn = StoryFlags.Has(CoopText.TwoFlag);
        var saveFlags = StoryFlags.All.Where(f => f != CoopText.TwoFlag).ToList();   // what SaveSystem writes
        session.RequestLeave(); await Frames(3);
        bool flagOff = !StoryFlags.Has(CoopText.TwoFlag) && !session.Joined;
        bool renamed = TandemArts.For(Polarity.Thermal, Polarity.Kinetic).Name == "Steam crack" && TandemArts.For(Polarity.Aqua, Polarity.Gravitational).Name == "Drowning knot"
                       && TandemArts.For(Polarity.Gravitational, Polarity.Luminous).Name == "Blinding hook";
        bool fx = TandemArts.Fx(Polarity.Aqua, Polarity.Electrostatic) == "KT_fx_tandem_vo_aq" && TandemArts.Fx(Polarity.Thermal, Polarity.Thermal) == "KT_fx_tandem_py_py" && TandemArts.LastFx == "KT_fx_tandem_vo_aq";
        bool words = !CoopText.PartnerDown("Player 2").Contains("F1") && CoopText.PartnerDown("Player 2").Contains("hold Use") && CoopText.Waiting("in combat") == "Co-op waiting: a fight is on.";
        Check(flagOn && flagOff && !saveFlags.Contains(CoopText.TwoFlag) && renamed && words && fx,
            "coop2 co-op text: the flag coop.two is on while player 2 is in, off when they leave and never saved; the three tandem renames (Steam crack, Drowning knot, Blinding hook); status posts use the story wording with no key names; each tandem names the art thread's effect id (KT_fx_tandem_vo_aq for Live tide)",
            $"on={flagOn} off={flagOff} renamed={renamed} words={words} fx={fx} ({TandemArts.LastFx})", "coop2");
        session.QueueFree();
        DebugSettings.UnlimitedPowers = unlimited;
        ReleaseAll();
        await Frames(5);
    }
}
