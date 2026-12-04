using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.AI;

/// <summary>How a wild animal meets the player (data/world/ecology.json "temper"). None = not wildlife (the usual AI).</summary>
public enum WildTemper { None, Skittish, Herd, HerdFighter, Defensive, Territorial, Predator }

/// <summary>
/// v9 combat round 6: wildlife and the great beasts as real fights [DRAFT - Claude, PROTOTYPE numbers in Constants].
/// A wild body (spawned with the tag "eco:&lt;creature&gt;") keeps to itself until its temper says otherwise:
/// skittish things bolt when the player comes near; a herd grazes, and when one is hurt the deer scatter while the
/// bison and Thunderhoof turn and fight; a boar fights when cornered or struck; a bear holds its ground in its radius;
/// wolves keep off by day and hunt at night. Once roused it fights with its own kit (tells and posture like any foe),
/// and settles again when the player leaves. A Volt mark calms a Thunderhoof herd; a broken posture calms a Windstrider,
/// and killing one costs the Windborne's standing (nomads). Most animals break off and run when badly hurt.
/// </summary>
public partial class EnemyAI
{
    /// <summary>creature id → (EnemyDef id, temper, territory radius). Ecology ids, with the art set names as aliases.</summary>
    public static readonly Dictionary<string, (string Def, WildTemper Temper, float Radius)> Wildlife = new()
    {
        ["rabbit"] = ("wl_small", WildTemper.Skittish, 0f),
        ["fox"] = ("wl_small", WildTemper.Skittish, 0f),
        ["marmot"] = ("wl_small", WildTemper.Skittish, 0f),
        ["coyote"] = ("wl_small", WildTemper.Skittish, 0f),
        ["lynx"] = ("wl_small", WildTemper.Skittish, 0f),
        ["red_deer"] = ("wl_deer", WildTemper.Herd, 0f),
        ["caribou"] = ("wl_deer", WildTemper.Herd, 0f),
        ["pronghorn"] = ("wl_deer", WildTemper.Herd, 0f),
        ["elk"] = ("wl_deer", WildTemper.Herd, 0f),
        ["bison"] = ("wl_bison", WildTemper.HerdFighter, 0f),
        ["muskox"] = ("wl_bison", WildTemper.HerdFighter, 0f),
        ["wild_boar"] = ("wl_boar", WildTemper.Defensive, 0f),
        ["wolverine"] = ("wl_boar", WildTemper.Defensive, 0f),
        ["gray_wolf"] = ("wl_wolf", WildTemper.Predator, 0f),
        ["brown_bear"] = ("wl_bear", WildTemper.Territorial, 20f),
        ["moose"] = ("wl_bison", WildTemper.Territorial, 14f),
        ["thunderhoof_bison"] = ("wl_thunderhoof", WildTemper.HerdFighter, 0f),
        ["windstrider"] = ("wl_windstrider", WildTemper.HerdFighter, 0f),
        // Azure Expanse charged fauna (12/04; kits in ChargedFauna.cs). The sky whale is never hunted, so it has no row.
        ["luminous_koi"] = ("wl_small", WildTemper.Skittish, 0f),
        ["reef_warden"] = ("wl_reef_warden", WildTemper.Territorial, 14f),
        ["azure_drake"] = ("wl_azure_drake", WildTemper.Predator, 0f),
        ["abyssal_siren"] = ("wl_abyssal_siren", WildTemper.Predator, 0f),
        ["trench_behemoth"] = ("wl_trench_behemoth", WildTemper.Territorial, 30f),
        ["veil_phantom"] = ("wl_veil_phantom", WildTemper.Predator, 0f),
        ["barnacle_hulk"] = ("wl_barnacle_hulk", WildTemper.Defensive, 0f),
    };

    /// <summary>Ecology id → the art thread's wildlife set key in data/anim/cast_map.json.</summary>
    public static readonly Dictionary<string, string> WildArtKey = new()
    {
        // art 12/04: wolverine, muskox, moose, caribou, elk, pronghorn, marmot, coyote and lynx have their own bodies now
        ["gray_wolf"] = "grey_wolf", ["wild_boar"] = "boar", ["brown_bear"] = "bear", ["bison"] = "plains_bison", ["thunderhoof_bison"] = "thunderhoof",
    };

    public static string WildArtKeyOf(string creature) => creature != null && WildArtKey.TryGetValue(creature, out var k) ? k : creature;

    public string Creature => Tag != null && Tag.StartsWith("eco:") ? Tag[4..] : null;
    WildTemper? _temper;
    public WildTemper Temper => _temper ??= Creature != null && Wildlife.TryGetValue(Creature, out var w) ? w.Temper : WildTemper.None;
    public float WildRadius => Creature != null && Wildlife.TryGetValue(Creature, out var w) ? w.Radius : 0f;
    /// <summary>Roused: fighting the player with its kit.</summary>
    public bool Aggro { get; private set; }
    /// <summary>Calmed (a Volt mark on a Thunderhoof, a broken Windstrider): stands and lets the player near for a while.</summary>
    public bool Calmed => _calmT > 0f;
    public int Calms { get; private set; }
    public int Provokes { get; private set; }
    public bool BrokeOff { get; private set; }
    /// <summary>Tests: day or night for the predators (null = the city clock).</summary>
    public static bool? ForceNight;
    static bool Night => ForceNight ?? CityClock.Part == DayPart.Night;

    float _calmT, _settleT;
    int _breaksSeen;
    bool _wildHooked;
    AiState _wildLast;

    void WildHook()
    {
        if (_wildHooked) return;
        _wildHooked = true;
        Health.OnDamaged += (amt, src) =>
        {
            if (amt <= 0f || Health.IsDead) return;
            var from = src is Node3D n && IsInstanceValid(n) ? n.GlobalPosition : Target?.Body?.GlobalPosition ?? GlobalPosition - Forward;
            _calmT = 0f;
            if (Temper is WildTemper.Skittish or WildTemper.Herd) { RunFrom(from, Constants.WildSpookSeconds); Alarm(from); }
            else { Provoke(); Alarm(from); }
        };
        Health.OnDeath += _ =>
        {
            if (Def?.Id != "wl_windstrider") return;
            Remiris.Story.Standing.Add("nomads", -Constants.WindstriderKillStanding);   // Windborne law: killing one costs standing
            StoryFlags.Set("wild.windstrider.killed");
        };
        Host.OnStatusChanged += (h, id, added) =>
        {   // Volt calms a herd (ecology "answer": volt)
            if (!added || id != StatusIds.Charged || Def?.Id != "wl_thunderhoof" || Health.IsDead) return;
            CalmHerd();
        };
    }

    /// <summary>Rouse it: it fights the nearest player with its kit.</summary>
    public void Provoke()
    {
        if (Health.IsDead || Temper is WildTemper.None or WildTemper.Skittish or WildTemper.Herd) return;
        if (!Aggro) Provokes++;
        Aggro = true; _settleT = 0f; _calmT = 0f;
        Target = ChooseTarget() ?? Target;
        if (Target?.Body == null) return;
        Sense.Awareness = 1f; Sense.LastKnown = Target.Body.GlobalPosition; Sense.HasLastKnown = true; Sense.SinceSeen = 0f;
        if (State is not (AiState.Windup or AiState.Strike or AiState.Stunned or AiState.Staggered or AiState.Dead)) Enter(AiState.Chase);
    }

    void RunFrom(Vector3 from, float seconds)
    {
        Aggro = false;
        if (HasToken) AttackToken.Release(this);
        Spook(from, seconds);
    }

    /// <summary>The herd answers a hurt member: fighters turn on the player, the rest scatter.</summary>
    void Alarm(Vector3 from)
    {
        if (Temper is not (WildTemper.Herd or WildTemper.HerdFighter or WildTemper.Predator)) return;
        foreach (var e in Herd())
        {
            if (e.Temper is WildTemper.HerdFighter or WildTemper.Predator) e.Provoke();
            else e.RunFrom(from, Constants.WildSpookSeconds);
        }
    }

    IEnumerable<EnemyAI> Herd() => GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>()
        .Where(e => e != this && IsInstanceValid(e) && !e.Health.IsDead && e.Creature == Creature
                    && e.GlobalPosition.DistanceTo(GlobalPosition) <= Constants.WildHerdAlarm);

    public void Calm(float seconds)
    {
        if (Health.IsDead) return;
        Aggro = false; _calmT = seconds; Calms++;
        if (HasToken) AttackToken.Release(this);
        if (State is AiState.Chase or AiState.Approach or AiState.Circle or AiState.Windup or AiState.Strike or AiState.Recover) Enter(AiState.Idle);
    }

    void CalmHerd()
    {
        Calm(Constants.WildCalmSeconds);
        foreach (var e in Herd()) e.Calm(Constants.WildCalmSeconds);
    }

    /// <summary>The wildlife tick. True = it handled the frame (grazing, bolting, calmed); false = it fights with the usual AI.</summary>
    bool WildTick(float d, float sf)
    {
        if (Temper == WildTemper.None) return false;
        WildHook();
        // the Windstrider: a broken posture calms it (the Windborne way to settle a wild one)
        if (PostureBreaks > _breaksSeen) { _breaksSeen = PostureBreaks; if (Def.Id == "wl_windstrider" && !Health.IsDead) { Calm(Constants.WildCalmSeconds); StoryFlags.Set("wild.windstrider.calmed"); } }
        if (State is AiState.Dead or AiState.Stunned or AiState.Staggered) return false;
        Target ??= ChooseTarget();
        var tb = Target?.Body;
        float dist = tb != null && IsInstanceValid(tb) ? Flat(tb.GlobalPosition - GlobalPosition).Length() : float.MaxValue;
        var from = tb != null && IsInstanceValid(tb) ? tb.GlobalPosition : GlobalPosition - Forward;
        // badly hurt: most animals break off and run (a bear in its ground, and the great beasts, fight on)
        if (Aggro && !BrokeOff && Health.Current < Health.MaxHealth * Constants.WildBreakOffAt
            && Temper != WildTemper.Territorial && Def.Id is not ("wl_thunderhoof" or "wl_windstrider"))
        { BrokeOff = true; RunFrom(from, Constants.WildBreakOffSeconds); }

        if (_calmT > 0f) { _calmT -= d; if (!FleeTick(d, sf)) StandStill(); return true; }

        if (Aggro)
        {
            bool gone = Temper switch
            {
                WildTemper.Territorial => dist > WildRadius * 1.5f,
                WildTemper.Predator => !Night && dist > Constants.WildSettleRange,
                _ => dist > Constants.WildSettleRange,
            };
            _settleT = gone ? _settleT + d : 0f;
            if (_settleT >= Constants.WildSettleSeconds) { Aggro = false; _settleT = 0f; if (HasToken) AttackToken.Release(this); Enter(AiState.Idle); return true; }
            if (tb != null) { Sense.Awareness = 1f; Sense.LastKnown = tb.GlobalPosition; Sense.HasLastKnown = true; }
            WildMoveFx();
            return false;
        }

        if (!SpookedNow && !BrokeOff) switch (Temper)   // a running or beaten animal only turns again if struck
        {
            case WildTemper.Skittish: if (dist < Constants.WildSkittishRange) RunFrom(from, Constants.WildSpookSeconds); break;
            case WildTemper.Defensive: if (dist < Constants.WildCornerRange) Provoke(); break;
            case WildTemper.Territorial: if (dist < WildRadius) Provoke(); break;
            case WildTemper.Predator:
                if (Night) { if (dist < Constants.WildHuntRange) { Provoke(); Alarm(from); } }
                else if (dist < Constants.WildPredatorDayGap) RunFrom(from, Constants.WildSpookSeconds * 0.6f);
                break;
        }
        if (Aggro) return false;
        if (FleeTick(d, sf)) return true;
        StandStill();
        return true;
    }

    void StandStill()
    {
        if (State is not (AiState.Idle or AiState.Patrol)) Enter(AiState.Idle);
        _desired = Vector3.Zero;
    }

    /// <summary>The Thunderhoof's stomp throws a charge onto the ground round it.</summary>
    void WildMoveFx()
    {
        if (State == AiState.Strike && _wildLast != AiState.Strike && Def.Id == "wl_thunderhoof" && CurMove?.Id == "stomp")
            ElementWorld.ApplyElementAt(GlobalPosition, Polarity.Electrostatic, 1f, Constants.ThunderhoofStompRadius, this);
        _wildLast = State;
    }
}
