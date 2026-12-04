using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Vfx;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 VFX (OPTION, 12/03): the art thread's build spec in the game: the data and shaders load, the light and
/// pool caps hold, the particle total stays under the preset, and the element world drives the effects.</summary>
public partial class CoreLoopTest
{
    async Task VfxTests()
    {
        var errs = new List<string>();
        VfxSpec.Load(errs);
        bool shaders = new[] { "add", "mix", "shadow" }.All(s => ResourceLoader.Exists($"res://vfx/vfx_band_{s}.gdshader") && GD.Load<Shader>($"res://vfx/vfx_band_{s}.gdshader") != null);
        bool masks = new[] { "tongue", "puff", "streak", "shard", "ring" }.All(m => VfxMasks.Get(m) is { } t && t.GetWidth() == VfxMasks.Size);
        Check(errs.Count == 0 && VfxSpec.Rows.Count == 84 && shaders && masks && VfxSpec.FireLights == 6 && VfxSpec.OtherLights == 2 && Mathf.IsEqualApprox(VfxSpec.GpuMs, 1.5f),
            "vfx the art thread's spec loads: 84 effects on three toon-band shaders and 14 masks, 6 fire lights, 2 shared lights, a 1.5 ms budget",
            $"rows={VfxSpec.Rows.Count} errors={string.Join("; ", errs)} shaders={shaders} masks={masks} caps={VfxSpec.FireLights}/{VfxSpec.OtherLights}/{VfxSpec.GpuMs}", "vfx");

        var fx = VfxDirector.Instance;
        if (fx == null) { Check(false, "vfx the director runs under the Elements autoload", "no VfxDirector", "vfx"); return; }
        fx.Clear();
        var view = new Vector3(5000f, 0f, 5000f);
        fx.ViewAt = view;
        try
        {
            // lights: ten fires ask, the nearest six get one; three other effects ask, the top two by priority get one
            var fire = VfxSpec.Get("fx_fire_s");
            for (int i = 1; i <= 10; i++) fx.FireLight("t" + i, view + new Vector3(i * 3f, 0, 0), fire, 1f);
            var strobe = VfxSpec.Get("fx_live_water");
            fx.EffectLight("low", view + Vector3.Right, strobe, 1, 1f);
            fx.EffectLight("flash", view + Vector3.Right * 20f, strobe, 2, 1f);
            fx.EffectLight("hands", view + Vector3.Right * 30f, strobe, 3, 1f);
            fx.Tick(0.016f);
            float far = fx.FireLightSpots.Max(p => (p - view).Length());
            var lights = fx.FindChildren("*", "OmniLight3D", false, false).OfType<OmniLight3D>().ToList();
            bool noShadows = lights.All(l => !l.ShadowEnabled);
            bool priority = fx.OtherLightsOn == 2 && lights.Where(l => l.Visible && l.Name.ToString().StartsWith("EffectLight")).All(l => (l.GlobalPosition - view).Length() > 10f);
            Check(fx.FireLightsOn == 6 && far < 19.5f && priority && noShadows,
                "vfx ten fires in view: the nearest six get a light, the rest glow only; three other effect lights share two by priority (hands, then flash); no effect light casts shadows",
                $"fire lights={fx.FireLightsOn} farthest lit={far:0.0} other={fx.OtherLightsOn} priority={priority} shadows off={noShadows}", "vfx");
            fx.Clear();

            // co-op split: two players far apart share 8 fire lights, the 4 nearest each; bursts run at 0.6
            var p2 = view + new Vector3(0, 0, 200f);
            Remiris.World.ElementView.LightAnchors = () => new[] { view, p2 };
            Remiris.World.ElementView.LightCap = 8; Remiris.World.ElementView.ParticleRatio = 0.6f;
            for (int i = 1; i <= 10; i++) { fx.FireLight("a" + i, view + new Vector3(i * 3f, 0, 0), fire, 1f); fx.FireLight("b" + i, p2 + new Vector3(i * 3f, 0, 0), fire, 1f); }
            fx.Tick(0.016f);
            int nearA = fx.FireLightSpots.Count(p => (p - view).Length() < 14f), nearB = fx.FireLightSpots.Count(p => (p - p2).Length() < 14f);
            bool split = fx.FireLightsOn == 8 && nearA == 4 && nearB == 4 && Mathf.IsEqualApprox(VfxDirector.AmountRatio, 0.6f) && VfxDirector.LiveCap == VfxSpec.LiveSplit;
            Remiris.World.ElementView.LightAnchors = null; Remiris.World.ElementView.LightCap = 6; Remiris.World.ElementView.ParticleRatio = 1f;
            Check(split, "vfx co-op split screen: 8 fire lights shared, the 4 nearest each player; particles at 0.6 under the split cap",
                $"lights={fx.FireLightsOn} p1={nearA} p2={nearB} ratio={VfxDirector.AmountRatio} cap={VfxDirector.LiveCap}", "vfx");
            fx.Clear();

            // pools: twenty medium fires get six emitters (the nearest); ten ice shatters reuse four
            var spots = Enumerable.Range(1, 20).Select(i => view + new Vector3(0, 0, i * 4f)).ToList();
            int held = fx.Hold("fx_fire_m", spots);
            fx.Tick(0.016f);
            for (int i = 0; i < 10; i++) fx.Play("fx_ice_shatter", view + Vector3.Up * i);
            int shatterPool = fx.PoolSize("fx_ice_shatter");
            Check(held == 6 && fx.Active("fx_fire_m") == 6 && shatterPool == 4,
                "vfx each effect keeps its spec's pool: twenty fires get six running emitters (the nearest), ten ice shatters recycle four",
                $"fires held={held} running={fx.Active("fx_fire_m")} shatter pool={shatterPool}", "vfx");
            fx.Clear();

            // particles: on the Deck preset everything runs at half and the live total stays under 1500
            bool wasDeck = VfxDirector.Deck;
            VfxDirector.Deck = true;
            foreach (var id in new[] { "fx_fire_m", "fx_fire_s", "fx_smoke_fire", "fx_embers", "fx_steam", "fx_live_water", "fx_fire_l" })
                fx.Hold(id, Enumerable.Range(0, 20).Select(i => view + new Vector3(i * 2f, 0, 0)).ToList());
            fx.Tick(0.016f);
            int live = fx.LiveParticles;
            bool half = Mathf.IsEqualApprox(VfxDirector.AmountRatio, 0.5f);
            VfxDirector.Deck = wasDeck;
            Check(half && live <= 1500 && live > 0,
                "vfx on a Steam Deck every effect runs at half its amount and the live particle total stays under 1500 (the farthest running effects stop first)",
                $"ratio={VfxDirector.AmountRatio} live={live} cap=1500", "vfx");
            fx.Clear();
        }
        finally { fx.ClearViewOverride(); }

        // the element world drives it: a brush fire, a burning hut (fx_fire_l, no light of its own), a crystal blast
        ElementWorld.Reset();
        var root = new Node3D { Name = "VfxTestRoot" };
        AddChild(root);
        root.GlobalPosition = new Vector3(6000f, 0f, 6000f);
        var at = root.GlobalPosition;
        fx.ViewAt = at;
        try
        {
            ElementWorld.Paint(at + new Vector3(0, 0.02f, 0), new Vector2(6, 6), Surface.Brush, outdoors: false);
            ElementWorld.ApplyStimulusAt(at + Vector3.Up * 0.05f, Stimulus.Heat, 1.5f, 0.6f);
            var hut = new CsgBox3D { Size = new Vector3(3, 3, 3), UseCollision = true };
            root.AddChild(hut);
            hut.Position = new Vector3(10, 1.5f, 0);
            var b = new Breakable { Name = "Breakable", Mat = StructMat.Timber, Owned = false, MaxHp = 5000f };
            hut.AddChild(b);
            await Frames(2);
            b.Ignite(null);
            int played0 = fx.Played;
            ElementWorld.Emit(new ElementEvent(ElementEventKind.Detonate, at + new Vector3(-6, 0.5f, 0)));
            await Frames(12);
            fx.Tick(0.016f);
            bool ground = fx.Active("fx_fire_s") + fx.Active("fx_fire_m") >= 1;
            bool building = fx.Active("fx_fire_l") >= 1 && !hut.FindChildren("*", "OmniLight3D", true, false).Any();
            bool blast = fx.Played >= played0 + 1;
            Check(ground && building && blast && fx.FireLightsOn >= 2,
                "vfx the world drives the effects: a brush fire runs a ground fire, a burning hut runs a building fire with its light from the shared six (none of its own), and a crystal blast plays its burst",
                $"ground={ground} building={building} blast={blast} fire lights={fx.FireLightsOn}", "vfx");
        }
        finally
        {
            fx.ClearViewOverride();
            root.QueueFree();
            ElementWorld.Reset();
            await Frames(2);
        }
    }

    async Task ElementAudioTests()
    {
        var au = ElementAudio.Instance;
        if (au == null) { Check(false, "elements audio runs under the Elements autoload", "no ElementAudio", "chem"); return; }
        // every element id has a catalog entry and its file from the audio pack loads
        var ids = ElementAudio.Ids.Values.Concat(new[] { "el_fire_loop", "el_live_water_loop", "el_rain_spark", "sludge_burn" })
            .Concat(new[] { "timber", "stone", "metal", "ice", "glass", "crystal", "rope", "cloth" }.Select(m => "break_" + m)).ToList();
        var missing = ids.Where(id => !Remiris.Audio.AudioCatalog.Tones.ContainsKey(id) || !ResourceLoader.Exists($"res://audio/sfx/{id}.wav") && !ElementAudio.ToneOnly.Contains(id)).ToList();
        bool fromFile = Remiris.Audio.AudioHooks.Stream("el_ignite") is { } st && st.ResourcePath == "res://audio/sfx/el_ignite.wav";
        // one sound per 0.15 s per 4 m area
        var at = new Vector3(7000f, 0f, 7000f);
        au.Advance(1f);
        int n0 = Remiris.Audio.AudioHooks.Count("el_ignite");
        ElementWorld.Emit(new ElementEvent(ElementEventKind.Ignite, at));
        ElementWorld.Emit(new ElementEvent(ElementEventKind.Ignite, at + new Vector3(0.5f, 0, 0)));
        ElementWorld.Emit(new ElementEvent(ElementEventKind.Ignite, at + new Vector3(12f, 0, 0)));
        int near = Remiris.Audio.AudioHooks.Count("el_ignite") - n0;
        au.Advance(0.2f);
        ElementWorld.Emit(new ElementEvent(ElementEventKind.Ignite, at));
        int later = Remiris.Audio.AudioHooks.Count("el_ignite") - n0;
        Check(missing.Count == 0 && fromFile && near == 2 && later == 3,
            "elements audio every element event has its sound from the audio pack (files win over the generated tone), at most one per 0.15 s in each 4 m area",
            $"missing={string.Join(",", missing)} fromFile={fromFile} sameArea={near} after0.2s={later}", "chem");

        // a breaking structure plays its material; sludge catching hisses; burning ground runs the fire loop, louder when bigger
        ElementWorld.Reset();
        var root = new Node3D { Name = "AudioTestRoot" };
        AddChild(root);
        root.GlobalPosition = at + new Vector3(0, 0, 40f);
        try
        {
            var box = new CsgBox3D { Size = new Vector3(2, 2, 2), UseCollision = true };
            root.AddChild(box);
            var b = new Breakable { Name = "Breakable", Mat = StructMat.Glass, Owned = false };
            box.AddChild(b);
            await Frames(2);
            int g0 = Remiris.Audio.AudioHooks.Count("break_glass");
            b.Break();
            bool glass = Remiris.Audio.AudioHooks.Count("break_glass") == g0 + 1;
            var p = root.GlobalPosition + new Vector3(10, 0.02f, 0);
            ElementWorld.Paint(p, new Vector2(2, 2), Surface.Sludge, outdoors: false);
            int s0 = Remiris.Audio.AudioHooks.Count("sludge_burn");
            ElementWorld.ApplyStimulusAt(p + Vector3.Up * 0.03f, Stimulus.Heat, 1.5f, 0.5f);
            bool hiss = Remiris.Audio.AudioHooks.Count("sludge_burn") > s0;
            au.Loops(1f, p);
            float small = au.FireLoopDb; bool loop = au.FireLoopOn;
            ElementWorld.Paint(p + new Vector3(0, 0, 10), new Vector2(8, 8), Surface.Brush, outdoors: false);
            for (int i = 0; i < 8; i++) ElementWorld.ApplyStimulusAt(p + new Vector3(-3 + i, 0.03f, 10), Stimulus.Heat, 1.5f, 1.5f);
            au.Loops(1f, p);
            bool louder = au.FireLoopDb > small;
            ElementWorld.Reset();
            au.Loops(1f, p);
            bool stops = !au.FireLoopOn;
            Check(glass && hiss && loop && louder && stops,
                "elements audio a breaking structure plays its material, sludge catching hisses, and burning ground runs a fire loop that grows with the blaze and stops when it is out",
                $"glass={glass} sludge={hiss} loop={loop} small={small:0.0}dB louder={louder} stops={stops}", "chem");
        }
        finally { root.QueueFree(); ElementWorld.Reset(); await Frames(1); }
    }

    async Task ElementProgressTests()
    {
        var pr = ElementProgress.Instance;
        if (pr == null) { Check(false, "elements progress runs under the Elements autoload", "no ElementProgress", "chem"); return; }
        var keep = Remiris.Core.StoryFlags.All.ToList();
        Remiris.Core.StoryFlags.ClearPrefix("grammar.");
        Remiris.Core.StoryFlags.ClearPrefix("achievement.");
        ElementWorld.Reset();
        var at = new Vector3(8000f, 0f, 8000f);
        pr.PlayersOverride = new() { at };
        var root = new Node3D { Name = "ProgressTestRoot" };
        AddChild(root);
        var foes = new List<Remiris.AI.EnemyAI>();
        try
        {
            ElementProgress.Load(); Remiris.Systems.GrammarNotebook.Load();
            bool loaded = Remiris.Systems.GrammarNotebook.Total == 45 && ElementProgress.PowerPageByName.Count == 18 && ElementProgress.MaterialOf["water_volt"] == "mat_water";

            // the whole pool: three foes in water the player shocks
            ElementWorld.Paint(at + new Vector3(0, 0.02f, 0), new Vector2(10, 10), Surface.Water, outdoors: false);
            for (int i = 0; i < 3; i++) foes.Add(Remiris.AI.EnemyAI.Spawn(root, "thrall", at + new Vector3(-3 + i * 3, 0.1f, 0), 0f, null, "test:pool" + i));
            await Frames(2);
            ElementWorld.ApplyStimulusAt(at + new Vector3(4, 0.05f, 4), Stimulus.Shock, 1f, 0.8f, P);
            bool pool = Remiris.Core.StoryFlags.Has("grammar.page.water_volt") && Remiris.Core.StoryFlags.Has("grammar.mat.water") == false && Remiris.Core.StoryFlags.Has("grammar.mat.mat_water")
                        && Remiris.Core.StoryFlags.Has("achievement.conduct");
            // metal: a foe on an iron walk the player shocks from the far end
            var walk = at + new Vector3(20, 0.02f, 0);
            ElementWorld.Paint(walk, new Vector2(2, 12), Surface.Metal, outdoors: false);
            foes.Add(Remiris.AI.EnemyAI.Spawn(root, "thrall", walk + new Vector3(0, 0.1f, 5f), 0f, null, "test:walk"));
            await Frames(2);
            ElementWorld.ApplyStimulusAt(walk + new Vector3(0, 0.03f, -5f), Stimulus.Shock, 1f, 0.6f, P);
            bool metal = Remiris.Core.StoryFlags.Has("grammar.page.metal_volt") && Remiris.Core.StoryFlags.Has("achievement.metal");
            // sludge washed clean by the player
            var sl = at + new Vector3(-20, 0.02f, 0);
            ElementWorld.Paint(sl, new Vector2(2, 2), Surface.Sludge, outdoors: false);
            for (int i = 0; i < 3; i++) ElementWorld.ApplyStimulusAt(sl + Vector3.Up * 0.03f, Stimulus.Wet, 1f, 1.5f, P);
            bool sludge = Remiris.Core.StoryFlags.Has("grammar.page.sludge_aqua") && Remiris.Core.StoryFlags.Has("achievement.sludge");
            // a frozen foe shattered by a heavy hit; Steam Veil (a cross reaction) fills its power page and Lost in the Steam
            var host = foes[0].Host;
            host.SetTimed(StatusIds.Frozen, 1, 5f);
            Remiris.World.FieldChemistry.ShatterFrozen(host, 999f);
            bool shatter = Remiris.Core.StoryFlags.Has("achievement.shatter") && Remiris.Core.StoryFlags.Has("grammar.page.frozen_force");
            Remiris.Skills.ComboGlyphs.NotifyReaction("Steam Veil");
            bool veil = Remiris.Core.StoryFlags.Has("grammar.page.steam_veil") && Remiris.Core.StoryFlags.Has("achievement.steam");
            Check(loaded && pool && metal && sludge && shatter && veil,
                "elements progress the world fills Field Grammar pages and sets element achievements: the whole pool (3 foes shocked in water), metal into a foe, sludge washed clean, a frozen foe shattered, and a Steam Veil",
                $"notebook={loaded} pool={pool} metal={metal} sludge={sludge} shatter={shatter} veil={veil} pages={Remiris.Systems.GrammarNotebook.Found}", "chem");

            // a far reaction nobody caused is not written down; ten pages give Field Grammar
            Remiris.Core.StoryFlags.ClearPrefix("grammar.page.ice_pyre");
            var far = at + new Vector3(400, 0.02f, 0);
            ElementWorld.Paint(far, new Vector2(2, 2), Surface.Water, outdoors: false);
            ElementWorld.ApplyStimulusAt(far + Vector3.Up * 0.03f, Stimulus.Cold, 1.5f, 1f);
            ElementWorld.ApplyStimulusAt(far + Vector3.Up * 0.03f, Stimulus.Heat, 1.5f, 1f);
            bool farSilent = !Remiris.Core.StoryFlags.Has("grammar.page.ice_pyre");
            // co-op: the same far reaction next to player 2 is written down
            pr.PlayersOverride = new() { at, far };
            ElementWorld.ApplyStimulusAt(far + Vector3.Up * 0.03f, Stimulus.Cold, 1.5f, 1f);
            ElementWorld.ApplyStimulusAt(far + Vector3.Up * 0.03f, Stimulus.Heat, 1.5f, 1f);
            bool seat2 = Remiris.Core.StoryFlags.Has("grammar.page.ice_pyre");
            pr.PlayersOverride = new() { at };
            // tried, no reaction: fire on mud and on an iron walk, water on bare ground write the lesson pages
            var mud = at + new Vector3(0, 0.02f, 30f);
            ElementWorld.Paint(mud, new Vector2(2, 2), Surface.Mud, outdoors: false);
            ElementWorld.ApplyStimulusAt(mud + Vector3.Up * 0.03f, Stimulus.Heat, 1f, 1f, P);
            ElementWorld.ApplyStimulusAt(walk + Vector3.Up * 0.03f, Stimulus.Heat, 1f, 1f, P);
            ElementWorld.ApplyStimulusAt(at + new Vector3(0, 0.05f, -30f), Stimulus.Wet, 1f, 1f, P);
            bool tried = Remiris.Core.StoryFlags.Has("grammar.page.mud_pyre") && Remiris.Core.StoryFlags.Has("grammar.page.metal_pyre") && Remiris.Core.StoryFlags.Has("grammar.page.dirt_aqua");
            Check(tried, "elements progress a try that does nothing (fire on mud, fire on metal, water on bare earth) still writes its lesson page",
                $"mud={Remiris.Core.StoryFlags.Has("grammar.page.mud_pyre")} metal={Remiris.Core.StoryFlags.Has("grammar.page.metal_pyre")} dirt={Remiris.Core.StoryFlags.Has("grammar.page.dirt_aqua")}", "chem");
            foreach (var id in new[] { "grass_pyre", "ice_pyre", "water_hoarfrost", "crystal_volt", "glyph_dawnlight", "rain_volt" }) Remiris.Systems.GrammarNotebook.Fill(id);
            bool ten = Remiris.Systems.GrammarNotebook.Found >= 10 && Remiris.Core.StoryFlags.Has("achievement.grammar_ten");
            Check(farSilent && seat2 && ten,
                "elements progress a reaction far from every player and not by them fills no page, the same reaction beside player 2 does, and ten pages give the Field Grammar achievement",
                $"farSilent={farSilent} seat2={seat2} pages={Remiris.Systems.GrammarNotebook.Found} ten={ten}", "chem");
        }
        finally
        {
            pr.PlayersOverride = null;
            foreach (var f in foes) if (IsInstanceValid(f)) f.QueueFree();
            root.QueueFree();
            ElementWorld.Reset();
            Remiris.Core.StoryFlags.Load(keep);
            await Frames(2);
        }
    }
}
