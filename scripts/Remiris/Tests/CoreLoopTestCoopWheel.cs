using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Coop;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>v9 co-op interaction wheel, "Signals" (OPTION, Oriid 12/03): opening by hold, pointing, pages, calls, replies,
/// emotes on the body, the fight rule, marks, paired emotes and both views. Tag: coopwheel.</summary>
public partial class CoreLoopTest
{
    async Task CoopWheelTests()
    {
        if (P == null) return;
        ReleaseAll();
        CoopInteract.Load();
        var calls = CoopInteract.Pages["calls"]; var emotes = CoopInteract.Pages["emotes"]; var together = CoopInteract.Pages["together"]; var replies = CoopInteract.Pages["replies"];
        string[] callIds = { "ping", "follow_me", "come_here", "wait", "cover_me", "tandem_now", "revive" };
        bool textOk = callIds.All(id => calls.Any(c => c.Id == id && c.Label.Length > 0 && c.Lines.Length > 0))
                      && calls.Any(c => c.Kind == "page" && c.Id == "replies") && calls.Any(c => c.Kind == "page" && c.Id == "emotes")
                      && emotes.Count(e => e.Kind == "emote") == 8 && emotes.Any(e => e.Kind == "page" && e.Id == "together")
                      && together.Length == 5 && together.All(t => t.Ask.Length > 0 && t.Prompt.Length > 0 && t.Hanging is { Length: > 0 })
                      && replies.Length == 6 && replies.All(r => r.Lines.Length > 0) && CoopInteract.WheelName == "Signals";
        Check(textOk, "coopwheel the wheel's words come from the story thread's coop_wheel.json: Signals, with Calls (Mark, Follow me, Come here, Wait, Cover me, Tandem now, Revive me), Replies (6), Emotes (8) and Together (5 paired emotes, each with an ask, a join prompt and a left-hanging line)",
            $"calls={string.Join(",", calls.Select(c => c.Id))} emotes={emotes.Length} together={together.Length} replies={replies.Length} name={CoopInteract.WheelName}", "coopwheel");

        var home = new Vector3(-40f, 0.05f, 40f);
        await Place(home, 0f, 10);
        var session = CoopSession.Make(P);
        session.GuestSavePath = "user://test_coop/guest_wheel.json";
        AddChild(session);
        session.JoinNow();
        await Frames(5);
        var p2 = session.P2; var ci = session.Interact; var rig = session.Rig;
        await PlaceBoth(home, home + new Vector3(2f, 0f, 0f), home + new Vector3(1f, 0f, -6f));
        await Frames(3);

        // 1. a tap only shows the HUD; held, the wheel opens; the look stick points instead of turning the view
        ci.ScriptedHold[1] = true;
        await Frames(6);   // 0.1 s
        bool tapOnly = !ci.IsOpen(1) && !p2.CoopWheelOpen;
        await Frames(14);
        bool opened = ci.IsOpen(1) && p2.CoopWheelOpen && ci.WheelShown(1);
        float yawB = rig.YawB;
        Input.ActionPress(CoopInput.Act(1, InputActions.LookRight), 1f);
        await Frames(12);
        var aimed = p2.CoopWheelAim;
        var hov = ci.Hovered(1);
        bool viewStill = Mathf.Abs(Mathf.AngleDifference(yawB, rig.YawB)) < 0.01f;
        Input.ActionRelease(CoopInput.Act(1, InputActions.LookRight));
        Check(tapOnly && opened && aimed.X > 0.9f && hov != null && hov.Id == calls[CoopInteract.Wedge(Vector2.Right, calls.Length)].Id && viewStill,
            "coopwheel a tap of the co-op HUD button only shows the HUD; held a quarter second, that player's wheel opens; their look stick points at a wedge and the view does not turn",
            $"tap={tapOnly} open={opened} aim={aimed} hover={hov?.Id} yaw {yawB:0.00}->{rig.YawB:0.00}", "coopwheel");

        // 2. letting go picks; a page wedge swaps its ring in; Revive me is grey while standing
        int Idx(string id) => System.Array.FindIndex(calls, c => c.Id == id);
        Vector2 Dir(int i, int n) { float a = i * Mathf.Tau / n; return new Vector2(Mathf.Sin(a), -Mathf.Cos(a)); }
        p2.CoopWheelAim = Dir(Idx("wait"), calls.Length);
        await Frames(3);
        ci.ScriptedHold[1] = false;
        await Frames(3);
        string waitLine = ci.LineOf(1);
        bool waitPicked = ci.LastPick(1) == "wait" && CoopInteract.Find("wait").Lines.Contains(waitLine) && !ci.IsOpen(1) && !p2.CoopWheelOpen;
        int picks = ci.Picks;
        ci.ScriptedHold[1] = true; await Frames(20);
        p2.CoopWheelAim = Dir(Idx("revive"), calls.Length); await Frames(3);
        ci.ScriptedHold[1] = false; await Frames(3);
        bool reviveGrey = ci.Picks == picks && !ci.Usable(1, CoopInteract.Find("revive"));
        ci.ScriptedHold[1] = true; await Frames(20);
        p2.CoopWheelAim = Dir(Idx("emotes"), calls.Length);
        await Frames(25);
        bool page = ci.PageOf(1) == "emotes";
        int wv = System.Array.FindIndex(emotes, e => e.Id == "wave");
        p2.CoopWheelAim = Dir(wv, emotes.Length); await Frames(3);
        ci.ScriptedHold[1] = false; await Frames(3);
        bool waved = ci.EmoteOf(1) == "wave";
        Check(waitPicked && reviveGrey && page && waved,
            "coopwheel letting go picks the lit wedge (Wait: a caption over player 2); Revive me cannot be picked while standing; resting on Emotes swaps in the emote ring and Wave plays",
            $"wait={waitPicked} line='{waitLine}' reviveGrey={reviveGrey} page={page} wave={ci.EmoteOf(1)}", "coopwheel");

        // 3. an emote is posed on the body, the weapon is put away, and moving ends it
        await Frames(40);
        await PlaceBoth(home, home + new Vector3(2f, 0f, 0f), home + new Vector3(1f, 0f, -6f));
        ci.Choose(0, "cheer");
        await Frames(20);
        bool posed = P.Rig?.Pose == "emote-cheer" && P.Gear != null && P.Gear.Stowed;
        Input.ActionPress(InputActions.MoveForward, 1f);
        await Frames(30);
        Input.ActionRelease(InputActions.MoveForward);
        await Frames(4);
        bool ended = ci.EmoteOf(0) == "" && P.Rig?.Pose != "emote-cheer" && !(P.Gear?.Stowed ?? true);
        Check(posed && ended, "coopwheel an emote poses the body (Cheer: both arms up), the weapon is put away, and moving ends it",
            $"posed={posed} pose={P.Rig?.Pose} ended={ended} stowed={P.Gear?.Stowed}", "coopwheel");

        // 4. in a fight, emotes wait; calls still work
        P.CombatOverride = () => true;
        ci.Choose(0, "bow");
        await Frames(2);
        bool blocked = ci.EmoteOf(0) == "" && ci.LineOf(0) == CoopInteract.U("blocked_fight", "?");
        ci.Choose(0, "tandem_now");
        await Frames(2);
        bool callInFight = ci.LastPick(0) == "tandem_now" && CoopInteract.Find("tandem_now").Lines.Contains(ci.LineOf(0))
                           && p2.GetChildren().OfType<Node3D>().Any(n => n.Name.ToString().StartsWith("CoopBeacon"));
        P.CombatOverride = null;
        Check(blocked && callInFight, "coopwheel in a fight emotes wait (\"Emotes wait until the fight is over.\") but calls still work: Tandem now rings player 2",
            $"blocked={blocked} line='{ci.LineOf(0)}' tandem={callInFight}", "coopwheel");

        // 5. Mark snaps to a foe in front and follows it; else it marks the ground
        await PlaceBoth(home, home + new Vector3(2f, 0f, 0f), home + new Vector3(0f, 0f, -8f));
        var foe = EnemyAI.Spawn(_main, "thrall_pack", home + new Vector3(0.6f, 0f, -9f), 0f);
        await Frames(3);
        foe.Freeze_(true);
        rig.YawA = 0f; await Frames(3);
        ci.Choose(0, "ping");
        await Frames(2);
        bool foeMarked = foe.GetChildren().Any(n => n.Name.ToString().StartsWith("CoopMarker")) && CoopInteract.Find("ping").ByWhat["foe"].Contains(ci.LineOf(0));
        foe.QueueFree(); await Frames(2);
        rig.YawA = Mathf.Pi; await Frames(3);
        int before = ci.Markers.Count();
        ci.Choose(0, "ping");
        await Frames(2);
        var ground = ci.Markers.LastOrDefault();
        bool groundMarked = ci.Markers.Count() > before - 1 && ground != null && ground.GetParent() != foe && ground.GlobalPosition.Y < home.Y + 1f && ground.GlobalPosition.Z > home.Z;
        Check(foeMarked && groundMarked, "coopwheel Mark puts a seat-coloured diamond on the foe in front (and follows it), or a ring and beam on the ground ahead, with the fitting caption",
            $"foe={foeMarked} ground={groundMarked} at={ground?.GlobalPosition}", "coopwheel");

        // 6. a paired emote: the ask waits; the partner joins with Use; they step to arm's length and face each other
        rig.YawA = 0f;
        await PlaceBoth(home, home + new Vector3(2.4f, 0f, 0f), home + new Vector3(1f, 0f, -6f));
        await Frames(10);
        ci.Choose(0, "high_five");
        await Frames(3);
        var hf = CoopInteract.Find("high_five");
        bool asked = ci.OfferOf(0) == "high_five" && ci.LineOf(0).Contains(hf.Ask) && ci.LineOf(0).Contains(hf.Prompt);
        int pairs = ci.PairsPlayed;
        Input.ActionPress(CoopInput.Act(1, InputActions.Use), 1f);
        await Frames(3);
        Input.ActionRelease(CoopInput.Act(1, InputActions.Use));
        await Frames(15);
        float gap = P.GlobalPosition.DistanceTo(p2.GlobalPosition);
        bool both = ci.EmoteOf(0) == "high_five" && ci.EmoteOf(1) == "high_five" && ci.PairsPlayed == pairs + 1;
        float y1 = P.Rig.GlobalRotation.Y, y2 = p2.Rig.GlobalRotation.Y;
        var f1 = new Vector3(-Mathf.Sin(y1), 0f, -Mathf.Cos(y1)); var to2 = (p2.GlobalPosition - P.GlobalPosition) with { Y = 0f };
        bool facing = f1.Dot(to2.Normalized()) > 0.8f && Mathf.Abs(Mathf.AngleDifference(y1 + Mathf.Pi, y2)) < 0.4f;
        Check(asked && both && Mathf.Abs(gap - 1.05f) < 0.15f && facing,
            "coopwheel High five: player 1's ask hangs over them with \"Join in\" for player 2; player 2 presses Use; both step to arm's length, face each other and slap hands",
            $"asked={asked} line='{ci.LineOf(0).Replace("\n", " / ")}' both={both} gap={gap:0.00} facing={facing} yaw {y1:0.00}/{y2:0.00}", "coopwheel");

        // 7. too far: the ask says so; nobody joins; the left-hanging line plays when it runs out
        await Frames(90);
        await PlaceBoth(home, home + new Vector3(9f, 0f, 0f), home + new Vector3(1f, 0f, -6f));
        ci.Choose(1, "toast");
        await Frames(3);
        var toast = CoopInteract.Find("toast");
        bool farSaid = ci.LineOf(1).Contains(CoopInteract.U("partner_far", "?"));
        await Frames((int)(CoopTuning.PairOfferTime * 60) + 10);
        bool hanging = ci.OfferOf(1) == "" && toast.Hanging.Contains(ci.LineOf(1));
        Check(farSaid && hanging, "coopwheel a paired emote asked from too far says so, and when no one joins in time the left-hanging line plays",
            $"far={farSaid} hanging={hanging} line='{ci.LineOf(1)}'", "coopwheel");

        // 8. both views: shared, the two wheels open to either side; split, each opens in its own player's view
        ci.ScriptedHold[0] = ci.ScriptedHold[1] = true;
        await Frames(20);
        var vp = GetViewport().GetVisibleRect().Size;
        bool sharedSides = !rig.Last.Split ? ci.WheelCentre(0).X < ci.WheelCentre(1).X - 1f : true;
        rig.ForcedReason = "wheel test";
        await PlaceBoth(home + new Vector3(-12f, 0f, 0f), home + new Vector3(12f, 0f, 0f), home + new Vector3(0f, 0f, -6f));
        await Frames(20);
        bool split = rig.Last.Split;
        var cA = rig.CamA.UnprojectPosition(P.GlobalPosition + Vector3.Up * 1.1f);
        bool inViews = ci.WheelShown(0) && ci.WheelShown(1) && ci.WheelCentre(0).X < ci.WheelCentre(1).X && ci.WheelCentre(0).DistanceTo(cA) < 1f + ci.WheelRadius(0) * 3f;
        ci.ScriptedHold[0] = ci.ScriptedHold[1] = false;
        rig.ForcedReason = null;
        await Frames(4);
        Check(sharedSides && split && inViews && !ci.IsOpen(0) && !ci.IsOpen(1),
            "coopwheel both players can hold their wheels at once: on one screen they open to either side, split each opens over its own player, kept on screen",
            $"sharedSides={sharedSides} split={split} c1={ci.WheelCentre(0)} c2={ci.WheelCentre(1)} vp={vp}", "coopwheel");

        // 9. leaving clears it all
        if (session.Joined) { session.RequestLeave(); for (int i = 0; i < 300 && session.Joined; i++) await Frame(); }
        await Frames(3);
        bool clean = session.Interact == null && P.Rig?.PoseOverlay == null && !P.CoopWheelOpen && !(P.Gear?.Stowed ?? false);
        Check(clean, "coopwheel when player 2 leaves, the wheel, its pose layer and its marks go with them", $"clean={clean}", "coopwheel");
        session.QueueFree();
        await Frames(5);
        P.TeleportTo(home, 0f);
        ReleaseAll();
    }
}
