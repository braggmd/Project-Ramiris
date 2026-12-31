using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>12/31, the leader hunts in the gallery over the core (Levels/CoreRing.cs, Story/CampaignCoreRing.cs). Tag: corering.</summary>
public partial class CoreLoopTest
{
    async Task CoreRingTests()
    {
        const string tag = "corering";
        ReleaseAll(); float off = 0f; var told = new List<string>();
        async Task<CoreRing> Up(params string[] who)
        {
            told.Clear(); off += 300f; var r = CoreRing.Raise(_main, new Vector3(-45000f - off, 600f, -9000f), P, who); r.Tell = told.Add;
            await Frames(6); P.ClearCrouch(); P.Health.Heal(999f); P.TeleportTo(r.W(new(0f, 0.06f, 13.4f)), 0f); await Frames(4); r.Begin(); return r;
        }
        async Task Gone(CoreRing r) { foreach (var h in r.Hulks) if (IsInstanceValid(h.E)) h.E.QueueFree(); r.QueueFree(); await Frames(3); }
        async Task<bool> Until(float s, System.Func<bool> done) { for (int i = 0; i < 60 * s && !done(); i++) { P.Health.Heal(999f); await Frames(1); } return done(); }
        void Stand(CoreRing r, Vector3 at) => P.TeleportTo(r.W(at + Vector3.Up * 0.06f), 0f);
        Vector3 By(CoreRing r, CoreRing.Walker h, float ahead) { var l = r.L(h.E); return CoreRing.Round(Mathf.Atan2(l.X, l.Z) + ahead / CoreRing.Path, CoreRing.Path); }

        {   // ---- the round, and what they see
            var r = await Up("kessel"); var h = r.Hulks[0]; float a0 = Mathf.Atan2(r.L(h.E).X, r.L(h.E).Z); Stand(r, By(r, h, -4f)); bool behind = await Until(2f, () => { Stand(r, By(r, h, -4f)); return h.Awake; }); float gone = Mathf.Wrap(Mathf.Atan2(r.L(h.E).X, r.L(h.E).Z) - a0, -Mathf.Pi, Mathf.Pi) * CoreRing.Path;
            Stand(r, By(r, h, 4f)); bool ahead = await Until(1f, () => h.Awake); Check(!behind && gone > 1.5f && ahead, "corering Hulks: they walk the ring one way, and see what is in front and nothing behind", $"behind={behind} walked={gone:0.0} ahead={ahead}", tag); await Gone(r);
        }
        {   // ---- the crystal
            var r = await Up("kessel"); var h = r.Hulks[0]; bool near = await Until(30f, () => { Stand(r, By(r, h, -6f)); return r.Crystals.Any(c => !c.Spent && Mathf.Wrap(Mathf.Atan2(c.At.X, c.At.Z) - Mathf.Atan2(r.L(h.E).X, r.L(h.E).Z), 0f, Mathf.Tau) * CoreRing.Path < 2.5f); }); float hp = h.E.Health.Current;
            var cr = r.Crystals.OrderBy(c => Mathf.Wrap(Mathf.Atan2(c.At.X, c.At.Z) - Mathf.Atan2(r.L(h.E).X, r.L(h.E).Z), 0f, Mathf.Tau)).First(); r.Cast(Polarity.Electrostatic, r.W(cr.At)); bool hums = cr.Hum > 0f; await Until(3f, () => { Stand(r, By(r, h, -8f)); return cr.Spent; }); await Frames(3);
            bool hurt = h.E.Health.Current < hp * 0.75f && r.Hit == 1; bool asleep = !h.Awake; bool once = !r.Strike(cr); Check(near && hums && hurt && asleep && once, "corering crystal: Volt sets it humming, it bursts once, and the Hulk beside it is hurt and none the wiser", $"near={near} hums={hums} hurt={hurt} asleep={asleep} once={once}", tag); await Gone(r);
        }
        {   // ---- the lines and the stair
            var r = await Up("kessel", "ruhl"); int two = r.Feeding.Count(); var d = r.Doors[0]; Stand(r, d.In); r.DebugUse = true; await Frames(3); bool cut = d.Cut && r.Hulks.All(h => h.Awake) && r.Called == null; bool second = r.Cut(r.Doors[1]); r.DebugClear(); await Frames(4); bool calls = r.Called == d; r.Answered(true);
            Stand(r, new(0f, 0f, 5f + 5f)); await Frames(4); Stand(r, CoreRing.Round(1.2f, 11f)); await Frames(4); Stand(r, CoreRing.StairAt); await Frames(3); r.DebugUse = true; await Frames(3);
            Check(two == 2 && cut && !second && calls, "corering lines: cutting one wakes the ring, and the priest comes out when the Hulks are down", $"two={two} cut={cut} second={second} calls={calls}", tag); Check(r.Out && r.Feeding.Count() == 1, "corering stair: the player may leave with a line still burning", $"out={r.Out} left={r.Feeding.Count()}", tag); await Gone(r);
            r = await Up();
            P.TeleportTo(r.W(new(-18f, 9f, 4f)), 0f); await Frames(3); Check(r.L(P).Slide(Vector3.Up).Length() < CoreRing.Outer, "corering: whoever is carried out over the wall is set down inside again", $"at={r.L(P).Snapped(0.1f)}", tag);
            Check(!r.Feeding.Any() && told.Contains(StoryDraft.CRingEmpty) && r.Doors.Count == 5, "corering: with no priest left the doors are dark", $"feeding={r.Feeding.Count()}", tag); await Gone(r);
        }
        ReleaseAll(); P.Health.Heal(999f); P.TeleportTo(new Vector3(0f, 0.1f, 8f), 0f); await Frames(4);
    }
}
