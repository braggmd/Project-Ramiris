using System.Linq;
using System.Threading.Tasks;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>Oriid 12/17 (card: drop optional talks): after a lost stair fight the child wakes in the Citadel and the
    /// optional Festival talks not met that night are dropped; the story's own Festival beats still play. Tag: festdrop.</summary>
    async Task FestDropTests()
    {
        const string tag = "festdrop";
        var saved = StoryFlags.All.ToList();
        StoryFlags.ClearPrefix("scene.pro_"); StoryFlags.ClearPrefix("scene.kf_"); StoryFlags.ClearPrefix(Campaign.FestivalDroppedPrefix);
        WorldState.Set("origin", "orphan");
        StoryFlags.Set("scene.pro_ring_lamp"); StoryFlags.Set("scene.pro_speech"); StoryFlags.Set("scene.pro_hooded"); StoryFlags.Set("scene.pro_stair");   // met that night
        var dropped = Campaign.DropOptionalFestivalTalks();
        bool optionalGone = new[] { "pro_ring_guard", "pro_bell_game", "pro_stall_tag", "kf_rook_dais", "kf_fane_knife", "pro_cascade", "pro_origin_orphan" }
            .All(t => StoryFlags.Has("scene." + t) && StoryFlags.Has(Campaign.FestivalDroppedPrefix + t));
        bool metKept = new[] { "pro_ring_lamp", "pro_speech", "pro_hooded", "pro_stair" }.All(t => !StoryFlags.Has(Campaign.FestivalDroppedPrefix + t));
        bool otherOrigins = !StoryFlags.Has("scene.pro_origin_family") && !StoryFlags.Has("scene.pro_origin_escaped") && !StoryFlags.Has("scene.pro_spare");   // the spare is a choice: it still plays
        var after = Remiris.Systems.QuestCampaign.NextTalks().Where(t => t.StartsWith("pro_") && !t.StartsWith("pro_first_") || t.StartsWith("kf_") && t.EndsWith("_dais")).ToList();
        bool storyKept = optionalGone && metKept && otherOrigins;
        StoryFlags.Load(saved);
        await Frames(1);
        Check(storyKept && dropped.Count >= 8,
            "Festival after a lost stair fight: the night's talks not met are dropped (not played after the wake); talks met stay played, other origins and the spare's choice untouched",
            $"dropped {dropped.Count} [{string.Join(",", dropped)}] gone={optionalGone} met={metKept} otherOrigins={otherOrigins} leftNext=[{string.Join(",", after)}]", tag);
    }
}
