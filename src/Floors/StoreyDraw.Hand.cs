namespace HyruleBelow;

internal static partial class StoreyDraw
{
    /// What this tile of plain floor looks like with the holes the storey has now: nothing, a rim, or (null) as it was.
    public static ushort? Torn(Storey s, Drawn drawn, int tile) => Changed(s, s.M, tile, Rims(i => drawn.Tiles[i]));
}
