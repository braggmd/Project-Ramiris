using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Story;
using DayPhase = Remiris.Story.LockdownDay1.DayPhase;

namespace Remiris.Tests;

/// <summary>Lockdown, Day 1 scaffold (Oriid OK'd placeholders 12/01). Tag: lockdown.</summary>
public partial class CoreLoopTest
{
    async Task LockdownTests()
    {
        ReleaseAll();
        var home = P.GlobalPosition;
        StoryFlags.Set("fest.brin");
        var ld = LockdownDay1.Begin(GetTree().CurrentScene, P);
        await Frames(3);
        bool wake = ld.Phase == DayPhase.Wake && ld.CardOpen && ld.CardTitle == LockdownDay1.Title && P.ChildMode && P.CutsceneLock
                    && StoryFlags.Has(LockdownDay1.FlagStarted);
        ld.Choose(0); await Frames(2);
        bool notice = ld.Phase == DayPhase.Notice && ld.CardBody.Contains("seven cells");
        ld.Choose(0); await Frames(2);
        bool morning = ld.Phase == DayPhase.Morning && !ld.CardOpen && !P.CutsceneLock
                       && ld.Doors["brin"].Visible && ld.Doors["pell"].Visible && ld.Doors["rook"].Visible && !ld.Doors["tovik"].Visible;
        Check(wake && notice && morning, "lockdown day 1 opens on the infirmary wake card, then the horn and the Citadel notice, then free roam with three visible doors and no nomad",
            $"wake={wake} notice={notice} morning={morning} phase={ld.Phase}", "lockdown");

        ld.Interact("brin");
        bool noOfferMorning = ld.CardOpen && !ld.CardOptions.Any(o => o.StartsWith("Accept")) && ld.CardBody.Contains("remember you from the Festival");
        ld.ChooseLabel("Spend"); await Frames(2);
        bool spent = ld.Phase == DayPhase.Midday && StoryFlags.Has(LockdownDay1.VisitPrefix + "brin.morning");
        ld.AdvanceWindow();
        ld.Interact("brin");
        bool offer = ld.Phase == DayPhase.Afternoon && ld.CardOptions.Any(o => o.StartsWith("Accept"));
        ld.ChooseLabel("Leave");
        ld.Interact("pell");
        bool pellNoOffer = ld.CardOpen && !ld.CardOptions.Any(o => o.StartsWith("Accept"));
        ld.ChooseLabel("Leave");
        Check(noOfferMorning && spent && offer && pellNoOffer,
            "lockdown offers come only in their window (Brin in the Afternoon, Pell at Sundown); spending a window at a door moves the sun on and records the visit",
            $"morning no offer={noOfferMorning} spent={spent} brin afternoon offer={offer} pell afternoon no offer={pellNoOffer}", "lockdown");

        ld.Interact("tovik");
        bool hiddenByDay = !ld.CardOpen;
        ld.AdvanceWindow(); ld.AdvanceWindow();
        bool night = ld.Phase == DayPhase.Night && ld.Doors["tovik"].Visible;
        if (P.Movement.IsCrouching) { await Tap(InputActions.Duck); await Frames(10); }
        ld.Interact("tovik");
        bool needsCrouch = !ld.CardOpen;
        await Tap(InputActions.Duck); await Frames(15);
        ld.Interact("tovik");
        bool crouched = P.Movement.IsCrouching && ld.CardOpen && ld.CardOptions.Any(o => o.StartsWith("Leave the cells"));
        ld.ChooseLabel("Not tonight");
        if (P.Movement.IsCrouching) { await Tap(InputActions.Duck); await Frames(10); }
        Check(hiddenByDay && night && needsCrouch && crouched, "lockdown the nomad is night-only with no marker, and only answers a crouched approach",
            $"hidden by day={hiddenByDay} night shows him={night} standing refused={needsCrouch} crouched card={crouched}", "lockdown");

        ld.Interact("shelter");
        ld.ChooseLabel("Sleep"); await Frames(2);
        bool slept = ld.Phase == DayPhase.Ended && ld.Outcome == LockdownDay1.FlagNone && StoryFlags.Has(LockdownDay1.FlagNone)
                     && StoryFlags.Has(LockdownDay1.FlagEnded) && !StoryFlags.Has(LockdownDay1.FlagNomad) && StoryFlags.Has("fest.brin");
        ld.CloseCard();
        Check(slept, "lockdown sleeping in the Ring shelter ends the day with household.none and leaves the Festival flags alone",
            $"phase={ld.Phase} outcome={ld.Outcome} fest.brin kept={StoryFlags.Has("fest.brin")}", "lockdown");

        ld.Restart(); ld.Choose(0); ld.Choose(0);
        bool cleared = !StoryFlags.Has(LockdownDay1.FlagNone) && !StoryFlags.Has(LockdownDay1.FlagEnded) && ld.Phase == DayPhase.Morning;
        ld.AdvanceWindow(); ld.AdvanceWindow(); ld.AdvanceWindow();
        ld.Interact("pell");
        ld.ChooseLabel("Accept"); await Frames(2);
        int households = LockdownDay1.Parents.Count(p => StoryFlags.Has(p.Flag)) + (StoryFlags.Has(LockdownDay1.FlagNone) ? 1 : 0);
        bool pell = ld.Outcome == "household.pell" && StoryFlags.Has("household.pell") && households == 1 && ld.Phase == DayPhase.Ended;
        ld.Interact("rook");
        bool locked = !ld.CardOpen || ld.CardTitle == "The lockdown period ends";
        Check(cleared && pell && locked, "lockdown committing to a household sets exactly one household flag and ends the lockdown; restarting clears it",
            $"restart cleared={cleared} outcome={ld.Outcome} household flags={households} ended locks doors={locked}", "lockdown");

        ld.QueueFree();
        await Frames(2);
        StoryFlags.ClearPrefix("household."); StoryFlags.ClearPrefix("lockdown."); StoryFlags.Clear("fest.brin");
        P.SetChildMode(false); P.CutsceneLock = false;
        P.Movement.Teleport(home, 0f);
        await Frames(5);
    }
}
