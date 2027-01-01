using System;
using Godot;
using GArray = Godot.Collections.Array;
using GDict = Godot.Collections.Dictionary;

namespace Remiris.Core;

/// <summary>12/31: the engine calls that read a C#-owned object for long enough to lose it. Godot's C# layer hands the engine a bare pointer, and
/// nothing keeps the C# object alive while the engine works: a garbage collection in that moment frees it under the engine's hands. The worst case
/// needs no mistake of ours: AddSurfaceFromArrays(prim, arrays) makes an empty lods dictionary for the argument left out, and that one is garbage
/// from the first moment. It broke about one start in forty-eight, and any later mesh or save could have done the same.
/// Use these in place of the engine's own (tag "enginecalls" checks that nobody goes round them).</summary>
public static class EngineCalls
{
    static readonly Godot.Collections.Array<GArray> NoShapes = new();
    static readonly GDict NoLods = new();
    static readonly GArray NoBones = new();

    public static void Surface(this ArrayMesh m, Mesh.PrimitiveType prim, GArray arrays, Mesh.ArrayFormat flags = 0)
    { m.AddSurfaceFromArrays(prim, arrays, NoShapes, NoLods, flags); GC.KeepAlive(arrays); GC.KeepAlive(m); }

    public static void Surface(this ImporterMesh m, Mesh.PrimitiveType prim, GArray arrays, Material mat, string name, ulong flags)
    { m.AddSurface(prim, arrays, NoShapes, NoLods, mat, name, flags); GC.KeepAlive(arrays); GC.KeepAlive(mat); GC.KeepAlive(m); }

    public static void Lods(this ImporterMesh m, float normalMerge, float normalSplit) { m.GenerateLods(normalMerge, normalSplit, NoBones); GC.KeepAlive(m); }
    public static ArrayMesh Finished(this ImporterMesh m) { var r = m.GetMesh(null); GC.KeepAlive(m); return r; }
    public static ArrayMesh Built(this SurfaceTool st) { var r = st.Commit(); GC.KeepAlive(st); return r; }
    public static void BuiltInto(this SurfaceTool st, ArrayMesh into) { st.Commit(into); GC.KeepAlive(st); GC.KeepAlive(into); }
    public static GArray Arrays(this Mesh m, int surface) { var r = m.SurfaceGetArrays(surface); GC.KeepAlive(m); return r; }
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Resource> Held = new();
    /// <summary>A resource from a file, held from its first use on. Godot keeps loaded files by itself, and hands out the same one again; when the
    /// collector is just then clearing the C# side of it, the load failed with "Handle is not initialized" (a foe without its model).</summary>
    public static T Load<T>(string path) where T : Resource
    {
        if (Held.TryGetValue(path, out var r) && r is T t && GodotObject.IsInstanceValid(t)) return t;
        var made = ResourceLoader.Load<T>(path, "", ResourceLoader.CacheMode.Reuse); if (made != null) Held[path] = made; return made;
    }
    public static string Json(GDict d, string indent = "") { string s = Godot.Json.Stringify(d, indent); GC.KeepAlive(d); return s; }
    public static string Json(Variant v, string indent = "") { string s = Godot.Json.Stringify(v, indent); GC.KeepAlive((object)v); return s; }   // (boxed: what the variant holds lives on in the box)
    public static string Json(GArray a, string indent = "") { string s = Godot.Json.Stringify(a, indent); GC.KeepAlive(a); return s; }

    /// <summary>Sets a playing sound's volume, but only when one could hear the change. Each write makes the engine
    /// throw away the sound's old list of volumes two frames later, whether or not its mixer is still copying it
    /// (audio_server.cpp, bus_details_graveyard). Two runs of the game at many times real speed died there, and the
    /// music's layers wrote every frame. Fewer writes, fewer chances.</summary>
    public static void Volume(AudioStreamPlayer p, float db) { if (Heard(p.VolumeDb, db)) p.VolumeDb = db; }
    public static void Volume(AudioStreamPlayer3D p, float db) { if (Heard(p.VolumeDb, db)) p.VolumeDb = db; }
    /// <summary>A step of a tenth of a decibel, or any step into or out of silence.</summary>
    public static bool Heard(float was, float db) => was != db && (Mathf.Abs(was - db) >= 0.1f || db <= -79.9f || was <= -79.9f);
}
