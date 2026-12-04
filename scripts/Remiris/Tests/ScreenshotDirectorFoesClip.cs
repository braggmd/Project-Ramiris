using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>v9 foe rework (Oriid 12/03-04 art notes): a short clip of the wasp Binder, the three Hulk hands and a Warden
/// with its pack, from the player's own camera, locked on. Run:
/// godot --path . --rendering-driver opengl3 res://tests/screenshots.tscn -- --foes-clip
/// Frames go to user://clip_foes/ (every second frame).</summary>
public partial class ScreenshotDirector
{
    async Task FoesClip()
    {
        var size = new Vector2I(960, 540);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false;
        P.Health.GodMode = true;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://clip_foes");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        foreach (var f in DirAccess.GetFilesAt(dir)) DirAccess.RemoveAbsolute($"{dir}/{f}");
        var home = new Vector3(-40f, 0.05f, 60f);
        P.Movement.Teleport(home, 0f);
        P.Cam?.SetPitch(-0.3f);
        await Frames(30);
        var layer = new CanvasLayer { Layer = 50 };
        Label MakeLabel(Vector2 at, int sz, Color c)
        {
            var l = new Label { Position = at, Size = new Vector2(912, 40) };
            l.AddThemeFontSizeOverride("font_size", sz); l.AddThemeColorOverride("font_color", c);
            l.AddThemeColorOverride("font_outline_color", Colors.Black); l.AddThemeConstantOverride("outline_size", 8);
            layer.AddChild(l); return l;
        }
        var title = MakeLabel(new Vector2(24, 20), 24, new Color(0.75f, 0.9f, 1f));
        var caption = MakeLabel(new Vector2(24, 480), 22, Colors.White);
        var bark = MakeLabel(new Vector2(24, 60), 22, new Color(1f, 0.86f, 0.6f));
        AddChild(layer);
        layer.Visible = !NoCaptions;

        int frame = 0, saved = 0;
        string lastLine = "";
        float barkT = 0f;
        System.Func<string> live = null;
        async Task Run(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                P.Health.SetCurrent(P.Health.MaxHealth);
                if (live != null) caption.Text = live();
                if (CombatBarks.LastLine != lastLine && CombatBarks.LastLine != "") { lastLine = CombatBarks.LastLine; bark.Text = $"\"{lastLine}\""; barkT = 2.5f; }
                barkT -= 1f / 60f; if (barkT <= 0f) bark.Text = "";
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (frame++ % 2 == 0) GetViewport().GetTexture().GetImage().SavePng($"{dir}/f{saved++:00000}.png");
            }
        }
        async Task Guard(int frames) { Input.ActionPress(InputActions.Stealth); await Run(frames); Input.ActionRelease(InputActions.Stealth); }
        void Lock(EnemyAI e) { P.Lock.Targets.Clear(); P.Lock.Targets.Add(e); }
        async Task Clear(params EnemyAI[] es)
        {
            P.Lock.Release("clip");
            foreach (var e in es) if (IsInstanceValid(e)) e.QueueFree();
            P.Afflictions?.Clear();
            await Frames(3);
            P.Movement.Teleport(home, 0f);
            P.Cam?.SetPitch(-0.3f);
            CombatBarks.ResetTimers();
            live = null;
            await Frames(10);
        }
        EnemyAI Foe(string id, Vector3 off)
        {
            var e = EnemyAI.Spawn(_main, id, home + off, Mathf.Pi);
            e.Target = P;
            return e;
        }

        // ---- the Binder: a wasp
        title.Text = "THE BINDER (a wasp, an early-game nightmare)";
        var b = Foe("binder", new Vector3(0f, 0f, -7f));
        await Frames(3);
        b.Enter(AiState.Chase); Lock(b);
        live = () => b.State == AiState.Windup ? (b.CurMove?.Id switch { "dive" => "It whines, then dives: a perilous grab (dodge it)", "sting" => "The sting: it binds and builds venom", _ => "Wing buffet: an ordinary hit (parry it)" })
            : P.Afflictions.Bound ? "Bound by the sting" : "It darts side to side so it is hard to pin";
        await Run(360);
        await Clear(b);

        // ---- the Hulk: three left hands
        (string id, string name, string how)[] hulks =
        {
            ("thrall_hulk", "OPEN HAND", "Grabs and throws. Step to its left to slip it"),
            ("thrall_hulk_claw", "CLAW", "Clack, clack, snap: the snap breaks a guard. A miss jams the claw"),
            ("thrall_hulk_shield", "SHIELD", "Turns blows from the front. Fire makes it drop the shield"),
        };
        foreach (var hk in hulks)
        {
            title.Text = $"THE HULK - {hk.name} (spiked ball glove on the right)";
            var h = Foe(hk.id, new Vector3(0f, 0f, -6f));
            await Frames(3);
            h.Enter(AiState.Chase); Lock(h);
            live = () => h.Brute switch
            {
                EnemyAI.BrutePhase.ChargeWind => "Scrape and snort: a perilous charge is coming",
                EnemyAI.BrutePhase.Charge => "The charge (dodge off the line)",
                EnemyAI.BrutePhase.Winded => "Winded after the charge: hit it now",
                EnemyAI.BrutePhase.SmashWind or EnemyAI.BrutePhase.Smash => "Glove swing: two blocked in a row break the guard",
                EnemyAI.BrutePhase.StampWind => "It missed: a stamp follows",
                EnemyAI.BrutePhase.HandWind => hk.how,
                EnemyAI.BrutePhase.Jammed => "The claw is jammed: its side is open",
                _ => "Slow to turn. Its back and glove side take more",
            };
            h.DebugHandCooldown(1.5f);
            await Run(90);
            await Guard(120);
            await Run(150);
            await Clear(h);
        }

        // ---- a Warden and its pack
        title.Text = "THE WARDEN (keeps a mind; leads, has honour, scorns humans)";
        var w = Foe("thrall_warden", new Vector3(0f, 0f, -5f));
        var p1 = Foe("thrall_pack", new Vector3(-3f, 0f, -7f));
        var p2 = Foe("thrall_pack", new Vector3(3f, 0f, -7f));
        await Frames(3);
        Morale.Link(p1, w); Morale.Link(p2, w);
        w.WardenId = "clip";
        Lock(w);
        w.BeginTalk(2.5f);
        live = () => w.Talking ? "It speaks first. The pack stands off" : w.Dueling ? "An answered challenge: an honour duel, the pack only watches" : "The Warden fights";
        await Run(150);
        live = () => w.Dueling ? "An honour duel: the pack only watches" : "The Warden fights";
        await Run(180);
        await Guard(60);
        await Run(120);
        caption.Text = "";
        await Clear(w, p1, p2);
        StoryFlags.ClearPrefix("warden.clip");
        GD.Print($"[foes-clip] {saved} frames in {dir}");
    }
}
