using System;
using System.Linq;
using Godot;
using Remiris.Player;
using Remiris.Story;
using Remiris.World;

namespace Remiris.City;

/// <summary>v9.0 M4 city life: puts one district's life in a scene: its people (DistrictLife), how scared the
/// street is (CrowdAlarm) and the written street events (EventDealer). It reads the game thread's CityClock and Weather
/// and does not tick them. On by default since the city was switched on (12/10, CitySwitch; `--no-city` turns it off,
/// `--city-life` forces it on), wherever the campaign's living world is on (the campaign calls AttachIfEnabled) and in the
/// open world's Lucendra (RegionKitCity). `--city-debug` also shows a line of state at the top left.
/// Until districts stream in, the plaza stands in for the Lumen Ring.</summary>
public partial class CityLife : Node
{
    public static bool Enabled => OS.GetCmdlineUserArgs().Contains("--city-life") || ForceOn || CitySwitch.On;
    public static bool ForceOn;
    public static bool DebugText => OS.GetCmdlineUserArgs().Contains("--city-debug");
    public static CityLife Instance { get; private set; }

    public DistrictLife District { get; private set; }
    public CrowdAlarm Alarm { get; private set; }
    public EventDealer Dealer { get; private set; }
    public PlayerController Player { get; private set; }
    Label _debug;

    /// <summary>The act now, from the campaign chapter ("2.1" is Act 2, "lockdown" Act 1, the Festival prologue 0).
    /// Without a campaign: the world value "act", else 1.</summary>
    public static Func<int> ActNow = DefaultAct;
    public static int DefaultAct()
    {
        var c = Campaign.Instance;
        string ch = c != null && GodotObject.IsInstanceValid(c) ? c.Chapter : "";
        if (ch == "lockdown") return 1;
        if (ch == "end") return 6;
        if (ch.Length > 0 && char.IsDigit(ch[0])) return ch[0] - '0';
        return WorldState.GetInt("act", 1);
    }

    /// <summary>A campaign fight is on: any of its foes still standing.</summary>
    public static bool FoesUp()
    {
        var c = Campaign.Instance;
        return c != null && GodotObject.IsInstanceValid(c) && c.Enemies.Any(e => GodotObject.IsInstanceValid(e) && e.Health != null && !e.Health.IsDead);
    }

    /// <summary>True while the screen is split in two (the co-op session sets this; solo it stays false).</summary>
    public static Func<bool> SplitView = () => false;
    /// <summary>Running on a Steam Deck: the SteamDeck environment variable, or a 1280 x 800 screen. Tests may force it.</summary>
    public static bool? DeckOverride;
    public static bool OnDeck => DeckOverride ?? (OS.GetEnvironment("SteamDeck") == "1" || DisplayServer.ScreenGetSize() == new Vector2I(1280, 800));
    /// <summary>How much of the crowd the platform and the split allow (performance budget v1).</summary>
    public static float CrowdCut()
    {
        bool split = SplitView();
        return OnDeck ? (split ? CityTuning.CityDeckSplitCrowd : CityTuning.CityDeckCrowd) : (split ? CityTuning.CitySplitCrowd : 1f);
    }

    public static string PartName(DayPart p) => p switch { DayPart.Dawn => "dawn", DayPart.Day => "day", DayPart.Dusk => "dusk", _ => "night" };

    public static CityLife AttachIfEnabled(Node root, PlayerController player, Vector3 center, string district = "lumen_ring", Func<bool> busy = null)
        => Enabled ? Attach(root, player, center, district, busy) : null;

    public static CityLife Attach(Node root, PlayerController player, Vector3 center, string district = "lumen_ring", Func<bool> busy = null)
    {
        if (Instance != null && GodotObject.IsInstanceValid(Instance)) { Instance.Player = player; return Instance; }
        CityData.Ensure();
        var life = new CityLife { Name = "CityLife", Player = player };
        root.AddChild(life);
        life.Alarm = new CrowdAlarm { Name = "CrowdAlarm", Center = center };
        life.AddChild(life.Alarm);
        life.District = DistrictLife.Make(district, center);
        life.District.Alarm = life.Alarm;
        life.District.Near = () => life.Player;
        life.AddChild(life.District);
        life.Dealer = new EventDealer { Name = "EventDealer", Place = district };
        life.Dealer.Busy = busy ?? (() => FoesUp() || (Campaign.Instance is { } c && GodotObject.IsInstanceValid(c) && c.Talking));
        life.Dealer.Play = e => life.Player?.Post($"Something is happening nearby ({e.Id.Replace("ev_", "").Replace('_', ' ')}).");
        life.AddChild(life.Dealer);
        return life;
    }

    /// <summary>12/10 city switched on: the player walked into another district; its people take over the street.</summary>
    public void MoveTo(string district, Vector3 center)
    {
        if (District != null && District.DistrictId == district) return;
        if (District != null && IsInstanceValid(District)) { RemoveChild(District); District.QueueFree(); }
        District = DistrictLife.Make(district, center);
        District.Alarm = Alarm;
        District.Near = () => Player;
        AddChild(District);
        if (Alarm != null) Alarm.Center = center;
        if (Dealer != null) Dealer.Place = district;
    }

    public override void _EnterTree() => Instance = this;
    public override void _ExitTree() { if (Instance == this) Instance = null; }

    public override void _Ready()
    {
        if (!DebugText) return;
        var layer = new CanvasLayer { Layer = 61, Name = "CityDebug" };
        AddChild(layer);
        _debug = new Label { Position = new Vector2(16, 140) };
        _debug.AddThemeFontSizeOverride("font_size", 14);
        _debug.AddThemeColorOverride("font_outline_color", Colors.Black);
        _debug.AddThemeConstantOverride("outline_size", 6);
        layer.AddChild(_debug);
    }

    public string Status()
    {
        int act = ActNow();
        return $"CITY {District?.DistrictId}  {CityClock.Label} {PartName(CityClock.Part)}  {CityCalendar.Label(District?.DistrictId ?? "", act)}  act {act}\n" +
               $"alarm {Alarm?.LevelName} ({Alarm?.LastTrigger})  regulars out {District?.RegularsOut}/{District?.Regulars.Count}  passers {District?.PassersOut}/{District?.PassersWanted}  " +
               $"events dealt {Dealer?.DealtCount} next in {Mathf.Max(0f, (Dealer?.NextGap ?? 0f) - (Dealer?.SinceDeal ?? 0f)):0}s ({Dealer?.Why})";
    }

    public override void _Process(double delta)
    {
        float d = (float)delta;
        var at = Player != null && IsInstanceValid(Player) ? Player.GlobalPosition : District?.Center ?? Vector3.Zero;
        Alarm?.Tick(d, at);
        District?.Step(d, ActNow());
        if (_debug != null) _debug.Text = Status();
    }
}
