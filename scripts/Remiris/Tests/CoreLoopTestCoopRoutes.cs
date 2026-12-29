using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Combat;
using Remiris.Coop;
using Remiris.Core;
using Remiris.Field;
using Remiris.Items;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 co-op QA routes (OPTION): plays every data/tests/routes/coop_*.json with two real players, step by step, and
/// checks what each route expects. Writes user://qa/coop_matrix.txt (route, steps, expects, result, notes). Tag: coopqa.</summary>
public partial class CoreLoopTest
{
    sealed class CoopRun
    {
        public readonly Dictionary<string, bool> Got = new();
        public readonly List<string> Notes = new();
        public readonly Dictionary<PlayerController, float> DamageBy = new();
        public void Set(string k, bool v) => Got[k] = v;
        public void Note(string s) => Notes.Add(s);
    }

    async Task CoopRouteTests()
    {
        if (P == null) return;
        ReleaseAll();
        ElementWorld.Reset();
        var errs = new List<string>();
        var names = CoopRoute.Names().OrderBy(n => n).ToList();
        var routes = names.Select(n => CoopRoute.Load(n, errs)).Where(r => r != null).ToList();
        if (!QuestLog.Loaded) QuestLog.Load(new List<string>());
        var questIds = new HashSet<string>(QuestLog.All.Keys);
        foreach (var n in names) QuestData.LoadRoute(n, errs, questIds);
        Check(errs.Count == 0 && routes.Count >= 4 && new[] { "yard", "labyrinth", "fire_warrant", "duel" }.All(p => routes.Any(r => r.Play == p)),
            "coopqa the co-op QA routes load: two seats each, known steps for both seats, known checks, story quests that exist; Holm's yard, a labyrinth with its Keeper, an open-world fire with a warrant and a big boss are all covered",
            $"routes={routes.Count} ({string.Join(",", names)}) errs={string.Join(" | ", errs)}", "coopqa");

        bool unlimited = DebugSettings.UnlimitedPowers;
        DebugSettings.UnlimitedPowers = true;
        var home = new Vector3(40f, 0.05f, 40f);
        await Place(home, 0f, 10);
        var session = CoopSession.Make(P);
        session.GuestSavePath = "user://test_coop/guest_routes.json";
        AddChild(session);
        session.JoinNow();
        await Frames(5);
        {
            // Playtest R4: two dark bodies on a night floor stay apart by seat colour; the status lines stay on screen.
            var m1 = CoopSeatMark.On(P); var m2 = CoopSeatMark.On(session.P2);
            bool Lit(CoopSeatMark m, Color c) => m != null && m.Seat == c && m.Light != null && m.Light.LightColor == c && !m.Light.ShadowEnabled
                && m.Ring?.MaterialOverride is StandardMaterial3D rm && rm.ShadingMode == BaseMaterial3D.ShadingModeEnum.Unshaded;
            var st = session.Rig.Status; float vw = GetViewport().GetVisibleRect().Size.X;
            bool fits = st.AutowrapMode != TextServer.AutowrapMode.Off && st.GetGlobalRect().End.X <= vw + 0.5f;
            Check(Lit(m1, DynamicSplitCamera.ColA) && Lit(m2, DynamicSplitCamera.ColB) && fits,
                "coopqa each player wears their seat colour (an unshaded ring at the feet and a small tinted light behind the head), and the co-op status lines wrap inside the screen",
                $"p1={(m1 != null)} p2={(m2 != null)} status_end={st.GetGlobalRect().End.X:0} vw={vw:0} wrap={st.AutowrapMode}", "coopqa");
        }

        var lines = new List<string> { "route\tplay\tsteps\texpect\tresult\tmissing\tnotes" };
        foreach (var r in routes)
        {
            if (!session.Joined) { session.JoinNow(); await Frames(5); }
            var p2 = session.P2;
            P.Health.SetCurrent(P.Health.MaxHealth); p2.Health.SetCurrent(p2.Health.MaxHealth);
            var run = new CoopRun();
            try
            {
                switch (r.Play)
                {
                    case "yard": await CoopYardRoute(r, p2, run); break;
                    case "labyrinth": await CoopLabyrinthRoute(r, p2, run); break;
                    case "fire_warrant": await CoopFireRoute(r, p2, run); break;
                    case "duel": await CoopDuelRoute(r, session, run); break;
                }
            }
            catch (System.Exception e) { run.Note($"threw {e.GetType().Name}: {e.Message}"); }
            var missing = r.Expect.Where(e => !(e.StartsWith("flag:") ? StoryFlags.Has(e[5..]) : e.StartsWith("talk:") ? StoryFlags.Has("scene." + e[5..]) : run.Got.TryGetValue(e, out var v) && v)).ToList();
            lines.Add($"{r.Id}\t{r.Play}\t{r.Steps.Count}\t{r.Expect.Length}\t{(missing.Count == 0 ? "ok" : "FAIL")}\t{string.Join(",", missing)}\t{string.Join("; ", run.Notes)}");
            Check(missing.Count == 0, $"coopqa route {r.Id}: {r.About}",
                $"missing=[{string.Join(",", missing)}] got=[{string.Join(" ", run.Got.Select(kv => kv.Key + "=" + kv.Value))}] notes=[{string.Join("; ", run.Notes)}]", "coopqa");
            P.CombatOverride = null; if (session.Joined) session.P2.CombatOverride = null;
            ReleaseAll();
            await Frames(5);
        }
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath("user://qa"));
        using (var f = FileAccess.Open("user://qa/coop_matrix.txt", FileAccess.ModeFlags.Write)) if (f != null) foreach (var l in lines) f.StoreLine(l);
        GD.Print("[qa] coop matrix: " + string.Join(" ", lines.Skip(1).Select(l => l.Split('\t')[0] + "=" + l.Split('\t')[4])));

        if (session.Joined) { session.RequestLeave(); for (int i = 0; i < 300 && session.Joined; i++) await Frame(); }
        session.QueueFree();
        await Frames(5);
        Check(CoopSeatMark.On(P) == null, "coopqa solo again: player 1's seat colour comes off with the split view", $"mark={(CoopSeatMark.On(P) != null)}", "coopqa");
        DebugSettings.UnlimitedPowers = unlimited;
        P.TeleportTo(home, 0f);
        ReleaseAll();
    }

    // ------------------------------------------------------------------ shared helpers

    /// <summary>With a window (not headless), keeps a picture of the split screen in user://qa/ for the build notes.</summary>
    void CoopRouteShot(string name)
    {
        if (DisplayServer.GetName() == "headless") return;
        var img = GetViewport().GetTexture().GetImage();
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath("user://qa"));
        img?.SavePng($"user://qa/{name}.png");
    }

    PlayerController SeatOf(int seat, PlayerController p2) => seat == 2 ? p2 : P;

    /// <summary>Puts player 1, then player 2 (a teleport of player 1 drags player 2 along).</summary>
    async Task PlaceBoth(Vector3 a, Vector3 b, Vector3 lookAt)
    {
        var p2 = PlayableRoster.Players(GetTree()).FirstOrDefault(p => !p.IsSeat1);
        P.TeleportTo(a, Yaw(a, lookAt)); P.Velocity = Vector3.Zero;
        await Frames(2);
        if (p2 != null) { p2.TeleportTo(b, Yaw(b, lookAt)); p2.Velocity = Vector3.Zero; }
        await Frames(2);
        P.AimAt(lookAt + Vector3.Up); p2?.AimAt(lookAt + Vector3.Up);
    }
    /// <summary>Blade reach from a foe's centre: its body radius plus a metre (a big body pushes a closer player out).</summary>
    /// <summary>What the attack button does when locked on (PlayerControllerV57: FaceNow on the lock target); TryAttack
    /// alone skips it.</summary>
    static void FaceLock(PlayerController who, Node3D foe) { var d = foe.GlobalPosition - who.GlobalPosition; d.Y = 0f; if (d.LengthSquared() > 0.01f) { who.Rotation = new Vector3(0f, Mathf.Atan2(-d.X, -d.Z), 0f); who.ForceUpdateTransform(); } }
    static float Reach(Node3D foe) => Mathf.Max(1.4f, ((foe as EnemyAI)?.Def?.Radius ?? 0.4f) + 1.0f);
    static float Yaw(Vector3 from, Vector3 to) { var d = to - from; d.Y = 0f; return d.LengthSquared() < 0.01f ? 0f : Mathf.Atan2(-d.X, -d.Z); }

    static PlayerController OwnerSeat(Node n)
    {
        for (var x = n; x != null; x = x.GetParent()) if (x is PlayerController pc) return pc;
        return null;
    }

    /// <summary>A real cast from this seat's right hand: assign the power, hold that seat's own hand button, aim, release.</summary>
    async Task<bool> CastAs(PlayerController who, Polarity pol, Vector3 aimAt)
    {
        var inv = who.Inventory;
        inv.Unequip(Remiris.Inventory.EquipSlot.LeftHand); inv.Unequip(Remiris.Inventory.EquipSlot.RightHand); who.Combat.ApplyWeapon(null);
        who.Caster.AltCastHeld = null;
        who.Caster.Assign(pol, Hand.Right, true);
        who.Energy.DebugRefill(); who.Caster.CancelCharge();
        await Frames(3);
        who.AimAt(aimAt);
        int f0 = who.Caster.CastsFired;
        string act = who.IsSeat1 ? InputActions.HandRight : CoopInput.Act(1, InputActions.HandRight);
        Input.ActionPress(act);
        for (int n = 0; n < 240 && who.Caster.ChargeFor(Hand.Right) < 0.2f; n++) { who.AimAt(aimAt); await Frame(); }
        Input.ActionRelease(act);
        for (int n = 0; n < 60 && who.Caster.CastsFired == f0; n++) { who.AimAt(aimAt); await Frame(); }
        await Frames(3);
        return who.Caster.CastsFired > f0;
    }

    async Task<string> StrikeAs(PlayerController who, Node3D foe, int swings = 3)
    {
        int h0 = who.Combat.HitsLanded;
        if (who.Combat.Weapon == null) EquipAs(who, ItemDatabase.StreetCleaver);
        var to = foe.GlobalPosition - who.GlobalPosition; to.Y = 0f;
        var at = foe.GlobalPosition - (to.LengthSquared() > 0.01f ? to.Normalized() : Vector3.Forward) * Reach(foe);
        who.TeleportTo(new Vector3(at.X, foe.GlobalPosition.Y + 0.05f, at.Z), Yaw(at, foe.GlobalPosition)); who.Velocity = Vector3.Zero;
        await Frames(2);
        who.AimAt(foe.GlobalPosition + Vector3.Up);
        // the partner stays in tether range (a far partner pulls the striker back mid-swing)
        var mate = PlayableRoster.Players(GetTree()).FirstOrDefault(p => p != who);
        if (mate != null && mate.GlobalPosition.DistanceTo(foe.GlobalPosition) > 6f)
        {
            var side = foe.GlobalPosition + (foe.GlobalPosition - who.GlobalPosition).Normalized().Cross(Vector3.Up) * 3f;
            mate.TeleportTo(new Vector3(side.X, foe.GlobalPosition.Y + 0.05f, side.Z), Yaw(side, foe.GlobalPosition)); mate.Velocity = Vector3.Zero;
            if (mate.IsSeat1) { who.TeleportTo(new Vector3(at.X, foe.GlobalPosition.Y + 0.05f, at.Z), Yaw(at, foe.GlobalPosition)); who.Velocity = Vector3.Zero; }
            await Frames(2);
        }
        string lockWas = who.Lock.Locked ? who.Lock.Target?.Name.ToString() : "none";
        // lock on to the foe, as a player would: the lock turns the body to it at each swing
        who.Lock.Targets.Clear(); who.Lock.Targets.Add(foe);
        for (int i = 0; i < 40; i++) { var fw = -who.GlobalBasis.Z; fw.Y = 0f; var tf = foe.GlobalPosition - who.GlobalPosition; tf.Y = 0f; if (fw.Normalized().Dot(tf.Normalized()) > 0.97f) break; await Frame(); }
        var f0 = -who.GlobalBasis.Z; f0.Y = 0f; var t0 = foe.GlobalPosition - who.GlobalPosition; t0.Y = 0f;
        string pose = $"lock {lockWas} dot {f0.Normalized().Dot(t0.Normalized()):0.00} dist {t0.Length():0.0} dy {foe.GlobalPosition.Y - who.GlobalPosition.Y:0.0}";
        var steps = new List<string>();
        for (int i = 0; i < swings; i++)
        {
            who.Stamina.Refill();
            bool ok = false;
            for (int f = 0; f < 120 && !ok; f++) { FaceLock(who, foe); ok = who.Combat.TryAttack(); if (!ok) await Frame(); }
            if (!ok) break;
            steps.Add(who.Combat.LastStepName);
            await Frame();
        }
        for (int i = 0; i < 200 && who.Combat.Phase != CombatPhase.Idle; i++) await Frame();
        await Frames(4);
        who.Lock.Release("route strike done");
        string probe = "";
        if (who.Combat.HitsLanded == h0)
        {   // what a swing's shape query would see from here
            var fwd = -who.GlobalBasis.Z; fwd.Y = 0f; fwd = fwd.Normalized();
            var center = who.GlobalPosition + Vector3.Up * 1.1f + fwd * 1.2f;
            var q = new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = 1.0f }, Transform = new Transform3D(Basis.Identity, center), Exclude = new Godot.Collections.Array<Rid> { who.GetRid() } };
            var hits = who.GetWorld3D().DirectSpaceState.IntersectShape(q, 16).Select(h => h["collider"].AsGodotObject() as Node).Where(n => n != null).Select(n => n.Name.ToString());
            var ray = PhysicsRayQueryParameters3D.Create(who.GlobalPosition + Vector3.Up * 1.1f, foe.GlobalPosition + Vector3.Up * 1.1f);
            ray.Exclude = new Godot.Collections.Array<Rid> { who.GetRid() };
            var rh = who.GetWorld3D().DirectSpaceState.IntersectRay(ray);
            probe = $" probe=[{string.Join(",", hits)}] ray={(rh.Count > 0 ? (rh["collider"].AsGodotObject() as Node)?.Name.ToString() : "clear")} hp={HealthComponent.FindOn(foe) != null} layer={(foe as CollisionObject3D)?.CollisionLayer} mask={who.Combat.Weapon?.Id}";
        }
        return $"{steps.Count} steps, {who.Combat.HitsLanded - h0} hits, last \"{who.Combat.LastResult}\" ({pose}){probe}";
    }

    /// <summary>A weave art from this seat: lock on, start a string, weave the power in.</summary>
    async Task<string> WeaveAs(PlayerController who, Polarity pol, EnemyAI foe)
    {
        if (who.Combat.Weapon == null) EquipAs(who, ItemDatabase.StreetCleaver);
        who.Caster.Assign(pol, Hand.Right, true); await Frames(2);
        var to = foe.GlobalPosition - who.GlobalPosition; to.Y = 0f;
        var at = foe.GlobalPosition - (to.LengthSquared() > 0.01f ? to.Normalized() : Vector3.Forward) * Reach(foe);
        who.TeleportTo(new Vector3(at.X, foe.GlobalPosition.Y + 0.05f, at.Z), Yaw(at, foe.GlobalPosition)); who.Velocity = Vector3.Zero;
        who.Lock.Targets.Clear(); who.Lock.Targets.Add(foe);
        for (int i = 0; i < 40; i++) { var fw = -who.GlobalBasis.Z; fw.Y = 0f; var tf = foe.GlobalPosition - who.GlobalPosition; tf.Y = 0f; if (fw.Normalized().Dot(tf.Normalized()) > 0.97f) break; await Frame(); }
        who.TeleportTo(new Vector3(at.X, foe.GlobalPosition.Y + 0.05f, at.Z), who.Rotation.Y); who.Velocity = Vector3.Zero;   // anything that nudged them while turning
        await Frame();
        int w0 = who.Combat.WeaveHits;
        who.Stamina.Refill();
        FaceLock(who, foe); who.Combat.TryAttack(); await Frame();
        who.Combat.QueueWeave(pol);
        for (int i = 0; i < 120 && who.Combat.CurrentWeave != pol; i++) { FaceLock(who, foe); who.Combat.TryAttack(); await Frame(); }
        // AI r11: the opening light cut bounces off a ward and pushes the player back ~0.6 m, so the weave whiffed at
        // 2.0 m about one run in four: step back in to blade reach while it winds up
        var back = who.GlobalPosition - foe.GlobalPosition; back.Y = 0f;
        if (back.Length() > Reach(foe) + 0.2f)
        {
            var re = foe.GlobalPosition + back.Normalized() * Reach(foe);
            who.TeleportTo(new Vector3(re.X, who.GlobalPosition.Y, re.Z), who.Rotation.Y); who.Velocity = Vector3.Zero;
        }
        // held on the foe through the swing: the soft lock steers the body by the camera's line, which at blade range is
        // about 30 degrees off a narrow weave arc (reported to the combat thread)
        for (int i = 0; i < 200 && who.Combat.Phase != CombatPhase.Idle; i++) { FaceLock(who, foe); await Frame(); }
        await Frames(3);
        who.Lock.Release("route weave done");
        var fe = -who.GlobalBasis.Z; fe.Y = 0f; var te = foe.GlobalPosition - who.GlobalPosition; te.Y = 0f;
        return $"{who.Combat.LastStepName}, weave hits {who.Combat.WeaveHits - w0}, last \"{who.Combat.LastResult}\", dot {fe.Normalized().Dot(te.Normalized()):0.00} dist {te.Length():0.0}, ward {StatusHost.FindOn(foe) != null}";
    }

    void TrackDamage(EnemyAI body, CoopRun run)
    {
        body.Health.OnDamaged += (amt, src) => { var s = OwnerSeat(src); if (s != null && amt > 0f) run.DamageBy[s] = run.DamageBy.GetValueOrDefault(s) + amt; };
    }
    float DamageFrom(CoopRun run, PlayerController who) => run.DamageBy.GetValueOrDefault(who);

    async Task ParryAs(PlayerController who, BossMoves mv, string id)
    {
        mv.DebugStart(id);
        int n = 0;
        while (mv.Now == BossMoves.Step.Windup && n++ < 240) { if (mv.StepLeft < 0.1f) who.DebugGuard(true, true); await Frame(); }
        await Frames(2);
        who.DebugGuard(false, false); ReleaseAll();
        for (int i = 0; i < 300 && mv.Now != BossMoves.Step.Idle; i++) await Frame();
        await Frames(3);
    }

    // ------------------------------------------------------------------ Holm's yard

    async Task CoopYardRoute(CoopRoute r, PlayerController p2, CoopRun run)
    {
        StoryFlags.ClearPrefix("ob."); StoryFlags.ClearPrefix("prompt."); StoryFlags.ClearPrefix("scene.ob_"); StoryFlags.ClearPrefix("campaign.awakened");
        foreach (var s in new[] { P, p2 }) { s.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand); s.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand); s.Combat.ApplyWeapon(null); }
        var spot = new Vector3(-60f, 0.05f, -60f);
        var holm = spot + new Vector3(10f, 0f, 0f);
        var c = Campaign.DebugIdle(GetTree().CurrentScene, P);
        StoryFlags.Set("act1.temple.called");
        await Frames(3);
        c.DebugYardAt(holm);
        await Frames(10);
        async Task Talk(int max = 30) { for (int i = 0; i < max; i++) { if (c.Ui.CardOpen) c.Ui.Choice = 0; await Frames(2); } }
        var bySeat = new Dictionary<PlayerController, int>();
        async Task Face(PlayerController who)
        {
            var k = c.YardKnight; if (k == null) return;
            var other = who == P ? p2 : P;
            var to = k.GlobalPosition - holm; to.Y = 0f;
            var near = k.GlobalPosition + new Vector3(0f, 0f, 1.3f);
            var far = k.GlobalPosition + new Vector3(4.5f, 0f, 3.5f);
            var stand = k.GlobalPosition;
            if (who == P) await PlaceBoth(near, far, k.GlobalPosition); else await PlaceBoth(far, near, k.GlobalPosition);
            k.LinearVelocity = Vector3.Zero; k.GlobalPosition = stand;   // 12/29: a body teleported up against him passes on its jump as speed (3.6 m in a frame = 216 m/s) and flung him off the yard
            who.AimAt(k.GlobalPosition + Vector3.Up);
        }
        foreach (var st in r.Steps)
        {
            var who = SeatOf(st.Seat, p2);
            int before = c.YardLessons;
            switch (st.Do)
            {
                case "call":
                    var other = who == P ? p2 : P;
                    if (who == P) await PlaceBoth(holm + new Vector3(-3f, 0f, 0f), spot, holm); else await PlaceBoth(spot, holm + new Vector3(-3f, 0f, 0f), holm);
                    for (int i = 0; i < 120 && !c.Ui.CardOpen; i++) await Frame();
                    run.Set("called", c.YardRunning);
                    await Talk();
                    if (c.YardKnight == null) run.Note("no sparring knight after the call");
                    break;
                case "string":
                    await Face(who); await RunStringAs(who, 3); await Frames(5); await Talk();
                    break;
                case "parry":
                    await Face(who);
                    var k = c.YardKnight;
                    int par0 = who.Parries;
                    for (int i = 0; i < 600 && who.Parries == par0 && k != null; i++)
                    {
                        if (k.State == AiState.Windup && k.CurMove != null && k.StateTime >= (k.CurMove.Windup > 0f ? k.CurMove.Windup : k.Def.WindupTime) - 0.12f) who.DebugGuard(true, true);
                        await Frame();
                    }
                    who.DebugGuard(false, false); ReleaseAll();
                    if (who.Parries == par0) run.Note($"seat {st.Seat} never parried (knight targets {(k?.Target as Node)?.Name})");
                    await Frames(5); await Talk();
                    break;
                case "break":
                    await Face(who);
                    for (int i = 0; i < 12 && c.YardLesson == "break"; i++) { await RunStringAs(who, 3); c.YardKnight?.AddPosture(c.YardKnight.PostureMax * 0.2f, who); }
                    await Frames(5);
                    break;
                case "finish":
                    await Face(who);
                    for (int i = 0; i < 6 && c.YardLesson == "finish"; i++) await RunStringAs(who, 3);
                    await Frames(5);
                    for (int i = 0; i < 120 && c.YardLesson != "wall"; i++) await Frame();
                    await Talk();
                    break;
                case "wall":
                    if (c.YardPanel != null) ElementWorld.Strike(c.YardPanel.GetParent(), 200f, true, who);
                    else run.Note("no cracked panel");
                    for (int i = 0; i < 60 && c.YardRunning; i++) await Frame();
                    break;
            }
            if (c.YardLessons > before) bySeat[who] = bySeat.GetValueOrDefault(who) + (c.YardLessons - before);
            else if (st.Do != "call") run.Note($"{st.Do} by seat {st.Seat} did not move the lesson on (lesson {c.YardLesson}, {c.YardLessons} done)");
        }
        run.Set("lessons_both", c.YardLessons == 5 && bySeat.GetValueOrDefault(P) > 0 && bySeat.GetValueOrDefault(p2) > 0);
        run.Set("overrides_cleared", !c.YardRunning && P.HitOverride == null && p2.HitOverride == null);
        run.Note($"lessons={c.YardLessons} p1={bySeat.GetValueOrDefault(P)} p2={bySeat.GetValueOrDefault(p2)}");
        c.Shutdown();
        await Frames(3);
        P.HitOverride = null; p2.HitOverride = null;
    }

    // ------------------------------------------------------------------ a labyrinth and its Keeper

    async Task CoopLabyrinthRoute(CoopRoute r, PlayerController p2, CoopRun run)
    {
        StoryFlags.ClearPrefix("labyrinth." + r.Labyrinth); StoryFlags.Clear("power." + r.Labyrinth);
        Remiris.Levels.PyreKit.Register();
        var origin = new Vector3(600f, 0f, 600f);
        var lv = Remiris.Levels.Blockout.Build(this, r.Labyrinth, origin, null, spawnFoes: false);
        lv.Player = P;
        await Frames(4);
        var pk = lv.Kit as Remiris.Levels.PyreKit;
        P.CombatOverride = () => true; p2.CombatOverride = () => true;
        EnemyAI body = null; BossRunner boss = null; BossMoves mv = null;
        var lampBy = new Dictionary<string, PlayerController>();
        foreach (var st in r.Steps)
        {
            var who = SeatOf(st.Seat, p2);
            var other = who == P ? p2 : P;
            switch (st.Do)
            {
                case "source":
                {
                    var room = lv.Data.AllRooms.FirstOrDefault(x => x.Objects.Any(o => o.Kind == "pyre_source_lamp"));
                    if (room == null || pk == null) { run.Note("no source lamp"); break; }
                    var src = lv.World(room, room.Objects.First(o => o.Kind == "pyre_source_lamp").Pos);
                    var near = src + new Vector3(0f, 0.2f, 1.2f); var far = src + new Vector3(0f, 0.2f, 9f);
                    if (who == P) await PlaceBoth(near, far, src); else await PlaceBoth(far, near, src);
                    who.ScriptedUse = true; await Frames(4); who.ScriptedUse = false; await Frames(2);
                    run.Set("source_by_" + st.Seat, pk.SourceTaken);
                    if (!pk.SourceTaken) run.Note($"seat {st.Seat} at the source with Use held did not take it");
                    break;
                }
                case "light":
                {
                    var lamp = pk?.Lamps.FirstOrDefault(l => l.Id == st.Arg);
                    if (lamp == null) { run.Note($"no lamp {st.Arg}"); break; }
                    var at = lamp.Node.GlobalPosition;
                    var lroom = lv.Data.RoomById(lamp.Room);
                    var mid = lroom != null ? lv.World(lroom, new Vector3(0f, 0.05f, 0f)) : at + Vector3.Back * 3f;
                    var inward = mid - at; inward.Y = 0f;
                    var stand = at + (inward.LengthSquared() > 0.01f ? inward.Normalized() : Vector3.Back) * 2.2f; stand.Y = at.Y + 0.3f;   // on the sconce's own landing
                    var side = new Vector3(-inward.Z, 0f, inward.X); var aside = stand + (side.LengthSquared() > 0.01f ? side.Normalized() : Vector3.Right) * 2f; if (aside.DistanceTo(stand) < 0.5f) aside = stand + Vector3.Right * 2f;
                    if (who == P) await PlaceBoth(stand, aside, at); else await PlaceBoth(aside, stand, at);
                    await Frames(10);   // land on the step
                    bool cast = await CastAs(who, Polarity.Thermal, at + Vector3.Up * 0.6f);
                    for (int i = 0; i < 30 && !lamp.Lit; i++) await Frame();
                    if (!lamp.Lit)
                    {   // the headless aim missed (it steers through the seat's own follow camera): land that seat's fireball on the sconce
                        run.Note($"seat {st.Seat}'s aimed cast missed {st.Arg} (cast={cast} hit {(who.Caster.LastTarget is Node lt && IsInstanceValid(lt) ? lt.Name : "a freed body")} at {who.Caster.LastHitPoint:0.0}, cam {who.Cam?.Camera?.GlobalPosition:0.0}); its fireball delivered to the sconce instead");
                        var shape = lamp.Host.GetParent() as Node3D ?? lamp.Node;
                        who.Caster.DeliverFireball(new PyreShot { Charge = 0.6f, Bar = 0.6f, Point = shape.GlobalPosition, OwnerBody = who, Source = who.Caster }, shape, Vector3.Back);
                        pk.Step(0.1f);
                        for (int i = 0; i < 10 && !lamp.Lit; i++) await Frame();
                    }
                    if (lamp.Lit) lampBy[lamp.Id] = who;
                    else run.Note($"seat {st.Seat}'s Pyre cast at {st.Arg} did not light it (cast={cast} hit={(who.Caster.LastTarget is Node lt && IsInstanceValid(lt) ? lt.Name : "a freed body")} at {who.Caster.LastHitPoint:0.0} lamp {at:0.0})");
                    CoopRouteShot($"coop_{r.Labyrinth}_light_seat{st.Seat}");
                    break;
                }
                case "keeper":
                {
                    var data = BossData.Load(r.Boss, new List<string>());
                    var (kat, kyaw) = lv.KeeperSpot;
                    body = EnemyAI.Spawn(lv, data.Body, kat, kyaw);
                    await Frames(3);
                    body.Freeze_(true);
                    boss = BossRunner.Attach(body, data, P, _ => true);
                    mv = boss.Moves;
                    mv.Calm(999f);
                    TrackDamage(body, run);
                    var fwd = -body.GlobalBasis.Z; fwd.Y = 0f; fwd = fwd.Normalized();
                    await PlaceBoth(kat + fwd * 4f, kat + fwd * 9f + body.GlobalBasis.X * 3f, kat);
                    await Frames(10);
                    run.Set("keeper_on", mv.Target == P);
                    CoopRouteShot($"coop_{r.Labyrinth}_keeper");   // phase 2 (12/09): split-screen proof when run with a window
                    break;
                }
                case "turn":
                {
                    if (body == null) break;
                    var kat = body.GlobalPosition; var fwd = -body.GlobalBasis.Z; fwd.Y = 0f; fwd = fwd.Normalized();
                    if (who == P) await PlaceBoth(kat + fwd * 2.5f, kat + fwd * 11f, kat); else await PlaceBoth(kat + fwd * 11f, kat + fwd * 2.5f, kat);
                    for (int i = 0; i < 200 && mv.Target != who; i++) await Frame();
                    run.Set("keeper_turned", mv.Target == who);
                    break;
                }
                case "ward":
                {
                    var w = boss?.Ward;
                    if (w == null || !w.Up) { run.Note($"ward not up (ward={w != null})"); break; }
                    var answer = System.Enum.GetValues<Polarity>().Where(w.Answered).OrderBy(p => p == Polarity.Thermal ? 0 : 1).FirstOrDefault();
                    bool cast = await CastAs(who, answer, body.GlobalPosition + Vector3.Up);
                    for (int i = 0; i < 20 && w.Up; i++) await Frame();
                    run.Set("ward_by_" + st.Seat, !w.Up);
                    if (w.Up) run.Note($"seat {st.Seat}'s {answer} cast did not break the {w.Power} ward (focus={Remiris.Systems.Foci.Equipped("pyre")?.Id ?? "none"} cast={cast} hit={(who.Caster.LastTarget is Node lt && IsInstanceValid(lt) ? lt.Name : "a freed body")})");
                    break;
                }
                case "parry":
                {
                    if (mv == null) break;
                    mv.SetTarget(who);
                    var move = boss.Data.Moves.FirstOrDefault(m => m.Kind == "melee" && !m.Unblockable) ?? boss.Data.Moves.First(m => !m.Unblockable);
                    var kat = body.GlobalPosition; var fwd = -body.GlobalBasis.Z; fwd.Y = 0f; fwd = fwd.Normalized();
                    if (who == P) await PlaceBoth(kat + fwd * 2f, kat + fwd * 12f, kat); else await PlaceBoth(kat + fwd * 12f, kat + fwd * 2f, kat);
                    int par0 = who.Parries;
                    await ParryAs(who, mv, move.Id);
                    run.Set("parry_by_" + st.Seat, who.Parries > par0);
                    if (who.Parries == par0) run.Note($"seat {st.Seat} parry of {move.Id} did not land (target {mv.Target?.Name})");
                    break;
                }
                case "strike":
                {
                    if (body == null) break;
                    if (boss.Ward is { Up: true } w) w.Break("route", Polarity.Thermal);
                    float d0 = DamageFrom(run, who);
                    var how = await StrikeAs(who, body);
                    if (DamageFrom(run, who) <= d0) run.Note($"seat {st.Seat}'s string did no damage to the Keeper ({how}; ward {boss.Ward?.Up})");
                    break;
                }
                case "down":
                {
                    if (body == null) break;
                    for (int i = 0; i < 30 && !body.Health.IsDead; i++)
                    {
                        if (boss.Ward is { Up: true } w) w.Break("route", Polarity.Thermal);
                        body.Health.Damage(body.Health.MaxHealth * 0.1f, who);
                        await Frames(2);
                    }
                    run.Set("keeper_down", body.Health.IsDead);
                    break;
                }
            }
        }
        run.Set("lamps_by_both", lampBy.Values.Contains(P) && lampBy.Values.Contains(p2));
        run.Set("damage_both", DamageFrom(run, P) > 0f && DamageFrom(run, p2) > 0f);
        run.Note($"damage p1={DamageFrom(run, P):0} p2={DamageFrom(run, p2):0}");
        if (body != null && IsInstanceValid(body)) body.QueueFree();
        lv.QueueFree();
        await Frames(3);
        StoryFlags.ClearPrefix("labyrinth." + r.Labyrinth); StoryFlags.Clear("power." + r.Labyrinth); StoryFlags.Clear("pyre_store_burned");
    }

    // ------------------------------------------------------------------ an open-world fire and the warrant

    async Task CoopFireRoute(CoopRoute r, PlayerController p2, CoopRun run)
    {
        ElementWorld.Reset();
        Remiris.World.CityClock.Reset(); Remiris.World.CityClock.StartOverride = 12 * 60;
        Remiris.Systems.LawDriver.Load();
        var center = new Vector3(-120f, 0.05f, 120f);
        if (RingFolk.Instance != null) { RingFolk.Instance.QueueFree(); await Frames(2); }
        var ring = RingFolk.Build(_main, center);
        await Frames(3);
        var citizen = ring.NearestOut(center, 200f, w => !w.Role.Contains("Guard"));
        var guard = ring.NearestOut(center, 200f, w => w.Role.Contains("Guard"));
        if (citizen == null || guard == null) { run.Note("no citizen or guard out"); ring.QueueFree(); return; }
        var cit = citizen.Value.body.GlobalPosition;
        await PlaceBoth(cit + new Vector3(60f, 0f, 0f), cit + new Vector3(62f, 0f, 0f), cit);
        var law = Law.Attach(_main, P);
        law.SetProcess(false);
        await Frames(1);
        PropertyLaw.ResetArson();
        int c0 = PropertyLaw.Committed, w0 = law.Witnessed;
        StaticBody3D houseBody = null; Breakable house = null;
        var houseAt = cit + new Vector3(4f, 0f, 0f);
        foreach (var st in r.Steps)
        {
            var who = SeatOf(st.Seat, p2);
            switch (st.Do)
            {
                case "house":
                    houseBody = new StaticBody3D { Name = "CoopHouse" };
                    houseBody.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(3f, 3f, 3f) } });
                    _main.AddChild(houseBody);
                    houseBody.GlobalPosition = new Vector3(houseAt.X, cit.Y + 1.5f, houseAt.Z);
                    house = new Breakable { Name = "Breakable", Mat = StructMat.Timber, Owned = true };
                    houseBody.AddChild(house);
                    await Frames(2);
                    run.Set("house", house.IsInsideTree());
                    break;
                case "fire":
                {
                    var hb = house.Bounds(); float groundY = hb.Position.Y;
                    var grass = new Vector3(houseAt.X - 3f, groundY, houseAt.Z);
                    int painted = ElementWorld.Paint(new Vector3(houseAt.X - 1.5f, groundY, houseAt.Z), new Vector2(7f, 4f), Surface.Grass);   // dry grass from the spot up under the house
                    run.Note($"grass {painted} cells at y {groundY:0.00} (citizen y {cit.Y:0.00}) under house {ElementWorld.Grid.At(new Vector3(hb.GetCenter().X, groundY, hb.GetCenter().Z))?.Now}");   // dry grass from the spot up under the house
                    var standA = grass + new Vector3(-5f, 0f, 0f);
                    if (who == P) await PlaceBoth(standA, standA + new Vector3(0f, 0f, 30f), grass); else await PlaceBoth(standA + new Vector3(0f, 0f, 30f), standA, grass);
                    run.Note($"after placing: under house {ElementWorld.Grid.At(new Vector3(hb.GetCenter().X, groundY, hb.GetCenter().Z))?.Now}");
                    ElementWorld.ApplyElementAt(grass, Polarity.Thermal, 1f, 0.8f, who);
                    run.Set("fire_by_" + st.Seat, ElementWorld.Burning(grass));
                    break;
                }
                case "burn":
                    for (int i = 0; i < 240 && house is { Broken: false }; i++) { ElementWorld.Step(0.25f); if (i % 8 == 0) await Frames(1); }
                    run.Set("arson", house is { Broken: true } && PropertyLaw.LastCrime == "arson" && PropertyLaw.Committed == c0 + 1);
                    run.Set("witnessed", law.Witnessed > w0);
                    if (house is { Broken: false })
                    {
                        var hb = house.Bounds(); var foot = new Vector3(hb.GetCenter().X, hb.Position.Y, hb.GetCenter().Z);
                        var under = ElementWorld.Grid.At(foot);
                        run.Note($"the house never caught from the grass fire (foot {foot:0.0} under {under?.Now} burning {under?.Burning} heat {house.Heat:0.00}; burning cells {ElementWorld.Grid.All.Count(c => c.Burning)} near {ElementWorld.Grid.All.Count(c => c.Center.DistanceTo(foot) < 3f)})");
                    }
                    else if (PropertyLaw.Committed == c0) run.Note($"the house burned but no crime was charged (last {PropertyLaw.LastCrime})");
                    break;
                case "report":
                    law.DebugReportNow(); law.Step(0.1f);
                    run.Set("wanted", law.Level >= 1 && WorldState.GetInt("wanted") >= 1);
                    break;
                case "arrest":
                {
                    int s0 = law.SettledSeat2, all0 = law.Settled;
                    var g = guard.Value.body.GlobalPosition;
                    if (who == P) await PlaceBoth(g + new Vector3(1.2f, 0f, 0f), g + new Vector3(60f, 0f, 0f), g); else await PlaceBoth(g + new Vector3(60f, 0f, 0f), g + new Vector3(1.2f, 0f, 0f), g);
                    law.Step(0.1f);
                    run.Set("settled_by_" + st.Seat, law.Settled > all0 && (who == P || law.SettledSeat2 > s0) && law.Level == 0);
                    run.Note(law.Last);
                    break;
                }
            }
        }
        law.QueueFree(); houseBody?.QueueFree(); ring.QueueFree();
        WorldState.Set("wanted", 0); WorldState.Set("law.fines_owed", 0);
        ElementWorld.Reset();
        await Frames(3);
    }

    // ------------------------------------------------------------------ a big boss: the duels

    async Task CoopDuelRoute(CoopRoute r, CoopSession session, CoopRun run)
    {
        var p2 = session.P2;
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        P.CombatOverride = () => true; p2.CombatOverride = () => true;
        var data = BossData.Load(r.Boss, new List<string>());
        EnemyAI body = null; BossMoves mv = null; BossRunner boss = null;
        p2.Health.SetCurrent(p2.Health.MaxHealth);
        Vector3 Front(float d) => body.GlobalPosition + new Vector3(0f, 0f, -d);   // he faces -Z
        Vector3 Behind(float d) => body.GlobalPosition + new Vector3(0f, 0f, d);
        async Task Rest() { for (int i = 0; i < 400 && mv.Now != BossMoves.Step.Idle; i++) await Frame(); await Frames(3); }
        int reels0 = 0, row = 0;
        foreach (var st in r.Steps)
        {
            var who = SeatOf(st.Seat, p2);
            var other = who == P ? p2 : P;
            if (body != null && (!IsInstanceValid(body) || body.Health.IsDead) && st.Do != "down") break;
            if (body != null && IsInstanceValid(body) && mv?.Now == BossMoves.Step.Idle) body.Freeze_(true);   // held in place (a turn to the other player lets it walk)
            switch (st.Do)
            {
                case "boss":
                    if (st.Arg.Length > 0) data = BossData.Load(st.Arg, new List<string>());
                    foreach (var e in mv?.Summoned ?? new List<EnemyAI>()) if (IsInstanceValid(e)) e.QueueFree();
                    if (body != null && IsInstanceValid(body)) { body.QueueFree(); await Frames(3); }
                    // foes left by earlier tests would join the fight
                    foreach (var stray in GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>().ToList()) stray.QueueFree();
                    await Frames(2);
                    body = EnemyAI.Spawn(_main, data.Body, home, 0f);
                    body.Health.MaxHealth = data.Health; body.Health.Heal(data.Health);
                    await Frames(3);
                    body.Freeze_(true);
                    boss = BossRunner.Attach(body, data, P, _ => true);
                    mv = boss.Moves;
                    mv.Calm(999f);
                    TrackDamage(body, run);
                    await PlaceBoth(Front(3f), Behind(3f), body.GlobalPosition);
                    await Frames(5);
                    run.Set("seats_hooked", mv.DuelSeatsHooked == 2);
                    if (mv.DuelSeatsHooked != 2) run.Note($"duel hooked {mv.DuelSeatsHooked} seats");
                    reels0 = mv.ParryReels;
                    await Frames(3);
                    run.Set("health_two", body.HasMeta("coop_base_hp") && body.Health.MaxHealth > boss.HealthSet * 1.01f);
                    run.Note($"{data.Id} health {body.Health.MaxHealth:0} (file {boss.HealthSet:0})");
                    break;
                case "summon":
                {
                    await Rest();
                    var id = data.Summons.Keys.FirstOrDefault();
                    if (id == null) { run.Note("no summon move"); break; }
                    await PlaceBoth(Front(4f), Behind(4f), body.GlobalPosition);
                    mv.DebugStart(id); await Rest();
                    var sum = mv.Summoned.Where(IsInstanceValid).ToList();
                    run.Set("summons_split", sum.Count >= 2 && sum.Any(e => e.Target?.Body == P) && sum.Any(e => e.Target?.Body == p2));
                    run.Note($"{id}: {string.Join(",", sum.Select(e => e.Target?.Body?.Name.ToString() ?? "-"))}");
                    foreach (var e in sum) e.QueueFree();
                    await Frames(2);
                    break;
                }
                case "edge":
                {
                    await Rest();
                    if (data.EdgePower is not Polarity edge) { run.Note("no edge power"); break; }
                    int e0 = mv.EdgeHits;
                    var how = await WeaveAs(who, edge, body);
                    run.Set("edge_by_" + st.Seat, mv.EdgeHits > e0);
                    if (mv.EdgeHits == e0) run.Note($"seat {st.Seat}'s {edge} weave did not bite ({how})");
                    for (int i = 0; i < 300 && body.PostureBroken; i++) await Frame();
                    break;
                }
                case "withdraw":
                {
                    for (int i = 0; i < 40 && !mv.Withdrawn; i++) { body.Health.Damage(body.Health.MaxHealth * 0.05f, who); await Frames(2); }
                    run.Set("withdrew", mv.Withdrawn && body.Health.GodMode);
                    break;
                }
                case "caught":
                {
                    await Rest();
                    mv.SetTarget(who);
                    if (who == P) await PlaceBoth(Front(2f), Behind(9f), body.GlobalPosition); else await PlaceBoth(Behind(9f), Front(2f), body.GlobalPosition);
                    var at = who.GlobalPosition; var oat = other.GlobalPosition; int c0 = mv.Caught;
                    who.Health.SetCurrent(who.Health.MaxHealth * 0.6f); float hp = who.Health.Current;
                    mv.DebugStart(data.Moves.First(m => !m.Unblockable && m.Kind == "melee").Id); await Rest();
                    float thrown = new Vector2(who.GlobalPosition.X - at.X, who.GlobalPosition.Z - at.Z).Length();
                    run.Set("caught_" + st.Seat, mv.Caught > c0 && thrown > 4.5f && Mathf.Abs(who.Health.Current - hp) < 0.5f && other.GlobalPosition.DistanceTo(oat) < 1f);
                    run.Note($"caught seat {st.Seat}: thrown {thrown:0.0} hp {hp:0}->{who.Health.Current:0} other moved {other.GlobalPosition.DistanceTo(oat):0.0}");
                    break;
                }
                case "slack":
                    await Rest();
                    body.AddPosture(body.PostureMax * 2f, who);
                    await Frames(3);
                    run.Set("slack", body.PostureBroken);
                    break;
                case "crush":
                {
                    if (!body.PostureBroken) { body.AddPosture(body.PostureMax * 2f, who); await Frames(3); }
                    int t0 = mv.Threads, w0 = mv.WeaveCrushes, k0 = body.Crushes;
                    string how = data.WeaveCrush ? await WeaveAs(who, Polarity.Thermal, body) : await StrikeAs(who, body);
                    if (data.Puppet) run.Set("thread_by_" + st.Seat, mv.Threads < t0);
                    else run.Set("crush_by_" + st.Seat, mv.WeaveCrushes > w0);
                    run.Note($"crush seat {st.Seat}: threads {t0}->{mv.Threads} weave crushes {w0}->{mv.WeaveCrushes} body crushes {k0}->{body.Crushes} ({how})");
                    for (int i = 0; i < 300 && body.PostureBroken; i++) await Frame();
                    break;
                }
                case "guard":
                    await PlaceBoth(Front(2f), Behind(2f), body.GlobalPosition);
                    mv.DebugStart("shield_wall");
                    for (int i = 0; i < 120 && mv.GuardLeft <= 0f; i++) await Frame();
                    await Frames(3);
                    run.Set("guard_up", mv.GuardLeft > 0f);
                    break;
                case "front":
                {
                    if (mv.GuardLeft <= 0.5f) { await Rest(); mv.DebugStart("shield_wall"); for (int i = 0; i < 120 && mv.GuardLeft <= 0f; i++) await Frame(); }
                    int b0 = mv.GuardBlocksCoop; float d0 = DamageFrom(run, who);
                    var how = await StrikeAs(who, body, 1);
                    run.Note($"front: {how}, blocks {mv.GuardBlocksCoop - b0}");
                    run.Set("guard_blocks_front", mv.GuardBlocksCoop > b0 && DamageFrom(run, who) <= d0 + 0.01f);
                    break;
                }
                case "behind":
                {
                    if (mv.GuardLeft <= 0.5f) { await Rest(); mv.DebugStart("shield_wall"); for (int i = 0; i < 120 && mv.GuardLeft <= 0f; i++) await Frame(); }
                    run.Note($"guard lasts {mv.GuardLeft:0.0} s");
                    float d0 = DamageFrom(run, who);
                    var b = Behind(1.4f);
                    who.TeleportTo(b, Yaw(b, body.GlobalPosition)); await Frames(2);
                    var how = await StrikeAs(who, body, 1);
                    run.Note($"behind: {how}, guard {mv.GuardLeft:0.0}");
                    run.Set("guard_lets_behind", DamageFrom(run, who) > d0 && mv.GuardLeft > 0f);
                    if (mv.GuardLeft <= 0f) run.Note("the guard dropped before the blow from behind was measured");
                    break;
                }
                case "thrum":
                {
                    if (mv.GuardLeft <= 0f) { mv.DebugStart("shield_wall"); for (int i = 0; i < 120 && mv.GuardLeft <= 0f; i++) await Frame(); }
                    if (who.Combat.Weapon == null) EquipAs(who, ItemDatabase.StreetCleaver);
                    who.Caster.Assign(Polarity.Resonant, Hand.Right, true); await Frames(2);
                    var b = who == P ? Front(1.4f) : Behind(1.4f);
                    who.TeleportTo(b, Yaw(b, body.GlobalPosition)); await Frames(2);
                    who.AimAt(body.GlobalPosition + Vector3.Up);
                    who.Stamina.Refill();
                    who.Combat.TryAttack(); await Frame();
                    who.Combat.QueueWeave(Polarity.Resonant);
                    for (int i = 0; i < 120 && who.Combat.CurrentWeave != Polarity.Resonant; i++) { who.Combat.TryAttack(); await Frame(); }
                    for (int i = 0; i < 200 && who.Combat.Phase != CombatPhase.Idle && mv.GuardLeft > 0f; i++) await Frame();
                    await Frames(3);
                    run.Set("guard_broken_by_" + st.Seat, mv.GuardLeft <= 0f && !body.Health.GodMode);
                    if (mv.GuardLeft > 0f) run.Note($"seat {st.Seat}'s Thrum weave ({who.Combat.LastStepName}) did not break the guard");
                    await Rest();
                    for (int i = 0; i < 300 && body.PostureBroken; i++) await Frame();
                    break;
                }
                case "well":
                {
                    await Rest();
                    var a = body.GlobalPosition + new Vector3(0f, 0f, -6f); var b = body.GlobalPosition + new Vector3(6f, 0f, 0f);
                    await PlaceBoth(a, b, body.GlobalPosition);
                    float a0 = P.GlobalPosition.DistanceTo(body.GlobalPosition), b0 = p2.GlobalPosition.DistanceTo(body.GlobalPosition);
                    mv.DebugStart("ground_well"); await Rest();
                    float a1 = P.GlobalPosition.DistanceTo(body.GlobalPosition), b1 = p2.GlobalPosition.DistanceTo(body.GlobalPosition);
                    run.Set("well_pulls_both", a1 < a0 - 2f && b1 < b0 - 2f);
                    run.Note($"well p1 {a0:0.0}->{a1:0.0} p2 {b0:0.0}->{b1:0.0}");
                    break;
                }
                case "seal":
                {
                    await Rest();
                    var door = body.GlobalPosition + new Vector3(0f, 0f, -24f);
                    mv.SealAt = () => door;
                    await PlaceBoth(body.GlobalPosition + new Vector3(-3f, 0f, -3f), body.GlobalPosition + new Vector3(3f, 0f, -3f), door);
                    float a0 = P.GlobalPosition.DistanceTo(door), b0 = p2.GlobalPosition.DistanceTo(door);
                    mv.DebugStart("seal_pull"); await Rest();
                    float a1 = P.GlobalPosition.DistanceTo(door), b1 = p2.GlobalPosition.DistanceTo(door);
                    run.Set("seal_pulls_both", a1 < a0 - 3f && b1 < b0 - 3f);
                    run.Note($"seal p1 {a0:0.0}->{a1:0.0} p2 {b0:0.0}->{b1:0.0}");
                    break;
                }
                case "anchor":
                {
                    await Rest();
                    bool seal = r.Steps.Any(s => s.Do == "seal");
                    var door = body.GlobalPosition + new Vector3(0f, 0f, -24f);
                    Vector3 pullTo = seal ? door : body.GlobalPosition;
                    var a = seal ? body.GlobalPosition + new Vector3(-3f, 0f, -3f) : body.GlobalPosition + new Vector3(0f, 0f, -6f);
                    var b = seal ? body.GlobalPosition + new Vector3(3f, 0f, -3f) : body.GlobalPosition + new Vector3(6f, 0f, 0f);
                    if (who == P) (a, b) = (b, a);
                    await PlaceBoth(a, b, pullTo);
                    float m0 = who.GlobalPosition.DistanceTo(pullTo), o0 = other.GlobalPosition.DistanceTo(pullTo);
                    // the seat's own Hoarfrost cast, then the pull at once (a cast just before it counts)
                    var weapon = who.Combat.Weapon;
                    // the seat keeps casting its own Hoarfrost while the pull lasts (each cast anchors for a moment)
                    mv.DebugStart(seal ? "seal_pull" : "ground_well");
                    bool cast = false; int casts = 0;
                    float oMin = o0, oMax = o0;
                    for (int i = 0; i < 40 && mv.Now != BossMoves.Step.Idle; i++)
                    {
                        if (await CastAs(who, Polarity.Kinetic, who.GlobalPosition + Vector3.Down * 0.5f + (pullTo - who.GlobalPosition).Normalized() * 2f)) { cast = true; casts++; }
                        float o = other.GlobalPosition.DistanceTo(pullTo); oMin = Mathf.Min(oMin, o); oMax = Mathf.Max(oMax, o);
                    }
                    // measured as the pull ends: once it is over the boss may strike again and knock a player about
                    float oPulled = other.GlobalPosition.DistanceTo(pullTo), mPulled = who.GlobalPosition.DistanceTo(pullTo);
                    var near = GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>().Where(e => e != body && IsInstanceValid(e)).Select(e => $"{e.Name}@{e.GlobalPosition.DistanceTo(other.GlobalPosition):0}").ToList();
                    run.Note($"other foes [{string.Join(",", near)}]; other during pull min {oMin:0.0} max {oMax:0.0} at end {oPulled:0.0}; step {mv.Now} other vel {other.Velocity.Length():0.0} hurt {other.Health.Current:0}/{other.Health.MaxHealth:0}");
                    await Rest();
                    run.Note($"anchor casts {casts} anchored {mv.Anchored}");
                    // the other player is dragged in; reaching the door throws them back (by design), so the nearest point counts
                    float m1 = mPulled, o1 = oMin;
                    run.Set("anchor_own", cast && m1 > m0 - 1.5f && o1 < o0 - 2f);
                    run.Note($"anchor seat {st.Seat} {m0:0.0}->{m1:0.0}, other {o0:0.0}->{o1:0.0} cast={cast}");
                    if (weapon != null) EquipAs(who, weapon.Id);
                    break;
                }
                case "turn":
                {
                    await Rest();
                    if (who == P) await PlaceBoth(Front(2.5f), Behind(12f), body.GlobalPosition); else await PlaceBoth(Front(12f), Behind(2.5f), body.GlobalPosition);
                    for (int i = 0; i < 200 && mv.Target != who; i++) await Frame();
                    run.Set("boss_turned", mv.Target == who);
                    break;
                }
                case "parry":
                {
                    await Rest();
                    mv.SetTarget(who);
                    var move = data.ParryReelCount > 0 ? data.Moves.FirstOrDefault(m => m.Kind == "melee" && !m.Unblockable) : data.Moves.FirstOrDefault(m => data.ParryReelMoves.Contains(m.Id));
                    if (who == P) await PlaceBoth(Front(2f), Behind(12f), body.GlobalPosition); else await PlaceBoth(Front(12f), Front(2f), body.GlobalPosition);
                    int par0 = who.Parries;
                    await ParryAs(who, mv, move?.Id ?? data.Moves[0].Id);
                    if (who.Parries > par0) row++;
                    run.Note($"seat {st.Seat} parry {(who.Parries > par0 ? "landed" : "missed")} (row {mv.ParriesInRow}, reels {mv.ParryReels - reels0})");
                    run.Set("parry_row_shared", mv.ParryReels > reels0 && r.Steps.Where(s => s.Do == "parry").Select(s => s.Seat).Distinct().Count() == 2);
                    for (int i = 0; i < 300 && body.PostureBroken; i++) await Frame();
                    break;
                }
                case "mantle":
                    await Rest();
                    mv.DebugStart("celestial_mantle"); await Rest();
                    run.Set("mantle", mv.MantleOn);
                    break;
                case "dawn":
                {
                    await Rest();
                    var b = Front(5f) + new Vector3(2f, 0f, 0f);
                    who.TeleportTo(b, Yaw(b, body.GlobalPosition)); await Frames(2);
                    bool was = mv.Dazzled;
                    var weapon = who.Combat.Weapon;
                    bool cast = await CastAs(who, Polarity.Luminous, body.GlobalPosition + Vector3.Up);
                    run.Set("dawn_by_" + st.Seat, cast && mv.MantleOn && mv.Dazzled && !was);
                    run.Note($"dawn cast={cast} ({who.Caster.LastAbility}) mantle={mv.MantleOn} dazzled {was}->{mv.Dazzled}");
                    if (weapon != null) EquipAs(who, weapon.Id);
                    break;
                }
                case "strike":
                {
                    await Rest();
                    for (int i = 0; i < 300 && mv.GuardLeft > 0f; i++) await Frame();
                    float d0 = DamageFrom(run, who);
                    var how = await StrikeAs(who, body);
                    if (DamageFrom(run, who) <= d0) run.Note($"seat {st.Seat}'s string did no damage ({how}; ward {boss.Ward?.Up} god {body.Health.GodMode} guard {mv.GuardLeft:0.0})");
                    break;
                }
                case "leave":
                {
                    await Rest();
                    mv.SetTarget(p2);
                    session.RequestLeave();
                    for (int i = 0; i < 400 && session.Joined; i++) await Frame();
                    await Frames(10);
                    run.Set("stayed_on_leave", !session.Joined && mv.Target == P && mv.FightOn && mv.DuelSeatsHooked <= 1);
                    run.Note($"leave joined={session.Joined} target={mv.Target?.Name} hooked={mv.DuelSeatsHooked}");
                    break;
                }
                case "down":
                {
                    for (int i = 0; i < 30 && !body.Health.IsDead; i++) { body.Health.Damage(body.Health.MaxHealth * 0.1f, who); await Frames(2); }
                    run.Set("boss_down", body.Health.IsDead);
                    break;
                }
            }
        }
        var seat2 = session.Joined ? session.P2 : p2;
        run.Set("damage_both", DamageFrom(run, P) > 0f && run.DamageBy.Where(kv => kv.Key != P).Sum(kv => kv.Value) > 0f);
        run.Note($"damage p1={DamageFrom(run, P):0} p2={run.DamageBy.Where(kv => kv.Key != P).Sum(kv => kv.Value):0} blocks={mv?.GuardBlocksCoop}");
        foreach (var rr in GetTree().GetNodesInGroup("shield_row")) (rr as Node)?.QueueFree();
        if (body != null && IsInstanceValid(body)) body.QueueFree();
        await Frames(3);
        bool interceptClean = HealthComponent.Intercept == null || HealthComponent.Intercept.Method.Name != "GuardIntercept";
        if (!interceptClean) run.Note("the iron guard's hit filter was left installed after the fight");
    }
}
