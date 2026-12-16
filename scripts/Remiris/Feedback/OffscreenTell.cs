using System.Collections.Generic;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Feedback;

/// <summary>Combat feel (12/16, tag fightfeel) [DRAFT - Claude]: Settings > Off-screen tells had a switch and nothing behind
/// it. A foe winding up at this player from outside the view now puts a small wedge on the screen edge toward it: amber
/// for an ordinary strike, crimson and larger for a perilous one (the player's tell colours), filling as the strike nears.
/// 0 Off, 1 Perilous only, 2 All. At most three marks; none past OffscreenTellRange. A foe in view shows its own ring only.</summary>
public partial class OffscreenTell : Control
{
    public static int Shown { get; private set; }
    public static float LastBearingDeg { get; private set; }
    public int MarksNow => _marks.Count;

    static readonly bool Demo = System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--offscreen-tell-demo") >= 0;
    PlayerController _p;
    readonly List<(float bearing, float k, bool peril)> _marks = new();
    readonly HashSet<ulong> _seen = new();
    readonly HashSet<ulong> _now = new();

    public static OffscreenTell AttachTo(PlayerController p)
    {
        if (p == null || p.GetNodeOrNull("OffscreenTellLayer") != null) return null;
        var layer = new CanvasLayer { Name = "OffscreenTellLayer", Layer = 4 };
        var t = new OffscreenTell { Name = "OffscreenTell", _p = p, MouseFilter = MouseFilterEnum.Ignore };
        t.SetAnchorsPreset(LayoutPreset.FullRect);
        layer.AddChild(t);
        p.AddChild(layer);
        return t;
    }

    public override void _Process(double delta)
    {
        if (_p == null || !IsInstanceValid(_p)) return;
        bool had = _marks.Count > 0;
        _marks.Clear(); _now.Clear();
        int mode = CombatAssists.OffscreenTells;
        if (mode > 0 && _p.IsInsideTree() && !_p.CutsceneLock)
        {
            var fwd = -_p.GlobalBasis.Z; fwd.Y = 0f;   // the body's -Z is the view heading
            var right = _p.GlobalBasis.X; right.Y = 0f;
            float range2 = Constants.OffscreenTellRange * Constants.OffscreenTellRange;
            foreach (var n in _p.GetTree().GetNodesInGroup("enemy"))
            {
                if (n is not EnemyAI e || !IsInstanceValid(e) || !e.TellOn || e.Health == null || e.Health.IsDead) continue;
                if (mode == 1 && !e.TellPeril) continue;
                if (e.Target != null && e.Target.Body != _p) continue;
                var to = e.GlobalPosition - _p.GlobalPosition; to.Y = 0f;
                if (to.LengthSquared() > range2 || to.LengthSquared() < 0.01f) continue;
                float bearing = Mathf.RadToDeg(Mathf.Atan2(to.Dot(right), to.Dot(fwd)));   // 0 ahead, + to the right, 180 behind
                if (Mathf.Abs(bearing) < Constants.OffscreenTellAngle) continue;
                ulong id = e.GetInstanceId();
                _now.Add(id);
                if (_seen.Add(id)) { Shown++; LastBearingDeg = bearing; }
                if (_marks.Count < 3) _marks.Add((bearing, e.TellK, e.TellPeril));
            }
        }
        if (Demo && _marks.Count == 0)
        {   // dev look: -- --offscreen-tell-demo draws one of each without a fight
            _marks.Add((95f, 0.3f, false)); _marks.Add((180f, 0.9f, true)); _marks.Add((-130f, 0.6f, false));
        }
        _seen.IntersectWith(_now);
        if (had || _marks.Count > 0) QueueRedraw();
    }

    public override void _Draw()
    {
        if (_marks.Count == 0) return;
        var size = Size; var mid = size * 0.5f;
        float scale = CombatAssists.TellScale * Mathf.Max(0.75f, size.Y / 720f);
        foreach (var (bearing, k, peril) in _marks)
        {
            float a = Mathf.DegToRad(bearing);
            var dir = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));   // up = ahead, down = behind
            // on an ellipse just inside the frame
            var at = mid + new Vector2(dir.X * (mid.X - 54f * scale), dir.Y * (mid.Y - 54f * scale));
            var col = peril ? CombatAssists.Perilous : CombatAssists.Ordinary;
            float len = (peril ? 30f : 25f) * scale, half = (peril ? 20f : 16f) * scale;
            var tip = at + dir * len; var side = new Vector2(-dir.Y, dir.X) * half;
            var baseMid = at - dir * (len * 0.2f);
            var dark = new Color(0f, 0f, 0f, 0.55f);
            DrawColoredPolygon(new[] { tip + dir * 4f * scale, baseMid + side * 1.25f, baseMid - side * 1.25f }, dark);
            DrawColoredPolygon(new[] { tip, baseMid + side, baseMid - side }, new Color(col.R, col.G, col.B, 0.6f + 0.4f * k));
            if (peril) DrawPolyline(new[] { tip, baseMid + side, baseMid - side, tip }, Colors.White, 2f * scale, true);
        }
    }
}
