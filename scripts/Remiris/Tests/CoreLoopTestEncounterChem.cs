using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Element setups round the Act 3 to 5 fights (OPTION, 12/04): every setup names a real encounter and parses;
/// a built setup paints its ground, raises its blocks (with their supports) and runs its sources. Tag chem.</summary>
public partial class CoreLoopTest
{
    async Task EncounterChemTests()
    {
        bool keepAuto = ElementWorld.AutoStep;
        ElementWorld.AutoStep = false;
        ElementWorld.ClimateOn = false;
        bool rainWas = Remiris.Field.WeatherHooks.Raining;
        Remiris.Field.WeatherHooks.Raining = false;
        ElementWorld.Raining = false;
        var root = new Node3D { Name = "EncChemRoot" };
        AddChild(root);
        try
        {
            EncounterChemistry.Load();
            var setups = EncounterChemistry.Setups;
            var unknown = setups.Keys.Where(id => Remiris.Story.Encounters.Get(id) == null).ToList();
            var badSupport = setups.SelectMany(kv => kv.Value.pieces.Where(p => p.SupportedBy.Length > 0)
                .SelectMany(p => p.SupportedBy.Split(',')).Where(id => !kv.Value.pieces.Any(q => q.Id == id.Trim())).Select(id => kv.Key + ":" + id)).ToList();
            var badWhat = setups.SelectMany(kv => kv.Value.pieces.Where(p =>
                p.Kind == "surface" ? !System.Enum.TryParse<Surface>(p.What, true, out _) :
                p.Kind == "block" ? !System.Enum.TryParse<StructMat>(p.What, true, out _) :
                p.Kind == "source" ? !System.Enum.TryParse<Stimulus>(p.What, true, out _) : true).Select(p => kv.Key + ":" + p.What)).ToList();
            int act35 = setups.Keys.Count(k => k.StartsWith("enc_3_") || k.StartsWith("enc_4_") || k.StartsWith("enc_5_"));
            Check(unknown.Count == 0 && badSupport.Count == 0 && badWhat.Count == 0 && act35 >= 25 && setups.Values.All(s => s.note.Length > 20),
                "elements encounters every Act 3 to 5 element setup names a real encounter, every piece parses and every support resolves, and each says what it is for",
                $"setups={setups.Count} act3-5={act35} unknown=[{string.Join(",", unknown)}] supports=[{string.Join(",", badSupport)}] parts=[{string.Join(",", badWhat)}]", "chem");

            // ---- built: the cell block (enc_3_01) paints its grate, drain and sludge; Draw on the cracked lintel drops the beam on it
            ElementWorld.Reset();
            var o = new Vector3(-42000f, 0f, 42000f);
            var cells = EncounterChemistry.Build(root, "enc_3_01", o);
            await Frames(3);
            bool ground = ElementWorld.CellAt(o + new Vector3(0f, 0.05f, 0f))?.Now == Surface.Metal && ElementWorld.CellAt(o + new Vector3(3f, 0.05f, 0f))?.Now == Surface.Water
                && ElementWorld.CellAt(o + new Vector3(-5f, 0.05f, 2f))?.Now == Surface.Sludge;
            var lintel = cells.Blocks["c301_lintel"]; var beam = cells.Blocks["c301_beam"];
            bool held = beam.SupportedBy.Contains(lintel) && lintel.SupportedBy.Count == 2;
            ElementWorld.ApplyElementAt(o + new Vector3(0f, 2.8f, -6f), Polarity.Gravitational, 1.5f, 1.5f);
            await Frames(3);
            Check(ground && held && lintel.Broken && beam.Broken,
                "elements encounters the Open Cells setup paints its iron grate, drain and sludge round the fight, and a Draw on the cracked lintel brings it and the beam on it down",
                $"ground={ground} held={held} lintel={lintel.Broken} beam={beam.Broken}", "chem");

            // ---- the temple stair's braziers keep the stone hot: a cloth banner hung over one catches
            ElementWorld.Reset();
            var stair = EncounterChemistry.Build(root, "enc_5_01", o + new Vector3(40f, 0f, 0f));
            await Frames(2);
            var banner = ElemPart(root, "TestBanner", StructMat.Cloth, new Vector3(0.6f, 0.6f, 0.6f), o + new Vector3(36f, 0.3f, 0f) - ElemO);
            await Frames(2);
            for (int i = 0; i < 40 && !banner.Burning; i++) { stair.Tick(0.25f); ElementWorld.Step(0.25f); }
            Check(stair.Sources == 2 && banner.Burning,
                "elements encounters the temple stair's braziers keep giving off heat: cloth left over one catches",
                $"sources={stair.Sources} banner={banner.Burning}", "chem");
            for (int i = 0; i < 3000 && ElementWorld.Grid.BurningCount > 0; i++) ElementWorld.Step(0.1f);
        }
        finally
        {
            root.QueueFree();
            ElementWorld.Reset();
            Remiris.Field.WeatherHooks.Raining = rainWas;
            ElementWorld.ClimateOn = true;
            ElementWorld.AutoStep = keepAuto;
        }
    }
}
