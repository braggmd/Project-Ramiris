using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Story;

/// <summary>
/// v9 combat onboarding [DRAFT - Claude]: Sergeant Holm's Stone Day yard on the temple road (story thread's
/// scripts/onboarding, PLAY_WHEN.md). Optional: Holm stands by the yard gate in Act 1 and calls out when the player passes.
/// Taking the lessons runs five drills on a sparring knight: the string, the parry, the break, the finisher and a cracked
/// rebuilt-stone panel. Drills never block for long: each moves on after YardLessonSeconds. Practice blades hit soft and
/// nobody goes down for real. Skipping it leaves the teaching to the prompt cards (CombatPrompts) in the first fights.
/// </summary>
public partial class Campaign
{
    public const string YardOn = "ob.yard.on", YardDone = "ob.yard.done", YardSkipped = "ob.yard.skipped";
    public const string Holm = "Sergeant Holm";
    public int YardLessons { get; private set; }
    public string YardLesson { get; private set; } = "";
    public bool YardRunning { get; private set; }
    public EnemyAI YardKnight { get; private set; }
    public Breakable YardPanel { get; private set; }

    /// <summary>Tests: a campaign that runs no chapter (so only the yard plays).</summary>
    public static Campaign DebugIdle(Node root, Remiris.Player.PlayerController kid)
    {
        if (Instance != null && IsInstanceValid(Instance)) Instance.Shutdown();
        var c = new Campaign { Name = "Campaign", _kid = kid, _root = root };
        root.AddChild(c);
        return c;
    }

    /// <summary>Tests: put Holm's yard at a spot and watch for the player.</summary>
    public void DebugYardAt(Vector3 at) => YardWatch(_gen, at);

    /// <summary>Holm waits at the gate until the player comes close (then the yard runs) or Act 1 moves on.</summary>
    async void YardWatch(int g, Vector3 at)
    {
        _dialogueIds ??= new HashSet<string>(Dialogue.Ids());
        if (StoryFlags.Has(YardDone) || StoryFlags.Has(YardSkipped) || !_dialogueIds.Contains("ob_yard_intro")) return;
        var holm = YardHolm(at);
        while (Alive(g) && IsInstanceValid(holm) && !StoryFlags.Has("campaign.awakened"))
        {
            if (!Talking && !YardRunning && _kid != null && YardSeats().Any(s => Flat(holm.GlobalPosition - s.GlobalPosition) < Constants.YardCallRange))
            {
                await HolmYard(g, holm);
                break;
            }
            await Frame();
        }
    }

    Node3D YardHolm(Vector3 at)
    {
        var npc = new Node3D { Name = "Holm" };
        npc.SetMeta("who", Holm);
        AddChild(npc);
        npc.GlobalPosition = Clear(at);
        var rig = HumanRig.MakeNpc(npc, 1.82f, new HumanRig.Look { Shirt = new Color("#5E6066"), Pants = new Color("#2A2A30"), Tabard = new Color("#2E4A6B"), Beard = "moustache", Hair = new Color("#5A4A3A") });   // Oriid card 12/09: sergeant helm and tabard over mail
        Remiris.Art.ProxyRig.Dress(rig, "holm");   // v9 art swap (DRAFT)
        npc.AddChild(new Label3D
        {
            Text = Holm, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 36, PixelSize = 0.004f, OutlineSize = 8,
            Position = new Vector3(0, 2.2f, 0), Modulate = new Color(0.95f, 0.95f, 1f),
        });
        Speakers.Add(npc);
        return npc;
    }

    /// <summary>One of Holm's lines said over the fight without stopping it (the subtitle line).</summary>
    void HolmSays(string id, int node = 0)
    {
        var errs = new List<string>();
        var d = Dialogue.Load(id, errs);
        if (d == null) return;
        var s = new Dialogue.Session(d);
        for (int i = 0; i < node && !s.Done; i++) s.Choose(0);
        if (!s.Done) Ui.Subtitle($"{Holm}: \"{s.Line}\"");
    }

    async Task<bool> YardWait(int g, System.Func<bool> done, float seconds, System.Action each = null)
    {
        float t = 0f;
        while (Alive(g) && t < seconds)
        {
            if (_skip) { _skip = false; return false; }
            if (done()) return true;
            foreach (var s in YardSeats()) s.Health.SetCurrent(Mathf.Max(s.Health.Current, s.Health.MaxHealth * 0.3f));   // bouts, not fights (both players in co-op)
            each?.Invoke();
            t += (float)GetProcessDeltaTime();
            await Frame();
        }
        return false;
    }

    async Task HolmYard(int g, Node3D holm)
    {
        YardRunning = true;
        await Scene(g, YardTalk("ob_yard_intro"), Holm);
        if (!Alive(g) || !StoryFlags.Has(YardOn)) { YardRunning = false; return; }
        foreach (var s in YardSeats())
            if (s.Combat.Weapon == null)
            {   // "Take the practice blade." (one each in co-op)
                var inv = s.Inventory;
                var blade = Remiris.Items.ItemDatabase.Create(Remiris.Items.ItemDatabase.StreetCleaver);
                if (inv.TryAdd(blade)) { inv.EquipTo(blade, Remiris.Inventory.EquipSlot.LeftHand); s.Combat.ApplyWeapon(blade.Def); }
            }
        var toHolm = holm.GlobalPosition - _kid.GlobalPosition; toHolm.Y = 0f;
        var side = toHolm.LengthSquared() > 0.01f ? toHolm.Normalized() : Vector3.Forward;
        var kAt = _kid.GlobalPosition + side * 2.2f;
        var knight = YardKnight = EnemyAI.Spawn(_root, "cultist", Clear(kAt), Mathf.Atan2(side.X, side.Z), tag: "yard");
        knight.PostureOverride = true;   // v10 RAM-12: a cultist is fodder, but Holm's sparring knight teaches the guard break
        knight.Health.MaxHealth = 4000f; knight.Health.Heal(4000f);
        knight.Freeze_(true);
        knight.OnAttackLanded += (_, _) => { };
        // practice blades: the knight's blows land soft, through the usual block and parry (on each player in co-op)
        var seats = YardSeats();
        var prevOverrides = new Dictionary<Remiris.Player.PlayerController, System.Func<float, Vector3, Node, bool>>();
        foreach (var s in seats)
        {
            var who = s;
            prevOverrides[who] = who.HitOverride;
            who.HitOverride = (dmg, kb, src) =>
            {
                if (src != knight || _softHit) return false;
                _softHit = true; who.TakeHit(dmg * Constants.YardKnightDamageMult, kb * 0.5f, src); _softHit = false;
                return true;
            };
        }
        void Spar()
        {
            if (!IsInstanceValid(knight) || knight.State == AiState.Windup || knight.State == AiState.Strike) return;
            knight.ForceMoveId = "slash";
            if (seats.Count > 1) knight.Target = Remiris.Coop.CoopWorld.Nearest(GetTree(), knight.GlobalPosition, _kid);   // he spars whoever is closest
        }
        int Sum(System.Func<Remiris.Player.PlayerController, int> f) => seats.Where(IsInstanceValid).Sum(f);

        // 1. the string
        YardLesson = "string";
        await Scene(g, YardTalk("ob_yard_string"), Holm);
        int fin0 = Sum(s => s.Combat.FinishersStarted);
        await YardWait(g, () => Sum(s => s.Combat.FinishersStarted) > fin0, Constants.YardLessonSeconds);
        YardLessons++;

        // 2. the parry: he swings now
        YardLesson = "parry";
        await Scene(g, YardTalk("ob_yard_parry"), Holm);
        int par0 = Sum(s => s.Parries);
        knight.Target = _kid; knight.Freeze_(false);
        await YardWait(g, () => Sum(s => s.Parries) > par0, Constants.YardLessonSeconds, Spar);
        YardLessons++;

        // 3. the break
        YardLesson = "break";
        knight.Freeze_(true);
        await Scene(g, YardTalk("ob_yard_break"), Holm);
        knight.Freeze_(false);
        int br0 = knight.PostureBreaks;
        await YardWait(g, () => knight.PostureBreaks > br0, Constants.YardLessonSeconds, Spar);
        if (knight.PostureBreaks == br0) knight.AddPosture(knight.PostureMax * 2f, _kid);   // Holm knocks him off balance for you
        YardLessons++;

        // 4. the finisher, said over the fight while he reels
        YardLesson = "finish";
        StoryFlags.Set("scene.ob_yard_finish");   // the solo flag either way (the two-player file replaces it one for one)
        HolmSays(YardTalk("ob_yard_finish"), 0);
        int cr0 = knight.Crushes;
        await YardWait(g, () => knight.Crushes > cr0, Constants.YardLessonSeconds, () =>
        {
            if (!knight.PostureBroken) knight.AddPosture(knight.PostureMax * 2f, _kid);   // he stays open until you finish him
            knight.Freeze_(true);
        });
        if (knight.Crushes > cr0) HolmSays(YardTalk("ob_yard_finish"), 1);
        YardLessons++;
        knight.Freeze_(true);
        await YardWait(g, () => false, 1.2f);

        // 5. the cracked panel
        YardLesson = "wall";
        var panelAt = _kid.GlobalPosition - side * 2.4f;
        YardPanel = YardWall(panelAt, side);
        if (IsInstanceValid(knight)) knight.QueueFree();
        await Scene(g, YardTalk("ob_yard_wall"), Holm);
        await YardWait(g, () => YardPanel == null || !IsInstanceValid(YardPanel) || YardPanel.Broken, Constants.YardLessonSeconds);
        YardLessons++;

        foreach (var kv in prevOverrides) if (IsInstanceValid(kv.Key)) kv.Key.HitOverride = kv.Value;
        StoryFlags.Set(YardDone);
        YardLesson = "done";
        YardRunning = false;
    }
    /// <summary>v9 co-op: Holm's two-player file when two are in and it is loaded (Claude/story/Coop_text_v1_OPTION.md).</summary>
    string YardTalk(string id) => Remiris.Coop.CoopText.TalkFor(id, _dialogueIds.Contains);
    bool _softHit;
    /// <summary>v9 co-op: everyone in Holm's yard (the story player alone when solo).</summary>
    List<Remiris.Player.PlayerController> YardSeats() => Remiris.Coop.CoopWorld.Seats(GetTree(), _kid);

    Breakable YardWall(Vector3 at, Vector3 facing)
    {
        var body = new StaticBody3D { Name = "YardPanel" };
        var size = new Vector3(2.2f, 2.4f, 0.4f);
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.62f, 0.56f, 0.48f), Roughness = 0.9f } });
        _root.AddChild(body);
        body.GlobalPosition = new Vector3(at.X, _kid.GlobalPosition.Y + 1.2f, at.Z);
        if (facing.LengthSquared() > 0.01f) body.LookAt(body.GlobalPosition + facing, Vector3.Up);
        var b = new Breakable { Name = "Breakable", Mat = StructMat.Stone, Cracked = true };
        body.AddChild(b);
        return b;
    }
}
