using Remiris.AI;

namespace Remiris.Audio;

/// <summary>
/// One door for enemy barks. Every id is ai.sfx.&lt;archetype&gt;.&lt;event&gt; and is silent.
/// The names Framer maps are listed in data/ai_sfx_events.json. No streams are generated.
/// </summary>
public static class AiSfx
{
    public static void Play(string archetype, string ev)
    {
        if (string.IsNullOrEmpty(archetype) || string.IsNullOrEmpty(ev)) return;
        if (Never(archetype, ev)) { Refused++; return; }   // v9 AI 12/04: Oriid's rulings, see Never
        AudioHooks.Placeholder($"ai.sfx.{archetype}.{ev}");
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
