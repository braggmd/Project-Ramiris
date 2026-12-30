using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>--own-casts (12/29): built casts thrown at a small crowd, three frames each (just out, landing, after). Run it
/// under Vulkan (lavapipe on a server), as with --powers. Saves to user://shots_own_casts/&lt;power&gt;_&lt;shape&gt;_&lt;twist&gt;_1..3.png.</summary>
public partial class ScreenshotDirector
{
    async Task OwnCastShots()
    {
        DisplayServer.WindowSetSize(new Vector2I(800, 520));
        GetWindow().Size = new Vector2I(800, 520);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_own_casts");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        Labyrinths.Gating = false; Casts.AllKnown = true; EnemyAI.GlintsOff = true;
        P.Movement.Teleport(Remiris.Debugging.TestRoom.SetupPad, 0f);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand); P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand); P.Combat.ApplyWeapon(null);
        P.DebugIFrames(600f);
        await Frames(30);
        var cam = new Camera3D { Fov = 55f };
        _main.AddChild(cam); cam.MakeCurrent();
        async Task Snap(string file)
        {
            var at = P.GlobalPosition;
            cam.GlobalPosition = at + new Vector3(4.6f, 3.4f, 3.2f);
            cam.LookAt(at + new Vector3(0f, 0.8f, -4.6f), Vector3.Up);
            (await View()).SavePng($"{dir}/{file}");
        }
        string only = System.Array.Find(OS.GetCmdlineUserArgs(), a => a.StartsWith("--own-only="))?["--own-only=".Length..] ?? "";   // e.g. lob, or pyre_lob_echo
        foreach (var (pw, sh, tw) in new[] { ("pyre", "scatter", "leap"), ("pyre", "lob", "echo"), ("pyre", "lance", "drink"), ("hoarfrost", "scatter", "echo"), ("hoarfrost", "lob", "drink"), ("hoarfrost", "lance", "leap"),
            ("volt", "scatter", "leap"), ("aqua", "lob", "drink"), ("thrum", "mine", "echo"), ("draw", "lance", "leap"), ("dawnlight", "scatter", "echo"), ("pyre", "mine", "leap") })
        {
            if (!$"{pw}_{sh}_{tw}".Contains(only)) continue;
            var foes = new List<EnemyAI>();
            foreach (var off in new[] { new Vector3(0f, 0f, -6f), new Vector3(-1.6f, 0f, -7f), new Vector3(1.6f, 0f, -7.2f), new Vector3(-3.6f, 0f, -8.6f), new Vector3(3.8f, 0f, -8.4f), new Vector3(0.4f, 0f, -9.6f) })
            {
                var e = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + off, Mathf.Pi);
                e.Health.MaxHealth = 5000f; e.Health.Heal(5000f); e.Target = P; e.Freeze_(true);
                foes.Add(e);
            }
            Casts.Build(pw, sh, tw);
            var pol = Foci.PolarityOf(pw);
            P.Caster.Assign(pol, Remiris.Field.Hand.Right, true); P.Energy.DebugRefill(); P.Caster.CancelCharge();
            await Frames(10);
            var aim = foes[0].GlobalPosition + Vector3.Up * (sh is "lob" or "mine" ? 0.2f : 1f);
            int f0 = P.Caster.CastsFired;
            Input.ActionPress(InputActions.HandRight);
            for (int n = 0; n < 240 && P.Caster.ChargeFor(Remiris.Field.Hand.Right) < 0.6f; n++) { P.AimAt(aim); await Frames(1); }
            Input.ActionRelease(InputActions.HandRight);
            for (int n = 0; n < 60 && P.Caster.CastsFired == f0; n++) { P.AimAt(aim); await Frames(1); }
            string id = $"{pw}_{sh}_{tw}";
            await Frames(1); await Snap($"{id}_1.png");
            if (sh is "lob" or "mine") for (int n = 0; n < 120 && P.Caster.LastFocusHits == 0; n++) await Frames(1); else await Frames(5);
            await Frames(1); await Snap($"{id}_2.png");
            int e0 = P.Caster.EchoesFired;
            if (tw == "echo") for (int n = 0; n < 120 && P.Caster.EchoesFired == e0; n++) await Frames(1); else await Frames(6);
            await Frames(1); await Snap($"{id}_3.png");
            GD.Print($"[own-cast] {id} '{Foci.Equipped(pw)?.Name}' hits={P.Caster.LastFocusHits} twist={P.Caster.LastTwistHits} drink={P.Caster.LastDrink:0}");
            foreach (var e in foes) if (IsInstanceValid(e)) e.QueueFree();
            await Frames(90);
        }
    }
}
