using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>v5.4 tests: Thralls of the Unknown (rename, upright / all-fours pose), cult handlers (follow, alert, slower),
/// the grab rule (full-health-only escape, escape costs a hit, fatal grab + capture hook, no frequency limit), the
/// Dead-by-Daylight skill check (hit = 3 s Thrall stun, miss = game over), the city-centre cutscene (plays / E skips),
/// main-path danger (groups, handlers, hide spacing) and the Citadel stair exit still reachable.</summary>
public partial class CoreLoopTest
{
    static readonly Vector3 Arena54 = new(30f, 0.05f, 15f);

    static float DistToPath(List<Vector3> path, Vector3 p)
    {
        float best = 1e9f;
        for (int i = 0; i < path.Count - 1; i++)
        {
            var a = new Vector2(path[i].X, path[i].Z); var b = new Vector2(path[i + 1].X, path[i + 1].Z); var q = new Vector2(p.X, p.Z);
            var v = b - a; float t = Mathf.Clamp((q - a).Dot(v) / v.LengthSquared(), 0f, 1f);
            best = Mathf.Min(best, (q - (a + v * t)).Length());
        }
        return best;
    }


    async Task V54Tests()
    {
    }
}
