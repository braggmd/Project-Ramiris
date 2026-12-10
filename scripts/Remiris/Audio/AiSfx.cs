using Remiris.AI;

namespace Remiris.Audio;

/// <summary>
/// One door for enemy barks. Every id is ai.sfx.&lt;archetype&gt;.&lt;event&gt; and is silent.
/// The names Framer maps are listed in data/ai_sfx_events.json. No streams are generated.
/// </summary>
public static class AiSfx
{
    /// <summary>Where the bark sounds (callers that know the foe pass it; null plays it flat).</summary>
    static Godot.Vector3? At;
    /// <summary>Hurt barks at most this often (ms): the hit sound carries every blow, the grunt only some.</summary>
    public const ulong HurtGapMs = 350;
    static ulong _hurtMs;
    public static void Play(string archetype, string ev, Godot.Vector3 at) { At = at; try { Play(archetype, ev); } finally { At = null; } }
    public static void Play(string archetype, string ev)
    {
        if (string.IsNullOrEmpty(archetype) || string.IsNullOrEmpty(ev)) return;
        if (Never(archetype, ev)) { Refused++; return; }   // v9 AI 12/04: Oriid's rulings, see Never
        string bark = $"ai.sfx.{archetype}.{ev}";
        AudioHooks.Placeholder(bark);
        if (SoundPass.BarkFile(bark) is string file && (ev != "hurt" || Godot.Time.GetTicksMsec() - _hurtMs >= HurtGapMs))
        {
            if (ev == "hurt") _hurtMs = Godot.Time.GetTicksMsec();
            AudioHooks.Play(file, At);
        }   // sound pass 12/10: the pack's bark files play
    }

    /// <summary>Sounds Oriid's rulings say can never happen: no Warden, Hulk or thrall yields; none of them retreats; a
    /// Pack Hunter never yields (its leaderless rout is pack.retreat, which stays). Refused, never played.</summary>
    public static bool Never(string archetype, string ev) => archetype switch
    {
        "warden" or "hulk" or "thrall" => ev is "yield" or "retreat",
        "pack" => ev == "yield",
        _ => false,
    };
    public static int Refused { get; private set; }

    public static string Archetype(EnemyAI e)
    {
        if (e == null) return "thrall";
        if (e.IsHandler) return "guard";
        return e.Kind switch
        {
            EnemyAI.ThrallKind.PackHunter => "pack",
            EnemyAI.ThrallKind.Hulk => "hulk",
            EnemyAI.ThrallKind.Warden => "warden",
            _ => "thrall",
        };
    }
}
