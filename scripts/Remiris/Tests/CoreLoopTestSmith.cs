using System.Threading.Tasks;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>Oriid's card 12/03: no crafting; a smith raises a weapon or armor grade for marks plus ore, timber or hide.
/// A short purse or pack refuses and changes nothing. Tag: smith.</summary>
public partial class CoreLoopTest
{
    async Task SmithTests()
    {
        var errs = Smith.Load();
        const string id = "test_smith_blade";
        string money0 = WorldState.Get(Purse.MoneyKey);
        int ore0 = Remiris.Systems.Items.Count("ore_scrap"), wood0 = Remiris.Systems.Items.Count("timber_green");
        WorldState.Set(Smith.GradeKey + id, 0);
        WorldState.Set(Purse.MoneyKey, 10);
        var step = Smith.Next(id, Smith.Line.Weapon);
        bool refused = !Smith.TryUpgrade(id, Smith.Line.Weapon, out var why) && Smith.Grade(id) == 0 && Purse.Marks == 10
                       && why.Contains("marks");
        WorldState.Set(Purse.MoneyKey, step?.Marks ?? 0);
        foreach (var (m, n) in step?.Materials ?? new System.Collections.Generic.Dictionary<string, int>()) Remiris.Systems.Items.Give(m, n);
        bool paid = Smith.TryUpgrade(id, Smith.Line.Weapon, out _) && Smith.Grade(id) == 1 && Purse.Marks == 0
                    && Remiris.Systems.Items.Count("ore_scrap") == ore0 && Remiris.Systems.Items.Count("timber_green") == wood0;
        bool mult = System.Math.Abs(Smith.DamageMult(id) - (1f + Smith.DamagePerGrade)) < 0.001f;
        WorldState.Set(Smith.GradeKey + id, Smith.MaxGrade(Smith.Line.Weapon));
        bool top = Smith.Next(id, Smith.Line.Weapon) == null && Smith.Missing(id, Smith.Line.Weapon).Length > 0;
        WorldState.Set(Smith.GradeKey + id, 0);
        WorldState.Set(Purse.MoneyKey, money0 ?? "0");
        await Frames(1);
        Check(errs.Count == 0 && step != null && refused && paid && mult && top && Smith.MaxGrade(Smith.Line.Armor) == 5,
            "smith: marks plus ore and timber raise a weapon grade (damage up); a short purse refuses and changes nothing; top grade stops",
            $"errs={string.Join(";", errs)} refused={refused} paid={paid} mult={mult} top={top}", "smith");
    }
}
