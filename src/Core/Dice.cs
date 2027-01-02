namespace HyruleBelow;

/// Chance while he plays (how a blow falls, what a foe drops). Unlike System.Random it can be written down, so that a replay
/// rolls the same: see Snapshot.
internal sealed class Dice
{
    /// For the tests: every one of them begins with this number. 0: with chance.
    public static uint First;

#if LAB
    // (here, before the first of them is made: the parts are made earlier than anything in the lab runs)
    static Dice() => First = (uint)Lab.Lab.Number("DICE", 0);
#endif

    private uint _state = First != 0 ? First : (uint)Random.Shared.NextInt64(1, uint.MaxValue);

    private uint Roll()
    {
        // xorshift, with a last stir: neighbours in the row look nothing like each other
        _state ^= _state << 13;
        _state ^= _state >> 17;
        _state ^= _state << 5;
        uint x = _state * 0x9E3779B1;
        return x ^ x >> 15;
    }

    /// 0 up to most, without most.
    public int Next(int most) => (int)((ulong)Roll() * (uint)Math.Max(1, most) >> 32);

    public int Next(int least, int most) => least + Next(most - least);

    public float NextSingle() => (Roll() >> 8) / 16777216f;

    public double NextDouble() => Roll() / 4294967296.0;
}
