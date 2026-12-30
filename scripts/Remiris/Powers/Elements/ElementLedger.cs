using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.World;

/// <summary>v9 world chemistry (12/03): what the elements did to a place outlives the scene, the save and the
/// quit. Each place (a block-out's scene id) keeps one world-state value, ws.chem.&lt;place&gt;, written into the story
/// flags, so every save carries it with no new save field:
/// - burnt ground (ash) with its regrowth time, snow melted to mud with its time, ice with its thaw time, sludge washed
///   clean (for good); burning ground counts as burnt;
/// - broken structures (by position and material), burnt down or not.
/// Times run on one chemistry clock (ws.chem.clock, seconds of play in any scene), so a field burnt yesterday has been
/// regrowing while the player was elsewhere: a place re-entered after its regrowth time is green again.
/// The King's Restoration: at each dawn, city property (Breakable.Owned) broken on an earlier day stands again, and burnt
/// plank floors with it. Wild ground regrows on its own clock; camps and Cult works stay broken.
/// New game and NG+ (any StoryFlags.Clear or Load) start from the flags alone, so a new life finds the world whole.
/// Rows are run-length packed: "A,z,level,due,x0,len" (A ash, M mud, I ice, C cleaned; due -1 = until restored) and
/// "B,key,burnt,owned,day".</summary>
public static class ElementLedger
{
    public const string Prefix = "chem.", ClockKey = "chem.clock";
    /// <summary>Due times are rounded to this many seconds (keeps the rows short).</summary>
    public const float Bucket = 10f;

    /// <summary>Off for the test runner (levels built and thrown away many times); its own checks turn it on.</summary>
    public static bool Enabled = true;
    public static string Place { get; private set; } = "";
    public static double Clock { get; private set; }
    static bool _clockRead;
    public static int Restored { get; private set; }
    public static int LastRows { get; private set; }
    public static int LastChars { get; private set; }
    static readonly Dictionary<string, Breakable> _pieces = new();
    static readonly Dictionary<string, (bool burnt, bool owned, int day)> _broken = new();
    /// <summary>12/30, Oriid's canon of 12/29: corruption blocks the Restoration. (place, where) near a living root: what is
    /// broken there stays broken until a dawn after the root is gone. Set by the city (Levels/RegionKitBlocks).</summary>
    public static Func<string, Vector3, bool> Corrupted;
    static bool Held(string place, string key)
    {
        if (Corrupted == null) return false;
        var p = key.Split('_');
        return p.Length >= 3 && float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) && float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var y)
            && float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var z) && Corrupted(place, new Vector3(x, y, z) * 0.5f);
    }
    static Node _root;
    static bool _hooked;

    public static void Hook()
    {
        if (_hooked) return;
        _hooked = true;
        StoryFlags.Reloaded += Forget;
        Remiris.Systems.WorldTime.DawnPassed += (day, _, _) => Dawn(day);
    }

    /// <summary>The flags were replaced (new game, NG+, a load): drop the live place without writing it.</summary>
    public static void Forget()
    {
        Place = ""; _pieces.Clear(); _broken.Clear(); _root = null; _clockRead = false; Clock = 0;
    }

    public static void Advance(float dt)
    {
        ReadClock();
        Clock += dt;
    }

    static void ReadClock()
    {
        if (_clockRead) return;
        _clockRead = true;
        Clock = double.TryParse(WorldState.Get(ClockKey, "0"), NumberStyles.Float, CultureInfo.InvariantCulture, out var c) ? c : 0;
    }

    static string Key(Breakable b)
    {
        var c = b.Center;
        return string.Create(CultureInfo.InvariantCulture, $"{Mathf.RoundToInt(c.X * 2)}_{Mathf.RoundToInt(c.Y * 2)}_{Mathf.RoundToInt(c.Z * 2)}_{(int)b.Mat}");
    }

    static int Today => WorldState.GetInt("time.dawn_day", 0);

    // ------------------------------------------------------------------ enter and leave a place
    /// <summary>A place has painted its ground and made its structures: put back what happened here before.</summary>
    public static void Enter(string place, Node root)
    {
        Hook();
        ReadClock();
        Place = Enabled ? place ?? "" : "";
        _root = root;
        _pieces.Clear(); _broken.Clear();
        if (Place.Length == 0) return;
        if (root != null) root.TreeExiting += () => { if (_root == root) Leave(); };
        foreach (var b in Breakable.All)
            if (GodotObject.IsInstanceValid(b) && b.IsInsideTree() && (root == null || root.IsAncestorOf(b))) _pieces.TryAdd(Key(b), b);
        Apply(WorldState.Get(Prefix + Place));
    }

    /// <summary>Write the live place into its flag (before a save is captured, and when the scene goes).</summary>
    public static void Flush()
    {
        if (!Enabled) return;
        ReadClock();
        WorldState.Set(ClockKey, Math.Round(Clock, 1).ToString(CultureInfo.InvariantCulture));
        if (Place.Length == 0) return;
        WorldState.Set(Prefix + Place, Capture());
    }

    /// <summary>The scene is going: write it, then forget it.</summary>
    public static void Leave()
    {
        if (Place.Length > 0) Flush();
        Place = ""; _pieces.Clear(); _broken.Clear(); _root = null;
    }

    /// <summary>A structure of the live place broke (ElementWorld's StructureBreak event).</summary>
    public static void Broke(Breakable b)
    {
        if (Place.Length == 0 || b == null) return;
        string k = _pieces.FirstOrDefault(kv => kv.Value == b).Key;
        if (k == null) return;
        _broken[k] = (b.BurnedDown, b.Owned, Today);
    }

    /// <summary>The King's Restoration over everything at once (the sandbox's F9): the live place is whole.</summary>
    public static void RestoredAll()
    {
        _broken.Clear();
        if (Place.Length > 0) WorldState.Set(Prefix + Place, "");
    }

    // ------------------------------------------------------------------ dawn
    public static void Dawn(int day)
    {
        // the live place: city property broken before today stands again, and its burnt plank floors
        foreach (var (k, v) in _broken.Where(kv => kv.Value.owned && kv.Value.day < day && !Held(Place, kv.Key)).ToList())
        {
            if (_pieces.TryGetValue(k, out var b) && GodotObject.IsInstanceValid(b)) b.Restore();
            _broken.Remove(k);
            Restored++;
        }
        if (Place.Length > 0)
            foreach (var c in ElementWorld.Grid.Cells.Where(c => c.Base == Surface.Planks && c.Now == Surface.Ash && !c.Burning && Corrupted?.Invoke(Place, c.Center) != true).ToList())
                ElementWorld.Grid.Load(c, Surface.Planks, 0f);
        // every other place, in its flag
        foreach (var f in StoryFlags.All.Where(f => f.StartsWith(WorldState.ValuePrefix + Prefix) && !f.StartsWith(WorldState.ValuePrefix + ClockKey + "=")).ToList())
        {
            int eq = f.IndexOf('=');
            string place = f[(WorldState.ValuePrefix.Length + Prefix.Length)..eq];
            if (place == Place) continue;
            var keep = new List<string>();
            foreach (var row in f[(eq + 1)..].Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var p = row.Split(',');
                if (p[0] == "B" && p.Length >= 5 && p[3] == "1" && int.TryParse(p[4], out int d) && d < day && !Held(place, p[1])) { Restored++; continue; }
                if (p[0] == "A" && p.Length >= 6 && p[3] == "-1") { Restored++; continue; }   // plank floors (never regrow) are rebuilt
                keep.Add(row);
            }
            WorldState.Set(Prefix + place, string.Join(";", keep));
        }
    }

    // ------------------------------------------------------------------ rows
    static string Code(ElementCell c)
    {
        if (c.Cleaned) return "C";
        if (c.Burning || c.Now == Surface.Ash) return "A";
        if (c.Now == Surface.Ice && c.Base != Surface.Ice) return "I";
        if (c.Now == Surface.Mud && c.Base == Surface.Snow) return "M";
        return null;
    }

    static long Due(ElementCell c, string code)
    {
        float regrow = ElementWorld.Grid.RegrowLeft(c);
        float left = code switch
        {
            "A" when c.Burning => c.Base == Surface.Planks ? -1f : c.Base == Surface.Sludge ? ElementTuning.SludgeReturnSeconds : ElementTuning.RegrowSeconds,
            "A" => c.Base == Surface.Planks && regrow <= 0f ? -1f : regrow,
            "M" => regrow,
            "I" => ElementWorld.Grid.IceLeftOf(c),
            _ => -1f,
        };
        if (left < 0f) return -1;
        return (long)Math.Ceiling((Clock + left) / Bucket);
    }

    /// <summary>The live place as rows.</summary>
    public static string Capture()
    {
        var rows = new List<string>();
        var marks = new List<(string code, int z, int l, long due, int x)>();
        foreach (var c in ElementWorld.Grid.Cells)
        {
            var code = Code(c);
            if (code == null) continue;
            long due = Due(c, code);
            if (due >= 0 && due * Bucket <= Clock) continue;
            marks.Add((code, c.Z, c.Level, due, c.X));
        }
        foreach (var g in marks.GroupBy(m => (m.code, m.z, m.l, m.due)))
        {
            var xs = g.Select(m => m.x).OrderBy(x => x).ToList();
            int start = xs[0], prev = xs[0];
            for (int i = 1; i <= xs.Count; i++)
            {
                if (i < xs.Count && xs[i] == prev + 1) { prev = xs[i]; continue; }
                rows.Add(string.Create(CultureInfo.InvariantCulture, $"{g.Key.code},{g.Key.z},{g.Key.l},{g.Key.due},{start},{prev - start + 1}"));
                if (i < xs.Count) start = prev = xs[i];
            }
        }
        foreach (var (k, v) in _broken.OrderBy(kv => kv.Key))
            rows.Add(string.Create(CultureInfo.InvariantCulture, $"B,{k},{(v.burnt ? 1 : 0)},{(v.owned ? 1 : 0)},{v.day}"));
        LastRows = rows.Count;
        var s = string.Join(";", rows);
        LastChars = s.Length;
        return s;
    }

    static void Apply(string payload)
    {
        if (string.IsNullOrEmpty(payload)) return;
        foreach (var row in payload.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var p = row.Split(',');
            if (p[0] == "B" && p.Length >= 5)
            {
                if (!_pieces.TryGetValue(p[1], out var b) || !GodotObject.IsInstanceValid(b)) continue;
                b.LoadBroken(p[2] == "1");
                _broken[p[1]] = (p[2] == "1", p[3] == "1", int.TryParse(p[4], out int d) ? d : 0);
                continue;
            }
            if (p.Length < 6 || !int.TryParse(p[1], out int z) || !int.TryParse(p[2], out int l) || !long.TryParse(p[3], out long due)
                || !int.TryParse(p[4], out int x0) || !int.TryParse(p[5], out int len)) continue;
            float left = due < 0 ? 0f : (float)(due * Bucket - Clock);
            if (due >= 0 && left <= 0f) continue;   // it regrew (thawed) while the player was away
            for (int x = x0; x < x0 + len; x++)
            {
                var c = ElementWorld.Grid.Cell(x, z, l);
                if (c == null) continue;
                switch (p[0])
                {
                    case "A": ElementWorld.Grid.Load(c, Surface.Ash, left); break;
                    case "M": ElementWorld.Grid.Load(c, Surface.Mud, left); break;
                    case "I": ElementWorld.Grid.Load(c, Surface.Ice, left); break;
                    case "C": ElementWorld.Grid.Load(c, Surface.Water, 0f, cleaned: true); break;
                }
            }
        }
    }
}
