using System;
using System.Collections.Generic;
using Godot;
using Remiris.Art;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/30: the Warrenkin at home. The Deep Warren had a gate, a great burrow and nobody in it. Now a
/// score of them walk round the burrow and stop to talk of an evening, two keep the inside of the gate, and a Listener
/// sits on each post over the outer runs. One who sees the player close stops and watches them pass. Drawn like a city
/// street (Art/StreetCrowd): one draw for each of six kinds. They only live here: no fighting, no talk of their own.</summary>
public partial class WarrenKit
{
    public const int VillageFolk = 20;       // PROTOTYPE
    public static float FolkPace = 1.0f, FolkWatch = 7f, FolkNear = 260f;   // PROTOTYPE m/s, m, m
    sealed class Kin { public StreetCrowd.Walker W; public Vector3 At; public Vector3 Mid; public float R, A, Turn, Wait, Side = 1f, Way = 1f; public bool Sits; public Vector3 Face; }
    readonly List<Kin> _kin = new();
    StreetCrowd _folk;
    int _kinGround;
    /// <summary>The Warrenkin standing about the valley, and how many are drawn now (tests).</summary>
    public int KinCount => _kin.Count;
    public int KinShown => _folk?.Shown ?? 0;
    public StreetCrowd Folk => _folk;

    void PeopleBuild(Vector3 village, Vector3 gate, Vector3 inward)
    {
        if (!StreetCrowd.On) return;
        var kinds = new List<StreetCrowd.Kind>();
        for (int i = 0; i < 6; i++) kinds.Add(StreetCrowd.KindFor("warrenkin", "warren", i));
        _folk = StreetCrowd.Make(kinds, VillageFolk + 8);
        AddChild(_folk);
        var rng = new Random(1130); int n = 0;
        Kin Add(Vector3 at, Vector3 face, bool sits)
        {
            var k = new Kin { W = StreetCrowd.Person(kinds[n++ % 6], rng), At = at, Face = face, Sits = sits };
            k.W.Facing = face; _kin.Add(k); return k;
        }
        for (int i = 0; i < VillageFolk; i++)
        {
            float a = Mathf.Tau * i / VillageFolk + (float)rng.NextDouble() * 0.3f, r = 21.5f + (float)rng.NextDouble() * 6.5f;
            var k = Add(village + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r, Vector3.Forward, i % 4 == 3);
            k.Mid = village; k.A = a; k.R = r; k.Way = i % 2 == 0 ? 1f : -1f; k.Turn = 6f + (float)rng.NextDouble() * 14f;
            if (k.Sits) { k.W.Facing = k.Face = (_kin[^2].At - k.At).Normalized(); _kin[^2].Sits = true; _kin[^2].At = k.At + k.Face * 1.5f; _kin[^2].W.Facing = _kin[^2].Face = -k.Face; }   // two who stand and talk
        }
        var side = inward.Cross(Vector3.Up);
        foreach (float s in new[] { -1f, 1f }) Add(gate + inward * 4f + side * s * 9f, -inward, true);
        foreach (var p in Posts) Add(p + Vector3.Up * 3.5f, Vector3.Forward, true);
    }

    void PeopleStep(float d, Vector3 me)
    {
        if (_folk == null) return;
        _folk.Begin();
        // their feet on the snow: one asks the ground each frame, as they go
        if (_kin.Count > 0 && Level.IsInsideTree())
        {
            var k = _kin[_kinGround = (_kinGround + 1) % _kin.Count];
            var hit = Level.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(k.At + Vector3.Up * 1.6f, k.At + Vector3.Down * 12f, 1u));
            if (hit.Count > 0) k.At = k.At with { Y = hit["position"].AsVector3().Y };
        }
        foreach (var k in _kin)
        {
            var to = (me - k.At) with { Y = 0f }; float off = to.Length(), speed = 0f; var face = k.Face;
            if (off < FolkWatch && off > 0.1f) face = to;
            else if (!k.Sits)
            {
                if (k.Wait > 0f) { k.Wait -= d; face = k.W.Facing; }
                else
                {
                    k.A += k.Way * FolkPace / k.R * d; k.Turn -= d; speed = FolkPace;
                    var next = k.Mid + new Vector3(Mathf.Cos(k.A), 0f, Mathf.Sin(k.A)) * k.R; next.Y = k.At.Y;
                    face = next - k.At; k.At = next;
                    if (k.Turn <= 0f) { k.Wait = 5f + k.W.Who * 9f; k.Turn = 9f + k.W.Who * 16f; if (k.W.Who > 0.5f) k.Way = -k.Way; }
                }
            }
            StreetCrowd.Advance(ref k.W, d, speed, face);
            if (off < FolkNear) _folk.Put(k.W, k.At);
        }
        _folk.End();
    }
}
