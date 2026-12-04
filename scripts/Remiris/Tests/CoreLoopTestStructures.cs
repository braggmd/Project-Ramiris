using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Ice, lightning, water and structure refinement (OPTION, 12/04): heavy rams, stone that cracks before it gives,
/// pieces that fall when their support goes and crush what is under them, shocks that arc through wet bodies, and pond ice
/// that drops whoever stands on it into the water when it breaks. Tag chem.</summary>
public partial class CoreLoopTest
{
    async Task StructureRefineTests()
    {
        bool keepAuto = ElementWorld.AutoStep;
        ElementWorld.AutoStep = false;
        ElementWorld.ClimateOn = false;
        ElementWorld.Reset();
        var root = new Node3D { Name = "StructRoot" };
        AddChild(root);
        Breakable Piece(string name, StructMat mat, Vector3 size, Vector3 at) => ElemPart(root, name, mat, size, at - ElemO);
        StatusHost Dummy(string name, Vector3 at, bool wet)
        {
            var b = new Node3D { Name = name };
            root.AddChild(b);
            b.GlobalPosition = at;
            var h = new StatusHost { Name = "StatusHost", Organic = true };
            b.AddChild(h);
            return h;
        }
        try
        {
            var o = new Vector3(-34000f, 0f, 34000f);
            // ---- a heavy charge: timber splinters at once, stone cracks first and then gives, iron shrugs it off
            var wall = Piece("RamWall", StructMat.Stone, new Vector3(4f, 3f, 0.8f), o + new Vector3(0f, 1.5f, 1.4f));
            var fence = Piece("RamFence", StructMat.Timber, new Vector3(3f, 1.2f, 0.2f), o + new Vector3(8f, 0.6f, 1.1f));
            var gate = Piece("RamGate", StructMat.Metal, new Vector3(3f, 2.5f, 0.2f), o + new Vector3(16f, 1.25f, 1.1f));
            await Frames(2);
            int rams = 0; bool crackedFirst = false;
            ElementWorld.Ram(o + new Vector3(8f, 0f, 0f), Vector3.Back, 60f);
            ElementWorld.Ram(o + new Vector3(16f, 0f, 0f), Vector3.Back, 60f);
            while (!wall.Broken && rams < 12)
            {
                ElementWorld.Ram(o, Vector3.Back, 60f); rams++;
                if (!wall.Broken && wall.Cracked) crackedFirst = true;
            }
            await Frames(2);
            Check(fence.Broken && wall.Broken && crackedFirst && rams >= 3 && !gate.Broken,
                "elements structures a heavy charge (the Hulk's) splinters a timber fence at once, cracks a stone wall before it gives in a few more, and leaves an iron gate standing",
                $"fence={fence.Broken} wall={wall.Broken} after {rams} rams, crackedFirst={crackedFirst} gate={gate.Broken}", "chem");

            // ---- a bridge: burn or break its pillars and the stone deck falls, crushing the cart under it
            var b0 = o + new Vector3(0f, 0f, 12f);
            var pillarA = Piece("PillarA", StructMat.Timber, new Vector3(0.6f, 3f, 0.6f), b0 + new Vector3(-2.2f, 1.5f, 0f));
            var pillarB = Piece("PillarB", StructMat.Timber, new Vector3(0.6f, 3f, 0.6f), b0 + new Vector3(2.2f, 1.5f, 0f));
            var deck = Piece("Deck", StructMat.Stone, new Vector3(5.2f, 0.5f, 2f), b0 + new Vector3(0f, 3.25f, 0f));
            var rail = Piece("Rail", StructMat.Timber, new Vector3(5f, 0.8f, 0.15f), b0 + new Vector3(0f, 3.9f, 0.9f));
            var cart = Piece("Cart", StructMat.Timber, new Vector3(1.5f, 1f, 1f), b0 + new Vector3(0f, 0.5f, 0f));
            await Frames(2);
            int linked = Breakable.AutoSupport(new[] { pillarA, pillarB, deck, rail, cart });
            bool auto = deck.SupportedBy.Contains(pillarA) && deck.SupportedBy.Contains(pillarB) && rail.SupportedBy.Contains(deck) && cart.SupportedBy.Count == 0;
            int crush0 = ElementWorld.Crushes;
            pillarA.Damage(1000f);
            await Frames(3);
            bool holds = !deck.Broken;   // one pillar left: it stands
            pillarB.Damage(1000f);
            await Frames(4);
            Check(auto && holds && deck.Broken && rail.Broken && cart.Broken && ElementWorld.Crushes > crush0,
                "elements structures pieces placed on others are supported by them; a bridge deck stands on one pillar, falls when both go, takes its rail with it, and crushes the cart under it",
                $"auto={auto} links={linked} holdsOnOne={holds} deck={deck.Broken} rail={rail.Broken} cart={cart.Broken} crushes={ElementWorld.Crushes - crush0}", "chem");

            // ---- lightning through water: a shock arcs along a line of wet bodies and stops at the dry one
            var l0 = o + new Vector3(0f, 0.1f, 24f);
            var line = Enumerable.Range(0, 4).Select(i => Dummy("Wet" + i, l0 + new Vector3(i * 2.5f, 0f, 0f), true)).ToList();
            var dry = Dummy("Dry", l0 + new Vector3(10f, 0f, 0f), false);
            var past = Dummy("PastDry", l0 + new Vector3(12.5f, 0f, 0f), true);
            await Frames(2);
            foreach (var h in line.Append(past)) h.SetTimed(StatusIds.Wet, 1, 20f);
            int arcs0 = ElementWorld.Arcs;
            var reached = ElementWorld.ShockChain(line[0], 1.5f, null);
            bool chain = line.Skip(1).All(reached.Contains) && !reached.Contains(dry) && !reached.Contains(past) && line.Skip(1).All(h => h.Has(StatusIds.Charged));
            Check(chain && ElementWorld.Arcs - arcs0 == 3,
                "elements lightning a shock on a wet body arcs on through every wet body within 3 m of the last, and a dry body breaks the chain",
                $"reached={string.Join(",", reached.Select(h => h.Body.Name))} arcs={ElementWorld.Arcs - arcs0}", "chem");

            // ---- ice: whoever stands on a frozen pond when the ice is blasted falls in
            var p0 = o + new Vector3(0f, 0f, 36f);
            ElementWorld.Grid.Paint(p0, new Vector2(10f, 10f), Surface.Water, true);
            ElementWorld.ApplyStimulusAt(p0, Stimulus.Cold, 1.5f, 3f);
            var skater = Dummy("Skater", p0 + new Vector3(0f, 0.1f, 0f), false);
            int plunges0 = ElementWorld.Plunges;
            for (int i = 0; i < 5; i++) ElementWorld.Step(0.1f);
            bool onIce = ElementWorld.Slippery(p0) && !skater.Has(StatusIds.Wet);
            ElementWorld.ApplyStimulusAt(p0, Stimulus.Blast, 1f, 2f);
            for (int i = 0; i < 5; i++) ElementWorld.Step(0.1f);
            Check(onIce && ElementWorld.Plunges > plunges0 && skater.Has(StatusIds.Wet),
                "elements ice whoever stands on a frozen pond when the ice is blasted apart falls into the water (wet, knocked off their feet)",
                $"onIce={onIce} plunges={ElementWorld.Plunges - plunges0} wet={skater.Has(StatusIds.Wet)}", "chem");
        }
        finally
        {
            root.QueueFree();
            ElementWorld.Reset();
            ElementWorld.ClimateOn = true;
            ElementWorld.AutoStep = keepAuto;
        }
    }
}
