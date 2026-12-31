using System;
using Godot;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>12/31 [DRAFT - Claude]: the three things a hard-hearted player can set into Cassius's iron ring (data/endings/ending_places.json,
/// iron_ring groups) lie where their owners left them, and nobody asks the player to take them:
///   the Council's seal      on the plinth of the vault stair, where the key was          (Levels/VaultStair.cs)
///   the Flame's signet      at the empty place on the Old Castle's table, at the oath    (Levels/OathHall.cs)
///   the officers' badges    on the post inside the district gate they fell for           (Levels/DistrictGate.cs)
/// They can be left lying. Taking one costs nothing on the day; what it is for is learned on the moon.
/// The piece draws itself, offers its prompt when the player is close, and gives the item once.</summary>
public partial class TokenPiece : Node3D
{
    public const string Seal = "council_seal", Signet = "flame_signet", Badges = "officer_badges";
    public string Item { get; private set; } = "";
    public bool Taken { get; private set; }
    public Action<string> Tell, Prompt;
    /// <summary>Not on offer while this says no (the oath is still being sworn).</summary>
    public Func<bool> Ready = () => true;
    public bool DebugUse;
    PlayerController _p; bool _useWas = true, _shown;

    /// <summary>Lay the thing down, unless the player has it already.</summary>
    public static TokenPiece Lay(Node3D parent, string item, Vector3 at, PlayerController p)
    {
        if (Remiris.Systems.Items.Has(item)) return null;
        var t = new TokenPiece { Name = "Token_" + item, Item = item, _p = p, Position = at };
        parent.AddChild(t);
        t.Draw();
        return t;
    }

    void Draw()
    {
        void Put(Mesh mesh, Vector3 at, string hex, float metal = 0f, float glow = 0f, Vector3 turn = default)
        {
            var c = new Color(hex);
            AddChild(new MeshInstance3D { Mesh = mesh, Position = at, RotationDegrees = turn, MaterialOverride = new StandardMaterial3D { AlbedoColor = c, Metallic = metal, Roughness = 0.5f, EmissionEnabled = glow > 0f, Emission = c, EmissionEnergyMultiplier = glow } });
        }
        switch (Item)
        {
            case Seal:   // a disc of red wax under an iron handle
                Put(new CylinderMesh { TopRadius = 0.13f, BottomRadius = 0.15f, Height = 0.05f, RadialSegments = 14 }, new(0f, 0.025f, 0f), "#A8322A", 0f, 0.25f);
                Put(new CylinderMesh { TopRadius = 0.035f, BottomRadius = 0.06f, Height = 0.2f, RadialSegments = 8 }, new(0f, 0.15f, 0f), "#4A4A50", 0.7f);
                Put(new SphereMesh { Radius = 0.055f, Height = 0.11f, RadialSegments = 10, Rings = 5 }, new(0f, 0.27f, 0f), "#4A4A50", 0.7f);
                break;
            case Signet:   // a heavy ring with a flame cut in its face, standing on its edge
                Put(new TorusMesh { InnerRadius = 0.045f, OuterRadius = 0.075f, Rings = 18, RingSegments = 8 }, new(0f, 0.075f, 0f), "#C9A24A", 0.8f, 0.15f, new(90f, 25f, 0f));
                Put(new CylinderMesh { TopRadius = 0.04f, BottomRadius = 0.05f, Height = 0.03f, RadialSegments = 8 }, new(0f, 0.16f, 0f), "#9CD8CF", 0.2f, 0.9f);
                break;
            default:   // six small shields pinned to a board by the gate
                Put(new BoxMesh { Size = new(0.62f, 0.44f, 0.05f) }, new(0f, 0f, 0.03f), "#4A3728");
                for (int i = 0; i < 6; i++)
                    Put(new PrismMesh { Size = new(0.13f, 0.15f, 0.03f) }, new(-0.19f + i % 3 * 0.19f, i < 3 ? 0.1f : -0.1f, -0.01f), i % 2 == 0 ? "#C8CCD2" : "#B49A5A", 0.8f, 0.15f, new(0f, 0f, 180f));
                break;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Taken || _p == null || !IsInstanceValid(_p)) return;
        bool use = DebugUse || Input.IsActionPressed(InputActions.Use), pressed = use && !_useWas; _useWas = use; DebugUse = false;
        bool near = Ready() && !_p.CutsceneLock && (_p.GlobalPosition - GlobalPosition) is var to && new Vector2(to.X, to.Z).Length() < Constants.TokenReach && Mathf.Abs(to.Y) < 2.2f;
        if (near) { _shown = true; Prompt?.Invoke($"{Remiris.UI.Keys.Bracket(InputActions.Use)} {StoryDraft.TokenTake(Item)}"); }
        else if (_shown) { _shown = false; Prompt?.Invoke(""); }
        if (near && pressed) Take();
    }

    public void Take()
    {
        if (Taken) return;
        Taken = true; Visible = false; Prompt?.Invoke("");
        Remiris.Systems.Items.Give(Item);
        _p?.Post(Remiris.Systems.Items.Get(Item)?.Name ?? Item);
        Tell?.Invoke(StoryDraft.TokenTaken(Item));
    }
}
