using Godot;
using Remiris.Art;

namespace Remiris.UI;

/// <summary>[DRAFT - art thread 12/04] The title screen's live backdrop: the Lumen Ring at dusk in the game's own toon
/// look. A slow camera drifts round the Ring's arcade and lamps; the Citadel stands on its raised hill to the west against
/// the last of the sunset and the smaller yellow-gold false moon hangs fixed in the south (the true moon has not risen yet).
/// It renders in its own world (a SubViewport), so nothing in it touches the game's sky, weather or clock. Without the
/// proxy art set it is not built and the title keeps its painted picture.</summary>
public partial class TitleDiorama : SubViewportContainer
{
    public SubViewport View { get; private set; }
    public Camera3D Cam { get; private set; }
    public Node3D World { get; private set; }
    public int Pieces { get; private set; }
    public int Lamps { get; private set; }
    public Node3D TrueMoon { get; private set; }
    public Node3D FalseMoon { get; private set; }
    /// <summary>Camera drift: degrees a second round the Ring (PROTOTYPE).</summary>
    public float Drift = 9f;   // PROTOTYPE: degrees either side of the view
    float _a, _t;

    // dusk palette (art direction: Workshop toon, dusk signature light)
    static readonly Color SkyTop = new("#151a35"), SkyHorizon = new("#c9773f"), Ground = new("#120f14"), GroundHorizon = new("#3a2a2c");
    static readonly Color SunCol = new("#ff9a52"), FillCol = new("#6d7fc4"), LampCol = new("#ffc070");

    /// <summary>Builds the backdrop when the art set is there; null otherwise.</summary>
    public static TitleDiorama Make()
    {
        if (!ProxyArt.On || !ProxyArt.Has("pieces/LU_arcade_arch.glb")) return null;
        var d = new TitleDiorama { Name = "TitleDiorama", Stretch = true, MouseFilter = MouseFilterEnum.Ignore };
        d.SetAnchorsPreset(LayoutPreset.FullRect);
        d.Build();
        return d;
    }

    void Build()
    {
        View = new SubViewport { OwnWorld3D = true, HandleInputLocally = false, Msaa3D = Viewport.Msaa.Msaa2X, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
        AddChild(View);
        World = new Node3D { Name = "Ring" };
        View.AddChild(World);
        var sky = new ProceduralSkyMaterial
        {
            SkyTopColor = SkyTop, SkyHorizonColor = SkyHorizon, SkyCurve = 0.09f, GroundBottomColor = Ground, GroundHorizonColor = GroundHorizon,
            SunAngleMax = 18f, SunCurve = 0.08f, SkyEnergyMultiplier = 1.0f,
        };
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = sky },
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color("#4a4f78"), AmbientLightEnergy = 0.28f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic, GlowEnabled = true, GlowIntensity = 0.6f, GlowBloom = 0.08f,
            FogEnabled = true, FogLightColor = new Color("#6a5468"), FogDensity = 0.004f, FogSkyAffect = 0.15f,
        };
        World.AddChild(new WorldEnvironment { Environment = env });
        // the sun just under the western rim: warm, low, long shadows; a cool fill from the east
        var sun = new DirectionalLight3D { Name = "DuskSun", LightColor = SunCol, LightEnergy = 1.5f, ShadowEnabled = true };
        World.AddChild(sun);
        sun.LookAtFromPosition(new Vector3(-100f, 7f, 35f), Vector3.Zero, Vector3.Up);
        var fill = new DirectionalLight3D { Name = "Fill", LightColor = FillCol, LightEnergy = 0.22f };
        World.AddChild(fill);
        fill.LookAtFromPosition(new Vector3(80f, 50f, -40f), Vector3.Zero, Vector3.Up);

        // the plaza floor and the ground beyond
        var floor = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 60f, BottomRadius = 60f, Height = 0.4f, RadialSegments = 64 }, Position = new Vector3(0f, -0.2f, 0f) };
        floor.MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#8a7c6a"), Roughness = 0.9f };
        World.AddChild(floor);
        var land = new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(1400f, 1400f) }, Position = new Vector3(0f, -0.45f, 0f) };
        land.MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#3c3a30"), Roughness = 1f };
        World.AddChild(land);

        // the Ring: an arcade of sinter arches round the plaza, a lamp between every pair
        const int arches = 28; const float ringR = 26f;
        for (int i = 0; i < arches; i++)
        {
            float a = Mathf.Tau * i / arches;
            var at = new Vector3(Mathf.Sin(a) * ringR, 0f, Mathf.Cos(a) * ringR);
            Put("LU_arcade_arch", at, a + Mathf.Pi, Vector3.One);
            var la = a + Mathf.Pi / arches;
            var lp = new Vector3(Mathf.Sin(la) * (ringR - 2.2f), 0f, Mathf.Cos(la) * (ringR - 2.2f));
            if (Put("LU_lamp_post", lp, la, Vector3.One) is { } lamp)
            {
                ProxyProps.SetState(lamp, "lit");
                if (i % 2 == 0) { lamp.AddChild(new OmniLight3D { Position = new Vector3(0f, 3.0f, 0f), LightColor = LampCol, LightEnergy = 2.2f, OmniRange = 9f }); Lamps++; }
            }
        }
        // the fountain in the middle, stalls under the arches
        Put("OW_fountain_city", Vector3.Zero, 0f, new Vector3(1.3f, 1.3f, 1.3f));
        for (int i = 0; i < 6; i++)
        {
            float a = Mathf.Tau * (i + 0.5f) / 6f + 0.3f;
            if (Put("LU_market_stall", new Vector3(Mathf.Sin(a) * 17f, 0f, Mathf.Cos(a) * 17f), a + Mathf.Pi, Vector3.One) is { } st) ProxyProps.SetState(st, "open");
        }
        // the Ring's houses behind the arcade: sinter walls, copper roofs, two and three storeys
        const int houses = 22;
        for (int i = 0; i < houses; i++)
        {
            float a = Mathf.Tau * i / houses;
            float r = 36f + (i % 3) * 1.5f;
            float h = 8f + (i * 37 % 3) * 3.5f;
            var b = new CsgBox3D { Size = new Vector3(9.5f, h, 7f), Position = new Vector3(Mathf.Sin(a) * r, h * 0.5f, Mathf.Cos(a) * r), Rotation = new Vector3(0f, a, 0f), UseCollision = false };
            World.AddChild(b);
            Pieces += ProxyCity.Building(b, "sinter", "copper", 4100 + i);
            b.Visible = true;
        }
        // the Citadel on its raised hill to the west, against the sunset
        Put("CT_hill_terrace", new Vector3(-190f, -2f, 150f), Mathf.Pi / 2f, new Vector3(1.6f, 2.6f, 1.6f));
        Put("CT_citadel_assembled", new Vector3(-190f, 23f, 150f), Mathf.Pi / 2f, new Vector3(1.6f, 1.6f, 1.6f));
        // the moons: the true moon rising in the east, the smaller gold false moon fixed in the south
        // v10 (12/04): no true moon on the title. In the east it sits under the menu's haze and read as a flat grey disc behind
        // the words; at dusk the full moon is still below the eastern rooftops. The false moon alone hangs in the south.
        TrueMoon = null;
        FalseMoon = Put("SKY_false_moon", new Vector3(-250f, 225f, 440f), 0f, Vector3.One * 15f);
        // each moon gets its own light from the camera's side, so it reads as lit in the sky, not a dark disc against the
        // sunset: the true moon cream, the false moon yellow-gold (canon 12/03)
        foreach (var (m, col) in new[] { (TrueMoon, new Color("#fff1d8")), (FalseMoon, new Color("#ffd36a")) })
        {
            if (m == null) continue;
            foreach (var g in m.FindChildren("*", "GeometryInstance3D", true, false)) if (g is GeometryInstance3D gi) { gi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; gi.Layers = 2;
                gi.MaterialOverlay = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BlendMode = BaseMaterial3D.BlendModeEnum.Add, AlbedoColor = col * (m == TrueMoon ? 0.75f : 0.5f), DisableFog = true }; }
            var toward = -m.Position.Normalized();
            World.AddChild(new OmniLight3D { Position = m.Position + toward * 60f, LightColor = col, LightEnergy = 6f, OmniRange = 110f, OmniAttenuation = 0.4f, LightCullMask = 2 });
        }
        Cam = new Camera3D { Fov = 58f, Far = 2000f, Current = true };
        World.AddChild(Cam);
    }

    public override void _Ready() => Place(0f);

    Node3D Put(string id, Vector3 at, float rotY, Vector3 scale)
    {
        var p = ProxyArt.Make($"pieces/{id}.glb");
        if (p == null) return null;
        ProxyArt.Mark(p);
        World.AddChild(p);
        p.Position = at; p.Rotation = new Vector3(0f, rotY, 0f); p.Scale = scale;
        ProxyProps.Rest(p);
        Pieces++;
        return p;
    }

    /// <summary>The camera: on the Ring's north side looking south across the fountain. The sunset and the Citadel's hill sit
    /// to the right (west), the true moon rises low on the left (east), the false moon hangs high in the south. It sways
    /// slowly either side of that view and breathes in height, so the composition always holds.</summary>
    void Place(float dt)
    {
        _t += dt;
        float yaw = Mathf.DegToRad(_a + Drift * Mathf.Sin(_t * 0.045f));
        var eye = new Vector3(5f + 3f * Mathf.Sin(_t * 0.03f), 7.5f + 0.4f * Mathf.Sin(_t * 0.21f), -24f);
        var dir = new Vector3(-0.28f, 0.13f, 1f).Normalized().Rotated(Vector3.Up, yaw);
        Cam.Position = eye;
        Cam.LookAt(eye + dir * 50f, Vector3.Up);
    }

    /// <summary>Tests and shots: put the camera at a drift angle in degrees.</summary>
    public void SetAngle(float deg) { _a = deg; if (IsInsideTree()) Place(0f); }

    public override void _Process(double delta) { if (Cam != null) Place((float)delta); }
}
