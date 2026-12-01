using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Coop;
using Remiris.Core;

namespace Remiris.Tests;

/// <summary>Two playable slots. Single-player saves stay the old shape. AI asks the roster, not one hard-coded body.</summary>
public partial class CoreLoopTest
{
    async System.Threading.Tasks.Task ActorContractTests()
    {
        bool p1 = P is IPlayableActor me && me.Slot == ActorSlot.P1 && me.Control == ControllerKind.Human
                  && PlayableRoster.All.Contains(me);
        var guest = new GuestActor { Name = "GuestP2" };
        bool ownCharacter = guest.IsCompanion == false && guest.Slot == ActorSlot.P2;
        _main.AddChild(guest);
        guest.GlobalPosition = new Vector3(80f, 1f, 80f);
        await Frames(2);
        var thrall = EnemyAI.Spawn(_main, "thrall", guest.GlobalPosition + new Vector3(1.2f, 0.2f, 0f), 0f);
        thrall.Blind = true;
        await Frames(2);
        var picked = thrall.ChooseTarget();
        string pickedName = picked?.Body != null && GodotObject.IsInstanceValid(picked.Body) ? picked.Body.Name.ToString() : "?";
        bool nearer = picked == guest;
        guest.QueueFree();
        PlayableRoster.Unregister(guest);
        await Frames(2);
        var back = thrall.ChooseTarget();
        string backName = back?.Body != null && GodotObject.IsInstanceValid(back.Body) ? back.Body.Name.ToString() : "?";
        bool fellBack = back == (IPlayableActor)P;
        if (IsInstanceValid(thrall)) thrall.QueueFree();
        var mate = new CompanionActor { Name = "Companion" };
        _main.AddChild(mate);
        mate.Control = ControllerKind.Human;
        bool locked = mate.RomanceWithP1Locked;
        mate.Control = ControllerKind.AI;
        bool open = !mate.RomanceWithP1Locked;
        mate.QueueFree();
        Check(p1 && nearer && fellBack && locked && open && ownCharacter,
            "AI picks the nearer of two players, drops back to P1 when P2 leaves, and a human on the companion locks the romance flag",
            $"p1={p1} nearer={nearer} ({pickedName}) back={fellBack} ({backName}) locked={locked} open={open}");

        var old = new Godot.Collections.Dictionary { ["hits"] = 2, ["checkpoint"] = "Checkpoint_PlazaStart", ["blade"] = true };
        var bare = SaveData.FromDict(old);
        var bareOut = bare.ToDict();
        bool oldShape = bare.HitsLeft == 2 && bare.HasBlade && bare.SlotRecords == null && !bareOut.ContainsKey("players")
                        && SaveData.FromDict(bareOut).HitsLeft == 2 && SaveData.FromDict(bareOut).Checkpoint == "Checkpoint_PlazaStart";
        bare.SlotRecords = new()
        {
            new SlotRecord { Id = "p1", Profile = "host", Xp = 4 },
            new SlotRecord { Id = "p2", Profile = "guest", Xp = 1, RomanceLocked = true },
        };
        var round = SaveData.FromDict(bare.ToDict());
        bool slots = round.HitsLeft == 2 && round.HasBlade && round.SlotRecords?.Count == 2
                     && round.SlotRecords[0].Id == "p1" && round.SlotRecords[1].RomanceLocked && round.SlotRecords[1].Xp == 1;
        Check(oldShape && slots,
            "A single-player save still round-trips without a players key. Slot records ride along when they are present",
            $"old={oldShape} slots={slots} hits={round.HitsLeft}");
    }
}
