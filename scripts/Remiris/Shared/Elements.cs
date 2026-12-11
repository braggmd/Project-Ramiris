using System.Collections.Generic;
using System.Linq;
using Remiris.Tuning;

namespace Remiris.Shared;

/// <summary>The three element pairs (Oriid, v5). MMB toggles the side inside a pair, the mouse wheel cycles pairs.</summary>
/// <summary>v6: W = Aqua's own slot (the 7th wedge). It is not one of the three pairs (Pairs stays A, B, C).</summary>
public enum ElementPair { A, B, C, W }

/// <summary>One element as the player sees it. Id is the stable internal identifier (enum Polarity, never renamed);
/// everything a player reads comes from DisplayName / Role / Verb.</summary>
public readonly record struct ElementInfo(Polarity Id, string DisplayName, string Role, string Verb, ElementPair Pair, int Side);

/// <summary>
/// THE display-name table. Every element name the player sees (HUD, wheel, messages, debug menu) comes from here, so a
/// rename is a one-line change. Internal ids (enum Polarity, magazine/rack keys, audio ids, test names) stay stable.
/// Pairs, roles and names are Oriid's v5 design: Thermal = Hoarfrost (ice, internal Kinetic) / Pyre (fire, internal
/// Thermal); Radiant = Volt (electricity, Electrostatic) / Dawnlight (light + healing, Luminous); Gravitic = Draw
/// (gravity pull, Gravitational) / Thrum (gravity push heard as a hum, Resonant; Oriid card 12/11).
/// </summary>
public static class Elements
{
    public static readonly Dictionary<Polarity, ElementInfo> Table = new()
    {
        //                                       display name   role           verb (cast)       pair            side
        { Polarity.Kinetic,       new(Polarity.Kinetic,       "Hoarfrost",   "Ice",         "Frost",          ElementPair.A, 0) },
        { Polarity.Thermal,       new(Polarity.Thermal,       "Pyre",        "Fire",        "Ignite",         ElementPair.A, 1) },
        { Polarity.Electrostatic, new(Polarity.Electrostatic, "Volt",        "Electricity", "Shock",          ElementPair.B, 0) },
        { Polarity.Luminous,      new(Polarity.Luminous,      "Dawnlight",   "Light",       "Mend (heal)",    ElementPair.B, 1) },
        { Polarity.Gravitational, new(Polarity.Gravitational, "Draw",        "Gravity",     "Well (pull)",    ElementPair.C, 0) },
        { Polarity.Resonant,      new(Polarity.Resonant,      "Thrum",       "Repulsion",   "Repel (push)",   ElementPair.C, 1) },
        { Polarity.Aqua,          new(Polarity.Aqua,          "Aqua",        "Water",       "Douse (spray)",  ElementPair.W, 0) },   // v6 (Oriid A-1, tentative name)
    };

    /// <summary>Pair family names (Oriid v5). Also one line each to rename.</summary>
    public static readonly Dictionary<ElementPair, string> PairFamily = new()
    {
        { ElementPair.A, "Thermal" },
        { ElementPair.B, "Radiant" },
        { ElementPair.C, "Gravitic" },
        { ElementPair.W, "Water" },   // v6: Aqua's slot has no pair partner
    };

    public static readonly ElementPair[] Pairs = { ElementPair.A, ElementPair.B, ElementPair.C };

    /// <summary>Radial wheel order, clockwise from the top: A0 A1 B0 B1 C0 C1 (two wedges per pair), then Aqua. (Oriid WB-G10): the 7th slot (Aqua) is appended after the three pairs - no other layout change.</summary>
    /// <summary>v6.1 (Oriid via Framer, wheel option A): slot / hotkey order, clockwise starting lower-left:
    /// 1 Hoarfrost, 2 Pyre (Thermal on the left), 3 Dawnlight, 4 Volt (Radiant on top), 5 Thrum, 6 Draw (Gravitic on the right),
    /// 7 Aqua alone at the bottom. Index i = hotkey i + 1.</summary>
    public static readonly Polarity[] WheelOrder = { Polarity.Kinetic, Polarity.Thermal, Polarity.Luminous, Polarity.Electrostatic, Polarity.Resonant, Polarity.Gravitational, Polarity.Aqua };
    /// <summary>v6: number of wheel slots (7).</summary>
    public static int WheelSlots => WheelOrder.Length;

    public static ElementInfo Get(Polarity p) => Table[p];
    /// <summary>12/04: a power from data, by its internal id or the name the player reads ("Thermal" or "Pyre").</summary>
    public static bool TryParse(string s, out Polarity p)
    {
        p = default;
        if (string.IsNullOrWhiteSpace(s)) return false;
        if (System.Enum.TryParse(s.Trim(), true, out p) && System.Enum.IsDefined(p)) return true;
        foreach (var (id, e) in Table) if (string.Equals(e.DisplayName, s.Trim(), System.StringComparison.OrdinalIgnoreCase)) { p = id; return true; }
        return false;
    }
    public static string Name(Polarity p) => Table[p].DisplayName;
    public static string Role(Polarity p) => Table[p].Role;
    public static string Verb(Polarity p) => Table[p].Verb;
    /// <summary>"Thermal (Fire)" - the standard way to print an element.</summary>
    public static string Label(Polarity p) => $"{Table[p].DisplayName} ({Table[p].Role})";
    public static ElementPair PairOf(Polarity p) => Table[p].Pair;
    public static int SideOf(Polarity p) => Table[p].Side;
    public static Polarity At(ElementPair pair, int side) => pair == ElementPair.W ? Polarity.Aqua : Table.Values.First(e => e.Pair == pair && e.Side == side).Id;
    public static Polarity Partner(Polarity p) => PairOf(p) == ElementPair.W ? p : At(PairOf(p), 1 - SideOf(p));
    public static int WheelIndex(Polarity p) => System.Array.IndexOf(WheelOrder, p);
    public static string Family(ElementPair pair) => PairFamily[pair];
    public static string PairName(ElementPair pair) => $"{PairFamily[pair]}: {Name(At(pair, 0))} / {Name(At(pair, 1))}";
    public static string PairRoles(ElementPair pair) => $"{Role(At(pair, 0))} / {Role(At(pair, 1))}";
}

public enum AbilityKind { Cast, Passive, Embodied }

/// <summary>One ability an element has (or will have). Oriid: every power grows and gains abilities over the game, so
/// each element owns a list. Only entries with UnlockedAtStart are live in this build; the rest are parked ideas.</summary>
public sealed record AbilityDef(string Id, string Name, AbilityKind Kind, string Summary, bool UnlockedAtStart = true, bool Ranged = false);

/// <summary>
/// Per-element ability lists (early versions). The caster dispatches the first unlocked Cast ability; passives are
/// checked by id (PolarityCaster.HasAbility). Add new abilities here, then a handler in PolarityCaster.
/// </summary>
public static class ElementAbilities
{
    public static readonly Dictionary<Polarity, List<AbilityDef>> Table = new()
    {
        { Polarity.Kinetic, new() {
            new("ice_frost", "Frost", AbilityKind.Cast, "Chill -> freeze organics; frost damage over time (organics only)", Ranged: true),
            new("ice_quench", "Quench", AbilityKind.Passive, "Frost cools burning objects down the heat ladder and freezes surface water"),
            new("ice_embodied", "Momentum", AbilityKind.Embodied, "Swings knock back, sprint barges NPCs/props aside, weapon +25%"),
        } },
        { Polarity.Thermal, new() {
            new("fire_ignite", "Ignite", AbilityKind.Cast, "Heat ladder heated -> smolder -> burn; burn damage only on things that can catch fire", Ranged: true),
            new("fire_spread", "Spread", AbilityKind.Passive, "Burning hosts spread heat to flammable neighbours; wet -> steam, pitch flashes"),
            new("fire_embodied", "Pyre", AbilityKind.Embodied, "Heat trail, flammable aura (ignites flammables, pitch flashes), flame weapon"),
        } },
        { Polarity.Electrostatic, new() {
            new("elec_shock", "Shock", AbilityKind.Cast, "Damage + stun living targets; consumes loaded charge for bonus damage", Ranged: true),
            new("elec_arc_walk", "Arc walk", AbilityKind.Passive, "The shock walks through metal and wet hosts to their neighbours"),
            new("elec_embodied", "Static skin", AbilityKind.Embodied, "Unlimited wall-run, shock weapon (stuns), grab immunity"),
            new("elec_load", "Load", AbilityKind.Cast, "Crouched cast: quietly loads charge onto the target, no damage (Shock and Discharge spend it). Back by Oriid's card 2026-12-03", Ranged: true),
        } },
        { Polarity.Luminous, new() {
            new("light_mend", "Mend", AbilityKind.Cast, "Heal yourself and allies in an area at the aim point", Ranged: true),
            new("light_reveal", "Reveal", AbilityKind.Passive, "Minor side effect: the light pulse reveals (and dazzles non-allies) in line of sight"),
            new("light_embodied", "Become light", AbilityKind.Embodied, "x2.5 speed, x3 jump, intangible, scale walls"),
            new("light_shroud", "Shroud", AbilityKind.Cast, "Crouched cast: a darkness volume at the aim point that hides whoever stands in it. Back by Oriid's card 2026-12-03", Ranged: true),
            new("light_careless", "Careless flare", AbilityKind.Passive, "A full-charge Mend flares hard enough to dim your own sight for a moment. Back by Oriid's card 2026-12-03"),
        } },
        { Polarity.Gravitational, new() {
            new("grav_well", "Well", AbilityKind.Cast, "Pull loose bodies toward the aim point; a conduit hit is welded quiet", Ranged: true),
            new("grav_embodied", "Anchor", AbilityKind.Embodied, "Heavy: knockback on you x0.2, you shove props harder"),
        } },
        { Polarity.Resonant, new() {
            new("res_repel", "Repel", AbilityKind.Cast, "Push the hit body away; on open ground a hill repels everything around", Ranged: true),
            new("res_unbind", "Unbind", AbilityKind.Passive, "A conduit hit is unbound (rings pulses); a crystal is detuned; a welded prop is released"),
            new("res_embodied", "Float", AbilityKind.Embodied, "Low gravity: jump higher and further, drift in free fall"),
            new("res_weld_prop", "Weld prop", AbilityKind.Cast, "Crouched cast: locks a loose prop in place (a foe is pinned for a moment). Back by Oriid's card 2026-12-03", Ranged: true),
        } },
        { Polarity.Aqua, new() {   // v6 (Oriid A-1): water - Framer's glyph skills Douse / Tide
            new("aqua_douse", "Douse", AbilityKind.Cast, "Spray water: Wet (Volt conducts further, Hoarfrost freezes at once), mud on dirt, puts out fire", Ranged: true),
            new("aqua_tide", "Tide", AbilityKind.Embodied, "Water body: faster, cannot burn, soaks foes it brushes and puts out fire it touches"),
        } },
    };

    public static AbilityDef Primary(Polarity p) => Table[p].FirstOrDefault(a => a.Kind == AbilityKind.Cast && a.UnlockedAtStart);
    public static AbilityDef EmbodiedOf(Polarity p) => Table[p].FirstOrDefault(a => a.Kind == AbilityKind.Embodied);
}

/// <summary>F2 debug menu switches (static so they survive F5/F6 scene loads). Tests reset them.</summary>
public static class DebugSettings
{
    public static bool GodMode;
    public static bool UnlimitedPowers;
    public static bool InfiniteStamina;
    public static bool InfiniteEmbodied;
    /// <summary>Embodied duration override in seconds; 0 = use LiveTuning.EmbodiedDuration.</summary>
    public static float EmbodiedDurationOverride;
    public static bool Noclip;
    public static bool ShowFps;
    /// <summary>v5.6 debug HUD (F3 / F2 menu, off by default): vitals panel in child mode, the Prologue status line, enemy state labels, FPS.</summary>
    public static bool DebugHud;
    public static bool ZoneDebugDraw;
    /// <summary>v7.1 F2 option. World lines for the reticle, player look, movement, teleport landing, and the AI's last sight result. Off by default. Not a proof of AI behavior.</summary>
    public static bool SightLines;
    /// <summary>v7.5 N7. Sight cones, live-brain tags, and yard tags stay off until F2 or the F5 overlay asks for them.</summary>
    public static bool AiCones;
    public static bool AiBrainLabels;
    public static bool AiYardLabels;
    public static bool AiAllCompact;
    public static bool AiOff;
    public static bool AiIgnorePlayer;
    public static ulong AiFocusId;
    public static float TimeScale = 1f;
    /// <summary>v5.7 (Oriid) F2 > Child mode options: the kid casts powers (and reloads magazines). Off by default.</summary>
    public static bool KidHasPowers;
    /// <summary>v5.7 F2 > Child mode options: the kid gets the adult parkour (wall run / kick / catch, adult ledge reach).</summary>
    public static bool KidAdultParkour;
    /// <summary>v7.2 F1 / F2 "Debug Godmode" bundle. The flag is the preset, not a second set of cheats.</summary>
    public static bool GodmodePreset;
    /// <summary>PROTOTYPE [GUESS]. F2 control <c>DebugKit</c> (button id <c>debugkit</c>). Off: the player starts with the Street Cleaver only. On: the start loads the debug kit.</summary>
    public static bool DebugKit;

    public static void Reset()
    {
        GodMode = UnlimitedPowers = InfiniteStamina = InfiniteEmbodied = Noclip = ShowFps = ZoneDebugDraw = DebugHud = SightLines = false;
        AiCones = AiBrainLabels = AiYardLabels = AiAllCompact = AiOff = AiIgnorePlayer = false;
        AiFocusId = 0;
        KidHasPowers = KidAdultParkour = GodmodePreset = DebugKit = false;
        EmbodiedDurationOverride = 0f; TimeScale = 1f;
        Godot.Engine.TimeScale = 1.0;
    }
}
