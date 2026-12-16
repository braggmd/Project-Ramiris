using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Field;
using Remiris.Player;
using Remiris.Shared;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>Camera and HUD lane (12/16): the camera and the play HUD never get in the player's way. A probe walks the
/// camera through the tight spots of the first two hours (a wall at the back, a corridor with a doorway, a low ceiling,
/// stairs, a jump, a tall foe up close, a small fast foe circling behind, a target that falls) and measures what the
/// player would see: boom pumping, turn-rate spikes, a hidden fighter, a lost target, the camera under the floor.
/// The HUD half lists the rect of every visible play-HUD element at 1280x720 and 1280x800 and checks overlap, edges,
/// small text and the quiet rule, then the wordless lock mark, the hurt-direction arc and the off-screen threat arc.
/// Tag: camhud.</summary>
public partial class CoreLoopTest
{
    sealed class CamTrace
    {
        public readonly List<float> Boom = new(), Yaw = new(), Pitch = new(), CamY = new(), BodyY = new();
        public int Frames, ChestHidden, UnderFloor, TargetOff, TargetBehindBody;
        public float MaxBoomStep, MaxYawRate, MaxPitchRate, MaxCamYAccel, MaxBodyYAccel, MinBoom = 99f, MinHead = 99f;
        public int BoomReversals;
        public override string ToString() =>
            $"frames={Frames} boom[min={MinBoom:0.00} maxStep={MaxBoomStep:0.000} reversals={BoomReversals}] yawRate={MaxYawRate:0} deg/s pitchRate={MaxPitchRate:0} deg/s camYaccel={MaxCamYAccel:0.0} (body {MaxBodyYAccel:0.0}) m/s2 chestHidden={ChestHidden} underFloor={UnderFloor} targetOff={TargetOff} targetBehindBody={TargetBehindBody} headDist={MinHead:0.00}";
    }

    /// <summary>One frame at a time for <paramref name="frames"/>, measuring the view each frame.</summary>
    async Task<CamTrace> CamSample(int frames, Node3D target = null, float floorY = 0f, System.Action<int> each = null, CamTrace into = null)
    {
        var cam = P.Cam; var tr = into ?? new CamTrace();
        var space = P.GetWorld3D().DirectSpaceState;
        var view = GetViewport().GetVisibleRect().Size;
        for (int i = 0; i < frames; i++)
        {
            each?.Invoke(i);
            await Frames(1);
            var c = cam.Camera.GlobalPosition;
            tr.Frames++;
            tr.Boom.Add(cam.ShownBoom); tr.Yaw.Add(P.Rotation.Y); tr.Pitch.Add(cam.Pitch); tr.CamY.Add(c.Y); tr.BodyY.Add(P.GlobalPosition.Y);
            tr.MinBoom = Mathf.Min(tr.MinBoom, cam.ShownBoom);
            int n = tr.Boom.Count;
            if (n >= 2)
            {
                tr.MaxBoomStep = Mathf.Max(tr.MaxBoomStep, Mathf.Abs(tr.Boom[n - 1] - tr.Boom[n - 2]));
                tr.MaxYawRate = Mathf.Max(tr.MaxYawRate, Mathf.RadToDeg(Mathf.Abs(Mathf.Wrap(tr.Yaw[n - 1] - tr.Yaw[n - 2], -Mathf.Pi, Mathf.Pi))) * 60f);
                tr.MaxPitchRate = Mathf.Max(tr.MaxPitchRate, Mathf.RadToDeg(Mathf.Abs(tr.Pitch[n - 1] - tr.Pitch[n - 2])) * 60f);
            }
            if (n >= 3)
            {
                float a = (tr.CamY[n - 1] - 2f * tr.CamY[n - 2] + tr.CamY[n - 3]) * 3600f;
                tr.MaxCamYAccel = Mathf.Max(tr.MaxCamYAccel, Mathf.Abs(a));
                tr.MaxBodyYAccel = Mathf.Max(tr.MaxBodyYAccel, Mathf.Abs((tr.BodyY[n - 1] - 2f * tr.BodyY[n - 2] + tr.BodyY[n - 3]) * 3600f));
                float d1 = tr.Boom[n - 1] - tr.Boom[n - 2], d0 = tr.Boom[n - 2] - tr.Boom[n - 3];
                if (Mathf.Abs(d1) > 0.02f && Mathf.Abs(d0) > 0.02f && Mathf.Sign(d1) != Mathf.Sign(d0)) tr.BoomReversals++;
            }
            if (c.Y < floorY + 0.1f) tr.UnderFloor++;
            var chest = P.GlobalPosition + Vector3.Up * 1.2f;
            var q = PhysicsRayQueryParameters3D.Create(c, chest);
            q.Exclude = new Godot.Collections.Array<Rid> { P.GetRid() };
            var hit = space.IntersectRay(q);
            if (hit.Count > 0 && hit["collider"].AsGodotObject() is Node hn && !hn.IsInGroup("enemy") && !hn.IsInGroup("ally")) tr.ChestHidden++;
            tr.MinHead = Mathf.Min(tr.MinHead, c.DistanceTo(P.GlobalPosition + Vector3.Up * 1.6f));
            if (target != null && IsInstanceValid(target))
            {
                var ap = LockOn.AimPoint(target);
                var sp = cam.Camera.UnprojectPosition(ap);
                if (cam.Camera.IsPositionBehind(ap) || sp.X < 0f || sp.Y < 0f || sp.X > view.X || sp.Y > view.Y) tr.TargetOff++;
                // the fighter's own body between the camera and the target's centre
                var toT = ap - c; var toP = chest - c;
                float along = toP.Dot(toT.Normalized());
                if (along > 0f && along < toT.Length() && (toP - toT.Normalized() * along).Length() < 0.28f) tr.TargetBehindBody++;
            }
        }
        return tr;
    }

    StaticBody3D CamBox(string name, Vector3 centre, Vector3 size)
    {
        var b = new StaticBody3D { Name = name };
        b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        _main.AddChild(b);
        b.GlobalPosition = centre;
        return b;
    }

    async Task CamHudTests()
    {
        const string tag = "camhud";
        ReleaseAll();
        P.Lock.Release(tag);
        var cam = P.Cam;
        RemirisCamera.Interpolate = true;
        bool god = P.Health.GodMode;
        P.Health.GodMode = true;
        var home = new Vector3(-60f, 0.05f, 62f);
        var made = new List<Node>();
        void Clear() { foreach (var n in made) if (IsInstanceValid(n)) n.QueueFree(); made.Clear(); }

        // ---- 1. back against a wall: the boom comes in, the fighter stays in view, and their own body never fills the screen
        await Place(home, 0f, 20);
        made.Add(CamBox("CamHudBackWall", home + new Vector3(0f, 2f, 0.75f), new Vector3(8f, 6f, 0.4f)));
        await Frames(3);
        var wallBack = await CamSample(60);
        Check(wallBack.ChestHidden == 0 && wallBack.UnderFloor == 0 && cam.BodyFade > 0.3f && wallBack.MinBoom < 1.2f,
            "camhud back against a wall: the camera stays inside the room with the fighter in view, and the fighter's own body thins out so it never blocks the screen",
            $"{wallBack} bodyFade={cam.BodyFade:0.00}", tag);
        Clear();
        await Frames(40);
        Check(cam.BodyFade < 0.02f, "camhud away from the wall the fighter is solid again", $"bodyFade={cam.BodyFade:0.00} boom={cam.ShownBoom:0.00}", tag);

        // ---- 2. a corridor with a doorway and a low lintel, walked and run, with the pass on and off
        async Task<(CamTrace tr, int close, float walked)> Corridor(bool tight, bool sprint)
        {
            RemirisCamera.TightSpots = tight;
            await Place(home, 0f, 10);
            made.Add(CamBox("CamHudCorrL", home + new Vector3(-1.1f, 2f, -8f), new Vector3(0.4f, 4f, 20f)));
            made.Add(CamBox("CamHudCorrR", home + new Vector3(1.1f, 2f, -8f), new Vector3(0.4f, 4f, 20f)));
            made.Add(CamBox("CamHudCeil", home + new Vector3(0f, 2.9f, -8f), new Vector3(3f, 0.4f, 20f)));
            made.Add(CamBox("CamHudDoorL", home + new Vector3(-0.8f, 1.2f, -6f), new Vector3(0.6f, 2.4f, 0.3f)));
            made.Add(CamBox("CamHudDoorR", home + new Vector3(0.8f, 1.2f, -6f), new Vector3(0.6f, 2.4f, 0.3f)));
            made.Add(CamBox("CamHudLintel", home + new Vector3(0f, 2.3f, -6f), new Vector3(2.2f, 0.4f, 0.3f)));
            await Frames(30);
            Input.ActionPress(InputActions.MoveForward);
            if (sprint) Input.ActionPress(InputActions.Sprint);
            var t = await CamSample(sprint ? 110 : 170);
            ReleaseAll();
            float w = home.Z - P.GlobalPosition.Z;
            Clear();
            RemirisCamera.TightSpots = true;
            await Frames(5);
            return (t, t.Boom.Count(x => x < 1.2f), w);
        }
        var runOld = await Corridor(false, true);
        var runNew = await Corridor(true, true);
        var walkOld = await Corridor(false, false);
        var walkNew = await Corridor(true, false);
        Check(runNew.walked > 8f && walkNew.walked > 8f && runNew.tr.BoomReversals <= 2 && walkNew.tr.BoomReversals <= 2 && runNew.tr.ChestHidden <= 2 && walkNew.tr.ChestHidden <= 2
              && walkNew.close <= Constants.CamHudDoorFrames && runNew.close <= Constants.CamHudDoorFrames && walkNew.close < walkOld.close,
            "camhud a 1.8 m corridor and a doorway: the camera keeps its distance down the corridor and is off the fighter's head again within a moment of the door (it used to stay there about three times as long)",
            $"frames with the camera inside 1.2 m, at a jog: {walkOld.close} -> {walkNew.close} of {walkNew.tr.Frames}; sprinting: {runOld.close} -> {runNew.close} of {runNew.tr.Frames} (limit {Constants.CamHudDoorFrames}) | jog now: {walkNew.tr} | jog before: boom min={walkOld.tr.MinBoom:0.00} | slides={cam.PathCentres}", tag);

        // ---- 3. stairs up and down, then a jump: the view rides it without a jolt
        await Place(home, 0f, 10);
        // the game's stairs are ramps under stepped art: a 24 degree ramp, 2 m up, onto a landing
        var ramp = CamBox("CamHudRamp", home + new Vector3(0f, 0.9f, -4.75f), new Vector3(3f, 0.2f, 5f));
        ramp.Rotation = new Vector3(Mathf.Atan2(2f, 4.5f), 0f, 0f);
        made.Add(ramp);
        made.Add(CamBox("CamHudLanding", home + new Vector3(0f, 1f, -9.4f), new Vector3(3f, 2f, 5f)));
        await Frames(5);
        Input.ActionPress(InputActions.MoveForward);
        var up = await CamSample(110);
        Input.ActionRelease(InputActions.MoveForward);
        float top = P.GlobalPosition.Y;
        Input.ActionPress(InputActions.MoveBack);
        var down = await CamSample(110, floorY: -1f);
        Input.ActionRelease(InputActions.MoveBack);
        float upShare = up.MaxCamYAccel / Mathf.Max(1f, up.MaxBodyYAccel), downShare = down.MaxCamYAccel / Mathf.Max(1f, down.MaxBodyYAccel);
        Check(top > 1.5f && upShare < Constants.CamHudStairJolt && downShare < Constants.CamHudStairJolt && up.UnderFloor == 0,
            "camhud stairs up and down at a run: the view rides them softer than the body does (no jolt at the foot, the top or the landing)",
            $"top={top:0.00} m up: view {up.MaxCamYAccel:0.0} vs body {up.MaxBodyYAccel:0.0} m/s2 ({upShare:0.00}) down: view {down.MaxCamYAccel:0.0} vs body {down.MaxBodyYAccel:0.0} ({downShare:0.00}) limit {Constants.CamHudStairJolt:0.00}", tag);
        Clear();
        await Place(home, 0f, 15);
        Input.ActionPress(InputActions.MoveForward); Input.ActionPress(InputActions.Sprint);
        var run = await CamSample(50);
        Input.ActionPress(InputActions.Jump);
        var jump = await CamSample(3);
        Input.ActionRelease(InputActions.Jump);
        await CamSample(70, into: jump);
        ReleaseAll();
        var stop = await CamSample(50);
        Check(jump.UnderFloor == 0 && jump.MaxBoomStep < 0.2f && stop.MaxBoomStep < 0.2f && run.MaxYawRate < 5f && stop.MaxYawRate < 5f,
            "camhud a sprint, a jump, a landing and a hard stop: the camera never dips under the floor, the boom holds, and nothing turns the view",
            $"jump: {jump} | stop: {stop}", tag);

        // ---- 4. locked on a Hulk at arm's length: the view frames both, the fighter isn't standing over the target
        await Place(home, 0f, 15);
        var hulk = EnemyAI.Spawn(_main, "thrall_hulk", home + new Vector3(0f, 0f, -2.2f), Mathf.Pi);
        hulk.Freeze_(true);
        cam.RefreshExclusions();
        await Frames(10);
        P.AimAt(LockOn.AimPoint(hulk));
        await Frames(2);
        bool lockedHulk = P.Lock.Acquire();
        var close = await CamSample(90, hulk);
        var closeTail = await CamSample(30, hulk);
        float closePitch = cam.Pitch;
        Check(lockedHulk && closeTail.TargetOff == 0 && closeTail.TargetBehindBody == 0 && closePitch > -Constants.LockPitchDown - 0.01f && closePitch < Constants.LockPitchUp + 0.01f,
            "camhud locked on a tall foe at arm's length: the foe stays on screen beside the fighter (not behind their back) and the view keeps a level pitch",
            $"locked={lockedHulk} pitch={Mathf.RadToDeg(closePitch):0} deg settle: {close} | held: {closeTail}", tag);

        // ---- 5. the target falls: the lock moves on to the next foe in the fight; with none left it lets go cleanly
        var second = EnemyAI.Spawn(_main, "thrall_pack", home + new Vector3(4f, 0f, -5f), Mathf.Pi);
        second.Freeze_(true);
        cam.RefreshExclusions();
        await Frames(5);
        int retargets0 = P.Lock.Retargets;
        hulk.Health.Damage(99999f, P);
        var afterKill = await CamSample(45, second);
        bool movedOn = P.Lock.Target == second && P.Lock.Retargets == retargets0 + 1;
        Check(movedOn && afterKill.MaxYawRate < Mathf.RadToDeg(Constants.LockTurnRate) + 1f,
            "camhud the locked foe falls with another in the fight: the lock moves to the next foe by itself and the view eases over (no snap)",
            $"target={P.Lock.Target?.Name} retargets+{P.Lock.Retargets - retargets0} lastDrop={P.Lock.LastDrop} {afterKill}", tag);

        // ---- 6. a small fast foe circles behind: the view keeps up without whipping, and the foe stays in frame
        var centre = P.GlobalPosition;
        float ang = Mathf.Atan2(second.GlobalPosition.X - centre.X, second.GlobalPosition.Z - centre.Z);
        var circle = await CamSample(150, second, each: i =>
        {
            ang += 6f / 3f / 60f;   // 6 m/s on a 3 m circle
            second.GlobalPosition = centre + new Vector3(Mathf.Sin(ang), 0f, Mathf.Cos(ang)) * 3f + Vector3.Up * 0.05f;
        });
        Check(P.Lock.Target == second && circle.TargetOff <= 6 && circle.MaxPitchRate < 120f,
            "camhud a Pack Hunter circling at a run stays in frame under lock, and the view doesn't whip up and down",
            $"{circle}", tag);

        // ---- 7. it jumps the fighter (inside arm's reach, low): the lock doesn't stare at the ground
        second.GlobalPosition = P.GlobalPosition + (-P.GlobalTransform.Basis.Z) * 0.9f + Vector3.Up * 0.05f;
        var hug = await CamSample(60, second);
        Check(cam.Pitch > -Constants.LockPitchDown - 0.01f && hug.MaxPitchRate < 240f,
            "camhud a small foe at the fighter's feet: the locked view stays level enough to see the fight (no stare at the ground)",
            $"pitch={Mathf.RadToDeg(cam.Pitch):0} deg (floor {-Mathf.RadToDeg(Constants.LockPitchDown):0}) {hug}", tag);
        second.Health.Damage(99999f, P);
        await Frames(10);
        Check(!P.Lock.Locked && P.Lock.LastDrop == "target down",
            "camhud the last foe falls: the lock lets go (no lock on empty space)",
            $"locked={P.Lock.Locked} lastDrop={P.Lock.LastDrop}", tag);
        if (IsInstanceValid(hulk)) hulk.QueueFree();
        if (IsInstanceValid(second)) second.QueueFree();
        await Frames(5);

        await CamHudHudTests(tag, home);

        P.Lock.Release(tag);
        P.Health.GodMode = god;
        cam.SetPitch(0f);
        ReleaseAll();
        await Frames(5);
    }

    /// <summary>One line on what the play HUD draws at this window size: pieces, overlaps between groups, off-screen
    /// parts, small text.</summary>
    (int pieces, int overlaps, int off, int small, string worst) HudSurveyLine(string state)
    {
        var view = GetViewport().GetVisibleRect().Size;
        var all = P.Hud.Survey();
        int overlaps = 0, off = 0, small = 0; string worst = "";
        float minText = 18f * view.Y / 720f;
        for (int i = 0; i < all.Count; i++)
        {
            var a = all[i];
            if (a.Rect.Position.X < -1f || a.Rect.Position.Y < -1f || a.Rect.End.X > view.X + 1f || a.Rect.End.Y > view.Y + 1f) { off++; worst += $" OFF {a.Path}@{a.Rect.Position.X:0},{a.Rect.Position.Y:0}+{a.Rect.Size.X:0}x{a.Rect.Size.Y:0}"; }
            if (a.FontPx > 0 && a.FontPx < minText - 0.5f) { small++; worst += $" SMALL {a.FontPx}px '{(a.Text.Length > 18 ? a.Text[..18] : a.Text).Replace('\n', ' ')}'"; }
            for (int j = i + 1; j < all.Count; j++)
            {
                var b = all[j];
                if (a.Group == b.Group) continue;
                var x = a.Rect.Intersection(b.Rect);
                if (x.Size.X > 4f && x.Size.Y > 4f && a.FontPx + b.FontPx > 0) { overlaps++; worst += $" OVER {a.Group}/{b.Group}"; }
            }
        }
        if (worst.Length > 420) worst = worst[..420] + "...";
        GD.Print($"[camhud] HUD {state} {view.X:0}x{view.Y:0}: pieces={all.Count} overlaps={overlaps} off={off} small={small}{worst}");
        return (all.Count, overlaps, off, small, worst);
    }

    async Task CamHudHudTests(string tag, Vector3 home)
    {
        var hud = P.Hud; var cam = P.Cam;
        var win0 = GetWindow(); var winSize0 = win0.Size;
        win0.Size = new Vector2I(1280, 720);
        if (hud == null) { Check(false, "camhud the play HUD exists", "no HUD", tag); return; }
        bool dbgHud = Remiris.Shared.DebugSettings.DebugHud, help = P.HelpVisible;
        Remiris.Shared.DebugSettings.DebugHud = false; P.HelpVisible = false;
        bool god = P.Health.GodMode;
        await Place(home, 0f, 20);

        // ---- the lock mark is a picture on the foe's centre, not a word over its head
        var foe = EnemyAI.Spawn(_main, "thrall", home + new Vector3(0f, 0f, -6f), Mathf.Pi);
        foe.Freeze_(true);
        await Frames(8);
        P.AimAt(LockOn.AimPoint(foe));
        await Frames(2);
        bool locked = P.Lock.Acquire();
        await Frames(20);
        int words = 0;
        foreach (var n in P.Lock.GetChildren()) if (n is Label3D { Visible: true }) words++;
        float markOff = P.Lock.MarkAt.DistanceTo(LockOn.AimPoint(foe));
        Check(locked && P.Lock.MarkShown && P.Lock.MarkWordless && words == 0 && markOff < 0.05f,
            "camhud the lock mark is a small wordless ring on the foe's centre (no \"[ LOCK ]\" word)",
            $"locked={locked} shown={P.Lock.MarkShown} picture={P.Lock.MarkWordless} words={words} off={markOff:0.00} m", tag);
        var fightLine = HudSurveyLine("fight+lock");
        P.Lock.Release(tag);
        await Frames(3);
        Check(!P.Lock.MarkShown, "camhud letting the lock go takes the mark away", $"shown={P.Lock.MarkShown}", tag);

        // ---- a blow from behind, then from the right: a red arc on that side of the ring, gone a moment later
        var arcs = hud.Arcs;
        P.Health.GodMode = false;
        foe.GlobalPosition = P.GlobalPosition + P.GlobalTransform.Basis.Z * 3f;   // behind
        await Frames(2);
        int shown0 = arcs.HurtsShown;
        P.Health.Damage(12f, foe);
        await Frames(2);
        float behind = arcs.LastHurtAngle; int nowBehind = arcs.HurtsNow;
        foe.GlobalPosition = P.GlobalPosition + P.GlobalTransform.Basis.X * 3f;   // right
        await Frames(2);
        P.Health.Damage(12f, foe);
        await Frames(2);
        float right = arcs.LastHurtAngle;
        P.Health.Damage(0.2f, foe);   // chip damage: no arc
        int afterChip = arcs.HurtsShown;
        await Frames((int)(Constants.HurtArcSeconds * 60f) + 12);
        P.Health.Heal(999f);
        P.Health.GodMode = true;
        Check(arcs.HurtsShown - shown0 == 2 && afterChip - shown0 == 2 && nowBehind == 1 && Mathf.Abs(Mathf.Abs(behind) - Mathf.Pi) < 0.35f && Mathf.Abs(right - Mathf.Pi * 0.5f) < 0.35f && arcs.HurtsNow == 0,
            "camhud a blow draws a wordless red arc on the side it came from (behind = bottom of the ring, right = right), chip damage draws none, and it is gone a moment later",
            $"arcs+{arcs.HurtsShown - shown0} behind={Mathf.RadToDeg(behind):0} right={Mathf.RadToDeg(right):0} deg left on screen={arcs.HurtsNow} ring={arcs.RingRadius:0} px", tag);

        // ---- a foe winding up where the view can't see it (the fighter's back to a wall, the foe at their side)
        foe.QueueFree();
        var wall = CamBox("CamHudArcWall", home + new Vector3(0f, 2f, 0.75f), new Vector3(8f, 6f, 0.4f));
        await Frames(10);
        var side = EnemyAI.Spawn(_main, "thrall", home + new Vector3(-1.7f, 0f, 0.05f), -Mathf.Pi * 0.5f);
        cam.RefreshExclusions();
        int seen = 0, onScreenArcs = 0; float threatAt = float.NaN; bool sawTell = false;
        for (int i = 0; i < 420 && seen < 3; i++)
        {
            await Frames(1);
            if (side.TellOn) sawTell = true;
            if (arcs.ThreatsNow > 0) { seen++; threatAt = arcs.LastThreatAngle; }
        }
        // the same foe in plain view ahead draws no arc
        side.Freeze_(true);
        wall.QueueFree();
        side.GlobalPosition = P.GlobalPosition - P.GlobalTransform.Basis.Z * 4f;
        for (int i = 0; i < 30; i++) { await Frames(1); if (arcs.ThreatsNow > 0) onScreenArcs++; }
        side.QueueFree();
        Check(sawTell && seen >= 3 && threatAt < -0.6f && threatAt > -2.6f && onScreenArcs == 0,
            "camhud a foe winding up off screen draws a quiet pale arc on its side of the ring; a foe in plain view draws none",
            $"windup seen={sawTell} arc frames={seen} at={Mathf.RadToDeg(threatAt):0} deg (left = -90) on-screen arcs={onScreenArcs}", tag);
        await Frames(5);

        // ---- the quiet rule and the layout, at 720p and at the Deck's 800p
        var win = win0; var size0 = winSize0;
        await Place(home, 0f, 10);
        P.Health.Heal(999f);
        await Frames((int)(RemirisHud.CalmFade * 60f) + 240);
        var calm720 = HudSurveyLine("calm");
        var calmList = hud.Survey();
        string stays = string.Join(" ", calmList.Where(x => x.Alpha > 0.5f).Select(x => $"{x.Group}='{(x.Text.Length > 24 ? x.Text[..24] : x.Text)}'@{x.Rect.Position.X:0},{x.Rect.Position.Y:0} {x.FontPx}px").Distinct().Take(8));
        win.Size = new Vector2I(1280, 800);
        await Frames(10);
        var calm800 = HudSurveyLine("calm");
        var view800 = GetViewport().GetVisibleRect().Size;
        win.Size = size0;
        await Frames(10);
        Check(calm720.off == 0 && calm800.off == 0 && fightLine.off == 0 && arcs.HurtsNow == 0 && arcs.ThreatsNow == 0 && hud.VitalsAlpha < 0.05f && hud.ReticleAlpha < 0.3f && calm720.overlaps == 0 && fightLine.overlaps == 0,
            "camhud in calm the play HUD steps back (bars and arcs gone, the aim mark faint) and nothing overlaps or hangs off the screen at 1280x720 or 1280x800",
            $"calm 720: pieces={calm720.pieces} overlaps={calm720.overlaps} off={calm720.off} small={calm720.small} | calm 800: pieces={calm800.pieces} off={calm800.off} | fight: pieces={fightLine.pieces} overlaps={fightLine.overlaps} off={fightLine.off} small={fightLine.small} | still drawn in calm: {stays} | vitals alpha={hud.VitalsAlpha:0.00} aim mark alpha={hud.ReticleAlpha:0.00} | view800={view800} arcs={arcs.Size} | fight notes:{fightLine.worst} | calm notes:{calm720.worst}", tag);

        Remiris.Shared.DebugSettings.DebugHud = dbgHud; P.HelpVisible = help;
        P.Health.GodMode = god;
    }
}
