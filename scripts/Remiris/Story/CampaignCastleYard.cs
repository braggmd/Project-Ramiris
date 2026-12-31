using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>12/31 [DRAFT - Claude]: the first bell of the count (q_main_sc_4_01, enc_4_01), fought in the Old Castle's yard beside the Veiled Flame
/// (Levels/CastleYard.cs), after the Listener's words. The fight was written but never played. Whoever asked Vale for the worst street
/// (ch5.muster.hard) gets it. Kept: ws yard.in (hunters that got into the yard), flags yard.shut (none did), yard.standards (neither was thrown down).</summary>
public partial class Campaign
{
    public const string CastleTalk = "a4_counter_starts", CastleFight = "enc_4_01";
    public CastleYard Yard4 { get; private set; }

    async Task CastleMorning(int g)
    {
        var home = _kid.GlobalPosition; float yaw = _kid.Rotation.Y; int from = 0;
        while (Alive(g))
        {
            CloseCastleYard(); ClearEnemies();
            await CoverForBuild(g, "castle yard");
            if (!Alive(g)) return;
            FreeWaiter(); ClearMarkers();
            var r = Yard4 = CastleYard.Raise(_root, Center + WorldHome.Lift + new Vector3(0f, 60f, -12200f), _kid);
            r.Tell = Say; r.Prompt = line => { if (Ui != null) Ui.Prompt = line; };
            r.SpawnFoe = (def, where, tag) => { var e = EnemyAI.Spawn(_root, def, where, 0f, null, tag); Enemies.Add(e); HookThrallHits(e, def); return e; };
            await Frame(); await Frame();
            if (!Alive(g)) return;
            _kid.RespawnAt(r.W(CastleYard.StartAt + Vector3.Up * 0.05f), 0f); _kid.SetReturnPoint(home, yaw); _kid.Health.Heal(_kid.Health.MaxHealth);
            StoryAwareness.NewFight(_kid);
            Fighting = true; _died = false; HuntAll = false;
            r.Begin(StoryFlags.Has("ch5.muster.hard"), from); Remiris.UI.LoadVeil.LiftWhenSettled("castle yard");
            while (Alive(g) && !_died && IsInstanceValid(r) && !r.Won)
            {
                if (_skip) { _skip = false; r.DebugEnd(); }
                Objective = r.Boss != null ? StoryDraft.YardGoalWarden : StoryDraft.YardGoal; await Frame();
            }
            Fighting = false;
            if (!Alive(g) || !IsInstanceValid(r)) return;
            GD.Print($"[castleyard] won={r.Won} rush={r.Rush} in={r.GotIn} wall={r.AtTheWall} cut={r.CutOff} thrown={r.Thrown} hp={_kid.Health.Current:0} t={r.Seconds:0}s");
            if (r.Won) break;
            from = Mathf.Max(from, Mathf.Clamp(r.Rush - 1, 0, 2));
            await StoneWait(g); if (!Alive(g)) return;
            DefeatRules.NewFight(); Restarts++; _died = false;
        }
        if (!Alive(g)) return;
        var y = Yard4; void Mark(string flag, bool on) { if (on) StoryFlags.Set(flag); else StoryFlags.Clear(flag); }
        WorldState.Set("yard.in", y.GotIn); Mark("yard.shut", y.GotIn == 0 && from == 0); Mark("yard.standards", y.Thrown == 0);
        if (Encounters.Get(CastleFight) != null && !Encounters.Over(CastleFight)) Encounters.Report(CastleFight, "won");
        BossWon(); Say(y.GotIn == 0 && from == 0 ? StoryDraft.YardEndShut : StoryDraft.YardEnd);
        for (float t = 0f; t < 4f && Alive(g); t += (float)GetProcessDeltaTime()) await Frame();
        ClearEnemies(); await CoverForBuild(g, "castle yard");
        if (Alive(g)) { _kid.RespawnAt(home + Vector3.Up * 0.05f, yaw); _kid.SetReturnPoint(home + Vector3.Up * 0.05f, yaw); }
        CloseCastleYard(); Remiris.UI.LoadVeil.LiftWhenSettled("castle yard"); await Frame();
    }
    void CloseCastleYard() { if (Yard4 != null && IsInstanceValid(Yard4)) Yard4.QueueFree(); Yard4 = null; }
}
