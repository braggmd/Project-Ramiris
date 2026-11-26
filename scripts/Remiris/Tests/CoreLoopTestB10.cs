using System.Threading.Tasks;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V75Encounter()
    {
        StoryFlags.Clear();
        bool closed = !EncounterSpike.Advance();
        StoryFlags.Set(EncounterSpike.Seen);
        bool fought = EncounterSpike.Advance() && StoryFlags.Has(EncounterSpike.Fought) && !StoryFlags.Has(EncounterSpike.Done);
        bool done = EncounterSpike.Advance() && StoryFlags.Has(EncounterSpike.Done);
        bool still = !EncounterSpike.Advance() && StoryFlags.Has(EncounterSpike.Done);
        StoryFlags.Clear();
        Check(closed && fought && done && still,
            "v7.5 B10 An encounter advances one story flag at a time and then stops",
            $"closed={closed} fought={fought} done={done} still={still}", "debug");
        await Frames(1);
    }
}
