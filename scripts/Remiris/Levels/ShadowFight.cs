using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>The King's Shadow, live in the tomb's light hall: plays the fight's beats (ft_shadow_*, story 1a4fcd8) on the
/// fight's own events. The fight itself (moves, ward, what counts inside the light) is the combat thread's and
/// KeeperArena's; this only reads them. [DRAFT - Claude]</summary>
public partial class ShadowFight : Node
{
    public KeeperArena Arena;
    public BossRunner Runner;
    public LevelBeats Beats;
    bool _wardWasUp = true;
    int _parries0 = -1;
    float _darkWait, _t;
    bool _shaftSaid;
    bool _kitArmed = true;
    /// <summary>The Shadow's your_kit moves started (ft_shadow_kit plays on the first).</summary>
    public int KitThrows { get; private set; }

    public static ShadowFight Attach(KeeperArena arena, BossRunner runner)
    {
        var f = new ShadowFight { Name = "ShadowFight", Arena = arena, Runner = runner };
        arena.AddChild(f);
        f.Beats = new LevelBeats { Name = "ShadowBeats", Player = () => arena.Level?.Player };
        f.AddChild(f.Beats);
        f.Beats.Play("ft_shadow_look");
        return f;
    }

    public override void _PhysicsProcess(double delta) => Step((float)delta);

    public void Step(float d)
    {
        var body = Runner?.Body;
        if (Arena == null || body == null || !IsInstanceValid(body) || body.Health == null || body.Health.IsDead) return;
        _t += d;
        var p = Arena.Level?.Player;
        var ward = Runner.Ward;
        if (ward != null)
        {
            if (_wardWasUp && !ward.Up)
            {
                bool lit = Arena.InLight(body.GlobalPosition);
                Beats.Play(lit ? "ft_shadow_light" : "ft_shadow_dark");
                Remiris.Story.EndgameLines.Keeper("dawnlight", lit ? "break_in_light" : "struck_in_dark", body);
            }
            _wardWasUp = ward.Up;
        }
        var mv = Runner.Moves;
        bool kitWindup = mv != null && mv.Now == BossMoves.Step.Windup && mv.Current?.Kind == "copy";
        if (kitWindup && _kitArmed) { KitThrows++; Beats.Play("ft_shadow_kit"); }   // he throws the player's own arts back (once)
        _kitArmed = !kitWindup;
        bool final = mv != null && mv.Stage >= Runner.Data.MaxStage && Runner.Data.MaxStage > 0;
        if (final)
        {
            Beats.Play("ft_shadow_blade");
            if (p != null && IsInstanceValid(p))
            {
                if (_parries0 < 0) _parries0 = p.Parries;
                else if (p.Parries > _parries0) Beats.Play("ft_shadow_parry");
            }
        }
        if (p != null && IsInstanceValid(p) && !_shaftSaid && (Arena.ShaftAt with { Y = 0 }).DistanceTo(p.GlobalPosition with { Y = 0 }) <= 3f) _shaftSaid = Remiris.Story.EndgameLines.Keeper("dawnlight", "shaft_near", body);
        // holding back in the dark while the light comes round
        if (p != null && IsInstanceValid(p) && !Arena.InLight(p.GlobalPosition) && p.Velocity.LengthSquared() < 0.25f) { if ((_darkWait += d) > 3f) Beats.Play("ft_shadow_wait", "The King's Shadow"); }
        else _darkWait = 0f;
        if (_t > 20f && (StoryFlags.Has("comp.saiya.state=party") || StoryFlags.Has("companion.saiya.recruited"))) Beats.Play("ft_shadow_saiya", "Saiya");
    }
}
