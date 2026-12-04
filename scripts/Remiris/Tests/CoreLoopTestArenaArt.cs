using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Art;

namespace Remiris.Tests;

/// <summary>v9 boss arenas (DRAFT, art thread 12/04): each priest and Cassius has an assembled arena that starts at rest, and its
/// pieces show the fight's phase states. Tag: arenaart.</summary>
public partial class CoreLoopTest
{
    async Task ArenaArtTests()
    {
        const string tag = "arenaart";
        ReleaseAll();
        var bosses = new[] { "hunt_almoner", "hunt_shepherd", "hunt_mender", "hunt_reader", "hunt_chandler", "archon_cassius" };
        bool all = bosses.All(b => ProxyProps.Arenas.ContainsKey(b) && FileAccess.FileExists($"res://data/bosses/{b}.json"));
        Check(all, "arenaart the five priests and Cassius each have an arena", $"mapped={bosses.Count(ProxyProps.Arenas.ContainsKey)}/6", tag);

        bool built = true, phases = true; string bs = "no proxy set", ps = "no proxy set";
        if (ProxyArt.On && ProxyArt.Has("pieces/AR_almoner_arena.glb"))
        {
            var root = new Node3D(); _main.AddChild(root);
            var miss = bosses.Where(b => ProxyProps.Arena(root, b) == null).ToList(); await Frames(1);
            var alm = root.GetChildren().OfType<Node3D>().First();
            bool rest = alm.FindChildren("overturned", "", true, false).All(n => !((Node3D)n).Visible) && alm.FindChildren("lifted", "", true, false).All(n => !((Node3D)n).Visible);
            built = miss.Count == 0 && rest; bs = $"missing=[{string.Join(", ", miss)}] atRest={rest}";
            // phase states on a few pieces: a hostage freed, the mains surge, the seal pulls, Cassius's living fingers lit
            var host = alm.FindChild("AR_alm_hostage_*", true, false) as Node3D;
            ProxyProps.SetState(host, "freed"); bool freed = host.FindChild("figure", true, false) is Node3D f && !f.Visible;
            var cas = root.GetChildren().OfType<Node3D>().Last();
            var door = cas.FindChild("AR_cas_door_seal_*", true, false) as Node3D; ProxyProps.SetState(door, "pulling");
            bool pull = door.FindChild("floodline", true, false) is Node3D fl && fl.Visible;
            int lit = ProxyProps.PriestLight(cas, "almoner", true);
            var lamp = ProxyArt.Make("pieces/AR_chd_mains_lamp.glb"); root.AddChild(lamp); ProxyProps.Rest(lamp); ProxyProps.SetState(lamp, "surging");
            bool surge = lamp.FindChild("surge", true, false) is Node3D sg && sg.Visible && lamp.FindChild("lamp", true, false) is Node3D lp && !lp.Visible;
            phases = freed && pull && lit == 1 && surge; ps = $"freed={freed} sealPull={pull} almonerLights={lit} surge={surge}";
            root.QueueFree(); await Frames(1);
        }
        // combat's named stand-ins (BossArenaChemistry): each box name has a piece, the box keeps its Breakable and collision
        bool swap = Boxes(); string ws = "no proxy set";
        if (ProxyArt.On && ProxyArt.Has("pieces/AR_wade_shield_row.glb"))
        {
            var holder = new Node3D(); _main.AddChild(holder);
            foreach (var (n, sz) in new[] { ("ShieldRow", new Vector3(0.4f, 2f, 2.6f)), ("Pillar", new Vector3(1.6f, 5f, 1.6f)), ("CrystalMain", new Vector3(1f, 2.4f, 1f)) })
            { var b = new CsgBox3D { Name = n, Size = sz, UseCollision = true }; b.AddChild(new Node { Name = "Breakable" }); holder.AddChild(b); }
            int got = ProxyProps.SwapBoxes(holder, "archon_cassius"); await Frames(1);
            var row = holder.GetNode<CsgBox3D>("ShieldRow"); var look = row.GetNode<Node3D>("PropLook");
            bool kept = row.GetNodeOrNull("Breakable") != null && row.UseCollision && row.Layers == 0;
            bool turned = Mathf.Abs(look.Basis.X.Z) > 0.01f;   // the long shield row runs along the box's long Z side
            ProxyProps.SetState(row, "broken"); bool broke = look.FindChild("broken", true, false) is Node3D bk && bk.Visible && look.FindChild("row", true, false) is Node3D rw && !rw.Visible;
            var main = holder.GetNode<CsgBox3D>("CrystalMain"); ProxyProps.SetState(main, "dark");
            bool dark = main.GetNode<Node3D>("PropLook").FindChild("lamp", true, false) is Node3D lp && !lp.Visible;
            swap = got == 3 && kept && turned && broke && dark; ws = $"swapped={got}/3 keptBreakable={kept} turned={turned} broken={broke} mainsDark={dark}";
            holder.QueueFree(); await Frames(1);
        }
        else ws = $"names={swap}";
        Check(swap, "arenaart combat's named stand-in boxes (Pillar, ShieldRow, Mains...) swap to arena pieces and keep their Breakable", ws, tag);
        // story's props (12/04): the beats' exits and last images
        bool story = true; string ss = "no proxy set";
        if (ProxyArt.On && ProxyArt.Has("pieces/AR_rdr_written_door.glb"))
        {
            var r2 = new Node3D(); _main.AddChild(r2);
            Node3D Put(string id) { var x = ProxyArt.Make($"pieces/{id}.glb"); r2.AddChild(x); ProxyProps.Rest(x); return x; }
            bool Vis(Node3D x, string n) => x.FindChild(n, true, false) is Node3D d && d.Visible;
            var door = Put("AR_rdr_written_door"); ProxyProps.SetState(door, "opening"); bool opened = Vis(door, "swung") && Vis(door, "glow") && !Vis(door, "leaf");
            var lec = Put("AR_rdr_lectern"); ProxyProps.SetState(lec, "kicked"); bool kicked = Vis(lec, "kicked") && !Vis(lec, "stand");
            var sw = Put("AR_chd_mains_switch"); ProxyProps.SetState(sw, "pulled"); bool pulled = Vis(sw, "pulled") && !Vis(sw, "lever");
            var vat = Put("AR_mnd_vat"); ProxyProps.SetState(vat, "draining"); bool drain = Vis(vat, "drain") && !Vis(vat, "sludge");
            var yard = Put("AR_cas_overtime_yard"); bool restGrey = !Vis(yard, "grey"); ProxyProps.SetState(yard, "greying"); bool grey = restGrey && Vis(yard, "grey");
            ProxyProps.SetState(sw, "idle"); bool back = Vis(sw, "lever") && !Vis(sw, "pulled");
            story = opened && kicked && pulled && drain && grey && back && ProxyProps.Arenas.ContainsKey("archon_cassius_overtime");
            ss = $"doorOpens={opened} lecternKicked={kicked} mainsPulled={pulled} tankDrains={drain} yardGreys={grey} switchBack={back}";
            r2.QueueFree(); await Frames(1);
        }
        Check(story, "arenaart the story beats' props: the written door opens, the lectern is kicked over, the mains are pulled, a tank drains, the Overtime yard greys", ss, tag);
        // the Celestial (12/04): three tiers, the stopped sky's perches and held things, the sin motes, the crater's tower and rider
        bool cel = new[] { "celestial_tier1", "celestial_tier2", "celestial_tier3" }.All(ProxyProps.Arenas.ContainsKey) && ProxyProps.SkyPiece("perch", 1) == "CE_perch_cloud"; string cs = $"tiers={cel}";
        if (ProxyArt.On && ProxyArt.Has("pieces/CE_sin_mote_fold.glb"))
        {
            var r3 = new Node3D(); _main.AddChild(r3);
            bool tiers = new[] { "tier1", "tier2", "tier3" }.All(t => ProxyProps.Arena(r3, "celestial_" + t) != null);
            var perch = ProxyProps.SkyProp(r3, "perch", new Vector3(12, 0, 0), 0); var bolt = ProxyProps.SkyProp(r3, "bolt", new Vector3(0, 14, 18), 0);
            ProxyProps.SetState(bolt, "thrown"); bool thrown = bolt.FindChild("held", true, false) is Node3D h && !h.Visible;
            var mote = new MeshInstance3D { Name = "SinMote_fold", Mesh = new SphereMesh() }; r3.AddChild(mote);
            var ml = ProxyProps.DressMote(mote); ProxyProps.SetState(mote, "cancel");
            bool motes = ml != null && mote.Layers == 0 && ml.FindChild("cancel", true, false) is Node3D c && c.Visible;
            var tw = new CsgBox3D { Name = "Watchtower", Size = new Vector3(3, 9, 3) }; tw.AddChild(new Node { Name = "Breakable" }); r3.AddChild(tw);
            var tl = ProxyProps.SwapBox(tw, "celestial"); ProxyProps.SetState(tw, "fell");
            bool tower = tl != null && tl.FindChild("broken", true, false) is Node3D bk && bk.Visible && tl.FindChild("tower", true, false) is Node3D tt && !tt.Visible;
            cel = cel && tiers && perch != null && thrown && motes && tower; cs = $"tiers={tiers} perch={perch != null} boltThrown={thrown} moteCancel={motes} crackedTowerFell={tower}";
            r3.QueueFree(); await Frames(1);
        }
        Check(cel, "arenaart the Celestial: three tier places, the stopped sky's perches and held bolt, a sin mote dressed and cancelled, the Reach tower falls", cs, tag);
        Check(built, "arenaart each arena builds at rest, every alternate phase state hidden (when the proxy set is unpacked)", bs, tag);
        Check(phases, "arenaart arena pieces show the fight's phases: a hostage freed, the seal door pulling, the almoner's brazier lit, the mains surging (when unpacked)", ps, tag);
    }

    static bool Boxes() => new[] { "Pillar", "ShieldRow", "ReliefTable", "Awning", "Cauldron", "Bale", "SludgeTank", "Shelf", "CrystalMain", "Watchtower" }.All(ProxyProps.Boxes.ContainsKey);
}
