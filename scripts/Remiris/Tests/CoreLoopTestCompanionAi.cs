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

/// <summary>v9 AI (12/04): the companion head (Story/CompanionTactics.cs). Tags aidir and compai.</summary>
public partial class CoreLoopTest
{
    async Task CompanionAiTests()
    {
        ReleaseAll();
        bool keepAuto = ElementWorld.AutoStep, keepClimate = ElementWorld.ClimateOn;
        ElementWorld.AutoStep = false; ElementWorld.ClimateOn = false;
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 10);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.DebugIFrames(600f);
        bool wasRecruited = StoryFlags.Has(Companion.FlagRecruited);
        StoryFlags.Set(Companion.FlagRecruited);
        StoryFlags.ClearPrefix(Companion.FlagDead); StoryFlags.ClearPrefix(Companion.FlagSoul);
        StoryFlags.ClearPrefix("warden.test_comp");
        if (Companion.Instance != null && IsInstanceValid(Companion.Instance)) { Companion.Instance.QueueFree(); await Frames(2); }
        var c = Companion.SpawnBeside(_main, P);
        await Frames(3);
        var cc = c.Combat;
        CombatBarks.ResetTimers();
        var made = new List<EnemyAI>();
        EnemyAI Foe(string def, Vector3 off, bool freeze = true, float hp = 2000f)
        {
            var e = EnemyAI.Spawn(_main, def, home + off, Mathf.Pi);
            e.Health.MaxHealth = hp; e.Health.Heal(hp);
            e.Target = P; if (freeze) e.Freeze_(true);
            made.Add(e);
            return e;
        }
        async Task Clear() { foreach (var e in made) if (IsInstanceValid(e)) e.QueueFree(); made.Clear(); CompanionCombat.Marks.Clear(); await Frames(3); CombatBarks.ResetTimers(); }
        var g = ElementWorld.Grid;
        g.Paint(home, new Vector2(40f, 40f), Surface.Grass, true);

        try
        {
            // ---- honour: a Warden's honour duel; the companion stands off and never touches it or its pack; a cultist is fair game
            c.Who = "kaelin";
            var w = Foe("thrall_warden", new Vector3(0f, 0f, -3.5f), false);
            var pa = Foe("thrall_pack", new Vector3(-2.6f, 0f, -3.5f), false);
            await Frames(2);
            Morale.Link(pa, w); w.WardenId = "test_comp"; w.Enter(AiState.Chase); pa.Enter(AiState.Chase);
            w.BeginTalk(0.3f);
            float wHp = w.Health.Current, pHp = pa.Health.Current;
            int s0 = cc.Strikes;
            bool stoodOff = false;
            for (int i = 0; i < 60 * 4; i++) { P.Health.SetCurrent(P.Health.MaxHealth); await Frame(); stoodOff |= cc.StandingOff; }
            bool honour = w.HonourDuel && (w.Dueling || w.Talking) && cc.Strikes == s0 && w.Health.Current >= wHp && pa.Health.Current >= pHp && stoodOff && cc.StandOffs == 1
                          && c.GlobalPosition.DistanceTo(w.GlobalPosition) >= 3.5f;
            var cult = Foe("cultist", new Vector3(5f, 0f, 3f));
            for (int i = 0; i < 90; i++) { P.Health.SetCurrent(P.Health.MaxHealth); await Frame(); }
            bool fair = cc.Target == cult && w.HonourDuel;
            Check(honour && fair,
                "compai in a Warden's honour duel the companion stands off and never strikes the Warden or its pack (that would end the duel); a cultist outside the duel is fair game",
                $"honour={honour} (duel={w.HonourDuel} strikes={cc.Strikes - s0} standOffs={cc.StandOffs} line={cc.LastCallout} dist={c.GlobalPosition.DistanceTo(w.GlobalPosition):0.0}) fair={fair} target={cc.Target?.Def.Id}", "compai");
            await Clear();
            P.Health.SetCurrent(P.Health.MaxHealth);

            // ---- targets: held, and a foe winding up on the player close by comes first
            c.Who = "kaelin";
            var t1 = Foe("cultist", new Vector3(-3f, 0f, -4f)); var t2 = Foe("cultist", new Vector3(3f, 0f, -4f));
            t1.PostureOverride = t2.PostureOverride = true;   // v10 RAM-12: fodder has no bar; Kaelin's pick needs bars
            t2.DebugSetPosture(t2.PostureMax * 0.6f);   // Kaelin's role wants the fuller break bar
            await Frames(30);
            bool rolePick = cc.Target == t2;
            int sw0 = cc.TargetSwitches;
            await Frames(60);
            bool held = cc.TargetSwitches == sw0;
            t1.GlobalPosition = P.GlobalPosition + new Vector3(-1.2f, 0f, -1.2f);
            c.GlobalPosition = t1.GlobalPosition + new Vector3(-2.8f, 0f, 0f);
            await Frames(2);
            t1.Target = P;
            t1.DebugForceWindup();
            await Frames(3);
            bool threat = cc.Target == t1;
            Check(rolePick && held && threat,
                "compai the companion picks by role and holds the pick, but a foe winding up on the player close to it comes first",
                $"role={rolePick} held={held} switches={cc.TargetSwitches - sw0} threat={threat} target={(cc.Target == t1 ? "t1" : cc.Target == t2 ? "t2" : "-")} t1={t1.State} d={c.GlobalPosition.DistanceTo(t1.GlobalPosition):0.0} tgt={t1.Target?.Body?.Name}", "compai");
            await Clear();

            // ---- place: out of the player's swing cone, off the fire; out of a fight, beside and behind
            c.Who = "kaelin";
            var front = Foe("cultist", new Vector3(0f, 0f, -2.6f));
            var fwd = P.FacingForward;
            ElementWorld.ApplyStimulusAt(c.GlobalPosition + new Vector3(0f, 0.05f, 0f), Stimulus.Heat, 1.5f, 1.2f);
            bool inCone = false; string when = ""; int inFor = 0;
            for (int i = 0; i < 150; i++)
            {
                await Frame();
                if (i < 30) continue;
                var rel = c.GlobalPosition - P.GlobalPosition; rel.Y = 0f;
                if (rel.Length() < Constants.CompanionSwingClear - 0.3f && rel.Normalized().Dot(fwd) > 0.6f) { inCone = true; inFor++; if (when == "" || i % 20 == 0) when += $" f{i} at {rel.X:0.0},{rel.Z:0.0} strikes={cc.Strikes}"; }
            }
            bool offFire = (ElementSense.HazardsAt(c.GlobalPosition) & ElementSense.Harmful) == 0;
            await Clear();
            ElementWorld.Reset(); g.Paint(home, new Vector2(40f, 40f), Surface.Grass, true);
            for (int i = 0; i < 120; i++) await Frame();
            var slot = cc.FollowSlot();
            bool follows = (c.GlobalPosition - slot).Length() < 1f && (c.GlobalPosition - P.GlobalPosition).Normalized().Dot(fwd) < 0f;
            Check(!inCone && offFire && follows,
                "compai the companion keeps out of the player's swing cone and off burning ground, and out of a fight walks a slot beside and behind the player",
                $"inCone={inCone} for={inFor}{when} offFire={offFire} at={c.GlobalPosition - home} haz={ElementSense.HazardsAt(c.GlobalPosition)} near={ElementSense.Nearest(c.GlobalPosition, 2f)?.dist:0.0} follows={follows} (toSlot={(c.GlobalPosition - slot).Length():0.0})", "compai");

            // ---- reach: wherever the foe stands in front of the player, she finds a place she can strike from (12/30)
            var idle = new List<string>();
            foreach (var who in new[] { "kaelin", "rhen", "saiya" })
                foreach (float ahead in new[] { 1.4f, 2.2f, 3f, 3.7f, 4.4f, 5.5f })
                {
                    c.Who = who; var f0 = Foe("cultist", new Vector3(0f, 0f, -ahead));
                    c.GlobalPosition = P.GlobalPosition - fwd * 1.1f - fwd.Cross(Vector3.Up) * -1.6f;
                    int n0 = cc.Strikes; await Frames(60 * 4);
                    var rel = c.GlobalPosition - P.GlobalPosition; rel.Y = 0f;
                    if (cc.Strikes - n0 < 2 || rel.Length() < Constants.CompanionSwingClear - 0.3f && rel.Normalized().Dot(fwd) > 0.6f) idle.Add($"{who}@{ahead:0.0}: {cc.Strikes - n0} strikes, {c.GlobalPosition.DistanceTo(f0.GlobalPosition):0.0} m off");
                    await Clear();
                }
            Check(idle.Count == 0, "compai with a foe anywhere in front of the player, the companion goes round it at their own reach and strikes, clear of the player's swing", string.Join(" | ", idle), "compai");

            // ---- share: her plain blows stop a foe now and then, not every time, and add half to an elite's break bar (12/30)
            {
                var priv = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                c.Held = true; c.Who = "rhen"; var fd = Foe("cultist", new Vector3(0f, 0f, -3f)); await Frames(2);
                typeof(CompanionCombat).GetField("_flinchCd", priv).SetValue(cc, 0f);
                fd.DebugForceWindup(); EnemyAI.TakePosture(fd, 5f, c, false, Vector3.Zero); int one = fd.Flinches;
                fd.DebugForceWindup(); EnemyAI.TakePosture(fd, 5f, c, false, Vector3.Zero); int still = fd.Flinches; bool swings = fd.State == AiState.Windup;
                EnemyAI.TakePosture(fd, 5f, P, false, Vector3.Zero); int player = fd.Flinches;
                fd.PostureOverride = true; fd.DebugSetPosture(0f); fd.Enter(AiState.Chase); CompanionCombat.Marks.Clear();
                typeof(CompanionCombat).GetMethod("Strike", priv).Invoke(cc, new object[] { fd });
                float added = fd.Posture; c.Held = false;
                Check(one == 1 && still == 1 && swings && player == 2 && added > 0f && added <= cc.R.Posture * Constants.CompanionElitePosture + 0.01f,
                    "compai a companion's plain blow stops a foe's swing only now and then, the player's always; an elite's break bar takes half of it", $"one={one} still={still} swings={swings} player={player} added={added:0.0} of {cc.R.Posture}", "compai");
                await Clear();
            }

            // ---- set-ups: Rhen shocks a pack standing in water (never with the player in it); Saiya calls a set-up she can't spring
            c.Who = "rhen";
            var pool = home + new Vector3(6f, 0f, -6f);
            g.Paint(pool, new Vector2(5f, 5f), Surface.Water, true);
            var r1 = Foe("cultist", new Vector3(5.5f, 0f, -6f)); var r2 = Foe("cultist", new Vector3(6.8f, 0f, -6.3f));
            // first with the player standing in the same water
            await Place(pool + new Vector3(1.5f, 0f, 1.5f), 0f, 2);
            P.DebugIFrames(600f);
            for (int i = 0; i < 90; i++) await Frame();
            bool spared = cc.SetupsSprung == 0;
            await Place(home, 0f, 2);
            P.DebugIFrames(600f);
            for (int i = 0; i < 150 && cc.SetupsSprung == 0; i++) await Frame();
            bool sprung = cc.SetupsSprung > 0 && cc.LastSetup == "shock_water" && (StatusHost.FindOn(r1)?.Has(StatusIds.Stunned) ?? false);
            await Clear();
            ElementWorld.Reset(); g.Paint(home, new Vector2(40f, 40f), Surface.Stone, true);   // bare stone: no dry-fuel call from the story's v2 callouts
            c.Who = "saiya";
            var root = new Node3D { Name = "CompAiProps" }; AddChild(root);
            CombatBarks.ResetTimers();
            var sf = Foe("cultist", new Vector3(-4f, 0f, -5f));
            var crystal = ElemPart(root, "CompAiCrystal", StructMat.Crystal, new Vector3(0.6f, 0.8f, 0.6f), sf.GlobalPosition + new Vector3(1.5f, 0.4f, 0f) - ElemO);
            await Frames(2);
            for (int i = 0; i < 150 && cc.SetupCalls == 0; i++) await Frame();
            bool called = cc.SetupCalls > 0 && cc.LastSetup == "setup_drop" && cc.SaidThisFight.Contains("setup_drop") && cc.SaidThisFight.Count(x => x.StartsWith("setup_")) == cc.SaidThisFight.Distinct().Count(x => x.StartsWith("setup_"));
            root.QueueFree();
            Check(spared && sprung && called,
                "compai Rhen shocks a pack standing in water with his Volt (never while the player is in the same water); Saiya, with no power, calls a span or crystal over the foe (the player's own set-ups are the story thread's calls, one owner each)",
                $"spared={spared} sprung={sprung} ({cc.LastSetup}) called={called} calls={cc.SetupCalls} exp={string.Join(",", ElementSense.Exploits(sf.GlobalPosition, 6f).Select(x => x.Kind))} tgt={cc.Target?.Name} crystal={crystal.IsInsideTree()}", "compai");
            await Clear();

            // ---- tandem: Kaelin rattles the player's lock target, and only calls it ready when the player can weave
            c.Who = "kaelin";
            var near = Foe("cultist", new Vector3(0f, 0f, -3f)); var locked = Foe("cultist", new Vector3(5f, 0f, -6f));
            P.Lock.Targets.Clear(); P.Lock.Targets.Add(locked);
            P.Energy.DebugRefill();
            for (int i = 0; i < 60 * 16 && CompanionCombat.MarkOf(locked) == ""; i++) await Frame();
            bool onLock = CompanionCombat.MarkOf(locked) == "rattled" && CompanionCombat.MarkOf(near) == "";
            // "tandem ready" waits for the player's weave window: nothing while idle, once when a string opens it
            int calls0 = cc.TandemCalls;
            await Frames(10);
            bool quietIdle = !P.Combat.WeaveOpen && cc.TandemCalls == calls0;
            bool opened = false;
            P.Combat.TryAttack();
            for (int i = 0; i < 40 && cc.TandemCalls == calls0; i++) { opened |= P.Combat.WeaveOpen; await Frame(); }
            bool calledOnce = cc.TandemCalls == calls0 + 1;
            await Frames(30);
            calledOnce &= cc.TandemCalls == calls0 + 1;
            P.Lock.Targets.Clear();
            ReleaseAll();
            Check(onLock && quietIdle && calledOnce,
                "compai Kaelin's Thrum rattles the player's lock target (not merely the nearest foe), and calls \"tandem ready\" once, only when the player's string opens the weave window",
                $"onLock={onLock} near={CompanionCombat.MarkOf(near)} quietIdle={quietIdle} opened={opened} calls={cc.TandemCalls - calls0}", "compai");
            await Clear();
        }
        finally
        {
            await Clear();
            if (Companion.Instance != null && IsInstanceValid(Companion.Instance)) Companion.Instance.QueueFree();
            if (!wasRecruited) StoryFlags.Clear(Companion.FlagRecruited);
            ElementWorld.Reset();
            ElementWorld.AutoStep = keepAuto; ElementWorld.ClimateOn = keepClimate;
            P.DebugIFrames(0f);
            P.Health.SetCurrent(P.Health.MaxHealth);
        }
    }
}
