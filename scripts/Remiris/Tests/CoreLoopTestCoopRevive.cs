using System.Threading.Tasks;
using Godot;
using Remiris.Coop;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>v9 co-op (OPTION): partner revive, the soft tether and the co-op achievements. Tag: coop.</summary>
public partial class CoreLoopTest
{
    async Task CoopReviveTests()
    {
        if (P == null) return;
        ReleaseAll();
        StoryFlags.ClearPrefix(Achievements.Prefix); StoryFlags.ClearPrefix("labyrinth.");
        var home = P.GlobalPosition;
        var session = CoopSession.Make(P);
        session.GuestSavePath = "user://test_coop/guest_revive.json";
        AddChild(session);
        session.JoinNow();
        GuestSaveFuzz();
        await Frames(5);
        var p2 = session.P2;
        bool joined = StoryFlags.Has(Achievements.Prefix + "coop_join");

        // player 2 goes down; player 1 walks over and holds Use: back up with part of their health
        p2.TeleportTo(P.GlobalPosition + P.GlobalBasis.X * 2f, 0f); await Frames(3);
        p2.Health.Damage(1e6f, null);
        await Frames(3);
        bool down = session.Downed(1) && p2.Health.IsDead && session.P2Downs == 1;
        P.ScriptedUse = true;
        await Frames((int)(Constants.CoopReviveHold * 60f) + 10);
        P.ScriptedUse = false;
        bool revived = !session.Downed(1) && !p2.Health.IsDead && session.Revives == 1 && p2.Health.Current < p2.Health.MaxHealth * 0.5f
                       && StoryFlags.Has(Achievements.Prefix + "coop_revive");
        // too far away to help: the hold does nothing
        p2.Health.Damage(1e6f, null); await Frames(3);
        P.TeleportTo(P.GlobalPosition + Vector3.Forward * 6f, 0f); await Frames(3);
        P.ScriptedUse = true; await Frames((int)(Constants.CoopReviveHold * 60f) + 10); P.ScriptedUse = false;
        bool farNo = session.Downed(1) && session.Revives == 1;
        // player 1 goes down while player 2 is down too: the solo respawn, not a downed state
        bool both = false;
        P.Health.Damage(1e6f, null); await Frames(3);
        both = !session.Downed(0) && session.P1Downs == 0;
        await Frames(150);
        P.RespawnAt(home, 0f);
        // player 2 unrevived gets up beside player 1 after the bleed-out
        for (int i = 0; i < (int)(Constants.CoopP2Respawn * 60f) + 30 && session.Downed(1); i++) await Frames(1);
        bool bleed = !session.Downed(1) && !p2.Health.IsDead && p2.GlobalPosition.DistanceTo(P.GlobalPosition) < 4f;
        // player 1 down alone: player 2 revives them
        P.Health.Damage(1e6f, null); await Frames(3);
        bool p1Down = session.Downed(0) && session.P1Downs == 1;
        p2.TeleportTo(P.GlobalPosition + Vector3.Right * 1.5f, 0f); await Frames(2);
        p2.ScriptedUse = true; await Frames((int)(Constants.CoopReviveHold * 60f) + 10); p2.ScriptedUse = false;
        bool p1Up = !session.Downed(0) && !P.Health.IsDead && session.Revives == 2;

        // the tether: 450 m apart warns, 650 m pulls player 2 beside player 1; never in the city
        CoopSession.InCity = at => false;
        p2.TeleportTo(P.GlobalPosition + Vector3.Back * 450f, 0f); await Frames(3);
        bool warn = session.Tether == CoopTether.State.Warn && session.TetherWarns == 1;
        p2.TeleportTo(P.GlobalPosition + Vector3.Back * 650f, 0f); await Frames(3);
        bool pulled = session.TetherPulls == 1 && p2.GlobalPosition.DistanceTo(P.GlobalPosition) < 6f && StoryFlags.Has(Achievements.Prefix + "coop_tether");
        CoopSession.InCity = at => true;
        p2.TeleportTo(P.GlobalPosition + Vector3.Back * 650f, 0f); await Frames(3);
        bool city = session.TetherPulls == 1;
        CoopSession.InCity = null;
        p2.TeleportTo(P.GlobalPosition + Vector3.Right * 2f, 0f); await Frames(2);

        // a Keeper beaten and a labyrinth cleared with both seats in
        StoryFlags.Set("labyrinth.volt.keeper"); StoryFlags.Set("labyrinth.volt.cleared");
        bool cleared = StoryFlags.Has(Achievements.Prefix + "coop_keeper") && StoryFlags.Has(Achievements.Prefix + "coop_labyrinth");

        session.RequestLeave();
        await Frames(6);
        session.QueueFree();
        await Frames(3);
        P.RespawnAt(home, 0f);
        P.Cam?.Camera?.MakeCurrent();
        ReleaseAll();
        StoryFlags.ClearPrefix(Achievements.Prefix); StoryFlags.ClearPrefix("labyrinth.");
        Check(joined && down && revived && farNo && both && bleed && p1Down && p1Up && warn && pulled && city && cleared,
            "coop revive and tether: a downed player lies there for the bleed-out and their partner holding Use beside them for 2 s gets them up at 40% health (not from 6 m away); player 2 unrevived gets up beside player 1; both down is the solo respawn; the tether warns past 400 m and pulls player 2 back past 600 m, never in the city; joining, reviving, the pull and a Keeper or labyrinth with both seats in note their co-op achievements",
            $"joined={joined} down={down} revived={revived} far={farNo} both={both} bleed={bleed} p1={p1Down}/{p1Up} warn={warn} pulled={pulled} city={city} cleared={cleared}", "coop");
    }

    /// <summary>KI-18: guest saves through the schema lift, fuzzed (old, newer, broken, truncated, wrong types, bad values).</summary>
    void GuestSaveFuzz()
    {
        string good = "{\"schema\": 1, \"profile_id\": \"g1\", \"xp\": 120, \"xp_multiplier\": 0.5, \"skills\": [\"a\"], \"loot\": [\"ore_iron\"], \"traveller_record\": [\"guest.witnessed.x\"]}";
        var ok = GuestProfile.Parse(good, out _);
        var old = GuestProfile.Parse("{\"profile_id\": \"g0\", \"xp\": 5}", out _);
        var newer = GuestProfile.Parse("{\"schema\": 99}", out var whyNew);
        var broken = GuestProfile.Parse(good[..(good.Length / 2)], out var whyBroken);
        var empty = GuestProfile.Parse("", out _);
        var list = GuestProfile.Parse("[1,2]", out _);
        var types = GuestProfile.Parse("{\"skills\": \"a\"}", out var whyTypes);
        var xpType = GuestProfile.Parse("{\"xp\": \"lots\"}", out _);
        var bad = GuestProfile.Parse("{\"schema\": 1, \"xp\": -50, \"xp_multiplier\": 7, \"skills\": [\"\", \"a\", \"a\"], \"traveller_record\": [\"story.flag\", \"guest.ok\"]}", out _);
        var rng = new System.Random(7); int crashes = 0;
        for (int i = 0; i < 200; i++)
        {
            var chars = good.ToCharArray();
            for (int k = 0; k < 3; k++) chars[rng.Next(chars.Length)] = (char)rng.Next(32, 127);
            try { GuestProfile.Parse(new string(chars), out _); } catch { crashes++; }
        }
        bool pass = ok != null && ok.Xp == 120 && ok.XpRate == 0.5f && ok.Deeds.Deeds.Count == 1 && old != null && old.Schema == SaveSchema.Current && old.Xp == 5
            && newer == null && whyNew.Contains("newer") && broken == null && whyBroken.Length > 0 && empty == null && list == null && types == null && xpType == null
            && bad != null && bad.Xp == 0 && bad.XpRate == 1f && bad.Skills.Count == 1 && bad.Deeds.Deeds.Count == 1 && bad.ProfileId == "local-guest" && crashes == 0;
        Check(pass, "coop guest saves (KI-18): guest saves go through the schema lift: old files come up to the current schema, a newer schema, a broken or truncated file or wrong value types start the guest fresh, bad values are clamped, and 200 mangled files never crash the read",
            $"ok={ok != null} old={old?.Schema} newer={newer == null} ({whyNew}) broken={broken == null} ({whyBroken}) types={types == null} ({whyTypes}) bad={bad?.Xp}/{bad?.XpRate}/{bad?.Skills.Count}/{bad?.Deeds.Deeds.Count} crashes={crashes}", "coop");
    }
}
