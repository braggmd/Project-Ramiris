using System;
using System.Threading.Tasks;
using Godot;

namespace Remiris.Core;

/// <summary>Work that makes engine resources (meshes, bodies) away from the main thread.
/// 12/31: with no display (--headless: tests, bots, the packaged Linux check) it runs at once on the calling thread instead. Godot 4.7's
/// stand-in renderer keeps its meshes in a list without a lock (servers/rendering/dummy/storage/mesh_storage.h: RID_Owner without THREAD_SAFE),
/// so two threads making meshes together broke about one start in twenty-five. The real renderers lock theirs.</summary>
public static class Workers
{
    static bool? _headless;
    public static bool Headless => _headless ??= DisplayServer.GetName() == "headless";
    public static void Run(Action work) { if (Headless) work(); else Task.Run(work); }
}
