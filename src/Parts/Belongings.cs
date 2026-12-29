using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace HyruleBelow;

/// Something he owns that works by itself: its picture, how often he has it, what it does.
internal readonly record struct Belonging(string Name, ModImage Icon, int Count, string Does, string Brief, string Short);

/// What he has bought and found that works without a button: the shop's three goods, the bigger bags, the blue treasures and
/// the people he freed. The hero's page and a page of the item menu show it.
internal static class Belongings
{
    public static List<Belonging> All()
    {
        var all = Bought();
        if (Game.Link.BombUpgrades > 0)
        {
            all.Add(new(Wares.Name(Good.BombBag), Wares.Picture(Good.BombBag), 1, $"Up to {Wares.MostBombs} bombs", $"Up to {Wares.MostBombs} bombs", ""));
        }
        if (Game.Link.ArrowUpgrades > 0)
        {
            all.Add(new(Wares.Name(Good.Quiver), Wares.Picture(Good.Quiver), 1, $"Up to {Wares.MostArrows} arrows", $"Up to {Wares.MostArrows} arrows", ""));
        }
        if (Keepsakes.Count > 0 && !Modes.IsEven)
        {
            all.Add(new("Blue treasures", Picture("blue"), Keepsakes.Count, "Yours in every climb", "Yours in every climb", ""));
        }
        if (Captives.Freed > 0)
        {
            all.Add(new("Freed friends", Picture("friend"), Captives.Freed, "They help in gardens", "They help in gardens", ""));
        }
        if (Complaints.Read > 0)
        {
            bool all30 = Tower.Now.Part<Complaints>().IsManagement;
            all.Add(all30 ? new("The management", GeraldArt.Note, 1, "That is you", "That is you", "")
                : new("Complaints read", GeraldArt.Note, 1, $"{Complaints.Read} of {Complaints.All}", $"{Complaints.Read} of {Complaints.All}", ""));
        }
        return all;
    }

    /// The three goods that change blows, those he has.
    public static List<Belonging> Bought()
    {
        var all = new List<Belonging>();
        foreach (var good in new[] { Good.Edge, Good.Luck, Good.Coat })
        {
            if (Wares.Owned(good) is > 0 and var count)
            {
                all.Add(new(Wares.Name(good), Wares.Picture(good), count, Wares.Does(good), Wares.Brief(good), Wares.Short(good)));
            }
        }
        return all;
    }

    private static ModImage Picture(string what) => Tower.Now.Part<Gifts>().IconOf("have." + what);
}

/// The page in the item menu (L and R turn the pages), only during a climb and only when there is something on it. A mod
/// that has a menu of its own shows it too.
internal sealed class BelongingsPage : InventoryPage
{
    public override string Title => "The climb";

    public override bool IsShown => Tower.Now.Climbing && (Belongings.All().Count > 0 || Tower.Now.Climb.Gifts.Count > 0);

    public override void Draw(UiPainter p, Rectangle area)
    {
        var rows = Belongings.All();
        var gifts = GiftShelf.Of(Tower.Now.Climb);
        float left = area.X + 14 * p.S, y = area.Y + 8 * p.S, line = p.LineHeight(UiTextSize.Normal), row = Math.Min(2.1f * line, (area.Bottom - y - (gifts.Count > 0 ? 3.4f * line : 0)) / Math.Max(1, rows.Count));
        int size = (int)(row * .8f);
        foreach (var it in rows)
        {
            p.Pixels(it.Icon.Width, it.Icon.Height, it.Icon.GetPixels(), new Rectangle((int)left, (int)y, size, size));
            float x = left + size + 10 * p.S, ty = y + (size - line) / 2;
            p.Text(it.Count > 1 ? $"{it.Name} x{it.Count}" : it.Name, x, ty, UiTheme.Text);
            p.TextRight(it.Does, area.Right - 14 * p.S, ty, UiTheme.Gold);
            y += row;
        }
        if (gifts.Count == 0)
        {
            return;
        }
        p.Text("Gifts", left, y, UiTheme.Text);
        y += 1.2f * line;
        float step = Math.Min(1.8f * line, (area.Width - 28 * p.S) / gifts.Count);
        foreach (var gift in gifts.Where(g => g.Icon != null))
        {
            var icon = GiftShelf.Counted(gift);
            p.Pixels(icon.Width, icon.Height, icon.GetPixels(), new Rectangle((int)left, (int)y, (int)(step * .85f), (int)(step * .85f)));
            left += step;
        }
    }
}
