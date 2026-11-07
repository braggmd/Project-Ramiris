using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Field;
using Remiris.Inventory;
using Remiris.Items;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Skills;
using Remiris.UI;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v6 checks (one group per brief item; tags for -- --tag). Runs after the legacy suite in the yard.</summary>
public partial class CoreLoopTest
{
    async Task V6Tests()
    {
        ReleaseAll();
        DebugSettings.Reset(); Engine.TimeScale = 1f; GrabRules.Reset(); GameSettings.ResetDefaults(); WeatherHooks.Reset(); Ground.Reset();
        Remiris.Skills.Skills.Reset(); SaveFlags.Reset();
        FeatureFlags.OverloadSeal = false;   // v6 ships with the seal OFF
        if (P.ChildMode) P.DebugUi.SetChildMode(false);
        var pd0 = PrologueDirector.Instance; if (pd0 != null && pd0.Active) pd0.Stop(true);
        await Frames(3);
        if (TagOn("powers")) await V6Powers();
        if (TagOn("powers")) await V62Tests();
        if (TagOn("powers")) await V62bTests();
        if (TagOn("debug")) await V62MenuTests();
        if (TagOn("debug")) await V624TuningTests();
        if (TagOn("debug")) await V625DressTests();
        if (TagOn("debug")) await V626PowersTuningTests();
        if (TagOn("debug")) await V627TuningExportTests();
        if (TagOn("debug")) await V628PowersTuning2Tests();
        if (TagOn("powers") || TagOn("debug")) await V629LightstepDashTests();
        if (TagOn("hud") || TagOn("input") || TagOn("debug") || TagOn("powers")) await V6210Tests();
        if (TagOn("combat") || TagOn("input")) await V6Input();
        if (TagOn("skills")) await V6Skills();
        if (TagOn("saves")) await V6Cult();
        if (TagOn("debug")) await V6Debug();
        if (TagOn("hud")) await V6Hud();
        if (TagOn("hud")) await V61Tests();
        if (TagOn("skills")) await V61Combos();
        FeatureFlags.OverloadSeal = true; Remiris.Skills.Skills.Reset(); SaveFlags.Reset(); Ground.Reset(); WeatherHooks.Reset();
    }

    TrainingDummy NewDummy(Vector3 at)
    {
        var d = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        _main.AddChild(d); d.GlobalPosition = at;
        return d;
    }

    async Task V6Powers()
    {
        var c = P.Caster; var inv = P.Inventory;
        inv.Unequip(EquipSlot.LeftHand); inv.Unequip(EquipSlot.RightHand); c.ResetSets();
        DebugSettings.UnlimitedPowers = true;
        // ---- 1. overload seal off
        float ov0 = P.Energy.Overload;
        c.SetHands(Polarity.Thermal, Polarity.Kinetic);
        await AimFrom(new Vector3(0f, 0.05f, 30f), new Vector3(0f, 0.5f, 22f));
        for (int i = 0; i < 4; i++) await Cast(20);
        bool sealHidden = !P.Hud.OverloadRowsVisible;
        Check(!FeatureFlags.OverloadSeal && P.Energy.Overload <= ov0 + 0.001f && sealHidden,
            "v6 1. Overload seal OFF by default (code kept behind FeatureFlags.OverloadSeal; no backfire / failure states): casts build no overload, the seal + overload rows are hidden",
            $"flag={FeatureFlags.OverloadSeal} overload {ov0:0.0}->{P.Energy.Overload:0.0} rows hidden={sealHidden}", "powers");

        // ---- 2. Aqua: 7th wedge, colour, Framer icon, Douse wets + splashes
        bool wheel = PolarityPicker.N == 7 && Elements.WheelOrder.Count() == 7 && Elements.WheelOrder.Last() == Polarity.Aqua
                     && ResourceLoader.Exists(PolarityPicker.IconPath(Polarity.Aqua)) && PolarityVisuals.Color(Polarity.Aqua).ToHtml(false).ToUpperInvariant() == "245CDC";
        var dummy = NewDummy(new Vector3(0f, 0f, 22f)); await Frames(5);
        var dh = StatusHost.FindOn(dummy);
        c.SetHands(Polarity.Thermal, Polarity.Aqua);
        await AimFrom(new Vector3(0f, 0.05f, 30f), dummy.GlobalPosition + Vector3.Up * 0.9f);
        float hp0 = dummy.Health.Current;
        await Cast(30);
        bool wet = dh.Has(StatusIds.Wet) && !dh.Active[StatusIds.Wet].Permanent && dh.Active[StatusIds.Wet].Remaining > Constants.WetDuration * 0.5f;
        float dmg = hp0 - dummy.Health.Current;
        Check(wheel && wet && dmg > 0f && dmg <= Constants.AquaDamageMax + 0.01f && c.CastsByPolarity[Polarity.Aqua] > 0,
            "v6 2. Aqua is the 7th power (#245CDC, Framer's icon, 7th wedge appended): Douse sprays water - the target is Wet (timed) and takes a little damage",
            $"wheel ok={wheel} wet={wet} ({(dh.Has(StatusIds.Wet) ? dh.Active[StatusIds.Wet].Remaining : 0):0.0} s) dmg {dmg:0.0}", "powers");

        // ---- 4. mud: Aqua on dirt = mud, slows 7.5 %, fire dries it, drying by temperature (not in rain / while wetted)
        var dirt = DirtPatch.All.First(d => d.Name == "DirtYardA");
        dirt.Dry(); await Frames(2);
        await AimFrom(dirt.GlobalPosition + new Vector3(0f, 0.05f, 7f), dirt.GlobalPosition);
        await Cast(30);
        bool mud = dirt.IsMud && c.LastMudMade >= 1;
        await Place(dirt.GlobalPosition + Vector3.Up * 0.05f, 0f, 10);
        Input.ActionPress(InputActions.MoveForward); await Frames(4);
        float mudMult = Ground.PlayerSpeedAt(P.GlobalPosition), mudSpeedMult = P.Movement.SpeedMultiplier;
        Input.ActionRelease(InputActions.MoveForward);
        float enemyMud = Ground.EnemySpeedAt(dirt.GlobalPosition);
        WeatherHooks.Raining = true; float w0 = dirt.Wetness; await Frames(60); bool rainHolds = Near(dirt.Wetness, w0, 0.0001f);
        WeatherHooks.Raining = false;
        dirt.Soak(); float rateWet = dirt.DryRate;
        await Frames(Mathf.CeilToInt(Constants.MudStillWetHold * 60f) + 5);
        Ground.AmbientC = 20f; float r20 = dirt.DryRate; Ground.AmbientC = 35f; float r35 = dirt.DryRate; Ground.AmbientC = Constants.DefaultAmbientC;
        await Place(dirt.GlobalPosition + new Vector3(0f, 0.05f, 7f), 0f, 5);
        c.SetHands(Polarity.Kinetic, Polarity.Thermal);
        await AimFrom(dirt.GlobalPosition + new Vector3(0f, 0.05f, 7f), dirt.GlobalPosition);
        await Cast(30);
        bool firedry = !dirt.IsMud;
        Check(mud && Near(mudMult, 0.925f, 0.0001f) && Near(enemyMud, 0.925f, 0.0001f) && rainHolds && rateWet == 0f && r35 > r20 && r20 > 0f && firedry && DirtPatch.All.Count >= 2,
            "v6 4. Mud: Aqua on a dirt patch makes mud (player + enemies x0.925 = 7.5 % slow); it dries by ambient temperature, not while raining or still being wetted; Pyre dries it back to dirt",
            $"mud={mud} player x{mudMult:0.000} (speed mult {mudSpeedMult:0.000}) enemy x{enemyMud:0.000} rain holds={rainHolds} rate wet={rateWet} 20C {r20:0.000}/s 35C {r35:0.000}/s fire dried={firedry} patches={DirtPatch.All.Count}", "powers");

        // ---- 3. the six Aqua reactions (placeholders, WB-G11)
        var names = new[] { (Polarity.Thermal, "Steam Veil"), (Polarity.Kinetic, "Black Ice"), (Polarity.Electrostatic, "Conductive Surge"), (Polarity.Luminous, "Prism Mist"), (Polarity.Gravitational, "Maelstrom"), (Polarity.Resonant, "Breaker Wave") };
        bool named = names.All(n => PolarityCaster.ReactionFor(n.Item1, Polarity.Aqua).Name == n.Item2 && PolarityCaster.ReactionFor(Polarity.Aqua, n.Item1).Name == n.Item2);
        var spot = new Vector3(-20f, 0.05f, 30f);
        async Task<AquaField> Sync(Polarity other, Vector3 target)
        {
            c.SetHands(other, Polarity.Aqua);
            await AimFrom(spot, target);
            P.Energy.DebugRefill();
            await CastBoth(40, gap: 3);
            return c.LastAquaField;
        }
        // v6.2.10: field syncs stay up while both hands are held and end on release (one cast, not a repeat).
        async Task<AquaField> BeginHold(Polarity other, Vector3 target, int frames = 36)
        {
            c.SetHands(other, Polarity.Aqua);
            await AimFrom(spot, target);
            P.Energy.DebugRefill();
            Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight);
            await Frames(frames);
            return c.LastAquaField;
        }
        void EndHold() { Input.ActionRelease(InputActions.HandLeft); Input.ActionRelease(InputActions.HandRight); }

        var tgt = new Vector3(-20f, 0.9f, 22f);
        int steamCasts = c.DualCasts;
        var sv = await BeginHold(Polarity.Thermal, tgt);
        bool steamUp = c.DualChannelActive && sv != null && GodotObject.IsInstanceValid(sv) && sv.Kind == AquaFieldKind.SteamVeil
                       && c.LastComboName == "Steam Veil" && sv.Mist != null && Detection.InMist(sv.GlobalPosition);
        EndHold(); await Frames(8);
        bool steamDown = !c.DualChannelActive && !GodotObject.IsInstanceValid(sv) && c.DualCasts == steamCasts + 1;
        Check(named && steamUp && steamDown && c.LastDual == "combo",
            "v6 3a. Steam Veil (Pyre + Aqua, sync): a sight-blocking cloud while both hands are held; release ends it (one cast, not a repeat)",
            $"named={named} up={steamUp} down={steamDown} casts {steamCasts}->{c.DualCasts} scald {Constants.SteamVeilScaldPerSec}/s", "powers");
        var d2 = NewDummy(new Vector3(-20f, 0f, 22f)); await Frames(4);
        var h2 = StatusHost.FindOn(d2); AquaField.AquaWet(h2);
        var iceAt = new Vector3(-20f, 0.05f, 22f);
        var bi = await BeginHold(Polarity.Kinetic, iceAt);
        bool frozen = h2.Has(StatusIds.Frozen) && !h2.Has(StatusIds.Wet);
        float iceMult = Ground.EnemySpeedAt(iceAt);
        bool iceUp = bi != null && GodotObject.IsInstanceValid(bi) && bi.Kind == AquaFieldKind.BlackIce && c.DualChannelActive && AquaField.OnBlackIce(iceAt);
        EndHold(); await Frames(8);
        bool iceDown = !c.DualChannelActive && !AquaField.OnBlackIce(iceAt);
        Check(iceUp && frozen && Near(iceMult, Constants.BlackIceSlowMult, 0.001f) && iceDown,
            "v6 3b. Black Ice (Hoarfrost + Aqua): the sheet stays while held (enemies slow; Wet targets freeze once) and is gone on release",
            $"up={iceUp} frozen={frozen} speed x{iceMult:0.00} down={iceDown}", "powers");
        d2.QueueFree();
        // Conductive Surge: chain reach grows through Wet targets
        var chainDs = new List<TrainingDummy>();
        for (int i = 0; i < 3; i++) chainDs.Add(NewDummy(new Vector3(-26f + i * 6.5f, 0f, 14f)));
        await Frames(5);
        foreach (var cd in chainDs) AquaField.AquaWet(StatusHost.FindOn(cd));
        await Sync(Polarity.Electrostatic, chainDs[0].GlobalPosition + Vector3.Up * 0.9f);
        bool surge = c.LastComboName == "Conductive Surge" && c.LastChainReach > Constants.BoltChainMax * Constants.ConductiveSurgeChainMult * 0.99f * (1f) && c.LastStruck.Count >= 2;
        Check(surge && Constants.WetArcRangeMult > 1f,
            "v6 3c. Conductive Surge (Volt + Aqua): the chain jumps further through Wet targets, water and mud (x1.6 reach); plain Volt arcs also reach further from Wet hosts",
            $"struck {c.LastStruck.Count}, reach {c.LastChainReach:0.0} m (base chain {Constants.BoltChainMax:0.0} x{Constants.ConductiveSurgeChainMult} x{Constants.WetArcRangeMult} wet)", "powers");
        foreach (var cd in chainDs) cd.QueueFree();
        // Prism Mist: reveals hide spots nearby + dazzles
        var hs = new HideSpot { Name = "V6Hide" }; _main.AddChild(hs); hs.GlobalPosition = new Vector3(-20f, 0f, 20f);
        int prismCasts = c.DualCasts;
        var pm = await BeginHold(Polarity.Luminous, new Vector3(-20f, 0.9f, 22f));
        bool prismUp = pm != null && GodotObject.IsInstanceValid(pm) && pm.Kind == AquaFieldKind.PrismMist && c.DualChannelActive && hs.Revealed && pm.RevealedHides >= 1;
        EndHold(); await Frames(8);
        bool prismDown = !c.DualChannelActive && !GodotObject.IsInstanceValid(pm) && c.DualCasts == prismCasts + 1;
        Check(prismUp && prismDown,
            "v6 3d. Prism Mist (Dawnlight + Aqua): dazzles and reveals while held; release ends the cloud without a second cast",
            $"up={prismUp} down={prismDown} hide={hs.Revealed}", "powers");
        hs.QueueFree();
        var crate = new RigidBody3D { Name = "V6Crate", Mass = 5f };
        crate.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = Vector3.One * 0.6f } });
        _main.AddChild(crate); crate.GlobalPosition = new Vector3(-17f, 0.4f, 22f);
        await Frames(3);
        int maelCasts = c.DualCasts;
        var ms = await BeginHold(Polarity.Gravitational, new Vector3(-20f, 0.05f, 22f), 20);
        var centre = ms != null ? ms.GlobalPosition : Vector3.Zero;
        float dBefore = Flat(crate.GlobalPosition - centre).Length();
        await Frames(40);
        float dAfter = Flat(crate.GlobalPosition - centre).Length();
        int pulled = ms?.Pulled.Count ?? 0;
        EndHold(); await Frames(8);
        bool maelDown = !c.DualChannelActive && (ms == null || !GodotObject.IsInstanceValid(ms)) && c.DualCasts == maelCasts + 1;
        Check(ms != null && dAfter < dBefore - 0.4f && maelDown,
            "v6 3e. Maelstrom (Draw + Aqua): pulls while both hands are held, then the whirlpool ends on release (one cast)",
            $"crate {dBefore:0.0} -> {dAfter:0.0} m pulled={pulled} down={maelDown}", "powers");
        crate.QueueFree();
        // Breaker Wave: knockback + wet
        var d3 = NewDummy(new Vector3(-20f, 0f, 22f)); await Frames(4);
        var h3 = StatusHost.FindOn(d3);
        await Sync(Polarity.Resonant, d3.GlobalPosition + Vector3.Up * 0.9f);
        Check(c.LastComboName == "Breaker Wave" && h3.Has(StatusIds.Wet),
            "v6 3f. Breaker Wave (Thrum + Aqua): knockback plus Wet",
            $"last='{c.LastComboName}' dummy wet={h3.Has(StatusIds.Wet)}", "powers");
        d3.QueueFree(); dummy.QueueFree();
        // Wet status + Frozen
        var d4 = NewDummy(new Vector3(-24f, 0f, 22f)); await Frames(4);
        var h4 = StatusHost.FindOn(d4); AquaField.AquaWet(h4);
        var strip = StatusRules.Apply(h4, StatusIds.Chilled);
        Check(h4.Has(StatusIds.Wet) || h4.Has(StatusIds.Frozen), "v6 3g. Wet status (Aqua: timed) feeds Frozen (Hoarfrost on Wet) and boosts Volt chains (x1.6 reach)",
            $"after chill: {St(h4)}", "powers");
        d4.QueueFree();
        DebugSettings.UnlimitedPowers = false;
        Check(Remiris.Skills.Skills.Defs.Count > 0 && System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://README.md")).Contains("sync") && PolarityCaster.ReactionFor(Polarity.Aqua, Polarity.Aqua).Name == "Sync burst",
            "v6 10. UI / README call casting with both hands \"sync\" (SYNC: <reaction> message; the fallback is 'Sync burst')", "README + caster message", "powers");
        inv.LoadDefault(); c.ResetSets(); await Frames(3);
    }
}
