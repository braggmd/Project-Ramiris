using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Audio;
using Remiris.Shared;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Sound pass for the first two hours (12/10, Claude DRAFT): scene beds and themes (title, Festival calm and
/// attack, Lockdown, shelter, Pyre, Hoarfrost), footsteps by surface, the stone defeat, the unhooked pack sounds, the
/// stingers, and the mix rules. Tag: soundpass.</summary>
public partial class CoreLoopTest
{
    async Task SoundPassTests()
    {
        const string T = "soundpass";
        var keepScene = SceneSound.Scene;
        var keepT = MusicLayers.Tension; var keepB = MusicLayers.Breather; var keepZ = MusicLayers.Berserk;
        SoundManager sm = null; MusicLayers ml = null; Node3D ear = null, statue = null; TitleSound ts = null; Footsteps fs = null;
        Weather.Reset(); CityClock.Reset(); SoundManager.ResetForTests(); LoopSynth.ClearCache(); MusicRules.Load(); Stingers.ResetForTests();
        try
        {
            // ---- scene beds and themes
            var noBed = SceneSound.All.Where(s => LoopSynth.RecipeFor(SceneSound.BedFor(s, false)) == null || LoopSynth.RecipeFor(SceneSound.BedFor(s, true)) == null).ToList();
            var plain = LoopSynth.StyleOf("lucendra");
            var samey = SceneSound.All.Where(s => LoopSynth.StyleOf(SceneSound.ThemeFor(s)).Root < 0).ToList();
            bool major = LoopSynth.StyleOf("festival").Triad.SequenceEqual(new[] { 0, 4, 7 }) && plain.Triad.SequenceEqual(new[] { 0, 3, 7 });
            bool noWx = SoundManager.WeatherBeds(Climate.State(WeatherKind.Storm, ClimateZone.Heartland, 1f, 1, 12f), "festival_attack").Count == 0;
            Check(noBed.Count == 0 && samey.Count == 0 && major && noWx && SoundManager.BedFor("lockdown", true) == "amb_lockdown_night" && SoundManager.BedFor("city", false) == "amb_city_day",
                "Sound pass: every first-two-hours scene (title, Festival, its fall, Lockdown day and night, shelter, Pyre, Hoarfrost) has its own bed and its own theme colour; the Festival is major, the city stays as it was",
                $"no bed [{string.Join(",", noBed)}] default-styled [{string.Join(",", samey)}] major={major} scenes carry their own air={noWx}", T);

            float beat = MusicRules.BeatSeconds; int bpb = MusicRules.BeatsPerBar;
            byte[] D(string theme, string stem) => ((AudioStreamWav)LoopSynth.Stem(theme, stem, beat, bpb)).Data;
            var pyre = D("motif_pyre", "line"); var frost = D("motif_hoarfrost", "line"); var city = D("lucendra", "line"); var fest = D("festival", "orchestra_soft");
            Check(!pyre.SequenceEqual(frost) && !pyre.SequenceEqual(city) && fest.Length == city.Length && fest.Any(b => b != 0),
                "Sound pass: the Pyre labyrinth's motif is its own (not Hoarfrost's, not the city theme), and the scene stems are four bars like every stem",
                $"pyre {pyre.Length} frost {frost.Length} city {city.Length} festival {fest.Length}", T);

            // ---- runtime: the bed and the score follow the campaign's scene
            ear = new Node3D { Name = "SoundPassEar" }; _main.AddChild(ear); ear.GlobalPosition = new Vector3(0f, 2f, 0f);
            sm = SoundManager.Attach(_main, ear); sm.ProcessMode = Node.ProcessModeEnum.Disabled;
            MusicLayers.Tension = () => null; MusicLayers.Breather = () => false; MusicLayers.Berserk = () => false;
            ml = MusicLayers.Attach(_main, null, () => false, () => false); ml.ProcessMode = Node.ProcessModeEnum.Disabled;
            string scene = "festival";
            SceneSound.Scene = () => scene;
            void Run(int n) { for (int i = 0; i < n; i++) { sm.Step(0.1f); ml.Tick(0.1f); } }
            Run(40);
            string fBed = sm.Bed, fTheme = ml.Theme; int fStep = ml.Step; float fBand = ml.Want.GetValueOrDefault("orchestra_soft");
            scene = "festival_attack"; Run(40);
            string aBed = sm.Bed, aTheme = ml.Theme; int aStep = ml.Step;
            scene = "lab_pyre"; Run(400);   // the score falls a step every few bars, as everywhere
            string pBed = sm.Bed, pTheme = ml.Theme; int pStep = ml.Step;
            scene = ""; Run(5);
            Check(fBed == "amb_festival" && fTheme == "festival" && fStep >= 2 && fBand > 0f && aBed == "amb_festival_attack" && aTheme == "festival_fall" && aStep >= 3
                  && pBed == "amb_lab_pyre" && pTheme == "motif_pyre" && pStep == 0 && sm.Bed == "amb_city_day",
                "Sound pass: runtime: the Festival plays its crowd and band; when it falls, fire and screams and the theme gone minor, held tense; the Pyre labyrinth its own bed and motif (it falls quiet outside a fight); no scene hands back to the map",
                $"festival {fBed}/{fTheme}/step {fStep} band {fBand:0.0}; attack {aBed}/{aTheme}/step {aStep}; pyre {pBed}/{pTheme}/step {pStep}; after {sm.Bed}", T);

            // ---- footsteps
            bool ids = Footsteps.IdFor(Surface.Grass) == "step_grass" && Footsteps.IdFor(Surface.Planks) == "step_wood" && Footsteps.IdFor(Surface.Snow) == "step_snow"
                && Footsteps.IdFor(Surface.Ice) == "step_ice" && Footsteps.IdFor(Surface.Water) == "step_water" && Footsteps.IdFor(Surface.Stone) == "step_stone"
                && Footsteps.IdFor(Surface.Stone, 0.8f) == "step_water" && Footsteps.IdFor(Surface.Metal) == "step_metal" && Footsteps.IdFor(Surface.Mud) == "step_dirt";
            ElementWorld.Reset();
            var far = new Vector3(7400f, 0f, 7400f);
            scene = "lab_hoarfrost"; string bare = Footsteps.SurfaceIdAt(far);
            scene = "shelter"; string shelter = Footsteps.SurfaceIdAt(far);
            ElementWorld.Paint(far, new Vector2(4f, 4f), Surface.Grass);
            string grass = Footsteps.SurfaceIdAt(far);
            ElementWorld.Reset();
            scene = "";
            var noFile = SoundPass.StepSurfaces.Append("land").Where(s => !ResourceLoader.Exists($"res://audio/sfx/step_{s}.ogg")).ToList();
            Check(ids && bare == "step_snow" && shelter == "step_wood" && grass == "step_grass" && noFile.Count == 0,
                "Sound pass: footsteps by surface: the element grid's ground first (grass, planks, snow, ice, water, metal, mud; wet stone splashes), else the scene's usual ground (Hoarfrost snow, the shelter's boards); every surface and the landing has its .ogg",
                $"map={ids} hoarfrost bare {bare} shelter {shelter} painted {grass} missing [{string.Join(",", noFile)}]", T);

            fs = Footsteps.AttachTo(P);
            await Place(P.GlobalPosition, 0f, 5);
            fs.ProcessMode = Node.ProcessModeEnum.Disabled;
            int s0 = fs.Steps;
            bool onFloor = P.IsOnFloor();
            for (int i = 0; i < 10; i++) { P.Velocity = new Vector3(4f, 0f, 0f); fs.Tick(0.1f); }
            int walked = fs.Steps - s0;
            P.Velocity = Vector3.Zero;
            for (int i = 0; i < 10; i++) fs.Tick(0.1f);
            int still = fs.Steps - s0 - walked;
            fs.ProcessMode = Node.ProcessModeEnum.Inherit;
            Check(!onFloor || walked is >= 2 and <= 4 && still == 0, "Sound pass: runtime: 4 m at a walk is two or three strides of footsteps; standing still makes none",
                $"onFloor={onFloor} walked {walked} still {still} last {fs.LastId}", T);

            // ---- the stone defeat
            statue = new Node3D { Name = "SoundPassStatue" }; _main.AddChild(statue); statue.GlobalPosition = new Vector3(3f, 0f, 3f);
            statue.AddChild(new MeshInstance3D { Mesh = new BoxMesh() });
            int d0 = AudioHooks.Count("stone_defeat"), r0 = AudioHooks.Count("stone_recover");
            Remiris.Characters.Petrify.Stone(statue, true);
            Remiris.Characters.Petrify.Restore(statue);
            Check(AudioHooks.Count("stone_defeat") == d0 + 1 && AudioHooks.Count("stone_recover") == r0 + 1 && ResourceLoader.Exists("res://audio/sfx/stone_defeat.ogg"),
                "Sound pass: turning to stone has its sound (crackle, grind, set) and so does the stone cracking away",
                $"defeat +{AudioHooks.Count("stone_defeat") - d0} recover +{AudioHooks.Count("stone_recover") - r0}", T);

            // ---- the unhooked pack: every file in audio/sfx is reachable from a catalog id
            Remiris.World.ElementAudio.Register(); Remiris.Coop.CoopSounds.Ensure();
            var files = DirAccess.GetFilesAt("res://audio/sfx").Where(f => f.EndsWith(".wav") || f.EndsWith(".ogg")).Select(f => f[..f.LastIndexOf('.')]).Distinct().ToList();
            // left for later on purpose: struck-material layers and cross reactions (no hook in the first two hours yet), shop sounds
            bool Later(string id) => id.StartsWith("mat_") || id.StartsWith("rx_") || id is "ui_buy" or "ui_sell" or "ui_codex_new" or "smith_hammer" or "forage_eat"
                || id is "st_oil" or "st_rattled" or "st_calcified" or "st_sludged";
            var dead = files.Where(f => !AudioCatalog.Tones.ContainsKey(f) && !Later(f)).ToList();
            var weaves = Enum.GetValues<Polarity>().Select(SoundPass.WeaveId).ToList();
            bool weaveOk = weaves.Distinct().Count() == 7 && weaves.All(w => AudioCatalog.Tones.ContainsKey(w) && AudioHooks.HasFile(w)) && SoundPass.WeaveId(Polarity.Thermal) == "weave_pyre";
            bool swings = Enum.GetValues<Remiris.Items.WeaponClass>().All(c => AudioCatalog.Tones.ContainsKey(SoundPass.SwingId(c)));
            Check(dead.Count == 0 && weaveOk && swings && SoundPass.PerilId(Remiris.AI.Peril.Sweep) == "perilous_horn_sweep" && SoundPass.StatusId("burn") == "st_burn" && SoundPass.StatusId("heated") == null,
                "Sound pass: no sound file sits unused: swings per weapon, the seven powers' weave arts (Pyre to Dawnlight), posture, deflect, crush, guard break, perilous kinds, statuses and enemy barks all have their ids",
                $"{files.Count} files, dead [{string.Join(",", dead)}] weaves {string.Join(",", weaves)}", T);

            int b0 = AudioHooks.Count("ai_sfx_thrall_alert"), p0 = AudioHooks.Count("ai.sfx.pack.panic");
            AiSfx.Play("thrall", "alert", Vector3.Zero); AiSfx.Play("pack", "panic");
            Check(AudioHooks.Count("ai_sfx_thrall_alert") == b0 + 1 && AudioHooks.Count("ai.sfx.pack.panic") == p0 + 1 && SoundPass.BarkFile("ai.sfx.pack.panic") == null,
                "Sound pass: an enemy bark with a file in the pack plays it (a thrall's alert); one without stays a silent count",
                $"alert +{AudioHooks.Count("ai_sfx_thrall_alert") - b0}", T);

            // ---- mix levels
            var loud = AudioCatalog.Tones.Where(kv => kv.Value.VolumeDb > -4f || kv.Value.VolumeDb < -30f).Select(kv => $"{kv.Key} {kv.Value.VolumeDb}").ToList();
            float stepMax = SoundPass.StepSurfaces.Max(s => AudioCatalog.Tones["step_" + s].VolumeDb);
            float hitMin = AudioCatalog.Tones.Where(kv => kv.Key.StartsWith("hit_")).Min(kv => kv.Value.VolumeDb);
            var uiOff = new[] { "ui_open", "ui_close", "ui_move", "ui_confirm", "ui_back", "ui_denied", "toggle", "save_done" }.Where(id => AudioCatalog.Tones[id].Bus != "Interface").ToList();
            var big = DirAccess.GetFilesAt("res://audio/sfx").Where(f => f.EndsWith(".ogg")).Where(f => Godot.FileAccess.GetFileAsBytes("res://audio/sfx/" + f).Length > 64 * 1024).ToList();
            Check(loud.Count == 0 && stepMax < hitMin && uiOff.Count == 0 && big.Count == 0 && AudioCatalog.Tones["stone_defeat"].VolumeDb > stepMax,
                "Sound pass: mix: every one-shot sits between -30 and -4 dB, footsteps under every hit, menu sounds on the Interface bus, the stone louder than a step, each new .ogg under 64 KB",
                $"out of range [{string.Join(", ", loud)}] steps {stepMax} hits {hitMin} ui off-bus [{string.Join(",", uiOff)}] big [{string.Join(",", big)}]", T);

            // ---- stingers
            Stingers.ResetForTests();
            bool parry = Stingers.Play("perfect_parry"), again = Stingers.Play("perfect_parry");
            Stingers.ResetForTests();
            bool first = Stingers.FirstCast(Polarity.Thermal);
            Stingers.ResetForTests();
            bool fresh = Stingers.FirstCast(Polarity.Kinetic);
            bool repeat = Stingers.FirstCast(Polarity.Kinetic);
            bool none = Stingers.Play("no_such_event");
            var sp = ((AudioStreamWav)LoopSynth.Sting("motif_pyre")).Data; var sh = ((AudioStreamWav)LoopSynth.Sting("motif_hoarfrost")).Data;
            Check(parry && !again && first && fresh && !repeat && !none && Stingers.Last == "motif_hoarfrost" && sp.Length > 0 && !sp.SequenceEqual(sh),
                "Sound pass: music.json stingers play: a perfect parry rings (not twice in a bar), each power's motif the first time it is cast (Pyre's and Hoarfrost's differ), unknown events stay quiet",
                $"parry {parry}/{again} pyre {first} hoarfrost {fresh} repeat {repeat} last {Stingers.Last}", T);

            // ---- the title
            bool off = TitleSound.Attach(_main) == null;   // the test runners keep it off
            ts = new TitleSound { Name = "TitleSoundTest" }; _main.AddChild(ts);
            await Frames(3);
            var players = ts.GetChildren().OfType<AudioStreamPlayer>().ToList();
            Check(off && players.Count == 1 + TitleSound.Stems.Length && players.All(a => a.Playing && a.Stream != null) && ts.Level > 0f,
                "Sound pass: the title screen has its dusk air and the title theme fading in (no voice); the test runners keep it off",
                $"off in tests={off} players {players.Count} level {ts.Level:0.00}", T);
        }
        finally
        {
            SceneSound.Scene = keepScene;
            MusicLayers.Tension = keepT; MusicLayers.Breather = keepB; MusicLayers.Berserk = keepZ;
            foreach (var n in new Node[] { ml, sm, ear, statue, ts }) if (n != null && GodotObject.IsInstanceValid(n)) n.QueueFree();
            ElementWorld.Reset(); Stingers.ResetForTests();
            await Frames(2);
        }
    }
}
