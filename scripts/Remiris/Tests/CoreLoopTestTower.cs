using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>12/31: the ring tower on the way to the moon (Levels/RingTowerPlace.cs, Story/CampaignTower.cs). Runs in tag moon, --moon-only=tower.</summary>
public partial class CoreLoopTest
{
    async Task TowerOnFoot()
    {
        var home = P.GlobalPosition; MoonClean(); StoryFlags.Set("moon.gate_opened"); StoryFlags.Set("moon.climb_heard");
        var lv = Blockout.Build(_main, "ring_tower", new Vector3(5200f, 400f, 5200f), P); await Frames(6); var k = (RingTowerKit)lv.Kit;
        int meshes = k.Place?.FindChildren("*", "MeshInstance3D", true, false).Count ?? 0;
        var drawn = lv.FindChildren("*", "CSGShape3D", true, false).OfType<CsgShape3D>().Where(b => b.IsVisibleInTree() && b.Layers != 0 && b.Operation == CsgShape3D.OperationEnum.Union && b.GetParent() is not CsgShape3D && b.Name != "Flame").Select(b => b.Name.ToString()).ToList();
        Check(k.Place != null && meshes is > 8 and < 40 && k.PlaceTriangles < 90000 && drawn.Count <= 3, "moon the ring tower's look is a small number of pieces, with the plain blocks out of sight", $"meshes={meshes} tris={k.PlaceTriangles} drawn={drawn.Count}: {string.Join(",", drawn.Take(12))}", "moon");
        // up the stair and over every piece with the player's own buttons
        lv.OpenDoor("rt_tower_door");
        P.TeleportTo(k.Way[0].At + Vector3.Up * 0.05f, 0f); await Frames(6); float ground = Ground.GravityScale, half = 1f, top = 1f; string at = ""; int frames = 0, falls = -1; Remiris.Debugging.StepWalker w = null; var fell = new List<string>();
        for (; frames < 60 * 240 && (w == null || !w.Done); frames++)
        {
            if (k.Falls != falls) { if (falls >= 0) fell.Add(at); falls = k.Falls; w?.Release(); w = k.Walker(P, k.WayFrom(P.GlobalPosition)); }
            at = $"{w.Where(P)} up={P.GlobalPosition.Y - k.Base:0.0}";
            if (!w.Tick(P, 1f / 60f)) { fell.Add("stuck " + at); if (fell.Count > 6) break; w.Release(); w = k.Walker(P, k.WayFrom(P.GlobalPosition)); }
            if (P.GlobalPosition.Y - k.Base is > 44f and < 48f) half = Ground.GravityScale; await Frames(1);
        }
        w?.Release(); top = Ground.GravityScale; bool up = P.GlobalPosition.Y > k.GateAt.Y - 0.5f;
        Check(up && fell.Count <= 1 && ground == 1f && half < 0.9f && top < 0.6f, "moon the ring tower can be climbed on foot: the whole stair, then every floating piece to the ring, and the pull weakens on the way", $"up={up} in {frames / 60f:0}s falls={fell.Count} pull={ground:0.00}>{half:0.00}>{top:0.00} last=\"{at}\" {string.Join(" | ", fell)}", "moon");
        // off the last piece: back to the landing halfway, never further
        P.TeleportTo(k.Hung[^2].At.Origin + (k.Hung[^2].At.Origin - k.Centre with { Y = k.Hung[^2].At.Origin.Y }).Normalized() * 4f, 0f); int had = k.Falls; float low = 1e9f;
        for (int i = 0; i < 60 * 8 && k.Falls == had; i++) { await Frames(1); low = Mathf.Min(low, P.GlobalPosition.Y - k.Base); }
        await Frames(20); bool put = k.Falls == had + 1 && P.GlobalPosition.DistanceTo(k.Checkpoint) < 1.5f;
        lv.QueueFree(); await Frames(3);
        Check(put && Ground.GravityScale == 1f && !SkyDriver.OffWorld, "moon a fall from the tower ends on the last landing, and leaving it puts the pull and the sky back", $"put={put} low={low:0} pull={Ground.GravityScale} offworld={SkyDriver.OffWorld}", "moon");
        P.TeleportTo(home, 0f); await Frames(3); MoonClean();
        // in the story: the goodbye, the boat, whoever opens the door, the ring, and the prison with the tower gone
        bool restarts = Campaign.AfterRestarts; Campaign.AfterRestarts = false; string seen = ""; bool opener = false, both = false;
        var c = Campaign.Begin(GetTree().CurrentScene, P, "quest:q_main_sc_5_04");
        for (int i = 0; i < 6000 && c.MoonBuilds == 0; i++)
        {
            if (c.Ui != null && c.Ui.CardOpen) c.Ui.Choice = 0; else if (c.TowerBuilds == 0 && i % 40 == 39) c.DebugComplete();
            if (c.Tower is { Kit: RingTowerKit t } && GodotObject.IsInstanceValid(c.Tower) && !P.CutsceneLock && i % 30 == 0)
            {
                if (!seen.EndsWith(c.Objective)) seen += "/" + c.Objective;
                opener |= t.FlameBody is { Visible: false };
                if (!StoryFlags.Has("moon.gate_opened")) P.TeleportTo(t.FlameAt - Vector3.Back * 2f, Mathf.Pi);
                else if (!StoryFlags.Has("moon.climb_heard")) P.TeleportTo(t.Landings[1], 0f);
                else { P.TeleportTo(t.GateAt, 0f); await Frames(4); if (!t.Talk.Running) t.UseGate(); }
            }
            await Frames(1);
        }
        await Frames(10); both = c.Tower != null; float pull = Ground.GravityScale;
        Check(c.TowerBuilds == 1 && c.MoonBuilds == 1 && !both && opener && StoryFlags.Has(Campaign.FlagThroughRing) && StoryFlags.Has("moon.climb_heard") && Mathf.IsEqualApprox(pull, 1f / LevelTuning.MoonJump) && SkyDriver.OffWorld,
            "moon the ring tower stands between the Flame's goodbye and the prison: somebody opens it, the climb, the ring, then the prison with its own light and pull", $"tower={c.TowerBuilds} moon={c.MoonBuilds} both={both} opener={opener} pull={pull:0.00} goals={seen}", "moon");
        c.Shutdown(); QuestCampaign.Stop(); await Frames(3);
        // a save from before the climb existed, or from inside the prison, is not sent back to the boat
        MoonClean(); StoryFlags.Set("labyrinth.moon.entered"); StoryFlags.Set("scene." + Campaign.GateTalk); c = Campaign.Begin(GetTree().CurrentScene, P, "quest:q_main_sc_5_04");
        for (int i = 0; i < 1500 && c.MoonBuilds == 0; i++) { if (c.Ui != null && c.Ui.CardOpen) c.Ui.Choice = 0; await Frames(1); }
        Check(c.MoonBuilds == 1 && c.TowerBuilds == 0, "moon a save made in the prison comes back to the prison, never to the boat", $"moon={c.MoonBuilds} tower={c.TowerBuilds}", "moon");
        c.Shutdown(); QuestCampaign.Stop(); await Frames(3); Campaign.AfterRestarts = restarts; MoonClean(); P.Inventory.LoadDebugKit(); AgeStage.Set(Age.Adult); P.TeleportTo(home, 0f); await Frames(3);
    }
}
