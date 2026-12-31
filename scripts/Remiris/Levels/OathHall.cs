using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Levels;

/// <summary>12/30 [DRAFT - Claude]: the great hall of the Old Castle, where the Flame's oath is sworn (data/dialogue/vf_oath.json).
/// It is what the talk's own words say: midnight, every shutter closed, nobody has lit the fire, a dozen knights round the
/// walls whose armor is the only light, a table with one empty place. The player walks up between them. If they kneel, each
/// knight comes past and lays a hand on their back, Orren Mask last; if they walk out, nobody moves.
/// A pocket place like the labyrinths (Story/CampaignOath.cs raises it for the talk and takes it down after).
/// Local axes: the side door is at +z, the cold hearth at -z, the back door on the +x wall beside the hearth.</summary>
public partial class OathHall : Node3D
{
    public const float HalfX = 7f, HalfZ = 12f, Height = 7.5f;
    public static readonly Vector3 DoorIn = new(0f, 0f, HalfZ - 2f), Before = new(0f, 0f, -5.2f), ValeAt = new(0.9f, 0f, -7.2f), BackDoor = new(HalfX - 1f, 0f, -8.6f);
    public const string Vale = "Dame Ysra Vale", Orren = "Orren Mask", Ida = "Ida Ambry";

    public sealed class Body { public string Who = ""; public Node3D Node; public HumanRig Rig; public Vector3 Home; public readonly List<Vector3> Path = new(); public float Wait, Hand; public bool Touched; }
    public readonly List<Body> Knights = new();
    public Body ValeBody, IdaBody;
    /// <summary>Hands laid on the player's back so far.</summary>
    public int Hands { get; private set; }
    public bool Kneeling { get; private set; }
    PlayerController _p; System.Func<HumanRig, float, bool> _kneel;
    Node3D _bundle;
    /// <summary>12/31: the ring at the empty place. Once the answer is given it can be taken, and nobody says a word.</summary>
    public TokenPiece SignetPiece { get; private set; }
    public bool Answered { get; private set; }

    static StandardMaterial3D Mat(string hex, float rough = 0.95f) => new() { AlbedoColor = new Color(hex), Roughness = rough };

    public static OathHall Raise(Node parent, Vector3 at, PlayerController p)
    {
        var h = new OathHall { Name = "OathHall", _p = p };
        parent.AddChild(h);
        h.GlobalPosition = at;
        h.Build();
        h.Stow(true);   // nobody comes armed to this
        return h;
    }

    void Build()
    {
        var stone = Mat("#5C5A58"); var dark = Mat("#3E3C3C"); var timber = Mat("#4A3728"); var iron = Mat("#2C2E32", 0.6f);
        var shell = new CsgCombiner3D { Name = "Shell", UseCollision = true };
        AddChild(shell);
        void Box(Vector3 size, Vector3 at, Material m, bool cut = false)
            => shell.AddChild(new CsgBox3D { Size = size, Position = at, Material = m, Operation = cut ? CsgShape3D.OperationEnum.Subtraction : CsgShape3D.OperationEnum.Union });
        Box(new(HalfX * 2f + 1f, 0.5f, HalfZ * 2f + 1f), new(0f, -0.25f, 0f), dark);
        Box(new(HalfX * 2f + 1f, 0.4f, HalfZ * 2f + 1f), new(0f, Height + 0.2f, 0f), dark);
        foreach (float s in new[] { -1f, 1f })
        {
            Box(new(0.5f, Height, HalfZ * 2f + 1f), new(s * (HalfX + 0.25f), Height * 0.5f, 0f), stone);
            Box(new(HalfX * 2f + 1f, Height, 0.5f), new(0f, Height * 0.5f, s * (HalfZ + 0.25f)), stone);
            for (int i = 0; i < 4; i++) Box(new(0.7f, Height, 0.7f), new(s * (HalfX - 0.35f), Height * 0.5f, -9f + i * 6f), dark);   // half pillars; the knights stand between
        }
        // the hearth: a wide cold mouth in the end wall, with a hood over it
        Box(new(4.4f, 3.2f, 0.9f), new(0f, 1.6f, -HalfZ + 0.45f), dark);
        Box(new(3f, 2f, 0.8f), new(0f, 1f, -HalfZ + 0.5f), stone, true);
        Box(new(3.4f, Height - 3.2f, 0.6f), new(0f, 3.2f + (Height - 3.2f) * 0.5f, -HalfZ + 0.3f), dark);
        // the table, crosswise before the hearth
        Box(new(6.4f, 0.12f, 1.1f), new(0f, 0.84f, -9.6f), timber);
        foreach (float s in new[] { -1f, 1f }) Box(new(0.2f, 0.8f, 0.9f), new(s * 2.8f, 0.4f, -9.6f), timber);

        void Dress(string name, Vector3 size, Vector3 at, Material m)
            => AddChild(new MeshInstance3D { Name = name, Mesh = new BoxMesh { Size = size, Material = m }, Position = at });
        for (int i = 0; i < 5; i++)
        {   // five places; the fourth has been empty since the autumn, its chair turned out
            bool empty = i == 3; float x = -2.4f + i * 1.2f, z = empty ? -8.75f : -10.45f, back = empty ? -8.52f : -10.68f;
            if (empty) x += 0.9f;
            Dress("Chair", new(0.5f, 0.08f, 0.5f), new(x, 0.46f, z), timber);
            Dress("ChairBack", new(0.5f, 0.75f, 0.07f), new(x, 0.86f, back), timber);
            Dress("ChairFoot", new(0.4f, 0.42f, 0.4f), new(x, 0.21f, z), dark);
        }
        var logs = Mat("#2A2420");
        for (int i = 0; i < 3; i++)
            AddChild(new MeshInstance3D { Name = "Log", Mesh = new CylinderMesh { TopRadius = 0.12f, BottomRadius = 0.12f, Height = 1.3f, Material = logs }, Position = new(0f, i == 2 ? 0.34f : 0.13f, -HalfZ + 0.4f + (i == 2 ? 0.13f : i * 0.27f)), Rotation = new(0f, 0f, Mathf.Pi * 0.5f) });
        SignetPiece = TokenPiece.Lay(this, TokenPiece.Signet, new(1.75f, 0.9f, -9.25f), _p);
        if (SignetPiece != null) SignetPiece.Ready = () => Answered;
        // shutters: closed leaves with a hair of moonlight between them
        var moon = new StandardMaterial3D { AlbedoColor = new Color("#8FA6D8"), EmissionEnabled = true, Emission = new Color("#8FA6D8"), EmissionEnergyMultiplier = 0.9f };
        foreach (float s in new[] { -1f, 1f })
            for (int i = 0; i < 3; i++)
            {
                float z = -6f + i * 6f, x = s * (HalfX - 0.05f);
                foreach (float half in new[] { -1f, 1f }) Dress("Shutter", new(0.1f, 2.8f, 0.72f), new(x, 4.6f, z + half * 0.385f), timber);
                Dress("ShutterLight", new(0.04f, 2.7f, 0.05f), new(x, 4.6f, z), moon);
            }
        Dress("SideDoor", new(1.8f, 2.7f, 0.12f), new(0f, 1.35f, HalfZ - 0.06f), timber);
        Dress("BackDoor", new(0.12f, 2.5f, 1.5f), new(HalfX - 0.06f, 1.25f, BackDoor.Z), timber);
        foreach (float y in new[] { 0.6f, 2f }) { Dress("Strap", new(1.8f, 0.1f, 0.04f), new(0f, y, HalfZ - 0.14f), iron); Dress("Strap", new(0.04f, 0.1f, 1.5f), new(HalfX - 0.14f, y, BackDoor.Z), iron); }

        // the Flame. Six a side between the pillars; Orren at the front of one row, Ida by the table
        var suits = new[] { "vale", "scout", "bulwark" };
        for (int i = 0; i < 12; i++)
        {
            float s = i % 2 == 0 ? -1f : 1f; int row = i / 2;
            float z = -7f + row * 3f;
            if (Mathf.Abs(Mathf.PosMod(z + 9f, 6f)) < 0.9f) z += 1f;   // out from behind a pillar
            string suit = suits[(i * 2 + row) % 3];
            Knights.Add(Put("Veiled knight", new(s * (HalfX - 1.5f), 0f, z), Vector3.Zero, HumanRig.FlameLook(suit, 2, suit != "vale" || i % 4 == 0), 1.7f + 0.03f * ((i * 5) % 7)));
        }
        ValeBody = Put(Vale, ValeAt, Before, HumanRig.CastLook(Vale), HumanRig.CastHeight(Vale, 1.76f));
        var orren = Put(Orren, new(-2.6f, 0f, -7.6f), Before, HumanRig.FlameLook("scout", 1, true), 1.82f);
        Knights.Add(orren);   // he comes last
        IdaBody = Put(Ida, new(2.7f, 0f, -7.9f), Before, new HumanRig.Look { Shirt = new Color("#8A8272"), Coat = new Color("#4A4E54"), Pants = new Color("#34302E"), Skirt = new Color("#3E3A3A"), Hair = new Color("#6A625A"), HairStyle = "pinned", NeckCloth = new Color("#5E646A") }, 1.66f);
        _bundle = new Node3D { Name = "Bundle", Position = new(0f, 1.08f, -0.34f) };
        _bundle.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new(0.46f, 0.2f, 0.32f), Material = Mat("#6E7276") } });
        _bundle.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new(0.34f, 0.06f, 0.24f), Material = new StandardMaterial3D { AlbedoColor = new Color("#8E9498"), Metallic = 0.7f, Roughness = 0.4f } }, Position = Vector3.Up * 0.13f });
        IdaBody.Node.AddChild(_bundle);
        IdaBody.Rig.PoseOverlay = (r, _) => { r.SetTarget(HumanRig.Joint.ShLX, 0.65f); r.SetTarget(HumanRig.Joint.ShRX, 0.65f); r.SetTarget(HumanRig.Joint.ElL, 1.0f); r.SetTarget(HumanRig.Joint.ElR, 1.0f); return true; };

        // what light there is comes off the armor: one soft pool to each pair of knights, one for Vale
        void Glow(Vector3 at, float energy, float range) => AddChild(new OmniLight3D { Name = "SeamLight", Position = at, LightColor = new Color("#9CD8CF"), LightEnergy = energy, OmniRange = range, OmniAttenuation = 1.2f });
        for (int row = 0; row < 3; row++) foreach (float s in new[] { -1f, 1f }) Glow(new(s * (HalfX - 2f), 1.5f, -5.5f + row * 6f), Constants.OathSeamLight, 6.5f);
        Glow(ValeAt + new Vector3(0f, 1.7f, 0.9f), Constants.OathSeamLight, 6f);
    }

    Body Put(string who, Vector3 at, Vector3 face, HumanRig.Look look, float tall)
    {
        var n = new Node3D { Name = who.Replace(" ", "") };
        n.SetMeta("who", who);
        AddChild(n);
        n.Position = at;
        var to = (who == "Veiled knight" ? new Vector3(0f, 0f, at.Z) : face) - at;
        n.Rotation = new Vector3(0f, Mathf.Atan2(-to.X, -to.Z), 0f);
        return new Body { Who = who, Node = n, Home = at, Rig = HumanRig.MakeNpc(n, tall, look ?? new HumanRig.Look()) };
    }

    /// <summary>The player goes down on one knee, and the knights start to come past, one behind the other.</summary>
    public void Kneel()
    {
        if (Kneeling) return;
        Kneeling = true;
        if (_p?.Rig is { } rig)
        {
            _kneel = (r, _) =>
            {
                for (int j = 0; j < HumanRig.Joint.Count; j++) r.SetTarget(j, 0f);
                r.SetTarget(HumanRig.Joint.ThLX, 1.45f); r.SetTarget(HumanRig.Joint.KnL, -1.5f);    // left foot forward
                r.SetTarget(HumanRig.Joint.ThRX, -0.12f); r.SetTarget(HumanRig.Joint.KnR, -1.55f);   // right knee on the stone
                r.SetTarget(HumanRig.Joint.ShLX, 0.75f); r.SetTarget(HumanRig.Joint.ElL, 0.7f);
                r.SetTarget(HumanRig.Joint.ShRX, 0.25f); r.SetTarget(HumanRig.Joint.ElR, 0.35f);
                r.SetTarget(HumanRig.Joint.SpineX, -0.18f); r.SetTarget(HumanRig.Joint.HeadX, -0.4f);
                r.SetRoot(Vector3.Down * Constants.OathKneelDrop, Vector3.Zero);
                return true;
            };
            if (rig.PoseOverlay == null) rig.PoseOverlay = _kneel;
        }
        var at = ToLocal(_p.GlobalPosition); at.Y = 0f;
        for (int i = 0; i < Knights.Count; i++)
        {
            var k = Knights[i];
            float side = k.Home.X < 0f ? -1f : 1f;
            k.Wait = i * Constants.OathSetOff;
            k.Path.Add(at + new Vector3(side * (1.3f + 0.45f * Mathf.Min(i / 2, 2)), 0f, 1.5f + 0.75f * (i / 2 % 4)));   // the line behind
            k.Path.Add(at + new Vector3(side * 0.28f, 0f, 0.72f));   // behind the shoulder: the hand goes flat on the back
            k.Path.Add(at + new Vector3(side * 2.2f, 0f, 1.4f));
            k.Path.Add(k.Home);
            k.Rig.PoseOverlay = (r, _) => { if (k.Hand <= 0f) return false; r.SetTarget(HumanRig.Joint.ShRX, 0.95f); r.SetTarget(HumanRig.Joint.ElR, 0.15f); r.SetTarget(HumanRig.Joint.SpineX, -0.25f); return true; };
        }
    }

    /// <summary>On their feet again (the card is read, or the hall is coming down).</summary>
    public void Rise()
    {
        Answered = true;
        if (_p?.Rig is { } rig && IsInstanceValid(rig) && rig.PoseOverlay == _kneel) rig.PoseOverlay = null;
        _kneel = null;
        foreach (var k in Knights.Where(k => k.Path.Count > 0 && !k.Touched)) { k.Path.Clear(); k.Path.Add(k.Home); }   // a player who gets up early does not wait for the rest
        if (_bundle != null && IsInstanceValid(_bundle) && Kneeling) _bundle.Visible = false;   // it is on the player now
        if (IdaBody != null && Kneeling) IdaBody.Rig.PoseOverlay = null;
    }

    void Stow(bool away) { if (_p?.Gear is { } gear && IsInstanceValid(gear)) gear.Stowed = away; }

    public override void _ExitTree() { Rise(); Stow(false); }

    public override void _Process(double delta)
    {
        float d = (float)delta;
        foreach (var k in Knights)
        {
            if (k.Path.Count == 0) continue;
            if (k.Wait > 0f) { k.Wait -= d; continue; }
            if (k.Hand > 0f) { k.Hand -= d; continue; }
            if (k.Path.Count == 3 && Knights.IndexOf(k) != Hands) { Turn(k.Node, ToLocal(_p.GlobalPosition) - k.Node.Position, d); continue; }   // in line: one at a time, Orren last
            var to = k.Path[0] - k.Node.Position;
            float step = Constants.OathKnightPace * d;
            if (to.Length() > step) { k.Node.Position += to.Normalized() * step; Turn(k.Node, to, d); continue; }
            k.Node.Position = k.Path[0];
            k.Path.RemoveAt(0);
            if (k.Path.Count == 2 && !k.Touched) { k.Touched = true; Hands++; if (_kneel != null) { k.Hand = k.Who == Orren ? Constants.OathHandLast : Constants.OathHandSeconds; Turn(k.Node, ToLocal(_p.GlobalPosition) - k.Node.Position, 1f); } }
            if (k.Path.Count == 0) Turn(k.Node, k.Who == Orren ? Before - k.Home : new Vector3(-k.Home.X, 0f, 0f), 1f);
        }
    }

    static void Turn(Node3D n, Vector3 to, float d)
        => n.Rotation = new Vector3(0f, Mathf.LerpAngle(n.Rotation.Y, Mathf.Atan2(-to.X, -to.Z), Mathf.Min(1f, 8f * d)), 0f);
}
