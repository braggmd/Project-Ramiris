using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 world chemistry (OPTION, 12/04): elements in the boss fights. Cassius's priest braziers, the Reader's ink
/// shelves, the Chandler's surging mains, the stopped sky's held props and the window room's tether lamps
/// (Levels/BossArenaChemistry.cs). Tag chem.</summary>
public partial class CoreLoopTest
{
    async Task BossElementTests()
    {
        var root = new Node3D { Name = "BossElementRoot" };
        AddChild(root);
        ElementWorld.Reset();
        try
        {
            // ---- Cassius: a brazier per living priest, Aqua puts one out (craft and light gone), the next stage relights
            var c0 = new Vector3(9400f, 0f, 9000f);
            var cas = BossArenaChemistry.Build(root, "archon_cassius", c0);
            cas.PriestLivesOverride = id => id is not ("shepherd" or "reader"); cas.RelightBraziers();
            await Frames(2);
            int lit0 = cas.Braziers.Count(b => b.Lit);
            var alm = cas.Braziers.First(b => b.Id == "almoner");
            cas.OnMove("dimmed_arena");
            var by = alm.At with { Y = c0.Y + 0.1f };
            bool light = cas.LitAt(by);
            ElementWorld.ApplyElementAt(alm.At, Polarity.Aqua, 1f, 1f, P);
            bool doused = !cas.BrazierLit("almoner") && cas.Notes.Contains("brazier_out_almoner") && !cas.LitAt(by);
            bool deadDark = !cas.BrazierLit("reader");
            cas.SetStage(1);
            bool relit = cas.BrazierLit("almoner") && !cas.BrazierLit("shepherd");
            Check(cas.Braziers.Count == 5 && lit0 == 3 && light && doused && deadDark && relit,
                "boss elements Cassius's braziers: one per priest, lit while that priest lives, light in the dimmed landing; Aqua puts one out (its craft leaves his palm) until the next stage relights it",
                $"n={cas.Braziers.Count} lit={lit0} light={light} doused={doused} dead={deadDark} relit={relit}", "chem");
            cas.QueueFree(); ElementWorld.Reset(); await Frames(1);

            // ---- the Reader: Aqua runs a shelf's ink into the aisle, Pyre lights it; unwrite spills ink at his feet
            var r0 = new Vector3(9500f, 0f, 9000f);
            var rd = BossArenaChemistry.Build(root, "hunt_reader", r0);
            await Frames(2);
            var shelf = rd.Shelves[1];
            ElementWorld.ApplyElementAt(shelf.Center, Polarity.Aqua, 1f, 0.8f, P);
            var sl = rd.ToLocal(shelf.Center);
            var slick = rd.ToGlobal(new Vector3(sl.X + 2f, 0.05f, sl.Z));
            bool ink = rd.Notes.Contains("ink_run") && ElementWorld.CellAt(slick) is { Now: Surface.Sludge };
            ElementWorld.ApplyStimulusAt(slick, Stimulus.Heat, 1.2f, 0.8f, P);
            bool burns = ElementWorld.Grid.In(slick, 1.5f).Any(c => c.Burning);
            var him = r0 + new Vector3(0f, 0.05f, 0f);
            rd.BossAt = () => him;
            rd.OnMove("unwrite");
            bool feet = ElementWorld.CellAt(him) is { Now: Surface.Sludge } && rd.Notes.Count(n => n == "ink_run") == 2;
            Check(ink && burns && feet,
                "boss elements the Reader's stacks: Aqua on a shelf runs its ink into the aisle as a slick, Pyre lights the slick, and his unwrite spills ink at his own feet",
                $"ink={ink} burns={burns} feet={feet}", "chem");
            rd.QueueFree(); ElementWorld.Reset(); await Frames(1);

            // ---- the Chandler: lamps_out surges the walks for 3 s, a blown main kills its walk, Volt on a main surges
            var h0 = new Vector3(9600f, 0f, 9000f);
            var ch = BossArenaChemistry.Build(root, "hunt_chandler", h0);
            await Frames(2);
            var walkS = ch.ToGlobal(new Vector3(0f, 0.05f, -6f)); var walkN = ch.ToGlobal(new Vector3(0f, 0.05f, 6f)); var mid = ch.ToGlobal(new Vector3(0f, 0.05f, 0f));
            ch.OnMove("lamps_out");
            bool live = ch.Surging && ch.LiveAt(walkS) && ch.LiveAt(walkN) && !ch.LiveAt(mid);
            ch.Tick(BossArenaChemistry.SurgeSeconds + 0.1f);
            bool over = !ch.Surging && !ch.LiveAt(walkS);
            foreach (var m in ch.Mains.Where(m => ch.ToLocal(m.Center).Z < 0f)) m.Break();
            var standing = ch.Mains.First(m => !m.Broken);
            ElementWorld.ApplyElementAt(standing.Center, Polarity.Electrostatic, 1f, 0.6f, P);
            bool volt = ch.Surging && ch.LiveAt(walkN) && !ch.LiveAt(walkS) && ch.Notes.Contains("main_blown");
            Check(live && over && volt,
                "boss elements the Chandler's substation: her lamps_out surges both grate walks live for 3 s (not the floor between), and a Volt cast on a standing main surges only the walk whose mains still stand",
                $"live={live} over={over} volt={volt}", "chem");
            ch.QueueFree(); ElementWorld.Reset(); await Frames(1);

            // ---- the stopped sky: Volt charges the wave, Pyre feeds the flame, Aqua wastes it, Thrum looses a bolt
            var s0 = new Vector3(9700f, 0f, 9000f);
            var sky = BossArenaChemistry.Build(root, "celestial", s0, "tier2");
            await Frames(2);
            var wave = sky.Props.First(p => p.Kind == "wave");
            ElementWorld.ApplyElementAt(wave.At, Polarity.Electrostatic, 1f, 0.5f, P);
            bool charged = wave.Kind == "charged_wave" && wave.Extra == Polarity.Electrostatic;
            var flame = sky.Props.First(p => p.Kind == "flame");
            ElementWorld.ApplyElementAt(flame.At, Polarity.Thermal, 1f, 0.5f, P);
            bool fed = flame.Kind == "great_flame" && flame.Strength >= 3f;
            ElementWorld.ApplyElementAt(flame.At, Polarity.Aqua, 1f, 0.5f, P);
            bool wasted = flame.Spent && sky.Notes.Contains("prop_wasted");
            var bolt = sky.Props.First(p => p.Kind == "bolt");
            sky.BossAt = () => s0;
            ElementWorld.ApplyElementAt(bolt.At, Polarity.Resonant, 1f, 0.5f, P);
            bool loosed = bolt.Spent && sky.Notes.Contains("prop_released") && sky.Props.Count(p => p.Kind == "perch" && !p.Spent) == 4;
            Check(charged && fed && wasted && loosed,
                "boss elements the stopped sky: Volt charges the held wave (it lands as Aqua and Volt), Pyre feeds the flame, Aqua on the flame wastes it, and Thrum looses a held bolt at the Celestial from range",
                $"charged={charged} fed={fed} wasted={wasted} loosed={loosed}", "chem");
            sky.QueueFree(); ElementWorld.Reset(); await Frames(1);

            // ---- the window room: dark, Pyre lights a tether lamp for good, Volt on a lit lamp runs up the threads
            var t0 = new Vector3(9800f, 0f, 9000f);
            var win = BossArenaChemistry.Build(root, "celestial", t0, "tier1");
            await Frames(2);
            var lamp = win.Lamps[0];
            var under = lamp.At with { Y = t0.Y + 0.1f };
            bool dim = win.Lamps.Count == 7 && win.Dark && !win.LitAt(under);
            ElementWorld.ApplyElementAt(lamp.At, Polarity.Thermal, 1f, 0.5f, P);
            win.Tick(BossArenaChemistry.LightSeconds + 1f);
            bool kept = lamp.Lit && win.LitAt(under) && win.Dark;
            ElementWorld.ApplyElementAt(lamp.At, Polarity.Electrostatic, 1f, 0.5f, P);
            bool tether = win.Notes.Contains("tether_shock");
            Check(dim && kept && tether,
                "boss elements the window room: the room is dark, a Pyre cast lights a tether lamp for good, and Volt on a lit lamp runs up its tether into the puppet's threads",
                $"dim={dim} kept={kept} tether={tether}", "chem");
            win.QueueFree(); ElementWorld.Reset(); await Frames(1);
        }
        finally { root.QueueFree(); ElementWorld.Reset(); }
    }
}
