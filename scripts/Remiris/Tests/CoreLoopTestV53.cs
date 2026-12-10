using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>v5.3 tests: the shared, origin-neutral Festival run (festival intro, 3 hits, lunge / stun / grab / escape,
/// game over + restart, checkpoints, exit), the child camera, the hide-spot pull-out and Thrall obstacle steering.</summary>
public partial class CoreLoopTest
{
    static readonly Vector3 Arena53 = new(30f, 0.05f, 15f);   // open east floor: no checkpoint, goal or hide spot near



    /// <summary>v5.4: tap the Embodiment key (F) - the skill-check input.</summary>
    async Task TapF()
    {
        Input.ActionPress(InputActions.Embodied); await Frame(); Input.ActionRelease(InputActions.Embodied); await Frame();
    }


    async Task V53Tests()
    {
        var dm = P.DebugUi;
        Check(new[] { "stunmode", "handler", "festival" }.All(k => dm.Buttons.ContainsKey(k)) && !new[] { "skipintro", "hits3", "prologue" }.Any(k => dm.Buttons.ContainsKey(k)) && !dm.Buttons.Keys.Any(k => k.Contains("grabmode") || k == "escapecost")
              && System.Type.GetType("Remiris.AI.GrabMode") == null,
            "v5.3 F2 menu (v5.4, v10): Festival (New Game) plays the Festival course, Lunge stun chance/always/never, Spawn handler; the old plaza run's rows are gone; GrabMode and the escape-cost toggle are gone (ruled)",
            string.Join(",", dm.Buttons.Keys.Where(k => k is "stunmode" or "handler" or "festival" or "skipintro" or "hits3")));

        // ---- Thrall steering around plaza obstacles (fountain rim, dais)
        async Task<(float best, float t, int stuck)> Walk(Vector3 from, Vector3 to)
        {
            var nb = EnemyAI.Spawn(_main, "thrall", from, 0f);
            nb.Blind = true;
            await Frames(2);
            nb.DebugGoTo(to);
            float best = 99f; int f = 0;
            for (; f < 960; f++) { await Frame(); best = Mathf.Min(best, Flat(nb.GlobalPosition - to).Length()); if (best < 1.5f) break; }
            int st = nb.CircleSteers; nb.QueueFree(); await Frames(1);
            return (best, f / 60f, st);
        }
        var (fb, ft, fs) = await Walk(new Vector3(-27f, 0.05f, 2.5f), new Vector3(-12f, 0.05f, 2.5f));      // through the west fountain
        var (db, dt, ds) = await Walk(new Vector3(0f, 0.05f, -11.5f), new Vector3(0f, 0.05f, 11.5f));       // through the dais
        Check(fb < 1.5f && db < 1.5f && ft < 16f && dt < 16f,
            "v5.3 N1. Thralls steer around plaza obstacles (tangent routing round the dais / fountains / posts, feelers, stuck slide): across the west fountain and across the dais (past the Cascade conduit pinch) without getting stuck",
            $"fountain best={fb:0.0} m in {ft:0.0}s (tangent steers {fs}) | dais best={db:0.0} m in {dt:0.0}s (tangent steers {ds})");
    }
}
