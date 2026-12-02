using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Coop;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>v9 co-op C2 (OPTION): join and leave at safe points, three assists, friendly fire off, foes toughen for two,
/// guest saves beside the real slots. Tag: coop.</summary>
public partial class CoreLoopTest
{
    async Task CoopCompanionTests()
    {
        if (P == null) return;
        ReleaseAll();
        await Place(new Vector3(30f, 0.05f, 40f), 0f, 10);
        var session = CoopSession.Make(P);
        session.GuestSavePath = "user://test_coop/guest_c2.json";
        if (FileAccess.FileExists(session.GuestSavePath)) DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(session.GuestSavePath));
        AddChild(session);

        // ---- join waits for a safe moment
        bool fight = true;
        P.CombatOverride = () => fight;
        session.RequestJoin();
        await Frames(10);
        bool waited = !session.Joined && session.JoinPending && session.LastRefusal == "in combat";
        fight = false;
        await Frames(5);
        P.CombatOverride = null;
        bool joined = session.Joined && session.P2.Seat == 1 && session.Rig != null && CoopFoes.On && GuestSaves.Live == session
                      && session.P2.GlobalPosition.DistanceTo(P.GlobalPosition) < 3f;
        Check(waited && joined,
            "coop C2 player 2's join waits for a safe moment (not in combat, no scene, not a child segment) and then lands beside player 1 with the split camera, HUD, assists and guest ledger on",
            $"waited={waited} ({session.LastRefusal}) joined={joined}", "coop");
        if (!session.Joined) { session.QueueFree(); await Frames(2); return; }
        var p2 = session.P2; var a = session.Assists;

        // ---- friendly fire off
        float hp = P.Health.Current;
        P.Health.Damage(15f, p2);
        bool noFriendly = Mathf.IsEqualApprox(P.Health.Current, hp) && a.FriendlyBlocked >= 1;

        // ---- Steady: player 1 is staggered; player 2 holds Use beside them
        p2.GlobalPosition = P.GlobalPosition + P.GlobalBasis.X * 1.0f;
        p2.Velocity = Vector3.Zero;
        await Frames(10);
        P.Stagger(3f, Vector3.Zero);
        a.ScriptedHold[1] = true;
        await Frames((int)(Constants.CoopSteadyHold * 60f) + 6);
        a.ScriptedHold[1] = false;
        bool steady = a.Steadies == 1 && P.StaggerT <= 0f && p2.Health != null;
        await Frames(3);

        // ---- Boost: no threat, nobody staggered; player 2 holds, player 1 jumps in the window
        a.ScriptedHold[1] = true;
        await Frames((int)(Constants.CoopAssistHold * 60f) + 4);
        a.ScriptedHold[1] = false;
        bool open = a.BoostOpen(0);
        float y0 = P.GlobalPosition.Y;
        a.ScriptedJump[0] = true;
        await Frames(2);
        a.ScriptedJump[0] = false;
        float peak = y0;
        for (int i = 0; i < 40; i++) { await Frames(1); peak = Mathf.Max(peak, P.GlobalPosition.Y); }
        bool boost = open && a.Boosts == 1 && peak - y0 > 1.8f && session.Guest.Profile.Deeds.Deeds.Contains("guest.assist.boost");
        Check(noFriendly && steady && boost,
            "coop C2 assists: hold Use beside your partner to Steady them out of a stagger, or offer a Boost they jump into (about 2.4 m); a player's hits never hurt the other player",
            $"friendly={noFriendly} steady={steady} (steadies {a.Steadies}) boost={boost} (open {open}, rise {peak - y0:0.0} m) last='{a.Last}'", "coop");
        await Frames(40);

        // ---- foes toughen while two are in (health only), and go back after
        var foe = P.DebugUi.SpawnEnemy("cultist");
        await Frames(3);
        float baseHp = foe != null && foe.HasMeta("coop_base_hp") ? (float)foe.GetMeta("coop_base_hp") : -1f;
        bool tough = foe != null && Mathf.IsEqualApprox(foe.Health.MaxHealth, baseHp * Constants.CoopFoeHealthMult) && baseHp > 0f
                     && Mathf.IsEqualApprox(foe.Health.Current, foe.Health.MaxHealth);
        CoopFoes.Disable();
        bool back = foe != null && Mathf.IsEqualApprox(foe.Health.MaxHealth, baseHp) && !foe.HasMeta("coop_base_hp");
        CoopFoes.Enable(GetTree());
        bool again = foe != null && Mathf.IsEqualApprox(foe.Health.MaxHealth, baseHp * Constants.CoopFoeHealthMult);
        Check(tough && back && again,
            "coop C2 foes take x1.6 health while two players are in (a fixed co-op adjustment, no level scaling) and return to normal when co-op ends",
            $"tough={tough} (base {baseHp:0} -> {foe?.Health.MaxHealth:0}) back={back} again={again}", "coop");

        // ---- saves: a host save lists both players and refreshes the guest's own file; leaving waits for safety, then writes it
        var rows = GuestSaves.RecordsForSave();
        bool rowsOk = rows != null && rows.Count == 2 && rows[1].Id == "p2" && rows[1].RomanceLocked && rows[0].Profile == "host";
        var dict = new SaveData { Slot = "slot1", SlotRecords = rows }.ToDict();
        bool keyOk = dict.ContainsKey("players") && SaveData.FromDict(dict).SlotRecords?.Count == 2;
        GuestSaves.WriteLive();
        bool live = GuestProfile.Read(session.GuestSavePath) != null;
        P.CombatOverride = () => true;
        session.RequestLeave();
        await Frames(10);
        bool leaveWaits = session.Joined && session.LeavePending;
        P.CombatOverride = null;
        foe?.QueueFree();
        await Frames(10);
        bool left = !session.Joined && session.Rig == null && P.CoopYaw == null && !CoopFoes.On && GuestSaves.Live == null
                    && GuestSaves.RecordsForSave() == null && session.Leaves == 1;
        var saved = GuestProfile.Read(session.GuestSavePath);
        bool savedOk = saved != null && saved.Deeds.Deeds.Contains("guest.assist.boost") && saved.Loot.Items.Count > 0
                       && Mathf.IsEqualApprox(saved.XpRate, GuestSession.RateFor(StealthTuning.Mode.ToString()));
        // rejoin brings the saved guest back
        session.RequestJoin();
        await Frames(5);
        bool rejoined = session.Joined && session.Guest.Profile.Deeds.Deeds.Contains("guest.assist.boost") && session.Joins == 2;
        session.QueueFree();
        await Frames(5);
        P.Cam?.Camera?.MakeCurrent();
        ReleaseAll();
        Check(rowsOk && keyOk && live && leaveWaits && left && savedOk && rejoined,
            "coop C2 guest saves: a host save lists both players and refreshes the guest's own file; leaving waits for a safe moment, writes the guest's XP, loot and deeds, and puts the solo game back; rejoining loads them",
            $"rows={rowsOk} key={keyOk} live={live} leaveWaits={leaveWaits} left={left} saved={savedOk} rejoined={rejoined}", "coop");
    }
}
