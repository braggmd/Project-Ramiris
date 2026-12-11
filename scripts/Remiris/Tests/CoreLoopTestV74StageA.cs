using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V74StageA()
    {
        var c = P.Caster;
        DebugSettings.UnlimitedPowers = true;
        c.AbortCast();
        ReleaseAll();
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        if (P.Embodied.Active) P.Embodied.Deactivate();
        c.SetHands(Polarity.Electrostatic, Polarity.Electrostatic);
        P.Energy.DebugRefill();

        var origin = new Vector3(120f, 0.05f, 40f);
        var metal = MakeProp("HoldMetal", origin + new Vector3(0f, 0.45f, 3.2f), 6f, MaterialKind.Metal, 0.35f);
        metal.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.5f, 0.5f, 0.5f) } });
        Magnetic.Mark(metal);
        metal.Freeze = true;
        await Frames(3);
        await AimFrom(origin, metal.GlobalPosition + Vector3.Up * 0.2f);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        int guard = 0;
        while (c.CapturedCount < 1 && guard++ < 280) await Frames(1);
        await Frames(4);
        var held = metal.GlobalPosition;
        await Frames(12);
        Vector3 Local(Vector3 world) => P.GlobalTransform.AffineInverse() * world;
        float stand = Constants.CapsuleRadius + 0.35f + Constants.VoltHoldGap;
        float flat = new Vector2(metal.GlobalPosition.X - P.GlobalPosition.X, metal.GlobalPosition.Z - P.GlobalPosition.Z).Length();
        bool steady = Local(held).DistanceTo(Local(metal.GlobalPosition)) < 0.08f;
        bool outside = flat > stand - 0.05f;
        bool ball = metal.GetNodeOrNull<MeshInstance3D>("RailBall") != null;
        var box = metal.GetChildren().OfType<MeshInstance3D>().FirstOrDefault(m => m.Name != "RailBall");
        bool compressed = ball && box != null && !box.Visible;
        P.Movement.Teleport(P.GlobalPosition + new Vector3(0f, 2f, 0f), 0f);
        await Frames(3);
        float followed = new Vector2(metal.GlobalPosition.X - P.GlobalPosition.X, metal.GlobalPosition.Z - P.GlobalPosition.Z).Length();
        bool rides = followed > stand - 0.05f && Mathf.Abs(metal.GlobalPosition.Y - (P.GlobalPosition.Y + 1.15f)) < 0.35f;
        int heldCount = c.CapturedCount;
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        c.ReleaseShoulder();
        await Frames(2);
        Check(heldCount == 1 && steady && outside && compressed && rides,
            "v7.4 Magnet metal floats beside the player, outside the capsule, as a compressed rail ball",
            $"count={heldCount} flat={flat:0.00} stand={stand:0.00} steady={steady} ball={ball} box={box?.Visible} ride={followed:0.00}", "powers");
        if (GodotObject.IsInstanceValid(metal)) metal.QueueFree();

        var late = MakeDummy("VoltLate", origin + new Vector3(0f, 0f, 20f), 40f);
        late.Freeze = true;
        var wood = MakeProp("VoltWood", origin + new Vector3(2.5f, 0.4f, 8f), 6f, MaterialKind.Timber, 0.3f);
        wood.AddChild(new HealthComponent { Name = "HealthComponent", MaxHealth = 40f });
        var scrap = MakeProp("VoltScrap", origin + new Vector3(-2.5f, 0.4f, 8f), 6f, MaterialKind.Metal, 0.3f);
        scrap.AddChild(new HealthComponent { Name = "HealthComponent", MaxHealth = 40f });
        await Frames(3);
        await AimFrom(origin, late.GlobalPosition + Vector3.Up * 0.9f);
        float lateHp = late.Health.Current;
        Input.ActionPress(InputActions.HandRight);
        int arm = 0;
        while (c.ChargeFor(Hand.Right) < 0.4f && arm++ < 200) await Frames(1);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(8);
        bool early = Mathf.IsEqualApprox(late.Health.Current, lateHp, 0.05f);
        await Frames(18);
        bool arrived = late.Health.Current < lateHp - 1f;
        await AimFrom(origin, wood.GlobalPosition + Vector3.Up * 0.2f);
        float woodHp = wood.GetNode<HealthComponent>("HealthComponent").Current;
        Input.ActionPress(InputActions.HandRight);
        arm = 0;
        while (c.ChargeFor(Hand.Right) < 0.4f && arm++ < 200) await Frames(1);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(20);
        var woodHealth = wood.GetNode<HealthComponent>("HealthComponent");
        bool woodSafe = Mathf.IsEqualApprox(woodHealth.Current, woodHp, 0.05f);
        await AimFrom(origin, scrap.GlobalPosition + Vector3.Up * 0.2f);
        var scrapHealth = scrap.GetNode<HealthComponent>("HealthComponent");
        float scrapHp = scrapHealth.Current;
        Input.ActionPress(InputActions.HandRight);
        arm = 0;
        while (c.ChargeFor(Hand.Right) < 0.4f && arm++ < 200) await Frames(1);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(20);
        bool scrapHit = scrapHealth.Current < scrapHp - 1f;
        Check(early && arrived && woodSafe && scrapHit,
            "v7.4 Arc flash damage waits for the ball. Living and metal are hit. Plain wood is not",
            $"early={early} arrived={lateHp - late.Health.Current:0.0} wood={woodHp - woodHealth.Current:0.0} scrap={scrapHp - scrapHealth.Current:0.0}", "powers");
        late.QueueFree();
        wood.QueueFree();
        scrap.QueueFree();

        bool shares = Mathf.IsEqualApprox(LiveTuning.PyreDirectShare, 0.40f, 0.001f)
                      && Mathf.IsEqualApprox(LiveTuning.PyreBurnShare, 0.60f, 0.001f)
                      && LiveTuning.BurnMaxStacks == 3
                      && Mathf.IsEqualApprox(LiveTuning.CharredCooldown, 4f, 0.001f)
                      && LiveTuning.Has("pyre.direct_share") && LiveTuning.Has("pyre.scorch_ratio") && LiveTuning.Has("volt.hold_gap");
        var burner = MakeDummy("StageBurner", origin + new Vector3(6f, 0f, 4f), 40f);
        burner.Freeze = true;
        await Frames(2);
        var burnHost = StatusHost.FindOn(burner);
        burnHost.Material = MaterialKind.Timber;
        burnHost.Apply(StatusIds.HeatWrite, 4);
        burnHost.Apply(StatusIds.HeatWrite, 2);
        await Frames(2);
        string LabelText(Node body) => string.Join(" | ", body.GetChildren().OfType<Label3D>().Select(l => l.Text.Replace("\n", " / ")));
        string burnText = LabelText(burner);
        bool stacks = burnHost.Stacks(StatusIds.Burn) == 3 && burnText.Contains("Burning \u00d73");
        float beforeTick = burner.Health.Current;
        await Frames(70);
        bool ticked = burner.Health.Current < beforeTick - 0.4f && burnHost.BurnTicks > 0;
        LiveTuning.Set("pyre.burn_duration", 0.2f, "test");
        LiveTuning.Set("pyre.charred_cooldown", 0.4f, "test");
        burnHost.ClearAll();
        burnHost.Apply(StatusIds.HeatWrite, 4);
        bool lit = burnHost.Has(StatusIds.Burn);
        bool charred = false;
        for (int i = 0; i < 30 && !charred; i++)
        {
            await Frames(1);
            charred = burnHost.Has(StatusIds.Charred) && !burnHost.Has(StatusIds.Burn);
        }
        burnHost.Apply(StatusIds.HeatWrite, 4);
        bool blocked = charred && burnHost.Has(StatusIds.Heated) && !burnHost.Has(StatusIds.Burn);
        bool cooled = false;
        for (int i = 0; i < 40 && !cooled; i++)
        {
            await Frames(1);
            cooled = !burnHost.Has(StatusIds.Charred);
        }
        burnHost.Apply(StatusIds.HeatWrite, 4);
        bool reignite = cooled && burnHost.Has(StatusIds.Burn);

        LiveTuning.Set("pyre.burn_duration", Constants.BurnDuration, "test");
        var stone = MakeDummy("StageStone", origin + new Vector3(-6f, 0f, 4f), 40f);
        stone.Freeze = true;
        var post = MakeDummy("StagePost", origin + new Vector3(-6f, 0f, 7f), 40f);
        post.Freeze = true;
        await Frames(2);
        var stoneHost = StatusHost.FindOn(stone);
        var postHost = StatusHost.FindOn(post);
        stoneHost.Material = MaterialKind.Stone;
        postHost.Material = MaterialKind.Metal;
        for (int i = 0; i < 3; i++)
        {
            stoneHost.Apply(StatusIds.HeatWrite, 1);
            postHost.Apply(StatusIds.HeatWrite, 1);
        }
        await Frames(2);
        string stoneText = LabelText(stone);
        bool stoneSafe = !MaterialProfiles.Get(MaterialKind.Stone).Flammable && !MaterialProfiles.Get(MaterialKind.Metal).Flammable
                         && stoneHost.Has(StatusIds.Scorch) && stoneHost.Stacks(StatusIds.Scorch) == 3
                         && !stoneHost.Has(StatusIds.Burn) && !postHost.Has(StatusIds.Burn)
                         && postHost.Has(StatusIds.Scorch)
                         && stoneText.Contains("Scorched \u00d73");
        float stoneHp = stone.Health.Current;
        await Frames(70);
        bool scorched = stone.Health.Current < stoneHp - 0.4f && stoneHost.ScorchTicks > 0;

        var wet = MakeDummy("StageWet", origin + new Vector3(6f, 0f, 8f), 40f);
        wet.Freeze = true;
        await Frames(2);
        var wetHost = StatusHost.FindOn(wet);
        wetHost.Material = MaterialKind.Timber;
        wetHost.Apply(StatusIds.Wet);
        wetHost.Apply(StatusIds.HeatWrite, 2);
        bool steamed = wetHost.Has(StatusIds.Steam) && !wetHost.Has(StatusIds.Burn) && !wetHost.Has(StatusIds.Scorch);

        var ally = MakeDummy("StageAlly", origin + new Vector3(0f, 0f, 8f), 40f);
        ally.AddToGroup("ally");
        ally.Freeze = true;
        await Frames(2);
        var allyHost = StatusHost.FindOn(ally);
        allyHost.Material = MaterialKind.Timber;
        allyHost.Apply(StatusIds.HeatWrite, 4);
        float allyHp = ally.Health.Current;
        await Frames(70);
        // Playtest 12/10 (Oriid): a burning ally takes burn damage too, at the friendly-fire share.
        bool spared = allyHost.IsAlly && ally.Health.Current < allyHp - 0.5f;

        LiveTuning.ResetToDefaults("test");
        c.AbortCast();
        ReleaseAll();
        DebugSettings.UnlimitedPowers = false;
        Check(stacks && ticked && lit && blocked && reignite && stoneSafe && scorched && steamed && spared && shares,
            "v7.4 Charred is a 4 s cooldown, non-flammables take Scorch, burn stacks to 3, and a burning ally takes burn damage",
            $"stacks={stacks} tick={ticked} lit={lit} charred={charred} blocked={blocked} again={reignite} now={string.Join(",", burnHost.Active.Keys)} stone={stoneSafe} scorch={scorched} steam={steamed} spared={spared} shares={shares}", "powers");
        foreach (var n in new Node[] { burner, stone, post, wet, ally })
            if (GodotObject.IsInstanceValid(n)) n.QueueFree();
    }
}
