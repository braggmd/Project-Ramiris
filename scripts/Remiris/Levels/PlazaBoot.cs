using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;

namespace Remiris.Levels;

/// <summary>v10 recenter (plan job 3): the Lumen Ring plaza's boot node, which replaces the old plaza Festival run
/// (PrologueDirector). The Festival is now the campaign's first chapter on the Festival course (New Game), so the plaza
/// only hosts the campaign and Lockdown Day 1. On load it: reads the plaza's patrol/route/checkpoint markers, gives
/// the Thralls their steering circles from the plaza geometry, builds the plaza's lights and dressing, then starts
/// whatever was queued (a loaded save, a campaign chapter, or Lockdown Day 1). The hide spots stay its children.</summary>
public partial class PlazaBoot : Node3D
{
    public static PlazaBoot Instance { get; private set; }
    public readonly Dictionary<string, List<Vector3>> Loops = new();
    public readonly Dictionary<string, List<Vector3>> Routes = new();
    public readonly Dictionary<string, Vector3> Checkpoints = new();
    public readonly Dictionary<string, Vector3> Goals = new();
    public static int Loads { get; private set; }

    public override void _EnterTree() => Instance = this;

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
        EnemyAI.SteerCircles.Clear();
        if (LightSystem.Root != null && GetParent() != null && LightSystem.Root == GetParent()) LightSystem.Clear();
        AttackToken.Reset();
    }

    public override void _Ready()
    {
        foreach (var loop in GetNodeOrNull("Patrols")?.GetChildren().OfType<Node3D>() ?? Enumerable.Empty<Node3D>())
            Loops[loop.Name] = loop.GetChildren().OfType<Node3D>().Select(m => m.GlobalPosition).ToList();
        foreach (var r in GetNodeOrNull("Routes")?.GetChildren().OfType<Node3D>() ?? Enumerable.Empty<Node3D>())
            Routes[r.Name] = r.GetChildren().OfType<Node3D>().Select(m => m.GlobalPosition).ToList();
        foreach (var m in GetParent()?.GetNodeOrNull("Markers")?.GetChildren().OfType<Node3D>() ?? Enumerable.Empty<Node3D>())
        {
            string n = m.Name;
            if (n == "Checkpoint_PlazaStart" || n.StartsWith("Checkpoint_Prologue")) Checkpoints[n] = m.GlobalPosition;
            if (n.StartsWith("Goal_")) Goals[n] = m.GlobalPosition;
        }
        // Thrall steering circles from the plaza geometry (round obstacles + small posts / props)
        var circles = new List<(Vector3, float)>();
        foreach (var n in GetParent()?.GetNodeOrNull("Level")?.GetChildren() ?? new Godot.Collections.Array<Node>())
        {
            if (n is CsgCylinder3D cy && cy.UseCollision && cy.Radius >= 0.5f && cy.Radius < 20f && cy.GlobalPosition.Y + cy.Height * 0.5f > 0.3f)
                circles.Add((cy.GlobalPosition, cy.Radius));
            else if (n is CsgBox3D bx && bx.UseCollision && bx.Size.X < 2f && bx.Size.Z < 2f && bx.Size.Y > 2f)
                circles.Add((bx.GlobalPosition, new Vector2(bx.Size.X, bx.Size.Z).Length() * 0.5f));
        }
        foreach (var n in GetParent()?.GetNodeOrNull("Props")?.GetChildren().OfType<Node3D>() ?? Enumerable.Empty<Node3D>())
            if (n.Name.ToString().Contains("Conduit") && n.GlobalPosition.Y < 0.5f) circles.Add((n.GlobalPosition, 0.9f));
        EnemyAI.SetSteerCircles(circles);
        CallDeferred(MethodName.BuildWorld);
        if (SaveSystem.Pending != null) CallDeferred(MethodName.ApplyPendingLoad);
        else if (Remiris.Story.Campaign.PendingChapter != null) CallDeferred(MethodName.StartCampaign);
        else if (Remiris.Story.LockdownDay1.Pending) { Remiris.Story.LockdownDay1.Pending = false; CallDeferred(MethodName.StartLockdown); }
    }

    void BuildWorld()
    {
        if (!IsInsideTree()) return;
        LightSystem.Build(GetParent());
        FestivalDressing.Build(GetParent());
        PlazaEdge.Build(GetParent());   // 12/16: unseen walls at the rim and the exit roads' ends (no more walking off the world)
    }

    PlayerController FindKid() => Remiris.Coop.PlayableRoster.Seat1(GetTree()) ?? GetParent().GetNodeOrNull<PlayerController>("Player");

    void StartCampaign()
    {
        var ch = Remiris.Story.Campaign.PendingChapter; Remiris.Story.Campaign.PendingChapter = null;
        if (Remiris.Story.Campaign.PendingRebirth is { } soul) { Remiris.Story.Campaign.PendingRebirth = null; Rebirth.Apply(soul); }   // 12/13: the echo's next life
        if (Remiris.Story.Campaign.PendingOrigin is { Length: > 0 } origin) { Remiris.Story.Campaign.PendingOrigin = null; Remiris.Story.WorldState.Set("origin", origin); }   // the title's origin pick (12/16)
        var kid = FindKid(); if (kid != null && ch != null) { Remiris.Story.LateStart.Soul(ch); Remiris.Story.Campaign.Begin(GetParent(), kid, ch); Remiris.Story.LateStart.Apply(); }
    }

    void StartLockdown() { var kid = FindKid(); if (kid != null) Remiris.Story.LockdownDay1.Begin(GetParent(), kid); }

    /// <summary>A save picked on the title or pause menu. Campaign saves resume at their chapter. Saves from the old
    /// plaza run (phase festival, cutscene or flee) start the campaign's Festival chapter, which replaced that run.</summary>
    void ApplyPendingLoad()
    {
        var s = SaveSystem.Pending;
        SaveSystem.Pending = null;
        if (s == null) return;
        Remiris.Systems.SaveV2.AfterRead(s);   // lifts an older save to v2 before its flags load
        if (System.Enum.TryParse<Difficulty>(s.Difficulty, out var diff)) StealthTuning.Mode = diff;
        Remiris.Systems.Rewind.Prepare();   // 12/13: Remember or Clean load reads the soul before the save goes in
        StoryFlags.Load(s.Flags);
        Remiris.Shared.SaveFlags.EarlyPowers = s.EarlyPowers;
        PlaythroughSeed.Restore(s.SeedHex, PlaythroughSeed.ParseMap(s.SeedResolved), (s.SeedOverrides ?? "").Split(',', System.StringSplitOptions.RemoveEmptyEntries), s.SeedSource);
        var kid = FindKid();
        if (kid == null) return;
        string chapter = s.Phase == "campaign" && !string.IsNullOrEmpty(s.Checkpoint) ? s.Checkpoint : global::Remiris.UI.TitleScreen.NewGameChapter;
        // 12/13 saves lane: the campaign save carries the character sheet now (Soul XP, skills, pack and hands), the play
        // time, and for a save made in free play the spot to come back to
        if (s.Character.Length > 0) Remiris.Levels.WorldSaves.ApplyCharacter(kid, s.Character);
        if (s.PlayTime > 0f) Remiris.Levels.WorldSaves.PlayTime = s.PlayTime;
        var line = Remiris.Systems.Rewind.Finish(s);
        Remiris.Story.Campaign.PendingPlace = s.Exact && chapter.StartsWith("quest:") ? (new Vector3(s.X, s.Y, s.Z), s.Yaw, chapter) : null;
        Remiris.Story.Campaign.Begin(GetParent(), kid, chapter);
        if (line.Length > 0) kid.Post(line);
        Loads++;
    }
}
