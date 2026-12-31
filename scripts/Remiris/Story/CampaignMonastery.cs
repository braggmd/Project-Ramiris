using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>12/31 [DRAFT - Claude]: "We go now" in Saiya's clock (a3_saiya_clock) is played: the night at her monastery (Levels/Monastery.cs).
/// The other two answers keep their words and have no fight: the player was not there. The rite itself is never lost here (Oriid's
/// no-fail rule, 12/13): a night with no page left is tried again.
/// Kept: ws saiya.pages (0-12); flags saiya.pages_all, saiya.hall_burnt, saiya.bell_rung.</summary>
public partial class Campaign
{
    public const string MonasteryTalk = "a3_saiya_clock", MonasteryFight = "enc_3_05", MonasteryYes = "saiya.monastery_early";
    public Monastery Cloister { get; private set; }
    Vector3 _monHome; float _monYaw; bool _monHomeSet;

    async Task RaiseMonastery(int g)
    {
        CloseMonastery();
        if (!_monHomeSet) { _monHome = _kid.GlobalPosition; _monYaw = _kid.Rotation.Y; _monHomeSet = true; }
        await CoverForBuild(g, "monastery");
        if (Alive(g))
        {
            if (WorldHome.Open) Remiris.World.CityClock.SkipTo(22f);   // "It's nearly dark"
            FreeWaiter(); ClearMarkers();
            Cloister = Monastery.Raise(_root, Center + WorldHome.Lift + new Vector3(0f, 60f, -8100f), _kid);
            Cloister.Tell = Say;
            Cloister.Prompt = line => { if (Ui != null) Ui.Prompt = line; };
            Cloister.SpawnFoe = (def, where, tag) => { var e = EnemyAI.Spawn(_root, def, where, 0f, null, tag); Enemies.Add(e); HookThrallHits(e, def); return e; };
            Speakers.Add(Cloister.Saiya); Speakers.Add(Cloister.Keeper);
            await Frame(); await Frame();
            if (Alive(g) && IsInstanceValid(Cloister)) { _kid.RespawnAt(Cloister.W(Monastery.StartAt + Vector3.Up * 0.05f), Mathf.Pi); _kid.SetReturnPoint(_monHome, _monYaw); }
        }
        Remiris.UI.LoadVeil.LiftWhenSettled("monastery");
    }

    async Task MonasteryNight(int g)
    {
        if (!StoryFlags.Has(MonasteryYes) || Encounters.Over(MonasteryFight)) return;
        bool fresh = false;
        if (!StoryFlags.Has("scene.mb_monastery_night"))
        {
            await RaiseMonastery(g); fresh = true;
            if (!Alive(g)) return;
            await Scene(g, "mb_saiya_saved", "Saiya");
            if (!Alive(g)) return;
            await Scene(g, "mb_monastery_night", "");
        }
        while (Alive(g))
        {
            ClearEnemies();
            if (!fresh) await RaiseMonastery(g);
            fresh = false;
            if (!Alive(g) || Cloister == null || !IsInstanceValid(Cloister)) return;
            StoryAwareness.NewFight(_kid);
            FightObjective = StoryDraft.MonGoal;
            Fighting = true; _died = false; HuntAll = false;
            Cloister.Begin(StoryFlags.Has("ch4.saiya.ahead"));
            while (Alive(g) && !_died && IsInstanceValid(Cloister) && !Cloister.Won && !Cloister.Stripped)
            {
                if (_skip) { _skip = false; Cloister.DebugSettle(); break; }
                Objective = $"{StoryDraft.MonGoal} · {string.Format(StoryDraft.MonCount, Cloister.Pages, Constants.MonPages)}";
                await Frame();
            }
            Fighting = false; ClearMarkers();
            if (!Alive(g) || !IsInstanceValid(Cloister)) return;
            if (Cloister.Won) break;
            if (!_died) { Say(StoryDraft.MonStripped); for (float t = 0f; t < 3f && Alive(g); t += (float)GetProcessDeltaTime()) await Frame(); }
            else await StoneWait(g);
            ClearEnemies(); CloseMonastery();
            Remiris.Story.DefeatRules.NewFight();
            Restarts++; _died = false;
        }
        if (!Alive(g)) return;
        MonasterySettled(Cloister);
        for (float t = 0f; t < 1.2f && Alive(g); t += (float)GetProcessDeltaTime()) await Frame();
        ClearEnemies();
        if (WorldHome.Open) Remiris.World.CityClock.SkipTo(7f);
        await Scene(g, "mb_monastery_dawn", "Saiya");
        if (!Alive(g)) return;
        await CoverForBuild(g, "monastery");
        if (Alive(g)) { _kid.RespawnAt(_monHome + Vector3.Up * 0.05f, _monYaw); _kid.SetReturnPoint(_monHome + Vector3.Up * 0.05f, _monYaw); }
        CloseMonastery(); _monHomeSet = false;
        Remiris.UI.LoadVeil.LiftWhenSettled("monastery");
        await Frame();
    }

    public static void MonasterySettled(Monastery m)
    {
        WorldState.Set("saiya.pages", m.Pages);
        void Mark(string flag, bool on) { if (on) StoryFlags.Set(flag); else StoryFlags.Clear(flag); }
        Mark("saiya.pages_all", m.Pages >= Constants.MonPages); Mark("saiya.pages_few", m.Pages <= Constants.MonPages / 2);
        Mark("saiya.hall_burnt", m.HallBurnt || m.Fire > 0f); Mark("saiya.bell_rung", m.Rung > 0);
        if (Encounters.Get(MonasteryFight) != null && !Encounters.Over(MonasteryFight)) Encounters.Report(MonasteryFight, "won");
        if (m.Pages > Constants.MonPages / 2) Remiris.Systems.CompanionRules.AddTrack("saiya", "lantern", Constants.ChargeTrust);
        GD.Print($"[monastery] pages={m.Pages} drowned={m.Drowned} burnt={m.BurntIn} shut={m.ShutIn} bell={m.Rung} casts={m.LampsByCast} ice={m.IceOpen} bar={m.Bar:0.00} hall={m.HallBurnt} t={m.Seconds:0}s");
    }

    void CloseMonastery()
    {
        if (Cloister != null && IsInstanceValid(Cloister)) { Speakers.Remove(Cloister.Saiya); Speakers.Remove(Cloister.Keeper); Cloister.QueueFree(); }
        Cloister = null;
    }
}
