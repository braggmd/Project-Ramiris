using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Player;
using Remiris.Story;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>12/13 (Ch1-2 slice pass, round 2): a quest talk in another district waits at its plaza gate. Tag: places.</summary>
    async Task PlaceWalkTests()
    {
        var plaza = GD.Load<PackedScene>("res://scenes/lumen_ring_plaza.tscn").Instantiate<Node3D>();
        var signs = plaza.GetNodeOrNull<Node3D>("Signs");
        var missingSigns = Campaign.PlaceGates.Values.Select(v => v.Sign).Distinct().Where(sg => signs?.GetNodeOrNull(sg) == null).ToList();
        plaza.QueueFree();
        bool gated = Campaign.PlaceGates.ContainsKey("inkward") && Campaign.PlaceGates.ContainsKey("veinworks") && !Campaign.PlaceGates.ContainsKey("lumen_ring") && !Campaign.PlaceGates.ContainsKey("lucendra");

        // a real walk on the plaza: the first writ job waits at the Veinworks gate (New Game starts at the Processional stair, so Inkward is already in reach)
        var saved = StoryFlags.All.ToList();
        var holder = GD.Load<PackedScene>("res://scenes/lumen_ring_plaza.tscn").Instantiate<Node3D>();
        AddChild(holder);
        await Frames(20);
        var kid = holder.GetNodeOrNull<PlayerController>("Player");
        bool sawWaiter = false, sawGoal = false; string note = "";
        Campaign c = null;
        try
        {
            QuestLog.Reset(); StoryFlags.ClearPrefix("campaign."); StoryFlags.ClearPrefix("scene.");
            if (kid != null) c = Campaign.Begin(holder, kid, "quest:q_main_ch2_first_job");
            for (int i = 0; c != null && i < 1500 && IsInstanceValid(c) && c.PlacesWalked == 0; i++)
            {
                if (c.Ui != null && c.Ui.CardOpen) { c.Ui.Choice = 0; await Frames(1); continue; }
                var w = c.GetNodeOrNull<Node3D>("Waiter");
                if (w != null && !sawWaiter)
                {
                    sawWaiter = (string)w.GetMeta("who", "") == "Aldric Sterling";
                    sawGoal = c.Objective == QuestText.Goal("q_main_ch2_first_job");
                    note = $"who={w.GetMeta("who", "")} at={w.GlobalPosition} objective=\"{c.Objective}\"";
                    c.DebugComplete();
                }
                else if (i % 40 == 39) c.DebugComplete();
                await Frames(1);
            }
        }
        finally
        {
            if (c != null && IsInstanceValid(c)) note += $" walked={c.PlacesWalked} last={c.LastPlaceWalked}";
            bool ok = c != null && c.PlacesWalked >= 1 && c.LastPlaceWalked == "veinworks";
            if (c != null && IsInstanceValid(c)) c.Shutdown();
            await Frames(3);
            holder.QueueFree();
            await Frames(2);
            Remiris.Systems.QuestCampaign.Stop();
            QuestLog.Reset();
            StoryFlags.Load(saved);
            Check(missingSigns.Count == 0 && gated && ok && sawWaiter && sawGoal,
                "places: a quest talk in another district waits at the plaza gate that leads there, the speaker standing under a marker with the journal goal on the HUD (the warehouse job waits at the Veinworks gate; a player already at a gate is not sent back)",
                $"signs missing=[{string.Join(",", missingSigns)}] gated={gated} {note}", "places");
        }
    }
}
