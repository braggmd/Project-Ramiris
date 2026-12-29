using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>Body feel (12/16, Oriid 12/13: "player model clunky/janky") [DRAFT - Claude]. A jank meter: the test drives the
/// player through ordinary moves and reads the drawn skeleton every frame. Per move it reports how fast a planted foot
/// slides over the ground (m/s, and as a share of the body's speed), the biggest one-frame joint jump, root pops, how deep
/// the hips sink, and how hard the weapon hand shakes. The report is written to tests/last_bodyfeel_report.txt.
/// Tag: bodyfeel. BODYDUMP="<move name>" in the environment prints that move frame by frame.</summary>
public partial class CoreLoopTest
{
    sealed class BodySeg
    {
        public string Name = "";
        public int Frames, PlantedFrames, AirFrames;
        public float Speed, SlideSum, SlideMax, JointJump, RootPop, RootTurn, HipMin = 9f, KneeMax, HandJerk, HandJerkSum, LegYawMax, FootMin = 9f, StepRate;
        public int Solved;
        public string JumpJoint = "", JumpPose = "";
        public readonly List<float> Slides = new();
        public readonly HashSet<string> Poses = new();
        public float SlideMean => PlantedFrames > 0 ? SlideSum / PlantedFrames : 0f;
        public float SlideP95 { get { if (Slides.Count == 0) return 0f; var s = Slides.OrderBy(x => x).ToList(); return s[Mathf.Min(s.Count - 1, (int)(s.Count * 0.95f))]; } }
        public float SlideShare => Speed > 0.3f ? SlideMean / Speed : 0f;
        public string Line => $"{Name,-22} speed {Speed,5:0.00} m/s | planted-foot slide mean {SlideMean,5:0.00} p95 {SlideP95,5:0.00} m/s ({SlideShare * 100f,3:0}% of speed) | joint jump {JointJump,5:0.000} rad/frame ({JumpJoint} at {JumpPose}) | root pop {RootPop * 100f,4:0.0} cm turn {RootTurn,5:0.000} | hips low {HipMin * 100f,5:0.0} cm knee {KneeMax,4:0.00} | hand jerk max {HandJerk * 100f,4:0.0} mean {(Frames > 2 ? HandJerkSum / (Frames - 2) : 0f) * 100f,4:0.00} cm/f2 | legYaw {LegYawMax,4:0.00} air {AirFrames} steps/s {StepRate,3:0.0} foot low {FootMin * 100f,4:0.0} cm | {string.Join(",", Poses.Take(5))}";
    }

    static string BodyDump = System.Environment.GetEnvironmentVariable("BODYDUMP") ?? "";
    static readonly string[] BodyJointNames = { "HipsX", "SpineX", "SpineY", "ChestX", "HeadX", "HeadY", "ShLX", "ShLZ", "ShRX", "ShRZ", "ElL", "ElR", "ThLX", "ThLZ", "ThRX", "ThRZ", "KnL", "KnR", "HipDrop", "SpineZ" };

    /// <summary>Run <paramref name="frames"/> frames and meter the drawn body. <paramref name="skip"/> frames at the start
    /// are played but not counted (the blend into the move).</summary>
    async Task<BodySeg> BodyMeter(string name, int frames, int skip = 0, System.Action<int> each = null)
    {
        var seg = new BodySeg { Name = name };
        var rig = P.Rig; var sk = rig?.Skinned?.Skeleton;
        if (sk == null) return seg;
        var a0 = new float[HumanRig.Joint.Count];
        Vector3 fl0 = default, fr0 = default, rp0 = default, rr0 = default, h0 = default, h1 = default;
        float pl0 = 0f, pr0 = 0f, standHip = float.NaN;
        bool have = false; int hn = 0;
        float cycle = 0f, phase0 = rig.GaitPhase;   // steps as a fraction (half a cycle each): whole steps in a one-second window read 4 or 5 by luck of the start
        float speedSum = 0f;
        for (int f = 0; f < frames; f++)
        {
            each?.Invoke(f);
            await Frame();
            cycle += Mathf.Abs(Mathf.AngleDifference(phase0, rig.GaitPhase)); phase0 = rig.GaitPhase;
            if (f < skip) continue;
            var xf = sk.GlobalTransform;
            var fl = xf * sk.GetBoneGlobalPose(SkinnedBody.BFootL).Origin;
            var fr = xf * sk.GetBoneGlobalPose(SkinnedBody.BFootR).Origin;
            var hand = xf * sk.GetBoneGlobalPose(SkinnedBody.BHandR).Origin - P.GlobalPosition;
            float pl = rig.Skinned.PlantL, pr = rig.Skinned.PlantR;
            float dt = 1f / 60f;
            if (float.IsNaN(standHip)) standHip = rig.Hips.Position.Y - rig.Actual(HumanRig.Joint.HipDrop);
            if (have)
            {
                // the support foot: the lower ankle, when it reads as planted in both frames
                bool leftLow = fl.Y <= fr.Y;
                float pNow = leftLow ? pl : pr, pWas = leftLow ? pl0 : pr0;
                if (pNow >= 0.9f && pWas >= 0.9f && P.IsOnFloor())
                {
                    var dlt = leftLow ? fl - fl0 : fr - fr0; dlt.Y = 0f;
                    float sl = dlt.Length() / dt;
                    seg.SlideSum += sl; seg.PlantedFrames++; seg.Slides.Add(sl); seg.SlideMax = Mathf.Max(seg.SlideMax, sl);
                }
                for (int j = 0; j < HumanRig.Joint.Count; j++)
                {
                    float dj = Mathf.Abs(rig.Actual(j) - a0[j]);
                    if (dj > seg.JointJump) { seg.JointJump = dj; seg.JumpJoint = BodyJointNames[j]; seg.JumpPose = rig.Pose; }
                }
                seg.RootPop = Mathf.Max(seg.RootPop, (rig.Position - rp0).Length());
                seg.RootTurn = Mathf.Max(seg.RootTurn, (rig.Rotation - rr0).Length());
                if (hn >= 2) { float jerk = (hand - 2f * h0 + h1).Length(); seg.HandJerk = Mathf.Max(seg.HandJerk, jerk); seg.HandJerkSum += jerk; }
            }
            seg.HipMin = Mathf.Min(seg.HipMin, rig.Hips.Position.Y + rig.Position.Y - standHip);
            seg.KneeMax = Mathf.Max(seg.KneeMax, Mathf.Max(-rig.Actual(HumanRig.Joint.KnL), -rig.Actual(HumanRig.Joint.KnR)));
            seg.LegYawMax = Mathf.Max(seg.LegYawMax, Mathf.Abs(rig.StrafeLegYaw));
            if (P.IsOnFloor()) seg.FootMin = Mathf.Min(seg.FootMin, Mathf.Min(fl.Y, fr.Y) - P.GlobalPosition.Y);
            if (rig.StanceSolved) seg.Solved++;
            seg.Poses.Add(rig.Pose);
            if (BodyDump == name && f < skip + 40) GD.Print($"[bodydump] f={f} ph={rig.GaitPhase:0.00} duty={rig.GaitDuty:0.00} stride={rig.GaitStride:0.00} | L y={fl.Y - P.GlobalPosition.Y:0.00} pl={pl:0.0} v={(have ? (fl - fl0).Length() * 60f : 0f):0.0} | R y={fr.Y - P.GlobalPosition.Y:0.00} pr={pr:0.0} v={(have ? (fr - fr0).Length() * 60f : 0f):0.0} | ThLX={rig.Actual(HumanRig.Joint.ThLX):0.00} KnL={rig.Actual(HumanRig.Joint.KnL):0.00} ThRX={rig.Actual(HumanRig.Joint.ThRX):0.00} KnR={rig.Actual(HumanRig.Joint.KnR):0.00} rootY={rig.Position.Y:0.000} hip={rig.Hips.Position.Y:0.000}");
            if (!P.IsOnFloor()) seg.AirFrames++;
            for (int j = 0; j < HumanRig.Joint.Count; j++) a0[j] = rig.Actual(j);
            fl0 = fl; fr0 = fr; pl0 = pl; pr0 = pr; rp0 = rig.Position; rr0 = rig.Rotation; h1 = h0; h0 = hand; hn++;
            have = true; seg.Frames++;
            speedSum += new Vector2(P.Velocity.X, P.Velocity.Z).Length();
        }
        seg.Speed = seg.Frames > 0 ? speedSum / seg.Frames : 0f;
        seg.StepRate = frames > skip ? cycle / Mathf.Pi / (frames / 60f) : 0f;
        return seg;
    }

    async Task<List<BodySeg>> BodyFeelRun()
    {
        var segs = new List<BodySeg>();
        var at = new Vector3(-60f, 0.05f, 62f);
        async Task Hold(string name, string action, float strength, int frames, int skip, bool sprint = false)
        {
            Input.ActionPress(action, strength);
            if (sprint) Input.ActionPress(InputActions.Sprint);
            segs.Add(await BodyMeter(name, frames, skip));
            Input.ActionRelease(action); if (sprint) Input.ActionRelease(InputActions.Sprint);
        }
        // free look
        await Place(at, 0f, 30);
        segs.Add(await BodyMeter("idle", 60));
        await Hold("walk (light stick)", InputActions.MoveForward, 0.5f, 120, 30);
        segs.Add(await BodyMeter("stop from walk", 30));
        await Place(at, 0f, 20);
        await Hold("run", InputActions.MoveForward, 1f, 120, 30);
        segs.Add(await BodyMeter("hard stop from run", 30));
        await Place(at, 0f, 20);
        await Hold("sprint", InputActions.MoveForward, 1f, 120, 45, sprint: true);
        segs.Add(await BodyMeter("hard stop from sprint", 40));
        await Place(at, 0f, 20);
        Input.ActionPress(InputActions.MoveForward); await Frames(50); Input.ActionRelease(InputActions.MoveForward);
        await Hold("180 turn at a run", InputActions.MoveBack, 1f, 50, 0);
        await Frames(20);
        await Place(at, 0f, 20);
        await Hold("free look run right", InputActions.MoveRight, 1f, 90, 0);
        await Frames(20);

        // follow look (combat, no lock)
        await Place(at, 0f, 20);
        P.CombatOverride = () => true;
        await Frames(30);
        segs.Add(await BodyMeter("combat idle", 40));
        await Hold("combat strafe right", InputActions.MoveRight, 1f, 100, 30);
        await Frames(20);
        await Hold("combat strafe light", InputActions.MoveLeft, 0.5f, 100, 30);
        await Frames(20);
        await Hold("combat backpedal", InputActions.MoveBack, 1f, 70, 30);
        await Frames(20);
        await Place(at, 0f, 20);
        await Hold("combat forward", InputActions.MoveForward, 1f, 100, 30);
        await Frames(20);
        // a swing, standing
        await Place(at, 0f, 20);
        Input.ActionPress(InputActions.Attack);
        segs.Add(await BodyMeter("weapon swing", 70, 0, f => { if (f == 3) Input.ActionRelease(InputActions.Attack); }));
        Input.ActionRelease(InputActions.Attack);
        await Frames(30);
        // dodge
        await Place(at, 0f, 20);
        Input.ActionPress(InputActions.MoveLeft);
        await Frames(4);
        Input.ActionPress(InputActions.Dodge);
        segs.Add(await BodyMeter("dodge left", 50, 0, f => { if (f == 2) { Input.ActionRelease(InputActions.Dodge); } if (f == 20) Input.ActionRelease(InputActions.MoveLeft); }));
        Input.ActionRelease(InputActions.Dodge); Input.ActionRelease(InputActions.MoveLeft);

        // lock-on circling
        await Place(at, 0f, 20);
        var foe = EnemyAI.Spawn(_main, "cultist", at + new Vector3(0f, 0.05f, -5f), 0f);
        await Frames(3);
        foe.Freeze_(true);
        P.Lock.Release("bodyfeel");
        P.Lock.Acquire();
        await Frames(20);
        await Hold("lock strafe light", InputActions.MoveRight, 0.45f, 100, 30);
        await Frames(20);
        await Hold("lock circle full", InputActions.MoveRight, 1f, 100, 30);
        await Frames(20);
        P.Lock.Release("bodyfeel");
        foe.QueueFree();
        P.CombatOverride = null; P.Steadied();
        await Frames(10);

        // jump and land
        await Place(at, 0f, 20);
        Input.ActionPress(InputActions.MoveForward);
        await Frames(30);
        Input.ActionPress(InputActions.Jump);
        segs.Add(await BodyMeter("running jump and land", 80, 0, f => { if (f == 8) Input.ActionRelease(InputActions.Jump); }));
        Input.ActionRelease(InputActions.Jump); Input.ActionRelease(InputActions.MoveForward);
        await Frames(20);
        await Place(at, 0f, 20);
        Input.ActionPress(InputActions.Jump);
        segs.Add(await BodyMeter("standing jump and land", 80, 0, f => { if (f == 8) Input.ActionRelease(InputActions.Jump); }));
        Input.ActionRelease(InputActions.Jump);
        ReleaseAll();
        await Frames(10);
        return segs;
    }

    async Task BodyFeelTests()
    {
        const string tag = "bodyfeel";
        ReleaseAll();
        var rig = P.Rig;
        if (rig?.Skinned?.Skeleton == null) { Check(true, "bodyfeel needs the rigged body (skipped on --old-body)", "no skinned body", tag); return; }
        bool godWas = P.Health.GodMode; P.Health.GodMode = true;
        var segs = await BodyFeelRun();
        P.Health.GodMode = godWas;
        var lines = segs.Select(s => s.Line).ToList();
        foreach (var l in lines) GD.Print("[bodyfeel] " + l);
        try { System.IO.File.WriteAllLines(ProjectSettings.GlobalizePath("res://tests/last_bodyfeel_report.txt"), lines); } catch (System.Exception) { }
        BodySeg S(string n) => segs.First(s => s.Name == n);
        var idle = S("idle"); var walk = S("walk (light stick)"); var run = S("run"); var sprint = S("sprint");
        Check(segs.Count >= 20 && segs.Where(s => s.Name != "combat backpedal").All(s => s.Name.Contains("jump") || s.AirFrames == 0), "bodyfeel the meter ran every move on solid ground",
            $"moves={segs.Count} air=[{string.Join(",", segs.Where(s => s.AirFrames > 0).Select(s => s.Name))}]", tag);

        // before (12/16, same meter): walk 144 %, run 170 %, sprint 191 % of the body's speed: every step ran backwards
        Check(walk.SlideShare < 0.35f && run.SlideShare < 0.25f && sprint.SlideShare < 0.25f && walk.Solved > 10 && sprint.Solved > 10,
            "bodyfeel walking, running and sprinting, a planted foot stays where it was put down (it used to travel forward faster than the body: the cycles played backwards)",
            $"slide walk {walk.SlideMean:0.00} m/s ({walk.SlideShare * 100f:0}%) run {run.SlideMean:0.00} ({run.SlideShare * 100f:0}%) sprint {sprint.SlideMean:0.00} ({sprint.SlideShare * 100f:0}%)", tag);

        Check(walk.StepRate > 1.8f && walk.StepRate < 3.4f && run.StepRate > 3f && run.StepRate < 4.9f && sprint.StepRate > 3.5f && sprint.StepRate < 5.6f,
            "bodyfeel the step rate is a runner's (about 2.7 steps a second at a jog, 4 at the run, under 5.5 at a sprint; it was 5.7 and 6.3)",
            $"steps/s walk {walk.StepRate:0.0} run {run.StepRate:0.0} sprint {sprint.StepRate:0.0} duty {P.Rig.GaitDuty:0.00}", tag);

        float floor = idle.FootMin - 0.035f;
        Check(new[] { walk, run, sprint }.All(s => s.FootMin > floor && s.HipMin > -0.12f),
            "bodyfeel in the standing gaits no foot dips under the floor and the hips stay up (no squat run)",
            $"foot low idle {idle.FootMin * 100f:0.0} walk {walk.FootMin * 100f:0.0} run {run.FootMin * 100f:0.0} sprint {sprint.FootMin * 100f:0.0} cm; hips walk {walk.HipMin * 100f:0.0} run {run.HipMin * 100f:0.0} sprint {sprint.HipMin * 100f:0.0} cm", tag);

        var csr = S("combat strafe right"); var csl = S("combat strafe light"); var back = S("combat backpedal"); var lsl = S("lock strafe light");
        Check(csr.LegYawMax > 0.5f && csl.LegYawMax > 0.5f && csr.SlideShare < 0.4f && csl.SlideShare < 0.6f && lsl.SlideShare < 0.55f && back.SlideShare < 0.45f,
            "bodyfeel in a fight with no lock, a sideways stick turns the legs to the travel and they step (the body slid sideways on a forward cycle); backing up and lock strafing step too",
            $"legYaw full {csr.LegYawMax:0.00} light {csl.LegYawMax:0.00}; slide strafe full {csr.SlideShare * 100f:0}% light {csl.SlideShare * 100f:0}% lock light {lsl.SlideShare * 100f:0}% back {back.SlideShare * 100f:0}% (before: 99, 104, 95)", tag);

        var land = S("running jump and land");
        Check(land.SlideShare < 0.55f && land.HipMin > -0.14f,
            "bodyfeel landing from a running jump the legs keep running under the landing (the squat used to slide along the ground)",
            $"slide {land.SlideShare * 100f:0}% of speed (before 109), hips low {land.HipMin * 100f:0.0} cm", tag);

        float pop = segs.Max(s => s.RootPop);
        Check(pop < 0.03f, "bodyfeel the body's root never pops (under 3 cm in a frame through every move)", $"worst root step {pop * 100f:0.0} cm", tag);
    }
}
