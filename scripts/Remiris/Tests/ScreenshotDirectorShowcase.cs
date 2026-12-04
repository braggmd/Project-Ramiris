using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 art swap (DRAFT): a scripted showcase with the proxy art on, for recording with Godot's movie maker.
///   godot --path . --rendering-driver opengl3 --write-movie showcase_a.avi --fixed-fps 30 res://tests/screenshots.tscn -- --showcase
///   godot ... --write-movie showcase_b.avi ... -- --showcase-elements
/// Part A: Holm's yard, a Pyre fight with weave arts, Hoarfrost, a Keeper and Lucendra. Part B (the element sandbox): a
/// Flame arc sets the meadow alight and the fire spreads, then a Shatter slam freezes the pond. Each segment prints
/// "[showcase] segment name frame" so the clips can be cut and joined.</summary>
public partial class ScreenshotDirector
{
    Label _caption;
    Camera3D _sc;
    int _frame;

    void Caption(string text)
    {
        if (_caption == null)
        {
            var layer = new CanvasLayer { Layer = 50 };
            AddChild(layer);
            _caption = new Label { Position = new Vector2(48f, 610f), Size = new Vector2(1100f, 80f) };
            _caption.AddThemeFontSizeOverride("font_size", 34);
            _caption.AddThemeColorOverride("font_color", new Color("#f3e6c8"));
            _caption.AddThemeColorOverride("font_outline_color", new Color(0.08f, 0.06f, 0.05f));
            _caption.AddThemeConstantOverride("outline_size", 8);
            layer.AddChild(_caption);
        }
        _caption.Text = text;
        _caption.Modulate = Colors.White;
        var tw = CreateTween();
        tw.TweenInterval(3.2f);
        tw.TweenProperty(_caption, "modulate:a", 0f, 0.8f);
    }

    void Segment(string name, string caption)
    {
        GD.Print($"[showcase] segment {name} {Engine.GetFramesDrawn()}");
        Caption(caption);
    }

    /// <summary>Hold the camera on a path for <paramref name="seconds"/>, easing from (from0, at0) to (from1, at1); a
    /// <paramref name="tick"/> runs every frame (fights, casts).</summary>
    async Task Dolly(float seconds, System.Func<float, (Vector3 from, Vector3 at)> path, System.Action<float> tick = null)
    {
        float t = 0f;
        while (t < seconds)
        {
            float u = Mathf.SmoothStep(0f, 1f, t / seconds);
            var (from, at) = path(u);
            _sc.MakeCurrent();
            _sc.GlobalPosition = from;
            if (!from.IsEqualApprox(at)) _sc.LookAt(at, Vector3.Up);
            tick?.Invoke(t);
            await Frames(1);
            t += (float)GetProcessDeltaTime();
        }
    }

    static (Vector3, Vector3) Lerp((Vector3 f, Vector3 a) p, (Vector3 f, Vector3 a) q, float u) => (p.f.Lerp(q.f, u), p.a.Lerp(q.a, u));

    void FaceTo(Vector3 t)
    {
        var to = t - P.GlobalPosition; to.Y = 0f;
        if (to.LengthSquared() > 0.01f) P.Movement.Teleport(P.GlobalPosition, Mathf.Atan2(-to.X, -to.Z));
    }

    /// <summary>The player fights: faces the nearest living foe, closes in, swings strings, and weaves a power into every
    /// third swing (cycling <paramref name="weaves"/>).</summary>
    System.Action<float> Fighter(IList<EnemyAI> foes, Polarity[] weaves)
    {
        float next = 0f; int swings = 0, w = 0;
        return t =>
        {
            var foe = foes.Where(f => IsInstanceValid(f) && f.IsInsideTree() && f.State != AiState.Dead).OrderBy(f => f.GlobalPosition.DistanceTo(P.GlobalPosition)).FirstOrDefault();
            if (foe == null) return;
            FaceTo(foe.GlobalPosition);
            var to = foe.GlobalPosition - P.GlobalPosition; to.Y = 0f;
            if (to.Length() > 2.4f && P.Combat.Phase == CombatPhase.Idle)
                P.Movement.Teleport(P.GlobalPosition + to.Normalized() * Mathf.Min(to.Length() - 2.2f, 4.5f / 30f), Mathf.Atan2(-to.X, -to.Z));
            if (t < next) return;
            P.Stamina.Refill();
            if (swings % 3 == 2 && weaves.Length > 0 && P.Combat.InString && P.Combat.QueueWeave(weaves[w % weaves.Length])) { w++; swings++; next = t + 0.55f; return; }
            if (P.Combat.TryAttack()) { swings++; next = t + 0.38f; }
        };
    }

    async Task ShowcaseA()
    {
        var size = new Vector2I(1280, 720);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false;
        P.Health.GodMode = true;
        if (P.Hud != null) P.Hud.Visible = false;
        _sc = new Camera3D { Fov = 55f, Far = 3000f };
        _main.AddChild(_sc);
        await Frames(20);
        P.Cam?.SetProcess(false);
        P.CombatOverride = () => true;
        foreach (var id in CombatPrompts.Text.Keys) StoryFlags.Set("prompt." + id);   // no teaching cards over the footage

        // ---- 1. Holm's yard (10 s)
        var home = new Vector3(30f, 0.05f, -55f);
        P.Movement.Teleport(home + new Vector3(0f, 0f, 2.4f), 0f);
        StoryFlags.ClearPrefix("ob."); StoryFlags.ClearPrefix("prompt."); StoryFlags.ClearPrefix("scene.ob_");
        var c = Campaign.DebugIdle(_main, P);
        await Frames(3);
        c.DebugYardAt(home + new Vector3(3f, 0f, 1f));
        var knight = EnemyAI.Spawn(_main, "cultist", home + new Vector3(-1.6f, 0f, -0.6f), 0.4f, tag: "yard");
        knight.Freeze_(true);
        await Frames(5);
        Segment("yard", "Holm's yard");
        var yard = Fighter(new List<EnemyAI> { knight }, System.Array.Empty<Polarity>());
        await Dolly(10f, u => Lerp((home + new Vector3(6f, 2.6f, 6.5f), home + new Vector3(0f, 1.1f, 0.5f)), (home + new Vector3(-3.5f, 2.0f, 5.5f), home + new Vector3(0.5f, 1.2f, 0f)), u),
            t => { if (knight.GlobalPosition.DistanceTo(P.GlobalPosition) < 3f) yard(t); });
        c.QueueFree(); knight.QueueFree();
        await Frames(3);

        // ---- 2. Pyre: a fight with weave arts (20 s)
        var pyre = Blockout.Build(_main, "pyre", new Vector3(0f, 200f, 0f), P, false);
        // the widest room that is not the Keeper's
        var r0 = pyre.Data.Rooms.Where(r => r.Id != pyre.Data.Rooms[^1].Id).OrderByDescending(r => Mathf.Min(r.W, r.L) + r.Radius * 2f).First();
        var mid0 = pyre.World(r0, Vector3.Zero);
        var fwd = pyre.World(r0, new Vector3(0f, 0f, 6f)) - mid0; fwd.Y = 0f; fwd = fwd.Normalized();
        var right = fwd.Cross(Vector3.Up);
        var door = mid0 - fwd * 4f;
        P.Movement.Teleport(door + fwd * 2.5f, Mathf.Atan2(-fwd.X, -fwd.Z));
        float roomR = Mathf.Clamp((r0.Round ? r0.Radius : Mathf.Min(r0.W, r0.L) * 0.5f) - 1f, 3f, 6f);
        await Frames(10);
        var foes = new List<EnemyAI>
        {
            EnemyAI.Spawn(_main, "cultist", door + fwd * 5.5f + right * 1.2f, Mathf.Atan2(fwd.X, fwd.Z)),
            EnemyAI.Spawn(_main, "thrall", door + fwd * 6.5f - right * 1.5f, Mathf.Atan2(fwd.X, fwd.Z)),
            EnemyAI.Spawn(_main, "thrall", door + fwd * 8f + right * 0.5f, Mathf.Atan2(fwd.X, fwd.Z)),
        };
        foreach (var f in foes) f.Health.GodMode = true;   // they stay up for the whole clip
        Segment("pyre", "Pyre: weave arts");
        var fight = Fighter(foes, new[] { Polarity.Thermal, Polarity.Electrostatic, Polarity.Resonant, Polarity.Luminous });
        await Dolly(20f, u =>
        {
            var pfw = -P.GlobalBasis.Z; pfw.Y = 0f; pfw = pfw.Normalized();
            var side = pfw.Cross(Vector3.Up);
            float a = Mathf.Lerp(-0.6f, 0.9f, u);
            var off = (-pfw * Mathf.Cos(a) + side * Mathf.Sin(a)) * roomR + Vector3.Up * 3.2f;
            return (P.GlobalPosition + off, P.GlobalPosition + pfw * 2f + Vector3.Up * 1.1f);
        }, fight);
        foreach (var f in foes) if (IsInstanceValid(f)) f.QueueFree();

        // ---- 3. a Keeper: the Cinder Warden (15 s)
        var spot = pyre.KeeperSpot;
        var bd = BossData.Load("keeper_cinder_warden", new List<string>());
        var boss = EnemyAI.Spawn(_main, bd.Body, spot.pos, spot.yaw);
        await Frames(3);
        BossRunner.Attach(boss, bd, P, _ => true);
        await Frames(5);
        var bfw = boss.Forward; bfw.Y = 0f; bfw = bfw.Normalized();
        P.Movement.Teleport(boss.GlobalPosition + bfw * 4.5f + Vector3.Up * 0.1f, 0f);
        FaceTo(boss.GlobalPosition);
        Segment("keeper", "Keeper: the Cinder Warden");
        var duel = Fighter(new List<EnemyAI> { boss }, new[] { Polarity.Kinetic, Polarity.Resonant, Polarity.Electrostatic });
        await Dolly(15f, u =>
        {
            var mid = (P.GlobalPosition + boss.GlobalPosition) * 0.5f;
            var axis = (boss.GlobalPosition - P.GlobalPosition) with { Y = 0f };
            axis = axis.LengthSquared() > 0.01f ? axis.Normalized() : bfw;
            var side = axis.Cross(Vector3.Up);
            float a = Mathf.Lerp(0.2f, 1.4f, u);
            return (P.GlobalPosition - axis * 3.2f + side * Mathf.Lerp(2.2f, -2.2f, u) + Vector3.Up * Mathf.Lerp(3.4f, 2.6f, u), boss.GlobalPosition + Vector3.Up * 1.8f);
        }, duel);
        if (IsInstanceValid(boss)) boss.QueueFree();
        pyre.QueueFree();
        await Frames(5);

        // ---- 4. Hoarfrost: frost weaves on Cult foes in the ice halls (10 s)
        var hoar = Blockout.Build(_main, "hoarfrost", new Vector3(0f, 400f, 0f), P, false);
        var h0 = hoar.Data.Rooms[0];
        var hd = hoar.Entry(h0.Id);
        fwd = hoar.World(h0, new Vector3(0f, 0f, 6f)) - hoar.World(h0, Vector3.Zero); fwd.Y = 0f; fwd = fwd.Normalized();
        right = fwd.Cross(Vector3.Up);
        P.Movement.Teleport(hd + fwd * 2.5f, Mathf.Atan2(-fwd.X, -fwd.Z));
        await Frames(10);
        var hfoes = new List<EnemyAI>
        {
            EnemyAI.Spawn(_main, "cultist", hd + fwd * 6.5f + right * 1f, Mathf.Atan2(fwd.X, fwd.Z)),
            EnemyAI.Spawn(_main, "binder", hd + fwd * 9f - right * 1.2f, Mathf.Atan2(fwd.X, fwd.Z)),
        };
        foreach (var f in hfoes) f.Health.GodMode = true;
        ElementWorld.Paint(hd + fwd * 5f, new Vector2(6f, 6f), Surface.Water);
        Segment("hoarfrost", "Hoarfrost: Shatter slam");
        var frost = Fighter(hfoes, new[] { Polarity.Kinetic });
        await Dolly(10f, u => Lerp((hd - fwd * 1.5f + right * 3f + Vector3.Up * 3.2f, hd + fwd * 6f + Vector3.Up * 1f),
                                   (hd + fwd * 2f - right * 4f + Vector3.Up * 2.6f, hd + fwd * 6f + Vector3.Up * 1f), u), frost);
        foreach (var f in hfoes) if (IsInstanceValid(f)) f.QueueFree();
        hoar.QueueFree();
        await Frames(5);

        // ---- 5. Lucendra from the air (10 s)
        var world = Blockout.Build(_main, "world", new Vector3(0f, 0f, 3000f), P, false);
        await Frames(10);
        var k = (RegionKit)world.Kit;
        var cc = k.CityCentre;
        P.Movement.Teleport(cc + new Vector3(0f, 2f, 40f), 0f);
        foreach (var l in world.FindChildren("*", "Label3D", true, false).OfType<Label3D>()) l.Visible = false;   // no district signs over the flyover
        Segment("lucendra", "Lucendra");
        await Dolly(10f, u =>
        {
            // low over the timber districts towards the Lumen pillar
            float a = Mathf.Lerp(2.2f, 1.1f, u);
            var from = cc + new Vector3(Mathf.Sin(a) * Mathf.Lerp(260f, 150f, u), Mathf.Lerp(70f, 45f, u), Mathf.Cos(a) * Mathf.Lerp(260f, 150f, u));
            return (from, cc + Vector3.Up * 20f);
        });
        GD.Print($"[showcase] end {Engine.GetFramesDrawn()}");
    }

    /// <summary>Part B in the element sandbox: the meadow catches from a Flame arc and burns, then the pond freezes.</summary>
    async Task ShowcaseB()
    {
        var size = new Vector2I(1280, 720);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        var box = GD.Load<PackedScene>(Remiris.Debugging.ElementsSandbox.ScenePath).Instantiate<Remiris.Debugging.ElementsSandbox>();
        AddChild(box);
        await Frames(20);
        P = box.Player;
        P.HelpVisible = false;
        P.Health.GodMode = true;
        if (P.Hud != null) P.Hud.Visible = false;
        foreach (var l in box.FindChildren("*", "Label", true, false).OfType<Label>()) l.Visible = false;
        foreach (var l in box.FindChildren("*", "Label3D", true, false).OfType<Label3D>()) l.Visible = false;
        _sc = new Camera3D { Fov = 55f, Far = 500f };
        box.AddChild(_sc);
        P.Cam?.SetProcess(false);
        P.CombatOverride = () => true;
        foreach (var id in CombatPrompts.Text.Keys) StoryFlags.Set("prompt." + id);
        {
            var inv = P.Inventory;
            string id = Remiris.Items.ItemDatabase.StreetCleaver;
            var w = inv.Items.FirstOrDefault(i => i.Item.Def.Id == id)?.Item;
            if (w == null) { inv.TryAdd(Remiris.Items.ItemDatabase.Create(id)); w = inv.Items.FirstOrDefault(i => i.Item.Def.Id == id)?.Item; }
            inv.Unequip(Remiris.Inventory.EquipSlot.RightHand);
            if (w != null) inv.EquipTo(w, Remiris.Inventory.EquipSlot.LeftHand);
            P.Combat.ApplyWeapon(w?.Def);
        }
        await Frames(5);

        // ---- grass fire: a Flame arc at the meadow's east edge, then the fire walks west (14 s)
        var stand = new Vector3(0.5f, 0.1f, -3f);
        P.Movement.Teleport(stand, Mathf.Atan2(1f, 0f));   // facing west (-X)
        await Frames(5);
        Segment("grass_fire", "A Flame arc in dry grass");
        int step = 0;
        await Dolly(14f, u => Lerp((new Vector3(-1f, 4.2f, 6.5f), new Vector3(-5f, 0.4f, -3f)), (new Vector3(-6f, 10f, 12f), new Vector3(-10f, 0f, -4f)), u), t =>
        {
            P.Stamina.Refill();
            if (step == 0 && t > 0.6f && P.Combat.TryAttack()) step = 1;
            else if (step == 1 && t > 0.75f && P.Combat.QueueWeave(Polarity.Thermal)) step = 2;
        });

        // ---- the pond freezes: a Shatter slam at its edge (10 s)
        var edge = new Vector3(5.2f, 0.1f, -6f);
        P.Movement.Teleport(edge, Mathf.Atan2(-1f, 0f));   // facing east, over the water
        await Frames(5);
        Segment("freeze", "Hoarfrost: the pond freezes");
        step = 0;
        int slams = 0;
        await Dolly(7f, u => Lerp((new Vector3(8f, 4.5f, 1.5f), new Vector3(9.5f, -0.5f, -6f)), (new Vector3(15f, 5f, 1.5f), new Vector3(10f, -0.5f, -6f)), u), t =>
        {
            P.Stamina.Refill();
            foreach (var l in box.FindChildren("*", "Label3D", true, false).OfType<Label3D>()) l.Visible = false;
            if (slams >= 2) return;
            if (step == 0 && P.Combat.Phase == CombatPhase.Idle && P.Combat.TryAttack()) step = 1;
            else if (step == 1 && P.Combat.QueueWeave(Polarity.Kinetic)) { step = 0; slams++; P.Movement.Teleport(P.GlobalPosition + new Vector3(2.5f, -0.9f, 0f), Mathf.Atan2(-1f, 0f)); }
        });
        GD.Print($"[showcase] end {Engine.GetFramesDrawn()}");
    }

    /// <summary>One fight beat: spawn foes (def, tag) ahead of the player, keep them up, fight with weaves, and orbit the
    /// camera around the player for <paramref name="seconds"/>.</summary>
    async Task Beat(Node3D level, string name, string caption, Vector3 at, Vector3 fwd, (string def, string tag, float d, float side)[] spawn,
                    Polarity[] weaves, float seconds, float radius = 5f, float height = 3f)
    {
        var right = fwd.Cross(Vector3.Up);
        P.Movement.Teleport(at, Mathf.Atan2(-fwd.X, -fwd.Z));
        await Frames(5);
        var foes = spawn.Select(x => EnemyAI.Spawn(level, x.def, at + fwd * x.d + right * x.side, Mathf.Atan2(fwd.X, fwd.Z), tag: x.tag)).ToList();
        foreach (var f in foes) f.Health.GodMode = true;
        await Frames(10);
        Segment(name, caption);
        var fight = Fighter(foes, weaves);
        await Dolly(seconds, u =>
        {
            var pfw = -P.GlobalBasis.Z; pfw.Y = 0f; pfw = pfw.LengthSquared() > 0.01f ? pfw.Normalized() : fwd;
            var side = pfw.Cross(Vector3.Up);
            float a = Mathf.Lerp(-0.7f, 0.7f, u);
            var off = (-pfw * Mathf.Cos(a) + side * Mathf.Sin(a)) * radius + Vector3.Up * height;
            return (P.GlobalPosition + off, P.GlobalPosition + pfw * 2.5f + Vector3.Up * 1.3f);
        }, fight);
        foreach (var f in foes) if (IsInstanceValid(f)) f.QueueFree();
        await Frames(3);
    }

    /// <summary>Part C, the foe roster in fights (Oriid's notes 12/03-04): a Warden and its thralls, the three Hulks, the
    /// wasp Binder, then the Rimeback on the snow. Staged on the open south yard of the element sandbox (the Pyre rooms were
    /// too tight for an orbiting camera). godot ... --write-movie showcase_c.avi ... -- --showcase-foes</summary>
    async Task ShowcaseC()
    {
        var box = await SandboxStage();
        var at = new Vector3(2f, 0.1f, 25f);
        var fwd = new Vector3(0f, 0f, -1f);
        var fire = new[] { Polarity.Thermal, Polarity.Kinetic, Polarity.Electrostatic };
        await Beat(box, "warden", "A Warden and its thralls", at, fwd, new[] { ("thrall_warden", "", 4.5f, 0f), ("thrall", "", 6f, 1.8f), ("thrall", "", 6.5f, -1.8f) }, fire, 9f, 5.5f, 3.2f);
        await Beat(box, "hulk", "Hulk: bare-handed", at, fwd, new[] { ("thrall_hulk", "", 4.5f, 0f) }, fire, 6f, 6f, 3.6f);
        await Beat(box, "hulk_claw", "Hulk: the claw", at, fwd, new[] { ("thrall_hulk", "claw", 4.5f, 0f) }, fire, 6f, 6f, 3.6f);
        await Beat(box, "hulk_shield", "Hulk: the shield", at, fwd, new[] { ("thrall_hulk", "shield", 4.5f, 0f) }, fire, 6f, 6f, 3.6f);
        await Beat(box, "binder", "The Binder", at, fwd, new[] { ("binder", "", 4.5f, 0f), ("thrall_pack", "", 6f, 1.6f) }, fire, 8f, 5.5f, 3f);
        await Beat(box, "rimeback", "Rimeback", new Vector3(-22f, 0.1f, 17f), fwd, new[] { ("beast", "eco:beast_rimeback", 4.5f, 0f) }, new[] { Polarity.Thermal, Polarity.Kinetic }, 7f, 5.5f, 3.2f);
        GD.Print($"[showcase] end {Engine.GetFramesDrawn()}");
    }

    /// <summary>Loads the element sandbox at 1280x720 with the HUD, help and labels hidden and the showcase camera in place.</summary>
    async Task<Node3D> SandboxStage()
    {
        var size = new Vector2I(1280, 720);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        var box = GD.Load<PackedScene>(Remiris.Debugging.ElementsSandbox.ScenePath).Instantiate<Remiris.Debugging.ElementsSandbox>();
        AddChild(box);
        await Frames(20);
        P = box.Player;
        P.HelpVisible = false; P.Health.GodMode = true;
        if (P.Hud != null) P.Hud.Visible = false;
        foreach (var l in box.FindChildren("*", "Label", true, false).OfType<Label>()) l.Visible = false;
        foreach (var l in box.FindChildren("*", "Label3D", true, false).OfType<Label3D>()) l.Visible = false;
        _sc = new Camera3D { Fov = 55f, Far = 500f };
        box.AddChild(_sc);
        P.Cam?.SetProcess(false);
        P.CombatOverride = () => true;
        foreach (var id in CombatPrompts.Text.Keys) StoryFlags.Set("prompt." + id);
        await Frames(5);
        return box;
    }

    /// <summary>Part D, Beast tribes in the meadow and at the pond of the element sandbox.
    /// godot ... --write-movie showcase_d.avi ... -- --showcase-beasts</summary>
    async Task ShowcaseD()
    {
        var box = await SandboxStage();
        var west = new Vector3(-1f, 0f, 0f);
        await Beat(box, "hollowhorn", "Hollowhorn", new Vector3(-2f, 0.1f, -3f), west, new[] { ("beast", "eco:beast_hollowhorn", 5f, 0f) }, new[] { Polarity.Thermal }, 7f, 5f, 3f);
        await Beat(box, "stiltwing", "Stiltwing and Brinejaw at the water", new Vector3(3f, 0.1f, -2f), new Vector3(1f, 0f, -0.3f).Normalized(),
            new[] { ("beast", "eco:beast_stiltwing", 4.5f, -1.2f), ("beast", "eco:beast_brinejaw", 3.5f, 1.8f) }, new[] { Polarity.Electrostatic, Polarity.Kinetic }, 8f, 5f, 3f);
        GD.Print($"[showcase] end {Engine.GetFramesDrawn()}");
    }
}
