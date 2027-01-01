using Triforge.Api;

namespace HyruleBelow;

/// The foes a builder can hire. BlueThing.Kind is the place in this list: it stands in people's codes, so new ones come only
/// at the end, and nobody is ever taken out.
internal static class BlueFoes
{
    private static readonly SpriteId[] s_ids =
    [
        SpriteId.Rat, SpriteId.Rope, SpriteId.Popo, SpriteId.Popo2, SpriteId.HardhatBeetle, SpriteId.MiniMoldorm, SpriteId.BlueBari, SpriteId.RedBari,
        SpriteId.Stal, SpriteId.Leever, SpriteId.Blob, SpriteId.MiniHelmasaur, SpriteId.Keese, SpriteId.Vulture, SpriteId.Poe,
        SpriteId.GreenKnifeSoldier, SpriteId.GreenSwordSoldier, SpriteId.BlueSwordSoldier, SpriteId.RedSpearSoldier, SpriteId.AssaultSoldier, SpriteId.Stalfos,
        SpriteId.Geldman, SpriteId.Snapdragon, SpriteId.Ropa, SpriteId.BlueZazak, SpriteId.Pengator, SpriteId.Tektite,
        SpriteId.BlueArcher, SpriteId.RedJavelinSoldier, SpriteId.RedZazak, SpriteId.Wizzrobe, SpriteId.BombSoldier,
        SpriteId.ArmosStatue, SpriteId.GreenEyegore, SpriteId.Gibdo, SpriteId.Hinox, SpriteId.Pokey, SpriteId.Lynel,
        SpriteId.AntiFairy, SpriteId.SpikeBlock, SpriteId.FireBarClockwise, SpriteId.Beamos, SpriteId.BigSpike, SpriteId.ChainChomp, SpriteId.RollerRightFirst,
    ];

    /// In the order of the codes.
    public static readonly FoeKind[] All = s_ids.Select(id => Array.Find(Bestiary.Kinds, k => k.Id == id) ?? throw new InvalidOperationException($"no foe {id}")).ToArray();

    /// The foe of this number; null: there is none.
    public static FoeKind Of(int kind) => kind >= 0 && kind < All.Length ? All[kind] : null;
}

/// The captains and the bosses a builder can hire: BlueThing.Kind is the place in these lists. Only more at the end.
internal static class BlueBosses
{
    /// The floors of the tower's own captains (Captain.cs).
    public static readonly int[] Captains = [5, 15, 25, 35, 45, 55, 65, 75, 85];

    /// The floors of the nine with a personnel file (Boss.cs).
    public static readonly int[] Bosses = [10, 20, 30, 40, 50, 60, 70, 80, 90];
}
