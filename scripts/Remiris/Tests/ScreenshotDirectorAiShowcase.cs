using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;

namespace Remiris.Tests;

/// <summary>v9 AI r10 (OPTION, 12/04): a short clip of the group AI for Oriid's review, on the element sandbox yard.
///   godot --path . --rendering-driver opengl3 --write-movie showcase_ai.avi --fixed-fps 30 res://tests/screenshots.tscn -- --showcase-ai
/// Beat 1: a Cult squad comes at you: the leader holds your front, flankers work round your back.
/// Beat 2: a Warden's pack: the Warden falls, its two Pack Hunters break and run, its Hulk goes berserk.</summary>
public partial class ScreenshotDirector
{
    async Task ShowcaseAi()
    {
        var box = await SandboxStage();
        var at = new Vector3(2f, 0.1f, 25f);
        var fwd = new Vector3(0f, 0f, -1f);
        var right = fwd.Cross(Vector3.Up);
        P.Movement.Teleport(at, Mathf.Atan2(-fwd.X, -fwd.Z));
        await Frames(5);

        List<EnemyAI> Spawn(params (string def, float d, float side)[] s)
        {
            var list = s.Select(x => EnemyAI.Spawn(box, x.def, at + fwd * x.d + right * x.side, Mathf.Atan2(fwd.X, fwd.Z))).ToList();
            return list;
        }
        void Hunt(IEnumerable<EnemyAI> foes) { foreach (var e in foes) { e.Target = P; e.Sense.Awareness = 1f; e.Sense.LastKnown = P.GlobalPosition; e.Sense.HasLastKnown = true; e.Enter(AiState.Chase); } }
        (Vector3, Vector3) High(float u, float r, float h, float a0, float a1)
        {
            float a = Mathf.Lerp(a0, a1, u);
            return (P.GlobalPosition + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * r + Vector3.Up * h, P.GlobalPosition + Vector3.Up * 0.5f);
        }

        // ---- beat 1: a Cult squad
        var cult = Spawn(("cultist", 9f, 0f), ("cultist", 10f, 3f), ("cultist", 10f, -3f), ("cultist", 11f, 1.5f));
        foreach (var e in cult) e.Health.GodMode = true;
        await Frames(10);
        Hunt(cult);
        Segment("squad", "A Cult squad: the leader takes your front, the others work round your back");
        await Dolly(9f, u => High(u, 11f, 9f, 0.4f, 1.4f), _ => { P.Stamina.Refill(); });
        foreach (var e in cult) if (IsInstanceValid(e)) e.QueueFree();
        await Frames(10);

        // ---- beat 2: a Warden falls
        var pack = Spawn(("thrall_warden", 7f, 0f), ("thrall_pack", 8f, 2.5f), ("thrall_pack", 8f, -2.5f), ("thrall_hulk", 9.5f, 0.8f));
        var warden = pack[0];
        foreach (var e in pack.Skip(1)) { e.Health.GodMode = true; Morale.Link(e, warden); }
        await Frames(10);
        Hunt(pack);
        Segment("warden", "A Warden leads its pack");
        bool fell = false;
        await Dolly(11f, u => High(u, 12f, 8f, -0.6f, 0.6f), t =>
        {
            P.Stamina.Refill();
            if (!fell && t > 4f && IsInstanceValid(warden)) { fell = true; warden.Health.Damage(99999f, P); Segment("warden_falls", "The Warden falls: its Pack Hunters break and run, its Hulk goes berserk"); }
        });
        foreach (var e in pack) if (IsInstanceValid(e)) e.QueueFree();
        GD.Print($"[showcase] end {Engine.GetFramesDrawn()}");
    }
}
