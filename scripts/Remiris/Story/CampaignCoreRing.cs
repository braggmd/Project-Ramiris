using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>12/31 [DRAFT - Claude]: the leader hunts (q_main_sc_4_03, enc_4_03), in the gallery over the core (Levels/CoreRing.cs). It was two Hulks in the
/// open, and no priest. Now every priest who still lives is behind a door there, fights on their own boss file when their line is cut, and does
/// not break off any more. Nobody has to be hunted: each one left feeds the seal's break as before. A priest who falls gives the seal back
/// what they took. Kept: ws hunt.left (how many were left), flag hunt.unseen (the player went out without a fight).</summary>
public partial class Campaign
{
    public const string RingQuest = "q_main_sc_4_03", RingFight = "enc_4_03";
    public CoreRing Gallery { get; private set; }
    /// <summary>Test runs: cut every line there is instead of only dealing with the Hulks.</summary>
    public static bool DebugRingAll;

    async Task RingHunt(int g)
    {
        var home = _kid.GlobalPosition; float yaw = _kid.Rotation.Y; bool hulks = true, fought = false; Vector3 at = new(0f, 0f, 11.4f);
        while (Alive(g))
        {
            CloseCoreRing(); ClearEnemies();
            await CoverForBuild(g, "core ring");
            if (!Alive(g)) return;
            FreeWaiter(); ClearMarkers();
            var r = Gallery = CoreRing.Raise(_root, Center + WorldHome.Lift + new Vector3(0f, 60f, -14000f), _kid, StoryDraft.Priests.Where(p => p.Id != "cassius" && !PriestResolved(p.Id)).Select(p => p.Id));
            r.Tell = Say; r.Prompt = line => { if (Ui != null) Ui.Prompt = line; };
            r.SpawnFoe = (def, where, tag) => { var e = EnemyAI.Spawn(_root, def, where, 0f, null, tag); Enemies.Add(e); HookThrallHits(e, def); return e; };
            await Frame(); await Frame();
            if (!Alive(g)) return;
            _kid.RespawnAt(r.W(at + Vector3.Up * 0.05f), 0f); _kid.SetReturnPoint(home, yaw); _kid.Health.Heal(_kid.Health.MaxHealth);
            StoryAwareness.NewFight(_kid); _died = false; HuntAll = false; Fighting = hulks; r.Begin(hulks); Remiris.UI.LoadVeil.LiftWhenSettled("core ring");
            while (Alive(g) && !_died && IsInstanceValid(r) && !r.Out)
            {
                if (_skip) { _skip = false; if (r.Standing.Any()) r.DebugClear(); else if (DebugRingAll && r.Feeding.FirstOrDefault() is { } next) r.Cut(next); else r.Leave(); }
                Fighting = r.Standing.Any(); fought |= r.Hulks.Any(h => h.Awake); if (hulks && r.Hulks.Count > 0 && !r.Standing.Any()) hulks = false;
                int n = r.Feeding.Count(); Objective = n > 0 ? string.Format(StoryDraft.CRingGoal, n) : r.Standing.Any() ? StoryDraft.CRingGoalHulks : StoryDraft.CRingGoalLeave;
                if (r.Called is { } door)
                {
                    r.Hush(true); if (Ui != null) Ui.Prompt = ""; string id = door.Priest; fought = true; await PriestFight(g, id, r.W(door.In), allowSpare: false); if (!Alive(g) || !IsInstanceValid(r)) return;
                    bool down = StoryFlags.Has(FlagPriestDead + id); SyncHuntFlags(); if (down) SealIntegrity = Mathf.Clamp(SealIntegrity + Constants.CampaignSealPerAlive, 0, 100);
                    r.Answered(down); r.Hush(false); _kid.Health.Heal(_kid.Health.MaxHealth); Say(r.Feeding.Any() ? StoryDraft.CRingDown : StoryDraft.CRingLast);
                }
                await Frame();
            }
            Fighting = false;
            if (!Alive(g) || !IsInstanceValid(r)) return;
            GD.Print($"[corering] out={r.Out} hulks={r.Standing.Count()} left={r.Feeding.Count()} bursts={r.Bursts} hit={r.Hit} hp={_kid.Health.Current:0} t={r.Seconds:0}s");
            if (r.Out) break;
            await StoneWait(g); if (!Alive(g)) return;
            DefeatRules.NewFight(); Restarts++; _died = false;
        }
        if (!Alive(g)) return;
        WorldState.Set("hunt.left", Gallery.Feeding.Count()); if (!fought) StoryFlags.Set("hunt.unseen"); else StoryFlags.Clear("hunt.unseen");
        if (Encounters.Get(RingFight) != null && !Encounters.Over(RingFight)) Encounters.Report(RingFight, "won");
        ClearEnemies(); await CoverForBuild(g, "core ring");
        if (Alive(g)) { _kid.RespawnAt(home + Vector3.Up * 0.05f, yaw); _kid.SetReturnPoint(home + Vector3.Up * 0.05f, yaw); }
        CloseCoreRing(); Remiris.UI.LoadVeil.LiftWhenSettled("core ring"); await Frame();
    }
    void CloseCoreRing() { if (Gallery != null && IsInstanceValid(Gallery)) Gallery.QueueFree(); Gallery = null; }
}
