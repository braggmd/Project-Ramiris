using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Combat;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>v10 RAM-12 (12/09, genre lock 12/05): elites duel with a posture bar, ordinary foes are beat-down fodder, and
/// Wardens are tough and never flee, turn or surrender. Tag: elite.</summary>
public partial class CoreLoopTest
{
    /// <summary>Plain hits of the starter cleaver's string (Rising cut, Return cut, Cleave, again) to drop this much health.</summary>
    static int CleaverHitsToKill(float health, float mult)
    {
        var s = WeaponMovesets.Strings[WeaponClass.Slash];
        float dealt = 0f; int hits = 0;
        while (dealt < health - 0.01f && hits < 99) { dealt += Constants.BaseWeaponDamage * s[hits % s.Length].DmgMult * mult; hits++; }
        return hits;
    }

    async Task EliteFodderTests()
    {
        ReleaseAll();
        // ---- the flag: Wardens, ranks and Hulks duel; thralls, hunters, cultists and hybrids are fodder
        string[] elites = { "thrall_warden", "thrall_paviser", "thrall_herald", "thrall_hulk", "thrall_hulk_claw", "thrall_hulk_shield" };
        string[] fodder = { "thrall", "thrall_pack", "cultist", "handler", "skirler", "binder", "beast" };
        bool flags = elites.All(id => EnemyDefs.Table[id].Posture) && fodder.All(id => !EnemyDefs.Table[id].Posture)
                     && EnemyDefs.Table["wl_bear"].Posture && !EnemyDefs.Table["wl_wolf"].Posture;
        Check(flags, "elite every foe def carries a posture flag: Wardens, their ranks and the Hulks duel; thralls, Pack Hunters, cultists and hybrids are fodder; big wildlife keeps a bar",
            string.Join(" ", EnemyDefs.Table.Values.Where(d => d.Posture).Select(d => d.Id)), "elite");

        // ---- the numbers: fodder in a few hits, a Warden is not
        int hunter = CleaverHitsToKill(EnemyDefs.Table["thrall_pack"].MaxHealth, Constants.FodderDamageMult);
        int cultist = CleaverHitsToKill(EnemyDefs.Table["cultist"].MaxHealth, Constants.FodderDamageMult);
        int warden = CleaverHitsToKill(EnemyDefs.Table["thrall_warden"].MaxHealth, 1f);
        Check(hunter is >= 3 and <= 4 && cultist <= 3 && warden >= Constants.WardenMinPlainHits,
            "elite with the starter cleaver a Pack Hunter drops in 3 to 4 hits and a cultist in 3 or fewer, while a Warden takes at least WardenMinPlainHits plain hits",
            $"hunter={hunter} cultist={cultist} warden={warden} (min {Constants.WardenMinPlainHits})", "elite");

        await Place(new Vector3(40f, 0.05f, 40f), 0f, 10);
        var at = P.GlobalPosition;
        bool wasChild = P.ChildMode;
        P.SetChildMode(false);
        var pack = EnemyAI.Spawn(_main, "thrall_pack", at + new Vector3(-3f, 0.05f, -6f), 0f);
        var ward = EnemyAI.Spawn(_main, "thrall_warden", at + new Vector3(3f, 0.05f, -6f), 0f);
        await Frames(4); pack.Freeze_(true); ward.Freeze_(true);

        // ---- fodder has no meter: no bar, no break from ordinary hits, but any blow knocks it out of a windup
        pack.AddPosture(30f, P);
        bool noBar = pack.Posture == 0f && !pack.PostureBroken && !pack.PostureBarVisible;
        pack.Freeze_(false); pack.DebugForceWindup();
        int fl0 = pack.Flinches;
        pack.AddPosture(1f, P);
        bool flinch = pack.Flinches == fl0 + 1 && pack.State == AiState.Staggered;
        pack.Freeze_(true);
        await Frames(2);
        ward.AddPosture(30f, P);
        await Frames(2);
        bool wardBar = ward.HasPosture && ward.Posture > 0f && ward.PostureBarVisible;
        Check(noBar && flinch && wardBar && !pack.HasPosture,
            "elite fodder shows no posture bar and never breaks from ordinary hits, but any landed blow knocks it out of a windup; a Warden fills its bar",
            $"noBar={noBar} flinch={flinch} wardBar={wardBar}", "elite");

        // ---- the grown player's damage: fodder x FodderDamageMult, a Warden x WardenGrownDamageMult, the child's Prologue x1
        float mPack = EnemyAI.FodderDamageMult(pack, P), mWard = EnemyAI.FodderDamageMult(ward, P);
        P.SetChildMode(true);
        float mChild = EnemyAI.FodderDamageMult(pack, P);
        P.SetChildMode(false);
        pack.SetMeta("boss", "true");
        bool bossDuels = pack.HasPosture;
        pack.RemoveMeta("boss");
        Check(Mathf.IsEqualApprox(mPack, Constants.FodderDamageMult) && Mathf.IsEqualApprox(mWard, Constants.WardenGrownDamageMult) && Mathf.IsEqualApprox(mChild, 1f) && bossDuels,
            "elite the grown player's weapon hits fodder harder and a Warden lighter, the child's Prologue keeps its numbers, and a fight's boss always duels",
            $"pack x{mPack} warden x{mWard} child x{mChild} bossDuels={bossDuels}", "elite");

        // ---- a Warden never flees, turns or surrenders
        ward.Spook(at, 5f);
        bool noSpook = !ward.SpookedNow;
        var m = Morale.Of(ward);
        m.Fleeing = true; m.BrokenLeft = 5f;
        ward.Freeze_(false);
        await Frames(30);
        bool noFlee = !ward.FleeingNow && ward.FleeFrames == 0 && !Factions.MayFlee(ward);
        m.Fleeing = false; m.BrokenLeft = 0f;
        bool noYield = !HumanYield.Offer(false, false, "warden", YieldChoice.Disarm).Allowed && !LiveBrain.Offer(ward, YieldChoice.Disarm) && !LiveBrain.Yielded(ward);
        bool minded = Factions.Minded(ward) && Factions.Of(ward) == Factions.Of(pack);
        Check(noSpook && noFlee && noYield && minded,
            "elite a Warden never flees (fire, broken morale), never yields or surrenders, and keeps its mind and its side",
            $"spook={!noSpook} flee={!noFlee} yield={!noYield} minded={minded}", "elite");

        pack.QueueFree(); ward.QueueFree();
        P.SetChildMode(wasChild);
        await Frames(2);
    }
}
