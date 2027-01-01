using Godot;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>
/// Combat feel for every enemy (claude/festival-spare-polish, Oriid 12/02 "make the game better"):
/// a readable windup tell (a pulsing ground ring at strike reach, a "!" over the head and a tone) on every attacker, and a
/// short white flash plus a stagger shove when the enemy is hurt. The Hulk keeps its own tell.
/// </summary>
public partial class EnemyAI
{
    MeshInstance3D _feelRing, _feelRim;
    StandardMaterial3D _feelRingMat, _feelRimMat;
    Label3D _feelBang;
    MeshInstance3D _feelEdge;
    // Workshop tell art (art thread's UI pass): a textured ring plane and a billboard mark. Used when the textures are in
    // the build; until then the drawn discs and the "!" label stand in.
    MeshInstance3D _feelArt;
    StandardMaterial3D _feelArtMat;
    Sprite3D _feelMark;
    public const string TellArtDir = "res://textures/ui/workshop/";
    static Texture2D TellTex(string file) { var path = TellArtDir + file; return ResourceLoader.Exists(path) ? EngineCalls.Load<Texture2D>(path) : null; }
    static Texture2D _ringOrd, _ringPer, _markOrd, _markPer; static bool _tellArtLooked;
    public float TellEdgeScaleNow => _feelEdge?.Scale.X ?? 0f;
    OmniLight3D _hurtFlash;
    float _hurtT;
    bool _feelWired, _tellPlayed, _bossDriven, _flairWired;
    int _bossDrivenCheck;
    public int TellsShown { get; private set; }
    public int HurtFlashes { get; private set; }
    /// <summary>Tests: the brightest hurt flash so far.</summary>
    public float HurtFlashPeak { get; set; }
    public bool PerilTellShown { get; private set; }
    /// <summary>Tests: the ring colour of the tell now showing.</summary>
    public Color TellColourNow { get; private set; }
    public float TellRimScale => _feelRim?.Scale.X ?? 0f;
    public float TellRingScale => _feelRing?.Scale.X ?? 0f;
    /// <summary>12/13 flair round 4: the tell now showing, for the body's telegraph flash (FoeFlair): on, how far it is
    /// toward the hit (0..1), and whether it is perilous.</summary>
    public bool TellOn { get; private set; }
    public float TellK { get; private set; }
    public bool TellPeril { get; private set; }

    void FeelTick(float d)
    {
        if (!_feelWired) WireFeel();
        ReelTick(d);
        bool bossTell = BossTellLeft > 0f && BossTellTotal > 0f;   // playtest r2: a boss's fight move shows on the body's ring too
        // playtest r3: a boss-driven body (its BossRunner drives BossTell*) can sit in a stale Windup state from
        // its own brain; only the boss move's tell shows then, so the ordinary "!" ring never covers the Cinder rush's crimson one
        if (!_bossDriven && --_bossDrivenCheck <= 0) { _bossDrivenCheck = 30; _bossDriven = GetNodeOrNull("BossRunner") != null; }
        bool bossDriven = _bossDriven && _frozenByDirector;   // mid boss move (between moves its own strikes still show)
        bool tell = State == AiState.Windup && !bossDriven || bossTell;   // v9 playtest 12/03: the Hulk shows its tell too (its hit is the worst one to miss)
        TellOn = tell;
        if (tell)
        {
            // 12/31: the windup's own clock. The ring ran on the move's full time, so a string's quick second blow landed on a ring
            // less than half full, and a wet Brinejaw or a chilled foe struck early or late
            TellK = Mathf.Clamp(bossTell ? (BossTellTotal - BossTellLeft) / Mathf.Max(0.05f, BossTellTotal) : 1f - _t / Mathf.Max(0.05f, WindupLen), 0f, 1f);
            TellPeril = CurrentPeril != Peril.None || bossTell && BossUnblockable;
        }
        else TellK = 0f;
        if (!_flairWired) { _flairWired = true; if (Remiris.Field.FoeFlair.Wants(this)) CallDeferred(Node.MethodName.AddChild, Remiris.Field.FoeFlair.Create(this)); }
        if (_feelRing != null)
        {
            _feelRing.Visible = tell;
            _feelRim.Visible = tell;
            _feelEdge.Visible = tell;
            _feelBang.Visible = tell;
            if (_feelArt != null && !tell) { _feelArt.Visible = false; _feelMark.Visible = false; }
            if (tell)
            {
                float k = TellK, left = bossTell ? BossTellLeft : _t;   // fills toward the hit
                bool peril = CurrentPeril != Peril.None || bossTell && BossUnblockable;   // v9: art thread's tell kit (vault Claude/art/Enemy_tells_kit_v1_OPTION.md):
                // a perilous move: crimson #b0182c ring and a white diamond over the head; ordinary: a pale amber ring (was orange) and "!", which
                // turns to the cream glint #ffe8b0 for the last 6 frames before the hit
                bool glint = !peril && left <= 0.1f;
                float grow = ((Leapt ? TouchNow : ReachNow) + Def.Radius + 0.3f) / Mathf.Max(0.1f, Def.AttackReach + Def.Radius + 0.3f);
                // v9 round 5 (tell accessibility v3): ordinary is pale amber #f5d76e with a thin white rim, perilous a thick
                // crimson double ring and the diamond; colours come from the player's colour set (CombatAssists), shape first
                var col = peril ? Remiris.Core.CombatAssists.Perilous : Remiris.Core.CombatAssists.Ordinary;
                _feelRingMat.AlbedoColor = new Color(col.R, col.G, col.B, peril ? 0.35f + 0.45f * k : 0.25f + 0.4f * k);
                float sz = (0.4f + 0.6f * k) * grow * Remiris.Core.CombatAssists.TellScale;
                _feelRing.Scale = new Vector3(sz, 1f, sz);
                float rim = sz * (peril ? Constants.TellRimPerilous : Constants.TellRimOrdinary);
                _feelRim.Scale = new Vector3(rim, 1f, rim);
                _feelRimMat.AlbedoColor = new Color(1f, 1f, 1f, peril ? 0.9f : Constants.TellRimOrdinaryAlpha);
                float edge = rim * Constants.TellEdgeScale;   // playtest r2 R2: a dark band outside the white rim, so the ring holds on yellow floors
                _feelEdge.Scale = new Vector3(edge, 1f, edge);
                _feelBang.Text = peril ? "\u25C6" : "!";
                _feelBang.Modulate = peril ? Colors.White : glint ? new Color(1f, 0.91f, 0.69f) : col;
                _feelBang.Scale = Vector3.One * Remiris.Core.CombatAssists.TellScale;
                bool art = _feelArt != null && Remiris.Core.CombatAssists.EffectiveSet == 0;   // the art is drawn in the default amber and crimson; other colour sets keep the drawn discs
                if (_feelArt != null) { _feelArt.Visible = _feelMark.Visible = art; }
                if (art)
                {   // the art carries its own white rim and dark edge, so the drawn discs stay hidden
                    _feelRing.Visible = _feelRim.Visible = _feelEdge.Visible = _feelBang.Visible = false;
                    _feelArt.Visible = _feelMark.Visible = true;
                    _feelArtMat.AlbedoTexture = peril ? _ringPer : _ringOrd;
                    _feelArtMat.AlbedoColor = peril ? new Color(1f, 1f, 1f, 0.6f + 0.4f * k) : new Color(1f, 0.8f, 0.38f, 0.6f + 0.4f * k);   // playtest r4: the ordinary ring read pale; tint it amber
                    _feelArt.Scale = new Vector3(sz, 1f, sz);
                    _feelMark.Texture = peril ? _markPer : _markOrd;
                    _feelMark.Modulate = glint ? new Color(1.25f, 1.2f, 1.05f) : Colors.White;   // the cream glint brightens the mark for the last frames
                    _feelMark.Scale = Vector3.One * Remiris.Core.CombatAssists.TellScale;
                }
                TellColourNow = peril ? col : _feelRingMat.AlbedoColor;
                PerilTellShown |= peril;
                if (!_tellPlayed) { _tellPlayed = true; TellsShown++; Remiris.Audio.AudioHooks.Play("enemy_tell", GlobalPosition); }
            }
            else _tellPlayed = false;
        }
        if (_hurtT > 0f)
        {
            _hurtT -= d;
            // Reduce flashes: a softer glow that fades the whole way instead of a bright pop
            if (_hurtFlash != null) _hurtFlash.LightEnergy = Remiris.Core.GameOptions.ReduceFlashes
                ? Mathf.Sqrt(Mathf.Max(0f, _hurtT / Constants.EnemyHurtFlash)) * 4f * Constants.ReduceFlashesScale
                : Mathf.Max(0f, _hurtT / Constants.EnemyHurtFlash) * 4f;
            HurtFlashPeak = Mathf.Max(HurtFlashPeak, _hurtFlash?.LightEnergy ?? 0f);
        }
    }

    void WireFeel()
    {
        _feelWired = true;
        float r = Def.AttackReach + Def.Radius + 0.3f;
        _feelRingMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(1f, 0.3f, 0.05f, 0.3f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        _feelRing = new MeshInstance3D
        {
            Name = "FeelTell",
            Visible = false,
            MaterialOverride = _feelRingMat,
            Position = new Vector3(0, 0.07f, 0),
            Mesh = new CylinderMesh { TopRadius = r, BottomRadius = r, Height = 0.02f, RadialSegments = 32 },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_feelRing);
        // the white rim: a slightly larger disc just under the tell, so its edge shows as a rim on snow or in shadow
        _feelRimMat = new StandardMaterial3D { AlbedoColor = new Color(1f, 1f, 1f, 0.6f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled, RenderPriority = -1 };
        _feelRim = new MeshInstance3D { Name = "FeelTellRim", Visible = false, MaterialOverride = _feelRimMat, Position = new Vector3(0, 0.065f, 0),
            Mesh = new CylinderMesh { TopRadius = r, BottomRadius = r, Height = 0.02f, RadialSegments = 32 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_feelRim);
        _feelEdge = new MeshInstance3D { Name = "FeelTellEdge", Visible = false, Position = new Vector3(0, 0.06f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.06f, 0.05f, 0.08f, Constants.TellEdgeAlpha), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled, RenderPriority = -2 },
            Mesh = new CylinderMesh { TopRadius = r, BottomRadius = r, Height = 0.02f, RadialSegments = 32 } };
        AddChild(_feelEdge);
        _feelBang = new Label3D
        {
            Name = "FeelBang",
            Text = "!",
            Visible = false,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 96,
            PixelSize = 0.005f,
            OutlineSize = 16,
            OutlineModulate = new Color(0.05f, 0.04f, 0.06f),   // the dark backing behind the head mark
            Modulate = new Color(1f, 0.35f, 0.1f),
            NoDepthTest = true,
            Position = new Vector3(0, Def.Height + 0.55f, 0),
        };
        AddChild(_feelBang);
        if (!_tellArtLooked)
        {
            _tellArtLooked = true;
            _ringOrd = TellTex("tell_ring_ordinary_256.png"); _ringPer = TellTex("tell_ring_perilous_256.png");
            _markOrd = TellTex("tell_mark_ordinary_64.png"); _markPer = TellTex("tell_mark_perilous_64.png");
        }
        if (_ringOrd != null && _ringPer != null && _markOrd != null && _markPer != null)
        {
            _feelArtMat = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled, AlbedoTexture = _ringOrd };
            _feelArt = new MeshInstance3D { Name = "FeelTellArt", Visible = false, MaterialOverride = _feelArtMat, Position = new Vector3(0, 0.07f, 0),
                Mesh = new PlaneMesh { Size = new Vector2(r * 2f, r * 2f) * Constants.TellArtFit }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(_feelArt);
            _feelMark = new Sprite3D { Name = "FeelMark", Visible = false, Texture = _markOrd, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true,
                PixelSize = 0.0075f, Position = new Vector3(0, Def.Height + 0.55f, 0) };
            AddChild(_feelMark);
        }
        _hurtFlash = new OmniLight3D { Name = "HurtFlash", LightColor = Colors.White, LightEnergy = 0f, OmniRange = 2.2f, Position = new Vector3(0, Def.Height * 0.6f, 0) };
        AddChild(_hurtFlash);
        Health.OnDamaged += (amt, src) =>
        {
            if (amt <= 0f || Health.IsDead) return;
            _hurtT = Constants.EnemyHurtFlash; HurtFlashes++;
            if (src is Node3D n && IsInstanceValid(n) && Kind != ThrallKind.Hulk && State is not (AiState.Strike))
            {   // a little shove away from the hit so it reads (bosses and Hulks barely move)
                var away = GlobalPosition - n.GlobalPosition; away.Y = 0f;
                if (away.LengthSquared() > 0.01f) ApplyCentralImpulse(away.Normalized() * Constants.EnemyHurtShove * Mass / 75f);
            }
        };
    }
}
