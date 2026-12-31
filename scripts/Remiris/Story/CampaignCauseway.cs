using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;

namespace Remiris.Story;

/// <summary>12/31 [DRAFT - Claude]: "Wade's thread" (q_main_sc_3_12) is played between its two talks. Katrina asks (a3_wade_ask), the player
/// crosses the Old Castle's causeway (Levels/Causeway.cs) and finds where Wade sits, and days later she wants the answer (a3_wade_thread,
/// major choice row 14, unchanged). Wade himself is never on the causeway. Kept: flags causeway.span / .drained / .volt.</summary>
public partial class Campaign
{
    public const string WadeTalk = "a3_wade_thread", WadeAsk = "a3_wade_ask", WadeSeat = "a3_wade_seat", CauseFight = "enc_3_12";
    public Causeway Pond { get; private set; }

    async Task CausewayRun(int g)
    {
        await Scene(g, WadeAsk, "Katrina");
        if (!Alive(g) || StoryFlags.Has("scene." + WadeSeat)) return;
        var home = _kid.GlobalPosition; float yaw = _kid.Rotation.Y;
        while (Alive(g))
        {
            CloseCauseway(); ClearEnemies();
            await CoverForBuild(g, "causeway");
            if (!Alive(g)) return;
            FreeWaiter(); ClearMarkers();
            Pond = Causeway.Raise(_root, Center + WorldHome.Lift + new Vector3(0f, 60f, -9500f), _kid);
            Pond.Tell = Say;
            Pond.Prompt = line => { if (Ui != null) Ui.Prompt = line; };
            Pond.SpawnFoe = (def, where, tag) => { var e = EnemyAI.Spawn(_root, def, where, 0f, null, tag); Enemies.Add(e); HookThrallHits(e, def); return e; };
            await Frame(); await Frame();
            if (!Alive(g)) return;
            _kid.RespawnAt(Pond.W(Causeway.StartAt + Vector3.Up * 0.05f), 0f); _kid.SetReturnPoint(home, yaw); _kid.Health.Heal(_kid.Health.MaxHealth);
            StoryAwareness.NewFight(_kid);
            Fighting = true; _died = false; HuntAll = false;
            Pond.Begin();
            Remiris.UI.LoadVeil.LiftWhenSettled("causeway");
            while (Alive(g) && !_died && IsInstanceValid(Pond) && !Pond.Won)
            {
                if (_skip) { _skip = false; Pond.DebugSettle(); break; }
                Objective = StoryDraft.CauseGoal; await Frame();
            }
            Fighting = false;
            if (!Alive(g) || !IsInstanceValid(Pond)) return;
            var y = Pond; GD.Print($"[causeway] won={y.Won} span={(y.SpanDown ? "down" : "up")} orders={y.Orders} behind={y.Behind} shocks={y.Shocks} turns={y.Turns} hulk={(y.HulkUp ? "held" : "dead")} hp={_kid.Health.Current:0} t={y.Seconds:0}s");
            if (y.Won) break;
            await StoneWait(g); if (!Alive(g)) return;
            DefeatRules.NewFight(); Restarts++; _died = false;
        }
        if (!Alive(g)) return;
        if (Pond.SpanDown) StoryFlags.Set("causeway.span"); if (Pond.Turns == 0) StoryFlags.Set("causeway.drained"); if (Pond.Shocks > 0) StoryFlags.Set("causeway.volt");
        if (Encounters.Get(CauseFight) != null && !Encounters.Over(CauseFight)) Encounters.Report(CauseFight, "won");
        ClearMarkers(); Marker(Pond.W(Causeway.SeatAt), new Color("#F2C14E"), "");
        while (Alive(g) && IsInstanceValid(Pond) && !Pond.Seen) { if (_skip) { _skip = false; Pond.DebugSettle(); } Objective = StoryDraft.CauseSeek; await Frame(); }
        ClearMarkers();
        await Scene(g, WadeSeat, "");
        if (!Alive(g)) return;
        ClearEnemies();
        await CoverForBuild(g, "causeway");
        if (Alive(g)) { _kid.RespawnAt(home + Vector3.Up * 0.05f, yaw); _kid.SetReturnPoint(home + Vector3.Up * 0.05f, yaw); }
        CloseCauseway();
        Remiris.UI.LoadVeil.LiftWhenSettled("causeway");
        await Frame();
    }

    void CloseCauseway() { if (Pond != null && IsInstanceValid(Pond)) Pond.QueueFree(); Pond = null; }
}
