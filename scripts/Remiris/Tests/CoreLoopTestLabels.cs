using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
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

        // playtest r2: an unblockable boss move with no peril kind (the Cinder rush) shows the perilous tell; the ordinary
        // tell has a dark band outside its white rim so it holds over yellow floors
        var cd = Remiris.Story.BossData.Load("keeper_cinder_warden", new System.Collections.Generic.List<string>());
        var wb = EnemyAI.Spawn(_main, cd.Body, home + new Vector3(0f, 0f, -5f), 0f);
        await Frames(3);
        wb.Freeze_(true);
        P.CombatOverride = () => true;
        var wm = Remiris.Story.BossRunner.Attach(wb, cd, P, _ => true).Moves;
        wm.Calm(999f);
        await Frames(2);
        wm.DebugStart("cinder_rush");
        await Frames(6);
        bool perilTell = wm.Current?.Unblockable == true && wb.PerilTellShown && wb.TellColourNow == CombatAssists.Perilous;
        for (int i = 0; i < 300 && wm.Now != Remiris.Story.BossMoves.Step.Idle; i++) await Frame();
        // playtest r3: the boss body's own brain can sit in a stale Windup; while a boss move holds it, no ordinary "!" ring shows
        int staleT0 = wb.TellsShown;
        wb.Freeze_(true);   // as during a boss move
        wb.Enter(AiState.Windup);
        await Frames(4);
        bool noStale = wb.TellsShown == staleT0;
        Check(noStale, "labels A boss-driven body shows only its boss move's tell, never a stale ordinary ring while a move holds it",
            $"tells={wb.TellsShown - staleT0} state={wb.State} frozen={wb.FrozenByDirector} tot={wb.BossTellTotal:0.00} left={wb.BossTellLeft:0.00} now={wm.Now}", "labels");
        var o = EnemyAI.Spawn(_main, "cultist", home + new Vector3(3f, 0f, -5f), 0f);
        await Frames(3);
        o.Freeze_(true);
        o.Target = P; o.ForceMoveId = "slash"; o.Enter(AiState.Windup);
        await Frames(3);
        bool band = o.TellEdgeScaleNow > o.TellRimScale && o.TellRimScale > o.TellRingScale && !o.PerilTellShown;
        Check(perilTell && band, "labels An unblockable boss move shows the perilous tell, and the ordinary tell has a dark band outside its white rim",
            $"unblockable={wm.Current?.Unblockable} peril={wb.PerilTellShown} band={band} ({o.TellRingScale:0.00}/{o.TellRimScale:0.00}/{o.TellEdgeScaleNow:0.00})", "labels");
        P.CombatOverride = null;
        wb.QueueFree(); o.QueueFree();
        await Frames(2);
    }
}
