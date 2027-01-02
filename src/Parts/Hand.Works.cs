using Triforge.Api;

namespace HyruleBelow;

// What an act of the tower's hand is on this floor: whether it can be done, where it comes down, and that it is done.
// Everything is seen and heard before it counts, lasts for a while only, and leaves every way open.
internal sealed partial class Hand
{
    private readonly FightMotes _motes = new();
    private TowerHand _by;          // whose hand did something last here
    private Floor _on;              // the floor all of it is on
    private bool _mild;             // the blow that falls just now is a small one

    /// How long a warning takes on this floor: a third less at the very top.
    private static int Warn(Floor floor, int frames) => frames - frames * Math.Clamp(floor.Number, 0, 100) / 300;

    /// Nothing is done by the hand here: a place to rest, the lawn, the roof.
    private static bool IsQuiet(Floor floor) => floor.Number == 0 || floor.Kind is FloorKind.Garden or FloorKind.Roof or FloorKind.Courtyard || floor.IsGarden || floor.IsCalmRoof || Garden.StandsOn(floor);

    private static Special SpecialOf(Floor floor) => Tower.Climb.Blue != null ? Special.None : Specials.Of(Tower.Climb.Seed, floor.Number);

    /// This floor has something for that act.
    public bool Has(Floor floor, HandAct act)
    {
        if (IsQuiet(floor))
        {
            return false;
        }
        bool fight = floor.Kind is FloorKind.Boss or FloorKind.Captain, own = SpecialOf(floor) == Special.Repeat, puzzle = floor.Storey.Puzzle != Puzzle.None;
        return act switch
        {
            HandAct.Loosen => !own && !puzzle && !(floor.Storey.Trick == Trick.Crumble && floor.Storey.IsRiddle) && !(floor.Storey.Winds.Count > 0 && floor.Storey.IsRiddle),
            HandAct.Machine => !own && !puzzle && MachineOf(floor) != Machinery.None,
            HandAct.Foe => !own && !puzzle && !fight && !floor.Storey.Restless,
            HandAct.Lamps => SpecialOf(floor) != Special.LightsOut,
            HandAct.Door => !own && !fight && floor.Storey.HasUp,
            HandAct.Gerald => !fight && !puzzle && floor.Storey.HasDown,
            HandAct.Rope => Crew.IsMany,
            _ => true,
        };
    }

    public string NameOf(Floor floor, HandAct act) => act switch
    {
        HandAct.Loosen => "Loosen a square",
        HandAct.Pot => "Drop a flower pot",
        HandAct.Machine => MachineOf(floor) switch { Machinery.Belts => "Turn the belts round", Machinery.Wind => "Blow", Machinery.Star => "Touch the star", _ => "Strike the orb" },
        HandAct.Hen => "Send a hen",
        HandAct.Foe => "Send somebody down",
        HandAct.Lamps => "Blow out the lamps",
        HandAct.Door => "Slam the door",
        HandAct.Gerald => "Ring for Gerald",
        HandAct.Rope => "Lay out a rope",
        HandAct.Fairy => "Let a fairy go",
        HandAct.Sign => "Put up a sign",
        _ => "Hang a lantern",
    };

    /// Where it would come down if it were done at this place (room pixels), and why it cannot be.
    public HandNo Look(Floor floor, HandAct act, int x, int y, out HandSpot spot)
    {
        spot = default;
        if (!Has(floor, act))
        {
            return HandNo.Floor;
        }
        switch (act)
        {
            case HandAct.Loosen:
                return LookLoosen(floor, x, y, ref spot);
            case HandAct.Machine:
                spot = new HandSpot { Is = true, X = x, Y = y };
                return _machine > 0 ? HandNo.Enough : HandNo.None;
            case HandAct.Lamps:
                spot = new HandSpot { Is = true, X = x, Y = y };
                return _dark > 0 ? HandNo.Enough : HandNo.None;
            case HandAct.Door:
                var up = floor.Storey.Up;
                spot = new HandSpot { Is = true, X = up.X * 8, Y = up.Y * 8 + 4, W = 32, H = 32 };
                return _slam > 0 || !Tower.Part<Goals>().MaySlam(floor) ? HandNo.Enough : HandNo.None;
        }
        bool there = FightTools.IsFloor(floor, x, y) && !floor.Storey.Solid.Contains((y >> 3) * 64 + (x >> 3));
        spot = act == HandAct.Pot ? new HandSpot { Is = there, X = x - 13, Y = y - 9, W = 26, H = 18, Round = true } : new HandSpot { Is = there, X = x - 10, Y = y - 8, W = 20, H = 14, Round = true };
        if (!there)
        {
            return HandNo.Place;
        }
        switch (act)
        {
            case HandAct.Pot:
                return _things.Count(t => t.What == HandAct.Pot) > 2 ? HandNo.Enough : HandNo.None;
            case HandAct.Hen:
                return _things.Count(t => t.What == HandAct.Hen) > 1 ? HandNo.Enough : floor.Stand(x - 8, y - 12) ? HandNo.None : HandNo.Place;
            case HandAct.Foe:
                // (never right beside anybody)
                return Crew.Standing.Any(p => p.DistanceTo(floor.ToWorldX(x - 8), floor.ToWorldY(y - 16)) < 44) || !floor.Stand(x - 8, y - 12) || NearStairs(floor, x, y, 7) ? HandNo.Place
                    : _things.Exists(t => t.What == HandAct.Foe) || !Tower.Part<Foes>().HasRoom ? HandNo.Enough : HandNo.None;
            case HandAct.Gerald:
                return !floor.Stand(x - 8, y - 12) || NearStairs(floor, x, y, 9) ? HandNo.Place : _gerald.Busy ? HandNo.Enough : HandNo.None;
            case HandAct.Rope:
                return !floor.Stand(x - 8, y - 12) ? HandNo.Place : _things.Exists(t => t.What == HandAct.Rope) ? HandNo.Enough : HandNo.None;
            case HandAct.Sign:
            case HandAct.Light:
                return !floor.Stand(x - 8, y - 12) ? HandNo.Place : _things.Count(t => t.What == act) > 3 ? HandNo.Enough : HandNo.None;
            default:
                return !floor.Stand(x - 8, y - 12) ? HandNo.Place : _things.Exists(t => t.What == act) ? HandNo.Enough : HandNo.None;
        }
    }

    private static bool NearStairs(Floor floor, int x, int y, int tiles)
    {
        bool Near((int X, int Y) s) => Math.Abs(x - s.X * 8 - 16) < 32 && y < (s.Y + 4 + tiles) * 8;
        return floor.Storey.HasDown && Near(floor.Storey.Down) || floor.Storey.HasUp && Near(floor.Storey.Up);
    }

    private HandNo LookLoosen(Floor floor, int x, int y, ref HandSpot spot)
    {
        spot = new HandSpot { X = (x - 12) & ~7, Y = (y - 12) & ~7, W = Side, H = Side };
        if (floor.Kind == FloorKind.Boss)
        {
            // a boss's platform has squares of its own, and knows which may go
            var (left, top) = (Boss.Left + (x - Boss.Left) / Side * Side, Boss.Top + (y - Boss.Top) / Side * Side);
            (spot.X, spot.Y) = (left, top);
            spot.Is = Tower.Part<Boss>().MayOpen(left, top);
            return spot.Is ? _bossHole > 0 ? HandNo.Enough : HandNo.None : HandNo.Place;
        }
        if (floor.Storey.Trick == Trick.Crumble && Tower.Part<Crumble>().CanLoosen(floor, spot.X, spot.Y, Side))
        {
            spot.Is = true;
            return HandNo.None;
        }
        bool free = Square(floor, x, y, out spot.X, out spot.Y);
        spot.Is = free;
        return _holes.Count >= MostHoles(floor) ? HandNo.Enough : free ? HandNo.None : HandNo.Place;
    }

    /// It is done: from the next frame on it comes.
    public void Do(Floor floor, HandAct act, HandSpot spot, TowerHand by)
    {
        _by = by;
        _on = floor;
        int x = spot.X + spot.W / 2, y = spot.Y + spot.H / 2;
        Tower.Say($"floor {floor.Number}: the hand: {act} at {x}, {y}");
        switch (act)
        {
            case HandAct.Loosen when floor.Kind == FloorKind.Boss:
                _bossHole = Warn(floor, 60) + Stays;
                Tower.Part<Boss>().Open(spot.X, spot.Y, Warn(floor, 60), Stays);
                Game.Sound.PlayEffect(SoundEffect.Rattle);
                break;
            case HandAct.Loosen when floor.Storey.Trick == Trick.Crumble && Tower.Part<Crumble>().CanLoosen(floor, spot.X, spot.Y, Side):
                Tower.Part<Crumble>().Loosen(floor, spot.X, spot.Y, Side, Warn(floor, 64));
                Game.Sound.PlayEffect(SoundEffect.Rattle);
                break;
            case HandAct.Loosen:
                Loosen(floor, spot.X, spot.Y);
                break;
            case HandAct.Machine:
                StartMachine(floor);
                break;
            case HandAct.Lamps:
                _dark = DarkFor;
                Game.Sound.PlayEffect(SoundEffect.Swish);
                break;
            case HandAct.Door:
                _slam = SlamFor + Warn(floor, 50);
                Game.Sound.PlayEffect(SoundEffect.Rattle);
                break;
            case HandAct.Gerald:
                _gerald.Ring(floor, x, y);
                break;
            default:
                Bring(floor, act, x, y);
                break;
        }
    }

    /// So much goes into a purse of trouble at a time: more with more Links on the floor, and only half of it while one of them is
    /// down to the last heart.
    public float Mercy(Floor floor)
    {
        if (IsQuiet(floor))
        {
            return 0;
        }
        int standing = Crew.IsMany ? Crew.Standing.Count() : 1;
        return standing == 0 ? 0 : (.8f + .2f * standing) * (Crew.FewestHearts <= 8 ? .5f : 1);
    }

    // ---- all of it, once a frame

    private void Work(Floor floor)
    {
        if (_on != floor)
        {
            return;
        }
        _bossHole = Math.Max(0, _bossHole - 1);
        Holes(floor);
        Things(floor);
        RunMachine(floor);
        Door(floor);
        _gerald.Frame(floor);
        _dark = Math.Max(0, _dark - 1);
    }

    private void DrawWorks(Floor floor)
    {
        if (_on != floor)
        {
            return;
        }
        DrawHoles(floor);
        DrawThings(floor);
        DrawMachine(floor);
        _gerald.Draw(floor);
        DrawDark(floor);
        _motes.Draw(floor);
    }

    // nobody is there any more: everything as it was
    private void ClearWorks()
    {
        if (_on is { } floor)
        {
            Mended(floor);
            StopMachine(floor);
        }
        _on = null;
        _things.Clear();
        _motes.Clear();
        _gerald.Clear();
        _dark = _slam = _bossHole = 0;
    }

    private int _bossHole;

    // ---- the door of the stairs up

    private const int SlamFor = 300;
    private int _slam;

    private void Door(Floor floor)
    {
        if (_slam == 0)
        {
            return;
        }
        _slam--;
        var goals = Tower.Part<Goals>();
        if (_slam > SlamFor)
        {
            goals.Shakes = _slam % 8 < 4 ? 1 : 2;
            return;
        }
        goals.Shakes = 0;
        if (_slam == SlamFor && !goals.Slam(floor))
        {
            _slam = 0;   // (somebody is in it already: well played)
            return;
        }
        if (_slam == 0)
        {
            goals.Unslam(floor);
        }
    }
}
