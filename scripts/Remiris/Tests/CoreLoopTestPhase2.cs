using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>Plan phase 2 (12/09): saves and settings. Tag: phase2.</summary>
public partial class CoreLoopTest
{
    async Task Phase2SaveTests()
    {
        // every player action in project.godot can be rebound in Settings (dev and menu-only ui_ actions aside)
        var actions = InputMap.GetActions().Select(a => a.ToString()).Where(a => !a.StartsWith("ui_") && !a.StartsWith(Remiris.Coop.CoopInput.P2Prefix)).ToList();
        var table = InputBindings.Table.Select(t => t.Action).ToHashSet();
        var unlisted = actions.Where(a => !table.Contains(a)).ToList();
        bool rebind = unlisted.Count == 0;

        // the campaign's chapters save by hand into a slot (they only auto saved at a chapter's start)
        var flags0 = StoryFlags.All.ToList(); var home = P.GlobalPosition; bool child0 = P.ChildMode;
        string slot = "slot3";
        var had = SaveSystem.Read(slot);
        var c = Campaign.Begin(GetTree().CurrentScene, P, "lockdown");
        for (int i = 0; i < 30 && c.Chapter == ""; i++) await Frames(2);
        bool here = SaveSystem.CampaignHere() == c && SaveSystem.WhyNotHere() == SaveRules.Ok;
        string why = SaveSystem.SaveHere(slot);
        var s = SaveSystem.Read(slot);
        bool saved = why == "" && s != null && s.Phase == "campaign" && s.Checkpoint == c.Chapter && s.Slot == slot;
        bool noCheckpoint = SaveSystem.SaveHere(SaveSystem.Checkpoint) != "";
        c.Shutdown(); await Frames(3);
        if (had == null) SaveSystem.Delete(slot);
        StoryFlags.Load(flags0); P.Movement.Teleport(home, 0f);
        if (P.ChildMode != child0) P.SetChildMode(child0);
        bool gone = SaveSystem.CampaignHere() == null;
        // the Controls tab runs ~4000 px; the last rebind row must scroll into view
        var sm = P.SettingsUi; bool reach = false; string ext = "";
        if (sm != null)
        {
            sm.Open(); sm.ShowTab(0); await Frames(3);
            sm.ScrollPage(100000); await Frames(3);
            var e = sm.PageExtent(); ext = $"{e.content:0}/{e.view:0}";
            var last = sm.RebindButtons.Values.LastOrDefault();
            var view = ((Control)last?.GetParent()?.GetParent()?.GetParent())?.GetGlobalRect() ?? new Rect2();
            reach = last != null && e.content > e.view && view.Encloses(last.GetGlobalRect());
            sm.ScrollPage(0); sm.Close(); await Frames(2);
        }
        rebind &= reach;
        Check(rebind && here && saved && noCheckpoint && gone,
            "phase2 saves and settings: every player action can be rebound in Settings (the talk ring's too); a campaign chapter saves by hand into a slot, never into the checkpoint slot",
            $"reach={reach} ({ext}) unlisted=[{string.Join(",", unlisted)}] here={here} why='{why}' saved={saved} ({s?.Phase}/{s?.Checkpoint}) noCheckpoint={noCheckpoint} gone={gone}", "phase2");
    }

    /// <summary>Oriid 12/09: the Festival is played alone; player 2 joins from Lockdown on, as their own character (a child while
    /// player 1 is one).</summary>
    async Task Phase2CoopLockdownTests()
    {
        if (P == null) return;
        var flags0 = StoryFlags.All.ToList(); var home = P.GlobalPosition; bool child0 = P.ChildMode;
        var c = Campaign.Begin(GetTree().CurrentScene, P, "lockdown");
        for (int i = 0; i < 30 && c.Chapter == ""; i++) await Frames(2);
        for (int i = 0; i < 20 && LockdownDay1.Instance is { } ld && ld.Phase < LockdownDay1.DayPhase.Morning; i++) { ld.Choose(0); await Frames(3); }   // past the horn's card into the morning
        bool kid = P.ChildMode, notFestival = !Remiris.Coop.CoopSession.InFestival();
        var session = Remiris.Coop.CoopSession.Make(P);
        session.GuestSavePath = "user://test_coop/guest_phase2.json";
        AddChild(session);
        session.RequestJoin();
        for (int i = 0; i < 20 && !session.Joined; i++) await Frames(2);
        bool joined = session.Joined;
        bool p2Kid = joined && session.P2.ChildMode;
        P.SetChildMode(false); await Frames(3);   // the time skip grows player 1: seat 2 follows
        bool grown = joined && !session.P2.ChildMode;
        string refusal = session.LastRefusal;
        if (session.Joined) { session.RequestLeave(); for (int i = 0; i < 20 && session.Joined; i++) await Frames(2); }
        session.QueueFree();
        c.Shutdown(); await Frames(3);
        StoryFlags.Load(flags0); P.Movement.Teleport(home, 0f);
        if (P.ChildMode != child0) P.SetChildMode(child0);
        Check(kid && notFestival && joined && p2Kid && grown,
            "phase2 co-op (Oriid 12/09): player 2 can join at Lockdown, after the Festival, as their own character; seat 2 is a child while player 1 is and grows up with them",
            $"kid={kid} notFestival={notFestival} joined={joined} (refusal '{refusal}') p2Kid={p2Kid} grown={grown}", "phase2");
    }
}
