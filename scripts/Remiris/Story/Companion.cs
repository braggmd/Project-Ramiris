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
        var rig = HumanRig.MakeNpc(c, 1.7f, new HumanRig.Look { Shirt = new Color("#3F6B5A"), Pants = new Color("#2A2A30"), Hair = new Color("#5A3A2A") });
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
        if (!Alive || _p == null || !IsInstanceValid(_p) || Held) return;
        float d = (float)delta;
        // the player was moved a long way (an arena, a respawn): step out beside them
        if (GlobalPosition.DistanceTo(_p.GlobalPosition) > Constants.CompanionLeash) GlobalPosition = _p.GlobalPosition + _p.GlobalBasis * new Vector3(1.6f, 0f, 1.2f);
        if (Combat != null && Combat.Drive(d)) { Foe = Combat.Target; return; }   // v9 combat round 4: role-based fighting
        Foe = Combat != null ? null : NearestFoe();   // v9 AI: with a combat head, nothing to fight means follow (never the duel's Warden)
        Vector3 goal; float stop;
        if (Foe != null) { goal = Foe.GlobalPosition; stop = Constants.CompanionReach; }
        else if (Combat != null) { goal = Combat.FollowSlot(); stop = 0.3f; }
        else { goal = _p.GlobalPosition; stop = Constants.CompanionFollow; }
        var to = Flat(goal - GlobalPosition);
        if (to.Length() > stop)
        {
            var step = to.Normalized() * Mathf.Min(to.Length() - stop, Constants.CompanionSpeed * d);
            GlobalPosition = new Vector3(GlobalPosition.X + step.X, Mathf.Lerp(GlobalPosition.Y, goal.Y, Mathf.Min(1f, d * 6f)), GlobalPosition.Z + step.Z);
        }
        if (to.LengthSquared() > 0.01f) LookAt(GlobalPosition + to.Normalized(), Vector3.Up);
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
        if (!Alive || damage <= 0f) return;
        HitsTaken++;
        Health -= damage;
        if (Health <= 0f) Die();
    }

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
