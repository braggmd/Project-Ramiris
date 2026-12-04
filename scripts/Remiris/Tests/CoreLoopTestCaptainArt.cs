using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.Combat;

namespace Remiris.Tests;

/// <summary>v9 Warden captains (DRAFT, art thread 12/04): Ysgar, Hessa and Korrund wear their own bodies on the Warden clips,
/// play their duel moves, and fight their last duels in their own arenas. Tag: captainart.</summary>
public partial class CoreLoopTest
{
    async Task CaptainArtTests()
    {
        const string tag = "captainart";
        ReleaseAll();
        var std = new[] { "idle", "windup", "perilous", "strike", "broken", "finisher" };
        bool clips = ProxyFoe.Captains.All(c => CombatAnim.Get($"EN_captain_{c}_challenge") != null && CombatAnim.Get($"EN_captain_{c}_spare") != null && CombatAnim.Get($"EN_captain_{c}_last_stand") != null)
            && CombatAnim.Get("EN_captain_hessa_horn") != null && CombatAnim.Get("EN_captain_korrund_brace") != null;
        Check(clips, "captainart each captain has its duel clips (challenge, one mercy, last stand; Hessa's horn, Korrund's brace)", $"clips={clips}", tag);

        bool body = true, drop = true; string bs = "no proxy set", ds = "no proxy set";
        if (ProxyArt.On && ProxyArt.Has("anim/captain_hessa_anims.glb"))
        {
            var home = new Vector3(0f, 0f, 40f);
            var w = EnemyAI.Spawn(_main, "thrall_warden", home, Mathf.Pi); await Frames(2);
            w.WardenId = "hessa"; var look = ProxyFoe.DressCaptain(w); await Frames(2);
            var ap = look == null ? null : CombatAnim.FindPlayer(look.Model);
            bool dropIn = ap != null && std.All(st => ap.HasAnimation($"EN_warden_{st}"));
            bool horn = ProxyFoe.PlayCaptain(w, "horn"), noBrace = !ProxyFoe.PlayCaptain(w, "brace");
            var plain = EnemyAI.Spawn(_main, "thrall_warden", home + new Vector3(4f, 0f, 0f), Mathf.Pi); await Frames(2);
            plain.WardenId = "west_road"; bool notCaptain = ProxyFoe.DressCaptain(plain) == null && !ProxyFoe.PlayCaptain(plain, "challenge");
            body = look != null && look.File == "captain_hessa_anims.glb" && dropIn && horn && noBrace && notCaptain;
            bs = $"file={look?.File} wardenClips={dropIn} horn={horn} noBraceForHessa={noBrace} plainWardenUntouched={notCaptain}";
            w.QueueFree(); plain.QueueFree(); await Frames(1);
        }
        Check(body, "captainart a named captain wears its own body on the six Warden clips and plays its duel moves; a plain Warden is untouched (when unpacked)", bs, tag);

        if (ProxyArt.On && ProxyArt.Has("pieces/AR_duel_korrund.glb"))
        {
            var root = new Node3D(); _main.AddChild(root);
            bool arenas = ProxyFoe.Captains.All(c => ProxyProps.Arena(root, "duel_" + c) != null);
            Node3D Put(string id) { var x = ProxyArt.Make($"pieces/{id}.glb"); root.AddChild(x); ProxyProps.Rest(x); return x; }
            bool Vis(Node3D x, string n) => x.FindChild(n, true, false) is Node3D d && d.Visible;
            var horn = Put("DU_hes_horn"); bool hidden = !Vis(horn, "dropped"); ProxyProps.SetState(horn, "dropped"); bool dropped = hidden && Vis(horn, "dropped");
            var gate = Put("DU_kor_gate"); ProxyProps.SetState(gate, "fell"); bool fell = Vis(gate, "broken") && !Vis(gate, "leaf");
            var bell = Put("DU_ysg_bell_frame"); ProxyProps.SetState(bell, "ringing"); bool rings = Vis(bell, "rings");
            drop = arenas && dropped && fell && rings; ds = $"arenas={arenas} hornDropped={dropped} gateFell={fell} bellRings={rings}";
            root.QueueFree(); await Frames(1);
        }
        else drop = new[] { "duel_ysgar", "duel_hessa", "duel_korrund" }.All(ProxyProps.Arenas.ContainsKey);
        drop = drop && ProxyProps.For("dais_volt") == "KC_dais_volt" && ProxyProps.For("dais_dawn") == "KC_dais_dawn";   // Keeper daises for combat's Keeper fights
        Check(drop, "captainart each captain has a last-duel arena: Ysgar's bell rings, Hessa's horn drops, Korrund's gate falls", ds, tag);
    }
}
