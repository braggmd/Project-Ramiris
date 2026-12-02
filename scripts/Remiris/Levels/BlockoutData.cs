using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Remiris.Levels;

/// <summary>v9.0 M5 (OPTION): reads the story thread's level block-outs (data/levels/&lt;name&gt;_blockout.json, copied from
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
        public float Length => Round ? Radius * 2f : L;
    }

    public string Name = "", Scene = "", Labyrinth = "", About = "";
    public float CorridorW = 3f, CorridorH = 4f, CorridorL = 6f;
    public readonly List<Room> Rooms = new();
    public Room Keeper;
    public readonly List<string> Flags = new();
    /// <summary>player.ice: how long a Hoarfrost bridge piece is and how long it lasts, when the file says.</summary>
    public (float length, float seconds)? Ice;
    public readonly List<string> Errors = new();
    public IEnumerable<Room> AllRooms => Keeper == null ? Rooms : Rooms.Append(Keeper);
    public Room RoomById(string id) => AllRooms.FirstOrDefault(r => r.Id == id);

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
            else d.Errors.Add($"{name}: no \"rooms\" list (not a room block-out)");
            if (Has(r, "keeper", out var k) && k.ValueKind == JsonValueKind.Object) { d.Keeper = ReadRoom(k, d.Errors); d.Keeper.IsKeeper = true; }
            if (Has(r, "player", out var pl) && Has(pl, "ice", out var ice)) d.Ice = (F(ice, "bridgeLength", 4f), F(ice, "bridgeSeconds", 5f));
            if (Has(r, "flags", out var fl) && fl.ValueKind == JsonValueKind.Array)
                d.Flags.AddRange(fl.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()));
        }
        var ids = new HashSet<string>();
        foreach (var room in d.AllRooms)
        {
            if (!ids.Add(room.Id)) d.Errors.Add($"{name}: room \"{room.Id}\" twice");
            foreach (var o in room.Objects) if (o.Id != "" && !ids.Add(o.Id)) d.Errors.Add($"{name}: object \"{o.Id}\" twice");
        }
        return d;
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
            At = Vec(x, "at"),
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
        if (Has(x, "objects", out var objs) && objs.ValueKind == JsonValueKind.Array)
            foreach (var o in objs.EnumerateArray())
            {
                var ob = new Obj { Id = S(o, "id"), Kind = S(o, "kind"), Pos = Vec(o, "pos") };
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
            room.EchoBeat = S(echo, "beat");
        }
        if (room.Id == "") errors.Add("a room without an id");
        return room;
    }
}
