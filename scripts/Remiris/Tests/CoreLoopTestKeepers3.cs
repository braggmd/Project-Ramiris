using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 combat round 4: the Drowned Mercy, the Bellwright and the King's Shadow on the posture fight system. Tag: keepers3.</summary>
public partial class CoreLoopTest
{
    async Task Keepers3Tests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home + new Vector3(0f, 0f, 3f), 0f, 10);
        P.Health.SetCurrent(P.Health.MaxHealth);
        var errs = new List<string>();
        var mercy = BossData.Load("keeper_drowned_mercy", errs);
        var bell = BossData.Load("keeper_bellwright", errs);
        var shadow = BossData.Load("keeper_kings_shadow", errs);
        bool data = errs.Count == 0 && mercy.PerilOf("drown_hold") == Peril.Grab && bell.Stationary && !mercy.Stationary
            && mercy.Moves.Select(m => m.Kind).SequenceEqual(new[] { "pull", "sore", "wave", "grab" })
            && bell.Moves.Select(m => m.Kind).SequenceEqual(new[] { "toll", "double_toll", "wave", "silence" })
            && shadow.Moves.Select(m => m.Kind).SequenceEqual(new[] { "shadow_step", "copy", "crown", "eclipse", "duel" })
            && new[] { mercy, bell, shadow }.All(b => b.PostureBreaksWard);
        Check(data, "keepers3 the Drowned Mercy, Bellwright and King's Shadow fight files load with their move kinds, a grab peril, a stationary Bellwright, and posture breaks that crack their wards",
            $"errs={string.Join(";", errs)}", "keepers3");

        EnemyAI body = null; BossMoves mv = null;
        async Task Boss(BossData d)
        {
            if (body != null && IsInstanceValid(body)) body.QueueFree();
            await Frames(3);
            ElementWorld.Reset();
            body = EnemyAI.Spawn(_main, d.Body, home, 0f);
            await Frames(3);
            body.Freeze_(true);
            mv = BossRunner.Attach(body, d, P, _ => true).Moves;
            mv.Calm(0.01f);
            await Frames(3);
        }
        async Task RunMove(string id) { mv.DebugStart(id); for (int i = 0; i < 300 && mv.Now != BossMoves.Step.Recover; i++) await Frame(); }
        async Task Rest() { for (int i = 0; i < 300 && mv.Now != BossMoves.Step.Idle; i++) await Frame(); await Frames(5); }

        // ---- the Drowned Mercy
        await Boss(mercy);
        mv.Calm(30f);   // nothing of her own while we drive her
        await Place(home + new Vector3(0f, 0f, 8f), 0f, 3);
        float d0 = P.GlobalPosition.DistanceTo(body.GlobalPosition);
        await RunMove("undertow");
        await Frames(25);
        float d1 = P.GlobalPosition.DistanceTo(body.GlobalPosition);
        await Rest();
        await RunMove("sore_burst");
        int sludge = ElementWorld.Grid.All.Count(c => c.Now == Surface.Sludge && c.Center.DistanceTo(home) < 4f);
        Check(mv.Pulls == 1 && d1 < d0 - 2f && mv.SoreBursts == 1 && sludge >= 4,
            "keepers3 Undertow drags the player toward the Drowned Mercy, and a sore burst leaves a sludge pool round her",
            $"pulls={mv.Pulls} dist {d0:0.0}->{d1:0.0} bursts={mv.SoreBursts} sludge={sludge}", "keepers3");
        await Rest();

        // tide wall: hits a player on the ground as it passes, misses one in the air
        await Place(home + new Vector3(0f, 0f, 6f), 0f, 3);
        P.Health.SetCurrent(P.Health.MaxHealth);
        await RunMove("tide_wall");
        for (int i = 0; i < 90 && mv.WaveHits + mv.WaveJumped == 0; i++) await Frame();
        bool ground = mv.WaveHits == 1 && P.Health.Current < P.Health.MaxHealth;
        await Rest();
        for (int i = 0; i < 300 && mv.WaveRadius >= 0f; i++) await Frame();
        await Place(home + new Vector3(0f, 0f, 6f), 0f, 3);
        mv.DebugStart("tide_wall");
        for (int i = 0; i < 300 && mv.Now == BossMoves.Step.Windup; i++) await Frame();
        for (int i = 0; i < 300 && mv.WaveRadius < 4f; i++) await Frame();
        P.Movement.Teleport(P.GlobalPosition + Vector3.Up * 2f, 0f);
        for (int i = 0; i < 90 && mv.WaveJumped == 0 && mv.WaveHits == 1; i++) await Frame();
        bool air = mv.WaveJumped == 1 && mv.WaveHits == 1;
        Check(ground && air, "keepers3 Tide wall rolls out across the hall: it hits a player standing in the water and passes under one in the air",
            $"hits={mv.WaveHits} jumped={mv.WaveJumped}", "keepers3");
        await Rest();
        await Frames(60);

        // drown hold: a grab that never kills
        await Place(home + new Vector3(0f, 0f, 2f), 0f, 3);
        P.Health.GodMode = false;
        P.Health.SetCurrent(10f);
        int grabs0 = P.GrabsTaken;
        await RunMove("drown_hold");
        bool hold = P.GrabsTaken == grabs0 + 1 && !P.Health.IsDead && P.Health.Current >= 1f;
        P.Health.SetCurrent(P.Health.MaxHealth);
        Check(hold, "keepers3 Drown hold seizes the player but never kills: at 10 health they come out at 1 or more",
            $"grabs={P.GrabsTaken - grabs0} hp={P.Health.Current:0} dead={P.Health.IsDead}", "keepers3");
        await Rest();

        // calm: a cleansed basin stills her for a while
        mv.Calm(1f);
        int started = mv.Started;
        await Frames(40);
        bool still = mv.Started == started;
        await Frames(60);
        bool again = mv.Started > started;
        Check(still && again, "keepers3 A cleansed basin calms the Drowned Mercy: she starts nothing while calm, and fights again after",
            $"still={still} again={again}", "keepers3");
        await Rest();

        // ---- the Bellwright
        await Boss(bell);
        mv.Calm(30f);
        var rung = new List<int[]>();
        mv.TollHook = b => rung.Add(b);
        await Place(home + new Vector3(0f, 0f, 4f), 0f, 3);
        P.Health.SetCurrent(P.Health.MaxHealth);
        await RunMove("toll");
        float afterOne = P.Health.Current;
        await Rest();
        await Frames(60);
        await Place(home + new Vector3(0f, 0f, 4f), 0f, 3);
        P.Health.SetCurrent(P.Health.MaxHealth);
        await RunMove("double_toll");
        float firstRing = P.Health.Current;
        await Frames(30);
        await Place(home + new Vector3(0f, 0f, 4f), 0f, 3);
        await Frames(40);
        bool twice = P.Health.Current < firstRing; float own = bell.Moves.First(m => m.Kind == "double_toll").Damage * Remiris.Systems.DifficultyRows.FoeDamageMult(true); bool its = Mathf.Abs(firstRing - P.Health.Current - own) < 0.6f;   // 12/31: it did the single toll's damage whatever its file said
        await Rest();
        bool stays = body.FrozenByDirector;
        Check(afterOne < P.Health.MaxHealth && twice && its && rung.Count == 2 && rung[1].Length == 3 && stays,
            "keepers3 The Bellwright's toll rings out round him and sets the bells going; a double toll rings twice; he never leaves the tree's foot",
            $"hp1={afterOne:0} twice={twice} its={its} ({firstRing - P.Health.Current:0.0}) patterns={rung.Count} stays={stays}", "keepers3");

        await RunMove("silence");
        bool hush = mv.Silenced && mv.LastTell == "";
        await Rest();
        mv.Calm(0.01f);
        bool held = true;
        mv.HeldByArena = () => true;
        int st0 = mv.Started;
        await Frames(30);
        held = mv.Started == st0;
        mv.HeldByArena = null;
        Check(hush && held, "keepers3 Silence hides his tells for a few seconds, and while the bells hold him (a stagger) he starts nothing",
            $"silenced={mv.Silenced} tell='{mv.LastTell}' held={held}", "keepers3");
        mv.Calm(30f);
        await Rest();

        // ---- the King's Shadow
        await Boss(shadow);
        mv.Calm(30f);
        await Place(home + new Vector3(0f, 0f, 8f), 0f, 3);
        await RunMove("shadow_step");
        var behind = body.GlobalPosition - P.GlobalPosition; behind.Y = 0f;
        bool back = mv.ShadowSteps == 1 && behind.Dot(P.GlobalBasis.Z) > 0.5f && behind.Length() < 2.5f;
        await Rest();
        foreach (var k in P.Caster.CastsByPolarity.Keys.ToList()) P.Caster.CastsByPolarity[k] = 0;
        P.Caster.CastsByPolarity[Polarity.Kinetic] = 4; P.Caster.CastsByPolarity[Polarity.Thermal] = 1;
        await RunMove("your_kit");
        bool kit = mv.CopiedPower == Polarity.Kinetic;
        Check(back && kit, "keepers3 Shadow step puts the King's Shadow behind the player, and \"your kit\" casts the player's most used power back at them",
            $"behind={behind.Length():0.0} dot={behind.Dot(P.GlobalBasis.Z):0.00} copied={mv.CopiedPower}", "keepers3");
        await Rest();

        // crown fall: stay in the ring and it lands; leave it after the windup locks and it misses
        await Place(home + new Vector3(0f, 0f, 5f), 0f, 3);
        P.Health.SetCurrent(P.Health.MaxHealth);
        await RunMove("crown_fall");
        bool crownHit = P.Health.Current < P.Health.MaxHealth;
        await Rest();
        await Place(home + new Vector3(0f, 0f, 5f), 0f, 3);
        P.Health.SetCurrent(P.Health.MaxHealth);
        mv.DebugStart("crown_fall");
        for (int i = 0; i < 200 && mv.Now == BossMoves.Step.Windup && mv.Current != null; i++) { if (i == 70) P.Movement.Teleport(home + new Vector3(5f, 0.05f, 5f), 0f); await Frame(); }
        bool crownMiss = P.Health.Current >= P.Health.MaxHealth - 0.01f;
        Check(crownHit && crownMiss, "keepers3 Crown fall rings the spot where the player stood late in its windup: stay and it lands, step out and it misses",
            $"hit={crownHit} miss={crownMiss}", "keepers3");
        await Rest();

        // eclipse: his hits +30% in the dark; a Dawnlight cast lights a safe circle
        var near = body.GlobalPosition + new Vector3(0f, 0f, 2f);
        await Place(near, 0f, 3);
        P.Health.SetCurrent(P.Health.MaxHealth);
        await RunMove("last_order");
        float plain = P.Health.MaxHealth - P.Health.Current;
        await Rest();
        await RunMove("eclipse");
        await Rest();
        await Place(near, 0f, 3);
        P.Health.SetCurrent(P.Health.MaxHealth);
        await RunMove("last_order");
        float dark = P.Health.MaxHealth - P.Health.Current;
        await Rest();
        await Place(near, 0f, 3);
        mv.EclipseCast(Polarity.Luminous);
        P.Health.SetCurrent(P.Health.MaxHealth);
        await RunMove("last_order");
        float lit = P.Health.MaxHealth - P.Health.Current;
        Check(plain > 0f && dark > plain * 1.2f && Mathf.Abs(lit - plain) < 0.5f,
            "keepers3 Eclipse: his hits land 30% harder in the dark, and a Dawnlight cast lights a safe circle where they land as usual",
            $"plain={plain:0.0} dark={dark:0.0} lit={lit:0.0} eclipse={mv.EclipseLeft:0.0}", "keepers3");
        await Rest();
        body.QueueFree();
        P.Health.GodMode = false;
        ElementWorld.Reset();
        await Frames(5);
    }
}
