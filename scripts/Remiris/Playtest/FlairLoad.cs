using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Playtest;

/// <summary>12/13 flair round 6: `-- --level=X --draw-census --flair-load` (Vulkan, as the census) adds the flair passes'
/// heaviest moments to a real level one at a time in Deck mode and prints what each costs: draw calls (all passes),
/// live particles, visible lights and the frame's process time. Lines start "[flair-load]". Dev only.</summary>
public partial class DrawCensus
{
    async Task FlairLoad()
    {
        var tree = GetTree();
        Remiris.Vfx.VfxDirector.Deck = true;
        var scene = tree.CurrentScene;
        var p = tree.GetFirstNodeInGroup("player") as Node3D;
        if (p == null) { GD.Print("[flair-load] no player"); tree.Quit(); return; }
        async Task<(long d, int parts, int lights, double ms)> Read(int settle = 12)
        {
            for (int i = 0; i < settle; i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            long d = 0; double ms = 0;
            for (int i = 0; i < 6; i++)
            {
                await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                d = System.Math.Max(d, Draws(tree.Root));
                ms += Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0;
            }
            int parts = 0;
            foreach (var g in tree.Root.FindChildren("*", "GPUParticles3D", true, false).OfType<GpuParticles3D>())
                if (g.Emitting && g.IsVisibleInTree()) parts += Mathf.RoundToInt(g.Amount * g.AmountRatio);
            foreach (var g in tree.Root.FindChildren("*", "CPUParticles3D", true, false).OfType<CpuParticles3D>())
                if (g.Emitting && g.IsVisibleInTree()) parts += g.Amount;
            int lights = tree.Root.FindChildren("*", "Light3D", true, false).OfType<Light3D>().Count(l => l.IsVisibleInTree() && l is not DirectionalLight3D);
            return (d, parts, lights, ms / 6.0);
        }
        var base0 = await Read();
        string Row(string what, (long d, int parts, int lights, double ms) r) =>
            $"[flair-load] {what,-34} draws {r.d,5} ({r.d - base0.d:+0;-0;0})  particles {r.parts,5} ({r.parts - base0.parts:+0;-0;0})  lights {r.lights,3} ({r.lights - base0.lights:+0;-0;0})";
        GD.Print(Row("level as is (Deck)", base0));

        bool wasActive = Weather.Active;
        bool skipWx = OS.GetCmdlineUserArgs().Contains("--flair-no-weather");
        if (!skipWx) {
        Weather.Active = true; Weather.Lead = p; Weather.ForcedZone = ClimateZone.Heartland;
        if (scene.FindChildren("*", nameof(SkyDriver), true, false).Count == 0) SkyDriver.Attach(scene, p);
        Weather.Forced = WeatherKind.Storm; Weather.Tick(0.01f);
        var flair = WeatherFlair.Instance;
        if (flair != null) flair.Visible = false;
        GD.Print(Row("storm, old sky only (flair hidden)", await Read(40)));
        if (flair != null) flair.Visible = true;
        GD.Print(Row("storm + weather flair", await Read(40)));
        LightningBolt.DebugHold = 0.03f;
        Weather.RaiseLightning(p.GlobalPosition + new Vector3(10f, 0f, 6f));
        GD.Print(Row("storm + near bolt", await Read(4)));
        LightningBolt.DebugHold = -1f;
        Weather.Forced = WeatherKind.Gale; Weather.Tick(0.01f);
        GD.Print(Row("gale (drift, streaks)", await Read(40)));
        Weather.ForcedZone = ClimateZone.IceRange; Weather.Forced = WeatherKind.Blizzard; Weather.Tick(0.01f);
        GD.Print(Row("blizzard (snow, mist, streaks)", await Read(50)));
        Weather.ForcedZone = ClimateZone.Heartland; Weather.Forced = WeatherKind.Clear; Weather.Tick(0.01f);
        await Read(40);
        }

        var fwd = -p.GlobalBasis.Z; fwd.Y = 0f; fwd = fwd.Normalized();
        foreach (var (id, move) in new[] { ("keeper_cinder_warden", "drink_fire"), ("keeper_linesman", "ring_surge"), ("archon_cassius", "seal_pull"), ("celestial_sky", "sky_tear") })
        {
            var d = BossData.Load(id, new List<string>());
            var body = EnemyAI.Spawn(scene, d.Body == "none" ? "thrall_warden" : d.Body, p.GlobalPosition + fwd * 9f + Vector3.Up * 0.05f, 0f);
            await Read(3);
            body.Freeze_(true);
            var mv = BossRunner.Attach(body, d, p as Remiris.Player.PlayerController, _ => true).Moves;
            mv.Calm(999f);
            mv.ForceStage(d.MaxStage);
            void Show(bool on)
            {
                foreach (var n in body.GetChildren()) if (n is KeeperFlair or BodyAura) ((Node3D)n).Visible = on;
            }
            Show(false);
            var bare = await Read(20);
            GD.Print(Row($"{id} body only (flair hidden)", bare));
            Show(true);
            var withAura = await Read(4);
            GD.Print(Row($"{id} + aura (last stage)", withAura) + $"  flair share {withAura.d - bare.d:+0;-0;0} draws");
            mv.DebugStart(move);
            var tell = await Read(Mathf.RoundToInt((mv.Current?.Windup ?? 1f) * 30f));
            GD.Print(Row($"{id} + {move} tell", tell) + $"  flair share {tell.d - bare.d:+0;-0;0} draws");
            body.QueueFree();
            await Read(40);
        }

        var foot = p.GlobalPosition + fwd * 4f;
        var pols = new[] { Polarity.Thermal, Polarity.Kinetic, Polarity.Electrostatic, Polarity.Aqua, Polarity.Resonant, Polarity.Gravitational, Polarity.Luminous };
        for (int i = 0; i < 7; i++) StairFlair.StepLit(scene as Node3D ?? p, foot + fwd * i + Vector3.Up * (i * 0.4f), pols[i], i == 6, foot + fwd * 6f + Vector3.Up * 2.4f);
        GD.Print(Row("stair of seven, all lit", await Read(40)));
        Weather.Active = wasActive;
        GD.Print("[flair-load] done");
        tree.Quit();
    }
}
