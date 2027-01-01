using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Coop;
using Remiris.Core;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task Ws0Tests()
    {
        bool stamp = GameTitle.Build.StartsWith("WS0+") && GameTitle.Build.Length == 11
                     && GameTitle.Hud.Contains(GameTitle.Build) && GameTitle.Window.Contains(GameTitle.Build)
                     && P.Hud.TitleText.Contains(GameTitle.Build);
        bool occupied = PlayerSlots.Local.Occupied && PlayerSlots.Local.Body == P;
        bool input = PlayerSlots.Local.Input == LocalInputSource.Slot0;
        bool slot = occupied && input
                    && PlayerSlots.Slot(1) != null && !PlayerSlots.Slot(1).Occupied && PlayerSlots.Slot(4) == null
                    && !CoopContract.DialogueTimeout;
        bool transport = new ENetDevTransport() is { Name: "enet", IsHost: true, Implemented: false }
                         && new SteamShipTransport() is { Name: "steam", IsHost: true, Implemented: false };
        Input.ActionPress(InputActions.Jump);
        await Frames(1);
        bool wrapped = LocalInputSource.Slot0.Pressed(InputActions.Jump) && Input.IsActionPressed(InputActions.Jump)
                       && LocalInputSource.Slot0.Device == -1;
        Input.ActionRelease(InputActions.Jump);
        await Frames(1);

        var old = new Godot.Collections.Dictionary
        {
            ["slot"] = "slot1",
            ["version"] = "v7.4",
            ["checkpoint"] = "Checkpoint_PlazaStart",
            ["hits"] = 2,
            ["flags"] = new Godot.Collections.Array { "fest.brin", "guest.helped" },
            ["blade"] = true,
        };
        var loaded = SaveData.FromDict(old);
        var migrated = SaveSchema.Migrate(loaded);
        bool oldLoads = loaded.Schema == 0 && loaded.Checkpoint == "Checkpoint_PlazaStart" && loaded.HitsLeft == 2
                        && loaded.Flags.Contains("fest.brin") && loaded.Flags.Contains("guest.helped") && loaded.HasBlade;
        bool split = migrated.World.Schema == SaveSchema.Current && migrated.World.Flags.Contains("fest.brin")
                     && !migrated.World.Flags.Any(SaveSchema.IsGuestFlag)
                     && migrated.Host.Loot.Contains("blade")
                     && migrated.Guest.ProfileId == "local-guest"
                     && migrated.Guest.Deeds.Deeds.SequenceEqual(new[] { "guest.helped" })
                     && !migrated.Guest.ExportUnchanged().ToDict().ContainsKey("flags")
                     && migrated.Guest.ExportUnchanged().ProfileId == "local-guest"
                     && StoryFlags.IsGuest("guest.helped") && !StoryFlags.IsGuest("fest.brin");

        var guest = new GuestProfile
        {
            Schema = SaveSchema.Current,
            ProfileId = "local-guest",
            Xp = 12,
            Skills = new List<string> { "jump" },
            Loot = new GuestLoot { Items = new List<string> { "rock", "bandage" } },
            XpMultiplier = 1f,
        };
        guest.Deeds.Append("guest.deed.road");
        guest.Deeds.Append("fest.brin");
        var kept = StoryFlags.All.ToList();
        StoryFlags.Set("ws0.host_probe");
        bool refused = !guest.NoteHostWorld("ws0.host_probe") && !guest.NoteHostWorld("quest.spine");
        StoryFlags.Load(kept);
        var remote = new CharacterSave
        {
            Schema = SaveSchema.Current,
            ProfileId = "local-guest",
            Xp = 12,
            Skills = new List<string> { "jump" },
            Loot = new List<string> { "rock", "bandage" },
            TravellerRecord = new List<string> { "guest.deed.road" },
            XpMultiplier = 1f,
        };
        var exported = guest.ExportUnchanged();
        bool unchanged = exported.SameAs(remote) && EngineCalls.Json(exported.ToDict()) == EngineCalls.Json(remote.ToDict());
        const string path = "user://saves/ws0_guest_roundtrip.json";
        guest.Write(path);
        var back = GuestProfile.Read(path);
        var written = FileAccess.FileExists(path) ? FileAccess.GetFileAsString(path) : "";
        if (FileAccess.FileExists(path)) DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(path));
        bool round = unchanged && back != null && back.SameAs(guest) && back.ExportUnchanged().SameAs(remote)
                     && refused && guest.XpRate == 1f && !guest.Deeds.VisibleToStory && !StoryFlags.Has("guest.deed.road")
                     && !written.Contains("fest.brin") && !written.Contains("ws0.host_probe") && !written.Contains("quest.spine")
                     && written.Contains("guest.deed.road")
                     && PlayerSlots.Local.Viewport == null
                     && new UnwiredDifficulty().Adapt("Harsh", 2) == "Harsh";

        var menu = P.DebugUi;
        var before = P.GlobalPosition;
        menu.Toggle();
        await Frames(2);
        bool open = menu.IsOpen && menu.Buttons.ContainsKey("coop_p1") && menu.Buttons["coop_p1"].Text.Contains("P1")
                    && menu.Buttons["coop_p1"].Text.Contains("you")
                    && menu.Buttons["coop_p2"].Text.Contains("P2") && menu.Buttons["coop_p2"].Text.Contains("empty")
                    && menu.Buttons["coop_swap"].Disabled && menu.Buttons["coop_swap"].Text.Contains("needs a second body (WS1)");
        menu.Toggle();
        await Frames(2);
        bool closed = !menu.IsOpen;
        Input.ActionPress(InputActions.Jump);
        await Frames(8);
        Input.ActionRelease(InputActions.Jump);
        await Frames(2);
        bool jumped = P.GlobalPosition.Y > before.Y + 0.15f && !menu.IsOpen;

        Check(stamp && slot && transport && wrapped && oldLoads && split && round && open && closed && jumped,
            "WS0 The build stamp is on the HUD, slot 0 wraps local input, an old save still loads, and the guest profile round-trips",
            $"build={GameTitle.Build} hud={P.Hud.TitleText.Contains(GameTitle.Build)} occupied={occupied} input={input} transport={transport} wrap={wrapped} old={oldLoads} split={split} round={round} open={open} closed={closed} jump={jumped}", "saves");
    }
}
