using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>12/31 [DRAFT - Claude]: "Unknown Pressure" (q_main_sc_4_04) is fought in the infected street (Levels/InfectedStreet.cs). The answer to
/// Lirael (ws infected) decides what can be done there. Kept: ws street.lost, flags street.all (nobody walked into the core), street.drains (all three
/// shut by hand), hessa.unanswered (she called and nobody came), and what Charges keeps for the talks. She dies here (Oriid card 12/21).</summary>
public partial class Campaign
{
    public const string SickTalk = "a4_infected_district", SickFight = "enc_4_04";
    public InfectedStreet Sick { get; private set; }

    public static InfectedStreet.Stance SickStance() => WorldState.Get("infected") switch { "burned_with" => InfectedStreet.Stance.Burn, "burned_after" => InfectedStreet.Stance.Clear, _ => InfectedStreet.Stance.Cleanse };

    async Task SickNight(int g)
    {
        var home = _kid.GlobalPosition; float yaw = _kid.Rotation.Y; var how = SickStance(); InfectedStreet.Kept kept = null;
        while (Alive(g))
        {
            CloseSick(); ClearEnemies();
            await CoverForBuild(g, "infected street");
            if (!Alive(g)) return;
            FreeWaiter(); ClearMarkers();
            var r = Sick = InfectedStreet.Raise(_root, Center + WorldHome.Lift + new Vector3(0f, 60f, -11300f), _kid);
            r.Tell = Say; r.Prompt = line => { if (Ui != null) Ui.Prompt = line; };
            r.SpawnFoe = (def, where, tag) => { var e = EnemyAI.Spawn(_root, def, where, 0f, null, tag); Enemies.Add(e); HookThrallHits(e, def); return e; };
            await Frame(); await Frame();
            if (!Alive(g)) return;
            _kid.RespawnAt(r.W((kept == null ? InfectedStreet.StartAt : new(0f, 0f, -20f)) + Vector3.Up * 0.05f), 0f); _kid.SetReturnPoint(home, yaw); _kid.Health.Heal(_kid.Health.MaxHealth);
            StoryAwareness.NewFight(_kid);
            Fighting = true; _died = false; HuntAll = false;
            r.Begin(how, kept); Remiris.UI.LoadVeil.LiftWhenSettled("infected street");
            while (Alive(g) && !_died && IsInstanceValid(r) && !r.Won)
            {
                if (_skip) { _skip = false; if (!r.Duel) r.DebugBreak(); else r.DebugEnd(); }
                Objective = !IsInstanceValid(r.Hessa) || r.Hessa.Health.IsDead ? StoryDraft.SickGoalLast : r.Duel ? StoryDraft.SickGoalHessa : r.How == InfectedStreet.Stance.Clear ? string.Format(StoryDraft.SickGoalClear, r.Inside) : string.Format(StoryDraft.SickGoal, r.ShutCount, r.Drains.Count);
                await Frame();
            }
            Fighting = false;
            if (!Alive(g) || !IsInstanceValid(r)) return;
            GD.Print($"[infected] {how} won={r.Won} duel={r.Duel} shut={r.ShutCount} lost={r.Lost}/{r.Total} freed={r.Freed} broken={r.Broken} answered={r.Answered} left={r.Left} burning={r.Burning} hp={_kid.Health.Current:0} t={r.Seconds:0}s");
            if (r.Won) break;
            kept = r.Duel ? r.Keep() : null;
            await StoneWait(g); if (!Alive(g)) return;
            DefeatRules.NewFight(); Restarts++; _died = false;
        }
        if (!Alive(g)) return;
        SickSettled(Sick); BossWon();
        for (float t = 0f; t < 2.5f && Alive(g); t += (float)GetProcessDeltaTime()) await Frame();   // a moment with the quiet street
        ClearEnemies(); if (!Alive(g)) return;
        Say(how switch { InfectedStreet.Stance.Burn => StoryDraft.SickEndBurn, InfectedStreet.Stance.Clear => StoryDraft.SickEndClear, _ => Sick.Lost >= Sick.Total ? StoryDraft.SickEndNone : StoryDraft.SickEnd });
        for (float t = 0f; t < 3.5f && Alive(g); t += (float)GetProcessDeltaTime()) await Frame();
        await CoverForBuild(g, "infected street");
        if (Alive(g)) { _kid.RespawnAt(home + Vector3.Up * 0.05f, yaw); _kid.SetReturnPoint(home + Vector3.Up * 0.05f, yaw); }
        CloseSick(); Remiris.UI.LoadVeil.LiftWhenSettled("infected street"); await Frame();
    }

    /// <summary>What the night leaves behind for people to talk about.</summary>
    public static void SickSettled(InfectedStreet s)
    {
        void Mark(string flag, bool on) { if (on) StoryFlags.Set(flag); else StoryFlags.Clear(flag); }
        WorldState.Set("street.lost", s.Lost); Mark("street.all", s.Lost == 0); Mark("street.drains", s.ShutCount == s.Drains.Count && !s.Burning); Mark("hessa.unanswered", s.Answered == 0);
        if (s.How != InfectedStreet.Stance.Burn) Charges.Remember(SickFight, s.Total == 0 ? 0 : Mathf.RoundToInt(100f * (s.Total - s.Lost) / s.Total), s.Lost >= s.Total);
        if (Encounters.Get(SickFight) != null && !Encounters.Over(SickFight)) Encounters.Report(SickFight, "won");
    }
    void CloseSick() { if (Sick != null && IsInstanceValid(Sick)) Sick.QueueFree(); Sick = null; }
}
