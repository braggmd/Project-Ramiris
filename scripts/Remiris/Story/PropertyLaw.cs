using Godot;
using Remiris.Player;
using Remiris.World;

namespace Remiris.Story;

/// <summary>v9 world chemistry (OPTION, 12/03): property the player breaks or burns is a crime for <see cref="Law"/>.
/// Owned breakables only (Breakable.Owned). The crime follows crimes.json: crates, stalls, tents and fences are
/// "break_prop"; rebuilt stone, metal and glass are "break_rebuilt"; anything that broke while burning is "arson".
/// One fire is one arson: more buildings lost to the same blaze inside ArsonWindow add nothing (crimes.json's perSpread
/// is not read yet). Fire remembers who lit it as it spreads (ElementCell.By), so a meadow lit by the player that
/// burns a stockade is still the player's arson. Nothing happens unless the law is running (Law.Current).</summary>
public static class PropertyLaw
{
    public const float ArsonWindow = 20f;
    static bool _hooked;
    static double _lastArson = -1e9;
    public static int Committed { get; private set; }
    public static string LastCrime { get; private set; } = "";

    public static void Hook()
    {
        if (_hooked) return;
        _hooked = true;
        Breakable.PropertyDamaged += OnDamaged;
    }

    static void OnDamaged(Breakable b, Node source)
    {
        var law = Law.Current;
        if (law == null || !GodotObject.IsInstanceValid(law) || !ByPlayer(source)) return;
        string crime = CrimeFor(b);
        if (crime == "arson")
        {
            double now = Time.GetTicksMsec() / 1000.0;
            if (now - _lastArson < ArsonWindow) return;
            _lastArson = now;
        }
        Committed++;
        LastCrime = crime;
        law.Commit(crime, b.Center);
    }

    public static string CrimeFor(Breakable b) =>
        b.BurnedDown ? "arson"
        : b.Mat is StructMat.Stone or StructMat.Metal or StructMat.Glass ? "break_rebuilt"
        : "break_prop";

    /// <summary>The source is the player, or something the player owns (a caster, a weapon, a thrown thing).</summary>
    public static bool ByPlayer(Node n)
    {
        for (int i = 0; n != null && i < 6; i++, n = n.GetParent())
            if (n is PlayerController) return true;
        return false;
    }

    /// <summary>Tests: forget the last arson so a new fire counts.</summary>
    public static void ResetArson() => _lastArson = -1e9;
}
