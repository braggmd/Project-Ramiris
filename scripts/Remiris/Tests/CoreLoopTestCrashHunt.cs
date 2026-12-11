using System.Threading.Tasks;
using Godot;
using Remiris.Combat;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Crash hunt (12/11, Oriid's playtest: crashes and snags on talks, crouch and prone, kids). The crash bot
/// (--crash-bot) found no exceptions but these stalls: posed figures merged into the scenery re-merged their chunk every
/// frame, a missing model was re-read once per actor, and rooms were built in one long frame in plain view.
/// Tag: crashhunt.</summary>
public partial class CoreLoopTest
{
    async Task CrashHuntTests()
    {
        const string tag = "crashhunt";
        // a node-animated figure (glb Root/Hips/... with an AnimationPlayer, no Skeleton3D) stays out of the scenery merge
        var fig = new Node3D { Name = "CrashHuntFigure" };
        fig.AddChild(new AnimationPlayer());
        var plain = new Node3D { Name = "CrashHuntPlain" };
        bool animated = WorldBatcher.Animated(fig) && !WorldBatcher.Animated(plain);
        fig.Free(); plain.Free();
        Check(animated, "crashhunt a figure with an animation player is never merged into the static scenery (its limbs moved and re-merged the chunk every frame)",
            $"animated={animated}", tag);

        // a model that is not there is tried once, not once per actor
        int f0 = CombatAnim.FailedModels;
        var a = CombatAnim.LoadModel("crash_hunt_missing.glb");
        int f1 = CombatAnim.FailedModels;
        var b = CombatAnim.LoadModel("crash_hunt_missing.glb");
        int f2 = CombatAnim.FailedModels;
        Check(a == null && b == null && f1 == f0 + 1 && f2 == f1,
            "crashhunt a model file that can't load is tried once and then skipped (exported builds never read raw .glb files)",
            $"first={a != null} second={b != null} failed {f0}->{f1}->{f2}", tag);

        // the crash bot sets cloud-box art noise aside and keeps real errors
        bool sorted = Remiris.Debugging.CrashBot.IgnoredError("Failed loading resource: res://art/anim/cult_thrall_anims.glb")
                      && !Remiris.Debugging.CrashBot.IgnoredError("System.NullReferenceException: Object reference not set");
        Check(sorted, "crashhunt the crash bot lists real errors and sets missing cloud art aside", $"sorted={sorted}", tag);
        await Frames(1);
    }
}
