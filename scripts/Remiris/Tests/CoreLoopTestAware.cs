using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.UI;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>12/29 stealth and awareness (AI/EnemyAIAwareness.cs, Story/StoryAwareness.cs, tag aware): foes that start
/// unwarned, can be crept up on, lose the player, search and give up; story fights that open on watch or can be slipped.</summary>
public partial class CoreLoopTest
{
    async Task AwareTests()
    {
        const string T = "aware";
        ReleaseAll();
        bool weatherWas = Weather.Active; Weather.Active = false;
        var room = Remiris.Debugging.TestRoom.Live;
        bool roomWas = room != null && IsInstanceValid(room) && room.IsPhysicsProcessing();
        if (roomWas) room.SetPhysicsProcess(false);
        bool godWas = P.Health.GodMode; P.Health.GodMode = true;
        var savedFlags = StoryFlags.All.Where(f => f.StartsWith("encounter.enc_1_06")).ToList();
        Perception.ResetLight(); StealthWorld.Reset();
        // its own floor, far from everything, with one wall to hide behind
        var origin = new Vector3(6000f, 200f, 6000f);
        var stage = new Node3D { Name = "AwareStage" }; _main.AddChild(stage); stage.GlobalPosition = origin;
        void Box(Vector3 at, Vector3 size)
        {
            var b = new StaticBody3D(); b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
            stage.AddChild(b); b.Position = at;
        }
        Box(new Vector3(0f, -0.5f, 0f), new Vector3(160f, 1f, 160f));
        Box(new Vector3(0f, 2f, 20f), new Vector3(14f, 4f, 1f));
        await Frames(4);
        var made = new List<EnemyAI>();
        EnemyAI Foe(string def, Vector3 at, float yaw, bool watch = true)
        {
            var e = EnemyAI.Spawn(stage, def, origin + at, yaw);
            if (watch) e.StandWatch(P, new[] { origin + at }, yaw);
            made.Add(e); return e;
        }
        async Task Clean() { foreach (var e in made) if (IsInstanceValid(e)) e.QueueFree(); made.Clear(); await Frames(3); }
        async Task Swing(EnemyAI e)
        {
            P.AimAt(e.GlobalPosition + Vector3.Up * 0.9f); P.Stamina.Refill();
            await Tap(InputActions.Attack); await Frames(40);
        }
        try
        {
            EquipHand(Remiris.Items.ItemDatabase.StreetCleaver, true); await Frames(3);   // earlier groups can leave a power on the attack hand
            // ---- creeping up: a crouch gets behind it, a walk is felt at its back
            await Place(origin + new Vector3(0f, 0.05f, 2.2f), 0f, 8);   // foe looks to -Z, the player stands behind it
            P.DebugCrouch(true); await Frames(12);
            var g = Foe("cultist", new Vector3(0f, 0f, 0.7f), 0f);
            await Frames(60);
            bool crept = g.Unaware && !g.Sense.Sees && g.Sense.Awareness < 0.3f;
            string creptAt = $"{g.State} aware={g.Sense.Awareness:0.00}";
            P.DebugCrouch(false); await Frames(60);
            bool felt = !g.Unaware || g.Sense.Awareness > 0.3f;
            Check(crept && felt, "aware a crouching player can stand close behind an unwarned foe; standing up there is noticed", $"crept={crept} ({creptAt}) felt={felt} ({g.State} {g.Sense.Awareness:0.00})", T);
            await Clean();

            // ---- ambush: fodder drops from behind, an elite is hurt and half broken, a foe that knows takes a plain blow
            await Place(origin + new Vector3(0f, 0.05f, 2.2f), 0f, 8);
            P.DebugCrouch(true); await Frames(10);
            var fod = Foe("thrall_pack", new Vector3(0f, 0f, 0.6f), 0f);
            await Frames(3); int kills0 = EnemyAI.AmbushKills; bool fodUnaware = fod.Unaware, sneaks = P.Movement.IsCrouching;
            await Swing(fod);
            bool dropped = !IsInstanceValid(fod) || fod.Health.IsDead;
            int kills = EnemyAI.AmbushKills - kills0;
            await Clean();
            await Place(origin + new Vector3(0f, 0.05f, 2.2f), 0f, 8);
            P.DebugCrouch(true); await Frames(10);
            var war = Foe("thrall_warden", new Vector3(0f, 0f, 0.5f), 0f);
            await Frames(3); bool warUnaware = war.Unaware; float hp0 = war.Health.Current; int a0 = EnemyAI.Ambushes;
            P.AimAt(war.GlobalPosition + Vector3.Up * 0.9f); P.Stamina.Refill();
            await Tap(InputActions.Attack);
            for (int i = 0; i < 40 && EnemyAI.Ambushes == a0; i++) await Frame();
            float post = war.Posture / war.PostureMax;
            bool elite = !war.Health.IsDead && war.Health.Current < hp0 && (post > 0.4f || war.PostureBroken);
            await Frames(10); bool knows = war.Hunting || war.State is AiState.Staggered;
            Check(dropped && kills == 1 && elite && knows, "aware an ambush drops an ordinary foe in one blow; an elite lives, badly shaken, and turns on the player",
                $"unaware={fodUnaware}/{warUnaware} crouch={sneaks} dropped={dropped} kills={kills} elite={elite} hp {hp0:0}->{war.Health.Current:0} posture={post:0.00} state={war.State}", T);
            await Clean();
            await Place(origin + new Vector3(0f, 0.05f, 2.0f), 0f, 8);
            P.DebugCrouch(false);
            var knowsYou = Foe("thrall_pack", new Vector3(0f, 0f, 0.4f), Mathf.Pi);
            knowsYou.Sense.Awareness = 1f; knowsYou.Enter(AiState.Chase); await Frames(2);
            int a1 = EnemyAI.Ambushes; await Swing(knowsYou);
            Check(EnemyAI.Ambushes == a1, "aware a foe already on the player takes an ordinary blow, not an ambush", $"ambushes={EnemyAI.Ambushes - a1}", T);
            await Clean();

            // ---- lose track: run behind the wall, stay quiet: it searches a few places, then goes back to its post
            foreach (var kind in new[] { "cultist", "thrall_hulk" })
            {
                await Place(origin + new Vector3(0f, 0.05f, 12f), 0f, 6);
                var h = Foe(kind, new Vector3(0f, 0f, 4f), Mathf.Pi);
                h.Sense.Awareness = 1f; h.Enter(AiState.Chase); await Frames(20);
                bool on = h.Hunting && h.Sense.Sees;
                await Place(origin + new Vector3(3f, 0.05f, 34f), 0f, 1); P.DebugCrouch(true);
                bool searched = false, home = false; float t = 0f; int pts = h.SweepPointsChecked;
                for (; t < 60f && !home; t += 1f / 60f) { await Frame(); searched |= h.State == AiState.Search; home = searched && h.State is AiState.Patrol or AiState.Idle; }
                bool back = Flat(h.GlobalPosition - (origin + new Vector3(0f, 0f, 4f))).Length() < 2.5f;
                Check(on && searched && home && back && h.SweepPointsChecked - pts >= 2 && h.TimesLost >= 1,
                    $"aware a {kind} that loses the player searches several places and goes back to its post",
                    $"on={on} searched={searched} home={home} in {t:0.0}s back={back} points={h.SweepPointsChecked - pts} lost={h.TimesLost} state={h.State}", T);
                P.DebugCrouch(false); await Clean();
            }

            // ---- on a roof: a search stays on it
            Box(new Vector3(60f, 5.75f, -60f), new Vector3(6f, 0.5f, 6f));
            await Place(origin + new Vector3(0f, 0.05f, 40f), 0f, 6); P.DebugCrouch(true);
            var up6 = new List<EnemyAI>();
            for (int i = 0; i < 4; i++) up6.Add(Foe("cultist", new Vector3(59f + i % 2 * 2f, 6.05f, -61f + i / 2 * 2f), 0f));
            await Frames(20);
            foreach (var e in up6) e.LookFor(origin + new Vector3(60f, 6f, -60f));
            int checked0 = up6.Sum(e => e.SweepPointsChecked);
            await Frames(900);
            Check(up6.All(e => e.GlobalPosition.Y > origin.Y + 5f) && up6.Sum(e => e.SweepPointsChecked) - checked0 >= 12, "aware foes searching a small roof never walk off its edge",
                $"heights={string.Join(" ", up6.Select(e => $"{e.GlobalPosition.Y - origin.Y:0.0}"))} points={up6.Sum(e => e.SweepPointsChecked) - checked0}", T);
            await Clean(); P.DebugCrouch(false);

            // ---- a new-moon street: a Hulk notices a player standing at 12 m, not one crouching there
            string clock0 = WorldState.Get("clock.minutes"); var forced0 = Weather.Forced;
            WorldState.Set("clock.minutes", 23 * 60); Weather.Active = true; Weather.Forced = WeatherKind.Clear;
            var noticed = new bool[2]; float nightNow = 1f;
            for (int low = 0; low < 2; low++)
            {
                await Place(origin + new Vector3(0f, 0.05f, -40f), 0f, 6); P.DebugCrouch(low == 1); await Frames(12);
                var hk = Foe("thrall_hulk", new Vector3(0f, 0f, -52f), Mathf.Pi);
                nightNow = Weather.SightMultAt(P.GlobalPosition);
                for (int i = 0; i < 480 && !noticed[low]; i++) { await Frame(); noticed[low] = hk.Hunting; }
                await Clean();
            }
            P.DebugCrouch(false); Weather.Active = false; Weather.Forced = forced0; WorldState.Set("clock.minutes", clock0);
            Check(noticed[0] && !noticed[1] && nightNow < 0.85f, "aware at night a Hulk notices a player standing 12 m off in the open, but not one who crouches there", $"standing={noticed[0]} crouching={noticed[1]} night={nightNow:0.00}", T);

            // ---- noise draws a cultist too; LoseTrack
            await Place(origin + new Vector3(0f, 0.05f, 40f), 0f, 6); P.DebugCrouch(true);
            var ear = Foe("cultist", new Vector3(0f, 0f, 0f), 0f);
            await Frames(3);
            int heard = WorldNoise.Emit(GetTree(), origin + new Vector3(8f, 0f, 0f), 10f, "rock");
            await Frames(90);
            float went = Flat(ear.GlobalPosition - origin).Length();
            ear.Sense.Awareness = 1f; ear.Enter(AiState.Chase); await Frames(2);
            bool cut = ear.LoseTrack() && ear.State == AiState.Search && ear.Sense.Awareness < 0.1f;
            Check(heard == 1 && went > 1f && cut, "aware a cultist walks over to a noise; LoseTrack makes a hunting foe forget the player", $"heard={heard} went={went:0.0} cut={cut}", T);
            await Clean(); P.DebugCrouch(false);

            // ---- the notice ring
            var arcs = new HudArcs(); arcs.Bind(P);
            var layer = new CanvasLayer(); layer.AddChild(arcs); stage.AddChild(layer);
            await Place(origin + new Vector3(0f, 0.05f, 12f), 0f, 6);
            var looker = Foe("cultist", new Vector3(0f, 0f, 0f), Mathf.Pi);
            float peak = 0f; bool before = false, mark = false;
            for (int i = 0; i < 240 && !mark; i++) { await Frame(); if (!looker.Hunting && arcs.NoticesNow == 1) { before = true; peak = Mathf.Max(peak, arcs.LastNotice); } mark = looker.SpottedT > 0f && arcs.NoticesNow == 1; }
            for (int i = 0; i < 70; i++) await Frame();
            Check(before && peak > 0.3f && mark && arcs.NoticesNow == 0, "aware the HUD shows a foe growing sure, the moment it sees the player, then nothing once the fight is on", $"before={before} peak={peak:0.00} mark={mark} after={arcs.NoticesNow}", T);
            layer.QueueFree(); await Clean();

            // ---- the data: every listed encounter exists; the watch rule
            var ids = Encounters.Ids().ToHashSet();
            var bad = StoryAwareness.Listed.Where(x => x.EndsWith('*') ? !ids.Any(i => i.StartsWith(x[..^1])) : !ids.Contains(x)).ToList();
            var slipBad = ids.Select(Encounters.Get).Where(d => StoryAwareness.CanSlip(d) && !StoryAwareness.Watches(d)).Select(d => d.Id).ToList();
            int watch = ids.Select(Encounters.Get).Count(StoryAwareness.Watches);
            bool rules = !StoryAwareness.Watches(Encounters.Get("enc_1_09")) && !StoryAwareness.Watches(Encounters.Get("enc_1_12")) && !StoryAwareness.Watches(Encounters.Get("enc_1_11")) && StoryAwareness.Watches(Encounters.Get("enc_1_06"));
            Check(bad.Count == 0 && slipBad.Count == 0 && rules && watch >= 30, "aware story fight openings: the list names real encounters; duels, spars, protect fights and sieges stay open",
                $"bad=[{string.Join(",", bad)}] slip without watch=[{string.Join(",", slipBad)}] rules={rules} watch={watch}", T);

            // ---- a watch opening on the stage: nobody comes; the way past wins; being seen turns it into a fight
            StoryFlags.ClearPrefix("encounter.enc_1_06");
            await Place(origin + new Vector3(0f, 0.05f, -60f), 0f, 6); P.DebugCrouch(true);
            var def = Encounters.Get("enc_1_06");
            var st = EncounterStage.BeginWatch(stage, def, origin + new Vector3(0f, 0f, -30f), P, origin + new Vector3(0f, 0f, 0f));
            await Frames(240);
            int up = st.Spawned.Count(e => IsInstanceValid(e) && !e.Health.IsDead);
            bool calm = !st.Hot && !st.Ended && up >= 2 && st.Spawned.All(e => e.Unaware);
            await Place(origin + new Vector3(0f, 0.05f, 1f), 0f, 1); P.DebugCrouch(true); await Frames(90);
            bool past = st.Ended && st.Slipped && st.Outcome == "won" && StoryFlags.Has("encounter.enc_1_06.slipped");
            Check(calm && past, "aware a story fight on watch leaves the player alone, and getting past it unhunted wins it", $"calm={calm} up={up} past={past} hot={st.Hot} outcome='{st.Outcome}'", T);
            foreach (var e in st.Spawned) if (IsInstanceValid(e)) e.QueueFree();
            st.QueueFree(); await Frames(3);
            StoryFlags.ClearPrefix("encounter.enc_1_06");
            P.DebugCrouch(false);
            await Place(origin + new Vector3(0f, 0.05f, -60f), 0f, 6);
            var st2 = EncounterStage.BeginWatch(stage, def, origin + new Vector3(0f, 0f, -30f), P);
            await Frames(10);
            await Place(origin + new Vector3(0f, 0.05f, -58f), Mathf.Pi, 4);   // faces the group and walks upright through it
            Input.ActionPress(InputActions.MoveForward);
            for (int i = 0; i < 600 && !st2.Hot; i++) await Frame();
            Input.ActionRelease(InputActions.MoveForward);
            bool seen = st2.Hot && st2.Spawned.Any(e => IsInstanceValid(e) && e.Hunting);
            Check(seen, "aware walking into the middle of a group on watch starts the fight", $"hot={st2.Hot} at={P.GlobalPosition - origin}", T);

            // ---- the lost fight never stalls: with nobody on an open player, a foe tries near them; a sneaking one is not given away
            var foes = st2.Spawned.Where(e => IsInstanceValid(e)).ToList();
            foreach (var e in foes) { e.Sense.Reset(); e.StandWatch(P, new[] { e.GlobalPosition }, e.Yaw); }
            await Place(origin + new Vector3(50f, 0.05f, 50f), 0f, 4);
            StoryAwareness.NewFight(P); int l0 = StoryAwareness.Leads;
            for (float t = 0; t < Constants.LostLeadEvery + 0.5f; t += 0.5f) StoryAwareness.Tick(foes, P, 0.5f);
            bool lead = StoryAwareness.Leads > l0 && foes.Any(e => e.State == AiState.Search && Flat(e.Sense.LastKnown - P.GlobalPosition).Length() <= Constants.LostLeadError + 0.1f);
            Check(lead, "aware a story fight that has lost an open player sends foes to look near them", $"leads={StoryAwareness.Leads - l0}", T);
            foreach (var e in foes) if (IsInstanceValid(e)) e.QueueFree();
            st2.QueueFree(); await Frames(3);
        }
        finally
        {
            await Clean();
            P.DebugCrouch(false); ReleaseAll();
            P.Health.GodMode = godWas; Weather.Active = weatherWas;
            StoryFlags.ClearPrefix("encounter.enc_1_06"); foreach (var f in savedFlags) StoryFlags.Set(f);
            StealthWorld.Reset(); stage.QueueFree();
            await Place(new Vector3(0f, 0.05f, 0f), 0f, 4);
            if (roomWas && IsInstanceValid(room)) room.SetPhysicsProcess(true);
        }
    }
}
