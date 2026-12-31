using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9 M5 ([DRAFT - Claude]): the Pyre labyrinth's fire puzzles on top of the block-out, from
/// pyre_blockout.json (story thread). Fire acts through the game's heat statuses, so any Pyre cast that reaches a piece
/// works and tests can apply the status directly.
/// - Lamps: heat lights one (state "&lt;id&gt;.lit", which lamp-gated doors read). A blade swing beside a lit lamp puts it out.
/// - The source lamp: Use beside it takes the flame (state "pyre_source_taken"); the campaign grants the power.
/// - Roots: heat burns one through in its burnSeconds; fire jumps to roots close by; a blade swing cuts a hanging
///   strand; a root with onBurnt drops the named collapse.
/// - The oil line: lighting the lamp at either end runs fire along it at the file's speed; each wick it passes opens its door.
/// - The cold lamps: the seal door opens when every cage has exactly one lamp lit, or when heat held on the wax melts it.
/// - Smoke bales: a burning bale smokes for its smokeSeconds; three at once choke the player back to the room's entry.
/// - The sealed store: heat held on it for 3 s blows it, raises the rubble ramp and sets pyre_store_burned.
/// Numbers come from the file where it gives them; the rest are PROTOTYPE [GUESS] in PyreTuning.</summary>
public partial class PyreKit : Node3D
{
    public Blockout Level;
    PlayerController P => Level?.Player;

    public sealed class Lamp { public string Id = "", Cage = "", Room = ""; public Node3D Node; public StatusHost Host; public OmniLight3D Glow; public bool Lit; }
    public sealed class Fuel { public string Id = "", Kind = "", OnBurnt = ""; public Node3D Node; public StatusHost Host; public float BurnSeconds, Left = -1f, SmokeLeft; public bool Burnt, CutByBlade, Cut; public float SmokeSeconds; public string Room = ""; }
    public sealed class Wick { public string Id = "", Opens = ""; public float X; public bool Lit; }

    public readonly List<Lamp> Lamps = new();
    public readonly List<Fuel> Fuels = new();
    public readonly List<Wick> Wicks = new();
    public bool SourceTaken { get; private set; }
    public bool LineBurning { get; private set; }
    public float LineFront { get; private set; }
    public int LineDir { get; private set; }
    public int Chokes { get; private set; }
    public bool StoreBlown { get; private set; }
    public float StoreHeat { get; private set; }
    public int Smoking => Fuels.Count(f => f.Kind == "fuel_smoke" && f.SmokeLeft > 0f);
    public event System.Action SourceTook;

    Node3D _source; StatusHost _storeHost; Node3D _collapse, _ramp;
    float _lineFrom, _lineTo, _lineSpeed = 3f;
    string _lineW = "", _lineE = "", _lineRoom = "", _sealDoor = "";
    bool _useWas;

    /// <summary>Adds the kit to the loader's table (the loader file belongs to the co-op thread, so it is added from here).</summary>
    public static void Register() => Blockout.Kits["pyre"] = b => Attach(b);

    public static PyreKit Attach(Blockout b)
    {
        var k = new PyreKit { Name = "PyreKit", Level = b };
        b.AddChild(k);
        return k;
    }

    StatusHost HostOn(Node3D marker)
    {
        var host = new StatusHost { Name = "StatusHost", Material = MaterialKind.Stone };
        (marker.GetNodeOrNull("Shape") ?? marker).AddChild(host);
        return host;
    }

    public override void _Ready()
    {
        foreach (var r in Level.Data.Rooms)
        {
            foreach (var o in r.Objects)
            {
                if (!Level.Markers.TryGetValue(o.Id, out var m)) continue;
                switch (o.Kind)
                {
                    case "lamp":
                        var glow = new OmniLight3D { Name = "Glow", LightColor = new Color("#FFB070"), OmniRange = 7f, LightEnergy = 1.6f, Position = Vector3.Up * 0.6f, Visible = false };
                        m.AddChild(glow);
                        Lamps.Add(new Lamp { Id = o.Id, Cage = o.Str("cage"), Room = r.Id, Node = m, Host = HostOn(m), Glow = glow });
                        break;
                    case "pyre_source_lamp":
                        _source = m;
                        m.AddChild(new OmniLight3D { Name = "Glow", LightColor = new Color("#FF9A3C"), OmniRange = 9f, LightEnergy = 2.2f, Position = Vector3.Up * 0.6f });
                        break;
                    case "fuel_roots" or "fuel_smoke":
                        Fuels.Add(new Fuel
                        {
                            Id = o.Id,
                            Kind = o.Kind,
                            Node = m,
                            Host = HostOn(m),
                            Room = r.Id,
                            OnBurnt = o.Str("onBurnt"),
                            BurnSeconds = o.Num("burnSeconds", PyreTuning.BaleBurnSeconds),
                            CutByBlade = o.Str("cutByBlade") == "True" || o.Str("cutByBlade") == "true",
                            SmokeSeconds = o.Num("smokeSeconds", 25f),
                        });
                        break;
                    case "fuel_line":
                        _lineFrom = o.Pos.X; _lineTo = o.To?.X ?? o.Pos.X; _lineSpeed = o.Num("spreadMetresPerSecond", 3f); _lineRoom = r.Id;
                        break;
                    case "wick":
                        Wicks.Add(new Wick { Id = o.Id, Opens = o.Str("opens"), X = o.Pos.X });
                        break;
                    case "door_seals":
                        _sealDoor = o.Id;
                        break;
                    case "fuel_store_sealed":
                        _storeHost = HostOn(m);
                        break;
                    case "collapse":
                        _collapse = m; m.Visible = false;
                        if (m.GetNodeOrNull<CsgBox3D>("Shape") is { } cs) cs.UseCollision = false;
                        break;
                    case "ramp_crack":
                        _ramp = m; m.Visible = false;
                        foreach (var c in m.GetChildren().OfType<CsgShape3D>()) c.UseCollision = false;
                        break;
                }
            }
        }
        // a door a wick opens starts shut (the loader leaves plain end doors open)
        foreach (var w in Wicks)
        {
            if (!Level.Doors.TryGetValue(w.Opens, out var d) || !Level.Markers.TryGetValue(w.Opens, out var dm)) continue;
            d.Open = false;
            if (d.Body == null)
            {
                d.Body = new CsgBox3D { Name = "Leaf", Size = new Vector3(2f, Level.Data.CorridorH, 0.4f), UseCollision = true, Position = new Vector3(0, Level.Data.CorridorH * 0.5f, 0) };
                dm.AddChild(d.Body);
            }
            else { d.Body.UseCollision = true; d.Body.Visible = true; }
        }
        // 12/29 slice: the seals are wax. Counting the lamps is one way through; heat held on the door itself is another
        if (_sealDoor.Length > 0 && Level.Doors.TryGetValue(_sealDoor, out var sd) && sd.Body != null)
        {
            _sealHost = new StatusHost { Name = "StatusHost", Material = MaterialKind.Stone };
            sd.Body.AddChild(_sealHost);
            _sealGlow = new OmniLight3D { Name = "SealGlow", LightColor = new Color("#FF8A2A"), OmniRange = 4f, LightEnergy = 0f, Position = Vector3.Forward * 0.6f };
            sd.Body.AddChild(_sealGlow);
        }
        // the lamps at the two ends of the oil line start it
        var line = Lamps.Where(l => l.Room == _lineRoom && l.Cage == "").OrderBy(l => l.Node.Position.X).ToList();
        if (line.Count >= 2) { _lineW = line[0].Id; _lineE = line[^1].Id; }
        Callable.From(DressArt).CallDeferred();   // v10 art: after the Keeper arena is attached
    }

    static bool Hot(StatusHost h) => h != null && GodotObject.IsInstanceValid(h) && (h.Has(StatusIds.Heated) || h.Has(StatusIds.Smolder) || h.Has(StatusIds.Burn));
    static void Clear(StatusHost h) { foreach (var id in h.Active.Keys.ToList()) h.Remove(id); }
    bool SwingNear(Node3D n, float reach) => P != null && IsInstanceValid(P) && P.BladeInMotion && Flat(P.GlobalPosition - n.GlobalPosition) <= reach;
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();

    public void Light(Lamp l)
    {
        if (l.Lit) return;
        l.Lit = true; l.Glow.Visible = true; LookState(l.Id, "lit");
        Level.SetState(l.Id + ".lit");
        if (!LineBurning && (l.Id == _lineW || l.Id == _lineE))
        {   // fire runs away from the end that was lit
            LineBurning = true; LineDir = l.Id == _lineW ? 1 : -1; LineFront = l.Id == _lineW ? Mathf.Min(_lineFrom, _lineTo) : Mathf.Max(_lineFrom, _lineTo);
        }
        CheckSeals();
    }

    public void PutOut(Lamp l)
    {
        if (!l.Lit) return;
        l.Lit = false; l.Glow.Visible = false; LookState(l.Id, "unlit");
        Level.States.Remove(l.Id + ".lit");
        CheckSeals();
    }

    StatusHost _sealHost; OmniLight3D _sealGlow;
    /// <summary>Seconds of heat the wax on the cold lamps' door has taken; the door opens when it runs.</summary>
    public float SealHeat { get; private set; }
    public bool SealsMelted { get; private set; }
    void CheckSeals()
    {
        if (_sealDoor.Length == 0) return;
        var cages = Lamps.Where(l => l.Cage.Length > 0).GroupBy(l => l.Cage).ToList();
        if (cages.Count > 0 && cages.All(c => c.Count(l => l.Lit) == 1)) Level.OpenDoor(_sealDoor);
    }

    public override void _PhysicsProcess(double delta) => Step((float)delta * Remiris.Core.AccessOptions.PuzzleTimeScale);   // 12/04: puzzle timing assist

    /// <summary>One slice of puzzle time (tests call it).</summary>
    public void Step(float d)
    {
        foreach (var l in Lamps)
        {
            if (Hot(l.Host)) { Clear(l.Host); Light(l); }
            else if (l.Lit && SwingNear(l.Node, PyreTuning.BladeReach)) PutOut(l);
        }

        if (_source != null && !SourceTaken && P != null && IsInstanceValid(P))
        {
            bool use = Input.IsActionPressed(InputActions.Use);
            var by = Remiris.Coop.CoopWorld.UserNear(GetTree(), _source.GlobalPosition, PyreTuning.UseReach, use, P);   // v9 co-op: either player
            bool any = by != null;
            if (any && !_useWas) TakeSource();
            _useWas = any;
        }

        foreach (var f in Fuels)
        {
            if (f.Burnt || f.Cut) continue;
            if (f.CutByBlade && f.Left < 0f && SwingNear(f.Node, PyreTuning.StrandReach)) { f.Cut = true; Remove(f); continue; }
            if (f.Left < 0f && Hot(f.Host)) Ignite(f);
            if (f.Left < 0f) continue;
            f.Left -= d;
            // fire jumps to fuel close by once this piece has burned a moment
            if (f.Kind == "fuel_roots" && f.BurnSeconds - f.Left >= PyreTuning.SpreadAfter)
                foreach (var o in Fuels) if (o != f && o.Kind == "fuel_roots" && o.Room == f.Room && !o.Burnt && !o.Cut && o.Left < 0f && Near(f, o)) Ignite(o);
            if (f.Left <= 0f)
            {
                f.Burnt = true; Remove(f);
                Level.SetState(f.Id + ".burnt");
                if (f.OnBurnt.Length > 0 && _collapse != null && f.OnBurnt.Contains(_collapse.Name.ToString().Replace("M_", ""))) Collapse();
                else if (f.OnBurnt.Length > 0) Collapse();
            }
        }
        foreach (var f in Fuels) if (f.SmokeLeft > 0f) f.SmokeLeft -= d;
        if (Smoking >= PyreTuning.ChokeBales && P != null && IsInstanceValid(P))
        {
            var room = Fuels.First(f => f.SmokeLeft > 0f).Room;
            if (Level.CurrentRoom == room || Level.CurrentRoom == "")
            {
                Chokes++;
                P.GlobalPosition = Level.Entry(room);
                P.Post("The smoke is too thick. You stagger back to the door.");
                foreach (var f in Fuels.Where(x => x.Kind == "fuel_smoke")) f.SmokeLeft = 0f;
            }
        }

        if (LineBurning)
        {
            LineFront += LineDir * _lineSpeed * d;
            foreach (var w in Wicks)
                if (!w.Lit && (LineDir > 0 ? LineFront >= w.X : LineFront <= w.X)) { w.Lit = true; Level.SetState(w.Id + ".lit"); LookState(w.Opens, "lit"); if (w.Opens.Length > 0) Level.OpenDoor(w.Opens); }
            if (LineFront > Mathf.Max(_lineFrom, _lineTo) + 0.5f || LineFront < Mathf.Min(_lineFrom, _lineTo) - 0.5f) LineBurning = false;
        }

        if (_sealHost != null && IsInstanceValid(_sealHost) && !SealsMelted && Level.Doors.TryGetValue(_sealDoor, out var seal) && !seal.Open)
        {
            SealHeat = Hot(_sealHost) ? SealHeat + d : Mathf.Max(0f, SealHeat - d * 0.5f);
            _sealGlow.LightEnergy = 2.4f * SealHeat / PyreTuning.SealMeltSeconds;
            if (SealHeat >= PyreTuning.SealMeltSeconds) { SealsMelted = true; Level.SetState("r4_seals_melted"); Level.OpenDoor(_sealDoor); }
        }
        if (_storeHost != null && !StoreBlown)
        {
            if (Hot(_storeHost)) StoreHeat += d; else StoreHeat = Mathf.Max(0f, StoreHeat - d);
            if (StoreHeat >= PyreTuning.StoreHeatSeconds) BlowStore();
        }
    }

    bool Near(Fuel a, Fuel b) => Flat(a.Node.GlobalPosition - b.Node.GlobalPosition) <= PyreTuning.SpreadReach;

    public void Ignite(Fuel f)
    {
        if (f.Left >= 0f || f.Burnt || f.Cut) return;
        f.Left = f.BurnSeconds;
        if (f.Kind == "fuel_smoke") f.SmokeLeft = f.SmokeSeconds;
        LookState(f.Id, f.Kind == "fuel_smoke" ? "smouldering" : "burning");
        f.Node.AddChild(new OmniLight3D { Name = "Fire", LightColor = new Color("#FF7A1A"), OmniRange = 6f, LightEnergy = 2f, Position = Vector3.Up });
    }

    void Remove(Fuel f)
    {
        if (f.Kind == "fuel_smoke") { f.Node.GetNodeOrNull("Fire")?.QueueFree(); LookState(f.Id, "ash"); return; }   // a bale stays, burnt out
        f.Node.Visible = false;
        foreach (var c in f.Node.GetChildren().OfType<CsgShape3D>()) c.UseCollision = false;
    }

    void Collapse()
    {
        if (_collapse == null || _collapse.Visible) return;
        _collapse.Visible = true;
        if (_collapse.GetMeta("id", "").AsString() is { Length: > 0 } cid) LookFallen(cid);
        if (_collapse.GetNodeOrNull<CsgBox3D>("Shape") is { } cs) cs.UseCollision = true;
        Level.SetState("r2_roof_fall");
    }

    public void TakeSource()
    {
        if (SourceTaken) return;
        SourceTaken = true;
        Level.SetState("pyre_source_taken");
        if (_source?.GetMeta("id", "").AsString() is { Length: > 0 } sid) LookState(sid, "unlit");
        SourceTook?.Invoke();
    }

    public void BlowStore()
    {
        if (StoreBlown) return;
        StoreBlown = true;
        StoryFlags.Set("pyre_store_burned");
        if (_storeHost?.GetParent()?.GetParent() is Node3D sm && sm.GetMeta("id", "").AsString() is { Length: > 0 } stid) LookState(stid, "blown");
        Level.SetState("r6_blast");
        if (_ramp != null) { _ramp.Visible = true; foreach (var c in _ramp.GetChildren().OfType<CsgShape3D>()) c.UseCollision = true; }
        if (P != null && IsInstanceValid(P) && _ramp != null && Level.ToLocal(P.GlobalPosition) - _ramp.Position is { Z: > 1.6f and < 6f, X: > -11.5f and < 2f } by && Mathf.Abs(by.Y) < 9f)
            P.TeleportTo(P.GlobalPosition - Level.GlobalBasis.Z * (by.Z - 1.4f), P.GlobalRotation.Y);   // 12/31: thrown clear of where the wall comes down
        if (_storeHost?.GetParent() is CsgShape3D shape) { shape.UseCollision = false; shape.Visible = false; }
        Remiris.Audio.AudioHooks.Play("sting_chase");
    }
}

public static class PyreTuning
{
    public const float BladeReach = 1.8f;        // PROTOTYPE [GUESS] a swing this close puts a lamp out
    public const float StrandReach = 2.6f;       // PROTOTYPE [GUESS] the hanging strand is cut by a jumping swing under it
    public const float UseReach = 2f;            // PROTOTYPE [GUESS]
    public const float SpreadReach = 3.2f;       // PROTOTYPE [GUESS] fire jumps between roots this close
    public const float SpreadAfter = 1.5f;       // PROTOTYPE [GUESS] seconds a root burns before fire jumps on
    public const float BaleBurnSeconds = 6f;     // PROTOTYPE [GUESS]
    public const float SealMeltSeconds = 3f;     // PROTOTYPE 12/29: Pyre held on the wax seals this long runs them off the door
    public const int ChokeBales = 3;             // pyre_blockout r5: three bales burning at once choke the player
    public const float StoreHeatSeconds = 3f;    // pyre_blockout r6: Pyre on the doors for 3 s
}
