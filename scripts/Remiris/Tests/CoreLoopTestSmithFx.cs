using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Combat;
using Remiris.Items;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Smith works read by combat (quests 0019 effects; combat 12/04). Tag: smithfx.</summary>
public partial class CoreLoopTest
{
    async Task SmithFxTests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 8);
        var keepV = SmithHooks.Value; var keepW = SmithHooks.Worn; var keepWeapon = P.Combat.Weapon;
        var fx = new Dictionary<string, float>();
        var worn = new Dictionary<string, float>();
        SmithHooks.Value = (id, e) => fx.TryGetValue(e, out var v) ? v : 0f;
        SmithHooks.Worn = (e, seat) => worn.TryGetValue(e, out var v) ? v : 0f;
        var wd = ItemDatabase.All.Values.First(d => d.Damage > 0f && d.SwingTimeMult > 0f);
        P.Combat.ApplyWeapon(wd);
        float swing0 = P.Combat.SwingTimeMult;
        fx["swing"] = 0.1f; P.Combat.ApplyWeapon(wd);
        float swing1 = P.Combat.SwingTimeMult;

        var fwd = (-P.GlobalBasis.Z with { Y = 0f }).Normalized();
        var foe = EnemyAI.Spawn(_main, "thrall", P.GlobalPosition + fwd * 4f, Mathf.Pi);
        await Frames(3); foe.Freeze_(true);
        float dry = P.Combat.DebugSmithMult(foe);
        fx["wet_bonus"] = 0.2f;
        float dry2 = P.Combat.DebugSmithMult(foe);
        foe.Host.SetTimed(StatusIds.Wet, 1, 5f);
        float wet = P.Combat.DebugSmithMult(foe);
        Check(swing1 < swing0 * 0.95f && Mathf.IsEqualApprox(dry, 1f) && Mathf.IsEqualApprox(dry2, 1f) && Mathf.IsEqualApprox(wet, 1.2f),
            "smithfx A smith's swing work shortens the swing, and wet_bonus adds damage only on a wet foe",
            $"swing={swing0:0.00}->{swing1:0.00} dry={dry2:0.00} wet={wet:0.00}", "smithfx");

        // poison on hit: a slow poison on an unwarded foe; a warded foe shrugs it off
        foe.Health.SetCurrent(foe.Health.MaxHealth);
        bool took = SmithHooks.Poison(foe, P);
        float hp0 = foe.Health.Current;
        await Frames(60);
        float lost = hp0 - foe.Health.Current;
        var warded = EnemyAI.Spawn(_main, "thrall", P.GlobalPosition + fwd * 7f, Mathf.Pi);
        await Frames(3); warded.Freeze_(true);
        EnemyWard.Attach(warded, Polarity.Thermal, 1);
        bool refused = !SmithHooks.Poison(warded, P);
        Check(took && lost > 2f && refused, "smithfx poison_on_hit: a slow poison on an unwarded foe; a ward keeps it off",
            $"took={took} lost={lost:0.0} wardRefused={refused}", "smithfx");
        foe.QueueFree(); warded.QueueFree();

        // worn works: venom, chill, a broken guard's stun and cast damage are all shorter or smaller
        var af = P.Afflictions;
        af.Clear(); af.Envenom(); float venom0 = af.VenomT;
        af.Clear(); af.Hit(Polarity.Kinetic, null); float chill0 = af.ChillT;
        P.Health.SetCurrent(P.Health.MaxHealth); af.Clear(); af.Hit(Polarity.Electrostatic, null); float cast0 = P.Health.MaxHealth - P.Health.Current;
        P.BreakGuard(); float guard0 = P.GuardBrokenT;
        await Frames(Mathf.CeilToInt(guard0 * 60f) + 5);
        worn["venom_short"] = 0.5f; worn["chill_resist"] = 0.5f; worn["cast_guard"] = 0.5f; worn["guard_break_resist"] = 0.5f;
        af.Clear(); af.Envenom(); float venom1 = af.VenomT;
        af.Clear(); af.Hit(Polarity.Kinetic, null); float chill1 = af.ChillT;
        P.Health.SetCurrent(P.Health.MaxHealth); af.Clear(); af.Hit(Polarity.Electrostatic, null); float cast1 = P.Health.MaxHealth - P.Health.Current;
        P.BreakGuard(); float guard1 = P.GuardBrokenT;
        Check(venom1 < venom0 * 0.6f && chill1 < chill0 * 0.6f && cast1 < cast0 * 0.6f && guard1 < guard0 * 0.6f,
            "smithfx Worn works: venom on you, chill and a broken guard's stun are shorter, cast damage is smaller",
            $"venom={venom0:0.0}->{venom1:0.0} chill={chill0:0.0}->{chill1:0.0} cast={cast0:0.0}->{cast1:0.0} guard={guard0:0.0}->{guard1:0.0}", "smithfx");
        af.Clear();
        P.Health.SetCurrent(P.Health.MaxHealth);

        // ward_wear: blows from a blade with it wear a ward faster
        P.Combat.ApplyWeapon(wd);
        var wf = EnemyAI.Spawn(_main, "thrall", P.GlobalPosition + fwd * 9f, Mathf.Pi);
        await Frames(3); wf.Freeze_(true);
        wf.Health.MaxHealth = 5000f; wf.Health.Heal(5000f);
        var ward = EnemyWard.Attach(wf, Polarity.Aqua, 2);
        await Frames(2);
        float i0 = ward.Integrity; wf.Health.Damage(40f, P); float plain = i0 - ward.Integrity;
        fx["ward_wear"] = 0.5f;
        i0 = ward.Integrity; wf.Health.Damage(40f, P); float worked = i0 - ward.Integrity;
        Check(plain > 0f && worked > plain * 1.4f, "smithfx ward_wear: the same blow wears a ward further with the smith's work",
            $"plain={plain:0.000} worked={worked:0.000}", "smithfx");
        wf.QueueFree();
        SmithHooks.Value = keepV; SmithHooks.Worn = keepW;
        P.Combat.ApplyWeapon(keepWeapon);   // the stats were cached with the test's works on: read them again without
        P.Combat.ApplyWeapon(null);
        await Frames(Mathf.CeilToInt(guard1 * 60f) + 5);
    }
}
