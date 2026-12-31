using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>12/31 [DRAFT - Claude]: "District Price" (q_main_sc_4_02). Aldric has men for one district; the player goes to a gate he has nobody for
/// (Levels/DistrictGate.cs), and which one follows from the answer, so another run meets another gate. A gate that falls ends nothing: the
/// district is lost and the story goes on. Kept: ws district.gate (lake, mountains, plains, river), flags district.gate_held / .gate_lost.</summary>
public partial class Campaign
{
    public const string DGateTalk = "a4_district_price";
    public DistrictGate Outer { get; private set; }

    /// <summary>Test runs: this gate whatever the answer was.</summary>
    public static string DGateForced = "";
    public static DistrictGate.Ground DGateFor() => System.Enum.TryParse<DistrictGate.Ground>(DGateForced, true, out var set) && DGateForced.Length > 0 ? set : StoryFlags.Has("ch5.price.ahead") ? DistrictGate.Ground.Mountains
        : WorldState.Get("shield_first") switch { "poor" => DistrictGate.Ground.Plains, "sold" => DistrictGate.Ground.River, _ => DistrictGate.Ground.Lake };

    async Task DGateHold(int g)
    {
        var home = _kid.GlobalPosition; float yaw = _kid.Rotation.Y; var here = DGateFor(); string id = "enc_4_02_" + here.ToString().ToLowerInvariant(); int from = 0; float gate = 1f;
        while (Alive(g))
        {
            CloseDGate(); ClearEnemies();
            await CoverForBuild(g, "district gate");
            if (!Alive(g)) return;
            FreeWaiter(); ClearMarkers();
            var r = Outer = DistrictGate.Raise(_root, Center + WorldHome.Lift + new Vector3(0f, 60f, -13100f), _kid, here);
            HookToken(r.BadgePiece);
            r.Tell = Say; r.Prompt = line => { if (Ui != null) Ui.Prompt = line; };
            r.SpawnFoe = (kind, where, _) => { var e = DistrictGate.Body(_root, kind, where); Enemies.Add(e); HookThrallHits(e, e.Def.Id); return e; };
            await Frame(); await Frame();
            if (!Alive(g)) return;
            _kid.RespawnAt(r.W(DistrictGate.StartAt + Vector3.Up * 0.05f), 0f); _kid.SetReturnPoint(home, yaw); _kid.Health.Heal(_kid.Health.MaxHealth);
            StoryAwareness.NewFight(_kid);
            Fighting = true; _died = false; HuntAll = false;
            r.Begin(from, gate); Remiris.UI.LoadVeil.LiftWhenSettled("district gate");
            while (Alive(g) && !_died && IsInstanceValid(r) && !r.Won)
            {
                if (_skip) { _skip = false; r.DebugEnd(); }
                Objective = r.Broken ? StoryDraft.DGateGoalLost : string.Format(StoryDraft.DGateGoal, Mathf.CeilToInt(r.Gate * 100f)); await Frame();
            }
            Fighting = false;
            if (!Alive(g) || !IsInstanceValid(r)) return;
            GD.Print($"[districtgate] {here} won={r.Won} gate={r.Gate:0.00} wave={r.Wave}/{r.WaveCount} used={r.Used} caught={r.Caught} home={r.CameHome} hp={_kid.Health.Current:0} t={r.Seconds:0}s");
            if (r.Won) { gate = r.Gate; break; }
            from = Mathf.Max(0, r.Wave - 1); gate = r.Broken ? 0f : Mathf.Max(r.Gate, Constants.DGateAgain);   // the ground is there again: a fight that began with it used up is only the hard half
            await StoneWait(g); if (!Alive(g)) return;
            DefeatRules.NewFight(); Restarts++; _died = false;
        }
        if (!Alive(g)) return;
        WorldState.Set("district.gate", here.ToString().ToLowerInvariant()); StoryFlags.Set(gate > 0f ? "district.gate_held" : "district.gate_lost"); StoryFlags.Clear(gate > 0f ? "district.gate_lost" : "district.gate_held");
        if (Encounters.Get(id) != null && !Encounters.Over(id)) Encounters.Report(id, "won");
        BossWon(); Say(gate > 0f ? StoryDraft.DGateHeld : StoryDraft.DGateLost);
        for (float t = 0f; t < 4f && Alive(g); t += (float)GetProcessDeltaTime()) await Frame();
        if (Alive(g) && IsInstanceValid(Outer)) await Reach(g, Outer.W(DistrictGate.HomeAt), 2.2f, StoryDraft.DGateHome, new Color("#F2C94C"));   // back in on their own feet, past the board of badges
        ClearEnemies(); await CoverForBuild(g, "district gate");
        if (Alive(g)) { _kid.RespawnAt(home + Vector3.Up * 0.05f, yaw); _kid.SetReturnPoint(home + Vector3.Up * 0.05f, yaw); }
        CloseDGate(); Remiris.UI.LoadVeil.LiftWhenSettled("district gate"); await Frame();
    }
    void CloseDGate() { if (Outer != null && IsInstanceValid(Outer)) Outer.QueueFree(); Outer = null; }
}
