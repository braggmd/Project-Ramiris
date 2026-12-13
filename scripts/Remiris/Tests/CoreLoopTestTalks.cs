using System.Collections.Generic;
using System.Threading.Tasks;
using Remiris.Levels;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task MissingTalkTests()
    {
        var errs = new List<string>();
        var stair = Remiris.Story.Dialogue.Load("pro_stair", errs);
        var walk = new Remiris.Story.Dialogue.Session(stair);
        for (int i = 0; i < 8 && !walk.Done; i++) walk.Choose(0);
        bool stairEnds = errs.Count == 0 && walk.Done && walk.Path.Contains("steady");
        var gateScript = Remiris.Story.Dialogue.Load("pro_lockdown_gate", errs);
        var gateWalk = new Remiris.Story.Dialogue.Session(gateScript);
        // 12/03: the gate lines (Oriid 11/18) play in the stair cutscene's shots 8 to 10; the gate card closes the night.
        // 12/13 dialogue overhaul: the guard's two lines are one paragraph on one card now
        bool gateMid = !gateWalk.Done && gateWalk.Line.Contains("clean cloth");
        bool gateLast = !gateWalk.Done && gateWalk.Current != null && gateWalk.Current.Next.Length == 0 && gateWalk.Line.Contains("city is shut");
        gateWalk.Choose(0);
        var stairCs = Remiris.Story.Cutscene.Load("cs_p_citadel_stair", errs);
        bool guardShots = stairCs != null && stairCs.Shots.Count == 10 && stairCs.Shots[7].Line.Contains("bleeding")
                          && stairCs.Shots[8].Line.StartsWith("Give 'em here") && stairCs.Shots[9].Who == "Gate Guard";
        bool gateEnds = gateMid && gateLast && gateWalk.Done && guardShots;
        var want = new Dictionary<string, (string who, string line)>
        {
            ["pro_run_crowd"] = ("Woman in the crowd", "Leave the cart! Leave it!"),
            ["pro_run_east"] = ("King's Guard", "To the Citadel! Everyone west, up the hill to the Citadel stair! Small ones first! Go!"),   // 12/13: one paragraph
            ["pro_lamp_row_lit"] = ("Guard on a balcony", "Into the dark, child! Get off the lit side!"),
            ["pro_grab_free"] = ("Voice at a window", "Go on! Don't stop now!"),
            ["pro_spare_wait"] = ("Cult runner", "Please. Before the others come back for the bags."),
            ["pro_spare_lift"] = ("Cult runner", "Nearly. Nearly."),
            ["pro_bell_miss"] = ("Stall keeper", "That's three. The bell's very grateful to you. So am I."),
        };
        int loaded = 0;
        foreach (var kv in want)
        {
            var d = Remiris.Story.Dialogue.Load(kv.Key, errs);
            if (d != null && d.Nodes.TryGetValue(d.Start, out var n) && n.Who == kv.Value.who && n.Line == kv.Value.line) loaded++;
        }
        var home = P.GlobalPosition;
        float yaw = P.GlobalRotation.Y;
        var fest = Blockout.Build(this, "festival", new Godot.Vector3(4000f, 40f, 4000f), P, false);
        await Frames(2);
        var c = fest.Course;
        c.PlayTalks = true;
        int posted = 0;
        foreach (var kv in want)
        {
            c.Bark(kv.Key);
            string expect = kv.Value.who == "Narration" ? kv.Value.line : kv.Value.who + ": " + kv.Value.line;
            if (P.LastMessage == expect) posted++;
        }
        string kept = P.LastMessage;
        c.PlayTalks = false;
        c.Bark("pro_run_crowd");
        bool campaignSilent = P.LastMessage == kept;
        fest.QueueFree();
        await Frames(2);
        var fest2 = Blockout.Build(this, "festival", new Godot.Vector3(4200f, 40f, 4200f), P, false);
        await Frames(2);
        var g = fest2.Course;
        g.PlayTalks = true;
        g.Step(g.W(236f, -75f, 2.2f), 0.2f, false);
        bool cardUp = g.Talk != null && g.Talk.Running && (g.Talk.Session?.Line ?? "").Contains("clean cloth") && !g.Done;
        g.Talk.Through();
        bool cardEndsRun = cardUp && g.Done && !g.Talk.Running;
        fest2.QueueFree();
        if (P.ChildMode) P.SetChildMode(false);
        P.CutsceneLock = false;
        P.TeleportTo(home, yaw);
        await Frames(2);
        Check(stairEnds && gateEnds && loaded == want.Count && posted == want.Count && campaignSilent && cardEndsRun,
            "a card with no next ends, the eight course talks load, barks post on the free course and stay silent when talks are off, and the gate card plays before the run ends",
            $"stair={stairEnds} gate={gateEnds} loaded={loaded} posted={posted} silent={campaignSilent} card={cardEndsRun} errs={errs.Count}", "levels");
    }
}
