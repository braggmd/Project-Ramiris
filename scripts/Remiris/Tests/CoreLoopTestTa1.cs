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
        bool moved = room.Select("movement");
        await Frames(2);
        bool swapped = moved && room.CurrentId == "movement" && room.GetNodeOrNull("Config_bay") == null && room.GetNodeOrNull("Config_movement") != null;
        bool emptied = room.Select("empty");
        await Frames(2);
        bool cleared = emptied && room.CurrentId == "empty" && room.GetNodeOrNull("Config_bay") == null && room.GetNodeOrNull("Config_movement") == null;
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
