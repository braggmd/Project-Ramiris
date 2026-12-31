using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>12/31, Choke 4 at the plaza door (Levels/PlazaDoor.cs, Story/CampaignPlazaDoor.cs). Tag: plazadoor.</summary>
public partial class CoreLoopTest
{
    async Task PlazaDoorTests()
    {
        const string tag = "plazadoor";
        ReleaseAll(); var kept = StoryFlags.All.ToList(); float off = 0f; var told = new List<string>();
        async Task<PlazaDoor> Up(int friends = 2)
        {
            told.Clear(); off += 300f; var r = PlazaDoor.Raise(_main, new Vector3(-29000f - off, 600f, -9000f), P); r.Tell = told.Add;
            await Frames(6); P.ClearCrouch(); P.Health.Heal(999f); P.TeleportTo(r.W(PlazaDoor.StartAt + Vector3.Up * 0.06f), 0f); await Frames(4); r.Begin(friends); return r;
        }
        async Task Gone(PlazaDoor r) { foreach (var e in r.Line.Select(m => m.E).Append(r.Hulk).Append(r.Wade)) if (e != null && IsInstanceValid(e)) e.QueueFree(); r.QueueFree(); await Frames(3); }
        {   // 12/31: a comrade who is gone must not stop the others (Godot keeps the freed body in the list; asking for it threw out of the whole turn, every tick)
            var here = GetTree().CurrentScene; var at = new Vector3(0f, 700f, 0f);
            var floor = new StaticBody3D(); floor.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(60f, 1f, 60f) } }); here.AddChild(floor); floor.GlobalPosition = at + Vector3.Down * 0.5f;
            var one = Remiris.AI.EnemyAI.Spawn(here, "cultist", at + Vector3.Up * 0.1f, 0f, tag: "pass"); var two = Remiris.AI.EnemyAI.Spawn(here, "cultist", at + new Vector3(2f, 0.1f, 0f), 0f, tag: "pass");
            await Frames(3); one.AddCollisionExceptionWith(two); two.QueueFree(); await Frames(10);
            var began = one.GlobalPosition; one.DebugGoTo(at + new Vector3(0f, 0f, 12f)); await Frames(90);
            float went = (one.GlobalPosition - began with { Y = one.GlobalPosition.Y }).Length();
            Check(went > 1.5f, "plazadoor a foe walks on after a comrade it passes through is gone", $"went {went:0.0} m", "plazadoor");
            one.QueueFree(); floor.QueueFree(); await Frames(2);
        }
        async Task<bool> Until(float s, System.Func<bool> done) { for (int i = 0; i < 60 * s && !done(); i++) { P.Health.Heal(999f); await Frames(1); } return done(); }
        void Stand(PlazaDoor r, Vector3 at) => P.TeleportTo(r.W(at + Vector3.Up * 0.06f), 0f);
        int Loose(PlazaDoor r) => r.Line.Count(m => m.S == PlazaDoor.St.Loose && !m.E.Health.IsDead);

        // ---- the bar, on the beat: the front row falls in, the people tie up one each, the door is shut again
        {
            var r = await Up(); Stand(r, new(3.6f, 0f, 2.4f)); float bar = r.Bar; bool heaves = await Until(14f, () => r.Heaving); await Until(1.5f, () => !r.Heaving); bool bit = r.Bar < bar;
            Stand(r, PlazaDoor.BarAt); await Until(14f, () => r.Heaving); r.DebugUse = true; await Frames(3); int fell = r.Dropped; bool none = Loose(r) == 0; Stand(r, new(9f, 0f, 9f));
            bool tied = await Until(6f, () => r.Tied == 2); bool inYard = r.Line.Where(m => m.S == PlazaDoor.St.Down).All(m => r.L(m.E).Z > 0.5f); bool shut = await Until(9f, () => !r.Open);
            Check(heaves && bit && fell == 4 && none && tied && inYard && shut && r.Left.Count() == 11, "plazadoor bar: on the beat the front row falls in on its face, each friend ties up one, and the door is shut again", $"heaves={heaves} bit={bit} fell={fell} none={none} tied={r.Tied} yard={inYard} shut={shut} left={r.Left.Count()}", tag); await Gone(r);
        }
        // ---- off the beat they walk in, and nobody holds a door that is left alone for ever
        {
            var r = await Up(); Stand(r, PlazaDoor.BarAt); r.Pull(); bool walk = r.Dropped == 0 && Loose(r) == 4; Stand(r, new(0f, 0f, 9f)); bool came = await Until(8f, () => r.Line.Any(m => m.S == PlazaDoor.St.Loose && r.L(m.E).Z > 4f)); await Gone(r);
            r = await Up(0); Stand(r, new(9f, 0f, 9f)); bool gave = await Until(70f, () => r.Burst > 0); int beats = r.Heaves; await Gone(r);
            Check(walk && came && gave && beats >= 6, "plazadoor: off the beat they walk in with their shields up, and a bar nobody pulls gives way in the end", $"walk={walk} came={came} gave={gave} heaves={beats}", tag);
        }
        // ---- the shields and the backs; the drum is the only voice Wade has
        {
            var r = await Up(); await Until(1f, () => false); Stand(r, new(3.6f, 0f, 2f)); var front = r.Line.First(m => m.Row == 0 && !m.Drummer); float hp = front.E.Health.Current; front.E.Health.Damage(10f, P); bool wall = Mathf.IsEqualApprox(hp, front.E.Health.Current) && front.S == PlazaDoor.St.Lean;
            Stand(r, new(0f, 0f, -8f)); await Until(1.5f, () => false); bool deaf = Loose(r) == 0 && r.DrumBeats; var back = r.Line.First(m => m.Row == 2); hp = back.E.Health.Current; back.E.Health.Damage(6f, P); bool open = hp - back.E.Health.Current > 12f || back.E.Health.IsDead; await Frames(2); bool turned = r.Line.Count(m => m.Row == 2 && !m.Drummer && m.S != PlazaDoor.St.Lean) == 4 && r.Line.Count(m => m.Row < 2 && !m.Drummer && m.S == PlazaDoor.St.Lean) == 8;
            Check(wall && deaf && open && turned, "plazadoor line: all shield from in front, deaf to what is behind it, and only the row that is struck turns round", $"wall={wall} deaf={deaf} open={open} turned={turned}", tag); await Gone(r);
        }
        {
            var r = await Up(); Stand(r, new(0f, 0f, -8f)); await Frames(10); r.DrumMan.E.Health.Damage(1e6f, P); await Frames(3); int heaves = r.Heaves; await Until(8f, () => false); bool quiet = r.Heaves == heaves && Loose(r) == 0;
            Stand(r, PlazaDoor.DrumAt + new Vector3(0f, 0f, -1.2f)); r.DebugUse = true; await Frames(3); bool one = await Until(3f, () => r.Dropped == 4); bool again = await Until(12f, () => !r.Open); r.DebugUse = true; await Frames(3); bool two = await Until(4f, () => r.Dropped == 8); await Until(14f, () => !r.Open); r.DebugUse = true; await Frames(3); bool three = await Until(4f, () => r.Dropped == 12);
            Check(quiet && one && again && two && three && r.DrumMine && told.Contains(StoryDraft.DoorYourDrum), "plazadoor drum: without it nobody heaves, and the line leans for whoever plays it", $"quiet={quiet} one={one} again={again} two={two} three={three} dropped={r.Dropped}", tag);
            // the Hulk last: through the open door and into the trough
            foreach (var m in r.Left.ToList()) m.E.Health.Damage(1e6f, null); Stand(r, PlazaDoor.DrumAt + new Vector3(0f, 0f, -1.2f)); await Until(2f, () => false); float full = r.Hulk.Health.Current; for (int i = 0; i < 6 && !r.HulkRan; i++) { r.DebugUse = true; await Until(1.6f, () => r.HulkRan); }
            bool ran = r.HulkRan; Stand(r, new(9f, 0f, -14f)); bool trough = await Until(9f, () => r.Loosed) && r.L(r.Hulk).Z > 10f && r.Hulk.Health.Current < full * 0.5f && told.Contains(StoryDraft.DoorTrough);
            Check(ran && trough, "plazadoor Hulk: on the last beat it runs in through the open door and finds the trough", $"ran={ran} trough={trough} at={r.L(r.Hulk).Snapped(0.1f)}", tag);
            r.Hulk.Health.Damage(1e6f, null); await Frames(3); Check(r.Broken, "plazadoor: with the line gone and the Hulk dead there is only Wade", $"left={r.Left.Count()}", tag); await Gone(r);
        }
        // ---- over the wall on foot: up the stair, down into the plaza, back up by the crates
        {
            var r = await Up(); Stand(r, new(PlazaDoor.Stair.X, 0f, 9.4f)); Input.ActionPress(InputActions.MoveForward); bool up = await Until(6f, () => r.L(P).Y > PlazaDoor.Wall - 0.3f && r.L(P).Z < 1.8f); bool down = await Until(4f, () => r.L(P).Z < -1.6f && r.L(P).Y < 0.4f); Input.ActionRelease(InputActions.MoveForward);
            Check(up && down, "plazadoor wall: up the stair and down into the plaza behind them", $"up={up} down={down} at={r.L(P).Snapped(0.1f)}", tag); await Gone(r);
        }
        // ---- the duel: whenever the player walks up to him, with a ring of whoever is left; he kneels
        {
            var r = await Up(); r.SpawnWade = at => { var e = EnemyAI.Spawn(_main, "cultist", at, 0f); return (e, null); }; foreach (var m in r.Line.Where(m => m.Row == 0).ToList()) m.E.Health.Damage(1e6f, null); Stand(r, PlazaDoor.WadeAt + new Vector3(0f, 0f, 5f)); await Frames(4); bool on = r.Duel && r.RingLeft == 8;
            bool ring = await Until(9f, () => r.Line.Where(m => m.S == PlazaDoor.St.Ring).All(m => Mathf.Abs((r.L(m.E) - PlazaDoor.WadeAt).Slide(Vector3.Up).Length() - Constants.WadeRowRadius - 0.9f) < 0.8f)); bool off2 = r.Line.Where(m => m.S == PlazaDoor.St.Ring).All(m => !m.E.IsInGroup("enemy"));
            r.Wade.Health.Damage(1e6f, P); await Frames(3); bool kneels = r.Won && !r.Wade.Health.IsDead && r.WadeBody.Visible;
            Check(on && ring && off2 && kneels, "plazadoor duel: it starts when the player walks up to him, whoever is left stands round it, and he kneels and is not killed", $"on={on} ring={ring} out={off2} kneels={kneels} n={r.RingLeft}", tag); await Gone(r);
        }
        // ---- who comes to hold the door
        {
            foreach (var f in new[] { "lattice.warrior", "saiya.pages_all" }) StoryFlags.Clear(f); int few = Campaign.DoorFriends(); StoryFlags.Set("lattice.warrior"); StoryFlags.Set("saiya.pages_all"); int more = Campaign.DoorFriends();
            Check(few >= Constants.DoorFlame && more == few + 2 && Campaign.HasSetPiece(Campaign.DoorTalk), "plazadoor: more people hold the door for a player who earned it", $"few={few} more={more}", tag);
        }
        StoryFlags.Load(kept); ReleaseAll(); P.Health.Heal(999f); P.TeleportTo(new Vector3(0f, 0.1f, 8f), 0f); await Frames(4);
    }
}
