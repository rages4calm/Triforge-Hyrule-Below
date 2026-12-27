using System.Reflection;
using Triforge.Api;

namespace HyruleBelow;

/// A gift as the HUD and the hero's page show it.
internal readonly record struct GiftSign(string Title, ModImage Icon, int Count);

/// The gifts he has, once each. Gifts was written at the same time by somebody else: its Owned, IconOf(id) and list of
/// cards are looked up by name, and without them the plain names are shown. (All three there: this may be a plain call.)
internal static class GiftShelf
{
    private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    private static readonly List<GiftSign> s_signs = new();
    private static readonly MethodInfo s_icon = typeof(Gifts).GetMethod("IconOf", Any, [typeof(string)]);
    private static readonly Gifts.Card[] s_cards = typeof(Gifts).GetField("s_all", Any)?.GetValue(null) as Gifts.Card[] ?? [];
    private static List<string> s_of;
    private static int s_count = -1;

    public static IReadOnlyList<GiftSign> Of(Climb climb)
    {
        if (s_of == climb.Gifts && s_count == climb.Gifts.Count)
        {
            return s_signs;
        }
        (s_of, s_count) = (climb.Gifts, climb.Gifts.Count);
        s_signs.Clear();
        foreach (var gift in climb.Gifts.GroupBy(id => id))
        {
            var icon = s_icon?.Invoke(Tower.Now.Part<Gifts>(), [gift.Key]) as ModImage;
            s_signs.Add(new GiftSign(s_cards.FirstOrDefault(card => card.Id == gift.Key)?.Title ?? gift.Key.ToUpperInvariant(), icon, gift.Count()));
        }
        return s_signs;
    }
}
