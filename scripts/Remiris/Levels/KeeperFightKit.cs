using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude, combat 12/04] The Keeper's dais (art thread KC_dais_&lt;power&gt;, three stone rings with a power
/// sigil that lights when the Keeper wakes and goes out when it falls). The dais stands behind the Keeper, away from the
/// way the player came in, as the seat it rose from: the fight stays on the flat floor, so the rings are set dressing
/// with no collision (they are 0.47 m steps). Without the art file, three greybox rings and a sigil disc stand in.</summary>
public static class KeeperDais
{
    /// <summary>The dais file's power word for a labyrinth id.</summary>
    public static string Word(string labyrinth) => labyrinth switch { "dawnlight" => "dawn", _ => labyrinth };
    static Polarity Power(string labyrinth) => labyrinth switch
    {
        "pyre" => Polarity.Thermal, "hoarfrost" => Polarity.Kinetic, "volt" => Polarity.Electrostatic, "aqua" => Polarity.Aqua,
        "thrum" => Polarity.Resonant, "draw" => Polarity.Gravitational, _ => Polarity.Luminous,
    };

    /// <summary>Place a dais at a point, facing a point (the Keeper's side). Returns its root (named "KeeperDais").</summary>
    public static Node3D Place(Node parent, string labyrinth, Vector3 at, Vector3 face)
    {
        if (parent == null || !GodotObject.IsInstanceValid(parent)) return null;
        var root = new Node3D { Name = "KeeperDais" };
        parent.AddChild(root);
        root.GlobalPosition = at;
        var to = face - at; to.Y = 0f;
        if (to.LengthSquared() > 0.01f) root.GlobalRotation = new Vector3(0f, Mathf.Atan2(to.X, to.Z), 0f);
        root.Scale = Vector3.One * Constants.KeeperDaisScale;
        var art = Remiris.Art.ProxyArt.Make($"pieces/KC_dais_{Word(labyrinth)}.glb");
        if (art != null)
        {
            art.Name = "Look";
            root.AddChild(art);
            foreach (var s in Sigils(art)) s.Visible = false;   // hidden_at_start
        }
        else Greybox(root, Power(labyrinth));
        root.SetMeta("labyrinth", labyrinth);
        return root;
    }

    static void Greybox(Node3D root, Polarity pol)
    {
        var stone = new StandardMaterial3D { AlbedoColor = new Color("#6E6A62"), Roughness = 0.9f };
        float[] r = { 6.4f, 4.6f, 2.8f };
        for (int i = 0; i < 3; i++)
            root.AddChild(new MeshInstance3D { Name = $"Ring{i}", Mesh = new CylinderMesh { TopRadius = r[i], BottomRadius = r[i], Height = 0.47f }, MaterialOverride = stone, Position = new Vector3(0f, 0.235f + 0.47f * i, 0f) });
        var c = PolarityVisuals.Color(pol);
        var glow = new StandardMaterial3D { AlbedoColor = c, EmissionEnabled = true, Emission = c, EmissionEnergyMultiplier = 2f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        root.AddChild(new MeshInstance3D { Name = "sigil", Mesh = new CylinderMesh { TopRadius = 1.6f, BottomRadius = 1.6f, Height = 0.02f }, MaterialOverride = glow, Position = new Vector3(0f, 1.42f, 0f), Visible = false });
    }

    static IEnumerable<Node3D> Sigils(Node n)
    {
        foreach (var c in n.GetChildren())
        {
            if (c is Node3D d && d.Name.ToString().StartsWith("sigil")) yield return d;
            foreach (var s in Sigils(c)) yield return s;
        }
    }

    public static bool Lit(Node3D dais) => dais != null && GodotObject.IsInstanceValid(dais) && Sigils(dais).Any(s => s.Visible);

    /// <summary>The Keeper wakes ("lit") or falls ("cleared"). The art thread's SetState runs when it is wired; the sigil is
    /// shown or hidden here either way, so the greybox and the tests agree with the art.</summary>
    public static void Set(Node3D dais, bool lit)
    {
        if (dais == null || !GodotObject.IsInstanceValid(dais)) return;
        foreach (var s in Sigils(dais)) s.Visible = lit;
        if (dais.GetNodeOrNull<Node3D>("Look") is { } look) BossArenaChemistry.SetState?.Invoke(look, lit ? "lit" : "cleared");
    }

    /// <summary>Where the dais goes for a Keeper standing at <paramref name="keeper"/>, met by a player at
    /// <paramref name="player"/>: straight behind the Keeper, clear of it.</summary>
    public static Vector3 Behind(Vector3 keeper, Vector3 player)
    {
        var away = keeper - player; away.Y = 0f;
        away = away.LengthSquared() > 0.01f ? away.Normalized() : Vector3.Forward;
        return keeper with { Y = keeper.Y - 0.05f } + away * (6.4f * Constants.KeeperDaisScale + Constants.KeeperDaisGap);
    }
}

/// <summary>The Cinder Warden in the Lamp Cellars' furnace hall: the hall's own six braziers (KeeperArena) are the ones
/// that feed its ward, not a second ring. The runner's braziers are moved onto the hall's spots and the hall's own flames
/// hidden; a Pyre cast on a dark one still relights it (the Warden drinks every fire you light), and both stay in step.</summary>
public partial class PyreFight : Node
{
    public KeeperArena Arena;
    public BossRunner Runner;
    bool[] _was = System.Array.Empty<bool>();
    public int Synced { get; private set; }

    public static PyreFight Attach(KeeperArena arena, BossRunner runner)
    {
        if (arena == null || runner == null || arena.Burning.Count == 0) return null;
        var f = new PyreFight { Name = "PyreFight", Arena = arena, Runner = runner };
        arena.AddChild(f);
        var spots = arena.Pieces.Where(p => p.Kind == "brazier").Select(p => p.At).ToList();
        for (int i = 0; i < runner.Braziers.Count; i++)
        {
            var b = runner.Braziers[i];
            if (!IsInstanceValid(b)) continue;
            if (i < spots.Count) { b.GlobalPosition = spots[i]; b.Set(arena.Burning[i]); }
            else b.QueueFree();
        }
        runner.Braziers.RemoveAll(b => !IsInstanceValid(b) || b.IsQueuedForDeletion());
        arena.ShowFlames(false);
        // v10 art: with the hall's great braziers dressed, the runner's own grey bowls stop drawing (their flame light stays)
        if (arena.Level?.Kit is PyreKit pk && pk.Looks.Count > 0)
            foreach (var b in runner.Braziers) foreach (var mi in b.GetChildren().OfType<MeshInstance3D>()) Remiris.World.LayerSwap.Set(mi, 0);
        f._was = runner.Braziers.Select(b => b.Lit).ToArray();
        return f;
    }

    public override void _PhysicsProcess(double delta) => Step();

    /// <summary>Whichever side changed since the last tick wins: a blade or the Warden's relight changes the runner's
    /// brazier; a Pyre cast changes the hall's.</summary>
    public void Step()
    {
        int n = Mathf.Min(Runner?.Braziers.Count ?? 0, Arena?.Burning.Count ?? 0);
        if (_was.Length < n) System.Array.Resize(ref _was, n);
        for (int i = 0; i < n; i++)
        {
            var b = Runner.Braziers[i];
            if (!IsInstanceValid(b)) continue;
            if (b.Lit != _was[i])
            {
                if (b.Lit) Arena.Relight(i); else { Arena.PutOut(i); Remiris.Story.EndgameLines.Keeper("pyre", Arena.LitCount == 0 ? "all_dark" : "brazier_out", Runner.Body); }
                Synced++;
            }
            else if (Arena.Burning[i] != b.Lit) { b.Set(Arena.Burning[i]); Synced++; if (b.Lit) Remiris.Story.EndgameLines.Keeper("pyre", "brazier_fed", Runner.Body); }
            _was[i] = b.Lit;
        }
    }
}

/// <summary>The Rime Bride in the frozen hall: the lantern rule. While the player carries Edda's lantern (HoarfrostKit),
/// each of her moves is named over her as its wind-up starts, so the echo and the lance are read before they come.</summary>
public partial class RimeFight : Node
{
    public KeeperArena Arena;
    public BossRunner Runner;
    /// <summary>Tests: stands in for HoarfrostKit's lantern.</summary>
    public System.Func<bool> Lantern;
    public int Shown { get; private set; }
    public string LastShown { get; private set; } = "";
    bool _noLanternSaid;
    BossData.Move _seen;
    bool _carried;
    public LevelBeats Beats;
    /// <summary>Times the player set the lantern down while she still stood (hf_keeper_setdown).</summary>
    public int SetDowns { get; private set; }

    public static RimeFight Attach(KeeperArena arena, BossRunner runner)
    {
        var f = new RimeFight { Name = "RimeFight", Arena = arena, Runner = runner };
        (arena ?? (Node)runner).AddChild(f);
        f.Lantern = () => arena != null && arena.LanternShowsNextMove;
        f.Beats = new LevelBeats { Name = "RimeBeats", Player = () => arena?.Level?.Player };
        f.AddChild(f.Beats);
        return f;
    }

    public override void _PhysicsProcess(double delta) => Step();

    public void Step()
    {
        var mv = Runner?.Moves;
        var body = Runner?.Body;
        if (mv == null || body == null || !IsInstanceValid(body)) return;
        bool carrying = Lantern?.Invoke() ?? false;
        if (_carried && !carrying && body.Health is { IsDead: false })
        {   // the lantern set down mid-fight: she looks at it, and copies nothing for a moment
            SetDowns++;
            mv.RestCopy(Constants.BrideSetdownRest);
            Beats?.Play("hf_keeper_setdown");
        }
        _carried = carrying;
        var cur = mv.Now == BossMoves.Step.Windup ? mv.Current : null;
        if (cur != null && !ReferenceEquals(cur, _seen) && !(Lantern?.Invoke() ?? false) && !_noLanternSaid) _noLanternSaid = Remiris.Story.EndgameLines.Keeper("hoarfrost", "no_lantern", body);
        if (cur != null && !ReferenceEquals(cur, _seen) && (Lantern?.Invoke() ?? false))
        {
            if (Shown == 0) { Remiris.Story.EndgameLines.Keeper("hoarfrost", "lantern_first", body); Beats?.Play("hf_keeper_lantern"); } else Remiris.Story.EndgameLines.Keeper("hoarfrost", "lantern_named", body);
            Shown++;
            LastShown = cur.Name;
            Remiris.Feedback.DamageNumber.SpawnText(body.GetTree().CurrentScene ?? body.GetParent(), body.GlobalPosition + Vector3.Up * 3.2f,
                "the lantern shows: " + cur.Name, PolarityVisuals.Color(Polarity.Kinetic));
        }
        _seen = cur;
    }
}
