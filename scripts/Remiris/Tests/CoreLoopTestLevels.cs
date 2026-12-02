using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9.0 M5 (OPTION): the block-out loader builds Pyre and Hoarfrost from their files as walkable rooms with
/// working doors, foes, room events and a Keeper spot; the Hoarfrost kit's ice bridges, vein ledges, frozen door,
/// statues and lantern work through the game's own statuses. Tag: levels.</summary>
public partial class CoreLoopTest
{
    float? FloorY(Vector3 above)
    {
        var hit = GetViewport().FindWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(above, above + Vector3.Down * 80f));
        return hit.Count > 0 ? ((Vector3)hit["position"]).Y : null;
    }

    async Task LevelTests()
    {
        // ---- 1. data
        var hoarData = BlockoutData.Load("hoarfrost");
        var pyreData = BlockoutData.Load("pyre");
        var fest = BlockoutData.Load("festival");
        bool data = hoarData.Errors.Count == 0 && pyreData.Errors.Count == 0 && hoarData.Rooms.Count == 7 && pyreData.Rooms.Count == 6
                    && hoarData.Keeper?.Radius == 14 && pyreData.RoomById("pyre_r4").Round && hoarData.RoomById("hoar_r6").Shaft
                    && hoarData.Ice == (4f, 5f) && fest.Errors.Any(e => e.Contains("not a room block-out")) && BlockoutData.Names().Count() >= 3;
        Check(data, "levels: the block-out files load (Pyre 6 rooms, Hoarfrost 7, both with a round Keeper arena); the Festival file is reported as not a room block-out",
            $"errors=[{string.Join("; ", hoarData.Errors.Concat(pyreData.Errors))}] rooms={hoarData.Rooms.Count}/{pyreData.Rooms.Count}", "levels");

        // ---- 2. Pyre built: floors, stair, doors, foes, Keeper spot
        StoryFlags.ClearPrefix("labyrinth.");
        var origin = new Vector3(3000f, 100f, 3000f);   // high up: the yard resets a player who drops below its kill height
        var pyre = Blockout.Build(this, "pyre", origin, null);
        await Frames(4);
        var r1 = pyre.Data.RoomById("pyre_r1");
        float? top = FloorY(pyre.World(r1, new Vector3(0, 3, -0.2f + 1f))), stairMid = FloorY(pyre.World(r1, new Vector3(0, 3, 10))), landing = FloorY(pyre.World(r1, new Vector3(0, -5, 23.5f)));
        bool floors = top is { } t && Mathf.Abs(t - origin.Y) < 0.6f && stairMid is { } sm && sm < origin.Y - 3f && sm > origin.Y - 7f && landing is { } la && Mathf.Abs(la - (origin.Y - 10f)) < 0.6f;
        var exit = pyre.Doors["r1_exit"];
        bool closed = !exit.Open && exit.Body != null;
        pyre.SetState("r1_sconce_l.lit");
        bool stillClosed = !exit.Open;
        pyre.SetState("r1_sconce_r.lit");
        bool opened = exit.Open && !exit.Body.UseCollision;
        var adept = pyre.FoesByRoom["pyre_r5"].FirstOrDefault(e => e.Tag == "blockout:r5_adept");
        bool foes = pyre.FoesByRoom.Values.Sum(l => l.Count) == pyre.Data.AllRooms.Sum(r => r.Foes.Count) && adept != null && EnemyWard.Of(adept) != null;
        var (kpos, _) = pyre.KeeperSpot;
        float? kFloor = FloorY(kpos + Vector3.Up * 3f);
        bool keeper = kFloor is { } kf && Mathf.Abs(kf - (origin.Y + 2f)) < 0.6f;
        bool batched = pyre.Geometry.GetChildren().Count >= pyre.Data.AllRooms.Count() * 2 - 1;   // a room and a corridor each
        Check(floors && closed && stillClosed && opened && foes && keeper && batched,
            "levels: Pyre builds from its file: the stair drops 10 m to the landing, the lamp-gated door opens only when both sconces are lit, every listed foe stands in its room (the adept warded), the Keeper spot stands on the arena floor",
            $"floor={top}/{stairMid}/{landing} door={closed}/{stillClosed}/{opened} foes={foes} keeper={kFloor} geo={pyre.Geometry.GetChildren().Count}", "levels");
        pyre.QueueFree();
        await Frames(2);

        // ---- 3. Hoarfrost: gaps, room events, falls
        var hoar = Blockout.Build(this, "hoarfrost", origin, null, spawnFoes: false);
        await Frames(4);
        var hr1 = hoar.Data.RoomById("hoar_r1");
        float? near = FloorY(hoar.World(hr1, new Vector3(0, 3, 4))), inGap = FloorY(hoar.World(hr1, new Vector3(0, 3, 11))), far = FloorY(hoar.World(hr1, new Vector3(0, 3, 16)));
        bool gap = near is { } n && Mathf.Abs(n - (origin.Y - 2f)) < 0.6f && inGap is { } g && g < origin.Y - 7f && far is { } f && Mathf.Abs(f - (origin.Y - 2f)) < 0.6f;
        string entered = "", cleared = "";
        hoar.RoomEntered += id => entered += id + ",";
        hoar.RoomCleared += id => cleared += id + ",";
        var guide = hoar.Data.RoomById("hoar_guide");
        hoar.Track(hoar.World(guide, new Vector3(0, 1, 3)), 0.1f);
        hoar.Track(hoar.World(guide, new Vector3(0, 1, 9)), 0.1f);
        hoar.Track(hoar.World(hr1, new Vector3(0, 1, 3)), 0.1f);
        bool events = entered == "hoar_guide,hoar_r1," && cleared == "hoar_guide,";
        var keeperExit = hoar.Doors["hk_exit"];
        bool kClosed = !keeperExit.Open;
        StoryFlags.Set("labyrinth.hoarfrost.keeper");
        hoar.Track(hoar.World(hr1, new Vector3(0, 1, 3)), 0.1f);
        bool kOpen = keeperExit.Open;
        StoryFlags.ClearPrefix("labyrinth.");
        Check(data && gap && events && kClosed && kOpen,
            "levels: Hoarfrost builds with its chasm open to the pit below, rooms report entered and cleared as the player walks through, and the Keeper's exit opens on the Keeper flag",
            $"floor={near}/{inGap}/{far} entered={entered} cleared={cleared} keeperDoor={kClosed}/{kOpen}", "levels");

        // ---- 4. the Hoarfrost kit
        var kit = (HoarfrostKit)hoar.Kit;
        var lip = kit.Lips.First(l => l.Room.Id == "hoar_r1");
        lip.Host.Apply(StatusIds.Chilled);
        kit.Step(0.1f);
        await Frames(2);
        bool bridged = kit.Bridges.Count == 1 && FloorY(hoar.World(hr1, new Vector3(0, 3, 11))) is { } by && Mathf.Abs(by - (origin.Y - 2f)) < 0.7f;
        kit.Step(5.1f);
        await Frames(2);
        bool melted = kit.Bridges.Count == 0;
        // a long gap needs chained casts: the r2 Melt (18 m, over a warm draft so each piece lasts half as long)
        var lip2 = kit.Lips.First(l => l.Room.Id == "hoar_r2");
        lip2.Host.Apply(StatusIds.Chilled); kit.Step(0.1f);
        var next = kit.Bridges.Last().Next;
        bool chain = next != null && kit.Lips.Contains(next) && kit.Bridges.Last().Left <= 2.5f;
        next?.Host.Apply(StatusIds.Chilled); kit.Step(0.1f);
        bool chained = kit.Bridges.Count == 2;
        kit.Step(3f);
        // frost veins
        var vein = kit.Veins[0];
        bool veinOff = vein.Ledge.Disabled;
        vein.Host.Apply(StatusIds.Chilled); kit.Step(0.1f);
        bool veinOn = !vein.Ledge.Disabled;
        kit.Step(LevelTuning.VeinLedgeSeconds);
        bool veinGone = vein.Ledge.Disabled;
        // the frozen door: Pyre on it for 4 s
        var door = hoar.Doors["r3_door"];
        var doorHost = StatusHost.FindOn(door.Body);
        for (int i = 0; i < 5 && !door.Open; i++) { doorHost.Apply(StatusIds.Heated); kit.Step(1f); }
        bool melts = door.Open && kit.DoorHeat >= LevelTuning.FrozenDoorSeconds;
        Check(bridged && melted && chain && chained && veinOff && veinOn && veinGone && melts && kit.Veins.Count == 6 && kit.Statues.Count == 12,
            "levels (Hoarfrost kit): chilling a frost lip grows a 4 m ice bridge you can stand on that melts after 5 s; a long gap takes chained casts (half as long over the warm draft); a frost vein holds a ledge for 10 s; Pyre on the frozen door for 4 s opens it",
            $"bridge={bridged}/{melted} chain={chain}/{chained} vein={veinOff}/{veinOn}/{veinGone} door={melts} ({kit.DoorHeat:0.0}) veins={kit.Veins.Count} statues={kit.Statues.Count}", "levels");

        // ---- 5. statues and the lantern, with the real player
        if (P != null)
        {
            var was = P.GlobalPosition;
            hoar.Player = P;
            var r5 = hoar.Data.RoomById("hoar_r5");
            P.TeleportTo(hoar.World(r5, new Vector3(0, 0.2f, 20f)), 0f);
            await Frames(2);
            hoar.Track(P.GlobalPosition, 0.1f);
            var statue = kit.Statues.OrderBy(s => s.Body.GlobalPosition.DistanceTo(P.GlobalPosition)).First();
            var s0 = statue.Body.GlobalPosition;
            kit.Seen = _ => true; kit.Step(1f);
            bool stays = statue.Body.GlobalPosition.DistanceTo(s0) < 0.01f;
            kit.Seen = _ => false; kit.Step(1f);
            bool creeps = statue.Body.GlobalPosition.DistanceTo(P.GlobalPosition) < s0.DistanceTo(P.GlobalPosition) - 0.5f;
            statue.Host.Apply(StatusIds.Chilled); kit.Step(0.1f);
            var s1 = statue.Body.GlobalPosition; kit.Step(2f);
            bool frozen = statue.Body.GlobalPosition.DistanceTo(s1) < 0.01f;
            kit.Step(statue.FrozenFor);
            float hp = P.Health.Current;
            for (int i = 0; i < 60 && kit.Shoves == 0; i++) kit.Step(0.25f);
            bool shoved = kit.Shoves >= 1 && P.Health.Current >= hp && P.GlobalPosition.DistanceTo(hoar.World(r5, new Vector3(0, 0.2f, 20f))) > 3f;
            kit.Seen = _ => true;
            // the lantern: pick it up in the doorway, carry it to the niche at the bottom of the shaft
            StoryFlags.ClearPrefix("hoar_lantern");
            P.TeleportTo(kit.Lantern.GlobalPosition + Vector3.Back * 0.8f, 0f);
            await Frames(1);
            bool took = kit.ToggleLantern() && kit.Carrying && StoryFlags.Has("hoar_lantern_carried");
            var niche = hoar.Markers["r6_lantern_place"];
            P.TeleportTo(niche.GlobalPosition + Vector3.Back * 0.8f, 0f);
            await Frames(1);
            kit.Step(0.05f);
            bool carried = kit.Lantern.GlobalPosition.DistanceTo(P.GlobalPosition) < 1.6f;
            bool delivered = kit.ToggleLantern() && !kit.Carrying && StoryFlags.Has("hoar_lantern_delivered");
            string nicheAt = $"{niche.GlobalPosition} lantern={kit.Lantern.GlobalPosition}";
            P.TeleportTo(was, 0f);
            hoar.Player = null;
            StoryFlags.ClearPrefix("hoar_lantern");
            Check(stays && creeps && frozen && shoved && took && carried && delivered,
                "levels (Hoarfrost kit): statues move only while unseen, Hoarfrost freezes them, one that reaches the player shoves them back toward the entry without harm; Edda's lantern is carried and set in the niche at the bottom",
                $"stays={stays} creeps={creeps} frozen={frozen} shoved={shoved} ({kit.Shoves}) lantern={took}/{carried}/{delivered} niche={nicheAt}", "levels");
        }
        hoar.QueueFree();
        await Frames(2);
    }
}
