using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Combat;
using Remiris.Field;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>v9 combat pass: a scripted clip of weapon strings, a posture break, a crushing blow and weave arts.
/// Run: godot --path . --rendering-driver opengl3 res://tests/screenshots.tscn -- --combat-clip
/// Frames go to user://clip_combat/ (every second frame); stitch them with ffmpeg.</summary>
public partial class ScreenshotDirector
{
    async Task CombatClip()
    {
        var size = new Vector2I(960, 540);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        DebugSettings.UnlimitedPowers = true;
        var dir = ProjectSettings.GlobalizePath("user://clip_combat");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        foreach (var f in DirAccess.GetFilesAt(dir)) DirAccess.RemoveAbsolute($"{dir}/{f}");
        var pad = Remiris.Debugging.TestRoom.SetupPad;
        P.Movement.Teleport(pad, 0f);
        await Frames(30);
        var cam = new Camera3D { Fov = 50f };
        _main.AddChild(cam); cam.MakeCurrent();
        P.Cam?.SetProcess(false);
        var layer = new CanvasLayer { Layer = 50 };
        var caption = new Label { Position = new Vector2(24, 470), Size = new Vector2(912, 50) };
        caption.AddThemeFontSizeOverride("font_size", 26);
        caption.AddThemeColorOverride("font_outline_color", Colors.Black);
        caption.AddThemeConstantOverride("outline_size", 8);
        var step = new Label { Position = new Vector2(24, 20), Size = new Vector2(912, 40) };
        step.AddThemeFontSizeOverride("font_size", 22);
        step.AddThemeColorOverride("font_color", new Color(1f, 0.85f, 0.4f));
        step.AddThemeColorOverride("font_outline_color", Colors.Black);
        step.AddThemeConstantOverride("outline_size", 6);
        layer.AddChild(caption); layer.AddChild(step); AddChild(layer);
        layer.Visible = !NoCaptions;   // trailer capture: -- --no-captions

        int frame = 0, saved = 0;
        async Task Run(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                var at = P.GlobalPosition + Vector3.Up * 1.0f + P.GlobalBasis * new Vector3(0f, 0f, -1.2f);
                cam.GlobalPosition = at + P.GlobalBasis * new Vector3(3.6f, 1.5f, 1.4f);
                cam.LookAt(at, Vector3.Up);
                string weave = P.Combat.CurrentWeave is Polarity w ? $"  [{Elements.Name(w)} weave]" : "";
                step.Text = P.Combat.Phase == CombatPhase.Idle ? "" : $"{P.Combat.LastStepName}{weave}";
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (frame++ % 2 == 0) { GetViewport().GetTexture().GetImage().SavePng($"{dir}/f{saved++:00000}.png"); }
            }
        }
        async Task Str(int swings)
        {
            for (int i = 0; i < swings; i++)
            {
                P.Stamina.Refill();
                int n = 0;
                while (!P.Combat.TryAttack() && n++ < 90) await Run(1);
                await Run(1);
            }
        }
        async Task Idle(int max = 120) { int n = 0; while (P.Combat.Phase != CombatPhase.Idle && n++ < max) await Run(1); }
        void Equip(string id)
        {
            var inv = P.Inventory;
            if (inv.TwoHandedEquipped) inv.TwoHand(inv.TwoHandFrom.Value);
            var it = ItemDatabase.Create(id); inv.TryAdd(it);
            inv.Unequip(Remiris.Inventory.EquipSlot.RightHand);
            foreach (var e in inv.Items) if (e.Item.Def.Id == id) { inv.EquipTo(e.Item, Remiris.Inventory.EquipSlot.LeftHand); break; }
            P.Combat.ApplyWeapon(ItemDatabase.All[id]);
        }
        EnemyAI Foe(Vector3 offset, float hp)
        {
            var e = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + P.GlobalBasis * offset + Vector3.Up * 0.05f, P.Rotation.Y + Mathf.Pi);
            e.Health.MaxHealth = hp; e.Health.Heal(hp);
            return e;
        }

        // 1. cleaver string
        Equip(ItemDatabase.StreetCleaver);
        var a = Foe(new Vector3(0f, 0f, -1.4f), 3000f);
        await Frames(4); a.Freeze_(true);
        caption.Text = "Street Cleaver (Slash): Rising cut > Return cut > Cleave";
        await Run(20); await Str(3); await Idle(); await Run(25);

        // 2. posture fills, breaks, crushing blow
        caption.Text = "Every hit fills the foe's break bar. Full = BROKEN, open to a crushing blow";
        await Run(70);   // let the first string's posture drain a little, then top it up near full
        a.AddPosture(a.PostureMax - 3f - a.Posture, P);
        await Str(1); await Run(12);
        GD.Print($"[combat-clip] posture {a.Posture:0}/{a.PostureMax:0} broken={a.PostureBroken}");
        caption.Text = a.PostureBroken ? "BROKEN! The finisher crushes for x2.5" : "Finisher";
        await Run(10); await Str(2); await Idle(); await Run(30);

        // 3. weave: Pyre in the other hand turns the next swing into Flame arc
        P.Caster.Assign(Polarity.Thermal, Hand.Right, true);
        var b = Foe(new Vector3(1.0f, 0f, -1.2f), 3000f);
        await Frames(4); b.Freeze_(true);
        caption.Text = "Weave: Pyre in the off hand. Cast it during a string: Flame arc";
        await Str(1); await Run(4); P.Combat.QueueWeave(Polarity.Thermal); await Idle(); await Run(50);

        // 4. Thrum: Ringing blow cracks posture
        a.Host.ClearAll(); b.Host.ClearAll(); a.QueueFree(); b.QueueFree();
        var c = Foe(new Vector3(0f, 0f, -1.4f), 3000f);
        await Frames(4); c.Freeze_(true);
        P.Caster.Assign(Polarity.Resonant, Hand.Right, true);
        caption.Text = "Weave: Thrum - Ringing blow, a huge blow to the break bar";
        await Str(1); await Run(4); P.Combat.QueueWeave(Polarity.Resonant); await Idle(); await Run(20);
        await Str(1); await Run(4); P.Combat.QueueWeave(Polarity.Resonant); await Idle(); await Run(40);
        c.QueueFree();

        // 5. Volt: Lightning lunge closes the gap
        var d = Foe(new Vector3(0f, 0f, -4.2f), 3000f);
        await Frames(4); d.Freeze_(true);
        P.Caster.Assign(Polarity.Electrostatic, Hand.Right, true);
        caption.Text = "Weave: Volt - Lightning lunge crosses the gap and leaves the foe charged";
        await Run(15); await Str(1); await Run(4); P.Combat.QueueWeave(Polarity.Electrostatic); await Idle(); await Run(45);
        d.QueueFree();

        // 6. flechette string with its driving lunge
        Equip(ItemDatabase.GuardFlechette);
        var e2 = Foe(new Vector3(0f, 0f, -3.0f), 3000f);
        await Frames(4); e2.Freeze_(true);
        caption.Text = "Guard Flechette (Pierce): Thrust > Twin thrust > Driving lunge";
        await Run(15); await Str(3); await Idle(); await Run(40);
        e2.QueueFree();

        // 7. jab string (trailer v2: all four families)
        Equip(ItemDatabase.ShadowNeedle);
        var e3 = Foe(new Vector3(0f, 0f, -1.3f), 3000f);
        await Frames(4); e3.Freeze_(true);
        caption.Text = "Dusk Needle (Jab): Jab > Jab > Jab > Gut stab";
        await Run(15); await Str(4); await Idle(); await Run(40);
        e3.QueueFree();

        // 8. blunt string
        Equip(ItemDatabase.IronMaul);
        var e4 = Foe(new Vector3(0f, 0f, -1.6f), 3000f);
        await Frames(4); e4.Freeze_(true);
        caption.Text = "Iron Maul (Blunt): Bash > Backhand > Overhead, heavy on the break bar";
        await Run(15); await Str(3); await Idle(); await Run(50);
        GD.Print($"[combat-clip] frames={saved} dir={dir}");
    }
}
