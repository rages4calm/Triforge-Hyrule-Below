namespace HyruleBelow;

// The stairwells behind the walls, seen from above. A storey's outer wall reaches up to the floor over it. Where that floor
// has no stairwell in the same place (another block of ten begins), the lower one ends at its own roof instead.
internal sealed partial class TowerView
{
    public sealed partial class Level
    {
        public IReadOnlyList<(int Left, int Right)> Bays = [];   // the stairwells behind its north wall, in pixels
        internal Level WallFor;                                  // the floor below that Wall was made for
    }

    /// Gives every level the outline of the wall under it. Worked out once for two floors; nothing to do for most of them.
    public void EndStairwells()
    {
        for (int i = 0; i + 1 < Levels.Count; i++)
        {
            var (upper, next) = (Levels[i], Levels[i + 1]);
            if (upper.WallFor == next)
            {
                continue;
            }
            upper.WallFor = next;
            var open = next.Bays.Where(b => !upper.Bays.Contains(b)).ToArray();
            upper.Wall = open.Length > 0 ? Without(next, open) : null;
        }
    }

    // the outline of a floor without these stairwells
    private static Level Without(Level level, (int Left, int Right)[] bays)
    {
        var wall = new Level { Foot = (byte[])level.Foot.Clone(), Far = new float[128 * 128] };
        foreach (var (left, right) in bays)
        {
            for (int y = 0; y < Storeys.Top * 8; y++)
            {
                Array.Clear(wall.Foot, y * N + left, right - left);
            }
        }
        // how far every place is from it, as in Make: two sweeps
        var far = wall.Far;
        for (int i = 0; i < far.Length; i++)
        {
            bool any = false;
            for (int k = 0; k < 4 && !any; k++)
            {
                any = wall.Foot.AsSpan(((i >> 7) * 4 + k) * N + (i & 127) * 4, 4).ContainsAnyExcept((byte)0);
            }
            far[i] = any ? 0 : 1e6f;
        }
        void Near(int i, int dx, int dy, float d)
        {
            int x = (i & 127) + dx, y = (i >> 7) + dy;
            if ((uint)x < 128 && (uint)y < 128)
            {
                far[i] = Math.Min(far[i], far[y * 128 + x] + d);
            }
        }
        for (int i = 0; i < far.Length; i++)
        {
            Near(i, -1, 0, 4);
            Near(i, 0, -1, 4);
            Near(i, -1, -1, 5.6f);
            Near(i, 1, -1, 5.6f);
        }
        for (int i = far.Length - 1; i >= 0; i--)
        {
            Near(i, 1, 0, 4);
            Near(i, 0, 1, 4);
            Near(i, 1, 1, 5.6f);
            Near(i, -1, 1, 5.6f);
        }
        return wall;
    }
}
