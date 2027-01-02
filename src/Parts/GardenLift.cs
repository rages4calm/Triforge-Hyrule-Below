using Triforge.Api;

namespace HyruleBelow;

internal sealed partial class Garden
{
    /// The floor where he last fell ("Climb.Notes"); 0: none.
    public const string Fell = "garden.fell";

    private static readonly string[] s_polite = ["Mind the gap. There are many.", "Thank you for not walking.", "Please hold on to your hat.", "Going places. Well, one place."];

    private readonly Dictionary<string, ModImage> _arches = new(), _cages = new();
    private string[] _lines;
    private int[] _floors;
    private int _at, _age;
    private ModImage _list;
    private ActorPicture[] _riders = [];

    /// Where the lift's plate (32 x 32) lies: left upper corner, room pixels.
    public static (int X, int Y) LiftAt(Floor floor) => floor.Number == 0 ? (190, 196) : (344, 394);

    private static bool HasLift(Floor floor) => floor.Number == 0 || StandsOn(floor);

    /// Where he may go from here: every garden he has reached, the floor where he fell, the lawn.
    private List<(int Floor, string Text)> Stops(int here)
    {
        var climb = Tower.Climb;
        var stops = new List<(int, string)>();
        int fell = climb.Notes.GetValueOrDefault(Fell);
        if (fell > 0 && fell != here)
        {
            stops.Add((fell, $"Floor {fell}, where you fell"));
        }
        for (int n = Tower.Top; n > 0; n--)
        {
            if (n != here && climb.Floors.TryGetValue(n, out var record) && record.Seen && (Tower.Blue != null ? Tower[n].IsGarden : n == 95 || n % 10 == 0 && n < 100 && record.Open))
            {
                stops.Add((n, $"Floor {n}, garden"));
            }
        }
        if (here != 0)
        {
            stops.Add((0, "Ground floor, lawn"));
        }
        return stops;
    }

    private void AtLift(Floor floor)
    {
        if (!HasLift(floor))
        {
            return;
        }
        var (x, y) = LiftAt(floor);
        if (!Close(floor, x - 2, y - 2, 36, 36) || !Asks(floor, "Lift", x + 16, y - 52))
        {
            return;
        }
        if (Modes.Of(Tower.Climb) == Mode.OneBreath)
        {
            Game.Sound.PlayEffect(SoundEffect.Error);
            Tower.Announce("No lift today. You said one breath.");
            return;
        }
        var stops = Stops(floor.Number);
        if (stops.Count == 0)
        {
            Game.Sound.PlayEffect(SoundEffect.Error);
            Tower.Announce("No garden yet. The stairs are free.");
            return;
        }
        stops.Add((-1, "Stay here"));
        _lines = stops.Select(s => s.Text).ToArray();
        _floors = stops.Select(s => s.Floor).ToArray();
        (_at, _age, _list) = (0, 0, null);
        Ready();
        Game.Actors.AreHeld = true;
        Game.Sound.PlayEffect(SoundEffect.Chime);
    }

    // how they look in the cage, for the case that the game does not draw them as it starts
    private void Ready()
    {
        var now = Crew.Pictures();
        for (int k = 0; k < now.Length; k++)
        {
            now[k] ??= k < _riders.Length ? _riders[k] : null;
        }
        _riders = now;
    }

    private void Choose(Floor floor)
    {
        _age++;
        int step = (Tower.Pressed & Buttons.Down) != 0 ? 1 : (Tower.Pressed & Buttons.Up) != 0 ? -1 : 0;
        if (step != 0)
        {
            _at = (_at + step + _lines.Length) % _lines.Length;
            _list = null;
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        _list ??= GardenArt.List("WHICH FLOOR?", _lines, _at);
        int linkY = Game.Link.Y - Machine.Top, below = linkY + 32;   // never over him and the display
        Machine.InFront(_list, 128 - _list.Width / 2, below + _list.Height < 220 ? below : Math.Max(4, linkY - 40 - _list.Height));
        bool take = (Tower.Pressed & Buttons.A) != 0, back = (Tower.Pressed & Buttons.B) != 0;
        if (_age < 6 || !take && !back)
        {
            return;
        }
        int to = back ? -1 : _floors[_at];
        _lines = null;
        Free();
        if (to >= 0)
        {
            GoTo(floor, to);
        }
    }

    /// The lift's ride to a garden, the lawn, or where he fell.
    public void GoTo(Floor from, int to)
    {
        var climb = Tower.Climb;
        var goal = Tower[to];
        var (x, y) = LiftAt(goal);
        bool stops = to == 0 || goal.IsGarden;
        Crew.Each(link => link.Facing = Facing.Down);
        Ready();
        var riders = _riders;
        int rides = climb.Notes["garden.rides"] = climb.Notes.GetValueOrDefault("garden.rides") + 1;
        if (!Tower.Ride(new Journey(to, Way.Lift)
        {
            Place = stops ? (x + 8, y + 2) : null, Tumble = false, SlowStart = .3f, SlowEnd = .3f, Frames = Math.Min(330, 120 + 9 * Math.Abs(from.Number - to)),
            Each = j => Cage(j, riders),
            Done = () =>
            {
                Game.Sound.PlayEffect(SoundEffect.Chime);
                Tower.Announce(to == 0 ? "Ground floor. Grass, sky, a castle." : stops ? $"Floor {to}. Beds, bottles, a view." : $"Floor {to}. You know the way.");
            },
        }))
        {
            return;
        }
        Tower.Part<LiftGuests>().Enter(from, to);
        Game.Sound.PlayEffect(SoundEffect.HeavyPush);
        Tower.Announce(s_polite[(rides - 1) % s_polite.Length]);
    }

    private static string Display(int floor) => floor == 0 ? "G" : floor.ToString();

    private void Cage(Journey ride, ActorPicture[] links)
    {
        string text = Display(Tower.FloorShown);
        var guests = Tower.Part<LiftGuests>();
        var guest = guests.Look(ride.Frame);
        string key = guest == null ? text : text + ":" + guest.GetHashCode();
        if (!_cages.TryGetValue(key, out var cage))
        {
            // plate, he himself, and the bars before him
            var all = new GardenArt.Pad(36, 66).Put(GardenArt.Arch(text, true), 0, 0).Put(GardenArt.Plate.Image(), 2, 33).Put(GardenArt.Arch(text, false), 0, 0);
            if (guest != null)
            {
                all.Put(guest, 10 - guest.Width / 2, 50 - guest.Height);   // (two fit in, if nobody breathes)
            }
            // (one alone in the middle; more of them shoulder to shoulder, the later ones behind)
            int inFront = Math.Min(links.Length, 2);
            for (int k = links.Length - 1; k >= 0; k--)
            {
                int row = k / 2, inRow = row == 0 ? inFront : links.Length - 2;
                int x = inRow == 1 ? guest == null || links.Length > 1 ? 10 : 18 : 3 + k % 2 * 14;
                if (links[k] is { } link)
                {
                    all.Put(link.Image, x + link.OffsetX, 27 - row * 7 + link.OffsetY);
                }
            }
            _cages[key] = cage = all.Box(1, 50, 34, 2, 0xff101828).Box(2, 50, 32, 1, 0xff48b8e8).Image();
        }
        Tower.View.Things.Add(new(cage.GetPixels(), cage.Width, cage.Height, ride.LinkAt.X - 10, ride.LinkAt.Y - 27, -1, 1, 0, 0));
        guests.Speak(ride, ride.LinkAt.X + 8, ride.LinkAt.Y - 27);
        if (Tower.Frame % 6 == 0 && ride.Part is > .1f and < .85f)
        {
            Game.Sound.PlayEffect(SoundEffect.DashStep);
        }
    }

    // the arch with the display; the plate only where the floor's picture does not have it
    private void Lift(Floor floor)
    {
        _cages.Clear();
        if (!HasLift(floor))
        {
            return;
        }
        var (x, y) = LiftAt(floor);
        if (floor.Number == 0)
        {
            Game.Graphics.DrawWorld(s_plate, 0, floor.ToWorldX(x), floor.ToWorldY(y));
        }
        string text = _lines != null && _floors[_at] >= 0 ? Display(_floors[_at]) : Display(floor.Number);
        if (!_arches.TryGetValue(text, out var arch))
        {
            _arches[text] = arch = GardenArt.Arch(text, false);
        }
        Game.Graphics.DrawWorldStanding(arch, 0, floor.ToWorldX(x - 2), floor.ToWorldY(y + 8 - arch.Height));
        if (_lines != null)
        {
            AsHim(Choose, floor);
        }
    }

    private static readonly ModImage s_plate = GardenArt.Plate.Image();
}
