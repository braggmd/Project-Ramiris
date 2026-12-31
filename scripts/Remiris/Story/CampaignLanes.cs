using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;

namespace Remiris.Story;

/// <summary>12/31 [DRAFT - Claude]: two short pieces between the talks of Chapters 1 and 2, on ground the talks already name.
/// After ch1_saw ("Start with whoever sells that kind of smoke"): the chandlers' porter (Levels/PorterLane.cs). Kept: ch1.porter.followed /
/// .taken / .spotted / .lost; the lamp-yard (enc_1_08) reads them. After ch2_tally_ida ("we'll have to be lucky about the fifth"): the cart
/// on the fifth street (Levels/FifthCart.cs). Kept: ch2.cart.stopped / .reached / .quiet / .burnt; the Second Cascade reads "stopped".</summary>
public partial class Campaign
{
    public const string PorterTalk = "ch1_saw", CartTalk = "ch2_tally_ida", PorterFlag = "ch1.porter.", CartFlag = "ch2.cart.";
    public PorterLane Lane { get; private set; }
    public FifthCart Fifth { get; private set; }

    async Task PorterTail(int g)
    {
        if (StoryFlags.All.Any(f => f.StartsWith(PorterFlag))) return;
        await StreetPiece(g, "porter lane", -10200f, StoryDraft.PorterGoal, PorterLane.StartAt, at => Lane = PorterLane.Raise(_root, at, _kid), () => Lane.Begin());
        if (Alive(g) && Lane != null) { StoryFlags.Set(PorterFlag + Lane.Outcome.ToString().ToLowerInvariant()); GD.Print($"[porter] {Lane.Outcome} at lamp {Lane.Lamp_} hp={_kid.Health.Current:0} t={Lane.Seconds:0}s"); }
        await LeaveStreet(g, "porter lane", Lane); Lane = null;
    }

    async Task CartRun(int g)
    {
        if (StoryFlags.Has(CartFlag + "stopped") || StoryFlags.Has(CartFlag + "reached")) return;
        int more = StoryFlags.Has("ch2.carts.taken") ? 1 : StoryFlags.Has("ch2.carts.spoiled") ? -1 : 0;
        await StreetPiece(g, "fifth street", -10800f, StoryDraft.CartGoal, FifthCart.StartAt, at => Fifth = FifthCart.Raise(_root, at, _kid, more), () => Fifth.Begin());
        if (Alive(g) && Fifth != null)
        {
            var f = Fifth; StoryFlags.Set(CartFlag + (f.Outcome == FifthCart.End.Stopped ? "stopped" : "reached")); if (f.Burnt) StoryFlags.Set(CartFlag + "burnt"); if (!f.Alarm) StoryFlags.Set(CartFlag + "quiet");
            GD.Print($"[cart] {f.Outcome} pin={f.Pinned} burnt={f.Burnt} alarm={f.Alarm} at={f.CartAlong:0}/{FifthCart.GrateAt:0} hp={_kid.Health.Current:0} t={f.Seconds:0}s");
        }
        await LeaveStreet(g, "fifth street", Fifth); Fifth = null;
    }

    Vector3 _streetHome; float _streetYaw;
    /// <summary>One street piece, played until it is won; a player who falls starts it again.</summary>
    async Task StreetPiece(int g, string name, float z, string goal, Vector3 start, Func<Vector3, BackStreet> raise, Action begin)
    {
        var home = _streetHome = _kid.GlobalPosition; float yaw = _streetYaw = _kid.Rotation.Y; BackStreet r = null;
        while (Alive(g))
        {
            if (r != null && IsInstanceValid(r)) { r.GetParent()?.RemoveChild(r); r.QueueFree(); } ClearEnemies();
            await CoverForBuild(g, name); if (!Alive(g)) return;
            FreeWaiter(); ClearMarkers();
            r = raise(Center + WorldHome.Lift + new Vector3(0f, 60f, z));
            r.Tell = Say; r.Prompt = line => { if (Ui != null) Ui.Prompt = line; };
            r.SpawnFoe = (def, where, tag) => { var e = EnemyAI.Spawn(_root, def, where, 0f, null, tag); Enemies.Add(e); HookThrallHits(e, def); return e; };
            await Frame(); await Frame(); if (!Alive(g)) return;
            _kid.RespawnAt(r.W(start + Vector3.Up * 0.05f), 0f); _kid.SetReturnPoint(home, yaw); _kid.Health.Heal(_kid.Health.MaxHealth);
            for (int i = 0; i < 12 && Alive(g); i++) await Frame(); if (!Alive(g)) return;   // the city's own sky is put away first
            Remiris.Story.RoadLight.Raise(r, name.Replace(' ', '_')); Remiris.Art.Mason.Hour(19f);   // the shops are shutting, whatever the city's clock says
            StoryAwareness.NewFight(_kid); Fighting = true; _died = false; HuntAll = false; begin();
            Remiris.UI.LoadVeil.LiftWhenSettled(name);
            while (Alive(g) && !_died && IsInstanceValid(r) && !r.Won) { if (_skip) { _skip = false; r.DebugSettle(); break; } Objective = goal; await Frame(); }
            Fighting = false; if (!Alive(g) || !IsInstanceValid(r) || r.Won) break;
            await StoneWait(g); if (!Alive(g)) return;
            DefeatRules.NewFight(); Restarts++; _died = false;
        }
        for (float t = 0f; Alive(g) && t < Shared.Constants.StreetAfter && !_skip; t += (float)GetProcessDeltaTime()) await Frame();   // time to read how it ended
    }
    async Task LeaveStreet(int g, string name, BackStreet r)
    {
        ClearEnemies(); if (Alive(g)) await CoverForBuild(g, name);
        if (Alive(g)) { _kid.RespawnAt(_streetHome + Vector3.Up * 0.05f, _streetYaw); _kid.SetReturnPoint(_streetHome + Vector3.Up * 0.05f, _streetYaw); }
        if (r != null && IsInstanceValid(r)) { r.GetParent()?.RemoveChild(r); r.QueueFree(); } Remiris.Art.Mason.Hour(Remiris.World.CityClock.Hour);
        Remiris.UI.LoadVeil.LiftWhenSettled(name); await Frame();
    }
}
