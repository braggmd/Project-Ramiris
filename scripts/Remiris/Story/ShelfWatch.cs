using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Story;

/// <summary>12/30 [DRAFT - Claude, PROTOTYPE numbers]: "protect the shelves" (an encounter file with "protect": "inkward_shelves").
/// The word stood in the archive's file and did nothing. Now, once the cultists know the player is there, one of them at a time
/// lights a torch and runs for a shelf.
///   Stop him      any blow makes him drop the torch.
///   Put it out    hold Use at a burning shelf, or water, or frost. A burning shelf lasts Constants.ShelfBurnSeconds.
///   Not seen      a player nobody has noticed gives them no reason to burn anything.
/// The fight is lost only when every shelf is gone. What is left standing is counted (<see cref="Standing"/>) and pays out in
/// pages of the Field Grammar (Campaign.ShelvesPay). The shelves themselves are the fight's own element pieces.</summary>
public partial class ShelfWatch : Node
{
    public const string Protects = "inkward_shelves";
    public sealed class Shelf { public Breakable B; public Node3D Books; public bool Told; }
    public readonly List<Shelf> Shelves = new();
    public int Standing => Shelves.Count(s => Whole(s));
    public bool Lost => Shelves.Count > 0 && Standing == 0;
    public EnemyAI Bearer { get; private set; }
    public int Lit { get; private set; }
    public int Dropped { get; private set; }
    public int PutOut { get; private set; }
    /// <summary>What the player is told (the campaign hooks its own line and prompt).</summary>
    public Action<string> Tell, Prompt;
    public bool DebugUse;

    EncounterStage _st; PlayerController _p; float _next = Constants.ShelfTorchFirst, _errand, _light, _held; Shelf _aim; Node3D _torch; bool _prompted;
    static bool Whole(Shelf s) => s.B != null && IsInstanceValid(s.B) && !s.B.Broken;
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();

    /// <summary>Null when the element setup has no shelves in it.</summary>
    public static ShelfWatch Attach(EncounterStage st, PlayerController p)
    {
        if (st?.Def?.Protect != Protects) return null;
        var setup = st.GetTree().Root.FindChildren("*", "", true, false).OfType<Remiris.Levels.EncounterChemistry>()
            .Where(c => !c.IsQueuedForDeletion() && c.EncounterId == st.Id && Flat(c.GlobalPosition - st.Centre) < 1f).LastOrDefault();
        if (setup == null) return null;
        var w = new ShelfWatch { Name = "ShelfWatch", _st = st, _p = p };
        foreach (var (id, b) in setup.Blocks.OrderBy(k => k.Key))
            if (id.Contains("shelf")) w.Shelves.Add(new Shelf { B = b, Books = Books(b) });
        if (w.Shelves.Count == 0) return null;
        st.AddChild(w);
        return w;
    }

    /// <summary>Rows of spines down both long faces, so the block reads as a shelf worth saving.</summary>
    static Node3D Books(Breakable b)
    {
        if (b.GetParent() is not CsgBox3D box) return null;
        var size = box.Size; var m = new Mason(box.Name.ToString().Length * 7 + (int)(box.Position.X * 3f + box.Position.Z * 5f) + 99);
        string[] cloth = { "#7A2E2A", "#2E4A5E", "#5A4A2C", "#3E5A44", "#6A5470", "#A08A5C", "#2C2A30" };
        const int rows = 4; float gap = (size.Y - 0.2f) / rows;
        foreach (float s in new[] { -1f, 1f })
            for (int r = 0; r < rows; r++)
            {
                float y = -size.Y * 0.5f + 0.12f + r * gap;
                m.Box(new(0.1f, 0.05f, size.Z), new(s * (size.X * 0.5f + 0.05f), y, 0f), new Color("#4A3520"));
                for (float z = -size.Z * 0.5f + 0.1f; z < size.Z * 0.5f - 0.1f;)
                {
                    float w = m.R(0.06f, 0.15f), h = gap * m.R(0.55f, 0.85f);
                    if (m.Chance(0.9f)) m.Box(new(m.R(0.05f, 0.1f), h, w * 0.92f), new(s * (size.X * 0.5f + 0.04f), y + 0.03f + h * 0.5f, z + w * 0.5f), new Color(cloth[(int)(m.Rng.Randi() % (uint)cloth.Length)]), high: 1.1f, rot: new(m.Chance(0.1f) ? 0.25f : 0f, 0f, 0f));
                    z += w;
                }
            }
        return m.Build(box, 120f);
    }

    public override void _ExitTree() { DropTorch(false); if (_prompted) Prompt?.Invoke(""); }

    public override void _PhysicsProcess(double delta)
    {
        if (_st == null || _st.Ended || _p == null || !IsInstanceValid(_p)) return;
        float d = (float)delta;
        foreach (var s in Shelves)
        {
            if (Whole(s) || s.Told) continue;
            s.Told = true; if (s.Books != null && IsInstanceValid(s.Books)) s.Books.Visible = false;
            Tell?.Invoke(Standing == 0 ? StoryDraft.ShelvesGone : StoryDraft.ShelfLost.Replace("{n}", Standing.ToString()));
        }
        if (_st.Hot) TorchTick(d);
        BeatTick(d);
    }

    // ------------------------------------------------------------------ the man with the torch
    void TorchTick(float d)
    {
        if (Bearer != null)
        {
            bool up = IsInstanceValid(Bearer) && !Bearer.Health.IsDead && Bearer.Errand != null && Bearer.State is not (AiState.Stunned or AiState.Staggered);
            if (!up || !Whole(_aim) || _aim.B.Burning || (_errand += d) > Constants.ShelfTorchGiveUp) { DropTorch(!up); return; }
            if (Flat(Bearer.GlobalPosition - Side(_aim, Bearer.GlobalPosition)) > 1.1f) { _light = 0f; return; }
            if ((_light += d) < Constants.ShelfLightSeconds) return;
            _aim.B.Ignite(Bearer); Lit++;
            Tell?.Invoke(StoryDraft.ShelfLit);
            DropTorch(false);
            return;
        }
        if ((_next -= d) > 0f) return;
        var free = Shelves.Where(s => Whole(s) && !s.B.Burning).ToList();
        if (free.Count == 0) return;
        // a plain cultist who is not in the middle of a blow, and not the one the player is standing on
        var who = _st.Spawned.Where(e => e != null && IsInstanceValid(e) && !e.Health.IsDead && e.Def.Id == "cultist" && e.Tag != "adept" && !e.HasMeta("boss") && !e.Dormant
                                         && e.State is not (AiState.Windup or AiState.Strike or AiState.Stunned or AiState.Staggered))
            .OrderByDescending(e => Flat(e.GlobalPosition - _p.GlobalPosition)).FirstOrDefault();
        if (who == null) return;
        _aim = free.OrderBy(s => Flat(s.B.Center - who.GlobalPosition) - 0.4f * Flat(s.B.Center - _p.GlobalPosition)).First();
        Bearer = who; _errand = _light = 0f;
        who.ErrandPace = Constants.ShelfTorchPace;
        who.RunTo(Side(_aim, who.GlobalPosition), (_aim.B.Center - Side(_aim, who.GlobalPosition)) with { Y = 0f });
        _torch = new Node3D { Name = "Torch", Position = new(0.36f, 1.5f, -0.3f) }; who.AddChild(_torch);
        _torch.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.035f, BottomRadius = 0.025f, Height = 0.6f, RadialSegments = 6, Material = new StandardMaterial3D { AlbedoColor = new Color("#5A3E26") } }, Position = Vector3.Down * 0.3f });
        _torch.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.13f, Height = 0.36f, RadialSegments = 8, Rings = 4, Material = new StandardMaterial3D { AlbedoColor = new Color("#FF9A3C"), EmissionEnabled = true, Emission = new Color("#FF8A2C"), EmissionEnergyMultiplier = 3f } }, Position = Vector3.Up * 0.1f });
        _torch.AddChild(new OmniLight3D { LightColor = new Color("#FFA050"), LightEnergy = 2.4f, OmniRange = 8f, Position = Vector3.Up * 0.2f });
        Tell?.Invoke(StoryDraft.ShelfTorch);
    }

    /// <summary>Where a man stands to light it: the long face on his side.</summary>
    static Vector3 Side(Shelf s, Vector3 from)
    {
        var b = s.B.Bounds(); var c = b.GetCenter();
        bool alongX = b.Size.X < b.Size.Z;
        float sign = alongX ? Mathf.Sign(from.X - c.X) : Mathf.Sign(from.Z - c.Z); if (sign == 0f) sign = 1f;
        var at = alongX ? new Vector3(c.X + sign * (b.Size.X * 0.5f + 0.8f), from.Y, Mathf.Clamp(from.Z, c.Z - b.Size.Z * 0.3f, c.Z + b.Size.Z * 0.3f))
                        : new Vector3(Mathf.Clamp(from.X, c.X - b.Size.X * 0.3f, c.X + b.Size.X * 0.3f), from.Y, c.Z + sign * (b.Size.Z * 0.5f + 0.8f));
        return at;
    }

    void DropTorch(bool knocked)
    {
        if (knocked) Dropped++;
        if (_torch != null && IsInstanceValid(_torch)) _torch.QueueFree();
        _torch = null;
        if (Bearer != null && IsInstanceValid(Bearer)) { Bearer.DropErrand(); Bearer.ErrandPace = 1f; }
        Bearer = null; _next = Constants.ShelfTorchEvery;
    }

    // ------------------------------------------------------------------ beating a fire out by hand
    void BeatTick(float d)
    {
        var near = Shelves.Where(s => Whole(s) && s.B.Burning && Flat(_p.GlobalPosition - Side(s, _p.GlobalPosition)) < Constants.ShelfBeatReach).OrderBy(s => Flat(s.B.Center - _p.GlobalPosition)).FirstOrDefault();
        if (near == null || _p.Health.IsDead) { _held = 0f; if (_prompted) { _prompted = false; Prompt?.Invoke(""); } return; }
        bool use = DebugUse || Input.IsActionPressed(InputActions.Use);
        _held = use ? _held + d : 0f;
        _prompted = true;
        Prompt?.Invoke(use ? StoryDraft.ShelfBeating : StoryDraft.ShelfBeat.Replace("{use}", Remiris.UI.Keys.Chip(InputActions.Use)));
        if (_held < Constants.ShelfBeatSeconds) return;
        near.B.Extinguish(); PutOut++; _held = 0f;
        ElementWorld.ApplyStimulusAt(near.B.Center with { Y = _p.GlobalPosition.Y }, Stimulus.Wet, 1f, 2.4f, this);   // the floor under it too, or it catches again from below
        Remiris.Audio.AudioHooks.Play("objective_done");
        Tell?.Invoke(StoryDraft.ShelfSaved);
    }
}
