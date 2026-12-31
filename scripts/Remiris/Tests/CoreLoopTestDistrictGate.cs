using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Ground = Remiris.Levels.DistrictGate.Ground;

namespace Remiris.Tests;

/// <summary>12/31, the four district gates (Levels/DistrictGate.cs, Story/CampaignDistrictGate.cs). Tag: districtgate.</summary>
public partial class CoreLoopTest
{
    async Task DistrictGateTests()
    {
        const string tag = "districtgate";
        ReleaseAll(); var kept = StoryFlags.All.ToList(); float off = 0f; var told = new List<string>();
        async Task<DistrictGate> Up(Ground g, int from = 0, float gate = 1f)
        {
            told.Clear(); off += 300f; var r = DistrictGate.Raise(_main, new Vector3(-41000f - off, 600f, -9000f), P, g); r.Tell = told.Add;
            await Frames(6); P.ClearCrouch(); P.Health.Heal(999f); P.TeleportTo(r.W(new(6.5f, 0.06f, 10f)), 0f); await Frames(4); r.Begin(from, gate); return r;
        }
        async Task Gone(DistrictGate r) { foreach (var f in r.Foes) if (IsInstanceValid(f.E)) f.E.QueueFree(); r.QueueFree(); await Frames(3); }
        async Task<bool> Until(float s, System.Func<bool> done) { for (int i = 0; i < 60 * s && !done(); i++) { P.Health.Heal(999f); await Frames(1); } return done(); }
        void Stand(DistrictGate r, Vector3 at) => P.TeleportTo(r.W(at + Vector3.Up * 0.06f), 0f);
        bool OnIt(DistrictGate r) => r.Standing.Any() && r.Standing.All(f => DistrictGate.On(r.L(f.E)));

        // ---- the gate, and what they look at
        {
            var r = await Up(Ground.Lake); bool blind = await Until(16f, () => r.Standing.Any(f => r.L(f.E).Z > 0f)) && r.Standing.All(f => !f.Loose); bool hit = await Until(12f, () => r.Gate < 1f); Stand(r, new(0f, 0f, 8f)); var one = r.Standing.First(); one.E.Health.Damage(3f, P); await Frames(2); bool turns = one.Loose && r.Standing.Count(f => f.Loose) <= 2; Stand(r, new(6.5f, 0f, -30f)); await Gone(r);
            r = await Up(Ground.Lake, 0, 0.08f); bool broke = await Until(30f, () => r.Broken); await Frames(3); bool all = r.Standing.All(f => f.Loose); r.DebugEnd(); await Frames(4);
            Stand(r, new(-3f, 0f, 11.4f)); await Frames(4); bool lies = r.BadgePiece is { Taken: false }; if (lies) r.BadgePiece.DebugUse = true; await Frames(3); bool took = lies && r.BadgePiece.Taken && EndingSpots.Carried("guard_officers"); Remiris.Systems.Items.Take(TokenPiece.Badges); Check(took, "districtgate: the fallen officers' badges can be taken off the gate post when the fight is over, and they fit the iron ring", $"lies={lies} took={took}", tag);
            Check(blind && hit && turns, "districtgate: beasts run for the gate and look at nothing else until they are struck", $"blind={blind} hit={hit} turns={turns}", tag);
            Check(broke && all && r.Won, "districtgate: a gate that falls turns them on the player and the fight is still won", $"broke={broke} all={all} won={r.Won}", tag); await Gone(r);
        }
        // ---- the ground, by hand and by its own power, at each gate
        foreach (var g in new[] { Ground.Lake, Ground.Mountains, Ground.Plains, Ground.River })
        {
            var r = await Up(g); r.Cast(Polarity.Kinetic, r.W(new(0f, 0f, -12f))); bool other = r.Used == 0; if (g == Ground.Mountains) await Until(20f, () => r.Standing.Any(f => r.L(f.E).Z > DistrictGate.A - 3f)); else await Until(20f, () => OnIt(r)); if (g == Ground.Plains) r.DebugWind(true);
            Stand(r, DistrictGate.PostAt); r.DebugUse = true; await Frames(3); bool used = r.Used == 1; bool caught = await Until(3f, () => r.Caught > 0); bool hurt = r.Foes.Where(f => f.Took).All(f => !IsInstanceValid(f.E) || f.E.Health.IsDead || f.E.Health.Current < f.E.Health.MaxHealth * 0.4f); bool again = r.Use(); await Gone(r);
            r = await Up(g); r.Cast(r.Answers, r.W(new(0f, 0f, -12f))); bool power = r.Used == 1; await Gone(r);
            Check(other && used && caught && hurt && !again && power, $"districtgate {g}: the ground takes whoever is on it, by the post or by {Elements.Table[r.Answers].DisplayName}", $"other={other} used={used} caught={caught} hurt={hurt} again={again} power={power}", tag);
        }
        // ---- what is different
        {
            var r = await Up(Ground.Lake); r.Use(); bool back = await Until(32f, () => r.Ready); Stand(r, new(3f, 0f, -12f)); float hp = P.Health.Current; r.Use(); await Frames(8); bool self = P.Health.Current < hp - 5f; await Gone(r); Check(back && self, "districtgate Lake: the cable can be used again once it is wound up, and it doesn't ask who stands there", $"back={back} self={self}", tag);
            r = await Up(Ground.Mountains, 1); await Until(2f, () => false); r.Use(); await Until(9f, () => r.Standing.Any()); bool waits = await Until(8f, () => r.Standing.Any() && r.L(r.Standing.First().E).Z > DistrictGate.A - 2f); await Until(1f, () => false); bool held = r.Wait > 0f ? r.Standing.All(f => f.Loose || r.L(f.E).Z < DistrictGate.A + 0.5f) : waits; bool on = await Until(14f, () => r.Standing.Any(f => r.L(f.E).Z > DistrictGate.B)); await Gone(r); Check(held && on, "districtgate Mountains: the choked pass keeps them waiting for a while", $"held={held} on={on}", tag);
            r = await Up(Ground.Plains); r.DebugWind(false); r.Use(); await Until(1f, () => false); bool home = r.CameHome && r.Gate < 0.7f; bool turnsW = await Until(12f, () => r.WindOut); await Gone(r); Check(home && turnsW, "districtgate Plains: a fire lit against the wind comes home to the gate, and the wind turns", $"home={home} turns={turnsW}", tag);
            r = await Up(Ground.River); r.Use(); await Until(1f, () => false); await Until(20f, () => OnIt(r)); var f0 = r.Standing.First(); float z0 = r.L(f0.E).Z; await Until(1f, () => false); float pace = r.L(f0.E).Z - z0; await Gone(r); Check(pace > 0.3f && pace < Constants.DGateRun * 0.7f, "districtgate River: with the bridge down they have to wade", $"pace={pace:0.0}", tag);
        }
        StoryFlags.Clear("ch5.price.ahead"); var got = new List<Ground>(); foreach (var a in new[] { "poor", "route", "sold" }) { WorldState.Set("shield_first", a); got.Add(Campaign.DGateFor()); } StoryFlags.Set("ch5.price.ahead"); got.Add(Campaign.DGateFor()); WorldState.Set("shield_first", "");
        Check(got.Distinct().Count() == 4 && Campaign.HasSetPiece(Campaign.DGateTalk) && got.All(g => Encounters.Get("enc_4_02_" + g.ToString().ToLowerInvariant()) != null), "districtgate: each answer to Aldric leads to another gate", string.Join(",", got), tag);
        StoryFlags.Load(kept); ReleaseAll(); P.Health.Heal(999f); P.TeleportTo(new Vector3(0f, 0.1f, 8f), 0f); await Frames(4);
    }
}
