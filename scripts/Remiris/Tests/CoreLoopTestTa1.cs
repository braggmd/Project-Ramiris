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
        bool tall = z3size != null && z3size.Size.Y >= 32f;
        bool craneHigh = craneSize != null && craneSize.Size.Y >= 14.5f && perch != null
                         && Mathf.Abs(crane.Position.Z - perch.Position.Z) <= craneSize.Size.Z * 0.5f
                         && crane.Position.Y + craneSize.Size.Y * 0.5f >= TestRoom.FloorTop + 14.45f;
        var pad40 = cfg?.GetNodeOrNull<Node3D>("Pad40");
        var pad100 = cfg?.GetNodeOrNull<Node3D>("Pad100");
        var padOut = cfg?.GetNodeOrNull<Node3D>("PadOut");
        float outZ = padOut == null ? -1f : padOut.GlobalPosition.Z;
        bool pads = pad40 != null && Mathf.Abs(pad40.Position.X - (TestRoom.BayOrigin.X + 40f)) < 0.2f
                    && pad100 != null && Mathf.Abs(pad100.Position.X - (TestRoom.BayOrigin.X + 100f)) < 0.2f
                    && padOut != null && Mathf.Abs(outZ - (TestRoom.BayOrigin.Z + 13f)) < 0.2f;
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
        bool moved = room.Select("movement");
        await Frames(2);
        bool swapped = moved && room.CurrentId == "movement" && room.GetNodeOrNull("Config_bay") == null && room.GetNodeOrNull("Config_movement") != null;
        bool emptied = room.Select("empty");
        await Frames(2);
        bool cleared = emptied && room.CurrentId == "empty" && room.GetNodeOrNull("Config_bay") == null && room.GetNodeOrNull("Config_movement") == null;
        Check(tall && craneHigh && pads && bayWalls,
            "v7.5 TA-1 The gate volume clears 32 m, the crane zone covers the perch, and the pads sit at 40 and 100 m",
            $"z3={z3y:0.0} crane={craneY:0.0} pad40={pad40x:0.0} pad100={pad100x:0.0} outZ={outZ:0.00} walls={bayWalls}", "debug");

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
