using System.Linq;
using System.Threading.Tasks;
using Remiris.Core;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>A recruited flag puts that companion in the party. A test_lantern pass grants CompanionRules.TestPassed on the track they care about. Tag: comphooks.</summary>
public partial class CoreLoopTest
{
    async Task CompanionHookTests()
    {
        const string T = "comphooks";
        CompanionTalks.Install();
        CompanionRules.Load();
        string s1 = WorldState.Get("party.slot1"), s2 = WorldState.Get("party.slot2");
        try
        {
            WorldState.Set("party.slot1", "");
            WorldState.Set("party.slot2", "");
            foreach (var id in new[] { "saiya", "rhen", "kaelin", "lirael" })
            {
                foreach (var tail in new[] { "recruited", "dead", "left", "soul", "soul_taken" })
                    StoryFlags.Clear("companion." + id + "." + tail);
                StoryFlags.Set("companion." + id + ".recruited");
                Check(CompanionRules.InParty(id),
                    $"comphooks setting companion.{id}.recruited puts {id} in the party",
                    $"party={string.Join(",", CompanionRules.Party)}", T);
                CompanionRules.Leave(id);
                WorldState.Set("party.slot1", "");
                WorldState.Set("party.slot2", "");
            }

            StoryFlags.Clear("companion.rhen.test");
            StoryFlags.Clear("companion.rhen.test_lantern");
            if (!StoryFlags.Has("companion.rhen.recruited")) StoryFlags.Set("companion.rhen.recruited");
            var d = CompanionRules.Get("rhen");
            int before = CompanionRules.Track("rhen", d.Care);
            StoryFlags.Set("companion.rhen.test_lantern");
            int after = CompanionRules.Track("rhen", d.Care);
            Check(d != null && after - before == CompanionRules.TestPassed,
                "comphooks a test_lantern pass gives Rhen the Test's trust on the track they care about",
                $"care={d?.Care} {before}->{after} constant={CompanionRules.TestPassed}", T);
        }
        finally
        {
            foreach (var id in new[] { "saiya", "rhen", "kaelin", "lirael" })
            {
                CompanionRules.Leave(id);
                StoryFlags.Clear("companion." + id + ".recruited");
                StoryFlags.Clear("companion." + id + ".test");
                StoryFlags.Clear("companion." + id + ".test_lantern");
            }
            WorldState.Set("party.slot1", s1);
            WorldState.Set("party.slot2", s2);
        }
        await Frames(1);
    }
}
