using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 playtest 12/03 combat items: status names, label pile-up, the Hulk's tell. Tag: labels.</summary>
public partial class CoreLoopTest
{
    async Task LabelTests()
    {
        ReleaseAll();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 10);

        bool names = StatusHost.DisplayName("smolder") == "Smouldering" && StatusHost.DisplayName("burn") == "Burning" && StatusHost.DisplayName("detuned") == "Detuned";
        var e = EnemyAI.Spawn(_main, "cultist", home + new Vector3(0f, 0f, -5f), 0f);
        e.Freeze_(true);
        await Frames(3);
        e.Host.Apply(StatusIds.Burn, 2);
        await Frames(2);
        string text = string.Join(" | ", e.FindChildren("*", "Label3D", true, false).OfType<Label3D>().Select(l => l.Text));
        bool above = e.Host.LabelHeight >= e.Def.Height + 0.6f;
        Check(names && text.Contains("Burning ×2") && !text.Contains("burn") && above,
            "labels Status labels use the names from status.json and sit above the posture bar",
            $"names={names} text=\"{text}\" h={e.Host.LabelHeight:0.00}", "labels");

        int m0 = Remiris.Feedback.DamageNumber.Merged;
        var a = Remiris.Feedback.DamageNumber.SpawnText(_main, e.GlobalPosition + Vector3.Up * 2.5f, "SYNC: Splash", Colors.White);
        var b = Remiris.Feedback.DamageNumber.SpawnText(_main, e.GlobalPosition + Vector3.Up * 2.5f, "SYNC: Splash", Colors.White);
        var c = Remiris.Feedback.DamageNumber.SpawnText(_main, e.GlobalPosition + Vector3.Up * 2.5f, "WARD BROKEN", Colors.White);
        await Frames(1);
        bool merged = a != null && a == b && Remiris.Feedback.DamageNumber.Merged == m0 + 1 && c != null && c.GlobalPosition.Y > a.GlobalPosition.Y + 0.2f;
        Check(merged, "labels The same floating word on one body is drawn once, and a second word stacks above it",
            $"same={a == b} merged={Remiris.Feedback.DamageNumber.Merged - m0} stackDy={(c != null && a != null ? c.GlobalPosition.Y - a.GlobalPosition.Y : 0f):0.00}", "labels");
        e.QueueFree();

        var h = EnemyAI.Spawn(_main, "thrall_hulk", home + new Vector3(0f, 0f, -6f), 0f);
        await Frames(3);
        h.Freeze_(true);
        int t0 = h.TellsShown;
        h.Enter(AiState.Windup);
        await Frames(3);
        Check(h.TellsShown > t0, "labels The Hulk shows a tell when it winds up", $"tells={h.TellsShown - t0}", "labels");
        h.QueueFree();
        await Frames(2);
    }
}
