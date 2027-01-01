using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Player;

namespace Remiris.Levels;

/// <summary>v9.0 M5: a bare scene for walking a block-out. `-- --level=hoarfrost` (SceneSwitcher loads this
/// scene), or run res://scenes/blockout.tscn directly. Sky, a low dusk sun, the player at the first room's entry.
/// `--level-labels` names every object; `--level-nofoes` leaves the foes out; `--rebirth` starts a New Game+ with the
/// rebirth screen and the soul file (Rebirth).</summary>
public partial class BlockoutScene : Node3D
{
    public const string ScenePath = "res://scenes/blockout.tscn";
    public static string Requested =>
        OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--level="))?.Substring("--level=".Length) ?? (OS.GetCmdlineUserArgs().Contains("--rebirth") || Slice ? "festival" : "hoarfrost");
    /// <summary>`--slice`: the vertical slice's levels in order, each going on to the next when it ends.</summary>
    public static bool Slice => OS.GetCmdlineUserArgs().Contains("--slice");
    /// <summary>Where the next level of the slice puts the player (a named spawn point), by the level left.</summary>
    public static readonly Dictionary<string, string> SliceSpawn = new() { ["festival"] = "shelter_cots" };
    string _spawn = "";
    public static readonly Dictionary<string, string> SliceNext = new() { ["festival"] = "slice_spaces", ["slice_spaces"] = "pyre" };
    public Blockout Level { get; private set; }
    public PlayerController Player { get; private set; }
    public static BlockoutScene Instance { get; private set; }
    /// <summary>v9 front end: the save keeper (manual saves, checkpoints) while this scene is up.</summary>
    public WorldSaves Saves { get; private set; }
    SaveData _loading;

    public override void _EnterTree() => Instance = this;
    public override void _ExitTree() { if (Instance == this) Instance = null; }

    public override void _Ready()
    {
        // --origin=family|orphan|escaped: the New Game origin the Festival course starts in
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--origin=")) is { } origin) Remiris.Story.WorldState.Set("origin", origin["--origin=".Length..]);
        var sky = new ProceduralSkyMaterial { SkyTopColor = new Color(0.22f, 0.26f, 0.44f), SkyHorizonColor = new Color(0.84f, 0.6f, 0.46f), GroundHorizonColor = new Color(0.4f, 0.34f, 0.3f) };
        AddChild(new WorldEnvironment
        {
            Name = "WorldEnvironment",
            Environment = new Environment { BackgroundMode = Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = sky }, AmbientLightSource = Environment.AmbientSource.Sky, AmbientLightEnergy = 0.6f, TonemapMode = Environment.ToneMapper.Filmic },
        });
        AddChild(new DirectionalLight3D { Name = "DuskSun", LightEnergy = 0.7f, LightColor = new Color("#F0A070"), ShadowEnabled = true, RotationDegrees = new Vector3(-35f, 150f, 0f) });
        Player = EngineCalls.Load<PackedScene>("res://scenes/player.tscn").Instantiate<PlayerController>();
        Player.Name = "Player";
        AddChild(Player);
        Saves = new WorldSaves { Name = "WorldSaves", Player = Player, LevelOf = () => Level };
        AddChild(Saves);
        // v9 front end: a world save waiting to load (Continue / Load) builds the level it was made in
        if (SaveSystem.Pending is { Phase: WorldSaves.Phase } pending)
        {
            SaveSystem.Pending = null;
            _loading = pending;
            _next = WorldSaves.BeginLoad(pending);
            BuildLevel();
            return;
        }
        // --rebirth: a New Game+ start. The rebirth screen first (keep the body or change it), the soul applied, then the level
        if (OS.GetCmdlineUserArgs().Contains("--rebirth"))
        {
            var screen = new RebirthScreen { Name = "Rebirth", Carry = Rebirth.Read() ?? Rebirth.Gather("") };
            screen.Chosen += _ => CallDeferred(MethodName.BuildLevel);
            AddChild(screen);
            Player.CutsceneLock = true;
            Input.MouseMode = Input.MouseModeEnum.Visible;
            return;
        }
        BuildLevel();
    }

    string _next = "";

    /// <summary>Act 5: stepping through the ring tower's gate builds the moon prison in its place.</summary>
    void ToMoon() => Swap("moon_prison");
    /// <summary>The overworld's ring tower door builds the tower's climb in its place.</summary>
    void ToTower() => Swap("ring_tower");

    /// <summary>`--level-aerial=&lt;file.png&gt;`: a high camera over the level's start looking north, saved after a moment.</summary>
    async void Aerial(string file)
    {
        var cam = new Camera3D { Name = "AerialCam", Far = 30000f, Near = 2f, Fov = 60f, Current = true };
        AddChild(cam);
        var c = Level.Start;
        // `--aerial-from=x,y,z` and `--aerial-at=x,z` (metres from the start); default: high in the north, looking south
        Vector3 Arg(string key, Vector3 or)
        {
            var a = OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith(key));
            if (a == null) return or;
            var p = a[key.Length..].Split(',').Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            return p.Length == 3 ? new Vector3(p[0], p[1], p[2]) : new Vector3(p[0], 0, p[1]);
        }
        cam.GlobalPosition = c + Arg("--aerial-from=", new Vector3(-900f, 2200f, -3600f));
        cam.LookAt(c + Arg("--aerial-at=", new Vector3(-300f, 0, 600f)), Vector3.Up);
        foreach (var layer in GetTree().Root.FindChildren("*", "CanvasLayer", true, false).OfType<CanvasLayer>()) layer.Visible = false;
        for (int i = 0; i < 30; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        GetViewport().GetTexture().GetImage().SavePng(file);
        GetTree().Quit();
    }

    /// <summary>The slice's next level after this one.</summary>
    void Next()
    {
        if (SliceNext.TryGetValue(Level.Data.Name, out var next)) { _spawn = SliceSpawn.GetValueOrDefault(Level.Data.Name, ""); Swap(next); }
    }

    void Swap(string level)
    {
        Level?.QueueFree();
        _next = level;
        BuildLevel();
    }

    /// <summary>v10 perf (draw calls): a level that brings its own shadowed sun (the Festival course's moon) keeps the
    /// scene's dusk sun for its light but not its shadows. Two shadowed suns drew every caster twice more (Festival:
    /// 266 of 611 draws) and cast doubled shadows at two angles.</summary>
    void OneShadowSun()
    {
        var own = GetNodeOrNull<DirectionalLight3D>("DuskSun");
        if (own == null || Level == null) return;
        bool levelSun = Level.FindChildren("*", "DirectionalLight3D", true, false).OfType<DirectionalLight3D>().Any(l => l.ShadowEnabled && l.Visible);
        own.ShadowEnabled = !levelSun;
    }

    void BuildLevel()
    {
        Player.CutsceneLock = false;
        if (DisplayServer.GetName() != "headless") Input.MouseMode = Input.MouseModeEnum.Captured;
        Level = Blockout.Build(this, _next != "" ? _next : Requested, Vector3.Up * 80f, Player,   // high: the player resets below y -30, and Hoarfrost goes 42 m down
            !OS.GetCmdlineUserArgs().Contains("--level-nofoes"));
        OneShadowSun();
        Player.TeleportTo(Level.Start, Level.Course != null ? Level.Course.StartYaw : Mathf.Pi);
        if (_spawn != "" && Level.SpawnAt(_spawn, out var sAt, out var sYaw)) Player.TeleportTo(sAt, sYaw);
        _spawn = "";
        if (_loading != null)
        {
            WorldSaves.ApplyCharacter(Player, _loading.Character);
            if (Remiris.Systems.Rewind.Finish(_loading) is { Length: > 0 } rl) Player.Post(rl);   // 12/13: Remember or Clean load
            Player.TeleportTo(new Vector3(_loading.X, _loading.Y, _loading.Z) + Vector3.Up * 0.05f, _loading.Yaw);
            Player.Post($"Loaded {(_loading.Slot == SaveSystem.Checkpoint ? "the checkpoint" : _loading.Slot.Replace("slot", "slot "))} - {_loading.Location}");
            _loading = null;
        }
        else Saves?.CallDeferred(WorldSaves.MethodName.CheckpointDeferred, "level");   // a new level: the checkpoint is written
        foreach (var e in Level.Data.Errors) GD.PushWarning("[blockout] " + e);
        if (Level.Kit is RingTowerKit tower) tower.ToMoon += () => CallDeferred(MethodName.ToMoon);
        if (Level.Kit is RegionKit world)
        {
            world.ToLevel += lvl => CallDeferred(MethodName.Swap, lvl);
        }
        if (Level.Kit is SliceKit slice) { slice.ToPyre += () => CallDeferred(MethodName.Next); slice.Rested += () => Saves?.CallDeferred(WorldSaves.MethodName.CheckpointDeferred, "shrine"); }
        if (Slice && Level.Course != null) Level.Course.Completed += () => CallDeferred(MethodName.Next);
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--rooftop-run=")) is { } roof
            && RooftopRun.Spawn(Level, roof["--rooftop-run=".Length..], Level.Start, Player) is { } run)
            Player.TeleportTo(run.StartAt, run.GlobalRotation.Y + Mathf.Pi);   // traversal lane 12/10: try a rooftop run
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--level-aerial=")) is { } shot) Aerial(shot["--level-aerial=".Length..]);
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--level-perf=")) is { } perf && Level.Kit is RegionKit rk) Perf(rk, perf["--level-perf=".Length..]);
        if (OS.GetCmdlineUserArgs().Contains("--level-elements-demo")) Remiris.Debugging.RealLevelDemo.Attach(Level);   // debug clip of the Act 2 element setups
    }

    /// <summary>`--level=world --level-perf=&lt;file.json&gt;`: the performance sweep. Stands the player at each spot for 4 s
    /// (turning a full circle), then rides the herds highway at 25 m/s; writes per-spot draw calls, objects, primitives,
    /// frame and process times, StreamAt times, bodied people and wild animals, then quits.</summary>
    async void Perf(RegionKit k, string file)
    {
        var spots = new (string id, float x, float z)[] { ("city_centre", 0, 60), ("lumen_ring_market", 150, -60), ("west_gate", -520, 0), ("old_castle", -700, -150),
            ("groves_village", -600, -2470), ("reach_two_wells", 2120, -1560), ("veil_canopy", 1650, 1000), ("crowns_quarry", -2450, 220), ("saltmouth", 150, 2080), ("thrum_door", 2570, 660) };
        var rows = new Godot.Collections.Array();
        await ToSignal(GetTree().CreateTimer(2.0), SceneTreeTimer.SignalName.Timeout);
        // census: what geometry the whole scene holds, by kind and name prefix (where the draw calls come from)
        var census = new System.Collections.Generic.Dictionary<string, int>();
        var st = new System.Collections.Generic.Stack<Node>(); st.Push(GetTree().Root);
        while (st.Count > 0) { var n = st.Pop(); foreach (var c in n.GetChildren()) st.Push(c); if (n is GeometryInstance3D g && g.IsVisibleInTree()) { string key = g.GetType().Name + ":" + n.Name.ToString().Split('_')[0] + (g.VisibilityRangeEnd > 0 ? "(ranged)" : ""); census[key] = census.GetValueOrDefault(key) + 1; } }
        var cen = new Godot.Collections.Dictionary(); foreach (var kv in census.OrderByDescending(x => x.Value).Take(30)) cen[kv.Key] = kv.Value;
        foreach (var (id, x, z) in spots)
        {
            Player.TeleportTo(Level.ToGlobal(new Vector3(x, 0, z)) + Vector3.Up * 2f, 0f);
            k.StreamMaxMs = 0;
            await ToSignal(GetTree().CreateTimer(1.0), SceneTreeTimer.SignalName.Timeout);
            rows.Add(await Sample(k, id, 4.0, true));
        }
        // the ride: 25 m/s up the herds highway from the east gate to Volt, streaming cells as it goes
        k.StreamMaxMs = 0;
        var from = new Vector3(390, 0, -390); var to = new Vector3(2170, 0, -2400);
        int builds0 = k.Builds;
        var ride = new Godot.Collections.Dictionary { ["id"] = "ride_herds_highway_25mps" };
        double worst = 0, sum = 0; int frames = 0; int maxDraw = 0;
        float len = from.DistanceTo(to);
        for (float t = 0; t < len / 25f; t += (float)GetProcessDeltaTime())
        {
            var at = from.Lerp(to, t * 25f / len);
            Player.GlobalPosition = Level.ToGlobal(at) + Vector3.Up * 2f;
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            double ft = Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0;
            worst = System.Math.Max(worst, ft); sum += ft; frames++;
            maxDraw = System.Math.Max(maxDraw, (int)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame));
        }
        ride["frames"] = frames; ride["process_ms_avg"] = System.Math.Round(sum / System.Math.Max(1, frames), 2); ride["process_ms_max"] = System.Math.Round(worst, 2);
        ride["stream_ms_max"] = System.Math.Round(k.StreamMaxMs, 2); ride["cells_built"] = k.Builds - builds0; ride["draw_calls_max"] = maxDraw;
        rows.Add(ride);
        var outp = new Godot.Collections.Dictionary
        {
            ["level"] = "world",
            ["renderer"] = RenderingServer.GetCurrentRenderingDriverName(),
            ["resolution"] = GetViewport().GetVisibleRect().Size.ToString(),
            ["people_total"] = k.Npcs.Count,
            ["npc_cap"] = k.NpcCap,
            ["shops"] = k.Shops.Count,
            ["homes"] = k.Homes.Count,
            ["nodes"] = k.Nodes.Count,
            ["cult_sites"] = k.CultSites.Count,
            ["batched_boxes"] = k.Batched,
            ["batches"] = k.Batches,
            ["far_culled"] = k.FarCulled,
            ["census"] = cen,
            ["cells_total"] = k.TotalCells,
            ["trees"] = k.Trees,
            ["rows"] = rows
        };
        using (var f = FileAccess.Open(file, FileAccess.ModeFlags.Write)) f.StoreString(EngineCalls.Json(outp, "  "));
        GetTree().Quit();
    }

    async System.Threading.Tasks.Task<Godot.Collections.Dictionary> Sample(RegionKit k, string id, double secs, bool turn)
    {
        int draws = 0, drawMax = 0, objs = 0, prims = 0, frames = 0, npcs = 0, wild = 0;
        double proc = 0, procMax = 0, phys = 0, fps = 0, kit = 0; k.TickMaxMs = 0;
        var start = Time.GetTicksMsec();
        while ((Time.GetTicksMsec() - start) / 1000.0 < secs)
        {
            if (turn) Player.Rotation = Player.Rotation with { Y = (float)((Time.GetTicksMsec() - start) / 1000.0 / secs * System.Math.Tau) };
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            int dc = (int)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
            draws += dc; drawMax = System.Math.Max(drawMax, dc);
            objs = System.Math.Max(objs, (int)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalObjectsInFrame));
            prims = System.Math.Max(prims, (int)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame));
            double p = Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0;
            proc += p; procMax = System.Math.Max(procMax, p);
            phys += Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0;
            fps += Performance.GetMonitor(Performance.Monitor.TimeFps); kit += k.TickMs;
            npcs = System.Math.Max(npcs, k.ActiveNpcs); wild = System.Math.Max(wild, k.Wilds.Count);
            frames++;
        }
        frames = System.Math.Max(1, frames);
        return new Godot.Collections.Dictionary
        {
            ["id"] = id,
            ["frames"] = frames,
            ["draw_calls_avg"] = draws / frames,
            ["draw_calls_max"] = drawMax,
            ["objects_max"] = objs,
            ["primitives_max"] = prims,
            ["process_ms_avg"] = System.Math.Round(proc / frames, 2),
            ["process_ms_max"] = System.Math.Round(procMax, 2),
            ["physics_ms_avg"] = System.Math.Round(phys / frames, 2),
            ["fps_avg"] = System.Math.Round(fps / frames, 1),
            ["stream_ms_max"] = System.Math.Round(k.StreamMaxMs, 2),
            ["world_tick_ms_avg"] = System.Math.Round(kit / frames, 3),
            ["world_tick_ms_max"] = System.Math.Round(k.TickMaxMs, 2),
            ["cells_loaded"] = k.Loaded.Count,
            ["npcs_bodied_max"] = npcs,
            ["wild_alive_max"] = wild
        };
    }
}
