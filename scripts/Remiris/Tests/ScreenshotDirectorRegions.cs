using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Levels;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    /// <summary>Regional art (DRAFT, art thread 12/04): one view per climate zone, clear and in its weather.
    /// godot --path . res://tests/screenshots.tscn -- --region-looks [--region-only=ice_clear,coast_storm]
    /// Writes user://region_looks/&lt;name&gt;.png. Map points are world_blockout.json metres (x east, z south).</summary>
    async Task RegionLooks()
    {
        var size = new Vector2I(1600, 900);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        var args = OS.GetCmdlineUserArgs();
        string only = System.Array.Find(args, a => a.StartsWith("--region-only="))?["--region-only=".Length..];
        var dir = ProjectSettings.GlobalizePath("user://region_looks");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false; P.Health.GodMode = true;
        if (P.Hud != null) P.Hud.Visible = false;
        var cam = new Camera3D { Fov = 62f, Far = 4000f };
        _main.AddChild(cam);
        await Frames(10);
        P.Cam?.SetProcess(false);
        var lv = Blockout.Build(_main, "world", new Vector3(0f, 0f, 3000f), P, false);
        await Frames(10);
        var k = (RegionKit)lv.Kit;
        foreach (var l in lv.FindChildren("*", "Label3D", true, false).OfType<Label3D>()) l.Visible = false;
        Vector3 Map(float x, float z, float y = 0f) => lv.ToGlobal(new Vector3(x, y, z));
        async Task Shot(string name, string kind, float inten, Vector2 from, float camY, Vector2 look, float lookY = 4f, float hour = 18.5f, float fov = 62f)
        {
            if (only != null && !only.Split(',').Contains(name)) return;
            Remiris.World.Weather.Active = true;
            Remiris.World.Weather.Forced = System.Enum.Parse<Remiris.World.WeatherKind>(kind);
            Remiris.World.CityClock.SkipTo(hour);
            if (k.WeatherArt != null) k.WeatherArt.Snap = true;
            var at = Map(look.X, look.Y, lookY);
            var ahead = (at - Map(from.X, from.Y)) with { Y = 0f };
            P.Movement.Teleport(Map(from.X, from.Y, 0.5f) + ahead.Normalized() * 6f, 0f);
            for (int i = 0; i < 40; i++)
            {
                cam.Fov = fov; cam.MakeCurrent(); cam.GlobalPosition = Map(from.X, from.Y, camY); cam.LookAt(at, Vector3.Up);
                k.Dress?.StreamAt(lv.ToLocal(cam.GlobalPosition));
                await Frames(1);
            }
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var path = $"{dir}/{name}.png";
            GetViewport().GetTexture().GetImage().SavePng(path);
            GD.Print($"[region] {path} zone={Remiris.Art.ClimateDress.ZoneOf(from.X, from.Y)} cells={k.Dress?.Cells} inst={k.Dress?.Instances} wet={k.WeatherArt?.Wet:0.00} snow={k.WeatherArt?.Snow:0.00} sky={Remiris.World.SkyDriver.Instance != null} hour={Remiris.World.CityClock.Hour:0.0}");
        }
        // ice range: between the two hill rows, looking west at the snow peaks
        await Shot("ice_clear", "Clear", 0f, new Vector2(-1170f, -330f), 9f, new Vector2(-1500f, -420f), 30f);
        await Shot("ice_blizzard", "Blizzard", 1f, new Vector2(-1170f, -330f), 9f, new Vector2(-1500f, -420f), 30f);
        // Frostshatter: under the peaks in the far south-east
        // Frostshatter: the glass peaks from the foothills, then at the foot of a peak in snow
        if (k.Dress != null) k.Dress.Radius = 1500f;
        await Shot("frostshatter_clear", "Clear", 0f, new Vector2(2650f, 1380f), 40f, new Vector2(3450f, 2250f), 260f);
        if (k.Dress != null) k.Dress.Radius = 700f;
        await Shot("frostshatter_snow", "Snow", 1f, new Vector2(2930f, 1640f), 22f, new Vector2(3350f, 2150f), 220f);
        // north lakes and the Mire: the south shore of the Twin Mirrors
        await Shot("lakes_clear", "Clear", 0f, new Vector2(480f, -1180f), 6f, new Vector2(330f, -1480f), 1f);
        await Shot("lakes_fog", "Fog", 1f, new Vector2(480f, -1180f), 6f, new Vector2(330f, -1480f), 1f);
        // Azure coast: the beach, looking out to sea
        await Shot("coast_clear", "Clear", 0f, new Vector2(300f, 1880f), 6f, new Vector2(420f, 2300f), 0f);
        await Shot("coast_storm", "Storm", 1f, new Vector2(300f, 1880f), 6f, new Vector2(420f, 2300f), 0f);
        // the Endless Reach: farm plains to the north-east
        await Shot("reach_clear", "Clear", 0f, new Vector2(1600f, -1100f), 8f, new Vector2(1900f, -1500f), 2f);
        await Shot("reach_rain", "Rain", 1f, new Vector2(1600f, -1100f), 8f, new Vector2(1900f, -1500f), 2f);
        // weather 0003 variants
        await Shot("lakes_mist", "Mist", 1f, new Vector2(480f, -1180f), 6f, new Vector2(330f, -1480f), 1f);
        await Shot("ice_flurry", "Flurry", 1f, new Vector2(-1170f, -330f), 9f, new Vector2(-1500f, -420f), 30f);
        await Shot("ice_heavysnow", "HeavySnow", 1f, new Vector2(-1170f, -330f), 9f, new Vector2(-1500f, -420f), 30f);
        await Shot("reach_sleet", "Sleet", 1f, new Vector2(1600f, -1100f), 8f, new Vector2(1900f, -1500f), 2f);
        await Shot("ice_gale", "Gale", 1f, new Vector2(-1170f, -330f), 9f, new Vector2(-1500f, -420f), 30f);
        // night: both moons over the snow and over the sea (the false moon sits high in the south)
        await Shot("ice_night", "Clear", 0f, new Vector2(-1170f, -330f), 6f, new Vector2(-1170f, 200f), 420f, 23f);
        await Shot("coast_night", "Clear", 0f, new Vector2(300f, 1880f), 6f, new Vector2(300f, 2400f), 330f, 22.5f);
        await Shot("moon_false_close", "Clear", 0f, new Vector2(300f, 1880f), 6f, new Vector2(300f + 0.18f * 1000f, 1880f + 0.55f * 1000f), 6f + 0.82f * 1000f, 22.5f, 4f);
        // v2 (art 12/04): the Crowns, the Whispering Groves, the Veil and the farms outside the gate
        await Shot("crowns_clear", "Clear", 0f, new Vector2(-2250f, 60f), 7f, new Vector2(-2600f, -40f), 20f);
        await Shot("groves_mist", "Mist", 1f, new Vector2(-250f, -2250f), 6f, new Vector2(-380f, -2620f), 3f);
        await Shot("veil_dusk", "Clear", 0f, new Vector2(2150f, 650f), 6f, new Vector2(2500f, 900f), 8f, 18.6f);
        await Shot("tomb_clear", "Clear", 0f, new Vector2(-1640f, -1950f), 5f, new Vector2(-1720f, -2150f), 3f);
        await Shot("farms_clear", "Clear", 0f, new Vector2(1050f, 120f), 7f, new Vector2(1400f, 260f), 2f);
        Remiris.World.Weather.Forced = null;
    }
}
