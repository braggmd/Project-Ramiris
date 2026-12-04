using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>v9 (OPTION, story thread's big fight scripts, Claude/scripts/big_fights/PLAY_WHEN.md): the gf_* beats around a
/// posture boss fight, read off the fight as it runs (BossMoves: stage, moves used, parries, health). Each beat plays
/// once (LevelBeats). The fight's mechanics are the combat thread's; this only listens. Attach after BossRunner.Attach.</summary>
public partial class FightBeats : Node
{
    public BossMoves Moves;
    public LevelBeats Beats { get; private set; }
    public string Short { get; private set; } = "";
    /// <summary>A move id's first use to the beat it plays (per boss short name).</summary>
    public static readonly Dictionary<string, Dictionary<string, string>> MoveBeats = new()
    {
        ["cas_door"] = new() { ["hand_of_five"] = "hand" },
        ["wade"] = new() { ["shield_wall"] = "guard", ["ground_well"] = "well", ["charge"] = "charge" },
        ["almoner"] = new() { ["ledger_call"] = "ledger", ["hostage_bind"] = "hostage", ["alms_storm"] = "storm" },
        ["shepherd"] = new() { ["crook_bind"] = "crook", ["release_warden"] = "warden", ["chain_hulk"] = "hulk" },
        ["mender"] = new() { ["skirler_flock"] = "flock", ["regrow_warden"] = "regrow", ["stitch"] = "stitch" },
        ["reader"] = new() { ["read_clause"] = "clause", ["copy_power"] = "copy", ["unwrite"] = "unwrite" },
        ["chandler"] = new() { ["lamps_out"] = "dark", ["false_dawn"] = "dawn", ["light_drink"] = "drink" },
        ["cel"] = new() { ["sweep"] = "game_sweep", ["mirror"] = "game_mirror", ["gather"] = "game_gather", ["lull"] = "game_lull",
                          ["swallow"] = "game_swallow", ["lure"] = "game_lure", ["fold"] = "game_fold" },
    };
    int _stage = -1, _spent;
    bool _hit, _dead, _quarter;
    readonly HashSet<string> _moves = new();

    public static string ShortOf(string bossId) => bossId switch
    {
        "archon_cassius" => "cas_door",
        "army_wade" => "wade",
        "celestial" => "cel",
        _ when bossId.StartsWith("hunt_") => bossId[5..],
        _ => "",
    };

    public static FightBeats Attach(Node parent, BossMoves moves, System.Func<Remiris.Player.PlayerController> player)
    {
        if (moves?.Data == null || ShortOf(moves.Data.Id) == "") return null;
        var fb = new FightBeats { Name = "FightBeats", Moves = moves, Short = ShortOf(moves.Data.Id) };
        fb.Beats = new LevelBeats { Name = "Beats", Player = player };
        fb.AddChild(fb.Beats);
        parent.AddChild(fb);
        if (fb.Short == "cas_door") KneelRing.Attach(parent, moves);   // integration glue: spared priests kneel; spent ones fade
        return fb;
    }

    string Id(string tail) => (Short == "cel" ? "gf_cel_" : "gf_" + Short + "_") + tail;
    bool Play(string tail) => tail.Length > 0 && Beats.Play(Id(tail));

    public override void _Process(double delta) => Step();

    /// <summary>Read the fight once (tests call it).</summary>
    public void Step()
    {
        if (Moves == null || !IsInstanceValid(Moves)) return;
        var body = Moves.Body;
        bool alive = body != null && IsInstanceValid(body) && body.Health != null && !body.Health.IsDead;
        if (_stage < 0)
        {
            _stage = 0;
            Play(Short switch { "cas_door" => "open", "wade" => "open", "cel" => "puppet", _ => "arena" });
            if (Short == "cel" && new[] { "saiya", "rhen", "kaelin", "lirael", "wade" }.Any(w => StoryFlags.Has($"comp.{w}.state=party") || StoryFlags.Has($"companion.{w}.recruited")))
                Play("puppet_companion");
        }
        if (Moves.Stage != _stage)
        {
            _stage = Moves.Stage;
            switch (Short, _stage)
            {
                case ("cas_door", 1): Play(Moves.PalmCount() > 0 ? "priests" : "alone"); break;
                case ("cas_door", 2): Play("pull"); break;
                case ("cas_door", 3): Play("mantle"); break;
                case ("wade", 1): Play("rows"); break;
                case ("cel", >= 1): Play("ultra"); break;
            }
        }
        if (MoveBeats.TryGetValue(Short, out var map))
            foreach (var (move, n) in Moves.Used)
                if (n > 0 && _moves.Add(move) && map.TryGetValue(move, out var tail)) Play(tail);
        if (Short == "cas_door" && (Moves.ParriesInRow >= 3 || Moves.ParryReels > 0)) Play("parries");
        if (Short == "cas_door" && Moves.Anchored > 0 && Moves.Used.ContainsKey("seal_pull")) Play("anchor");   // the first anchored seal pull
        if (Short == "cas_door" && Moves.Dazzles > 0 && _stage >= 3) Play("dazzle");   // the first Dawn cut through the mantle
        if (Short == "cas_door" && Moves.Spent.Count > _spent) { _spent = Moves.Spent.Count; Play("spend"); }   // a kneeling priest spent
        if (alive)
        {
            float frac = body.Health.Current / Mathf.Max(1f, body.Health.MaxHealth);
            if (!_hit && frac < 0.999f) { _hit = true; if (Short == "cel") Play("puppet_silent"); }
            if (!_quarter && frac <= 0.25f)
            {
                _quarter = true;
                Play(Short switch { "wade" => "helm", "cas_door" or "cel" => "", _ => "withdraw" });
            }
        }
        else if (!_dead && body != null)
        {
            _dead = true;
            if (Short is "cas_door" or "wade") Play("last");
        }
    }
}
