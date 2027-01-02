using Triforge.Api;

namespace HyruleBelow;

// The things of a house: what they do for whoever climbs it. What they earn is the landlord's matter (Used).
internal sealed partial class GuestTower
{
    /// Somebody used this thing and paid so many rupees for it.
    public static event Action<Floor, BlueThing, int> Used;

    private readonly List<(string Text, int X, int Y)> _signs = new();   // before each of them
    private string _says;        // what came of it
    private int _saysAge, _saysX, _saysY;

    private const int Drink = 10, Night = 20, Song = 3;

    private static readonly string[] s_gerald =
    [
        "Good evening. Or morning. I have no window.", "Do you have an appointment? Nobody has.", "The stairs are behind you. They were there first.", "I am not staff. I am furniture with a pension.",
        "Please fall quietly. Others are falling too.", "He pays me by the day. The days got shorter.", "If you meet the owner: I was working.", "Mind the floor. All of it.",
    ];

    private void InHouse(Floor floor)
    {
        var things = floor.Blue.Things;
        var (lx, ly) = floor.LinkAt;
        for (int k = 0; k < things.Count; k++)
        {
            var thing = things[k];
            if (thing.What == Thing.Plant || Solids.Of(thing) is not { } size)
            {
                continue;
            }
            var (tx, ty) = Blueprint.TileOf(thing);
            int middle = tx * 8 + size.W * 4, bottom = (ty + size.H) * 8;
            // (a bed is got into from its side, the rest is for who stands before it)
            bool faced = thing.What == Thing.Bed
                ? ly + 24 > ty * 8 && ly + 8 < bottom && (lx + 16 >= tx * 8 - 6 && lx < tx * 8 && Game.Link.Facing == Facing.Right || lx <= (tx + size.W) * 8 + 6 && lx > tx * 8 && Game.Link.Facing == Facing.Left)
                  || Math.Abs(lx + 8 - middle) <= 20 && ly + 16 >= bottom && ly <= bottom + 6 && Game.Link.Facing == Facing.Up
                : Math.Abs(lx + 8 - middle) <= size.W * 4 + 4 && ly + 16 >= bottom && ly <= bottom + 6 && Game.Link.Facing == Facing.Up;
            if (!faced)
            {
                continue;
            }
            int under = bottom + 44;
            if (thing.What == Thing.Sign)
            {
                _signs.Add((BuildItems.Signs[thing.Kind % BuildItems.Signs.Length], middle, under));
                return;
            }
            string ask = thing.What switch
            {
                Thing.Vending => $"A: A drink, {Drink} rupees", Thing.Bed => $"A: A night, {Night} rupees", Thing.Gerald => "A: Talk", Thing.Bench => "A: Sit down", _ => $"A: A song, {Song} rupees",
            };
            if (!Crew.IsGuest)
            {
                return;
            }
            _near[Crew.Now] = true;
            bool asks = _says == null || Crew.IsMany && (_saysX, _saysY) != (middle, under);   // (what was said stands in its place)
            if (asks)
            {
                _signs.Add((ask, middle, under));
            }
            if ((Tower.Pressed & Buttons.A) != 0)
            {
                (_says, _saysAge, _saysX, _saysY) = (Use(floor, thing, k), 0, middle, under);
                if (asks)
                {
                    _signs.RemoveAt(_signs.Count - 1);
                }
            }
            return;
        }
    }

    private static bool Pays(int price)
    {
        if (Game.Link.Rupees < price)
        {
            Game.Sound.PlayEffect(SoundEffect.Error);
            return false;
        }
        Game.Link.Rupees -= price;
        return true;
    }

    /// Game.Link uses it and pays. What comes of it, in words.
    internal static string Use(Floor floor, BlueThing thing, int place)
    {
        var notes = floor.Record.Notes;
        string note = "house." + place;
        int times = notes.GetValueOrDefault(note);
        var dice = floor.Random(note + "." + times);
        int price = thing.What switch { Thing.Vending => Drink, Thing.Bed => Night, Thing.Jukebox => Song, _ => 0 };
        if (!Pays(price))
        {
            return thing.What == Thing.Jukebox ? "Three rupees. It is old, not stupid." : "You cannot afford this. Few can.";
        }
        notes[note] = times + 1;
        Used?.Invoke(floor, thing, price);
        switch (thing.What)
        {
            case Thing.Vending:
                Game.Sound.PlayEffect(SoundEffect.Thud);
                switch (dice.Below(10))
                {
                    case 0:
                        return "It keeps the bottle. And the rupees.";
                    case 1:
                        Heal(64);
                        return "Two came out. Say nothing.";
                    default:
                        Heal(24);
                        return dice.Below(3) switch { 0 => "Red. It tastes red.", 1 => "Cold. That is its best side.", _ => "Shaken by somebody before you." };
                }
            case Thing.Bed:
                Game.Sound.PlayEffect(SoundEffect.MenuCursor);
                Heal(160);
                return "You slept four seconds. Checkout was at three.";
            case Thing.Bench:
                if (times == 0)
                {
                    Heal(8);
                    return "You sit. It helps a little.";
                }
                return "You sit. Nothing more happens.";
            case Thing.Gerald:
                Game.Sound.PlayEffect(SoundEffect.MenuCursor);
                return s_gerald[(times + floor.Number) % s_gerald.Length];
            default:
                Game.Sound.PlayEffect(SoundEffect.Thud);
                var songs = Soundtrack.Songs().Tracks;
                if (songs.Count == 0)
                {
                    return "It hums. That is the song.";
                }
                var song = songs[dice.Below(songs.Count)];
                Tunes.Record = song.Choice;
                return Soundtrack.TitleOf(song.Choice);
        }
    }

    // (an eighth of a heart is one)
    private static void Heal(int by)
    {
        var m = Game.Memory;
        m.link_health_current = (byte)Math.Min(m.link_health_capacity, m.link_health_current + by);
        Game.Sound.PlayEffect(SoundEffect.ItemGet);
    }

    // what moves, and what was said last
    private void House(Floor floor)
    {
        foreach (var thing in floor.Blue.Things)
        {
            if (thing.What == Thing.Gerald && GeraldArt.Him() is { } him)
            {
                // behind his table: what is under its edge is not to be seen
                var (tx, ty) = Blueprint.TileOf(thing);
                bool looksRight = Crew.NearestAt(floor.ToWorldX(tx * 8 + 16), floor.ToWorldY(ty * 8 + 16)).X - floor.ToWorldX(0) + 8 > tx * 8 + 16;
                int nods = Tower.Frame / 40 % 5 == 0 ? 1 : 0, x = floor.ToWorldX(tx * 8 + 8), y = floor.ToWorldY(ty * 8 - 8), foot = floor.ToWorldY(ty * 8 + 8);
                Game.Graphics.DrawWorldStanding(Upper(him.Body), 0, x, y + him.Head.Height, foot);
                Game.Graphics.DrawWorldStanding(him.Head, 0, x, y + nods, foot + 1, 2, !looksRight);
            }
        }
        if (_says != null && Tower.Playing)
        {
            Say(floor, _says, _saysX, _saysY);
            if (++_saysAge > 170)
            {
                _says = null;
            }
        }
    }

    private static ModImage s_upper;
    private static ModImage Upper(ModImage body) => s_upper ??= body.Crop(0, 0, body.Width, Math.Min(body.Height, 8));
}
