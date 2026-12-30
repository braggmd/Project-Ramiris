using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.City;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Plan phase 2, job 12 (12/10): Lucendra switched on in the open world. Tag: cityon.</summary>
public partial class CoreLoopTest
{
    async Task CityOnTests()
    {
        if (P == null) return;
        ReleaseAll();
        var flags0 = StoryFlags.All.ToList(); var home = P.GlobalPosition; bool child0 = P.ChildMode;
        if (child0) P.SetChildMode(false);
        var origin = new Vector3(3000f, 100f, 3000f);
        CityClock.Reset(); CityClock.Advance(5 * 60);   // mid-morning: people are out

        // ---- quiet (tests' default, as --no-city): no city life comes up
        CitySwitch.Quiet = true;
        var quiet = Blockout.Build(this, "world", origin, P, spawnFoes: false);
        await Frames(3);
        var qk = (RegionKit)quiet.Kit;
        qk.FreezeFoes = true;
        P.TeleportTo(qk.CityDistricts["lumen_ring"] + new Vector3(6f, 1f, 6f), 0f);
        for (int i = 0; i < 3; i++) { qk.Step(0.5f); await Frame(); }
        bool stayedQuiet = qk.CityLifeNow == null;
        quiet.QueueFree(); await Frames(3);

        // ---- on: the city life follows the player's district; the street director runs
        CitySwitch.Quiet = false;
        var lv = Blockout.Build(this, "world", origin, P, spawnFoes: false);
        await Frames(3);
        var k = (RegionKit)lv.Kit;
        k.FreezeFoes = true;
        // this level has no plaza on it: stand in the dais and the two fountains, where the plaza has them
        foreach (var (x, z, r) in new[] { (0f, 0f, 7.6f), (19.5f, 2.5f, 4.6f), (-19.5f, 2.5f, 4.6f) })
        {
            var b = new StaticBody3D(); b.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = r, Height = 3f } });
            lv.AddChild(b); b.GlobalPosition = k.CityDistricts["lumen_ring"] + new Vector3(x, 1.5f, z);
        }
        await Frames(2);
        P.TeleportTo(k.CityDistricts["lumen_ring"] + new Vector3(3f, 1f, 12f), 0f);
        for (int i = 0; i < 3; i++) { k.Step(0.5f); await Frame(); }
        bool on = k.CityLifeNow != null && k.CityLifeNow.District?.DistrictId == "lumen_ring" && StreetDirector.Instance != null;
        await Frames(40);
        int crowd = (k.CityLifeNow?.District?.PassersOut ?? 0) + (k.CityLifeNow?.District?.RegularsOut ?? 0);
        // the director thinks once every DirectorTickSeconds: give it one full slice here
        StreetDirector.Instance?.Step(Remiris.Shared.Constants.DirectorTickSeconds + 0.1f, P.GlobalPosition);
        string why = StreetDirector.Instance?.Why ?? "none";
        // 12/30: the crowd walks the plaza as it stands: round the fountains, the dais and the stalls, on its ground
        var dl = k.CityLifeNow?.District; var c0 = k.CityDistricts["lumen_ring"];
        for (int i = 0; i < 400 && dl != null && !(dl.Grid.Ready && dl.PassersOut > 3); i++) await Frame();
        float reads = 0f, inside = 0f, off = 0f, moved0 = 0f; var was = dl?.PasserSpots.ToList();
        for (int i = 0; i < 300 && dl != null; i++)
        {
            await Frame();
            if (i % 10 != 0) continue;
            foreach (var p in dl.PasserSpots)
            {
                reads++;
                var q = (p - c0) with { Y = 0f };
                if (q.Length() < 7.4f || (q - new Vector3(19.5f, 0f, 2.5f)).Length() < 4.4f || (q - new Vector3(-19.5f, 0f, 2.5f)).Length() < 4.4f) inside++;
                if (Mathf.Abs(p.Y - c0.Y) > 1.4f) off++;
            }
        }
        if (dl != null && was != null) moved0 = dl.PasserSpots.Zip(was).Count(z => z.First.DistanceTo(z.Second) > 2f);
        Check(dl != null && dl.Grid.Ready && dl.Grid.Open > 800 && reads > 60 && inside == 0f && off == 0f && moved0 >= 3 && dl.Crowd.ReadyKinds > 4,
            "city street: the crowd finds its own way about the plaza, round the fountains and the dais", $"open={dl?.Grid.Open} reads={reads} inside={inside} offGround={off} walked={moved0} out={dl?.PassersOut} kinds={dl?.Crowd?.ReadyKinds}", "cityon");
        P.TeleportTo(k.CityDistricts["warrenrow"] + new Vector3(4f, 1f, 4f), 0f);
        for (int i = 0; i < 4; i++) { k.Step(0.6f); await Frame(); }
        bool moved = k.CityLifeNow?.District?.DistrictId == "warrenrow" && k.CityDistrictNow == "warrenrow";
        Check(stayedQuiet && on && crowd > 0 && why != "off" && moved,
            "city switched on: in Lucendra the street life (passers-by, regulars, the crowd alarm, street events) runs in the district the player stands in and moves with them; the pacing director's street moments run; quiet when switched off",
            $"quiet={stayedQuiet} on={on} crowd={crowd} director='{why}' moved={moved} ({k.CityDistrictNow})", "cityon");

        // ---- shops: a stall opens the district's merchant counter; a forge opens the Smith
        k.OpenShop("warrenrow", "stall");
        await Frames(2);
        var mp = P.PauseUi?.MerchantUi;
        bool counter = mp != null && mp.IsOpen && mp.District == "warrenrow";
        mp?.Close(); await Frames(2);
        k.OpenShop("lumen_ring", "forge");
        await Frames(2);
        bool smith = k.CitySmith != null && k.CitySmith.IsOpen;
        k.CitySmith?.Close(); await Frames(2);
        // and a real shop door does it through Use
        var stall = k.Shops.FirstOrDefault(s => s.Kind == "stall");
        bool door = false;
        if (stall != null)
        {
            k.Feet = stall.At; k.Step(0.1f, true); k.Step(0.1f, false); k.Feet = null;
            await Frames(2);
            door = k.LastShop == stall.District + "/stall" && P.PauseUi?.MerchantUi?.IsOpen == true;
            P.PauseUi?.MerchantUi?.Close(); await Frames(2);
        }
        Check(counter && smith && door,
            "city switched on: a district's stall, bakery or tavern door opens that district's merchant counter; its forge opens the Smith",
            $"counter={counter} smith={smith} door={door} ({k.LastShop})", "cityon");

        // ---- dialogue round 9 (12/13): a dealt street event is a playable moment: its speaker steps up ahead of the
        // player, walking up plays the written talk, and the moment goes once heard (or when the player walks away)
        CityData.Ensure();
        var ev = CityData.Events.FirstOrDefault(e => e.Place == "warrenrow" && Dialogue.Load(e.Talk, new System.Collections.Generic.List<string>()) != null)
                 ?? CityData.Events.First(e => Dialogue.Load(e.Talk, new System.Collections.Generic.List<string>()) != null);
        StoryFlags.Clear("scene." + ev.Talk);
        k.StreetMoment(ev);
        var ms = k.StreetMomentSpot;
        bool ahead = ms != null && ms.Talk == ev.Talk && (ms.At with { Y = 0f }).DistanceTo(P.GlobalPosition with { Y = 0f }) < 6f && ms.Body != null;
        string momentWho = ms?.Speaker ?? "";
        string momentTalk = "";
        if (ms != null)
        {
            k.Feet = ms.At; await Frames(3);
            momentTalk = k.Talk.Running ? k.Talk.Id : "";
            if (k.Talk.Running) k.Talk.Through();
            await Frames(2);
            k.Feet = null;
            for (int i = 0; i < 3; i++) { k.Step(0.5f); await Frame(); }
        }
        bool gone = k.StreetMomentSpot == null && k.StreetMomentHeard == ev.Talk;
        // walking away lets an unheard moment go
        k.StreetMoment(ev);
        var ms2 = k.StreetMomentSpot;
        if (ms2 != null) { P.TeleportTo(ms2.At + new Vector3(80f, 0f, 0f), 0f); for (int i = 0; i < 3; i++) { k.Step(0.5f); await Frame(); } }
        bool walkedOff = ms2 != null && k.StreetMomentSpot == null;
        Check(ahead && momentTalk == ev.Talk && gone && walkedOff,
            "street events (12/13): a dealt street event is a playable moment: its speaker steps up a few paces ahead, walking up plays the written talk, and the moment goes once heard or when the player walks away",
            $"event={ev.Id} ahead={ahead} who='{momentWho}' played={momentTalk} gone={gone} walkedOff={walkedOff}", "cityon");

        // ---- the Warrenrow rooftop run stands in Warrenrow on a clear lane
        var run = k.CityRun;
        bool inWarren = run != null && k.CityDistrictOf(run.StartAt) == "warrenrow";
        bool clear = false;
        if (run != null)
        {
            var space = run.GetWorld3D().DirectSpaceState;
            var q = PhysicsRayQueryParameters3D.Create(run.StartAt + Vector3.Up * 1f, run.GateAt(0) + Vector3.Up * 1f);
            clear = run.Data.Gates.Count > 0;
            var hit = space.IntersectRay(q);
            clear &= hit.Count == 0 || (hit["collider"].AsGodotObject() as Node) is { } hn && (hn == run || run.IsAncestorOf(hn));
        }
        Check(inWarren && clear,
            "city switched on: the Warrenrow roofs run stands in Warrenrow, its course on a lane no house crosses",
            $"run={run != null} inWarren={inWarren} clear={clear} at={run?.StartAt}", "cityon");

        lv.QueueFree(); await Frames(3);
        // the director outlives the level if the kit hung it elsewhere: later tests attach their own
        if (StreetDirector.Instance != null && IsInstanceValid(StreetDirector.Instance)) { StreetDirector.Instance.QueueFree(); await Frames(2); }
        CitySwitch.Quiet = true;
        CityClock.Reset();
        StoryFlags.Load(flags0);
        if (child0) P.SetChildMode(true);
        P.TeleportTo(home, 0f);
        ReleaseAll();
    }
}
