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

/// <summary>combat 12/04: the Keeper fights for all seven powers on their daises. Tag: keepers4.</summary>
public partial class CoreLoopTest
{
    async Task Keepers4Tests()
    {
        ReleaseAll();
        var origin = new Vector3(620f, 0f, 620f);
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 6);

        // ---- every labyrinth's dais: placed behind the Keeper, sigil dark until the Keeper wakes, out when it falls
        var rep = new List<string>();
        int good = 0;
        foreach (var id in new[] { "pyre", "hoarfrost", "volt", "aqua", "thrum", "draw", "dawnlight" })
        {
            var lv = Blockout.Build(this, id, origin, null, spawnFoes: false);
            await Frames(3);
            var a = lv.Arena;
            if (a == null) { rep.Add(id + ":noarena"); lv.QueueFree(); await Frames(2); continue; }
            var (spot, _) = lv.KeeperSpot;
            if (id != "draw") a.PlaceDais(spot, spot + lv.GlobalBasis.Z * 10f);
            var d = a.Dais;
            bool placed = d != null && IsInstanceValid(d);
            bool art = placed && d.GetNodeOrNull("Look") != null;
            bool dark0 = placed && !KeeperDais.Lit(d);
            a.Wake(); bool lit = KeeperDais.Lit(d);
            a.Fell(); bool cleared = !KeeperDais.Lit(d);
            bool clear = placed && (id == "draw" || (d.GlobalPosition with { Y = 0 }).DistanceTo(spot with { Y = 0 }) > 6.4f * Constants.KeeperDaisScale);
            if (placed && dark0 && lit && cleared && clear) good++;
            rep.Add($"{id}:{(art ? "art" : "grey")}/{dark0}/{lit}/{cleared}/{clear}");
            lv.QueueFree(); await Frames(2);
        }
        Check(good == 7, "keepers4 All seven Keepers have their dais behind them: its sigil lights when the Keeper wakes and goes out when it falls",
            string.Join(" ", rep), "keepers4");

        // ---- the Cinder Warden fights on the hall's six braziers, not a second ring
        {
            var lv = Blockout.Build(this, "pyre", origin, null, spawnFoes: false);
            await Frames(3);
            var a = lv.Arena;
            var errs = new List<string>();
            var data = BossData.Load("keeper_cinder_warden", errs);
            var (spot, _) = lv.KeeperSpot;
            var body = EnemyAI.Spawn(_main, data.Body, spot, 0f);
            await Frames(3); body.Freeze_(true);
            var run = BossRunner.Attach(body, data, P, _ => true);
            var f = PyreFight.Attach(a, run);
            await Frames(2);
            var spots = a.Pieces.Where(p => p.Kind == "brazier").Select(p => p.At).ToList();
            bool one = run.Braziers.Count == spots.Count && spots.Count == 6
                && run.Braziers.Select((b, i) => b.GlobalPosition.DistanceTo(spots[i]) < 0.1f).All(x => x)
                && Brazier.All.Count(b => b.GetParent() == body.GetParent()) == 6;
            run.Braziers[0].Set(false); f.Step();
            bool bladeOut = !a.Burning[0] && a.LitCount == 5;
            a.Hit(Polarity.Thermal, spots[0]); f.Step();
            bool castLit = a.Burning[0] && run.Braziers[0].Lit && run.Lit == 6;
            Check(f != null && one && bladeOut && castLit, "keepers4 The Cinder Warden's braziers are the hall's six: a blade puts one out in both, and a Pyre cast relights it for the Warden",
                $"count={run.Braziers.Count}/{spots.Count} one={one} out={bladeOut} relit={castLit}", "keepers4");
            body.QueueFree(); lv.QueueFree(); await Frames(3);
        }

        // ---- the Rime Bride: with the lantern carried, each move is named as its wind-up starts
        {
            var lv = Blockout.Build(this, "hoarfrost", origin, null, spawnFoes: false);
            await Frames(3);
            var errs = new List<string>();
            var data = BossData.Load("keeper_rime_bride", errs);
            var body = EnemyAI.Spawn(_main, data.Body, P.GlobalPosition + Vector3.Forward * 6f, 0f);
            await Frames(3); body.Freeze_(true);
            var run = BossRunner.Attach(body, data, P, _ => true);
            await Frames(3);
            var f = RimeFight.Attach(lv.Arena, run);
            bool carry = false; f.Lantern = () => carry;
            run.Moves.DebugStart("ice_lance");
            for (int i = 0; i < 10; i++) { f.Step(); await Frame(); }
            int without = f.Shown;
            for (int i = 0; i < 300 && run.Moves.Now != BossMoves.Step.Idle; i++) await Frame();
            carry = true;
            run.Moves.DebugStart("frost_veil");
            for (int i = 0; i < 10; i++) { f.Step(); await Frame(); }
            Check(without == 0 && f.Shown == 1 && f.LastShown.Length > 0, "keepers4 The lantern rule: carrying Edda's lantern, the Rime Bride's next move is named over her as it winds up",
                $"without={without} shown={f.Shown} last={f.LastShown}", "keepers4");
            body.QueueFree(); lv.QueueFree(); await Frames(3);
        }

        // ---- the Last Listener: the room pulls you off the stool; holding on keeps you, letting go ends the talk early
        {
            StoryFlags.ClearPrefix("labyrinth.draw"); StoryFlags.Clear("draw_listener_left_early");
            var lv = Blockout.Build(this, "draw", origin, null, spawnFoes: false);
            await Frames(3);
            var a = lv.Arena;
            bool hold = true; a.HeldOverride = () => hold;
            a.Sit(); a.Pick(0);   // listen to all of it
            bool litSitting = KeeperDais.Lit(a.Dais);
            for (int i = 0; i < 10; i++) a.Step(0.5f);
            bool held = a.Sitting && a.Slide == 0f;
            hold = false;
            a.Step(1f); float s1 = a.Slide;
            hold = true; a.Step(1f); bool back = a.Slide < s1;
            a.Pick(0); a.Pick(0); a.Pick(0); a.Pick(0); a.Pick(0); a.Pick(0);
            hold = false;
            float before = a.Slide; a.Step(1f); float fast = a.Slide - before;
            for (int i = 0; i < 40 && a.Sitting; i++) a.Step(0.5f);
            bool left = !a.Sitting && StoryFlags.Has("draw_listener_left_early") && StoryFlags.Has("labyrinth.draw.keeper") && !KeeperDais.Lit(a.Dais);
            Check(litSitting && held && s1 > 0.1f && back && fast > s1 && left,
                "keepers4 The Last Listener's room pulls you off the stool, harder each chapter: holding on keeps you seated, letting go too long ends her story early",
                $"lit={litSitting} held={held} slide={s1:0.00} back={back} later={fast:0.00} left={left} chapter={a.Chapter}", "keepers4");
            StoryFlags.ClearPrefix("labyrinth.draw"); StoryFlags.Clear("draw_listener_left_early");
            lv.QueueFree(); await Frames(2);
        }
    }
}
