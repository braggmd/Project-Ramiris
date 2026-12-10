using Godot;
using Remiris.World;

namespace Remiris.Audio;

/// <summary>Sound pass 12/10: the player's footsteps, by what is underfoot. One step per stride (a child's stride is
/// shorter, a sprint's longer), a little pitch variety per step, softer while the stealth hold is held, and a landing
/// thud after a real fall. The surface is the element grid's cell under the feet (grass, planks, stone, snow, ice,
/// water, metal, mud...), wet stone splashes; with no cell it is the scene's usual ground (SceneSound.GroundFor).
/// Stone bodies, the downed and the dead make no steps. Plays on the Effects bus, the quietest one-shot. PROTOTYPE.</summary>
public partial class Footsteps : Node
{
    public const float StrideAdult = 1.6f, StrideChild = 1.1f, SprintStride = 1.25f, MinSpeed = 0.6f, LandAfter = 0.35f, StealthDb = -9f;
    public Remiris.Player.PlayerController P;
    public int Steps { get; private set; }
    public int Landings { get; private set; }
    public string LastId { get; private set; } = "";
    float _dist, _air;
    bool _wasFloor = true;
    readonly System.Random _rng = new(1210);

    public static Footsteps AttachTo(Remiris.Player.PlayerController p)
    {
        if (p == null) return null;
        if (p.GetNodeOrNull<Footsteps>("Footsteps") is { } had) return had;
        var f = new Footsteps { Name = "Footsteps", P = p };
        p.AddChild(f);
        return f;
    }

    /// <summary>The footstep id for a surface (wet hard ground splashes).</summary>
    public static string IdFor(Surface s, float wet = 0f) => s switch
    {
        Surface.Grass or Surface.Brush => "step_grass",
        Surface.Planks => "step_wood",
        Surface.Metal => "step_metal",
        Surface.Water => "step_water",
        Surface.Ice => "step_ice",
        Surface.Snow => "step_snow",
        Surface.Mud or Surface.Ash or Surface.Sludge or Surface.Cloth => "step_dirt",
        Surface.Stone or Surface.Ancient => wet > 0.3f ? "step_water" : "step_stone",
        _ => "",
    };

    /// <summary>What a step at this point sounds like.</summary>
    public static string SurfaceIdAt(Vector3 feet)
    {
        if (ElementWorld.CellAt(feet) is { } c && IdFor(c.Now, c.Wet) is { Length: > 0 } id) return id;
        return "step_" + SceneSound.GroundFor(SceneSound.Scene?.Invoke() ?? "");
    }

    public override void _PhysicsProcess(double delta) => Tick((float)delta);

    public void Tick(float d)
    {
        if (P == null || !IsInstanceValid(P) || !P.IsInsideTree()) return;
        if (P.IsStone || P.Downed || P.Health == null || P.Health.IsDead) { _dist = 0f; return; }
        bool floor = P.IsOnFloor();
        if (!floor) { _air += d; _wasFloor = false; return; }
        if (!_wasFloor)
        {   // touched down: a thud after a real fall, else the first step
            _wasFloor = true;
            if (_air >= LandAfter) { Landings++; LastId = "step_land"; AudioHooks.Play("step_land", null, 0.95f + (float)_rng.NextDouble() * 0.1f, P.StealthHeld ? StealthDb : 0f); _dist = 0f; }
            _air = 0f;
        }
        _air = 0f;
        var v = P.Velocity with { Y = 0f };
        float speed = v.Length();
        if (speed < MinSpeed) { _dist = Mathf.Min(_dist, StrideFor(speed) * 0.5f); return; }
        _dist += speed * d;
        if (_dist < StrideFor(speed)) return;
        _dist = 0f;
        Step();
    }

    float StrideFor(float speed)
    {
        float s = Remiris.Story.AgeStage.Current == Remiris.Story.Age.Child ? StrideChild : StrideAdult;
        return speed > 6.5f ? s * SprintStride : s;
    }

    void Step()
    {
        string id = SurfaceIdAt(P.GlobalPosition);
        Steps++; LastId = id;
        AudioHooks.Play(id, null, 0.9f + (float)_rng.NextDouble() * 0.2f, P.StealthHeld ? StealthDb : 0f);
    }
}
