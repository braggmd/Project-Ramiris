using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9.0 M5 (OPTION): the King's Trials and Awakening steps for Pyre, Hoarfrost, Volt, Aqua and Thrum. Tag: levels.</summary>
public partial class CoreLoopTest
{
    async Task FiveSidesTests(Vector3 origin)
    {
        StoryFlags.ClearPrefix("power."); StoryFlags.ClearPrefix("labyrinth."); StoryFlags.ClearPrefix("carried.");
        foreach (var p in new[] { "pyre", "hoarfrost", "volt", "aqua", "thrum" }) StoryFlags.Set("carried." + p);
        Vector3 At(FiveSides f, string id) => f.Pieces.First(x => x.Id == id).At;

        // ---- 16. the five Trials and Awakenings
        // Pyre: only the last lamp; the Kept Room
        var py = Blockout.Build(this, "pyre", origin, null, spawnFoes: false);
        await Frames(3);
        var ps = (FiveSides)py.Sides;
        ps.Feet = ps.T(0, 1f);
        bool pyStart = ps.StartTrial();
        ps.Hit(Polarity.Thermal, At(ps, "cellar_lamp_0"));
        bool roof = ps.Resets == 1 && !StoryFlags.Has("labyrinth.pyre.trial");
        ps.Hit(Polarity.Thermal, At(ps, $"cellar_lamp_{ps.LampCount - 1}"));
        ps.BeastDown();
        bool pyTrial = StoryFlags.Has("labyrinth.pyre.trial") && StoryFlags.Has("campaign.grammar.trial.pyre");
        ps.EnterStep();
        ps.Hit(Polarity.Thermal, At(ps, "kept_thing"));
        bool burnt = ps.StepResets == 1;
        ps.Feet = ps.S(0, FiveSides.L - 1f); ps.Step(0.1f);
        bool pyStep = StoryFlags.Has("labyrinth.pyre.own_step");
        py.QueueFree(); await Frames(2);

        // Hoarfrost: two in step on the bridge; the Promise Bridge
        var hf = Blockout.Build(this, "hoarfrost", origin, null, spawnFoes: false);
        await Frames(3);
        var hs = (FiveSides)hf.Sides;
        hs.Feet = hs.T(0, 1f); hs.StartTrial();
        hs.HasPartner = () => true;
        for (float z = 1f; z < 20f; z += 3f) { hs.Feet = hs.T(0, z); hs.Step(0.2f); }   // running: 15 m/s
        bool cracked = hs.Resets >= 1;
        hs.Feet = hs.T(0, 1f);
        for (float z = 1f; z <= FiveSides.L - 4f; z += 0.5f) { hs.Feet = hs.T(0, z); hs.Step(0.25f); }   // walking: 2 m/s
        for (int i = 0; i < 20 && !hs.PartnerOver; i++) hs.Step(0.25f);
        hs.BeastDown();
        bool hfTrial = StoryFlags.Has("labyrinth.hoarfrost.trial");
        hs.EnterStep();
        hs.Feet = hs.S(0, FiveSides.L - 3f); hs.Step(0.1f, true);
        bool reached = hs.ReachedThem && hs.HoldingHand;
        hs.Feet = hs.S(0, 20f); hs.Step(0.1f, false);
        bool letGo = hs.StepResets == 1 && !hs.ReachedThem;
        hs.Feet = hs.S(0, FiveSides.L - 3f); hs.Step(0.1f, true);
        for (float z = FiveSides.L - 3f; z >= 3f; z -= 2f) { hs.Feet = hs.S(0, z); hs.Step(0.1f, true); }
        bool hfStep = StoryFlags.Has("labyrinth.hoarfrost.own_step");
        hf.QueueFree(); await Frames(2);

        // Volt: the line in order with no rest; the Long Line
        var vt = Blockout.Build(this, "volt", origin, null, spawnFoes: false);
        await Frames(3);
        var vs = (FiveSides)vt.Sides;
        vs.Feet = vs.T(0, 1f); vs.StartTrial();
        vs.Hit(Polarity.Electrostatic, At(vs, "line_switch_0"));
        vs.Step(LevelTuning.LineRest + 0.5f);
        bool dropped = vs.LineClosed == 0 && vs.Resets == 1;
        vs.Hit(Polarity.Electrostatic, At(vs, "line_switch_1"));
        bool order = vs.LineClosed == 0;
        for (int i = 0; i < vs.LineSwitches; i++) { vs.Hit(Polarity.Electrostatic, At(vs, $"line_switch_{i}")); vs.Step(1f); }
        vs.BeastDown();
        bool vTrial = StoryFlags.Has("labyrinth.volt.trial");
        vs.EnterStep();
        vs.Hit(Polarity.Electrostatic, vs.S(0, 1f)); vs.Step(0.1f);
        bool live = vs.LineLive;
        vs.Feet = vs.S(0, 10f); vs.Step(LevelTuning.HoldWindow + 0.5f);
        bool cold = !vs.LineLive && vs.StepResets == 1;
        vs.Feet = vs.S(0, 1f);
        for (float z = 1f; z <= FiveSides.L - 1f; z += 2f) { vs.Feet = vs.S(0, z); vs.Hit(Polarity.Electrostatic, vs.S(0, z)); vs.Step(0.1f); }
        bool vStep = StoryFlags.Has("labyrinth.volt.own_step");
        vt.QueueFree(); await Frames(2);

        // Aqua: heal everything, the beast too; the Wounded Tide
        var aq = Blockout.Build(this, "aqua", origin, null, spawnFoes: false);
        await Frames(3);
        var qs = (FiveSides)aq.Sides;
        qs.Feet = qs.T(0, 1f); qs.StartTrial();
        qs.BeastDown();
        bool killed = qs.Resets == 1 && !StoryFlags.Has("labyrinth.aqua.trial");
        for (int i = 0; i < LevelTuning.PoolWounded; i++)
            for (int c = 0; c < 3; c++) qs.Hit(Polarity.Aqua, At(qs, $"pool_wounded_{i}"));
        bool notYet = !StoryFlags.Has("labyrinth.aqua.trial") && qs.Healed == LevelTuning.PoolWounded;
        qs.BeastHealed();
        bool aTrial = StoryFlags.Has("labyrinth.aqua.trial");
        qs.EnterStep();
        qs.Hit(Polarity.Aqua, At(qs, "tide_0")); qs.Hit(Polarity.Kinetic, At(qs, "tide_0"));
        bool opened = qs.StepResets == 1;
        for (int i = 0; i < LevelTuning.TideWounded; i++)
            for (int c = 0; c < 3; c++) qs.Hit(Polarity.Aqua, At(qs, $"tide_{i}"));
        bool aStep = StoryFlags.Has("labyrinth.aqua.own_step");
        aq.QueueFree(); await Frames(2);

        // Thrum: the Twelfth Door takes a tier and gives it back; the Thirteenth Door
        StoryFlags.Set("power.volt");
        var th = Blockout.Build(this, "thrum", origin, null, spawnFoes: false);
        await Frames(3);
        var ts = (FiveSides)th.Sides;
        ts.Feet = ts.T(0, 1f); ts.StartTrial();
        bool nope = !ts.GiveTier("pyre");
        bool gave = ts.GiveTier("volt") && WorldState.GetInt("thrum.weak.electrostatic") == 1;
        ts.BeastDown();
        ts.Feet = ts.T(0, FiveSides.L - 2f); ts.Step(0.1f);
        bool tTrial = StoryFlags.Has("labyrinth.thrum.trial") && WorldState.GetInt("thrum.weak.electrostatic") == 0;
        ts.EnterStep();
        ts.Feet = ts.S(0, FiveSides.L - 2f); ts.Step(0.1f);
        bool barred = !StoryFlags.Has("labyrinth.thrum.own_step");
        ts.LeaveIt(); ts.Step(0.1f);
        bool tStep = StoryFlags.Has("labyrinth.thrum.own_step") && WorldState.Get("step.thrum.left") == "";
        th.QueueFree(); await Frames(2);
        StoryFlags.ClearPrefix("power."); StoryFlags.ClearPrefix("labyrinth."); StoryFlags.ClearPrefix("carried."); StoryFlags.ClearPrefix("campaign.grammar");
        StoryFlags.Clear("hoar_guide_thawed"); WorldState.Set("trial.thrum.given", "");

        Check(pyStart && roof && pyTrial && burnt && pyStep && cracked && hfTrial && reached && letGo && hfStep && dropped && order && vTrial && live && cold && vStep
              && killed && notYet && aTrial && opened && aStep && nope && gave && tTrial && barred && tStep,
            "levels (five sides): Pyre's Store Below fails on any lamp but the last and the Kept Room resets if the thing is burned; Hoarfrost's bridge cracks when you outrun your partner and the Promise Bridge melts if you let go; Volt's line drops after a rest and closes only in order, the Long Line goes cold if Volt stops; Aqua's pool fails if the beast is killed and passes when everything (the beast too) is healed, a blow reopens the Tide's wounds; Thrum's Twelfth Door takes a held power's tier and gives it back, the Thirteenth Door bars the way until the thing is left",
            $"pyre={pyStart}/{roof}/{pyTrial}/{burnt}/{pyStep} hoar={cracked}/{hfTrial}/{reached}/{letGo}/{hfStep} volt={dropped}/{order}/{vTrial}/{live}/{cold}/{vStep} aqua={killed}/{notYet}/{aTrial}/{opened}/{aStep} thrum={nope}/{gave}/{tTrial}/{barred}/{tStep}", "levels");

    }

    async Task HoarfrostPolishTests(Vector3 origin)
    {
        // ---- 17. Hoarfrost polish: the warm trench and the lantern hand
        var hoar = Blockout.Build(this, "hoarfrost", origin, null, spawnFoes: false);
        await Frames(3);
        var kit = (HoarfrostKit)hoar.Kit;
        var was = P.GlobalPosition;
        hoar.Player = P;
        var r3 = hoar.Data.RoomById("hoar_r3");
        var trench = kit.Trenches.FirstOrDefault();
        P.TeleportTo(hoar.World(r3, new Vector3(0, 0.2f, 11.5f)), 0f);
        await Frames(1);
        float hp = P.Health.Current;
        kit.Step(0.05f);
        bool pushed = trench != null && kit.WarmPushes == 1 && hoar.ToLocal(P.GlobalPosition).Z < hoar.ToLocal(hoar.World(r3, new Vector3(0, 0, 10f))).Z && P.Health.Current <= hp;
        var lip = kit.Lips.First(l => l.Warm && l.Room.Id == "hoar_r3");
        lip.Host.Apply(StatusIds.Chilled); kit.Step(0.05f);
        var bridge = kit.Bridges.Last();
        bool half = Mathf.IsEqualApprox(bridge.Left + 0.05f, kit.BridgeSeconds * 0.5f, 0.11f);
        P.TeleportTo(bridge.Body.GlobalPosition + Vector3.Up * 0.3f, 0f);
        await Frames(1);
        kit.Step(0.05f);
        bool safe = kit.WarmPushes == 1;
        kit.Step(kit.BridgeSeconds);
        bool melted = !kit.OnBridge(P.GlobalPosition) && kit.WarmPushes >= 1;
        // 12/31: it pushes back every time, and burns no more often than every WarmBurnRest seconds
        bool god = P.Health.GodMode; P.Health.GodMode = false; P.Health.SetCurrent(P.Health.MaxHealth);
        P.TeleportTo(hoar.World(r3, new Vector3(0, 0.2f, 5f)), 0f); await Frames(1); kit.Step(LevelTuning.WarmBurnRest + 0.1f);
        int push0 = kit.WarmPushes; float whole = P.Health.Current;
        for (int i = 0; i < 3; i++) { P.TeleportTo(hoar.World(r3, new Vector3(0, 0.2f, 11.5f)), 0f); await Frames(1); kit.Step(0.05f); }
        float burnt = whole - P.Health.Current; P.Health.GodMode = god;
        Check(kit.WarmPushes >= push0 + 3 && burnt > 0f && burnt <= LevelTuning.WarmBurn + 0.01f, "levels The warm trench pushes back every time and burns once", $"pushes={kit.WarmPushes - push0} burnt={burnt:0.0}", "levels");
        P.Health.SetCurrent(P.Health.MaxHealth);
        // the lantern hand
        var c = P.Caster;
        bool before = c.HandCanCast(c.SecondaryHand), primary = c.HandCanCast(c.PrimaryHand);
        P.TeleportTo(kit.Lantern.GlobalPosition + Vector3.Back * 0.8f, 0f);
        await Frames(1);
        bool took = kit.ToggleLantern();
        bool busy = !c.HandCanCast(kit.LanternHand) && kit.LanternHand == c.SecondaryHand && c.HandCanCast(c.PrimaryHand) == primary;
        // hang it on the hook, take it back
        P.TeleportTo(kit.Hook.GlobalPosition + Vector3.Back * 0.5f, 0f);
        await Frames(1);
        kit.ToggleLantern();
        bool hung = StoryFlags.Has("hoar_lantern_hung") && c.HandCanCast(c.SecondaryHand) == before;
        kit.ToggleLantern();
        bool back = !StoryFlags.Has("hoar_lantern_hung") && kit.Carrying && !c.HandCanCast(kit.LanternHand);
        hoar.QueueFree(); await Frames(2);
        bool freed = c.HandCanCast(c.SecondaryHand) == before;
        P.TeleportTo(was, 0f);
        StoryFlags.ClearPrefix("hoar_");
        Check(pushed && half && safe && melted && took && busy && hung && back && freed,
            "levels (Hoarfrost polish): r3's warm trench pushes the player back with a minor burn unless an ice bridge is under them, and a bridge over it lasts half as long; the lantern takes the secondary hand (it cannot cast, the primary still can), hanging it on the r4 hook frees the hand and taking it back clears the hung flag; leaving the level gives the hand back",
            $"trench={trench != null}/{pushed}/{half}/{safe}/{melted} lantern={took}/{busy}/{hung}/{back}/{freed}", "levels");
    }
}
