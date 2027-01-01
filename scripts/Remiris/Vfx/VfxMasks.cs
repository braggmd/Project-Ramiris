using System;
using System.Collections.Generic;
using Godot;
using Remiris.Core;

namespace Remiris.Vfx;

/// <summary>The spec's 14 soft masks (128 px, red channel = shape), drawn in code once so no texture files are needed
/// yet. The art thread's atlas can replace any of them by dropping res://vfx/masks/&lt;name&gt;.png in.</summary>
public static class VfxMasks
{
    public const int Size = 128;
    static readonly string[] Names = { "tongue", "puff", "dot", "star", "star4", "streak", "shard", "flake", "drop", "ring", "ring_dash", "wisp", "circle", "diamond" };
    static readonly Dictionary<string, Texture2D> _tex = new();

    public static bool Known(string name) => Array.IndexOf(Names, name) >= 0;

    public static Texture2D Get(string name)
    {
        if (!Known(name)) name = "puff";
        if (_tex.TryGetValue(name, out var t)) return t;
        string file = $"res://vfx/masks/{name}.png";
        if (ResourceLoader.Exists(file)) return _tex[name] = EngineCalls.Load<Texture2D>(file);
        var img = Image.CreateEmpty(Size, Size, true, Image.Format.L8);
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                // centred coordinates, x right, y up, -1..1
                float u = (x + 0.5f) / Size * 2f - 1f, v = 1f - (y + 0.5f) / Size * 2f;
                float m = Mathf.Clamp(Shape(name, u, v), 0f, 1f);
                img.SetPixel(x, y, new Color(m, m, m));
            }
        img.GenerateMipmaps();
        return _tex[name] = ImageTexture.CreateFromImage(img);
    }

    static float Shape(string name, float u, float v)
    {
        float r = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u);
        switch (name)
        {
            case "tongue":   // a flame: wide round foot, narrowing to a tip at the top
            {
                float t = (v + 0.85f) / 1.75f;                 // 0 at the foot, 1 at the tip
                if (t < 0f || t > 1f) return 0f;
                float w = 0.62f * Mathf.Sqrt(Mathf.Max(0f, 1f - t)) * Mathf.Min(1f, t * 4f + 0.35f);
                return w <= 0f ? 0f : (1f - Mathf.Abs(u) / w) * (1f - t * 0.55f);
            }
            case "puff": return (1f - r / (0.9f + 0.08f * Mathf.Sin(a * 5f) + 0.05f * Mathf.Sin(a * 9f + 1f))) * 1.2f;
            case "dot": return 1f - r / 0.6f;
            case "circle": return Mathf.Clamp((0.85f - r) * 8f, 0f, 1f);
            case "star": return Spikes(r, a, 5, 0.25f);
            case "star4": return Spikes(r, a, 4, 0.18f);
            case "streak": return (1f - Mathf.Abs(u) / 0.14f) * (1f - Mathf.Abs(v));
            case "shard": { float h = (v + 0.9f) / 1.8f; return h < 0f || h > 1f ? 0f : (1f - Mathf.Abs(u + 0.1f * v) / (0.5f * (1f - h) + 0.02f)) * 1.3f; }
            case "flake": return 1f - r / (0.55f + 0.12f * Mathf.Cos(a * 6f));
            case "drop": { float c = Mathf.Sqrt(u * u + (v + 0.3f) * (v + 0.3f)); float tip = v > -0.3f ? 1f - Mathf.Abs(u) / (0.5f * (1f - (v + 0.3f) / 1.1f) + 0.001f) : 1f - c / 0.5f; return v > 0.8f ? 0f : tip; }
            case "ring": return 1f - Mathf.Abs(r - 0.72f) / 0.14f;
            case "ring_dash": return (1f - Mathf.Abs(r - 0.72f) / 0.14f) * (Mathf.Sin(a * 8f) > -0.2f ? 1f : 0f);
            case "wisp": { float c = u - 0.35f * Mathf.Sin(v * 2.4f); return (1f - Mathf.Abs(c) / (0.16f * (1f - Mathf.Abs(v)) + 0.01f)) * (1f - Mathf.Abs(v)); }
            case "diamond": return 1f - (Mathf.Abs(u) + Mathf.Abs(v)) / 0.85f;
            default: return 1f - r;
        }
    }

    static float Spikes(float r, float a, int n, float core)
    {
        float s = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * n * 0.5f)), 6f);
        float reach = core + (0.95f - core) * s;
        return 1f - r / reach;
    }
}
