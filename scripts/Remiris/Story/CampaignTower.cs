using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;

namespace Remiris.Story;

/// <summary>12/31 [DRAFT - Claude]: the ring tower between the Flame's goodbye and the moon prison (data/levels/ring_tower_blockout.json, Oriid's card
/// of 12/02: the ring-shaped tower on the walled island castle is the real moon gate). It was built for the levels and never joined to the story.
/// The boat, the court, whoever opens the door, the climb, and the ring. Nothing fights the player here: it is the held breath before the end.
/// --no-tower goes straight through the gate.</summary>
public partial class Campaign
{
    public static bool TowerOn = !OS.GetCmdlineUserArgs().Contains("--no-tower");
    public const string FlagThroughRing = "moon.entered", TowerName = "The island castle";
    public Blockout Tower { get; private set; }
    bool TowerUp => Tower != null && IsInstanceValid(Tower);
    public int TowerBuilds { get; private set; }
    Node3D _opener;

    /// <summary>From the boat to the ring, on the player's own feet. False when the story moved on underneath it.</summary>
    async Task<bool> TowerClimb(int g, string quest)
    {
        if (!TowerOn || StoryFlags.Has(FlagThroughRing) || StoryFlags.Has("labyrinth.moon.entered")) return true;
        CloseSliceRooms();
        await CoverForBuild(g, "ring tower");
        if (!Alive(g)) { Remiris.UI.LoadVeil.LiftWhenSettled("ring tower"); return false; }
        ClearMarkers(); ClearEnemies(); FreeWaiter();
        Tower = Blockout.Build(_root, "ring_tower", Center + WorldHome.Lift + new Vector3(0f, 60f, -16700f), _kid);
        TowerBuilds++;
        Level = Tower; Location = TowerName;
        await Frame(); await Frame();
        if (!Alive(g) || !TowerUp || Tower.Kit is not RingTowerKit k) return false;
        bool through = false; k.ToMoon += () => through = true;
        var at = Tower.Entry("rt_landing"); float yaw = Tower.GlobalRotation.Y + Mathf.Pi;
        _kid.RespawnAt(at + Vector3.Up * 0.05f, yaw); _kid.SetReturnPoint(at + Vector3.Up * 0.05f, yaw); _kid.Velocity = Vector3.Zero;
        if (StoryFlags.Has("moon.gate_opened")) { Tower.SetState("moon.gate_opened"); Tower.OpenDoor("rt_tower_door"); }
        TryPlacePending(quest); k.TakeUp(_kid.GlobalPosition);
        // whoever opens it stands there in the flesh
        _opener = Stand(k.Opener());
        if (_opener != null) { _opener.GlobalPosition = k.FlameAt; _opener.LookAt(k.FlameAt + Tower.GlobalBasis.Z * 5f, Vector3.Up); if (k.FlameBody != null) k.FlameBody.Visible = false; k.Talk.AnchorFor = who => SpeakerBody(who); }
        var c = Companion.Instance;
        if (c != null && IsInstanceValid(c)) c.GlobalPosition = _kid.GlobalPosition + new Vector3(1.6f, 0f, -1.2f); else Companion.SpawnBeside(_root, _kid);
        Remiris.UI.LoadVeil.LiftWhenSettled("ring tower");
        // the last night, for whoever the player loves: it is said here, behind the castle's wall
        if (!StoryFlags.Has("moon.gate_opened"))
            foreach (var id in EndingRun.Companions.Append("wade"))
                foreach (var t in new[] { $"ec_romance_{id}_gate", $"rm_{id}_moon" }) { await Scene(g, t, CompanionNames.GetValueOrDefault(id, "")); if (!Alive(g) || !TowerUp) return false; }
        while (Alive(g) && TowerUp && !through && !StoryFlags.Has(FlagThroughRing))
        {
            float up = _kid.GlobalPosition.Y - k.Base;
            Objective = StoryDraft.Get(!StoryFlags.Has("moon.gate_opened") ? "5.tower_court" : up > k.Rise - 1f ? "5.tower_gate" : up > k.Hung[0].At.Origin.Y - k.Base - 3f ? "5.tower_above" : "5.tower_climb").Body;
            if (!k.Talk.Running) Ui.Prompt = up > k.Rise - 1f && _kid.GlobalPosition.DistanceTo(k.GateAt) < 2.6f ? "E: the ring" : "";
            if (_skip)
            {   // a skip steps through the ring
                _skip = false; k.Talk.Abort();
                foreach (var f in new[] { "moon.gate_opened", "moon.climb_heard", FlagThroughRing }) StoryFlags.Set(f);
            }
            await Frame();
        }
        while (Alive(g) && TowerUp && k.Talk.Running) { if (_skip) { _skip = false; k.Talk.Abort(); } await Frame(); }
        Ui.Prompt = "";
        return Alive(g) && TowerUp;   // the prison takes the tower down behind its own cover (OpenMoon)
    }

    /// <summary>Taken out of the tree at once: its sky and its light pull have to be put back before the next place sets its own.</summary>
    void CloseTower()
    {
        if (_opener != null && IsInstanceValid(_opener)) { Speakers.Remove(_opener); _opener.QueueFree(); }
        _opener = null;
        if (TowerUp) { if (Level == Tower) Level = null; Tower.GetParent()?.RemoveChild(Tower); Tower.QueueFree(); }
        Tower = null;
        if (Location == TowerName) Location = "Lumen Ring";
    }
}
