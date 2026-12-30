using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>12/30 [DRAFT - Claude]: the Preview Chamber is a room (Levels/CrucibleChamber.cs), raised for the scholar's talk. What the
/// player did there is kept: preview.quick (out before the room had started), preview.sealed (all four vents shut and the Warden
/// never came), preview.warden (he came and was beaten), preview.burst (an opposite was used on a vent). The scholar has a word on it.</summary>
public partial class Campaign
{
    public const string ChamberTalk = "a2_preview_scholar", ChamberFight = "enc_2_12";
    public CrucibleChamber Chamber { get; private set; }
    /// <summary>Tests: trials played out in the chamber.</summary>
    public int ChamberTrials { get; private set; }
    Vector3 _chamberHome; float _chamberYaw; bool _chamberHomeSet;

    async Task RaiseChamber(int g, Vector3 at)
    {
        CloseChamber();
        if (!_chamberHomeSet) { _chamberHome = _kid.GlobalPosition; _chamberYaw = _kid.Rotation.Y; _chamberHomeSet = true; }
        await CoverForBuild(g, "preview chamber");
        if (Alive(g))
        {
            FreeWaiter(); ClearMarkers();
            Chamber = CrucibleChamber.Raise(_root, Center + WorldHome.Lift + new Vector3(0f, 60f, -6700f), _kid);
            Chamber.Tell = Say;
            Chamber.Prompt = line => { if (Ui != null) Ui.Prompt = line; };
            Chamber.SpawnFoe = (def, where, tag) =>
            {
                var e = EnemyAI.Spawn(_root, def, where, 0f, null, tag);
                Enemies.Add(e); HookThrallHits(e, def);
                return e;
            };
            Speakers.Add(Chamber.Scholar);
            await Frame(); await Frame();
            if (Alive(g) && IsInstanceValid(Chamber)) { _kid.RespawnAt(Chamber.W(at + Vector3.Up * 0.05f), 0f); _kid.SetReturnPoint(_chamberHome, _chamberYaw); }
        }
        Remiris.UI.LoadVeil.LiftWhenSettled("preview chamber");
    }

    async Task ChamberOpens(int g)
    {
        if (StoryFlags.Has("scene." + ChamberTalk)) return;
        await RaiseChamber(g, CrucibleChamber.TalkAt);
        if (Alive(g)) await Scene(g, "mb_preview", "");
    }

    async Task ChamberTrial(int g)
    {
        bool fresh = Chamber != null && IsInstanceValid(Chamber);
        while (Alive(g))
        {
            ClearEnemies();
            if (!fresh) await RaiseChamber(g, CrucibleChamber.StartAt);   // a save made after the talk, or another try
            fresh = false;
            if (!Alive(g) || Chamber == null || !IsInstanceValid(Chamber)) return;
            StoryAwareness.NewFight(_kid);
            FightObjective = StoryDraft.ChamberGoal;
            Fighting = true; _died = false; HuntAll = false;
            Chamber.Begin();
            while (Alive(g) && !_died && IsInstanceValid(Chamber) && !Chamber.Gone)
            {
                if (_skip) { _skip = false; Chamber.DebugSettle(); break; }
                Objective = $"{StoryDraft.ChamberGoal} · {string.Format(StoryDraft.ChamberCount, Chamber.Shut, Chamber.Vents.Count)}";
                if (Chamber.DoorOpen && _markers.Count == 0) Marker(Chamber.W(CrucibleChamber.DoorAt), new Color("#F2C94C"), "");
                await Frame();
            }
            Fighting = false; ClearMarkers();
            if (!Alive(g) || !IsInstanceValid(Chamber)) return;
            if (!_died) break;
            await Retry(g, Chamber.W(CrucibleChamber.StartAt));
        }
        if (!Alive(g)) return;
        var how = ChamberSettled(Chamber);
        ClearEnemies();
        await Scene(g, "mb_preview_done", "");
        if (Alive(g)) await Scene(g, "mb_preview_" + how, CrucibleChamber.ScholarWho);
        if (!Alive(g)) return;
        await CoverForBuild(g, "preview chamber");
        if (Alive(g)) { _kid.RespawnAt(_chamberHome + Vector3.Up * 0.05f, _chamberYaw); _kid.SetReturnPoint(_chamberHome + Vector3.Up * 0.05f, _chamberYaw); }
        CloseChamber(); _chamberHomeSet = false;
        Remiris.UI.LoadVeil.LiftWhenSettled("preview chamber");
        await Frame();
    }

    /// <summary>What the scholar saw: quick, sealed, warden or out (the plain way: through the door with something still loose behind it).</summary>
    public static string ChamberSettled(CrucibleChamber c)
    {
        string how = c.Quick ? "quick" : c.WardenDown ? "warden" : c.Warden == null && c.Shut == c.Vents.Count ? "sealed" : "out";
        foreach (var x in new[] { "quick", "sealed", "warden", "out" }) if (x == how) StoryFlags.Set("preview." + x); else StoryFlags.Clear("preview." + x);
        if (c.Bursts > 0) StoryFlags.Set("preview.burst");
        if (Encounters.Get(ChamberFight) != null && !Encounters.Over(ChamberFight)) Encounters.Report(ChamberFight, "won");   // the act's own encounter is this room
        if (Instance is { } i && IsInstanceValid(i)) i.ChamberTrials++;
        GD.Print($"[chamber] {how} shut={c.Shut} bursts={c.Bursts} casts={c.CastSigns} hunters={c.Hunters.Count} water={c.Water:0.00} t={c.Seconds:0}s");
        return how;
    }

    void CloseChamber()
    {
        if (Chamber != null && IsInstanceValid(Chamber)) { Speakers.Remove(Chamber.Scholar); Chamber.QueueFree(); }
        Chamber = null;
    }
}
