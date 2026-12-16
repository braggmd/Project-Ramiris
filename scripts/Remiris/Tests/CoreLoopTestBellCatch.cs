using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Levels;
using Remiris.Shared;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>12/16 playtest bots: a Thrum cast at a Bellwright bell must stop on it while it leans and while it rings
    /// (the answer window), so each bell keeps a still catch body; only the copper box leans. Tag: bellcatch.</summary>
    async Task BellCatchTests()
    {
        const string tag = "bellcatch";
        var origin = new Vector3(4600f, 0f, -4600f);   // far from every other test's floor
        var thrum = Blockout.Build(this, "thrum", origin, null, spawnFoes: false);
        await Frames(3);
        var ta = thrum.Arena;
        var bells = ta.Pieces.Where(p => p.Kind == "bell").Select(p => p.At).ToList();
        var space = thrum.GetWorld3D().DirectSpaceState;
        string Cast(Vector3 bell)
        {
            var mid = bell + Vector3.Up * Constants.BellAimUp;
            var away = (bell - origin) with { Y = 0f };
            var from = mid + (away.LengthSquared() > 0.01f ? away.Normalized() : Vector3.Back) * 4f + Vector3.Down * 2f;
            var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(from, mid + (mid - from).Normalized() * 2f));
            return hit.Count > 0 && hit["collider"].AsGodotObject() is Node n ? n.Name.ToString() : "";
        }
        bool leanOk = true, ringOk = true, stillOk = true; string rep = "";
        for (int b = 0; b < bells.Count; b++)
        {
            ta.StartPattern(new[] { b });
            int guard = 0;
            while (ta.Leaning != b && guard++ < 60) ta.Step(1f / 60f);
            await Frames(2);
            string onLean = Cast(bells[b]);
            guard = 0;
            while (ta.Ringing != b && guard++ < 60) ta.Step(1f / 60f);
            await Frames(2);
            string onRing = Cast(bells[b]);
            var body = thrum.FindChild($"Bell_{b + 1}_Catch", true, false) as StaticBody3D;
            leanOk &= onLean == $"Bell_{b + 1}_Catch";
            ringOk &= onRing == $"Bell_{b + 1}_Catch";
            stillOk &= body != null && body.Rotation.IsZeroApprox();
            rep += $"{b}: lean '{onLean}' ring '{onRing}'; ";
            for (int i = 0; i < 90; i++) ta.Step(1f / 60f);
        }
        Check(bells.Count == 3 && leanOk && ringOk && stillOk, "Thrum Keeper: a cast stops on a bell while it leans and while it rings",
            $"{bells.Count} bells; {rep}still={stillOk}", tag);
        thrum.QueueFree(); await Frames(2);

        // ---- in the story Thrum is sealed until its labyrinth gives it: the singing tree takes a hum with the hands, and
        // the tree's gift (power.thrum) holds Thrum from there on, so the Bellwright's bells can be answered
        var flags = Remiris.Core.StoryFlags.All.ToList(); bool gating = Remiris.Story.Labyrinths.Gating;
        Remiris.Core.StoryFlags.ClearPrefix("power.thrum"); Remiris.Core.StoryFlags.ClearPrefix("labyrinth.thrum");
        Remiris.Story.Labyrinths.Gating = true;
        bool sealedBefore = !Remiris.Story.Labyrinths.Holds(Polarity.Resonant);
        var t = Blockout.Build(this, "thrum", origin + new Vector3(300f, 0f, 0f), null, spawnFoes: false);
        await Frames(3);
        var tk = (ThrumKit)t.Kit;
        var r = t.Data.AllRooms.First(x => x.Objects.Any(o => o.Id == "t1_tree"));
        tk.Feet = t.World(r, r.Objects.First(o => o.Id == "t1_tree").Pos) + Vector3.Back;
        ThrumKit.HeldOverride = false; for (int i = 0; i < 40; i++) tk.Step(0.1f);
        bool idleNo = !tk.Answered;
        ThrumKit.HeldOverride = true; for (int i = 0; i < 25; i++) tk.Step(0.1f);
        ThrumKit.HeldOverride = null;
        bool answered = tk.Answered && Remiris.Core.StoryFlags.Has("power.thrum");
        bool heldAfter = Remiris.Story.Labyrinths.Holds(Polarity.Resonant);
        Remiris.Story.Labyrinths.Gating = gating; Remiris.Core.StoryFlags.Load(flags);
        t.QueueFree(); await Frames(2);
        Check(sealedBefore && idleNo && answered && heldAfter, "Story Thrum: the singing tree answers a hum with the hands while Thrum is sealed, and its gift holds Thrum for the Bellwright",
            $"sealed={sealedBefore} idle={idleNo} answered={answered} held={heldAfter}", tag);
    }
}
