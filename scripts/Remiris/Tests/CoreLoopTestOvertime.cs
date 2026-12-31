using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>12/31, the hover bike and Overtime on the outskirts road (Levels/HoverBike.cs, Levels/OutskirtsRace.cs, Story/CampaignOvertime.cs). Tag: overtime.</summary>
public partial class CoreLoopTest
{
    async Task OvertimeTests()
    {
        const string tag = "overtime"; ReleaseAll(); float off = 0f; var told = new List<string>(); var fates = new List<(int, bool)>();
        for (int i = 1; i <= 3; i++) WorldState.Set($"overtime.rite.{i}", "");
        async Task<OutskirtsRace> Up(int leg = 0, bool mount = true, bool pack = false)
        {
            told.Clear(); fates.Clear(); off += 500f; var r = OutskirtsRace.Raise(_main, new Vector3(-60000f - off, 600f, -9000f), P); r.Tell = told.Add; r.Resolved = (f, s) => fates.Add((f, s));
            await Frames(6); P.ClearCrouch(); P.Health.Heal(999f); P.TeleportTo(r.W(OutskirtsRace.StartAt + Vector3.Up * 0.06f), 0f); await Frames(4); r.Begin(leg); await Frames(6);
            if (!pack) { foreach (var e in r.Pack.Select(x => x.E).Concat(r.Flyers.Select(x => x.E)).ToList()) if (IsInstanceValid(e)) e.QueueFree(); r.Pack.Clear(); r.Flyers.Clear(); await Frames(2); }
            if (mount) { r.Bike.Mount(P); await Frames(2); } return r;
        }
        async Task Gone(OutskirtsRace r) { r.Bike.Dismount(false); foreach (var e in r.Pack.Select(x => x.E).Concat(r.Flyers.Select(x => x.E)).Concat(r.Ring).Append(r.Cassius)) if (e != null && IsInstanceValid(e)) e.QueueFree(); r.QueueFree(); await Frames(3); }
        async Task<bool> Until(float s, System.Func<bool> done) { for (int i = 0; i < 60 * s && !done(); i++) { P.Health.Heal(999f); await Frames(1); } return done(); }
        void At(OutskirtsRace r, Vector3 l, float yaw, float speed = 0f) { r.Bike.Place(r.W(l), yaw); r.Bike.Push(speed); }
        float Dist(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();

        {   // ---- the bike, on the player's own buttons
            var r = await Up(0, false); P.TeleportTo(r.W(OutskirtsRace.BikeAt + new Vector3(1.2f, 0.06f, 0f)), 0f); await Frames(3); Input.ActionPress(InputActions.Use); await Frames(2); Input.ActionRelease(InputActions.Use); await Frames(2); bool on = r.Bike.Ridden && P.Saddle != null;
            Input.ActionPress(InputActions.MoveForward); await Frames(180); float fast = r.Bike.Speed; bool seat = Dist(P.GlobalPosition, r.Bike.GlobalPosition) < 0.6f; float yaw = r.Bike.Yaw; Input.ActionPress(InputActions.MoveRight); await Frames(30); Input.ActionRelease(InputActions.MoveRight); float turned = Mathf.Wrap(r.Bike.Yaw - yaw, -Mathf.Pi, Mathf.Pi); await Frames(50); bool view = Mathf.Abs(Mathf.Wrap(P.Rotation.Y - r.Bike.Yaw, -Mathf.Pi, Mathf.Pi)) < 0.15f;
            Input.ActionPress(InputActions.Jump); await Frames(3); Input.ActionRelease(InputActions.Jump); float top = 0f; for (int i = 0; i < 40; i++) { top = Mathf.Max(top, r.Bike.Lift); await Frames(1); }
            Input.ActionRelease(InputActions.MoveForward); Input.ActionPress(InputActions.MoveBack); await Until(3f, () => r.Bike.Speed < 1f); Input.ActionRelease(InputActions.MoveBack); bool stops = r.Bike.Speed < 1f; await Frames(4); Input.ActionPress(InputActions.Use); await Frames(2); Input.ActionRelease(InputActions.Use); await Frames(6); bool offIt = !r.Bike.Ridden && P.Saddle == null && P.IsOnFloor();
            Check(on && fast > 24f && seat && turned < -0.3f && view, "overtime bike: get on, forward goes fast, right turns right, and the view comes round with it", $"on={on} fast={fast:0.0} seat={seat} turned={turned:0.00} view={view}", tag);
            Check(top > 1.1f && top < 2.2f && stops && offIt, "overtime bike: jump kicks it off the ground, back brakes it, Use gets off", $"top={top:0.00} stops={stops} off={offIt}", tag); await Gone(r);
        }
        {   // ---- road and field, walls low and high
            var r = await Up(); At(r, OutskirtsRace.Road(210f), OutskirtsRace.Heading(210f)); float road = r.Bike.TopSpeed(r.W(OutskirtsRace.Road(210f))), field = r.Bike.TopSpeed(r.W(OutskirtsRace.Road(210f) + new Vector3(30f, 0f, 0f))), river = r.Bike.TopSpeed(r.W(new(0f, 0f, -OutskirtsRace.RiverS)));
            float s = 185f; var wallAt = OutskirtsRace.Road(s) + new Vector3(-7.5f, 0f, 0f); At(r, wallAt + new Vector3(9f, 0f, 0f), Mathf.Pi * 0.5f, 20f); r.Bike.Auto(1f, 0f, false); await Frames(45); bool stopped = r.Bike.Bumps > 0 && r.L(r.Bike).X > wallAt.X; At(r, wallAt + new Vector3(9f, 0f, 0f), Mathf.Pi * 0.5f, 20f); r.Bike.Auto(1f, 0f, false); await Frames(8); r.Bike.Auto(1f, 0f, true); await Frames(40); bool over = r.L(r.Bike).X < wallAt.X - 2f; r.Bike.Auto(null, 0f, false);
            Check(road > field + 5f && river >= road, "overtime ground: the road and the river are fast, a field holds the bike back", $"road={road} field={field} river={river}", tag); Check(stopped && over, "overtime walls: a low wall stops the bike, and a kick of the keel clears it", $"stopped={stopped} over={over} x={r.L(r.Bike).X - wallAt.X:0.0}", tag); await Gone(r);
        }
        {   // ---- the pack: it springs; braking, leaning on it, and the kick all answer it
            var r = await Up(0, true, true); async Task<OutskirtsRace.Runner> Beside() { foreach (var x in r.Pack.Skip(1).ToList()) if (IsInstanceValid(x.E)) { x.E.QueueFree(); r.Pack.Remove(x); } var a = r.Pack[0]; a.Awake = true; a.Rest = 0f; a.Down = a.Air = a.Tell = 0f; a.Loose = false; a.E.Freeze_(true); a.E.Health.Heal(9999f); At(r, OutskirtsRace.Road(60f), OutskirtsRace.Heading(60f), 24f); a.Side = 1f; a.E.GlobalPosition = r.W(OutskirtsRace.Road(60f) + new Vector3(3.2f, 0.1f, 0f)); a.E.LinearVelocity = r.Bike.Moving; await Until(3f, () => { Steer(r); return a.Tell > 0f; }); return a; }
            void Steer(OutskirtsRace q, float throttle = 1f, float lean = 0f, bool kick = false) { var l = q.L(q.Bike); var w = OutskirtsRace.Road(-l.Z + 12f) - l; q.Bike.Auto(throttle, lean != 0f ? lean : Mathf.Clamp(-Mathf.Wrap(Mathf.Atan2(-w.X, -w.Z) - q.Bike.Yaw, -Mathf.Pi, Mathf.Pi) * 4f, -1f, 1f), kick); }
            var one = await Beside(); bool tell = one.Tell > 0f; await Until(2f, () => { Steer(r); return r.Caught > 0 || r.Dodged > 0; }); bool caught = r.Caught == 1;
            one = await Beside(); int dod = r.Dodged; await Until(2f, () => { Steer(r, -1f); return r.Caught > 1 || r.Dodged > dod; }); bool braked = r.Dodged == dod + 1 && r.Caught == 1;
            one = await Beside(); int shed = r.Shed; await Until(1.2f, () => { Steer(r, 1f, 0.8f); return r.Shed > shed || one.Air > 0f; }); bool leaned = r.Shed == shed + 1;
            one = await Beside(); dod = r.Dodged; int cg = r.Caught; await Until(2f, () => { Steer(r, 1f, 0f, one.Tell > 0f && one.Tell < 0.12f); return r.Caught > cg || r.Dodged > dod; }); bool kicked = r.Dodged == dod + 1 && r.Caught == cg; r.Bike.Auto(null, 0f, false);
            Check(tell && caught, "overtime pack: a Skirler draws level, crouches, and lands on whoever rides straight on", $"tell={tell} caught={caught} (springs {r.Springs})", tag); Check(braked && leaned && kicked, "overtime pack: braking, leaning on it and the keel's kick each answer the spring", $"braked={braked} leaned={leaned} kicked={kicked}", tag); await Gone(r);
        }
        {   // ---- the river: the bike goes over, the pack goes round, and ice takes their feet
            var r = await Up(1, true, true); async Task<(float mine, float theirs, OutskirtsRace.Runner a)> Cross(bool ice) { foreach (var x in r.Pack.Skip(1).ToList()) if (IsInstanceValid(x.E)) { x.E.QueueFree(); r.Pack.Remove(x); } var a = r.Pack[0]; a.Awake = true; a.Rest = 99f; a.Down = 0f; float fx = OutskirtsRace.FordX(596f); At(r, new(fx, 0f, -596f), 0f, 28f); a.E.GlobalPosition = r.W(new(fx + 3f, 0.1f, -590f)); if (ice) r.Cast(Polarity.Kinetic, r.W(new(fx, 0f, -OutskirtsRace.RiverS))); for (int i = 0; i < 130; i++) { P.Health.Heal(999f); r.Bike.Auto(1f, 0f, false); await Frames(1); if (a.Down > 0f) break; } return (-r.L(r.Bike).Z, IsInstanceValid(a.E) ? -r.L(a.E).Z : 0f, a); }
            var (mine, theirs, one) = await Cross(false); bool round = mine > OutskirtsRace.RiverS + 12f && theirs < OutskirtsRace.RiverS - OutskirtsRace.RiverHalf + 3f && told.Contains(StoryDraft.OtRiver); var (_, _, two) = await Cross(true); bool slip = r.Frozen && two.Down > 0f; r.Bike.Auto(null, 0f, false);
            Check(round, "overtime river: the bike skims it and the pack has to run round by the bridge", $"mine={mine:0} theirs={theirs:0}", tag); Check(slip, "overtime river: frozen, the pack comes across and loses its feet", $"frozen={r.Frozen} down={two.Down:0.0}", tag); await Gone(r);
        }
        {   // ---- a Binder's line
            var r = await Up(); r.Spin(215f, 1f); var a = r.Strands[0]; float x = (a.X0 + a.X1) * 0.5f; At(r, new(x, 0f, -201f), 0f, 26f); r.Bike.Auto(1f, 0f, false); await Frames(40); bool held = r.Snags == 1 && r.Bike.Speed <= Constants.BikeTop * 0.6f; await Until(2f, () => r.Bike.Snagged <= 0f); r.Spin(215f, 1f); At(r, new(x, 0f, -199f), 0f, 26f); r.Bike.Auto(1f, 0f, false); await Frames(14); r.Bike.Auto(1f, 0f, true); await Frames(24); bool over = r.Snags == 1; foreach (var old in r.Strands) old.Left = 0f; await Frames(2); r.Spin(215f, -1f); At(r, new(OutskirtsRace.RoadX(215f) + 2.5f, 0f, -201f), 0f, 26f); r.Bike.Auto(1f, 0f, false); await Frames(40); bool beside = r.Snags == 1; r.Spin(205f, 1f); int lines = r.Strands.Count; r.Cast(Polarity.Thermal, r.W(new(OutskirtsRace.RoadX(205f) + 3f, 0.9f, -205f))); await Frames(2); bool burnt = r.Strands.Count < lines; r.Bike.Auto(null, 0f, false);
            Check(held && over && beside && burnt, "overtime line: it holds the keel; it can be jumped, passed on the open side, or burnt through", $"held={held} over={over} beside={beside} burnt={burnt}", tag); await Gone(r);
        }
        {   // ---- Cassius: the bike breaks his ward, slow it doesn't; his thrust; the ward comes back; blades wear it down
            var r = await Up(); var y = OutskirtsRace.Yard(0); P.DebugIFrames(0f); At(r, y + new Vector3(-9f, 0f, 9f), -Mathf.Pi * 0.25f, 8f); r.Bike.Auto(0.3f, 0f, false); await Frames(70); bool slow = r.Leg == 0 && r.Ward > 0.9f; At(r, y + new Vector3(-9f, 0f, 9f), -Mathf.Pi * 0.25f, 27f); r.Bike.Auto(1f, 0f, false); bool broke = await Until(2f, () => r.Leg == 1); r.Bike.Auto(null, 0f, false);
            Check(slow && broke && r.Ridden == 1 && fates.SequenceEqual(new[] { (0, true) }) && WorldState.Get("overtime.rite.1") == "saved", "overtime Cassius: at full speed the bike breaks his ward and the steading is saved; a slow push does nothing", $"slow={slow} broke={broke} ridden={r.Ridden}", tag); await Gone(r);
            r = await Up(0, false); P.TeleportTo(r.W(y + new Vector3(-2f, 0.06f, 1.5f)), 0f); float hp0 = 0f; await Frames(2); P.Health.Heal(999f); hp0 = P.Health.Current; for (int i = 0; i < 60 * 5 && P.Health.Current >= hp0; i++) await Frames(1); bool thrust = P.Health.Current < hp0 && told.Contains(StoryDraft.OtThrust); r.Cassius.Health.Damage(Constants.OtWardHealth * 0.5f, P); float worn = r.Ward; P.TeleportTo(r.W(y + new Vector3(-30f, 0.06f, 12f)), 0f); await Frames(90); float back = r.Ward; for (int i = 0; i < 12 && r.Leg == 0; i++) { r.Cassius.Health.Damage(Constants.OtWardHealth * 0.12f, P); await Frames(6); } bool blade = r.Leg == 1 && Up2(r.Cassius);
            Check(thrust && worn < 0.6f && back > worn + 0.05f && blade, "overtime Cassius: on foot he answers with a thrust, his ward fills by itself, and blows can still wear it out", $"thrust={thrust} worn={worn:0.00} back={back:0.00} blade={blade}", tag); await Gone(r);
        }
        {   // ---- the village: the six thralls follow a bike that goes by close
            var r = await Up(2); var y = OutskirtsRace.Yard(2); bool stood = r.Ring.Count == Constants.OtRing && r.Ring.All(e => e.FrozenByDirector); At(r, y + new Vector3(8f, 0f, 14f), 0f, 14f); await Until(9f, () => { var l = r.L(r.Bike); if (Dist(l, y) < 24f) r.Bike.Auto(0.4f, 0f, false); else r.Bike.Auto(0f, 0f, false); return r.Ring.Count(e => Dist(r.L(e), y) > 9f) >= 4; }); int away = r.Ring.Count(e => IsInstanceValid(e) && Dist(r.L(e), y) > 7f); r.Bike.Auto(null, 0f, false);
            Check(stood && away >= 4, "overtime village: the thralls round Cassius come after a bike that goes by close", $"stood={stood} away={away}", tag); await Gone(r);
            r = await Up(2, false); P.TeleportTo(r.W(y + new Vector3(0f, 0.06f, 9.5f)), 0f); await Until(2f, () => r.Ring.Any(e => !e.FrozenByDirector)); await Frames(10); int came = r.Ring.Count(e => !e.FrozenByDirector); foreach (var e in r.Ring.Where(e => !e.FrozenByDirector).Take(2).ToList()) e.Health.Damage(1e6f, null); await Frames(4); int then = r.Ring.Count(e => IsInstanceValid(e) && !e.Health.IsDead && !e.FrozenByDirector); P.TeleportTo(r.W(y + new Vector3(0f, 0.06f, 60f)), 0f); r.Again(); await Frames(2); int next = r.Ring.Count;
            Check(came == Constants.OtRingFoot && then == Constants.OtRingFoot && next == Constants.OtRing - 2, "overtime village: somebody on foot gets a few at a time, and those put down in a lost try stay down", $"came={came} then={then} next={next}", tag); await Gone(r);
            r = await Up(2); At(r, y + new Vector3(0f, 0f, 14f), 0f); r.Bike.Push(28f); r.Bike.Auto(1f, 0f, false); await Until(2f, () => r.RamRest > 0f); float first = r.Ward; bool past = await Until(2f, () => r.L(r.Bike).Z < y.Z - 3f); bool on = !r.Done && r.Leg == 2; foreach (var e in r.Ring) e.GlobalPosition = r.W(y + new Vector3(24f, 0.1f, 20f + r.Ring.IndexOf(e) * 2f)); await Until(2f, () => r.RamRest <= 0f); At(r, y + new Vector3(0f, 0f, 14f), 0f); r.Bike.Push(28f); await Until(2f, () => r.Leg == 3 || r.RamRest > 0f); r.Bike.Auto(null, 0f, false);
            Check(on && past && first is > 0.1f and < 0.95f && r.Leg == 3, "overtime village: the thralls beside him share the blow; drawn off, the same ride breaks his ward", $"on={on} past={past} first={first} leg={r.Leg}", tag); await Gone(r);
        }
        {   // ---- the last window: the story asks; again starts the stretch over, letting go loses the farm and the race goes on
            var r = await Up(1); r.DebugTime(0.2f); bool asks = await Until(2f, () => r.Lapsed); float held = r.Seconds; await Frames(20); bool waits = r.Seconds == held; r.Ahead(Constants.OtAhead); r.Again(); await Frames(2); bool over = !r.Lapsed && r.Leg == 1 && r.Left > Constants.OtTime[1] + 5f && Dist(r.L(r.Bike), OutskirtsRace.Road(OutskirtsRace.FarmS[0] + 18f)) < 3f; r.DebugTime(0.2f); await Until(2f, () => r.Lapsed); r.LetGo(); await Until(4f, () => r.Leg == 2 && r.Ring.Count > 0); bool lost = WorldState.Get("overtime.rite.2") == "lost" && r.Farms[1].Fate == "lost"; r.DebugBreak(); bool done = await Until(4f, () => r.Done && !r.Live);
            Check(asks && waits && over && lost && done && r.Saved == 1, "overtime windows: the last one asks before it goes; ride again and the stretch begins over, let go and the road goes on", $"asks={asks} waits={waits} over={over} lost={lost} done={done} saved={r.Saved}", tag); await Gone(r);
        }
        {   // ---- the story round it: only with every other priest dead, and its words
            var keep = StoryDraft.Priests.Where(p => p.Id != "cassius").ToDictionary(p => p.Id, p => StoryFlags.Has(Campaign.FlagPriestDead + p.Id)); foreach (var id in keep.Keys) StoryFlags.Clear(Campaign.FlagPriestDead + id); bool none = !Campaign.OvertimeDue(); foreach (var id in keep.Keys) StoryFlags.Set(Campaign.FlagPriestDead + id); bool due = Campaign.OvertimeDue(); foreach (var (id, was) in keep) if (!was) StoryFlags.Clear(Campaign.FlagPriestDead + id);
            int lost0 = WorldState.GetInt("overtime_lost"); var cas = Campaign.PriestData("cassius", true); WorldState.Set("overtime_lost", 0); bool plain = BossRunner.KindHealthMult(cas) == 1f && BossRunner.KindDamageMult(cas) == 1f; WorldState.Set("overtime_lost", 1); bool step = BossRunner.KindHealthMult(cas) == Constants.OtStepHealth && BossRunner.KindDamageMult(cas) == Constants.OtStepBlow && BossRunner.KindHealthMult(Campaign.PriestData("ruhl", true)) == 1f; WorldState.Set("overtime_lost", lost0);
            Check(cas != null && plain && step, "overtime lost: Cassius is a step stronger at his door, and only he", $"cas={cas != null} plain={plain} step={step}", tag);
            Check(Campaign.CassiusKeeps(0, 0f) == 0 && Campaign.CassiusKeeps(0, 0.4f) == 30 && Campaign.CassiusKeeps(20, 0.2f) == 20 && Campaign.CassiusKeeps(20, 0.6f) == 50 && Campaign.CassiusKeeps(40, 0.9f) == Constants.CassiusHurtMost, "cassius: most of what a lost try took from him stays, up to a limit, and it never grows back", $"{Campaign.CassiusKeeps(0, 0.4f)} {Campaign.CassiusKeeps(20, 0.2f)} {Campaign.CassiusKeeps(20, 0.6f)} {Campaign.CassiusKeeps(40, 0.9f)}", tag);
            Check(Campaign.CassiusEscorts(1) == 2 && Campaign.CassiusEscorts(2) == 1 && Campaign.CassiusEscorts(9) == 1, "cassius: one fewer stands with him after a defeat, and the adept always does", $"{Campaign.CassiusEscorts(1)} {Campaign.CassiusEscorts(2)} {Campaign.CassiusEscorts(9)}", tag);
            int hurt0 = WorldState.GetInt(Campaign.CassiusHurtKey); WorldState.Set("overtime_lost", 0); WorldState.Set(Campaign.CassiusHurtKey, 50); float soft = BossRunner.KindDamageMult(cas); WorldState.Set(Campaign.CassiusHurtKey, hurt0); WorldState.Set("overtime_lost", lost0);
            Check(Mathf.IsEqualApprox(soft, 1f - Constants.CassiusHurtSoft * 0.5f), "cassius: the hurt he carries in makes his blows lighter", $"{soft}", tag);
            bool walk0 = StoryFlags.Has("overtime.walk"); StoryFlags.Set("overtime.walk"); bool words = new[] { "a4_overtime", "a4_overtime_won", "a4_overtime_lost" }.All(t => new Dialogue.Session(Dialogue.Load(t, new List<string>())).Current?.Id == "walk"); if (!walk0) StoryFlags.Clear("overtime.walk"); bool wagons = new Dialogue.Session(Dialogue.Load("a4_overtime", new List<string>())).Current?.Id == "ride" || walk0; var ask = Dialogue.Load("a4_overtime_farm", new List<string>());
            var route = QuestData.LoadRoute("act4", new List<string>(), null); int at = route.Quests.ToList().IndexOf(Campaign.OvertimeQuest); bool placed = at > 0 && route.Quests[at - 1] == "q_main_sc_4_06" && route.Quests[at + 1] == "q_main_sc_4_08";
            Check(none && due && placed && Campaign.HasSetPiece(Campaign.OvertimeTalk), "overtime story: it stands after the Seal Break, and only when every priest but Cassius is dead", $"none={none} due={due} placed={placed}", tag); Check(words && wagons && ask != null && ask.Nodes.Count == 3, "overtime story: Rhen speaks of the man on the road, and a farm about to go has its question", $"words={words} wagons={wagons} ask={ask != null}", tag);
        }
        await OvertimeDefeat(tag);
        for (int i = 1; i <= 3; i++) WorldState.Set($"overtime.rite.{i}", ""); ReleaseAll(); P.Health.Heal(999f); P.TeleportTo(new Vector3(0f, 0.1f, 8f), 0f); await Frames(4);
        static bool Up2(EnemyAI e) => e != null && IsInstanceValid(e) && !e.Health.IsDead;
    }

    /// <summary>12/31: a defeat on the road, on foot and in the saddle: out of the stone, back on the bike, the same stretch again (the player used to stay stone for good).</summary>
    async Task OvertimeDefeat(string tag)
    {
        var dead = StoryDraft.Priests.Where(p => p.Id != "cassius").Select(p => Campaign.FlagPriestDead + p.Id).ToDictionary(f => f, StoryFlags.Has); foreach (var f in dead.Keys) StoryFlags.Set(f);
        bool restarts = Campaign.AfterRestarts; Campaign.AfterRestarts = false; P.DebugIFrames(0f);
        var c = Campaign.Begin(GetTree().CurrentScene, P, "quest:" + Campaign.OvertimeQuest); string notes = ""; int back = 0;
        for (int go = 0; go < 2; go++)
        {
            bool Riding() => c.Outskirts is { Live: true } o && IsInstanceValid(o) && c.Fighting && !P.IsStone && !P.Health.IsDead;
            for (int i = 0; i < 6000 && !Riding(); i++) { if (c.Ui != null && c.Ui.CardOpen) c.Ui.Choice = 0; else if (go == 0 && c.Outskirts == null && i % 40 == 39) c.DebugComplete(); await Frames(1); }
            if (!Riding()) { notes += $" no ride {go}"; break; }
            var r = c.Outskirts; if (go == 0) { if (r.Bike.Ridden) r.Bike.Dismount(); } else if (!r.Bike.Ridden) r.Bike.Mount(P); await Frames(5);
            int had = c.Restarts, leg = r.Leg; P.DebugIFrames(0f); P.Health.Damage(99999f, r.Cassius); await Frames(2); bool fell = P.Health.IsDead || P.IsStone;
            for (int i = 0; i < 60 * 12 && !(c.Restarts > had && Riding() && r.Bike.Ridden); i++) await Frames(1);
            bool up = fell && c.Restarts == had + 1 && Riding() && r.Bike.Ridden && r.Leg == leg && P.Health.Current >= P.Health.MaxHealth * 0.99f; if (up) back++; notes += $" go {go}: fell={fell} restarts={c.Restarts - had} stone={P.IsStone} dead={P.Health.IsDead} ridden={r.Bike.Ridden} live={r.Live} leg={r.Leg}/{leg};";
        }
        Check(back == 2, "overtime defeat: on foot or in the saddle, the player comes out of the stone and rides the same stretch again", notes, tag);
        c.Shutdown(); QuestCampaign.Stop(); Campaign.AfterRestarts = restarts; foreach (var (f, had) in dead) if (!had) StoryFlags.Clear(f); await Frames(3); if (P.Health.IsDead) P.RespawnAt(new Vector3(0f, 0.1f, 8f), 0f);
    }
}
