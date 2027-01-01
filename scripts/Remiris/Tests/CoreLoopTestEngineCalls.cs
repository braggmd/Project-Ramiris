using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;
using Remiris.Core;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>12/31: Core/EngineCalls. The rare crash at the start came from an argument the garbage collector took while the engine read it.</summary>
    void EngineCallTests()
    {
        const string T = "enginecalls";
        string root = ProjectSettings.GlobalizePath("res://scripts"); var bare = new List<string>();
        var bad = new Regex(@"\.(AddSurfaceFromArrays|AddSurface|GenerateLods|SurfaceGetArrays|GetMesh)\(|\bJson\.Stringify\(|\b(GD|ResourceLoader)\.Load<");
        foreach (var f in System.IO.Directory.GetFiles(root, "*.cs", System.IO.SearchOption.AllDirectories))
        {
            if (f.EndsWith("EngineCalls.cs") || f.Replace((char)92, (char)47).Contains("/Tests/")) continue;
            int n = 0; foreach (var line in System.IO.File.ReadLines(f)) { n++; if (bad.IsMatch(line) && !line.TrimStart().StartsWith("//")) bare.Add($"{System.IO.Path.GetFileName(f)}:{n}"); }
        }
        Check(bare.Count == 0, "enginecalls meshes and saves go through Core/EngineCalls, which keeps their arguments alive while the engine reads them", string.Join(" ", bare.Take(8)), T);
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = new[] { Vector3.Zero, Vector3.Right, Vector3.Up };
        var m = new ArrayMesh(); m.Surface(Mesh.PrimitiveType.Triangles, a); m.Surface(Mesh.PrimitiveType.Triangles, a);
        string json = EngineCalls.Json(new Godot.Collections.Dictionary { ["a"] = 1, ["b"] = "x" });
        Check(m.GetSurfaceCount() == 2 && m.Arrays(1)[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length == 3 && json == "{\"a\":1,\"b\":\"x\"}", "enginecalls the same mesh and the same text come out", $"{m.GetSurfaceCount()} {json}", T);
        Check(!EngineCalls.Heard(-12f, -12.05f) && EngineCalls.Heard(-12f, -12.2f) && EngineCalls.Heard(-79.95f, -80f) && !EngineCalls.Heard(-80f, -80f), "enginecalls a volume is written only when one could hear it, and silence always is", "", T);
    }
}
