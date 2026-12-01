using Godot;
using Remiris.Field;
using Remiris.Shared;

namespace Remiris.UI;

/// <summary>
/// HUD overload seal, drawn per the art sheet's "Overload · ungrammatical discharge" row:
/// Safe = steady gold seal; Warning = rim flickers amber, hairline crack; Critical = seal spins and wobbles, cracks
/// spread, colour bleeds out; Exploding = seal shatters in a white flash (plus a full-screen white flash).
/// Colors from PolarityVisuals.Overload*.
/// </summary>
public partial class OverloadSeal : Control
{
    /// <summary>Full-screen overload flash stays at this fraction. It does not read a settings toggle.</summary>
    public const float SafeFlashScale = 0.25f;
    public static float FlashAlpha(float flash) => flash * 0.6f * SafeFlashScale;
    public RemirisEnergy Energy;
    public ColorRect ScreenFlash;
    float _t, _flash;
    OverloadState _last = OverloadState.Safe;

    public override void _Ready() { CustomMinimumSize = new Vector2(64, 64); MouseFilter = MouseFilterEnum.Ignore; }

    public override void _Process(double delta)
    {
        _t += (float)delta;
        if (Energy != null && Energy.State != _last)
        {
            if (Energy.State == OverloadState.Exploding) _flash = 1f;
            _last = Energy.State;
        }
        _flash = Mathf.Max(0f, _flash - (float)delta * 2.5f);
        if (ScreenFlash != null) ScreenFlash.Color = new Color(PolarityVisuals.OverloadExploding, FlashAlpha(_flash));
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (Energy == null) return;
        var s = Energy.State;
        var c = Size / 2f;
        float r = 24f;
        var col = PolarityVisuals.Overload(s);
        float fill = Mathf.Clamp(Energy.Overload / Constants.OverloadExploding, 0f, 1f);
        switch (s)
        {
            case OverloadState.Safe:
                DrawArc(c, r, 0, Mathf.Tau, 48, new Color(col, 0.9f), 3f, true);
                DrawArc(c, r - 6f, -Mathf.Pi / 2f, -Mathf.Pi / 2f + Mathf.Tau * fill, 32, new Color(col, 0.6f), 3f, true);
                break;
            case OverloadState.Warning:
                {
                    float flick = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(_t * 14f));
                    DrawArc(c, r, 0, Mathf.Tau, 48, new Color(col, flick), 3f, true);
                    DrawLine(c + new Vector2(-8, -4), c + new Vector2(6, 2), col, 1.5f);   // hairline crack
                    break;
                }
            case OverloadState.Critical:
                {
                    float rot = _t * 4f, wob = Mathf.Sin(_t * 11f) * 3f;
                    var cc = c + new Vector2(wob, -wob * 0.5f);
                    DrawArc(cc, r + Mathf.Sin(_t * 9f) * 1.5f, rot, rot + Mathf.Tau, 48, col, 3f, true);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = rot + i * Mathf.Tau / 5f;
                        var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        DrawLine(cc + dir * 4f, cc + dir * (r + 6f), col, 1.5f);          // cracks spread
                    }
                    DrawCircle(cc, r * 0.6f, new Color(col, 0.25f));                         // colour bleeds out
                    break;
                }
            default:
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.Tau / 12f;
                    var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    DrawLine(c + dir * (r * 0.5f), c + dir * (r + 8f), col, 2f);       // shattered
                }
                DrawArc(c, r * 0.8f, 0, Mathf.Tau, 24, new Color(col, 0.7f), 2f, true);
                break;
        }
    }
}
