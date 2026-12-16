using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Remiris.Levels;

/// <summary>v9.0 M5: reads the story thread's level block-outs (data/levels/&lt;name&gt;_blockout.json, copied from
/// the vault's Claude/scripts/levels/, schema 1). Metres. Each room has "at" (its entry door centre in the level frame)
/// and a size; everything inside a room is room-local: origin at the entry door centre, +z forward (into the room),
/// +y up, x across. The Keeper arena is a round room whose entry edge is at "at".
/// Unknown keys are kept on each object (Raw) so later puzzle code can read them without a schema change.</summary>
public sealed class BlockoutData
{
    public const string Folder = "res://data/levels/";

    public sealed class Obj
    {
        public string Id = "", Kind = "";
        public Vector3 Pos;
        public readonly Dictionary<string, string> Raw = new();
        public readonly Dictionary<string, List<Vector3>> Points = new();
        public float Num(string key, float or = 0f) =>
            Raw.TryGetValue(key, out var s) && float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : or;
        public string Str(string key, string or = "") => Raw.TryGetValue(key, out var s) ? s : or;
        public bool Has(string key) => Raw.ContainsKey(key) || Points.ContainsKey(key);
        /// <summary>"to": the far end of a stair, bridge or ramp (room-local), or null.</summary>
        public Vector3? To => Points.TryGetValue("to", out var l) && l.Count == 1 ? l[0] : null;
        /// <summary>"size" as [w, h, l], or null.</summary>
        public Vector3? Size => Points.TryGetValue("size", out var l) && l.Count == 1 ? l[0] : null;
    }

    public sealed class Foe
    {
        public string Id = "", Body = "", Behaviour = "", Ward = "", Wake = "";
        public int Tier = 1;
        public Vector3 Pos;
    }

    public sealed class Room
    {
        public string Id = "", Name = "", Shape = "", Hint = "", Boss = "", BossData = "";
        public Vector3 At;
        public float W = 10f, L = 10f, H = 6f, Radius;
        public float Minutes;
        public bool VirtueRoom, IsKeeper;
        public readonly List<Obj> Objects = new();
        public readonly List<Foe> Foes = new();
        public readonly List<Vector3> Echo = new();
        public string EchoBeat = "";
        public bool Round => Radius > 0f || Shape.StartsWith("round");
        public bool Shaft => Shape.Contains("vertical");
        public float Length => Open ? Radius * 2f : Round ? Radius * 2f : L;
        /// <summary>Open-scale site (Volt, Aqua, Thrum): "centre" + "radius" in one pocket world, no walls or corridors.
        /// At is the centre and everything inside is local to it.</summary>
        public bool Open;
        /// <summary>The Echo: when it shows ("on entry", "first cast or 60 s"...) and the flag it sets when watched.</summary>
        public string EchoAfter = "", EchoSets = "";
        public bool HasEcho, Follow;
        /// <summary>moon_prison's last room: the window in the far wall as (w, h, bottom y), or zero.</summary>
        public Vector3 Window;
    }

    /// <summary>One beat of a beat-script block-out (the Festival escape): where it happens in words, what it teaches,
    /// and its pieces. Placement on the ground is the course builder's (FestivalCourse).</summary>
    public sealed class Beat
    {
        public string Id = "", Clock = "", Scene = "", Where = "", Teaches = "", Status = "", Alt = "";
        public readonly List<Obj> Pieces = new();
    }

    public string Name = "", Scene = "", Labyrinth = "", About = "";
    /// <summary>Beat-script files (festival_blockout.json): the beats in order, the frame in words, the child's body.</summary>
    public readonly List<Beat> Beats = new();
    public string Frame = "", ChildBody = "", FoeBudget = "";
    /// <summary>Open-scale files: the pocket world's size (x, z metres), sky, ground, landmark, tide (Aqua) in words.</summary>
    public Vector2 WorldSize;
    public string Sky = "", Ground = "", Landmark = "", Tide = "";
    public bool OpenScale => Rooms.Any(r => r.Open);
    public bool BeatScript => Beats.Count > 0;
    public float CorridorW = 3f, CorridorH = 4f, CorridorL = 6f;
    public readonly List<Room> Rooms = new();
    public Room Keeper;
    public readonly List<string> Flags = new();
    /// <summary>player.ice: how long a Hoarfrost bridge piece is and how long it lasts, when the file says.</summary>
    public (float length, float seconds)? Ice;
    public readonly List<string> Errors = new();
    public IEnumerable<Room> AllRooms => Keeper == null ? Rooms : Rooms.Append(Keeper);
    public Room RoomById(string id)
    {   // a plain loop: asked every frame (Blockout.Track), the LINQ made garbage each time
        foreach (var r in Rooms) if (r.Id == id) return r;
        return Keeper != null && Keeper.Id == id ? Keeper : null;
    }

    public static IEnumerable<string> Names()
    {
        using var d = DirAccess.Open(Folder);
        if (d == null) yield break;
        foreach (var f in d.GetFiles().Select(x => x.EndsWith(".remap") ? x[..^6] : x).Where(x => x.EndsWith("_blockout.json")).OrderBy(x => x))
            yield return f[..^"_blockout.json".Length];
    }

    public static BlockoutData Load(string name)
    {
        var path = Folder + name + "_blockout.json";
        if (!FileAccess.FileExists(path)) return new BlockoutData { Name = name, Errors = { $"no file at {path}" } };
        using var f = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        return Parse(name, f.GetAsText());
    }

    // ---- readers
    static bool Has(JsonElement e, string k, out JsonElement v) { v = default; return e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out v); }
    static string S(JsonElement e, string k) => Has(e, k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
    /// <summary>A number, or the leading number of a string ("6 at the top, 16 at the bottom" reads 6; the larger is taken by Max).</summary>
    static float F(JsonElement e, string k, float or)
    {
        if (!Has(e, k, out var v)) return or;
        if (v.ValueKind == JsonValueKind.Number) return v.GetSingle();
        if (v.ValueKind == JsonValueKind.String)
        {
            var nums = System.Text.RegularExpressions.Regex.Matches(v.GetString(), @"\d+(\.\d+)?").Select(m => float.Parse(m.Value, CultureInfo.InvariantCulture)).ToList();
            if (nums.Count > 0) return nums.Max();
        }
        return or;
    }
    static Vector3? V(JsonElement v)
    {
        if (v.ValueKind != JsonValueKind.Array) return null;
        var n = v.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.Number).Select(x => x.GetSingle()).ToList();
        return n.Count == 3 ? new Vector3(n[0], n[1], n[2]) : n.Count == 2 ? new Vector3(n[0], 0f, n[1]) : null;
    }
    static Vector3 Vec(JsonElement e, string k) => Has(e, k, out var v) ? V(v) ?? Vector3.Zero : Vector3.Zero;

    public static BlockoutData Parse(string name, string text)
    {
        var d = new BlockoutData { Name = name };
        JsonDocument doc;
        try { doc = JsonDocument.Parse(text, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }); }
        catch (JsonException e) { d.Errors.Add($"{name}: not valid JSON ({e.Message})"); return d; }
        using (doc)
        {
            var r = doc.RootElement;
            d.Scene = S(r, "scene"); d.Labyrinth = S(r, "labyrinth"); d.About = S(r, "about");
            if (Has(r, "corridor", out var c)) { d.CorridorW = F(c, "width", 3f); d.CorridorH = F(c, "height", 4f); d.CorridorL = F(c, "length", 6f); }
            if (Has(r, "rooms", out var rooms) && rooms.ValueKind == JsonValueKind.Array)
                foreach (var x in rooms.EnumerateArray()) d.Rooms.Add(ReadRoom(x, d.Errors));
            // open-scale labyrinths: "sites" in a "world"
            if (Has(r, "sites", out var sites) && sites.ValueKind == JsonValueKind.Array)
                foreach (var x in sites.EnumerateArray()) d.Rooms.Add(ReadRoom(x, d.Errors));
            if (Has(r, "world", out var w) && w.ValueKind == JsonValueKind.Object)
            {
                if (Has(w, "size", out var ws) && V(ws) is Vector3 wv) d.WorldSize = new Vector2(wv.X, wv.Z);
                d.Sky = S(w, "sky"); d.Ground = S(w, "ground"); d.Landmark = S(w, "landmark"); d.Tide = S(w, "tide");
            }
            // the moon prison: Cassius's landing and the last room follow the halls, in that order
            foreach (var extra in new[] { "cassius", "lastRoom" })
                if (Has(r, extra, out var ex) && ex.ValueKind == JsonValueKind.Object) d.Rooms.Add(ReadRoom(ex, d.Errors));
            // beat scripts (the Festival escape)
            if (Has(r, "beats", out var beats) && beats.ValueKind == JsonValueKind.Array)
            {
                d.Frame = S(r, "frame"); d.ChildBody = S(r, "childBody"); d.FoeBudget = S(r, "foeBudget");
                foreach (var b in beats.EnumerateArray())
                {
                    var beat = new Beat { Id = S(b, "id"), Clock = S(b, "clock"), Scene = S(b, "scene"), Where = S(b, "where"), Teaches = S(b, "teaches"), Status = S(b, "status"), Alt = S(b, "alt") };
                    if (Has(b, "pieces", out var pcs) && pcs.ValueKind == JsonValueKind.Array)
                        foreach (var pc in pcs.EnumerateArray()) beat.Pieces.Add(ReadObj(pc));
                    if (beat.Id == "") d.Errors.Add($"{name}: a beat without an id");
                    d.Beats.Add(beat);
                }
            }
            if (d.Rooms.Count == 0 && d.Beats.Count == 0) d.Errors.Add($"{name}: no \"rooms\", \"sites\" or \"beats\" list (not a block-out)");
            if (Has(r, "keeper", out var k) && k.ValueKind == JsonValueKind.Object) { d.Keeper = ReadRoom(k, d.Errors); d.Keeper.IsKeeper = true; }
            if (Has(r, "player", out var pl) && Has(pl, "ice", out var ice)) d.Ice = (F(ice, "bridgeLength", 4f), F(ice, "bridgeSeconds", 5f));
            if (Has(r, "flags", out var fl) && fl.ValueKind == JsonValueKind.Array)
                d.Flags.AddRange(fl.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()));
        }
        // an open-scale file whose Keeper is written as a round room (Dawnlight's tomb hall) gets an open Keeper site
        if (d.Rooms.Any(x => x.Open) && d.Keeper is { Open: false } kr && kr.Radius > 0f) { kr.Open = true; kr.W = kr.L = kr.Radius * 2f; }
        var ids = new HashSet<string>();
        foreach (var b in d.Beats) if (!ids.Add(b.Id)) d.Errors.Add($"{name}: beat \"{b.Id}\" twice");
        foreach (var room in d.AllRooms)
        {
            if (!ids.Add(room.Id)) d.Errors.Add($"{name}: room \"{room.Id}\" twice");
            foreach (var o in room.Objects) if (o.Id != "" && !ids.Add(o.Id)) d.Errors.Add($"{name}: object \"{o.Id}\" twice");
        }
        return d;
    }

    static Obj ReadObj(JsonElement o)
    {
        var ob = new Obj { Id = S(o, "id"), Kind = S(o, "kind"), Pos = Vec(o, "pos") };
        if (o.ValueKind != JsonValueKind.Object) return ob;
        foreach (var p in o.EnumerateObject())
        {
            if (p.Name is "id" or "kind" or "pos") continue;
            if (p.Value.ValueKind == JsonValueKind.Array)
            {
                var one = V(p.Value);
                if (one != null) ob.Points[p.Name] = new() { one.Value };
                else
                {
                    var many = p.Value.EnumerateArray().Select(V).Where(v => v != null).Select(v => v.Value).ToList();
                    if (many.Count > 0) ob.Points[p.Name] = many;
                    else ob.Raw[p.Name] = string.Join(",", p.Value.EnumerateArray().Select(v => v.ToString()));
                }
            }
            else ob.Raw[p.Name] = p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() : p.Value.ToString();
        }
        return ob;
    }

    static Room ReadRoom(JsonElement x, List<string> errors)
    {
        var room = new Room
        {
            Id = S(x, "id"),
            Name = S(x, "name"),
            Hint = S(x, "hint"),
            Boss = S(x, "boss"),
            BossData = S(x, "bossData"),
            At = Has(x, "centre", out _) ? Vec(x, "centre") : Vec(x, "at"),
            Minutes = F(x, "minutes", 0f),
            VirtueRoom = Has(x, "virtueRoom", out var vr) && vr.ValueKind == JsonValueKind.True,
        };
        if (Has(x, "size", out var sz))
        {
            room.W = F(sz, "w", 10f); room.L = F(sz, "l", 10f); room.H = F(sz, "h", 6f); room.Radius = F(sz, "radius", 0f);
            room.Shape = S(sz, "shape");
            if (room.Radius > 0f) { room.W = room.L = room.Radius * 2f; }
            else if (room.Shape.StartsWith("round")) room.Radius = F(sz, "shape", room.W * 0.5f);
        }
        if (Has(x, "window", out var win) && win.ValueKind == JsonValueKind.Object)
            room.Window = new Vector3(F(win, "w", 40f), F(win, "h", 30f), F(win, "bottom_y", 4f));
        if (Has(x, "centre", out _) && Has(x, "radius", out _))
        {
            room.Open = true; room.Radius = F(x, "radius", 15f); room.W = room.L = room.Radius * 2f; room.H = 0f;
        }
        if (Has(x, "objects", out var objs) && objs.ValueKind == JsonValueKind.Array)
            foreach (var o in objs.EnumerateArray())
            {
                var ob = ReadObj(o);
                if (ob.Kind == "") errors.Add($"{room.Id}: an object without a kind ({ob.Id})");
                room.Objects.Add(ob);
            }
        if (Has(x, "foes", out var foes) && foes.ValueKind == JsonValueKind.Array)
            foreach (var f in foes.EnumerateArray())
                room.Foes.Add(new Foe
                {
                    Id = S(f, "id"),
                    Body = S(f, "body"),
                    Behaviour = S(f, "behaviour"),
                    Ward = S(f, "ward"),
                    Wake = S(f, "wake"),
                    Tier = (int)F(f, "tier", 1f),
                    Pos = Vec(f, "pos"),
                });
        if (Has(x, "echo", out var echo) && echo.ValueKind == JsonValueKind.Object)
        {
            if (Has(echo, "path", out var path) && path.ValueKind == JsonValueKind.Array)
                room.Echo.AddRange(path.EnumerateArray().Select(V).Where(v => v != null).Select(v => v.Value));
            room.EchoBeat = S(echo, "beat"); room.EchoAfter = S(echo, "after"); room.EchoSets = S(echo, "sets");
            room.Follow = Has(echo, "follow", out var fol) && fol.ValueKind == JsonValueKind.True;
            room.HasEcho = !(Has(echo, "appears", out var ap) && ap.ValueKind == JsonValueKind.False);
        }
        if (room.Id == "") errors.Add("a room without an id");
        return room;
    }
}
