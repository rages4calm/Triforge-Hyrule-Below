using Triforge.Api;

namespace HyruleBelow;

/// What the great chests and the drop chests hold: twenty things of the game, about two for every ten floors. From: the
/// first block (ten floors) it can be found in. What it is, is decided as the chest is opened: never one he has already.
internal static class Treasures
{
    public sealed record Find(int From, string Name, ReceiptId Receipt, Func<bool> Has, string Good, Action Extra = null);

    private static bool Item(ItemId id) => Game.Items[id].Has;

    // (the fire shield comes with the small one's receipt: with its own the game says it is the mirror shield)
    private static readonly Find[] s_all =
    [
        new(0, "LANTERN", ReceiptId.Lamp, () => Item(ItemId.Lamp), "A lantern. It lights lamps, and annoys anything with fur."),
        new(0, "BOOMERANG", ReceiptId.Boomerang, () => Item(ItemId.Boomerang), "A boomerang. It stuns foes and brings back coins from over the edge."),
        new(0, "HOOKSHOT", ReceiptId.Hookshot, () => Item(ItemId.Hookshot), "A hookshot. Aim at a chest across a gap and you are across, too."),
        new(0, "BOW", ReceiptId.BowAndArrows, () => Item(ItemId.Bow), "A bow and 20 arrows. For everybody you would rather not meet.", () => Game.Link.Arrows = Math.Max(20, Game.Link.Arrows)),
        new(0, "SHIELD", ReceiptId.FightersShield, () => Game.Memory.link_shield_type >= 1, "A shield. Hold still and let it do the work."),
        new(1, "HAMMER", ReceiptId.Hammer, () => Item(ItemId.Hammer), "A hammer. Every problem up here is now a nail."),
        new(1, "BOTTLE", ReceiptId.Bottle, () => Game.Items.Bottles.Count(b => b.Content != BottleContent.None) >= 2, "One more bottle. The seller will like you even more."),
        new(2, "FIRE ROD", ReceiptId.FireRod, () => Item(ItemId.FireRod), "A fire rod. It lights lamps from across the room. And foes."),
        new(2, "ICE ROD", ReceiptId.IceRod, () => Item(ItemId.IceRod), "An ice rod. For foes who need to cool down."),
        new(2, "FIRE SHIELD", ReceiptId.FightersShield, () => Game.Memory.link_shield_type >= 2, "A better shield. Fireballs are now somebody else's problem.", () => Later = () => Game.Memory.link_shield_type = Math.Max(Game.Memory.link_shield_type, (byte)2)),
        new(3, "BLUE MAIL", ReceiptId.BlueMail, () => Game.Memory.link_armor >= 1, "A blue tunic. It hurts a quarter less, and it suits you."),
        new(3, "CANE", ReceiptId.CaneOfSomaria, () => Item(ItemId.CaneOfSomaria), "A cane that makes blocks. The builders left it behind."),
        new(4, "BOMBOS", ReceiptId.Bombos, () => Item(ItemId.Bombos), "A medallion. The whole room gets warm."),
        new(4, "CAPE", ReceiptId.Cape, () => Item(ItemId.Cape), "A magic cape. They can't hit what they can't see."),
        new(5, "ETHER", ReceiptId.Ether, () => Item(ItemId.Ether), "A medallion. Lightning, and nobody has to go outside."),
        new(5, "BLUE CANE", ReceiptId.CaneOfByrna, () => Item(ItemId.CaneOfByrna), "A blue cane. It keeps everybody at arm's length."),
        new(6, "HALF MAGIC", ReceiptId.SmallMagic, () => Game.Link.MagicUse >= 1, "From now on magic costs half. The other half is on us.", () => (Game.Link.MagicUse, Game.Link.Magic) = (1, Math.Max(Game.Link.Magic, 128))),
        new(6, "MIRROR SHIELD", ReceiptId.MirrorShield, () => Game.Memory.link_shield_type >= 3, "The best shield there is. Even light has to go round."),
        new(7, "SILVER ARROWS", ReceiptId.BowAndSilverArrows, () => Game.Items[ItemId.Bow].Level >= 3, "Silver arrows. Save some for somebody special.", () => Game.Link.Arrows = Math.Max(20, Game.Link.Arrows)),
        new(7, "QUAKE", ReceiptId.Quake, () => Item(ItemId.Quake), "A medallion. Please don't ask what it does to a tower."),
        new(8, "RED MAIL", ReceiptId.RedMail, () => Game.Memory.link_armor >= 2, "A red tunic. It hurts half as much. You will still notice."),
    ];

    /// To be done once he has put the thing away.
    internal static Action Later { get; set; }

    /// For the tests: only this one.
    internal static int Only { get; set; } = -1;
    internal static Find At(int k) => s_all[k];
    public static IReadOnlyList<Find> All => s_all;

    /// What this floor's chest gives; null: he has everything there is so far.
    public static Find Of(Floor floor)
    {
        if (Only >= 0)
        {
            return s_all[Only];
        }
        if (DayTower.Is)
        {
            return DayTower.FindOn(floor);
        }
        // no lesser one after the better one, no silver arrows without a bow
        var left = s_all.Where(find => find.From <= floor.Block && !find.Has()).ToList();
        if (!Item(ItemId.Bow))
        {
            left.RemoveAll(find => find.Receipt == ReceiptId.BowAndSilverArrows);
        }
        if (left.Exists(find => find.Receipt == ReceiptId.BlueMail))
        {
            left.RemoveAll(find => find.Receipt == ReceiptId.RedMail);
        }
        if (left.Count == 0)
        {
            return null;
        }
        // of the two oldest groups: nothing is forgotten, and every tower has another order
        int oldest = left[0].From;
        left.RemoveAll(find => find.From > oldest + 1);
        return floor.Random("tool").Of(left);
    }
}
