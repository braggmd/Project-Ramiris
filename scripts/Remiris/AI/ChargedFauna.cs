using System.Collections.Generic;
using Godot;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.AI;

/// <summary>[DRAFT - Claude, PROTOTYPE numbers] The Azure Expanse's charged fauna as fights (coordinator 12/04; the art
/// thread's sea fauna set, the Foe Codex "charged" group). Spawned as wildlife ("eco:&lt;creature&gt;", temper in
/// EnemyAI.Wildlife); once roused each fights with its own kit, a perilous move, a counter and a weakness:
///   Reef warden (turtle): a perilous tide slam that sweeps the water round it. Aqua calms it (codex); Volt is its weakness.
///   Azure drake: a perilous dive. Dodge it and strike as it climbs (a long, open recovery, hits land harder);
///     Hoarfrost stiffens its wings so it cannot dive.
///   Abyssal siren: a perilous song that pulls you in from range. Hit it while it sings and the song breaks; Thrum
///     silences it.
///   Trench behemoth: it never moves. A perilous gape-and-bite on a fixed beat: learn the rhythm and strike the lures
///     after each bite. Dawnlight blinds it.
///   Veil phantom: a perilous wrap. Its Dawnlight ward is fixed (Draw or Pyre breaks it, codex); Pyre burns its rags.
///   Barnacle hulk: a rock until struck. Its shell turns blades from the front; when it raises its claws to hammer or
///     pinch, the soft red underside is open. Thrum cracks the shell.
/// The luminous koi bolts (small game) and the sky whale never fights ("nobody hunts them").</summary>
public static class FaunaKits
{
    public static readonly Dictionary<string, FoeMove[]> Table = new()
    {
        ["wl_reef_warden"] = new FoeMove[]
        {
            new("shell_bump", "Shell bump",  0f,    0f,    0f,    0.0f, 1.0f, 1.6f, Peril.None,  0.3f, 0, 0f,   3f,   0f),
            new("slam",       "Tide slam",   0.95f, 0.25f, 1.10f, 1.6f, 1.5f, 2.4f, Peril.Sweep, 0.2f, 0, 0f,   1.8f, 5f),
        },
        ["wl_azure_drake"] = new FoeMove[]
        {
            new("claw",       "Claw",        0f,    0f,    0f,    0.0f, 1.0f, 1.0f, Peril.None,  0.3f, 1, 0f,   3f,   0f),
            new("dive",       "Dive",        0.60f, 0.70f, 1.20f, 2.0f, 1.6f, 1.8f, Peril.Sweep, 3.0f, 0, 2.5f, 2.6f, 4.5f),
        },
        ["wl_abyssal_siren"] = new FoeMove[]
        {
            new("rake",       "Lunge rake",  0.40f, 0.15f, 0.60f, 0.6f, 1.1f, 0.8f, Peril.None,  1.4f, 1, 0f,   3f,   0f),
            new("song",       "Song",        1.60f, 0.40f, 1.00f, 9.0f, 0.2f, -3.0f,Peril.Grab,  0.0f, 0, 3.0f, 2.4f, 7f),
        },
        ["wl_trench_behemoth"] = new FoeMove[]
        {
            new("gape_bite",  "Gape and bite", 2.00f, 0.35f, 1.80f, 3.0f, 2.2f, 2.6f, Peril.Sweep, 0.0f, 0, 0f, 3f,  0f),
            new("lure",       "Lure pulse",  0.70f, 0.20f, 0.80f, 4.0f, 0.5f, 1.4f, Peril.None,  0.0f, 0, 0f,   1f,   9f),
        },
        ["wl_veil_phantom"] = new FoeMove[]
        {
            new("brush",      "Wing brush",  0f,    0f,    0f,    0.2f, 1.0f, 0.8f, Peril.None,  0.6f, 0, 0f,   3f,   0f),
            new("wrap",       "Wrap",        1.00f, 0.25f, 0.90f, 0.6f, 1.3f, -1.0f,Peril.Grab,  1.6f, 0, 0f,   2f,   5f),
        },
        ["wl_barnacle_hulk"] = new FoeMove[]
        {
            new("hammer",     "Claw hammer", 0.70f, 0.20f, 0.90f, 0.2f, 1.2f, 1.8f, Peril.None,  0.2f, 0, 0f,   3f,   0f),
            new("pinch",      "Pinch",       0.85f, 0.25f, 1.00f, 0.4f, 1.3f, -1.0f,Peril.Grab,  0.6f, 0, 0f,   1.6f, 5f),
        },
    };

    public static readonly Dictionary<string, string> Counters = new()
    {
        ["wl_reef_warden"] = "Aqua calms it. Otherwise keep out of its water and dodge the tide slam. Volt is its weakness.",
        ["wl_azure_drake"] = "Dodge the dive and strike as it climbs. Hoarfrost stiffens its wings.",
        ["wl_abyssal_siren"] = "Hit it while it sings and the song breaks. Thrum silences it.",
        ["wl_trench_behemoth"] = "Learn the beat of its bite, then strike after each one. Dawnlight blinds it.",
        ["wl_veil_phantom"] = "Break its Dawnlight ward with Draw or Pyre, and dodge out of the wrap. Pyre burns it.",
        ["wl_barnacle_hulk"] = "Strike the soft underside when it raises its claws. Thrum cracks the shell.",
    };
}

/// <summary>A charged creature's fight rules on one foe (a child node, like BeastTribe).</summary>
public partial class FaunaFight : Node
{
    EnemyAI _e;
    public string Id => _e?.Def.Id ?? "";
    public int Calmed { get; private set; }
    public int Climbs { get; private set; }
    public int ClimbHits { get; private set; }
    public int SongsBroken { get; private set; }
    public int ShellDeflects { get; private set; }
    public int UnderHits { get; private set; }
    public int Cracks { get; private set; }
    public int Pulls { get; private set; }
    public float CrackedT { get; private set; }
    AiState _was;


    public static FaunaFight Of(EnemyAI e) => e?.GetNodeOrNull<FaunaFight>("FaunaFight");

    public static FaunaFight AttachFor(EnemyAI e)
    {
        if (e?.Def == null || !FaunaKits.Table.TryGetValue(e.Def.Id, out var kit)) return null;
        var n = new FaunaFight { Name = "FaunaFight", _e = e };
        e.AddChild(n);
        e.KitOverride = () => kit;
        n.Hook();
        return n;
    }

    void Hook()
    {
        var prevSrc = _e.Health.SourceMultiplier;
        _e.Health.SourceMultiplier = src => (prevSrc?.Invoke(src) ?? 1f) * SourceMult(src);
        var prevIn = _e.Health.IncomingMultiplier;
        _e.Health.IncomingMultiplier = () => (prevIn?.Invoke() ?? 1f) * WeakMult();
        _e.Host.OnStatusChanged += OnStatus;
        _e.Health.OnDamaged += OnHurt;
        switch (Id)
        {
            case "wl_azure_drake":
                _e.MoveWeight = m => m.Id == "dive" && (_e.Host.Has(StatusIds.Chilled) || _e.Host.Has(StatusIds.Frozen)) ? 0f : 1f;   // stiff wings: no dive
                break;
            case "wl_abyssal_siren":
                _e.MoveWeight = m => m.Id == "song" && _e.Host.Has(StatusIds.Detuned) ? 0f : 1f;   // Thrum: no song
                break;
            case "wl_trench_behemoth":
                _e.MoveWeight = m => m.Id == "lure" ? 0.3f : 1f;
                break;
            case "wl_veil_phantom":
                EnemyWard.Attach(_e, Polarity.Luminous, 2);   // fixed: Draw or Pyre (EnemyWard.Answers)
                break;
        }
    }

    bool Climbing => Id == "wl_azure_drake" && _e.State == AiState.Recover && _e.CurMove?.Id == "dive";
    bool ClawsUp => Id == "wl_barnacle_hulk" && _e.State is AiState.Windup or AiState.Strike;

    int SideOf(Node src)
    {
        if (src is not Node3D n || !IsInstanceValid(n)) return 0;
        var to = n.GlobalPosition - _e.GlobalPosition; to.Y = 0f;
        if (to.LengthSquared() < 0.01f) return 0;
        return _e.Forward.Dot(to.Normalized()) >= 0.3f ? 1 : -1;
    }

    float SourceMult(Node src)
    {
        if (Climbing) { ClimbHits++; return Constants.FaunaOpeningMult; }
        if (Id == "wl_barnacle_hulk")
        {
            if (ClawsUp && SideOf(src) == 1) { UnderHits++; return Constants.FaunaOpeningMult; }   // the soft red underside
            if (CrackedT <= 0f) { ShellDeflects++; return Constants.BarnacleShellMult; }
        }
        if (Id == "wl_trench_behemoth" && _e.State == AiState.Recover && _e.CurMove?.Id == "gape_bite") return Constants.FaunaOpeningMult;   // after the bite
        return 1f;
    }

    float WeakMult() => Id switch
    {
        "wl_reef_warden" => _e.Host.Has(StatusIds.Charged) || _e.Host.Has(StatusIds.Stunned) ? Constants.TribeWeakMult : 1f,
        "wl_azure_drake" => _e.Host.Has(StatusIds.Chilled) || _e.Host.Has(StatusIds.Frozen) ? Constants.TribeWeakMult : 1f,
        "wl_abyssal_siren" => _e.Host.Has(StatusIds.Detuned) ? Constants.TribeWeakMult : 1f,
        "wl_trench_behemoth" => _e.Host.Has(StatusIds.Dazzled) || _e.Host.Has(StatusIds.Revealed) ? Constants.TribeWeakMult : 1f,
        "wl_veil_phantom" => _e.Host.Has(StatusIds.Burn) || _e.Host.Has(StatusIds.Smolder) ? Constants.TribeWeakMult : 1f,
        "wl_barnacle_hulk" => CrackedT > 0f ? Constants.TribeWeakMult : 1f,
        _ => 1f,
    };

    void OnStatus(StatusHost h, string id, bool added)
    {
        if (!added || _e.State == AiState.Dead) return;
        switch (Id)
        {
            case "wl_reef_warden" when id == StatusIds.Wet:   // codex: Aqua calms it
                Calmed++; Remiris.Systems.Fauna.Calmed(_e.Def.Id); Popup("CALMED", Polarity.Aqua); _e.Calm(Constants.WildCalmSeconds); break;
            case "wl_reef_warden" when id == StatusIds.Charged:
                Popup("SHOCKED", Polarity.Electrostatic); _e.StunFor(Constants.FaunaWeakStun); break;
            case "wl_abyssal_siren" when id == StatusIds.Detuned:
                Popup("SILENCED", Polarity.Resonant); if (_e.State == AiState.Windup && _e.CurMove?.Id == "song") BreakSong(); break;
            case "wl_trench_behemoth" when id == StatusIds.Dazzled:
                Popup("BLINDED", Polarity.Luminous); _e.StunFor(Constants.FaunaWeakStun); break;
            case "wl_barnacle_hulk" when id == StatusIds.Detuned:
                if (CrackedT <= 0f) { Cracks++; Popup("SHELL CRACKS", Polarity.Resonant); }
                CrackedT = Constants.BarnacleCrackSeconds; break;
            case "wl_azure_drake" when id == StatusIds.Chilled || id == StatusIds.Frozen:
                Popup("WINGS STIFFEN", Polarity.Kinetic); break;
        }
    }

    void OnHurt(float amt, Node src)
    {
        if (amt <= 0f || _e.Health.IsDead) return;
        if (Id == "wl_abyssal_siren" && _e.State == AiState.Windup && _e.CurMove?.Id == "song" && src is Remiris.Player.PlayerController) BreakSong();
    }

    void BreakSong() { SongsBroken++; Popup("SONG BREAKS", Polarity.Resonant); _e.StunFor(Constants.SirenSongBreakStun); }

    void Popup(string text, Polarity p)
    {
        if (!IsInsideTree()) return;
        var world = GetTree().CurrentScene ?? _e.GetParent();
        Remiris.Feedback.DamageNumber.SpawnText(world, _e.GlobalPosition + Vector3.Up * (_e.Def.Height + 1.2f), text, PolarityVisuals.Color(p));
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        if (_e == null || !IsInstanceValid(_e) || _e.State == AiState.Dead) return;
        if (CrackedT > 0f) CrackedT -= d;
        var s = _e.State; string mv = _e.CurMove?.Id ?? "";
        if (Id == "wl_azure_drake" && s == AiState.Recover && _was == AiState.Strike && mv == "dive") { Climbs++; Popup("CLIMBING", Polarity.Kinetic); }
        if (Id == "wl_abyssal_siren" && s == AiState.Strike && _was == AiState.Windup && mv == "song" && _e.Target?.Body is Remiris.Player.PlayerController p)
        {   // the song pulls the player in, whether or not the strike's reach takes them
            var to = _e.GlobalPosition - p.GlobalPosition; to.Y = 0f;
            if (to.Length() <= Constants.SirenSongReach && to.Length() > 1.2f) { Pulls++; p.Velocity += to.Normalized() * Constants.SirenSongPull; }
        }
        if (s == AiState.Windup && _was != AiState.Windup && TellSounds.TryGetValue(mv, out var cue)) Remiris.Audio.AudioHooks.Play(cue, _e.GlobalPosition);
        _was = s;
    }

    public static readonly Dictionary<string, string> TellSounds = new()
    {
        ["slam"] = "reef_warden_rear", ["dive"] = "azure_drake_shriek", ["song"] = "siren_song_start",
        ["gape_bite"] = "behemoth_gape", ["wrap"] = "veil_phantom_spread", ["pinch"] = "barnacle_claw_open",
    };

    /// <summary>Tests: the shell's crack timer.</summary>
    public void DebugCrack(float s) => CrackedT = s;
}
