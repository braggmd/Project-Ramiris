using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;

namespace Remiris.UI;

/// <summary>v5.6 save-slot screen (Framer mock): CHECKPOINT · AUTO (read only) + SLOT 1-3, each with a thumbnail, the
/// location line and "date · playtime". Save mode (from Pause > Save Game) writes a manual slot; load mode loads any slot.
/// v5.7 (Oriid demo notes): SAVE mode lists only SLOT 1-3 - the CHECKPOINT · AUTO row is removed from the list (hidden,
/// not focusable). LOAD mode (Pause > Load and Title > Load) still lists it first; it stays read-only.
/// E / A = save or load, X / Del = delete (manual slots), Esc / B = back.</summary>
public partial class SaveSlotsScreen : Control
{
    public enum Mode { Save, Load }
    public Mode Current { get; private set; }
    public readonly List<Button> SlotButtons = new();
    public readonly List<TextureRect> Thumbs = new();
    readonly List<Label> _titles = new(), _lines = new(), _dates = new();
    Label _header, _status, _hint;
    public const string SaveHint = "Cross / A save to slot  ·  Square / X / Del delete  ·  Circle / B / Esc back";
    public const string LoadHint = "Cross / A load  ·  Square / X / Del delete (slots 1-3)  ·  Circle / B / Esc back  ·  the checkpoint is written by auto save and is read only";
    public string Hint => _hint?.Text ?? "";
    /// <summary>v5.7: is the CHECKPOINT · AUTO row listed? (Load mode only.)</summary>
    public bool CheckpointRowShown => SlotButtons.Count > 0 && SlotButtons[0].Visible;
    /// <summary>Rows currently listed (visible), top to bottom.</summary>
    public int VisibleRows => SlotButtons.Count(b => b.Visible);
    public string Status => _status?.Text ?? "";
    public System.Func<Image> ThumbSource;     // the pause menu's pre-pause frame
    public event System.Action Back, Loaded;
    public event System.Action<string> SavedTo;

    public static SaveSlotsScreen Make()
    {
        var s = new SaveSlotsScreen { Visible = false, MouseFilter = MouseFilterEnum.Stop, ProcessMode = ProcessModeEnum.Always };
        s.SetAnchorsPreset(LayoutPreset.FullRect);
        s.Build();
        return s;
    }

    void Build()
    {
        AddChild(UiKit.Backdrop(true));
        var panel = UiKit.Panel(new Vector2(1180, 820));
        AddChild(UiKit.Center(panel));
        var vb = new VBoxContainer(); vb.AddThemeConstantOverride("separation", 10);
        panel.AddChild(vb);
        _header = UiKit.Text("SAVE GAME", 40, UiKit.Gold, true, HorizontalAlignment.Center);
        vb.AddChild(_header);
        for (int i = 0; i < SaveSystem.Slots.Length; i++)
        {
            int k = i;
            var b = new Button { CustomMinimumSize = new Vector2(1100, 150), FocusMode = FocusModeEnum.All };
            b.MouseEntered += () => b.GrabFocus();
            b.FocusEntered += () => StyleRow(k, true);
            b.FocusExited += () => StyleRow(k, false);
            b.Pressed += () => Activate(k);
            var thumb = new TextureRect { Position = new Vector2(16, 14), Size = new Vector2(278, 117), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = MouseFilterEnum.Ignore };
            b.AddChild(thumb);
            var title = UiKit.Text("", 28, UiKit.Gold, true); title.Position = new Vector2(320, 12); title.MouseFilter = MouseFilterEnum.Ignore;
            var line = UiKit.Text("", 22, UiKit.Ink); line.Position = new Vector2(320, 56); line.MouseFilter = MouseFilterEnum.Ignore;
            var date = UiKit.Text("", 20, UiKit.Muted); date.Position = new Vector2(320, 98); date.MouseFilter = MouseFilterEnum.Ignore;
            b.AddChild(title); b.AddChild(line); b.AddChild(date);
            vb.AddChild(b);
            SlotButtons.Add(b); Thumbs.Add(thumb); _titles.Add(title); _lines.Add(line); _dates.Add(date);
        }
        _status = UiKit.Text("", 20, new Color(1f, 0.7f, 0.5f), false, HorizontalAlignment.Center);
        vb.AddChild(_status);
        _hint = UiKit.Text("", 17, UiKit.GoldDim, false, HorizontalAlignment.Center);
        vb.AddChild(_hint);
    }

    void StyleRow(int i, bool focus)
    {
        var slot = SaveSystem.Slots[i];
        bool exists = SaveSystem.Exists(slot);
        string frame = focus ? "selected" : i == 0 ? "checkpoint" : exists ? "normal" : "empty";
        var sb = UiKit.Box($"res://textures/ui/ui_saveslot_frame_{frame}_1160x200.png", 24);
        foreach (var st in new[] { "normal", "hover", "focus", "pressed", "disabled" }) SlotButtons[i].AddThemeStyleboxOverride(st, sb);
    }

    public void Open(Mode m)
    {
        Current = m;
        _header.Text = m == Mode.Save ? "SAVE GAME" : "LOAD GAME";
        _status.Text = "";
        Keys.Bind(_hint, () => Current == Mode.Save
            ? $"{Keys.Accept}  save to slot    {Keys.West("Del")}  delete    {Keys.Back}  back"
            : $"{Keys.Accept}  load    {Keys.West("Del")}  delete (slots 1-3)    {Keys.Back}  back    the checkpoint is written by auto save and is read only");   // UI rework 12/10: the device in use only
        SlotButtons[0].Visible = m == Mode.Load;   // v5.7: no checkpoint row in SAVE GAME
        Refresh();
        Visible = true;
        int first = m == Mode.Save ? 1 : System.Array.FindIndex(SaveSystem.Slots, SaveSystem.Exists);
        SlotButtons[Mathf.Max(0, first)].GrabFocus();
    }
    public void Close() { Visible = false; Back?.Invoke(); }

    public void Refresh()
    {
        for (int i = 0; i < SaveSystem.Slots.Length; i++)
        {
            var slot = SaveSystem.Slots[i];
            var s = SaveSystem.Read(slot);
            _titles[i].Text = i == 0 ? "CHECKPOINT · AUTO    (read only)" : $"SLOT {i}";
            _lines[i].Text = s == null ? (i == 0 ? "No checkpoint yet" : "EMPTY SLOT")
                : s.Location + (s.PurseMarks > 0 ? $"  ·  {s.PurseMarks:N0} marks" : "") + (s.CoopLine != "" ? "  ·  " + s.CoopLine : "");   // v9: purse and co-op
            _dates[i].Text = s == null ? "" : $"{s.DateLine}  ·  {s.PlayLine}  ·  {s.Difficulty}";
            Thumbs[i].Texture = s == null ? null : SaveSystem.Thumb(slot);
            SlotButtons[i].Disabled = false;
            StyleRow(i, SlotButtons[i].HasFocus());
        }
    }

    /// <summary>E / A on a row.</summary>
    public void Activate(int i)
    {
        var slot = SaveSystem.Slots[i];
        if (Current == Mode.Save)
        {
            if (i == 0) { _status.Text = "Pick slot 1-3"; return; }   // v5.7: the row isn't listed in Save mode; guard only
            Toasts.Show(Toasts.Kind.Saving);
            var why = SaveSystem.SaveHere(slot, ThumbSource?.Invoke());   // v9 front end: the Prologue run, or the level you stand in
            if (why != "") { _status.Text = why; return; }
            Remiris.Audio.AudioHooks.Play("save_done");
            _status.Text = $"Saved to slot {i}";
            Refresh();
            SavedTo?.Invoke(slot);
            return;
        }
        if (!SaveSystem.Exists(slot)) { _status.Text = "Empty slot"; return; }
        Remiris.Audio.AudioHooks.Play("ui_confirm");
        Visible = false;
        Loaded?.Invoke();
        SaveSystem.Load(slot, GetTree());
    }

    public void DeleteFocused()
    {
        int i = SlotButtons.FindIndex(b => b.HasFocus());
        if (i <= 0) { if (i == 0) _status.Text = "The checkpoint slot can't be deleted"; return; }
        SaveSystem.Delete(SaveSystem.Slots[i]);
        _status.Text = $"Slot {i} deleted";
        Refresh();
    }

    public override void _Input(InputEvent e)
    {
        if (!Visible) return;
        bool back = e.IsActionPressed(InputActions.Pause) || e is InputEventJoypadButton jb && jb.Pressed && jb.ButtonIndex == PadMap.MenuBack;
        bool del = e is InputEventKey k && k.Pressed && !k.Echo && (k.PhysicalKeycode == Key.Delete || k.PhysicalKeycode == Key.X)
                   || e is InputEventJoypadButton j2 && j2.Pressed && j2.ButtonIndex == JoyButton.X;
        bool use = e is InputEventKey k2 && k2.Pressed && !k2.Echo && k2.PhysicalKeycode == Key.E;
        if (back) { Close(); GetViewport().SetInputAsHandled(); }
        else if (del) { DeleteFocused(); GetViewport().SetInputAsHandled(); }
        else if (use) { int i = SlotButtons.FindIndex(b => b.HasFocus()); if (i >= 0) Activate(i); GetViewport().SetInputAsHandled(); }
    }
}
