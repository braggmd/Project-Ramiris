using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Coop;
using Remiris.Core;
using Remiris.Items;
using Remiris.Shared;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>v9 co-op Trade (OPTION, coordinator 12/04): asking from the Signals wheel, the window per seat, offers by
/// buttons, the Ready rule, the swap, what is locked, the all-or-nothing rule, what ends it, seat 2's purse. Tag: cooptrade.</summary>
public partial class CoreLoopTest
{
    async Task CoopTradeTests()
    {
        if (P == null) return;
        ReleaseAll();
        CoopInteract.Load();
        const string tag = "cooptrade";
        var home = new Vector3(-40f, 0.05f, 52f);
        await Place(home, 0f, 10);
        const string save = "user://test_coop/guest_trade.json";
        if (FileAccess.FileExists(save)) DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(save));
        var session = CoopSession.Make(P);
        session.GuestSavePath = save;
        AddChild(session);
        session.JoinNow();
        await Frames(5);
        var p2 = session.P2; var ci = session.Interact; var tr = ci.Trade; var rig = session.Rig;
        P.Inventory.LoadDefault(); p2.Inventory.LoadDefault();
        int purse0 = Purse.Marks;
        Purse.Earn(100, "test");
        CoopPurse.Guest.Marks = 30;
        var near1 = home + new Vector3(2f, 0f, 0f);
        await PlaceBoth(home, near1, home + new Vector3(1f, 0f, -6f));
        await Frames(3);
        async Task Tap(int seat, string action, int hold = 3) { Input.ActionPress(CoopInput.Act(seat, action), 1f); await Frames(hold); Input.ActionRelease(CoopInput.Act(seat, action)); await Frames(2); }

        // 1. Trade is on the Signals wheel; asked from too far it says so; within reach the partner's Use opens both windows
        var calls = CoopInteract.Pages["calls"];
        bool onWheel = calls.Any(c => c.Id == "trade" && c.Ask.Length > 0) && ci.Usable(0, CoopInteract.Find("trade"));
        await PlaceBoth(home, home + new Vector3(8f, 0f, 0f), home + new Vector3(1f, 0f, -6f));
        ci.Choose(0, "trade");
        await Frames(3);
        bool farSaid = ci.OfferOf(0) == "trade" && ci.LineOf(0).Contains(CoopInteract.U("partner_far", "?"));
        await PlaceBoth(home, near1, home + new Vector3(1f, 0f, -6f));
        ci.Choose(0, "trade");
        await Frames(3);
        bool prompt = ci.LineOf(0).Contains("(Use)");
        await Tap(1, InputActions.Use);
        await Frames(3);
        bool open = tr.Active && tr.Shown(0) && tr.Shown(1) && P.CoopTradeOpen && p2.CoopTradeOpen && ci.OfferOf(0) == "";
        Check(onWheel && farSaid && prompt && open,
            "cooptrade Trade is a call on the Signals wheel; asked from too far it says so; within reach the ask shows \"Trade (Use)\" for the partner, and their Use opens a trade window for each player",
            $"onWheel={onWheel} far={farSaid} prompt={prompt} open={open} line='{ci.LineOf(0).Replace("\n", " / ")}'", tag);

        // 2. the body stands; the stick walks the list; Use adds one, Dodge takes one back; the marks row moves by the step
        var at2 = p2.GlobalPosition;
        var rows2 = tr.Rows(1);
        int bandRow = rows2.FindIndex(r => r.Item != null && !r.Locked && r.Item.Def.Category == ItemCategory.Consumable && r.Item.Count >= 2);
        if (bandRow < 0)
        {   // the default kit's consumables come one at a time: give player 2 a stack of three
            p2.Inventory.TryAdd(ItemDatabase.Create(ItemDatabase.FieldBandage, 3));
            rows2 = tr.Rows(1);
            bandRow = rows2.FindIndex(r => r.Item != null && !r.Locked && r.Item.Def.Category == ItemCategory.Consumable && r.Item.Count >= 2);
        }
        for (int i = 0; i < bandRow; i++) await Tap(1, InputActions.MoveBack);
        bool still = p2.GlobalPosition.DistanceTo(at2) < 0.05f;
        var band = rows2[bandRow].Item;
        int bandHave = band.Count;
        await Tap(1, InputActions.Use); await Tap(1, InputActions.Use); await Tap(1, InputActions.Dodge);
        int gave = tr.Of(1).Give.TryGetValue(band, out var g) ? g : 0;
        await Tap(0, InputActions.Use); await Tap(0, InputActions.Use);
        int marks0 = tr.Of(0).Marks;
        Check(still && tr.Of(1).Cursor == bandRow && gave == 1 && marks0 == 2 * CoopTuning.TradeMarksStep && !P.Inventory.Items.Any(p => p.Item == band),
            $"cooptrade while trading the body stands; Down walks the list; Use adds one, Dodge takes one back; on the marks row each press is {CoopTuning.TradeMarksStep} marks",
            $"still={still} cursor={tr.Of(1).Cursor}/{bandRow} gave={gave} of {bandHave} {band.Def.Id} marks={marks0}", tag);

        // 3. Ready: any change to either offer clears both
        await Tap(0, InputActions.Jump); await Tap(1, InputActions.Jump);
        bool bothReady = tr.Of(0).Ready && tr.Of(1).Ready;
        await Frames(10);
        tr.OfferMarks(0, -CoopTuning.TradeMarksStep);
        bool cleared = !tr.Of(0).Ready && !tr.Of(1).Ready && tr.SealT == 0f && tr.Of(0).Note.Length > 0;
        Check(bothReady && cleared && tr.Active,
            "cooptrade Jump says Ready; when either offer changes after that, both Ready marks clear and both are told to check again",
            $"bothReady={bothReady} cleared={cleared} note='{tr.Of(0).Note}'", tag);

        // 4. both ready for the seal time: the swap happens at once (a part stack splits off), the windows close, both nod
        int p1BandBefore = P.Inventory.CountOf(band.Def.Id), p2BandBefore = p2.Inventory.CountOf(band.Def.Id);
        int m0 = CoopPurse.Marks(0), m1 = CoopPurse.Marks(1), offerMarks = tr.Of(0).Marks;
        tr.SetReady(0, true); tr.SetReady(1, true);
        await Frames((int)(CoopTuning.TradeSealTime * 60f) + 6);
        bool swapped = !tr.Active && tr.Trades == 1 && P.Inventory.CountOf(band.Def.Id) == p1BandBefore + 1 && p2.Inventory.CountOf(band.Def.Id) == p2BandBefore - 1
                       && CoopPurse.Marks(0) == m0 - offerMarks && CoopPurse.Marks(1) == m1 + offerMarks && !P.CoopTradeOpen && !p2.CoopTradeOpen
                       && ci.EmoteOf(0) == "nod" && ci.EmoteOf(1) == "nod";
        Check(swapped, $"cooptrade both Ready for {CoopTuning.TradeSealTime} s: a consumable and the marks change hands at once (one off a stack of {p2BandBefore}), the windows close and both players nod",
            $"trades={tr.Trades} band p1 {p1BandBefore}->{P.Inventory.CountOf(band.Def.Id)} p2 {p2BandBefore}->{p2.Inventory.CountOf(band.Def.Id)} marks p1 {m0}->{CoopPurse.Marks(0)} p2 {m1}->{CoopPurse.Marks(1)} emote={ci.EmoteOf(0)}/{ci.EmoteOf(1)}", tag);

        // 5. locked: what is in hand, and items marked NoTrade
        await Frames(80);
        ci.Choose(1, "trade"); await Frames(2); ci.Choose(0, "trade"); await Frames(3);
        bool reopened = tr.Active;
        var rows1 = tr.Rows(0);
        var held = rows1.FirstOrDefault(r => r.Item != null && (r.Item == P.Inventory.LeftHand || r.Item == P.Inventory.RightHand));
        bool handLocked = held != null && held.Locked && !tr.Offer(0, held.Item, 1);
        var free = rows1.FirstOrDefault(r => r.Item != null && !r.Locked);
        bool noTrade = false;
        if (free != null)
        {
            free.Item.Def.NoTrade = true;
            noTrade = !tr.Offer(0, free.Item, 1) && tr.Rows(0).Any(r => r.Item == free.Item && r.Locked);
            free.Item.Def.NoTrade = false;
        }
        Check(reopened && handLocked && noTrade,
            "cooptrade what a player holds is listed but locked (put it in the pack first), and an item marked NoTrade can't be offered",
            $"reopened={reopened} hand={held?.Item.Def.Id} locked={handLocked} noTrade={noTrade} ({free?.Item.Def.Id})", tag);

        // 6. all or nothing: no room on the other side puts everything back as it was and says why
        P.Inventory.Clear();
        int filled = 0;
        for (int y = 0; y < P.Inventory.Rows; y++)
            for (int x = 0; x < P.Inventory.Cols; x++)
                if (P.Inventory.TryAdd(ItemDatabase.Create(ItemDatabase.DebrisRock, 1), new Vector2I(x, y))) filled++;
        string Grid(Remiris.Inventory.InventoryComponent inv) => string.Join(";", inv.Items.Select(p => $"{p.Item.Def.Id}@{p.Pos}x{p.Item.Count}"));
        var maul = p2.Inventory.Items.Select(p => p.Item).FirstOrDefault(i => i.Def.Category == ItemCategory.Weapon && CoopTrade.Tradeable(i.Def))
                   ?? p2.Inventory.Items.Select(p => p.Item).First(i => CoopTrade.Tradeable(i.Def) && i.Def.Category != ItemCategory.Consumable);
        string g1 = Grid(P.Inventory), g2 = Grid(p2.Inventory);
        int mm0 = CoopPurse.Marks(0), mm1 = CoopPurse.Marks(1);
        tr.Offer(1, maul, 1); tr.OfferMarks(1, CoopTuning.TradeMarksStep);
        tr.SetReady(0, true); tr.SetReady(1, true);
        await Frames((int)(CoopTuning.TradeSealTime * 60f) + 6);
        bool kept = tr.Active && tr.Trades == 1 && Grid(P.Inventory) == g1 && Grid(p2.Inventory) == g2 && CoopPurse.Marks(0) == mm0 && CoopPurse.Marks(1) == mm1
                    && !tr.Of(0).Ready && tr.LastResult.Contains("P1");
        Check(kept && filled == P.Inventory.Cols * P.Inventory.Rows,
            "cooptrade all or nothing: when player 1's pack has no room for player 2's weapon, nothing changes hands (both packs and purses exactly as before), Ready clears and the window says whose pack is full",
            $"kept={kept} filled={filled} result='{tr.LastResult}'", tag);

        // 7. what ends it: the co-op HUD button (and the wheel waits for it to be let go), a hit, a fight
        Input.ActionPress(CoopInput.Act(1, Constants.CoopHudAction), 1f);
        await Frames(30);
        bool cancelled = !tr.Active && !ci.IsOpen(1) && ci.LineOf(0).Length > 0;
        Input.ActionRelease(CoopInput.Act(1, Constants.CoopHudAction));
        await Frames(4);
        P.Inventory.LoadDefault();
        tr.Open(); await Frames(2);
        p2.Health.Damage(1f, null);
        await Frames(2);
        bool hitEnds = !tr.Active;
        P.CombatOverride = () => true;
        bool fightRefused = !tr.Open() && !ci.Usable(0, CoopInteract.Find("trade"));
        P.CombatOverride = null;
        await Frames(2);
        tr.Open(); await Frames(2);
        P.CombatOverride = () => true;
        await Frames(2);
        bool fightEnds = !tr.Active;
        P.CombatOverride = null;
        Check(cancelled && hitEnds && fightRefused && fightEnds && !P.CoopTradeOpen && !p2.CoopTradeOpen,
            "cooptrade the co-op HUD button calls it off (and the wheel does not open until it is let go); a hit or a fight ends it; it can't start in a fight (the wedge is grey)",
            $"hud={cancelled} hit={hitEnds} refused={fightRefused} fight={fightEnds}", tag);

        // 8. both views: each window sits over its own player's side, on one screen and split
        await PlaceBoth(home, near1, home + new Vector3(1f, 0f, -6f));
        tr.Open(); await Frames(3);
        var vp = GetViewport().GetVisibleRect().Size;
        var r0 = tr.PanelRect(0); var r1 = tr.PanelRect(1);
        bool sides = r0.Size.X > 0f && !r0.Intersects(r1) && (r0.Position.X < r1.Position.X) == (rig.CamA.UnprojectPosition(P.GlobalPosition).X <= rig.CamA.UnprojectPosition(p2.GlobalPosition).X + 0.5f);
        await PlaceBoth(near1, home, home + new Vector3(1f, 0f, -6f));
        await Frames(3);
        bool swappedSides = tr.PanelRect(0).Position.X > tr.PanelRect(1).Position.X || vp.X < 100f;
        rig.ForcedReason = "trade test";
        await Frames(10);
        bool splitOk = rig.Last.Split && !tr.PanelRect(0).Intersects(tr.PanelRect(1)) && tr.Active;
        rig.ForcedReason = null;
        tr.Close();
        Check(sides && swappedSides && splitOk,
            "cooptrade each player's window opens over their own side: on one screen the side their body is on (it follows if they swap), split their own half; the two never overlap",
            $"sides={sides} swapped={swappedSides} split={splitOk} r0={r0} r1={r1} vp={vp}", tag);

        // 8b. the art thread's real clips: when the body has HR_EM_<id>, the emote plays it instead of the code pose
        string seen = ""; float seenT = -1f;
        CoopInteract.ClipPlayer = (r, name, t) => { if (r == P.Rig) { seen = name; seenT = t; } return name == "HR_EM_wave"; };
        await Frames(30);
        ci.Choose(0, "wave");
        await Frames(20);
        CoopInteract.ClipPlayer = CoopInteract.RealClips;
        Check(seen == "HR_EM_wave" && seenT > 0.1f, "cooptrade an emote asks the body's clip set for HR_EM_<id> first (the art thread's real clips) and keeps the code pose when there is none",
            $"asked={seen} at {seenT:0.00} s", tag);

        // 9. seat 2's marks go home in their character save
        int p2Marks = CoopPurse.Marks(1);
        if (session.Joined) { session.RequestLeave(); for (int i = 0; i < 300 && session.Joined; i++) await Frame(); }
        await Frames(3);
        var back = GuestProfile.Read(save);
        bool saved = back != null && back.Marks == p2Marks && p2Marks > 0 && CoopPurse.Guest == null;
        var junk = GuestProfile.Parse("{\"schema\":1,\"profile_id\":\"x\",\"marks\":-50}", out _);
        Check(saved && junk?.Marks == 0,
            "cooptrade player 2's purse is theirs: it goes home in their character save when they leave (a bad value comes back as 0)",
            $"saved={back?.Marks} expected={p2Marks} junk={junk?.Marks}", tag);

        // 10. sounds: every co-op id has a tone fallback and a placeholder file, and the trade played its own
        CoopSounds.Ensure();
        string[] ids = { "coop_wheel_open", "coop_wheel_tick", "coop_wheel_page", "coop_wheel_pick", "coop_call", "coop_mark", "coop_reply", "coop_emote", "coop_offer",
            "coop_left_hanging", "coop_clap", "coop_clasp", "coop_embrace", "coop_clink", "coop_back_to_back", "coop_trade_open", "coop_trade_offer", "coop_trade_ready",
            "coop_trade_unready", "coop_trade_done", "coop_trade_close" };
        var noFile = ids.Where(id => !Remiris.Audio.AudioCatalog.Tones.ContainsKey(id) || !ResourceLoader.Exists(Remiris.Audio.AudioHooks.SfxFolder + id + ".wav")).ToList();
        var unplayed = new[] { "coop_trade_open", "coop_trade_offer", "coop_trade_ready", "coop_trade_unready", "coop_trade_done", "coop_trade_close", "coop_offer" }
            .Where(id => Remiris.Audio.AudioHooks.Count(id) == 0).ToList();
        Check(noFile.Count == 0 && unplayed.Count == 0,
            $"cooptrade sounds: all {ids.Length} co-op sound ids (wheel, calls, emotes, paired emotes, trade) have a placeholder file and a tone fallback; the trade played open, offer, ready, unready, done and close",
            $"missing={string.Join(",", noFile)} unplayed={string.Join(",", unplayed)}", tag);

        session.QueueFree();
        await Frames(5);
        Purse.Pay(Mathf.Max(0, Purse.Marks - purse0), "test");
        P.Inventory.LoadDefault();
        P.TeleportTo(home, 0f);
        ReleaseAll();
    }
}
