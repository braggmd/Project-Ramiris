using System.Collections.Generic;
using System.Linq;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>Foe Codex and People codex (story 93de43b, 1562164). Tag: smith.</summary>
public partial class CoreLoopTest
{
    void CodexTests()
    {
        var keep = StoryFlags.All.ToList();
        var errs = new List<string>();
        Codex.Load(errs);
        Codex.Hook();
        StoryFlags.ClearPrefix("codex."); StoryFlags.ClearPrefix("people.");
        bool counts = Codex.Foes.Count == 69 && Codex.People.Count == 34;
        bool hiddenOff = !Codex.Listed("archon_cassius") && Codex.Listed("rabbit");
        bool seen = Codex.Seen("rabbit") && !Codex.Seen("rabbit") && StoryFlags.Has("codex.seen.rabbit") && !StoryFlags.Has("codex.known.rabbit");
        // a boss is known on its onWin flag; a priest also when let go
        string winFlag = Codex.KnownOn.FirstOrDefault(kv => kv.Value == "keeper_linesman").Key ?? "";
        if (winFlag.Length > 0) { StoryFlags.Clear(winFlag); StoryFlags.Set(winFlag); }   // an earlier campaign walk may have set it already
        StoryFlags.Clear("campaign.priest.spared.almoner"); StoryFlags.Set("campaign.priest.spared.almoner");
        bool boss = winFlag.Length > 0 && StoryFlags.Has("codex.known.keeper_linesman") && StoryFlags.Has("codex.known.hunt_almoner") && Codex.Listed("hunt_almoner");
        // people: a talk line with a matching speaker
        var data = Dialogue.Parse("cx_test", """{ "id": "cx_test", "start": "a", "nodes": [ { "id": "a", "who": "Edda Lorn", "line": "Hello there." } ] }""", errs);
        _ = new Dialogue.Session(data);
        bool met = StoryFlags.Has("people.met.edda");
        var carry = Rebirth.Gather("the_watch");
        bool carried = carry.Codex.Contains("codex.seen.rabbit") && carry.Codex.Contains("people.met.edda");
        var mig = SaveV2.Migrate(new[] { "campaign.priest.dead.vestal", "campaign.priest.dead.reader" }, out _, out _);
        bool vestal = !mig.Any(f => f.EndsWith(".vestal")) && mig.Contains("campaign.priest.dead.reader");
        StoryFlags.Load(keep);
        Check(errs.Count == 0 && counts && hiddenOff && seen && boss && met && carried && vestal,
            "codex: 69 foes and 34 people; seen on sight, known on a kill, a boss's win or a priest let go; people met when they speak; hidden entries stay off until seen; both carry into the next life; old saves drop the Vestal's flags",
            $"errs={string.Join(";", errs)} foes={Codex.Foes.Count} people={Codex.People.Count} hiddenOff={hiddenOff} seen={seen} boss={boss} ({winFlag}) met={met} carried={carried} vestal={vestal}", "smith");
    }
}
