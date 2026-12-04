using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>[DRAFT - Claude, story thread 12/04] A scripted clip of the five priests, Cassius and the Celestial, to check
/// the boss fight lines v2 and the fights on screen against the story scripts (playtest round 5; the moves themselves are in --boss-clip).
/// Run: godot --path . --rendering-driver opengl3 res://tests/screenshots.tscn -- --boss-lines-clip
///      (--boss-lines-clip=almoner | shepherd | mender | reader | chandler | cassius | celestial for one part).
/// Frames go to user://clip_bosslines/ (every second frame). The top line shows the last boss line and its event.
/// Each priest gets a few choice flags set first, so a choice line plays at the start and in the taunt slot.</summary>
public partial class ScreenshotDirector
{
    async Task BossLinesClip()
    {
        var size = new Vector2I(960, 540);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false;
        P.Health.GodMode = true;
        if (P.Hud != null) P.Hud.Visible = false;
        string only = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--boss-lines-clip="))?["--boss-lines-clip=".Length..] ?? "";
        bool Part(string n) => only.Length == 0 || only == n;
        var dir = ProjectSettings.GlobalizePath("user://clip_bosslines");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        foreach (var f in DirAccess.GetFilesAt(dir)) DirAccess.RemoveAbsolute($"{dir}/{f}");
        var home = new Vector3(30f, 0.05f, -55f);
        P.Movement.Teleport(home + new Vector3(0f, 0f, 3f), 0f);
        await Frames(30);
        var cam = new Camera3D { Fov = 50f };
        _main.AddChild(cam); cam.MakeCurrent();
        P.Cam?.SetProcess(false);
        var layer = new CanvasLayer { Layer = 50 };
        var caption = new Label { Position = new Vector2(24, 470), Size = new Vector2(912, 50) };
        caption.AddThemeFontSizeOverride("font_size", 24);
        caption.AddThemeColorOverride("font_outline_color", Colors.Black);
        caption.AddThemeConstantOverride("outline_size", 8);
        var step = new Label { Position = new Vector2(24, 20), Size = new Vector2(912, 60), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        step.AddThemeFontSizeOverride("font_size", 18);
        step.AddThemeColorOverride("font_color", new Color(0.75f, 0.9f, 1f));
        step.AddThemeColorOverride("font_outline_color", Colors.Black);
        step.AddThemeConstantOverride("outline_size", 6);
        layer.AddChild(caption); layer.AddChild(step); AddChild(layer);
        layer.Visible = !NoCaptions;
        P.CombatOverride = () => true;

        Node3D focus = null; float camBack = 6f, camUp = 2.6f;
        EnemyAI pin = null; bool moving = false;
        // Leftover summons (Wardens, Hulks, thralls) go between parts, and every foe holds still unless a move is playing
        async Task ClearFoes() { foreach (var n in GetTree().GetNodesInGroup("enemy")) if (n is Node e && IsInstanceValid(e)) e.QueueFree(); pin = null; await Frames(2); }
        int frame = 0, saved = 0, heard = 0;
        var log = new List<string>();
        int lastPlayed = CombatBarks.Played;
        async Task Run(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                var mid = focus != null && IsInstanceValid(focus) ? (P.GlobalPosition + focus.GlobalPosition) * 0.5f : P.GlobalPosition;
                var at = mid + Vector3.Up * 1.0f;
                cam.GlobalPosition = at + P.GlobalBasis * new Vector3(camBack, camUp, 0.8f);
                cam.LookAt(at, Vector3.Up);
                if (CombatBarks.Played != lastPlayed)
                {
                    lastPlayed = CombatBarks.Played; heard++;
                    log.Add($"{CombatBarks.LastSpeaker} [{CombatBarks.LastEvent}] {CombatBarks.LastLine}");
                }
                if (!moving) foreach (var n in GetTree().GetNodesInGroup("enemy")) if (n is EnemyAI e && IsInstanceValid(e)) e.Freeze_(true);
                step.Text = CombatBarks.LastLine.Length > 0 ? $"[{CombatBarks.LastEvent}] {CombatBarks.LastLine}" : "";
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (frame++ % 2 == 0) GetViewport().GetTexture().GetImage().SavePng($"{dir}/f{saved++:00000}.png");
            }
        }
        void Face(Node3D t) { var to = t.GlobalPosition - P.GlobalPosition; to.Y = 0f; P.Movement.Teleport(P.GlobalPosition, Mathf.Atan2(-to.X, -to.Z)); }
        async Task Move(BossMoves m, EnemyAI body, string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            moving = true; m.DebugStart(id); int n = 0;
            while (m.Now != BossMoves.Step.Idle && n++ < 240) { body.Freeze_(true); await Run(1); }
            moving = false; body.Freeze_(true);
        }
        /// <summary>One line on an event: clear the gaps so the clip doesn't wait out the Keeper gap.</summary>
        async Task Say(string id, string ev, EnemyAI body, BossRunner r, string cap, int hold = 70)
        {
            CombatBarks.ResetTimers();
            caption.Text = cap;
            CombatBarks.Boss(id, ev, body, r);
            await Run(hold);
        }

        // ---- the five priests: start, the three stages with the move each adds, a parry, the taunt slot,
        //      the last quarter and the withdraw. A few choice flags are set so their choice lines get a turn.
        var priests = new (string Id, string Title, string[] Flags)[]
        {
            ("almoner", "The Almoner's Stand: the relief hall", new[] { "record.met.ysolde_varn", "almoner.ledger.found" }),
            ("shepherd", "The Shepherd's Stand: the pens", new[] { "shepherd.clue_paid", "campaign.priest.dead.almoner" }),
            ("mender", "The Mender's Stand: the lab under the digs", new[] { "encounter.enc_pq_lirael.won", "labyrinth.aqua.mercy_cleansed" }),
            ("reader", "The Reader's Stand: the deep stacks", new[] { "labyrinth.volt.cleared", "campaign.priest.dead.mender" }),
            ("chandler", "The Chandler's Stand: the substation", new[] { "quest.sq_lumen_arcade.done", "labyrinth.pyre.cleared" }),
        };
        foreach (var (pid, title, flags) in priests)
        {
            if (!Part(pid)) continue;
            StoryFlags.ClearPrefix("campaign.priest."); foreach (var fl in flags) StoryFlags.Set(fl);
            WorldState.Set("heart.band", "good");
            ElementWorld.Reset(); await ClearFoes();
            var id = "hunt_" + pid;
            var bd = BossData.Load(id, new List<string>());
            P.Movement.Teleport(home + new Vector3(0f, 0f, 3.2f), 0f);
            var body = EnemyAI.Spawn(_main, bd.Body, home, 0f);
            await Frames(3);
            body.Freeze_(true);
            CombatBarks.ResetTimers();
            var r = BossRunner.Attach(body, bd, P, _ => true);
            var mv = r.Moves;
            mv?.Calm(9999f);
            focus = body; Face(body);
            caption.Text = title;
            await Run(80);                                   // the start line comes from the fight itself
            if (mv != null)
                for (int s = 1; s <= System.Math.Min(3, bd.MaxStage); s++)
                {
                    CombatBarks.ResetTimers();
                    var ph = bd.Phases.FirstOrDefault(x => x.Stage == s);
                    caption.Text = $"Stage {s}: {ph?.AddMove ?? ""}";
                    mv.ForceStage(s);
                    await Run(60);
                    P.Movement.Teleport(home + new Vector3(0f, 0f, 3.2f), 0f); Face(body);
                    await Move(mv, body, ph?.AddMove);
                    await Run(20);
                }
            CombatBarks.ResetTimers(); caption.Text = "A parry";
            CombatBarks.Foe(body, "player_parry"); await Run(60);
            await Say(id, "taunt", body, r, "The quiet slot: a line that answers what you did");
            await Say(id, "player_down", body, r, "The player is knocked down");
            await Say(id, "last_quarter", body, r, "Below a quarter health");
            await Say(id, "withdraw", body, r, "The withdraw: the chase starts", 80);
            await ClearFoes(); await Run(6);
        }

        // ---- Cassius at the door: the blade, a spent priest's pattern, the seal pull, the mantle, and the end
        if (Part("cassius"))
        {
            StoryFlags.ClearPrefix("campaign.priest.");
            StoryFlags.Set("campaign.priest.spared.reader"); StoryFlags.Set("campaign.priest.dead.almoner");
            WorldState.Set("heart.band", "evil");
            ElementWorld.Reset(); await ClearFoes();
            var bd = BossData.Load("archon_cassius", new List<string>());
            P.Movement.Teleport(home + new Vector3(0f, 0f, 3.2f), 0f);
            var body = EnemyAI.Spawn(_main, bd.Body, home, 0f);
            await Frames(3);
            body.Freeze_(true);
            CombatBarks.ResetTimers();
            var r = BossRunner.Attach(body, bd, P, _ => true);
            var mv = r.Moves;
            mv?.Calm(9999f);
            focus = body; Face(body); camBack = 6.5f;
            caption.Text = "Cassius at the door: the blade";
            await Run(80);
            await Move(mv, body, "first_war_blade"); await Run(20);
            for (int s = 1; s <= System.Math.Min(3, bd.MaxStage); s++)
            {
                CombatBarks.ResetTimers();
                caption.Text = s switch { 1 => "Door 1: the fingers", 2 => "Door 2: the seal", _ => "Door 3: the mantle" };
                mv?.ForceStage(s);
                await Run(60);
                P.Movement.Teleport(home + new Vector3(0f, 0f, 3.2f), 0f); Face(body);
                await Move(mv, body, s switch { 1 => "priest_pattern", 2 => "seal_pull", _ => "celestial_mantle" });
                await Run(20);
            }
            await Say("archon_cassius", "pattern_reader", body, r, "A spared priest's craft in his palm (the Reader's clause)");
            await Say("archon_cassius", "taunt", body, r, "The quiet slot: a line that answers what you did");
            CombatBarks.ResetTimers(); caption.Text = "A parry";
            CombatBarks.Foe(body, "player_parry"); await Run(60);
            await Say("archon_cassius", "last_quarter", body, r, "Below a quarter health");
            await Say("archon_cassius", "killed", body, r, "The finishing blow", 90);
            await ClearFoes(); await Run(6);
            camBack = 6f;
        }

        // ---- the Celestial: tier 1 games on the stair, then the sky, then the land
        if (Part("celestial"))
        {
            ElementWorld.Reset(); await ClearFoes();
            WorldState.Set("ending", "best");
            P.Movement.Teleport(home + new Vector3(0f, 0f, 8f), 0f);
            var f = CelestialFight.Begin(_main, home, P, "stair_of_seven");
            f.Ending = () => "";
            f.Holds = _ => true;
            f.Moves.Calm(9999f);
            await Frames(3);
            focus = f.Body; Face(f.Body); camBack = 8f; camUp = 3.4f;
            caption.Text = "The Celestial, tier 1: the puppet plays one game per step";
            await Run(60);
            for (int i = 0; i < 7; i++) f.StepTaken();
            var g = f.Games;
            g.SetPhysicsProcess(false);
            foreach (var (game, cap) in new[] { ("sweep", "Sweep: a dark gap line on the floor. Dodge into the gap"),
                                               ("mirror", "Mirror: it holds up your last cast. Answer with another power"),
                                               ("lull", "Lull: a slow field. Dash out of it"),
                                               ("lure", "Lure: two voices. Go to the real one") })
            {
                caption.Text = cap;
                if (game == "mirror") g.Cast(Polarity.Thermal);
                g.DebugStart(game);
                for (int k = 0; k < 50; k++) { g.Tick(1f / 60f); await Run(1); }
                if (game == "sweep") P.GlobalPosition = g.GapAt;
                if (game == "mirror") g.Cast(Polarity.Kinetic);
                if (game == "lure") P.GlobalPosition = g.LureReal;
                g.DebugFinish(); await Run(30);
                P.Movement.Teleport(home + new Vector3(0f, 0f, 8f), 0f); Face(f.Body);
            }
            caption.Text = "The best ending: the room tears, the sky";
            f.Ending = () => "best"; f.Step();
            await Frames(3);
            if (f.Body != null && IsInstanceValid(f.Body)) { focus = f.Body; f.Moves.Calm(9999f); }
            await Run(90);
            caption.Text = "Pulled down: the land";
            f.DebugTier(3);
            await Frames(3);
            if (f.Body != null && IsInstanceValid(f.Body)) { focus = f.Body; f.Moves.Calm(9999f); Face(f.Body); }
            await Run(90);
            GD.Print($"[boss-lines-clip] celestial lines={string.Join(",", f.Lines)} now={f.Now} played={g.Played} answered={g.Answered}");
        }

        foreach (var l in log) GD.Print("[boss-lines-clip] line " + l);
        GD.Print($"[boss-lines-clip] frames={saved} dir={dir} lines={heard}");
    }
}
