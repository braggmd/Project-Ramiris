using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Field;
using Remiris.Shared;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V75Bay()
    {
        var room = _main.GetNode<TestRoom>("TestRoom");
        room.EnsureShell();
        bool loaded = room.Select("bay");
        var cfg = room.GetNodeOrNull<Node3D>("Config_bay");
        bool pieces = cfg != null
            && cfg.GetNodeOrNull("Tier4") != null && cfg.GetNodeOrNull("Tier8") != null && cfg.GetNodeOrNull("Tier12") != null
            && cfg.GetNodeOrNull("WallRun6") != null && cfg.GetNodeOrNull("WallRun8") != null
            && cfg.GetNodeOrNull("Ledge4") != null && cfg.GetNodeOrNull("Ledge8") != null
            && cfg.GetNodeOrNull("GateWallWest") != null && cfg.GetNodeOrNull("GateWallEast") != null
            && cfg.GetNodeOrNull("Z3Gate") != null && cfg.GetNodeOrNull("GateDoor") != null
            && cfg.GetNodeOrNull("Z3Volume") != null && cfg.GetNodeOrNull("BoundaryBand") != null
            && cfg.GetNodeOrNull("BayBoundary") != null
            && cfg.GetNodeOrNull("Tower") != null && cfg.GetNodeOrNull("TowerMark4") != null && cfg.GetNodeOrNull("TowerMark36") != null
            && cfg.GetNodeOrNull("CranePost") != null && cfg.GetNodeOrNull("CraneArm") != null && cfg.GetNodeOrNull("CraneHook") != null
            && cfg.GetNodeOrNull("PadA") != null && cfg.GetNodeOrNull("PadB") != null
            && cfg.GetNodeOrNull("RunMark0") != null && cfg.GetNodeOrNull("RunMark100") != null;
        bool inside = true, clear = true;
        if (cfg != null)
            foreach (var n in cfg.GetChildren())
            {
                if (n is not Node3D body) continue;
                if (Mathf.Abs(body.Position.X) > TestRoom.Half - 1f || Mathf.Abs(body.Position.Z) > TestRoom.Half - 1f || body.Position.Y > TestRoom.Inner - 1f)
                    inside = false;
                if (body.Position.X > -10f || body.Position.Z < 40f) clear = false;
            }
        var hook = cfg?.GetNodeOrNull<Node3D>("CraneHook");
        bool z2 = room.Z2On && hook != null && hook.Visible;
        room.ToggleZ2();
        bool z2off = !room.Z2On && hook != null && !hook.Visible;
        room.ToggleZ2();
        var band = cfg?.GetNodeOrNull<Node3D>("BoundaryBand");
        room.SetZones(false);
        bool zonesOff = band != null && !room.ZonesOn && !band.Visible && cfg.GetNodeOrNull<Node3D>("GateDoor")?.Visible == true;
        room.SetZones(true);
        bool zonesOn = band != null && room.ZonesOn && band.Visible;
        var z3 = cfg?.GetNodeOrNull<MeshInstance3D>("Z3Volume");
        var crane = cfg?.GetNodeOrNull<MeshInstance3D>("CraneZone");
        var perch = cfg?.GetNodeOrNull<Node3D>("Perch");
        var z3size = z3?.Mesh as BoxMesh;
        var craneSize = crane?.Mesh as BoxMesh;
        bool tall = z3size != null && z3size.Size.Y >= 36f && z3 != null && z3.Position.Y - z3size.Size.Y * 0.5f <= TestRoom.FloorTop + 0.05f;
        bool craneHigh = craneSize != null && craneSize.Size.Y >= 14.5f && perch != null
                         && Mathf.Abs(crane.Position.Z - perch.Position.Z) <= craneSize.Size.Z * 0.5f
                         && crane.Position.Y + craneSize.Size.Y * 0.5f >= TestRoom.FloorTop + 14.45f;
        var pad25 = cfg?.GetNodeOrNull<Node3D>("PadA");
        var pad40 = cfg?.GetNodeOrNull<Node3D>("Pad40");
        var pad80 = cfg?.GetNodeOrNull<Node3D>("Pad80");
        var pad100 = cfg?.GetNodeOrNull<Node3D>("Pad100");
        var padOut = cfg?.GetNodeOrNull<Node3D>("PadOut");
        var padIn = cfg?.GetNodeOrNull<Node3D>("PadIn");
        float outZ = padOut == null ? -1f : padOut.GlobalPosition.Z;
        bool pads = pad25 != null && Mathf.Abs(pad25.Position.X - (TestRoom.BayOrigin.X + 25f)) < 0.2f
                    && pad40 != null && Mathf.Abs(pad40.Position.X - (TestRoom.BayOrigin.X + 40f)) < 0.2f
                    && pad80 != null && Mathf.Abs(pad80.Position.X - (TestRoom.BayOrigin.X + 80f)) < 0.2f
                    && pad100 != null && Mathf.Abs(pad100.Position.X - (TestRoom.BayOrigin.X + 100f)) < 0.2f
                    && padOut != null && Mathf.Abs(outZ - (TestRoom.BayOrigin.Z + 13f)) < 0.2f
                    && padIn != null && padIn.IsInGroup("no_landing");
        float strip = -1f;
        var edge = cfg?.GetNodeOrNull<Area3D>("BayBoundary");
        if (edge != null)
            foreach (var c in edge.GetChildren())
                if (c is CollisionShape3D shape && shape.Shape is BoxShape3D box) strip = box.Size.X;
        var cranePost = cfg?.GetNodeOrNull<Node3D>("CranePost");
        bool craneOff = cranePost != null && cranePost.IsInGroup("no_landing") && !cranePost.IsInGroup("wallrun_ok")
                        && cfg.GetNodeOrNull<Node3D>("Perch")?.IsInGroup("no_landing") == true;
        BoxMesh WallSize(Node3D body)
        {
            if (body == null) return null;
            foreach (var c in body.GetChildren())
                if (c is MeshInstance3D m && m.Mesh is BoxMesh box) return box;
            return null;
        }
        var run6 = WallSize(cfg?.GetNodeOrNull<Node3D>("WallRun6"));
        var run8 = WallSize(cfg?.GetNodeOrNull<Node3D>("WallRun8"));
        var p55 = WallSize(cfg?.GetNodeOrNull<Node3D>("Probe55"));
        var p59 = WallSize(cfg?.GetNodeOrNull<Node3D>("Probe59"));
        var p61 = WallSize(cfg?.GetNodeOrNull<Node3D>("Probe61"));
        var p75 = WallSize(cfg?.GetNodeOrNull<Node3D>("Probe75"));
        bool labelled = false;
        if (cfg != null)
        {
            bool run60 = false, run80 = false, a = false, b = false, c = false, d = false;
            foreach (var n in cfg.GetChildren())
                if (n is Label3D lab)
                {
                    if (lab.Text == "RUN 6.0") run60 = true;
                    if (lab.Text == "RUN 8.0") run80 = true;
                    if (lab.Text == "PROBE 5.5") a = true;
                    if (lab.Text == "PROBE 5.9") b = true;
                    if (lab.Text == "PROBE 6.1") c = true;
                    if (lab.Text == "PROBE 7.5") d = true;
                }
            labelled = run60 && run80 && a && b && c && d;
        }
        bool bayWalls = run6 != null && Mathf.IsEqualApprox(run6.Size.Y, 6f) && run8 != null && Mathf.IsEqualApprox(run8.Size.Y, 8f)
                        && p55 != null && Mathf.IsEqualApprox(p55.Size.Y, 5.5f)
                        && p59 != null && Mathf.IsEqualApprox(p59.Size.Y, 5.9f)
                        && p61 != null && Mathf.IsEqualApprox(p61.Size.Y, 6.1f)
                        && p75 != null && Mathf.IsEqualApprox(p75.Size.Y, 7.5f)
                        && labelled;
        float z3y = z3size?.Size.Y ?? -1f, craneY = craneSize?.Size.Y ?? -1f, pad40x = pad40?.Position.X ?? -1f, pad100x = pad100?.Position.X ?? -1f;
        float pad25x = pad25?.Position.X ?? -1f, pad80x = pad80?.Position.X ?? -1f;
        Label3D FindLab(string text)
        {
            if (cfg == null) return null;
            foreach (var n in cfg.GetChildren())
                if (n is Label3D lab && lab.Text == text) return lab;
            return null;
        }
        var metres = new System.Collections.Generic.List<Label3D>();
        if (cfg != null)
            foreach (var n in cfg.GetChildren())
                if (n is Label3D lab && (lab.Text == "4 m" || lab.Text == "8 m" || lab.Text == "12 m")) metres.Add(lab);
        bool Apart(Label3D a, Label3D b)
        {
            if (a == null || b == null) return false;
            return Mathf.Abs(a.Position.Z - b.Position.Z) > 7.5f || Mathf.Abs(a.Position.Y - b.Position.Y) > 2.6f;
        }
        var east = FindLab("EXIT 8 EAST");
        var west = FindLab("EXIT 8 WEST");
        var crowded = new[] { FindLab("Z2"), FindLab("PERCH 12"), east, west, FindLab("LEDGE 4") };
        bool labelsClear = metres.Count >= 6 && east != null && west != null && Apart(east, west);
        if (labelsClear)
            foreach (var m in metres)
                foreach (var extra in crowded)
                    if (!Apart(m, extra)) labelsClear = false;
        var zone = crane;
        var runRow = cfg?.GetNodeOrNull<Node3D>("WallRun6");
        var probeRow = cfg?.GetNodeOrNull<Node3D>("Probe61");
        bool rowClear = false;
        if (zone != null && craneSize != null && runRow != null && probeRow != null)
        {
            bool Outside(Node3D wall)
            {
                float dx = Mathf.Abs(wall.Position.X - zone.Position.X);
                float dz = Mathf.Abs(wall.Position.Z - zone.Position.Z);
                return dx > craneSize.Size.X * 0.5f + 0.3f || dz > craneSize.Size.Z * 0.5f + 0.3f;
            }
            rowClear = Outside(runRow) && Outside(probeRow)
                       && run6 != null && Mathf.IsEqualApprox(run6.Size.Y, 6f)
                       && p61 != null && Mathf.IsEqualApprox(p61.Size.Y, 6.1f);
        }
        bool FlatApart(Label3D a, Label3D b, float min)
        {
            if (a == null || b == null) return false;
            return new Vector2(a.Position.X - b.Position.X, a.Position.Z - b.Position.Z).Length() > min;
        }
        var cover = FindLab("COVER 40");
        var padLabel = FindLab("PAD 40");
        var highExit = FindLab("HIGH EXIT");
        var title = FindLab("TEST YARD  104 x 48");
        bool titleClear = title != null;
        if (titleClear && cfg != null)
            foreach (var n in cfg.GetChildren())
                if (n is Label3D other && other != title && !FlatApart(title, other, 5f)) titleClear = false;
        bool topClear = FlatApart(west, cover, 8f) && FlatApart(padLabel, highExit, 8f) && titleClear;
        Label3D Tier(float x)
        {
            Label3D best = null;
            float bd = 4f;
            if (cfg == null) return null;
            foreach (var n in cfg.GetChildren())
                if (n is Label3D lab && (lab.Text == "4 m" || lab.Text == "8 m" || lab.Text == "12 m"))
                {
                    float d = Mathf.Abs(lab.Position.X - (TestRoom.BayOrigin.X + x));
                    if (d < bd) { bd = d; best = lab; }
                }
            return best;
        }
        var tier4 = Tier(54f);
        var tier8 = Tier(56f);
        var tier12 = Tier(64f);
        int hundredTicks = 0;
        Label3D tick100 = null;
        Label3D pad100Lab = null;
        Label3D padInLab = null;
        Label3D craneLab = null;
        var kids = new System.Collections.Generic.List<Label3D>();
        if (cfg != null)
            foreach (var n in cfg.GetChildren())
                if (n is Label3D lab)
                {
                    if (lab.Text == "100") { hundredTicks++; tick100 = lab; }
                    if (lab.Text == "PAD 100") pad100Lab = lab;
                    if (lab.Text == "PAD IN") padInLab = lab;
                    if (lab.Text == "CRANE 14.5") craneLab = lab;
                    if (lab.Text is "KID 0.6" or "1.1" or "1.2" or "1.3 FAIL") kids.Add(lab);
                }
        bool kidRow = kids.Count == 4;
        if (kidRow)
            for (int i = 0; i < kids.Count; i++)
                for (int j = i + 1; j < kids.Count; j++)
                    if (!FlatApart(kids[i], kids[j], 7f)) kidRow = false;
        Label3D ClosestZ(string text, float localZ)
        {
            Label3D best = null;
            float bd = 99f;
            if (cfg == null) return null;
            foreach (var n in cfg.GetChildren())
                if (n is Label3D lab && lab.Text == text)
                {
                    float d = Mathf.Abs(lab.Position.Z - (TestRoom.BayOrigin.Z + localZ));
                    if (d < bd) { bd = d; best = lab; }
                }
            return bd < 0.6f ? best : null;
        }
        var scale0 = ClosestZ("0", 52.2f);
        var scale4 = FindLab("4");
        var scale8 = FindLab("8");
        var ten = FindLab("10 m");
        var gateLab = FindLab("Z3 GATE");
        var pushLab = FindLab("PUSH 4 m");
        var doorLab = FindLab("DOOR 2x3");
        var z336 = FindLab("Z3 36");
        var orange = cfg?.GetNodeOrNull<Node3D>("BoundaryBand");
        bool scaleClear = scale0 != null && scale4 != null && scale8 != null && ten != null
                          && Mathf.Abs(scale0.Position.Z - (TestRoom.BayOrigin.Z + 46.2f)) > 2.5f
                          && Mathf.Abs(ten.Position.Z - (TestRoom.BayOrigin.Z + 46.5f)) > 2.5f;
        bool coverClear = FlatApart(cover, gateLab, 6f) && FlatApart(cover, pushLab, 6f) && FlatApart(cover, doorLab, 6f)
                          && z336 != null && orange != null
                          && new Vector2(z336.Position.X - orange.Position.X, z336.Position.Z - orange.Position.Z).Length() > 6f;
        bool read = FlatApart(tier4, tier8, 6f) && FlatApart(tier8, tier12, 6f)
                    && FlatApart(padInLab, craneLab, 8f)
                    && hundredTicks == 1 && FlatApart(pad100Lab, tick100, 6f)
                    && kidRow && scaleClear && coverClear;
        Check(labelsClear && rowClear && topClear && read,
            "v7.5 TA-1 Side labels at 12, 8 and 4 m stay apart, and the wall-run row is outside the crane zone",
            $"labels={labelsClear} metres={metres.Count} row={rowClear} top={topClear} read={read} ticks={hundredTicks}", "debug");

        bool moved = room.Select("movement");
        await Frames(2);
        bool swapped = moved && room.CurrentId == "movement" && room.GetNodeOrNull("Config_bay") == null && room.GetNodeOrNull("Config_movement") != null;
        bool emptied = room.Select("empty");
        await Frames(2);
        bool cleared = emptied && room.CurrentId == "empty" && room.GetNodeOrNull("Config_bay") == null && room.GetNodeOrNull("Config_movement") == null;
        Check(tall && craneHigh && pads && bayWalls && Mathf.IsEqualApprox(strip, 12f) && craneOff && Constants.BoundaryCoverHeight >= 36f,
            "v7.5 TA-1 Z3 clears 36 m from the ground, the boundary is the 12 m gate strip, and the crane refuses a landing",
            $"z3={z3y:0.0} strip={strip:0.0} cover={Constants.BoundaryCoverHeight:0} crane={craneY:0.0} off={craneOff} pad25={pad25x:0.0} pad40={pad40x:0.0} pad80={pad80x:0.0} pad100={pad100x:0.0}", "debug");

        Check(loaded && pieces && inside && clear && z2 && z2off && zonesOff && zonesOn && swapped && cleared,
            "v7.5 TA-1 The Test Yard bay loads inside the cube, misses the parkour shell, and leaves on a module switch",
            $"loaded={loaded} pieces={pieces} inside={inside} clear={clear} z2={z2}/{z2off} zones={zonesOn}/{zonesOff} swap={swapped} clear={cleared}", "debug");

        if (P.ChildMode) P.DebugUi.SetChildMode(false);
        if (P.Embodied.Active) P.EndEmbodied();
        float tap = await BayApex(1);
        P.Caster.SetHands(Polarity.Thermal, Polarity.Thermal);
        P.Energy.DebugRefill();
        DebugSettings.UnlimitedPowers = true;
        bool embOn = P.ActivateEmbodied();
        float emb = await BayApex(1);
        if (P.Embodied.Active) P.EndEmbodied();
        P.Caster.SetHands(Polarity.Luminous, Polarity.Luminous);
        bool dawnOn = P.ActivateEmbodied();
        float dawn = await BayApex(2);
        float held = await BayApex(40);
        if (P.Embodied.Active) P.EndEmbodied();
        DebugSettings.UnlimitedPowers = false;
        bool reach = embOn && dawnOn && tap < TestRoom.BayTier4 && tap > 2f
                     && emb > TestRoom.BayTier4 && emb < TestRoom.BayTier8
                     && dawn > TestRoom.BayTier12 && dawn < TestRoom.BayTower
                     && held < TestRoom.BayTower && held > dawn;
        Check(reach,
            "v7.5 TA-1 Jump apexes: a tap misses the 4 m tier, embodiment reaches 4 m and misses 8 m, Dawn Light reaches 12 m and misses the 36 m tower",
            $"tap={tap:0.00} emb={emb:0.00} dawn={dawn:0.00} held={held:0.00}", "debug");

        room.Select("bay");
        float hp = P.Health.Current;
        var gate = TestRoom.BayOrigin + new Vector3(12f, 0.2f, 3f);
        await Place(gate, 0f, 8);
        Input.ActionPress(InputActions.MoveForward);
        Input.ActionPress(InputActions.Sprint);
        float minZ = P.GlobalPosition.Z;
        for (int i = 0; i < 90; i++)
        {
            await Frames(1);
            if (P.GlobalPosition.Z < minZ) minZ = P.GlobalPosition.Z;
        }
        ReleaseAll();
        bool heldBack = minZ > TestRoom.BayOrigin.Z - 1f && Mathf.Abs(P.Health.Current - hp) < 0.01f;
        var plain = TestRoom.BayOrigin + new Vector3(21f, TestRoom.BayWall + 0.15f, 1f);
        await Place(plain, 0f, 8);
        for (int i = 0; i < 40; i++) await Frames(1);
        var stood = P.GlobalPosition;
        bool onPlain = Mathf.Abs(stood.X - plain.X) < 2.5f
                       && Mathf.Abs(stood.Z - plain.Z) < 2.5f
                       && stood.Y > TestRoom.FloorTop + TestRoom.BayWall - 0.8f;
        var perchTop = TestRoom.BayOrigin + new Vector3(80f, 12.7f, 18f);
        await Place(perchTop, 0f, 6);
        for (int i = 0; i < 40; i++) await Frames(1);
        bool shoved = P.GlobalPosition.Y < TestRoom.FloorTop + 11f
                      || new Vector2(P.GlobalPosition.X - perchTop.X, P.GlobalPosition.Z - perchTop.Z).Length() > 1.4f;
        Check(onPlain && shoved,
            "v7.5 TA-1 The plain wall stretch can be landed on, and the crane perch cannot",
            $"plain=({stood.X:0.00},{stood.Y:0.00},{stood.Z:0.00}) on={onPlain} perch=({P.GlobalPosition.X:0.00},{P.GlobalPosition.Y:0.00},{P.GlobalPosition.Z:0.00}) shoved={shoved}", "debug");
        room.Select("empty");
        Check(heldBack,
            "v7.5 TA-1 The soft boundary on the 24 m gate holds a sprint and does not change health",
            $"minZ={minZ:0.00} originZ={TestRoom.BayOrigin.Z:0.00} hp={P.Health.Current:0}", "debug");
    }

    async Task<float> BayApex(int holdFrames)
    {
        await Place(new Vector3(8f, 0.05f, -20f), 0f, 10);
        float feet = P.GlobalPosition.Y;
        float peak = feet;
        Input.ActionPress(InputActions.Jump);
        for (int i = 0; i < holdFrames; i++)
        {
            await Frames(1);
            if (P.GlobalPosition.Y > peak) peak = P.GlobalPosition.Y;
        }
        Input.ActionRelease(InputActions.Jump);
        for (int i = 0; i < 180 && (P.Velocity.Y > 0.05f || P.GlobalPosition.Y > feet + 0.2f); i++)
        {
            await Frames(1);
            if (P.GlobalPosition.Y > peak) peak = P.GlobalPosition.Y;
        }
        return peak - feet;
    }
}
