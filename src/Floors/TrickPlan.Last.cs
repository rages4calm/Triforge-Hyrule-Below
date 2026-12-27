namespace HyruleBelow;

internal static partial class TrickPlan
{
    /// Floor 100: large slabs over the whole platform. Each of them can fall and come up again (Parts/LastFight); a slab with a
    /// lamp on it or beside it stays, and so do the first rows before the gate.
    public static Storey Last(Storey s)
    {
        s.Grain = LastSquares.Size;
        for (int r = 0; r < LastSquares.Rows; r++)
        {
            for (int c = 0; c < LastSquares.Columns; c++)
            {
                int tx = LastSquares.Left / 8 + c * 4, ty = LastSquares.Top / 8 + r * 4;
                var tiles = Enumerable.Range(0, 16).Select(k => (ty + k / 4) * Storey.N + tx + k % 4).ToArray();
                if (tiles.All(t => IsBare(s, t & 63, t >> 6)))
                {
                    s.Square(tx, ty, tiles, 4);
                }
            }
        }
        s.AsAtFirst();
        return s;
    }
}
