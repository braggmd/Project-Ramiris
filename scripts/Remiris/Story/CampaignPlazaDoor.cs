using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>12/31 [DRAFT - Claude]: Choke 4 (q_main_sc_4_06) is fought at the plaza door (Levels/PlazaDoor.cs), between Katrina's words and Wade's
/// knee. It was three waves in the open gate of the Citadel. More people hold the door for a player who earned it. Kept: flags door.drum (the
/// player beat his drum), door.alone (nobody of the line was left for the duel), door.no_blood (none of the line died), ws door.tied.</summary>
public partial class Campaign
{
    public const string DoorTalk = "a4_wade_door", DoorFight = "enc_4_06";
    public PlazaDoor Gate4 { get; private set; }
    Vector3 _doorHome; float _doorYaw;

    /// <summary>How many hold the door: two of the Flame, and one for each thing the player did that brings somebody.</summary>
    public static int DoorFriends()
    {
        int n = Constants.DoorFlame;
        if (StoryFlags.Has("lattice.warrior")) n++;                                                                  // a soldier who saw an order refused
        if (StoryFlags.Has("spine.through") || WorldState.GetInt("spine.through") * 2 > WorldState.GetInt("spine.lost") && WorldState.GetInt("spine.through") > 0) n++;   // somebody off the carts
        if (Remiris.Systems.CityWorks.Blocks.Any(b => b.People.Any(p => Remiris.Systems.CityWorks.PlotUp(b.Id, p.Id)))) n++;     // a neighbour from a rebuilt street
        if (StoryFlags.Has("saiya.pages_all")) n++;                                                                  // somebody from the monastery
        return n;
    }

    async Task SealFight(int g)
    {
        await Card(g, "4.objective");
        if (!Alive(g)) return;
        _doorHome = _kid.GlobalPosition; _doorYaw = _kid.Rotation.Y; int left = -1;   // -1: the line; else how many stood round the duel that was lost
        while (Alive(g))
        {
            ClosePlazaDoor(); ClearEnemies();
            await CoverForBuild(g, "plaza door");
            if (!Alive(g)) return;
            FreeWaiter(); ClearMarkers();
            var r = Gate4 = PlazaDoor.Raise(_root, Center + WorldHome.Lift + new Vector3(0f, 60f, -10400f), _kid);
            r.Tell = Say; r.Prompt = line => { if (Ui != null) Ui.Prompt = line; };
            r.SpawnFoe = (def, where, tag) => { var e = EnemyAI.Spawn(_root, def, where, 0f, null, tag); Enemies.Add(e); HookThrallHits(e, def); return e; };
            r.SpawnWade = at =>
            {   // design audit 12/16 (job 9): Wade fights on his own file (army_wade: longsword kit, tier 2 Draw ward) when it loads
                BossRunner runner = null; var data = FinaleData("merrick");
                var wade = data != null ? FinaleBoss(data, "merrick", "Wade Merrick", at, out runner) : Boss("thrall_hulk", at, "Wade Merrick", Constants.CampaignMerrickHealthMult, "merrick");
                if (data == null && EnemyWard.Enabled && EnemyWard.Answerable(Polarity.Gravitational, Labyrinths.Holds) is Polarity ward) EnemyWard.Attach(wade, ward, 2);
                return (wade, runner);
            };
            await Frame(); await Frame();
            if (!Alive(g)) return;
            _kid.RespawnAt(r.W((left < 0 ? PlazaDoor.StartAt : new(0f, 0f, -6.5f)) + Vector3.Up * 0.05f), 0f); _kid.SetReturnPoint(_doorHome, _doorYaw); _kid.Health.Heal(_kid.Health.MaxHealth);
            StoryAwareness.NewFight(_kid);
            Fighting = true; _died = false; HuntAll = false;
            if (left < 0) r.Begin(DoorFriends()); else r.BeginDuel(left);
            Remiris.UI.LoadVeil.LiftWhenSettled("plaza door");
            while (Alive(g) && !_died && IsInstanceValid(r) && !r.Won)
            {
                if (_skip) { _skip = false; if (!r.Duel) { r.DebugBreakLine(); _kid.RespawnAt(r.W(PlazaDoor.WadeAt + new Vector3(0f, 0.05f, 4f)), 0f); } else r.Yield(); }
                Objective = r.Duel ? StoryDraft.DoorGoalDuel : r.Broken ? StoryDraft.DoorGoalWade : StoryDraft.DoorGoal; await Frame();
            }
            Fighting = false;
            if (!Alive(g) || !IsInstanceValid(r)) return;
            GD.Print($"[plazadoor] won={r.Won} duel={r.Duel} ring={r.RingLeft} heaves={r.Heaves} dropped={r.Dropped} walked={r.Walked} tied={r.Tied} beats={r.Beats} burst={r.Burst} friends={r.Friends.Count} hp={_kid.Health.Current:0} t={r.Seconds:0}s");
            if (r.Won) break;
            left = r.Duel ? r.RingLeft : -1;
            await StoneWait(g); if (!Alive(g)) return;
            DefeatRules.NewFight(); Restarts++; _died = false;
        }
        if (!Alive(g)) return;
        BossWon(); StoryFlags.Set("campaign.merrick.down");
        var d = Gate4; void Mark(string flag, bool on) { if (on) StoryFlags.Set(flag); else StoryFlags.Clear(flag); }
        Mark("door.drum", d.DrumMine); Mark("door.alone", d.RingLeft == 0); Mark("door.no_blood", d.Line.Count > 0 && d.Line.All(m => IsInstanceValid(m.E) && !m.E.Health.IsDead)); WorldState.Set("door.tied", d.Tied);
        if (Encounters.Get(DoorFight) != null && !Encounters.Over(DoorFight)) Encounters.Report(DoorFight, "won");
    }

    /// <summary>After the player has chosen: the moon, and home.</summary>
    async Task SealBreaks(int g)
    {
        if (Gate4 != null)
        {
            ClearEnemies(); await CoverForBuild(g, "plaza door");
            if (Alive(g)) { _kid.RespawnAt(_doorHome + Vector3.Up * 0.05f, _doorYaw); _kid.SetReturnPoint(_doorHome + Vector3.Up * 0.05f, _doorYaw); }
            ClosePlazaDoor(); Remiris.UI.LoadVeil.LiftWhenSettled("plaza door"); await Frame();
        }
        if (Alive(g)) await Card(g, "4.done");
    }

    void ClosePlazaDoor() { if (Gate4 != null && IsInstanceValid(Gate4)) Gate4.QueueFree(); Gate4 = null; }
}
