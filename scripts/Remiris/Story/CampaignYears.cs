using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>
/// Story lane 12/09 [DRAFT - Claude]: the years (sc_1_04, vertical slice spec): three short sparring frames with the
/// household before the time skip montage, then the montage (cs_1_time_skip), then the household's time skip talk.
///   1. stance: block the household's swings (GuardBlocks)
///   2. dodge: get out from under a swing (DodgedHits), after a mistimed try
///   3. parry and answer: parry once (Parries), then land a hit (HitsLanded)
/// The body grows to teen at the first frame. Each frame moves on after YearsFrameSeconds, done or not, so nobody is held.
/// The household's words are a1_years.json (one node per frame), said over play. The sparring partner is Holm's yard
/// body (tag "yard", the knight look) named for the household. Practice blades hit soft; nobody goes down.
/// </summary>
public partial class Campaign
{
    public const string YearsDone = "ob.years.done";
    public int YearsFrames { get; private set; }
    public string YearsFrame { get; private set; } = "";
    public EnemyAI YearsPartner { get; private set; }

    /// <summary>Before the time skip talk: the three frames, then the montage. Runs once per save.</summary>
    async Task TheYears(int g)
    {
        if (!Alive(g) || StoryFlags.Has(YearsDone) || _kid == null || !IsInstanceValid(_kid)) return;
        StoryFlags.Set(YearsDone);
        _dialogueIds ??= new HashSet<string>(Dialogue.Ids());
        string who = HouseholdParent();
        SetChild(false);
        AgeStage.Set(Age.Teen);   // the body grows across the years; aging.teen is still set by the talk after
        if (_kid.Combat.Weapon == null)
        {   // a practice blade from the household
            var blade = Remiris.Items.ItemDatabase.Create(Remiris.Items.ItemDatabase.StreetCleaver);
            if (_kid.Inventory.TryAdd(blade)) { _kid.Inventory.EquipTo(blade, Remiris.Inventory.EquipSlot.LeftHand); _kid.Combat.ApplyWeapon(blade.Def); }
        }
        var fwd = -_kid.GlobalBasis.Z; fwd.Y = 0f;
        fwd = fwd.LengthSquared() > 0.01f ? fwd.Normalized() : Vector3.Forward;
        var partner = YearsPartner = EnemyAI.Spawn(_root, "cultist", Clear(_kid.GlobalPosition + fwd * 2.4f), Mathf.Atan2(-fwd.X, -fwd.Z), tag: "yard");
        partner.PostureOverride = true;
        partner.Health.MaxHealth = 4000f; partner.Health.Heal(4000f);
        partner.Freeze_(true);
        partner.AddChild(new Label3D
        {
            Text = who, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 36, PixelSize = 0.004f, OutlineSize = 8,
            Position = new Vector3(0, 2.2f, 0), Modulate = new Color(0.95f, 0.95f, 1f),
        });
        var prev = _kid.HitOverride;
        _kid.HitOverride = (dmg, kb, src) =>
        {
            if (src != partner || _softHit) return false;
            _softHit = true; _kid.TakeHit(dmg * Constants.YardKnightDamageMult, kb * 0.5f, src); _softHit = false;
            return true;
        };
        void Swing()
        {
            if (!IsInstanceValid(partner) || partner.State == AiState.Windup || partner.State == AiState.Strike) return;
            partner.Target = _kid;
            partner.ForceMoveId = "slash";
        }

        // 1. stance
        YearsFrame = "stance";
        YearsSay(0, who);
        partner.Freeze_(false);
        int b0 = _kid.GuardBlocks;
        await YardWait(g, () => _kid.GuardBlocks >= b0 + Constants.YearsBlocks, Constants.YearsFrameSeconds, Swing);
        YearsFrames++;

        // 2. dodge
        YearsFrame = "dodge";
        YearsSay(1, who);
        int d0 = _kid.DodgedHits;
        await YardWait(g, () => _kid.DodgedHits > d0, Constants.YearsFrameSeconds, Swing);
        YearsFrames++;

        // 3. parry, then answer it
        YearsFrame = "parry";
        YearsSay(2, who);
        int p0 = _kid.Parries;
        await YardWait(g, () => _kid.Parries > p0, Constants.YearsFrameSeconds, Swing);
        int h0 = _kid.Combat.HitsLanded;
        await YardWait(g, () => _kid.Combat.HitsLanded > h0, Constants.YearsFrameSeconds * 0.5f, () => { if (IsInstanceValid(partner)) partner.Freeze_(true); });
        YearsFrames++;

        YearsFrame = "done";
        YearsSay(3, who);
        if (IsInstanceValid(partner)) partner.QueueFree();
        YearsPartner = null;
        if (IsInstanceValid(_kid)) _kid.HitOverride = prev;
        if (!Alive(g)) return;
        await PlayCutscene(g, "cs_1_time_skip");
    }

    /// <summary>The household's line for a frame, as a subtitle over play.</summary>
    void YearsSay(int node, string who)
    {
        var d = Dialogue.Load("a1_years", new List<string>());
        if (d == null || Ui == null) return;
        var s = new Dialogue.Session(d);
        for (int i = 0; i < node && !s.Done; i++) s.Choose(0);
        if (!s.Done) Ui.Subtitle($"{who}: \"{s.Line}\"");
    }

    /// <summary>A story cutscene from data/cutscenes. A skip (F2, the bot, headless runs) ends it at once.</summary>
    async Task PlayCutscene(int g, string id)
    {
        if (!Alive(g) || _kid == null || !IsInstanceValid(_kid) || StoryFlags.Has("cutscene." + id)) return;
        StoryFlags.Set("cutscene." + id);
        var play = Cutscene.Play(GetTree().CurrentScene ?? _root, _kid, id);
        while (Alive(g) && !play.IsCompleted)
        {
            if (_skip) { _skip = false; Cutscene.Instance?.DebugSkip(); }
            await Frame();
        }
        CutscenesPlayed++;
    }
    public int CutscenesPlayed { get; private set; }
}

public partial class Campaign
{
    public int SliceEnds { get; private set; }

    /// <summary>Story lane 12/09: a card with its own title and words (boss cards), held like the others.</summary>
    async Task CardRaw(int g, string title, string body)
    {
        if (!Alive(g) || Ui == null) return;
        Ui.Open(title, body, new[] { "Continue" });
        Lock(true);
        var frozen = Enemies.Where(IsInstanceValid).ToList();
        foreach (var e in frozen) e.Freeze_(true);
        while (Alive(g) && Ui.Choice < 0)
        {
            if (_skip) { _skip = false; Ui.Choice = 0; }
            await Frame();
        }
        Ui.Close();
        Lock(false);
        foreach (var e in frozen) if (IsInstanceValid(e)) e.Freeze_(false);
    }

    /// <summary>Story lane 12/09: the slice ends out of the Lamp Cellars onto the Crowns at dusk (the slice spec's last
    /// beat): the clock goes to dusk, the exit cutscene plays, and the save is stamped (the demo flag in a demo) and written.</summary>
    async Task SliceEnd(int g, bool demo = true)
    {
        if (!Alive(g) || !StoryFlags.Has("labyrinth.pyre.cleared")) return;
        SliceEnds++;
        if (Remiris.World.CityClock.Hour < Constants.SliceEndDuskHour) Remiris.World.CityClock.SkipTo(Constants.SliceEndDuskHour);
        await PlayCutscene(g, "cs_1_pyre_exit");
        if (demo) Remiris.Platform.DemoBuild.StampSave();
        Autosave();
    }
}
