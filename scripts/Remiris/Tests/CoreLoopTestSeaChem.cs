using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Sea and coast (OPTION, 12/04): the Azure coast's salt water, deep water, tides and spray, and the sea creatures
/// against the elements (Powers/Elements/ElementSea.cs, Levels/LevelChemistrySea.cs). Tag chem (inside the world-level run).</summary>
public partial class CoreLoopTest
{
    async Task SeaTests(Blockout lv)
    {
        var k = (RegionKit)lv.Kit; var lc = lv.Chemistry;
        bool keep = ElementWorld.AutoStep;
        var made = new List<Node3D>();
        var seat = new Node3D { Name = "SeaSeat" };
        k.AddChild(seat); made.Add(seat);
        LevelChemistry.SeatsOverride = new List<Node3D> { seat };
        RegionKit.Wild Beast(string creature, Vector3 at)
        {
            var b = new MeshInstance3D { Name = "TestSea_" + creature, Mesh = new BoxMesh() };
            k.AddChild(b);
            b.GlobalPosition = at + Vector3.Up * 0.45f;
            LevelChemistry.GiveHost(b);
            made.Add(b);
            var w = new RegionKit.Wild { Creature = creature, Body = b, Home = b.GlobalPosition };
            k.Wilds.Add(w);
            return w;
        }
        async Task Live(float seconds) { for (float t = 0; t < seconds; t += 1f / 60f) { ElementWorld.Step(1f / 60f); await Frames(1); } }
        try
        {
            ElementWorld.AutoStep = false;
            var c = ElementSea.Coasts.FirstOrDefault();
            Check(c != null, "elements sea the Azure coast registers its sea: shallows, deep water past 120 m, a tidal strand and a spray band", $"coasts={ElementSea.Coasts.Count}", "chem");
            if (c == null) return;
            float x = c.Sea.Position.X + 300f;
            Vector3 P(float z) => new(x, c.Top, z);
            float shore = c.Sea.Position.Y;
            var shallow = P(shore + 30f); var deep = P(c.Deep.Position.Y + 60f);

            // ---- salt and depth: current spreads thin in the open sea; frost needs a charged cast
            ElementWorld.ApplyElementAt(shallow, Polarity.Electrostatic, 1f, 0.6f);
            bool near10 = ElementWorld.CellAt(shallow + new Vector3(10f, 0f, 0f)) is { Charge: > 0f };
            bool far15 = ElementWorld.CellAt(shallow + new Vector3(16f, 0f, 0f)) is { Charge: > 0f };
            ElementWorld.ApplyElementAt(deep, Polarity.Electrostatic, 1f, 0.6f);
            bool deep4 = ElementWorld.CellAt(deep + new Vector3(4f, 0f, 0f)) is { Charge: > 0f };
            bool deep8 = ElementWorld.CellAt(deep + new Vector3(8f, 0f, 0f)) is { Charge: > 0f };
            var fz = shallow + new Vector3(0f, 0f, 20f);
            ElementWorld.ApplyElementAt(fz, Polarity.Kinetic, 0.6f, 1f);
            bool quickIce = ElementWorld.Slippery(fz);
            ElementWorld.ApplyElementAt(fz, Polarity.Kinetic, 1.5f, 1f);
            bool chargedIce = ElementWorld.Slippery(fz);
            Check(near10 && !far15 && deep4 && !deep8 && !quickIce && chargedIce,
                "elements sea salt water carries current about 12 m through the shallows and only 5 m out deep (the deep swallows it); a quick frost does nothing on the sea and a charged one makes a short floe",
                $"shallow10={near10} shallow16={far15} deep4={deep4} deep8={deep8} quickIce={quickIce} chargedIce={chargedIce}", "chem");

            // ---- tides: high water floods the strand and puts out a fire on it; low water drains it
            ElementSea.SetFlood(false);   // start at low water whatever the clock says
            var strand = P(c.Flat.Position.Y + c.Flat.Size.Y * 0.5f);
            ElementWorld.Paint(strand + new Vector3(0f, 0.3f, 0f), new Vector2(3f, 3f), Surface.Brush);
            ElementWorld.ApplyStimulusAt(strand + new Vector3(0f, 0.3f, 0f), Stimulus.Heat, 1.5f, 1f);
            bool lit = ElementWorld.Burning(strand + new Vector3(0f, 0.3f, 0f));
            ElementSea.SetFlood(true);
            bool out1 = !ElementWorld.Burning(strand + new Vector3(0f, 0.3f, 0f)) && ElementSea.Depth(strand) == 1;
            ElementSea.SetFlood(false);
            bool drained = ElementSea.Depth(strand) == 0;
            float t0 = ElementSea.TideT; ElementSea.TideT = ElementSea.TideSeconds * 0.5f; float high = ElementSea.Tide; ElementSea.TideT = t0;
            Check(lit && out1 && drained && high > 0.99f,
                "elements sea the tide comes in over the strand at high water and puts out a fire burning on it, then drains off at low water (a full tide every 12 minutes)",
                $"lit={lit} doused={out1} drained={drained} high={high:0.00}", "chem");

            // ---- spray: a gale throws salt spray over the beach and soaks whoever stands on it
            var beach = new Node3D { Name = "SprayBody" };
            k.AddChild(beach); made.Add(beach);
            beach.GlobalPosition = P(shore - 10f);
            LevelChemistry.GiveHost(beach);
            var host = beach.GetNode<StatusHost>("StatusHost");
            ElementWorld.Grid.Wind = new Vector2(0.2f, 0.2f);
            ElementSea.Step(1.1f);
            bool calmDry = !host.Has(StatusIds.Wet);
            ElementWorld.Grid.Wind = new Vector2(1.2f, 0.4f);
            ElementSea.Step(1.1f);
            bool soaked = host.Has(StatusIds.Wet);
            ElementWorld.Grid.Wind = Vector2.Zero;
            Check(calmDry && soaked, "elements sea in a gale the surf throws salt spray over the beach: anyone on it is soaked (a calm day leaves them dry)", $"calm={calmDry} gale={soaked}", "chem");

            // ---- the sea creatures
            ElementWorld.AutoStep = true;
            seat.GlobalPosition = P(shore - 3f);
            var koi = Beast("luminous_koi", P(shore + 45f));
            var warden = Beast("reef_warden", P(shore + 8f));
            var hulk = Beast("barnacle_hulk", P(shore - 30f) + new Vector3(40f, 0f, 0f));
            var siren = Beast("abyssal_siren", deep + new Vector3(30f, 0f, 0f));
            var phantom = Beast("veil_phantom", deep + new Vector3(-30f, 0f, 0f));
            var hulkAt = hulk.Body.GlobalPosition;
            seat.GlobalPosition = P(shore - 3f);
            await Live(2f);
            bool held = warden.Body.GlobalPosition.Z >= shore - 0.6f && warden.Body.GlobalPosition.DistanceTo(seat.GlobalPosition) < P(shore + 8f).DistanceTo(seat.GlobalPosition);
            bool notDrowned = GodotObject.IsInstanceValid(warden.Body) && lc.DrowningFor(warden.Body) == 0f;
            Check(held && notDrowned,
                "elements sea a reef warden goes for a player on the beach but never leaves the water (the strand is a refuge), and deep water never drowns a sea creature",
                $"held={held} wardenZ={warden.Body.GlobalPosition.Z - shore:0.0} mode={lc.ModeOf(warden.Body)}", "chem");

            ElementWorld.ApplyElementAt(warden.Body.GlobalPosition, Polarity.Aqua, 1f, 1.5f, seat);
            await Live(0.3f);
            var wAt = warden.Body.GlobalPosition;
            await Live(1f);
            bool calmed = lc.SeaCalmed(warden.Body) && warden.Body.GlobalPosition.DistanceTo(wAt) < 0.05f;
            ElementWorld.ApplyElementAt(koi.Body.GlobalPosition, Polarity.Electrostatic, 1f, 0.6f, seat);
            await Live(0.3f);
            bool koiStun = koi.Body.GetNode<StatusHost>("StatusHost").Has(StatusIds.Stunned) && koi.Body.HasMeta("catchable");
            Check(calmed && koiStun, "elements sea Aqua near a reef warden calms it (it stops coming); current through the shallows stuns the luminous koi and they float up to be caught by hand",
                $"calmed={calmed} koi={koiStun} wardens={lc.WardensCalmed} koiStunned={lc.KoiStunned}", "chem");

            seat.GlobalPosition = hulkAt + new Vector3(4f, 0f, 0f);
            await Live(1f);
            bool rock = !lc.HulkAwake(hulk.Body) && hulk.Body.GlobalPosition.DistanceTo(hulkAt) < 0.05f;
            ElementWorld.ApplyElementAt(hulkAt + new Vector3(1.5f, 0f, 0f), Polarity.Resonant, 1f, 1f, seat);
            await Live(0.3f);
            bool woke = lc.HulkAwake(hulk.Body);
            ElementWorld.ApplyElementAt(siren.Body.GlobalPosition + new Vector3(5f, 0f, 0f), Polarity.Resonant, 1f, 1f, seat);
            Remiris.Core.StoryFlags.Set("power.shadow");
            ElementWorld.ApplyElementAt(phantom.Body.GlobalPosition, Polarity.Luminous, 1f, 1f, null);
            Remiris.Core.StoryFlags.Clear("power.shadow");
            ElementWorld.ApplyElementAt(phantom.Body.GlobalPosition, Polarity.Luminous, 1f, 1f, null);   // Dawnlight: its own ward, nothing
            await Live(0.3f);
            bool sirenOut = siren.Body.GetNode<StatusHost>("StatusHost").Has(StatusIds.Stunned) && lc.SongsBroken > 0;
            bool wardOut = phantom.Body.GetNode<StatusHost>("StatusHost").Has(StatusIds.Stunned) && lc.WardsOut == 1;
            Check(rock && woke && sirenOut && wardOut,
                "elements sea a barnacle hulk lies as a rock until a power lands by it; a Thrum cast breaks an abyssal siren's song; a Shadow's dark puts out a veil phantom's ward (Dawnlight does nothing to it)",
                $"rock={rock} woke={woke} siren={sirenOut} ward={wardOut} wardsOut={lc.WardsOut}", "chem");
        }
        finally
        {
            ElementWorld.AutoStep = keep;
            LevelChemistry.SeatsOverride = null;
            Remiris.Core.StoryFlags.Clear("power.shadow");
            ElementSea.SetFlood(false);
            foreach (var b in made) if (GodotObject.IsInstanceValid(b)) b.QueueFree();
            k.Wilds.RemoveAll(w => made.Contains(w.Body));
        }
    }
}
