using Godot;
using Remiris.Shared;

namespace Remiris.Field;

/// <summary>
/// S1 hand dials in screen space, after the 3D tonemap, so the art-bible colours stay exact.
/// The centre is still the five-point star. Backing, outline, and the one charge sweep sit around it.
/// </summary>
public partial class HandDialOverlay : CanvasLayer
{
    public const string BackingHex = "#0B0E14";
    public const string RingHex = "#EBEFE8";

    PolarityCaster _caster;
    DialDraw _draw;

    public static HandDialOverlay Attach(Node parent, PolarityCaster caster)
    {
        var layer = new HandDialOverlay { Name = "HandDialOverlay", Layer = 30 };
        parent.AddChild(layer);
        layer._caster = caster;
        layer._draw = new DialDraw { MouseFilter = Control.MouseFilterEnum.Ignore };
        layer._draw.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(layer._draw);
        return layer;
    }

    public override void _Process(double delta)
    {
        _draw.QueueRedraw();
    }

    sealed partial class DialDraw : Control
    {
        static Texture2D _disc;

        public override void _Draw()
        {
            var layer = GetParent() as HandDialOverlay;
            var caster = layer?._caster;
            var cam = caster?.Camera;
            if (caster == null || cam == null) return;
            var chest = caster.ChestPoint;
            if (cam.IsPositionBehind(chest)) return;
            var body = cam.UnprojectPosition(chest);
            float scale = GetViewportRect().Size.Y / 720f;
            float radius = Constants.HandDialRadiusPx * scale;
            float apart = Constants.HandDialOffsetPx * scale;
            DrawHand(caster.SealOf(Hand.Left), radius, scale, body + new Vector2(-apart, 0f));
            DrawHand(caster.SealOf(Hand.Right), radius, scale, body + new Vector2(apart, 0f));
        }

        void DrawHand(RuneSeal seal, float radius, float scale, Vector2 at)
        {
            if (seal == null || !seal.Visible) return;
            float past = Constants.HandDialBackingPastPx * scale;
            float outer = radius + past;
            DrawTextureRect(Disc(), new Rect2(at - Vector2.One * outer, Vector2.One * outer * 2f), false);
            var track = new Color(RingHex) { A = 0.35f };
            var key = new Color(RingHex) { A = 0.85f };
            DrawArc(at, radius, 0f, Mathf.Tau, 72, track, Constants.HandDialTrackPx * scale, true);
            float sweep = Mathf.Clamp(seal.StarTrace, 0f, 1f);
            if (sweep > 0.001f)
            {
                float a0 = -Mathf.Pi / 2f;
                float a1 = a0 + sweep * Mathf.Tau;
                DrawArc(at, radius, a0, a1, 72, key, Constants.HandDialKeyPx * scale, true);
                DrawArc(at, radius, a0, a1, 72, PolarityVisuals.Color(seal.Polarity), Constants.HandDialKeyPx * scale * 0.55f, true);
            }
            DrawStar(at, radius * 0.38f, sweep, PolarityVisuals.Color(seal.Polarity));
        }

        void DrawStar(Vector2 center, float radius, float trace, Color color)
        {
            if (trace <= 0.001f) return;
            const int n = 5;
            const int hop = 2;
            float shown = trace * n;
            for (int i = 0; i < n && i < shown; i++)
            {
                float t = Mathf.Clamp(shown - i, 0f, 1f);
                float a0 = -Mathf.Pi / 2f + Mathf.Tau * ((i * hop) % n) / n;
                float a1 = -Mathf.Pi / 2f + Mathf.Tau * (((i + 1) * hop) % n) / n;
                var va = center + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * radius;
                var vb = center + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * radius;
                DrawLine(va, va.Lerp(vb, t), color, 2.5f, true);
            }
        }

        static Texture2D Disc()
        {
            if (_disc != null && GodotObject.IsInstanceValid(_disc)) return _disc;
            const int n = 128;
            var img = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
            var rgb = new Color(BackingHex);
            float mid = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x - mid, y - mid).Length() / mid;
                    float ring = Constants.HandDialRadiusPx / (Constants.HandDialRadiusPx + Constants.HandDialBackingPastPx);
                    float a = d >= 1f ? 0f
                        : d <= ring ? Mathf.Lerp(Constants.HandDialBackingCenter, Constants.HandDialBackingEdge, d / ring)
                        : Mathf.Lerp(Constants.HandDialBackingEdge, 0f, (d - ring) / (1f - ring));
                    img.SetPixel(x, y, new Color(rgb.R, rgb.G, rgb.B, a));
                }
            _disc = ImageTexture.CreateFromImage(img);
            return _disc;
        }
    }
}
