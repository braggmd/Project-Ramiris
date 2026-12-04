using System.Threading.Tasks;
using Remiris.Core;
using Remiris.Field;
using Remiris.Skills;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V75Soul()
    {
        Remiris.Skills.Skills.Reset();
        StoryFlags.Clear();
        int oldFormula = Remiris.Skills.Skills.Attrs.SoulLevel;
        bool learned = Remiris.Skills.Skills.Learn(Remiris.Skills.Skills.LooseGrip);
        float use = Remiris.Skills.Skills.Award(Remiris.Skills.Skills.LooseGrip, XpSource.Dummy, Hand.Right);
        bool fromUse = learned && use > 0f && SoulProgress.Xp == use * SoulProgress.UseShare && Remiris.Skills.Skills.Attrs.SoulLevel == oldFormula;
        StoryFlags.Set("katrina_saw_wade");
        float afterFlag = SoulProgress.Xp;
        StoryFlags.Clear();
        StoryFlags.Set("katrina_saw_wade");
        bool once = afterFlag == use * SoulProgress.UseShare + SoulProgress.Milestones["katrina_saw_wade"] && SoulProgress.Xp == afterFlag;
        bool noDip = SoulProgress.GrantQuest("katrina_saw_wade", 40f) == 0f && SoulProgress.Xp == afterFlag;
        bool hud = P.Hud != null;
        Check(fromUse && once && noDip,
            "v7.5 B17 Soul XP comes from skill use and a story flag once. A milestone is not also quest XP. The old attribute Soul Level stays",
            $"use={use:0.00} xp={SoulProgress.Xp:0.00} level={SoulProgress.Level} old={Remiris.Skills.Skills.Attrs.SoulLevel} hud={hud}", "skills");
        await Frames(1);
    }
}
