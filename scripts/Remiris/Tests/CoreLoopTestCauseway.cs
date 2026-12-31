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

/// <summary>12/31, the causeway in Wade's thread (Levels/Causeway.cs, Story/CampaignCauseway.cs). Tag: causeway.</summary>
public partial class CoreLoopTest
{
    async Task CausewayTests()
    {
        const string tag = "causeway";
        ReleaseAll(); var kept = StoryFlags.All.ToList(); float off = 0f; var told = new List<string>();
        async Task<Causeway> Up()
        {
            told.Clear(); off += 300f; var r = Causeway.Raise(_main, new Vector3(-25000f - off, 600f, -9000f), P); r.Tell = told.Add;
            await Frames(6); P.ClearCrouch(); P.Health.Heal(999f); P.TeleportTo(r.W(Causeway.StartAt + Vector3.Up * 0.06f), 0f); await Frames(4); r.Begin(); return r;
        }
        async Task Gone(Causeway r) { foreach (var e in new[] { r.Hulk, r.Paviser }) if (e != null && IsInstanceValid(e)) e.QueueFree(); r.QueueFree(); await Frames(3); }
        async Task<bool> Until(float s, System.Func<bool> done) { for (int i = 0; i < 60 * s && !done(); i++) { P.Health.Heal(999f); await Frames(1); } return done(); }
        void Stand(Causeway r, Vector3 at) => P.TeleportTo(r.W(at + Vector3.Up * 0.06f), 0f);

        // ---- the span: it carries a Hulk that walks, and breaks under one that is sent running from the far side
        {
            var r = await Up(); bool over = await Until(14f, () => r.HulkUp && r.L(r.Hulk).Z > Causeway.SpanZ + 4f); bool whole = !r.SpanDown && r.Orders == 0;
            Stand(r, new(0f, 0f, -3f)); bool broke = await Until(14f, () => r.SpanDown); float php = r.Paviser.Health.Current; bool gape = r.Gaping; r.Paviser.Health.Damage(10f, P); gape &= php - r.Paviser.Health.Current > 6f; bool ordered = r.Orders >= 1 && told.Contains(StoryDraft.CauseOrder); await Until(1.5f, () => false);
            bool held = r.HulkHeld && r.L(r.Hulk).Y < -1.5f; Stand(r, new(1.4f, 0f, Causeway.SpanZ)); await Frames(20); bool beam = r.L(P).Y > -0.3f;
            Check(over && whole && broke && gape && ordered && held && beam, "causeway span: it carries a Hulk that walks, breaks under one that runs, the Paviser's shield goes down, and it leaves a beam a person can cross", $"over={over} whole={whole} broke={broke} gape={gape} orders={r.Orders} held={held} at={(r.HulkUp ? r.L(r.Hulk).Snapped(0.1f) : default)} beam={beam}", tag);
            // the water holds him; empty, he walks out
            Stand(r, new(9.5f, 0f, 19.2f)); for (int i = 0; i < 3; i++) { r.DebugUse = true; await Until(1.1f, () => false); } bool empty = await Until(6f, () => r.Water < 0.01f); bool outAgain = await Until(25f, () => !r.InPond && r.L(r.Hulk).Y > -0.4f);
            Check(empty && r.Turns == 0 && outAgain, "causeway wheel: three turns empty the pond, and the Hulk nothing holds walks out", $"empty={empty} turns={r.Turns} out={outAgain} at={r.L(r.Hulk).Snapped(0.1f)}", tag); await Gone(r);
        }
        // ---- the Paviser: a wall from the road, he hears a splash, he sees nothing on the dry bed, and then his back is open
        {
            var r = await Up(); r.Hulk.QueueFree(); await Frames(3); bool aware = await Until(3f, () => r.Aware); var pv = r.Paviser;
            Stand(r, new(9f, Causeway.Bed, -9f)); await Until(Constants.CauseLose + 1.5f, () => false); bool heard = r.Aware;
            for (int i = 0; i < 3; i++) { r.Turn(); await Until(1.1f, () => false); } bool lost = await Until(9f, () => !r.Aware) && told.Contains(StoryDraft.CauseLostYou); await Frames(30); bool road = -pv.GlobalBasis.Z.Z * 1f > 0.8f || pv.Forward.Z > 0.8f;
            Stand(r, new(0f, 0f, -14.6f)); await Until(1f, () => false); bool still = !r.Aware; float hp = pv.Health.Current; pv.Health.Damage(10f, P); float took = hp - pv.Health.Current; await Frames(3); bool turned = r.Aware; 
            Stand(r, new(0f, 0f, -4f)); await Until(1.5f, () => false); hp = pv.Health.Current; pv.Health.Damage(10f, P); float front = hp - pv.Health.Current;
            Check(aware && heard && lost && road && still && took > 20f && turned && front < 4f, "causeway Paviser: he hears a splash, loses you on the dry bed, looks back at the road, and his back is open until the first blow", $"aware={aware} heard={heard} lost={lost} road={road} still={still} back={took:0.0} turned={turned} front={front:0.0}", tag);
            pv.Health.Damage(1e6f, null); bool won = await Until(2f, () => r.Won); Stand(r, Causeway.SeatAt + new Vector3(0f, 0f, -1.3f)); await Frames(3); r.DebugUse = true; await Frames(3); Check(won && r.Seen, "causeway: with nobody left at the gate the seat can be looked at", $"won={won} seen={r.Seen}", tag); await Gone(r);
        }
        // ---- the Hulk comes off the road after a player who stands to one side of it (a chain post used to stop him)
        {
            var r = await Up(); Stand(r, new(9.7f, 0f, 18.7f)); bool came = await Until(14f, () => (r.L(r.Hulk) - r.L(P)).Length() < 4f); Check(came, "causeway: the Hulk comes off the road after a player at the wheel", $"at={r.L(r.Hulk).Snapped(0.1f)}", tag); await Gone(r);
        }
        // ---- Volt in the water: whoever stands in it, the player too
        {
            var r = await Up(); await Until(14f, () => r.L(r.Hulk).Z > Causeway.SpanZ + 4f); Stand(r, new(0f, 0f, -3f)); bool held = await Until(14f, () => r.HulkHeld); r.Cast(Polarity.Thermal, r.W(new(8f, Causeway.Bed, 0f))); bool fire = r.HulkUp;
            Stand(r, new(8f, Causeway.Bed, 3f)); await Frames(20); P.Health.SetCurrent(P.Health.MaxHealth); float hp = P.Health.Current; r.Cast(Polarity.Electrostatic, r.W(new(8f, Causeway.Bed, 0f))); await Frames(2); bool both = !r.HulkUp && P.Health.Current < hp;
            Check(held && fire && both, "causeway water: Volt runs through it to the Hulk and to a player who stands in it", $"held={held} fire={fire} both={both} hp={hp:0}->{P.Health.Current:0}", tag); await Gone(r);
        }
        // ---- the glimpse: Wade on the seat for a few seconds, silent, and gone afterwards with the player's own view back
        {
            var r = await Up(); r.GlimpseBegin(); await Frames(3); bool on = r.Glimpsing && r.Sitting.GetMeta("who").AsString() == "Wade Merrick" && GetViewport().GetCamera3D()?.Name == "Glimpse"; int n = 0; while (r.GlimpseTick(1f / 60f) && n < 2000) { n++; await Frames(1); }
            r.GlimpseEnd(); await Frames(3); bool gone = !r.Glimpsing && r.GetNodeOrNull("WadeSeated") == null && GetViewport().GetCamera3D() == P.Cam.Camera;
            Check(on && gone && n > 200 && told.Count(t => t.Contains("Wade")) == 0, "causeway glimpse: Wade is seen on his seat for a few seconds, without a word, and is gone after it", $"on={on} gone={gone} frames={n}", tag); await Gone(r);
        }
        // ---- the talks: Katrina asks first, Wade has no line and isn't there to talk to, and the answer keeps its three ways
        {
            var errs = new List<string>(); var all = new[] { Campaign.WadeAsk, Campaign.WadeSeat, Campaign.WadeTalk }.Select(t => Dialogue.Load(t, errs)).ToList();
            bool silent = all.All(t => t != null && t.Nodes.Values.All(n => n.Who != "Wade")); var ends = all[2]?.Nodes["end_of_thread"].Options.Count ?? 0;
            Check(errs.Count == 0 && silent && ends == 3 && Campaign.HasSetPiece(Campaign.WadeTalk), "causeway talks: they load, Wade says nothing, and the answer to Katrina keeps its three ways", $"{string.Join(";", errs)} silent={silent} ends={ends}", tag);
        }
        StoryFlags.Load(kept); ReleaseAll(); P.Health.Heal(999f); P.TeleportTo(new Vector3(0f, 0.1f, 8f), 0f); await Frames(4);
    }
}
