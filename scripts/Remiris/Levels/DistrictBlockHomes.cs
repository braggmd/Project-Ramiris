using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.UI;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31. The homes on a rebuilt block can be walked into. The door opens by itself for whoever comes up to
/// it while its people are awake, and stays shut once they sleep. Inside is one furnished room (Art/BlockLookRooms.cs), built the
/// first time its door opens and drawn only while it is open. People go in for the evening and now and then by day; once a day
/// they share their table: Use there heals and half an hour goes by.</summary>
public partial class DistrictBlock
{
    public sealed class Home
    {
        public Node3D Frame, Leaf, Room; public CollisionShape3D Bar; public OmniLight3D Lamp; public float Swing, First;
        public bool Open => Swing > 0.35f;
    }

    /// <summary>The walls of a house with a room in it, turned with its front to the lane.</summary>
    Home RaiseHome(PlotNode n, float tall)
    {
        var frame = Turned(n.Holder, n.Face); frame.Name = "Home"; var h = RaiseHome(frame, Style, tall, PropRange); n.House = frame.GetNode<StaticBody3D>("House"); return h;
    }

    /// <summary>The same for any frame, front toward +Z (the lane houses use it too).</summary>
    public static Home RaiseHome(Node3D frame, BlockLook.Style style, float tall, float range)
    {
        var h = new Home { First = BlockLook.HomeFirst(style, tall), Frame = frame }; float w = BlockLook.HomeDoorW(style), t = BlockLook.HomeWall, x = HouseX * 0.5f, z = HouseZ * 0.5f, side = x - w * 0.5f, dh = BlockLook.HomeDoorH + BlockLook.HomeSill;
        var body = new StaticBody3D { Name = "House" }; h.Frame.AddChild(body);
        CollisionShape3D Add(Vector3 size, Vector3 mid) { var c = new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Position = mid }; body.AddChild(c); return c; }
        Add(new(HouseX, h.First, t), new(0f, h.First * 0.5f, -z + t * 0.5f));
        foreach (float k in new[] { -1f, 1f }) { Add(new(t, h.First, HouseZ), new(k * (x - t * 0.5f), h.First * 0.5f, 0f)); Add(new(side, h.First, t), new(k * (w * 0.5f + side * 0.5f), h.First * 0.5f, z - t * 0.5f)); }
        Add(new(HouseX, tall - h.First, HouseZ), new(0f, (tall + h.First) * 0.5f, 0f)); Add(new(w, h.First - dh, t), new(0f, (dh + h.First) * 0.5f, z - t * 0.5f));
        h.Bar = Add(new(w, dh, 0.16f), new(0f, dh * 0.5f, z - 0.06f));
        h.Leaf = new Node3D { Name = "Leaf" }; h.Frame.AddChild(h.Leaf); h.Leaf.Position = new Vector3(-w * 0.5f, BlockLook.HomeSill, z - 0.03f);
        var m = new Mason(3); BlockLook.DoorLeaf(m, style); m.Build(h.Leaf, range); return h;
    }

    void Furnish(PlotNode n) { if (n.Who.Length > 0) Furnish(n.Home, Style, Data.Person(n.Who).Look, n.Fitted, 40 + n.Who.Length * 7 + Data.Plots.IndexOf(n.Def)); }
    /// <summary>The room behind the door, once.</summary>
    public static void Furnish(Home h, BlockLook.Style style, string look, bool fitted, int seed)
    {
        if (h.Room != null) return;
        h.Room = new Node3D { Name = "Room" }; h.Frame.AddChild(h.Room);
        var m = new Mason(seed); var bumps = BlockLook.Room(m, style, look, fitted, h.First); m.Build(h.Room, 60f);
        foreach (var (at, size) in bumps) Solid(h.Room, size, at);
        h.Lamp = new OmniLight3D { Name = "HomeLamp", LightColor = new Color(style.Light), LightEnergy = 1.5f, OmniRange = 7.5f, ShadowEnabled = false };
        h.Room.AddChild(h.Lamp); h.Lamp.Position = new Vector3(0.2f, 2f, 0.5f);
    }

    /// <summary>One step of a door: toward open or shut. The room is drawn only while it is not quite shut.</summary>
    public static void SwingDoor(Home h, bool open, float d)
    {
        float want = open ? 1f : 0f; if (h.Swing == want) return;
        h.Swing = Mathf.MoveToward(h.Swing, want, d / Constants.HomeDoorSeconds); h.Leaf.Rotation = new Vector3(0f, Mathf.SmoothStep(0f, 1f, h.Swing) * 1.75f, 0f);
        h.Bar.Disabled = h.Open; if (h.Room != null) h.Room.Visible = h.Swing > 0f;
    }

    public static bool Within(Home h, Vector3 global) { var l = h.Frame.ToLocal(global); return Mathf.Abs(l.X) < HouseX * 0.5f - 0.2f && Mathf.Abs(l.Z) < HouseZ * 0.5f - 0.2f && l.Y > -1f && l.Y < h.First; }
    /// <summary>The plot whose room this place is in, or null.</summary>
    public PlotNode HomeAt(Vector3 global) => Plots.FirstOrDefault(n => n.Home != null && Within(n.Home, global));
    bool Awake(PlotNode n) => n.Who.Length > 0 && People.FirstOrDefault(p => p.Def.Id == n.Who) is { Where: "home" };

    void HomesTick(float d, Vector3 me, bool near)
    {
        foreach (var n in Plots)
        {
            if (n.Home is not { } h) continue;
            var door = ToGlobal(DoorStep(n)); bool inside = near && Within(h, me);
            bool open = inside || Awake(n) && (near && Flat(door, me) < Constants.HomeDoorReach || People.Any(p => p.Body is { Visible: true } && p.Where == "home" && Flat(door, ToGlobal(p.Pos)) < Constants.HomeDoorPerson));
            if (open) Furnish(n);
            SwingDoor(h, open, d);
        }
    }

    // ---- where people go
    Vector3 DoorStep(PlotNode n) => new(n.Def.X, Ground, n.Def.Z + n.Face * HouseZ * 0.5f);
    Vector3 InHome(PlotNode n, float x, float z) => new(n.Def.X + n.Face * x, Ground, n.Def.Z + n.Face * z);
    Vector3 SeatOf(PlotNode n) => InHome(n, BlockLook.HomeSeat.X, BlockLook.HomeSeat.Z);
    bool InRoom(PlotNode n, Vector3 local) => n.Home != null && Mathf.Abs(local.X - n.Def.X) < HouseX * 0.5f && Mathf.Abs(local.Z - n.Def.Z) < HouseZ * 0.5f;
    static bool Evening => CityClock.Hour is >= Constants.HomeEveningHour or < Constants.HomeMorningHour;
    PlotNode HomeOf(Person p) => Plots.FirstOrDefault(n => n.Home != null && n.Def.Id == CityWorks.PlotFor(Data.Id, p.Def.Id) && n.Who == p.Def.Id);
    /// <summary>In their own room, or on its threshold.</summary>
    public bool AtHome(Person p) => HomeOf(p) is { } n && Mathf.Abs(p.Pos.X - n.Def.X) < HouseX * 0.5f && Mathf.Abs(p.Pos.Z - n.Def.Z) < HouseZ * 0.5f + 0.6f;
    static bool OnNightBeat(Person p) => DistrictPosts.Opened(p.Def.Id) && DistrictPosts.Of(p.Def.Id)?.Kind == "beat";

    /// <summary>Set out for a place, through the doors in between and round the table.</summary>
    void Send(Person p, Vector3 to)
    {
        p.Way.Clear();
        foreach (var n in Plots)
        {
            bool from = InRoom(n, p.Pos), into = InRoom(n, to); if (from == into) continue;
            if (from) { var rest = p.Way.ToArray(); p.Way.Clear(); p.Way.Enqueue(InHome(n, -0.25f, -0.95f)); p.Way.Enqueue(InHome(n, 0f, 3.2f)); p.Way.Enqueue(InHome(n, 0f, 6.3f)); foreach (var r in rest) p.Way.Enqueue(r); }
            else { p.Way.Enqueue(InHome(n, 0f, 6.3f)); p.Way.Enqueue(InHome(n, 0f, 3.2f)); p.Way.Enqueue(InHome(n, -0.25f, -0.95f)); }
        }
        p.Way.Enqueue(to); p.Goal = p.Way.Dequeue();
    }

    // ---- out with a friend
    bool InSight(Person p) => Kit.Level.Player is { } me && IsInstanceValid(me) && (Flat(ToGlobal(Vector3.Zero), me.GlobalPosition) < Data.Length || Flat(EndAt(-1), me.GlobalPosition) < Constants.LaneFolkSee || Flat(EndAt(1), me.GlobalPosition) < Constants.LaneFolkSee);
    /// <summary>An end of the street (-1 or 1), where whoever goes out steps off it.</summary>
    public Vector3 EndAt(int end) => ToGlobal(new Vector3(end * (Data.Length * 0.5f + 1f), Ground, Side - 2.6f));
    Vector3 MouthOf(Person p) => new((p.End != 0 ? p.End : p.Pos.X < 0f ? -1f : 1f) * (Data.Length * 0.5f + 1f), Ground, Side - 2.6f);
    /// <summary>Somebody with company elsewhere leaves by the street's mouth if anyone is there to see it, and is simply gone if nobody is.</summary>
    bool GoesOut(Person p, string was)
    {
        bool day = Kit.Lanes?.DayWants(p.Def.Id) == true, bench = SideStreets.BlockOut(p.Def.Id); if (day) p.End = SideStreets.EndOf(Data.Id); else if (bench) p.End = 0;   // 12/31: on their walk of the day (SideStreetsBlockDay.cs)
        if (!day && !bench || was != "out" && HomeOf(p) is { } n && Kit.Level.Player is { } me && Within(n.Home, me.GlobalPosition)) { p.Leaving = false; return false; }
        if (was == "out") return true;
        if (was != "home" || !InSight(p) || p.Body is not { Visible: true }) { p.Leaving = false; return true; }
        if (!p.Leaving) { p.Leaving = true; p.Exit = MouthOf(p); Send(p, p.Exit); p.Pause = 60f; p.Stop = 1; }
        if ((p.Pos - p.Exit).Length() >= 0.3f) return false;
        p.Leaving = false; if (day) Kit.Lanes.SetOff(p.Def.Id); return true;
    }

    // ---- the table
    string AteKey(string who) => $"works.block.{Data.Id}.ate.{who}";
    /// <summary>The home whose table is in reach, or null.</summary>
    PlotNode TableNear(Vector3 me) => HomeAt(me) is { } n && Flat(n.Home.Frame.ToGlobal(BlockLook.HomeTable), me) < Constants.HomeTableReach ? n : null;
    bool Seated(PlotNode n) => People.FirstOrDefault(p => p.Def.Id == n.Who) is { Where: "home" } p && InRoom(n, p.Pos) && (p.Pos - SeatOf(n)).Length() < 0.8f;
    public bool CanEat(PlotNode n) => Seated(n) && WorldState.GetInt(AteKey(n.Who), 0) != CityClock.Day;
    string TablePrompt(PlotNode n) => CanEat(n) ? $"{Keys.Bracket(InputActions.Use)}  Eat with {Data.Person(n.Who).Name}" : "";

    bool Eat(PlotNode n)
    {
        if (!CanEat(n) || Kit.Level.Player is not { } pl || pl.InCombat) return false;
        WorldState.Set(AteKey(n.Who), CityClock.Day); pl.Health.Heal(9999f); CityClock.Advance(Constants.HomeMealMinutes);
        string line = CityWorks.BlockLineOf(Data.Id, n.Who); Post(line.Length > 0 ? $"{Data.Person(n.Who).Name}: {line}" : $"You eat at {Data.Person(n.Who).Name}'s table."); return true;
    }
}
