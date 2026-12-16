using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Levels;
using Remiris.Story;
using Remiris.Core;

namespace Remiris.Tests;

/// <summary>Festival scenes lane (12/11, Oriid's playtest): people you can talk to, Tam waits for his talk before he runs,
/// the speech is spoken by its stage (no card left up), foes freeze under a talk, ground under the whole course, and the
/// loading cover. Tag: festscenes.</summary>
public partial class CoreLoopTest
{
    async Task FestivalScenesTests()
    {
        const string tag = "festscenes";
        var was = WorldState.Get("origin");
        WorldState.Set("origin", "family");
        StoryFlags.ClearPrefix("fest."); StoryFlags.ClearPrefix("course.fest."); StoryFlags.Clear("scene.pro_speech");
        var at = new Vector3(0f, 300f, 4600f);
        var lv = Blockout.Build(this, "festival", at, null, spawnFoes: false);
        await Frames(3);
        var c = lv.Course;

        // ---- Tam stops and calls the race; he runs only once his talk is over, and calls the result at the stair
        var tam = c.Pieces["ring_friend"];
        var tamAt = tam.GlobalPosition;
        var entry = c.W(40f, 0f, 0.1f);
        c.Step(entry, 0.05f, false);
        bool waits = c.FriendWaits && c.Talk.Running && c.Talk.Id == "pro_ring_friend";
        for (int i = 0; i < 4; i++) c.Step(entry, 0.5f, false);
        bool held = tam.GlobalPosition.DistanceTo(tamAt) < 0.01f && c.TalkOpen;
        c.Talk.Through(0);   // "Run."
        bool ran0 = !c.FriendWaits && StoryFlags.Has("fest.raced") && !c.Talk.Running;
        for (int i = 0; i < 20; i++) c.Step(entry, 0.5f, false);
        bool arrived = c.FriendArrivedAt >= 0f && tam.GlobalPosition.DistanceTo(c.W(20f, 27f)) < 0.5f;
        c.Step(c.W(20f, 25.5f, 0.1f), 0.05f, false);
        bool called = c.RaceCall == "won" && c.LastBarkLine.StartsWith("Tam: Beat you");
        Check(waits && held && ran0 && arrived && called,
            "festscenes: Tam calls the race and holds still while his talk is up; he runs once it ends, and calls who won at the halo stair",
            $"waits={waits} held={held} ran={ran0} arrived={arrived} ({c.FriendArrivedAt:0.0}s) call={c.RaceCall} line={c.LastBarkLine}", tag);

        // ---- talking to people: a prompt names them; Use plays a story talk, or greets anyone else; a mote marks a story talk
        var tender = c.Pieces["lamp_tender"];
        var nearTender = tender.GlobalPosition + (c.W(20f, 22f) - c.W(21f, 25f)).Normalized() * 1.5f;
        bool mote = tender.GetNodeOrNull<Node3D>("TalkMote") is { Visible: true };
        c.Step(nearTender, 0.05f, false);
        bool prompted = c.FolkNear == "lamp_tender" && c.FolkPrompt.Contains("Lamplighter") && c.FolkPrompt.Contains("Talk to");
        c.Step(nearTender, 0.05f, true);
        bool told = c.Talk.Running && c.Talk.Id == "pro_ring_lamp";
        c.Talk.Through(0);
        c.Step(nearTender, 0.05f, false);
        bool moteGone = tender.GetNodeOrNull<Node3D>("TalkMote") is { Visible: false };
        var kid = c.Pieces["tag_child_0"];
        var nearKid = kid.GlobalPosition + Vector3.Right * 1.2f;
        c.Step(nearKid, 0.05f, false);
        c.Step(nearKid, 0.05f, true);
        bool greeted = c.FolkNear == "tag_child_0" && c.LastFolkLine.StartsWith("Tag player:");
        c.FolkFocus = true;
        c.Step(nearKid, 0.05f, false);
        bool ring = c.FolkPrompt.Contains("Greet") && c.FolkPrompt.Contains("Antagonise");
        c.FolkFocus = null;
        c.Step(c.W(150f, 20f, 0.1f), 0.05f, false);
        bool cleared = c.FolkNear == "" && c.FolkPrompt == "";
        Check(mote && prompted && told && moteGone && greeted && ring && cleared,
            "festscenes: Festival people show a talk prompt in reach; Use plays the lamplighter's talk (its mote goes out) and greets a tag player; holding focus offers the talk ring",
            $"mote={mote} prompt='{c.FolkPrompt}' told={told} moteGone={moteGone} greeted={greeted} ({c.LastFolkLine}) ring={ring} cleared={cleared}", tag);

        // ---- the speech is spoken by its stage: no card waits on a button while the camera runs on, and it ends with the stage
        foreach (var pb in c.Beats.Where(b => Remiris.Levels.FestivalCourse.PlayBeats.Contains(b.Data.Id))) c.Step(c.W(pb.At.X, pb.At.Y, 0.1f), 0.05f, false);   // 12/16: the speech waits for the three play beats
        for (int i = 0; i < 400 && c.StagePlaying != null; i++) c.StageStep(0.5f);   // the play beats' own stages end first
        if (c.Talk.Running) c.Talk.Through();   // and the tag card is read
        c.Step(c.W(0f, 13f, 0.1f), 0.05f, false);
        string stagedWhy = $"stage={c.StagePlaying?.Id} talk={c.StageTalkPlaying} cardTalk={c.Talk.Running} first='{c.LastStageLine}' gated={c.SpeechGated}";
        bool staged = c.StagePlaying?.Id == "speech" && c.StageTalkPlaying == "pro_speech" && !c.Talk.Running && c.LastStageLine.Contains("music stops");
        for (int i = 0; i < 200 && c.StagePlaying?.Id == "speech"; i++) c.StageStep(0.5f);
        bool spoke = c.StageTalkPlaying == "" && StoryFlags.Has("scene.pro_speech") && c.TalksStarted.Contains("pro_speech") && StoryFlags.Has("fest.heard_speech");
        while (c.StagePlaying != null) c.StageStep(0.5f);   // the Cascade follows
        Check(staged && spoke,
            "festscenes: the Dais speech is spoken line by line by its stage (no talk card left open) and ends with it (scene.pro_speech set)",
            $"staged={staged} ({stagedWhy}) line='{c.LastStageLine}' spoke={spoke}", tag);

        // ---- ground under the whole course: between the streets is floor, a little under street level
        float? gap = FloorY(c.W(150f, 20f, 3f)), farEnd = FloorY(c.W(-55f, -90f, 3f));
        bool ground = gap is { } g1 && Mathf.Abs(g1 - (at.Y - 0.03f)) < 0.05f && farEnd is { } g2 && Mathf.Abs(g2 - (at.Y - 0.03f)) < 0.05f;
        // and the campaign's bark line: shown on its subtitle line now (it was skipped)
        c.PlayTalks = false;
        c.Bark("pro_ring_friend", "run");
        bool bark = c.LastBarkLine.StartsWith("Tam: Cheat!");
        c.PlayTalks = true;
        lv.QueueFree();
        await Frames(2);
        Check(ground && bark, "festscenes: the course has ground under it everywhere (no holes between houses), and barks show in the campaign too",
            $"gap={gap} far={farEnd} want={at.Y - 0.03f} bark={bark}", tag);

        // ---- foes freeze while a talk is up, and thaw after
        StoryFlags.ClearPrefix("fest."); StoryFlags.ClearPrefix("course.fest.");
        var lv2 = Blockout.Build(this, "festival", at, null, spawnFoes: true);
        await Frames(3);
        var c2 = lv2.Course;
        var spot = c2.W(150f, 20f, 0.1f);
        c2.PlayTalk("pro_ring_lamp");
        c2.Step(spot, 0.05f, false);
        bool frozen = c2.Foes.Count > 0 && c2.FoesFrozen && c2.Foes.Where(IsInstanceValid).All(e => e.FrozenByDirector);
        c2.Talk.Through(0);
        c2.Step(spot, 0.05f, false);
        bool thawed = !c2.FoesFrozen && c2.Foes.Where(IsInstanceValid).All(e => !e.FrozenByDirector);
        lv2.QueueFree();
        await Frames(2);
        Check(frozen && thawed, "festscenes: the course's foes freeze while a talk is up and move again when it ends",
            $"foes={c2.Foes.Count} frozen={frozen} thawed={thawed}", tag);

        // ---- the loading cover: up on a campaign start, down only after the start is built and a few frames drawn
        Remiris.UI.LoadVeil.Cover(GetTree(), "test");
        await Frames(2);
        bool up = Remiris.UI.LoadVeil.Up;
        await Frames(30);
        bool stillUp = Remiris.UI.LoadVeil.Up;   // nothing has said the start is built
        Remiris.UI.LoadVeil.LiftWhenSettled("test");
        for (int i = 0; i < 120 && Remiris.UI.LoadVeil.Instance.Visible; i++) await Frames(1);
        bool down = !Remiris.UI.LoadVeil.Up && !Remiris.UI.LoadVeil.Instance.Visible;
        Check(up && stillUp && down, "festscenes: the loading cover stays up until the start is built, then lifts",
            $"up={up} held={stillUp} down={down}", tag);

        // ---- any talk card freezes every foe in the world (the Lamp Cellars' rooms, a slice room), and a kit freed
        // mid-talk takes its card with it (no card left on screen with nothing behind it)
        var ui = new StoryUi { Name = "AuditUi" }; AddChild(ui);
        var foe = Remiris.AI.EnemyAI.Spawn(this, "thrall", at + new Vector3(0f, 0.05f, 30f), 0f, null, "audit");
        await Frames(2);
        var card = new Remiris.Levels.TalkCard(() => ui);
        card.Start("pro_ring_lamp");
        bool held2 = IsInstanceValid(foe) && foe.FrozenByDirector && ui.CardOpen;
        card.Through(0);
        bool thaw2 = IsInstanceValid(foe) && !foe.FrozenByDirector && !ui.CardOpen;
        card.Start("pro_bell_game");
        int aborts = Remiris.Levels.TalkCard.Aborts;
        card.Abort();
        bool aborted = !card.Running && !ui.CardOpen && IsInstanceValid(foe) && !foe.FrozenByDirector && Remiris.Levels.TalkCard.Aborts == aborts + 1;
        if (IsInstanceValid(foe)) foe.QueueFree();
        ui.QueueFree();
        await Frames(2);
        Check(held2 && thaw2 && aborted, "festscenes: a talk card freezes every foe in the world and thaws them after; aborting a card (its level freed) closes it and thaws them",
            $"held={held2} thawed={thaw2} aborted={aborted}", tag);

        // ---- the test room's districts: none overlap, and each station stands in its theme's area
        var D = Remiris.Debugging.TestRoom.Districts;
        bool apart = true;
        for (int i = 0; i < D.Length; i++)
            for (int j = i + 1; j < D.Length; j++)
                if (D[i].X0 < D[j].X1 && D[j].X0 < D[i].X1 && D[i].Z0 < D[j].Z1 && D[j].Z0 < D[i].Z1) apart = false;
        string In(Vector3 p) => Remiris.Debugging.TestRoom.DistrictAt(p)?.Id ?? "none";
        var pad = Remiris.Debugging.TestRoom.SetupPad;
        bool placed = In(Remiris.Debugging.TestRoom.PowersBar) == "powers" && In(Remiris.Debugging.TestRoom.PowersWater) == "powers"
            && In(Remiris.Debugging.TestRoom.PowersWater + new Vector3(6f, 0f, 0f)) == "powers" && In(Remiris.Debugging.TestRoom.MetalAt) == "powers"
            && In(Remiris.Debugging.TestRoom.MetalAt + new Vector3(0f, 0f, -6f)) == "powers" && In(Remiris.Debugging.TestRoom.StoryDoor) == "world"
            && In(Remiris.Debugging.TestRoom.TestWorldPad) == "world" && In(new Vector3(-30f, 0f, -2f)) == "combat" && In(new Vector3(-38f, 0f, 12.2f)) == "combat"
            && In(new Vector3(24f, 0f, -18f)) == "movement" && In(new Vector3(28f, 0f, 30f)) == "movement"
            && new[] { new Vector3(16f, 0f, 6f), new Vector3(19f, 0f, 10f) }.All(o => In(pad + o) == "people")
            && In(Vector3.Zero) == "none";
        Check(apart && placed, "festscenes: the test room's stations are grouped by theme in districts that do not overlap (combat, movement, powers, world, people, setups)",
            $"apart={apart} placed={placed}", tag);

        WorldState.Set("origin", was);
        StoryFlags.ClearPrefix("fest."); StoryFlags.ClearPrefix("course.fest."); StoryFlags.Clear("scene.pro_speech");
    }
}
