using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>A Warden's rank (story thread's fight passes, Cult enemy bible: Paviser and Herald are Warden variants).</summary>
public enum WardenRank { Warden, Paviser, Herald }

/// <summary>
/// The Warden ranks [DRAFT - Claude, PROTOTYPE numbers in Constants], from the story thread's Act 2 and Acts 3-4 fight
/// passes. Both keep a Warden's mind, barks, honour and the Pack Law (they are Kind Warden).
///   Paviser  a shield-bearer that holds a post (a stair, a breach, a gate arch) behind a tall pavise. From the front its
///            pavise turns most of a blow and its break bar barely moves; flank it. It never strays far from its post.
///            It commands the Hulks chained to it: every few seconds it orders one to charge. Its death unchains them
///            (the Warden rule) and breaks the assault (OnRankFell).
///   Herald   a bone horn. It hangs back from the fight and, every so often, sounds the horn (a long, loud windup over its
///            head): each call brings the next wave (WaveCaller, linked to it like a pack). A hit or a break during the
///            windup chokes the call. Killing it stops the waves, and its death unchains its Hulk.
/// </summary>
public partial class EnemyAI
{
    public WardenRank Rank => RankOverride ?? Def.Id switch { "thrall_paviser" => WardenRank.Paviser, "thrall_herald" => WardenRank.Herald, _ => WardenRank.Warden };
    /// <summary>combat 12/04: a captain changes rank mid-fight (Hessa drops her horn and fights as a Warden).</summary>
    public WardenRank? RankOverride;

    /// <summary>A Paviser's post (null = where it was spawned). It holds within Constants.PaviserHoldRadius.</summary>
    public Vector3? Post;
    public int PaviseBlocks { get; private set; }
    public int Orders { get; private set; }
    /// <summary>A Herald's waves: called with (herald, call number from 1); returns the bodies it spawned (linked to the herald).</summary>
    public Func<EnemyAI, int, IEnumerable<EnemyAI>> WaveCaller;
    /// <summary>How many more calls the Herald has in it (-1 = no limit).</summary>
    public int WavesLeft = -1;
    public int Calls { get; private set; }
    public int CallsChoked { get; private set; }
    public bool Sounding => _hornT > 0f;
    /// <summary>A rank fell (the encounter's "assault breaks" or "the waves stop"). Args: the body, its rank.</summary>
    public static event Action<EnemyAI, WardenRank> OnRankFell;
    /// <summary>A Herald's horn call landed. Args: the herald, the call number.</summary>
    public static event Action<EnemyAI, int> OnHornCall;

    float _orderCd = -1f, _hornCd = -1f, _hornT, _hornHurt;
    bool _rankHooked;

    void RankHook()
    {
        if (_rankHooked) return;
        _rankHooked = true;
        Post ??= GlobalPosition;
        if (Rank == WardenRank.Paviser) Health.SourceMultiplier = PaviseMult;
        Health.OnDamaged += (amt, src) =>
        {
            if (amt <= 0f || Health.IsDead) return;
            if (_hornT > 0f) _hornHurt += amt;
            if (Rank == WardenRank.Paviser && PaviseFacing(src))
            {
                PaviseBlocks++;
                Remiris.Feedback.DamageNumber.SpawnText(GetParent(), GlobalPosition + Vector3.Up * (Def.Height + 0.9f), "PAVISE", new Color("#B8BCC4"));
            }
        };
        Health.OnDeath += _ =>
        {
            if (Rank == WardenRank.Warden) return;
            _hornT = 0f;
            Remiris.Core.StoryFlags.Set($"rank.{(Rank == WardenRank.Paviser ? "paviser" : "herald")}.fell");
            OnRankFell?.Invoke(this, Rank);
        };
    }

    /// <summary>The pavise faces the hit: from the front, and not while its guard is broken. 12/30: nor while it gathers itself after
    /// a swing (bait the swing, then hit), or a foe that turns as fast as you walk has no open side at all.</summary>
    bool PaviseFacing(Node src) => Rank == WardenRank.Paviser && !PostureBroken && State != AiState.Recover && SideOf(src) == 1;
    float PaviseMult(Node src) => PaviseFacing(src) ? Constants.PaviseFrontMult : 1f;
    /// <summary>Posture taken: the pavise keeps its break bar from the front; a flank or the back takes the full blow.</summary>
    float RankPostureMult(Node3D src) => PaviseFacing(src) ? Constants.PaviseFrontPosture : 1f;

    /// <summary>The rank's own work, run inside the Warden's tick. True = it handled the frame.</summary>
    bool RankTick(float d, float sf)
    {
        if (Rank == WardenRank.Warden) return false;
        RankHook();
        var tb = Target?.Body;
        if (tb == null || !IsInstanceValid(tb)) return false;
        bool fighting = State is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Windup or AiState.Strike or AiState.Recover;
        if (!fighting) { SteerAdd = Vector3.Zero; return false; }
        var to = Flat(tb.GlobalPosition - GlobalPosition);
        float dist = to.Length();
        if (Rank == WardenRank.Paviser)
        {
            // it holds its post: past the radius it walks back, facing the player, pavise up
            var post = Post ?? GlobalPosition;
            var home = Flat(post - GlobalPosition);
            if (home.Length() > Constants.PaviserHoldRadius && State is not (AiState.Windup or AiState.Strike))
            {
                _drive = true; _desired = home.Normalized() * Def.ChaseSpeed * sf; FaceTo(tb.GlobalPosition, d);
                return true;
            }
            // orders: one chained Hulk charges
            if (_orderCd < 0f) _orderCd = Constants.PaviserOrderFirst;
            _orderCd -= d;
            if (_orderCd <= 0f)
            {
                foreach (var h in Chained())
                    if (h.OrderCharge()) { Orders++; _orderCd = Constants.PaviserOrderGap; Remiris.Story.CombatBarks.Foe(this, "rally"); break; }
                if (_orderCd <= 0f) _orderCd = 0.5f;   // nobody could go: ask again shortly
            }
            return false;
        }
        // ---- the Herald: hang back, sound the horn
        if (_hornT > 0f)
        {
            _drive = true; _desired = Vector3.Zero; FaceTo(tb.GlobalPosition, d);
            _hornT -= d;
            if (_hornHurt >= Constants.HeraldChokeDamage || PostureBroken || State is AiState.Stunned or AiState.Staggered)
            {   // choked: the call dies in its throat
                _hornT = 0f; CallsChoked++; _hornCd = Constants.HeraldCallGap * 0.5f;
                Remiris.Feedback.DamageNumber.SpawnText(GetParent(), GlobalPosition + Vector3.Up * (Def.Height + 0.9f), "CHOKED", new Color("#F2C14E"));
                return false;
            }
            if (_hornT <= 0f) SoundCall();
            return true;
        }
        if (_hornCd < 0f) _hornCd = Constants.HeraldCallFirst;
        _hornCd -= d;
        if (_hornCd <= 0f && WavesLeft != 0 && State is not (AiState.Windup or AiState.Strike))
        {
            _hornT = Constants.HeraldHornWindup; _hornHurt = 0f; _hornCd = Constants.HeraldCallGap;
            Remiris.Audio.AudioHooks.Play("perilous_horn", GlobalPosition);
            Remiris.Feedback.DamageNumber.SpawnText(GetParent(), GlobalPosition + Vector3.Up * (Def.Height + 0.9f), "HORN", new Color("#E8D9A8"));
            return true;
        }
        // keep its distance: it backs off a player who comes close (it still swings if cornered)
        SteerAdd = dist < Constants.HeraldKeepAway && !Dueling && State is not (AiState.Windup or AiState.Strike)
            ? -to.Normalized() * Def.ChaseSpeed * Constants.HeraldBackOff : Vector3.Zero;
        return false;
    }

    void SoundCall()
    {
        Calls++;
        if (WavesLeft > 0) WavesLeft--;
        OnHornCall?.Invoke(this, Calls);
        var spawned = WaveCaller?.Invoke(this, Calls);
        if (spawned == null) return;
        foreach (var e in spawned)
        {
            if (e == null || !IsInstanceValid(e)) continue;
            Morale.Link(e, this);
            e.Target = Target;
            if (Target?.Body != null) { e.Sense.Awareness = 1f; e.Sense.LastKnown = Target.Body.GlobalPosition; e.Sense.HasLastKnown = true; }
            e.Enter(AiState.Chase);
        }
    }

    /// <summary>The Hulks chained to this body, alive.</summary>
    IEnumerable<EnemyAI> Chained() => GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>()
        .Where(e => e != this && IsInstanceValid(e) && e.ChainedTo == this && !e.Health.IsDead);
}
