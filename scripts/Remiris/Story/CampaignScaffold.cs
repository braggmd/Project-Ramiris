using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>12/31 [DRAFT - Claude]: the Cult's scaffold behind the final gate (q_main_sc_5_04, enc_5_04, Levels/CultScaffold.cs). It was three waves on a
/// flat floor. It plays where the encounter file says, before the quest's last talk. Kept: ws scaffold.left (how many were passed by).</summary>
public partial class Campaign
{
    public const string ScaffoldFight = "enc_5_04";
    public CultScaffold Works { get; private set; }

    async Task ScaffoldClimb(int g)
    {
        var home = _kid.GlobalPosition; float yaw = _kid.Rotation.Y; int cleared = 0, left = 0;
        while (Alive(g))
        {
            CloseScaffold(); ClearEnemies();
            await CoverForBuild(g, "scaffold");
            if (!Alive(g)) return;
            FreeWaiter(); ClearMarkers();
            var r = Works = CultScaffold.Raise(_root, Center + WorldHome.Lift + new Vector3(0f, 60f, -14900f), _kid);
            r.Tell = Say; r.Prompt = line => { if (Ui != null) Ui.Prompt = line; };
            r.SpawnFoe = (def, where, tag) => { var e = EnemyAI.Spawn(_root, def, where, 0f, null, tag); Enemies.Add(e); HookThrallHits(e, def); return e; };
            await Frame(); await Frame();
            if (!Alive(g)) return;
            _kid.RespawnAt(r.W(CultScaffold.StartAt + Vector3.Up * 0.05f), 0f); _kid.SetReturnPoint(home, yaw); _kid.Health.Heal(_kid.Health.MaxHealth);
            StoryAwareness.NewFight(_kid); Fighting = true; _died = false; HuntAll = false; r.Begin(cleared); Remiris.UI.LoadVeil.LiftWhenSettled("scaffold");
            while (Alive(g) && !_died && IsInstanceValid(r) && !r.Won) { if (_skip) { _skip = false; r.DebugClear(); r.DebugDoor(); } Objective = StoryDraft.ScafGoal; await Frame(); }
            Fighting = false;
            if (!Alive(g) || !IsInstanceValid(r)) return;
            foreach (var f in r.Standing) left++; GD.Print($"[scaffold] won={r.Won} left={left} slid={r.Slid} crushed={r.Crushed} hp={_kid.Health.Current:0} t={r.Seconds:0}s");
            if (r.Won) break;
            left = 0; cleared = r.Cleared; await StoneWait(g); if (!Alive(g)) return;
            DefeatRules.NewFight(); Restarts++; _died = false;
        }
        if (!Alive(g)) return;
        WorldState.Set("scaffold.left", left); ClearEnemies(); await CoverForBuild(g, "scaffold");
        if (Alive(g)) { _kid.RespawnAt(home + Vector3.Up * 0.05f, yaw); _kid.SetReturnPoint(home + Vector3.Up * 0.05f, yaw); }
        CloseScaffold(); Remiris.UI.LoadVeil.LiftWhenSettled("scaffold"); await Frame();
    }
    void CloseScaffold() { if (Works != null && IsInstanceValid(Works)) Works.QueueFree(); Works = null; }
}
