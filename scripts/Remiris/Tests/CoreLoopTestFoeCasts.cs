using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 powers pass step 3: foes cast at the player, with a warning, and each power marks the player its own way. Tag: foecast.</summary>
public partial class CoreLoopTest
{
    async Task FoeCastTests()
    {
        ReleaseAll();
        await Place(new Vector3(0f, 0.05f, 30f), 0f, 8);
        var home = P.GlobalPosition;
        var af = P.Afflictions;
        af.Clear(); P.Health.Heal(999f);
        var foe = EnemyAI.Spawn(_main, "cultist", home + new Vector3(0f, 0.05f, 7f), 0f);
        await Frames(4);
        foe.Freeze_(true);
        var cast = EnemyCaster.Attach(foe, Polarity.Thermal);
        cast.Manual = true;

        // ---- the warning: a ring where it will land, the power's shape over the caster, and time to react
        cast.Begin();
        await Frames(3);
        var ring = _main.GetNodeOrNull<Node3D>("FoeCastRing") ?? GetTree().CurrentScene.GetNodeOrNull<Node3D>("FoeCastRing");
        bool warned = cast.Casting && ring != null && ring.GlobalPosition.DistanceTo(home) < 0.5f && cast.Windup >= 1f
                      && foe.GetChildren().Any(c => c.Name.ToString().StartsWith("PowerHand_"));
        float hp0 = P.Health.Current;
        cast.DebugFinish();
        await Frames(2);
        bool burned = cast.Fired == 1 && cast.Landed == 1 && af.Burning && P.Health.Current < hp0 - 1f;
        float hp1 = P.Health.Current;
        await Frames(70);
        bool ticking = P.Health.Current < hp1 - 1f && af.BurnDamageDealt > 0f;
        Check(warned && burned && ticking,
            "foecast a foe's cast is announced by a ring on the ground and the power's shape overhead, and a landed Pyre cast sets the player burning",
            $"warned={warned} ring={(ring != null)} windup={cast.Windup:0.0}s burned={burned} burn damage={af.BurnDamageDealt:0.0}", "foecast");

        // ---- stepping out of the ring avoids it
        af.Clear(); P.Health.Heal(999f);
        cast.Begin(); await Frames(2);
        await Place(home + new Vector3(8f, 0f, 0f), 0f, 3);
        int landed0 = cast.Landed; hp0 = P.Health.Current;
        cast.DebugFinish(); await Frames(2);
        bool steppedOut = cast.Landed == landed0 && !af.Burning && Mathf.IsEqualApprox(P.Health.Current, hp0, 0.01f);
        await Place(home, 0f, 3);

        // ---- breaking the caster's stance breaks the cast
        foe.Freeze_(false);
        cast.Begin(); await Frames(2);
        int fired0 = cast.Fired;
        foe.Host.EnsureStun(1.5f);
        await Frames(6);
        bool broken = !cast.Casting && cast.Interrupted == 1 && cast.Fired == fired0;
        foe.Host.ClearAll();
        for (int i = 0; i < 180 && foe.State == AiState.Stunned; i++) await Frame();   // let it shake the stun off before holding it still again
        foe.Freeze_(true);
        await Frames(4);
        Check(steppedOut && broken,
            "foecast leaving the ring avoids the cast, and stunning the caster during the windup breaks it",
            $"stepped out={steppedOut} broken={broken} interrupted={cast.Interrupted}", "foecast");

        // ---- each power marks the player its own way
        var notes = new List<string>(); bool allOk = true;
        void Note(string name, bool ok, string detail) { allOk &= ok; notes.Add($"{name}={(ok ? "ok" : "BAD")}({detail})"); }

        af.Clear(); P.Health.Heal(999f);
        af.Hit(Polarity.Kinetic, foe);
        await Frames(2);
        Note("hoarfrost", af.Chilled && Mathf.IsEqualApprox(P.AfflictionSpeedMult, Constants.FoeChillSpeedMult), $"speed x{P.AfflictionSpeedMult:0.00}");

        af.Clear(); await Frames(2);
        bool speedBack = Mathf.IsEqualApprox(P.AfflictionSpeedMult, 1f);
        DebugSettings.UnlimitedPowers = false;
        P.Energy.DebugRefill(); float e0 = P.Energy.Energy;
        af.Hit(Polarity.Electrostatic, foe);
        Note("volt", P.StaggerT > 0f && P.Energy.Energy < e0 - 5f && speedBack, $"stagger {P.StaggerT:0.00}s energy -{e0 - P.Energy.Energy:0}");
        float dryStagger = P.StaggerT;
        await Frames(40);

        af.Clear(); P.Health.Heal(999f);
        af.Hit(Polarity.Aqua, foe);
        bool wet = af.Wet;
        af.Hit(Polarity.Electrostatic, foe);
        Note("aqua then volt", wet && P.StaggerT > dryStagger * 1.5f, $"wet stagger {P.StaggerT:0.00}s vs dry {dryStagger:0.00}s");
        await Frames(60);

        af.Clear(); P.Health.Heal(999f);
        af.Hit(Polarity.Luminous, foe);
        await Frames(2);
        Note("dawnlight", af.Dazzled && af.DazzleAlpha > 0.5f, $"whiteout {af.DazzleAlpha:0.00}");

        af.Clear(); P.Health.Heal(999f); await Place(home, 0f, 4);
        float d0 = P.GlobalPosition.DistanceTo(foe.GlobalPosition);
        af.Hit(Polarity.Gravitational, foe);
        await Frames(20);
        float d1 = P.GlobalPosition.DistanceTo(foe.GlobalPosition);
        Note("draw", d1 < d0 - 0.5f, $"{d0:0.0} m -> {d1:0.0} m");

        await Place(home, 0f, 4);
        d0 = P.GlobalPosition.DistanceTo(foe.GlobalPosition);
        af.Hit(Polarity.Resonant, foe);
        await Frames(20);
        d1 = P.GlobalPosition.DistanceTo(foe.GlobalPosition);
        Note("thrum", d1 > d0 + 0.5f, $"{d0:0.0} m -> {d1:0.0} m");
        await Place(home, 0f, 4);

        af.Clear(); P.Health.Heal(999f);
        af.Hit(Polarity.Aqua, foe); af.Hit(Polarity.Thermal, foe);
        Note("wet stops fire", !af.Burning && !af.Wet, "");
        Check(allOk, "foecast each power marks the player its own way: chilled slows, a jolt staggers and drains, wet makes the jolt worse and stops fire, dawnlight whites out, draw pulls, thrum shoves",
            string.Join(" ", notes), "foecast");

        // ---- Aqua heals the caster's allies
        var hurt = EnemyAI.Spawn(_main, "cultist", foe.GlobalPosition + new Vector3(2f, 0f, 0f), 0f);
        await Frames(4);
        hurt.Freeze_(true);
        hurt.Health.Damage(40f);
        float hh = hurt.Health.Current;
        cast.Power = Polarity.Aqua;
        cast.Begin(); await Frames(2); cast.DebugFinish(); await Frames(2);
        Check(hurt.Health.Current > hh + 1f && cast.Healed >= 1 && EnemyCaster.AroundCaster(Polarity.Aqua),
            "foecast an Aqua cast heals the caster's allies standing in its ring", $"ally {hh:0} -> {hurt.Health.Current:0} healed={cast.Healed}", "foecast");
        hurt.QueueFree();

        // ---- a dodge roll's safe frames avoid a cast; draft priest powers cover all six priests
        af.Clear(); P.Health.Heal(999f);
        int avoided0 = af.Avoided;
        P.DebugIFrames(0.5f);
        bool dodged = !af.Hit(Polarity.Thermal, foe) && af.Avoided == avoided0 + 1 && !af.Burning;
        bool priests = StoryDraft.Priests.All(p => StoryDraft.PriestPowers.ContainsKey(p.Id));
        Check(dodged && priests, "foecast a dodge roll avoids a cast, and every priest has a draft power for both phases",
            $"dodged={dodged} priests with powers={StoryDraft.PriestPowers.Count}/6", "foecast");

        foe.QueueFree();
        af.Clear(); P.Health.Heal(999f); P.Energy.DebugRefill();
        await Frames(30);
        await Place(home, 0f, 4);
    }
}
