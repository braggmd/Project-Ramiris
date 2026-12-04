using Godot;

namespace Remiris.Art;

/// <summary>v10 first two hours (art thread, 12/04): the Lumen Ring plaza (the Festival's plaza and the Act 1 hub) in the
/// title's look. The plaza was greybox: plain terrace blocks round the rim, plain guild rooms, box stalls. With the art
/// set on, the Ring terraces become sinter houses with copper roofs, each with an arcade bay facing the plaza; the guild
/// rooms become old stone with slate; the stalls become the kit's market stalls. Every box keeps its collision and its
/// name (stealth, mantles, tests and the story read them); only its own drawing stops, and dressed boxes stay out of
/// the static batch so their pieces show. No layout, route or number changes.</summary>
public static class PlazaDress
{
    public sealed class Report { public int Terraces, Arches, Guilds, Stalls, Props, Pieces; public override string ToString() => $"{Terraces} terraces, {Arches} arches, {Guilds} guild rooms, {Stalls} stalls, {Props} props, {Pieces} pieces"; }
    public static Report Last { get; private set; }

    /// <summary>Dress the plaza under <paramref name="root"/> (its Level node). Call before the static batch bakes.</summary>
    public static Report Apply(Node3D root)
    {
        var rep = new Report();
        Last = rep;
        if (root?.GetNodeOrNull<Node3D>("Level") is not { } level || !ProxyArt.On || !ProxyArt.Has("pieces/LU_arcade_arch.glb")) return rep;
        foreach (var c in level.GetChildren())
        {
            if (c is not CsgBox3D b) continue;
            string n = b.Name;
            if (n.StartsWith("RingTerrace"))
            {
                int k = ProxyCity.Building(b, "sinter", "copper", 5100 + rep.Terraces);
                if (k > 0) { Keep(b); rep.Terraces++; rep.Pieces += k; }
                // the arcade bay on the plaza face, just proud of the wall
                var toCentre = -(b.Position with { Y = 0f }).Normalized();
                float half = Mathf.Min(b.Size.X, b.Size.Z) * 0.5f;
                var at = (b.Position with { Y = 0f }) + toCentre * (half + 0.12f);
                if (Put(level, "LU_arcade_arch", at, Mathf.Atan2(at.X, at.Z) + Mathf.Pi, new Vector3(Mathf.Max(b.Size.X, b.Size.Z) / 4f * 0.98f, 1f, 1f)) != null) { rep.Arches++; rep.Pieces++; }
            }
            else if (n.StartsWith("GuildRoom"))
            {
                int k = ProxyCity.Building(b, "old", "slate", 5300 + rep.Guilds);
                if (k > 0) { Keep(b); rep.Guilds++; rep.Pieces += k; }
            }
            else if (n.EndsWith("Counter") && n.StartsWith("Stall") && level.GetNodeOrNull<CsgBox3D>(n.Replace("Counter", "Canopy")) is { } canopy)
            {
                var at = ((b.Position + canopy.Position) * 0.5f) with { Y = 0f };
                if (Put(level, "LU_market_stall", at, Mathf.Atan2(at.X, at.Z) + Mathf.Pi, Vector3.One) is { } st)
                {
                    ProxyProps.SetState(st, "open");
                    Hide(b); Hide(canopy);
                    rep.Stalls++; rep.Pieces++;
                }
            }
        }
        // v10 sweep 2 (12/04): the speakers' brass crane, and the Ring's crates and barrels (Theme)
        if (level.GetNodeOrNull<CsgBox3D>("SpeakersCranePost") is { } post
            && Put(level, "LU_speakers_crane", post.Position with { Y = post.Position.Y - post.Size.Y * 0.5f }, 0f, Vector3.One) != null)
        {
            foreach (var n in new[] { "SpeakersCranePost", "SpeakersCraneArm", "SpeakersCraneHook" })
                if (level.GetNodeOrNull<CsgBox3D>(n) is { } g) Hide(g);
            rep.Props++; rep.Pieces++;
        }
        if (root.GetNodeOrNull<Node3D>("Theme") is { } theme)
            foreach (var c in theme.GetChildren())
            {
                string n = c.Name;
                if (c is CsgBox3D crate && n.StartsWith("ThemeCrate"))
                {
                    if (Put(theme, "PY_crate", crate.Position with { Y = crate.Position.Y - crate.Size.Y * 0.5f }, crate.Rotation.Y, crate.Size / 0.9f) != null) { Hide(crate); rep.Props++; rep.Pieces++; }
                }
                else if (c is CsgCylinder3D barrel && n.StartsWith("Barrel") && !n.EndsWith("Hoop"))
                {
                    if (Put(theme, "LU_barrel", barrel.Position with { Y = barrel.Position.Y - barrel.Height * 0.5f }, 0f, new Vector3(barrel.Radius / 0.3f, barrel.Height / 0.9f, barrel.Radius / 0.3f)) != null)
                    {
                        Hide(barrel);
                        if (theme.GetNodeOrNull<GeometryInstance3D>(n + "Hoop") is { } hoop) Hide(hoop);
                        rep.Props++; rep.Pieces++;
                    }
                }
            }
        GD.Print($"[plaza-dress] {rep}");
        return rep;
    }

    /// <summary>v10 perf (12/04): the stalls merge too (their awnings were lost because the batch hid the frame before reading the awning under it); --no-stall-merge leaves them drawing on their own.</summary>
    public static bool NoStallMerge => System.Linq.Enumerable.Contains(OS.GetCmdlineUserArgs(), "--no-stall-merge");

    static Node3D Put(Node3D parent, string id, Vector3 pos, float rotY, Vector3 scale)
    {
        var p = ProxyArt.Make($"pieces/{id}.glb");
        if (p == null) return null;
        ProxyArt.Mark(p);
        p.AddToGroup("no_batch");
        if (id != "LU_market_stall" || !NoStallMerge) p.AddToGroup(Remiris.World.StaticBatcher.ArtGroup);
        parent.AddChild(p);
        p.Position = pos;
        p.Rotation = new Vector3(0f, rotY, 0f);
        p.Scale = scale;
        return p;
    }

    /// <summary>A dressed box: its own drawing is off (ProxyCity did that); keep it out of the batch so its pieces draw.</summary>
    static void Keep(CsgBox3D b) { b.AddToGroup("no_batch"); b.AddToGroup(Remiris.World.StaticBatcher.ArtGroup); }

    static void Hide(GeometryInstance3D b)
    {
        b.Layers = 0;
        b.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        b.AddToGroup("no_batch");
    }
}
