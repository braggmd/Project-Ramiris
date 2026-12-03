using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Coop;
using Remiris.Core;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 co-op split-screen polish (OPTION): Keeper arena framing, walls, screen things in the right view, the fire
/// light budget, floating talk in its half, and dropping in or out mid-boss and mid-labyrinth. Tag: coopsplit.</summary>
public partial class CoreLoopTest
{
    async Task CoopSplitPolishTests()
    {
        if (P == null) return;
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home + new Vector3(0f, 0f, 3f), 0f, 10);
        var session = CoopSession.Make(P);
        session.GuestSavePath = "user://test_coop/guest_split.json";
        AddChild(session);
        session.JoinNow();
        await Frames(5);
        var p2 = session.P2;
        var rig = session.Rig;
        var win = GetWindow(); var winWas = win.Size;
        win.Size = new Vector2I(1280, 720);   // headless runs default to a tiny window; screen-space checks need a real one
        await Frames(2);
        var size = GetViewport().GetVisibleRect().Size;

        // ---- 1. a Keeper arena: 20 m apart stays one picture that holds both players and the Keeper; without it, it splits
        var bride = BossData.Load("keeper_rime_bride", new List<string>());
        var body = EnemyAI.Spawn(_main, bride.Body, home, 0f);
        await Frames(3);
        body.Freeze_(true);
        var run = BossRunner.Attach(body, bride, P, _ => true);
        P.TeleportTo(home + new Vector3(-10f, 0f, 4f), 0f); await Frames(3);
        p2.TeleportTo(home + new Vector3(10f, 0f, 4f), 0f);
        for (int i = 0; i < 40; i++) await Frame();
        bool inArena = rig.InArena && !rig.State.Split;
        bool allInFrame = new[] { P.GlobalPosition, p2.GlobalPosition, body.GlobalPosition }.All(q => !rig.CamA.IsPositionBehind(q + Vector3.Up)
            && new Rect2(Vector2.Zero, size).HasPoint(rig.CamA.UnprojectPosition(q + Vector3.Up)));
        float arenaBoom = rig.Last.Boom;
        // a wall between the shared view and its camera pulls the camera in front of it
        var pose = SplitCamState.Pose(rig.State.Focus is Vector3 fo ? (P.GlobalPosition + p2.GlobalPosition) * 0.5f + (fo - (P.GlobalPosition + p2.GlobalPosition) * 0.5f) * CoopTuning.ArenaFocusWeight : home, rig.YawA, arenaBoom);
        var wall = new CsgBox3D { Name = "CamWall", Size = new Vector3(40f, 40f, 1f), UseCollision = true };
        AddChild(wall);
        wall.GlobalPosition = rig.CamA.GlobalPosition.Lerp(rig.CamA.GlobalPosition - rig.CamA.GlobalBasis.Z * arenaBoom, 0.3f);
        wall.LookAt(wall.GlobalPosition + rig.CamA.GlobalBasis.Z, Vector3.Up);
        for (int i = 0; i < 6; i++) await Frame();
        float pulled = rig.WallPullA; var wallAt = wall.GlobalPosition;
        wall.QueueFree();
        run.QueueFree(); body.QueueFree();
        for (int i = 0; i < 60; i++) await Frame();
        bool splitOutside = rig.State.Split && !rig.InArena;
        Check(inArena && allInFrame && arenaBoom > Remiris.Shared.Constants.CoopBoomNear && pulled > 0.5f && splitOutside,
            "coopsplit in a Keeper arena the two players stay on one screen 20 m apart, framed with the Keeper in view; a wall behind the camera pulls it in front; outside the arena 20 m apart splits",
            $"arena={inArena} frame={allInFrame} size={size} pts={string.Join(",", new[] { P.GlobalPosition, p2.GlobalPosition, home }.Select(q => rig.CamA.UnprojectPosition(q + Vector3.Up).ToString("0")))} cam={rig.CamA.GlobalPosition} wallAt={wallAt} boom={arenaBoom:0.0} wallPull={pulled:0.0} split={splitOutside} ({rig.State.Reason})", "coopsplit");

        // ---- 2. screen things go through the right view while split: player 2's dials and lock, talk over a speaker near them
        bool views = CoopViews.Split && CoopViews.CamFor(p2) == rig.CamB && CoopViews.CamFor(P) == rig.CamA
                     && CoopViews.CamFor(p2.Caster.GetParent() as Node3D) == rig.CamB && CoopViews.CamForPoint(p2.GlobalPosition + Vector3.Right) == rig.CamB
                     && CoopViews.Cameras().Count == 2;
        bool seenB = CoopViews.SeenByAny(p2.GlobalPosition + Vector3.Up, size) && CoopViews.InOwnHalf(rig.CamB, p2.GlobalPosition + Vector3.Up, size);
        var speaker = new Node3D { Name = "SplitSpeaker" };
        AddChild(speaker);
        speaker.GlobalPosition = p2.GlobalPosition + new Vector3(0.5f, 0f, -1f);
        var ui = new StoryUi { Name = "SplitTalk" };
        _main.AddChild(ui);
        await Frames(1);
        ui.Anchor = speaker; ui.Listener = p2;
        ui.Open("Holm", "\"Two of you! Good.\"", new[] { "Continue" });
        await Frames(3);
        bool talkB = ui.Mode == StoryUi.Look.Float && ui.FloatCam == rig.CamB;
        var dir = SplitCamState.ScreenDir(P.GlobalPosition, p2.GlobalPosition, rig.YawA);
        var c = size * 0.5f; var at = ui.PanelAt; var box = ui.PanelSize;
        bool talkHalf = new[] { at, at + new Vector2(box.X, 0f), at + new Vector2(0f, box.Y), at + box }.All(k => (k - c).Dot(dir) >= 0f);
        // a box dropped on the divider slides into its half
        var slid = CoopViews.KeepInHalf(c - box * 0.5f, box, size, rig.CamA);
        bool slides = new[] { slid, slid + new Vector2(box.X, 0f), slid + new Vector2(0f, box.Y), slid + box }.All(k => (k - c).Dot(dir) <= 0f);
        ui.Close(); ui.QueueFree(); speaker.QueueFree();
        Check(views && seenB && talkB && talkHalf && slides,
            "coopsplit while split each screen thing uses the view that shows it: player 2's hand dials and lock-on through player 2's camera, a statue near player 2 counts as seen, and a speaker's floating talk sits in that speaker's half, never across the divider",
            $"views={views} seen={seenB} p2s={rig.CamB.UnprojectPosition(p2.GlobalPosition + Vector3.Up)} dir={dir} at={at} box={box} talkCam={talkB} talkHalf={talkHalf} slides={slides}", "coopsplit");

        // ---- 3. the fire light budget: one view gets the 6 nearest; two views share 8, the 4 nearest each player
        bool budget = ElementView.LightCap == CoopTuning.FireLightsSplit && ElementView.ParticleRatio < 1f;
        var fires = new List<Vector3>();
        for (int i = 0; i < 10; i++) { fires.Add(P.GlobalPosition + new Vector3(0f, 0f, -(i * 4.5f + 2f))); fires.Add(p2.GlobalPosition + new Vector3(0f, 0f, i * 4.5f + 2f)); }
        var picked = ElementView.PickLights(fires);
        int nearA = picked.Count(f => fires.IndexOf(f) % 2 == 0);   // even entries are player 1's
        bool split8 = picked.Count == 8 && nearA == 4 && picked.Contains(p2.GlobalPosition + new Vector3(0f, 0f, 2f));
        P.TeleportTo(home, 0f); await Frames(3);
        p2.TeleportTo(home + new Vector3(2f, 0f, 0f), 0f);
        for (int i = 0; i < 90 && rig.State.Split; i++) await Frame();
        await Frames(2);
        var shared = ElementView.PickLights(fires);
        bool shared6 = !rig.State.Split && ElementView.LightCap == 6 && shared.Count == 6 && ElementView.ParticleRatio == 1f;
        Check(budget && split8 && shared6,
            "coopsplit fire lights stay in budget: two views share 8 (the 4 nearest each player, so each view keeps about 4 to 6 against the spec's 6) and bursts drop to 0.6 particles; one view gets the 6 nearest",
            $"split={budget} picked={picked.Count} nearP1={nearA} shared={shared.Count} cap={ElementView.LightCap}", "coopsplit");

        // ---- 4. dropping in and out mid-boss: only between the Keeper's moves; the newcomer gets a moment to find their feet
        session.RequestLeave();
        for (int i = 0; i < 10 && session.Joined; i++) await Frame();
        var body2 = EnemyAI.Spawn(_main, bride.Body, home + new Vector3(0f, 0f, -6f), 0f);
        await Frames(3);
        body2.Freeze_(true);
        var run2 = BossRunner.Attach(body2, bride, P, _ => true);
        var mv = run2.Moves;
        await Frames(2);
        var oldOverride = P.CombatOverride;
        P.CombatOverride = () => true;
        mv.DebugStart("ice_lance");
        await Frames(2);
        string midMove = CoopSession.Unsafe(P);
        for (int i = 0; i < 400 && mv.Now != BossMoves.Step.Idle; i++) await Frame();
        string between = CoopSession.Unsafe(P);
        session.RequestJoin();
        for (int i = 0; i < 20 && !session.Joined; i++) await Frame();
        bool joinedMid = session.Joined && session.P2.Invulnerable;
        var p2b = session.P2;
        P.CombatOverride = oldOverride;
        run2.QueueFree(); body2.QueueFree();
        await Frames(3);
        Check(midMove == "in combat" && between == null && joinedMid,
            "coopsplit a player drops into a Keeper fight only between its moves (never mid-swing) and arrives with a moment of safety",
            $"midMove={midMove} between={between ?? "ok"} joined={joinedMid}", "coopsplit");

        // ---- 5. dropping out mid-labyrinth with the lantern: it stays where they stood
        StoryFlags.ClearPrefix("hoar_");
        var hoar = Remiris.Levels.Blockout.Build(this, "hoarfrost", new Vector3(600f, 0f, 600f), null, spawnFoes: false);
        hoar.Player = P;
        await Frames(3);
        var hk = (Remiris.Levels.HoarfrostKit)hoar.Kit;
        P.TeleportTo(hk.Lantern.GlobalPosition + Vector3.Back * 6f, 0f); await Frames(3);
        p2b.TeleportTo(hk.Lantern.GlobalPosition + Vector3.Back * 0.8f, 0f); await Frames(1);
        hk.LanternCarrier = p2b;
        bool took = hk.ToggleLantern();
        bool p1Hand = P.Caster.HandCanCast(P.Caster.SecondaryHand);
        p2b.TeleportTo(p2b.GlobalPosition + Vector3.Right * 3f, 0f); await Frames(3);
        var where = p2b.GlobalPosition;
        session.RequestLeave();
        for (int i = 0; i < 20 && session.Joined; i++) await Frame();
        await Frames(3);
        bool dropped = took && !session.Joined && !hk.Carrying && hk.LanternDropped == 1 && hk.Lantern.GlobalPosition.DistanceTo(where) < 1.5f
                       && P.Caster.HandCanCast(P.Caster.SecondaryHand) == p1Hand;
        string lanternDbg = $"took={took} dropped={hk.LanternDropped} carrying={hk.Carrying} gap={hk.Lantern.GlobalPosition.DistanceTo(where):0.0}";
        hoar.QueueFree(); await Frames(2);
        StoryFlags.ClearPrefix("hoar_");
        Check(dropped,
            "coopsplit dropping out mid-labyrinth with Hoarfrost's lantern leaves it where that player stood, and player 1's hands are untouched",
            lanternDbg, "coopsplit");

        session.QueueFree();
        await Frames(5);
        bool cleared = CoopViews.Rig == null && ElementView.LightAnchors == null && ElementView.LightCap == 6;
        Check(cleared, "coopsplit leaving co-op hands the views and the light budget back to the solo game", $"cleared={cleared}", "coopsplit");
        P.TeleportTo(home + new Vector3(0f, 0f, 3f), 0f);
        win.Size = winWas;
        ReleaseAll();
    }
}
