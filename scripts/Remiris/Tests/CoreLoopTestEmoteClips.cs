using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Characters;
using System.Collections.Generic;
using Remiris.Coop;
using Remiris.Core;
using Remiris.Player;

namespace Remiris.Tests;

/// <summary>Co-op Signals emote clips (DRAFT, art thread 12/04): the HR_EM_&lt;id&gt; clips in data/anim/rig_clips.json
/// (vault Claude/art/tools/anim/emote_clips.py), played on the bodies through CoopInteract.ClipPlayer. Tag: emoteclips.</summary>
public partial class CoreLoopTest
{
    static readonly string[] EmoteSolo = { "wave", "bow", "cheer", "laugh", "shrug", "point", "salute", "sit" };
    static readonly string[] EmoteReplies = { "nod", "shake", "hang", "thumb", "after_you", "beckon", "palm" };
    static readonly string[] EmotePairs = { "high_five", "arm_clasp", "embrace", "toast", "back_to_back" };

    async Task EmoteClipTests()
    {
        const string tag = "emoteclips";
        // 1. every emote the wheel can play has its clip; replies move the upper body only; the touch beats line up with the wheel's sounds
        var want = EmoteSolo.Concat(EmoteReplies).Concat(EmotePairs).Concat(EmotePairs.Select(p => p + "_offer")).Append("sit_up").Select(i => "HR_EM_" + i).ToArray();
        var missing = want.Where(n => !HumanRig.HasClip(n)).ToArray();
        int[] legs = { HumanRig.Joint.HipsX, HumanRig.Joint.ThLX, HumanRig.Joint.ThRX, HumanRig.Joint.ThLZ, HumanRig.Joint.ThRZ, HumanRig.Joint.KnL, HumanRig.Joint.KnR, HumanRig.Joint.HipDrop };
        var leggy = EmoteReplies.Where(r => HumanRig.Clips.TryGetValue("HR_EM_" + r, out var c) && (!c.Upper || c.V.Any(v => legs.Any(j => !float.IsNaN(v[j]))))).ToArray();
        var clips = HumanRig.Clips;
        bool beats = clips.TryGetValue("HR_EM_high_five", out var hf) && Mathf.IsEqualApprox(hf.Events.GetValueOrDefault("hands_meet"), 0.38f)
                     && clips.TryGetValue("HR_EM_toast", out var to) && Mathf.IsEqualApprox(to.Events.GetValueOrDefault("clink"), 0.55f);
        Check(missing.Length == 0 && leggy.Length == 0 && beats,
            $"emoteclips all {want.Length} co-op emote clips are in the body's clip set (8 emotes, sit up, 7 replies, 5 paired emotes and their asks); replies move the upper body only; the high five meets at 0.38 s and the toast clinks at 0.55 s, as the wheel's sounds do",
            $"missing={string.Join(",", missing)} leggy={string.Join(",", leggy)} beats={beats}", tag);

        // 2. sitting: down to the ground in a second, then it rests in a loop (never freezes on its last key)
        clips.TryGetValue("HR_EM_sit", out var sit);
        float u8 = sit == null ? -1f : HumanRig.EmoteU(sit, 8f), u30 = sit == null ? -1f : HumanRig.EmoteU(sit, 30f);
        float yDown = sit == null ? 0f : HumanRig.RootYAt(sit, HumanRig.EmoteU(sit, 1.2f));
        Check(sit != null && u8 >= 1f && u8 <= sit.End && u30 >= 1f && u30 <= sit.End && Mathf.Abs(yDown + 0.78f) < 0.02f,
            "emoteclips Sit lowers the body 0.78 m in one second, then loops its rest (looks round, draws a knee up) for as long as the player sits",
            $"u(8s)={u8:0.00} u(30s)={u30:0.00} y(1.2s)={yDown:0.00}", tag);

        // 3. live: Wave plays its clip on the body; a reply (Yes) nods with the upper body; High five plays on both bodies
        var home = new Vector3(-40f, 0.05f, 40f);
        await Place(home, 0f, 10);
        var session = CoopSession.Make(P);
        session.GuestSavePath = "user://test_coop/guest_emoteclips.json";
        AddChild(session);
        session.JoinNow();
        await Frames(5);
        var p2 = session.P2; var ci = session.Interact;
        CoopInteract.ClipPlayer = CoopInteract.RealClips;
        await PlaceBoth(home, home + new Vector3(2f, 0f, 0f), home + new Vector3(1f, 0f, -6f));
        await Frames(10);
        ci.Choose(0, "wave");
        await Frames(30);
        string waveClip = P.Rig.Clip; float waveArm = P.Rig.Target(HumanRig.Joint.ShRX);
        await Frames(150);
        ci.Choose(0, "sit");
        await Frames(90);
        string sitClip = P.Rig.Clip; float sitY = P.Rig.RootPosTarget.Y;
        Input.ActionPress(InputActions.MoveForward, 1f); await Frames(20); Input.ActionRelease(InputActions.MoveForward);
        await Frames(20);
        await PlaceBoth(home, home + new Vector3(2f, 0f, 0f), home + new Vector3(1f, 0f, -6f));
        await Frames(10);
        ci.Choose(1, "yes");
        float nodHead = 0f; string nodClip = "";
        for (int i = 0; i < 30; i++) { await Frames(1); if (p2.Rig.Clip == "HR_EM_nod") { nodClip = p2.Rig.Clip; nodHead = Mathf.Max(nodHead, p2.Rig.Target(HumanRig.Joint.HeadX)); } }
        Check(waveClip == "HR_EM_wave" && waveArm > 2f && sitClip == "HR_EM_sit" && sitY < -0.7f && nodClip == "HR_EM_nod" && nodHead > 0.2f,
            "emoteclips on the bodies: Wave plays HR_EM_wave (the hand up), Sit lowers the body to the ground, and a Yes reply nods (HR_EM_nod, upper body)",
            $"wave={waveClip} arm={waveArm:0.00} sit={sitClip} y={sitY:0.00} nod={nodClip} head={nodHead:0.00}", tag);

        await Frames(90);
        await PlaceBoth(home, home + new Vector3(2.4f, 0f, 0f), home + new Vector3(1f, 0f, -6f));
        await Frames(10);
        ci.Choose(0, "high_five");
        await Frames(10);
        string offerClip = P.Rig.Clip;
        Input.ActionPress(CoopInput.Act(1, InputActions.Use), 1f); await Frames(3); Input.ActionRelease(CoopInput.Act(1, InputActions.Use));
        float arm1 = 0f, arm2 = 0f; string c1 = "", c2 = "";
        for (int i = 0; i < 30; i++)
        {
            await Frames(1);
            if (P.Rig.Clip == "HR_EM_high_five") { c1 = P.Rig.Clip; arm1 = Mathf.Max(arm1, P.Rig.Target(HumanRig.Joint.ShRX)); }
            if (p2.Rig.Clip == "HR_EM_high_five") { c2 = p2.Rig.Clip; arm2 = Mathf.Max(arm2, p2.Rig.Target(HumanRig.Joint.ShRX)); }
        }
        Check(offerClip == "HR_EM_high_five_offer" && c1 == c2 && c1 == "HR_EM_high_five" && arm1 > 2.5f && arm2 > 2.5f,
            "emoteclips High five: the ask holds HR_EM_high_five_offer, then both bodies play HR_EM_high_five and reach up to slap hands",
            $"offer={offerClip} p1={c1} {arm1:0.00} p2={c2} {arm2:0.00}", tag);

        if (session.Joined) { session.RequestLeave(); for (int i = 0; i < 300 && session.Joined; i++) await Frame(); }
        session.QueueFree();
        await Frames(5);
        P.TeleportTo(home, 0f);
        ReleaseAll();
    }
}
