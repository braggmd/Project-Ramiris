using Godot;
using Remiris.AI;
using Remiris.Combat;
using Remiris.Shared;

namespace Remiris.Art;

/// <summary>12/31 [DRAFT - Claude]: how a leap looks. The body now travels while its ring fills (AI/EnemyAILeap.cs), but the clips
/// were made for a foe that stood still until the blow, so it glided. On the way in:
///   Gallop  a charge runs on the run clip, then its strike (or the end of its attack clip) lands with the blow
///   Spring  a pounce or a dive on foot leaves the ground and comes down on the blow
///   Dip     a flying foe drops to the player's height
///   Lean    a thrust puts its weight forward
/// Looks only: nothing here moves the body that hits or is hit.</summary>
public partial class ProxyFoe
{
    public enum LeapLook { None, Gallop, Spring, Dip, Lean }
    /// <summary>What the last leap looked like, and how high or low the model went (tests).</summary>
    public LeapLook Leaping { get; private set; }
    public float LeapPeak { get; private set; }
    public string LeapClip { get; private set; } = "";
    float _leapFrom = -1f, _tilt, _lift; bool _ending; string _attackClip = ""; float _attackSpeed = 1f;

    public static LeapLook LookOf(EnemyAI e) => e.CurMove?.Id switch
    {
        "charge" or "drag_charge" or "trample" or "gale_pass" or "bluff" => LeapLook.Gallop,
        _ when e.Def.Id == "binder" => LeapLook.Dip,
        "leap" or "dive" or "rake" or "unhinge" => LeapLook.Spring,
        _ => LeapLook.Lean,
    };

    void LeapLookTick(float d)
    {
        if (Foe == null || !IsInstanceValid(Foe) || Model == null) return;
        bool on = Foe.Leapt && Foe.State == AiState.Windup && !Foe.Health.IsDead;
        float tilt = 0f, lift = 0f;
        if (on)
        {
            float left = Foe.WindupLeft;
            if (_leapFrom < 0f) { _leapFrom = Mathf.Max(0.05f, left); LeapPeak = 0f; _ending = false; Leaping = LookOf(Foe); if (Leaping == LeapLook.Gallop) StartRun(); }
            float k = 1f - Mathf.Clamp(left / _leapFrom, 0f, 1f);
            switch (Leaping)
            {
                case LeapLook.Gallop: if (!_ending) EndRun(left); tilt = 0.06f; break;
                case LeapLook.Spring:
                    float big = Foe.CurMove?.Id == "unhinge" ? 0.4f : Foe.Def.Id == "skirler" ? 1f : 0.65f;   // a long body lifts and tips less
                    lift = Constants.FoeSpringHeight * big * 4f * k * (1f - k);
                    tilt = (k < 0.2f ? -k * 5f : Mathf.Lerp(-1f, 1f, (k - 0.2f) / 0.8f)) * Constants.FoeSpringTilt * big; break;
                case LeapLook.Dip: lift = -Constants.FoeDipDepth * k * k; tilt = Constants.FoeSpringTilt * k; break;
                case LeapLook.Lean: tilt = Constants.FoeLeanTilt * k; break;
            }
            _tilt = tilt; _lift = lift;
            if (Mathf.Abs(lift) > Mathf.Abs(LeapPeak)) LeapPeak = lift;
        }
        else
        {
            if (_leapFrom < 0f && _tilt == 0f && _lift == 0f) return;
            _leapFrom = -1f;
            if (Foe.State != AiState.Strike || Foe.Health.IsDead)
            {
                float k = Mathf.Min(1f, d * 9f);
                _tilt = Mathf.Abs(_tilt) < 0.004f ? 0f : _tilt * (1f - k); _lift = Mathf.Abs(_lift) < 0.01f ? 0f : _lift * (1f - k);
            }
        }
        Model.Position = Model.Position with { Y = _lift };
        Model.Rotation = new Vector3(_tilt, Mathf.Pi, 0f);
    }

    /// <summary>The run clip of the same body, by its own naming (EN_beast_hollowhorn_perilous, WL_bear_attack: ..._run).</summary>
    void StartRun()
    {
        LeapClip = "";
        if (CombatAnim.FindPlayer(Model) is not { } ap) return;
        _attackClip = ap.CurrentAnimation; _attackSpeed = Mathf.Max(0.1f, ap.SpeedScale * ap.GetPlayingSpeed());
        int cut = _attackClip.LastIndexOf('_');
        string run = cut < 0 ? "" : _attackClip[..(cut + 1)] + "run";
        if (cut < 0 || !ap.HasAnimation(run)) { _ending = true; return; }
        ap.GetAnimation(run).LoopMode = Animation.LoopModeEnum.Linear;
        ap.Play(run, 0.06, 1.2f); LeapClip = run;
    }

    void EndRun(float left)
    {
        if (CombatAnim.FindPlayer(Model) is not { } ap) { _ending = true; return; }
        string strike = _attackClip.StartsWith("EN_") ? _attackClip[..(_attackClip.LastIndexOf('_') + 1)] + "strike" : "";
        var c = CombatAnim.Get(ap.HasAnimation(strike) ? strike : _attackClip);
        if (c == null || c.Hit <= 0f) { _ending = true; return; }
        float speed = c.Name == strike ? 1f : _attackSpeed, lead = Mathf.Min(c.Hit / speed, 0.16f);
        if (left > lead) return;
        _ending = true; LeapClip = c.Name;
        ap.Play(c.Name, 0.05, speed); ap.Seek(Mathf.Max(0f, c.Hit - left * speed), true);
    }
}
