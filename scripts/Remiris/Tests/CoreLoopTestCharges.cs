using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>12/30: the people and things a fight is about keeping whole (Story/Charges.cs). Tag: charges.</summary>
public partial class CoreLoopTest
{
    async Task ChargeTests()
    {
        ReleaseAll();
        P.Health.SetCurrent(P.Health.MaxHealth); P.Health.GodMode = true;
        Encounters.Reset();
        bool lift = Remiris.Debugging.TestRoom.Live is { } room && IsInstanceValid(room) && room.IsPhysicsProcessing();
        if (lift) Remiris.Debugging.TestRoom.Live.SetPhysicsProcess(false);
        EncounterStage st = null;
        async Task Done()
        {
            if (st != null && IsInstanceValid(st)) { foreach (var e in st.Spawned) if (IsInstanceValid(e)) e.QueueFree(); st.QueueFree(); }
            foreach (var c in GetTree().Root.FindChildren("*", "", true, false).OfType<Charges>()) c.QueueFree();
            st = null; await Frames(3);
        }
        var home = new Vector3(30f, 0.05f, -55f);
        int marks0 = Remiris.Systems.Purse.Marks;
        try
        {
            // ---- no fight names something to keep that nothing is written for
            var errs = new List<string>(); Charges.Load(errs);
            var words = Encounters.Ids().Select(Encounters.Get).Where(d => d != null).SelectMany(d => d.Variants.Select(v => v.Protect).Append(d.Protect))
                .Concat(Remiris.Systems.RoadEvents.All.Values.Select(e => e.Protect)).Where(w => !string.IsNullOrEmpty(w) && w != ShelfWatch.Protects).Distinct().ToList();
            var bare = words.Where(w => !Charges.Rows.ContainsKey(w)).ToList();
            Check(errs.Count == 0 && words.Count >= 25 && bare.Count == 0, "charges every fight and road event that names somebody to protect has them written down", $"words={words.Count} bare={string.Join(",", bare)} errs={string.Join(" | ", errs)}", "charges");

            // ---- each of them really stands there: a body on the floor near the middle, with something to see
            await Place(home, 0f, 8);
            var wrong = new List<string>();
            foreach (var row in Charges.Rows.Values)
            {
                StoryFlags.Clear("ws.infected");
                var c = Charges.Raise(_main, "enc_test", row.Id, home, P, () => new List<EnemyAI>(), () => false);
                await Frame();
                bool ok = c != null && c.All.Count == row.N && c.Kept == 100 && c.All.All(o => IsInstanceValid(o.Body) && Mathf.Abs(o.Body.GlobalPosition.Y - home.Y) < 0.4f && new Vector2(o.Body.GlobalPosition.X - home.X, o.Body.GlobalPosition.Z - home.Z).Length() < 9f);
                bool seen = row.Look == "scene" || c != null && c.All.All(o => o.Borrowed || o.Look.FindChildren("*", "MeshInstance3D", true, false).Count > 0);
                if (!ok || !seen) wrong.Add($"{row.Id}(n={c?.All.Count} seen={seen})");
                c?.QueueFree(); await Frame();
            }
            Check(wrong.Count == 0, "charges each of them stands on the floor by the fight, with a body to see", $"rows={Charges.Rows.Count} wrong={string.Join(" ", wrong)}", "charges");

            // ---- Saiya's cart: a raider goes for it, a blow ends that, left alone it is hit, and the fight is lost with it
            {
                st = EncounterStage.Begin(_main, "enc_1_11", home, P); await Frames(4);
                var k = st.Kept; foreach (var e in st.Spawned) e.BlowScale = 0f;
                for (int i = 0; i < 600 && k != null && k.Raider == null; i++) await Frame();
                var first = k?.Raider; bool ran = first?.Errand != null;
                first?.Health.Damage(1f, P); await Frames(2);
                bool off = k != null && k.Raider == null && k.DrivenOff == 1 && k.Kept == 100;
                for (int i = 0; i < 1500 && k != null && k.Blows < 2; i++) await Frame();
                bool hit = k != null && k.Blows >= 2 && k.Kept < 100 && !st.Ended;
                Check(k != null && ran && off && hit, "charges enc_1_11: a raider leaves the fight for Saiya's cart, a blow drives him off, and left alone he damages it", $"ran={ran} off={off} blows={k?.Blows} kept={k?.Kept} ended={st.Ended}", "charges");
                k.Hurt(k.All[0], 999f); await Frames(3);
                Check(k.Lost && st.Outcome == "lost" && !StoryFlags.Has("encounter.enc_1_11.kept_whole"), "charges enc_1_11: the fight is lost with the cart", $"lost={k.Lost} outcome={st.Outcome}", "charges");
                await Done();
            }
            // ---- won with it whole: counted, thanked, trusted
            {
                Encounters.Reset(); int m = Remiris.Systems.Purse.Marks, t = Remiris.Systems.CompanionRules.Track("saiya", "lantern");
                st = EncounterStage.Begin(_main, "enc_1_11", home, P); await Frames(4);
                var k = st.Kept; k.Hurt(k.All[0], 20f);
                foreach (var e in st.Spawned) e.Health.Damage(99999f, P);
                for (int i = 0; i < 10 && !st.Ended; i++) await Frame();
                int paid = Remiris.Systems.Purse.Marks - m, trust = Remiris.Systems.CompanionRules.Track("saiya", "lantern") - t;
                await Frames(3);
                Check(st.Outcome == "won" && WorldState.GetInt("encounter.enc_1_11.kept") == 80 && StoryFlags.Has("encounter.enc_1_11.kept_whole") && paid >= Charges.Rows["saiya_cart"].Marks && trust == Constants.ChargeTrust && IsInstanceValid(k) && k.GetParent() == st.GetParent(),
                    "charges enc_1_11: what is left is counted, Saiya's thanks and trust follow, and the cart stays in sight a moment", $"outcome={st.Outcome} kept={WorldState.GetInt("encounter.enc_1_11.kept")} paid={paid} trust={trust}", "charges");
                Remiris.Systems.CompanionRules.AddTrack("saiya", "lantern", -trust);
                await Done();
            }
            // ---- a fight won by putting the foes down goes on without them; people turn to stone
            {
                Encounters.Reset();
                st = EncounterStage.Begin(_main, "enc_3_10", home, P); await Frames(4);
                var k = st.Kept; var body = k.All[0].Body;
                foreach (var o in k.All.ToList()) k.Hurt(o, 999f);
                await Frames(3);
                Check(k.Lost && !st.Ended && Petrify.IsStone(body), "charges enc_3_10: captives who fall turn to stone, and that fight goes on", $"lost={k.Lost} ended={st.Ended} stone={Petrify.IsStone(body)}", "charges");
                await Done();
            }
            // ---- nobody to stand in front of once the street was burned with them inside; the variant's word counts
            {
                WorldState.Set("infected", "burned_with");
                var none = Charges.Raise(_main, "enc_4_04", "civilians", home, P, () => new List<EnemyAI>(), () => false);
                WorldState.Set("infected", "cleansed");
                var some = Charges.Raise(_main, "enc_4_04", "civilians", home, P, () => new List<EnemyAI>(), () => false);
                bool plain = Charges.WordOf(Encounters.Get("enc_3_04")) == "";
                bool had = StoryFlags.Has("lirael.wound_healed"); StoryFlags.Set("lirael.wound_healed");
                bool healed = Charges.WordOf(Encounters.Get("enc_3_04")) == "lirael";
                if (!had) StoryFlags.Clear("lirael.wound_healed");
                Check(none == null && some != null && plain && healed, "charges a choice that leaves nobody to save leaves them out, and one that adds somebody brings them in", $"burned={(none == null ? "none" : "there")} cleansed={some != null} plain={plain} healed={healed}", "charges");
                WorldState.Set("infected", ""); await Done();
            }
            // ---- later talks remember: every fight that names somebody has a line for each way it went, and says it
            {
                var silent = new List<string>(); int lines = 0;
                var talks = Dialogue.Ids().Select(id => Dialogue.Load(id, new List<string>())).Where(t => t != null).ToList();
                foreach (var d in Encounters.All.Values)
                {
                    if (d.Protect.Length == 0 && !d.Variants.Any(v => v.Protect.Length > 0)) continue;
                    string w = $"encounter.{d.Id}.kept_whole", h = $"encounter.{d.Id}.kept_hurt";
                    var node = talks.SelectMany(t => t.Nodes.Values).FirstOrDefault(n => n.Alts.Any(a => a.Need.Contains(w)) && n.Alts.Any(a => a.Need.Contains(h)));
                    if (node == null) { silent.Add(d.Id); continue; }
                    var said = new HashSet<string>();
                    foreach (int kept in new[] { 100, 55, 0 }) { Charges.Remember(d.Id, kept, kept == 0); said.Add(Dialogue.LineNow(node)); }
                    if (said.Count != 3) silent.Add(d.Id + ":" + node.Id);
                    lines++;
                    foreach (var f in new[] { "whole", "hurt", "lost" }) StoryFlags.Clear($"encounter.{d.Id}.kept_{f}");
                }
                Check(silent.Count == 0 && lines >= 27, "charges every fight that names somebody is remembered later: one line for whole, one for badly hurt, one between", $"lines={lines} silent=[{string.Join(", ", silent)}]", "charges");
            }
            // ---- 12/31: the Mender's digs, a fight the campaign builds by hand: the captives stand in it and the talk after it knows
            {
                await Done(); var saved = StoryFlags.All.ToList(); bool lock0 = P.CutsceneLock, god0 = Remiris.Shared.DebugSettings.GodmodePreset; Campaign c = null; Charges k = null; bool raided = false; int stood = 0; string line = "";
                try
                {
                    StoryFlags.Clear(); QuestLog.Reset(); c = Campaign.Begin(GetTree().CurrentScene, P, "quest:q_main_sc_2_10");
                    for (int i = 0; i < 6000 && k == null; i++) { if (c.Ui != null && c.Ui.CardOpen) c.Ui.Choice = 0; await Frames(1); if (c.Fighting) k = GetTree().Root.FindChildren("*", "", true, false).OfType<Charges>().FirstOrDefault(); else if (i % 30 == 29) c.DebugComplete(); }
                    stood = k?.Standing.Count() ?? 0;
                    for (int i = 0; i < 1200 && k != null && k.Raider == null; i++) await Frames(1);
                    raided = k?.Raider != null;
                    foreach (var e in c.Enemies.Where(IsInstanceValid).ToList()) e.Health.Damage(1e6f);
                    for (int i = 0; i < 300 && !StoryFlags.Has("encounter.enc_2_10.kept_whole"); i++) await Frames(1);
                    line = Dialogue.LineNow(Dialogue.Load("a2_mender_sickbed", new List<string>()).Nodes["lab"]);
                }
                finally { if (c != null && IsInstanceValid(c)) c.Shutdown(); }
                bool whole = StoryFlags.Has("encounter.enc_2_10.kept_whole"); await Frames(3);
                Remiris.Systems.QuestCampaign.Stop(); QuestLog.Reset(); StoryFlags.Load(saved); P.CutsceneLock = lock0; Remiris.Shared.DebugSettings.GodmodePreset = god0; P.Health.GodMode = true;
                Check(stood == 2 && raided && whole && line.StartsWith("The captives are already on the stair"), "charges the Mender's digs: two captives stand in the fight, one of the flock goes for them, and the talk after it knows they came through", $"stood={stood} raided={raided} whole={whole} line={line[..System.Math.Min(40, line.Length)]}", "charges");
            }
            // ---- the two fights the scouts' road had hidden
            {
                Encounters.Reset(); if (!QuestLog.Loaded) QuestLog.Load(new List<string>());
                bool k3 = Campaign.RouteEncounters("q_main_sc_3_03", "after").Any(d => d.Id == "enc_3_03"), l3 = Campaign.RouteEncounters("q_main_sc_3_04", "after").Any(d => d.Id == "enc_3_04");
                Check(k3 && l3, "charges Kaelin's grove and the Wound play their own fights after the scouts on the road", $"grove={k3} wound={l3}", "charges");
            }
        }
        finally
        {
            await Done();
            if (Remiris.Systems.Purse.Marks > marks0) Remiris.Systems.Purse.Pay(Remiris.Systems.Purse.Marks - marks0, "test");
            if (lift && Remiris.Debugging.TestRoom.Live is { } back && IsInstanceValid(back)) back.SetPhysicsProcess(true);
            P.Health.GodMode = false; Encounters.Reset();
        }
    }
}
