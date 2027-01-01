namespace HyruleBelow;

/// A tower somebody built: what the landlord draws, what visitors climb, what a code stands for. Plain data, no game types.
/// How it becomes floors: Blueprint.Storey.cs; how it becomes a code: Blueprint.Code.cs; is it fair: Blueprint.Check.cs.
internal sealed partial class Blueprint
{
    /// A floor is Wide x High squares of 32 x 32 pixels (4 x 4 tiles); the left upper one begins at tile (Left, TopRow).
    /// Things stand on half squares (16 pixels): 0 to 2 * Wide - 1, 0 to 2 * High - 1.
    public const int Wide = 12, High = 10, Left = 8, TopRow = Storeys.Top + 4, MostFloors = 20;

    public string Name { get; set; } = "";
    public string Author { get; set; } = "";

    /// From the ground up: [0] is floor 1. On top of the last one is the roof with the flag.
    public List<BlueFloor> Floors { get; set; } = new();
}

/// The outline of a floor, before anything is cut out of it.
internal enum BlueShape : byte
{
    Hall, Octagon, Twin, Cross, Ring,
    /// no walls but the gatehouse: under the open sky
    Platform,
}

/// What a square of the floor is. Crumble to OrbBlue belong to a machine: a floor has room for one of them (BlueFloor.Machine).
internal enum Ground : byte
{
    Floor, Hole, Grass,
    Brittle,
    StarFloor, StarSky,
    BeltNorth, BeltSouth, BeltWest, BeltEast,
    Ice,
    BlockRed, BlockBlue,
}

/// What stands on a half square. More may come: only at the end, the numbers are in people's codes.
internal enum Thing : byte
{
    None,
    /// a foe: Kind says which (index in BlueFoes.All)
    Foe,
    /// a captain or one of the nine bosses: Kind says which; one on a floor, and it opens the stairs
    Captain, Boss,
    Pot, Bush, Stone,
    /// burns from the beginning, or has to be lit
    Torch, Lamp,
    /// all of them have to be held or struck
    Plate,
    /// the foe that holds the key is the nearest one
    Key,
    Chest,
    Star, Orb,
    /// what a house earns money with
    Vending, Bed, Gerald, Bench, Plant, Sign, Jukebox,
}

internal struct BlueThing
{
    public Thing What;
    public byte X, Y;
    /// which foe, which boss, what is in the chest, which line is on the sign
    public byte Kind;
}

internal sealed class BlueFloor
{
    public BlueShape Shape;

    /// The look of a block, 0 to 9: walls, floor, music.
    public byte Look;

    /// What opens the stairs up.
    public Goal Goal;

    /// The one machine of this floor: none, or Crumble, Star, Belts, Ice, Blocks, Edge (the wind).
    public Trick Machine;

    /// Wide x High squares, row by row.
    public Ground[] Squares = new Ground[Blueprint.Wide * Blueprint.High];

    public List<BlueThing> Things = new();
}
