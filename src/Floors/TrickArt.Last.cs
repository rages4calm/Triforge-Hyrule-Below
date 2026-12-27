namespace HyruleBelow;

internal static partial class TrickArt
{
    /// A slab of the roof (floor 100) at rest: only a thin joint at its upper and its left side, so that one can count them.
    private static void Joint(Storey s, byte[] map, uint[] px, int x, int y)
    {
        int size = s.Grain;
        for (int k = 0; k < size; k++)
        {
            Line(x + k, y, 196);
            Line(x + k, y + 1, 0);
            Line(x, y + k, 196);
            Line(x + 1, y + k, 0);
        }
        void Line(int i, int j, int dark)
        {
            int tx = i >> 3, ty = j >> 3;
            for (int k = 0; k < 9; k++)
            {
                // (not into the rim of a hole)
                int nx = tx + k % 3 - 1, ny = ty + k / 3 - 1;
                if (nx is < 0 or >= Storey.N || ny is < 0 or >= Storey.N || map[ny * Storey.N + nx] is Storey.Air or Storey.Pit)
                {
                    return;
                }
            }
            ref uint c = ref px[j * 512 + i];
            c = dark > 0 ? Darker(c, dark) : Lighter(c, 20);
        }
    }
}
