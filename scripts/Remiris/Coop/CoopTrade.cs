using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Inventory;
using Remiris.Items;
using Remiris.Player;
using Remiris.Shared;
using static Remiris.Coop.CoopInteract;

namespace Remiris.Coop;

/// <summary>
/// v9 co-op Trade (OPTION, coordinator 12/04 after Oriid's interaction wheel ask). One player picks Trade on the
/// Signals wheel; the partner joins within reach by picking Trade too or pressing Use. Both get a trade window over their
/// own side of the screen and the bodies stand still:
///   Up / Down picks a row of your own things (marks first, then your pack). Use adds one (Right too), Dodge takes one
///   back (Left too); on the marks row each press is TradeMarksStep. Jump says Ready. The co-op HUD button cancels.
///   Any change to either offer clears both Ready marks. Both Ready: after TradeSealTime the swap happens at once, or
///   not at all (no room or too heavy on either side puts everything back and says why).
/// What can go: anything in the pack grid (weapons, crystals with their charge, consumables, gear) except items marked
/// NoTrade, plus marks. Things in hand are shown but locked (put them in the pack first). The story pack (keys, quest
/// items, materials) belongs to the shared world and is not traded. Out of combat only; a fight, a hit, a scene, a
/// player going down or leaving, or walking apart ends it.
/// </summary>
public partial class CoopTrade : Node
{
    public sealed class Side
    {
        public PlayerController P;
        public int Index;
        public int Cursor;
        public readonly Dictionary<ItemInstance, int> Give = new();
        public int Marks;
        public bool Ready;
        public float Hp;
        public float RepeatT;
        public int DirWas;
        public bool UseWas, DodgeWas, JumpWas, HudWas, LeftWas, RightWas;
        public string Note = "";
        public float NoteT;
    }

    /// <summary>One row of a player's own list. Item null = the marks row.</summary>
    public sealed record Row(ItemInstance Item, bool Locked, string Why);

    readonly Side[] _s = new Side[2];
    public CoopInteract Host;
    public bool Active { get; private set; }
    public float SealT { get; private set; }
    public int Trades { get; private set; }
    public string LastResult { get; private set; } = "";
    public System.Func<int, bool> Downed;
    CanvasLayer _layer;
    readonly TradeView[] _views = new TradeView[2];

    public static CoopTrade Attach(CoopInteract host, PlayerController p1, PlayerController p2)
    {
        var t = new CoopTrade { Name = "CoopTrade", Host = host };
        t._s[0] = new Side { P = p1, Index = 0 };
        t._s[1] = new Side { P = p2, Index = 1 };
        host.AddChild(t);
        return t;
    }

    public override void _Ready()
    {
        _layer = new CanvasLayer { Name = "CoopTradeLayer", Layer = 7 };
        AddChild(_layer);
        for (int i = 0; i < 2; i++)
        {
            _views[i] = new TradeView { Name = "Trade" + (i + 1), Host = this, SeatIndex = i, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
            _layer.AddChild(_views[i]);
        }
    }

    public override void _ExitTree() { foreach (var s in _s) if (s?.P != null && IsInstanceValid(s.P)) s.P.CoopTradeOpen = false; }

    // ------------------------------------------------------------------ reads (tests, HUD)
    public Side Of(int seat) => _s[seat];
    public bool Shown(int seat) => _views[seat]?.Visible == true;
    public Rect2 PanelRect(int seat) => _views[seat]?.Panel ?? new Rect2();

    public static bool Tradeable(ItemDefinition d) => d != null && !d.NoTrade;

    /// <summary>The rows a seat sees: marks, then the pack grid (top-left first), then what is in hand (locked).</summary>
    public List<Row> Rows(int seat)
    {
        var rows = new List<Row> { new(null, false, "") };
        var inv = _s[seat]?.P?.Inventory;
        if (inv == null) return rows;
        foreach (var p in inv.Items.OrderBy(p => p.Pos.Y).ThenBy(p => p.Pos.X))
            rows.Add(new Row(p.Item, !Tradeable(p.Item.Def), Tradeable(p.Item.Def) ? "" : U("trade_no_trade", "can't be traded")));
        foreach (var h in new[] { inv.LeftHand, inv.RightHand, inv.EquippedMagazine }.Where(x => x != null).Distinct())
            rows.Add(new Row(h, true, U("trade_in_hand", "in hand")));
        return rows;
    }

    // ------------------------------------------------------------------ open / close
    /// <summary>Opens the window for both players. False (with the reason on screen) when it can't.</summary>
    public bool Open()
    {
        if (Active) return true;
        var why = Blocked();
        if (why != null) { Host?.SayFor(0, why, 2.2f, true); return false; }
        Active = true; SealT = 0f; LastResult = "";
        foreach (var s in _s)
        {
            s.Give.Clear(); s.Marks = 0; s.Ready = false; s.Cursor = 0; s.Note = ""; s.Hp = s.P.Health.Current;
            // a button already down when the window opens (the Use that accepted) must be let go first
            s.UseWas = CoopInput.Held(s.Index, InputActions.Use) || s.P.ScriptedUse; s.DodgeWas = CoopInput.Held(s.Index, InputActions.Dodge);
            s.JumpWas = CoopInput.Held(s.Index, InputActions.Jump); s.HudWas = s.P.CoopHudHeld; s.DirWas = 0;
            s.P.CoopTradeOpen = true;
            _views[s.Index].Visible = true;
        }
        Remiris.Playtest.PlaytestLog.Ev("coop.trade.open");
        CoopSounds.Play("coop_trade_open");
        return true;
    }

    public void Close(string why = "", bool sound = true)
    {
        if (!Active) return;
        if (sound) CoopSounds.Play("coop_trade_close");
        Active = false; SealT = 0f;
        foreach (var s in _s)
        {
            if (s?.P == null) continue;
            s.Give.Clear(); s.Marks = 0; s.Ready = false;
            if (IsInstanceValid(s.P)) s.P.CoopTradeOpen = false;
            _views[s.Index].Visible = false;
            if (!string.IsNullOrEmpty(why)) Host?.SayFor(s.Index, why, 2.2f, true);
        }
        if (!string.IsNullOrEmpty(why)) LastResult = why;
    }

    /// <summary>Why a trade can't run right now, or null.</summary>
    public string Blocked()
    {
        foreach (var s in _s)
        {
            if (s?.P == null || !IsInstanceValid(s.P) || s.P.Health.IsDead || (Downed?.Invoke(s.Index) ?? false)) return U("trade_gone", "Trade off: a player is down or gone.");
            if (s.P.InCombat) return U("trade_fight", "No trading in a fight.");
        }
        if (Remiris.Story.StoryUi.AnyOpen) return U("blocked_talk", "Not while someone is talking.");
        if (_s[0].P.GlobalPosition.DistanceTo(_s[1].P.GlobalPosition) > CoopTuning.TradeBreak) return U("trade_far", "Too far apart to trade.");
        return null;
    }

    // ------------------------------------------------------------------ offers (input and tests use these)
    /// <summary>Adds (n &gt; 0) or takes back (n &lt; 0) units of one of the seat's own items. Returns false when nothing changed.</summary>
    public bool Offer(int seat, ItemInstance item, int n)
    {
        var s = _s[seat];
        if (!Active || item == null || n == 0) return false;
        var inv = s.P.Inventory;
        if (inv.Find(item) == null || !Tradeable(item.Def)) { Note(s, U("trade_locked", "That one can't go.")); return false; }
        int have = s.Give.TryGetValue(item, out var g) ? g : 0;
        int now = Mathf.Clamp(have + n, 0, item.Count);
        if (now == have) return false;
        if (now == 0) s.Give.Remove(item); else s.Give[item] = now;
        Changed();
        return true;
    }

    public bool OfferMarks(int seat, int delta)
    {
        var s = _s[seat];
        if (!Active || delta == 0) return false;
        int now = Mathf.Clamp(s.Marks + delta, 0, CoopPurse.Marks(seat));
        if (now == s.Marks) { if (delta > 0) Note(s, U("trade_no_marks", "No more marks.")); return false; }
        s.Marks = now;
        Changed();
        return true;
    }

    public void SetReady(int seat, bool ready)
    {
        if (!Active) return;
        var s = _s[seat];
        if (s.Ready == ready) return;
        s.Ready = ready;
        if (!ready) SealT = 0f;
        CoopSounds.Play(ready ? "coop_trade_ready" : "coop_trade_unready");
    }

    void Changed()
    {
        bool was = _s[0].Ready || _s[1].Ready;
        _s[0].Ready = _s[1].Ready = false; SealT = 0f;
        if (was) foreach (var s in _s) Note(s, U("trade_changed", "The offer changed. Check it again."));
        CoopSounds.Play("coop_trade_offer");
    }

    static void Note(Side s, string text) { s.Note = text; s.NoteT = 2.2f; }

    // ------------------------------------------------------------------ per frame
    public override void _Process(double delta)
    {
        if (!Active) return;
        float d = (float)delta;
        var why = Blocked();
        if (why == null) foreach (var s in _s) if (s.P.Health.Current < s.Hp - 0.01f) why = U("trade_hit", "Trade off: someone got hurt.");
        if (why != null) { Close(why); return; }
        foreach (var s in _s)
        {
            if (s.NoteT > 0f) s.NoteT -= d;
            Prune(s);
            InputTick(s, d);
            if (!Active) return;
        }
        if (_s[0].Ready && _s[1].Ready)
        {
            SealT += d;
            if (SealT >= CoopTuning.TradeSealTime) Seal();
        }
        else SealT = 0f;
    }

    /// <summary>An offered stack that was used up or moved away while the window was open leaves the offer.</summary>
    void Prune(Side s)
    {
        foreach (var (item, n) in s.Give.ToList())
        {
            if (s.P.Inventory.Find(item) == null) { s.Give.Remove(item); Changed(); }
            else if (n > item.Count) { s.Give[item] = item.Count; Changed(); }
        }
        if (s.Marks > CoopPurse.Marks(s.Index)) { s.Marks = CoopPurse.Marks(s.Index); Changed(); }
    }

    void InputTick(Side s, float d)
    {
        int i = s.Index;
        var p = s.P;
        bool Edge(bool now, ref bool was) { bool e = now && !was; was = now; return e; }
        var mv = Input.GetVector(CoopInput.Act(i, InputActions.MoveLeft), CoopInput.Act(i, InputActions.MoveRight), CoopInput.Act(i, InputActions.MoveForward), CoopInput.Act(i, InputActions.MoveBack));
        var look = Input.GetVector(CoopInput.Act(i, InputActions.LookLeft), CoopInput.Act(i, InputActions.LookRight), CoopInput.Act(i, InputActions.LookUp), CoopInput.Act(i, InputActions.LookDown));
        if (look.LengthSquared() > mv.LengthSquared()) mv = look;
        // up / down picks a row (held: repeats)
        int dir = mv.Y < -0.5f ? -1 : mv.Y > 0.5f ? 1 : 0;
        if (dir != 0 && (dir != s.DirWas || (s.RepeatT -= d) <= 0f))
        {
            var rows = Rows(i);
            s.Cursor = Mathf.Clamp(s.Cursor + dir, 0, rows.Count - 1);
            s.RepeatT = dir != s.DirWas ? 0.35f : 0.12f;
        }
        s.DirWas = dir;
        bool right = Edge(mv.X > 0.6f, ref s.RightWas), left = Edge(mv.X < -0.6f, ref s.LeftWas);
        bool use = Edge(CoopInput.Held(i, InputActions.Use) || p.ScriptedUse, ref s.UseWas);
        bool dodge = Edge(CoopInput.Held(i, InputActions.Dodge), ref s.DodgeWas);
        bool jump = Edge(CoopInput.Held(i, InputActions.Jump), ref s.JumpWas);
        bool hud = Edge(p.CoopHudHeld, ref s.HudWas);
        if (hud) { Close(string.Format(U("trade_cancelled", "{0} called off the trade."), i == 0 ? "P1" : "P2")); return; }
        if (jump) { SetReady(i, !s.Ready); return; }
        int step = use || right ? 1 : dodge || left ? -1 : 0;
        if (step == 0) return;
        var rowsNow = Rows(i);
        s.Cursor = Mathf.Clamp(s.Cursor, 0, rowsNow.Count - 1);
        var row = rowsNow[s.Cursor];
        if (row.Item == null) OfferMarks(i, step * CoopTuning.TradeMarksStep);
        else if (row.Locked) Note(s, row.Why);
        else Offer(i, row.Item, step);
    }

    // ------------------------------------------------------------------ the swap
    /// <summary>Both ready: everything changes hands at once, or nothing does.</summary>
    public bool Seal()
    {
        if (!Active) return false;
        bool ok = Swap(out var why);
        if (ok)
        {
            Trades++;
            Remiris.Playtest.PlaytestLog.Ev("coop.trade", ("p1_gave", Describe(_s[0])), ("p2_gave", Describe(_s[1])));
            CoopSounds.Play("coop_trade_done");
            Close(U("trade_done", "Traded."), sound: false);
            Host?.TradeDone();
            return true;
        }
        _s[0].Ready = _s[1].Ready = false; SealT = 0f;
        foreach (var s in _s) Note(s, why);
        LastResult = why;
        CoopSounds.Play("coop_trade_unready");
        return false;
    }

    static string Describe(Side s) => string.Join(", ", s.Give.Select(kv => $"{kv.Key.Def.Id} x{kv.Value}").Concat(s.Marks > 0 ? new[] { $"{s.Marks} marks" } : System.Array.Empty<string>()));

    bool Swap(out string why)
    {
        why = "";
        var a = _s[0]; var b = _s[1];
        foreach (var s in _s)
        {
            foreach (var (item, n) in s.Give)
                if (s.P.Inventory.Find(item) == null || item.Count < n) { why = U("trade_stale", "Something offered is gone."); return false; }
            if (CoopPurse.Marks(s.Index) < s.Marks) { why = U("trade_stale", "Something offered is gone."); return false; }
        }
        float Out(Side s) => s.Give.Sum(kv => kv.Key.Def.Weight * kv.Value);
        foreach (var (me, them) in new[] { (a, b), (b, a) })
        {
            float after = me.P.Inventory.TotalWeight - Out(me) + Out(them);
            if (after > Constants.InventoryHardWeight + 0.0001f && Out(them) > 0f)
            { why = string.Format(U("trade_heavy", "Too heavy for {0}."), me.Index == 0 ? "P1" : "P2"); return false; }
        }
        var snapA = Snap(a.P.Inventory); var snapB = Snap(b.P.Inventory);
        var toB = TakeAll(a); var toA = TakeAll(b);
        bool fits = true; string who = "";
        foreach (var it in toB) if (!b.P.Inventory.TryAdd(it)) { fits = false; who = "P2"; break; }
        if (fits) foreach (var it in toA) if (!a.P.Inventory.TryAdd(it)) { fits = false; who = "P1"; break; }
        if (!fits)
        {
            Restore(a.P.Inventory, snapA); Restore(b.P.Inventory, snapB);
            why = string.Format(U("trade_room", "No room in {0}'s pack."), who);
            return false;
        }
        CoopPurse.Hand(0, 1, a.Marks);
        CoopPurse.Hand(1, 0, b.Marks);
        return true;
    }

    /// <summary>Takes the offered units out of a pack: whole stacks move as they are, part of a stack splits off.</summary>
    static List<ItemInstance> TakeAll(Side s)
    {
        var list = new List<ItemInstance>();
        foreach (var (item, n) in s.Give)
        {
            if (n >= item.Count) { s.P.Inventory.Remove(item); list.Add(item); }
            else
            {
                item.Count -= n;
                list.Add(new ItemInstance(item.Def, n) { Charge = item.Charge });
                s.P.Inventory.Touch();
            }
        }
        return list;
    }

    sealed record Snapped(ItemInstance Item, Vector2I Pos, int Count, bool Rotated);
    static List<Snapped> Snap(InventoryComponent inv) => inv.Items.Select(p => new Snapped(p.Item, p.Pos, p.Item.Count, p.Item.Rotated)).ToList();

    static void Restore(InventoryComponent inv, List<Snapped> snap)
    {
        foreach (var p in inv.Items.ToList()) inv.Remove(p.Item);
        foreach (var s in snap) { s.Item.Count = s.Count; s.Item.Rotated = s.Rotated; inv.TryAdd(s.Item, s.Pos); }
    }

    // ------------------------------------------------------------------ drawing
    public partial class TradeView : Control
    {
        public CoopTrade Host;
        public int SeatIndex;
        public Rect2 Panel { get; private set; }

        public override void _Ready() => SetAnchorsPreset(LayoutPreset.FullRect);

        /// <summary>Each player's window sits over their own side: their half of a split, or the side of the shared
        /// screen their body is on (also run headless, so tests can read it).</summary>
        public void Layout()
        {
            var o = Host; if (o == null) return;
            var vp = GetViewportRect().Size;
            float scale = Mathf.Clamp(vp.Y / 1080f, 0.72f, 2f);
            bool left = SeatIndex == 0;
            var rig = o.Host?.Rig;
            var me = o._s[SeatIndex]?.P; var them = o._s[1 - SeatIndex]?.P;
            if (rig != null && me != null && them != null && IsInstanceValid(me) && IsInstanceValid(them))
            {
                var cam = SeatIndex == 0 || !rig.Last.Split ? rig.CamA : rig.CamB;
                var camO = 1 - SeatIndex == 0 || !rig.Last.Split ? rig.CamA : rig.CamB;
                var h = me.GlobalPosition + Vector3.Up; var ho = them.GlobalPosition + Vector3.Up;
                if (cam != null && camO != null && IsInstanceValid(cam) && IsInstanceValid(camO) && !cam.IsPositionBehind(h) && !camO.IsPositionBehind(ho))
                {
                    float x = cam.UnprojectPosition(h).X, xo = camO.UnprojectPosition(ho).X;
                    if (!Mathf.IsEqualApprox(x, xo)) left = x < xo;
                }
            }
            float w = Mathf.Min(vp.X * 0.46f, 560f * scale), hgt = Mathf.Min(vp.Y * 0.84f, 640f * scale);
            float m = vp.X * 0.025f;
            Panel = new Rect2(left ? m : vp.X - m - w, (vp.Y - hgt) * 0.5f, w, hgt);
        }

        public override void _Process(double delta) { if (Visible) { Layout(); QueueRedraw(); } }

        public override void _Draw()
        {
            var o = Host; if (o == null || !o.Active) return;
            var s = o._s[SeatIndex]; var t = o._s[1 - SeatIndex];
            if (s?.P == null || !IsInstanceValid(s.P)) return;
            var vp = GetViewportRect().Size;
            float scale = Mathf.Clamp(vp.Y / 1080f, 0.72f, 2f);
            var r = Panel;
            var font = ThemeDB.FallbackFont;
            int fs = (int)(18 * scale), fsS = (int)(15 * scale), fsT = (int)(22 * scale);
            var col = SeatIndex == 0 ? DynamicSplitCamera.ColA : DynamicSplitCamera.ColB;
            var colO = SeatIndex == 0 ? DynamicSplitCamera.ColB : DynamicSplitCamera.ColA;
            var ink = new Color(0.93f, 0.92f, 0.88f); var dim = new Color(0.55f, 0.56f, 0.58f);
            string me = SeatIndex == 0 ? "P1" : "P2", other = SeatIndex == 0 ? "P2" : "P1";
            DrawRect(r, new Color(0.04f, 0.05f, 0.07f, 0.9f));
            DrawRect(new Rect2(r.Position, new Vector2(r.Size.X, 4f * scale)), col);
            float pad = 16f * scale, x = r.Position.X + pad, y = r.Position.Y + pad + fsT, wIn = r.Size.X - pad * 2f;
            void Text(string txt, float xx, float yy, int size, Color c, HorizontalAlignment al = HorizontalAlignment.Left, float width = -1f)
            {
                DrawString(font, new Vector2(xx, yy) + Vector2.One * 1.2f, txt, al, width, size, new Color(0, 0, 0, 0.8f));
                DrawString(font, new Vector2(xx, yy), txt, al, width, size, c);
            }
            Text($"{me}  {U("trade_title", "Trade")}", x, y, fsT, col);
            Text(string.Format(U("trade_with", "with {0}"), other), x, y, fs, dim, HorizontalAlignment.Right, wIn);
            y += fs * 1.5f;
            // your things
            Text(U("trade_yours", "Your things"), x, y, fsS, dim);
            y += fs * 1.25f;
            var rows = o.Rows(SeatIndex);
            float rowH = fs * 1.45f;
            int shown = Mathf.Max(3, (int)((r.Size.Y * 0.5f) / rowH));
            int first = Mathf.Clamp(s.Cursor - shown / 2, 0, Mathf.Max(0, rows.Count - shown));
            for (int k = first; k < Mathf.Min(rows.Count, first + shown); k++)
            {
                var row = rows[k];
                bool hot = k == s.Cursor;
                if (hot) DrawRect(new Rect2(x - 6f * scale, y - fs * 1.05f, wIn + 12f * scale, rowH), col with { A = 0.22f });
                string name, right;
                Color c = row.Locked ? dim : ink;
                if (row.Item == null) { name = $"{U("trade_marks", "Marks")}  {CoopPurse.Marks(SeatIndex)}"; right = s.Marks > 0 ? $"{U("trade_give", "give")} {s.Marks}" : ""; c = ink; }
                else
                {
                    name = row.Item.Count > 1 ? $"{row.Item.Def.Name} x{row.Item.Count}" : row.Item.Def.Name;
                    int g = s.Give.TryGetValue(row.Item, out var gg) ? gg : 0;
                    right = row.Locked ? row.Why : g > 0 ? (row.Item.Count > 1 ? $"{U("trade_give", "give")} {g}" : U("trade_give", "give")) : "";
                }
                Text((hot ? "> " : "  ") + name, x, y, fs, c);
                if (right.Length > 0) Text(right, x, y, fsS, row.Locked ? dim : col, HorizontalAlignment.Right, wIn);
                y += rowH;
            }
            if (rows.Count > shown) Text($"{s.Cursor + 1} / {rows.Count}", x, y - rowH * 0.2f, fsS, dim, HorizontalAlignment.Right, wIn);
            // what each side gives
            y += fs * 0.6f;
            DrawLine(new Vector2(x, y - fs), new Vector2(x + wIn, y - fs), new Color(1, 1, 1, 0.12f), 1f);
            string Gives(Side z)
            {
                var parts = z.Give.Select(kv => kv.Value > 1 ? $"{kv.Key.Def.Name} x{kv.Value}" : kv.Key.Def.Name).ToList();
                if (z.Marks > 0) parts.Insert(0, $"{z.Marks} {U("trade_marks", "Marks").ToLowerInvariant()}");
                return parts.Count == 0 ? U("trade_nothing", "nothing yet") : string.Join(", ", parts);
            }
            Text(U("trade_you_give", "You give:"), x, y, fsS, col); y += fsS * 1.3f;
            Text(Gives(s), x, y, fsS, ink, HorizontalAlignment.Left, wIn); y += fsS * 1.7f;
            Text(string.Format(U("trade_they_give", "{0} gives:"), other), x, y, fsS, colO); y += fsS * 1.3f;
            Text(Gives(t), x, y, fsS, ink, HorizontalAlignment.Left, wIn); y += fsS * 1.8f;
            // ready marks and the seal
            string rd(Side z) => z.Ready ? U("trade_ready", "Ready") : U("trade_not_ready", "Not ready");
            Text($"{me}: {rd(s)}", x, y, fs, s.Ready ? col : dim);
            Text($"{other}: {rd(t)}", x, y, fs, t.Ready ? colO : dim, HorizontalAlignment.Right, wIn);
            y += fs * 1.4f;
            if (s.Ready && t.Ready)
            {
                float k = Mathf.Clamp(o.SealT / CoopTuning.TradeSealTime, 0f, 1f);
                DrawRect(new Rect2(x, y - fs * 0.7f, wIn, 6f * scale), new Color(1, 1, 1, 0.12f));
                DrawRect(new Rect2(x, y - fs * 0.7f, wIn * k, 6f * scale), col);
                y += fs * 0.6f;
            }
            if (s.NoteT > 0f && s.Note.Length > 0) Text(s.Note, x, y, fsS, new Color(1f, 0.78f, 0.55f), HorizontalAlignment.Left, wIn);
            // controls
            bool pad2 = SeatIndex == 1 ? !CoopInput.KeyboardSeat2 : CoopInput.PadOf[0] != CoopInput.NoPad;
            string help = pad2 ? U("trade_help_pad", "Stick: pick   X: add   B: take back   A: ready   Touchpad: cancel")
                : SeatIndex == 0 ? U("trade_help_keys", "W/S: pick   E: add   Q: take back   Space: ready   V: cancel")
                : U("trade_help_keys2", "I/K: pick   P: add   ;: take back   Enter: ready   N: cancel");
            Text(help, x, r.End.Y - pad * 0.8f, (int)(13 * scale), dim, HorizontalAlignment.Left, wIn);
        }
    }
}
