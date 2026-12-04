using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Story;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    /// <summary>Cutscene staging stills (DRAFT, art thread 12/04): every shot of each staged cutscene, held half way.
    /// godot --path . res://tests/screenshots.tscn -- --cutscene-stage[=cs_5_window,cs_1_stone_day]
    /// -> user://cutscene_stage/&lt;id&gt;_&lt;n&gt;.png</summary>
    async Task CutsceneStageShots()
    {
        var size = new Vector2I(1600, 900);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        var arg = System.Array.Find(OS.GetCmdlineUserArgs(), a => a.StartsWith("--cutscene-stage"));
        var ids = arg != null && arg.Contains('=') ? arg[(arg.IndexOf('=') + 1)..].Split(',') : Remiris.Art.CutsceneStage.Ids().OrderBy(x => x).ToArray();
        var dir = ProjectSettings.GlobalizePath("user://cutscene_stage");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        var root = new Node3D { Name = "StageRoot" };
        AddChild(root);
        root.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Black } });
        foreach (var id in ids)
        {
            var data = Cutscene.Load(id, new System.Collections.Generic.List<string>());
            if (data == null) { GD.Print($"[stage] no cutscene {id}"); continue; }
            for (int n = 1; n <= data.Shots.Count; n++)
            {
                Cutscene.HoldShot = n;
                _ = Cutscene.Play(root, null, id);
                await Frames(4);
                var cs = Cutscene.Instance;
                for (int i = 0; i < 100; i++) await Frames(1);   // clips settle into their held pose
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                GetViewport().GetTexture().GetImage().SavePng($"{dir}/{id}_{n}.png");
                GD.Print($"[stage] {id} shot {n}: pieces={cs?.Stage?.Pieces} bodies={cs?.Stage?.Bodies} light={cs?.Stage?.LightNow} clips={string.Join(",", cs?.Stage?.Playing.Select(kv => kv.Key + "=" + kv.Value) ?? new string[0])}");
                cs?.DebugSkip();
                await Frames(4);
            }
        }
        Cutscene.HoldShot = 0;
    }
}
