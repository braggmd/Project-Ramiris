using System.Linq;
using Godot;
using Remiris.Systems;

namespace Remiris.Levels;

/// <summary>Plan job 8 (12/09): the talk ring on the open world's crowds, for both seats. Townsfolk are tier 1, the crowd (Greet and
/// Antagonise) unless talk_ring.json or a talk spot names them higher; their answer floats over them and the ring's line
/// sits on that seat's own HUD. Antagonising runs the shove rule with this level's guards as witnesses. Each seat reads
/// its own pad (CoopInput). Talks proper stay with the talk spots and the campaign.</summary>
public partial class RegionKit
{
    public string LastRingLine { get; private set; } = "";
    public int RingPicks { get; private set; }
    readonly System.Collections.Generic.Dictionary<int, (Npc n, ulong frame)> _ringNear = new();

    /// <summary>Someone in the crowd can be talked to here: out and about, not fleeing, not panicking, in reach.</summary>
    public Npc RingTarget(Node3D who)
    {
        if (who == null || !IsInstanceValid(who)) return null;
        var me = who.GlobalPosition;
        return Npcs.Where(n => n.Body != null && IsInstanceValid(n.Body) && n.Body.Visible && n.Errand == null && n.Word is not ("home" or "fleeing") && !Panicking(n)
                               && (n.Body.GlobalPosition with { Y = 0 }).DistanceTo(me with { Y = 0 }) <= TalkRing.Reach)
                   .OrderBy(n => (n.Body.GlobalPosition with { Y = 0 }).DistanceTo(me with { Y = 0 })).FirstOrDefault();
    }

    /// <summary>A townsperson's name on screen: their job, title-cased ("lamp_trimmer" = "Lamp Trimmer").</summary>
    public static string ShownName(Npc n)
    {
        string j = string.IsNullOrEmpty(n?.Job) ? "Passer-by" : n.Job.Replace('_', ' ');
        return string.Join(" ", j.Split(' ', System.StringSplitOptions.RemoveEmptyEntries).Select(w => char.ToUpperInvariant(w[0]) + w[1..]));
    }

    bool GuardWitness(Vector3 at) =>
        Npcs.Any(n => n.Body != null && IsInstanceValid(n.Body) && (n.Job ?? "").Contains("guard") && n.Word != "home"
                      && n.Body.GlobalPosition.DistanceTo(at) <= Remiris.Shared.Constants.LawWitnessRange);

    /// <summary>Every frame, for each seat.</summary>
    void RingStep()
    {
        foreach (var node in GetTree().GetNodesInGroup("player"))
        {
            if (node is not Remiris.Player.PlayerController p || !IsInstanceValid(p) || p.InCombat || p.Hud == null) continue;
            // the nearest person is looked up every few frames (the crowd can be large); input is read every frame
            if (!_ringNear.TryGetValue(p.Seat, out var c) || Engine.GetProcessFrames() - c.frame >= 6 || c.n?.Body == null || !IsInstanceValid(c.n.Body))
                _ringNear[p.Seat] = c = (RingTarget(p), Engine.GetProcessFrames());
            var n = c.n;
            if (n == null) continue;
            string shown = ShownName(n), kind = TalkRing.KindOf(n.Job);
            p.MarkTalkTarget();
            if (p.Seat == 0) Remiris.Story.CombatPrompts.Show(p, TalkRing.TeachCard);
            if (!TalkRing.FocusHeld(p))
            {
                p.Hud.SetRingPrompt(TalkRing.HintFor(shown, false));
                // 12/13: when the city's crowd has an opinion of you, passers-by say so
                if (TalkRing.CrowdBark(n.Id, shown, kind) is { Length: > 0 } bark) { LastRingLine = bark; Say(n, bark); }
                continue;
            }
            const int tier = TalkRing.Crowd;   // crowds: Greet and Antagonise (Oriid 12/06: no Ask for ordinary people; tier 1 since 12/13)
            p.Hud.SetRingPrompt(TalkRing.PromptFor(shown, tier));
            string line = "";
            switch (TalkRing.ReadPick(tier, p.Seat))
            {
                case TalkRing.Pick.Greet: line = TalkRing.Greet(n.Id, kind, shown); break;
                case TalkRing.Pick.Antagonise:
                    var r = TalkRing.Antagonise(n.Id, kind, n.Body.GlobalPosition, GuardWitness, shown);
                    line = r.ReactionLine.Length > 0 ? $"{r.Line}  {r.ReactionLine}" : r.Line;
                    break;
            }
            if (line.Length == 0) continue;
            LastRingLine = line; RingPicks++;
            Say(n, line);   // over their head
        }
    }
}
