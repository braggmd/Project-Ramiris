using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>[DRAFT - Claude, combat 12/04] The three Warden captains as recurring rivals (story vault Warden_rivals_v1;
/// Oriid 12/04: Wardens never turn, flee or surrender). Each captain is a Warden with its own kit, met several times:
///   Ysgar, the First Fang (a Warden): his crook-halberd's hook. In reach but not at his side, he winds the crook (a perilous
///          sweep tell) and drags the player in front of him, staggered. Dodge it or step inside it.
///   Hessa, the Widow (a Herald): her bone horn calls the pack in waves (HessaWaves), then she drops the horn and fights
///          alone as a Warden, faster for it.
///   Korrund, the Wall (a Paviser): his tower shield turns blows from the front (the Paviser's pavise), he braces when
///          struck on it, his two chained shield Hulks charge on his order, and his death unchains them. At a district gate
///          he holds a clock (HoldSeconds): it running out while he stands sets warden.korrund.held.
/// The Warden layer keeps the Law (talk, honour duel, one mercy, no back, struck_first). This adds the record and the
/// endings of each meeting: whether the player struck first, was spared, stood for the weak. A captain's last duel
/// (LastDuels) is to the death (no mercy), and its last line and flags follow the record: Ysgar worthy (his cloth),
/// Hessa proved_wrong. Art: Dress = ProxyFoe.DressCaptain, Play = ProxyFoe.PlayCaptain, Arena = ProxyProps.Arena.</summary>
public partial class CaptainDuel : Node
{
    public static readonly string[] Ids = { "ysgar", "hessa", "korrund" };
    /// <summary>The body each captain fights in.</summary>
    public static string BodyFor(string id) => id switch { "hessa" => "thrall_herald", "korrund" => "thrall_paviser", _ => "thrall_warden" };
    public static string NameOf(string id) => id switch { "ysgar" => "Ysgar, the First Fang", "hessa" => "Hessa, the Widow", "korrund" => "Korrund, the Wall", _ => id };
    /// <summary>Each captain's last duel (Warden_rivals_v1): to the death.</summary>
    public static readonly Dictionary<string, string> LastDuels = new() { ["enc_1_12"] = "ysgar", ["enc_4_04"] = "hessa", ["enc_2_11"] = "korrund" };   // Oriid 12/16 (option B): Wardens never flee, so Ysgar's and Korrund's first duels are their last
    public static bool IsLast(string encounter, string id) => LastDuels.TryGetValue(encounter ?? "", out var c) && c == id;

    // ---- art hooks (captain art patch 0001), wired at boot
    public static Action<EnemyAI> Dress;
    public static Action<EnemyAI, string> Play;
    public static Func<Node, string, Node3D> Arena;

    // ---- the record
    static bool Has(string id, string what) => StoryFlags.Has($"warden.{id}.{what}");
    /// <summary>The player never struck this captain first while it spoke.</summary>
    public static bool Clean(string id) => !Has(id, "struck_first");
    /// <summary>The levels and story threads call this when the player stands for someone weaker in front of a captain.</summary>
    public static void StoodForWeak(string id) => StoryFlags.Set($"warden.{id}.stood");

    public string Id = "";
    public EnemyAI Body;
    public bool Last;
    /// <summary>Korrund at a district gate: seconds he must hold; 0 = no clock.</summary>
    public float HoldSeconds;
    public float Clock { get; private set; }
    public bool Held { get; private set; }
    public event Action OnHeld;
    public string LastLine { get; private set; } = "";
    public string OpenLine { get; private set; } = "";
    public int Hooks { get; private set; }
    public int HookPulls { get; private set; }
    public bool HornDropped { get; private set; }
    public int Braces { get; private set; }
    public readonly List<string> Played = new();
    /// <summary>Hessa's waves: who answers the horn (defaults to two thralls at her back).</summary>
    public Func<EnemyAI, int, IEnumerable<EnemyAI>> Waves;
    bool _opened, _lastStand, _dead;
    int _spares, _blocks;
    float _hookCd = Constants.YsgarHookFirst, _hookWind, _braceCd;

    public static CaptainDuel Attach(EnemyAI body, string id, bool last = false)
    {
        if (body == null || !IsInstanceValid(body) || string.IsNullOrEmpty(id)) return null;
        var c = new CaptainDuel { Name = "CaptainDuel", Id = id, Body = body, Last = last };
        body.WardenId = id;
        body.LastDuel = last;
        body.SetMeta("captain", id);
        body.AddChild(c);
        Dress?.Invoke(body);
        if (id == "hessa") { body.WavesLeft = Constants.HessaWaves; body.WaveCaller = (h, n) => c.CallWave(h, n); }
        if (id == "korrund") body.Post = body.GlobalPosition;
        if (id == "korrund" && last)
        {   // 12/30: his duel at the house door. The pavise is the hard part, so his blows and his health give a little
            body.BlowScale = Constants.KorrundLastBlow;
            body.Health.Rescale(body.Health.MaxHealth * Constants.KorrundLastHealth);
        }
        body.Health.OnDeath += _ => c.Fell();
        c._firstMeet = !StoryFlags.Has($"warden.{id}.met");
        StoryFlags.Set($"warden.{id}.met");
        return c;
    }

    /// <summary>Spawn a captain for a duel at a point, facing the player, and start its challenge.</summary>
    public static CaptainDuel Spawn(Node parent, string id, Vector3 at, Node3D player, bool last = false, float talk = 2.5f)
    {
        var face = player != null ? Mathf.Atan2(at.X - player.GlobalPosition.X, at.Z - player.GlobalPosition.Z) : 0f;   // Forward = (-sin, -cos): it faces the player
        var e = EnemyAI.Spawn(parent, BodyFor(id), at, face, null, "captain");
        var c = Attach(e, id, last);
        e.SetMeta("kind", BodyFor(id)); e.SetMeta("boss", "true");
        if (talk > 0f) c.Talk = talk;
        return c;
    }
    public float Talk;

    void Say(string line) { LastLine = line; if (Body != null && IsInstanceValid(Body)) Remiris.Story.CombatBarks.Bubble_(Body, line); }
    /// <summary>The story thread's line for an event (EndgameLines, by the record); the built-in line if the file has none.
    /// Key moments clear the one-speaker gap first.</summary>
    bool Line(string ev, string fallback = null, bool key = false, string record = null)
    {
        if (key) Remiris.Story.CombatBarks.ResetTimers();
        if (Remiris.Story.EndgameLines.Captain(Id, ev, Body, _firstMeet, Last, record)) { LastLine = Remiris.Story.EndgameLines.Last; return true; }
        if (fallback != null) { Say(fallback); return true; }
        return false;
    }
    bool _firstMeet, _bestedSaid;
    int _orders, _clockSaid;
    void Anim(string what) { Played.Add(what); if (Body != null && IsInstanceValid(Body)) Play?.Invoke(Body, what); }

    public override void _PhysicsProcess(double delta) => Step((float)delta);

    public void Step(float d)
    {
        if (_dead || Body == null || !IsInstanceValid(Body) || Body.Health.IsDead) return;
        if (!_opened && Body.Target != null) Open();
        if (Body.Spares > _spares) { _spares = Body.Spares; Anim("spare"); Line("spare", key: true); }
        if (Body.Bested && !_bestedSaid) { _bestedSaid = true; Anim("spare"); Line("bested", key: true); }   // 12/16: an early duel won
        if (!_lastStand && Body.Health.Current < Body.Health.MaxHealth * 0.25f) { _lastStand = true; Anim("last_stand"); Line("last_stand", key: true); }
        switch (Id)
        {
            case "ysgar": HookTick(d); break;
            case "hessa": HornTick(); break;
            case "korrund": WallTick(d); break;
        }
    }

    /// <summary>The challenge, said once when the captain first has the player.</summary>
    void Open()
    {
        _opened = true;
        if (Talk > 0f) Body.BeginTalk(Talk);
        Anim("challenge");
        bool clean = Clean(Id);
        OpenLine = (Id, Last, clean) switch
        {
            ("ysgar", true, true) => "I give you your name. Few of your kind have one.",
            ("ysgar", true, false) => "Come then, city-thing. Let us end it.",
            ("ysgar", false, _) => StoryFlags.Has("warden.ysgar.spared_player") ? "One mercy. You've had it." : "Look at me when you do it.",
            ("hessa", _, _) => Last ? "No more horns after this one." : "I could have taken them. That isn't how it's done.",
            ("korrund", _, _) => Last ? "I hold. That's what I am." : "Your walls. My wall. We'll see.",
            _ => "",
        };
        if (Line("open", OpenLine.Length > 0 ? OpenLine : null, key: true)) OpenLine = LastLine;
    }

    // ---- Ysgar: the crook
    bool _hookArmed;
    void HookTick(float d)
    {
        var p = Body.Target?.Body as Remiris.Player.PlayerController;
        if (p == null || !IsInstanceValid(p) || Body.Talking || Body.Leaving) return;
        var to = p.GlobalPosition - Body.GlobalPosition; to.Y = 0f;
        float dist = to.Length();
        if (_hookWind > 0f)
        {
            _hookWind -= d;
            Body.BossPeril = Peril.Sweep; Body.BossUnblockable = true;
            Body.BossTellLeft = Mathf.Max(0.001f, _hookWind); Body.BossTellTotal = Constants.YsgarHookWindup;
            if (Body.State is AiState.Stunned or AiState.Staggered || Body.PostureBroken) { _hookWind = 0f; _hookArmed = false; ClearTell(); return; }
            if (_hookWind <= 0f)
            {
                ClearTell();
                _hookArmed = false;
                bool inSweep = dist >= Constants.YsgarHookMin * 0.5f && dist <= Constants.YsgarHookReach + 0.5f && Body.Forward.Dot(to.Normalized()) > 0.3f;
                bool caught = inSweep && !p.Invulnerable && !p.Movement.IsDodging && !Remiris.AI.EnemyAI.PlayerDown(Body.Target);
                if (!caught) Line("hook_dodged");
                if (caught)
                {
                    HookPulls++;
                    var at = Body.GlobalPosition + to.Normalized() * Constants.YsgarHookPullTo;
                    p.GlobalPosition = at with { Y = p.GlobalPosition.Y };
                    p.TakeHit(Constants.YsgarHookDamage * Remiris.Systems.DifficultyRows.FoeDamageMult(!p.ChildMode), -to.Normalized() * 2f, Body);
                    p.Stagger(Constants.YsgarHookStagger, Vector3.Zero);
                }
                _hookCd = Constants.YsgarHookGap;
            }
            return;
        }
        _hookCd -= d;
        if (_hookCd <= 0f && dist >= Constants.YsgarHookMin && dist <= Constants.YsgarHookReach && Body.State is not (AiState.Windup or AiState.Strike or AiState.Stunned or AiState.Staggered))
        {
            _hookWind = Constants.YsgarHookWindup; _hookArmed = true; Hooks++;
            Anim("hook");
            Line("hook");
            Remiris.Audio.AudioHooks.Play("perilous_sweep", Body.GlobalPosition);
        }
    }
    void ClearTell() { Body.BossPeril = Peril.None; Body.BossUnblockable = false; Body.BossTellLeft = 0f; }
    /// <summary>Tests: wind the crook now.</summary>
    public void DebugHook() { _hookCd = 0f; }

    // ---- Hessa: the horn, then alone
    IEnumerable<EnemyAI> CallWave(EnemyAI h, int n)
    {
        Anim("horn");
        Remiris.Story.EndgameLines.CaptainIndexed("hessa", "wave", n - 1, h);
        if (Waves != null) return Waves(h, n);
        var list = new List<EnemyAI>();
        for (int i = 0; i < 2; i++)
        {
            float a = (n * 2 + i) * 1.3f;
            var at = h.GlobalPosition + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 6f;
            list.Add(EnemyAI.Spawn(h.GetParent(), "thrall", at, 0f));
        }
        return list;
    }
    void HornTick()
    {
        if (HornDropped || Body.WavesLeft != 0 || Body.Sounding) return;
        HornDropped = true;
        Body.RankOverride = WardenRank.Warden;   // no more hanging back: she closes and fights
        Body.BossSpeed *= Constants.HessaAloneSpeed;
        Anim("drop_horn");
        Line("horn_drop", "Enough horns. Alone, then.", key: true);
    }

    // ---- Korrund: the wall
    void WallTick(float d)
    {
        _braceCd -= d;
        if (Body.PaviseBlocks > _blocks)
        {
            _blocks = Body.PaviseBlocks;
            if (_braceCd <= 0f) { _braceCd = 3f; Braces++; Anim("brace"); Line("brace"); }
        }
        if (Body.Orders > _orders) { _orders = Body.Orders; Line("order_charge"); }
        if (HoldSeconds > 0f && !Held)
        {
            Clock += d;
            if (_clockSaid == 0 && Clock >= HoldSeconds * 0.5f) { _clockSaid = 1; Line("clock_half", key: true); }
            if (_clockSaid == 1 && Clock >= HoldSeconds * 0.85f) { _clockSaid = 2; Line("clock_last", key: true); }
            if (Clock >= HoldSeconds) { Held = true; StoryFlags.Set("warden.korrund.held"); Line("held", "The wall holds.", key: true); OnHeld?.Invoke(); }
        }
    }

    // ---- the fall: never yields; the last line follows the record
    void Fell()
    {
        if (_dead) return;
        _dead = true;
        bool clean = Clean(Id);
        switch (Id)
        {
            case "ysgar":
                if (clean && (Last || StoryFlags.Has("warden.ysgar.dueled")))
                {
                    StoryFlags.Set("warden.ysgar.worthy");
                    if (Remiris.Systems.Items.Known("ysgar_cloth")) Remiris.Systems.Items.Give("ysgar_cloth", 1);
                    Line("fall", "Wear it. Tell your King a wolf fell standing.", key: true);
                    string fallLine = LastLine;
                    Line("cloth_narr", key: true);
                    LastLine = fallLine;
                }
                else Line("fall", "Tell your King a wolf fell standing.", key: true, record: clean ? "spared" : null);   // clean but no duel yet: no cloth
                break;
            case "hessa":
                if (clean) StoryFlags.Set("warden.hessa.proved_wrong");
                Line("fall", clean ? "Your kind is soft. You were... less soft." : "As I said. Your kind.", key: true);
                break;
            case "korrund":
            {
                Line("fall", "Something... got through.", key: true);
                string fallLine = LastLine;
                Line("hulks_freed", key: true);
                LastLine = fallLine;
                break;
            }
        }
        Remiris.Story.EndgameLines.CompanionOnFall(Id);
        if (Body != null && IsInstanceValid(Body) && Body.GetParent() is Node par)
            Remiris.Feedback.DamageNumber.SpawnText(par, Body.GlobalPosition + Vector3.Up * 2.6f, LastLine, new Color("#E8D9C0"));
    }
}
