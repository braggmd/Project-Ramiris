using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Oriid 12/03: the Binder as a wasp (fast, erratic, venomous, worst in a swarm; clear tells). Tag: wasp.</summary>
public partial class CoreLoopTest
{
    async Task WaspTests()
    {
        ReleaseAll();
        var home = new Vector3(60f, 0.05f, 60f);
        await Place(home, 0f, 8);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.Afflictions.Clear();
        float Hp() => P.Health.Current;

        // ---- data: fast, a venom sting (perilous thrust) and the Bind (perilous grab)
        var def = EnemyDefs.Get("binder");
        var kit = FoeMoves.Table["binder"];
        bool data = def.ChaseSpeed >= 10f && kit.Any(m => m.Id == "sting" && m.Peril == Peril.Thrust) && kit.Any(m => m.Id == "dive" && m.Peril == Peril.Grab)
                    && kit.Any(m => m.Id == "buffet" && m.Peril == Peril.None);
        Check(data, "wasp The Binder is a fast flyer: a wing buffet (amber, blockable), a seizing dive (a perilous grab) and a venom sting (a perilous thrust)",
            $"chase={def.ChaseSpeed} kit={string.Join(",", kit.Select(m => m.Id + ":" + m.Peril))}", "wasp");

        // ---- erratic flight: it hovers and darts sideways at random while it closes
        var w = EnemyAI.Spawn(_main, "binder", home + new Vector3(0f, 0f, -22f), 0f);
        await Frames(2);
        w.Target = P;
        var r = EnemyRole.Of(w);
        w.Enter(AiState.Chase);
        int j0 = r.Jinks;
        Vector3 last = w.GlobalPosition; float sideways = 0f;
        for (int i = 0; i < 150; i++)
        {
            await Frame();
            var step = w.GlobalPosition - last; last = w.GlobalPosition;
            var toP = (P.GlobalPosition - w.GlobalPosition) with { Y = 0f };
            if (toP.LengthSquared() > 0.01f) sideways += Mathf.Abs(step.Dot(toP.Normalized().Cross(Vector3.Up)));
        }
        bool hovers = r.HoverNow > Constants.BinderHover * 0.5f;
        Check(r.Jinks - j0 >= 3 && sideways > 1.5f && hovers, "wasp It flies erratically: it darts sideways at random while it closes, hovering off the ground",
            $"jinks={r.Jinks - j0} sideways={sideways:0.0} m hover={r.HoverNow:0.00}", "wasp");
        w.QueueFree();
        await Frames(2);

        // ---- the sting: a perilous thrust that holds still for its tell; a hit adds venom, which burns and wears off
        await Place(home, 0f, 4);
        var s = EnemyAI.Spawn(_main, "binder", home + new Vector3(0f, 0f, -1.6f), 0f);
        await Frames(2);
        s.Target = P;
        var sr = EnemyRole.Of(s);
        sr.DebugHoldCooldown(99f);
        s.ForceMoveId = "sting"; s.Enter(AiState.Windup);
        await Frames(2);
        bool tell = s.CurrentPeril == Peril.Thrust && s.SteerAdd == Vector3.Zero;
        float hp0 = Hp();
        for (int i = 0; i < 90 && P.Afflictions.VenomStacks == 0; i++) await Frame();
        bool envenomed = P.Afflictions.VenomStacks == 1 && sr.Envenoms == 1 && Hp() < hp0 && P.Afflictions.Bound;
        float hp1 = Hp();
        await Frames(60);
        bool burns = Hp() < hp1 - Constants.BinderVenomPerSecond * 0.5f;
        Check(tell && envenomed && burns, "wasp Its sting winds up as a perilous thrust (it stops darting for the tell); a hit binds and adds venom that keeps burning",
            $"bound={P.Afflictions.Bound} tell={tell} peril={s.CurrentPeril} stacks={P.Afflictions.VenomStacks} envenoms={sr.Envenoms} burn={hp1 - Hp():0.0}", "wasp");

        s.QueueFree();
        await Frames(2);
        // ---- a swarm stacks it: three stings is a full load that slows; it wears off
        P.Afflictions.Envenom(); P.Afflictions.Envenom(); P.Afflictions.Envenom();
        await Frames(2);
        bool full = P.Afflictions.VenomStacks == Constants.BinderVenomMaxStacks && P.AfflictionSpeedMult < 1f;
        P.Health.SetCurrent(P.Health.MaxHealth);
        await Frames((int)(Constants.BinderVenomSeconds * 60f) + 10);
        bool wore = P.Afflictions.VenomStacks == 0 && P.AfflictionSpeedMult == 1f;
        Check(full && wore, "wasp Stings from a swarm stack venom to a full load (3) that slows the player, and it wears off",
            $"full={full} wore={wore} stacks={P.Afflictions.VenomStacks} speed={P.AfflictionSpeedMult:0.00}", "wasp");

        // ---- the seize: a perilous ring first (it hangs still), then it holds and stings; a dodge in the tell slips it
        P.Health.SetCurrent(P.Health.MaxHealth); P.Afflictions.Clear();
        await Place(home, 0f, 4);
        var g = EnemyAI.Spawn(_main, "binder", home + new Vector3(0f, 0f, -1.5f), 0f);
        await Frames(2);
        g.Target = P;
        var gr = EnemyRole.Of(g);
        for (int i = 0; i < 60 && gr.SeizeTells == 0; i++) { g.GlobalPosition = home + new Vector3(0f, 0.05f, -1.5f); await Frame(); }
        await Frames(2);
        bool ringFirst = gr.SeizeTells == 1 && gr.Holding == null && g.PerilTellShown;
        P.DebugIFrames(0.6f);
        for (int i = 0; i < 40; i++) await Frame();
        bool slipped = gr.Holding == null;
        for (int i = 0; i < 400 && gr.Holding == null; i++) { g.GlobalPosition = P.GlobalPosition + new Vector3(0f, 0f, -1.5f); await Frame(); }
        bool held = gr.Holding == P;
        for (int i = 0; i < 90; i++) await Frame();
        bool stung = P.Afflictions.VenomStacks >= 1;
        Check(ringFirst && slipped && held && stung, "wasp Before it seizes it hangs still with the perilous ring; a dodge in that moment slips it; once it holds, it stings (venom)",
            $"ring={ringFirst} slipped={slipped} held={held} stacks={P.Afflictions.VenomStacks}", "wasp");
        g.Health.Damage(99999f, P);
        await Frames(3);
        g.QueueFree();
        await Frames(2);

        // ---- the dive: a whine as it lines up, then a perilous grab that seizes
        P.Afflictions.Clear();
        await Place(home, 0f, 4);
        var dv = EnemyAI.Spawn(_main, "binder", home + new Vector3(0f, 0f, -2.6f), 0f);
        await Frames(2);
        dv.Target = P;
        var dr = EnemyRole.Of(dv);
        dv.ForceMoveId = "dive"; dv.Enter(AiState.Windup);
        await Frames(2);
        bool whine = dr.Whines == 1 && dv.CurrentPeril == Peril.Grab;
        for (int i = 0; i < 80 && dr.Holding == null; i++) await Frame();
        P.DebugGuard(false, false);
        Check(whine && dr.Holding == P, "wasp Its dive comes with a whine and is a perilous grab: a block does not stop it, and it seizes",
            $"whines={dr.Whines} peril={dv.CurrentPeril} held={dr.Holding == P} holds={dr.Holds} hits={dv.Hits} state={dv.State} grabs={P.GrabsTaken}", "wasp");
        dv.Health.Damage(99999f, P);
        await Frames(3);
        dv.QueueFree();
        P.Afflictions.Clear();
        P.Health.SetCurrent(P.Health.MaxHealth);
        await Frames(2);
    }
}
