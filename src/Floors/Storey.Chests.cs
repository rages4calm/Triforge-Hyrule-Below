namespace HyruleBelow;

internal sealed partial class Storey
{
    /// Chests keep two tiles from every edge where there is room (climbs from version 0.11 on: Climb.Rules 3).
    public static bool FirmChests { get; set; }

    /// They always do, or there is no chest; and nothing near them comes and goes (climbs from version 0.11.1 on: Climb.Rules 4).
    public static bool SureChests { get; set; }

    /// How bad a place for a chest this is (its left upper tile): 100 where he would open it with a foot over the edge.
    public int ByTheEdge(int x, int y)
    {
        if (!FirmChests)
        {
            return 0;
        }
        if (SureChests)
        {
            return IsSure(x, y) ? 0 : 100;
        }
        for (int j = y - 1; j < y + 6; j++)
        {
            for (int i = x - 2; i < x + 4; i++)
            {
                if (At(i, j) is Air or Pit)
                {
                    return 100;
                }
            }
        }
        return 0;
    }

    /// Firm ground two tiles wide around the place before this chest, from its top to four tiles below it.
    public bool IsSure(int x, int y)
    {
        for (int j = y - 1; j < y + 6; j++)
        {
            for (int i = x - 2; i < x + 4; i++)
            {
                int t = j * N + i;
                if (At(i, j) is Air or Pit || Rim.Contains(t) || Foot.Contains(t) || Kind[t] != 0)
                {
                    return false;
                }
            }
        }
        return true;
    }

    /// Is this tile so near to a chest that nothing may come and go there?
    public bool IsByAChest(int x, int y)
    {
        foreach (var (cx, cy) in Chests)
        {
            if (SureChests ? x >= cx - 2 && x < cx + 4 && y >= cy - 1 && y < cy + 6 : x >= cx - 1 && x < cx + 3 && y >= cy && y < cy + 5)
            {
                return true;
            }
        }
        return false;
    }

    /// All chests stand well. (Always true for a climb with older rules.)
    public bool AreSure => !SureChests || Chests.TrueForAll(c => IsSure(c.X, c.Y));

    /// The places for a chest near this one, the best first; none of them by an edge.
    public IEnumerable<(int X, int Y)> ChestPlaces(int cx, int cy)
    {
        var near = Enumerable.Range(0, 49).OrderBy(k => Math.Abs(k % 7 - 3) + Math.Abs(k / 7 - 3) + ByTheEdge(cx + k % 7 - 3, cy + k / 7 - 3)).Select(k => (X: cx + k % 7 - 3, Y: cy + k / 7 - 3));
        if (!SureChests)
        {
            return near;
        }
        // a bit further up first (he opens it from below), then to the side; none near: anywhere on this floor, not right at the stairs
        near = near.OrderBy(p => Math.Abs(p.X - cx) * 3 + (p.Y <= cy ? cy - p.Y : 2 * (p.Y - cy) + 1));
        return near.Concat(Enumerable.Range((Storeys.Top + 14) * N, (N - Storeys.Top - 20) * N).Select(t => (X: t % N, Y: t / N)).OrderBy(p => Math.Abs(p.X - cx) + Math.Abs(p.Y - cy))).Where(p => IsSure(p.X, p.Y));
    }

    private HashSet<int> _porch;

    /// The tiles before the chests where he stands to open them. He never falls there, even with his heels over an edge
    /// (floors of older climbs have chests by an edge). Ask when the storey is finished.
    public HashSet<int> Porch
    {
        get
        {
            if (_porch == null)
            {
                _porch = new();
                foreach (var (x, y) in Chests.Concat(Finds.Select(f => f.What == "great" ? (f.X + 1, f.Y + 1) : (f.X, f.Y))))
                {
                    for (int k = 0; k < 12; k++)
                    {
                        _porch.Add((y + 2 + k / 4) * N + x - 1 + k % 4);
                    }
                }
            }
            return _porch;
        }
    }
}
