using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.City;
using Remiris.Player;

namespace Remiris.Levels;

/// <summary>Plan phase 2, job 12 (12/10): Lucendra switched on in the open world (CitySwitch; `--no-city` = off).
/// - Crowds: the city life (CityLife: passers-by, the crowd alarm, street events) runs in the district the player stands
///   in, and moves with them (the nearest district centre inside the wall, with a little give so a border isn't a flicker).
/// - Street moments: the pacing director's Streets mode (StreetDirector) acts out its nudges among the people here.
/// - Shops: a district's stall, bakery and tavern doors open the merchant's counter (MerchantPage for that district);
///   its forge opens the Smith (SmithPage).
/// - The Warrenrow rooftop run stands in Warrenrow, on a lane the district's houses leave clear.
/// Fights and talks hold the street events back (busy).</summary>
public partial class RegionKit
{
    public CityLife CityLifeNow { get; private set; }
    public RooftopRun CityRun { get; private set; }
    public string CityDistrictNow { get; private set; } = "";
    public Remiris.UI.SmithPage CitySmith { get; private set; }
    public string LastShop { get; private set; } = "";
    bool _cityOn;
    float _cityT;

    /// <summary>Turns the city on (idempotent). Called from Tick once the player is in; tests call it with CitySwitch quiet.</summary>
    public void CityOn()
    {
        if (_cityOn || CityRadius <= 0f || P == null || !IsInstanceValid(P)) return;
        _cityOn = true;
        string d = CityDistrictOf(P.GlobalPosition, "lumen_ring");
        CityDistrictNow = d;
        CityLifeNow = CityLife.Attach(this, P, CityDistricts[d], d, CityBusy);
        if (CityLifeNow?.Dealer != null) CityLifeNow.Dealer.Play = StreetMoment;
        Remiris.Story.StreetDirector.Attach(this, P, CityBusy);
        ShopOpened += OpenShop;
        PlaceRooftopRun();
    }

    // ---- dialogue round 9 (12/13): street events as playable moments. The dealer used to post "Something is happening
    // nearby" and nothing played the written talk; now its first speaker steps into the street a few paces ahead of the
    // player and walking up plays the event. The moment goes when it has been heard, when the player walks away
    // (StreetMomentReach) or after StreetMomentSeconds.
    public Spot StreetMomentSpot { get; private set; }
    public string StreetMomentHeard { get; private set; } = "";
    float _momentAge;
    public static float StreetMomentReach = 60f, StreetMomentSeconds = 180f, StreetMomentAhead = 4f;   // PROTOTYPE

    public void StreetMoment(CityData.StreetEvent e)
    {
        if (e == null || P == null || !IsInstanceValid(P)) return;
        var t = Remiris.Story.Dialogue.Load(e.Talk, new List<string>());
        if (t == null) { P.Post($"Something is happening nearby ({e.Id.Replace("ev_", "").Replace('_', ' ')})."); return; }
        ClearStreetMoment();
        var fwd = -P.GlobalBasis.Z with { Y = 0f };
        if (fwd.LengthSquared() < 0.01f) fwd = Vector3.Forward;
        var at = P.GlobalPosition + fwd.Normalized() * StreetMomentAhead;
        string who = t.Nodes.Values.Select(n => n.Who).FirstOrDefault(w => w.Length > 0 && w != "Narration") ?? "";
        var spot = new Spot { Id = "street_" + e.Id, Talk = e.Talk, Speaker = who, At = at, Open = () => true };
        spot.Body = Block("StreetMoment_" + e.Id, at, new Vector3(0.6f, 1.8f, 0.6f), QuestSpeakerMat, false);
        Talker(spot.Body, who, CityDistrictNow ?? "", "street_" + e.Id);
        Spots.Add(spot);
        StreetMomentSpot = spot; _momentAge = 0f;
        P.Post(who.Length > 0 ? $"{who} is trying to get your attention." : "Something is happening nearby.");
    }

    void ClearStreetMoment()
    {
        if (StreetMomentSpot == null) return;
        if (StreetMomentSpot.Done) StreetMomentHeard = StreetMomentSpot.Talk;
        if (StreetMomentSpot.Body != null && IsInstanceValid(StreetMomentSpot.Body)) StreetMomentSpot.Body.QueueFree();
        Spots.Remove(StreetMomentSpot);
        StreetMomentSpot = null;
    }

    void StreetMomentTick(float d)
    {
        if (StreetMomentSpot == null || Talk.Running) return;
        _momentAge += d;
        bool far = P != null && IsInstanceValid(P) && (P.GlobalPosition with { Y = 0f }).DistanceTo(StreetMomentSpot.At with { Y = 0f }) > StreetMomentReach;
        if (StreetMomentSpot.Done || far || _momentAge > StreetMomentSeconds) ClearStreetMoment();
    }

    bool CityBusy() => Remiris.AI.PacingDirector.Fight.Enabled && Remiris.AI.PacingDirector.Fight.Now is not (Remiris.AI.PacingDirector.Fight.Phase.Calm or Remiris.AI.PacingDirector.Fight.Phase.Relax)
        || Remiris.Story.Campaign.Instance is { } c && IsInstanceValid(c) && c.Talking;

    /// <summary>The district whose centre is nearest (flat), inside the city wall; <paramref name="outside"/> beyond it.</summary>
    public string CityDistrictOf(Vector3 at, string outside = "")
    {
        if (CityRadius <= 0f || (at with { Y = 0f }).DistanceTo(CityCentre with { Y = 0f }) > CityRadius) return outside;
        return CityDistricts.OrderBy(kv => (kv.Value with { Y = 0f }).DistanceTo(at with { Y = 0f })).First().Key;
    }

    void CityTick(float d)
    {
        if (!CitySwitch.On && !_cityOn) return;
        if (!_cityOn) { CityOn(); return; }
        StreetMomentTick(d);
        _cityT += d;
        if (_cityT < 1f) return;
        _cityT = 0f;
        if (CityLifeNow == null || !IsInstanceValid(CityLifeNow) || P == null) return;
        string d2 = CityDistrictOf(P.GlobalPosition, CityDistrictNow);
        if (d2 == CityDistrictNow) return;
        // a little give: stay with the old district until the new centre is clearly nearer
        var me = P.GlobalPosition with { Y = 0f };
        float now = (CityDistricts[CityDistrictNow] with { Y = 0f }).DistanceTo(me), next = (CityDistricts[d2] with { Y = 0f }).DistanceTo(me);
        if (next > now - Remiris.Shared.Constants.CityDistrictGive) return;
        CityDistrictNow = d2;
        CityLifeNow.MoveTo(d2, CityDistricts[d2]);
    }

    /// <summary>A shop door was used: the counter for that district, or the Smith at a forge. Tests call it.</summary>
    public void OpenShop(string district, string kind)
    {
        if (P == null || !IsInstanceValid(P)) return;
        LastShop = district + "/" + kind;
        if (kind == "forge")
        {
            if (CitySmith == null || !IsInstanceValid(CitySmith)) { CitySmith = new Remiris.UI.SmithPage { Name = "CitySmith" }; AddChild(CitySmith); }
            CitySmith.Open(P);
            return;
        }
        P.PauseUi?.MerchantUi?.Open(P, district);
    }

    /// <summary>The Warrenrow roofs run: on the first heading out from the district centre whose 12 x 84 m lane no house
    /// or landmark crosses (every 15 degrees); the course runs along that heading.</summary>
    void PlaceRooftopRun()
    {
        if (!CityDistricts.TryGetValue("warrenrow", out var wc)) return;
        var def = RooftopRun.Load().FirstOrDefault(r => r.Id == "warrenrow_roofs");
        if (def == null) return;
        var blocks = GetChildren().OfType<CsgBox3D>().Where(b => b.Name.ToString().StartsWith("CityHouse_warrenrow") || b.Name.ToString().StartsWith("Landmark_warrenrow") || b.Name.ToString().StartsWith("DistrictLandmark_warrenrow")).ToList();
        float len = (def.Roofs.Count > 0 ? def.Roofs.Max(r => r[3]) : 70f) + 12f;
        for (int k = 0; k < 24; k++)
        {
            float a = Mathf.DegToRad(k * 15f);
            var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            var start = wc + dir * 8f;
            if ((start + dir * len - CityCentre).Length() > CityRadius - 6f) continue;
            if (blocks.Any(b => LaneHits(b, start, dir, len, 7f))) continue;
            CityRun = RooftopRun.Spawn(this, def.Id, start - def.At, P);
            if (CityRun == null) return;
            CityRun.GlobalPosition = start;
            CityRun.Rotation = new Vector3(0f, a, 0f);
            foreach (var b in CityRun.GetChildren().OfType<CsgBox3D>().Where(b => b.Name.ToString().StartsWith("Roof")).ToList())
            {   // 12/31: a row of workshops, where plain boxes stood in the middle of Warrenrow
                var look = new Node3D { Name = b.Name + "_Look" }; Remiris.Art.ProxyArt.Mark(look); CityRun.AddChild(look); look.Position = b.Position + Vector3.Down * b.Size.Y * 0.5f;
                var m = new Remiris.Art.Mason(41 + b.GetIndex()); Remiris.Art.BlockLook.RoofShed(m, Remiris.Art.BlockLook.Of("warrenrow"), b.Size); m.Build(look, 450f); b.Layers = 0;
            }
            Sign(def.Name, start + Vector3.Up * 6f, 0.6f);
            return;
        }
        GD.PushWarning("[city] no clear lane for the Warrenrow rooftop run");
    }

    static bool LaneHits(CsgBox3D b, Vector3 start, Vector3 dir, float len, float halfWidth)
    {
        var right = new Vector3(dir.Z, 0f, -dir.X);
        var c = b.GlobalPosition - start;
        float along = c.Dot(dir), across = c.Dot(right);
        float r = new Vector2(b.Size.X, b.Size.Z).Length() * 0.5f;
        return along > -r && along < len + r && Mathf.Abs(across) < halfWidth + r;
    }
}
