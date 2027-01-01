using System.Collections.Generic;
using Godot;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.UI;

/// <summary>
/// Framer v3 combined indicator. The arcs in the art are cast STATE (0–4), not charge fill.
/// Charge stays on the existing magic circles. Filenames still say DRAFT; the integration is the approved set.
/// State 3 is dual focus with pooled seconds &lt;= 3. State 4 is pooled seconds &gt; 3.
/// </summary>
public static class CastMarkArt
{
    public const int DisplayPixels = 32;
    /// <summary>Empty when the last load succeeded. LoadFromFile reads the OS path, which an exported pck does not provide, so the imported resource is the one an export can see.</summary>
    public static string LastLoadError { get; private set; } = "";
    public static string LastLoadHow { get; private set; } = "";
    static readonly Dictionary<(Polarity, int), Texture2D> Cache = new();

    public static string Slug(Polarity p) => p switch
    {
        Polarity.Kinetic => "hoarfrost",
        Polarity.Thermal => "pyre",
        Polarity.Luminous => "dawnlight",
        Polarity.Electrostatic => "volt",
        Polarity.Resonant => "thrum",
        Polarity.Gravitational => "draw",
        _ => "aqua",
    };

    public static Texture2D For(Polarity p, int state)
    {
        state = Mathf.Clamp(state, 0, 4);
        if (Cache.TryGetValue((p, state), out var have) && GodotObject.IsInstanceValid(have)) return have;
        string res = $"res://textures/hud/cast_v3/ramiris_combined_{Slug(p)}_{state}_64px_v3_DRAFT.png";
        Texture2D loaded = null;
        if (ResourceLoader.Exists(res))
        {
            loaded = EngineCalls.Load<Texture2D>(res);
            LastLoadHow = loaded != null ? "imported" : "";
        }
        if (loaded == null)
        {
            var img = Image.LoadFromFile(ProjectSettings.GlobalizePath(res));
            if (img != null)
            {
                loaded = ImageTexture.CreateFromImage(img);
                LastLoadHow = "file";
            }
        }
        if (loaded == null)
            LastLoadError = $"Could not load {res}. Import it so an export (all_resources) packs it. LoadFromFile only sees the OS path, and ERR_CANT_OPEN from the audio driver is not this file.";
        else
            LastLoadError = "";
        if (loaded != null) Cache[(p, state)] = loaded;
        return loaded;
    }
}
