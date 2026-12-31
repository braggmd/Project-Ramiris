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

/// <summary>12/31, the Guard's drill yard (Levels/DrillYard.cs, Story/CampaignDrill.cs). Tag: drill.</summary>
public partial class CoreLoopTest
{
    async Task DrillTests()
    {
        const string tag = "drill";
        ReleaseAll(); var kept = StoryFlags.All.ToList(); float off = 0f; var told = new List<string>();
        async Task<DrillYard> Up(int n, bool mutiny = false, int friends = 0, Vector3? at = null)
        {
            told.Clear(); off += 300f; var r = DrillYard.Raise(_main, new Vector3(-15000f - off, 600f, -9000f), P); r.Tell = told.Add;
            await Frames(6); P.ClearCrouch(); P.Health.Heal(999f); P.TeleportTo(r.W((at ?? DrillYard.StartAt) + Vector3.Up * 0.06f), 0f); await Frames(4); r.Begin(n, mutiny, friends); return r;
        }
        async Task Gone(DrillYard r) { foreach (var e in r.Line) if (IsInstanceValid(e)) e.QueueFree(); r.QueueFree(); await Frames(3); }
        async Task<bool> Until(float s, System.Func<bool> done) { for (int i = 0; i < 60 * s && !done(); i++) { P.Health.Heal(999f); await Frames(1); } return done(); }
        void Stand(DrillYard r, Vector3 at) => P.TeleportTo(r.W(at + Vector3.Up * 0.06f), 0f);
        Vector3 L(DrillYard r, Node3D n) => r.ToLocal(n.GlobalPosition);

        // ---- hold: shoulder to shoulder, nothing from the front, more from behind, and they don't turn round
        {
            var r = await Up(4); bool formed = await Until(5f, () => r.Formed); var e = r.Line[1]; var f = r.Facing;
            var side = f.Cross(Vector3.Up); var spread = r.Line.Select(x => L(r, x).Dot(side)).OrderBy(x => x).ToList(); bool close = Enumerable.Range(1, 3).All(i => spread[i] - spread[i - 1] is > 0.9f and < 2.2f) && r.Line.All(x => Mathf.Abs((L(r, x) - L(r, e)).Dot(f)) < 1f);
            await Frames(30); var board = e.GetNode<Node3D>("Board"); bool shown = board.IsVisibleInTree() && board.GetChildren().OfType<MeshInstance3D>().All(m => m.IsVisibleInTree()) && (board.GlobalPosition - e.GlobalPosition).Dot(f) > 0.4f;
            Stand(r, L(r, e) + f * 1.6f); await Frames(2); float hp = e.Health.Current; e.Health.Damage(10f, P); bool front = Mathf.IsEqualApprox(e.Health.Current, hp) && r.Blocked > 0 && told.Contains(StoryDraft.DrillFront);
            Stand(r, L(r, e) - f * 1.6f); await Frames(20); bool still = e.Forward.Dot(f) > 0.95f; e.Health.Damage(10f, P); float took = hp - e.Health.Current; bool back = took > 10f * 1.4f;
            Check(formed && close && shown && front && still && back, "drill hold: the line falls in shoulder to shoulder, a blow from the front does nothing, nobody turns round, and one from behind counts for more", $"formed={formed} close={close} shield={shown} front={front} still={still} took={took:0.0}", tag);
            e.Health.HitCap = 0f; e.Health.Damage(1e5f, P); await Frames(3); bool alive = !e.Health.IsDead && r.IsOut(e) && r.Standing().Count() == 3; bool sits = await Until(12f, () => L(r, e).Z > DrillYard.HalfZ - 3f);
            Check(alive && sits, "drill: nobody dies in the yard, a soldier who has had enough walks to the bench", $"alive={alive} sits={sits} at={L(r, e).Snapped(0.1f)}", tag); await Gone(r);
        }
        // ---- march: straight on, into the ditch if that is where they face; a player in the way is shoved
        {
            var r = await Up(4, at: new(DrillYard.Edge - 0.8f, 0f, 0f)); bool formed = await Until(5f, () => r.Formed && r.Facing.X > 0.9f); Stand(r, new(3f, 0f, 7.6f)); bool march = await Until(6f, () => r.Now == DrillYard.Call.March); await Until(4f, () => r.Now != DrillYard.Call.March); await Until(2f, () => r.Ditched >= 3);
            Check(formed && march && r.Ditched >= 3 && told.Contains(StoryDraft.DrillDitch), "drill march: a line that faces the ditch walks into it, and that's the end of their drill", $"formed={formed} march={march} ditched={r.Ditched} f={r.Facing.Snapped(0.1f)} at={string.Join(" ", r.Line.Select(e => L(r, e).Snapped(0.1f)))}", tag); await Gone(r);
            r = await Up(4); await Until(6f, () => r.Now == DrillYard.Call.March); bool shoved = await Until(4f, () => r.Shoved > 0); Check(shoved, "drill march: whoever stands in front of a marching line is shoved", $"me={L(r, P)} f={r.Facing}", tag); await Gone(r);
        }
        // ---- the whistle: only from behind; then the calls are the player's
        {
            var r = await Up(4); await Frames(10); Stand(r, DrillYard.CaptainAt + new Vector3(0f, 0f, 1.3f)); await Frames(3); r.DebugUse = true; await Frames(3); bool no = !r.Whistle;
            Stand(r, DrillYard.CaptainAt + new Vector3(0f, 0f, -1.3f)); await Frames(3); r.DebugUse = true; await Frames(3); bool got = r.Whistle; Stand(r, new(DrillYard.Edge - 0.8f, 0f, 0f)); await Until(20f, () => r.Now == DrillYard.Call.Loose); await Until(1.5f, () => false);
            bool blow = r.Blow() && r.Now == DrillYard.Call.Hold; bool formed = await Until(4f, () => r.Formed); await Until(1.7f, () => false); Stand(r, new(2f, 0f, 8f)); bool go = r.Blow() && r.Now == DrillYard.Call.March; await Until(4f, () => r.Ditched >= 3);
            Check(no && got && blow && formed && go && r.Ditched >= 3, "drill whistle: it comes off the captain's belt from behind only, and then the line falls in and marches for the player", $"no={no} got={got} blow={blow} formed={formed} go={go} ditched={r.Ditched} f={r.Facing.Snapped(0.1f)}", tag); await Gone(r);
        }
        // ---- a power in a drill is a foul, in the other bout it isn't; the coat; losing
        {
            var r = await Up(4); await Until(4f, () => r.Formed); r.Cast(); bool foul = r.Fouls == 1 && r.Now == DrillYard.Call.Loose; bool long_ = !await Until(Constants.DrillLoose + 2f, () => r.Now != DrillYard.Call.Loose); await Gone(r);
            r = await Up(4, true, 2); r.Cast(); bool free = r.Fouls == 0 && r.Friends.Count == 2; bool faces = await Until(5f, () => r.Formed) && r.Facing.Dot((DrillYard.CadetAt - DrillYard.LineAt).Normalized()) > 0.8f; Stand(r, new(6f, 0f, 7f)); bool coat = await Until(30f, () => r.CoatTaken);
            Check(foul && long_ && free && faces && coat, "drill rules: a power in a drill brings everybody at once and stops the calls, in the bout for the coat it doesn't, and there the line goes for the cadet", $"foul={foul} long={long_} free={free} faces={faces} coat={coat} {r.Facing.Snapped(0.1f)}", tag);
            StoryFlags.Clear(); Campaign.DrillNote(r); bool lostCoat = StoryFlags.Has("lattice.coat_lost"); P.Health.SetCurrent(P.Health.MaxHealth * 0.1f); await Frames(3); bool lost = r.Lost && !r.Live && !P.Health.IsDead; await Gone(r);
            var errs = new List<string>(); var after = Dialogue.Load("mb_lattice_choice", errs); bool all = Dialogue.Load("mb_lattice", errs) != null && Dialogue.Load("mb_lattice_order", errs) != null;
            string a = after.StartNow; StoryFlags.Set("lattice.warrior"); string b = after.StartNow; StoryFlags.Clear("lattice.coat_lost"); string c = after.StartNow; StoryFlags.Clear("lattice.warrior"); StoryFlags.Set("lattice.paid"); string d = after.StartNow;
            Check(lostCoat && lost && all && errs.Count == 0 && (a, b, c, d) == ("obeyed", "lost", "kept", "paid") && Campaign.HasSetPiece(Campaign.DrillTalk), "drill: a lost bout stops before anybody is stone, and the last talk fits what the player did", $"coat={lostCoat} lost={lost} {a}/{b}/{c}/{d} {string.Join(";", errs)}", tag);
        }
        StoryFlags.Load(kept); ReleaseAll(); P.Health.Heal(999f); P.TeleportTo(new Vector3(0f, 0.1f, 8f), 0f); await Frames(4);
    }
}
