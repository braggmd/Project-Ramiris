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

/// <summary>12/30: the jobs' rules (Levels/BreakInRules.cs), the street duels (Levels/StreetDuels.cs) and what they leave behind
/// in the streets. Tag: jobs. The ways in and out of the buildings themselves are walked under tag breakin.</summary>
public partial class CoreLoopTest
{
    async Task JobsTests()
    {
        ReleaseAll();
        var kept = StoryFlags.All.ToList(); int purse = Purse.Marks;
        StoryFlags.Clear();
        var floor = new CsgBox3D { Name = "JobsFloor", Size = new Vector3(110f, 1f, 110f), UseCollision = true };
        var yard = new Node3D { Name = "JobsYard" }; _main.AddChild(yard); yard.AddChild(floor);
        var c = new Vector3(6000f, 300f, 4000f); floor.GlobalPosition = c + Vector3.Down * 0.5f;
        BreakIn Up(string id) { var d = BreakIn.Get(id); return BreakIn.Build(yard, d, c - d.At); }
        async Task Put(BreakIn b, Vector3 local) { P.ClearCrouch(); P.TeleportTo(b.W(local) + Vector3.Up * 0.06f, 0f); await Frames(2); }
        async Task<bool> Until(System.Func<bool> ok, float seconds) { for (int i = 0; i < seconds * 60f; i++) { if (ok()) return true; P.Health.Heal(999f); await Frames(1); } return ok(); }
        void See(BreakIn b) { foreach (var e in b.Foes) if (IsInstanceValid(e) && e != b.Beast) e.AlertTo(P.GlobalPosition); }
        async Task Down_(BreakIn b) { b.End(); b.QueueFree(); await Frames(3); }

        // ---- the bell
        {
            var b = Up("weigh_house"); var told = new List<string>(); b.Tell = told.Add; await Frames(4);
            var (mesh, _, _) = AiNav.BakeAround(yard, b.GlobalPosition, Constants.BreakInNavHalf); await Frames(6);   // in the city the world level bakes it
            b.Begin(P); await Put(b, new Vector3(-7.4f, 0f, -6f)); See(b);
            bool ran = await Until(() => b.Runner != null, 12f); var from = b.Runner != null ? b.ToLocal(b.Runner.GlobalPosition) : Vector3.Zero; string way = ""; bool rang = await Until(() => { if (b.Runner != null && Engine.GetPhysicsFrames() % 60 == 0) way += $" {b.Foes.IndexOf(b.Runner)}@{b.ToLocal(b.Runner.GlobalPosition).Snapped(0.1f)}"; return b.RungBy == "guard"; }, 14f), squad = await Until(() => b.Squad.Count == 3 && b.Squad.Any(BreakIn.Hunts), 10f);
            Check(ran && rang && squad && told.Contains(StoryDraft.BellRunner) && told.Contains(StoryDraft.BellRung), "jobs bell: seen, one guard runs for it, and once it rings the squad comes for the player", $"ran={ran} rang={rang} squad={b.Squad.Count} hunting={b.Squad.Count(BreakIn.Hunts)} by='{b.RungBy}' from={from.Snapped(0.1f)} way={way}", "jobs");
            b.End(); await Frames(2);

            b.Begin(P); await Put(b, new Vector3(-7.4f, 0f, -6f)); See(b);
            await Until(() => b.Runner != null, 12f);
            var r = b.Runner; r?.Health.Damage(1f, P); await Frames(3);
            Check(r != null && b.Runner == null && b.RunnersStopped == 1 && b.RungBy == "", "jobs bell: a blow stops the one who runs for it", $"runner={r != null} stopped={b.RunnersStopped} rung='{b.RungBy}'", "jobs");
            b.End(); await Frames(2);

            b.Begin(P); foreach (var e in b.Foes) e.Freeze_(true);
            await Put(b, new Vector3(5.4f, 0f, -1f));
            b.DebugUse = true; b.Tick(Constants.BellCutHold * 0.5f); bool half = !b.RopeCut;
            b.DebugUse = true; b.Tick(Constants.BellCutHold * 0.6f); bool cut = b.RopeCut;
            foreach (var e in b.Foes) e.Freeze_(false);
            await Put(b, new Vector3(-7.4f, 0f, -6f)); See(b);
            bool later = await Until(() => b.Runner != null || b.RungBy != "", 7f);
            Check(half && cut && !later, "jobs bell: its rope can be cut by hand, and then nobody runs for it", $"half={half} cut={cut} after={later}", "jobs");
            b.End(); await Frames(2);

            b.Begin(P); await Put(b, new Vector3(5.4f, 4.5f, -1f)); await Frames(8);
            b.DebugBlade = true; b.Tick(0.016f);
            int looking = b.Foes.Count(e => e.State is AiState.Search or AiState.Suspicious);
            bool street = await Until(() => b.Squad.Count == 3, 8f); await Frames(30);
            Check(b.RungBy == "player" && looking >= 3 && street && !b.Squad.Any(BreakIn.Hunts), "jobs bell: struck by a player nobody has seen, it turns every head inside and brings the squad to an empty street", $"by={b.RungBy} looking={looking}/{b.D.Foes.Count} squad={b.Squad.Count} hunting={b.Squad.Count(BreakIn.Hunts)}", "jobs");
            mesh.QueueFree(); await Down_(b);
        }

        // ---- the coat
        {
            var b = Up("dye_yard"); await Frames(4);
            b.Begin(P); await Put(b, BreakIn.Get("dye_yard").Coats[0] + new Vector3(0.6f, 0f, 0f));
            b.DebugUse = true; b.Tick(0.016f); bool on = b.Coated;
            foreach (var e in b.Foes) e.Freeze_(false);
            var hand = b.Foes.First(e => !e.HasMeta("knows")); var post = b.ToLocal(hand.GlobalPosition);
            await Put(b, post + new Vector3(-1.4f, 0f, -3.4f));   // right under the gate hand's nose
            await Until(() => b.Seen, 3f); bool fooled = !b.Seen && b.Coated;
            foreach (var e in b.Foes) if (!e.HasMeta("knows")) e.Freeze_(true);
            var boss = b.Foes.First(e => e.HasMeta("knows"));
            boss.Freeze_(true); await Frames(2);
            P.TeleportTo(boss.GlobalPosition + boss.Forward * 3f + Vector3.Up * 0.06f, 0f); await Frames(2); boss.Freeze_(false);
            bool known = await Until(() => BreakIn.Hunts(boss), 6f); await Frames(3);
            Check(on && fooled && known && !b.Coated, "jobs coat: an upright stranger in a grey coat is nobody to the hands, a foreman close by knows better, and then the coat is spoilt", $"on={on} fooled={fooled} known={known} coat={b.Coated}", "jobs");
            b.End(); await Frames(2);
            b.Begin(P); foreach (var e in b.Foes) e.Freeze_(true);
            var body = b.ToLocal(b.Foes[0].GlobalPosition); b.Foes[0].Health.Damage(9999f, P); await Frames(3);
            await Put(b, body + new Vector3(0.5f, 0f, 0f)); b.DebugUse = true; b.Tick(0.016f);
            Check(b.Coated, "jobs coat: somebody who went down leaves one", $"coat={b.Coated}", "jobs");
            await Down_(b);
        }

        // ---- the pen
        {
            var b = Up("pens"); await Frames(4);
            b.Begin(P); var beast = b.Beast; bool chained = beast != null && beast.Blind && !b.Foes.Contains(beast);
            foreach (var e in b.Foes) e.Freeze_(true);
            var bar = b.Barriers.First(x => x.Def.Id == "cage");
            await Put(b, bar.Def.At with { Y = 0f } + new Vector3(0f, 0f, -1.2f)); b.DebugUse = true; b.Tick(bar.Def.Hold + 0.1f); b.Tick(0.016f);
            foreach (var e in b.Foes) e.Freeze_(false);
            await Put(b, new Vector3(0f, 0f, -44f));   // the player is off down the street: the raiders are nearest
            float before = b.Foes.Where(e => e != beast).Sum(e => e.Health.Current);
            bool rammed = await Until(() => beast.RampageHits > 0, 25f);
            Check(chained && b.BeastLoose && rammed && b.Foes.Where(e => e != beast && IsInstanceValid(e)).Sum(e => e.Health.Current) < before, "jobs pen: with the bar lifted the raiders' own Hulk goes through the raiders", $"chained={chained} loose={b.BeastLoose} hits={beast.RampageHits} beast {b.ToLocal(beast.GlobalPosition).Snapped(0.1f)} {beast.State}, raiders {string.Join(" ", b.Foes.Where(e => e != beast && IsInstanceValid(e)).Select(e => b.ToLocal(e.GlobalPosition).Snapped(0.1f) + ":" + e.State))} health {before:0} -> {b.Foes.Where(e => e != beast && IsInstanceValid(e)).Sum(e => e.Health.Current):0}", "jobs");
            await Down_(b);
        }

        // ---- the Counting house: what it borrows, the wired shelf, and getting out
        {
            var b = Up("tally_house"); await Frames(4);
            b.Begin(P); int full = b.Foes.Count; bool kennel = b.Beast != null, faces = b.Foes.Any(e => e.HasMeta("knows"));
            foreach (var e in b.Foes) e.Freeze_(true);
            await Put(b, b.D.Goal); b.DebugUse = true; for (int i = 0; i < 4; i++) b.Tick(0.016f);
            bool wakes = b.Reached && b.RungBy == "wakes" && b.BeastLoose && !b.Finished;
            bool squad = await Until(() => b.Squad.Count == 4, 8f);
            await Put(b, new Vector3(0f, 0f, -b.D.Half.Y - Constants.JobClearOut - 1f)); bool outside = b.Finished;
            Check(wakes && squad && outside, "jobs tally: lifting it rings the bell, the kennel opens and the squad comes; it counts once the player is clear", $"wakes={wakes} squad={b.Squad.Count} out={outside} by={b.RungBy} loose={b.BeastLoose}", "jobs");
            b.End(); await Frames(2);
            foreach (var id in new[] { "weigh_house", "dye_yard", "pens" }) StoryFlags.Set($"breakin.{id}.done");
            b.Begin(P); int bare = b.Foes.Count; bool none = b.Beast == null && !b.Foes.Any(e => e.HasMeta("knows"));
            foreach (var e in b.Foes) e.Freeze_(true);
            await Put(b, b.D.Goal); b.DebugUse = true; b.Tick(0.016f); b.Tick(0.016f);
            bool alone = !await Until(() => b.Squad.Count > 0, 8f);
            Check(kennel && faces && full == bare + 2 && none && alone && !b.BeastLoose, "jobs tally: each of the three houses robbed first takes its share away: the squad, the foremen, the Hulk", $"foes {full} -> {bare} kennel={kennel} faces={faces} none={none} squad={b.Squad.Count}", "jobs");
            b.End(); await Frames(2);
            StoryFlags.Clear();
            b.Begin(P); foreach (var e in b.Foes) e.Freeze_(true);
            await Put(b, b.D.Bell.Ropes[0] + new Vector3(0.8f, 0f, -0.8f)); b.DebugUse = true; b.Tick(Constants.BellCutHold + 0.1f);
            await Put(b, b.D.Goal); b.DebugUse = true; b.Tick(0.016f); b.Tick(0.016f);
            Check(b.RopeCut && b.Reached && b.RungBy == "" && !b.BeastLoose, "jobs tally: with the rope cut first the wire pulls at nothing and the kennel stays shut", $"cut={b.RopeCut} reached={b.Reached} by='{b.RungBy}' loose={b.BeastLoose}", "jobs");
            await Down_(b);
        }

        // ---- the street duels
        {
            StoryFlags.Clear();
            var told = new List<string>();
            var s = StreetDuels.Attach(_main, c, P, (def, tag, at, yaw, loop) => EnemyAI.Spawn(_main, def, at, yaw, loop, tag), null);
            s.Tell = told.Add; s.SetPhysicsProcess(false);
            foreach (var site in s.Sites) site.At = new Vector3(0f, 0.05f, 0f);
            async Task<StreetDuels.Site> Stand(int i) { foreach (var o in s.Sites) o.At = new Vector3(o == s.Sites[i] ? 0f : 900f, 0.05f, 0f); P.ClearCrouch(); P.TeleportTo(c + new Vector3(0f, 0.06f, 20f), 0f); await Frames(2); s.Tick(0.016f); await Frames(4); return s.Sites[i]; }
            async Task Call(StreetDuels.Site x) { P.TeleportTo(x.Fighters[0].GlobalPosition + new Vector3(0f, 0.05f, 2.6f), 0f); await Frames(2); s.DebugUse = true; s.Tick(0.016f); }
            var hale = await Stand(0);
            bool calm = hale.Now == StreetDuels.Phase.Waiting && hale.Watchers.Count == 3 && hale.All.All(e => e.Blind) && hale.Fighters[0].HasPosture;
            await Call(hale); await Frames(30); s.Tick(0.016f);
            bool one = hale.Now == StreetDuels.Phase.Duel && hale.Fighters.All(BreakIn.Hunts) && hale.Watchers.All(e => e.Blind && !BreakIn.Hunts(e));
            Check(calm && one, "jobs duel: called out, the named fighter comes alone and the crew holds", $"calm={calm} one={one} now={hale.Now} fighter={hale.Fighters[0].State}", "jobs");
            hale.Fighters[0].Health.Damage(60f, P);
            P.TeleportTo(c + new Vector3(0f, 0.06f, hale.Ring + Constants.DuelVoidPast + 3f), 0f); await Frames(2); s.Tick(0.016f);
            Check(hale.Now == StreetDuels.Phase.Waiting && hale.Fighters[0].Health.Current >= hale.Fighters[0].Health.MaxHealth && !hale.Won, "jobs duel: walking away settles nothing, and the fighter is whole again", $"now={hale.Now} health={hale.Fighters[0].Health.Current:0}/{hale.Fighters[0].Health.MaxHealth:0}", "jobs");
            await Call(hale); hale.Watchers[0].Health.Damage(5f, P); bool slip = hale.Now == StreetDuels.Phase.Duel && told.Last() == StoryDraft.DuelSlip;
            for (int i = 0; i < Constants.DuelCrewStrikes; i++) { await Frames(70); hale.Watchers[0].Health.Damage(5f, P); }
            Check(slip && hale.Now == StreetDuels.Phase.Brawl, "jobs duel: a slip against the crew is shouted at, and blow after blow brings them in", $"slip={slip} now={hale.Now}", "jobs");
            P.TeleportTo(c + new Vector3(0f, 0.06f, Constants.DuelSleep + 5f), 0f); s.Tick(0.016f); hale = await Stand(0);
            int had = Purse.Marks;
            await Call(hale); hale.Fighters[0].Health.Damage(99999f, P); s.Tick(0.016f);
            Check(hale.Won && hale.Now == StreetDuels.Phase.Over && Purse.Marks >= had + hale.Purse && hale.Watchers.All(e => e.Blind), "jobs duel: won, the crew pays what was bet and lets the player go", $"won={hale.Won} paid={Purse.Marks - had}", "jobs");
            var old = await Stand(1);
            old.Fighters[0].Health.Damage(5f, P); s.Tick(0.016f); await Frames(4);
            bool all = old.Now == StreetDuels.Phase.Brawl && old.All.All(e => !e.Blind);
            foreach (var e in old.All.ToList()) e.Health.Damage(99999f, P);
            s.Tick(0.016f);
            Check(all && !old.Won && old.Now == StreetDuels.Phase.Over, "jobs duel: a blow before the call brings the whole crew, and no name comes of it", $"all={all} won={old.Won} now={old.Now}", "jobs");
            foreach (int i in new[] { 1, 2 }) { P.TeleportTo(c + new Vector3(0f, 0.06f, Constants.DuelSleep + 5f), 0f); s.Tick(0.016f); var x = await Stand(i); await Call(x); foreach (var e in x.Fighters.ToList()) e.Health.Damage(99999f, P); s.Tick(0.016f); }
            Check(StoryFlags.Has(StreetDuels.Mastered) && told.Last().Contains(StoryDraft.DuelMastered), "jobs duel: all three beaten, and word goes round", $"mastered={StoryFlags.Has(StreetDuels.Mastered)} sites={string.Join(",", s.Sites.Select(x => x.Won))}", "jobs");
            s.QueueFree(); await Frames(2);
        }

        // ---- the data hangs together: every borrowed strength and every pack that goes for good names something that can be done
        {
            var real = BreakIn.All.Where(d => d.Job).Select(d => $"breakin.{d.Id}.done").Append(StreetDuels.Mastered).Append("ch3.book.pinned").Append("ch3.book.flame").ToHashSet();
            using var doc = System.Text.Json.JsonDocument.Parse(FileAccess.GetFileAsString(StreetDangers.DataPath));
            var gone = doc.RootElement.GetProperty("packs").EnumerateArray().Where(p => p.TryGetProperty("goneWith", out _)).Select(p => p.GetProperty("goneWith").GetString()).ToList();
            var unless = BreakIn.All.SelectMany(d => d.Foes.Select(f => f.Unless).Append(d.Bell?.Unless ?? "").Append(d.Pen?.Unless ?? "")).Where(u => u.Length > 0).Distinct().ToList();
            string act = QuestLog.Act; if (!QuestLog.Loaded) QuestLog.Load(new List<string>());
            StoryFlags.Clear(); QuestLog.Act = "1"; QuestLog.Refresh(); string a = QuestLog.State("q_tally_house");
            StoryFlags.Set("breakin.pens.done"); QuestLog.Refresh(); string b = QuestLog.State("q_tally_house");
            StoryFlags.Set("breakin.tally_house.done"); QuestLog.Refresh(); string e = QuestLog.State("q_tally_house");
            QuestLog.Act = act;
            var said = BreakIn.All.Where(d => d.Job).SelectMany(d => new[] { d.Go, d.Hint, StoryDraft.JobWon(d.Id), d.GoalText, d.Take }).ToList();
            // 12/31: the ways in, as the goal line says them, fit the line and stand where the words say (seen from the street); the spoken hints agree
            var lines = BreakIn.All.Select(d => StoryDraft.WaysIn(d.Ways.Select(w => StoryDraft.WayIn(w.Id, BreakIn.SideOf(d, w))).ToList())).ToList();
            var stood = new BreakIn(); AddChild(stood); stood.GlobalRotation = new Vector3(0f, 0.7f, 0f); var look = stood.GlobalBasis.Z; bool plusXLeft = look.Cross(Vector3.Up).Dot(stood.GlobalBasis.X) < 0f; stood.QueueFree();
            string Hint(string id) => BreakIn.Get(id)?.Hint ?? "";
            Check(plusXLeft && lines.All(x => x.Length <= Constants.JournalGoalMaxChars) && lines.Distinct().Count() >= 6 && Hint("vein_warehouse").Contains("crates on the left") && Hint("vein_tally").Contains("drain on the right") && Enumerable.Range(1, 4).All(n => StoryDraft.JobsLeft(n).Length <= Constants.JournalGoalMaxChars),
                "jobs goal lines: outside a house they name its ways in, on the side the player sees them, and fit the line", string.Join(" | ", lines.Select(x => $"{x.Length}:{x}")) + $" left={plusXLeft}", "jobs");
            var talked = Deeds.Validate();
            bool pins = BreakIn.All.Where(d => d.Job).All(d => WorldMap.Resolve(d.Id) is { place: true });
            Check(gone.Count >= 4 && gone.All(real.Contains) && unless.Count == 3 && unless.All(real.Contains) && a != "active" && b == "active" && e == "done" && said.Distinct().Count() == said.Count && pins && talked.Count == 0 && Deeds.Kinds.ContainsKey("duel_won"),
                "jobs data: what each house lends and which packs go for good all name something the player can do, every house has its own words and a place on the map, and the quest opens at the first", $"gone={string.Join(",", gone)} unless={string.Join(",", unless)} quest={a},{b},{e} words={said.Distinct().Count()}/{said.Count} pins={pins} deeds={string.Join("; ", talked)}", "jobs");
        }
        yard.QueueFree();
        StoryFlags.Load(kept); WorldState.Set(Purse.MoneyKey, purse);
        P.Health.Heal(999f); ReleaseAll();
        await Frames(2);
    }
}
