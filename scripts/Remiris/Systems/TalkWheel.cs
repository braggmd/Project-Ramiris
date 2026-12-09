using System.Collections.Generic;
using System.Linq;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>Plan job 8 (12/09): the main cast's talk wheel (Oriid 12/06, Mass Effect ideas: kind up, hard down,
/// Investigate and reasoning spokes on the left, the full line shown before it is said, timed interrupts). Places a
/// node's options on spokes. Right side: kind (up), neutral (middle), hard (down). Left side: investigate (up),
/// reason (middle), more questions below. Interrupts never sit on the wheel.</summary>
public static class TalkWheel
{
    public enum Slot { RightUp, Right, RightDown, LeftUp, Left, LeftDown }
    public sealed record Spoke(int Index, Slot Slot, string Tone, string Short, string Full);
    public const float DefaultWindow = 3f;
    public const int ShortWords = 6;

    public static string ToneOf(Dialogue.Option o)
    {
        if (o.Tone.Length > 0) return o.Tone;
        if (o.Heart == "good") return "kind";
        if (o.Heart == "evil") return "hard";
        return o.Text.TrimEnd().EndsWith("?") ? "investigate" : "";
    }

    /// <summary>The spoke's paraphrase: the data's short text, else the line's first words.</summary>
    public static string ShortOf(Dialogue.Option o)
    {
        if (o.Short.Length > 0) return o.Short;
        var words = o.Text.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
        return words.Length <= ShortWords ? o.Text : string.Join(" ", words.Take(ShortWords)).TrimEnd(',', '.', ';', ':') + "...";
    }

    /// <summary>The wheel for a node's options (indices into the given list). Interrupts are left out; spokes that
    /// would collide move to the next free slot on the same side, then the other side.</summary>
    public static List<Spoke> Arrange(IReadOnlyList<Dialogue.Option> opts)
    {
        var taken = new HashSet<Slot>();
        var list = new List<Spoke>();
        Slot[] right = { Slot.RightUp, Slot.Right, Slot.RightDown }, left = { Slot.LeftUp, Slot.Left, Slot.LeftDown };
        // the strongest wishes first so kind and hard keep their places
        var order = Enumerable.Range(0, opts.Count).Where(i => !opts[i].Interrupt)
            .OrderBy(i => ToneOf(opts[i]) switch { "kind" => 0, "hard" => 1, "investigate" => 2, "reason" => 3, _ => 4 }).ThenBy(i => i);
        foreach (int i in order)
        {
            var o = opts[i]; string tone = ToneOf(o);
            Slot want = tone switch { "kind" => Slot.RightUp, "hard" => Slot.RightDown, "investigate" => Slot.LeftUp, "reason" => Slot.Left, _ => Slot.Right };
            var side = right.Contains(want) ? right : left;
            var other = side == right ? left : right;
            Slot? at = !taken.Contains(want) ? want : side.Concat(other).Cast<Slot?>().FirstOrDefault(s => !taken.Contains(s!.Value));
            if (at == null) break;   // more than six: the rest wait for the next node
            taken.Add(at.Value);
            list.Add(new Spoke(i, at.Value, tone, ShortOf(o), o.Text));
        }
        return list.OrderBy(s => (int)s.Slot).ToList();
    }

    /// <summary>The interrupt this node offers while its line plays (index, window seconds), or null.</summary>
    public static (int index, float window)? InterruptOf(IReadOnlyList<Dialogue.Option> opts)
    {
        for (int i = 0; i < opts.Count; i++) if (opts[i].Interrupt) return (i, opts[i].Window > 0f ? opts[i].Window : DefaultWindow);
        return null;
    }

    /// <summary>The wheel slot a stick or key direction points at (x right, y down), or null in the dead zone.</summary>
    public static Slot? SlotFor(float x, float y, float dead = 0.45f)
    {
        if (x * x + y * y < dead * dead) return null;
        bool r = x >= 0f;
        float a = System.MathF.Atan2(-y, System.MathF.Abs(x));   // up is positive
        int band = a > 0.45f ? 0 : a < -0.45f ? 2 : 1;
        return (Slot)((r ? 0 : 3) + band);
    }
}
