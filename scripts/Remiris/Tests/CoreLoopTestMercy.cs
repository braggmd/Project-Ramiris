using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;

namespace Remiris.Tests;

/// <summary>PROPOSED Festival public spare. Tag: mercy.</summary>
public partial class CoreLoopTest
{
    async Task MercyTests()
    {
        PublicSpareBeat.EnsureInputs();
        PublicSpareLines.Reset();
        var priorFlags = StoryFlags.All.ToList();
        var priorAt = P.GlobalPosition;
        float priorYaw = P.Rotation.Y;
        bool priorPickups = P.PickupsLocked;
        bool priorCutscene = P.CutsceneLock;
        StoryFlags.Clear();
        SeedKept("11100");
        string spareKept = "", killKept = "", walkKept = "";
        var signRoot = GetTree().CurrentScene.GetNodeOrNull("Signs");
        bool ownSigns = signRoot == null;
        if (ownSigns) { signRoot = new Node3D { Name = "Signs" }; GetTree().CurrentScene.AddChild(signRoot); }
        var fakeSign = new Label3D { Name = "Checkpoint_SpareTestSign", Text = "PROPOSED CHECKPOINT" };
        var otherSign = new Label3D { Name = "Sign_SpareTestOther", Text = "DUSTVEIL" };
        signRoot.AddChild(fakeSign); signRoot.AddChild(otherSign);
        var beat = await Arm(true, null);
        bool tune = Mathf.IsEqualApprox(beat.VolumeRadiusM, 7f) && Mathf.IsEqualApprox(beat.ChoiceRadiusM, 3f)
                    && Mathf.IsEqualApprox(beat.ArmDelayS, 1f) && Mathf.IsEqualApprox(beat.WitnessRadiusM, 10f)
                    && Mathf.IsEqualApprox(beat.LeaveHysteresisM, 1.5f)
                    && beat.DownedAt.DistanceTo(PublicSpareBeat.DownedSpotGuess) < 0.02f
                    && Mathf.IsEqualApprox(PublicSpareBeat.DownedSpotGuess.X, (-26.5f + -39.6f) * 0.5f)
                    && Mathf.IsEqualApprox(PublicSpareBeat.DownedSpotGuess.Z, (15f + -14.3f) * 0.5f)
                    && beat.fsp_variant == "A" && PublicSpareLines.Current == "A";
        Check(tune, "mercy tunables are the CP1-CP2 midpoint, 7 m volume, 3 m choice, 1 s arm, 10 m witness",
            $"at={beat.DownedAt} vol={beat.VolumeRadiusM} choice={beat.ChoiceRadiusM} arm={beat.ArmDelayS} witness={beat.WitnessRadiusM} hyst={beat.LeaveHysteresisM} variant={beat.fsp_variant}", "mercy");

        await Inside(beat, 2f);
        beat.Tick(0.2f);
        bool prompt = beat.PromptText.Contains("Spare") && beat.PromptText.Contains("Finish") && beat.PromptText.Contains("Walk away") && !beat.PromptText.Contains("Kill");
        string yKey = PublicSpareBeat.KeyName(InputActions.Spare), kKey = PublicSpareBeat.KeyName(InputActions.MercyKill);
        bool keys = yKey == "Y" && kKey == "K" && beat.PromptText.Contains("[Y] Spare") && beat.PromptText.Contains("[K] Finish")
                    && beat.GetNodeOrNull<Label3D>("DownedRunner/SpareChoices")?.Text == "[Y] Spare\n[K] Finish";
        Check(keys, "mercy the spare prompt shows its keys from the input map: [Y] Spare, [K] Finish (on the 3D prompt and the flat read)",
            $"spare key='{yKey}' finish key='{kKey}' prompt='{beat.PromptText.Replace("\n", " | ")}'", "mercy");
        bool signsHidden = fakeSign.Visible == false && beat.HiddenSigns >= 1 && otherSign.Visible;
        var hold = beat.Runner.GlobalPosition;
        beat.Tick(0.05f);
        bool still = beat.Runner.GlobalPosition.DistanceTo(hold) < 0.05f && beat.Runner.Downed && !beat.Runner.Fallen
                     && beat.Alarms == 0 && beat.Runner.GetType() != typeof(EnemyAI) && beat.Witness != null && !beat.Witness.Fallen && !beat.Witness.Downed;
        Check(still, "mercy the downed runner holds the cultist pose, does not attack, flee, or alarm, and is not dead",
            $"downed={beat.Runner.Downed} fallen={beat.Runner.Fallen} moved={beat.Runner.GlobalPosition.DistanceTo(hold):0.00} alarms={beat.Alarms}", "mercy");

        Input.ActionPress(InputActions.Spare);
        beat.Tick(1.2f);
        bool early = !StoryFlags.Has(PublicSpareBeat.FlagPublic);
        Input.ActionRelease(InputActions.Spare);
        beat.Tick(0.05f);
        Input.ActionPress(InputActions.Spare);
        beat.Tick(0.05f);
        Input.ActionRelease(InputActions.Spare);
        for (int i = 0; i < 8 && beat.Choice == "spare" && beat.Heard.Count < 4; i++) beat.Tick(PublicSpareBeat.LineSeconds);
        beat.Tick(PublicSpareBeat.LineSeconds);
        beat.Tick(2f);
        bool spared = StoryFlags.Has(PublicSpareBeat.FlagPublic) && !StoryFlags.Has(PublicSpareBeat.FlagDenied)
                      && StoryFlags.Has(PublicSpareBeat.Ledger) && early
                      && beat.Heard.Contains("FSP_A_RUNNER_DOWN") && beat.Heard.Contains("FSP_A_CLOSE_SPARE")
                      && beat.Heard.Contains("FSP_A_CARRIED") && beat.Heard.Contains("FSP_A_RUNNER_LEAVE")
                      && beat.Runner.GlobalPosition.DistanceTo(hold) > 0.5f
                      && beat.Runner.GlobalPosition.DistanceTo(hold) < PublicSpareBeat.LimpSpeed * 3f
                      && prompt;
        Check(spared, "mercy spare writes fest.mercy.public and the cult-runner ledger, then he limps out",
            $"earlyBlocked={early} flags={string.Join(",", StoryFlags.All)} heard={string.Join(",", beat.Heard)} moved={beat.Runner.GlobalPosition.DistanceTo(hold):0.00}", "mercy");
        bool signsBack = fakeSign.Visible && otherSign.Visible && beat.HiddenSigns == 0;
        Check(signsHidden && signsBack, "mercy while the spare prompt is up the debug Checkpoint_* signs are hidden (other signs stay); they come back when it closes",
            $"hidden while up={signsHidden} back after={signsBack} other sign visible={otherSign.Visible}", "mercy");
        fakeSign.QueueFree(); otherSign.QueueFree();
        if (ownSigns) signRoot.QueueFree();

        Input.ActionPress(InputActions.MercyKill);
        beat.Tick(0.2f);
        Input.ActionRelease(InputActions.MercyKill);
        bool sticky = StoryFlags.Has(PublicSpareBeat.FlagPublic) && !StoryFlags.Has(PublicSpareBeat.FlagDenied);
        var again = await Arm(true, null);
        bool closed = again.Resolved && again.PromptText == "" && sticky;
        again.QueueFree();
        Check(closed, "mercy the two flags are exclusive and sticky, and a second beat does not re-arm",
            $"sticky={sticky} resolved={again.Resolved} prompt='{again.PromptText}'", "mercy");
        spareKept = KeptSnap();

        StoryFlags.Clear();
        SeedKept("00011");
        var kill = await Arm(true, null);
        await Inside(kill, 2f);
        kill.Tick(1.1f);
        var body = kill.Runner.GlobalPosition;
        Input.ActionPress(InputActions.MercyKill);
        kill.Tick(0.05f);
        Input.ActionRelease(InputActions.MercyKill);
        for (int i = 0; i < 6; i++) kill.Tick(PublicSpareBeat.LineSeconds);
        bool killed = StoryFlags.Has(PublicSpareBeat.FlagDenied) && !StoryFlags.Has(PublicSpareBeat.FlagPublic)
                      && !StoryFlags.Has(PublicSpareBeat.Ledger)
                      && kill.Heard.Contains("FSP_A_DENIED_CLOSE") && !kill.Heard.Contains("FSP_A_RUNNER_LEAVE")
                      && kill.Runner.GlobalPosition.DistanceTo(body) < 0.05f;
        Check(killed, "mercy finish writes fest.mercy.denied, the body stays, and he gets no leave line",
            $"flags={string.Join(",", StoryFlags.All)} heard={string.Join(",", kill.Heard)}", "mercy");
        killKept = KeptSnap();
        kill.QueueFree();

        StoryFlags.Clear();
        SeedKept("11111");
        var walk = await Arm(true, null);
        await Inside(walk, 2f);
        walk.Tick(0.2f);
        await Inside(walk, 8f);
        walk.Tick(0.2f);
        bool sidestep = !walk.Resolved && !StoryFlags.Has(PublicSpareBeat.FlagPublic);
        await Inside(walk, 10f);
        walk.Tick(0.2f);
        bool walked = walk.Choice == "walk" && walk.Resolved && !StoryFlags.Has(PublicSpareBeat.FlagPublic)
                      && !StoryFlags.Has(PublicSpareBeat.FlagDenied) && !walk.Heard.Contains("FSP_A_CARRIED")
                      && walk.Heard.Contains(PublicSpareLines.IgnoreId) && sidestep;
        Check(walked, "mercy leaving the volume writes nothing, a sidestep inside the hysteresis does not count, and there is no carried rumor",
            $"sidestep={sidestep} choice={walk.Choice} heard={string.Join(",", walk.Heard)}", "mercy");
        walkKept = KeptSnap();
        walk.QueueFree();

        StoryFlags.Clear();
        var far = await Arm(true, PublicSpareBeat.DownedSpotGuess + new Vector3(11f, 0f, 0f));
        await Inside(far, 2f);
        far.Tick(1.2f);
        Input.ActionPress(InputActions.Spare);
        far.Tick(0.05f);
        Input.ActionRelease(InputActions.Spare);
        bool noWitness = !far.WitnessClose() && !StoryFlags.Has(PublicSpareBeat.FlagPublic) && !StoryFlags.Has(PublicSpareBeat.FlagDenied) && !far.Resolved;
        Check(noWitness, "mercy no witness inside 10 m writes neither flag",
            $"close={far.WitnessClose()} flags={string.Join(",", StoryFlags.All)}", "mercy");
        far.QueueFree();

        StoryFlags.Clear();
        var wide = await Arm(true, null);
        await Inside(wide, 5f);
        wide.Tick(1.2f);
        Input.ActionPress(InputActions.Spare);
        wide.Tick(0.05f);
        Input.ActionRelease(InputActions.Spare);
        bool tooFar = wide.KidDistance() > wide.ChoiceRadiusM && wide.KidDistance() <= wide.VolumeRadiusM
                      && !StoryFlags.Has(PublicSpareBeat.FlagPublic);
        Check(tooFar, "mercy spare does not fire from inside the volume but outside 3 m of the runner",
            $"dist={wide.KidDistance():0.00}", "mercy");
        wide.QueueFree();

        StoryFlags.Clear();
        StoryFlags.Set(PublicSpareBeat.FlagPublic);
        StoryFlags.Set(PublicSpareBeat.Ledger);
        var saved = new SaveData { Flags = StoryFlags.All.ToList() };
        var loaded = SaveData.FromDict(saved.ToDict());
        StoryFlags.Clear();
        StoryFlags.Load(loaded.Flags);
        bool round = StoryFlags.Has(PublicSpareBeat.FlagPublic) && StoryFlags.Has(PublicSpareBeat.Ledger);
        Check(round, "mercy the flags round-trip through StoryFlags and SaveData.Flags",
            $"back={string.Join(",", StoryFlags.All)}", "mercy");

        StoryFlags.Clear();
        var rearm = await Arm(true, null);
        await Inside(rearm, 2f);
        rearm.Tick(0.2f);
        bool armed = !rearm.Resolved && rearm.PromptText != "";
        StoryFlags.Load(new[] { PublicSpareBeat.FlagPublic });
        rearm.SyncFromFlags();
        Input.ActionPress(InputActions.MercyKill);
        rearm.Tick(0.2f);
        Input.ActionRelease(InputActions.MercyKill);
        bool noRearm = armed && rearm.Resolved && rearm.PromptText == "" && !StoryFlags.Has(PublicSpareBeat.FlagDenied);
        Check(noRearm, "mercy a load that already has fest.mercy.public does not re-arm the beat",
            $"wasArmed={armed} resolved={rearm.Resolved} prompt='{rearm.PromptText}' denied={StoryFlags.Has(PublicSpareBeat.FlagDenied)}", "mercy");
        rearm.QueueFree();

        StoryFlags.Clear();
        StoryFlags.Set(PublicSpareBeat.FlagPublic);
        StoryFlags.Set(PublicSpareBeat.Ledger);
        var prev = PrologueDirector.Instance;
        var pd = new PrologueDirector { Name = "MercyFestival", DebugFestivalOnly = true };
        AddChild(pd);
        await Frames(2);
        pd.DebugBeginFestival(P);
        await Frames(2);
        bool cleared = !StoryFlags.Has(PublicSpareBeat.FlagPublic) && StoryFlags.Has(PublicSpareBeat.Ledger);
        var restore = new SaveData { Flags = new List<string> { PublicSpareBeat.FlagPublic } };
        StoryFlags.Load(SaveData.FromDict(restore.ToDict()).Flags);
        bool restored = cleared && StoryFlags.Has(PublicSpareBeat.FlagPublic);
        pd.QueueFree();
        await Frames(2);
        PrologueDirector.DebugKeep(prev);
        P.PickupsLocked = false;
        Check(restored, "mercy BeginFestival clears fest.* and a later load restores the save",
            $"cleared={cleared} restored={StoryFlags.Has(PublicSpareBeat.FlagPublic)} ledgerKept={StoryFlags.Has(PublicSpareBeat.Ledger)}", "mercy");

        bool untouched = spareKept == "11100" && killKept == "00011" && walkKept == "11111";
        Check(untouched, "mercy spare, finish, and walk-away leave fest.rook, fest.brin, fest.pell, fest.tovik, and festival_attack_seen unchanged",
            $"spare={spareKept} want=11100 finish={killKept} want=00011 walk={walkKept} want=11111 order=rook,brin,pell,tovik,festival_attack_seen", "mercy");
        PublicSpareLines.DevVariants = false;
        bool cBlocked = !PublicSpareLines.TrySet("C1") && PublicSpareLines.Current == "A";
        PublicSpareLines.DevVariants = true;
        bool cOk = PublicSpareLines.TrySet("C1") && PublicSpareLines.Text("FSP_C1_RUNNER_LEAVE").Length == 0;
        PublicSpareLines.TrySet("A");
        Check(cBlocked && cOk, "mercy C variants stay dev-only and a C leave line is empty",
            $"cBlocked={cBlocked} cLeaveEmpty={cOk}", "mercy");

        beat.QueueFree();
        StoryFlags.Load(priorFlags);
        P.Movement.Teleport(priorAt, priorYaw);
        P.PickupsLocked = priorPickups;
        P.CutsceneLock = priorCutscene;
        PublicSpareLines.Reset();
        ReleaseAll();
        Input.ActionRelease(InputActions.Spare);
        Input.ActionRelease(InputActions.MercyKill);
    }

    static readonly string[] KeptFlags = { "fest.rook", "fest.brin", "fest.pell", "fest.tovik", StoryFlags.FestivalAttackSeen };

    void SeedKept(string pattern)
    {
        for (int i = 0; i < KeptFlags.Length; i++)
            if (pattern[i] == '1') StoryFlags.Set(KeptFlags[i]);
    }

    string KeptSnap()
    {
        var s = new char[KeptFlags.Length];
        for (int i = 0; i < KeptFlags.Length; i++) s[i] = StoryFlags.Has(KeptFlags[i]) ? '1' : '0';
        return new string(s);
    }

    async Task<PublicSpareBeat> Arm(bool witness, Vector3? witnessAt)
    {
        var beat = new PublicSpareBeat { Name = "SpareTest", Manual = true, SkipAuto = true };
        beat.Bind(P);
        AddChild(beat);
        beat.Build(witness, witnessAt);
        await Frames(2);
        return beat;
    }

    async Task Inside(PublicSpareBeat beat, float metres)
    {
        P.Movement.Teleport(beat.DownedAt + new Vector3(0f, 0.05f, metres), 0f);
        await Frames(2);
    }
}
