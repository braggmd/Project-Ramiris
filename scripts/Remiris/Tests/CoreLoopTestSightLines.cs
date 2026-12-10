using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>v10 fix (12/10): the sight rules a foe already in the fight uses (Perception.Engaged): all-round sense inside
/// Constants.EngagedSenseRadius, and more than one sight line past a small block. Both came from the openai enc_2_01 flake
/// (a foe lost a player standing in the open for one tick). Scripted target, high in the air, away from every level. Tag: openai.</summary>
public partial class CoreLoopTest
{
    async Task SightLineTests()
    {
        var lab = new Vector3(400f, 300f, 400f);
        var foe = EnemyAI.Spawn(_main, "thrall", lab, 0f);   // facing -Z
        foe.Target = null; foe.SetPhysicsProcess(false); foe.SetProcess(false);
        var dummyBody = new Node3D { Name = "SightStubBody" }; _main.AddChild(dummyBody);
        var stub = new StubTarget { Body = dummyBody };
        await Frames(2);
        foe.GlobalPosition = lab;
        var def = foe.Def; var eye = foe.Eye; var fwd = foe.Forward;
        bool Sees(Vector3 at, bool engaged) { foe.Sense.Engaged = engaged; dummyBody.GlobalPosition = at; return foe.Sense.CanSee(def, foe, eye, fwd, stub, out _); }

        // 1. all round inside the engaged radius (a Pack Hunter turned by a lunge overshoot or a blow)
        bool engBehind = Sees(lab + new Vector3(0, 0, 4.4f), true);
        bool engFar = Sees(lab + new Vector3(0, 0, Constants.EngagedSenseRadius + 1.5f), true); string engFarWhy = foe.Sense.Blocked;
        stub.Hide = true; bool engHid = Sees(lab + new Vector3(0, 0, 3f), true); string engHidWhy = foe.Sense.Blocked; stub.Hide = false;
        bool idleBehind = Sees(lab + new Vector3(0, 0, 4.4f), false); string idleWhy = foe.Sense.Blocked;
        Check(engBehind && !engFar && engFarWhy == "cone" && !engHid && engHidWhy == "hidden" && !idleBehind && idleWhy == "cone",
            "openai a foe already in the fight does not lose a player 4.4 m behind it (a lunge overshoot or a blow turned it); past the engaged radius, hidden, or not yet fighting, the cone still holds",
            $"engaged-behind={engBehind} engaged-far={engFarWhy} engaged-hidden={engHidWhy} idle-behind={idleWhy}", "openai");

        // 2. a small block on the one eye-to-chest line (a Warden at 1.5 m, "wall by Block")
        var tgt = lab + new Vector3(0, 0, -3f);
        var nub = new StaticBody3D { Name = "SightNub" };
        nub.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.3f, 0.3f, 0.3f) } });
        _main.AddChild(nub); nub.GlobalPosition = (eye + tgt + Vector3.Up * 1.0f) * 0.5f;
        await Frames(2);
        bool nubEng = Sees(tgt, true);
        bool nubIdle = Sees(tgt, false); string nubIdleWhy = foe.Sense.Blocked;
        nub.QueueFree();
        var slab = new StaticBody3D { Name = "SightSlab" };
        slab.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(4f, 4f, 0.4f) } });
        _main.AddChild(slab); slab.GlobalPosition = lab + new Vector3(0, 1f, -1.5f);
        await Frames(2);
        bool slabEng = Sees(tgt, true); string slabWhy = foe.Sense.Blocked;
        slab.QueueFree();
        Check(nubEng && !nubIdle && nubIdleWhy == "wall" && !slabEng && slabWhy == "wall",
            "openai a foe in the fight sees past a small block on its one sight line (feet, hips or head still in view); a full wall still hides the player, and a foe not yet fighting keeps the single line",
            $"nub engaged={nubEng} nub idle={nubIdleWhy} wall engaged={slabWhy}", "openai");

        foe.Sense.Engaged = false;
        foe.QueueFree(); dummyBody.QueueFree();
        await Frames(2);
    }
}
