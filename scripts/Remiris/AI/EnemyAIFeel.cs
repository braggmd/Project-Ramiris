using Godot;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>
/// Combat feel for every enemy (claude/festival-spare-polish, Oriid 12/02 "make the game better"):
/// a readable windup tell (a pulsing ground ring at strike reach, a "!" over the head and a tone) on every attacker, and a
/// short white flash plus a stagger shove when the enemy is hurt. The Hulk keeps its own tell.
/// </summary>
public partial class EnemyAI
{
    MeshInstance3D _feelRing;
    StandardMaterial3D _feelRingMat;
    Label3D _feelBang;
    OmniLight3D _hurtFlash;
    float _hurtT;
    bool _feelWired, _tellPlayed;
    public int TellsShown { get; private set; }
    public int HurtFlashes { get; private set; }
    public bool PerilTellShown { get; private set; }

    void FeelTick(float d)
    {
        if (!_feelWired) WireFeel();
        bool tell = State == AiState.Windup && Kind != ThrallKind.Hulk;
        if (_feelRing != null)
        {
            _feelRing.Visible = tell;
            _feelBang.Visible = tell;
            if (tell)
            {
                float wind = CurMove?.Windup ?? Def.WindupTime;
                float k = Mathf.Clamp(StateTime / Mathf.Max(0.05f, wind), 0f, 1f);   // fills toward the hit
                bool peril = CurrentPeril != Peril.None;   // v9: art thread's tell kit (vault Claude/art/Enemy_tells_kit_v1_OPTION.md):
                // a perilous move: crimson #b0182c ring and a white diamond over the head; ordinary: an orange ring and "!", which
                // turns to the cream glint #ffe8b0 for the last 6 frames before the hit
                bool glint = !peril && (wind - StateTime) <= 0.1f;
                float grow = (ReachNow + Def.Radius + 0.3f) / Mathf.Max(0.1f, Def.AttackReach + Def.Radius + 0.3f);
                _feelRingMat.AlbedoColor = peril ? new Color(0.69f, 0.094f, 0.173f, 0.35f + 0.45f * k) : new Color(1f, 0.35f - 0.3f * k, 0.05f, 0.2f + 0.35f * k);
                _feelRing.Scale = new Vector3((0.4f + 0.6f * k) * grow, 1f, (0.4f + 0.6f * k) * grow);
                _feelBang.Text = peril ? "\u25C6" : "!";
                _feelBang.Modulate = peril ? Colors.White : glint ? new Color(1f, 0.91f, 0.69f) : new Color(1f, 0.35f, 0.1f);
                PerilTellShown |= peril;
                if (!_tellPlayed) { _tellPlayed = true; TellsShown++; Remiris.Audio.AudioHooks.Play("enemy_tell", GlobalPosition); }
            }
            else _tellPlayed = false;
        }
        if (_hurtT > 0f)
        {
            _hurtT -= d;
            if (_hurtFlash != null) _hurtFlash.LightEnergy = Mathf.Max(0f, _hurtT / Constants.EnemyHurtFlash) * 4f;
        }
    }

    void WireFeel()
    {
        _feelWired = true;
        float r = Def.AttackReach + Def.Radius + 0.3f;
        _feelRingMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(1f, 0.3f, 0.05f, 0.3f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        _feelRing = new MeshInstance3D
        {
            Name = "FeelTell",
            Visible = false,
            MaterialOverride = _feelRingMat,
            Position = new Vector3(0, 0.07f, 0),
            Mesh = new CylinderMesh { TopRadius = r, BottomRadius = r, Height = 0.02f, RadialSegments = 32 },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_feelRing);
        _feelBang = new Label3D
        {
            Name = "FeelBang",
            Text = "!",
            Visible = false,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 96,
            PixelSize = 0.005f,
            OutlineSize = 16,
            Modulate = new Color(1f, 0.35f, 0.1f),
            NoDepthTest = true,
            Position = new Vector3(0, Def.Height + 0.55f, 0),
        };
        AddChild(_feelBang);
        _hurtFlash = new OmniLight3D { Name = "HurtFlash", LightColor = Colors.White, LightEnergy = 0f, OmniRange = 2.2f, Position = new Vector3(0, Def.Height * 0.6f, 0) };
        AddChild(_hurtFlash);
        Health.OnDamaged += (amt, src) =>
        {
            if (amt <= 0f || Health.IsDead) return;
            _hurtT = Constants.EnemyHurtFlash; HurtFlashes++;
            if (src is Node3D n && IsInstanceValid(n) && Kind != ThrallKind.Hulk && State is not (AiState.Strike))
            {   // a little shove away from the hit so it reads (bosses and Hulks barely move)
                var away = GlobalPosition - n.GlobalPosition; away.Y = 0f;
                if (away.LengthSquared() > 0.01f) ApplyCentralImpulse(away.Normalized() * Constants.EnemyHurtShove * Mass / 75f);
            }
        };
    }
}
