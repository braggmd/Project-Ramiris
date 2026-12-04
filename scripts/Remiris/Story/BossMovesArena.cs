using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Story;

/// <summary>
/// v9 combat round 6: the big fights use their arena's chemistry (elements thread, Levels/BossArenaChemistry.cs, vault
/// Claude/systems/Boss_arena_chemistry_v1_OPTION.md) [DRAFT - Claude, PROTOTYPE numbers in Constants]. The arena owns the
/// world (paint, props, notes); the fight owns damage and staggers. Every check is per seat, so player 2 is the same.
/// - Cassius: ice a player froze, or a standing pillar between the seat and the door, holds that seat against the seal
///   pull; a live runnel under him shocks his posture; the priests' crafts (sludge tide, dimmed landing) run on the arena.
/// - The priests: the Mender's regrowth fails once any sludge is washed clean; a lit bale scatters the Shepherd's flock;
///   in the Chandler's dark a seat out of the light gets no tell text.
/// - Wade: ice under his charge sends him sliding past (a miss and a posture blow); standing in his own well's puddle in
///   plate, a live charge stuns him.
/// - The Celestial: a seat beside a stopped prop presses Use to throw it; it lands as its element and hurts the body.
/// </summary>
public partial class BossMoves
{
    public BossArenaChemistry Arena { get; private set; }
    public int RunnelShocks { get; private set; }
    public int PlateShocks { get; private set; }
    public int Slides { get; private set; }
    public int PropHits { get; private set; }
    public int SealHeld { get; private set; }
    public int FlockScattered { get; private set; }
    float _arenaShockCd;

    /// <summary>Hook a built arena to this fight: it follows the stages and moves, and the fight reads it back.</summary>
    public void UseArena(BossArenaChemistry a)
    {
        if (a == null) return;
        Arena = a;
        a.BossAt = () => IsInstanceValid(Body) ? Body.GlobalPosition : a.Centre;
        StageChanged += s => { if (IsInstanceValid(a)) a.SetStage(s); };
        a.Noted += OnArenaNote;
        // elements 12/04: the priest braziers follow the hand (a spent priest's brazier goes out)
        if (Data.Kind == "archon") a.PriestLivesOverride = Lives;
        a.RelightBraziers();
        PriestSpent += id => { if (IsInstanceValid(a)) a.PutOut(id); };
        if (Stage != 0) a.SetStage(Stage);
    }

    /// <summary>Build the fight's arena round the body and hook it (part: the Celestial's "tier2" or "tier3").</summary>
    public BossArenaChemistry BuildArena(Vector3 centre, string part = "", float yawDeg = 0f)
    {
        if (!Body.IsInsideTree()) return null;
        string id = Data.Id.StartsWith("celestial") ? "celestial" : Data.Id;   // the land body and the puppet share the Celestial's arena
        if (id == "celestial" && part.Length == 0) part = Data.Id == "celestial_land" ? "tier3" : "tier2";
        var a = BossArenaChemistry.Build(Body.GetParent(), id, centre, part, yawDeg);
        UseArena(a);
        return a;
    }

    void ArenaMove(string id) { if (Arena != null && IsInstanceValid(Arena)) Arena.OnMove(id); }

    /// <summary>The seal or the well does not move a seat that stands on its own ice, or (the seal) behind a pillar.</summary>
    bool ArenaHolds(Vector3 seat, string kind)
    {
        if (Arena == null || !IsInstanceValid(Arena)) return false;
        bool held = Arena.Anchored(seat) || kind == "seal" && Arena.SealBlocked(seat);
        if (held) SealHeld++;
        return held;
    }

    /// <summary>In the Chandler's dark a seat out of the light reads no tell text (the sound still plays).</summary>
    public bool TellHidden => DarkTells();
    bool DarkTells() => Arena != null && IsInstanceValid(Arena) && Arena.Dark && _p != null && !Arena.LitAt(_p.GlobalPosition);

    /// <summary>The Mender's regrowth is lost once his sludge is washed clean.</summary>
    bool RegrowGone(string moveId) => moveId == "regrow_warden" && Arena is { RegrowLost: true } && IsInstanceValid(Arena);

    /// <summary>Wade's charge: ice under him sends him sliding past. True = the charge missed.</summary>
    bool SlidePast()
    {
        if (Arena == null || !IsInstanceValid(Arena) || Current?.Kind != "gap_close" && Current?.Kind != "rush") return false;
        if (!ElementWorld.Slippery(Body.GlobalPosition) && !ElementWorld.Slippery(_rushAim)) return false;
        Slides++;
        LastTell = "slides past on the ice";
        Body.AddPosture(Body.PostureMax * Constants.ArenaSlidePosture, null);
        return true;
    }

    void ArenaTick(float d)
    {
        if (Arena == null || !IsInstanceValid(Arena) || Body == null || !IsInstanceValid(Body)) return;
        _arenaShockCd = Mathf.Max(0f, _arenaShockCd - d);
        var cell = ElementWorld.CellAt(Body.GlobalPosition);
        if (_arenaShockCd <= 0f && cell is { Charge: > 0f })
        {
            var local = Arena.ToLocal(Body.GlobalPosition);
            bool runnel = Arena.Runnels.Any(r => r.Grow(0.5f).HasPoint(new Vector2(local.X, local.Z)));
            if (runnel)
            {   // Cassius in a live runnel: Volt bites him too
                RunnelShocks++; _arenaShockCd = Constants.ArenaShockEvery;
                Body.AddPosture(Body.PostureMax * Constants.ArenaRunnelPosture, null);
                LastTell = "the runnel bites him";
            }
            else if (Data.Id == "army_wade" && cell.IsWet)
            {   // Wade in his own puddle, in plate: the charge stuns him
                PlateShocks++; _arenaShockCd = Constants.ArenaShockEvery;
                Body.AddPosture(Body.PostureMax * Constants.ArenaPlatePosture, null);
                StatusHost.FindOn(Body)?.SetTimed(StatusIds.Stunned, 1, Constants.ArenaPlateStun);
                LastTell = "the charge runs through his plate";
            }
        }
        if (_arenaShockCd <= 0f && Data.Id == "hunt_chandler" && Arena.LiveAt(Body.GlobalPosition))
        {   // elements 12/04: the Chandler caught on a live walk in a surge
            _arenaShockCd = Constants.ArenaShockEvery;
            Body.AddPosture(Body.PostureMax * Constants.ArenaPlatePosture, null);
            LastTell = "the surge runs up through her";
        }
        if (Arena.Props.Count > 0) PropInputTick();
    }

    void PropInputTick()
    {
        foreach (var seat in Remiris.Coop.CoopWorld.Seats(GetTree(), _p).Where(IsInstanceValid))
        {
            string act = seat.IsSeat1 ? "Use" : "p2_Use";
            if (InputMap.HasAction(act) && Input.IsActionJustPressed(act)) ThrowProp(seat);
        }
    }

    /// <summary>A seat beside a stopped prop throws it at the body: it lands as its element and the hit hurts.</summary>
    public bool ThrowProp(Node3D seat)
    {
        if (Arena == null || !IsInstanceValid(Arena) || seat == null) return false;
        var prop = Arena.NearestProp(seat.GlobalPosition);
        if (prop == null) return false;
        Arena.Throw(prop, Body.GlobalPosition, seat);
        PropHits++;
        Body.Health.Damage(Body.Health.MaxHealth * Constants.ArenaPropDamage, seat);
        Body.AddPosture(Body.PostureMax * Constants.ArenaPropPosture, null);
        LastTell = "a stopped " + prop.Kind + " thrown back";
        return true;
    }

    void OnArenaNote(string what)
    {
        switch (what)
        {
            case "flock_scatter":   // a lit bale: the Shepherd's flock breaks and runs
                foreach (var e in Summoned.Where(e => IsInstanceValid(e) && !e.Health.IsDead && e.Kind == EnemyAI.ThrallKind.None))
                { e.Spook(Arena.Centre, Constants.ArenaFlockScatter); FlockScattered++; }
                break;
            case "tether_shock" when Data.Puppet:   // elements 12/04: Volt up a lit lamp's tether into the threads
                Body.AddPosture(Body.PostureMax * BossArenaChemistry.TetherPosture, null); LastTell = "the tether hums into its threads"; break;
            case "prop_released":   // Thrum looses a held prop at it from range: the same hit as a thrown one
                PropHits++;
                Body.Health.Damage(Body.Health.MaxHealth * Constants.ArenaPropDamage, _p);
                Body.AddPosture(Body.PostureMax * Constants.ArenaPropPosture, null);
                LastTell = "a held prop loosed into it"; break;
            case "regrow_lost": LastTell = "the sludge is washed out: no more regrowth"; break;
            case "pillars_fell": LastTell = "the pillars come down"; break;
        }
    }
}
