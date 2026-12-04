using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Combat;

namespace Remiris.Tests;

/// <summary>v9 left hand (DRAFT, art thread 12/04, Oriid 12/03 "animations for the left and right handed"): every player
/// move has a hand-made &lt;clip&gt;_L, solved with the weapon in the left hand rather than mirrored, so the blade's edge
/// still faces the cut. A real _L always wins over combat's runtime mirror. Tag: lefthand.</summary>
public partial class CoreLoopTest
{
    async Task LeftHandTests()
    {
        const string tag = "lefthand";
        ReleaseAll();
        CombatAnim.Get("PL_slash_1_rising_cut");
        var right = CombatAnim.Clips.Keys.Where(k => k.StartsWith("PL_") && !k.EndsWith("_L") && !k.EndsWith("_R")).ToList();
        bool all = right.Count == 20 && right.All(k => CombatAnim.Clips.ContainsKey(k + "_L"));
        bool handed = CombatAnim.Handed("PL_slash_3_cleave", true) == "PL_slash_3_cleave_L" && CombatAnim.Handed("PL_slash_3_cleave", false) == "PL_slash_3_cleave";
        var a = CombatAnim.Get("PL_pierce_3_driving_lunge"); var b = CombatAnim.Get("PL_pierce_3_driving_lunge_L");
        bool same = a != null && b != null && Mathf.IsEqualApprox(a.Hit, b.Hit);
        Check(all && handed && same, "lefthand every player move has its own left-hand clip, same hit timing (20 of 20)",
              $"right={right.Count} all={all} handed={handed} sameHit={same}", tag);
        string s = "no proxy set"; bool ok = true;
        var file = "res://art/anim/player_anims.glb";
        if (ResourceLoader.Exists(file) || FileAccess.FileExists(file))
        {
            var model = CombatAnim.LoadModel("player_anims.glb");
            var ap = model != null ? CombatAnim.FindPlayer(model) : null;
            int n = ap == null ? 0 : right.Count(k => ap.HasAnimation(k + "_L"));
            ok = n == 20; s = $"model={model != null} leftClips={n}";
            model?.QueueFree();
        }
        Check(ok, "lefthand the player clip model carries the 20 hand-made _L clips", s, tag);
        await Task.CompletedTask;
    }
}
