#nullable enable
namespace VoxelMining;

public static class HudLayout
{
    public const int CountRows = 6;
    public const float RowPx = 22f; // PROTOTYPE
    public const float CountsPad = 18f; // PROTOTYPE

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

    public static int CountsHeight(float scale) =>
        (int)System.MathF.Ceiling((CountRows * RowPx + CountsPad) * scale);
}
