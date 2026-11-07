namespace Remiris.Core;

/// <summary>The player-facing title (working title, not final) - the ONE place to change it. Shown in the window title and
/// the in-game title text. Internal names (project, folders, namespaces, README header, zip names) stay Remiris.</summary>
public static class GameTitle
{
    public const string Name = "Dawn of Romance";
    public const string Build = "v6.2.11";
    /// <summary>Window title, e.g. "Dawn of Romance - core-loop test v5.5".</summary>
    public const string Window = Name + " - core-loop test " + Build;
    /// <summary>In-game title text (HUD top-left).</summary>
    public static readonly string Hud = Name.ToUpperInvariant() + "  -  CORE-LOOP TEST " + Build;
}
