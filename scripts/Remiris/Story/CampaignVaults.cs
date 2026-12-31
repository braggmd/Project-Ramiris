using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>12/30 [DRAFT - Claude]: the three vaults are places (Levels/VaultStair.cs), raised for the scholar's talk at the foot of the
/// stair. Each line read plays the vault's own talk (mb_vault_*, written long ago and never heard), pays a fragment of the Field Grammar
/// and a piece of rare material, and is kept: a defeat or a save comes back to the hall with that vault already read.
/// Kept for later talks: vaults.shut_in (the key was turned on the hunters).</summary>
public partial class Campaign
{
    public const string VaultTalk = "mb_vault_stair";
    public VaultStair Vaults { get; private set; }
    static readonly (string Talk, string Fight, string Pay)[] VaultRows = { ("mb_vault_veil", "enc_3_02a", "veilshard"), ("mb_vault_sunscar", "enc_3_02b", "aetherium"), ("mb_vault_mire", "enc_3_02c", "teraforge") };
    Vector3 _vaultHome; float _vaultYaw; bool _vaultHomeSet;

    /// <summary>12/31: the thing lying in this place speaks and prompts through the campaign.</summary>
    void HookToken(TokenPiece t)
    {
        if (t == null) return;
        t.Tell = Say; t.Prompt = line => { if (Ui != null) Ui.Prompt = line; };
    }

    async Task RaiseVaults(int g, Vector3 at)
    {
        CloseVaults();
        if (!_vaultHomeSet) { _vaultHome = _kid.GlobalPosition; _vaultYaw = _kid.Rotation.Y; _vaultHomeSet = true; }
        await CoverForBuild(g, "vault stair");
        if (Alive(g))
        {
            FreeWaiter(); ClearMarkers();
            Vaults = VaultStair.Raise(_root, Center + WorldHome.Lift + new Vector3(0f, 60f, -7400f), _kid);
            Vaults.Tell = Say; HookToken(Vaults.SealPiece);
            Vaults.Prompt = line => { if (Ui != null) Ui.Prompt = line; };
            Vaults.SpawnFoe = (def, where, tag) =>
            {
                var e = EnemyAI.Spawn(_root, def, where, 0f, null, tag);
                Enemies.Add(e); HookThrallHits(e, def);
                return e;
            };
            for (int i = 0; i < VaultRows.Length; i++) if (StoryFlags.Has("scene." + VaultRows[i].Talk)) Vaults.Known((VaultStair.Kind)i);
            Speakers.Add(Vaults.Scholar);
            await Frame(); await Frame();
            if (Alive(g) && IsInstanceValid(Vaults)) { _kid.RespawnAt(Vaults.W(at + Vector3.Up * 0.05f), 0f); _kid.SetReturnPoint(_vaultHome, _vaultYaw); }
        }
        Remiris.UI.LoadVeil.LiftWhenSettled("vault stair");
    }

    async Task VaultsOpen(int g)
    {
        if (!StoryFlags.Has("scene." + VaultTalk)) await RaiseVaults(g, VaultStair.StartAt);
    }

    async Task VaultsRun(int g)
    {
        bool fresh = Vaults != null && IsInstanceValid(Vaults);
        while (Alive(g))
        {
            ClearEnemies();
            if (!fresh) await RaiseVaults(g, VaultStair.StartAt);
            fresh = false;
            if (!Alive(g) || Vaults == null || !IsInstanceValid(Vaults)) return;
            StoryAwareness.NewFight(_kid);
            FightObjective = StoryDraft.VaultGoal;
            Fighting = true; _died = false; HuntAll = false;
            var read = new Queue<VaultStair.Kind>();
            Vaults.OnRead = read.Enqueue;
            Vaults.Begin();
            while (Alive(g) && !_died && IsInstanceValid(Vaults) && !Vaults.Gone)
            {
                if (_skip) { _skip = false; Vaults.DebugSettle(); break; }
                if (read.Count > 0) { await VaultRead(g, read.Dequeue()); continue; }
                bool all = Vaults.ReadCount == Vaults.Vaults.Count;
                Objective = all ? StoryDraft.VaultLeave : $"{StoryDraft.VaultGoal} · {string.Format(StoryDraft.VaultCount, Vaults.ReadCount, Vaults.Vaults.Count)}";
                if (all && _markers.Count == 0) Marker(Vaults.W(VaultStair.StairAt), new Color("#F2C94C"), "");
                await Frame();
            }
            Fighting = false; ClearMarkers();
            if (!Alive(g) || !IsInstanceValid(Vaults)) return;
            if (!_died) break;
            await StoneWait(g);   // the stone's few seconds, then the hall again with every line so far kept
            ClearEnemies(); CloseVaults();
            Remiris.Story.DefeatRules.NewFight();
            Restarts++; _died = false;
        }
        if (!Alive(g)) return;
        for (int i = 0; i < VaultRows.Length && Alive(g); i++) if (!StoryFlags.Has("scene." + VaultRows[i].Talk)) await VaultRead(g, (VaultStair.Kind)i);   // the story skip
        if (Vaults.ShutIn > 0) StoryFlags.Set("vaults.shut_in");
        ClearEnemies();
        GD.Print($"[vaults] read={Vaults.ReadCount} shutin={Vaults.ShutIn} calls={Vaults.CastCalls} pecked={Vaults.WardenPecked:0} mirror={Vaults.MirrorTurns} fire={Vaults.FireRead} burned={Vaults.HulksBurned:0} splash={Vaults.Splashes} stabbed={Vaults.JawsStabbed:0} t={Vaults.Seconds:0}s");
        await CoverForBuild(g, "vault stair");
        if (Alive(g)) { _kid.RespawnAt(_vaultHome + Vector3.Up * 0.05f, _vaultYaw); _kid.SetReturnPoint(_vaultHome + Vector3.Up * 0.05f, _vaultYaw); }
        CloseVaults(); _vaultHomeSet = false;
        Remiris.UI.LoadVeil.LiftWhenSettled("vault stair");
        await Frame();
    }

    /// <summary>One line read: whatever is loose holds still for the words, then the pay.</summary>
    async Task VaultRead(int g, VaultStair.Kind k)
    {
        var row = VaultRows[(int)k];
        if (StoryFlags.Has("scene." + row.Talk)) return;
        var held = Vaults != null && IsInstanceValid(Vaults) ? Vaults.Loose().ToList() : new List<EnemyAI>();
        foreach (var e in held) e.Freeze_(true);
        await Scene(g, row.Talk, "");
        if (!Alive(g)) return;
        foreach (var e in held) if (IsInstanceValid(e) && !e.HasMeta("vault_quiet")) e.Freeze_(false);
        StoryFlags.Set("scene." + row.Talk);
        if (Encounters.Get(row.Fight) != null && !Encounters.Over(row.Fight)) Encounters.Report(row.Fight, "won");   // the act's own encounter is this vault
        for (int i = 0; i < GrammarFragments; i++) if (!StoryFlags.Has(FlagGrammar + i)) { StoryFlags.Set(FlagGrammar + i); break; }
        Remiris.Systems.Items.Give(row.Pay); _kid.Health.Heal(Constants.VaultHeal);
        _kid?.Post($"Field Grammar {GrammarPct()}% · {Remiris.Systems.Items.Get(row.Pay)?.Name}");
        Remiris.Systems.QuestCampaign.Poke();
    }

    void CloseVaults()
    {
        if (Vaults != null && IsInstanceValid(Vaults)) { Speakers.Remove(Vaults.Scholar); Vaults.QueueFree(); }
        Vaults = null;
    }
}
