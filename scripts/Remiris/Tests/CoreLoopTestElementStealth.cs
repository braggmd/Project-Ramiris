using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 world chemistry (OPTION, 12/04): the elements feed the stealth layer (World/Elements/ElementStealth.cs):
/// smoke and steam veils, a Shadow's dark pool, fire and lamps as light, Thrum as a noise lure, rain masking it. Tag chem.</summary>
public partial class CoreLoopTest
{
    async Task ElementStealthTests()
    {
        ReleaseAll();
        StealthWorld.Install(); ElementStealth.Install(); StealthWorld.Reset();
        bool keepAuto = ElementWorld.AutoStep, activeWas = Weather.Active; var forcedWas = Weather.Forced;
        int clockWas = CityClock.Minutes;
        ElementWorld.AutoStep = false;
        Weather.Active = false;
        ElementWorld.Reset();
        var home = new Vector3(-60f, 0.05f, -95f);
        await Place(home, 0f, 10);
        P.DebugIFrames(600f);
        var made = new List<Node>();
        EnemyAI Foe(string def, Vector3 at, float yaw = 0f, bool frozen = true)
        {
            var e = EnemyAI.Spawn(_main, def, at, yaw);
            e.Freeze_(frozen);
            made.Add(e);
            return e;
        }
        try
        {
            var eye = Foe("cultist", home + new Vector3(0f, 0f, -9f), Mathf.Pi);   // facing +Z, at the player
            await Frames(4);
            bool See() => eye.Sense.CanSee(eye.Def, eye, eye.Eye, eye.Forward, P, out _);

            // ---- smoke and steam: a thick veil between the foe and the player breaks its sight; when it clears, it sees again
            bool plain = See();
            var mid = home + new Vector3(0f, 1.2f, -4.5f);
            for (int i = 0; i < 6 && !ElementSmoke.Blocks(eye.Eye, P.SensePoint); i++) ElementSmoke.Puff(mid, 1f, false, harmless: true);
            bool smoke = !See() && eye.Sense.Blocked == "smoke";
            ElementSmoke.Reset();
            bool clear = See();
            for (int i = 0; i < 10 && !ElementSmoke.Blocks(eye.Eye, P.SensePoint); i++) ElementSmoke.SteamPuff(mid - Vector3.Up * 0.5f, 1f);
            bool steam = !See() && eye.Sense.Blocked == "smoke";
            ElementSmoke.Reset();
            Check(plain && smoke && clear && steam,
                "element stealth a thick smoke or steam veil between a foe and the player breaks its sight, and it sees them again once the veil clears",
                $"plain={plain} smoke={smoke} clear={clear} steam={steam} veils={ElementStealth.Veils}", "chem");

            // ---- a Shadow's pool of dark on the ground hides the player like a Shroud
            ElementWorld.Paint(P.GlobalPosition, new Vector2(4f, 4f), Surface.Grass, true);
            StoryFlags.Set("power.shadow");
            ElementWorld.ApplyElementAt(P.GlobalPosition, Polarity.Luminous, 1f, 1.5f);
            StoryFlags.Clear("power.shadow");
            bool pooled = ElementWorld.InDark(P.GlobalPosition) && StealthWorld.Shrouded(P.GlobalPosition);
            bool hid = !See() && StealthWorld.WorldSight(eye, P.GlobalPosition, null) <= StealthWorld.ShroudSight + 0.01f;
            ElementWorld.ApplyElementAt(P.GlobalPosition, Polarity.Luminous, 0.6f, 1.5f);   // Dawnlight clears it
            bool back = !ElementWorld.InDark(P.GlobalPosition) && See();
            Check(pooled && hid && back,
                "element stealth a Shadow's pool of dark on the ground hides the player like a Shroud; Dawnlight clears it and they are seen again",
                $"paused={StealthWorld.Paused} light={Perception.LightLevelAt?.Method.DeclaringType?.Name} pooled={pooled} hid={hid} back={back} blocked={eye.Sense.Blocked} cell={ElementWorld.CellAt(P.GlobalPosition)?.Now} feet={P.GlobalPosition}", "chem");

            // ---- at night a burning house lights its yard and a lit field lamp its pool; doused, both go dark
            WorldState.Set("clock.minutes", (CityClock.Day - 1) * 1440 + 23 * 60);
            Weather.Active = true; Weather.Forced = WeatherKind.Clear;
            var yard = home + new Vector3(40f, 0f, 0f);
            float dark = StealthWorld.WorldSight(null, yard, null);
            var body = new StaticBody3D { Name = "StealthHouse" };
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(4f, 3f, 4f) } });
            body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(4f, 3f, 4f) } });
            _main.AddChild(body); made.Add(body);
            body.GlobalPosition = yard + new Vector3(5f, 1.5f, 0f);
            var house = new Breakable { Name = "Breakable", Mat = StructMat.Timber, Owned = false };
            body.AddChild(house);
            await Frames(2);
            house.Ignite(P);
            await Frames(1);
            float burning = StealthWorld.WorldSight(null, yard, null);
            ElementWorld.ApplyStimulusAt(house.Center, Stimulus.Wet, 2f, 4f, P);
            await Frames(2);
            float doused = StealthWorld.WorldSight(null, yard + new Vector3(0f, 0f, 0.01f), null);
            var lampAt = yard + new Vector3(0f, 0f, 20f);
            var lamp = new BreakableLamp { Name = "StealthLamp" };
            _main.AddChild(lamp); made.Add(lamp);
            lamp.GlobalPosition = lampAt + Vector3.Up * 3f;
            var glow = new OmniLight3D { Name = "Glow", OmniRange = 8f, LightEnergy = 2f };
            lamp.AddChild(glow); lamp.Light = glow;
            await Frames(2);
            float lampLit = StealthWorld.WorldSight(null, lampAt, null);
            ElementWorld.ApplyStimulusAt(lamp.GlobalPosition, Stimulus.Dark, 1f, 1f);
            await Frames(1);   // Lit() holds its answer for the frame
            float lampOut = StealthWorld.WorldSight(null, lampAt + new Vector3(0f, 0f, 0.01f), null);
            Check(Mathf.IsEqualApprox(dark, 1f) && burning > 1.1f && Mathf.IsEqualApprox(doused, 1f) && lampLit > 1.1f && lamp.Doused && Mathf.IsEqualApprox(lampOut, 1f),
                "element stealth at night a burning house lights its yard and a lit lamp its pool (seen as by day); Aqua on the fire or Shadow on the lamp puts the player back in the dark",
                $"dark={dark:0.00} burning={burning:0.00} doused={doused:0.00} lamp={lampLit:0.00} out={lampOut:0.00} houseBurning={house.Burning} lampDoused={lamp.Doused} lampIn={lamp.IsInsideTree()} lamps={BreakableLamp.All.Count}", "chem");
            Weather.Active = false; Weather.Forced = forcedWas;
            WorldState.Set("clock.minutes", clockWas);

            // ---- Thrum is loud: a player's Thrum cast draws a Thrall to look; in a storm the same cast carries less far
            var lure = home + new Vector3(-30f, 0f, 0f);
            var thrall = Foe("thrall_pack", lure + new Vector3(10f, 0f, 0f), 0f, frozen: false);
            await Frames(2);
            int heard0 = thrall.NoiseInvestigations, lures0 = ElementStealth.Lures;
            ElementWorld.ApplyElementAt(lure, Polarity.Resonant, 1f, 1f, P);
            bool drawn = thrall.NoiseInvestigations == heard0 + 1 && ElementStealth.Lures == lures0 + 1 && WorldNoise.Last is { Kind: "thrum" } n0 && Mathf.IsEqualApprox(n0.Radius, ElementStealth.ThrumLure);
            ElementWorld.ApplyElementAt(lure, Polarity.Resonant, 1f, 1f, P);   // inside the gap: one lure, not two
            bool gapped = ElementStealth.Lures == lures0 + 1;
            ElementWorld.ApplyElementAt(lure, Polarity.Resonant, 1f, 1f, null); // not a player's
            bool foesQuiet = ElementStealth.Lures == lures0 + 1;
            Weather.Active = true; Weather.Forced = WeatherKind.Storm;
            await Frames(1);
            float stormR = WorldNoise.Emit(GetTree(), lure, ElementStealth.ThrumLure, "thrum") >= 0 && WorldNoise.Last is { } n1 ? n1.Radius : -1f;
            Weather.Active = false; Weather.Forced = forcedWas;
            Check(drawn && gapped && foesQuiet && stormR > 0f && stormR < ElementStealth.ThrumLure,
                "element stealth a player's Thrum cast is a noise lure a Thrall walks to look at (one per half second, never a foe's own); a storm masks it like footsteps",
                $"drawn={drawn} gapped={gapped} foesQuiet={foesQuiet} stormRadius={stormR:0.0} of {ElementStealth.ThrumLure}", "chem");

            // ---- canon: fire spooks a cultist back a step, but a Warden or any Thrall never gives ground to it
            var cultist = Foe("cultist", home + new Vector3(-30f, 0f, 20f));
            var warden = Foe("thrall_warden", home + new Vector3(-26f, 0f, 20f));
            var pack = Foe("thrall_pack", home + new Vector3(-22f, 0f, 20f));
            await Frames(2);
            foreach (var e in new[] { cultist, warden, pack }) e.Spook(home + new Vector3(-26f, 0f, 24f), 2f);
            Check(cultist.SpookedNow && !warden.SpookedNow && !pack.SpookedNow,
                "element stealth fire spooks a cultist back a step, but a Warden or a Thrall never gives ground to it (they never flee)",
                $"cultist={cultist.SpookedNow} warden={warden.SpookedNow} pack={pack.SpookedNow}", "chem");
        }
        finally
        {
            foreach (var n in made) if (IsInstanceValid(n)) n.QueueFree();
            Weather.Active = activeWas; Weather.Forced = forcedWas;
            WorldState.Set("clock.minutes", clockWas);
            StoryFlags.Clear("power.shadow");
            ElementSmoke.Reset();
            ElementWorld.Reset();
            ElementWorld.AutoStep = keepAuto;
            StealthWorld.Reset();
            P.DebugIFrames(0f);   // 600 s of i-frames leaking out made later combat checks see no damage
            await Frames(2);
        }
    }
}
