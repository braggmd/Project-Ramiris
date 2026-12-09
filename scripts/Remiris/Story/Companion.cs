using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Coop;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>Oriid, 12/02/2026: a companion follows the player and can die. Before the companion oath that death is
/// final. After the oath their soul stays tied to the player (a regressor): the body turns to stone like anyone's,
/// but the soul goes to a place the player can sense, walk to and claim, and the companion comes back.
/// Who the companion is has not been chosen, so this one is a stand-in with a placeholder name. Their fighting is
/// simple on purpose: follow, close with the nearest foe, strike on a timer, get hit back now and then.
/// Everything here is [DRAFT - Claude]; numbers are PROTOTYPE [GUESS].</summary>
public partial class Companion : CompanionActor
{
    public const string Id = "kaelin";
    public const string DisplayName = "Kaelin";   // Kaelin Windreed from the story notes [DRAFT - Claude]; she favours Thrum
    public const string FlagRecruited = "companion." + Id + ".recruited";
    public const string FlagOath = "companion." + Id + ".oath";
    public const string FlagDead = "companion." + Id + ".dead";     // died before the oath: gone for good
    public const string FlagSoul = "companion." + Id + ".soul";     // died after the oath: waiting to be claimed

    public static Companion Instance { get; private set; }
    public static bool Recruited => StoryFlags.Has(FlagRecruited);
    public static bool OathSworn => StoryFlags.Has(FlagOath);
    public static bool LostForGood => StoryFlags.Has(FlagDead);
    public static bool SoulWaiting => StoryFlags.Has(FlagSoul);
    public static bool CanWalkBeside => Recruited && !LostForGood && !SoulWaiting;

    public float Health { get; private set; } = Constants.CompanionHealth;
    public float MaxHealth => Constants.CompanionHealth;
    /// <summary>v9 combat round 4: which of the five this body fights as (CompanionCombat roles). The stand-in is Kaelin.</summary>
    public string Who
    {
        get => _who;
        set { _who = value; if (GetNodeOrNull<HumanRig>("Human") is HumanRig rig) Remiris.Art.ProxyRig.Dress(rig, value); }
    }
    string _who = Id;
    public CompanionCombat Combat { get; private set; }
    /// <summary>Seized by a Binder: she cannot move or strike until the hold is broken.</summary>
    public bool Held;
    public int Strikes { get; private set; }
    public void CountStrike() => Strikes++;
    public int HitsTaken { get; private set; }
    public EnemyAI Foe { get; private set; }
    PlayerController _p;
    float _swingT;
    readonly RandomNumberGenerator _rng = new() { Seed = 9107 };

    public static Companion SpawnBeside(Node root, PlayerController p)
    {
        if (Instance != null && IsInstanceValid(Instance)) return Instance;
        if (!CanWalkBeside || p == null) return null;
        var c = new Companion { Name = "Companion_" + Id, _p = p };
        root.AddChild(c);
        c.GlobalPosition = p.GlobalPosition + p.GlobalBasis * new Vector3(1.6f, 0f, 1.2f);
        var rig = HumanRig.MakeNpc(c, 1.62f, new HumanRig.Look { Shirt = new Color("#6E7C6C"), Pants = new Color("#4A5248"), Skirt = new Color("#5E6C5C"), Hair = new Color("#C8B89A"), HairStyle = "long", Eyes = new Color("#8A9A8A"), Shards = true, Barefoot = true });   // Kaelin (bible DRAFT): small, grey-green robes, bare feet, Whisper Shards at the wrist
        Remiris.Art.ProxyRig.Dress(rig, c.Who);   // v9 art swap (DRAFT)
        c.AddChild(new Label3D
        {
            Name = "Tag",
            Text = DisplayName,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 30,
            PixelSize = 0.005f,
            OutlineSize = 8,
            Position = new Vector3(0, 2.1f, 0),
            Modulate = new Color(0.75f, 1f, 0.85f),
        });
        c.AddToGroup("ally");
        c.Combat = CompanionCombat.Attach(c, p);
        return c;
    }

    public override void _EnterTree() { base._EnterTree(); Instance = this; }
    public override void _ExitTree() { base._ExitTree(); if (Instance == this) Instance = null; }

    static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);

    public override void _Process(double delta)
    {
        if (!Alive || _p == null || !IsInstanceValid(_p)) return;
        float d = (float)delta;
        if (Down) { DownTick(d); return; }
        MendTick(d);
        if (Held) return;
        // the player was moved a long way (an arena, a respawn): step out beside them
        if (GlobalPosition.DistanceTo(_p.GlobalPosition) > Constants.CompanionLeash) GlobalPosition = _p.GlobalPosition + _p.GlobalBasis * new Vector3(1.6f, 0f, 1.2f);
        if (Combat != null && Combat.Drive(d)) { Foe = Combat.Target; return; }   // v9 combat round 4: role-based fighting
        Foe = Combat != null ? null : NearestFoe();   // v9 AI: with a combat head, nothing to fight means follow (never the duel's Warden)
        Vector3 goal; float stop, pace = 1f;
        if (Foe != null) { goal = Foe.GlobalPosition; stop = Constants.CompanionReach; }
        else if (Combat != null) { goal = Combat.LifeGoal(d, out pace); stop = 0.3f; }   // v9 living world r7: sneak, fires, shelter, towns, idle (CompanionLife.cs)
        else { goal = _p.GlobalPosition; stop = Constants.CompanionFollow; }
        if ((_navLook -= d) <= 0f) { _navLook = 2f; Remiris.AI.AiNav.EnsureAround(this, GlobalPosition); }   // towns and camps get a mesh as she walks
        var aim = Foe == null ? _nav.Next(this, goal, d) : goal;   // v9 AI r10: round walls on a baked mesh, not through them
        var to = Flat(aim - GlobalPosition);
        if (aim != goal && to.Length() <= stop) to = Flat(goal - GlobalPosition);
        if (to.Length() > stop)
        {
            var step = to.Normalized() * Mathf.Min(to.Length() - stop, Constants.CompanionSpeed * pace * d);
            GlobalPosition = new Vector3(GlobalPosition.X + step.X, Mathf.Lerp(GlobalPosition.Y, goal.Y, Mathf.Min(1f, d * 6f)), GlobalPosition.Z + step.Z);
        }
        if (Foe == null && to.Length() <= stop + 0.05f && Combat?.FaceAt is { } face && Flat(face - GlobalPosition).LengthSquared() > 0.01f) LookAt(GlobalPosition + Flat(face - GlobalPosition).Normalized(), Vector3.Up);
        else if (to.LengthSquared() > 0.01f) LookAt(GlobalPosition + to.Normalized(), Vector3.Up);
        _swingT -= d;
        if (Foe != null && to.Length() <= Constants.CompanionReach + 0.4f && _swingT <= 0f)
        {
            _swingT = Constants.CompanionSwingEvery;
            Strikes++;
            Foe.Health.Damage(Constants.CompanionDamage, this);
            // foes are busy with the player, but one that is struck swings back now and then
            if (_rng.Randf() < Constants.CompanionHitBackChance) TakeHit(Foe.Def.AttackDamage * Constants.CompanionHitBackShare, Vector3.Zero, Foe);
        }
    }

    readonly Remiris.AI.AiNav.Follower _nav = new();
    float _navLook;
    public int NavRepaths => _nav.Repaths;

    EnemyAI NearestFoe()
    {
        EnemyAI best = null; float bestD = Constants.CompanionSight;
        foreach (var n in GetTree().GetNodesInGroup("enemy"))
        {
            if (n is not EnemyAI e || !IsInstanceValid(e) || e.State == AiState.Dead || e.Dormant || e.Health == null || e.Health.IsDead) continue;
            if (e.Target == null) continue;   // only foes that are in the fight
            float dist = Flat(e.GlobalPosition - GlobalPosition).Length();
            if (dist < bestD) { bestD = dist; best = e; }
        }
        return best;
    }

    public new void TakeHit(float damage, Vector3 knockback, Node source)
    {
        if (!Alive || damage <= 0f || Down && source != null) return;
        HitsTaken++;
        Health -= damage;
        if (Health > 0f) return;
        // combat 12/04: in an ordinary fight a companion goes down; death is for story moments (no source) or when
        // Oriid's card says any fight can kill (DeathInFights)
        if (source == null || DeathInFights) Die(); else GoDown();
    }

    // ------------------------------------------------------------------ down and back up (combat 12/04)
    /// <summary>True: a companion at zero health in any fight turns to stone (the old rule). False: they go down.</summary>
    public static bool DeathInFights;
    public bool Down { get; private set; }
    public int Downs { get; private set; }
    public int Revives { get; private set; }
    public float ReviveHeld { get; private set; }
    float _quietT;
    public string Name_ => string.IsNullOrEmpty(Who) ? DisplayName : char.ToUpper(Who[0]) + Who[1..];

    void GoDown()
    {
        Down = true; Downs++; Health = 0f; Held = false; ReviveHeld = 0f; _quietT = 0f;
        foreach (var n in new[] { "Human", Remiris.Art.ProxyArt.LookName }) if (GetNodeOrNull<Node3D>(n) is { } body) body.RotationDegrees = new Vector3(-70f, 0f, 0f);   // on the ground
        RemoveFromGroup("ally");
        _p?.Post($"{Name_} is down. Get to {(Who is "rhen" or "wade" ? "his" : "her")} side and help {(Who is "rhen" or "wade" ? "him" : "her")} up.");   // no control names (Oriid's rule)
        Remiris.Story.CombatBarks.Callout(Who, "self_down", this);
    }

    void StandUp(float share)
    {
        Down = false; Revives++; Health = MaxHealth * share; ReviveHeld = 0f;
        foreach (var n in new[] { "Human", Remiris.Art.ProxyArt.LookName }) if (GetNodeOrNull<Node3D>(n) is { } body) body.RotationDegrees = Vector3.Zero;
        AddToGroup("ally");
        Remiris.Story.CombatBarks.Callout(Who, "revived", this);
    }

    /// <summary>Down: the player holding Use beside them for CompanionReviveSeconds lifts them; when no foe is in the fight
    /// for CompanionReviveQuiet they get up on their own.</summary>
    void DownTick(float d)
    {
        bool near = _p != null && IsInstanceValid(_p) && Flat(_p.GlobalPosition - GlobalPosition).Length() <= Constants.CompanionReviveReach;
        bool hold = near && (ReviveInput?.Invoke() ?? Input.IsActionPressed(InputActions.Use));
        ReviveHeld = hold ? ReviveHeld + d : 0f;
        if (ReviveHeld >= Constants.CompanionReviveSeconds) { StandUp(Constants.CompanionReviveShare); return; }
        _quietT = NearestFoe() == null ? _quietT + d : 0f;
        if (_quietT >= Constants.CompanionReviveQuiet) StandUp(Constants.CompanionReviveShare);
    }
    /// <summary>Tests and co-op: who is holding the revive input (default: P1's Use).</summary>
    public System.Func<bool> ReviveInput;

    /// <summary>Out of a fight a companion's wounds close (they never carried hurt from fight to fight before 12/04).</summary>
    void MendTick(float d)
    {
        if (Health >= MaxHealth || Foe != null) { _calmT = 0f; return; }
        _calmT += d;
        if (_calmT >= Constants.CompanionMendDelay) Health = Mathf.Min(MaxHealth, Health + MaxHealth * Constants.CompanionMendPerSec * d);
    }
    float _calmT;

    /// <summary>Tests and story beats: kill the companion now.</summary>
    public void DebugKill() => TakeHit(99999f, Vector3.Zero, null);

    void Die()
    {
        Alive = false; Health = 0f;
        bool oath = OathSworn;
        StoryFlags.Set(oath ? FlagSoul : FlagDead);
        // the body goes the way every body goes: a flash, then white stone in the pose it fell in
        var flash = new OmniLight3D { LightColor = new Color("#FFF1C9"), LightEnergy = Constants.SoulFlashEnergy, OmniRange = 6f, Position = new Vector3(0, 0.9f, 0) };
        AddChild(flash);
        flash.CreateTween().TweenProperty(flash, "light_energy", 0f, Constants.SoulFlashTime);
        var stone = new StandardMaterial3D { AlbedoColor = new Color("#E9E6DF"), Roughness = 0.95f };
        foreach (var n in FindChildren("*", "MeshInstance3D", true, false)) if (n is MeshInstance3D m) m.MaterialOverride = stone;
        if (GetNodeOrNull<Label3D>("Tag") is { } tag) tag.Text = oath ? DisplayName + "\n(her soul waits for you)" : DisplayName + "\n(gone)";
        RemoveFromGroup("ally");
        AddToGroup("calcified");
        _p?.Post(oath ? $"{DisplayName} has fallen. The oath holds her soul. Find it." : $"{DisplayName} is dead.");
        Remiris.Audio.AudioHooks.Play("story_card");
    }

    /// <summary>The oath-bound soul is claimed: the stone body goes and the companion walks again.</summary>
    public static Companion ClaimSoul(Node root, PlayerController p)
    {
        if (!SoulWaiting) return null;
        StoryFlags.Clear(FlagSoul);
        if (Instance != null && IsInstanceValid(Instance)) { var old = Instance; Instance = null; old.QueueFree(); }
        WorldState.Add("companion." + Id + ".returns");
        return SpawnBeside(root, p);
    }

    public static string JournalLine => !Recruited ? "" : LostForGood ? $"{DisplayName}: dead. There was no oath to hold her."
        : SoulWaiting ? $"{DisplayName}: fallen. Her soul waits where the Ring's light gathers."
        : OathSworn ? $"{DisplayName}: at your side, oath-bound" : $"{DisplayName}: at your side";
}
