using System.Linq;
using Godot;

namespace Remiris.Art;

/// <summary>[DRAFT - Claude] 12/31. Small pieces for the life in the lanes: a seller's cart, a hen, a bundle, a lane lamp.</summary>
public static partial class BlockLook
{
    /// <summary>A two-wheeled cart under a cloth, whoever sells behind it at +Z. With a kettle and bread, or with goods.</summary>
    public static void Cart(Mason m, Style s, bool food)
    {
        var wood = C("#6A5236"); m.Box(new(1.9f, 0.14f, 0.95f), new(0f, 0.95f, 0f), wood, Pat.Boards); m.Box(new(1.9f, 0.32f, 0.07f), new(0f, 0.8f, -0.46f), C(s.Accent).Lerp(wood, 0.35f), Pat.Planks); m.Box(new(1.9f, 0.32f, 0.07f), new(0f, 0.8f, 0.46f), wood, Pat.Planks);
        foreach (float k in new[] { -1f, 1f }) { m.Ball(new(0.05f, 0.46f, 0.46f), new(k * 0.98f, 0.62f, 0f), C("#4A3826"), Pat.Boards, sides: 12, rings: 6); m.Ball(new(0.08f, 0.1f, 0.1f), new(k * 1.02f, 0.62f, 0f), Iron, Pat.Metal, sides: 6, rings: 4); foreach (float z in new[] { -0.42f, 0.42f }) m.Drum(0.035f, 0.03f, 1.35f, new(k * 0.88f, 1f, z), wood, Pat.Boards, 5); }
        m.Slope(new(-1.15f, 2.2f, -0.85f), new(1.15f, 2.2f, -0.85f), new(1.15f, 2.55f, 0.05f), new(-1.15f, 2.55f, 0.05f), C(s.Accent), Pat.Plaster, 3); m.Slope(new(1.15f, 2.3f, 0.75f), new(-1.15f, 2.3f, 0.75f), new(-1.15f, 2.55f, 0.05f), new(1.15f, 2.55f, 0.05f), C(s.Accent).Darkened(0.12f), Pat.Plaster, 3);
        m.Lamp(new(0.16f, 0.22f, 0.16f), new(0.7f, 2.02f, -0.35f), C(s.Light));
        if (food)
        {
            m.Drum(0.3f, 0.34f, 0.38f, new(-0.5f, 1.02f, 0f), Iron, Pat.Metal, 10); m.Drum(0.27f, 0.27f, 0.02f, new(-0.5f, 1.39f, 0f), C("#8A5A34"), Pat.Glass, 10); m.Lamp(new(0.3f, 0.05f, 0.3f), new(-0.5f, 1.04f, 0f), C("#FF9A3C"));
            for (int i = 0; i < 5; i++) m.Ball(new(0.13f, 0.09f, 0.1f), new(0.1f + i % 3 * 0.26f, 1.1f, -0.2f + i / 3 * 0.3f), C("#B98048").Darkened(m.R(0f, 0.18f)), Pat.Earth, sides: 7, rings: 5); for (int i = 0; i < 3; i++) m.Drum(0.08f, 0.13f, 0.09f, new(0.75f, 1.02f + i * 0.05f, 0.25f), C("#C9BDA0"), Pat.Plaster, 8);
        }
        else for (int i = 0; i < 9; i++) { float x = -0.75f + i % 5 * 0.37f, z = i < 5 ? -0.24f : 0.2f; if (i % 3 == 0) m.Drum(0.09f, 0.11f, 0.26f, new(x, 1.02f, z), C(s.Trim).Darkened(0.1f), Pat.Plaster, 8); else if (i % 3 == 1) m.Box(new(0.26f, 0.13f, 0.2f), new(x, 1.08f, z), C(s.Accent).Lerp(C("#8A6A44"), m.R(0.2f, 0.8f)), Pat.Plain); else m.Drum(0.13f, 0.13f, 0.1f, new(x, 1.02f, z), RopeCol, Pat.Thatch, 9); }
    }

    /// <summary>A hen, feet at the frame's origin, looking along +Z.</summary>
    public static void Hen(Mason m, bool red)
    {
        var c = red ? C("#8E4E2C") : C("#CFC4AC"); m.Round(new(0.13f, 0.13f, 0.19f), new(0f, 0.25f, 0f), c, Pat.Thatch, 8, 6, 0.08f); m.Limb(new Vector3[] { new(0f, 0.28f, 0.12f), new(0f, 0.42f, 0.2f) }, 0.07f, 0.045f, c, Pat.Thatch, 6); m.Ball(new(0.055f, 0.06f, 0.06f), new(0f, 0.45f, 0.21f), c, Pat.Thatch, sides: 6, rings: 5);
        m.Box(new(0.02f, 0.06f, 0.09f), new(0f, 0.51f, 0.21f), C("#A8322A")); m.Box(new(0.025f, 0.025f, 0.07f), new(0f, 0.445f, 0.29f), C("#C99A3C")); m.Box(new(0.05f, 0.2f, 0.12f), new(0f, 0.37f, -0.18f), c.Darkened(0.3f), Pat.Thatch, 1f, 1f, new(-0.5f, 0f, 0f));
        foreach (float k in new[] { -1f, 1f }) m.Box(new(0.018f, 0.14f, 0.018f), new(k * 0.05f, 0.07f, 0f), C("#C99A3C"));
    }

    /// <summary>Something that fell off a porter's back.</summary>
    public static void Bundle(Mason m, int i)
    {
        if (i % 2 == 0) { m.Round(new(0.26f, 0.2f, 0.3f), new(0f, 0.18f, 0f), C("#8C7350"), Pat.Thatch, 8, 6, 0.1f); m.Box(new(0.54f, 0.04f, 0.05f), new(0f, 0.36f, 0f), RopeCol); }
        else { m.Box(new(0.46f, 0.32f, 0.36f), new(0f, 0.17f, 0f), C("#7A5E3C"), Pat.Planks, 1f, 1f, new(0f, 0.4f, 0f)); m.Box(new(0.05f, 0.35f, 0.4f), new(0f, 0.17f, 0f), Iron, Pat.Metal, 1f, 1f, new(0f, 0.4f, 0f)); }
    }

    /// <summary>What an errand is about, feet at the origin: a pot, a jar, a cat, an earring.</summary>
    public static void LaneThing(Mason m, string thing)
    {
        switch (thing)
        {
            case "pot": m.Drum(0.15f, 0.18f, 0.2f, Vector3.Zero, Iron, Pat.Metal, 10); m.Drum(0.19f, 0.17f, 0.03f, new(0f, 0.2f, 0f), Iron.Lightened(0.1f), Pat.Metal, 10); m.Ball(new(0.03f, 0.03f, 0.03f), new(0f, 0.25f, 0f), C("#C39A4A"), Pat.Metal, sides: 6, rings: 4); break;
            case "jar": m.Drum(0.08f, 0.15f, 0.18f, Vector3.Zero, C("#2F6F7A"), Pat.Glass, 11); m.Drum(0.15f, 0.06f, 0.14f, new(0f, 0.18f, 0f), C("#2F6F7A").Lightened(0.08f), Pat.Glass, 11); m.Drum(0.06f, 0.085f, 0.06f, new(0f, 0.32f, 0f), C("#C9A25A"), Pat.Plaster, 11); break;
            case "bucket": m.Drum(0.13f, 0.17f, 0.28f, Vector3.Zero, C("#7A5E3C"), Pat.Planks, 10); foreach (float y in new[] { 0.05f, 0.21f }) m.Drum(0.165f, 0.17f, 0.03f, new(0f, y, 0f), Iron, Pat.Metal, 10); m.Drum(0.15f, 0.15f, 0.01f, new(0f, 0.275f, 0f), C("#3E5A63"), Pat.Glass, 10); m.Limb(new Vector3[] { new(-0.16f, 0.27f, 0f), new(0f, 0.42f, 0f), new(0.16f, 0.27f, 0f) }, 0.012f, 0.012f, Iron, Pat.Metal, 4); break;
            case "basket": m.Drum(0.13f, 0.19f, 0.18f, Vector3.Zero, C("#9A7646"), Pat.Thatch, 10); m.Limb(new Vector3[] { new(-0.18f, 0.17f, 0f), new(0f, 0.4f, 0f), new(0.18f, 0.17f, 0f) }, 0.016f, 0.016f, C("#7A5A32"), Pat.Thatch, 4); m.Round(new(0.13f, 0.08f, 0.12f), new(0f, 0.19f, 0f), C("#C9BC9C"), Pat.Thatch, 8, 5, 0.05f); break;
            case "parcel": m.Drum(0.13f, 0.08f, 0.09f, Vector3.Zero, C("#8C5A3A"), Pat.Plain, 10); m.Drum(0.125f, 0.11f, 0.02f, new(0f, 0.085f, 0f), C("#D8B57A"), Pat.Plain, 10); break;
            case "cat":
                var fur = C("#1D1B20"); m.Round(new(0.1f, 0.13f, 0.17f), new(0f, 0.2f, 0f), fur, Pat.Thatch, 8, 6, 0.04f); m.Ball(new(0.085f, 0.08f, 0.08f), new(0f, 0.36f, 0.16f), fur, Pat.Thatch, sides: 8, rings: 6);
                foreach (float k in new[] { -1f, 1f }) { m.Drum(0.03f, 0.004f, 0.07f, new(k * 0.05f, 0.42f, 0.15f), fur, Pat.Thatch, 4); m.Lamp(new(0.018f, 0.018f, 0.01f), new(k * 0.035f, 0.375f, 0.235f), C("#C9D66A")); m.Drum(0.025f, 0.03f, 0.18f, new(k * 0.05f, 0f, 0.12f), k > 0f ? C("#E8E2D4") : fur, Pat.Thatch, 5); m.Drum(0.03f, 0.04f, 0.16f, new(k * 0.06f, 0f, -0.1f), fur, Pat.Thatch, 5); }
                m.Limb(new Vector3[] { new(0f, 0.24f, -0.16f), new(0.03f, 0.4f, -0.26f), new(0f, 0.55f, -0.2f) }, 0.03f, 0.018f, fur, Pat.Thatch, 5); break;
            case "pane": m.Box(new(0.62f, 0.78f, 0.02f), new(0f, 0.36f, 0f), C("#9FC4CC"), Pat.Glass); foreach (float k in new[] { -1f, 1f }) { m.Box(new(0.05f, 0.84f, 0.05f), new(k * 0.33f, 0.36f, 0f), C("#7A5636"), Pat.Planks); m.Box(new(0.7f, 0.05f, 0.05f), new(0f, 0.36f + k * 0.41f, 0f), C("#7A5636"), Pat.Planks); } break;
            case "box": var oak = C("#7A5636"); m.Box(new(0.42f, 0.2f, 0.28f), new(0f, 0.1f, 0f), oak, Pat.Planks); m.Box(new(0.44f, 0.03f, 0.3f), new(0f, 0.215f, 0f), oak.Darkened(0.2f), Pat.Planks); foreach (float k in new[] { -0.14f, 0.14f }) m.Box(new(0.035f, 0.21f, 0.29f), new(k, 0.105f, 0f), Iron, Pat.Metal); break;
            default: m.Lamp(new(0.07f, 0.07f, 0.07f), new(0f, 0.06f, 0f), C("#FFF6E4")); m.Drum(0.012f, 0.012f, 0.06f, new(0f, 0.09f, 0f), C("#D8B25A"), Pat.Metal, 4); break;
        }
    }

    /// <summary>12/31: planks nailed over the door of an empty house. The front of its wall is z 0.</summary>
    public static void Nailed(Mason m)
    {
        var old = C("#7C6B55"); void Plank(float y, float turn, float len) => m.Frame(new Transform3D(new Basis(Vector3.Back, turn), new Vector3(0f, y, 0.2f)), () => { m.Box(new(len, 0.2f, 0.1f), Vector3.Zero, old.Darkened(m.R(0f, 0.18f)), Pat.Planks); foreach (float k in new[] { -1f, 1f }) m.Box(new(0.05f, 0.05f, 0.03f), new(k * (len * 0.5f - 0.12f), 0f, 0.06f), Iron, Pat.Metal); });
        Plank(0.62f, 0.05f, 1.95f); Plank(1.3f, -0.42f, 2.2f); Plank(1.42f, 0.36f, 2.15f); Plank(2.05f, -0.04f, 1.9f);
        m.Box(new(1.5f, 2.3f, 0.06f), new(0f, 1.15f, 0.1f), Char, Pat.Planks);
    }

    /// <summary>12/31: what stays on a square when a story that was told there is over (Levels/SideStreetsTales.cs), about waist high, its front +Z.</summary>
    public static void TaleThing(Mason m, string thing)
    {
        var oak = C("#7A5636"); var stone = C("#8E8A82");
        void Post(float h) { m.Box(new(0.16f, h, 0.16f), new(0f, h * 0.5f, 0f), oak, Pat.Planks); m.Box(new(0.42f, 0.06f, 0.42f), new(0f, h + 0.03f, 0f), oak.Lightened(0.08f), Pat.Planks); }
        void Crate(float h) { m.Box(new(0.74f, h, 0.6f), new(0f, h * 0.5f, 0f), oak, Pat.Planks); m.Box(new(0.8f, 0.05f, 0.66f), new(0f, h, 0f), oak.Darkened(0.2f), Pat.Planks); }
        switch (thing)
        {
            case "pot":
                var blue = C("#2F5C8F"); for (int i = 0; i < 3; i++) { float a = i * Mathf.Tau / 3f; m.Limb(new Vector3[] { new(Mathf.Cos(a) * 0.42f, 0f, Mathf.Sin(a) * 0.42f), new(Mathf.Cos(a) * 0.3f, 0.46f, Mathf.Sin(a) * 0.3f) }, 0.03f, 0.03f, Iron, Pat.Metal, 5); }
                m.Drum(0.3f, 0.45f, 0.22f, new(0f, 0.42f, 0f), blue, Pat.Glass, 14); m.Drum(0.45f, 0.42f, 0.3f, new(0f, 0.64f, 0f), blue.Lightened(0.05f), Pat.Glass, 14); m.Drum(0.46f, 0.46f, 0.04f, new(0f, 0.93f, 0f), blue.Lightened(0.15f), Pat.Glass, 14); m.Drum(0.38f, 0.38f, 0.01f, new(0f, 0.965f, 0f), C("#B5713A"), Pat.Plain, 14);
                m.Limb(new Vector3[] { new(0.1f, 0.9f, 0.05f), new(0.34f, 1.35f, 0.12f) }, 0.02f, 0.025f, oak, Pat.Planks, 5); m.Ball(new(0.1f, 0.07f, 0.02f), new(0.12f, 0.7f, 0.425f), blue.Darkened(0.12f), Pat.Glass, sides: 8, rings: 5);
                for (int i = 0; i < 4; i++) m.Drum(0.08f, 0.13f, 0.06f, new(-0.7f, 0.02f + i * 0.045f, 0.15f), C("#C9B79A").Darkened(i * 0.05f), Pat.Plaster, 10); break;
            case "lizard":
                Post(0.95f); var clay = C("#4F8A5B"); m.Limb(new Vector3[] { new(-0.2f, 1.06f, 0.05f), new(-0.05f, 1.09f, -0.03f), new(0.1f, 1.1f, 0.04f), new(0.2f, 1.17f, 0.12f) }, 0.05f, 0.06f, clay, Pat.Glass, 8); m.Ball(new(0.075f, 0.055f, 0.09f), new(0.22f, 1.2f, 0.17f), clay.Lightened(0.08f), Pat.Glass, sides: 8, rings: 6); m.Ball(new(0.022f, 0.03f, 0.05f), new(0.235f, 1.215f, 0.265f), clay.Lightened(0.2f), Pat.Glass, sides: 6, rings: 4);
                m.Limb(new Vector3[] { new(-0.2f, 1.06f, 0.05f), new(-0.27f, 0.95f, 0.16f), new(-0.2f, 0.78f, 0.17f), new(-0.13f, 0.72f, 0.13f) }, 0.04f, 0.012f, clay, Pat.Glass, 7);
                foreach (var (x, z) in new[] { (-0.12f, 0.16f), (-0.1f, -0.14f), (0.12f, 0.17f), (0.14f, -0.1f) }) m.Limb(new Vector3[] { new(x, 1.09f, z * 0.3f), new(x + 0.03f, 1.1f, z * 0.8f), new(x + 0.05f, 1.065f, z) }, 0.022f, 0.018f, clay.Darkened(0.1f), Pat.Glass, 5); break;
            case "marrow":
                Crate(0.72f); var skin = C("#4C7A35"); m.Limb(new Vector3[] { new(-0.46f, 0.92f, 0f), new(-0.4f, 0.92f, 0f), new(0f, 0.94f, 0.02f), new(0.4f, 0.92f, 0f), new(0.47f, 0.92f, 0f) }, 0.15f, 0.19f, skin, Pat.Plain, 12); for (int i = 0; i < 5; i++) { float a = -0.6f + i * 0.75f; m.Limb(new Vector3[] { new(-0.4f, 0.92f + Mathf.Sin(a) * 0.17f, Mathf.Cos(a) * 0.17f), new(0f, 0.94f + Mathf.Sin(a) * 0.18f, 0.02f + Mathf.Cos(a) * 0.18f), new(0.42f, 0.92f + Mathf.Sin(a) * 0.17f, Mathf.Cos(a) * 0.17f) }, 0.018f, 0.018f, C("#A9BF6A"), Pat.Plain, 4); }
                m.Limb(new Vector3[] { new(-0.03f, 0.94f, 0.01f), new(0.04f, 0.94f, 0.01f) }, 0.205f, 0.205f, C("#B23A3A"), Pat.Plain, 12); foreach (float k in new[] { -1f, 1f }) { m.Ball(new(0.09f, 0.055f, 0.03f), new(k * 0.09f, 1.17f, 0.04f), C("#C44848"), Pat.Plain, sides: 8, rings: 5); m.Box(new(0.05f, 0.2f, 0.012f), new(k * 0.05f, 1.04f, 0.2f), C("#B23A3A"), Pat.Plain, rot: new(0f, 0f, k * 0.25f)); } break;
            case "book":
                Post(1f); m.Frame(new Transform3D(new Basis(Vector3.Right, 0.45f), new Vector3(0f, 1.14f, 0f)), () => { m.Box(new(0.6f, 0.03f, 0.42f), Vector3.Zero, oak.Darkened(0.15f), Pat.Planks); m.Box(new(0.6f, 0.05f, 0.03f), new(0f, 0.03f, 0.21f), oak.Darkened(0.15f), Pat.Planks); m.Box(new(0.5f, 0.02f, 0.36f), new(0f, 0.025f, 0f), C("#6B2F2A"), Pat.Plain); foreach (float k in new[] { -1f, 1f }) { m.Box(new(0.23f, 0.035f, 0.33f), new(k * 0.118f, 0.05f, 0f), C("#E9DDBF"), Pat.Plain, rot: new(0f, 0f, k * 0.09f)); for (int i = 0; i < 6; i++) m.Box(new(0.15f - i % 3 * 0.02f, 0.004f, 0.008f), new(k * 0.12f, 0.073f, -0.12f + i * 0.045f), C("#4A4038"), Pat.Plain, rot: new(0f, 0f, k * 0.09f)); } }); break;
            case "stone":
                m.Box(new(0.7f, 0.16f, 0.4f), new(0f, 0.08f, 0f), stone.Darkened(0.12f), Pat.Plaster); foreach (float k in new[] { -1f, 1f }) m.Box(new(0.2f, 1.25f, 0.22f), new(k * 0.2f, 0.78f, 0f), stone, Pat.Plaster); m.Box(new(0.22f, 0.8f, 0.22f), new(0f, 0.56f, 0f), stone, Pat.Plaster); m.Box(new(0.22f, 0.2f, 0.22f), new(0f, 1.3f, 0f), stone, Pat.Plaster); m.Drum(0.3f, 0.16f, 0.14f, new(0f, 1.4f, 0f), stone.Lightened(0.05f), Pat.Plaster, 10);
                for (int i = 0; i < 3; i++) m.Box(new(0.4f - i * 0.07f, 0.035f, 0.01f), new(0f, 0.86f - i * 0.12f, 0.112f), stone.Darkened(0.5f), Pat.Plain); break;
            case "cask":
                Crate(0.4f); m.Drum(0.24f, 0.31f, 0.3f, new(0f, 0.42f, 0f), C("#8A6238"), Pat.Planks, 14); m.Drum(0.31f, 0.24f, 0.3f, new(0f, 0.72f, 0f), C("#8A6238"), Pat.Planks, 14); foreach (float y in new[] { 0.5f, 0.92f }) m.Drum(0.275f, 0.285f, 0.05f, new(0f, y, 0f), Iron, Pat.Metal, 14);
                m.Box(new(0.3f, 0.16f, 0.02f), new(0f, 0.75f, 0.31f), C("#E4D7B4"), Pat.Plain); for (int i = 0; i < 2; i++) m.Box(new(0.22f, 0.02f, 0.01f), new(0f, 0.78f - i * 0.055f, 0.324f), C("#3A2F28"), Pat.Plain); m.Limb(new Vector3[] { new(0f, 0.5f, 0.27f), new(0f, 0.5f, 0.38f) }, 0.025f, 0.02f, C("#C39A4A"), Pat.Metal, 6); foreach (float k in new[] { -1f, 1f }) m.Drum(0.05f, 0.055f, 0.12f, new(k * 0.33f, 0.425f, 0.18f), C("#B8B2A6"), Pat.Metal, 9); break;
            case "satchel":
                m.Box(new(0.14f, 2.1f, 0.14f), new(0f, 1.05f, 0f), oak, Pat.Planks); m.Box(new(0.08f, 0.08f, 0.4f), new(0f, 1.95f, 0.18f), oak, Pat.Planks); m.Limb(new Vector3[] { new(-0.2f, 1.42f, 0.26f), new(0f, 2f, 0.3f), new(0.2f, 1.42f, 0.26f) }, 0.018f, 0.018f, C("#5A3A24"), Pat.Plain, 5);
                m.Box(new(0.46f, 0.38f, 0.18f), new(0f, 1.26f, 0.27f), C("#8A5630"), Pat.Plain); m.Box(new(0.48f, 0.22f, 0.02f), new(0f, 1.38f, 0.37f), C("#9A6438"), Pat.Plain); m.Box(new(0.05f, 0.09f, 0.03f), new(0f, 1.27f, 0.38f), C("#C39A4A"), Pat.Metal); m.Ball(new(0.12f, 0.08f, 0.05f), new(0.1f, 1.09f, 0.3f), C("#D9A441"), Pat.Thatch, sides: 8, rings: 5);
                for (int i = 0; i < 9; i++) { float a = i * 2.4f; m.Ball(new(0.014f, 0.011f, 0.02f), new(Mathf.Cos(a) * (0.3f + i * 0.02f), 1.1f + i * 0.09f, 0.3f + Mathf.Sin(a) * 0.25f), C("#2A2118"), Pat.Plain, sides: 5, rings: 3); } break;
        }
    }
    /// <summary>A cut-up curtain hung across a square from post to post.</summary>
    public static void TaleBunting(Mason m, float r)
    {
        var red = C("#9E2F3F"); foreach (float a in new[] { 0.5f, 0.5f + Mathf.Pi * 0.5f })
        {
            var p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r; var pts = Enumerable.Range(0, 17).Select(i => p.Lerp(-p, i / 16f) with { Y = 4.1f - Mathf.Sin(i / 16f * Mathf.Pi) * 0.7f }).ToArray();
            foreach (var e in new[] { p, -p }) m.Box(new(0.11f, 4.1f, 0.11f), e with { Y = 2.05f }, C("#6A5236"), Pat.Planks); m.Limb(pts, 0.015f, 0.015f, C("#C9B79A"), Pat.Thatch, 4);
            for (int i = 1; i < 16; i++) { var c = pts[i]; var side = (pts[i + 1 > 16 ? 16 : i + 1] - pts[i - 1]).Normalized() * 0.24f; var col = i % 2 == 0 ? red : C("#D9B45A"); var low = c + Vector3.Down * 0.55f; m.Tri(c - side, c + side, low, col, Pat.Plain); m.Tri(c + side, c - side, low, col, Pat.Plain); }
        }
    }
    /// <summary>A door somebody has painted yellow, laid over a closed house's own.</summary>
    public static void YellowDoor(Mason m, Style s)
    {
        float w = HomeDoorW(s) - 0.12f; var y = C("#D8A92E"); for (int i = 0; i < 5; i++) m.Box(new(w / 5f - 0.012f, HomeDoorH - 0.1f, 0.05f), new((i - 2) * w / 5f, HomeDoorH * 0.5f + 0.16f, 0.12f), y.Darkened(i % 2 * 0.06f), Pat.Planks);
        foreach (float k in new[] { 0.5f, 1.9f }) m.Box(new(w - 0.1f, 0.07f, 0.03f), new(0f, k, 0.155f), Iron, Pat.Metal); m.Ball(new(0.045f, 0.045f, 0.045f), new(w * 0.36f, 1.15f, 0.18f), C("#C39A4A"), Pat.Metal, sides: 8, rings: 5);
    }

    /// <summary>12/31: what a family carried home, set down beside its door: a rolled bed, boxes and a chair.</summary>
    public static void Belongings(Mason m)
    {
        var oak = C("#7A5636"); m.Box(new(0.8f, 0.45f, 0.5f), new(0f, 0.225f, 0f), oak, Pat.Planks); m.Box(new(0.84f, 0.05f, 0.54f), new(0f, 0.47f, 0f), oak.Darkened(0.2f), Pat.Planks); m.Box(new(0.5f, 0.35f, 0.4f), new(0.72f, 0.175f, 0.08f), C("#93714A"), Pat.Planks);
        m.Limb(new Vector3[] { new(-0.5f, 0.66f, 0f), new(0.5f, 0.66f, 0f) }, 0.17f, 0.17f, C("#B9A583"), Pat.Thatch, 9); foreach (float x in new[] { -0.28f, 0.28f }) m.Limb(new Vector3[] { new(x - 0.02f, 0.66f, 0f), new(x + 0.02f, 0.66f, 0f) }, 0.185f, 0.185f, C("#6B4B34"), Pat.Plain, 9);
        m.Frame(new Transform3D(new Basis(Vector3.Up, 0.5f), new Vector3(1.35f, 0f, 0.15f)), () => { m.Box(new(0.42f, 0.05f, 0.42f), new(0f, 0.45f, 0f), oak, Pat.Planks); foreach (float x in new[] { -1f, 1f }) { m.Box(new(0.05f, 0.45f, 0.05f), new(x * 0.18f, 0.225f, 0.18f), oak, Pat.Planks); m.Box(new(0.05f, 0.95f, 0.05f), new(x * 0.18f, 0.475f, -0.18f), oak, Pat.Planks); } m.Box(new(0.4f, 0.12f, 0.04f), new(0f, 0.85f, -0.18f), oak.Lightened(0.05f), Pat.Planks); });
        m.Frame(new Transform3D(Basis.Identity, new Vector3(0.72f, 0.35f, 0.08f)), () => LaneThing(m, "pot"));
    }

    /// <summary>A lamp hung out on an iron arm beside a door, for whoever is expected.</summary>
    public static void HungLamp(Mason m, Style s)
    {
        m.Box(new(0.06f, 0.06f, 0.95f), new(0f, 2.85f, 0.45f), Iron, Pat.Metal); m.Box(new(0.05f, 0.4f, 0.05f), new(0f, 2.68f, 0.02f), Iron, Pat.Metal); m.Drum(0.012f, 0.012f, 0.16f, new(0f, 2.7f, 0.86f), Iron, Pat.Metal, 4);
        m.Drum(0.2f, 0.05f, 0.12f, new(0f, 2.62f, 0.86f), Iron, Pat.Metal, 6); m.Drum(0.17f, 0.17f, 0.04f, new(0f, 2.26f, 0.86f), Iron, Pat.Metal, 6); m.Lamp(new(0.2f, 0.3f, 0.2f), new(0f, 2.45f, 0.86f), C("#FFD9A0"));
        for (int i = 0; i < 4; i++) { float a = Mathf.Pi * 0.25f + i * Mathf.Pi * 0.5f; m.Box(new(0.02f, 0.34f, 0.02f), new(Mathf.Cos(a) * 0.16f, 2.45f, 0.86f + Mathf.Sin(a) * 0.16f), Iron, Pat.Metal); }
    }

    /// <summary>12/31: a slim lane post with a caged glass, and the flame in it (one mesh, repeated for every lit post).</summary>
    public static void LanePost(Mason m, Style s)
    {
        m.Drum(0.14f, 0.1f, 0.35f, Vector3.Zero, Iron.Lightened(0.05f), Pat.Metal, 6); m.Drum(0.05f, 0.04f, 2.55f, Vector3.Zero, Iron, Pat.Metal, 5); m.Drum(0.13f, 0.13f, 0.04f, new(0f, 2.56f, 0f), C(s.Trim).Darkened(0.2f), Pat.Metal, 6);
        m.Box(new(0.2f, 0.32f, 0.2f), new(0f, 2.76f, 0f), Char, Pat.Glass); m.Drum(0.19f, 0.03f, 0.14f, new(0f, 2.93f, 0f), Iron, Pat.Metal, 6);
    }
    public static void PostFlame(Mason m) => m.Lamp(new(0.235f, 0.34f, 0.235f), new(0f, 2.76f, 0f), C("#FFC982"));

    /// <summary>A lamp on a post at a lane's side, dark until <see cref="LaneFlame"/>.</summary>
    public static void LaneLamp(Mason m, Style s) { Standard(m, s, Vector3.Zero, 2.7f); m.Box(new(0.26f, 0.38f, 0.26f), new(0f, 2.95f, 0f), Char, Pat.Glass, 1f, 1f, new(0f, 0.78f, 0f)); }
    public static void LaneFlame(Node3D lamp) { var m = new Mason(5); m.Lamp(new(0.3f, 0.42f, 0.3f), new(0f, 2.95f, 0f), C("#FFC982"), new(0f, 0.78f, 0f)); m.Build(lamp, 120f); }

    /// <summary>A covered counter, feet at y 0: the customer stands at the origin and looks along +Z. <paramref name="trade"/> is a shop's kind.</summary>
    public static void Counter(Mason m, Style s, string trade)
    {
        var wood = C("#6A5236"); var dark = C("#4A3826"); const float z = 1.4f, back = 3.3f; m.Box(new(4f, 0.92f, 0.62f), new(0f, 0.46f, z), C(s.Accent).Lerp(wood, 0.55f), Pat.Planks, 0.7f, 1f); m.Box(new(4.2f, 0.09f, 0.86f), new(0f, 0.97f, z), wood, Pat.Boards);
        foreach (float k in new[] { -1f, 1f }) { m.Box(new(0.16f, 2.5f, 0.16f), new(k * 2.15f, 1.25f, 0.9f), dark, Pat.Boards); m.Box(new(0.18f, 3f, 0.18f), new(k * 2.15f, 1.5f, back), dark, Pat.Boards); }
        m.Box(new(4.3f, 2.3f, 0.1f), new(0f, 1.2f, back), wood.Darkened(0.12f), Pat.Planks, 0.7f, 0.95f); foreach (float y in new[] { 1.25f, 1.85f }) m.Box(new(4f, 0.06f, 0.4f), new(0f, y, back - 0.24f), dark, Pat.Boards);
        m.Slope(new(2.5f, 2.45f, 0.45f), new(-2.5f, 2.45f, 0.45f), new(-2.4f, 3.05f, back + 0.2f), new(2.4f, 3.05f, back + 0.2f), C(s.Accent), Pat.Plaster, 4); m.Slope(new(-2.5f, 2.4f, 0.45f), new(2.5f, 2.4f, 0.45f), new(2.4f, 3f, back + 0.2f), new(-2.4f, 3f, back + 0.2f), C(s.Accent).Darkened(0.35f), Pat.Plaster, 1);
        m.Box(new(0.05f, 0.4f, 0.05f), new(1.75f, 2.2f, 0.8f), Iron); m.Lamp(new(0.17f, 0.24f, 0.17f), new(1.75f, 1.92f, 0.8f), C(s.Light)); m.Box(new(0.8f, 0.55f, 0.07f), new(-1.7f, 2.05f, 0.7f), dark, Pat.Planks);
        float U(int i, int n) => -1.7f + 3.4f * i / (n - 1f); float top = 1.02f;
        switch (trade)
        {
            case "bakery": for (int i = 0; i < 9; i++) m.Ball(new(0.17f, 0.11f, 0.12f), new(U(i, 9), top + 0.1f, z + (i % 2 == 0 ? 0.15f : -0.15f)), C("#B98048").Darkened(m.R(0f, 0.2f)), Pat.Earth, false, 7, 5); for (int i = 0; i < 8; i++) m.Box(new(0.38f, 0.13f, 0.14f), new(U(i, 8), 1.36f + i % 2 * 0.6f, back - 0.25f), C("#A56E3C").Darkened(m.R(0f, 0.2f)), Pat.Earth); m.Ball(new(0.2f, 0.12f, 0.06f), new(-1.7f, 2.05f, 0.65f), C("#D09A58"), Pat.Plain, false, 8, 4); break;
            case "tavern": for (int i = 0; i < 6; i++) { m.Drum(0.1f, 0.1f, 0.2f, new(U(i, 6), top, z - 0.1f), C("#8A6A42"), Pat.Planks, 8); m.Drum(0.07f, 0.09f, 0.32f, new(U(i, 6) + 0.2f, 1.28f + i % 2 * 0.6f, back - 0.25f), C("#4B6A4A"), Pat.Glass, 7); } m.Frame(new Transform3D(new Basis(Vector3.Right, Mathf.Pi * 0.5f), new(1.1f, top + 0.34f, z - 0.3f)), () => m.Drum(0.3f, 0.3f, 0.6f, Vector3.Zero, C("#6A4C30"), Pat.Planks, 10)); m.Drum(0.13f, 0.12f, 0.24f, new(-1.7f, 1.94f, 0.62f), C("#C8B27A"), Pat.Metal, 8); break;
            case "forge": for (int i = 0; i < 7; i++) m.Box(new(0.07f, 0.03f, 0.55f + i % 3 * 0.12f), new(U(i, 7), top + 0.02f, z), C("#9AA0A6"), Pat.Metal, rot: new(0f, m.R(-0.3f, 0.3f), 0f)); m.Box(new(0.7f, 0.3f, 0.3f), new(1.2f, 0.75f, 2.4f), Iron, Pat.Metal); m.Box(new(0.4f, 0.6f, 0.4f), new(1.2f, 0.3f, 2.4f), dark, Pat.Boards); for (int i = 0; i < 6; i++) m.Drum(0.03f, 0.2f, 0.06f, new(U(i, 6), 1.3f + i % 2 * 0.6f, back - 0.25f), C("#7A8088"), Pat.Metal, 8); m.Box(new(0.42f, 0.1f, 0.05f), new(-1.7f, 2.08f, 0.64f), C("#B8BEC4"), Pat.Metal); break;
            default: for (int i = 0; i < 6; i++) { m.Box(new(0.46f, 0.2f, 0.5f), new(U(i, 6), top + 0.08f, z), dark, Pat.Planks); for (int k = 0; k < 4; k++) m.Ball(Vector3.One * 0.1f, new(U(i, 6) + (k % 2 - 0.5f) * 0.2f, top + 0.22f, z + (k / 2 - 0.5f) * 0.22f), Blooms[i % 3].Lerp(C("#7A8A3E"), i % 2 * 0.6f), Pat.Plain, false, 6, 4); } for (int i = 0; i < 7; i++) m.Drum(0.12f, 0.1f, 0.26f, new(U(i, 7), 1.28f + i % 2 * 0.6f, back - 0.25f), C(s.Trim).Darkened(m.R(0f, 0.3f)), Pat.Plaster, 8); m.Ball(new(0.16f, 0.16f, 0.06f), new(-1.7f, 2.05f, 0.65f), C("#B4472E"), Pat.Plain, false, 8, 4); break;
        }
    }
    /// <summary>A small board by a door: this one is to be had.</summary>
    static void ForSaleBoard(Mason m, Vector3 at, Style s) { m.Box(new(0.09f, 1.3f, 0.09f), at + Vector3.Up * 0.65f, C("#5A4630"), Pat.Boards); m.Box(new(0.85f, 0.5f, 0.06f), at + Vector3.Up * 1.2f, C("#E4DCC6"), Pat.Planks); m.Box(new(0.95f, 0.07f, 0.09f), at + Vector3.Up * 1.48f, C(s.Accent), Pat.Boards); for (int i = 0; i < 2; i++) m.Box(new(0.6f - i * 0.16f, 0.05f, 0.08f), at + Vector3.Up * (1.3f - i * 0.15f), C("#4A4038")); }
    public static void ForSale(Mason m, Vector3 at, Style s) => ForSaleBoard(m, at, s);
    /// <summary>Stone cheeks round a stair that goes under the street, its doors shut.</summary>
    public static void Hatch(Mason m, Style s)
    {
        var stone = C(s.Low); m.Box(new(3.4f, 2.2f, 0.4f), new(0f, 1.1f, 3.6f), stone, Pat.Ashlar, 0.65f, 1f); m.Box(new(3.7f, 0.18f, 0.6f), new(0f, 2.28f, 3.6f), C(s.Trim).Lerp(stone, 0.5f), Pat.Plain);
        foreach (float k in new[] { -1f, 1f }) { m.Box(new(0.4f, 1.8f, 2.6f), new(k * 1.5f, 0.9f, 2.3f), stone.Darkened(0.05f), Pat.Ashlar, 0.65f, 1f); m.Box(new(0.52f, 0.14f, 2.75f), new(k * 1.5f, 1.86f, 2.3f), C(s.Trim).Lerp(stone, 0.5f), Pat.Plain); m.Box(new(1.24f, 0.1f, 2.3f), new(k * 0.64f, 0.72f, 2.35f), C("#4A3524"), Pat.Planks, rot: new(-0.38f, 0f, 0f)); m.Box(new(1.1f, 0.12f, 0.12f), new(k * 0.64f, 0.8f, 2.2f), Iron, Pat.Metal, rot: new(-0.38f, 0f, 0f)); m.Drum(0.1f, 0.1f, 0.04f, new(k * 0.2f, 0.72f, 1.95f), Iron, Pat.Metal, 8); }
        m.Lamp(new(0.18f, 0.26f, 0.18f), new(0f, 1.75f, 3.32f), C(s.Light));
    }
}
