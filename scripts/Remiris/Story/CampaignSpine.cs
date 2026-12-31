using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>12/30 [DRAFT - Claude]: Chapter 3 ends on the road below the Spine gate (Levels/SpineRoad.cs). The road is raised for
/// the talk with Kessel and the captain (a2_choke3_moment); the answer decides how the night starts, and what the player does
/// decides how it ends: ws spine.through / spine.lost, flags spine.all / spine.few / spine.silenced / spine.fed / spine.snow, and
/// choke3.gate_closed_early only if the gate really came down on somebody. The gate holds either way.</summary>
public partial class Campaign
{
    public const string SpineTalk = "a2_choke3_moment", SpineFight = "enc_2_14";
    public SpineRoad Spine { get; private set; }
    /// <summary>Tests: nights played out on the road.</summary>
    public int SpineNights { get; private set; }
    Vector3 _spineHome; float _spineYaw; bool _spineHomeSet;

    async Task RaiseSpine(int g, Vector3 at)
    {
        CloseSpine();
        if (!_spineHomeSet) { _spineHome = _kid.GlobalPosition; _spineYaw = _kid.Rotation.Y; _spineHomeSet = true; }
        await CoverForBuild(g, "spine road");
        if (Alive(g))
        {
            FreeWaiter(); ClearMarkers();
            Spine = SpineRoad.Raise(_root, Center + WorldHome.Lift + new Vector3(0f, 60f, -5900f), _kid);
            Spine.Tell = Say;
            Spine.Prompt = line => { if (Ui != null) Ui.Prompt = line; };
            Spine.SpawnFoe = (def, where, tag) =>
            {
                var e = EnemyAI.Spawn(_root, def, where, 0f, null, tag);
                Enemies.Add(e); HookThrallHits(e, def);
                return e;
            };
            Speakers.Add(Spine.Kessel); Speakers.Add(Spine.Captain);
            await Frame(); await Frame();
            if (Alive(g) && IsInstanceValid(Spine)) { _kid.RespawnAt(Spine.W(at + Vector3.Up * 0.05f), Mathf.Pi); _kid.SetReturnPoint(_spineHome, _spineYaw); }
        }
        Remiris.UI.LoadVeil.LiftWhenSettled("spine road");
    }

    async Task SpineOpens(int g)
    {
        if (StoryFlags.Has("scene." + SpineTalk)) return;
        await RaiseSpine(g, SpineRoad.TalkAt);
        if (!Alive(g)) return;
        await Scene(g, "mb_choke3_assault", "");
        if (StoryFlags.Has("comp.rhen.state=party") || StoryFlags.Has("companion.rhen.recruited")) await Scene(g, "mb_choke3_rhen", "Rhen");
    }

    static SpineRoad.Stance SpineStance()
        => StoryFlags.Has("choke3.gate_closed_early") ? SpineRoad.Stance.Close : StoryFlags.Has("road.gift3.iron") ? SpineRoad.Stance.Charge : SpineRoad.Stance.Hold;

    async Task SpineHold(int g)
    {
        var how = SpineStance();
        WorldState.Set("choke3", how switch { SpineRoad.Stance.Charge => "charge", SpineRoad.Stance.Close => "close", _ => "hold" });
        var from = how switch { SpineRoad.Stance.Charge => SpineRoad.ChargeAt, SpineRoad.Stance.Close => SpineRoad.CloseAt, _ => SpineRoad.HoldAt };
        bool fresh = Spine != null && IsInstanceValid(Spine);
        while (Alive(g))
        {
            ClearEnemies();
            if (!fresh) await RaiseSpine(g, from);   // a save made after the talk, or another try
            fresh = false;
            if (!Alive(g) || Spine == null || !IsInstanceValid(Spine)) return;
            _kid.TeleportTo(Spine.W(from + Vector3.Up * 0.05f), Mathf.Pi);
            StoryAwareness.NewFight(_kid);
            FightObjective = StoryDraft.SpineGoal;
            Fighting = true; _died = false; HuntAll = false;
            Spine.Begin(how);
            while (Alive(g) && !_died && IsInstanceValid(Spine) && !Spine.Dropped)
            {
                if (_skip) { _skip = false; Spine.DebugSettle(); break; }
                Objective = Spine.Left == 0 ? StoryDraft.SpineInside : $"{StoryDraft.SpineGoal} · {string.Format(StoryDraft.SpineCount, Spine.Through, Spine.Left)}";
                if (Spine.Left == 0 && _markers.Count == 0) Marker(Spine.W(SpineRoad.HomeAt), new Color("#F2C94C"), "");
                await Frame();
            }
            Fighting = false; ClearMarkers();
            if (!Alive(g) || !IsInstanceValid(Spine)) return;
            if (!_died) break;
            await Retry(g, Spine.W(SpineRoad.HomeAt));
        }
        if (!Alive(g)) return;
        SpineSettled(Spine);
        for (float t = 0f; t < 1.6f && Alive(g); t += (float)GetProcessDeltaTime()) await Frame();   // the gate comes down before anybody speaks
        ClearEnemies();
        await Scene(g, "mb_choke3_hulk", "");
        if (!Alive(g)) return;
        await CoverForBuild(g, "spine road");
        if (Alive(g)) { _kid.RespawnAt(_spineHome + Vector3.Up * 0.05f, _spineYaw); _kid.SetReturnPoint(_spineHome + Vector3.Up * 0.05f, _spineYaw); }
        CloseSpine(); _spineHomeSet = false;
        Remiris.UI.LoadVeil.LiftWhenSettled("spine road");
        await Frame();
    }

    /// <summary>What the night leaves behind for people to talk about.</summary>
    public static void SpineSettled(SpineRoad s)
    {
        WorldState.Set("spine.through", s.Through); WorldState.Set("spine.lost", s.Lost);
        void Mark(string flag, bool on) { if (on) StoryFlags.Set(flag); else StoryFlags.Clear(flag); }
        Mark("spine.all", s.Lost == 0); Mark("spine.few", s.Through * 2 < s.Carts.Count);
        Mark("spine.silenced", s.Ringers.Count > 0 && s.Silenced == s.Ringers.Count); Mark("spine.hulk_loose", s.HulkLoose);
        Mark("spine.fed", s.FedCount >= Constants.SpineFedCounts); Mark("spine.snow", s.SnowDown);
        Mark("choke3.gate_closed_early", s.ByHand && s.Lost > 0 && s.ShutOut > 0);
        Charges.Remember(SpineFight, SpineKept(s.Through, s.Lost, s.Carts.Count), s.Through == 0);   // 12/31: the gate's first sight in the talk after it goes by the carts
        if (Encounters.Get(SpineFight) != null && !Encounters.Over(SpineFight)) Encounters.Report(SpineFight, "won");   // the act's own encounter is this fight
        if (Instance is { } c && IsInstanceValid(c)) c.SpineNights++;
        GD.Print($"[spine] {s.Now} through={s.Through}/{s.Carts.Count} shutOut={s.ShutOut} silenced={s.Silenced} fed={s.FedCount} snow={s.SnowDown} hulk={s.HulkLoose} byHand={s.ByHand} t={s.Seconds:0}s");
    }

    /// <summary>The share of the carts that came in, 0 to 100. It counts as whole only when no family was lost on the road.</summary>
    public static int SpineKept(int through, int lost, int carts)
    {
        int kept = carts <= 0 ? 0 : Mathf.RoundToInt(100f * through / carts);
        return lost > 0 ? Mathf.Min(kept, Constants.ChargeWhole - 1) : kept;
    }

    void CloseSpine()
    {
        if (Spine != null && IsInstanceValid(Spine)) { Speakers.Remove(Spine.Kessel); Speakers.Remove(Spine.Captain); Spine.QueueFree(); }
        Spine = null;
    }
}
