using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Debugging;

/// <summary>`--level=act2_spaces --level-nofoes --level-elements-demo` (OPTION, 12/04): a scripted run through the Act 2
/// rooms' element setups for a clip. Cuts between rooms with a fixed camera; dark stand-ins mark where foes would stand.
/// Shots: the trophy market's awnings burning down the lane, the crane line's winch cell blowing the last crane, the
/// Preview vent's lintel dropping on the Warden, a Pack Hunter pack locked in the frozen Reach stream, then the burning
/// gatehouse. Debug only; nothing in the game calls it.</summary>
public partial class RealLevelDemo : Node
{
    public Blockout Level;
    Camera3D _cam;
    Label _caption;
    float _t;
    int _shot = -1;
    readonly List<(float at, Action act)> _cues = new();
    readonly List<(float at, string room, Vector3 cam, Vector3 look, string caption, Action setup)> _shots = new();
    static readonly StandardMaterial3D FoeMat = new() { AlbedoColor = new Color("#2A2430"), Roughness = 0.6f };

    public static RealLevelDemo Attach(Blockout b)
    {
        var d = new RealLevelDemo { Name = "RealLevelDemo", Level = b };
        b.AddChild(d);
        return d;
    }

    Vector3 W(string room, float x, float y, float z) => Level.World(Level.Data.RoomById(room), new Vector3(x, y, z));
    Breakable B(string id) => Level.Chemistry.Blocks.TryGetValue(id, out var b) ? b : null;

    void Foe(string room, float x, float z, bool wet = false)
    {
        var body = new MeshInstance3D { Name = "StandIn", Mesh = new CapsuleMesh { Radius = 0.35f, Height = 1.8f }, MaterialOverride = FoeMat };
        Level.AddChild(body);
        body.GlobalPosition = W(room, x, 0.9f, z);
        body.AddChild(new Remiris.Characters.HealthComponent { Name = "HealthComponent", MaxHealth = 300f });
        var h = new StatusHost { Name = "StatusHost", Organic = true };
        body.AddChild(h);
        if (wet) h.SetTimed(StatusIds.Wet, 1, 30f);
    }

    public override void _Ready()
    {
        // the clip shows the level, not the player's HUD and help panels
        foreach (var cl in GetTree().Root.FindChildren("*", "CanvasLayer", true, false).OfType<CanvasLayer>()) cl.Visible = false;
        _cam = new Camera3D { Name = "DemoCam", Fov = 62f, Far = 400f, Current = true };
        Level.AddChild(_cam);
        var layer = new CanvasLayer { Layer = 20 };
        AddChild(layer);
        _caption = new Label { Position = new Vector2(40, 640), Size = new Vector2(1200, 60) };
        _caption.AddThemeFontSizeOverride("font_size", 26);
        _caption.AddThemeColorOverride("font_color", Colors.White);
        _caption.AddThemeColorOverride("font_outline_color", Colors.Black);
        _caption.AddThemeConstantOverride("outline_size", 8);
        layer.AddChild(_caption);

        Shot(0f, "a2_trophy_market", new Vector3(-7f, 4.5f, 1f), new Vector3(6f, 1.2f, 11f),
            "Trophy market (enc_2_06): fire one awning and it runs down the lane onto the boardwalk", () =>
            {
                Foe("a2_trophy_market", 5.2f, 6f); Foe("a2_trophy_market", 5.4f, 11f); Foe("a2_trophy_market", 5f, 15.5f);
                Cue(0.8f, () => ElementWorld.ApplyElementAt(B("a2_stall_awning_0").Center, Polarity.Thermal, 1.5f, 0.8f));
            });
        Shot(9f, "a2_crane_line", new Vector3(9f, 5f, 24f), new Vector3(-3f, 3.5f, 34f),
            "Crane line (enc_2_13): shock the winch cell, the mast goes and the Skirler nest comes down", () =>
            {
                Foe("a2_crane_line", 0f, 33.6f); Foe("a2_crane_line", 1.6f, 34.4f);
                for (int i = 0; i < 3; i++) Cue(0.8f + i * 0.35f, () => ElementWorld.ApplyElementAt(B("a2_crane_cell_c").Center, Polarity.Electrostatic, 1.5f, 0.6f));
            });
        Shot(16.5f, "a2_preview", new Vector3(6f, 3.2f, 11f), new Vector3(0f, 2.5f, 19.3f),
            "Preview Chamber (enc_2_12): break the cracked jambs and the lintel lands on the Warden", () =>
            {
                Foe("a2_preview", 0f, 19.3f);
                Cue(1.0f, () => ElementWorld.Ram(B("a2_vent_jamb_l").Center with { Y = W("a2_preview", 0, 0, 0).Y, Z = B("a2_vent_jamb_l").Center.Z - 1.2f }, Vector3.Back, 60f));
                Cue(1.6f, () => ElementWorld.Ram(B("a2_vent_jamb_r").Center with { Y = W("a2_preview", 0, 0, 0).Y, Z = B("a2_vent_jamb_r").Center.Z - 1.2f }, Vector3.Back, 60f));
                Cue(2.2f, () => { foreach (var j in new[] { "a2_vent_jamb_l", "a2_vent_jamb_r" }) if (B(j) is { Broken: false } b) b.Damage(1000f); });
            });
        Shot(22.5f, "a2_reach_camp", new Vector3(6f, 4f, 6f), new Vector3(-4f, 0.5f, 17f),
            "Reach camp (enc_2_07): freeze the stream round the wading pack, then shock it", () =>
            {
                Foe("a2_reach_camp", -4f, 14f, true); Foe("a2_reach_camp", -4.3f, 16.5f, true); Foe("a2_reach_camp", -3.8f, 19f, true);
                Cue(0.8f, () => ElementWorld.ApplyElementAt(W("a2_reach_camp", -4f, 0.05f, 16.5f), Polarity.Kinetic, 1.5f, 3f));
                Cue(3.5f, () => ElementWorld.ApplyElementAt(W("a2_reach_camp", -4f, 0.05f, 11f), Polarity.Electrostatic, 1.5f, 1f));
            });
        Shot(29f, "a2_household", new Vector3(-3f, 4.5f, 12f), new Vector3(7.75f, 2f, 22f),
            "Household (enc_2_11): the burning gatehouse, with Korrund's loft over the yard", () =>
            {
                Foe("a2_household", 7.75f, 22f);
                Cue(0.5f, () => ElementWorld.ApplyElementAt(B("a2_gatehouse_thatch").Center, Polarity.Thermal, 1.5f, 0.8f));
                Cue(0.9f, () => { ElementWorld.ApplyElementAt(B("a2_gatehouse_post_w").Center, Polarity.Thermal, 1.5f, 0.5f); ElementWorld.ApplyElementAt(B("a2_gatehouse_post_e").Center, Polarity.Thermal, 1.5f, 0.5f); });
            });
    }

    float _shotStart;
    void Shot(float at, string room, Vector3 cam, Vector3 look, string caption, Action setup) => _shots.Add((at, room, cam, look, caption, setup));
    void Cue(float after, Action a) => _cues.Add((_shotStart + after, a));

    public override void _Process(double delta)
    {
        _t += (float)delta;
        if (_shot + 1 < _shots.Count && _t >= _shots[_shot + 1].at)
        {
            _shot++;
            var s = _shots[_shot];
            _shotStart = _t;
            var r = Level.Data.RoomById(s.room);
            _cam.GlobalPosition = Level.World(r, s.cam);
            _cam.LookAt(Level.World(r, s.look), Vector3.Up);
            _caption.Text = s.caption;
            s.setup();
        }
        for (int i = _cues.Count - 1; i >= 0; i--)
            if (_t >= _cues[i].at) { var a = _cues[i].act; _cues.RemoveAt(i); a(); }
    }
}
