using System.Collections.Generic;
using Godot;

namespace Remiris.UI;

/// <summary>Camera and HUD lane (12/16): a survey of what the play HUD is drawing right now, for the camhud probe.
/// Every visible leaf of the HUD (a word, a picture, a bar) with its screen rect, how solid it is, and its text size.</summary>
public partial class RemirisHud
{
    public readonly record struct HudPiece(string Path, string Group, Rect2 Rect, float Alpha, int FontPx, string Text);

    /// <summary>Visible leaves under the HUD root. Alpha is the product up the tree; a piece under 0.05 is left out.</summary>
    public List<HudPiece> Survey()
    {
        var list = new List<HudPiece>();
        if (_root == null) return list;
        foreach (var c in _root.GetChildren()) if (c is Control top) Walk(top, top.Name, 1f, list);
        return list;
    }

    void Walk(Control c, string group, float alpha, List<HudPiece> list)
    {
        if (!c.Visible) return;
        alpha *= c.Modulate.A * c.SelfModulate.A;
        if (alpha < 0.05f) return;
        bool leaf = c is Label or RichTextLabel or TextureRect or ProgressBar or TextureProgressBar or Button;
        if (leaf)
        {
            var r = c.GetGlobalRect();
            // GetGlobalRect ignores scale: use the real transform
            var xf = c.GetGlobalTransform();
            r = new Rect2(xf.Origin, c.Size * xf.Scale);
            string text = c is Label l ? l.Text : c is RichTextLabel rt ? rt.Text : c is Button b ? b.Text : "";
            if (c is TextureRect { Texture: null }) return;
            if ((c is Label or RichTextLabel) && string.IsNullOrWhiteSpace(text)) return;
            if (c is ColorRect) return;
            int font = text.Length > 0 ? Mathf.RoundToInt(c.GetThemeFontSize(c is RichTextLabel ? "normal_font_size" : "font_size") * xf.Scale.Y) : 0;
            if (r.Size.X > 1f && r.Size.Y > 1f) list.Add(new HudPiece(_root.GetPathTo(c), group, r, alpha, font, text));
            if (c is not Button) return;
        }
        foreach (var k in c.GetChildren()) if (k is Control kc) Walk(kc, group, alpha, list);
    }
}
