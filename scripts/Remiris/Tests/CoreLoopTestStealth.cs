using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Characters;
using Remiris.AI;
using Remiris.Core;
using Remiris.Field;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 living world r7 (OPTION, 12/04): the companion out of combat (Story/CompanionLife.cs, tag complife) and the
/// open world's stealth layer (AI/StealthWorld.cs, tag stealth).</summary>
public partial class CoreLoopTest
{
    async Task CompanionLifeTests()
    {
        ReleaseAll();
        bool keepAuto = ElementWorld.AutoStep, keepClimate = ElementWorld.ClimateOn;
        ElementWorld.AutoStep = false; ElementWorld.ClimateOn = false;
        ElementWorld.Reset();
        var home = new Vector3(-30f, 0.05f, -55f);
        await Place(home, 0f, 10);
        P.DebugIFrames(600f);
        bool wasRecruited = StoryFlags.Has(Companion.FlagRecruited);
        StoryFlags.Set(Companion.FlagRecruited);
        StoryFlags.ClearPrefix(Companion.FlagDead); StoryFlags.ClearPrefix(Companion.FlagSoul);
        if (Companion.Instance != null && IsInstanceValid(Companion.Instance)) { Companion.Instance.QueueFree(); await Frames(2); }
        var c = Companion.SpawnBeside(_main, P);
        await Frames(3);
        var cc = c.Combat;
        c.Who = "kaelin";
        float idleWas = CompanionCombat.IdleAfter, restWas = CompanionCombat.RestAfter;
        CompanionCombat.IdleAfter = 1f; CompanionCombat.RestAfter = 3f;
        var kindWas = CompanionCombat.PlaceKindNear;
        CompanionCombat.PlaceKindNear = _ => "";
        bool activeWas = Weather.Active; var forcedWas = Weather.Forced;
        Weather.Active = false;
        var playerAtWas = WorldMap.PlayerAt;
        var made = new List<Node>();
        async Task Still(float s) { for (float t = 0; t < s; t += 1f / 60f) await Frame(); }
        try
        {
            // ---- the player stops: she steps off, looks round, then sits down
            await Still(0.3f);
            await Still(1.8f);
            bool idle = cc.Mode == "idle" && cc.Pose is "look" or "walk";
            await Still(3f);
            bool sits = cc.Mode == "idle" && cc.Pose == "sit_ground" && Flat(c.GlobalPosition - P.GlobalPosition).Length() is > 1.5f and < 3.5f;
            Check(idle && sits, "companion life when the player stands still she steps off a little, looks round, and after a while sits on the ground",
                $"idle={idle} sits={sits} mode={cc.Mode} pose={cc.Pose} d={Flat(c.GlobalPosition - P.GlobalPosition).Length():0.0}", "complife");

            // ---- a campfire: she sits on the far side of it, facing it
            var fire = new Node3D { Name = "TestCampfire" }; _main.AddChild(fire); made.Add(fire);
            fire.GlobalPosition = home + new Vector3(4f, 0f, 0f); fire.AddToGroup("campfire");
            float warmWas = CompanionCombat.WarmFirst; CompanionCombat.WarmFirst = 1f;
            var clipsSeen = new HashSet<string>();
            for (float t = 0; t < 6f; t += 1f / 60f) { await Frame(); if (cc.IdleClipNow != "") clipsSeen.Add(cc.IdleClipNow); }
            CompanionCombat.WarmFirst = warmWas;
            bool clips = !HumanRig.HasClip("HR_ID_sit_fire") || clipsSeen.Contains("HR_ID_warm_hands") && clipsSeen.Contains("HR_ID_sit_fire");
            float ring = Flat(c.GlobalPosition - fire.GlobalPosition).Length();
            bool atFire = cc.Mode == "fire" && cc.Pose == "sit" && Mathf.Abs(ring - CompanionCombat.FireRing) < 0.5f && cc.FaceAt is { } fa && Flat(fa - fire.GlobalPosition).Length() < 0.5f;
            Check(atFire && clips, "companion life near a campfire she sits by it, facing the flames (the art thread's idles: she warms her hands, then sits)",
                $"mode={cc.Mode} pose={cc.Pose} ring={ring:0.0} sits={cc.FireSits} clips={string.Join(",", clipsSeen)} hasClips={HumanRig.HasClip("HR_ID_sit_fire")}", "complife");
            fire.QueueFree(); made.Remove(fire);
            await Still(0.2f);

            // ---- sneaking: she crouches, drops behind, and picks the spot a watching foe sees least
            P.DebugCrouch(true);
            var fwd = P.FacingForward;
            var watcher = EnemyAI.Spawn(_main, "cultist", home - fwd * 14f, Mathf.Atan2(-fwd.X, -fwd.Z));   // facing the player's back
            made.Add(watcher);
            watcher.Freeze_(true);
            await Frames(2);
            await Still(2.5f);
            var straight = home - fwd * CompanionCombat.SneakBack;
            float seenHere = CompanionCombat.Seen(watcher, c.GlobalPosition), seenStraight = CompanionCombat.Seen(watcher, straight);
            float back = Flat(c.GlobalPosition - P.GlobalPosition).Length();
            bool sneak = cc.Mode == "sneak" && cc.Pose == "crouch" && back is > 2f and < 5f && seenHere < seenStraight && cc.SneakSpotsPicked > 0;
            Check(sneak, "companion life when the player sneaks she crouches, drops a few steps behind, and takes the spot behind them a watching foe sees least",
                $"mode={cc.Mode} pose={cc.Pose} back={back:0.0} seen={seenHere:0.00} straight={seenStraight:0.00} picks={cc.SneakSpotsPicked}", "complife");
            P.DebugCrouch(false);
            watcher.QueueFree(); made.Remove(watcher);
            await Still(0.5f);

            // ---- in town: she walks close at the player's pace, and when they stop she drifts to look at things
            CompanionCombat.PlaceKindNear = _ => "town";
            for (int i = 0; i < 150; i++) { P.GlobalPosition += P.FacingForward * 0.04f; await Frame(); }
            float close = Flat(c.GlobalPosition - P.GlobalPosition).Length();
            bool town = cc.Mode == "town" && cc.Pose == "walk" && close < 2.4f;
            await Still(4.5f);
            bool browse = cc.Mode == "town" && cc.Pose == "browse";
            Check(town && browse, "companion life in town she walks close beside the player at their pace, and when they stop she wanders over to look at something near",
                $"town={town} close={close:0.0} browse={browse} pose={cc.Pose}", "complife");
            CompanionCombat.PlaceKindNear = _ => "";

            // ---- rain: no cover in the open field, so she hunches, hood up
            Weather.Active = true; Weather.Forced = WeatherKind.Rain;
            await Still(2.5f);
            bool hunch = cc.Pose == "hunch" && cc.Mode is "shelter" or "idle";
            Weather.Active = activeWas; Weather.Forced = forcedWas;
            Check(hunch, "companion life in rain with no cover near she hunches with her hood up", $"mode={cc.Mode} pose={cc.Pose}", "complife");

            // ---- places: the first time near a map place she says its line, once
            if (WorldMap.Places.Count == 0) WorldMap.Load();
            var pl = WorldMap.Places.FirstOrDefault(x => x.Kind == "landmark");
            bool placeOk = pl == null;
            if (pl != null)
            {
                CompanionField.AddLine("kaelin", "place." + pl.Id, "(test) I know this place.");
                StoryFlags.ClearPrefix($"companion.kaelin.field.place.{pl.Id}");
                CombatBarks.ResetTimers();
                WorldMap.PlayerAt = () => (pl.X, pl.Z);
                int l0 = cc.PlaceLines;
                await Still(0.3f);
                bool said = cc.PlaceLines == l0 + 1 && StoryFlags.Has($"companion.kaelin.field.place.{pl.Id}");
                await Still(0.3f);
                placeOk = said && cc.PlaceLines == l0 + 1;
                StoryFlags.ClearPrefix($"companion.kaelin.field.place.{pl.Id}");
            }
            Check(placeOk, "companion life the first time near a landmark she says its line, once", $"place={pl?.Id} lines={cc.PlaceLines}", "complife");
        }
        finally
        {
            P.DebugIFrames(0f);   // elements thread 12/04: the 600 s of i-frames leaked into later combat checks
            WorldMap.PlayerAt = playerAtWas;
            CompanionCombat.IdleAfter = idleWas; CompanionCombat.RestAfter = restWas; CompanionCombat.PlaceKindNear = kindWas;
            Weather.Active = activeWas; Weather.Forced = forcedWas;
            P.DebugCrouch(false);
            foreach (var n in made) if (IsInstanceValid(n)) n.QueueFree();
            if (IsInstanceValid(c)) c.QueueFree();
            if (!wasRecruited) StoryFlags.Clear(Companion.FlagRecruited);
            ElementWorld.AutoStep = keepAuto; ElementWorld.ClimateOn = keepClimate;
            await Frames(2);
        }
    }

    async Task StealthWorldTests()
    {
        ReleaseAll();
        StealthWorld.Install();
        StealthWorld.Reset();
        if (StealthWorld.Paused)
        {   // an earlier test left a child body or its own light behind: say which, then clear it so this layer is the one tested
            GD.Print($"[stealth] paused on entry: plaza={Remiris.Levels.PlazaBoot.Instance != null} light={Perception.LightLevelAt?.Method.DeclaringType?.FullName} child={P.ChildMode}");
            if (P.ChildMode) P.SetChildMode(false);
            if (Remiris.Levels.PlazaBoot.Instance == null || !IsInstanceValid(Remiris.Levels.PlazaBoot.Instance)) Perception.ResetLight();
        }
        if (!LightSystem.Active && Remiris.Levels.PlazaBoot.Instance == null)
        {   // v10 polish: the opening's lamps hand the light back, whether the prologue clears them or its scene is just freed
            var keep = Perception.LightLevelAt;
            var plaza = new Node3D { Name = "FakePlaza" }; _main.AddChild(plaza);
            LightSystem.Build(plaza); bool owned = StealthWorld.Paused;
            LightSystem.Clear(); bool cleared = !StealthWorld.Paused;
            LightSystem.Build(plaza); plaza.QueueFree(); await Frames(2);
            bool freed = !StealthWorld.Paused && Perception.LightLevelAt == Perception.DefaultLight;
            Perception.LightLevelAt = keep;
            Check(owned && cleared && freed, "stealth the opening's lamps pause open-world stealth only while they stand: cleared or freed, the light hook comes back and stealth runs",
                $"owned={owned} cleared={cleared} freed={freed}", "stealth");
        }
        var home = new Vector3(-60f, 0.05f, -55f);
        await Place(home, 0f, 10);
        P.DebugIFrames(600f);
        bool activeWas = Weather.Active; var forcedWas = Weather.Forced;
        int clockWas = CityClock.Minutes;
        float searchWas = StealthWorld.SearchSeconds, waryWas = StealthWorld.WarySeconds;
        var made = new List<Node>();
        EnemyAI Foe(string def, Vector3 at, float yaw = 0f)
        {
            var e = EnemyAI.Spawn(_main, def, at, yaw);
            e.Freeze_(true);
            made.Add(e);
            return e;
        }
        try
        {
            // ---- Shadow: a Shroud hides the player from a foe that sees them plainly outside it
            var eye = Foe("cultist", home + new Vector3(0f, 0f, -9f), Mathf.Pi);   // facing +Z, at the player
            await Frames(4);
            bool plain = eye.Sense.CanSee(eye.Def, eye, eye.Eye, eye.Forward, P, out _);
            var shroud = new FieldZone { Name = "TestShroud", Kind = FieldZoneKind.LuminousShroud, Radius = 3f, Lifetime = 30f, HeldOpen = true };
            _main.AddChild(shroud); made.Add(shroud);
            shroud.GlobalPosition = P.GlobalPosition + Vector3.Up;
            await Frames(2);
            bool hid = !eye.Sense.CanSee(eye.Def, eye, eye.Eye, eye.Forward, P, out _) && StealthWorld.WorldSight(eye, P.GlobalPosition, null) <= StealthWorld.ShroudSight + 0.01f;
            Check(plain && hid, "stealth a Shroud (the Shadow power's darkness) hides the player from a foe 9 m off that sees them plainly outside it",
                $"plain={plain} hid={hid} blocked={eye.Sense.Blocked}", "stealth");
            shroud.QueueFree(); made.Remove(shroud);
            await Frames(2);

            // ---- night: in the dark the weather's night share holds; by a lamp or a fire the player is seen as by day
            WorldState.Set("clock.minutes", (CityClock.Day - 1) * 1440 + 23 * 60);
            Weather.Active = true; Weather.Forced = WeatherKind.Clear;
            var spot = home + new Vector3(25f, 0f, 0f);
            float dark = StealthWorld.WorldSight(null, spot, null);
            var lamp = new OmniLight3D { Name = "TestLamp", OmniRange = 10f, LightEnergy = 2f };
            _main.AddChild(lamp); made.Add(lamp);
            lamp.GlobalPosition = spot + Vector3.Up * 3f; lamp.AddToGroup(StealthWorld.LightGroup);
            await Frames(2);
            float lit = StealthWorld.WorldSight(null, spot, null);
            float night = Weather.SightMultAt(spot);
            Check(Mathf.IsEqualApprox(dark, 1f) && night < 0.9f && Mathf.Abs(lit * night - 1f) < 0.05f,
                "stealth at night the dark hides the player as the weather says; under a lit lamp they are seen as by day",
                $"dark={dark:0.00} lit={lit:0.00} nightSight={night:0.00}", "stealth");
            Weather.Active = activeWas; Weather.Forced = forcedWas;
            WorldState.Set("clock.minutes", clockWas);
            lamp.QueueFree(); made.Remove(lamp);

            // ---- a spotter sees the player and winds up the alarm: kin far past a shout come; the place stays hot, then cools
            StealthWorld.SearchSeconds = 1f; StealthWorld.WarySeconds = 1f;
            var c0 = home + new Vector3(0f, 0f, 30f);
            var spotter = Foe("cultist", c0); spotter.SetMeta("spotter", true);
            var near = Foe("cultist", c0 + new Vector3(6f, 0f, 0f));
            var far = Foe("cultist", c0 + new Vector3(0f, 0f, 45f));      // past a shout (20 m), inside the alarm (60 m)
            var thrall = Foe("thrall_pack", c0 + new Vector3(-8f, 0f, 0f)); // mindless and not the Cult's: never answers
            await Frames(2);
            int a0 = StealthWorld.Alarms, ans0 = StealthWorld.Answered, farHeard = far.CalloutsHeard, thrallHeard = thrall.CalloutsHeard;
            spotter.Target = P; spotter.Sense.LastKnown = P.GlobalPosition; spotter.Sense.HasLastKnown = true; spotter.Enter(AiState.Chase);
            for (int i = 0; i < 60 * 3; i++) await Frame();
            bool alarm = StealthWorld.Alarms == a0 + 1 && far.CalloutsHeard > farHeard && thrall.CalloutsHeard == thrallHeard
                         && StealthWorld.LevelAt(c0, WorldSide.Cult) == StealthWorld.Level.Alarm && StealthWorld.Tension(c0) > 0f && StealthWorld.AlarmNear(c0);
            spotter.Enter(AiState.Search); near.Enter(AiState.Search); far.Enter(AiState.Search);
            var faster = new List<string>();
            for (int i = 0; i < 60 * 5; i++)
            {
                await Frame();
                var l = StealthWorld.LevelAt(c0, WorldSide.Cult).ToString();
                if (faster.Count == 0 || faster[^1] != l) faster.Add(l);
            }
            bool cools = faster.Contains("Searching") && faster.Contains("Wary") && faster[^1] is "Calm" or "Wary";
            bool quick = StealthWorld.AwareMult(near) >= 1f;
            Check(alarm && cools && quick,
                "stealth a Cult lookout that sees the player sounds a horn: kin 45 m off (past a shout) come looking, a thrall does not; the place stays alarmed, then searches, then is wary, then calm, and the director feels it",
                $"alarm={alarm} alarms={StealthWorld.Alarms - a0} answered={StealthWorld.Answered - ans0} far={far.CalloutsHeard - farHeard} thrall={thrall.CalloutsHeard - thrallHeard} levels={string.Join(">", faster)}", "stealth");
            foreach (var e in new[] { spotter, near, far, thrall }) { e.QueueFree(); made.Remove(e); }
            await Frames(2);
            StealthWorld.Reset();

            // ---- cut down mid-horn: no alarm
            var c1 = home + new Vector3(40f, 0f, 30f);
            var s2 = Foe("cultist", c1); s2.SetMeta("spotter", true);
            var k2 = Foe("cultist", c1 + new Vector3(0f, 0f, 40f));
            await Frames(2);
            int heard2 = k2.CalloutsHeard;
            s2.Target = P; s2.Sense.LastKnown = P.GlobalPosition; s2.Sense.HasLastKnown = true; s2.Enter(AiState.Chase);
            for (int i = 0; i < 30; i++) await Frame();
            s2.Health.Damage(99999f, P);
            for (int i = 0; i < 60 * 3; i++) await Frame();
            Check(StealthWorld.Alarms == 0 && StealthWorld.AlarmsCut >= 1 && k2.CalloutsHeard == heard2,
                "stealth a lookout cut down before the horn sounds raises no alarm",
                $"alarms={StealthWorld.Alarms} cut={StealthWorld.AlarmsCut} heard={k2.CalloutsHeard - heard2}", "stealth");
        }
        finally
        {
            P.DebugIFrames(0f);   // elements thread 12/04: the 600 s of i-frames leaked into later combat checks
            StealthWorld.SearchSeconds = searchWas; StealthWorld.WarySeconds = waryWas;
            Weather.Active = activeWas; Weather.Forced = forcedWas;
            WorldState.Set("clock.minutes", clockWas);
            foreach (var n in made) if (IsInstanceValid(n)) n.QueueFree();
            StealthWorld.Reset();
            await Frames(2);
        }
    }

    /// <summary>r8: the guarded places' "slip past" back way (AI/StealthGates.cs). Tag stealth.</summary>
    async Task StealthGateTests()
    {
        ReleaseAll();
        StealthGates.Reset();
        var home = new Vector3(-60f, 0.05f, 25f);
        await Place(home, 0f, 10);
        P.DebugIFrames(600f);
        int clockWas = CityClock.Minutes;
        string gateWas = WorldState.Get("gate.vaults"), placeWas = WorldState.Get("place");
        var made = new List<Node>();
        var centre = home + new Vector3(0f, 0f, -55f);
        void Fresh() { WorldState.Set("gate.vaults", "refused"); WorldState.Set("gate.vaults.route", ""); WorldState.Set("place", ""); StoryFlags.Clear("gate.vaults.heard"); StoryFlags.Clear("gate.vaults.forced"); }
        async Task<bool> Walk(System.Action<int> midway)
        {
            for (int i = 0; i <= 100; i++)
            {
                P.GlobalPosition = home.Lerp(centre, i / 100f) with { Y = P.GlobalPosition.Y };
                if (i == 50) midway?.Invoke(i);
                StealthGates.Tick("vaults", centre, P);
                await Frame();
            }
            return true;
        }
        try
        {
            WorldState.Set("clock.minutes", (CityClock.Day - 1) * 1440 + 23 * 60);
            P.DebugCrouch(true);
            await Frames(6);
            var guard = EnemyAI.Spawn(_main, "cultist", centre + new Vector3(9f, 0f, 0f), -Mathf.Pi / 2f);   // looking away, east
            guard.Freeze_(true); made.Add(guard);
            await Frames(2);
            // clean
            Fresh();
            await Walk(null);
            bool clean = WorldState.Get("place") == "council_vaults" && WorldState.Get("gate.vaults.route") == "sneak" && !StoryFlags.Has("gate.vaults.heard") && StealthGates.Clean == 1;
            // heard: the guard grew suspicious on the way
            Fresh(); P.GlobalPosition = home + new Vector3(0f, 0f, 200f); StealthGates.Tick("vaults", centre, P); await Frame();
            guard.Sense.Awareness = 0f;
            await Walk(_ => guard.Sense.Awareness = 0.7f);
            guard.Sense.Awareness = 0f;
            bool heard = StoryFlags.Has("gate.vaults.heard") && WorldState.Get("place") != "council_vaults" && StealthGates.Heard == 1;
            // seen: a guard gave chase
            Fresh(); P.GlobalPosition = home + new Vector3(0f, 0f, 200f); StealthGates.Tick("vaults", centre, P); await Frame();
            await Walk(_ => { guard.Target = P; guard.Enter(AiState.Chase); });
            bool seen = !StoryFlags.Has("gate.vaults.heard") && WorldState.Get("place") != "council_vaults" && StealthGates.Failed == 1;
            guard.Enter(AiState.Idle);
            // by day it never begins
            Fresh(); P.GlobalPosition = home + new Vector3(0f, 0f, 200f); StealthGates.Tick("vaults", centre, P); await Frame();
            WorldState.Set("clock.minutes", (CityClock.Day - 1) * 1440 + 12 * 60);
            await Walk(null);
            bool day = WorldState.Get("place") != "council_vaults" && StealthGates.Clean == 1;
            Check(clean && heard && seen && day,
                "stealth slip past a guarded place: sneaking in at night unnoticed is clean (the Back Way step's place, no reckoning); noticed on the way, it is heard (the reckoning follows); seen, it fails and leaves the forcing fight; by day it never starts",
                $"clean={clean} heard={heard} seen={seen} day={day} counts={StealthGates.Clean}/{StealthGates.Heard}/{StealthGates.Failed}", "stealth");
        }
        finally
        {
            P.DebugIFrames(0f);   // elements thread 12/04: the 600 s of i-frames leaked into later combat checks
            P.DebugCrouch(false);
            WorldState.Set("clock.minutes", clockWas);
            WorldState.Set("gate.vaults", gateWas); WorldState.Set("gate.vaults.route", ""); WorldState.Set("place", placeWas);
            StoryFlags.Clear("gate.vaults.heard");
            foreach (var n in made) if (IsInstanceValid(n)) n.QueueFree();
            StealthGates.Reset();
            await Frames(2);
        }
    }
}
