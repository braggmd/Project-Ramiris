using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>A death in a Pyre room that is not a campaign Fight lands at that room's entry. Tag: levels.</summary>
public partial class CoreLoopTest
{
    async Task RoomReturnTests()
    {
        DebugSettings.GodMode = false;
        P.DeathOverride = null;
        if (P.ChildMode) P.DebugUi.SetChildMode(false);
        P.Health.Heal(P.Health.MaxHealth);
        var born = new Vector3(0f, 0.05f, 8f);
        var py = Blockout.Build(this, "pyre", new Vector3(0f, 60f, 3000f), P, spawnFoes: false);
        await Frames(3);
        bool all = true;
        var why = "";
        foreach (var id in new[] { "pyre_r1", "pyre_r2", "pyre_r3", "pyre_r4", "pyre_r5", "pyre_r6" })
        {
            var entry = py.Entry(id);
            P.TeleportTo(entry, 0f);
            await Frames(5);
            P.Health.Damage(1e9f);
            await Frames(140);
            float fromEntry = P.GlobalPosition.DistanceTo(entry);
            float fromBorn = P.GlobalPosition.DistanceTo(born);
            bool ok = fromEntry < 2f && fromBorn > 2f && !P.Health.IsDead;
            all &= ok;
            why += $"{id} entry={fromEntry:0.00} born={fromBorn:0.00} ";
        }
        py.QueueFree();
        Check(all, "a death in pyre_r1 through pyre_r6 lands within 2 m of that room's entry", why, "levels");
    }

    async Task EchoFollowTests()
    {
        StoryFlags.ClearPrefix("labyrinth.");
        StoryFlags.Clear("pyre_store_burned");
        string played = "";
        void Hear(string id) => played = id;
        Remiris.Story.Dialogue.Ended += Hear;
        var py = Blockout.Build(this, "pyre", new Vector3(0f, 60f, 3000f), P, spawnFoes: false);
        await Frames(2);
        var r6 = py.Echoes.First(e => e.Room.Id == "pyre_r6");
        P.TeleportTo(py.Entry("pyre_r1"), 0f);
        r6.Begin();
        for (int i = 0; i < 240; i++) r6.Step(0.5f);
        bool held = !StoryFlags.Has("labyrinth.pyre.echo") && r6.Now != EchoWalker.State.Done && r6.Figures.Count > 0 && r6.Figures[0].Visible;
        bool talk = played == "lab_pyre_echo";
        P.TeleportTo(r6.Figures[0].GlobalPosition, 0f);
        for (int i = 0; i < 8 && r6.Now != EchoWalker.State.Done; i++) r6.Step(0.5f);
        bool gone = StoryFlags.Has("labyrinth.pyre.echo") && r6.Now == EchoWalker.State.Done && !r6.Figures[0].Visible;
        py.QueueFree();
        StoryFlags.ClearPrefix("labyrinth.");
        StoryFlags.Set("pyre_store_burned");
        played = "";
        var py2 = Blockout.Build(this, "pyre", new Vector3(0f, 60f, 4000f), P, spawnFoes: false);
        await Frames(2);
        var burnedEcho = py2.Echoes.First(e => e.Room.Id == "pyre_r6");
        burnedEcho.Begin();
        bool burned = played == "lab_pyre_echo_burned";
        py2.QueueFree();
        Remiris.Story.Dialogue.Ended -= Hear;
        StoryFlags.Clear("pyre_store_burned");
        StoryFlags.ClearPrefix("labyrinth.");
        Check(held && talk && gone && burned,
            "the Pyre Echo waits at the bridge until the player is within 4 m, then fades and sets the flag, and the burnt store plays the other talk",
            $"held={held} talk={talk} gone={gone} burned={burned} played={played}", "levels");
    }
}
