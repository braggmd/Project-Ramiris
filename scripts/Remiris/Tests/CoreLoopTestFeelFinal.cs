using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>combat 12/04: the final combat feel pass. Tag: feelfinal. Each weapon's whole string is played by an ideal hand
/// against a standing foe: how soon the first blow lands, whether every step connects at its own reach, how much of the
/// string is hit-stop, and how quickly an input becomes motion. Writes user://combat_feel.md.</summary>
public partial class CoreLoopTest
{
    public const float FeelFirstHitMax = 0.40f;    // the player's first blow is never slower than a foe's ordinary tell + a beat
    public const float FeelStopShareMax = 0.15f;   // hit-stop no more than 15% of a string
    public const float FeelStringMax = 2.2f, FeelHeavyStringMax = 3.2f;   // a whole string, finisher included (a heavy weapon 3.2 s)

    async Task FeelFinalTests()
    {
        const string tag = "feelfinal";
        ReleaseAll();
        var at = new Vector3(30f, 0.05f, -55f);
        await Place(at, 0f, 8);
        var fwd = (-P.GlobalBasis.Z with { Y = 0f }).Normalized();
        var foe = EnemyAI.Spawn(_main, "cultist", at + fwd * 1.3f, Mathf.Pi);
        await Frames(2);
        foe.Freeze_(true); foe.Health.MaxHealth = 99999f; foe.Health.Heal(99999f);
        P.CombatOverride = () => true;
        P.Health.GodMode = true;
        var md = new StringBuilder("| weapon | first blow (s) | steps landed | string (s) | hit-stop (s, share) | damage / s | posture / s |\n|---|---|---|---|---|---|---|\n");
        var bad = new List<string>(); var postRate = new Dictionary<string, float>();
        foreach (var (id, label) in new[] { (ItemDatabase.StreetCleaver, "cleaver (slash)"), (ItemDatabase.GuardFlechette, "flechette (pierce)"), (ItemDatabase.ShadowNeedle, "needle (jab)"), (ItemDatabase.IronMaul, "maul (blunt)") })
        {
            EquipHand(id, true);
            await Place(at, 0f, 20);
            foe.GlobalTransform = new Transform3D(new Basis(Vector3.Up, Mathf.Pi), at + fwd * 1.3f);
            foe.Health.Heal(99999f); foe.AddPosture(-9999f, null);
            await Frames(30);
            int steps = WeaponMovesets.For(P.Combat.Weapon).Length;
            var landed = new HashSet<int>(); double t = 0, first = -1, stop = 0; float hp0 = foe.Health.Current, post = 0f;
            int hs0 = Remiris.Feedback.Hitstop.Count;
            void OnHit(Node target, float dmg, Vector3 point, Vector3 dir) { if (first < 0) first = t; landed.Add(P.Combat.ComboStep); post += P.Combat.LastHitPosture; }
            P.Combat.OnHitDetail += OnHit;
            int started = 0, lastSw = P.Combat.SwingsStarted;
            for (int f = 0; f < 60 * 4; f++)
            {
                if (started < steps && P.Combat.TryAttack()) started++;
                int hc = Remiris.Feedback.Hitstop.Count;
                await Frame();
                t += 1.0 / 60.0;
                if (Remiris.Feedback.Hitstop.Count != hc) stop += Remiris.Feedback.Hitstop.LastDuration;
                if (foe.PostureBroken) foe.AddPosture(-9999f, null);
                if (started >= steps && P.Combat.Phase == CombatPhase.Idle) break;
            }
            P.Combat.OnHitDetail -= OnHit;
            float dealt = hp0 - foe.Health.Current;
            double share = t <= 0 ? 0 : stop / t;
            md.Append($"| {label} | {first:0.00} | {landed.Count}/{steps} | {t:0.00} | {stop:0.00} ({share:P0}) | {dealt / t:0} | {post / t:0} |\n");
            postRate[label] = (float)(post / t);
            if (first < 0 || first > FeelFirstHitMax) bad.Add($"{label} first blow {first:0.00}s");
            if (landed.Count < steps) bad.Add($"{label} landed {landed.Count}/{steps}");
            if (t > (P.Combat.Weapon?.Class == WeaponClass.Blunt ? FeelHeavyStringMax : FeelStringMax)) bad.Add($"{label} string {t:0.00}s");
            if (share > FeelStopShareMax) bad.Add($"{label} hit-stop {share:P0}");
            await Frames(30);
        }
        if (postRate.Count == 4 && postRate.OrderByDescending(kv => kv.Value).First().Key != "maul (blunt)") bad.Add("blunt does not break posture fastest");
        var path = ProjectSettings.GlobalizePath("user://combat_feel.md");
        System.IO.File.WriteAllText(path, md.ToString());
        Check(bad.Count == 0, "feelfinal Every weapon's first blow lands within 0.40 s, every step of its string connects at its own reach, the string ends within 2.2 s (a heavy one 3.2 s) hit-stop stays under 15% of it, and blunt breaks a guard fastest",
            bad.Count == 0 ? path : string.Join("; ", bad), tag);

        // input to motion: a tap's release starts the swing on that frame; a dodge press opens the i-frames on that frame
        EquipHand(ItemDatabase.StreetCleaver, true);
        await Place(at, 0f, 20);
        Input.ActionPress(InputActions.HandLeft); await Frames(2);
        Input.ActionRelease(InputActions.HandLeft);
        int swingF = -1;
        for (int i = 0; i < 6 && swingF < 0; i++) { await Frame(); if (P.Combat.Phase != CombatPhase.Idle) swingF = i + 1; }
        await WaitPhase(CombatPhase.Idle, 200); await Frames(20);
        Input.ActionPress(InputActions.MoveBack); Input.ActionPress(InputActions.Dodge); await Frames(2);
        Input.ActionRelease(InputActions.Dodge);   // a dodge is a tap: it goes on the release (a held dodge is the two-hand chord)
        int dodgeF = -1;
        for (int i = 0; i < 6 && dodgeF < 0; i++) { await Frame(); if (P.IFrameT > 0f) dodgeF = i + 1; }
        ReleaseAll(); await Frames(30);
        Check(swingF is >= 1 and <= 2 && dodgeF is >= 1 and <= 2, "feelfinal An attack tap becomes a swing and a dodge press becomes i-frames within 2 frames",
            $"swing={swingF}f dodge={dodgeF}f", tag);
        P.CombatOverride = null; P.Health.GodMode = false;
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        foe.QueueFree(); await Frames(2);
    }
}
