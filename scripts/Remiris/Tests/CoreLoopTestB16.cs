using System.Threading.Tasks;
using Godot;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V75Spirit()
    {
        bool flags = CastMap.IsRanged(CastMap.Effect.PyreFireball)
                     && !CastMap.IsRanged(CastMap.Effect.AimedTeleport)
                     && !CastMap.IsRanged(CastMap.Effect.FlashStep)
                     && ElementAbilities.Primary(Polarity.Thermal).Ranged
                     && !ElementAbilities.EmbodiedOf(Polarity.Thermal).Ranged
                     && Mathf.IsEqualApprox(LiveTuning.Get("spirit.radius", -1f), Constants.SpiritRadius);
        await Place(new Vector3(0f, 0.05f, -80f), 0f, 6);
        bool blocksFar = P.Caster.WouldFizzle(CastMap.Effect.PyreFireball, P.GlobalPosition + new Vector3(0f, 1f, 40f));
        bool allowsNear = !P.Caster.WouldFizzle(CastMap.Effect.PyreFireball, P.GlobalPosition + new Vector3(0f, 1f, 8f));
        bool allowsMove = !P.Caster.WouldFizzle(CastMap.Effect.AimedTeleport, P.GlobalPosition + new Vector3(0f, 1f, 60f));
        var near = MakeDummy("SpiritNear", new Vector3(0f, 0.4f, -72f), 60f);
        await AimFrom(new Vector3(0f, 0.05f, -80f), near.GlobalPosition + Vector3.Up);
        P.Caster.Select(Polarity.Electrostatic);
        P.Energy.DebugRefill();
        DebugSettings.UnlimitedPowers = true;
        int castsNear = P.Caster.CastsFired;
        float nearHp = near.Health.Current;
        await Cast(70);
        bool landed = P.Caster.CastsFired > castsNear && near.Health.Current < nearHp - 0.5f;
        DebugSettings.UnlimitedPowers = false;
        near.QueueFree();
        Check(flags && blocksFar && allowsNear && allowsMove && landed,
            "v7.5 B16 A ranged cast past 25 m fizzles with no message. A cast inside the radius still lands. Movement casts are not ranged",
            $"flags={flags} far={blocksFar} near={allowsNear} move={allowsMove} landed={landed}", "powers");
    }
}
