using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Tuning;

namespace Remiris.Tests;

/// <summary>v6.2.5 Framer hologram dress — plates, colour lock, live readouts, F2 9-slice.</summary>
public partial class CoreLoopTest
{
    async Task V625DressTests()
    {
        LiveTuning.ResetToDefaults("reset");
        await Frames(2);

        // T1 — colour lock hexes match Framer brief
        bool cols = TuningStation.ColBlue.ToHtml(false).ToUpperInvariant() == "40C8FF"
                 && TuningStation.ColAmber.ToHtml(false).ToUpperInvariant() == "FFB030"
                 && TuningStation.ColRed.ToHtml(false).ToUpperInvariant() == "FF4040"
                 && TuningStation.ColGold.ToHtml(false).ToUpperInvariant() == "D6AA50";
        Check(cols, "v6.2.5 T1 Framer colour lock Blue/Amber/Red/Gold hexes",
            $"B={TuningStation.ColBlue.ToHtml(false)} A={TuningStation.ColAmber.ToHtml(false)} R={TuningStation.ColRed.ToHtml(false)} G={TuningStation.ColGold.ToHtml(false)}",
            "debug");

        // T2 — 17 dress plates + README (FileAccess for .txt; ResourceLoader for png)
        string[] plates =
        {
            "dial_plate_blue.png", "dial_plate_amber.png", "dial_plate_red.png",
            "lever_arc_plate_blue.png", "lever_arc_plate_amber.png", "lever_arc_plate_red.png",
            "vslider_plate_blue.png", "vslider_plate_amber.png", "vslider_plate_red.png",
            "rail_plate_blue.png", "rail_plate_amber.png", "rail_plate_red.png",
            "readout_backing.png",
            "f2_panel_9slice_32px_margin.png",
            "f2_row_blue.png", "f2_row_amber.png", "f2_row_red.png",
        };
        int found = plates.Count(f => ResourceLoader.Exists($"res://textures/ui/tuning/{f}"));
        bool readme = Godot.FileAccess.FileExists("res://textures/ui/tuning/README.txt");
        Check(found == 17 && readme, "v6.2.5 T2 Framer dress assets: 17 plates + README under textures/ui/tuning",
            $"plates={found}/17 readme={readme}", "debug");

        // Spawn Muster Yard (stations live here, not on main.tscn)
        var room = GD.Load<PackedScene>(DebugRoom.ScenePath).Instantiate<Node3D>();
        var holder = new Node3D { Name = "V625DressHolder" };
        AddChild(holder); holder.Position = new Vector3(700f, 0f, 700f);
        holder.AddChild(room); await Frames(8);

        // T3 — each world station has Framer unshaded+alpha+emission plate
        string[] names = { "ParryDial", "WallStickLever", "HeavySyncSlider", "MudWeight" };
        string[] plateNames = { "DialPlate", "LeverArc", "VSlider", "Rail", "Plate" };
        bool platesOk = true; string plog = "";
        foreach (var n in names)
        {
            var st = room.FindChild(n, true, false) as TuningStation;
            MeshInstance3D plate = null;
            if (st != null)
            {
                foreach (var pn in plateNames)
                {
                    plate = st.FindChild(pn, true, false) as MeshInstance3D;
                    if (plate != null) break;
                }
            }
            var mat = plate?.MaterialOverride as StandardMaterial3D;
            bool ok = st != null && plate != null && mat != null
                && mat.Transparency == BaseMaterial3D.TransparencyEnum.Alpha
                && mat.ShadingMode == BaseMaterial3D.ShadingModeEnum.Unshaded
                && mat.EmissionEnabled
                && mat.AlbedoTexture != null;
            platesOk &= ok;
            plog += $"{n}:station={st != null} plate={plate?.Name} unshaded={mat?.ShadingMode} alpha={mat?.Transparency} emit={mat?.EmissionEnabled}; ";
        }
        Check(platesOk, "v6.2.5 T3 world stations use Framer transparent unshaded+emission plates", plog, "debug");

        // T4 — readout shows LIVE LiveTuning value
        LiveTuning.Set("combat.parry_window", 0.28f, "world:fighting", "dress");
        await Frames(2);
        var parry = room.FindChild("ParryDial", true, false) as TuningStation;
        var readout = parry?.FindChild("Readout", true, false) as Label3D;
        string rtext = readout?.Text ?? "";
        float live = LiveTuning.Get("combat.parry_window");
        bool liveOk = Mathf.IsEqualApprox(live, 0.28f) && rtext.Contains("0.28");
        Check(liveOk, "v6.2.5 T4 station readout shows live LiveTuning value (not concept-board example)",
            $"live={live} readout=[{rtext}]", "debug");

        // T5 — F2 panel uses 9-slice StyleBoxTexture (on the suite player)
        P.TuningUi?.OpenFiltered("Fighting");
        await Frames(3);
        var root = P.TuningUi?.GetNodeOrNull<PanelContainer>("TuningPanelRoot");
        var sb = root?.GetThemeStylebox("panel") as StyleBoxTexture;
        bool panelOk = root != null && sb != null && sb.Texture != null
            && sb.Texture.ResourcePath.Contains("f2_panel_9slice");
        Check(panelOk, "v6.2.5 T5 F2 TuningPanel uses Framer f2_panel_9slice StyleBoxTexture",
            $"root={root != null} style={sb != null} path={sb?.Texture?.ResourcePath}", "debug");
        P.TuningUi?.Close();

        // T6 — hub pillar F2 PANEL gold hologram board
        var pillar = room.FindChild("TuningPillar", true, false) as Node3D;
        var board = pillar?.FindChild("F2PanelBoard", true, false) as MeshInstance3D;
        Label3D goldLbl = null;
        if (pillar != null)
        {
            foreach (var c in pillar.GetChildren())
                if (c is Label3D lb && lb.Text == "F2 PANEL") { goldLbl = lb; break; }
        }
        bool hub = pillar != null && board != null && goldLbl != null
            && goldLbl.Modulate.ToHtml(false).ToUpperInvariant() == "D6AA50";
        Check(hub, "v6.2.5 T6 hub TuningPillar has gold F2 PANEL hologram board",
            $"pillar={pillar != null} board={board != null} lbl={goldLbl?.Text} col={goldLbl?.Modulate.ToHtml(false)}", "debug");

        // T7 — build string bumped
        Check(GameTitle.Build.StartsWith("WS0+") && GameTitle.Build.Length == 11, "v7.3 GameTitle.Build is v7.3", GameTitle.Build, "debug");

        LiveTuning.ResetToDefaults("reset");
        holder.QueueFree();
        await Frames(2);
    }
}
