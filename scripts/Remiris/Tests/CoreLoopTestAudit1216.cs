using System.Threading.Tasks;
using Godot;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>Design audit 12/16, first jobs: Journal on the pause list, bars on from the Awakening, foci with their own
/// damage, the fodder bonus on powers. Tag: audit1216.</summary>
public partial class CoreLoopTest
{
    async Task Audit1216Tests()
    {
        const string T = "audit1216";
        var pm = P.PauseUi;
        Check(pm?.JournalButton != null && pm.JournalButton.Text.ToUpper().Contains("JOURNAL") && pm.PackButton != null,
            "Audit: the pause list has a Journal entry beside Pack (the quest list was on the J key only)",
            $"journal={pm?.JournalButton?.Text} pack={pm?.PackButton?.Text}", T);
        Check(Campaign.BareHud(true, false) && !Campaign.BareHud(true, true) && !Campaign.BareHud(false, false),
            "Audit: the first route hides the bars only until the Awakening (both Keeper fights show health and boss bars)",
            $"before={Campaign.BareHud(true, false)} after={Campaign.BareHud(true, true)} later routes={Campaign.BareHud(false, false)}", T);
        float sc = PolarityCaster.FocusShapeDamage("scatter", 1f), la = PolarityCaster.FocusShapeDamage("lance", 1f), lo = PolarityCaster.FocusShapeDamage("lob", 1f), mi = PolarityCaster.FocusShapeDamage("mine", 1f);
        Check(Mathf.IsEqualApprox(sc, 60f) && Mathf.IsEqualApprox(la, 45f) && Mathf.IsEqualApprox(lo, 50f) && Mathf.IsEqualApprox(mi, 80f) && Mathf.IsEqualApprox(PolarityCaster.FocusShapeDamage("lance", 0f), 22.5f),
            "Audit: a full-charge focus hits with its own number (scatter 60, lance 45, lob 50, mine 80), a tap gives half",
            $"scatter={sc} lance={la} lob={lo} mine={mi}", T);
        bool childWas = P.ChildMode;
        var foe = Remiris.AI.EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(0f, 0f, -30f), 0f);
        await Frames(2);
        foe.Freeze_(true);
        float onFodder = Remiris.AI.EnemyAI.FodderPowerMult(foe, P), onWall = Remiris.AI.EnemyAI.FodderPowerMult(_main, P);
        float swingLow = 32f, swingHigh = 51f, castLow = Constants.PyreImpactMin * onFodder, castHigh = Constants.PyreImpactMax * onFodder;
        Check((childWas || Mathf.IsEqualApprox(onFodder, Constants.FodderDamageMult)) && onWall == 1f && (childWas || (castLow >= swingLow - 0.5f && castHigh <= swingHigh + 0.5f)),
            "Audit: powers get the fodder bonus weapons have, so a plain Pyre cast on fodder lands in the cleaver swing's range",
            $"fodder x{onFodder:0.00} other x{onWall:0.00} cast {castLow:0.0}-{castHigh:0.0} swing {swingLow}-{swingHigh} child={childWas}", T);
        foe.QueueFree();
        await Frames(2);
    }
}
