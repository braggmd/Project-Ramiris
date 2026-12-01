#nullable enable
using System.Collections.Generic;

namespace VoxelMining;

public readonly record struct ScreenRect(string Name, float X, float Y, float W, float H)
{
    public float Right => X + W;
    public float Bottom => Y + H;
}

public static class HudLayout
{
    public const int CountRows = 6;
    public const float RowPx = 28f; // PROTOTYPE line box, taller than the 18 px font so the last row stays inside
    public const float CountsPad = 18f; // PROTOTYPE
    public const float SafeFraction = 0.02f;

    public static float ScaleFor(int width, int height)
    {
        if (height < 1)
            return 1f;
        float scale = height / 720f;
        if (width > 0)
        {
            float narrow = width / 960f;
            if (narrow < scale)
                scale = narrow;
        }
        if (scale < 0.75f)
            scale = 0.75f;
        if (scale > 1.5f)
            scale = 1.5f;
        return scale;
    }

    public static float SafeMargin(int height) => height * SafeFraction;

    public static int CountsHeight(float scale) =>
        (int)System.MathF.Ceiling((CountRows * RowPx + CountsPad) * scale);

    public static List<ScreenRect> Labels(int width, int height)
    {
        float scale = ScaleFor(width, height);
        float margin = SafeMargin(height);
        float row = RowPx * scale;
        float countsH = CountsHeight(scale);
        float targetW = 440f * scale;
        float targetH = row * 1.6f;
        float debugW = 340f * scale;
        var list = new List<ScreenRect>
        {
            new("hint", margin, margin, 760f * scale, row * 2.2f),
            new("goal", margin, margin + row * 2.6f, 620f * scale, row * 3.2f),
            new("counts", margin, height - margin - countsH, 440f * scale, countsH),
            new("target", (width - targetW) * 0.5f, height - margin - targetH - row, targetW, targetH),
            new("debug", width - margin - debugW, margin, debugW, row * 3.4f),
        };
        return list;
    }

    public static bool Fits(int width, int height, out string detail)
    {
        float margin = SafeMargin(height);
        foreach (ScreenRect rect in Labels(width, height))
        {
            if (rect.X < margin - 0.6f || rect.Y < margin - 0.6f ||
                rect.Right > width - margin + 0.6f || rect.Bottom > height - margin + 0.6f ||
                rect.W <= 0f || rect.H <= 0f)
            {
                detail = rect.Name + " x=" + rect.X.ToString("0.0") + " y=" + rect.Y.ToString("0.0") +
                    " r=" + rect.Right.ToString("0.0") + " b=" + rect.Bottom.ToString("0.0") +
                    " margin=" + margin.ToString("0.0");
                return false;
            }
        }
        detail = "";
        return true;
    }
}
