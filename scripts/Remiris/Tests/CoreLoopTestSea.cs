using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Levels;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 living world (12/04): the Azure Expanse's swimmers spawn in water, land animals on land; the sky whale
/// crosses ahead on a calm day, tells the quests thread once when seen, and climbs away when the weather turns. Tag: sea.</summary>
public partial class CoreLoopTest
{
    async Task SeaLifeTests()
    {
        var lv = Blockout.Build(this, "world", new Vector3(-64000f, 0f, -64000f), null, spawnFoes: false);
        await Frames(3);
        var k = (RegionKit)lv.Kit;
        k.FreezeFoes = true;
        Vector3 L(float x, float z) => k.Level.ToGlobal(new Vector3(x, 0f, z));
        Vector2 F(Vector3 g) { var l = k.Level.ToLocal(g); return new Vector2(l.X, l.Z); }

        // water: the sea past the coast is water, the Reach inland is not
        var sea = L(-800f, EdgeStorm.CoastZ + 70f);
        bool water = k.InWater(F(L(-800f, EdgeStorm.CoastZ + 300f))) && !k.InWater(F(L(1750f, -1600f)));
        // spawn spots behind the player (the level's back = +z, out to sea): a swimmer finds water, a deer finds no land
        var swim = k.SpawnSpotFor(sea, "luminous_koi");
        var land = k.SpawnSpotFor(sea, "red_deer");
        bool spots = swim is { } s && k.InWater(F(s)) && land == null;
        var inland = k.SpawnSpotFor(L(1750f, -1600f), "luminous_koi");
        bool dry = inland == null || k.InWater(F(inland.Value));
        // the ecology at the shore: whatever comes, swimmers are in water and the rest are not
        k.Feet = sea + Vector3.Up * 0.5f;
        string region = k.RegionAt(k.Level.ToLocal(sea));
        string picks = "";
        for (int i = 0; i < 20; i++) { var r = k.EcoTick(sea); picks += r?.creature ?? "-"; picks += " "; }
        var eco = k.Wilds.Where(w => w.Body != null && IsInstanceValid(w.Body) && w.Creature != "sky_whale").ToList();
        var tagsShore = k.SeaTags(k.Level.ToLocal(sea), System.Array.Empty<string>());
        var tagsDeep = k.SeaTags(new Vector3(-800f, 0f, EdgeStorm.CoastZ + 900f), System.Array.Empty<string>());
        var tagsIn = k.SeaTags(new Vector3(1750f, 0f, -1600f), System.Array.Empty<string>());
        bool tagged = tagsShore.Contains("Shallows") && tagsShore.Contains("shore") && !tagsShore.Contains("the Veils")
                      && tagsDeep.Contains("the Veils") && !tagsDeep.Contains("shore") && tagsIn.Length == 0;
        bool koi = eco.Any(w => RegionKit.IsSwimmer(w.Creature));
        bool placed = koi && eco.All(w => RegionKit.IsSwimmer(w.Creature) == k.InWater(F(w.Body.GlobalPosition)) || w.Creature == "heron");
        bool marked = eco.All(w => w.Body.HasMeta("creature") && w.Body.GetMeta("creature").AsString() == w.Creature);
        foreach (var w in k.Wilds.ToList()) { if (w.Body != null && IsInstanceValid(w.Body)) w.Body.QueueFree(); }
        k.Wilds.Clear();
        k.Whales.Clear();

        // the sky whale: by day, calm sky, no fight
        var keepW = Weather.Forced;
        int guard = 0;
        while (CityClock.Part != DayPart.Day && guard++ < 30) CityClock.Advance(60);
        Weather.Forced = WeatherKind.Storm;
        bool noStorm = !k.WhalePass(sea);
        Weather.Forced = WeatherKind.Clear;
        PacingDirector.Fight.Force(PacingDirector.Fight.Phase.Peak, 30f);
        bool noFight = !k.WhalePass(sea);
        PacingDirector.Fight.Force(PacingDirector.Fight.Phase.Calm, 30f);
        var keepSeen = RegionKit.FaunaSeen;
        int seen = 0; string what = "";
        RegionKit.FaunaSeen = (c, _) => { seen++; what = c; };
        bool came = k.WhalePass(sea) && k.Whales.Count == 1;
        bool one = !k.WhalePass(sea);   // one at a time
        var wb = came ? k.Whales[0].Body : null;
        bool high = wb != null && wb.GlobalPosition.Y - k.Level.GlobalPosition.Y >= RegionKit.WhaleHeight - 1f
                    && Flat2(wb.GlobalPosition - sea) <= RegionKit.WhaleSide;
        bool group = wb != null && wb.IsInGroup("wildlife") && wb.GetMeta("creature").AsString() == "sky_whale"
                     && k.Wilds.Any(w => w.Body == wb);
        var at0 = wb?.GlobalPosition ?? Vector3.Zero;
        for (int i = 0; i < 30; i++) k.SeaTick(0.1f, sea);
        bool glides = wb != null && IsInstanceValid(wb) && at0.DistanceTo(wb.GlobalPosition) > RegionKit.WhaleSpeed * 2.5f;
        for (int i = 0; i < 10; i++) k.SeaTick(0.1f, sea);
        bool told = seen == 1 && what == "sky_whale";
        // the weather turns: it climbs into the cloud and is gone
        Weather.Forced = WeatherKind.Rain;
        float y0 = wb != null && IsInstanceValid(wb) ? wb.GlobalPosition.Y : 0f;
        for (int i = 0; i < 20; i++) k.SeaTick(0.1f, sea);
        bool climbs = k.WhalesLeft == 1 && wb != null && IsInstanceValid(wb) && wb.GlobalPosition.Y > y0 + 5f;
        for (int i = 0; i < 400 && k.Whales.Count > 0; i++) k.SeaTick(0.25f, sea);
        await Frames(2);
        bool gone = k.Whales.Count == 0 && !k.Wilds.Any(w => w.Creature == "sky_whale");

        RegionKit.FaunaSeen = keepSeen;
        Weather.Forced = keepW;
        PacingDirector.Fight.Force(PacingDirector.Fight.Phase.Calm, 0.1f);
        k.Feet = null;
        lv.QueueFree(); await Frames(2);
        CityClock.Reset();
        Check(water && spots && dry && tagged && placed && marked,
            "sea life: the sea past the coast is water; a koi spawns on water behind the player and a deer finds no land out at sea; the shore reads as Shallows and shore, the open sea as the Veils; at the shore swimmers spawn and every swimmer comes in water and the land animals on land; every wild body carries its creature meta",
            $"water={water} spots={spots} ({swim}/{land}) dry={dry} tagged={tagged} koi={koi} placed={placed} marked={marked} region={region} picks={picks} spawned={string.Join(",", eco.Select(w => w.Creature).Distinct())}", "sea");
        Check(noStorm && noFight && came && one && high && group && glides && told && climbs && gone,
            "sea life: the sky whale comes only by day on a calm sky with no fight on, one at a time, high and ahead of the player; it is wildlife (group, creature meta), glides on, tells the quests thread once when seen, and climbs away and is gone when the rain comes",
            $"storm={noStorm} fight={noFight} came={came} one={one} high={high} group={group} glides={glides} told={told} ({seen} {what}) climbs={climbs} gone={gone}", "sea");
    }
}
