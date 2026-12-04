using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Art;

namespace Remiris.Tests;

/// <summary>v9 Azure Expanse coast (DRAFT, art thread 12/04): Saltmouth, the Reefborn stilt village and a cliff cove for the sea
/// quests, and the coast props' states. Tag: coastart.</summary>
public partial class CoreLoopTest
{
    async Task CoastArtTests()
    {
        const string tag = "coastart";
        ReleaseAll();
        bool map = ProxyProps.For("w_light") == "AZ_lighthouse" && ProxyProps.For("koi_marker_3") == "AZ_koi_buoy" && ProxyProps.Places.ContainsKey("w_saltmouth") && ProxyProps.Places.ContainsKey("reefborn_village");
        Check(map, "coastart the world's coast sites and sea-quest props have pieces (Saltmouth's light, the reef, Koi markers, the stilt village)", $"map={map}", tag);
        bool ok = true; string s = "no proxy set";
        if (ProxyArt.On && ProxyArt.Has("pieces/AZ_saltmouth.glb"))
        {
            var root = new Node3D(); _main.AddChild(root);
            bool places = new[] { "w_saltmouth", "reefborn_village", "cliff_cove" }.All(id => ProxyProps.Place(root, id) != null);
            Node3D Put(string id) { var x = ProxyArt.Make($"pieces/{id}.glb"); root.AddChild(x); ProxyProps.Rest(x); return x; }
            bool Vis(Node3D x, string n) => x.FindChild(n, true, false) is Node3D d && d.Visible;
            var coral = Put("AZ_coral_head"); bool closed = !Vis(coral, "glow"); ProxyProps.SetState(coral, "bloom"); bool bloom = closed && Vis(coral, "glow");
            var light = Put("AZ_lighthouse"); ProxyProps.SetState(light, "unlit"); bool dark = !Vis(light, "flame"); ProxyProps.SetState(light, "lit"); bool lit = dark && Vis(light, "flame");
            var wh = Put("AZ_warehouse"); ProxyProps.SetState(wh, "open"); bool open = Vis(wh, "open") && !Vis(wh, "leaf");
            var rb = Put("AZ_reef_break"); ProxyProps.SetState(rb, "slick"); bool sl = Vis(rb, "slick"); ProxyProps.SetState(rb, "clean"); bool clean = sl && !Vis(rb, "slick");
            var hull = Put("AZ_drowned_hull"); ProxyProps.SetState(hull, "singing"); bool sing = Vis(hull, "glow");
            bool fleet = ProxyProps.Place(root, "drowned_fleet") != null && ProxyProps.For("enc_az_reef_sludge_dumper_boat") == "AZ_dumper_boat";
            s = $"places={places} blooms={bloom} lightDarkThenLit={lit} warehouseOpens={open}";
            ok = places && bloom && lit && open && clean && sing && fleet; s += $" slickThenClean={clean} fleetSinging={sing} fleet={fleet}";
            root.QueueFree(); await Frames(1);
        }
        Check(ok, "coastart the coast places build, the reef blooms at dusk, Saltmouth's light goes out and relights, a warehouse opens; the reef break slicks and clears, the drowned fleet sings (when unpacked)", s, tag);
    }
}
