using Godot;
using Remiris.Movement;

namespace Remiris.Levels;

/// <summary>Traversal lane (12/10): the kids' play corner on the west side of the plaza, off the escape's line (Oriid
/// 12/06 "Wonder and play" opening; 12/09 "explore the festival as kids"). [DRAFT - Claude] layout, all optional:
/// <list type="bullet">
/// <item>the dais's east side is a marked ledge (1.4 m): the child hangs, shimmies and climbs onto the dais;</item>
/// <item>a festival swing: a rope from a timber frame, caught with a jump from a crate;</item>
/// <item>a balance beam between two crates, a rail at knee height.</item>
/// </list>
/// The same moves work for the adult body. Nothing here is a beat or a gate.</summary>
public partial class FestivalCourse
{
    public static readonly Vector2 PlaySwingAt = new(-24f, 4f);   // file frame (x east, z north)
    public const float PlaySwingTop = 5.4f, PlaySwingRope = 3.4f;

    void BuildPlay(Node geo)
    {
        var play = new Node3D { Name = "Play" };
        geo.AddChild(play);
        // the dais's east side (x = 6, z 13..19): outward is file +x
        var outE = F(1f, 0f) - F(0f, 0f);
        play.AddChild(TraverseSpot.Ledge("fest_dais_east", F(6f, 13f, 1.4f), F(6f, 19f, 1.4f), outE));
        // the festival swing: two posts and a beam (x -26..-22 at z 4), a rope in the middle; a crate to jump from
        var (sx, sz) = (PlaySwingAt.X, PlaySwingAt.Y);
        Span(geo, "PlaySwingPostW", sx - 2.15f, sx - 1.85f, sz - 0.15f, sz + 0.15f, 0f, PlaySwingTop, Wood);
        Span(geo, "PlaySwingPostE", sx + 1.85f, sx + 2.15f, sz - 0.15f, sz + 0.15f, 0f, PlaySwingTop, Wood);
        Span(geo, "PlaySwingBeam", sx - 2.15f, sx + 2.15f, sz - 0.12f, sz + 0.12f, PlaySwingTop - 0.24f, PlaySwingTop, Wood);
        play.AddChild(TraverseSpot.SwingRope("fest_swing", F(sx, sz, PlaySwingTop - 0.24f), PlaySwingRope));
        Span(geo, "PlaySwingCrate", sx - 0.6f, sx + 0.6f, sz - 3.6f, sz - 2.4f, 0f, 0.9f, Wood);
        // the balance beam: crate to crate along z (x -30, z -8..2), knee height
        Span(geo, "PlayBeamCrateS", -30.6f, -29.4f, -9.2f, -8f, 0f, 0.6f, Wood);
        Span(geo, "PlayBeamCrateN", -30.6f, -29.4f, 2f, 3.2f, 0f, 0.6f, Wood);
        play.AddChild(TraverseSpot.RopeLine("fest_beam", F(-30f, -8f, 0.6f), F(-30f, 2f, 0.6f), rail: true));
        // plan phase 2 (12/10): glints along the beam and in the swing's arc, and a relic on the dais behind the stand
        Glint.Trail(play, "fest_beam", F(-30f, -7f, 0.6f), F(-30f, 1f, 0.6f), 5, 0.5f);
        Glint.Trail(play, "fest_swing", F(sx, sz - 2.2f, PlaySwingTop - PlaySwingRope - 0.4f), F(sx, sz + 2.2f, PlaySwingTop - PlaySwingRope - 0.4f), 3, 0f);
        Glint.Trail(play, "fest_dais", F(5f, 14f, 1.4f), F(5f, 18f, 1.4f), 3, 0.5f);
        var page = new RelicPickup { Name = "Relic_festival_page", Id = "rl_festival_page" };
        play.AddChild(page);
        page.Position = F(3.5f, 18.5f, 1.4f + 0.8f);
    }
}
