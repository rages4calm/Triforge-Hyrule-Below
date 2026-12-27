using System.Reflection;
using Triforge.Api;

namespace HyruleBelow;

/// What a foe is good for on a floor.
internal enum FoeRole
{
    /// One blow; comes in groups.
    Small,
    /// Two or three blows; walks up to him and strikes.
    Soldier,
    /// Two or three blows; shoots.
    Shooter,
    /// Is not stopped by a hole.
    Flyer,
    /// Five blows, a heavy hand.
    Big,
    /// Cannot be beaten: a piece of the place that hurts.
    Trap,
}

/// How it gets about.
internal enum FoeGait
{
    /// Keeps off the holes by itself, falls when it is pushed.
    Walks,
    /// Hovers over the floor and never falls, but does not cross a hole.
    Floats,
    /// Crosses holes and open air.
    Flies,
    /// Stays where it is put.
    Stays,
    /// Goes to and fro between walls and holes.
    Slides,
}

/// What a weapon does to it (Bestiary.Begin: the type is hurt like a type of the game with regular numbers).
internal enum FoeHurt
{
    /// Every weapon hurts it; also the boomerang.
    ByAll,
    /// Every weapon hurts it; boomerang and hookshot stun it.
    StunnedByBoomerang,
    /// As in the game.
    AsInTheGame,
}

/// One kind of foe that works in the tower's rooms. All of it was tried in the lab.
internal sealed class FoeKind
{
    public SpriteId Id { get; init; }
    public string Name { get; init; }
    public FoeRole Role { get; init; }
    public FoeGait Gait { get; init; }

    /// The blocks where it belongs (0: floors 1-10 ... 9: floors 91-100).
    public int[] Blocks { get; init; }

    /// How often it is taken among those that fit (10: normal).
    public int Weight { get; init; } = 10;

    /// 1 a rat ... 10 a lynel. Early floors of a block take only the low ones.
    public int Danger { get; init; }

    /// Sprite places it takes at the most, with its shots and lookouts (the engine has 16).
    public int Places { get; init; } = 1;

    public FoeHurt Hurt { get; init; } = FoeHurt.StunnedByBoomerang;

    /// It strikes with the heavy blow of the curve, else with the normal one.
    public bool Heavy { get; init; }

    /// Cuts of the sword it takes as he enters its block (0: cannot be beaten). As he leaves the block it is one less.
    public int Blows { get; init; }

    public int Experience { get; init; }

    /// Free floor it needs around its body, in map tiles (8 pixels).
    public int Room { get; init; } = 1;

    /// It can be thrown over an edge.
    public bool CanFall => Gait == FoeGait.Walks && Role != FoeRole.Trap;

    public bool Moves => Gait != FoeGait.Stays;
}

/// All kinds that may stand on a floor. Pure data; the two calls that change something are Begin (End puts it back)
/// and Prepare.
internal static class Bestiary
{
    public static readonly FoeKind[] Kinds =
    [
        // small: one blow
        new() { Id = SpriteId.Rat, Name = "Rat", Role = FoeRole.Small, Gait = FoeGait.Walks, Blocks = [0, 5, 6], Weight = 14, Danger = 1, Hurt = FoeHurt.ByAll, Blows = 1, Experience = 2 },
        new() { Id = SpriteId.Rope, Name = "Rope", Role = FoeRole.Small, Gait = FoeGait.Walks, Blocks = [0, 1, 4, 6], Danger = 2, Hurt = FoeHurt.ByAll, Blows = 1, Experience = 2 },
        new() { Id = SpriteId.Popo, Name = "Popo", Role = FoeRole.Small, Gait = FoeGait.Walks, Blocks = [1, 4], Weight = 12, Danger = 1, Hurt = FoeHurt.ByAll, Blows = 1, Experience = 2 },
        new() { Id = SpriteId.Popo2, Name = "Quick Popo", Role = FoeRole.Small, Gait = FoeGait.Walks, Blocks = [1, 4], Danger = 2, Hurt = FoeHurt.ByAll, Blows = 1, Experience = 2 },
        new() { Id = SpriteId.HardhatBeetle, Name = "Hardhat Beetle", Role = FoeRole.Small, Gait = FoeGait.Walks, Blocks = [2, 3, 9], Danger = 3, Hurt = FoeHurt.ByAll, Blows = 1, Experience = 3 },
        new() { Id = SpriteId.MiniMoldorm, Name = "Mini-Moldorm", Role = FoeRole.Small, Gait = FoeGait.Walks, Blocks = [2, 8], Danger = 2, Hurt = FoeHurt.ByAll, Blows = 1, Experience = 2 },
        new() { Id = SpriteId.BlueBari, Name = "Blue Bari", Role = FoeRole.Small, Gait = FoeGait.Floats, Blocks = [3, 7], Danger = 3, Hurt = FoeHurt.ByAll, Blows = 1, Experience = 3 },
        new() { Id = SpriteId.RedBari, Name = "Red Bari", Role = FoeRole.Small, Gait = FoeGait.Floats, Blocks = [3, 5, 7], Danger = 3, Places = 2, Hurt = FoeHurt.ByAll, Blows = 1, Experience = 3 },
        new() { Id = SpriteId.Stal, Name = "Stal", Role = FoeRole.Small, Gait = FoeGait.Walks, Blocks = [3, 9], Danger = 2, Hurt = FoeHurt.ByAll, Blows = 1, Experience = 2 },
        new() { Id = SpriteId.Leever, Name = "Leever", Role = FoeRole.Small, Gait = FoeGait.Walks, Blocks = [4], Weight = 14, Danger = 3, Hurt = FoeHurt.ByAll, Blows = 1, Experience = 3 },
        new() { Id = SpriteId.Blob, Name = "Zol", Role = FoeRole.Small, Gait = FoeGait.Walks, Blocks = [6, 8], Danger = 3, Hurt = FoeHurt.ByAll, Blows = 1, Experience = 3 },
        new() { Id = SpriteId.MiniHelmasaur, Name = "Mini-Helmasaur", Role = FoeRole.Small, Gait = FoeGait.Walks, Blocks = [5, 9], Danger = 4, Hurt = FoeHurt.ByAll, Blows = 1, Experience = 4 },

        // flyers
        new() { Id = SpriteId.Keese, Name = "Keese", Role = FoeRole.Flyer, Gait = FoeGait.Flies, Blocks = [0, 1, 2, 5, 6, 7, 9], Weight = 12, Danger = 1, Hurt = FoeHurt.ByAll, Blows = 1, Experience = 2 },
        new() { Id = SpriteId.Vulture, Name = "Vulture", Role = FoeRole.Flyer, Gait = FoeGait.Flies, Blocks = [4], Danger = 3, Hurt = FoeHurt.ByAll, Blows = 1, Experience = 3 },
        new() { Id = SpriteId.Poe, Name = "Poe", Role = FoeRole.Flyer, Gait = FoeGait.Flies, Blocks = [3, 6, 9], Danger = 4, Hurt = FoeHurt.ByAll, Blows = 2, Experience = 5 },

        // soldiers: two or three blows
        new() { Id = SpriteId.GreenKnifeSoldier, Name = "Watchman", Role = FoeRole.Soldier, Gait = FoeGait.Walks, Blocks = [0], Weight = 12, Danger = 3, Blows = 2, Experience = 4 },
        new() { Id = SpriteId.GreenSwordSoldier, Name = "Green Soldier", Role = FoeRole.Soldier, Gait = FoeGait.Walks, Blocks = [0, 1], Danger = 4, Places = 3, Blows = 3, Experience = 5 },
        new() { Id = SpriteId.BlueSwordSoldier, Name = "Blue Soldier", Role = FoeRole.Soldier, Gait = FoeGait.Walks, Blocks = [0, 1, 5], Danger = 5, Places = 3, Blows = 3, Experience = 6 },
        new() { Id = SpriteId.RedSpearSoldier, Name = "Red Spearman", Role = FoeRole.Soldier, Gait = FoeGait.Walks, Blocks = [2, 4, 9], Danger = 6, Places = 3, Blows = 3, Experience = 7 },
        new() { Id = SpriteId.AssaultSoldier, Name = "Charging Soldier", Role = FoeRole.Soldier, Gait = FoeGait.Walks, Blocks = [2, 5, 9], Danger = 5, Blows = 3, Experience = 6 },
        new() { Id = SpriteId.Stalfos, Name = "Stalfos", Role = FoeRole.Soldier, Gait = FoeGait.Walks, Blocks = [1, 2, 3, 5, 7, 9], Weight = 12, Danger = 4, Places = 2, Blows = 2, Experience = 5 },
        new() { Id = SpriteId.Geldman, Name = "Geldman", Role = FoeRole.Soldier, Gait = FoeGait.Walks, Blocks = [4], Danger = 5, Blows = 2, Experience = 5 },
        new() { Id = SpriteId.Snapdragon, Name = "Snapdragon", Role = FoeRole.Soldier, Gait = FoeGait.Walks, Blocks = [3], Danger = 5, Blows = 3, Experience = 6 },
        new() { Id = SpriteId.Ropa, Name = "Ropa", Role = FoeRole.Soldier, Gait = FoeGait.Walks, Blocks = [3, 6], Danger = 4, Blows = 2, Experience = 5 },
        new() { Id = SpriteId.BlueZazak, Name = "Blue Zazak", Role = FoeRole.Soldier, Gait = FoeGait.Walks, Blocks = [6, 9], Danger = 5, Blows = 3, Experience = 6 },
        new() { Id = SpriteId.Pengator, Name = "Pengator", Role = FoeRole.Soldier, Gait = FoeGait.Walks, Blocks = [7], Weight = 14, Danger = 5, Blows = 3, Experience = 6 },
        new() { Id = SpriteId.Tektite, Name = "Tektite", Role = FoeRole.Soldier, Gait = FoeGait.Walks, Blocks = [8], Danger = 5, Blows = 2, Experience = 6 },

        // shooters
        new() { Id = SpriteId.BlueArcher, Name = "Archer", Role = FoeRole.Shooter, Gait = FoeGait.Walks, Blocks = [0, 1, 4], Danger = 5, Places = 4, Blows = 2, Experience = 6 },
        new() { Id = SpriteId.RedJavelinSoldier, Name = "Javelin Thrower", Role = FoeRole.Shooter, Gait = FoeGait.Walks, Blocks = [2, 5, 9], Danger = 6, Places = 4, Blows = 3, Experience = 7 },
        new() { Id = SpriteId.RedZazak, Name = "Red Zazak", Role = FoeRole.Shooter, Gait = FoeGait.Walks, Blocks = [6, 9], Danger = 6, Places = 2, Blows = 3, Experience = 7 },
        new() { Id = SpriteId.Wizzrobe, Name = "Wizzrobe", Role = FoeRole.Shooter, Gait = FoeGait.Stays, Blocks = [8, 9], Danger = 7, Places = 2, Blows = 2, Experience = 8 },
        new() { Id = SpriteId.BombSoldier, Name = "Bomber", Role = FoeRole.Shooter, Gait = FoeGait.Stays, Blocks = [8], Danger = 7, Places = 3, Heavy = true, Blows = 3, Experience = 8 },

        // big ones: five blows
        new() { Id = SpriteId.ArmosStatue, Name = "Armos", Role = FoeRole.Big, Gait = FoeGait.Walks, Blocks = [1], Danger = 6, Heavy = true, Blows = 4, Experience = 10 },
        new() { Id = SpriteId.GreenEyegore, Name = "Green Eyegore", Role = FoeRole.Big, Gait = FoeGait.Walks, Blocks = [1, 5], Danger = 7, Heavy = true, Blows = 5, Experience = 12 },
        new() { Id = SpriteId.Gibdo, Name = "Gibdo", Role = FoeRole.Big, Gait = FoeGait.Walks, Blocks = [3, 9], Danger = 7, Heavy = true, Blows = 5, Experience = 12 },
        new() { Id = SpriteId.Hinox, Name = "Hinox", Role = FoeRole.Big, Gait = FoeGait.Walks, Blocks = [2, 4], Danger = 8, Places = 3, Heavy = true, Blows = 5, Experience = 14, Room = 2 },
        new() { Id = SpriteId.Pokey, Name = "Pokey", Role = FoeRole.Big, Gait = FoeGait.Walks, Blocks = [4, 8], Danger = 7, Places = 2, Heavy = true, Blows = 5, Experience = 12 },
        new() { Id = SpriteId.Lynel, Name = "Lynel", Role = FoeRole.Big, Gait = FoeGait.Walks, Blocks = [8, 9], Danger = 10, Places = 4, Heavy = true, Blows = 5, Experience = 18, Room = 2 },

        // traps
        new() { Id = SpriteId.AntiFairy, Name = "Anti-Fairy", Role = FoeRole.Trap, Gait = FoeGait.Slides, Blocks = [1, 5, 9], Danger = 4, Hurt = FoeHurt.AsInTheGame },
        new() { Id = SpriteId.SpikeBlock, Name = "Spike Block", Role = FoeRole.Trap, Gait = FoeGait.Slides, Blocks = [2, 6, 7], Danger = 4, Hurt = FoeHurt.AsInTheGame, Room = 2 },
        new() { Id = SpriteId.FireBarClockwise, Name = "Fire Bar", Role = FoeRole.Trap, Gait = FoeGait.Stays, Blocks = [3, 7, 9], Danger = 5, Hurt = FoeHurt.AsInTheGame, Room = 5 },
        new() { Id = SpriteId.Beamos, Name = "Beamos", Role = FoeRole.Trap, Gait = FoeGait.Stays, Blocks = [4, 5], Danger = 5, Places = 5, Hurt = FoeHurt.AsInTheGame, Room = 2 },
        new() { Id = SpriteId.BigSpike, Name = "Spike Trap", Role = FoeRole.Trap, Gait = FoeGait.Slides, Blocks = [5, 6], Danger = 5, Hurt = FoeHurt.AsInTheGame, Room = 2 },
        new() { Id = SpriteId.ChainChomp, Name = "Chain Chomp", Role = FoeRole.Trap, Gait = FoeGait.Stays, Blocks = [8], Danger = 7, Heavy = true, Hurt = FoeHurt.AsInTheGame, Room = 5 },
        new() { Id = SpriteId.RollerRightFirst, Name = "Roller", Role = FoeRole.Trap, Gait = FoeGait.Slides, Blocks = [8], Danger = 6, Heavy = true, Hurt = FoeHurt.AsInTheGame, Room = 3 },
    ];

    private static readonly Dictionary<SpriteId, FoeKind> s_byId = Kinds.ToDictionary(k => k.Id);

    /// Null: not one of ours.
    public static FoeKind Of(SpriteId id) => s_byId.GetValueOrDefault(id);
    public static FoeKind Of(int id) => Of((SpriteId)id);

    public static IEnumerable<FoeKind> In(int block, FoeRole role) => Kinds.Where(k => k.Role == role && k.Blocks.Contains(block));

    // two types of the game whose table has only plain numbers: 2, 4, 8, 16 for the four swords, the spin one step more
    internal const SpriteId PlainNumbers = SpriteId.Swamola;
    internal const SpriteId PlainNumbersAndStun = SpriteId.CannonTrooper;

    /// As a climb starts: every weapon counts on every kind. (The engine knows blows that count for nothing, that make a
    /// blob or a fairy, that burn or freeze: a sword that does nothing has no place in a game about levels.)
    public static void Begin()
    {
        foreach (var kind in Kinds)
        {
            if (kind.Hurt == FoeHurt.ByAll)
            {
                Game.Sprites[kind.Id].HurtLike = PlainNumbers;
            }
            else if (kind.Hurt == FoeHurt.StunnedByBoomerang)
            {
                Game.Sprites[kind.Id].HurtLike = PlainNumbersAndStun;
            }
        }
    }

    /// As it ends: the game's own wounds again.
    public static void End()
    {
        foreach (var kind in Kinds)
        {
            Game.Sprites[kind.Id].HurtLike = kind.Id;
        }
    }

    /// A foe that has just been put on a floor (in the onReady of its Spawn).
    public static void Prepare(Sprite foe)
    {
        var kind = Of(foe.GameType);
        if (kind == null)
        {
            return;
        }
        if (kind.CanFall)
        {
            // for the engine a hole is a wall for every foe; only one that is just being pushed and has both of these falls
            foe.FallsInPits = true;
            foe.IgnoresFloor = false;
        }
    }

    // ---- pictures

    // These kinds show nothing in their first moment (they wait under the floor or are still unseen), and just that first
    // picture is what the engine takes a foe's own graphics from: without it they are drawn from whatever is loaded.
    // Here: a moment (the game's sprite_ai_state) in which they do show themselves.
    private static readonly (SpriteId Id, int Moment)[] s_hidden =
    [
        (SpriteId.Geldman, 2), (SpriteId.Leever, 1), (SpriteId.Blob, 1), (SpriteId.Wizzrobe, 1), (SpriteId.StalfosKnight, 1),
    ];

    private static bool s_pictures;

    /// Before the first foe is put anywhere, between two frames (not in Load). Wanted from Triforge itself
    /// (OwnGraphics.BankOf: any picture of the sprite instead of the first), then this can go.
    public static void FirstPictures()
    {
        if (s_pictures)
        {
            return;
        }
        s_pictures = true;
        var field = typeof(SpritePictures).GetField("_frames", BindingFlags.NonPublic | BindingFlags.Instance);
        foreach (var (id, moment) in s_hidden)
        {
            var pictures = Game.Sprites[id].Pictures;
            if (pictures.Frame(0) != null || pictures.Frame(2, 0, moment) is not { } shown)
            {
                continue;
            }
            if (field?.GetValue(pictures) is Dictionary<(int, int, int), SpriteFrame> frames)
            {
                frames[(0, 0, -1)] = shown;
            }
        }
    }
}
