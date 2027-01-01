using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Characters;
using Remiris.Shared;

namespace Remiris.Coop;

/// <summary>
/// One player's raw devices for the co-op prototype: a keyboard block and one pad. The real game reads the InputMap
/// through IPlayerInputSource; giving each slot its own device is the WS1 input work in the plan.
/// </summary>
public sealed class CoopDevices
{
    public readonly int Pad;
    readonly Key _f, _b, _l, _r, _jump, _turnL, _turnR, _hud;
    public CoopDevices(int pad, Key f, Key b, Key l, Key r, Key jump, Key turnL, Key turnR, Key hud)
    { Pad = pad; _f = f; _b = b; _l = l; _r = r; _jump = jump; _turnL = turnL; _turnR = turnR; _hud = hud; }

    public static readonly CoopDevices P1 = new(0, Key.W, Key.S, Key.A, Key.D, Key.Space, Key.Q, Key.E, Key.V);
    public static readonly CoopDevices P2 = new(1, Key.I, Key.K, Key.J, Key.L, Key.Enter, Key.U, Key.O, Key.N);
    /// <summary>Hold to show the full co-op HUD. Pad: the PS5 touchpad press, free in PadMap today [my pick; Xbox has no
    /// touchpad, so it needs a second home when the real binding moves to PadMap in C1].</summary>
    public bool Hud() => Input.IsPhysicalKeyPressed(_hud) || Input.IsJoyButtonPressed(Pad, JoyButton.Touchpad) || Input.IsJoyButtonPressed(Pad, JoyButton.Misc1);

    static float K(Key k) => Input.IsPhysicalKeyPressed(k) ? 1f : 0f;
    static float Dz(float v) => Mathf.Abs(v) < 0.2f ? 0f : v;

    /// <summary>Stick-style move: x right, y back (Godot's GetVector shape).</summary>
    public Vector2 Move()
    {
        var v = new Vector2(K(_r) - K(_l), K(_b) - K(_f));
        v += new Vector2(Dz(Input.GetJoyAxis(Pad, JoyAxis.LeftX)), Dz(Input.GetJoyAxis(Pad, JoyAxis.LeftY)));
        return v.LimitLength(1f);
    }
    public bool Jump() => Input.IsPhysicalKeyPressed(_jump) || Input.IsJoyButtonPressed(Pad, JoyButton.A);
    public float Turn() => K(_turnR) - K(_turnL) + Dz(Input.GetJoyAxis(Pad, JoyAxis.RightX));
}

/// <summary>A plain body with the low-poly human on it. Stands in for P1 and P2 until the real controller is per-slot.</summary>
public partial class CoopStandIn : CharacterBody3D
{
    public CoopDevices Devices;
    /// <summary>Tests drive this instead of the devices.</summary>
    public Vector2? ScriptedMove;
    public float Yaw;
    public HumanRig Rig { get; private set; }

    public static CoopStandIn Make(string name, CoopDevices dev, HumanRig.Look look)
    {
        var s = new CoopStandIn { Name = name, Devices = dev };
        s.AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.8f }, Position = Vector3.Up * 0.9f });
        s.Rig = HumanRig.MakeNpc(s, 1.8f, look);
        return s;
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        var stick = ScriptedMove ?? Devices?.Move() ?? Vector2.Zero;
        // Movement is relative to this player's view heading (camera-relative, as in any overhead co-op camera).
        var basis = Basis.FromEuler(new Vector3(0f, Yaw, 0f));
        var wish = basis * new Vector3(stick.X, 0f, stick.Y);
        var v = Velocity;
        v.X = wish.X * Constants.CoopStandInSpeed;
        v.Z = wish.Z * Constants.CoopStandInSpeed;
        if (!IsOnFloor()) v.Y -= 18f * d;
        else if (ScriptedMove == null && (Devices?.Jump() ?? false)) v.Y = 6.5f;
        Velocity = v;
        MoveAndSlide();
        if (wish.LengthSquared() > 0.01f)
        {
            float face = Mathf.Atan2(-wish.X, -wish.Z);
            Rotation = new Vector3(0f, Mathf.LerpAngle(Rotation.Y, face, 1f - Mathf.Exp(-12f * d)), 0f);
        }
    }
}

/// <summary>
/// `-- --coop-yard`: the Lumen Ring plaza with two stand-in players and the dynamic split camera (v9 co-op prototype,
/// local branch only). The plaza's own player and director are removed so nothing else drives the camera.
/// </summary>
public partial class CoopYard : Node3D
{
    public static bool Pending;
    /// <summary>C1: the real player controller, once per seat. `--coop-standins` brings back the plain C0 bodies.</summary>
    public CharacterBody3D P1 { get; private set; }
    public CharacterBody3D P2 => Session != null ? Session.P2 : _stand2;
    CharacterBody3D _stand2;
    /// <summary>C2: join / leave, assists, guest ledger, tougher foes. Null with --coop-standins.</summary>
    public CoopSession Session { get; private set; }
    public Remiris.Player.PlayerController Real1 => P1 as Remiris.Player.PlayerController;
    public Remiris.Player.PlayerController Real2 => P2 as Remiris.Player.PlayerController;
    public bool StandIns { get; private set; }
    public CoopSeatHud SeatHud => Session?.SeatHud;
    /// <summary>Seat 2 plays as a guest in this world: reduced XP, loot kept, no story (C3).</summary>
    public GuestSession Guest => Session?.Guest;
    public DynamicSplitCamera Rig => Session != null ? Session.Rig : _standRig;
    DynamicSplitCamera _standRig;
    public bool ScriptedHudA, ScriptedHudB;
    Node3D _plaza;
    const float RoofSize = 6f;
    /// <summary>Top centre of the rooftop stand-in block.</summary>
    public static readonly Vector3 Roof = Spawn + new Vector3(-9f, 6f - 0.2f, -4f);

    public static readonly Vector3 Spawn = new(0f, 0.2f, 24f);   // [GUESS] open paving south of the Ring centre

    public override void _Ready()
    {
        _plaza = EngineCalls.Load<PackedScene>(Core.SceneSwitcher.PlazaPath).Instantiate<Node3D>();
        StandIns = System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--coop-standins") >= 0;
        foreach (var n in StandIns ? new[] { "Player", "Prologue", "Dummies" } : new[] { "Prologue", "Dummies" })
        {
            var node = _plaza.GetNodeOrNull(n);
            if (node != null) { _plaza.RemoveChild(node); node.Free(); }
        }
        AddChild(_plaza);
        // A 6 m block beside the spawn stands in for a rooftop, to try the different-floors split. [GUESS] spot, clear paving.
        var roof = new StaticBody3D { Name = "CoopRoofStandIn", Position = Roof + new Vector3(0f, -RoofSize * 0.5f, 0f) };
        roof.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = Vector3.One * RoofSize } });
        roof.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = Vector3.One * RoofSize }, MaterialOverride = HumanRig.Mat(new Color("#6E5A44")) });
        AddChild(roof);
        if (StandIns)
        {
            var s1 = CoopStandIn.Make("CoopP1", CoopDevices.P1, new HumanRig.Look { Shirt = new Color("#8A5A2B"), Pants = new Color("#3A3028") });
            var s2 = CoopStandIn.Make("CoopP2", CoopDevices.P2, new HumanRig.Look { Shirt = new Color("#2E4A6B"), Pants = new Color("#2A2A30") });
            AddChild(s1); AddChild(s2);
            P1 = s1; _stand2 = s2;
            P1.GlobalPosition = Spawn; s2.GlobalPosition = Spawn + new Vector3(2f, 0f, 0f);
            _standRig = new DynamicSplitCamera { Name = "CoopCamera" };
            AddChild(_standRig);
            _standRig.Bind(P1, s2, 0f);
            _standRig.HudHeldA = () => ScriptedHudA || CoopDevices.P1.Hud();
            _standRig.HudHeldB = () => ScriptedHudB || CoopDevices.P2.Hud();
        }
        else
        {
            // Seat 1 is the plaza's own player, so everything the plaza wires to it still works. Seat 2 is a second copy
            // of the same scene with Seat = 1: its own pad, its own copy of the InputMap (CoopInput), same powers and moves.
            var p1 = _plaza.GetNode<Remiris.Player.PlayerController>("Player");
            P1 = p1;
            p1.GlobalPosition = Spawn;
            p1.HelpVisible = false;
            CoopInput.KeyboardSeat2 = true;   // couch test: IJKL / Enter / N drive player 2 in the yard
            Session = CoopSession.Make(p1);
            Session.ScriptedHudA = () => ScriptedHudA; Session.ScriptedHudB = () => ScriptedHudB;
            AddChild(Session);
            Session.SetPads(0, 1);
            Session.JoinNow();   // the yard starts with both players in; pad 2 Start held 1 s (or F11) leaves, tap rejoins
        }
        foreach (var arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--coop-shots=")) Shots(arg.Substring("--coop-shots=".Length));
            else if (arg.StartsWith("--coop-emote-shots=")) EmoteShots(arg.Substring("--coop-emote-shots=".Length));
            else if (arg.StartsWith("--coop-trade-shots=")) TradeShots(arg.Substring("--coop-trade-shots=".Length));
    }

    /// <summary>`-- --coop-yard --coop-shots=DIR`: four stills for the design doc (shared, shared wide, split, forced).</summary>
    async void Shots(string dir)
    {
        DirAccess.MakeDirRecursiveAbsolute(dir);
        var tree = GetTree();
        async System.Threading.Tasks.Task Shot(string name, Vector3 a, Vector3 b, float yaw, string forced = null, int frames = 90)
        {
            P1.GlobalPosition = a; P2.GlobalPosition = b; P1.Velocity = P2.Velocity = Vector3.Zero;
            Rig.YawA = Rig.YawB = yaw; Rig.ForcedReason = forced;
            P1.LookAt(b with { Y = a.Y }, Vector3.Up); P2.LookAt(a with { Y = b.Y }, Vector3.Up);
            for (int i = 0; i < frames; i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            GetViewport().GetTexture().GetImage().SavePng(dir.PathJoin(name + ".png"));
            // Cost read: the root viewport's own counts, plus P2's viewport through its RID when split.
            var rs = RenderingServer.Singleton;
            long Count(Rid vp, RenderingServer.ViewportRenderInfo info) => rs.ViewportGetRenderInfo(vp, RenderingServer.ViewportRenderInfoType.Visible, info);
            var rootVp = GetViewport().GetViewportRid(); var bVp = Rig.ViewB.GetViewportRid();
            long drawA = Count(rootVp, RenderingServer.ViewportRenderInfo.DrawCallsInFrame), objA = Count(rootVp, RenderingServer.ViewportRenderInfo.ObjectsInFrame);
            long drawB = Rig.Last.Split ? Count(bVp, RenderingServer.ViewportRenderInfo.DrawCallsInFrame) : 0, objB = Rig.Last.Split ? Count(bVp, RenderingServer.ViewportRenderInfo.ObjectsInFrame) : 0;
            GD.Print($"coop shot {name}: split={Rig.Last.Split} reason={Rig.Last.Reason} apart={Rig.Last.FlatDistance:0.0} draws P1 view={drawA} P2 view={drawB} objects {objA}+{objB} frame_ms={Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:0.0}");
        }
        await Shot("1_shared_close", Spawn, Spawn + new Vector3(3f, 0f, 1f), 0f);
        await Shot("2_shared_wide", Spawn + new Vector3(-6f, 0f, 2f), Spawn + new Vector3(8f, 0f, -3f), 0.3f);
        await Shot("3_split_diagonal", Spawn + new Vector3(-12f, 0f, 8f), Spawn + new Vector3(14f, 0f, -16f), 0.3f);
        await Shot("4_split_side", Spawn + new Vector3(-16f, 0f, 0f), Spawn + new Vector3(16f, 0f, 0f), 0f);
        await Shot("5_roof_vs_street", Roof + new Vector3(0f, 0.1f, 0f), Roof + new Vector3(5f, -5.9f, 3f), 0f);
        await Shot("6_forced_close", Spawn, Spawn + new Vector3(4f, 0f, 0f), 0f, "a labyrinth door");
        ScriptedHudA = true;   // P1 holds the HUD button, P2 does not
        await Shot("7_hud_held_p1", Spawn + new Vector3(-12f, 0f, 8f), Spawn + new Vector3(14f, 0f, -16f), 0.3f);
        ScriptedHudB = true;
        await Shot("8_hud_held_both_roof", Roof + new Vector3(0f, 0.1f, 0f), Roof + new Vector3(5f, -5.9f, 3f), 0f);
        ScriptedHudA = ScriptedHudB = false;
        tree.Quit();
    }

    /// <summary>`-- --coop-yard --coop-emote-shots=DIR`: stills of the interaction wheel and every emote (Oriid 12/03).</summary>
    async void EmoteShots(string dir)
    {
        DirAccess.MakeDirRecursiveAbsolute(dir);
        var tree = GetTree();
        async System.Threading.Tasks.Task F(int n) { for (int i = 0; i < n; i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame); }
        await F(30);
        var ci = Session?.Interact;
        if (ci == null) { GD.PrintErr("emote shots: no co-op session"); tree.Quit(1); return; }
        Rig.ShowStatus = false;
        void Place(float apart)
        {
            P1.GlobalPosition = Spawn + new Vector3(-apart / 2f, 0f, 0f); P2.GlobalPosition = Spawn + new Vector3(apart / 2f, 0f, 0f);
            P1.Velocity = P2.Velocity = Vector3.Zero;
        }
        async System.Threading.Tasks.Task Shot(string name, int frames)
        {
            await F(frames);
            GetViewport().GetTexture().GetImage().SavePng(dir.PathJoin(name + ".png"));
            GD.Print($"emote shot {name}: pose1={Real1.Rig?.Pose} pose2={Real2.Rig?.Pose}");
        }
        Rig.YawA = Rig.YawB = 0f;
        float toCam = Mathf.Pi;   // the view looks along -Z; a body at yaw pi faces +Z, toward it
        ci.ShotFace[0] = ci.ShotFace[1] = toCam;
        Place(2.4f); await F(20);
        // the wheel, both players, one pointing at a wedge
        ci.ScriptedHold[0] = ci.ScriptedHold[1] = true;
        await F(20);
        Real1.CoopWheelAim = new Vector2(0.7f, -0.7f); Real2.CoopWheelAim = new Vector2(0f, 1f);
        await Shot("01_wheels", 6);
        Real1.CoopWheelAim = new Vector2(-0.7f, -0.7f);   // dwell on "Emotes >": the emote ring swaps in
        await F(30);
        Real1.CoopWheelAim = new Vector2(0.75f, -0.65f);
        await Shot("02_emote_ring", 4);
        ci.ScriptedHold[0] = ci.ScriptedHold[1] = false;
        await F(4);
        var pairs = new[] { ("wave", "salute"), ("cheer", "laugh"), ("bow", "shrug"), ("sit", "point") };
        int k = 3;
        foreach (var (a, b) in pairs)
        {
            Place(2.4f); await F(4);
            ci.Choose(0, a); ci.Choose(1, b);
            await Shot($"{k++:00}_{a}_{b}", 40);
        }
        Place(2.4f); await F(4);
        ci.Choose(0, "come_here"); ci.Choose(1, "ping");
        await Shot($"{k++:00}_calls", 30);
        // side view: sit and bow, to check the legs and the bend
        ci.ShotFace[0] = ci.ShotFace[1] = Mathf.Pi / 2f;
        Place(2.4f); await F(4);
        ci.Choose(0, "sit"); ci.Choose(1, "bow");
        await Shot($"{k++:00}_side_sit_bow", 40);
        ci.ShotFace[0] = ci.ShotFace[1] = null;
        foreach (var pair in new[] { "high_five", "arm_clasp", "embrace", "back_to_back", "toast" })
        {
            Place(2.2f); await F(60);
            ci.Choose(0, pair);
            if (pair == "high_five") await Shot($"{k++:00}_{pair}_ask", 30); else await F(20);
            ci.Choose(1, pair);
            await Shot($"{k++:00}_{pair}", pair == "high_five" ? 22 : pair == "toast" ? 70 : 45);
        }
        tree.Quit();
    }

    /// <summary>`-- --coop-yard --coop-trade-shots=DIR`: stills of the trade windows, one screen and split (coordinator 12/04).</summary>
    async void TradeShots(string dir)
    {
        DirAccess.MakeDirRecursiveAbsolute(dir);
        var tree = GetTree();
        async System.Threading.Tasks.Task F(int n) { for (int i = 0; i < n; i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame); }
        await F(30);
        var ci = Session?.Interact; var tr = ci?.Trade;
        if (tr == null) { GD.PrintErr("trade shots: no co-op session"); tree.Quit(1); return; }
        Rig.ShowStatus = false;
        Rig.YawA = Rig.YawB = 0f;
        P1.GlobalPosition = Spawn + new Vector3(-1.2f, 0f, 0f); P2.GlobalPosition = Spawn + new Vector3(1.2f, 0f, 0f);
        Remiris.Systems.Purse.Earn(240, "shots"); CoopPurse.Guest.Marks = 35;
        Real2.Inventory.TryAdd(Remiris.Items.ItemDatabase.Create(Remiris.Items.ItemDatabase.FieldBandage, 3));
        await F(20);
        ci.ShotFace[0] = ci.ShotFace[1] = Mathf.Pi;
        ci.Choose(0, "trade");
        await F(20);
        GetViewport().GetTexture().GetImage().SavePng(dir.PathJoin("01_trade_ask.png"));
        ci.Choose(1, "trade");
        await F(10);
        tr.OfferMarks(0, 30);
        var band = Real2.Inventory.Items.Select(x => x.Item).FirstOrDefault(i => i.Def.Id == Remiris.Items.ItemDatabase.FieldBandage);
        var free1 = tr.Rows(0).FirstOrDefault(r => r.Item != null && !r.Locked && r.Item.Def.Category == Remiris.Items.ItemCategory.Weapon)?.Item;
        if (band != null) tr.Offer(1, band, 2);
        if (free1 != null) tr.Offer(0, free1, 1);
        tr.Of(0).Cursor = 1; tr.Of(1).Cursor = tr.Rows(1).FindIndex(r => r.Item == band);
        tr.SetReady(1, true);
        await F(10);
        GetViewport().GetTexture().GetImage().SavePng(dir.PathJoin("02_trade_windows.png"));
        tr.SetReady(0, true);
        await F(30);
        GetViewport().GetTexture().GetImage().SavePng(dir.PathJoin("03_trade_sealing.png"));
        await F(50);
        GetViewport().GetTexture().GetImage().SavePng(dir.PathJoin("04_traded.png"));
        await F(60);
        tr.Open(); await F(5);
        Rig.ForcedReason = "trade shots";
        await F(40);
        GetViewport().GetTexture().GetImage().SavePng(dir.PathJoin("05_trade_split.png"));
        Rig.ForcedReason = null;
        tree.Quit();
    }

    public const string PlayerScenePath = "res://scenes/player.tscn";



    public override void _Process(double delta)
    {
        float d = (float)delta;
        if (P1 is CoopStandIn s1 && P2 is CoopStandIn s2)
        {
            Rig.Turn(s1.Devices.Turn() * Constants.CoopTurnSpeed * d, s2.Devices.Turn() * Constants.CoopTurnSpeed * d);
            s1.Yaw = Rig.YawA; s2.Yaw = Rig.YawB;
        }
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is InputEventKey k && k.Pressed && !k.Echo && k.PhysicalKeycode == Key.F7)
            { if (Rig != null) Rig.ForcedReason = Rig.ForcedReason == null ? "F7 test" : null; }
    }
}
