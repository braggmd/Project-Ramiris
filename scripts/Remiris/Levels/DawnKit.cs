using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9.0 M5 (OPTION): the First King's tomb, Dawnlight's Walk (dawnlight_blockout.json, open-scale sites).
///   d1 The Long Light: a 12 m band of slow sunlight crosses the site east to west every 90 s. Outside it a soft wind of dark
///      pushes the player back toward the gate (never damage). Cultists suffer the same push (their AI's to read: PushAt).
///   d2 The Waiting Room: stand still in the light by the door for one full cycle; any move resets the count. A sand-glass
///      on the door shows it.
///   d3 The Open Hand: the First King's Echo holds the light out in his palm; walk up and Dawnlight is yours (dawn.full too
///      after Saiya's rite). On the dark path (heart.evil_run) a second card offers it up: Dawnlight is gone and its lack is
///      the Shadow (power.shadow, dawn.sacrificed, major choice shadow_lamp; Cult_and_the_Shadow_v2,
///      Oriid 16:45). This is a story choice the player makes; the words are [DRAFT], Luna owns them.
///   d4 Making Light: four stretches of full dark between light pools. Dark pushes back; a Dawnlight cast makes a 4 m pool
///      of light for 8 s, so the player chains them across.
///   d5 Every Power: one short puzzle per held power, each a callback (burn a root door, bridge a crack, close a circuit,
///      raise a spring, ring a bell, pull a pillar). A power not held is a closed door, never a block.
///   d6 The Last Step: the light waits at the Keeper's door for a full cycle; the player waits with it.
/// The Shadow path (power.shadow): dark gaps are safe and light pushes instead; the Waiting Room and the Last Step want one
/// cycle standing in the dark. The Keeper's light_cycle lives in KeeperArena.</summary>
public partial class DawnKit : SiteKit
{
    public bool Shadow => StoryFlags.Has("power.shadow");
    public float Clock { get; private set; }
    /// <summary>The push the dark (or, for a Shadow, the light) puts on the player this step, m/s; zero when safe.</summary>
    public Vector3 Push { get; private set; }
    public event Action<string> SourceTaken;
    CsgBox3D _band, _glass;
    // d2 / d6
    public float Waited { get; private set; }
    public float EdgeWaited { get; private set; }
    Vector3 _anchor;
    bool _anchored;
    // d3
    public StoryUi Ui { get; private set; }
    public bool Offering { get; private set; }
    // d4
    readonly List<(Vector3 at, float left, CsgCylinder3D node)> _pools = new();
    public int PoolsLit => _pools.Count;
    // d5
    public static readonly (string power, Polarity pol, string what)[] PowerRooms =
    {
        ("pyre", Polarity.Thermal, "burn a root door"), ("hoarfrost", Polarity.Kinetic, "bridge a crack"),
        ("volt", Polarity.Electrostatic, "close a circuit"), ("aqua", Polarity.Aqua, "raise a spring"),
        ("thrum", Polarity.Resonant, "ring a bell"), ("draw", Polarity.Gravitational, "pull a pillar"),
    };
    public readonly HashSet<string> RoomsDone = new();
    public bool EveryPowerDone { get; private set; }

    protected override void Build()
    {
        if (Room("dawn_r1") is { } r1)
        {
            _band = Block("LightBand", At("dawn_r1", new Vector3(r1.Radius, 0.02f, 0)), new Vector3(LevelTuning.BandWidth, 0.05f, r1.Radius * 2f), Lit, false);
        }
        if (Room("dawn_r2") is not null)
        {
            Block("WaitLight", At("dawn_r2", LevelTuning.WaitLightSpot), new Vector3(LevelTuning.WaitSpot * 2f, 0.04f, LevelTuning.WaitSpot * 2f), Lit, false);
            Block("WaitPillar", At("dawn_r2", LevelTuning.WaitDarkSpot + new Vector3(0, 0, 2.5f)), new Vector3(1.2f, 4f, 1.2f), Dead);
            _glass = Block("SandGlass", At("dawn_r2", new Vector3(1.6f, 1f, 11.6f)), new Vector3(0.4f, 1.2f, 0.2f), Mat("#E0C080", 0.4f), false);
        }
        if (Room("dawn_r3") is not null)
        {
            var hand = ObjAt("d3_lamp");
            Block("OpenHandLight", hand, new Vector3(0.4f, 0.4f, 0.4f), Lit, false);
            Block("FirstKingEcho", hand + new Vector3(0, -1.5f, 0.6f), new Vector3(0.6f, 1.8f, 0.5f), Glow, false);
            Add("d3_lamp", "source", hand, 3f, null);
        }
        if (Room("dawn_r4") is { } r4)
            for (int i = 0; i < LevelTuning.DarkGaps; i++)
                Block($"DarkGap_{i}", At("dawn_r4", new Vector3(0, 0.02f, GapZ(r4, i))), new Vector3(r4.Radius * 2f, 0.04f, LevelTuning.DarkGapDepth), Sludge, false);
        if (Room("dawn_r4") is { } r4p)
            Add("d4_light", "light_pool", At("dawn_r4", Vector3.Zero), r4p.Radius + 2f, (pol, at) => { if (pol == Polarity.Luminous && !Shadow) MakePool(at); });
        if (Room("dawn_r5") is { } r5)
            for (int i = 0; i < PowerRooms.Length; i++)
            {
                var (power, pol, what) = PowerRooms[i];
                float a = Mathf.Tau * i / PowerRooms.Length;
                var at = At("dawn_r5", new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r5.Radius * 0.6f);
                bool held = StoryFlags.Has("power." + power);
                Block($"PowerRoom_{power}", at, new Vector3(3f, held ? 1.2f : 3.5f, 3f), held ? Copper : Dead, !held);
                string id = power;
                Add($"d5_{power}", "power_room", at, 3f, (p, _) => { if (p == pol && StoryFlags.Has("power." + id)) Solve(id, what); });
            }
        if (Room("dawn_r6") is not null)
            Block("LightEdge", At("dawn_r6", new Vector3(0, 0.02f, 6f)), new Vector3(6f, 0.04f, 4f), Lit, false);
    }

    static float GapZ(BlockoutData.Room r, int i) => -r.Radius * 0.6f + i * (r.Radius * 1.2f / (LevelTuning.DarkGaps - 1));

    /// <summary>d1: the band's centre (site-local x) at this moment: from the east edge to the west in one cycle.</summary>
    public float BandX => Room("dawn_r1") is { } r ? r.Radius + LevelTuning.BandWidth * 0.5f - (r.Radius * 2f + LevelTuning.BandWidth) * (Clock % LevelTuning.DawnCycle / LevelTuning.DawnCycle) : 0f;

    Vector3 SiteLocal(string id, Vector3 world) => Level.ToLocal(world) - Room(id).At;
    bool InSite(string id, Vector3 world) => Room(id) is { } r && (SiteLocal(id, world) with { Y = 0 }).Length() <= r.Radius && Mathf.Abs(SiteLocal(id, world).Y) < 6f;

    /// <summary>True where light falls now (the band in d1, the pools in d4, the lit spots in d2/d6).</summary>
    public bool InLight(Vector3 world)
    {
        if (InSite("dawn_r1", world)) return Mathf.Abs(SiteLocal("dawn_r1", world).X - BandX) <= LevelTuning.BandWidth * 0.5f;
        if (InSite("dawn_r4", world))
        {
            if (_pools.Any(p => (p.at with { Y = 0 }).DistanceTo(world with { Y = 0 }) <= LevelTuning.LightPoolRadius)) return true;
            var r = Room("dawn_r4");
            float z = SiteLocal("dawn_r4", world).Z;
            return !Enumerable.Range(0, LevelTuning.DarkGaps).Any(i => Mathf.Abs(z - GapZ(r, i)) <= LevelTuning.DarkGapDepth * 0.5f);
        }
        if (InSite("dawn_r2", world)) return (SiteLocal("dawn_r2", world) with { Y = 0 }).DistanceTo(LevelTuning.WaitLightSpot) <= LevelTuning.WaitSpot;
        return true;
    }

    public bool PoolAt(Vector3 world) => _pools.Any(p => (p.at with { Y = 0 }).DistanceTo(world with { Y = 0 }) <= LevelTuning.LightPoolRadius);

    /// <summary>The push at a point (foes read it too): toward the way back, where the wrong kind of light (or dark) falls.
    /// At night (the Trial) the day's band is gone; DawnSides pushes instead.</summary>
    public Vector3 PushAt(Vector3 world)
    {
        if (Level.Sides is DawnSides { Night: true }) return Vector3.Zero;
        foreach (var id in new[] { "dawn_r1", "dawn_r4" })
        {
            if (!InSite(id, world)) continue;
            bool lit = InLight(world);
            if (Shadow ? !lit : lit) return Vector3.Zero;
            if (Shadow && ElementWorld.InDark(world)) return Vector3.Zero;   // a Shadow's own pool of dark is safe ground (elements thread, OPTION 12/04)
            // back toward the gate (the site's entry edge)
            var back = Level.World(Room(id), new Vector3(0, 0, -Room(id).Radius)) - world;
            return (back with { Y = 0 }).Normalized() * LevelTuning.DarkPush;
        }
        return Vector3.Zero;
    }

    /// <summary>A pool of light where a Dawnlight cast landed (d4 by day; anywhere on the Waste in the night Trial).</summary>
    public void MakePool(Vector3 at)
    {
        var c = new CsgCylinder3D { Name = "LightPool", Radius = LevelTuning.LightPoolRadius, Height = 0.05f, Material = Lit, UseCollision = false };
        AddChild(c);
        c.GlobalPosition = at + Vector3.Up * 0.05f;
        _pools.Add((c.GlobalPosition, LevelTuning.LightPoolSeconds, c));
    }

    void Solve(string power, string what)
    {
        if (!RoomsDone.Add(power)) return;
        Level.SetState($"d5_{power}.done");
        Say($"In the light you {what}. The room remembers its labyrinth.");
        var held = PowerRooms.Where(p => StoryFlags.Has("power." + p.power)).Select(p => p.power).ToList();
        if (!EveryPowerDone && held.All(RoomsDone.Contains)) { EveryPowerDone = true; Level.SetState("d5_rooms.done"); Say("Every power you carry has answered."); }
    }

    // ------------------------------------------------------------------ the waits
    /// <summary>d2 / d6: standing in the right place (light, or dark for a Shadow). Still = within WaitStill of where the wait began.</summary>
    bool OnWaitSpot()
    {
        if (!InSite("dawn_r2", PlayerAt)) return false;
        var local = SiteLocal("dawn_r2", PlayerAt) with { Y = 0 };
        return local.DistanceTo(Shadow ? LevelTuning.WaitDarkSpot : LevelTuning.WaitLightSpot) <= LevelTuning.WaitSpot;
    }

    void TickWait(float d)
    {
        if (Level.Doors.TryGetValue("d2_door", out var door) && door.Open) return;
        if (!OnWaitSpot()) { Waited = 0f; _anchored = false; return; }
        if (!_anchored || PlayerAt.DistanceTo(_anchor) > LevelTuning.WaitStill)
        {
            if (_anchored && Waited > 1f) Say("You moved. The sand runs back.");
            _anchor = PlayerAt; _anchored = true; Waited = 0f;
        }
        Waited += d;
        if (_glass != null) _glass.Scale = new Vector3(1f, Mathf.Max(0.05f, 1f - Waited / LevelTuning.DawnCycle), 1f);
        if (Waited >= LevelTuning.DawnCycle)
        {
            Level.SetState("d2_door.open");
            Level.OpenDoor("d2_door");
            Say(Shadow ? "A whole cycle in the dark. The door opens for you anyway." : "A whole cycle in the light, and the door opens.");
        }
    }

    void TickEdge(float d)
    {
        if (Level.States.Contains("d6_edge.open") || Room("dawn_r6") is null) return;
        var local = SiteLocal("dawn_r6", PlayerAt);
        bool there = InSite("dawn_r6", PlayerAt) && (local with { Y = 0 }).DistanceTo(new Vector3(0, 0, 6f)) <= 3f;
        EdgeWaited = there ? EdgeWaited + d : 0f;
        if (EdgeWaited >= LevelTuning.DawnCycle)
        {
            Level.SetState("d6_edge.open");
            Level.OpenDoor("d6_edge");
            Say("The light has waited with you a full cycle. It goes in first.");
        }
    }

    // ------------------------------------------------------------------ the Open Hand
    StoryUi Card()
    {
        if (Campaign.Instance != null && IsInstanceValid(Campaign.Instance) && Campaign.Instance.Ui != null) return Campaign.Instance.Ui;
        if (Ui == null) { Ui = new StoryUi { Name = "DawnUi" }; AddChild(Ui); }
        return Ui;
    }

    public const string OfferLine = "The last man who gave something up to that killed the world.";

    void TickHand()
    {
        if (Room("dawn_r3") is null) return;
        if (Offering)
        {
            if (Card().Choice < 0) return;
            int pick = Card().Choice;
            Card().Close();
            Offer(pick == 1);
            return;
        }
        if (StoryFlags.Has("power.shadow") || !Near(ObjAt("d3_lamp"), LevelTuning.SourceReach)) return;
        if (!StoryFlags.Has("power.dawnlight")) Take();
        // the dark path: a second prompt, once, while the light is still in the hand
        if (StoryFlags.Has("heart.evil_run") && !_asked)
        {
            _asked = true;
            Offering = true;
            if (P != null && IsInstanceValid(P)) P.CutsceneLock = true;
            Card().Open("THE OPEN HAND", "The light sits in your palm the way it sat in his. You could keep it. Or you could offer it up, and let whatever is listening fill the place where it was.\n\n[color=#b08a3a]" + StoryDraft.Tag + "[/color]",
                new[] { "Keep it", "Offer it up." });
        }
    }
    bool _asked;

    /// <summary>Take the light from the Echo's open palm (walking up does it; tests call it).</summary>
    public void Take()
    {
        if (StoryFlags.Has("power.dawnlight") || StoryFlags.Has("power.shadow")) return;
        StoryFlags.Set("power.dawnlight");
        if (StoryFlags.Has("saiya.rite_done")) StoryFlags.Set("dawn.full");
        Level.SetState("d3_lamp.taken");
        Say(StoryFlags.Has("dawn.full") ? "The First King's open hand gives you the light whole. Saiya's rite made room for it." : "The First King's echo holds the light out in his open palm. Dawnlight is yours.");
        SourceTaken?.Invoke("power.dawnlight");
    }

    /// <summary>The dark path's offering (the card calls it; tests call it). Offered, Dawnlight is gone and its lack is the
    /// Shadow: the Unknown's attention fills the empty place (Cult_and_the_Shadow_v2). Records the major choice shadow_lamp.</summary>
    public void Offer(bool offer)
    {
        Offering = false;
        if (P != null && IsInstanceValid(P)) P.CutsceneLock = false;
        if (!StoryFlags.Has("heart.evil_run")) return;
        WorldState.Set("heart.major.shadow_lamp", offer ? "offered" : "kept");
        if (!offer) { Say("You close your hand on it and keep it."); return; }
        StoryFlags.Clear("power.dawnlight");
        StoryFlags.Clear("dawn.full");
        StoryFlags.Set("power.shadow");
        StoryFlags.Set("dawn.sacrificed");
        StoryFlags.Set("shadow_lamp");
        Level.SetState("d3_offer.done");
        Say("You offer it up. The light goes, and something vast turns its attention to the empty place. That is the Shadow.");
        Say("\"" + OfferLine + "\"");
        SourceTaken?.Invoke("power.shadow");
    }

    // ------------------------------------------------------------------
    protected override void Tick(float d)
    {
        StoryTick(d);
        Clock += d;
        if (_band != null && Room("dawn_r1") is not null) _band.GlobalPosition = At("dawn_r1", new Vector3(BandX, 0.02f, 0));
        for (int i = _pools.Count - 1; i >= 0; i--)
        {
            var p = _pools[i];
            p.left -= d;
            if (p.left <= 0f) { if (IsInstanceValid(p.node)) p.node.QueueFree(); _pools.RemoveAt(i); }
            else _pools[i] = p;
        }
        Push = PushAt(PlayerAt);
        if (Push != Vector3.Zero && Feet == null && P != null && IsInstanceValid(P)) P.GlobalPosition += Push * d;
        TickWait(d);
        TickEdge(d);
        TickHand();
    }
}
