using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;

namespace Remiris.AI;

/// <summary>
/// v5.6 light and shadow (plaza). Builds Framer's lamp set on top of the plaza: every gas lamp lit, six Luminous conduit
/// lamps (round the dais and by the fountains), a cool low night ambient, and a shadow pool beside every hide spot.
/// LevelAt() is Perception.LightLevelAt: 1 inside any lit area (a lit lamp's pool, a stall lantern, the dais light), 0
/// outside all of them or inside a shadow pool. A Thrall's sight range on a kid in the dark is x0.5
/// (StealthTuning.DarknessSightRangeMult). Shattered lamps light nothing, cracked ones less.
/// </summary>
public static class LightSystem
{
    public readonly record struct StaticLight(OmniLight3D Light, float Radius);
    public static readonly List<StaticLight> Statics = new();
    public static readonly List<(Vector3 at, float r)> ShadowPools = new();
    public static readonly List<BreakableLamp> Luminous = new();
    public static Node Root { get; private set; }
    public static bool Active => Root != null && GodotObject.IsInstanceValid(Root) && Root.IsInsideTree();

    /// <summary>Luminous conduit lamp spots (x, z): four round the dais, one by each fountain.</summary>
    public static readonly Vector2[] LuminousSpots = { new(9f, -9f), new(-9f, -9f), new(-9f, 9.5f), new(9f, 9.5f), new(-19.5f, -4.2f), new(19.5f, -4.2f) };

    public static void Build(Node plazaRoot)
    {
        Clear();
        Root = plazaRoot;
        Perception.LightLevelAt = LevelAt;
        BreakableLamp.Wire(plazaRoot);
        // night ambient (Framer: low and cool)
        if (plazaRoot.GetNodeOrNull<WorldEnvironment>("WorldEnvironment")?.Environment is Environment env)
        {
            env.AmbientLightSource = Environment.AmbientSource.Color;
            env.AmbientLightColor = new Color(StealthTuning.NightAmbientColor);
            env.AmbientLightEnergy = StealthTuning.NightAmbientEnergy;
            env.FogLightColor = new Color("#1C2A40");
            env.FogDensity = 0.0035f;
        }
        if (plazaRoot.GetNodeOrNull<DirectionalLight3D>("DuskSun") is { } sun)
        {
            sun.LightEnergy = StealthTuning.NightSunEnergy;
            sun.LightColor = new Color("#9BB4D0");
        }
        // luminous lamps
        var root = new Node3D { Name = "LuminousLamps" };
        plazaRoot.AddChild(root);
        var iron = new StandardMaterial3D { AlbedoColor = new Color("#34353A"), Roughness = 0.6f, Metallic = 0.5f };
        var crystal = new StandardMaterial3D { AlbedoColor = new Color(StealthTuning.LampLuminousColor), EmissionEnabled = true, Emission = new Color(StealthTuning.LampLuminousColor), EmissionEnergyMultiplier = 3f };
        var stone = Remiris.Art.BlockLook.OldCity && Remiris.Art.ProxyArt.On ? new Remiris.Art.Mason(950) : null;   // 12/30: the six posts are one piece
        for (int i = 0; i < LuminousSpots.Length; i++)
        {
            var s = LuminousSpots[i];
            var basePos = new Vector3(s.X, 0f, s.Y);
            if (stone != null) Remiris.Art.BlockLook.LumenPost(stone, basePos);
            else
            {
            var post = new MeshInstance3D { Name = $"Luminous{i:00}Post", Mesh = new CylinderMesh { TopRadius = 0.07f, BottomRadius = 0.1f, Height = 3.4f }, MaterialOverride = iron };
            root.AddChild(post); post.GlobalPosition = basePos + Vector3.Up * 1.7f;
            }
            var head = new MeshInstance3D { Name = $"Luminous{i:00}Head", Mesh = new PrismMesh { Size = new Vector3(0.32f, 0.5f, 0.32f) }, MaterialOverride = crystal };
            root.AddChild(head); head.GlobalPosition = basePos + Vector3.Up * 3.6f; head.RotationDegrees = new Vector3(180f, 0f, 0f);
            var light = new OmniLight3D { Name = $"Luminous{i:00}Light" };
            root.AddChild(light); light.GlobalPosition = basePos + Vector3.Up * 3.3f;
            var lamp = new BreakableLamp { Name = "Breakable", LampName = $"Luminous{i:00}", Head = head, Light = light };
            head.AddChild(lamp);
            lamp.Setup(LampKind.Luminous);
            Luminous.Add(lamp);
        }
        if (stone != null) stone.Build(root, 260f).Name = "Posts";
        // static lights (stall lanterns, the dais light) that are not lamps
        var lampLights = BreakableLamp.All.Where(l => l.Light != null).Select(l => l.Light).ToHashSet();
        foreach (var o in plazaRoot.GetNodeOrNull("Lanterns")?.GetChildren().OfType<OmniLight3D>() ?? Enumerable.Empty<OmniLight3D>())
            if (!lampLights.Contains(o)) Statics.Add(new StaticLight(o, o.OmniRange * StealthTuning.LitAreaRangeFrac));
        // shadow pools beside the hide spots
        var poolRoot = new Node3D { Name = "ShadowPools" };
        plazaRoot.AddChild(poolRoot);
        var tex = EngineCalls.Load<Texture2D>("res://textures/lamps/shadowpool_256.png");
        var mat = new StandardMaterial3D { AlbedoTexture = tex, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        foreach (var h in HideSpot.All.Where(h => GodotObject.IsInstanceValid(h) && h.IsInsideTree()))
        {
            var at = h.GlobalPosition with { Y = 0f };
            ShadowPools.Add((at, StealthTuning.ShadowPoolRadius));
            var q = new MeshInstance3D { Name = $"Shadow_{h.Name}", Mesh = new PlaneMesh { Size = Vector2.One * StealthTuning.ShadowPoolRadius * 2.3f }, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            poolRoot.AddChild(q); q.GlobalPosition = at + Vector3.Up * 0.045f;
        }
    }

    public static void Clear()
    {
        Statics.Clear(); ShadowPools.Clear(); Luminous.Clear();
        Root = null;
        Perception.LightLevelAt = Perception.NoLight;   // the shared default (a new lambda here read as a level's own light and paused the open-world stealth)
    }

    public static bool InShadowPool(Vector3 p) => ShadowPools.Any(s => Flat(p - s.at).Length() <= s.r);

    /// <summary>1 = lit (inside a light's lit area), 0 = dark (outside every lit area, or in a shadow pool).</summary>
    public static float LevelAt(Vector3 p)
    {
        if (!Active) return 1f;
        // 12/29: in the campaign the city's clock, weather and lamps decide (StealthWorld). Read here, everything past the
        // plaza's own lamps was "dark", so foes out in the streets saw half as far at noon.
        if (StealthWorld.StoryLightNow) return InShadowPool(p) && Remiris.World.CityClock.Part != Remiris.World.DayPart.Day ? 0f : 1f;
        if (InShadowPool(p)) return 0f;
        foreach (var l in BreakableLamp.All)
            if (GodotObject.IsInstanceValid(l) && l.IsInsideTree() && l.LitRadius > 0f && Flat(p - l.PoolCenter).Length() <= l.LitRadius) return 1f;
        foreach (var s in Statics)
            if (GodotObject.IsInstanceValid(s.Light) && s.Light.Visible && Flat(p - s.Light.GlobalPosition).Length() <= s.Radius) return 1f;
        return 0f;
    }

    /// <summary>Inside one of the plaza's fixed lights (not its breakable lamps).</summary>
    public static bool StaticLit(Vector3 p)
    {
        if (!Active) return false;
        foreach (var s in Statics)
            if (GodotObject.IsInstanceValid(s.Light) && s.Light.IsVisibleInTree() && Mathf.Abs(p.Y - s.Light.GlobalPosition.Y) < 12f && Flat(p - s.Light.GlobalPosition).Length() <= s.Radius) return true;
        return false;
    }

    public static bool Lit(Vector3 p) => LevelAt(p) >= 0.5f;

    /// <summary>Sight range multiplier on a target at p (x0.5 in the dark).</summary>
    public static float SightRangeMult(Vector3 p) => !StealthTuning.DarknessAffectsSight || Lit(p) ? 1f : StealthTuning.DarknessSightRangeMult;

    static Vector3 Flat(Vector3 v) => new(v.X, 0, v.Z);
}
