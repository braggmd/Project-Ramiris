using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>The Festival stair fight with a real child on the course (Oriid 12/16: Elden Ring's first fight: a skilled
/// player or a strong New Game Plus body can win it, a careless one loses). The skilled player is the fight bot's
/// pilot (reads tells, parries, swings into openings); the careless one swings and never guards. Tag: stairfight.</summary>
public partial class CoreLoopTest
{
    async Task<(string end, float secs, int bites, int hits, float hp, float foeHp)> StairBout(string how, int ngRun, float skill = 1f)
    {
        StoryFlags.ClearPrefix("fest."); StoryFlags.ClearPrefix("course.fest.");
        var ngWas = Remiris.Systems.NgPlus.RunNow;
        Remiris.Systems.NgPlus.RunNow = () => 0;
        P.Health.GodMode = false;
        var lv = Blockout.Build(this, "festival", new Vector3(5200f, 0f, 5200f), P, spawnFoes: true);
        await Frames(4);
        var c = lv.Course;
        c.PlayTalks = false; c.AutoStages = false;
        P.Health.Revive();
        var blade = Remiris.Items.ItemDatabase.Create(Remiris.Items.ItemDatabase.GuardBlade);
        if (P.Inventory != null && P.Inventory.TryAdd(blade)) { P.Inventory.EquipTo(blade, Remiris.Inventory.EquipSlot.LeftHand); P.Combat?.ApplyWeapon(blade.Def); }
        foreach (var b in c.Beats)
        {
            if (b.Data.Id == "lockdown_gate") break;
            P.TeleportTo(c.W(b.At.X, b.At.Y, 0.1f), P.Rotation.Y);
            await Frames(2);
            if (b.Data.Id == "citadel_stair") break;
        }
        Remiris.Systems.NgPlus.RunNow = () => ngRun;   // the edge is read per blow; the walk to the stair stays a first life
        var bot = new Remiris.Debugging.FightBot();
        float skillWas = Remiris.Debugging.FightBot.Skill;
        Remiris.Debugging.FightBot.Skill = skill;
        float t = 0f, swingT = 0f;
        var pack = c.StairPack;
        if (OS.GetCmdlineUserArgs().Contains("--stair-trace")) GD.Print($"[stair-probe] {how} start: fighting={c.StairFighting} pack hp={pack?.Health?.Current} at {pack?.GlobalPosition} child at {P.GlobalPosition}");
        float foeMax = pack?.Health?.MaxHealth ?? 0f;
        for (int i = 0; i < 60 * 160 && c.StairFighting; i++)
        {
            float dt = 1f / Engine.PhysicsTicksPerSecond;
            foreach (var spot in c.OpenSpots.ToList()) c.TalkEnded(spot);   // no campaign here to play the course's talks
            if (pack != null && IsInstanceValid(pack) && !pack.Health.IsDead)
            {
                if (how == "skilled") bot.PilotFor(P, pack, dt);
                else if (how == "careless")
                {   // walks at it and swings, never guards or dodges
                    var to = pack.GlobalPosition - P.GlobalPosition; to.Y = 0f;
                    if (to.Length() > 1.6f) P.Velocity = to.Normalized() * 4f;
                    P.LookAt(new Vector3(pack.GlobalPosition.X, P.GlobalPosition.Y, pack.GlobalPosition.Z), Vector3.Up);
                    if ((swingT += dt) >= 0.35f) { swingT = 0f; Input.ActionPress(InputActions.HandLeft); }
                    else if (swingT >= 0.1f) Input.ActionRelease(InputActions.HandLeft);
                }
            }
            if (i % 60 == 0 && pack != null && IsInstanceValid(pack) && OS.GetCmdlineUserArgs().Contains("--stair-trace"))
                GD.Print($"[stair-probe]   {how} t={t:0.0} state={pack.State} target={(pack.Target?.Body as Node)?.Name} d={pack.GlobalPosition.DistanceTo(P.GlobalPosition):0.0} hp={pack.Health.Current:0} child={P.Health.Current:0} held={P.IsHeld} stun={pack.PostureBroken} dormant={pack.Dormant} reel={pack.HitReelLeft:0.00} sees={pack.Sense.Sees} blocked={pack.Sense.Blocked} aware={pack.Sense.Awareness:0.00} catch={P.Catchable} god={DebugSettings.GodMode} tokenFree={Remiris.AI.AttackToken.Free} holder={Remiris.AI.AttackToken.Holder?.Name} hidden={P.Hidden} blind={pack.Blind}");
            await Frames(1);
            t += dt;
        }
        bot.ReleaseAll(); Input.ActionRelease(InputActions.HandLeft);
        Remiris.Debugging.FightBot.Skill = skillWas;
        // the stair scene ends: a loss closes the night there (no gate room after waking in the Citadel), a win climbs on
        bool doneBefore = c.Done;
        c.TalkEnded("pro_stair");
        if (c.StairFightEnd != "") StairDoneAfterScene[how + ngRun] = (doneBefore, c.Done, c.StairFightEnd);
        var r = (c.StairFightEnd, t, c.StairBites, c.StairHits, P.Health.Current / Mathf.Max(1f, P.Health.MaxHealth), pack != null && IsInstanceValid(pack) ? pack.Health.Current / Mathf.Max(1f, foeMax) : 0f);
        GD.Print($"[stair-probe] {how} skill={skill:0.0} ng={ngRun}: end={r.Item1} {r.Item2:0.0}s bites={r.Item3} hits={r.Item4} childHp={r.Item5:0.00} foeHp={r.Item6:0.00} childMax={P.Health.MaxHealth} foeMax={foeMax}");
        lv.QueueFree();
        await Frames(2);
        Remiris.Systems.NgPlus.RunNow = ngWas;
        return r;
    }

    readonly Dictionary<string, (bool before, bool after, string end)> StairDoneAfterScene = new();

    async Task StairFightTests()
    {
        const string T = "stairfight";
        var keep = StoryFlags.All.Where(f => f.StartsWith("fest.") || f.StartsWith("course.fest.")).ToList();
        bool childWas = P.ChildMode;
        var posWas = P.GlobalPosition;
        var skilled = await StairBout("skilled", 0);
        var careless = await StairBout("careless", 0);
        var half = await StairBout("skilled", 0, 0.5f);   // a player who reads half the bites (reported, not checked)
        var ng = await StairBout("careless", 2);
        P.SetChildMode(childWas);
        P.Health.Revive();
        P.TeleportTo(posWas, P.Rotation.Y);
        StoryFlags.ClearPrefix("fest."); StoryFlags.ClearPrefix("course.fest.");
        foreach (var f in keep) StoryFlags.Set(f);
        Check(skilled.end == "won" && skilled.secs >= 4f && skilled.bites >= 2 && skilled.hp >= 0.5f,
            "Stair fight: a skilled child (reads every bite, parries, counters) beats the Pack Hunter without losing half their health",
            $"end={skilled.end} {skilled.secs:0.0}s bites={skilled.bites} hits={skilled.hits} child hp={skilled.hp:0.00}; half-skill player: {half.end} {half.secs:0.0}s hp={half.hp:0.00} foe={half.foeHp:0.00}", T);
        Check(careless.end == "hurt" && careless.bites >= 3 && careless.foeHp > 0.2f,
            "Stair fight: a careless child (swings, never guards) loses, after several bites, without the foe nearly dead",
            $"end={careless.end} {careless.secs:0.0}s bites={careless.bites} hits={careless.hits} foe hp={careless.foeHp:0.00}", T);
        Check(ng.end == "won",
            "Stair fight: on a later New Game Plus run the same careless child wins (a strong carried body)",
            $"end={ng.end} {ng.secs:0.0}s bites={ng.bites} hits={ng.hits} child hp={ng.hp:0.00} edge x{1f + Mathf.Min(FestivalTuningLevels.StairNgPlusMaxEdge, FestivalTuningLevels.StairNgPlusPerRun * 2):0.0}", T);
        var lost = StairDoneAfterScene.GetValueOrDefault("careless0");
        var won = StairDoneAfterScene.GetValueOrDefault("skilled0");
        Check(lost.end == "hurt" && !lost.before && lost.after && won.end == "won" && !won.after,
            "Stair fight: a lost fight's scene ends the Festival (the child wakes in the Citadel); a won fight still climbs to the gate",
            $"lost {lost.end} done {lost.before}->{lost.after}; won {won.end} done {won.after}", T);
    }
}
