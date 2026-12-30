namespace HyruleBelow;

/// Random numbers that are the same on every PC for the same tower, floor and purpose. No game types, nothing kept outside.
internal sealed class Rng
{
    private ulong _state;

    public Rng(ulong seed, int floor, int purpose)
    {
        _state = Mix(Mix(Mix(seed) + (uint)floor) + (uint)purpose);
    }

    /// 0 .. n - 1
    public int Below(int n)
    {
        ulong r = Mix(_state);
        _state = unchecked(_state + 0x9E3779B97F4A7C15UL);
        return (int)Math.BigMul(r, (ulong)n, out _);
    }

    /// a .. b, both possible
    public int Range(int a, int b) => a + Below(b - a + 1);

    /// a, a + 2, a + 4 .. b
    public int Even(int a, int b) => a + 2 * Below((b - a) / 2 + 1);

    public bool Chance(int percent) => Below(100) < percent;

    /// 0 .. just under 1
    public float Part() => Below(1 << 24) / (float)(1 << 24);

    public T Of<T>(IReadOnlyList<T> list) => list[Below(list.Count)];

    /// A purpose for a name. (string.GetHashCode is another number in every run of the program: never for this.)
    public static int Purpose(string name) => unchecked((int)(Hash(name) | 0x40000000)) & 0x7fffffff;

    /// A tower's seed from its name: the same letters, the same tower, whatever their case and the blanks around them.
    public static ulong SeedOf(string name) => Mix(Hash((name ?? "").Trim().ToUpperInvariant()));

    /// One name has as many towers as one likes: NAME, NAME 2, NAME 3... The first is the one it always had.
    public static ulong SeedOf(string name, int number) => SeedOf(NameOf(name, number));

    public static string NameOf(string name, int number) => number > 1 ? (name ?? "").Trim() + " " + number : name;

    private static ulong Hash(string text)
    {
        ulong h = 14695981039346656037UL;
        foreach (char c in text)
        {
            h = unchecked((h ^ c) * 1099511628211UL);
        }
        return h;
    }

    private static ulong Mix(ulong z)
    {
        unchecked
        {
            z += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}
