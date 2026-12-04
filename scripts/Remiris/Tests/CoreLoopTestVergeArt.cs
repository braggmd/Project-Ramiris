using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Art;

namespace Remiris.Tests;

/// <summary>v9 Verge (DRAFT, art thread 12/04): the trade post outside the wall, the Rabbit Folk warren, the raid cycle's farm
/// settlement looks, and the scenes the quests thread's road events set down. Tag: vergeart.</summary>
public partial class CoreLoopTest
{
    async Task VergeArtTests()
    {
        const string tag = "vergeart";
        ReleaseAll();
        bool map = ProxyProps.For("TraderStall_two_wells") == "VG_trade_post" && ProxyProps.For("toll_bar") == "VG_toll_bar" && ProxyProps.Places.ContainsKey("rabbit_warren")
                   && ProxyProps.RoadScenes.Count == 16 && ProxyProps.RoadScenes["caravan_tithe"] == "VG_cult_checkpoint";
        Check(map, "vergeart the Verge sites and the road events have pieces (trade stall, toll bar, the warren, 16 road scenes)", $"map={map} scenes={ProxyProps.RoadScenes.Count}", tag);
        bool ok = true; string s = "no proxy set";
        if (ProxyArt.On && ProxyArt.Has("pieces/VG_rabbit_warren.glb"))
        {
            var root = new Node3D(); _main.AddChild(root);
            bool places = new[] { "verge_trade_post", "rabbit_warren", "farm_settlement", "refugee_camp" }.All(id => ProxyProps.Place(root, id) != null);
            bool scenes = ProxyProps.RoadScenes.Keys.All(id => ProxyProps.RoadScene(root, id, new Vector3(0, 0, 40)) != null);
            Node3D Put(string id) { var x = ProxyArt.Make($"pieces/{id}.glb"); root.AddChild(x); ProxyProps.Rest(x); return x; }
            bool Vis(Node3D x, string n) => x.FindChild(n, true, false) is Node3D d && d.Visible;
            var house = Put("VG_farmhouse"); bool whole = Vis(house, "whole") && !Vis(house, "fire") && !Vis(house, "burnt");
            ProxyProps.SetState(house, "burning"); bool burning = Vis(house, "fire") && Vis(house, "whole");
            ProxyProps.SetState(house, "burnt"); bool burnt = Vis(house, "burnt") && !Vis(house, "whole") && !Vis(house, "fire");
            ProxyProps.SetState(house, "rebuilding"); bool rebuild = Vis(house, "scaffold") && Vis(house, "burnt") && !Vis(house, "whole");
            ProxyProps.SetState(house, "idle"); bool back = Vis(house, "whole") && !Vis(house, "burnt");
            var bar = Put("VG_toll_bar"); ProxyProps.SetState(bar, "raised"); bool raised = Vis(bar, "raised") && !Vis(bar, "bar");
            var cart = Put("VG_cart_axle"); ProxyProps.SetState(cart, "fixed"); bool fixedC = Vis(cart, "fixed") && !Vis(cart, "set");
            var garden = Put("VG_rf_garden"); bool bare = Vis(garden, "bare") && !Vis(garden, "grown"); ProxyProps.SetState(garden, "gifted"); bool grown = bare && Vis(garden, "grown") && !Vis(garden, "bare");
            var cage = Put("VG_prisoner_cart"); ProxyProps.SetState(cage, "freed"); bool freed = Vis(cage, "open") && !Vis(cage, "chain") && !Vis(cage, "leaf");
            var farm = ProxyProps.Place(root, "farm_settlement"); ProxyProps.SettleLook(farm, "burned");
            bool settleBurned = farm != null && farm.FindChildren("burnt", "", true, false).OfType<Node3D>().Any(n => n.Visible);
            var hay = ProxyProps.RoadScene(root, "storm_fire", Vector3.Zero); bool hayFire = hay != null && hay.FindChildren("fire", "", true, false).OfType<Node3D>().Any(n => n.Visible);
            s = $"places={places} scenes={scenes} house whole={whole} burning={burning} burnt={burnt} rebuilding={rebuild} idle={back}";
            s += $" tollRaised={raised} cartFixed={fixedC} gardenGrown={grown} cageFreed={freed} settleBurned={settleBurned} hayAlight={hayFire}";
            ok = places && scenes && whole && burning && burnt && rebuild && back && raised && fixedC && grown && freed && settleBurned && hayFire;
            root.QueueFree(); await Frames(1);
        }
        Check(ok, "vergeart the Verge places and road scenes build; a farmhouse burns, chars, gets scaffold and stands again; the toll bar lifts, the cart is mended, the warren garden grows, the cage opens; a burned settlement and the storm-fire hay show (when unpacked)", s, tag);
    }
}
