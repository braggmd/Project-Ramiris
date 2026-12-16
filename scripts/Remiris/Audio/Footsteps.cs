using Godot;
using Remiris.World;

namespace Remiris.Audio;

/// <summary>Sound pass 12/10: the player's footsteps, by what is underfoot. One step per stride (a child's stride is
/// shorter, a sprint's longer), a little pitch variety per step, softer while the stealth hold is held, and a landing
/// thud after a real fall. The surface is the element grid's cell under the feet (grass, planks, stone, snow, ice,
/// water, metal, mud...), wet stone splashes; with no cell it is the scene's usual ground (SceneSound.GroundFor).
/// Stone bodies, the downed and the dead make no steps. Plays on the Effects bus, the quietest one-shot. PROTOTYPE.
/// Sound feel 12/16: with a rig, a step sounds when a foot plants (the rig's gait phase: each leg reaches its forward
/// swing once a cycle), so the ear and the eye agree at every speed; the stride table stays as the fall-back for a body
/// with no rig. The left foot lands a touch lower than the right.</summary>
public partial class Footsteps : Node
{
    public const float StrideAdult = 1.6f, StrideChild = 1.1f, SprintStride = 1.25f, MinSpeed = 0.6f, LandAfter = 0.35f, StealthDb = -9f;
    public Remiris.Player.PlayerController P;
    public int Steps { get; private set; }
    public int Landings { get; private set; }
    public string LastId { get; private set; } = "";
    float _dist, _air;
    bool _wasFloor = true;
    int _plant = int.MinValue;
    /// <summary>Steps that fired on a foot plant of the rig (the rest came from the stride table).</summary>
    public int PlantSteps { get; private set; }
    /// <summary>The last step's pitch offset for its foot alone (without the random variety), for tests.</summary>
    public float LastFootBias { get; private set; }
    int _rigSteps; float _sinceRig = 9f;
    /// <summary>Which foot the last step was (true: left).</summary>
    public bool LastLeft { get; private set; }
    public float LastPitch { get; private set; } = 1f;

    /// <summary>Which half of the gait cycle a phase is in: 0 from the left leg's forward swing (phase pi/2, where the
    /// walk, run and sprint clips straighten the left knee: the left foot lands), 1 from the right leg's (3 pi/2). A change
    /// between two frames is a foot on the ground.</summary>
    public static int PlantIndex(float gaitPhase) => Mathf.FloorToInt(Mathf.PosMod(gaitPhase - Mathf.Pi * 0.5f, Mathf.Tau) / Mathf.Pi) & 1;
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
        var rig = P.Rig;
        if (rig != null && IsInstanceValid(rig) && rig.IsInsideTree() && rig.Visible)
        {   // the rig's feet: a step when the plant count moves (either way: a backpedal runs the cycle in reverse)
            int plant = PlantIndex(rig.GaitPhase);
            if (_plant == int.MinValue || speed < MinSpeed) { _plant = plant; _rigSteps = rig.Steps; _dist = 0f; return; }
            _dist += speed * d; _sinceRig += d;
            // upright gaits: the rig counts its own plants (body feel 12/16: per-leg clocks, HumanRig.Steps)
            if (rig.Steps != _rigSteps) { _rigSteps = rig.Steps; _plant = plant; _sinceRig = 0f; _dist = 0f; PlantSteps++; Step(rig.LastStepLeft); return; }
            if (_sinceRig < 0.6f) { _plant = plant; return; }
            // crouch, crawl and walls keep the old cycle: a step when the gait phase passes a contact
            if (plant != _plant) { _plant = plant; _dist = 0f; PlantSteps++; Step(plant == 0); return; }
            // the rig is not stepping (paused, a held clip, off screen): keep time by the rig's own stride, with some slack
            if (_dist < Mathf.Max(RigStride(speed), rig.GaitStride) * 1.25f) return;
            _dist = 0f;
            Step(Steps % 2 == 0);
            return;
        }
        if (speed < MinSpeed) { _dist = Mathf.Min(_dist, StrideFor(speed) * 0.5f); return; }
        _dist += speed * d;
        if (_dist < StrideFor(speed)) return;
        _dist = 0f;
        Step(Steps % 2 == 0);
    }

    /// <summary>The rig's own stride at a speed (the same numbers the legs use), metres per step.</summary>
    public float RigStride(float speed)
    {
        float kid = P != null && P.ChildMode ? 0.7f : 1f;
        float walk = Remiris.Shared.Constants.WalkSpeed * kid;
        float sprintN = Mathf.Clamp((speed - walk) / Mathf.Max(0.1f, Remiris.Shared.Constants.SprintSpeed - walk), 0f, 1f);
        return Mathf.Lerp(Remiris.Shared.Constants.HumanStrideWalk, Remiris.Shared.Constants.HumanStrideSprint, sprintN) * kid;
    }

    float StrideFor(float speed)
    {
        float s = Remiris.Story.AgeStage.Current == Remiris.Story.Age.Child ? StrideChild : StrideAdult;
        return speed > 6.5f ? s * SprintStride : s;
    }

    void Step(bool left)
    {
        string id = SurfaceIdAt(P.GlobalPosition);
        Steps++; LastId = id; LastLeft = left;
        LastFootBias = left ? Remiris.Shared.Constants.SoundFootLeftPitch : 0f;
        LastPitch = 0.92f + (float)_rng.NextDouble() * 0.16f + LastFootBias;
        AudioHooks.Play(id, null, LastPitch, P.StealthHeld ? StealthDb : 0f);
    }
}
