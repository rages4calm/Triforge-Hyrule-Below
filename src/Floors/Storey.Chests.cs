namespace HyruleBelow;

internal sealed partial class Storey
{
    /// Chests keep two tiles from every edge where there is room (climbs from version 0.11 on: Climb.Rules 3).
    public static bool FirmChests { get; set; }

    /// How bad a place for a chest this is (its left upper tile): 100 where he would open it with a foot over the edge.
    public int ByTheEdge(int x, int y)
    {
        if (!FirmChests)
        {
            return 0;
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
}
