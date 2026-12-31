using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Story;
using Remiris.Shared;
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
        var dressRoot = new Node3D { Name = "AwningCheck" };
        AddChild(dressRoot);
        var dressing = FestivalDressing.Build(dressRoot);
        var sign = dressing.FindChildren("*", "Label3D", true, false).OfType<Label3D>().FirstOrDefault();
        bool gold = sign != null && sign.Modulate.IsEqualApprox(new Color("#E8C98A"));
        int shops = dressing.GetChildCount();
        dressRoot.QueueFree();
        Check(FestivalTuning.Shopfronts.Length == 7 && shops >= 7 && gold,
            "festival dressing paints the shop signs gold",
            $"shops={shops} sign={sign?.Modulate}", "levels");
        // ---- 1. data
        var hoarData = BlockoutData.Load("hoarfrost");
        var pyreData = BlockoutData.Load("pyre");
        var fest = BlockoutData.Load("festival");
        bool data = hoarData.Errors.Count == 0 && pyreData.Errors.Count == 0 && hoarData.Rooms.Count == 7 && pyreData.Rooms.Count == 6
                    && hoarData.Keeper?.Radius == 14 && pyreData.RoomById("pyre_r4").Round && hoarData.RoomById("hoar_r6").Shaft
                    && hoarData.Ice == (4f, 5f) && fest.Errors.Count == 0 && fest.BeatScript && fest.Beats.Count == 14 && BlockoutData.Names().Count() >= 7;
        var open = new[] { "volt", "aqua", "thrum" }.Select(BlockoutData.Load).ToList();
        var moon = BlockoutData.Load("moon_prison");
        bool openData = open.All(d => d.Errors.Count == 0 && d.OpenScale && d.Rooms.Count == 6 && d.Rooms.All(r => r.Open) && d.Keeper is { Open: true } && d.WorldSize.X > 0f)
                        && moon.Errors.Count == 0 && moon.Rooms.Count == 6 && moon.RoomById("moon_door_landing")?.Boss == "archon_cassius" && moon.RoomById("moon_last_room")?.Window.X == 140f;
        Check(data && openData, "levels: every block-out file loads: Pyre 6 rooms and Hoarfrost 7 with round Keeper arenas, the Festival escape's 14 beats, Volt, Aqua and Thrum's six open sites and Keeper each, and the moon prison's halls, Cassius's landing and the window room",
            $"errors=[{string.Join("; ", hoarData.Errors.Concat(pyreData.Errors).Concat(fest.Errors).Concat(open.SelectMany(d => d.Errors)).Concat(moon.Errors))}] rooms={hoarData.Rooms.Count}/{pyreData.Rooms.Count} beats={fest.Beats.Count} open={string.Join("/", open.Select(d => d.Rooms.Count))} moon={moon.Rooms.Count}", "levels");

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
        var mouth = pyre.FindChild("Mouth", true, false) as MeshInstance3D;
        var rim = pyre.FindChild("Rim", true, false) as MeshInstance3D;
        bool oven = mouth?.Mesh is BoxMesh && rim?.Mesh is BoxMesh
            && mouth.MaterialOverride is StandardMaterial3D mouthMat && mouthMat.EmissionEnabled
            && Mathf.IsEqualApprox(mouthMat.EmissionEnergyMultiplier, 1.6f);
        var fore = pyre.FindChild("PyreForeFill", true, false) as OmniLight3D;
        var r1Entry = new Vector3(0f, 0.1f, 1.2f);
        var foreAt = r1Entry + new Vector3(0f, FestivalTuningLevels.PyreForeFillAbove, -FestivalTuningLevels.PyreForeFillBehind);
        bool foreOk = fore != null && fore.LightColor.IsEqualApprox(new Color(FestivalTuningLevels.PyreForeFillColor))
            && Mathf.IsEqualApprox(fore.LightEnergy, FestivalTuningLevels.PyreForeFillEnergy)
            && Mathf.IsEqualApprox(fore.OmniRange, FestivalTuningLevels.PyreForeFillRange)
            && fore.Position.IsEqualApprox(Blockout.Local(r1, foreAt));
        Check(foreOk, "Pyre entry has a warm fill behind the child, toward the camera",
            $"at={fore?.Position} want={foreAt} energy={fore?.LightEnergy} range={fore?.OmniRange} color={fore?.LightColor}", "levels");
        var right = pyre.FindChild("PyreRightFill", true, false) as OmniLight3D;
        var rightAt = new Vector3(r1.W * 0.5f - FestivalTuningLevels.PyreRightOffWall, 0.1f + FestivalTuningLevels.PyreRightAbove, 1.2f - FestivalTuningLevels.PyreRightCam);
        bool rightOk = right != null && right.LightColor.IsEqualApprox(new Color(FestivalTuningLevels.PyreRightFillColor))
            && Mathf.IsEqualApprox(right.LightEnergy, FestivalTuningLevels.PyreRightFillEnergy)
            && Mathf.IsEqualApprox(right.OmniRange, FestivalTuningLevels.PyreRightFillRange)
            && right.Position.IsEqualApprox(Blockout.Local(r1, rightAt));
        Check(rightOk, "Pyre entry has a warm fill off the right wall",
            $"at={right?.Position} want={rightAt} energy={right?.LightEnergy} range={right?.OmniRange}", "levels");
        Check(oven, "the Pyre oven mouth is a small iron glow with a rim",
            $"mouth={((mouth?.Mesh as BoxMesh)?.Size.ToString() ?? "none")} rim={((rim?.Mesh as BoxMesh)?.Size.ToString() ?? "none")}", "levels");
        var probe = new Node3D { Name = "PyreAmbientProbe" };
        AddChild(probe);
        FestivalTuningLevels.AttachNight(probe, true);
        var pyreNight = probe.GetNodeOrNull<WorldEnvironment>("WorldEnvironment")?.Environment;
        bool pyreAmbient = pyreNight != null && Mathf.IsEqualApprox(pyreNight.AmbientLightEnergy, FestivalTuningLevels.AmbientEnergy) && !pyreNight.GlowEnabled;
        RemoveChild(probe);
        probe.Free();
        Check(pyreAmbient, "Pyre night ambient is the tunable default and the room does not take the street glow",
            $"ambient={pyreNight?.AmbientLightEnergy} glow={pyreNight?.GlowEnabled}", "levels");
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

        {   // 12/16: the first bridge over r3's warm trench plays its room beat (hf_r3_both), once; r1 and r2 bridges do not
            StoryFlags.Clear("scene.hf_r3_both");
            bool before = !kit.Beats.Played.Contains("hf_r3_both");
            var lip3 = kit.Lips.FirstOrDefault(l => l.Room.Id == "hoar_r3");
            lip3?.Host.Apply(StatusIds.Chilled); kit.Step(0.1f); kit.Step(0.1f);   // the bridge grows in one step, the beat reads it on the next
            bool after = kit.Beats.Played.Count(x => x == "hf_r3_both") == 1;
            kit.Step(0.1f);
            bool once = kit.Beats.Played.Count(x => x == "hf_r3_both") == 1;
            kit.Step(5.1f);
            Check(lip3 != null && before && after && once, "levels (Hoarfrost kit): the first ice bridge over the Fire and Ice trench plays its beat once (hf_r3_both, written but unplayed before 12/16)",
                $"lip={lip3 != null} before={before} after={after} once={once} played=[{string.Join(",", kit.Beats.Played)}]", "levels");
        }

        {   // 12/16: r3's grille goes brittle under frost (hf_r3_gate) and breaks at a touch; Hoarfrost breaking the adept's ward plays hf_r3_ward
            StoryFlags.Clear("scene.hf_r3_gate"); StoryFlags.Clear("scene.hf_r3_ward");
            bool grille = kit.Grille != null && !kit.GrilleBrittle;
            var gAt = kit.Grille?.GlobalPosition ?? Vector3.Zero;
            kit.DebugChillGrille(); kit.Step(0.1f); kit.Step(0.1f);
            bool brittle = kit.GrilleBrittle && kit.Beats.Played.Contains("hf_r3_gate") && !kit.GrilleBroken;
            var pWas = P.GlobalPosition; var carrierWas = kit.LanternCarrier;
            kit.LanternCarrier = P;   // the kit reads the level's player; this level was built without one
            P.GlobalPosition = gAt + new Vector3(0f, 0f, -0.8f); kit.Step(0.1f);
            bool broken = kit.GrilleBroken && kit.Grille == null;
            P.GlobalPosition = pWas; kit.LanternCarrier = carrierWas;
            bool wardBeat = false;
            if (Elements.TryParse("Aqua", out var aqua))
            {
                var r3Adept = EnemyAI.Spawn(hoar, Blockout.BodyDef("cult_adept"), gAt + new Vector3(0f, 0f, 3f), 0f, null, "test:r3_adept");
                r3Adept.Freeze_(true);
                var ward = Remiris.AI.EnemyWard.Attach(r3Adept, aqua, 2);
                if (!hoar.FoesByRoom.ContainsKey("hoar_r3")) hoar.FoesByRoom["hoar_r3"] = new();
                hoar.FoesByRoom["hoar_r3"].Add(r3Adept);
                kit.Step(0.1f);
                bool notYet = !kit.Beats.Played.Contains("hf_r3_ward");
                ward.Break("test frost", Polarity.Kinetic); kit.Step(0.1f);
                wardBeat = notYet && kit.Beats.Played.Contains("hf_r3_ward");
                hoar.FoesByRoom["hoar_r3"].Remove(r3Adept); r3Adept.QueueFree();
            }
            Check(grille && brittle && broken && wardBeat, "levels (Hoarfrost kit) 12/16: frost turns r3's rusted grille brittle (hf_r3_gate) and a touch breaks it; Hoarfrost breaking the adept's Aqua ward plays hf_r3_ward",
                $"grille={grille} brittle={brittle} broken={broken} ward={wardBeat}", "levels");
        }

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
        // ---- 6. the Echo walker
        {
            var echoes = hoar.Echoes;
            var gEcho = echoes.First(e => e.Room.Id == "hoar_guide");
            var r1Echo = echoes.First(e => e.Room.Id == "hoar_r1");
            var r4Echo = echoes.First(e => e.Room.Id == "hoar_r4");
            StoryFlags.ClearPrefix("labyrinth.");
            hoar.Entered.Clear(); hoar.Cleared.Clear();
            hoar.Track(hoar.World(guide, new Vector3(0, 1, 3)), 0.1f);   // "on entry"
            gEcho.Step(0.5f); bool waits = gEcho.Now == EchoWalker.State.Waiting;
            gEcho.Step(0.6f); bool walks = gEcho.Now == EchoWalker.State.Walking && gEcho.Figures.Count == 2 && gEcho.Figures[0].Visible;
            var p0 = gEcho.Figures[0].GlobalPosition; gEcho.Step(2f);
            bool moves = gEcho.Figures[0].GlobalPosition.DistanceTo(p0) > 2f;
            for (int i = 0; i < 40 && gEcho.Now != EchoWalker.State.Done; i++) gEcho.Step(0.5f);
            bool ends = gEcho.Now == EchoWalker.State.Done && !gEcho.Figures[0].Visible;
            hoar.Track(hoar.World(hr1, new Vector3(0, 1, 3)), 0.1f);       // "first cast or 60 s"
            r1Echo.Step(5f); bool r1Waits = r1Echo.Now == EchoWalker.State.Waiting;
            r1Echo.Cast(); r1Echo.Step(0.1f); bool r1Cast = r1Echo.Now == EchoWalker.State.Walking;
            r4Echo.Begin(); for (int i = 0; i < 60 && r4Echo.Now != EchoWalker.State.Done; i++) r4Echo.Step(0.5f);
            bool sets = StoryFlags.Has("labyrinth.hoarfrost.echo");
            StoryFlags.ClearPrefix("labyrinth.");
            Check(echoes.Count == 7 && waits && walks && moves && ends && r1Waits && r1Cast && sets,
                "levels (Echo): each room's Echo waits for its cue (on entry, or the first cast or 60 s), walks its path as two figures of light, fades at the end, and sets the file's flag (the fork's labyrinth.hoarfrost.echo)",
                $"echoes={echoes.Count} entry={waits}/{walks}/{moves}/{ends} cast={r1Waits}/{r1Cast} sets={sets}", "levels");
        }

        // ---- 7. Edda: the power grant, her talk, the lantern, the squeeze and the thaw
        {
            var edda = kit.Edda;
            StoryFlags.ClearPrefix("power.hoarfrost"); StoryFlags.ClearPrefix("hoar_");
            if (kit.Carrying) kit.ToggleLantern();
            bool found = edda != null && edda.Body != null && edda.Now == EddaScene.State.Frozen;
            edda?.Begin();
            bool card = edda?.Ui?.CardOpen == true && edda.Ui.CardTitle == EddaScene.GrantTitle;
            edda.Ui.Choice = 0; edda.Step(0.1f);
            bool granted = StoryFlags.Has(EddaScene.GrantFlag) && edda.Now == EddaScene.State.Talking && edda.Ui.CardTitle == EddaScene.GuideName;
            edda.Ui.Choice = 0; edda.Step(0.1f);   // "Give it here."
            bool lantern = edda.TookLantern && kit.Carrying && StoryFlags.Has("hoar_lantern_carried");
            for (int i = 0; i < 4 && edda.Now == EddaScene.State.Talking; i++) { edda.Ui.Choice = 0; edda.Step(0.1f); }
            bool done = edda.Now == EddaScene.State.Waiting && edda.Path.StartsWith("ask>take");
            kit.Step(0.05f);
            bool blocked = kit.SqueezeGate != null && kit.SqueezeBlocked;
            kit.ToggleLantern(); kit.Step(0.05f);
            bool passes = !kit.SqueezeBlocked;
            StoryFlags.Set("hoar_lantern_delivered"); StoryFlags.Set("labyrinth.hoarfrost.keeper");
            edda.Step(0.1f);
            bool thawed = edda.Now == EddaScene.State.Thawed && StoryFlags.Has(EddaScene.ThawFlag);
            StoryFlags.ClearPrefix("labyrinth."); StoryFlags.ClearPrefix("hoar_"); StoryFlags.ClearPrefix("power.hoarfrost");
            Check(found && card && granted && lantern && done && blocked && passes && thawed,
                "levels (Edda): walking up to Edda grants Hoarfrost on a card, her talk runs from data/dialogue and 'Give it here' puts the lantern in hand; the r4 squeeze is shut while carrying it and open once it is set down; lantern home and the Keeper down thaws her",
                $"found={found} card={card} granted={granted} lantern={lantern} talk={done} ({edda?.Path}) squeeze={blocked}/{passes} thawed={thawed}", "levels");
        }
        hoar.QueueFree();
        await Frames(2);

        await OpenScaleTests(origin);
        await FestivalCourseTests(origin);
    }

    async Task OpenScaleTests(Vector3 origin)
    {
        // ---- 8. Volt, Aqua, Thrum on the same loader
        string report = ""; bool ok = true;
        foreach (var name in new[] { "volt", "aqua", "thrum" })
        {
            var lv = Blockout.Build(this, name, origin, null, spawnFoes: name == "volt");
            await Frames(4);
            var badPads = lv.Data.AllRooms.Where(r => !(FloorY(lv.World(r, new Vector3(r.Radius * 0.55f, 6, -r.Radius * 0.35f))) is { } y && Mathf.Abs(y - (origin.Y + r.At.Y)) < 0.7f)).Select(r => r.Id).ToList();
            bool pads = badPads.Count == 0;
            var first = lv.Data.Rooms[0];
            string entered = "";
            lv.RoomEntered += id => entered += id + ",";
            lv.Track(lv.World(first, new Vector3(0, 1, 0)), 0.1f);
            lv.Track(lv.World(lv.Data.Rooms[1], new Vector3(0, 1, 0)), 0.1f);
            bool events = entered == $"{first.Id},{lv.Data.Rooms[1].Id}," && lv.Cleared.Contains(first.Id);
            var (kp, _) = lv.KeeperSpot;
            bool keeper = FloorY(kp + Vector3.Up * 3f) is { } ky && Mathf.Abs(ky - (origin.Y + lv.Data.Keeper.At.Y)) < 0.7f;
            bool ground = lv.OpenGround.Size.X >= lv.Data.WorldSize.X - 1f && FloorY(lv.ToGlobal(new Vector3(lv.OpenGround.Position.X + 5f, 6f, lv.OpenGround.Position.Y + 5f))) is { };
            bool extra = name switch
            {
                "volt" => !lv.Doors["v1_arch"].Open && lv.FoesByRoom.Values.Sum(l => l.Count) == lv.Data.AllRooms.Sum(r => r.Foes.Count) && lv.GetTree().GetNodesInGroup("vk_switches").Count == 6,
                "aqua" => lv.Markers.ContainsKey("tide") && lv.GetTree().GetNodesInGroup("a4_sludge").Count == 6,
                _ => lv.Doors.Values.Count(d => d.Kind == "door_asks" && !d.Open) == 3,
            };
            if (name == "volt") { lv.SetState("v1_pylon.charged"); extra &= lv.Doors["v1_arch"].Open; }
            report += $"{name}: pads={pads} {string.Join("/", badPads)} events={events} keeper={keeper} ground={ground} extra={extra}; ";
            ok &= pads && events && keeper && ground && extra;
            lv.QueueFree();
            await Frames(2);
        }
        report += await OpenKitTests(origin);
        ok &= _openKitsOk;
        Check(ok, "levels (open scale): Volt, Aqua and Thrum build as one pocket world each: open ground at least the file's size, a pad at every site's height and the Keeper's, site events, the charge arch opening on its state, ringed switches, sludge segments, the Aqua tide and Thrum's asking doors",
            report, "levels");

        // ---- 9. the moon prison
        {
            var mp = Blockout.Build(this, "moon_prison", origin, null, spawnFoes: false);
            await Frames(4);
            var h2 = mp.Data.RoomById("moon_hall2"); var h3 = mp.Data.RoomById("moon_hall3"); var lr = mp.Data.RoomById("moon_last_room");
            float? rampMid = FloorY(mp.World(h3, new Vector3(0, 20, 60))), shelf = FloorY(mp.World(h2, new Vector3(0, 20, 59)));
            bool ramp = rampMid is { } rm && Mathf.Abs(rm - (origin.Y + 16f + 12f)) < 0.8f;
            bool high = shelf is { } sh && Mathf.Abs(sh - (origin.Y + 16f)) < 0.7f;
            var seal = mp.Doors["c_door"];
            bool shut = !seal.Open;
            StoryFlags.Set("campaign.cassius.dead"); mp.Track(mp.World(lr, new Vector3(0, 1, 5)), 0.1f);
            bool opens = seal.Open;
            StoryFlags.ClearPrefix("campaign.cassius");
            int sockets = mp.GetTree().GetNodesInGroup("stair_socket").Count, places = mp.GetTree().GetNodesInGroup("ending_place").Count;
            bool window = mp.Markers.ContainsKey("window");
            bool lastFloor = FloorY(mp.World(lr, new Vector3(30, 5, 50))) is { } lf && Mathf.Abs(lf - (origin.Y + 40f)) < 0.7f;
            Check(ramp && high && shut && opens && sockets == 7 && places == 5 && window && lastFloor,
                "levels (moon prison): the halls build with hall 3's rising floor, hall 2's door high on its end wall with a shelf to reach it, the sealed door opening when Cassius is dead, and the window room's floor, window and five ending places (seven sockets on the Stair of Seven)",
                $"ramp={rampMid} shelf={shelf} door={shut}/{opens} sockets={sockets} places={places} window={window} floor={lastFloor}", "levels");
            mp.QueueFree();
            await Frames(2);
        }
        await GravityLightTests(origin);
        await DrawWalkTest();
        await SidesEndingsRebirthTests(origin);
        await FiveSidesTests(origin);
        await HoarfrostPolishTests(origin);
        await TowerAndOvertimeTests(origin);
        await SliceTests(origin);
        await OriginTests(origin);
        await Act2SpacesTests(origin);
        await OuterRegionTests(origin);
    }

    bool _openKitsOk;

    /// <summary>The open sites' puzzle pieces, through Hit (a cast landing) and Step, with the player's feet set by hand.</summary>
    async Task<string> OpenKitTests(Vector3 origin)
    {
        string rep = "";
        StoryFlags.ClearPrefix("power."); StoryFlags.ClearPrefix("labyrinth.");
        // ---- Volt
        var v = Blockout.Build(this, "volt", origin, null, spawnFoes: false);
        await Frames(3);
        var vk = (VoltKit)v.Kit;
        Vector3 Obj(Blockout b, string id) { var r = b.Data.AllRooms.First(x => x.Objects.Any(o => o.Id == id)); return b.World(r, r.Objects.First(o => o.Id == id).Pos); }
        vk.Feet = Obj(v, "v1_pylon") + Vector3.Back; vk.Step(0.1f);
        bool vSource = StoryFlags.Has("power.volt");
        vk.Hit(Polarity.Electrostatic, Obj(v, "v1_pylon")); vk.Step(0.1f);
        bool arch = v.Doors["v1_arch"].Open;
        vk.Feet = Obj(v, "v2_wire"); vk.Hit(Polarity.Electrostatic, Obj(v, "v2_wire")); vk.Step(1.2f);
        bool stops = !vk.WireLive;
        vk.Feet = Obj(v, "v2_break"); vk.Hit(Polarity.Kinetic, Obj(v, "v2_break")); vk.Step(1.2f);
        bool ice = vk.IceFails == 1 && !vk.WireLive;
        vk.Hit(Polarity.Electrostatic, Obj(v, "v2_wire") + (Obj(v, "v2_break") - Obj(v, "v2_wire")) * 0.0f); vk.Hit(Polarity.Electrostatic, Obj(v, "v2_break")); vk.Step(0.5f); vk.Step(0.6f);
        bool wire = vk.WireLive && v.States.Contains("v2_switch.closed");
        vk.Throw(2);
        bool wrong = vk.BoardResets == 1 && vk.Board.All(b => !b);
        foreach (var k in vk.Order) vk.Throw(k);
        bool board = v.States.Contains("v3_board.done");
        vk.Feet = v.World(v.Data.RoomById("volt_r5"), Vector3.Zero); v.Track(vk.Feet.Value + Vector3.Up, 0.1f);
        for (int i = 0; i < 60; i++) vk.Step(0.5f);
        bool ridge = !v.States.Contains("v5_switches.done") && vk.RidgeSwitches.All(x => !x);   // left alone, the sky never does it for you
        vk.DebugBare = true;
        for (int k = 0; k < 3; k++)
        {   // steel out beside each switch until the ground lights, then away
            for (int i = 0; i < 80 && !vk.RidgeSwitches[k]; i++) { vk.Feet = vk.RidgeAt(k) + Vector3.Back * (vk.Warned ? 4f : 1f); vk.Step(0.1f); }
        }
        vk.DebugBare = false;
        ridge &= v.States.Contains("v5_switches.done") && vk.StrikesTaken == 0 && vk.Lured >= 3;
        // the circuit: hold break 0 with Volt for 4 s, leave break 1 early (drops), then Aqua's wet bridge carries it
        var r6 = v.Data.RoomById("volt_r6");
        var breaks = vk.Pieces.Where(p => p.Kind == "circuit_break").Select(p => p.At).ToList();
        vk.Feet = breaks[0];
        for (int i = 0; i < 10 && vk.CircuitAt == 0; i++) { vk.Hit(Polarity.Electrostatic, breaks[0]); vk.Step(0.5f); }
        bool held = vk.CircuitAt == 1;
        vk.Feet = breaks[1]; vk.Hit(Polarity.Electrostatic, breaks[1]); vk.Step(0.5f); vk.Feet = v.World(r6, Vector3.Zero); vk.Step(1f);
        bool drop = vk.CircuitDrops == 1 && vk.CircuitAt == 0;
        for (int b = 0; b < 3; b++) { vk.Hit(Polarity.Aqua, breaks[b]); for (int i = 0; i < 10 && vk.CircuitAt == b; i++) vk.Step(0.5f); }
        bool circuit = v.States.Contains("v6_circuit.done");
        bool vOk = vSource && arch && stops && ice && wire && wrong && board && ridge && held && drop && circuit;
        rep += $"VOLT source={vSource} arch={arch} wire={stops}/{ice}/{wire} board={wrong}/{board} ridge={ridge} circuit={held}/{drop}/{circuit}; ";
        v.QueueFree(); await Frames(2);
        // ---- Aqua
        var a = Blockout.Build(this, "aqua", origin, null, spawnFoes: false);
        await Frames(3);
        var ak = (AquaKit)a.Kit;
        ak.Feet = a.World(a.Data.RoomById("aqua_r1"), Vector3.Zero); ak.Step(0.1f);   // 12/31: where a body can stand, at the pool's ground (the crab is drawn three metres down)
        ak.Hit(Polarity.Aqua, Obj(a, "a1_crab"));
        bool crab = StoryFlags.Has("power.aqua") && ak.CrabHealed && a.States.Contains("a1_crab.healed");
        bool lever0 = !ak.PullLever();
        var r2 = a.Data.RoomById("aqua_r2");
        ak.Hit(Polarity.Aqua, a.World(r2, new Vector3(-10, 0, 0))); bool lowered = ak.Halls == AquaKit.HallStep.Lowered;
        bool lever = ak.PullLever();
        ak.Hit(Polarity.Aqua, a.World(r2, new Vector3(-10, 0, 0)));
        bool halls = ak.Halls == AquaKit.HallStep.Raised && a.States.Contains("a2_halls.done");
        ak.Hit(Polarity.Thermal, Obj(a, "a3_face")); ak.Step(0.1f);
        bool hitNothing = ak.FaceHeal == 0f;
        // world chemistry pass: the face waits for the three sludge basins at its feet to run clear
        ak.Hit(Polarity.Aqua, Obj(a, "a3_face"));
        bool fouled = ak.FaceBasinsFouled && ak.FaceHeal == 0f;
        for (int b = 0; b < 3; b++) for (int i = 0; i < 3; i++) Remiris.World.ElementWorld.ApplyElementAt(Obj(a, $"a3_basin_{b}") + Vector3.Up * 0.05f, Polarity.Aqua, 1.5f);
        a.Chemistry.TickPieces(0.5f); a.Chemistry.TickPieces(0.5f);
        for (int i = 0; i < 4; i++) ak.Hit(Polarity.Aqua, Obj(a, "a3_face"));
        ak.Step(0.1f);
        bool face = fouled && !ak.FaceBasinsFouled && a.States.Contains("a3_face.healed");
        var segs = ak.Pieces.Where(p => p.Kind == "sludge_block").ToList();
        foreach (var s in segs) for (int i = 0; i < 3; i++) ak.Hit(Polarity.Aqua, s.At);
        ak.Step(0.1f);
        bool sludge = segs.Count == 6 && a.States.Contains("a4_sludge.clean");
        ak.Feet = Obj(a, "a5_count") + Vector3.Back * 2f; a.Track(ak.Feet.Value + Vector3.Up, 0.1f); ak.Step(0.1f);
        bool count2 = ak.Wounded == 2 && !a.Doors["a5_count"].Open;
        ak.Settle(0, healed: false); ak.Settle(1, healed: false);
        bool count = ak.Wounded == 0 && a.Doors["a5_count"].Open;
        var wave = a.World(a.Data.RoomById("aqua_r6"), Vector3.Zero);
        ak.Hit(Polarity.Kinetic, wave); ak.Step(0.1f);
        bool frozen = ak.WaveOpen > 5f && ak.WaveHow == "frozen";
        ak.Step(7f); bool shut = ak.WaveOpen <= 0f;
        ak.Hit(Polarity.Aqua, wave); ak.Hit(Polarity.Kinetic, wave); ak.Step(0.1f);
        bool archW = ak.WaveHow == "arch" && ak.WaveOpen > 19f;
        ak.TideT = LevelTuning.TideSeconds * 0.5f - 0.1f; ak.Step(0.1f);
        float high = ak.TideLevel; ak.Step(LevelTuning.TideSeconds * 0.5f);
        bool tide = Mathf.Abs(high - LevelTuning.TideHigh) < 0.02f && Mathf.Abs(ak.TideLevel - LevelTuning.TideLow) < 0.02f && a.Markers["tide"].Position.Y < 0.15f;
        bool aOk = crab && lever0 && lowered && lever && halls && hitNothing && face && sludge && count2 && count && frozen && shut && archW && tide;
        rep += $"AQUA crab={crab} halls={lever0}/{lowered}/{lever}/{halls} face={hitNothing}/{face} sludge={sludge} wounded={count2}/{count} wave={frozen}/{shut}/{archW} tide={tide} ({high:0.00}/{ak.TideLevel:0.00}); ";
        a.QueueFree(); await Frames(2);
        // ---- Thrum
        var t = Blockout.Build(this, "thrum", origin, null, spawnFoes: false);
        await Frames(3);
        var tk = (ThrumKit)t.Kit;
        tk.Feet = Obj(t, "t1_tree") + Vector3.Back;
        tk.Hit(Polarity.Resonant, Obj(t, "t1_tree")); tk.Step(0.3f);
        bool half = !tk.Answered;
        tk.Hit(Polarity.Resonant, Obj(t, "t1_tree")); tk.Step(0.3f);
        bool answered = tk.Answered && StoryFlags.Has("power.thrum");
        int rot = tk.Rotation; tk.Step(LevelTuning.TreeShiftSeconds + 0.1f);
        bool shifts = tk.Rotation == rot + 1;
        tk.Hit(Polarity.Resonant, t.World(t.Data.RoomById("thrum_r2"), Vector3.Zero)); tk.Step(0.1f);
        bool pulse = tk.Shown > 5f;
        bool item = tk.Give("t3_door") && t.Doors["t3_door"].Open;
        tk.Hit(Polarity.Thermal, Obj(t, "t5_door"));
        bool charge = t.Doors["t5_door"].Open && WorldState.GetInt("thrum.weak.thermal") == 1;
        bool health = tk.Give("t6_door") && t.Doors["t6_door"].Open;
        tk.Hit(Polarity.Resonant, Obj(t, "t4_wall")); bool found = tk.WallFound && !tk.WallOpen;
        tk.Hit(Polarity.Electrostatic, Obj(t, "t4_wall")); bool wall = tk.WallOpen && t.States.Contains("t4_wall.open");
        bool tOk = half && answered && shifts && pulse && item && charge && health && found && wall;
        rep += $"THRUM tree={half}/{answered} trees={shifts}/{pulse} doors={item}/{charge}/{health} wall={found}/{wall}; ";
        t.QueueFree(); await Frames(2);
        WorldState.Set("thrum.weak.thermal", 0);
        StoryFlags.ClearPrefix("power."); StoryFlags.ClearPrefix("labyrinth.");
        // ---- Dawnlight and Draw load and build
        string more = "";
        bool built = true;
        foreach (var name in new[] { "dawnlight", "draw" })
        {
            var lv = Blockout.Build(this, name, origin, null, spawnFoes: false);
            await Frames(3);
            bool floor = lv.Data.Rooms.Take(3).All(r => FloorY(lv.World(r, r.Open ? new Vector3(r.Radius * 0.5f, 6, 0) : new Vector3(0, 0.9f, Mathf.Min(2f, r.L * 0.5f)))) is { } y && Mathf.Abs(y - (origin.Y + r.At.Y)) < 0.8f);
            built &= lv.Data.Errors.Count == 0 && floor && lv.Data.Keeper != null;
            more += $"{name}: rooms={lv.Data.Rooms.Count} errors={lv.Data.Errors.Count} floor={floor}; ";
            lv.QueueFree(); await Frames(2);
        }
        rep += more;
        _openKitsOk = vOk && aOk && tOk && built;
        return rep;
    }

    async Task FestivalCourseTests(Vector3 origin)
    {
        // ---- 10. the Festival escape course
        StoryFlags.ClearPrefix("fest.");
        var lv = Blockout.Build(this, "festival", origin, null, spawnFoes: true);
        await Frames(4);
        var c = lv.Course;
        var night = c.GetNodeOrNull<WorldEnvironment>("WorldEnvironment")?.Environment;
        var sky = night?.Sky?.SkyMaterial as ProceduralSkyMaterial;
        var head = c.FindChild("SouthLamp0Head", true, false) as MeshInstance3D;
        var lamp = c.FindChild("SouthLamp0", true, false) as OmniLight3D;
        bool lantern = head?.Mesh is SphereMesh lampBall && Mathf.IsEqualApprox(lampBall.Radius, 0.18f)
            && head.MaterialOverride is StandardMaterial3D headMat && headMat.EmissionEnabled
            && headMat.Emission.IsEqualApprox(new Color(FestivalTuningLevels.LampHead))
            && Mathf.IsEqualApprox(headMat.EmissionEnergyMultiplier, 4f)
            && lamp != null && Mathf.IsEqualApprox(lamp.LightEnergy, FestivalTuningLevels.LampEnergy);
        bool skyGrad = sky != null && sky.SkyTopColor.IsEqualApprox(new Color(FestivalTuningLevels.SkyTop))
            && sky.SkyHorizonColor.IsEqualApprox(new Color(FestivalTuningLevels.SkyHorizon))
            && Mathf.IsEqualApprox(night.AmbientLightEnergy, FestivalTuningLevels.AmbientEnergy)
            && !night.GlowEnabled;
        bool brassLines = c.FindChild("EastSpokeBrass0", true, false) != null && c.FindChild("PlazaBrassE", true, false) != null;
        var spoke = c.FindChild("EastSpoke", true, false) as CsgBox3D;
        bool streetSlab = spoke?.Material is StandardMaterial3D streetMat && streetMat.AlbedoColor.IsEqualApprox(new Color("#5C5650"));
        var curb = c.FindChild("EastCurbN", true, false) as CsgBox3D;
        bool curbOk = curb?.Material is StandardMaterial3D curbMat && curbMat.AlbedoColor.IsEqualApprox(new Color(FestivalTuningLevels.FlagCurb));
        Check(streetSlab && curbOk, "festival street is the solid slab and the east curb is slate",
            $"street={spoke?.Material} curb={curb?.Name}", "levels");
        bool built = c != null && c.Beats.Count == 14 && lv.Data.Errors.Count == 0 && lv.Start.DistanceTo(c.StartFor("family")) < 0.01f
            && night != null && night.FogEnabled && night.TonemapMode == Godot.Environment.ToneMapper.Filmic && !night.GlowEnabled
            && c.GetNodeOrNull<DirectionalLight3D>("DuskSun") != null;
        Check(skyGrad && lantern && brassLines, "festival night sky is a procedural gradient and each lamp head is a lantern",
            $"sky={sky?.SkyTopColor}/{sky?.SkyHorizonColor} curve={sky?.SkyCurve} energy={sky?.SkyEnergyMultiplier} fogSky={night?.FogSkyAffect} ambient={night?.AmbientLightEnergy} head={((head?.Mesh as BoxMesh)?.Size.ToString() ?? "none")} lamp={lamp?.LightEnergy} brass={brassLines}", "levels");
        float? flat = FloorY(c.W(60f, 9f, 2f)), roof = FloorY(c.W(-5f, -22f, 3f)), street = FloorY(c.W(70f, 0f, 3f)), alley = FloorY(c.W(95f, -20f, 3f));
        bool floors = flat is { } fl && Mathf.Abs(fl - origin.Y) < 0.3f && roof is { } ro && Mathf.Abs(ro - (origin.Y + 1.1f)) < 0.2f
                      && street is { } st && Mathf.Abs(st - origin.Y) < 0.3f && alley is { } al && Mathf.Abs(al - origin.Y) < 0.3f;
        string order = "", talks = "", stairCue = "";
        c.BeatReached += id => order += id + ",";
        c.CutsceneCue += id => stairCue = id;
        c.DoorTalk += id => talks += id + ",";
        c.HoodedPull += id => talks += id + ",";
        c.ScriptedGrab += id => talks += id + ",";
        // stand still in the flat for 5 s: the move picture
        var start = c.Start;
        for (int i = 0; i < 6; i++) c.Step(start, 1f, false);
        bool prompt = c.MovePromptShown;
        // the plaza bell: a rock landing on it rings it, and the guard turns to look
        var bell = c.Pieces["plaza_bell"];
        WorldNoise.Emit(GetTree(), bell.GlobalPosition + Vector3.Down * 0.2f, 1f, "rock");
        bool rang = c.BellRings == 1 && c.GuardLooked && StoryFlags.Has("fest.bell_rung");
        // walk every beat in file order
        foreach (var b in c.Beats) c.Step(c.W(b.At.X, b.At.Y, 0.1f), 0.05f, false);
        bool all = c.Beats.All(b => b.Reached) && order.Split(',', System.StringSplitOptions.RemoveEmptyEntries).Length == 14 && talks.Contains("pro_hooded") && talks.Contains("grab_corner") && c.Pulled;
        // the lamp row darkens one lamp at a time; the dark side reads dark to the Thralls
        for (int i = 0; i < 30; i++) c.Step(c.W(150f, -40f, 0.1f), 0.5f, false);
        bool dark = c.LampsOut == 10 && c.LightAt(c.W(62f, -3.5f, 0.1f)) == 0f && c.LightAt(c.W(42.7f, 4f, 0.1f)) == 1f && c.LightAt(c.W(0f, 5f, 0.1f)) == 1f;
        // the spare was walked past (the beat walk went on to x > 128 without lifting or taking)
        bool past = c.Spare == "past" && StoryFlags.Has("fest.mercy.left") && StoryFlags.Has("course.fest.spare.walk");
        // the hidden ways: the cart is a hide spot, the barrel too
        bool hides = HideSpot.At(c.W(35f, -20f, 0f)) != null && HideSpot.At(c.W(160f, -43f, 0f)) != null;
        // the Citadel stair top ends the run
        c.Step(c.W(228f, -75f, 2.2f), 0.05f, false);
        bool notYet = !c.Done;   // the stair top leads into the Lockdown gate room; the run ends when its talk ends
        c.Step(c.W(236f, -75f, 2.2f), 0.05f, false);
        if (c.Talk.Running) c.Talk.Through();
        bool won = notYet && c.Done && StoryFlags.Has("fest.escape.done");
        int foes = c.Foes.Count, lampsOut = c.LampsOut;
        bool steps = c.FindChildren("*", "", true, false).Any(n => n.Name.ToString().StartsWith("SpineStair"));
        lv.QueueFree();
        await Frames(2);
        // a second run: lifting the frame instead
        StoryFlags.ClearPrefix("fest.");
        var lv2 = Blockout.Build(this, "festival", origin, null, spawnFoes: false);
        await Frames(2);
        var c2 = lv2.Course;
        foreach (var b in c2.Beats.TakeWhile(b => b.Data.Id != "spine_street")) c2.Step(c2.W(b.At.X, b.At.Y, 0.1f), 0.05f, false);
        var nearFrame = c2.Pieces["spare_frame"].GlobalPosition + Vector3.Back * 0.5f;
        for (int i = 0; i < 5; i++) c2.Step(nearFrame, 0.5f, true);
        bool lift = c2.Spare == "lift" && StoryFlags.Has("fest.mercy.public");
        lv2.QueueFree();
        await Frames(2);
        StoryFlags.ClearPrefix("fest."); WorldState.Set("heart.major.01", "");
        var stairBeat = c.Beats.First(b => b.Data.Id == "citadel_stair");
        var foot = FestivalCourse.Spots["citadel_stair"];
        bool stairWords = stairBeat.Data.Teaches == "The first fight and the parry" && stairBeat.Data.Status == "Partial (blade, Pack Hunter, bite built; cutscene data only)"
            && foot.at == new Vector2(225f, -75f) && Mathf.IsEqualApprox(foot.radius, 4f);
        bool stairCut = steps && stairCue == "cs_p_citadel_stair" && order.Contains("citadel_stair") && won && stairWords;
        Check(stairCut, "citadel stair has its collision steps, the beat plays cs_p_citadel_stair, and the run still finishes",
            $"steps={steps} cue={stairCue} won={won}", "levels");
        Check(built && floors && prompt && rang && all && dark && past && hides && won && lift && foes == 9,
            "levels (Festival escape): the beat file builds one walkable course (flat, plaza, stall roofs at 1.1 m, lamp row, bell alley, cross street, spine and stair); every beat is reached in order with its talk, pull and grab cues; the move picture shows after 5 s still; a rock rings the bell and the guard looks; the south lamps go out one by one and read dark; the spare is walked past or lifted (2 s hold); the stair top ends the run",
            $"built={built} floors={flat}/{roof}/{street}/{alley} prompt={prompt} bell={rang} beats={order} cues={talks} dark={dark} ({lampsOut}) spare={past}/{lift} hides={hides} won={won} foes={foes}", "levels");
    }
}
