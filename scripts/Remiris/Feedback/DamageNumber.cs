using System.Linq;
using Godot;

namespace Remiris.Feedback;

/// <summary>Floating damage number (billboard Label3D) that rises and fades. PROTOTYPE look.</summary>
public partial class DamageNumber : Label3D
{
    public static int Spawned { get; private set; }
    public static string LastText { get; private set; } = "";
    public static bool LastHeavy { get; private set; }
    float _age;
    Vector3 _start;
    static readonly System.Collections.Generic.List<DamageNumber> _texts = new();
    const float TextMerge = 1.5f, TextStack = 0.32f;   // PROTOTYPE: m apart that counts as the same body; m between stacked words
    /// <summary>Tests: a repeated word restarted the live one instead of spawning a second.</summary>
    public static int Merged { get; private set; }

    public static DamageNumber Spawn(Node world, Vector3 pos, float amount, bool heavy)
    {
        if (!FeedbackSettings.DamageNumbers || world == null) return null;
        var n = new DamageNumber
        {
            Text = Mathf.RoundToInt(amount).ToString(),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = heavy ? 64 : 46,
            OutlineSize = 10,
            Modulate = heavy ? FeedbackCatalog.DamageHeavy : FeedbackCatalog.DamageNormal,
            OutlineModulate = new Color(Remiris.Shared.PolarityVisuals.Basalt, 0.9f),
            NoDepthTest = true,
            TopLevel = true,
            PixelSize = 0.006f,
        };
        world.AddChild(n);
        n.GlobalPosition = pos + new Vector3((float)GD.RandRange(-0.25, 0.25), 0, 0);
        n._start = n.GlobalPosition;
        Spawned++; LastText = n.Text; LastHeavy = heavy;
        return n;
    }

    /// <summary>Free text number (heals "+20", status words). Same rise / fade as a damage number.</summary>
    public static DamageNumber SpawnText(Node world, Vector3 pos, string text, Color color)
    {
        if (!FeedbackSettings.DamageNumbers || world == null) return null;
        // v9 playtest 12/03: the same word on the same body again restarts the live one (no faded double);
        // a different word already floating there stacks above it (no pile-up)
        _texts.RemoveAll(t => !IsInstanceValid(t) || t.IsQueuedForDeletion());
        var same = _texts.FirstOrDefault(t => t.Text == text && (t._start with { Y = 0f }).DistanceTo(pos with { Y = 0f }) < TextMerge);
        if (same != null) { same._age = 0f; same._start = pos; same.GlobalPosition = pos; Merged++; return same; }
        int over = _texts.Count(t => (t._start with { Y = 0f }).DistanceTo(pos with { Y = 0f }) < TextMerge && t._age < FeedbackCatalog.DamageNumberLife * 0.7f);
        pos += Vector3.Up * TextStack * over;
        if (world.IsInsideTree()) Remiris.AI.EnemyWard.DuckNear(world, pos);   // playtest r4: the ward label dims while a word floats over it
        var n = new DamageNumber
        {
            Text = text,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 46,
            OutlineSize = 10,
            Modulate = color,
            OutlineModulate = new Color(Remiris.Shared.PolarityVisuals.Basalt, 0.9f),
            NoDepthTest = true,
            TopLevel = true,
            PixelSize = 0.006f,
        };
        world.AddChild(n);
        n.GlobalPosition = pos;
        n._start = pos;
        _texts.Add(n);
        return n;
    }

    public override void _Process(double delta)
    {
        _age += (float)delta;
        float k = _age / FeedbackCatalog.DamageNumberLife;
        GlobalPosition = _start + Vector3.Up * FeedbackCatalog.DamageNumberRise * Mathf.Sqrt(Mathf.Min(k, 1f));
        var m = Modulate; m.A = Mathf.Clamp(1.4f - k * 1.4f, 0f, 1f); Modulate = m;
        if (k >= 1f) QueueFree();
    }
}
