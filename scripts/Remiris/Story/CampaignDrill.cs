using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>12/31 [DRAFT - Claude]: "The Lattice" (q_main_sc_3_11) is played: the Guard's drill yard on the Crown Terraces
/// (Levels/DrillYard.cs), and after the drill an order nobody should follow. Refusing it is a second bout, paying or obeying is not.
/// Kept: flags lattice.warrior / .soldier / .paid (the talk), lattice.coat_lost, lattice.whistle, lattice.fouled; ws lattice.ditched.</summary>
public partial class Campaign
{
    public const string DrillTalk = "mb_lattice", DrillOrder = "mb_lattice_order", DrillAfter = "mb_lattice_choice", DrillFight = "enc_3_11";
    public DrillYard Yard { get; private set; }
    Vector3 _drillHome; float _drillYaw; bool _drillHomeSet;

    async Task DrillOpens(int g)
    {
        CloseDrill();
        if (!_drillHomeSet) { _drillHome = _kid.GlobalPosition; _drillYaw = _kid.Rotation.Y; _drillHomeSet = true; }
        await CoverForBuild(g, "drill yard");
        if (Alive(g))
        {
            FreeWaiter(); ClearMarkers();
            Yard = DrillYard.Raise(_root, Center + WorldHome.Lift + new Vector3(0f, 60f, -8800f), _kid);
            Yard.Tell = Say;
            Yard.Prompt = line => { if (Ui != null) Ui.Prompt = line; };
            Yard.SpawnFoe = (def, where, tag) => { var e = EnemyAI.Spawn(_root, def, where, 0f, null, tag); Enemies.Add(e); HookThrallHits(e, def); return e; };
            Speakers.Add(Yard.Captain); Speakers.Add(Yard.Cadet);
            await Frame(); await Frame();
            if (Alive(g) && IsInstanceValid(Yard)) { _kid.RespawnAt(Yard.W(DrillYard.StartAt + Vector3.Up * 0.05f), 0f); _kid.SetReturnPoint(_drillHome, _drillYaw); }
        }
        Remiris.UI.LoadVeil.LiftWhenSettled("drill yard");
    }

    /// <summary>One bout, tried again until it's won: a spar never kills, the captain only says "again".</summary>
    async Task DrillBout(int g, int soldiers, bool mutiny, int friends)
    {
        while (Alive(g) && Yard != null && IsInstanceValid(Yard))
        {
            ClearEnemies();
            _kid.Health.Heal(_kid.Health.MaxHealth);
            StoryAwareness.NewFight(_kid);
            FightObjective = mutiny ? StoryDraft.DrillGoalCoat : StoryDraft.DrillGoal;
            Fighting = true; _died = false; HuntAll = false;
            Yard.Begin(soldiers, mutiny, friends);
            while (Alive(g) && !_died && IsInstanceValid(Yard) && !Yard.Won && !Yard.Lost)
            {
                if (_skip) { _skip = false; Yard.DebugSettle(); break; }
                Objective = $"{FightObjective} · {string.Format(StoryDraft.DrillCount, Yard.Standing().Count())}";
                await Frame();
            }
            Fighting = false; ClearMarkers();
            if (!Alive(g) || !IsInstanceValid(Yard)) return;
            GD.Print($"[drill] {(mutiny ? "coat" : "drill")} won={Yard.Won} soldiers={soldiers} ditched={Yard.Ditched} whistle={Yard.Whistle} blown={Yard.Blown} fouls={Yard.Fouls} blocked={Yard.Blocked} shoved={Yard.Shoved} coat={(Yard.CoatTaken ? "taken" : "kept")} hp={_kid.Health.Current:0} t={Yard.Seconds:0}s");
            if (Yard.Won) return;
            if (_died) await StoneWait(g); else for (float t = 0f; t < 2.5f && Alive(g); t += (float)GetProcessDeltaTime()) await Frame();
            if (!Alive(g)) return;
            Remiris.Story.DefeatRules.NewFight(); Restarts++; _died = false;
            if (mutiny) { await DrillOpens(g); if (!Alive(g)) return; }   // the coat is back on the cadet
            else if (IsInstanceValid(Yard)) _kid.RespawnAt(Yard.W(DrillYard.StartAt + Vector3.Up * 0.05f), 0f);
        }
    }

    async Task DrillRun(int g)
    {
        if (!StoryFlags.Has("scene." + DrillOrder))
        {
            if (Yard == null || !IsInstanceValid(Yard)) await DrillOpens(g);
            await DrillBout(g, Constants.DrillSoldiers, false, 0);
            if (!Alive(g) || Yard == null || !IsInstanceValid(Yard)) return;
            DrillNote(Yard);
            for (float t = 0f; t < 1.5f && Alive(g); t += (float)GetProcessDeltaTime()) await Frame();
            StoryFlags.Clear("lattice.can_pay"); if (Remiris.Systems.Purse.CanPay(Constants.DrillCoatPrice)) StoryFlags.Set("lattice.can_pay");
            await Scene(g, DrillOrder, DrillYard.CaptainWho);
            if (!Alive(g)) return;
            if (StoryFlags.Has("lattice.paid")) Remiris.Systems.Purse.Pay(Constants.DrillCoatPrice, "cadet's coat");
        }
        if (StoryFlags.Has("lattice.warrior") && !StoryFlags.Has("scene." + DrillAfter))
        {
            if (Yard == null || !IsInstanceValid(Yard)) await DrillOpens(g);
            int friends = StoryFlags.Has("lattice.fouled") ? 0 : Constants.DrillFriends;   // two who saw a fair drill step out of the line
            await DrillBout(g, Constants.DrillMutineers - friends, true, friends);
            if (!Alive(g) || Yard == null || !IsInstanceValid(Yard)) return;
            DrillNote(Yard);
            for (float t = 0f; t < 1.5f && Alive(g); t += (float)GetProcessDeltaTime()) await Frame();
        }
        if (Encounters.Get(DrillFight) != null && !Encounters.Over(DrillFight)) Encounters.Report(DrillFight, "won");
        await Scene(g, DrillAfter, StoryFlags.Has("lattice.soldier") ? DrillYard.CaptainWho : DrillYard.CadetWho);
        if (!Alive(g)) return;
        ClearEnemies();
        await CoverForBuild(g, "drill yard");
        if (Alive(g) && _drillHomeSet) { _kid.RespawnAt(_drillHome + Vector3.Up * 0.05f, _drillYaw); _kid.SetReturnPoint(_drillHome + Vector3.Up * 0.05f, _drillYaw); }
        CloseDrill(); _drillHomeSet = false;
        Remiris.UI.LoadVeil.LiftWhenSettled("drill yard");
        await Frame();
    }

    public static void DrillNote(DrillYard y)
    {
        void Mark(string flag, bool on) { if (on) StoryFlags.Set(flag); else StoryFlags.Clear(flag); }
        if (y.Mutiny) Mark("lattice.coat_lost", y.CoatTaken); else Mark("lattice.fouled", y.Fouls > 0);
        if (y.Whistle) StoryFlags.Set("lattice.whistle");
        WorldState.Set("lattice.ditched", WorldState.GetInt("lattice.ditched") + y.Ditched);
    }

    void CloseDrill()
    {
        if (Yard != null && IsInstanceValid(Yard)) { Speakers.Remove(Yard.Captain); Speakers.Remove(Yard.Cadet); Yard.QueueFree(); }
        Yard = null;
    }
}
