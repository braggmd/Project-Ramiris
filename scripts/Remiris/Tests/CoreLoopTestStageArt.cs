using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Art;
using Remiris.Characters;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>v9 cutscene staging (DRAFT, art thread 12/04): every staging file loads, names only real set pieces, actors of its
/// own cutscene and clips that exist; a staged cutscene builds its set and bodies and gives the world's light back when
/// it ends. Tag: stageart.</summary>
public partial class CoreLoopTest
{
    async Task StageArtTests()
    {
        const string tag = "stageart";
        ReleaseAll();
        var problems = new List<string>(); int files = 0;
        var models = new Dictionary<string, AnimationPlayer>();
        foreach (var id in CutsceneStage.Ids())
        {
            files++;
            var errs = new List<string>();
            var s = CutsceneStage.Load(id, errs);
            problems.AddRange(errs);
            if (s == null) continue;
            var script = Cutscene.Load(id, new List<string>());
            if (script == null) { problems.Add($"{id}: no cutscene of that id"); continue; }
            var actors = script.Actors.Select(a => a.Id).ToHashSet();
            if (ProxyArt.On)
                foreach (var p in s.Set) if (!ProxyArt.Has($"pieces/{p.id}.glb")) problems.Add($"{id}: no piece {p.id}");
            foreach (var a in s.Cast.Keys.Concat(s.Beats.Where(b => b.Actor.Length > 0).Select(b => b.Actor)).Distinct())
                if (!actors.Contains(a)) problems.Add($"{id}: actor {a} is not in the cutscene");
            foreach (var b in s.Beats.Where(b => b.Piece.Length > 0))
                if (!s.Set.Any(x => x.name == b.Piece)) problems.Add($"{id}: beat names piece {b.Piece} that is not set");
            foreach (var b in s.Beats.Where(b => b.Shot < 1 || b.Shot > script.Shots.Count)) problems.Add($"{id}: beat on shot {b.Shot} of {script.Shots.Count}");
            foreach (var (actor, c) in s.Cast)
            {
                var clips = s.Beats.Where(b => b.Actor == actor && b.Clip.Length > 0).Select(b => b.Clip).Append(c.clip).Where(x => x.Length > 0);
                if (c.model.Length == 0) { foreach (var k in clips) if (!HumanRig.HasClip(k)) problems.Add($"{id}: no rig clip {k}"); continue; }
                if (!ProxyArt.On) continue;
                if (!models.TryGetValue(c.model, out var ap))
                {
                    var m = Remiris.Combat.CombatAnim.LoadModel($"{c.model}_anims.glb");
                    ap = m == null ? null : Remiris.Combat.CombatAnim.FindPlayer(m);
                    models[c.model] = ap;
                    if (m != null) { _main.AddChild(m); m.QueueFree(); }
                }
                if (ap == null) { problems.Add($"{id}: no model {c.model}"); continue; }
                foreach (var k in clips) if (!ap.HasAnimation(k)) problems.Add($"{id}: {c.model} has no clip {k}");
            }
        }
        Check(files >= 18 && problems.Count == 0, "stageart every staging file loads and names only real pieces, actors of its cutscene and clips that exist",
              $"files={files} problems={problems.Count}: {string.Join(" | ", problems.Take(4))}", tag);

        // a staged scene plays: set and bodies built, the light switched, and the world's light handed back after
        var we = _main.GetTree().Root.FindChildren("*", "WorldEnvironment", true, false).OfType<WorldEnvironment>().FirstOrDefault();
        var envBefore = we?.Environment;
        var root = _main.GetTree().CurrentScene ?? _main;
        var task = Cutscene.Play(root, P, "cs_hunt_almoner_fall");
        await Frames(4);
        var st = Cutscene.Instance?.Stage;
        bool built = st != null && st.Pieces >= 2 && st.Bodies >= 2 && st.LightNow == "relief_hall" && st.Playing.Count >= 2;
        string info = st == null ? "no stage" : $"pieces={st.Pieces} bodies={st.Bodies} light={st.LightNow} playing={string.Join(",", st.Playing.Select(kv => kv.Key + "=" + kv.Value))}";
        Cutscene.Instance?.DebugSkip();
        await task; await Frames(2);
        bool restored = we == null || we.Environment == envBefore;
        Check(!ProxyArt.On || (built && restored), "stageart a staged cutscene builds its set and bodies, sets its light, and gives the world's light back when it ends",
              $"{info} restored={restored}", tag);
    }
}
