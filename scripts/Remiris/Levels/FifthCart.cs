using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>12/31 [DRAFT - Claude, PROTOTYPE numbers]: the fifth street (Chapter 2, after "ch2_tally_ida"). Ida: "I can find you three cloaks for
/// five streets. You'll have to be the fourth, and we'll have to be lucky about the fifth." One cart of censers rolls down a street in the
/// Lumen Ring towards its grate, two carters between the shafts and hook-men walking with it.
///
/// The firm rules:
///   The cart      rolls while a carter is on it and nobody has raised the alarm. In a fight a carter goes back to it after a while and
///                 pushes on alone, slowly, until a blow drives him off.
///   The hook-men  look ahead, and turn round now and then, one after the other. They see what is in front of them with nothing in between.
///   The pin       one pin holds the near back wheel. Hold Use beside it and the cart is down, whether they have seen you or not.
///   The crates    burn. The smoke off them hurts whoever stands in it, the player too, and everybody knows about it.
///   The blade     a hook-man struck before he has seen you falls without a word, and is missed a little later.
///   The alarm     brings two more from the grate.
/// The tally book (ch2_tally) decides who walks with it: taken = one hook-man more, spoiled = one fewer, copied = the two on the page.
/// If the cart gets to its grate the story goes on. Stopped, one grate in five stays shut in the Second Cascade (Campaign.CascadeHold).
/// Glue: Story/CampaignLanes.cs. Numbers: Constants Cart*. Tag: porter.</summary>
public partial class FifthCart : BackStreet
{
    public enum End { None, Stopped, Reached }
    public static readonly Vector3 StartAt = new(-1.5f, 0f, -1f);
    static readonly Vector3[] Points = { new(0f, 0f, 0f), new(0f, 0f, -68f) };
    public const float CartFrom = 25f, GrateAt = 62f, WheelSide = -1f, WheelBack = 0.75f;
    public static readonly (float s, float side)[] Stacks = { (5f, -3.05f), (11f, 3.05f), (17f, -3.05f), (25f, 3.05f), (31f, -3.05f), (38f, 3.05f), (46f, -3.05f), (53f, 3.05f) };
    public List<EnemyAI> Carters { get; } = new();
    public List<EnemyAI> Hooks { get; } = new();
    public End Outcome { get; private set; }
    public bool Alarm { get; private set; }
    public bool Pinned { get; private set; }
    public bool Burning => _burn > 0f;
    public bool Burnt { get; private set; }
    public bool Down => Pinned || Burnt;
    public float CartAlong { get; private set; } = CartFrom;
    public float Pin { get; private set; }
    public int Quiet { get; private set; }
    public float Sure { get; private set; }
    /// <summary>What gives the player away this moment ("" = nothing).</summary>
    public string Who { get; private set; } = "";
    /// <summary>Where a person kneels to get at the pin.</summary>
    public Vector3 PinAt => new(WheelSide * 1.55f, 0f, -CartAlong + WheelBack);
    public IEnumerable<EnemyAI> Everyone => Carters.Concat(Hooks).Where(Up);
    readonly Dictionary<EnemyAI, bool> _hit = new(); readonly HashSet<EnemyAI> _gone = new();
    AnimatableBody3D _cart; Node3D _look; Node3D _smoke; EnemyAI _pusher; float _more, _burn, _missed = -1f, _back, _creak, _smokeTick; bool _toldBack, _toldPin, _driven; int _spoil;

    public static FifthCart Raise(Node parent, Vector3 at, PlayerController p, int more = 0)
    {
        var r = new FifthCart { Name = "FifthCart", _p = p, _spoil = more }; parent.AddChild(r); r.GlobalPosition = at; r.Build(); return r;
    }

    void Build()
    {
        Street("lumen_ring", 230, Points, 5.4f);
        foreach (var (s, side) in new[] { (6f, 3.6f), (24f, -3.6f), (42f, 3.6f), (58f, -3.6f) }) Lamp(Beside(s, side), 2.6f);
        int i = 0; foreach (var (s, side) in Stacks) Stack(Beside(s, side), (++i % 3 - 1) * 0.1f, i % 4 == 3, 90 + i);
        // the grate it is meant for: bars over a dark square, and the curb round it
        var iron = new Color("#26282D"); var m = new Mason(12); m.Frame(new Vector3(0f, 0f, -GrateAt - 1.6f), 0f, () =>
        {
            m.Box(new(3f, 0.02f, 3f), new(0f, 0.012f, 0f), new Color("#0B0C10")); for (int k = 0; k < 9; k++) m.Box(new(0.09f, 0.07f, 3f), new(-1.28f + k * 0.32f, 0.05f, 0f), iron, Pat.Metal); foreach (float z in new[] { -0.9f, 0f, 0.9f }) m.Box(new(3f, 0.06f, 0.1f), new(0f, 0.045f, z), iron, Pat.Metal);
            foreach (float k in new[] { -1f, 1f }) { m.Box(new(0.3f, 0.14f, 3.6f), new(k * 1.65f, 0.05f, 0f), new Color("#C9BB97"), Pat.Ashlar); m.Box(new(3.6f, 0.14f, 0.3f), new(0f, 0.05f, k * 1.65f), new Color("#C9BB97"), Pat.Ashlar); }
        }); m.Build(this);
        _cart = new AnimatableBody3D { Name = "Cart", SyncToPhysics = false }; AddChild(_cart); _cart.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(1.9f, 1.75f, 2.2f) }, Position = new(0f, 0.88f, 0f) });
        _cart.AddChild(_look = new Node3D()); Charges.Build(_look, "cart", 21); var load = new Mason(22); var wood = new Color("#8C6E96");
        foreach (var (x, y, z, turn) in new[] { (-0.34f, 0.72f, 0.1f, 0.05f), (0.34f, 0.72f, -0.55f, -0.08f), (0.32f, 0.72f, 0.72f, 0.1f), (0.02f, 1.24f, 0.05f, 0.3f) }) load.Frame(new Vector3(x, y, z), turn, () => { load.Box(new(0.6f, 0.5f, 0.62f), new(0f, 0.26f, 0f), wood, Pat.Planks, 0.75f); foreach (float k in new[] { 0.06f, 0.46f }) load.Box(new(0.64f, 0.05f, 0.66f), new(0f, k, 0f), wood.Darkened(0.35f)); });
        load.Box(new(0.16f, 0.16f, 0.16f), new(WheelSide * 0.95f, 0.46f, 0.6f), new Color("#D9B45A"), Pat.Metal); load.Build(_look);   // the pin's bright head
        Place();
    }
    void Place() { _cart.Position = new(0f, 0f, -CartAlong); }

    public void Begin()
    {
        EnemyAI One(Vector3 at, string tag, List<EnemyAI> into)
        {
            var e = Foe("cultist", at, 0f, "raider " + tag); Mind(e); e.Freeze_(true); e.AddCollisionExceptionWith(_cart); into.Add(e); _hit[e] = false; e.Health.OnDamaged += (amt, by) => { if (amt <= 0f) return; _hit[e] = true; if (e == _pusher && by is not EnemyAI) _driven = true; };
            if (tag == "hook") { var m = new Mason(3); var pole = new Color("#6B4F35"); var iron = new Color("#4A4C52"); m.Box(new(0.045f, 1.75f, 0.045f), new(0f, 1.15f, 0.3f), pole, Pat.Planks, rot: new(0f, 0f, 0.42f)); m.Limb(new[] { new Vector3(-0.35f, 1.93f, 0.3f), new(-0.45f, 2.13f, 0.3f), new(-0.34f, 2.24f, 0.3f), new(-0.2f, 2.17f, 0.3f), new(-0.2f, 2.04f, 0.3f) }, 0.028f, 0.012f, iron, Pat.Metal); m.Build(e); }   // slung on his back
            return e;
        }
        for (int i = 0; i < 2; i++) One(Slot(i, false), "carter", Carters);
        for (int i = 0; i < Mathf.Max(1, Constants.CartHooks + _spoil); i++) One(Slot(i, true), "hook", Hooks);
        Live = true; Tell?.Invoke(_spoil < 0 ? StoryDraft.CartBeginFew : _spoil > 0 ? StoryDraft.CartBeginMore : StoryDraft.CartBegin);
    }
    /// <summary>Each one's place by the cart: the carters between the shafts, the hook-men beside its tail, ahead of it, then well ahead.</summary>
    Vector3 Slot(int i, bool hook) => new Vector3(0f, 0f, -CartAlong) + (hook ? i switch { 0 => new(1.5f, 0f, 0.9f), 1 => new(-1.45f, 0f, -4.2f), _ => new(1.45f, 0f, -6.8f) } : new Vector3(i == 0 ? -0.42f : 0.42f, 0f, -2f));

    /// <summary>Which way a hook-man looks now: ahead, and back down the street for the last part of each round.</summary>
    /// <summary>Seconds until he turns round (0 = he is looking back now).</summary>
    public float NextLook(int i) => Mathf.Max(0f, Constants.CartRound - Constants.CartLook - (Seconds + i * Constants.CartRound * 0.2f) % Constants.CartRound);
    public bool LooksBack(int i) { float t = (Seconds + i * Constants.CartRound * 0.2f) % Constants.CartRound; return t > Constants.CartRound - Constants.CartLook; }

    /// <summary>What a power does to the load: Pyre lights it.</summary>
    public void Cast(Polarity pol, Vector3 end)
    {
        if (!Live || Won || Burnt || pol != Polarity.Thermal || end.DistanceTo(_cart.GlobalPosition + Vector3.Up) > Constants.CartCatch) return;
        Burnt = true; _burn = Constants.CartBurn; Break(StoryDraft.CartFire); Remiris.Audio.AudioHooks.Play("sludge_burn", _cart.GlobalPosition);
        _smoke = new Node3D { Position = Vector3.Up * 0.6f }; _cart.AddChild(_smoke); var puff = new SphereMesh { Radius = 1f, Height = 1.7f, RadialSegments = 14, Rings = 7, Material = new StandardMaterial3D { AlbedoColor = new Color(0.6f, 0.45f, 0.7f, 0.2f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded } };
        for (int i = 0; i < 16; i++) { float a = i * 2.4f, k = Constants.CartSmoke * 0.78f * Mathf.Sqrt(i / 15f), big = 1.1f + i * 7 % 5 * 0.2f; _smoke.AddChild(new MeshInstance3D { Mesh = puff, Scale = Vector3.One * big, Position = new(Mathf.Cos(a) * k, 0.4f + i * 5 % 7 * 0.22f, Mathf.Sin(a) * k), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); }
        _cart.AddChild(new OmniLight3D { Name = "Fire", Position = Vector3.Up * 1.9f, LightColor = new Color("#FF9A4A"), LightEnergy = 4f, OmniRange = 11f });
        Raise_(null);
    }
    void Break(string line)
    {
        Tell?.Invoke(line); var t = CreateTween(); t.TweenProperty(_look, "rotation", new Vector3(0.05f, 0.06f, -WheelSide * -0.2f), 0.35f).SetTrans(Tween.TransitionType.Bounce); t.Parallel().TweenProperty(_look, "position", new Vector3(0f, -0.2f, 0f), 0.35f);
        Remiris.Audio.AudioHooks.Play("break_creak", _cart.GlobalPosition);
        if (_pusher != null && Up(_pusher)) Wake(_pusher); _pusher = null;
    }
    void Raise_(string line)
    {
        if (Alarm) return; Alarm = true; _more = Constants.CartMoreAfter; Sure = 1f; _back = Constants.CartBack; if (line != null) Tell?.Invoke(line); Remiris.Audio.AudioHooks.Play("nomad_whistle", _cart.GlobalPosition);
        foreach (var e in Everyone) { e.SteerAdd = Vector3.Zero; Wake(e); }
    }

    protected override void Tick(float d)
    {
        if (!_hooked && _p.Caster is { } caster) { _hooked = true; caster.HearCasts(this, (pol, _, end, _, hit) => { if (hit) Cast(pol, end); }); }
        Struck();
        if (Alarm) Fight(d); else Walk(d);
        Smoke(d); Hands(d);
        if (Won) return;
        if (_more <= 0f && !Everyone.Any()) Finish(End.Stopped, StoryDraft.CartWon);
        else if (Pinned && !Alarm) { foreach (var e in Everyone) e.SteerAdd = Vector3.Zero; Finish(End.Stopped, StoryDraft.CartGhost); }
        else if (!Down && CartAlong >= GrateAt) Finish(End.Reached, StoryDraft.CartReached);
    }
    bool _hooked;

    /// <summary>A blow on somebody who has not seen the player: a hook-man falls without a word, and is missed a little later.</summary>
    void Struck()
    {
        if (Alarm) return;
        foreach (var e in Carters.Concat(Hooks).ToList())
        {
            if (!_hit[e] || _gone.Contains(e)) continue;
            _gone.Add(e); if (Up(e)) e.Health.Damage(1e5f, _p); Quiet++;
            if (Carters.Contains(e)) { Raise_(StoryDraft.CartCarter); return; }
            _missed = Constants.CartMissed; Tell?.Invoke(StoryDraft.CartQuiet);
        }
    }
    void Walk(float d)
    {
        CartAlong = Mathf.Min(GrateAt, CartAlong + Constants.CartPace * d); Place(); Creak(d);
        float near = 99f; bool seen = false, heard = false;
        void Keep(EnemyAI e, Vector3 slot, float yaw) { var to = (slot - L(e)) with { Y = 0f }; e.SteerAdd = (to * 2.5f + Vector3.Forward * Constants.CartPace).LimitLength(2.4f); float was = YawOf(e.Forward); e.SetYawForTest(Mathf.RotateToward(was, yaw, 7f * d)); }
        for (int i = 0; i < Carters.Count; i++) if (Up(Carters[i])) { Keep(Carters[i], Slot(i, false), 0f); seen |= Sees(Carters[i], 9f, 0.5f); heard |= Hears(Carters[i], 0.6f); }
        for (int i = 0; i < Hooks.Count; i++) if (Up(Hooks[i])) { var e = Hooks[i]; Keep(e, Slot(i, true), LooksBack(i) ? Mathf.Pi : 0f); if (Sees(e, Constants.CartSight)) { seen = true; near = Mathf.Min(near, e.GlobalPosition.DistanceTo(_p.GlobalPosition)); } heard |= Hears(e, 0.8f); }
        Who = seen ? "seen" : heard ? "heard" : ""; bool low = _p.Movement.IsCrouching || _p.Movement.IsProne;
        Sure = seen || heard ? Sure + d * (near < 5f ? 2f : 1f) * (low ? 0.6f : 1f) / Constants.CartSpot : Mathf.Max(0f, Sure - d * 0.3f);
        if (_missed > 0f && (_missed -= d) <= 0f) { Raise_(StoryDraft.CartMissedHim); return; }
        if (Sure >= 1f) Raise_(StoryDraft.CartSeen);
    }
    void Creak(float d) { if ((_creak -= d) > 0f) return; _creak = 2.6f; Remiris.Audio.AudioHooks.Play("hulk_scrape", _cart.GlobalPosition, 1.5f, -12f); }

    /// <summary>The way to the shafts from beside or behind the cart: out from the crates by the walls first, then down the open strip along the cart.
    /// Straight at them he got caught in the gap between a stack of crates and the wall.</summary>
    static Vector3 ToShafts(Vector3 at, Vector3 hand)
    {
        if (at.Z < hand.Z + 1.3f) return hand;
        float side = at.X < 0f ? -CartSide : CartSide, x = Mathf.Abs(at.X);
        if (x > CartSide + 0.5f) return new(side * 0.9f, 0f, at.Z);
        return x > 1.6f || at.Z > hand.Z + 3.5f ? new(side, 0f, hand.Z - 0.3f) : hand;
    }
    const float CartSide = 2f;   // m from the middle of the lane // PROTOTYPE

    void Fight(float d)
    {
        if (_more > 0f && (_more -= d) <= 0f)
        {   // the ones who were waiting at the grate
            Tell?.Invoke(StoryDraft.CartMore); float s = Mathf.Min(CartAlong + 16f, GrateAt - 1f);
            foreach (float side in new[] { -1f, 1f }) { var e = Foe("cultist", Beside(s, side * 1.2f), Mathf.Pi, "raider hook"); e.AddCollisionExceptionWith(_cart); Hooks.Add(e); _hit[e] = false; Wake(e); }
        }
        if (Down) return;
        if (_pusher != null)
        {
            if (!Up(_pusher) || _pusher.Errand == null || _pusher.State is AiState.Stunned or AiState.Staggered) { if (Up(_pusher)) Wake(_pusher); _back = _driven || !Up(_pusher) ? Constants.CartBack : Constants.CartBackSoon; _pusher = null; return; }   // your blow keeps them off it; a stumble only for a moment
            var hand = new Vector3(0f, 0f, -CartAlong - 2f); _pusher.RunTo(W(ToShafts(L(_pusher), hand)), Vector3.Forward);
            if (Flat(L(_pusher) - hand) < 1f) { CartAlong = Mathf.Min(GrateAt, CartAlong + Constants.CartPaceAlone * d); Place(); Creak(d); }
            return;
        }
        if ((_back -= d) > 0f) return;
        _pusher = Carters.Where(e => Up(e) && e.State is not (AiState.Windup or AiState.Strike or AiState.Stunned or AiState.Staggered)).OrderBy(e => e.GlobalPosition.DistanceTo(_cart.GlobalPosition)).FirstOrDefault();
        if (_pusher == null) { _back = 0.5f; return; }
        _driven = false; _pusher.ErrandPace = 0.8f; _pusher.RunTo(W(ToShafts(L(_pusher), new(0f, 0f, -CartAlong - 2f))), Vector3.Forward); if (!_toldBack) { _toldBack = true; Tell?.Invoke(StoryDraft.CartGoesBack); }
    }

    void Smoke(float d)
    {
        if (_burn <= 0f) return;
        _burn -= d; _smokeTick -= d; _smoke.Scale = Vector3.One * (0.75f + 0.25f * Mathf.Min(1f, (Constants.CartBurn - _burn) * 2f)); _smoke.Rotation = new(0f, _burn * 0.4f, 0f);
        if (_burn <= 0f) { _smoke.QueueFree(); return; }
        if (_smokeTick > 0f) return; _smokeTick = 0.5f; var c = _cart.GlobalPosition;
        foreach (var e in Everyone) if (Flat(e.GlobalPosition - c) < Constants.CartSmoke) e.Health.Damage(e.Health.MaxHealth * Constants.CartSmokeFoe * 0.5f, _p);
        if (Flat(_p.GlobalPosition - c) < Constants.CartSmoke) _p.TakeHit(Constants.CartSmokePlayer * 0.5f, Vector3.Zero, this);
    }

    void Hands(float d)
    {
        string prompt = "";
        if (!Down && Flat(Me - PinAt) < 1.1f)
        {
            prompt = $"{Remiris.UI.Keys.Bracket(InputActions.Use)} {StoryDraft.CartPin}"; if (UseHeld) { Pin += d / Constants.CartPinTime; prompt += $"  {Mathf.Min(100, (int)(Pin * 100f))}%"; }
            if (Pin >= 1f) { Pinned = true; prompt = ""; Break(StoryDraft.CartPinOut); }
        }
        else Pin = Mathf.Max(0f, Pin - d * 0.5f);
        Prompt?.Invoke(prompt); DebugUse = false;
    }
    void Finish(End e, string line) { Outcome = e; Won = true; Prompt?.Invoke(""); Tell?.Invoke(line); }
    public override void DebugSettle() { foreach (var e in Carters.Concat(Hooks)) if (e != null && IsInstanceValid(e)) e.QueueFree(); if (!Won) { Pinned = true; Finish(End.Stopped, StoryDraft.CartGhost); } }
}
