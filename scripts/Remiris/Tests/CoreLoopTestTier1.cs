using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Feedback;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Tier 1 pairs on the existing status table, plus the lamp and water hooks.</summary>
public partial class CoreLoopTest
{
    async System.Threading.Tasks.Task Tier1Tests()
    {
        var body = new Node3D { Name = "Tier1Body" };
        _main.AddChild(body);
        body.GlobalPosition = new Vector3(30f, 1f, -20f);
        var host = new StatusHost { Name = "Host", Material = MaterialKind.Timber, Organic = true };
        body.AddChild(host);
        var other = new Node3D { Name = "Tier1Other" };
        _main.AddChild(other);
        other.GlobalPosition = body.GlobalPosition + new Vector3(2f, 0f, 0f);
        var host2 = new StatusHost { Name = "Host2", Material = MaterialKind.Timber, Organic = true };
        other.AddChild(host2);
        await Frames(1);

        host.Apply(StatusIds.Burn);
        var douseResult = host.Apply(StatusIds.Wet);
        bool putOut = douseResult.Note.Contains("doused") && host.Has(StatusIds.Wet) && !host.Has(StatusIds.Burn);

        host.ClearAll();
        host.Apply(StatusIds.Charged, StatusRules.Lookup(StatusIds.Charged).MaxStacks);
        var chargeWet = host.Apply(StatusIds.Wet);
        float stunLeft = host.Active.TryGetValue(StatusIds.Stunned, out var stun) ? stun.Remaining : 0f;
        bool stunned = !chargeWet.Note.Contains("doused") && host.Has(StatusIds.Stunned) && !host.Has(StatusIds.Charged)
                       && host.Has(StatusIds.Wet) && stunLeft >= 1.4f && stunLeft <= 1.6f;

        host.ClearAll(); host2.ClearAll();
        host.Apply(StatusIds.Wet);
        host2.Apply(StatusIds.Wet);
        int before = host2.Stacks(StatusIds.Charged);
        host.Apply(StatusIds.Charged);
        bool conducted = host.Has(StatusIds.Charged) && host.Has(StatusIds.Wet) && host2.Stacks(StatusIds.Charged) == before + 1;

        host.ClearAll();
        host.Apply(StatusIds.Burn);
        host.Apply(StatusIds.Charged);
        bool noFirePair = host.Has(StatusIds.Burn) && host.Has(StatusIds.Charged);

        host.ClearAll();
        host.Apply(StatusIds.Frozen);
        float lightHit = FieldChemistry.ShatterFrozen(host, 5f);
        bool lightKeeps = lightHit == 0f && host.Has(StatusIds.Frozen);
        float heavy = FeedbackCatalog.HeavyHitDamage;
        float extra = FieldChemistry.ShatterFrozen(host, heavy);
        bool shattered = lightKeeps && !host.Has(StatusIds.Frozen) && extra > 0f && Mathf.IsEqualApprox(FieldChemistry.LastPosture, 2f, 0.01f);

        host.ClearAll();
        host.Apply(StatusIds.Charged, 2);
        float shock = FieldChemistry.ShockTaken(host, 10f);
        bool shockUp = shock > 10f;

        host.ClearAll();
        host.Apply(StatusIds.Frozen);
        bool wind = Mathf.IsEqualApprox(FieldChemistry.WindupMult(host), 1.5f, 0.01f)
                    && Mathf.IsEqualApprox(FieldChemistry.MoveMult(host), 0.5f, 0.01f);
        bool asBuilt = Constants.BurnMaxStacks == 3 && Mathf.IsEqualApprox(Constants.BurnDuration, 8f, 0.01f)
                       && Mathf.IsEqualApprox(Constants.BurnDamagePerSecond, 5f, 0.01f)
                       && Mathf.IsEqualApprox(Constants.ScorchRatio, 0.5f, 0.01f)
                       && Mathf.IsEqualApprox(Constants.CharredCooldown, 4f, 0.01f)
                       && Constants.ChargeMaxStacks == 3 && Mathf.IsEqualApprox(Constants.ChargedDuration, 12f, 0.01f)
                       && Mathf.IsEqualApprox(Constants.FrozenDuration, 6f, 0.01f);

        var water = new WaterPatch { Name = "TestWater", Radius = 3f };
        _main.AddChild(water);
        water.GlobalPosition = new Vector3(12f, 0f, 24f);
        var ice = FieldChemistry.FreezeWater(_main, water.GlobalPosition, null);
        bool iced = ice != null && ice.Kind == AquaFieldKind.BlackIce && Mathf.IsEqualApprox(ice.Radius, Constants.BlackIceRadius, 0.01f)
                    && Ground.PlayerSpeedAt(water.GlobalPosition) >= 0.99f
                    && Ground.EnemySpeedAt(water.GlobalPosition) < 0.99f;
        host2.ClearAll();
        host2.Apply(StatusIds.Wet);
        other.GlobalPosition = water.GlobalPosition;
        int chargedIn = FieldChemistry.ChargePuddle(water.GlobalPosition);
        bool puddle = chargedIn >= 1 && host2.Has(StatusIds.Charged);

        var head = new MeshInstance3D();
        var light = new OmniLight3D();
        _main.AddChild(head); _main.AddChild(light);
        head.GlobalPosition = water.GlobalPosition + new Vector3(6f, 3f, 0f);
        light.GlobalPosition = head.GlobalPosition;
        var lamp = new BreakableLamp { Name = "Breakable", LampName = "Tier1", Head = head, Light = light };
        head.AddChild(lamp);
        lamp.Setup(LampKind.Gas);
        await Frames(1);
        float lit = light.Visible ? 1f : 0f;
        FieldChemistry.AquaLamp(lamp, null);
        float dark = light.Visible ? 1f : 0f;
        bool lampDark = lamp.Doused && lamp.State != LampState.Shattered && !light.Visible && dark < lit;
        int fuses = 0;
        FieldChemistry.FuseFired += _ => fuses++;
        FieldChemistry.PyreLamp(lamp, null);
        bool relit = !lamp.Doused && light.Visible;
        for (int i = 0; i < 200 && fuses == 0; i++) await Frames(1);
        bool fuse = relit && fuses == 1;
        var child = P;
        bool wasChild = child.ChildMode;
        child.DebugUi?.SetChildMode(true);
        FieldChemistry.AquaLamp(lamp, child);
        bool childSkipped = lamp.State != LampState.Shattered && light.Visible;
        if (!wasChild) child.DebugUi?.SetChildMode(false);

        bool caps = FieldChemistry.VfxCap == 12 && FieldChemistry.SteamCap == 4
                    && Mathf.IsEqualApprox(LiveTuning.Get("status.wet_open_s"), 20f, 0.01f)
                    && Mathf.IsEqualApprox(LiveTuning.Get("morale.step"), 0f, 0.01f);

        Check(putOut && stunned && conducted && noFirePair && shattered && shockUp && wind && asBuilt,
            "Tier 1 pairs: wet puts out burn, a full charge meeting wet stuns, wet conducts, frozen shatters on a heavy hit, and burn stays 8 s / 5 dps / 3 stacks",
            $"douse={putOut} stun={stunned} conduct={conducted} burn+charge={noFirePair} shatter={shattered} shock={shock:0.0} wind={wind} built={asBuilt}");
        Check(iced && puddle && lampDark && fuse && childSkipped && caps,
            "Aqua darkens a lit lamp without breaking it, Pyre relights a 3 s fuse, Hoarfrost ices water, and Voltarc charges a wet host in the puddle",
            $"ice={iced} puddle={puddle} lamp={lampDark} fuse={fuse} child={childSkipped} caps={caps}");

        body.QueueFree(); other.QueueFree(); water.QueueFree(); if (ice != null) ice.QueueFree(); head.QueueFree(); light.QueueFree();
        await Frames(2);
    }
}
