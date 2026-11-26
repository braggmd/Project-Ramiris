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
        AudioHooks.Placeholder($"ai.sfx.{archetype}.{ev}");
    }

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
