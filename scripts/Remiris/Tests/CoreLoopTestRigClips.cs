using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Characters;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>v9 art thread [DRAFT]: the rig clips (data/anim/rig_clips.json, HumanRigClips.cs). Tag "rigclips".</summary>
public partial class CoreLoopTest
{
    void EquipRight(string id)
    {
        var inv = P.Inventory;
        if (inv.TwoHandedEquipped) inv.TwoHand(inv.TwoHandFrom.Value);
        var w = inv.Items.FirstOrDefault(i => i.Item.Def.Id == id)?.Item;
        if (w == null) { inv.TryAdd(ItemDatabase.Create(id)); w = inv.Items.FirstOrDefault(i => i.Item.Def.Id == id)?.Item; }
        inv.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        if (w != null) inv.EquipTo(w, Remiris.Inventory.EquipSlot.RightHand);
        P.Combat.ApplyWeapon(w?.Def);
    }

    async Task RigClipTests()
    {
        ReleaseAll();
        var rig = P.Rig;
        if (rig == null) { Check(false, "rig clips the player has a HumanRig", "no rig", "rigclips"); return; }
        bool use0 = HumanRig.UseClips;
        HumanRig.UseClips = true;

        // ---- the data: every string step, the Tight grip, block, parry, power press and stance in both hands; locomotion
        var classes = new[] { (WeaponClass.Slash, "slash"), (WeaponClass.Pierce, "pierce"), (WeaponClass.Jab, "jab"), (WeaponClass.Blunt, "blunt"), (WeaponClass.None, "unarmed") };
        var missing = new System.Collections.Generic.List<string>();
        foreach (var side in new[] { "R", "L" })
        {
            foreach (var (c, tag) in classes)
            {
                var steps = WeaponMovesets.Strings[c];
                for (int i = 0; i < steps.Length; i++)
                {
                    string n = $"HR_{side}_{tag}_{i + 1}_{steps[i].Name.ToLowerInvariant().Replace(' ', '_')}";
                    if (!HumanRig.HasClip(n)) missing.Add(n);
                }
            }
            foreach (var g in new[] { "two_light", "two_heavy", "block", "parry", "power_press", "stance", "stance_walk" })
                if (!HumanRig.HasClip($"HR_{side}_{g}")) missing.Add($"HR_{side}_{g}");
        }
        foreach (var l in new[] { "idle", "walk", "run", "sprint", "back", "strafe_L", "strafe_R", "turn_L", "turn_R" })
            if (!HumanRig.HasClip($"HR_loco_{l}")) missing.Add($"HR_loco_{l}");
        Check(missing.Count == 0 && HumanRig.Clips.Count >= 55,
            "rig clips every weapon string step, the two-hand swings, block, parry, power press and stance have a right-hand and a left-hand clip, and locomotion has idle, walk, run, sprint, back, strafe and turn",
            $"clips={HumanRig.Clips.Count} missing=[{string.Join(",", missing.Take(6))}]", "rigclips");

        // ---- the left-hand clip is the right-hand clip mirrored
        var a = new float[HumanRig.Joint.Count]; var b = new float[HumanRig.Joint.Count];
        HumanRig.Sample(HumanRig.Clips["HR_R_slash_3_cleave"], 1.5f, a);
        HumanRig.Sample(HumanRig.Clips["HR_L_slash_3_cleave"], 1.5f, b);
        bool mirrored = Mathf.IsEqualApprox(a[HumanRig.Joint.ShRX], b[HumanRig.Joint.ShLX]) && Mathf.IsEqualApprox(a[HumanRig.Joint.ShRZ], -b[HumanRig.Joint.ShLZ])
                        && Mathf.IsEqualApprox(a[HumanRig.Joint.SpineY], -b[HumanRig.Joint.SpineY]) && Mathf.IsEqualApprox(a[HumanRig.Joint.ThLX], b[HumanRig.Joint.ThRX])
                        && Mathf.Abs(a[HumanRig.Joint.ShRX] - a[HumanRig.Joint.ShLX]) > 0.3f;
        Check(mirrored, "rig clips a left-hand swing is the right-hand swing mirrored (weapon arm, twist and footwork swap sides)",
            $"R ShRX {a[HumanRig.Joint.ShRX]:0.00} L ShLX {b[HumanRig.Joint.ShLX]:0.00} twist {a[HumanRig.Joint.SpineY]:0.00}/{b[HumanRig.Joint.SpineY]:0.00}", "rigclips");

        // ---- in play: the clip follows the hand that holds the weapon
        await Place(new Vector3(44f, 0.05f, 44f), 0f, 10);
        EquipLeft(ItemDatabase.StreetCleaver);
        await Frames(3);
        string sideL = rig.WeaponSide;
        P.Stamina.Refill(); P.Combat.TryAttack();
        string clipL = "";
        for (int i = 0; i < 20 && !clipL.StartsWith("HR_"); i++) { await Frames(1); clipL = rig.Clip; }
        await WaitPhase(CombatPhase.Idle, 200);
        EquipRight(ItemDatabase.StreetCleaver);
        await Frames(3);
        string sideR = rig.WeaponSide;
        P.Stamina.Refill(); P.Combat.TryAttack();
        string clipR = "";
        for (int i = 0; i < 20 && !clipR.StartsWith("HR_"); i++) { await Frames(1); clipR = rig.Clip; }
        await WaitPhase(CombatPhase.Idle, 200);
        Check(sideL == "L" && clipL.StartsWith("HR_L_slash_") && sideR == "R" && clipR.StartsWith("HR_R_slash_"),
            "rig clips a weapon in the left hand swings with the left arm's clips, and in the right hand with the right arm's",
            $"left: side {sideL} clip {clipL}; right: side {sideR} clip {clipR}", "rigclips");

        // ---- locomotion: standing plays the idle clip, moving plays a stride clip; off gives the old poses back
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand); P.Combat.ApplyWeapon(null);
        await Frames(20);
        string idle = rig.Clip;
        Input.ActionPress(InputActions.MoveForward);
        await Frames(40);
        string moving = rig.Clip;
        Input.ActionRelease(InputActions.MoveForward);
        HumanRig.UseClips = false;
        await Frames(3);
        string off = rig.Clip;
        HumanRig.UseClips = use0;
        await Frames(10);
        Check(idle is "HR_loco_idle" or "HR_R_stance" && moving is "HR_loco_walk" or "HR_loco_run" or "HR_loco_sprint" && off == "",
            "rig clips standing plays the idle clip, moving plays a walk or run stride, and switching the clips off gives the procedural poses back",
            $"idle={idle} moving={moving} off='{off}'", "rigclips");
        ReleaseAll();
        FoeLookTests();
    }

    /// <summary>Foe bodies (Oriid 12/03-04): each Beast tribe wears its own body, and a Hulk tagged claw or shield wears that variant.</summary>
    void FoeLookTests()
    {
        var stilt = Remiris.Art.ProxyArt.FoeLook("beast", "eco:beast_stiltwing");
        var plain = Remiris.Art.ProxyArt.FoeLook("beast", "");
        var claw = Remiris.Art.ProxyArt.FoeLook("thrall_hulk", "claw");
        var hulk = Remiris.Art.ProxyArt.FoeLook("thrall_hulk", "");
        var none = Remiris.Art.ProxyArt.FoeLook("no_such_foe", "");
        Check(stilt?.family == "beast_stiltwing" && stilt?.file == "beast_stiltwing_anims.glb" && plain?.family == "beast_hollowhorn"
              && claw?.family == "hulk_claw" && hulk?.family == "hulk" && none == null,
            "foe looks a Beast reads its tribe from the spawn tag (default Hollowhorn), and a Hulk tagged claw wears the claw variant",
            $"stilt={stilt} plain={plain} claw={claw} hulk={hulk} none={none}", "rigclips");
        bool clips = Remiris.Art.ProxyArt.BeastTribes.All(t => CombatAnim.Get($"EN_{t}_windup") != null) && CombatAnim.Get("EN_hulk_shield_idle") != null;
        Check(!FileAccess.FileExists(CombatAnim.ClipsPath) || clips, "foe looks every Beast tribe and Hulk variant has its clips in anim/clips.json",
            $"clips={clips}", "rigclips");
    }
}
