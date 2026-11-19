namespace Remiris.AI;

/// <summary>
/// N7 ring buffer of live decisions. Recording to a file and scrubbing a timeline wait until P6.
/// </summary>
public static class AiDecisionLog
{
    public const int Capacity = 32;
    static readonly string[] _lines = new string[Capacity];
    static int _count;
    static int _next;

    public static int Count => _count;
    public static string Newest => _count == 0 ? "" : _lines[(_next - 1 + Capacity) % Capacity];

    public static void Clear()
    {
        _count = 0;
        _next = 0;
    }

    public static void Note(string who, string what)
    {
        _lines[_next] = (who ?? "") + " " + (what ?? "");
        _next = (_next + 1) % Capacity;
        if (_count < Capacity) _count++;
    }

    public static string LineFromNewest(int age)
    {
        if (age < 0 || age >= _count) return "";
        return _lines[(_next - 1 - age + Capacity * 2) % Capacity];
    }

    /// <summary>File record. Stays off until P6.</summary>
    public static bool TryRecord() => false;

    /// <summary>Timeline scrub. Stays off until P6.</summary>
    public static bool TryScrub(int index) => false;
}
