using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>v9 front-end art (DRAFT, art thread 12/04): menu words float with no box (a warm glow and a brass diamond mark
/// the choice), the title's live dusk Ring, the title's words stepping back under a sub-screen, and the pause menu
/// fitting a 900 px screen. Tag: frontart.</summary>
public partial class CoreLoopTest
{
    async Task FrontArtTests()
    {
        const string tag = "frontart";
        ReleaseAll();
        var holder = new Control(); _main.AddChild(holder);
        var b = UiKit.MenuButton("NEW GAME", new Vector2(400, 60), 28); holder.AddChild(b);
        await Frames(2);
        bool boxless = b.GetThemeStylebox("normal") is StyleBoxEmpty && b.GetThemeStylebox("focus") is StyleBoxTexture;
        var mark = b.GetNodeOrNull<Label>("Choice");
        bool hidden = mark != null && !mark.Visible;
        b.GrabFocus(); await Frames(1);
        bool shown = mark != null && mark.Visible;
        holder.QueueFree();
        Check(UiKit.Floating && boxless && hidden && shown, "frontart menu words float with no box; the choice gets a warm glow and a brass diamond",
              $"floating={UiKit.Floating} boxless={boxless} markHidden={hidden} markOnFocus={shown}", tag);

        bool ok = true; string s = "no proxy set";
        if (Remiris.Art.ProxyArt.On && Remiris.Art.ProxyArt.Has("pieces/LU_arcade_arch.glb"))
        {
            TitleScreen.DryRun = true;
            var title = GD.Load<PackedScene>(Remiris.Core.SceneSwitcher.TitlePath).Instantiate<TitleScreen>();
            _main.AddChild(title);
            await Frames(4);
            var d = title.Diorama;
            bool built = d != null && d.Pieces > 80 && d.Lamps >= 10 && d.TrueMoon == null && d.FalseMoon != null && d.View.OwnWorld3D;
            var cam0 = d?.Cam.GlobalPosition ?? Vector3.Zero;
            await Frames(30);
            bool drifts = d != null && d.Cam.GlobalPosition.DistanceTo(cam0) > 0.001f;
            title.Difficulty.Open(); await Frames(2);
            bool steps = !title.Menu.Visible;
            title.Difficulty.Visible = false; await Frames(2);
            bool back = title.Menu.Visible;
            ok = built && drifts && steps && back;
            s = $"built={built} pieces={d?.Pieces} lamps={d?.Lamps} drifts={drifts} menuHidesUnderPick={steps} returns={back}";
            title.QueueFree(); TitleScreen.DryRun = false;
        }
        Check(ok, "frontart the title's live dusk Ring is built in its own world and drifts; the title's words step back under a sub-screen", s, tag);

        var pm = P.PauseUi;
        bool fits = false; string ps = "no pause menu";
        if (pm != null)
        {
            pm.Open(); await Frames(3);
            var all = new[] { pm.Resume, pm.SaveGame, pm.LoadGame, pm.SkillsButton, pm.NotebookButton, pm.MapButton, pm.BoardButton, pm.PackButton, pm.MerchantButton, pm.TestGrounds, pm.Settings, pm.QuitToTitle };
            // headless windows are tiny, so measure the column itself against the 900 px the menus are laid out for
            var vis = all.Where(x => x != null && x.Visible).ToList();
            float span = vis.Max(x => x.GetGlobalRect().End.Y) - vis.Min(x => x.GetGlobalRect().Position.Y) + 56f + 40f;   // + PAUSED title and the tip line
            fits = span <= 900f; ps = $"menu column {span:0} px of 900 ({vis.Count} words)";
            pm.Close(); await Frames(2);
        }
        Check(fits, "frontart the pause menu's words fit the screen (the last one no longer runs off the bottom)", ps, tag);

        // v10 first two hours (12/04): the story hides the plaza's test props and the prologue's floor guides
        var plaza = GD.Load<PackedScene>("res://scenes/lumen_ring_plaza.tscn").Instantiate<Node3D>();
        var glow = plaza.GetNode("Glow");
        int guides = glow.GetChildren().Count(c => Remiris.Story.Campaign.IsFloorGuide(c.Name));
        int conduits = glow.GetChildren().Count(c => c.Name.ToString().StartsWith("Conduit"));
        Remiris.Story.Campaign.HidePlazaTestProps(plaza);
        bool guidesOff = glow.GetChildren().OfType<Node3D>().Where(c => Remiris.Story.Campaign.IsFloorGuide(c.Name)).All(c => !c.Visible);
        bool conduitsOn = glow.GetChildren().OfType<Node3D>().Where(c => c.Name.ToString().StartsWith("Conduit")).All(c => c.Visible);
        bool dummiesOff = plaza.GetNodeOrNull<Node3D>("Dummies") is { Visible: false };
        Check(guides > 50 && conduits > 0 && guidesOff && conduitsOn && dummiesOff,
            "frontart the story's plaza has no test dummies and no prologue floor guides; the Lumen conduits stay",
            $"{guides} guides hidden, {conduits} conduits kept, dummies hidden {dummiesOff}", tag);
        plaza.Free();
    }
}
