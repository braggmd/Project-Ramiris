using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>12/16 audit: (a) a thrall's blow on a grown player is on the foe definition, not only in the campaign's
    /// spawner; (b) story fights from encounter files run on EncounterStage with their own bodies; (c) a talk quest plays
    /// its own encounter. Tag: stagefight.</summary>
    async Task StageFightTests()
    {
        const string tag = "stagefight";
        // ---- (a) the number is on the definition, and a thrall spawned by anyone hurts a grown player
        var thrall = EnemyDefs.Get("thrall"); var hulk = EnemyDefs.Get("thrall_hulk_claw"); var cultist = EnemyDefs.Get("cultist");
        bool onDef = Mathf.IsEqualApprox(thrall.ThrallHit, Constants.CampaignThrallHit) && Mathf.IsEqualApprox(hulk.ThrallHit, Constants.CampaignHulkHit) && cultist.ThrallHit == 0f;
        bool god0 = DebugSettings.GodmodePreset; DebugSettings.GodmodePreset = false;
        bool lock0 = P.CutsceneLock; P.CutsceneLock = false;
        P.Health.Heal(P.Health.MaxHealth);
        float taken0 = P.Health.TotalDamageTaken;
        await AliveAgain();
        var back0 = P.GlobalPosition; float backYaw0 = P.GlobalRotation.Y;
        var hitFloor = EliteFloor(new Vector3(5200f, 200f, 5200f), 40f);   // 12/29: its own ground (an earlier group's had been freed, and both fell past each other)
        await Place(new Vector3(5200f, 200f, 5200f), 0f, 8);
        var fwd = -P.GlobalBasis.Z; fwd.Y = 0f;
        var foe = EnemyAI.Spawn(GetTree().CurrentScene, "thrall", P.GlobalPosition + fwd.Normalized() * 2.2f + Vector3.Up * 0.1f, 0f, null, "stagefight");
        foe.DebugGoTo(P.GlobalPosition);
        int hits = 0;
        for (int i = 0; i < 1500 && P.Health.TotalDamageTaken <= taken0; i++) { await Frames(1); hits = foe.Hits; }
        float took = P.Health.TotalDamageTaken - taken0;
        bool child = P.ChildMode;
        foe.QueueFree();
        P.Health.Heal(P.Health.MaxHealth);
        await Frames(2);
        await Place(back0, backYaw0, 2); hitFloor.QueueFree();
        Check(onDef && !child && took > 0f,
            "thrall damage: a thrall's blow on a grown player is on the foe definition (Hulks their own number, other bodies none), and a thrall no campaign spawned still hurts",
            $"onDef={onDef} thrall={thrall.ThrallHit} hulk={hulk.ThrallHit} child={child} hits={hits} took={took:0.#}", tag);

        // ---- (b)+(c) Chapter 4 opens on a talk quest with its own encounter (enc_3_01: a pack, two Wardens, then a Paviser and a shield Hulk)
        var saved = StoryFlags.All.ToList();
        var root = GetTree().CurrentScene;
        Campaign c = null;
        var seen = new HashSet<string>(); var waveBodies = new List<string>();
        string stagedId = ""; bool staged = false, stacked = false, paviser = false, before = false, over = false, vaults = false, onStageVault = false;
        int routePlayed = 0;
        try
        {
            StoryFlags.Clear(); QuestLog.Reset(); StoryFeeds.Reset();
            c = Campaign.Begin(root, P, "3");
            int held = 0;
            for (int i = 0; i < 40000 && IsInstanceValid(c) && !c.Finished && c.QuestEncountersPlayed < 1; i++)
            {
                if (c.Ui != null && c.Ui.CardOpen) c.Ui.Choice = 0;
                var st = c.Stage;
                if (st != null && IsInstanceValid(st) && c.Fighting)
                {
                    if (stagedId == "") { stagedId = st.Id; before = !StoryFlags.Has("scene." + QuestLog.All["q_main_sc_3_01"].Talk.Last()); }
                    if (st.Id == "enc_3_01")
                    {
                        staged = true;
                        foreach (var e in st.Spawned.Where(IsInstanceValid)) { if (seen.Add(e.Name)) waveBodies.Add(e.Def.Id); }
                        var up = st.Spawned.Where(e => IsInstanceValid(e) && !e.Health.IsDead).ToList();
                        stacked |= up.Count(e => e.Kind == EnemyAI.ThrallKind.Warden) > 1;   // the Wardens and the Paviser come one at a time (field_clear)
                        paviser |= st.Spawned.Any(e => IsInstanceValid(e) && e.Def.Id == "thrall_paviser" && c.Enemies.Contains(e));
                        // the first wave falls by hand so the second comes in on the stage's own rule; then the fight is skipped
                        if (!paviser && ++held % 30 == 0) foreach (var e in st.Spawned.Where(e => IsInstanceValid(e) && !e.Health.IsDead)) e.Health.Damage(1e6f);
                        else if (paviser && ++held % 30 == 0) c.DebugComplete();
                    }
                    else { onStageVault |= QuestLog.All.TryGetValue(Remiris.Systems.QuestCampaign.Current, out var now) && !now.Talk.Any(); if (i % 20 == 19) c.DebugComplete(); }
                }
                else { onStageVault |= c.Gallery != null; if (i % 20 == 19) c.DebugComplete(); }   // 12/31: the one quest with no talk (the leader hunts) has a place of its own now
                await Frames(1);
            }
            over = Encounters.Over("enc_3_01");
            routePlayed = c.RouteEncountersPlayed;
            vaults = c.QuestEncountersPlayed >= 1;
        }
        finally
        {
            if (c != null && IsInstanceValid(c)) c.Shutdown();
        }
        await Frames(3);
        Remiris.Systems.QuestCampaign.Stop();
        QuestLog.Reset();
        StoryFlags.Load(saved);
        P.CutsceneLock = lock0; DebugSettings.GodmodePreset = god0;
        P.Health.Heal(P.Health.MaxHealth);
        bool bodies = waveBodies.Count(b => b == "thrall_pack") == 6 && waveBodies.Count(b => b == "thrall_warden") == 2 && waveBodies.Contains("thrall_hulk_shield");
        Check(staged && stagedId == "enc_3_01" && before && bodies && paviser && !stacked && over && routePlayed >= 1,
            "route encounters: a talk quest plays its own encounter in front of its last talk, on the encounter stage with the file's bodies (the Paviser as a Paviser; its Wardens come one at a time, each elite wave on a clear field), and the win is recorded",
            $"first staged='{stagedId}' before={before} bodies=[{string.Join(",", waveBodies.GroupBy(b => b).Select(x => x.Key + "x" + x.Count()))}] paviser={paviser} stacked={stacked} over={over} routePlayed={routePlayed}", tag);
        Check(vaults && onStageVault,
            "main-quest fights: a quest with no talk plays its encounters too, on the encounter stage or in a place of their own",
            $"vaults={vaults} onStage={onStageVault}", tag);
    }
}
