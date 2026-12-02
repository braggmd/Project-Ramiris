using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Characters;
using Remiris.Coop;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>v9 co-op: per-seat stance, seat 2's HUD, the Xbox HUD button, and guest progression (C3). Tag: coop.</summary>
public partial class CoreLoopTest
{
    async Task CoopGuestTests()
    {
        // ---- the Xbox home for the HUD button, and the stance belongs to each seat
        bool xbox = PadMap.Buttons[Constants.CoopHudAction].Contains(Godot.JoyButton.Misc1) && PadMap.Buttons[Constants.CoopHudAction].Contains(Godot.JoyButton.Touchpad)
                    && !PadMap.Buttons[InputActions.Manager].Contains(Godot.JoyButton.Misc1)
                    && InputMap.ActionGetEvents(Constants.CoopHudAction).OfType<InputEventJoypadButton>().Any(b => b.ButtonIndex == Godot.JoyButton.Misc1);
        var was0 = StanceMode.For(0); var was1 = StanceMode.For(1);
        StanceMode.Reset();
        StanceMode.Toggle(1);
        bool stance = StanceMode.SheathedFor(0) && !StanceMode.SheathedFor(1) && StanceMode.Sheathed;
        StanceMode.Toggle(0);
        stance &= StanceMode.MeleeReady && !StanceMode.SheathedFor(1);
        StanceMode.Reset(); if (was0 == StanceMode.Mode.Combat) StanceMode.Toggle(0); if (was1 == StanceMode.Mode.Combat) StanceMode.Toggle(1);
        Check(xbox && stance,
            "coop the HUD button is the PS5 touchpad or the Xbox Share button (the test-room manager keeps View); each seat has its own combat stance",
            $"xbox={xbox} stance={stance}", "coop");
        if (P == null) return;

        // ---- seat 2's HUD: its own card on its own side, its wheels moved out of its hidden full HUD
        ReleaseAll();
        CoopInput.Begin();
        var p2 = GD.Load<PackedScene>("res://scenes/player.tscn").Instantiate<PlayerController>();
        p2.Name = "CoopGuestSeat"; p2.Seat = 1;
        P.GetParent().AddChild(p2);
        p2.GlobalPosition = P.GlobalPosition + new Vector3(3f, 0.5f, 0f);
        var rig = new DynamicSplitCamera { Name = "CoopGuestRig", ShowStatus = false };
        AddChild(rig);
        rig.Bind(P, p2, 0f);
        var hud = CoopSeatHud.Attach(this, P, p2, rig);
        await Frames(5);
        string sharedCorner = hud.Corner;
        bool hudOk = hud.Card.Visible && p2.Hud != null && !p2.Hud.Visible && p2.Hud.Picker.GetParent() == hud.Wheels2 && sharedCorner == "TR";
        p2.GlobalPosition = P.GlobalPosition + new Vector3(-40f, 0.5f, 0f);   // seat 2 far to the west: its half is the left
        await Frames(10);
        bool sideOk = rig.Last.Split && hud.Corner == "BL" && hud.Wheels2.OffsetLeft < -5f && P.Hud.Picker.OffsetLeft > 5f;
        Check(hudOk && sideOk,
            "coop seat 2 has its own HUD card (health, stamina, Ramiris, hands) in a corner on its own half; both players' wheels open in the middle of their own half while split",
            $"hud={hudOk} shared corner={sharedCorner} split corner={hud.Corner} wheels2 x={hud.Wheels2.OffsetLeft:0} p1 wheel x={P.Hud.Picker.OffsetLeft:0}", "coop");

        // ---- guest progression: reduced XP, loot kept, no story
        StoryFlags.Clear("coop_test_story_flag");
        float hostXp = Remiris.Skills.SoulProgress.Xp;
        var session = new GuestSession(p2, new GuestProfile { ProfileId = "test-guest" }, "Harsh");
        Node3D Foe(Vector3 at)
        {
            var foe = new Node3D { Name = "GuestTestFoe" };
            var hc = new HealthComponent { Name = "HealthComponent", MaxHealth = 10f };
            foe.AddChild(hc);
            AddChild(foe);
            foe.GlobalPosition = at;
            return foe;
        }
        var f1 = Foe(p2.GlobalPosition + Vector3.Forward * 2f);
        var f2 = Foe(p2.GlobalPosition + Vector3.Right * 3f);
        var f3 = Foe(P.GlobalPosition + Vector3.Back * 2f);   // P is 40 m away: no assist
        await Frames(2);
        HealthComponent.FindOn(f1).Damage(50f, p2);
        HealthComponent.FindOn(f2).Damage(50f, P);
        HealthComponent.FindOn(f3).Damage(50f, P);
        Remiris.Skills.SoulProgress.GrantQuest("coop_test_quest", 10f);
        StoryFlags.Set("coop_test_story_flag");
        var save = session.End();
        session.End();   // twice is safe
        float expectRaw = Constants.CoopKillXp + Constants.CoopKillXp * 0.5f + 10f;
        bool xp = session.Kills == 1 && session.Assists == 1 && Mathf.IsEqualApprox(session.Earned, expectRaw)
                  && save.Xp == (int)Mathf.Floor(expectRaw * Constants.CoopGuestXpRateHarsh) && Mathf.IsEqualApprox(save.XpRate, Constants.CoopGuestXpRateHarsh)
                  && Mathf.IsEqualApprox(GuestSession.RateFor("Normal"), Constants.CoopGuestXpRate);
        bool loot = save.Loot.Count > 0 && save.Loot.Contains(p2.Inventory.LeftHand?.Def.Id ?? "none");
        bool story = save.TravellerRecord.Contains("guest.witnessed.coop_test_story_flag") && !session.Profile.Deeds.VisibleToStory
                     && !StoryFlags.Has("guest.witnessed.coop_test_story_flag") && StoryFlags.Has("coop_test_story_flag");
        bool hostKept = Mathf.IsEqualApprox(Remiris.Skills.SoulProgress.Xp, hostXp + 10f);
        // the closed session ignores later kills
        var f4 = Foe(p2.GlobalPosition + Vector3.Forward * 2f);
        await Frames(1);
        HealthComponent.FindOn(f4).Damage(50f, p2);
        bool closed = session.Kills == 1;
        foreach (var f in new[] { f1, f2, f3, f4 }) f.QueueFree();
        hud.QueueFree(); rig.CamA.Current = false; rig.QueueFree(); p2.QueueFree();
        await Frames(3);
        CoopInput.End();
        StoryFlags.Clear("coop_test_story_flag");
        P?.Cam?.Camera?.MakeCurrent();
        ReleaseAll();
        Check(xp && loot && story && hostKept && closed,
            "coop a guest takes home 40% (Harsh) / 50% of the XP they earn (own kills, nearby kills at half, the host world's quest pay-outs), keeps their loot, and gets no story credit, only guest.* deeds",
            $"xp={xp} (raw {session.Earned:0.0}, saved {save.Xp}, kills {session.Kills}, assists {session.Assists}) loot={loot} ({string.Join(",", save.Loot)}) story={story} host={hostKept} closed={closed}", "coop");
    }
}
