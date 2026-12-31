using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>12/30: Stormheart's sites matter. A live fence stands round the Linesman's ring. Each finished site sends a line of
/// light to it, and three lines, from any three sites, drop the fence. Every site finished past the third takes one of his six
/// posts for the player: it is dark when the fight starts and he can't mend it. A finished site stays finished after a death or a
/// load (labyrinth.volt.line.SITE). The fence is a wall with an open top, so a player who finds a way over it has earned it.
/// On the storm ridge the lightning goes for bare steel: swing, and the next bolt falls where you stood when the ground lit. Stand
/// by a switch, or by a foe, and step off. A charge from the hand holds a switch only for a few seconds, so three quick ones
/// do it too. [DRAFT - Claude]</summary>
public partial class VoltKit
{
    public static readonly (string Room, string State)[] Sites =
    {
        ("volt_r2", "v2_switch.closed"), ("volt_r3", "v3_board.done"), ("volt_r4", "v4_adept.down"), ("volt_r5", "v5_switches.done"), ("volt_r6", "v6_circuit.done"),
    };
    public static string LineFlag(string room) => "labyrinth.volt.line." + room;
    public readonly HashSet<string> Lines = new();
    public bool FenceUp { get; private set; }
    public int PostsTaken { get; private set; }
    Node3D _fence;
    StandardMaterial3D _fenceMat;
    float _fenceSay, _flick;
    const int FenceParts = 24;
    const float FenceTall = 6f;

    public override string Goal => !FenceUp && Lines.Count == 0 ? ""
        : FenceUp ? $"finish three jobs to open the Linesman's ring ({Lines.Count} of {Constants.VoltLinesNeeded})"
        : Lines.Count < Sites.Length ? "the ring is open. Each job you finish now takes one of his posts" : "every line is yours. Go and meet the Linesman";

    void BuildLines()
    {
        BurntSwords();
        if (Level.Data.Keeper == null) return;
        _fence = new Node3D { Name = "LineFence" };
        AddChild(_fence);
        _fence.GlobalPosition = Level.World(Level.Data.Keeper, Vector3.Zero);
        _fenceMat = Mat("#BFE8FF", 1.6f, 0.28f);
        _fenceMat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        float r = Constants.VoltFenceRadius, w = Mathf.Tau * r / FenceParts + 0.2f;
        for (int i = 0; i < FenceParts; i++)
        {
            float a = Mathf.Tau * i / FenceParts;
            var body = new StaticBody3D { Name = $"Fence{i}", Position = new Vector3(Mathf.Sin(a) * r, FenceTall * 0.5f, Mathf.Cos(a) * r), Rotation = new Vector3(0f, a, 0f) };
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(w, FenceTall, 0.4f) } });
            for (int k = 0; k < 4; k++)   // four live wires, not a wall of light
            {
                var wire = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(w, 0.07f, 0.07f) }, MaterialOverride = _fenceMat, Position = Vector3.Up * (-FenceTall * 0.5f + 0.7f + k * 1.6f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                wire.AddToGroup("no_batch");
                body.AddChild(wire);
            }
            _fence.AddChild(body);
        }
        var sign = new Label3D { Text = "THREE FINISHED JOBS OPEN THIS RING.\nFINISH MORE AND HE HAS LESS TO MEND.", FontSize = 32, PixelSize = 0.006f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled };
        _fence.AddChild(sign); sign.Position = new Vector3(0f, 2.6f, -r - 0.8f);
        FenceUp = true;
        foreach (var (room, state) in Sites)
            if (StoryFlags.Has(LineFlag(room))) { Restore(room); Level.SetState(state); Light(room, false); }
    }

    /// <summary>A site finished before the load stands finished, down to its switches.</summary>
    void Restore(string room)
    {
        switch (room)
        {
            case "volt_r2": WireLive = true; _bridge.Visible = true; _bridge.UseCollision = true; break;
            case "volt_r3": for (int i = 0; i < Board.Count; i++) Board[i] = true; break;
            case "volt_r5": for (int i = 0; i < 3; i++) { RidgeSwitches[i] = true; _ridgeLeft[i] = float.MaxValue; } break;
            case "volt_r6": CircuitAt = _breaks.Count; break;
        }
    }

    void Light(string room, bool say = true)
    {
        if (!Lines.Add(room)) return;
        StoryFlags.Set(LineFlag(room));
        var from = Level.World(Room(room), Vector3.Up * 5f); var to = _fence.GlobalPosition + Vector3.Up * 16f;
        var beam = new MeshInstance3D { Name = "Line_" + room, Mesh = new CylinderMesh { TopRadius = 0.16f, BottomRadius = 0.16f, Height = from.DistanceTo(to), RadialSegments = 6, Rings = 0 }, MaterialOverride = Mat("#BFE8FF", 3f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        beam.AddToGroup("no_batch");
        AddChild(beam);
        beam.LookAtFromPosition((from + to) * 0.5f, to, Vector3.Up);
        beam.RotateObjectLocal(Vector3.Right, Mathf.Pi / 2f);
        if (Lines.Count > Constants.VoltLinesNeeded && Level.Arena is { } arena && IsInstanceValid(arena)) Take(arena);
        if (FenceUp && Lines.Count >= Constants.VoltLinesNeeded) { DropFence(); if (say) Say("The third line reaches the ring, and the fence round it goes dark."); }
        else if (say) Say(FenceUp ? $"A line of light runs to the Linesman's ring. {Lines.Count} of {Constants.VoltLinesNeeded}." : "Another line reaches the ring. One of his posts is yours for good, and he hits softer without it.");
    }
    void Take(KeeperArena arena)
    {
        while (PostsTaken < Mathf.Max(0, Lines.Count - Constants.VoltLinesNeeded) && PostsTaken < arena.Switches.Count) arena.TakePost(PostsTaken++ * 3);   // 0, then the one across from it
    }

    public void DropFence()
    {
        if (!FenceUp) return;
        FenceUp = false;
        if (IsInstanceValid(_fence)) { foreach (var c in _fence.GetChildren()) c.QueueFree(); }
        Level.SetState("volt_fence.down");
    }

    void LinesTick(float d)
    {
        if (_fence == null) return;
        if (Level.Arena is { } late && IsInstanceValid(late) && late.Switches.Count > 0) Take(late);   // the arena is built after the kit
        if (!Lines.Contains("volt_r4") && Level.FoesByRoom.TryGetValue("volt_r4", out var foes) && foes.Count > 0
            && foes.All(e => !IsInstanceValid(e) || !(e.Tag ?? "").EndsWith("v4_adept") || e.Health is { IsDead: true })) Level.SetState("v4_adept.down");
        foreach (var (room, state) in Sites) if (!Lines.Contains(room) && Level.States.Contains(state)) Light(room);
        if (!FenceUp) return;
        _flick += d;
        _fenceMat.EmissionEnergyMultiplier = 1.4f + 0.5f * Mathf.Sin(_flick * 23f) * Mathf.Sin(_flick * 7f);
        _fenceSay -= d;
        var flat = (PlayerAt - _fence.GlobalPosition) with { Y = 0f };
        if (flat.Length() < Constants.VoltFenceRadius - 1f && Mathf.Abs(PlayerAt.Y - _fence.GlobalPosition.Y) < 5f) { DropFence(); Say("You are inside the Linesman's fence, and it was never built to keep anyone in."); }
        else if (_fenceSay <= 0f && Mathf.Abs(flat.Length() - Constants.VoltFenceRadius) < 2f && Mathf.Abs(PlayerAt.Y - _fence.GlobalPosition.Y) < 3f)
        { _fenceSay = 12f; Say($"The fence is live. {Lines.Count} of {Constants.VoltLinesNeeded} lines reach it."); }
    }

    // ------------------------------------------------------------------ r5: the sky goes for bare steel
    readonly float[] _ridgeLeft = new float[3];
    float _bare;
    /// <summary>Tests: steel drawn without a player's swing.</summary>
    public bool DebugBare;
    public bool Bare => DebugBare || _bare > 0f;
    /// <summary>Where the next bolt falls, chosen when the ground lights (Warned), and where the last one fell.</summary>
    public Vector3 NextAt { get; private set; }
    public Vector3 StrikeAt { get; private set; }
    public bool Warned { get; private set; }
    public int Lured { get; private set; }
    public int FoesStruck { get; private set; }
    public Vector3 RidgeAt(int k) => _ridge[k];
    public float RidgeLeft(int k) => _ridgeLeft[k];

    void StormTick(float d)
    {
        for (int k = 0; k < _ridge.Count; k++)
            if (RidgeSwitches[k] && _ridgeLeft[k] < 1e6f && !Level.States.Contains("v5_switches.done") && (_ridgeLeft[k] -= d) <= 0f) RidgeSwitches[k] = false;
        _bare -= d;
        if (P != null && IsInstanceValid(P) && P.BladeInMotion) _bare = Constants.VoltBareSeconds;
        if (_strikeSpots.Count == 0 || !Level.Entered.Contains("volt_r5")) return;
        BeatT += d;
        float beat = Obj("v5_strikes")?.Num("beatSeconds", 2f) ?? 2f;
        if (!Warned && BeatT >= beat * 0.6f)
        {
            Warned = true;
            var r5 = Room("volt_r5");
            bool onRidge = ((PlayerAt - Level.World(r5, Vector3.Zero)) with { Y = 0f }).Length() < r5.Radius && Mathf.Abs(PlayerAt.Y - Level.World(r5, Vector3.Zero).Y) < 4f;
            _lured = Bare && onRidge;
            NextAt = _lured ? PlayerAt : _strikeSpots[(Strike + 1) % _strikeSpots.Count];
            Mark(true);
        }
        if (BeatT < beat) return;
        BeatT -= beat; Warned = false; Mark(false);
        Strike = (Strike + 1) % _strikeSpots.Count;
        StrikeAt = NextAt;
        if (_lured) Lured++;
        for (int k = 0; k < _ridge.Count; k++) if ((_ridge[k] - StrikeAt with { Y = _ridge[k].Y }).Length() <= Constants.VoltStrikeReach) ChargeRidge(k, true);
        foreach (var e in GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>())
            if (IsInstanceValid(e) && e.Health is { IsDead: false } hp && ((e.GlobalPosition - StrikeAt) with { Y = 0f }).Length() <= Constants.VoltStrikeReach && Mathf.Abs(e.GlobalPosition.Y - StrikeAt.Y) < 8f)
            { FoesStruck++; hp.Damage(Constants.VoltStrikeFoe); StatusHost.FindOn(e)?.Apply(StatusIds.Stunned); }
        if (Near(StrikeAt, 1.5f))
        {
            StrikesTaken++;
            Say(_lured ? "The sky found your blade. Step off when the ground lights." : "Lightning! Step off when the ground lights.");
            if (P != null && IsInstanceValid(P) && Feet == null) P.TakeHit(Constants.VoltStrikeHurt, ((P.GlobalPosition - StrikeAt) with { Y = 0f }).Normalized() * 5f, this);
        }
    }
    bool _lured;

    Node3D _mark;
    /// <summary>The ground lights where the bolt is about to fall: gold for the beat's own spots, white-blue when it is after a blade.</summary>
    void Mark(bool on)
    {
        if (_mark != null && IsInstanceValid(_mark)) _mark.QueueFree();
        _mark = null;
        if (!on) return;
        var mat = Mat(_lured ? "#BFE8FF" : "#FFD36A", 3f, 0.85f);
        AddChild(_mark = new Node3D { Name = "StrikeMark" }); _mark.GlobalPosition = new Vector3(NextAt.X, Level.World(Room("volt_r5"), Vector3.Zero).Y + 0.06f, NextAt.Z);
        void Part(Mesh m, Vector3 at) { var n = new MeshInstance3D { Mesh = m, MaterialOverride = mat, Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; n.AddToGroup("no_batch"); _mark.AddChild(n); }
        Part(new TorusMesh { InnerRadius = Constants.VoltStrikeReach - 0.14f, OuterRadius = Constants.VoltStrikeReach, Rings = 32, RingSegments = 4 }, Vector3.Zero);
        Part(new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.05f, Height = 14f, RadialSegments = 5, Rings = 0 }, Vector3.Up * 7f);
        _mark.AddChild(new OmniLight3D { LightColor = mat.Emission, LightEnergy = 3f, OmniRange = 7f, Position = Vector3.Up * 0.8f });
    }

    /// <summary>What the last people to draw here left behind, at the head of the ridge.</summary>
    void BurntSwords()
    {
        if (Room("volt_r5") is not { } r5) return;
        var black = new StandardMaterial3D { AlbedoColor = new Color("#17161A"), Roughness = 0.9f };
        foreach (var (x, z, lean) in new[] { (-4.5f, -24f, 0.2f), (4.8f, -22.5f, -0.28f), (-1.8f, -20f, 0.12f) })
        {
            var s = new Node3D { Name = "BurntSword", Rotation = new Vector3(lean, x, lean * 0.6f) }; AddChild(s); s.GlobalPosition = Level.World(r5, new Vector3(x, 0f, z));
            void Bit(Vector3 size, float y) => s.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = black, Position = Vector3.Up * y });
            Bit(new Vector3(0.09f, 0.95f, 0.025f), 0.42f); Bit(new Vector3(0.36f, 0.05f, 0.06f), 0.9f); Bit(new Vector3(0.05f, 0.26f, 0.05f), 1.05f);
            s.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.9f, BottomRadius = 0.9f, Height = 0.012f, RadialSegments = 14 }, MaterialOverride = black, Position = Vector3.Up * 0.012f, Rotation = new Vector3(-lean, 0f, 0f) });
        }
    }
}
