using System.Collections.Generic;
using Godot;
using Remiris.Characters;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>
/// Projects the live breath sprites and composites them on a flat background.
/// A pixel counts when its contrast against that background is high enough to see.
/// </summary>
public static class BreathContrast
{
    public const int Width = 1280;
    public const int Height = 720;
    public const float MinContrast = 1.15f;

    public struct Score
    {
        public float MaxContrast;
        public int ClearancePx;
        public float Outside;
        public float Overlap;
        public int Pixels;
    }

    public static Score Measure(Camera3D cam, Node3D body, Color background, List<BodyCondition.BreathBit> bits, Image mask)
    {
        var score = new Score();
        if (cam == null || body == null || bits == null || bits.Count == 0 || mask == null) return score;
        var pix = new Dictionary<int, Color>();
        foreach (var bit in bits)
            Stamp(cam, bit, mask, background, pix);
        if (pix.Count == 0) return score;

        var crown = Project(cam, body.GlobalPosition + Vector3.Up * Constants.CapsuleHeight, out bool crownOk);
        var capA = Project(cam, body.GlobalPosition + Vector3.Up * Constants.CapsuleRadius, out _);
        var capB = Project(cam, body.GlobalPosition + Vector3.Up * (Constants.CapsuleHeight - Constants.CapsuleRadius), out _);
        var mid = body.GlobalPosition + Vector3.Up * (Constants.CapsuleHeight * 0.5f);
        var edge = Project(cam, mid + cam.GlobalTransform.Basis.X * Constants.CapsuleRadius, out _);
        var center = Project(cam, mid, out _);
        float rad = edge.DistanceTo(center);

        float minY = Height;
        int outside = 0;
        int seen = 0;
        foreach (var pair in pix)
        {
            int x = pair.Key % Width;
            int y = pair.Key / Width;
            float contrast = Ratio(pair.Value, background);
            if (contrast < MinContrast) continue;
            if (contrast > score.MaxContrast) score.MaxContrast = contrast;
            seen++;
            if (y < minY) minY = y;
            var p = new Vector2(x, y);
            if (!Inside(p, capA, capB, rad)) outside++;
        }
        score.Pixels = seen;
        score.Outside = seen == 0 ? 0f : outside / (float)seen;
        score.Overlap = seen == 0 ? 0f : 1f - score.Outside;
        score.ClearancePx = crownOk ? (int)(crown.Y - minY) : 0;
        return score;
    }

    static void Stamp(Camera3D cam, BodyCondition.BreathBit bit, Image mask, Color background, Dictionary<int, Color> pix)
    {
        var origin = Project(cam, bit.Position, out bool ok);
        if (!ok || bit.Along < 0.001f || bit.Across < 0.001f) return;
        var view = cam.GlobalPosition - bit.Position;
        if (view.LengthSquared() < 0.0001f) return;
        view = view.Normalized();
        var along = bit.Drift - view * bit.Drift.Dot(view);
        if (along.LengthSquared() < 0.0001f) along = Vector3.Up - view * view.Dot(Vector3.Up);
        if (along.LengthSquared() < 0.0001f) return;
        along = along.Normalized();
        var across = along.Cross(view).Normalized();
        var tip = Project(cam, bit.Position + along * (bit.Along * 0.5f), out bool tipOk);
        var side = Project(cam, bit.Position + across * (bit.Across * 0.5f), out bool sideOk);
        if (!tipOk || !sideOk) return;
        var alongPx = tip - origin;
        var acrossPx = side - origin;
        float halfL = alongPx.Length();
        float halfW = acrossPx.Length();
        if (halfL < 0.5f || halfW < 0.5f) return;
        var au = alongPx / halfL;
        var av = acrossPx / halfW;
        int x0 = Mathf.Clamp((int)(origin.X - halfL - halfW - 2f), 0, Width - 1);
        int x1 = Mathf.Clamp((int)(origin.X + halfL + halfW + 2f), 0, Width - 1);
        int y0 = Mathf.Clamp((int)(origin.Y - halfL - halfW - 2f), 0, Height - 1);
        int y1 = Mathf.Clamp((int)(origin.Y + halfL + halfW + 2f), 0, Height - 1);
        int mw = mask.GetWidth();
        int mh = mask.GetHeight();
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var d = new Vector2(x - origin.X, y - origin.Y);
                float u = d.Dot(au) / halfL;
                float v = d.Dot(av) / halfW;
                if (u * u + v * v > 1f) continue;
                int tx = Mathf.Clamp((int)((u * 0.5f + 0.5f) * (mw - 1)), 0, mw - 1);
                int ty = Mathf.Clamp((int)((v * 0.5f + 0.5f) * (mh - 1)), 0, mh - 1);
                var sample = mask.GetPixel(tx, ty);
                float a = sample.A * bit.Alpha;
                if (a < 0.02f) continue;
                var src = new Color(bit.Tint.R * sample.R, bit.Tint.G * sample.G, bit.Tint.B * sample.B);
                int key = y * Width + x;
                var dst = pix.TryGetValue(key, out var have) ? have : background;
                pix[key] = new Color(
                    src.R * a + dst.R * (1f - a),
                    src.G * a + dst.G * (1f - a),
                    src.B * a + dst.B * (1f - a));
            }
    }

    static Vector2 Project(Camera3D cam, Vector3 world, out bool ok)
    {
        var local = cam.GlobalTransform.Basis.Inverse() * (world - cam.GlobalPosition);
        float depth = -local.Z;
        if (depth < 0.08f)
        {
            ok = false;
            return Vector2.Zero;
        }
        float fy = (Height * 0.5f) / Mathf.Tan(Mathf.DegToRad(cam.Fov * 0.5f));
        ok = true;
        return new Vector2(
            Width * 0.5f + local.X / depth * fy,
            Height * 0.5f - local.Y / depth * fy);
    }

    static bool Inside(Vector2 p, Vector2 a, Vector2 b, float rad)
    {
        var ab = b - a;
        float den = ab.LengthSquared();
        float t = den < 0.001f ? 0f : Mathf.Clamp((p - a).Dot(ab) / den, 0f, 1f);
        return p.DistanceTo(a + ab * t) <= rad;
    }

    static float Ratio(Color a, Color b)
    {
        float l1 = Lum(a);
        float l2 = Lum(b);
        return (Mathf.Max(l1, l2) + 0.05f) / (Mathf.Min(l1, l2) + 0.05f);
    }

    static float Lum(Color c)
    {
        float r = Lin(c.R), g = Lin(c.G), b = Lin(c.B);
        return 0.2126f * r + 0.7152f * g + 0.0722f * b;
    }

    static float Lin(float c) => c <= 0.04045f ? c / 12.92f : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f);
}
