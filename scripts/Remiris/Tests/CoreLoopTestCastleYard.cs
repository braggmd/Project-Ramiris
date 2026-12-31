using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>12/31, the first bell in the castle yard (Levels/CastleYard.cs, Story/CampaignCastleYard.cs). Tag: castleyard.</summary>
public partial class CoreLoopTest
{
    async Task CastleYardTests()
    {
        const string tag = "castleyard";
        ReleaseAll(); var kept = StoryFlags.All.ToList(); float off = 0f; var told = new List<string>();
        async Task<CastleYard> Up(int from = 0, bool hard = false)
        {
            told.Clear(); off += 300f; var r = CastleYard.Raise(_main, new Vector3(-37000f - off, 600f, -9000f), P); r.Tell = told.Add;
            await Frames(6); P.ClearCrouch(); P.Health.Heal(999f); P.TeleportTo(r.W(CastleYard.StartAt + Vector3.Up * 0.06f), 0f); await Frames(4); r.Begin(hard, from); return r;
        }
        async Task Gone(CastleYard r) { foreach (var f in r.Foes) if (IsInstanceValid(f.E)) f.E.QueueFree(); r.QueueFree(); await Frames(3); }
        async Task<bool> Until(float s, System.Func<bool> done) { for (int i = 0; i < 60 * s && !done(); i++) { P.Health.Heal(999f); await Frames(1); } return done(); }
        void Stand(CastleYard r, Vector3 at) => P.TeleportTo(r.W(at + Vector3.Up * 0.06f), 0f);
        async Task Use(CastleYard r) { r.DebugUse = true; await Frames(3); }
        async Task Hold(CastleYard r, int s, int w) { Stand(r, r.Standards[s].At + new Vector3(0f, 0f, 0.6f)); await Use(r); Stand(r, r.Ways[w].In); await Use(r); }

        // ---- a standard in the gate: the fires tell, the knights shut it, nothing gets in
        {
            var r = await Up(); Stand(r, r.Standards[0].At); await Use(r); bool took = r.Carried == r.Standards[0]; Stand(r, r.Standards[1].At); await Use(r); bool one = r.Carried == null && r.Standards[1].Holds == null && !r.Standards[1].Carried;
            Stand(r, r.Standards[0].At); await Use(r); bool warn = await Until(8f, () => r.Ways[0].Warn > 0f) && r.Ways[1].Warn <= 0f; Stand(r, r.Ways[0].In); await Use(r); bool held = await Until(5f, () => r.Held(r.Ways[0])); Stand(r, new(0f, 0f, 9f));
            bool stopped = await Until(12f, () => told.Contains(StoryDraft.YardShut)); bool round = await Until(14f, () => r.WentRound > 0) && r.Foes.All(f => !f.Round || f.By != r.Ways[0]); bool in3 = await Until(20f, () => r.Foes.Where(f => f.Round && IsInstanceValid(f.E) && !f.E.Health.IsDead).All(f => f.In)); bool dead = !r.Foes.Any(f => f.In && f.By == r.Ways[0]);
            Check(took && one && warn && held && stopped && round && in3 && dead, "castleyard standard: the fires sink at the gate first, and a standard planted there shuts it: whoever is left goes round to a way that is open", $"took={took} one={one} warn={warn} held={held} stopped={stopped} round={r.WentRound} in3={in3} dead={dead} in={r.GotIn} wall={r.AtTheWall}", tag); await Gone(r);
        }
        // ---- nobody there: they come in; and the way back shut behind them
        {
            var r = await Up(); Stand(r, new(0f, 0f, 9f)); bool inside = await Until(20f, () => r.GotIn == 3); await Hold(r, 0, 0); Stand(r, new(0f, 0f, 9f)); bool cut = await Until(6f, () => r.CutOff > 0);
            Check(inside && cut && told.Contains(StoryDraft.YardCutOff), "castleyard: hunters whose way back is shut behind them stop and look for it", $"in={r.GotIn} cut={r.CutOff}", tag); await Gone(r);
            r = await Up(0, true); bool four = await Until(16f, () => r.Foes.Count == 4); await Gone(r); Check(four, "castleyard: whoever asked for the worst street gets one hunter more", $"n={r.Foes.Count}", tag);
        }
        // ---- the Warden comes where nobody holds, breaks a line that is in his way for good, and is the end of it
        {
            var r = await Up(2); await Hold(r, 0, 0); await Hold(r, 1, 1); Stand(r, new(0f, 0f, 9f)); bool open = r.Open == r.Ways[2]; await Until(40f, () => { foreach (var f in r.Standing.Where(f => !f.Boss && f.In).ToList()) f.E.Health.Damage(1e6f, null); return r.Boss != null; }); bool came = r.Boss?.By == r.Ways[2]; bool stood = r.Standards.All(s => !s.Fallen);
            bool enters = await Until(10f, () => r.Boss.In); r.Throw(r.Standards[0]); bool fell = r.Standards[0].Fallen && !r.Held(r.Ways[0]); Stand(r, r.Standards[0].At); await Use(r); bool again = r.Carried == r.Standards[0]; r.Boss.E.Health.Damage(1e6f, null); await Frames(4);
            Check(open && came && stood && enters, "castleyard Warden: he comes by the way that nobody holds", $"open={open} came={came} stood={stood} enters={enters}", tag);
            Check(fell && again && r.Won, "castleyard: a standard thrown down can be taken up again, and the yard is won with the Warden", $"fell={fell} again={again} won={r.Won}", tag); await Gone(r);
        }
        Check(Campaign.HasSetPiece(Campaign.CastleTalk) && Encounters.Get(Campaign.CastleFight) != null, "castleyard: the first bell plays after the Listener's words", "not wired", tag);
        StoryFlags.Load(kept); ReleaseAll(); P.Health.Heal(999f); P.TeleportTo(new Vector3(0f, 0.1f, 8f), 0f); await Frames(4);
    }
}
