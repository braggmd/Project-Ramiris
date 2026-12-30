using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Levels;

/// <summary>Design audit 12/16, blocker 1 (Oriid's card 12/16: "move the story into the open-world level now, one district
/// at a time"). [DRAFT - Claude] Until now a New Game played in the Lumen Ring plaza diorama alone, and everything the open
/// world owns (shop doors, the people on their schedules, the written-but-silent talks, the city works people, bounties,
/// traders, the waystones, the map) hung on the `world` level, which only a dev switch loaded.
///
/// The world is now the campaign's home. The plaza is the heart of the Lumen Ring: the world level is built round it in
/// the same scene (the city's centre is the plaza's centre), the plaza's six exit roads run out into the Ring's streets,
/// and the districts beyond open one at a time as the story reaches them (Story/CampaignWorld.cs holds the order and the
/// gates). The pocket places the campaign builds (labyrinths, arenas, trial courses) are lifted high above the map while
/// the world stands, and the world is put away (hidden, not ticking) while the player is up in one.
///
/// `--no-world` plays the campaign as it was (plaza only). The test harness keeps it quiet; the world-home checks turn it on.</summary>
public static class WorldHome
{
    /// <summary>Tests: the plaza-only campaign unless a check turns the world on.</summary>
    public static bool Quiet;
    public static bool On => !Quiet && !OS.GetCmdlineUserArgs().Contains("--no-world");

    /// <summary>True while <see cref="Build"/> raises the world round the plaza: the region kit reads it as it builds and
    /// keeps the plaza's footprint and its exit lanes clear.</summary>
    public static bool BuildingHeart { get; private set; }
    /// <summary>The plaza's exit roads as flat unit directions from its centre (set before the build). The Ring hub's roof
    /// run (east, +X) is kept clear the same way.</summary>
    public static readonly List<(string Name, Vector3 Dir)> Lanes = new();

    /// <summary>The campaign's world (round the plaza), or null.</summary>
    public static Blockout Level { get; private set; }
    public static RegionKit Kit => Open ? Level.Kit as RegionKit : null;
    public static bool Open => Level != null && GodotObject.IsInstanceValid(Level) && !Level.IsQueuedForDeletion();
    /// <summary>The world is put away: the player is up in a pocket place.</summary>
    public static bool Away { get; private set; }
    /// <summary>How far above the map the campaign's pocket places stand while the world is open (zero without it).</summary>
    public static Vector3 Lift => Open ? Vector3.Up * Constants.WorldPocketLift : Vector3.Zero;
    /// <summary>How long the last build took (the loading cover is up while it runs).</summary>
    public static int LastBuildMs { get; private set; }
    /// <summary>Worlds built this session (tests).</summary>
    public static int Builds { get; private set; }

    /// <summary>The plaza's exits by the district the road really leads to in the world (the diorama's own signs were laid
    /// out before the map was: its "Warrenrow" road points at the Crown Terraces). Sign node name to the new text.</summary>
    public static readonly Dictionary<string, string> SignText = new()
    {
        ["Sign_Crown"] = "CIVIC HEART · PARKSIDE",
        ["Sign_Warrenrow"] = "CROWN TERRACES",
        ["Sign_Veinworks"] = "INKWARD",
        ["Sign_Processional"] = "VEINWORKS",
        ["Sign_Dustveil"] = "DUSTVEIL",
        ["Sign_Citadel"] = "CITADEL SPINE · WARRENROW",
    };

    /// <summary>Is a flat offset from the plaza's centre inside the plaza's footprint or on one of its lanes out?
    /// <paramref name="r"/> is the thing's own radius.</summary>
    public static bool HeartBlocked(Vector3 fromCentre, float r)
    {
        var p = new Vector2(fromCentre.X, fromCentre.Z);
        if (p.Length() - r < Constants.WorldHeartClear) return true;
        foreach (var (_, dir) in Lanes)
        {
            var d = new Vector2(dir.X, dir.Z);
            float along = p.Dot(d);
            if (along <= 0f || along - r > Constants.WorldHeartLaneLength) continue;
            if (Mathf.Abs(p.X * d.Y - p.Y * d.X) < Constants.WorldHeartLaneHalf + r) return true;
        }
        return false;
    }

    static void ReadLanes(Node plaza)
    {
        Lanes.Clear();
        var level = plaza?.GetNodeOrNull("Level");
        if (level != null)
            foreach (var exit in level.GetChildren().OfType<CsgBox3D>().Where(b => b.Name.ToString().StartsWith("Exit_")))
            {
                var mid = OriginalOf(exit).Origin with { Y = 0f };
                if (mid.LengthSquared() > 1f) Lanes.Add((exit.Name.ToString(), mid.Normalized()));
            }
        Lanes.Add(("RoofRun", Vector3.Right));   // the Ring hub's roofs course leaves the east terrace outward
    }

    const string MetaOriginal = "world_home_original";
    static Transform3D OriginalOf(CsgBox3D exit) => exit.HasMeta(MetaOriginal) ? exit.GetMeta(MetaOriginal).AsTransform3D() : exit.Transform;

    /// <summary>Raise the world round the plaza (the plaza scene's root, centred on the origin). Returns the level, or the
    /// one already standing.</summary>
    public static Blockout Build(Node plaza, PlayerController player)
    {
        if (Open) return Level;
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        ReadLanes(plaza);
        BuildingHeart = true;
        var centre = plaza is Node3D p3 && p3.IsInsideTree() ? p3.GlobalPosition : Vector3.Zero;   // the campaign's plaza is at the origin; tests build one elsewhere
        try { Level = Blockout.Build(plaza, "world", centre + Vector3.Down * Constants.WorldHeartDrop, player, spawnFoes: false); }
        finally { BuildingHeart = false; }
        Away = false;
        Builds++;
        OpenPlaza(plaza);
        LastBuildMs = (int)((System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000L / System.Diagnostics.Stopwatch.Frequency);
        GD.Print($"[world-home] the world stands round the plaza ({LastBuildMs} ms)");
        return Level;
    }

    /// <summary>The world goes (the campaign ended or was restarted): the plaza is a closed diorama again.</summary>
    public static void Close(Node plaza)
    {
        if (Level != null && GodotObject.IsInstanceValid(Level)) Level.QueueFree();
        Level = null; Away = false;
        if (plaza != null && GodotObject.IsInstanceValid(plaza)) ClosePlaza(plaza);
    }

    /// <summary>Put the world away while the player is up in a pocket place (a labyrinth, an arena, a trial course), and
    /// bring it back when they come down. Hidden and not ticking: nothing of the map shows under a labyrinth, no beast
    /// spawns under an arena.</summary>
    public static void SetAway(bool away)
    {
        if (!Open || Away == away) return;
        Away = away;
        Level.Visible = !away;
        Level.ProcessMode = away ? Node.ProcessModeEnum.Disabled : Node.ProcessModeEnum.Inherit;
    }

    // ------------------------------------------------------------------ the plaza, opened to the streets
    /// <summary>The plaza's six exit roads become shallow ramps down to the street (four of them climbed or dropped four
    /// metres to nowhere), the unseen rim and road-end walls go (there is a city past them now), and the signs name
    /// where each road leads on the map.</summary>
    static void OpenPlaza(Node plaza)
    {
        var level = plaza?.GetNodeOrNull("Level");
        if (level == null) return;
        foreach (var exit in level.GetChildren().OfType<CsgBox3D>().Where(b => b.Name.ToString().StartsWith("Exit_")))
        {
            if (!exit.HasMeta(MetaOriginal)) exit.SetMeta(MetaOriginal, exit.Transform);
            var orig = OriginalOf(exit);
            var mid = orig.Origin with { Y = 0f };
            if (mid.LengthSquared() < 1f) continue;
            var dir = mid.Normalized();
            float half = exit.Size.Z * 0.5f, rMid = mid.Length();
            // the road's top runs from the plaza floor (0) at its inner end to just under the street at its outer end
            var inner = dir * (rMid - half); var outer = dir * (rMid + half) + Vector3.Down * (Constants.WorldHeartDrop + Constants.WorldHeartRampSink);
            var along = (outer - inner).Normalized();
            var basis = Basis.LookingAt(-along, Vector3.Up);   // local +Z runs outward, down the ramp
            exit.Transform = new Transform3D(basis, (inner + outer) * 0.5f - basis.Y * exit.Size.Y * 0.5f);
        }
        if (plaza.GetNodeOrNull<Node3D>(PlazaEdge.RootName) is { } edge) { edge.Name = PlazaEdge.RootName + "_Closed"; edge.QueueFree(); }
        if (plaza.GetNodeOrNull<Node3D>("Signs") is { } signs)
            foreach (var (node, text) in SignText)
                if (signs.GetNodeOrNull<Label3D>(node) is { } l)
                {
                    if (!l.HasMeta(MetaOriginal)) l.SetMeta(MetaOriginal, l.Text);
                    l.Text = text;
                    foreach (var g in plaza.GetTree().GetNodesInGroup(Remiris.Art.BlockLook.GateGroup).OfType<Label3D>()) if (plaza.IsAncestorOf(g) && g.GetMeta("sign").AsString() == node) g.Text = text;   // the plate on the gate itself
                }
    }

    static void ClosePlaza(Node plaza)
    {
        var level = plaza.GetNodeOrNull("Level");
        if (level == null) return;
        foreach (var exit in level.GetChildren().OfType<CsgBox3D>().Where(b => b.HasMeta(MetaOriginal)))
        {
            exit.Transform = exit.GetMeta(MetaOriginal).AsTransform3D();
            exit.RemoveMeta(MetaOriginal);
        }
        if (plaza.GetNodeOrNull<Node3D>("Signs") is { } signs)
            foreach (var l in signs.GetChildren().OfType<Label3D>().Where(l => l.HasMeta(MetaOriginal)))
            {
                l.Text = l.GetMeta(MetaOriginal).AsString();
                l.RemoveMeta(MetaOriginal);
            }
        PlazaEdge.Build(plaza);
    }
}
