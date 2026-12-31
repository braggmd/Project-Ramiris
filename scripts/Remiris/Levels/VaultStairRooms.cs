using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>12/30 [DRAFT - Claude, PROTOTYPE numbers]: the three vaults (see VaultStair.cs).</summary>
public partial class VaultStair
{
    static void Hurt(PlayerController p, float amount, Vector3 push, Node by) { if (p != null && IsInstanceValid(p)) p.TakeHit(amount, push, by); }
    bool _slowed;

    void Enter(Vault v)
    {
        if (v.Keepers.Count > 0 || v.Read || Still) return;
        var c = v.Centre + Vector3.Up * 0.05f;
        void Keep(string def, Vector3 at, string tag, float blow, float health, bool asleep)
        {
            var e = Foe(def, c + at, tag);
            if (e == null) return;
            e.BlowScale = blow; e.Health.Rescale(e.Health.MaxHealth * health); if (asleep) { e.Freeze_(true); e.SetMeta("calm", true); }
            v.Keepers.Add(e);
        }
        switch (v.Kind)
        {
            case Kind.Veil: for (int i = 0; i < Constants.VaultFlock; i++) Keep("skirler", Ring(i * 60f, 1.5f), "vaultflock", Constants.VeilBlow, 1f, true); break;
            case Kind.Sunscar:
                Keep("thrall_hulk_claw", Ring(136f, 7.2f), "vaulthulk", Constants.SunHulkBlow, Constants.SunHulkHealth, true);
                Keep("thrall_hulk_shield", Ring(280f, 7.2f), "vaulthulk", Constants.SunHulkBlow, Constants.SunHulkHealth, true);
                break;
            default:
                for (int i = 0; i < Constants.VaultJaws; i++) Keep("beast", new(0f, 0f, i == 0 ? 7.5f : -7.5f), "eco:beast_brinejaw", Constants.MireBlow, Constants.MireHealth, false);
                for (int i = 0; i < Constants.VaultHerons; i++) Keep("beast", new(5.5f, 0f, i == 0 ? 5f : -5f), "eco:beast_stiltwing", Constants.MireBlow, Constants.MireHealth, false);
                break;
        }
    }

    /// <summary>A cast that ends in a vault does what its rule says: it stirs a curtain, lights a letter, or splashes.</summary>
    public void Cast(Polarity pol, Vector3 end)
    {
        var l = ToLocal(end);
        if (Vaults.FirstOrDefault(v => !v.Read && Flat(l - v.Centre) < RoomR + 1f) is not { } at) return;
        switch (at.Kind)
        {
            case Kind.Veil: if (Curtains.Where(c => !c.Down && Flat(c.At - l) < 2.4f).OrderBy(c => Flat(c.At - l)).FirstOrDefault() is { } cloth) { CastCalls++; Call(cloth.At); } break;
            case Kind.Sunscar: if (pol is Polarity.Thermal or Polarity.Luminous && Stones.Where(s => !s.Read && Flat(s.At - l) < 2.2f).OrderBy(s => Flat(s.At - l)).FirstOrDefault() is { } stone) { FireRead++; ReadStone(at, stone); } break;
            default: _splash = l; _splashLeft = Constants.MireSplash; Splashes++; break;
        }
    }

    void Looks(float d)
    {
        foreach (var c in Curtains) if (c.Down && c.Cloth.Visible) { c.Fall += d; c.Cloth.Position = c.Cloth.Position with { Y = 1.6f - c.Fall * c.Fall * 3f }; if (c.Fall > 1f) c.Cloth.Visible = false; }
        SunLooks();
    }

    // ================================================================== the Whispering Veil
    /// <summary>Six curtains, three lines cut in half. A curtain speaks when somebody brushes it. The half that spoke last waits for its
    /// other half, and the two come down together. The flock flies to whatever spoke last. A Warden brushes curtains too.</summary>
    public sealed class Curtain { public int Line, Half; public Vector3 At; public Node3D Cloth; public Label3D Word; public bool Down, Heard, Touching; public float Fall; public StandardMaterial3D Mat; }
    public readonly List<Curtain> Curtains = new();
    public Curtain Waiting { get; private set; }
    /// <summary>Where the flock is wanted, and for how long.</summary>
    public Vector3? Called { get; private set; }
    public float CalledLeft { get; private set; }
    public EnemyAI Warden { get; private set; }
    public int CastCalls { get; private set; }
    public float WardenPecked { get; private set; }
    float _peck; bool _toldFlock, _toldMire; readonly Dictionary<ulong, float> _roused = new();
    static readonly string[] VeilPages = { "wet_volt", "grass_pyre", "frozen_force" };

    void BuildVeil()
    {
        var v = this[Kind.Veil]; var a = BreakIn.Rough("#5C5668", "#3C3848"); var b = BreakIn.Rough("#4A4556", "#2F2C3A");
        Round(v.Centre, RoomR, a, b, BreakIn.Rough("#575060", "#3A3542"), 90f);
        AddChild(new OmniLight3D { Position = v.Centre + Vector3.Up * 6f, LightColor = new Color("#C9B4FF"), LightEnergy = 2.4f, OmniRange = 18f });
        // the roost the flock sleeps under
        Dress(this, new CylinderMesh { TopRadius = 2.4f, BottomRadius = 2.4f, Height = 0.08f, RadialSegments = 20 }, v.Centre + Vector3.Up * 0.05f, b);
        var order = new[] { (0, 0), (1, 1), (2, 0), (0, 1), (1, 0), (2, 1) };   // no half hangs beside its other half
        for (int i = 0; i < order.Length; i++)
        {
            float deg = 90f + 30f + i * 60f; var at = v.Centre + Ring(deg, 6.4f);
            var c = new Curtain { Line = order[i].Item1, Half = order[i].Item2, At = at, Mat = new StandardMaterial3D { AlbedoColor = new Color(0.72f, 0.64f, 0.9f, 0.62f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled, Roughness = 0.35f, EmissionEnabled = true, Emission = new Color("#4A3C78"), EmissionEnergyMultiplier = 0.5f } };
            var rail = new Node3D { Name = "Curtain", Position = at, RotationDegrees = new(0f, deg + 90f, 0f) }; AddChild(rail);   // edge on to the middle: one walks round the ring and through them
            Dress(rail, new BoxMesh { Size = new(3f, 0.1f, 0.1f) }, Vector3.Up * 3.3f, Brass);
            c.Cloth = new Node3D { Position = Vector3.Up * 1.6f }; rail.AddChild(c.Cloth);
            for (int k = 0; k < 7; k++) Dress(c.Cloth, new BoxMesh { Size = new(0.44f, 3.2f, 0.03f) }, new(-1.26f + k * 0.42f, 0f, k % 2 == 0 ? 0.05f : -0.05f), c.Mat, new(0f, k % 2 == 0 ? 14f : -14f, 0f));
            c.Word = new Label3D { Text = "", FontSize = 48, PixelSize = 0.008f, Modulate = new Color("#E9DEFF"), Position = at + Vector3.Up * 3.9f, Billboard = BaseMaterial3D.BillboardModeEnum.FixedY }; AddChild(c.Word);
            Curtains.Add(c);
        }
    }

    void Call(Vector3 at)
    {
        Called = at; CalledLeft = Constants.VeilCallSeconds;
        foreach (var e in this[Kind.Veil].Keepers.Where(e => Up(e) && e != Warden)) e.Freeze_(false);
        if (!_toldFlock) { _toldFlock = true; Tell?.Invoke(StoryDraft.VeilRule); }
        Remiris.Audio.AudioHooks.Play("sting_chase", W(at));
    }

    /// <summary>A curtain is brushed. Only the player's own ear puts the halves together.</summary>
    public void Brush(Curtain c, bool player)
    {
        if (c.Down) return;
        Call(c.At);
        if (!player) return;
        c.Heard = true; c.Word.Text = StoryDraft.VeilHalf(c.Line, c.Half);
        if (Waiting is { } w && w != c && w.Line == c.Line)
        {
            foreach (var x in new[] { w, c }) { x.Down = true; x.Word.Modulate = new Color("#FFE7A8"); }
            Waiting = null; Remiris.Systems.GrammarNotebook.Fill(VeilPages[c.Line]);
            int left = Curtains.Count(x => !x.Down) / 2;
            if (left == 0) { Finish(this[Kind.Veil]); return; }
            Tell?.Invoke(StoryDraft.VeilLine(c.Line, left));
            if (left == 1 && Warden == null && !Still)
            {
                var v = this[Kind.Veil];
                Warden = Foe("thrall_warden", v.Centre + Vector3.Up * 0.05f, "vaultwarden");
                if (Warden != null) { Warden.BlowScale = Constants.VeilWardenBlow; Warden.Health.Rescale(Warden.Health.MaxHealth * Constants.VeilWardenHealth); v.Keepers.Add(Warden); Know(Warden); Tell?.Invoke(StoryDraft.VeilWarden); }
            }
            return;
        }
        Waiting = c;
        foreach (var x in Curtains.Where(x => !x.Down)) x.Mat.EmissionEnergyMultiplier = x == c ? 1.8f : 0.5f;
    }

    void VeilTick(Vault v, float d, bool think)
    {
        var me = Me;
        foreach (var c in Curtains.Where(c => !c.Down))
        {
            bool by = Flat(me - c.At) < Constants.VeilBrush;
            if (by && !c.Touching) { c.Touching = true; Brush(c, true); if (v.Read) return; }
            else if (!by && Flat(me - c.At) > Constants.VeilBrush + 0.9f) c.Touching = false;
            if (Up(Warden) && Flat(ToLocal(Warden.GlobalPosition) - c.At) < Constants.VeilBrush && (Called is not { } was || Flat(was - c.At) > 0.5f)) Brush(c, false);
        }
        if (Called != null && (CalledLeft -= d) <= 0f) Called = null;
        foreach (var k in _roused.Keys.ToList()) _roused[k] -= d;
        // whoever stands where the flock was called gets the flock
        if (Called is { } spot && Up(Warden) && Flat(ToLocal(Warden.GlobalPosition) - spot) < 2.6f)
        {
            int n = v.Keepers.Count(e => e != Warden && Up(e) && Flat(ToLocal(e.GlobalPosition) - spot) < 3.2f);
            if (n > 0 && (_peck += d) >= 0.5f) { _peck = 0f; float dmg = n * Constants.VeilPeck * 0.5f; WardenPecked += dmg; Warden.Health.Damage(dmg); }
        }
        if (!think) return;
        if (Up(Warden)) Know(Warden);
        foreach (var e in v.Keepers.Where(e => Up(e) && e != Warden && !e.FrozenByDirector))
        {
            ulong id = e.GetInstanceId();
            if (!_roused.ContainsKey(id)) { _roused[id] = 0f; e.Health.OnDamaged += (amt, src) => { if (amt > 0f && (src == _p || src is PlayerController)) _roused[id] = Constants.VeilRouse; }; }
            var l = ToLocal(e.GlobalPosition);
            if (_roused[id] > 0f || Called != null && Flat(l - me) < Constants.VeilNear && Flat(l - Called.Value) < 4f) { Know(e); continue; }
            var to = Called ?? v.Centre + Ring(id % 6 * 60f, 1.5f);
            if (Called != null) to += Ring(id % 6 * 60f + (float)Seconds * 120f, 1.1f);
            Go(e, W(to), Called != null ? 1.15f : 0.5f);
        }
    }

    // ================================================================== the Sunscar Depths
    /// <summary>One spot of light goes round a floor of black glass. A letter can be read while the light is on it. The light burns
    /// whoever stands in it, and two Hulks sleep at the edge. The bronze mirror in the middle throws it to the far side, and fire reads the glass as well.</summary>
    public sealed class Stone { public Vector3 At; public bool Read; public float Load; public StandardMaterial3D Mat; }
    public readonly List<Stone> Stones = new();
    public float SunDeg { get; private set; } = 60f;
    public Vector3 SunAt => this[Kind.Sunscar].Centre + Ring(SunDeg, Constants.SunRing);
    public int MirrorTurns { get; private set; }
    public int FireRead { get; private set; }
    public float HulksBurned { get; private set; }
    float _burn, _mirrorRest; MeshInstance3D _spotDisc, _beam; OmniLight3D _spotGlow; Node3D _mirror; readonly Dictionary<ulong, float> _dazed = new(); bool _toldBurn;

    void BuildSunscar()
    {
        var v = this[Kind.Sunscar]; var a = BreakIn.Rough("#8A6844", "#5E452C"); var b = BreakIn.Rough("#6E5236", "#463321");
        Round(v.Centre, RoomR, a, b, new StandardMaterial3D { AlbedoColor = new Color("#15110F"), Roughness = 0.12f, Metallic = 0.4f }, 0f);
        AddChild(new OmniLight3D { Position = v.Centre + Vector3.Up * 6f, LightColor = new Color("#FFB868"), LightEnergy = 1.1f, OmniRange = 17f });
        for (int i = 0; i < 5; i++)
        {
            var s = new Stone { At = v.Centre + Ring(i * 72f + 100f, Constants.SunRing), Mat = Glow(new Color("#5A3414"), 0.4f) }; Stones.Add(s);
            Dress(this, new CylinderMesh { TopRadius = 0.95f, BottomRadius = 0.95f, Height = 0.03f, RadialSegments = 6 }, s.At + Vector3.Up * 0.03f, s.Mat);
            Dress(this, new TorusMesh { InnerRadius = 0.98f, OuterRadius = 1.1f, Rings = 24, RingSegments = 6 }, s.At + Vector3.Up * 0.04f, Brass);
        }
        var foot = new StaticBody3D { Name = "MirrorFoot", Position = v.Centre + Vector3.Up * 0.5f }; AddChild(foot); foot.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.4f, Height = 1f } });
        Dress(foot, new CylinderMesh { TopRadius = 0.16f, BottomRadius = 0.42f, Height = 1f, RadialSegments = 10 }, Vector3.Zero, Brass);
        _mirror = new Node3D { Position = v.Centre + Vector3.Up * 1.6f }; AddChild(_mirror);
        Dress(_mirror, new CylinderMesh { TopRadius = 0.7f, BottomRadius = 0.7f, Height = 0.08f, RadialSegments = 28 }, Vector3.Zero, new StandardMaterial3D { AlbedoColor = new Color("#F2C98A"), Metallic = 0.95f, Roughness = 0.08f }, new(62f, 0f, 0f));
        var light = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(1f, 0.86f, 0.5f, 0.5f), BlendMode = BaseMaterial3D.BlendModeEnum.Add };
        var shaft = (StandardMaterial3D)light.Duplicate(); shaft.AlbedoColor = new Color(1f, 0.84f, 0.5f, 0.12f); shaft.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        AddChild(_spotDisc = new MeshInstance3D { Name = "Sun", Mesh = new CylinderMesh { TopRadius = Constants.SunSpot, BottomRadius = Constants.SunSpot, Height = 0.02f, RadialSegments = 32 }, MaterialOverride = light, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        AddChild(_beam = new MeshInstance3D { Name = "Shaft", Mesh = new CylinderMesh { TopRadius = 0.5f, BottomRadius = Constants.SunSpot, Height = High, RadialSegments = 24, CapTop = false, CapBottom = false }, MaterialOverride = shaft, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        AddChild(_spotGlow = new OmniLight3D { LightColor = new Color("#FFD27A"), LightEnergy = 3f, OmniRange = 7f });
    }
    void SunLooks()
    {
        if (_spotDisc == null) return;
        var at = SunAt; _spotDisc.Position = at + Vector3.Up * 0.07f; _beam.Position = at + Vector3.Up * High * 0.5f; _spotGlow.Position = at + Vector3.Up * 1.4f;
        _mirror.RotationDegrees = new(0f, SunDeg, 0f);
        bool on = !this[Kind.Sunscar].Read; _spotDisc.Visible = _beam.Visible = _spotGlow.Visible = on;
    }
    void ReadStone(Vault v, Stone s)
    {
        if (s.Read) return;
        s.Read = true; s.Mat.AlbedoColor = s.Mat.Emission = new Color("#FFC25A"); s.Mat.EmissionEnergyMultiplier = 2.2f;
        int left = Stones.Count(x => !x.Read);
        if (left == 0) { Remiris.Systems.GrammarNotebook.Fill("wet_dries"); Finish(v); }
        else Tell?.Invoke(StoryDraft.SunLetter(left));
    }
    public bool TurnMirror()
    {
        if (_mirrorRest > 0f) return false;
        _mirrorRest = Constants.SunMirrorRest; SunDeg = Mathf.Wrap(SunDeg + 180f, 0f, 360f); MirrorTurns++;
        return true;
    }

    void SunTick(Vault v, float d, bool think, bool pressed, bool struck, ref string prompt)
    {
        var me = Me; _mirrorRest -= d;
        SunDeg = Mathf.Wrap(SunDeg + 360f / Constants.SunLap * d, 0f, 360f);
        if (Flat(me - v.Centre) < 2f && me.Y < 1.5f)
        {
            prompt = $"{Remiris.UI.Keys.Bracket(InputActions.Use)} {StoryDraft.SunMirror}";
            if (pressed || struck) TurnMirror();
        }
        var sun = SunAt;
        foreach (var s in Stones.Where(s => !s.Read))
        {
            bool lit = Flat(s.At - sun) < Constants.SunSpot;
            s.Load = lit && Flat(me - s.At) < Constants.SunReadReach ? s.Load + d : Mathf.Max(0f, s.Load - d);
            s.Mat.EmissionEnergyMultiplier = lit ? 1.4f + s.Load * 2f : 0.4f; s.Mat.Emission = lit ? new Color("#FFB04A") : new Color("#5A3414");
            if (s.Load >= Constants.SunRead) { ReadStone(v, s); if (v.Read) return; }
        }
        foreach (var k in _dazed.Keys.ToList()) _dazed[k] -= d;
        if ((_burn += d) >= 0.4f)
        {
            float t = _burn; _burn = 0f;
            if (Flat(me - sun) < Constants.SunSpot - 0.2f && me.Y < 3f)
            {
                Hurt(_p, Constants.SunBurnPlayer * t, Vector3.Zero, this);
                if (!_toldBurn) { _toldBurn = true; Tell?.Invoke(StoryDraft.SunBurns); }
            }
            foreach (var e in Foes().Where(e => Flat(ToLocal(e.GlobalPosition) - sun) < Constants.SunSpot + 0.3f).ToList())
            {
                HulksBurned += Constants.SunBurnFoe * t; e.Freeze_(false); e.Health.Damage(Constants.SunBurnFoe * t);
                ulong id = e.GetInstanceId();
                if (Up(e) && _dazed.GetValueOrDefault(id) <= 0f) { _dazed[id] = Constants.SunDaze * 0.6f; StatusHost.FindOn(e)?.SetTimed(StatusIds.Stunned, 1, Constants.SunDaze); }
            }
        }
        if (!think) return;
        foreach (var e in v.Keepers.Where(Up))
        {
            if (e.FrozenByDirector) { if (Flat(ToLocal(e.GlobalPosition) - me) < Constants.SunWake || e.Health.Current < e.Health.MaxHealth - 1f) e.Freeze_(false); continue; }
            Know(e);
        }
    }

    // ================================================================== the Abyssal Mire
    /// <summary>Black water over carved stone, read by foot: stand still on a stone until it is read. The Brinejaws lie under the water and
    /// go for whatever moves in it. The Stiltwings stand over it and stab at whatever keeps still. Each will do it to the other.</summary>
    public readonly List<Stone> Carved = new();
    public static readonly (Vector3 At, float R)[] Rocks = { (new(0f, 0f, 0f), 1.5f), (new(-5.4f, 0f, 6.2f), 1.2f), (new(-5.4f, 0f, -6.2f), 1.2f) };
    public int Splashes { get; private set; }
    public float JawsStabbed { get; private set; }
    /// <summary>Where the Brinejaws last heard feet or a splash.</summary>
    public Vector3? Heard { get; private set; }
    public float StillFor { get; private set; }
    public bool Loud { get; private set; }
    Vector3 _splash, _lastMe; float _splashLeft, _quiet, _stab; readonly Dictionary<ulong, (Vector3 At, float T)> _rest = new();

    void BuildMire()
    {
        var v = this[Kind.Mire]; var a = BreakIn.Rough("#46534C", "#2E3833"); var b = BreakIn.Rough("#38433E", "#242C29");
        Round(v.Centre, RoomR, a, b, BreakIn.Rough("#26302C", "#18201D"), 270f);
        AddChild(new OmniLight3D { Position = v.Centre + Vector3.Up * 6f, LightColor = new Color("#A6E6D2"), LightEnergy = 1.8f, OmniRange = 17f });
        Dress(this, new CylinderMesh { TopRadius = RoomR + 0.1f, BottomRadius = RoomR + 0.1f, Height = 0.02f, RadialSegments = 48 }, v.Centre + Vector3.Up * Constants.MireDeep,
            new StandardMaterial3D { AlbedoColor = new Color(0.03f, 0.07f, 0.06f, 0.66f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.05f, Metallic = 0.3f });
        // a sill in the doorway keeps the water in: a ramp up and a ramp down
        var sill = new StaticBody3D { Name = "Sill", Position = v.Dir * (RoomAt - RoomR - 0.3f), RotationDegrees = new(0f, 90f, 0f) }; AddChild(sill);
        float h = Constants.MireDeep + 0.05f; var pts = new[] { new Vector3(-1.3f, 0f, -1.5f), new(1.3f, 0f, -1.5f), new(-1.3f, h, 0f), new(1.3f, h, 0f), new(-1.3f, 0f, 1.5f), new(1.3f, 0f, 1.5f) };
        sill.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = pts } });
        Dress(sill, new PrismMesh { Size = new(3f, h, 2.6f) }, Vector3.Up * h * 0.5f, a, new(0f, 90f, 0f));
        foreach (var (at, r) in Rocks)
        {
            var rock = new StaticBody3D { Name = "Rock", Position = v.Centre + at }; AddChild(rock);
            var cone = new CylinderMesh { TopRadius = r, BottomRadius = r + 1.7f, Height = 0.6f, RadialSegments = 14 };
            rock.AddChild(new CollisionShape3D { Shape = cone.CreateConvexShape(), Position = Vector3.Up * 0.3f }); Dress(rock, cone, Vector3.Up * 0.3f, a);
        }
        foreach (float deg in new[] { 20f, 90f, 160f, 255f })
        {
            var s = new Stone { At = v.Centre + Ring(deg, 6.6f), Mat = Glow(new Color("#1E6A5C"), 0.7f) }; Carved.Add(s);
            Dress(this, new CylinderMesh { TopRadius = 1.15f, BottomRadius = 1.15f, Height = 0.04f, RadialSegments = 8 }, s.At + Vector3.Up * 0.03f, s.Mat);
        }
    }
    bool Wet(Vector3 l) => Flat(l - this[Kind.Mire].Centre) < RoomR && l.Y < Constants.MireDeep - 0.06f;

    void MireTick(Vault v, float d, bool think)
    {
        var me = Me; float pace = Flat(me - _lastMe) / Mathf.Max(d, 0.001f); _lastMe = me;
        bool wet = Wet(me);
        if (wet && !_toldMire) { _toldMire = true; Tell?.Invoke(StoryDraft.MireRule); }
        if (wet != _slowed) { _slowed = wet; _p.HoldSpeedMult = wet ? Constants.MireWade : 1f; }
        Loud = wet && pace > Constants.MireLoud && !_p.Movement.IsCrouching;
        StillFor = wet && pace < 0.5f ? StillFor + d : 0f;
        if (Loud) { Heard = me; _quiet = 0f; }
        else if ((_quiet += d) > Constants.MireForget && _splashLeft <= 0f) Heard = null;
        if (_splashLeft > 0f) { _splashLeft -= d; if (!Loud) Heard = _splash; }
        foreach (var s in Carved.Where(s => !s.Read))
        {
            s.Load = Flat(me - s.At) < 1.15f && StillFor > 0f ? s.Load + d : s.Load;
            s.Mat.EmissionEnergyMultiplier = 0.7f + s.Load * 1.2f;
            if (s.Load < Constants.MireRead) continue;
            s.Read = true; s.Mat.AlbedoColor = s.Mat.Emission = new Color("#8CFFE0"); s.Mat.EmissionEnergyMultiplier = 1.6f;
            int left = Carved.Count(x => !x.Read);
            if (left == 0) { Remiris.Systems.GrammarNotebook.Fill("water_volt"); Finish(v); return; }
            Tell?.Invoke(StoryDraft.MireLetter(left));
        }
        var jaws = v.Keepers.Where(e => Up(e) && BeastTribe.Of(e)?.Tribe == Tribe.Brinejaw).ToList(); var herons = v.Keepers.Where(e => Up(e) && !jaws.Contains(e)).ToList();
        foreach (var j in jaws)
        {
            var l = ToLocal(j.GlobalPosition); ulong id = j.GetInstanceId();
            var was = _rest.GetValueOrDefault(id, (l, 0f)); _rest[id] = Flat(l - was.Item1) > 0.5f ? (l, 0f) : (was.Item1, was.Item2 + d);
        }
        // a Brinejaw that lies still is a fish to a Stiltwing
        if ((_stab += d) >= 0.5f)
        {
            _stab = 0f;
            foreach (var j in jaws) if (Resting(j) && herons.Any(h => Flat(h.GlobalPosition - j.GlobalPosition) < 2.6f)) { JawsStabbed += Constants.MireStab * 0.5f; j.Health.Damage(Constants.MireStab * 0.5f); }
        }
        if (!think) return;
        foreach (var j in jaws)
        {
            var l = ToLocal(j.GlobalPosition);
            if (Heard is { } h)
            {
                if (Loud && Flat(l - me) < 2.8f) Know(j);
                else Go(j, W(h), 1.1f);
            }
            else { int k = (int)(Seconds / 6f) + (int)(j.GetInstanceId() % 5); Go(j, W(v.Centre + Ring(k * 97f % 360f, 6.8f)), 0.35f); }
        }
        foreach (var e in herons)
        {
            var l = ToLocal(e.GlobalPosition);
            if (StillFor > Constants.MireStill) { if (Flat(l - me) < 2.8f) Know(e); else Go(e, W(me), 0.75f); continue; }
            if (jaws.Where(Resting).OrderBy(j => Flat(j.GlobalPosition - e.GlobalPosition)).FirstOrDefault() is { } fish) { Go(e, fish.GlobalPosition + (e.GlobalPosition - fish.GlobalPosition).Slide(Vector3.Up).LimitLength(1.8f), 0.75f); continue; }
            Go(e, W(v.Centre + Ring(l.Z >= 0f ? 45f : 135f, 7.2f)), 0.4f);
        }
    }
    bool Resting(EnemyAI j) => _rest.TryGetValue(j.GetInstanceId(), out var r) && r.T > Constants.MireStill && !j.FrozenByDirector;
}
