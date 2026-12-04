using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Art;

namespace Remiris.Tests;

/// <summary>v9 city works art (DRAFT, art thread 12/04): each funded work shows ruined, scaffolded while a stage builds, and its
/// stages as they stand (later stages add to the earlier ones). Tag: worksart.</summary>
public partial class CoreLoopTest
{
    async Task WorksArtTests()
    {
        const string tag = "worksart";
        ReleaseAll();
        bool ok = true; string s = "no proxy set";
        if (ProxyArt.On && ProxyArt.Has("pieces/CW_lamps.glb"))
        {
            var root = new Node3D(); _main.AddChild(root);
            bool all = ProxyProps.Works.All(w => ProxyProps.Work(root, w, 0) != null);
            bool Vis(Node3D x, string n) => x.FindChild(n, true, false) is Node3D d && d.Visible;
            var wall = ProxyProps.Work(root, "walls", 0);
            bool ruined = Vis(wall, "ruined") && !Vis(wall, "s1") && !Vis(wall, "scaffold");
            ProxyProps.Work(root, "walls", 0, "scaffold"); bool building = Vis(wall, "ruined") && Vis(wall, "scaffold");
            var again = ProxyProps.Work(root, "walls", 1, "restored"); bool one = again == wall && !Vis(wall, "ruined") && Vis(wall, "s1") && !Vis(wall, "s2") && !Vis(wall, "scaffold");
            ProxyProps.Work(root, "walls", 2, "scaffold"); bool grow = Vis(wall, "s1") && Vis(wall, "s2") && Vis(wall, "scaffold") && !Vis(wall, "s3");
            ProxyProps.Work(root, "walls", 3, "restored"); bool done = Vis(wall, "s1") && Vis(wall, "s2") && Vis(wall, "s3") && !Vis(wall, "scaffold");
            var arch = ProxyProps.Work(root, "archive", 2, "restored"); bool archive = arch != null && Vis(arch, "s2") && arch.FindChild("s3", true, false) == null;
            bool single = root.GetChildren().Count(c => c.Name.ToString() == "Work_walls") == 1;
            s = $"all={all} ruined={ruined} building={building} stage1={one} stage2building={grow} done={done} archive2={archive} oneLookPerWork={single}";
            ok = all && ruined && building && one && grow && done && archive && single;
            root.QueueFree(); await Frames(1);
        }
        Check(ok, "worksart every city work shows ruined, scaffolded while it builds, then its stages as they stand, later stages adding to the earlier (when unpacked)", s, tag);
    }
}
