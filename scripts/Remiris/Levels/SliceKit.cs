using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9.0 slice: the small spaces of the vertical slice, slice_spaces_blockout.json.
///   Talk spots: walk up and the talk plays (once each), if its "need" flag is set and, for "when": "night", it is night
///     on the city clock (Tovik's door is only there at night). Raises Talked(id) when one ends.
///   The cots: Use beside them to sleep to 07:00 (Slept).
///   The Muster Stair: a short flight of steps up to the post.
///   The temple's stone: Use plays a1_awaken (it sets labyrinth.pyre.known); the oven door then opens.
///   The iron oven door: walking through it raises ToPyre (the scene goes on to pyre_blockout).
/// The campaign can drop the player at any room's entry (Blockout.Entry) and listen to these events.</summary>
public partial class SliceKit : ActKit
{
    public sealed class Spot
    {
        public string Id = "", Talk = "", Need = "", When = "", Speaker = ""; public Vector3 At; public Node3D Body; public bool Done;
        /// <summary>12/04 (v10 silent content): an extra check (Systems/TalkSpots.Ready) and a talk picked when walked up to
        /// ("" = nothing to say now; the city works people). A spot with TalkNow is never done: it speaks while it has a talk.</summary>
        public Func<bool> Open; public Func<string> TalkNow;
    }
    public readonly List<Spot> Spots = new();
    public Vector3 CotsAt { get; private set; }
    public Vector3 StoneAt { get; private set; }
    public Vector3 OvenDoorAt { get; private set; }
    public int Sleeps { get; private set; }
    public event Action<string> Talked;
    public event Action Slept, ToPyre;
    /// <summary>Night on the city clock (tests can replace it).</summary>
    public Func<bool> IsNight = () => CityClock.Part == DayPart.Night;
    bool _toPyre;

    protected override void Build()
    {
        MakeTalk();
        Ceilings();
        if (Level.Data.RoomById("sl_observatory") is { } obs) Observatory(obs);   // v10 review pass: the room was bare
        foreach (var r in Level.Data.Rooms)
            foreach (var o in r.Objects)
            {
                var at = Level.World(r, o.Pos);
                switch (o.Kind)
                {
                    case "talk_spot":
                        var s = new Spot { Id = o.Id, Talk = o.Str("talk"), Need = o.Str("need"), When = o.Str("when"), Speaker = o.Str("speaker"), At = at };
                        var pillar = Block("Speaker_" + o.Id, at, new Vector3(0.6f, 1.8f, 0.6f), Mat(s.When == "night" ? "#4A4A6A" : "#C8A070", 0.2f), false);
                        s.Body = pillar;
                        if (o.Id == "sl_door_tovik")   // 12/09 (RAM-57d): Tovik's cold lamp at his night door, shown and hidden with the spot
                            pillar.AddChild(new OmniLight3D { Name = "ColdLamp", Position = new Vector3(0.4f, 1.2f, 0f), LightColor = new Color(Remiris.Art.LightPalette.ColdLamp), LightEnergy = 0.7f, OmniRange = 5f });
                        Spots.Add(s);
                        DressSpot(s, pillar);   // a spot with its own look (act 2 art)
                        if (pillar.Layers != 0 && DressSpeaker(pillar, r.Id, o.Id) && Level.Markers.TryGetValue(o.Id, out var tm))   // v10 art: else a townsperson in place of the grey post
                            foreach (var g in tm.GetChildren().OfType<GeometryInstance3D>()) Remiris.World.LayerSwap.Set(g, 0);   // and the spot's own marker cube
                        break;
                    case "cot_row":
                        CotsAt = at;
                        int n = (int)o.Num("count", 8f);
                        for (int i = 0; i < n; i++) DressAs(Block($"Cot_{i}", at + Level.GlobalBasis * new Vector3(-6f + i % 4 * 4f, 0, i / 4 * 3f - 1.5f), new Vector3(1f, 0.5f, 2.2f), Bark), "LU_cot", new Vector3(1f, 0.5f, 2.2f));   // v10 art
                        break;
                    case "stair_steps":
                        float rise = o.Num("rise", 4f);
                        int steps = Mathf.CeilToInt(rise / 0.25f);
                        for (int i = 0; i < steps; i++) Block($"Step_{o.Id}_{i}", at + Level.GlobalBasis * new Vector3(0, 0, i * 0.4f), new Vector3(3f, (i + 1) * 0.25f, 0.42f), Mat("#9A8A74"));
                        if (Level.Markers.TryGetValue(o.Id, out var sm)) foreach (var g in sm.GetChildren().OfType<GeometryInstance3D>()) Remiris.World.LayerSwap.Set(g, 0);   // v10 review pass: the marker cube at the stair foot
                        DressAs(Block($"Post_{o.Id}", at + Level.GlobalBasis * new Vector3(0, 0, steps * 0.4f + 1.5f), new Vector3(3f, rise, 3f), Mat("#9A8A74")), "LU_muster_post", new Vector3(3f, 4f, 3f));   // v10 art: the guard post
                        break;
                    case "spawn_point":
                        Level.Spawns[o.Id] = (at, Mathf.DegToRad(o.Num("yaw", 180f)) + Level.GlobalRotation.Y);
                        break;
                    case "obstacle":
                        var ob = Block("Obstacle_" + o.Id, at, o.Size ?? new Vector3(2, 1, 2), Bark);
                        if (o.Id == "sl_hall_tables")
                        {
                            if (DressTables(ob) && Level.Markers.TryGetValue(o.Id, out var mk) && mk.GetNodeOrNull<GeometryInstance3D>("Shape") is { } marker)
                                Remiris.World.LayerSwap.Set(marker, 0);   // v10 art: the relief hall's long tables (and the block-out's marker box goes too)
                        }
                        else DressObstacle(o.Id, ob);   // v10 art: the Act 2 rooms' obstacles wear models
                        break;
                    case "awaken_stone":
                        StoneAt = at;
                        var stone = Block("AwakenStone", at, new Vector3(1.2f, 1.1f, 1.2f), Mat(Remiris.Art.LightPalette.StoneBody));
                        DressAs(stone, "DN_awaken_stone", new Vector3(1.2f, 1.1f, 1.2f));   // v10 art
                        // 12/09 (RAM-58/59): the sunburst glows #FFE2A0, not Dawnlight; the body is smooth warm cream
                        AddChild(new OmniLight3D { Name = "StoneGlow", LightColor = new Color(Remiris.Art.LightPalette.StoneGlow), LightEnergy = 0.9f, OmniRange = 4f });
                        GetNode<OmniLight3D>("StoneGlow").GlobalPosition = at + Vector3.Up * 1.4f;
                        TemplePillars(r);
                        break;
                    case "crowd_wall" or "roof_run" or "rail_car" or "stacks" or "archivist" or "lockbox" or "escort" or "door_pair":   // story lane 12/09: the teen job's roofs and the road west
                        BuildAct1(r, o, at);
                        break;
                    case "door" when o.Id == "sl_oven_door":
                        OvenDoorAt = at;
                        if (Level.Doors.TryGetValue(o.Id, out var oven) && oven.Body is CsgBox3D leaf) DressAs(leaf, "PY_door_oven", new Vector3(2.4f, 3f, 0.4f));   // v10 art: the iron oven door
                        break;
                }
            }
        OpenAct1Spots();   // story lane 12/09
    }

    /// <summary>v10 art (12/04): a kit piece over a block, scaled to it (the block keeps its collision and stops drawing).</summary>
    /// <summary>v10 review pass (12/04): who stands at a talk spot, by room: the town's own people (LivingBodies.Folk),
    /// varied by the spot id, facing the room's door. The grey post keeps its node and its show/hide (talks and night
    /// spots toggle it), only its own drawing stops.</summary>
    static readonly System.Collections.Generic.Dictionary<string, (string place, string[] jobs)> SpeakerFolk = new()
    {
        ["sl_shelter"] = ("lumen_ring", new[] { "yard_keeper", "bread_seller", "sweeper" }),
        ["sl_muster"] = ("civic_heart", new[] { "guard", "clerk", "letter_runner", "sweeper" }),
        ["sl_relief_hall"] = ("lumen_ring", new[] { "bread_seller", "stall_keeper" }),
        ["sl_shrine"] = ("lumen_ring", new[] { "lamp_trimmer" }),
        ["a2_household"] = ("dustveil", new[] { "stall_keeper", "beggar", "busker" }),
        ["a2_wall_gate"] = ("outskirts", new[] { "guard" }),
        ["a2_trophy_market"] = ("dustveil", new[] { "fence", "stall_keeper" }),
        ["a2_reach_camp"] = ("outskirts", new[] { "settler", "stable_hand" }),
        ["a2_dustveil_cells"] = ("dustveil", new[] { "beggar" }),
        ["a2_tavern"] = ("dustveil", new[] { "busker", "dock_porter" }),
        ["a2_crane_line"] = ("dustveil", new[] { "dock_porter" }),
        ["a2_spine_gate"] = ("outskirts", new[] { "guard" }),
        ["a2_listening_well"] = ("dustveil", new[] { "beggar", "busker" }),
        ["a2_mender_lab"] = ("civic_heart", new[] { "clerk" }),
        ["a2_preview"] = ("civic_heart", new[] { "clerk", "guard" }),
    };

    static bool DressSpeaker(CsgBox3D block, string room, string id)
    {
        if (block == null || !Remiris.Art.ProxyArt.On || !SpeakerFolk.TryGetValue(room, out var who)) return false;
        int seed = (int)(id.Hash() & 0x7fffffff);
        if (Remiris.Art.LivingBodies.Folk(who.jobs[seed % who.jobs.Length], who.place, seed) is not { } folk) return false;
        Remiris.Art.LivingBodies.Play(folk, "idle");
        Remiris.Art.ProxyArt.Mark(folk);
        block.AddChild(folk);
        folk.Position = Vector3.Down * block.Size.Y * 0.5f;
        folk.Rotation = new Vector3(0f, Mathf.Pi, 0f);   // toward the room's door
        Remiris.World.LayerSwap.Set(block, 0); block.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        return true;
    }

    /// <summary>v10 review pass (12/04): the Aetherium Observatory, the room behind the Pyre gate, was walls, floor and the
    /// oven door. It gets the great brass telescope and an orrery either side of the walk to the door, star-chart
    /// shelves on the side walls, work tables with open books and crates of crystal by the entry. The walk down the
    /// middle (x -2.5..2.5) stays clear. The big pieces collide as plain boxes; the rest are visual.</summary>
    void Observatory(BlockoutData.Room r)
    {
        if (!Remiris.Art.ProxyArt.On || !Remiris.Art.ProxyArt.Has("pieces/LU_aether_telescope.glb")) return;
        DressAs(Block("ObsTelescope", Level.World(r, new Vector3(-5.5f, 0f, 9f)), new Vector3(3f, 7f, 3f), Bark), "LU_aether_telescope", new Vector3(3f, 7f, 3f));
        DressAs(Block("ObsOrrery", Level.World(r, new Vector3(5.5f, 0f, 7f)), new Vector3(2f, 2.2f, 2f), Bark), "LU_orrery", new Vector3(2f, 2.2f, 2f));
        float wx = r.W * 0.5f - 0.6f;
        foreach (float z in new[] { 4f, 13f })
            foreach (int side in new[] { -1, 1 })
                Prop("AR_rdr_shelf", r, new Vector3(side * wx, 0f, z), side * -Mathf.Pi * 0.5f, 0.75f);
        Prop("FE_table_set", r, new Vector3(6f, 0f, 13f), 0.3f, 1f);
        Prop("AR_rdr_book_open", r, new Vector3(6f, 0.8f, 13f), 0.3f, 1f);
        Prop("FE_table_set", r, new Vector3(-6f, 0f, 15.5f), -0.2f, 1f);
        Prop("OW_crate_storm_crystal", r, new Vector3(-7.5f, 0f, 2f), 0.4f, 1f);
        Prop("OW_crate_storm_crystal", r, new Vector3(7.5f, 0f, 2.5f), -0.3f, 1f);
        Prop("FE_shelf", r, new Vector3(-3.5f, 0f, r.L - 0.5f), Mathf.Pi, 1f);
        Prop("FE_shelf", r, new Vector3(3.5f, 0f, r.L - 0.5f), Mathf.Pi, 1f);
    }

    Node3D Prop(string id, BlockoutData.Room r, Vector3 local, float yaw, float scale)
    {
        if (!Remiris.Art.ProxyArt.Has($"pieces/{id}.glb") || Remiris.Art.ProxyArt.Make($"pieces/{id}.glb") is not { } p) return null;
        Remiris.Art.ProxyArt.Mark(p);
        AddChild(p);
        p.GlobalPosition = Level.World(r, local);
        p.Rotation = new Vector3(0f, yaw + Level.GlobalRotation.Y, 0f);
        p.Scale = Vector3.One * scale;
        return p;
    }

    static void DressAs(CsgBox3D block, string id, Vector3 unit)
    {
        if (block == null || !Remiris.Art.ProxyArt.Has($"pieces/{id}.glb") || Remiris.Art.ProxyArt.Make($"pieces/{id}.glb") is not { } p) return;
        Remiris.Art.ProxyArt.Mark(p);
        block.AddChild(p);
        p.Position = Vector3.Down * block.Size.Y * 0.5f;
        p.Scale = new Vector3(block.Size.X / unit.X, block.Size.Y / unit.Y, block.Size.Z / unit.Z);
        Remiris.World.LayerSwap.Set(block, 0); block.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    /// <summary>v10 art (12/04): the temple of the waking stone gets two rows of the Dawn temple's pillars along its walls,
    /// clear of the walk to the stone (visual only: they stand within a metre of the walls).</summary>
    void TemplePillars(BlockoutData.Room r)
    {
        if (!Remiris.Art.ProxyArt.Has("pieces/DN_pillar.glb")) return;
        float h = Mathf.Min(r.H - 0.5f, 9f);
        for (float z = 3f; z < r.L - 2f; z += 5f)
            foreach (float x in new[] { -r.W * 0.5f + 1.2f, r.W * 0.5f - 1.2f })
            {
                if (Remiris.Art.ProxyArt.Make("pieces/DN_pillar.glb") is not { } p) return;
                Remiris.Art.ProxyArt.Mark(p);
                AddChild(p);
                p.GlobalPosition = Level.World(r, new Vector3(x, 0f, z));
                p.GlobalRotation = Level.GlobalRotation;
                p.Scale = new Vector3(1.2f, h / 6f, 1.2f);
                Remiris.Art.ProxyProps.SetState(p, "standing");
            }
    }

    /// <summary>Rooms under a roof: all of Act 1's city rooms; in Act 2 the household, the cells, the lab, the tavern and
    /// the Preview Chamber.</summary>
    public static bool Indoors(string room) =>
        room.StartsWith("sl_") && !OpenSky.Contains(room) || room is "a2_household" or "a2_dustveil_cells" or "a2_mender_lab" or "a2_tavern" or "a2_preview";

    /// <summary>v10 art (12/04): the city rooms get ceilings: timber boards on cross beams at the room's height. They do
    /// not collide and cast no shadow, so the rooms keep their light and nothing in play changes.</summary>
    void Ceilings()
    {
        if (!Remiris.Art.ProxyArt.On) return;
        var boards = Mat("#4A3626"); var beams = Mat("#2E2118");
        foreach (var r in Level.Data.Rooms)
        {
            if (!Indoors(r.Id)) continue;   // the wall gate, the market, the camp, the well, the crane line and the Spine gate are open sky
            var node = new Node3D { Name = "Ceiling_" + r.Id };
            AddChild(node);
            node.GlobalTransform = new Transform3D(Level.GlobalBasis, Level.World(r, new Vector3(0f, r.H, r.L * 0.5f)));
            void Add(Vector3 at, Vector3 size, Material m)
            {
                var b = new CsgBox3D { Size = size, Material = m, UseCollision = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = at };
                node.AddChild(b);
            }
            Add(new Vector3(0f, 0.2f, 0f), new Vector3(r.W + 1f, 0.3f, r.L + 1f), boards);
            for (float z = -r.L * 0.5f + 1.5f; z < r.L * 0.5f; z += 3f) Add(new Vector3(0f, -0.15f, z), new Vector3(r.W, 0.4f, 0.35f), beams);
        }
    }

    /// <summary>v10 art (12/04): the relief hall's table block becomes two of the kit's relief trestles end to end (the
    /// block keeps its collision).</summary>
    static bool DressTables(CsgBox3D block)
    {
        if (block == null || !Remiris.Art.ProxyArt.Has("pieces/AR_alm_table.glb")) return false;
        var s = block.Size;
        bool alongX = s.X >= s.Z;
        float len = alongX ? s.X : s.Z;
        int n = Mathf.Max(1, Mathf.RoundToInt(len / 5f));
        for (int i = 0; i < n; i++)
        {
            var t = Remiris.Art.ProxyArt.Make("pieces/AR_alm_table.glb");
            if (t == null) return false;
            Remiris.Art.ProxyArt.Mark(t);
            block.AddChild(t);
            float u = -len * 0.5f + (i + 0.5f) * len / n;
            t.Position = (alongX ? new Vector3(u, 0f, 0f) : new Vector3(0f, 0f, u)) + Vector3.Down * s.Y * 0.5f;
            t.Rotation = alongX ? Vector3.Zero : new Vector3(0f, Mathf.Pi * 0.5f, 0f);
            Remiris.Art.ProxyProps.SetState(t, "set");
        }
        Remiris.World.LayerSwap.Set(block, 0); block.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        return true;
    }

    bool Ready(Spot s) => !s.Done && (s.Need == "" || Dialogue.Session.Met(s.Need)) && (s.When != "night" || IsNight()) && (s.Open == null || s.Open());
    string TalkOf(Spot s) => s.TalkNow != null ? s.TalkNow() : s.Talk;
    float _showT;
    /// <summary>Speakers further than this stay hidden (and their talk files unread).</summary>
    public static float SpeakerShowReach = 150f;
    /// <summary>12/04: spots with a check show their speaker only while they have something to say (checked twice a second).</summary>
    void ShowSpeakers(float d)
    {
        if ((_showT -= d) > 0f) return;
        _showT = 0.5f;
        var shown = new HashSet<Node3D>();
        foreach (var s in Spots.Where(s => (s.Open != null || s.TalkNow != null) && s.Body != null))
            if (!shown.Contains(s.Body) && Near(s.At, SpeakerShowReach) && Ready(s) && TalkOf(s).Length > 0) shown.Add(s.Body);
        // 12/11 audit: the one talking stays until the talk ends, even when a line in it closes their spot
        if (Talk.Running && _spot?.Body != null) shown.Add(_spot.Body);
        foreach (var s in Spots.Where(s => (s.Open != null || s.TalkNow != null) && s.Body != null)) s.Body.Visible = shown.Contains(s.Body);
    }

    protected override void Tick(float d)
    {
        Talk.Tick();
        foreach (var s in Spots.Where(s => s.When == "night" && s.Open == null)) s.Body.Visible = IsNight() && !s.Done;
        ShowSpeakers(d);
        if (ArtDressed > 0 && (_twinT -= d) <= 0f) { _twinT = 0.5f; ShowTwins(); }
        if (Talk.Running || HoldTalks) return;
        foreach (var s in Spots)
            if (Near(s.At, LevelTuning.TalkReach) && Ready(s) && TalkOf(s) is { Length: > 0 } talk) { Talk.Start(talk, s.Speaker); _spot = s; return; }
        if (CotsAt != Vector3.Zero && Near(CotsAt, 7f)) Remiris.Systems.Coaching.Say("save_bed");   // 12/09 coaching reader: the first bed
        if (UsePressed && CotsAt != Vector3.Zero && Near(CotsAt, 7f)) Sleep();
        if (CutsceneBusy) return;
        if (UsePressed && StoneAt != Vector3.Zero && Near(StoneAt, 2.5f) && !StoryFlags.Has("labyrinth.pyre.known")) { _spot = null; CutsceneThen("cs_1_awakening", () => Talk.Start("a1_awaken")); return; }
        if (TickAct1(d)) return;
        if (!_toPyre && OvenDoorAt != Vector3.Zero && Level.Doors.TryGetValue("sl_oven_door", out var door) && door.Open
            && Near(OvenDoorAt, 2f) && (Level.GlobalBasis.Inverse() * (PlayerAt - OvenDoorAt)).Z > -0.5f)
        {
            _toPyre = true;
            Say("The oven door is warm. Beyond it, stairs go down into the dark.");
            CutsceneThen("cs_1_pyre_gate", () => ToPyre?.Invoke());
        }
    }
    Spot _spot;
    /// <summary>Talk spots wait (12/16 world home: while the campaign round the plaza is in a talk or a fight).</summary>
    protected virtual bool HoldTalks => false;

    /// <summary>Sleep on a cot until morning.</summary>
    public void Sleep()
    {
        if (CityClock.Hour > 7f) CityClock.Advance((int)((24f - CityClock.Hour + 7f) * 60f));
        else CityClock.SkipTo(7f);
        Sleeps++;
        Say("You sleep on the cot. Morning comes in grey through the shelter's high windows.");
        Slept?.Invoke();
    }

    protected override void OnTalkEnded(string id)
    {
        if (_spot != null && _spot.TalkNow == null && _spot.Talk == id) _spot.Done = true;
        if (id == "a1_awaken") Level.SetState("awakened");   // the oven door opens on labyrinth.pyre.known
        Act1TalkEnded(id);
        Talked?.Invoke(id);
    }
}
