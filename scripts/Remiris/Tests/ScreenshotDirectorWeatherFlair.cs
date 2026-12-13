using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Field;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>--weather-flair (12/13 flair round 5): rain splashes, a near lightning bolt, a gale, ground mist, the snow
/// kinds, fire leaning in the wind, and the Pyre and Hoarfrost Keepers' aura and move tells.
/// Saves user://shots_weather/*.png (Vulkan, as --auras).</summary>
public partial class ScreenshotDirector
{
    async Task WeatherFlairShots()
    {
        DisplayServer.WindowSetSize(new Vector2I(960, 600));
        GetWindow().Size = new Vector2I(960, 600);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_weather");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        P.Movement.Teleport(Remiris.Debugging.TestRoom.SetupPad, 0f);
        await Frames(30);
        var cam = new Camera3D { Fov = 55f };
        _main.AddChild(cam);
        cam.MakeCurrent();
        P.Cam?.SetProcess(false);
        Weather.Active = true; Weather.Lead = P; Weather.ForcedZone = ClimateZone.Heartland;
        var sky = SkyDriver.Attach(_main, P);
        await Frames(4);
        var feet = P.GlobalPosition;
        var fwd = -P.GlobalBasis.Z; var side = P.GlobalBasis.X;

        async Task Shot(string name, Vector3 lookAt, Vector3 from, int frames = 40)
        {
            for (int i = 0; i < frames; i++)
            {
                cam.GlobalPosition = from; cam.LookAt(lookAt, Vector3.Up);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            RenderingServer.ForceDraw();
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{name}.png");
            GD.Print($"[weather-shot] {name}");
        }
        void Wx(WeatherKind k, Vector2 wind, ClimateZone z = ClimateZone.Heartland)
        {
            Weather.ForcedZone = z; Weather.Forced = k; Weather.Tick(0.01f); ElementWorld.Grid.Wind = wind;
            sky.Apply(1f);
        }
        var wide = feet + fwd * 6f + Vector3.Up * 0.6f;
        var wideFrom = feet - fwd * 3f + side * 1.5f + Vector3.Up * 2.2f;

        Wx(WeatherKind.Rain, Vector2.Zero);
        await Shot("1_rain_splash", feet + fwd * 3f, feet - fwd * 1.5f + Vector3.Up * 1.4f, 90);

        Wx(WeatherKind.Storm, new Vector2(1f, 0.2f));
        await Frames(20);
        LightningBolt.DebugHold = 0.03f;
        Weather.RaiseLightning(feet + fwd * 14f + side * 3f);
        await Shot("2_storm_bolt", feet + fwd * 14f + Vector3.Up * 8f, feet - fwd * 6f + Vector3.Up * 2f, 12);
        LightningBolt.DebugHold = 0.5f;
        await Shot("2b_storm_scorch", feet + fwd * 14f + side * 3f, feet + fwd * 8f + Vector3.Up * 3f, 8);
        LightningBolt.DebugHold = -1f;

        Wx(WeatherKind.Gale, new Vector2(1.3f, 0f));
        await Shot("3_gale", wide, wideFrom, 90);

        Wx(WeatherKind.Mist, Vector2.Zero);
        await Shot("4_mist", wide, wideFrom, 120);

        foreach (var (k, n) in new[] { (WeatherKind.Flurry, "5a_flurry"), (WeatherKind.HeavySnow, "5b_heavy_snow"), (WeatherKind.Blizzard, "5c_blizzard"), (WeatherKind.Sleet, "5d_sleet") })
        {
            Wx(k, k == WeatherKind.Blizzard ? new Vector2(1.3f, 0f) : Vector2.Zero, ClimateZone.IceRange);
            await Shot(n, wide, wideFrom, 150);
        }

        // wind carries fire: the same fire still and in a gale
        Wx(WeatherKind.Clear, Vector2.Zero);
        var vfx = Remiris.Vfx.VfxDirector.Instance;
        var fat = feet + fwd * 4f;
        if (vfx != null)
        {
            vfx.ViewAt = fat;
            vfx.Play("fx_fire_m", fat); vfx.Play("fx_smoke_fire", fat + Vector3.Up * 0.5f); vfx.Play("fx_embers", fat + Vector3.Up * 0.3f);
            vfx.Lean(Vector2.Zero);
            await Shot("6a_fire_still", fat + Vector3.Up * 1.2f, fat - fwd * 4f + side * 2f + Vector3.Up * 1.6f, 70);
            Wx(WeatherKind.Gale, new Vector2(0f, 0f));
            ElementWorld.Grid.Wind = new Vector2(side.X, side.Z) * 1.3f;
            vfx.Lean(ElementWorld.Grid.Wind);
            await Shot("6b_fire_in_gale", fat + Vector3.Up * 1.2f + side * 1f, fat - fwd * 4f + side * 2f + Vector3.Up * 1.6f, 70);
            vfx.Lean(Vector2.Zero);
        }
        Weather.Forced = WeatherKind.Clear; Weather.Tick(0.01f); ElementWorld.Grid.Wind = Vector2.Zero; sky.Apply(1f);
        await Frames(60);

        // the Keepers
        async Task Keeper(string id, string tag, (string move, int frames)[] moves)
        {
            var errs = new System.Collections.Generic.List<string>();
            var d = BossData.Load(id, errs);
            var at = feet + fwd * 10f + Vector3.Up * 0.05f;
            var body = EnemyAI.Spawn(_main, d.Body, at, P.Rotation.Y + Mathf.Pi);
            await Frames(3);
            body.Freeze_(true);
            var mv = BossRunner.Attach(body, d, P, _ => true).Moves;
            mv.Calm(999f);
            await Frames(30);
            var kf = body.GetChildren().OfType<KeeperFlair>().FirstOrDefault();
            var chest = body.GlobalPosition + Vector3.Up * 1.8f;
            var front = chest - fwd * 9f + side * 2f + Vector3.Up * 1.2f;
            await Shot($"7_{tag}_0_aura", chest, front, 50);
            mv.ForceStage(d.MaxStage);
            await Frames(10);
            await Shot($"7_{tag}_1_aura_last_stage", chest, front, 50);
            void Hold(bool hold)
            {
                var pm = hold ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;
                mv.ProcessMode = pm; body.ProcessMode = pm;
                if (kf != null) kf.ProcessMode = hold ? ProcessModeEnum.Always : ProcessModeEnum.Inherit;
                foreach (var a in body.GetChildren().OfType<BodyAura>()) a.ProcessMode = hold ? ProcessModeEnum.Always : ProcessModeEnum.Inherit;
            }
            int i = 2;
            foreach (var (move, frames) in moves)
            {
                mv.DebugStart(move);
                await Frames(frames);
                Hold(true);
                await Shot($"7_{tag}_{i++}_{move}", chest + fwd * 2f - Vector3.Up * 1.2f, chest - fwd * 11f + side * 4f + Vector3.Up * 5f, 16);
                Hold(false);
                for (int k = 0; k < 400 && mv.Now != BossMoves.Step.Idle; k++) await Frames(1);
                await Frames(20);
            }
            body.QueueFree();
            await Frames(10);
        }
        await Keeper("keeper_cinder_warden", "cinder_warden", new[] { ("drink_fire", 50), ("cinder_rush", 66), ("lamp_slam", 58) });
        await Keeper("keeper_rime_bride", "rime_bride", new[] { ("frost_veil", 50), ("ice_lance", 45), ("frost_veil", 95) });
    }
}
