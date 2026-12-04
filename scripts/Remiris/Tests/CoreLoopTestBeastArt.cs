using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Art;

namespace Remiris.Tests;

/// <summary>v9 Beast tribe bodies (DRAFT, art thread 12/04): the four tribes' v2 models, their weak point nodes, the
/// Rimeback's frost and the Brinejaw's drying crust, and their extra clips. Tag: beastart.</summary>
public partial class CoreLoopTest
{
    async Task BeastArtTests()
    {
        const string tag = "beastart";
        ReleaseAll();
        // 1. every tribe keeps the six combat states and gains its own extra clips (clips.json)
        var miss = ProxyArt.BeastTribes.SelectMany(t => new[] { "idle", "windup", "perilous", "strike", "broken", "finisher" }.Concat(BeastLook.Extras[t])
            .Where(s => Remiris.Combat.CombatAnim.Get($"EN_{t}_{s}") == null).Select(s => $"{t}_{s}")).ToList();
        Check(miss.Count == 0, "beastart each Beast tribe has the six combat clips and its own moves (stuck, trip, kick, buckle, rattle, turn, tail lash, dry, walk, run)",
            $"missing=[{string.Join(", ", miss.Take(6))}]", tag);

        // 2 and 3 need the proxy set unpacked
        bool weak = true, states = true; string ws = "no proxy set", ss = "no proxy set";
        if (ProxyArt.On && ProxyArt.Has("anim/beast_hollowhorn_anims.glb"))
        {
            var want = new System.Collections.Generic.Dictionary<string, string[]>
            {
                ["beast_hollowhorn"] = new[] { "weak_horns" }, ["beast_stiltwing"] = new[] { "weak_knee_l", "weak_knee_r" },
                ["beast_rimeback"] = new[] { "weak_back" }, ["beast_brinejaw"] = new[] { "weak_hide" },
            };
            var bad = new System.Collections.Generic.List<string>(); bool plays = true;
            foreach (var t in ProxyArt.BeastTribes)
            {
                var m = ProxyArt.Make($"anim/{t}_anims.glb");
                var names = BeastLook.WeakPoints(m).Select(n => n.Name.ToString()).ToList();
                if (m == null || want[t].Any(w => !names.Contains(w))) bad.Add(t);
                if (m != null) { _main.AddChild(m); await Frames(1); plays &= BeastLook.Play(m, t, BeastLook.Extras[t][2]); m.QueueFree(); }
            }
            weak = bad.Count == 0 && plays; ws = $"bad=[{string.Join(", ", bad)}] extraPlays={plays}";
            // the Rimeback's frost melts and comes back; the Brinejaw's crust shows in three stages as it dries
            var rb = ProxyArt.Make("anim/beast_rimeback_anims.glb"); var bj = ProxyArt.Make("anim/beast_brinejaw_anims.glb");
            BeastLook.Init(rb); BeastLook.Init(bj);
            int frost = BeastLook.Melt(rb, true); bool gone = rb.FindChildren("frost_*", "", true, false).All(n => !((Node3D)n).Visible);
            BeastLook.Melt(rb, false); bool back = rb.FindChildren("frost_*", "", true, false).All(n => ((Node3D)n).Visible);
            int wet = BeastLook.SetDry(bj, 0f), half = BeastLook.SetDry(bj, 0.5f), dry = BeastLook.SetDry(bj, 1f);
            states = frost >= 2 && gone && back && wet == 0 && half == 1 && dry == 3;
            ss = $"frost={frost} melted={gone} back={back} crust wet={wet} half={half} dry={dry}";
            rb.Free(); bj.Free();
        }
        Check(weak, "beastart each tribe's body marks its weak point (Hollowhorn horns, Stiltwing knees, Rimeback back, Brinejaw hide) and plays its own moves (when the proxy set is unpacked)", ws, tag);
        Check(states, "beastart Pyre melts the Rimeback's frost (and it comes back), and the Brinejaw's salt crust shows in three stages as it dries (when the proxy set is unpacked)", ss, tag);
    }
}
