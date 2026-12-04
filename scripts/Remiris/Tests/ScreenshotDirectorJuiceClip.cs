using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Feedback;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>Combat feel polish clip (12/04): contact stops per weapon, fire and Volt weaves in their heat and level
/// colours, and the finisher punch-in. Run: godot --path . --rendering-driver opengl3 res://tests/screenshots.tscn -- --juice-clip
/// Every frame goes to user://clip_juice/ so the stops show at 60 fps.</summary>
public partial class ScreenshotDirector
{
    async Task JuiceClip()
    {
        var size = new Vector2I(960, 540);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false;
        P.Health.GodMode = true;
        if (P.Hud != null) P.Hud.Visible = false;
        bool unlimited = DebugSettings.UnlimitedPowers;
        DebugSettings.UnlimitedPowers = true;
        var dir = ProjectSettings.GlobalizePath("user://clip_juice");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        foreach (var f in DirAccess.GetFilesAt(dir)) DirAccess.RemoveAbsolute($"{dir}/{f}");
        var home = new Vector3(30f, 0.05f, -55f);
        P.Movement.Teleport(home, 0f);
        P.Cam?.SetPitch(-0.18f);
        await Frames(30);
        var layer = new CanvasLayer { Layer = 50 };
        Label MakeLabel(Vector2 pos, int fs, Color c)
        {
            var l = new Label { Position = pos, Size = new Vector2(912, 40) };
            l.AddThemeFontSizeOverride("font_size", fs); l.AddThemeColorOverride("font_color", c);
            l.AddThemeColorOverride("font_outline_color", Colors.Black); l.AddThemeConstantOverride("outline_size", 8);
            layer.AddChild(l); return l;
        }
        var caption = MakeLabel(new Vector2(24, 480), 24, Colors.White);
        var info = MakeLabel(new Vector2(24, 20), 20, new Color(0.75f, 0.9f, 1f));
        AddChild(layer);
        layer.Visible = !NoCaptions;

        int saved = 0;
        async Task Run(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                info.Text = $"contact stop {CombatJuice.LastStop * 1000f:0} ms   ·   rumble: {CombatJuice.LastRumble ?? "-"}";
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                GetViewport().GetTexture().GetImage().SavePng($"{dir}/f{saved++:00000}.png");
            }
        }
        async Task UntilIdle(int max) { for (int i = 0; i < max && P.Combat.Phase != CombatPhase.Idle; i++) await Run(1); }

        EnemyAI foe = null;
        async Task NewFoe()
        {
            if (foe != null && IsInstanceValid(foe)) foe.QueueFree();
            P.Movement.Teleport(home, 0f);
            await Run(2);
            foe = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + (-P.GlobalBasis.Z with { Y = 0f }).Normalized() * 1.5f, Mathf.Pi);
            await Run(3);
            foe.Health.MaxHealth = 9000f; foe.Health.Heal(9000f); foe.Freeze_(true);
        }
        void Equip(string id)
        {
            var inv = P.Inventory;
            if (inv.TwoHandedEquipped) inv.TwoHand(inv.TwoHandFrom.Value);
            var w = inv.Items.FirstOrDefault(i => i.Item.Def.Id == id)?.Item;
            if (w == null) { inv.TryAdd(ItemDatabase.Create(id)); w = inv.Items.FirstOrDefault(i => i.Item.Def.Id == id)?.Item; }
            inv.Unequip(Remiris.Inventory.EquipSlot.RightHand);
            if (w != null) inv.EquipTo(w, Remiris.Inventory.EquipSlot.LeftHand);
            P.Combat.ApplyWeapon(w?.Def);
        }

        // 1. a plain string with the Street Cleaver: each blow holds for a beat on contact
        Equip(ItemDatabase.StreetCleaver);
        await NewFoe();
        caption.Text = "Street Cleaver: each blow holds for a beat on contact";
        await Run(20);
        for (int i = 0; i < 3; i++) { P.Combat.TryAttack(); await Run(4); for (int k = 0; k < 40 && P.Combat.Phase != CombatPhase.Recover; k++) await Run(1); await Run(6); }
        await UntilIdle(60); await Run(20);

        // 2. Pyre woven into the string: the fire runs hotter the deeper into the string
        caption.Text = "Pyre woven in: the flame runs red, then orange, then white-hot";
        await NewFoe();
        for (int i = 0; i < 4; i++)
        {
            P.Combat.TryAttack(); await Run(3);
            P.Combat.QueueWeave(Polarity.Thermal);
            for (int k = 0; k < 50 && P.Combat.Phase != CombatPhase.Recover; k++) await Run(1);
            await Run(8);
        }
        await UntilIdle(80); await Run(25);

        // 3. Volt woven in: arcs and a stutter on contact
        caption.Text = "Volt woven in: the arc jumps and the hit stutters";
        await NewFoe();
        for (int i = 0; i < 4; i++)
        {
            P.Combat.TryAttack(); await Run(3);
            P.Combat.QueueWeave(Polarity.Electrostatic);
            for (int k = 0; k < 50 && P.Combat.Phase != CombatPhase.Recover; k++) await Run(1);
            await Run(8);
        }
        await UntilIdle(80); await Run(25);

        // 4. the finisher: the longest stop and a punch-in; the camera keeps its follow look
        caption.Text = "The finisher: the longest stop, and the view punches in";
        await NewFoe();
        int f0 = P.Cam.FinisherPunches;
        for (int i = 0; i < 8 && P.Cam.FinisherPunches == f0; i++)
        {
            P.Combat.TryAttack();
            for (int k = 0; k < 40 && P.Cam.FinisherPunches == f0 && P.Combat.Phase != CombatPhase.Recover; k++) await Run(1);
            await Run(4);
        }
        await Run(50);
        await UntilIdle(80);
        caption.Text = "Rumble follows each one on a pad (it can be turned off in Settings)";
        await Run(60);
        if (foe != null && IsInstanceValid(foe)) foe.QueueFree();
        DebugSettings.UnlimitedPowers = unlimited;
        GD.Print($"[juice-clip] {saved} frames in {dir}  punches={P.Cam.FinisherPunches - f0} arcs={CombatJuice.Arcs} stutters={CombatJuice.Stutters}");
    }
}
