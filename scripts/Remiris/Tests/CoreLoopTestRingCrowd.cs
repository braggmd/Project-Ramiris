using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Levels;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>Plan job 8 (12/09): the talk ring on the open world's crowd. Tag: rulings.</summary>
public partial class CoreLoopTest
{
    async Task RingCrowdTests()
    {
        Remiris.Art.LivingBodies.Immediate = true;
        var lv = Blockout.Build(this, "world", new Vector3(-64000f, 0f, -64000f), null, spawnFoes: false);
        await Frames(3);
        var k = (RegionKit)lv.Kit;
        k.FreezeFoes = true;
        var back = P.GlobalPosition;
        bool hint = false, open = false, greeted = false, rude = false; string shown = "", prompt = "", line = "";
        try
        {
            PacingDirector.Fight.Force(PacingDirector.Fight.Phase.Calm, 60f);
            var c = k.DistrictAt["warrenrow"].at;
            k.Feet = c + Vector3.Up * 0.5f;
            for (int i = 0; i < 8; i++) k.LifeStep(c, 0.25f);
            var npc = k.Npcs.Where(n => n.District == "warrenrow" && n.Body != null && n.Body.Visible && n.Word is not ("home" or "fleeing")).OrderBy(n => n.Pos.DistanceTo(c)).FirstOrDefault();
            if (npc != null)
            {
                shown = RegionKit.ShownName(npc);
                k.Feet = npc.Pos;   // the kit ticks its life around Feet when built without its own player
                P.Movement.Teleport(npc.Body.GlobalPosition + new Vector3(1.2f, 0.05f, 0f), 0f);
                await Frames(10);
                hint = P.Hud.RingPrompt.Contains(shown) && P.TalkTargetNear;
                TalkRing.FocusOverride = true; await Frames(3);
                prompt = P.Hud.RingPrompt;
                open = P.TalkRingOpen && prompt.Contains("Greet") && prompt.Contains("Antagonise") && !prompt.Contains("Ask");
                int p0 = k.RingPicks;
                TalkRing.ForcePick = TalkRing.Pick.Greet; await Frames(3);
                greeted = k.RingPicks == p0 + 1 && k.LastRingLine.StartsWith(shown + ":");
                line = k.LastRingLine;
                TalkRing.ForcePick = TalkRing.Pick.Antagonise; await Frames(3);
                rude = k.RingPicks == p0 + 2 && TalkRing.Mood(npc.Id, 0) == 0;   // +1 then -1
            }
        }
        finally
        {
            k.Feet = null;
            TalkRing.FocusOverride = null; TalkRing.ForcePick = TalkRing.Pick.None;
            Remiris.Art.LivingBodies.Immediate = false;
            P.Movement.Teleport(back, 0f);
            lv.QueueFree(); await Frames(2);
            PacingDirector.Fight.Force(PacingDirector.Fight.Phase.Calm, 0.1f);
        }
        Check(hint && open && greeted && rude,
            "rulings job 8: the open world's crowd has the talk ring: near a townsperson the HUD offers it, holding focus shows Greet and Antagonise (no Ask for ordinary people), each pick answers by their job's name and moves their mood",
            $"who={shown} hint={hint} open={open} prompt='{prompt}' greeted={greeted} ('{line}') rude={rude}", "rulings");
    }
}
