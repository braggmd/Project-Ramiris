using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>12/31, the Cult's scaffold (Levels/CultScaffold.cs, Story/CampaignScaffold.cs). Tag: scaffold.</summary>
public partial class CoreLoopTest
{
    async Task ScaffoldTests()
    {
        const string tag = "scaffold"; float st = CultScaffold.Step;
        ReleaseAll(); float off = 0f; var told = new List<string>();
        async Task<CultScaffold> Up(int cleared = 0)
        {
            told.Clear(); off += 300f; var r = CultScaffold.Raise(_main, new Vector3(-49000f - off, 600f, -9000f), P); r.Tell = told.Add;
            await Frames(6); P.ClearCrouch(); P.Health.Heal(999f); P.TeleportTo(r.W(new(0f, 0.06f, 14.6f)), 0f); await Frames(4); r.Begin(cleared); await Frames(20); return r;
        }
        async Task Gone(CultScaffold r) { foreach (var f in r.Foes) if (IsInstanceValid(f.E)) f.E.QueueFree(); r.QueueFree(); await Frames(3); }
        async Task<bool> Until(float s, System.Func<bool> done) { for (int i = 0; i < 60 * s && !done(); i++) { P.Health.Heal(999f); await Frames(1); } return done(); }
        void Stand(CultScaffold r, Vector3 at) => P.TeleportTo(r.W(at + Vector3.Up * 0.06f), 0f);

        {   // ---- each level minds its own
            var r = await Up(); bool calm = r.Foes.All(f => !f.Awake) && r.Foes.Count == 8; Stand(r, new(0f, 0f, 6f)); await Frames(4); bool floor = r.Foes.Any(f => f.Level == 0 && f.Awake) && r.Foes.Where(f => f.Level > 0).All(f => !f.Awake); Stand(r, new(0f, st, -10f)); await Frames(4); bool first = r.Foes.First(f => f.Level == 1).Awake && r.Foes.Where(f => f.Level == 2).All(f => !f.Awake);
            Check(calm && floor && first, "scaffold: each level minds its own until the player is on it", $"calm={calm} floor={floor} first={first}", tag); await Gone(r);
        }
        {   // ---- the first deck: the thralls under it, the Warden on it, and the slope it leaves
            var r = await Up(); var w = r.Foes.First(f => f.Level == 1); float hp = w.E.Health.Current; int under = r.Foes.Count(f => f.Level == 0 && r.Decks[0].Holds(r.L(f.E))); Stand(r, r.Decks[0].Lash + new Vector3(-0.8f, 0f, 0.8f)); r.DebugUse = true; await Frames(4);
            bool fell = r.Decks[0].Down && r.Crushed == under && under == 2 && r.Slid == 1; bool hurt = w.E.Health.Current < hp * 0.75f && r.LevelOf(r.L(w.E)) == 0; r.DebugClear(); await Until(1f, () => false); Stand(r, new(2f, 0f, 0.4f)); Input.ActionPress(InputActions.MoveForward); bool climbs = await Until(6f, () => r.L(P).Z < -9.5f && r.L(P).Y > st - 0.2f); Input.ActionRelease(InputActions.MoveForward);
            Check(fell && hurt, "scaffold deck: cut the lashing and whoever is under it is crushed, whoever is on it comes down", $"fell={fell} crushed={r.Crushed}/{under} slid={r.Slid} hurt={hurt}", tag); Check(climbs, "scaffold deck: the fallen deck is a slope up to the ledge", $"at={r.L(P).Snapped(0.1f)}", tag); await Gone(r);
        }
        {   // ---- on foot: both stairs; the second deck by Draw
            var r = await Up(2); foreach (var f in r.Foes) f.E.QueueFree(); Stand(r, new(-9f, 0f, 1.6f)); Input.ActionPress(InputActions.MoveForward); bool one = await Until(6f, () => r.L(P).Z < -9.6f && r.L(P).Y > st - 0.2f); Input.ActionRelease(InputActions.MoveForward); P.TeleportTo(r.W(new(-6f, st + 0.06f, -11.2f)), -Mathf.Pi / 2f); await Frames(3); Input.ActionPress(InputActions.MoveForward); bool two = await Until(8f, () => r.L(P).Y > 2f * st - 0.3f); Input.ActionRelease(InputActions.MoveForward);
            Check(one && two, "scaffold stairs: the player can also walk up both", $"one={one} two={two} at={r.L(P).Snapped(0.1f)}", tag); await Gone(r);
            r = await Up(2); r.Cast(Polarity.Thermal, r.W(r.Decks[1].Lash + Vector3.Up)); bool no = !r.Decks[1].Down; r.Cast(Polarity.Gravitational, r.W(r.Decks[1].Lash + Vector3.Up)); await Frames(3); bool draw = r.Decks[1].Down && r.Slid == 3; bool at1 = r.Foes.Where(f => IsInstanceValid(f.E) && !f.E.Health.IsDead).All(f => r.LevelOf(r.L(f.E)) == 1); Check(no && draw && at1, "scaffold: Draw parts a lashing from afar, and the second deck lets its three slide down a level", $"no={no} draw={draw} slid={r.Slid} at1={at1}", tag); await Gone(r);
        }
        {   // ---- the door
            var r = await Up(2); Stand(r, CultScaffold.DoorAt + new Vector3(0f, 0f, 0.6f)); await Frames(4); bool heels = !r.DoorFree; r.DebugUse = true; await Frames(3); bool shut = !r.Won; r.DebugClear(); await Frames(3); r.DebugUse = true; bool won = await Until(4f, () => r.Won);
            Check(heels && shut && won && told.Contains(StoryDraft.ScafDoor), "scaffold door: it doesn't open with somebody at your heels, and it is the way out", $"heels={heels} shut={shut} won={won}", tag); await Gone(r);
        }
        ReleaseAll(); P.Health.Heal(999f); P.TeleportTo(new Vector3(0f, 0.1f, 8f), 0f); await Frames(4);
    }
}
