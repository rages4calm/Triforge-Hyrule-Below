using Triforge.Api;

namespace HyruleBelow;

/// The numbers of this climb that he reads, and what each of them becomes. How many there are is told as it is; how many
/// come is kept between a least and a most, so that every climb gets a fair fight.
internal sealed partial class AuditFight
{
    private const int Foes = 0, Falls = 1, Gifts = 2, Time = 3, Losses = 4;
    private const int Marked = 40;                    // frames a gift's place is marked before it comes down
    private const int HandWaits = 54, HandRuns = 290; // the clock's hand: it only shows, then it goes round
    private const float HandTurns = .019f;           // a frame
    private const float LineGoes = 2.6f;
    private const int LineWaits = 50, Gap = 27;       // the red line: it blinks at the rim first; half of its gap
    private const int WhipLasts = 236, Unrolled = 66, Glows = 72, Burning = 104, Rolled = 196;
    private const int Stamps = 5;                     // on the receipt; the first is so far from him, each so far from the last
    private const float FirstStamp = 46, StampStep = 40;

    private sealed class Bill { public float X, Y, Z, FromX, FromY, ToX, ToY, Dx, Dy; public int Age, Waits; }
    private sealed class Gift { public float X, Y; public int Age; }
    private sealed class Line { public float X, Dx; public int GapY, Age; }

    private readonly List<Bill> _bills = new();
    private readonly List<Gift> _gifts = new();
    private readonly List<Line> _lines = new();
    private readonly List<(int X, int Y)> _voids = new();
    private readonly List<string> _printed = new();   // the receipt so far
    private int _item, _handAge, _handSign, _voidAge, _more, _moreIn, _swing;
    private float _hand, _whip, _whipFrom;

    private bool IsItemOver => _more == 0 && _bills.Count == 0 && _gifts.Count == 0 && _lines.Count == 0 && _handAge == 0 && (_voidAge == 0 || _voidAge > 80);

    private void ClearItems()
    {
        _bills.Clear();
        _gifts.Clear();
        _lines.Clear();
        _voids.Clear();
        (_handAge, _voidAge, _more, _moreIn) = (0, 0, 0, 0);
    }

    private static int Between(int least, int most, int number) => Math.Clamp(number, least, most);

    // the next number, out loud and on the receipt
    private void Read()
    {
        if (_order.Count == 0)
        {
            int[] all = [Foes, Falls, Gifts, Time, Losses];
            for (int k = 4; k > 0; k--)
            {
                int other = Dice.Next(k + 1);
                (all[k], all[other]) = (all[other], all[k]);
            }
            foreach (int item in all.OrderBy(i => i == _item && _numbers > 0))   // (never the same twice in a row)
            {
                _order.Enqueue(item);
            }
        }
        _item = _order.Dequeue();
        _numbers++;
        var climb = Tower.Now.Climb;
        long minutes = climb.Frames / 3600;
        string time = $"{minutes / 60}:{minutes % 60:00}";
        var (words, line) = _item switch
        {
            Foes => (climb.Foes == 0 ? "Foes: 0. Nobody believes that." : $"Foes: {climb.Foes}. Undeclared.", $"FOES {climb.Foes}"),
            Falls => (climb.Falls == 0 ? "Falls: 0. Let us correct that." : $"Falls: {climb.Falls}. Flying without a permit.", $"FALLS {climb.Falls}"),
            Gifts => (climb.Gifts.Count == 0 ? "Gifts: 0. I will estimate." : $"Gifts: {climb.Gifts.Count}. Taxable.", $"GIFTS {climb.Gifts.Count}"),
            Time => ($"Time: {time}. Overtime.", $"TIME {time}"),
            _ => (climb.Losses == 0 ? "Losses: 0. Here is an advance." : $"Losses: {climb.Losses}. Carried forward.", $"LOSSES {climb.Losses}"),
        };
        // (one line for each thing he counts, with its newest number: the paper would grow past its picture in a long fight)
        string kind = line[..(line.IndexOf(' ') + 1)];
        if (!_printed.Contains(line))
        {
            _printed.RemoveAll(old => old.StartsWith(kind, StringComparison.Ordinal));
            _printed.Add(line);
        }
        Do(Does.Reads, 74);
        Says(words, 84, 120);
    }

    private void Launch(Floor floor, (int X, int Y) feet)
    {
        var climb = Tower.Now.Climb;
        int harder = _part - 1;
        switch (_item)
        {
            case Foes:
                int bills = Between(5, 7, 4 + climb.Foes / 80) + harder;
                for (int k = 0; k < bills; k++)
                {
                    // a fan over his head first, then one after the other
                    float way = MathF.PI * (1 + (k + .5f) / bills);
                    AddBill(X, Y - 20, Math.Clamp(X + 78 * MathF.Cos(way), 108, 404), Math.Max(216, Y - 6 + 44 * MathF.Sin(way)), 50 + 19 * k);
                }
                Game.Sound.PlayEffect(SoundEffect.BeeBuzz);
                break;
            case Falls:
                OpenSquares(feet, Between(4, 7, 3 + climb.Falls / 2) + harder);
                break;
            case Gifts:
                _more = Between(6, 9, 5 + climb.Gifts.Count / 3) + harder;
                _moreIn = 1;
                break;
            case Time:
                _handAge = 1;
                _handSign = Dice.Next(2) * 2 - 1;
                _hand = MathF.Atan2(feet.Y - Y, feet.X - X) + MathF.PI;
                break;
            default:
                _more = Between(2, 3, 2 + climb.Losses / 4) + harder / 2;
                _moreIn = 1;
                break;
        }
    }

    private void AddBill(float x, float y, float toX, float toY, int waits) =>
        _bills.Add(new Bill { X = x, Y = y, Z = 20, FromX = x, FromY = y, ToX = toX, ToY = toY, Waits = waits });

    // squares without a permit: first the one under Link, never the one he himself stands on
    private void OpenSquares((int X, int Y) feet, int count)
    {
        _voids.Clear();
        _voidAge = 1;
        int lx = 96 + (feet.X - 96) / 32 * 32, ly = 208 + (feet.Y - 208) / 32 * 32;
        for (int k = 0; k < 60 && _voids.Count < count; k++)
        {
            var (x, y) = k == 0 ? (lx, ly) : (96 + 32 * Dice.Next(10), 208 + 32 * Dice.Next(8));
            if (Boss.MayOpen(x, y) && FightTools.Far(x + 16, y + 16, X, Y) > 44)
            {
                _voids.Add((x, y));
                Boss.Open(x, y, 56, 280);
            }
        }
    }

    private void Items(Floor floor, (int X, int Y) feet)
    {
        if (_more > 0 && --_moreIn <= 0)
        {
            _more--;
            if (_item == Gifts)
            {
                // every other one where Link is, the rest beside him
                bool near = _more % 2 == 0;
                var (x, y) = Carried(floor, feet.X + (near ? 0 : Dice.Next(-70, 71)), feet.Y + (near ? 0 : Dice.Next(-50, 51)), 12);
                _gifts.Add(new Gift { X = x, Y = y });
                _moreIn = 20;
            }
            else
            {
                bool left = _more % 2 == 0;
                _lines.Add(new Line { X = left ? 100 : 412, Dx = left ? LineGoes : -LineGoes, GapY = Math.Clamp(feet.Y + Dice.Next(-52, 53), 250, 432) });
                _moreIn = 74;
                Game.Sound.PlayEffect(SoundEffect.SwordCharged);
            }
        }
        Bills(floor, feet);
        foreach (var gift in _gifts)
        {
            if (++gift.Age == Marked)
            {
                Game.Sound.PlayEffect(SoundEffect.Thud);
            }
            if (gift.Age >= Marked && gift.Age < Marked + 5)
            {
                FightCrew.HurtWhere(floor, gift, static (g, at) => FightTools.Far(g.X, g.Y, at.X, at.Y - 2) < 19, Burns, true);
            }
            if (gift.Age == Marked + 34)
            {
                Scraps(gift.X, gift.Y - 14, 5);
            }
        }
        _gifts.RemoveAll(g => g.Age > Marked + 46);
        foreach (var line in _lines)
        {
            line.Age++;
            if (line.Age > LineWaits)
            {
                line.X += line.Dx;
                FightCrew.HurtWhere(floor, line, static (l, at) => Math.Abs(l.X - at.X) < 7 && Math.Abs(at.Y - 4 - l.GapY) > Gap - 4, Burns, true);
            }
        }
        _lines.RemoveAll(l => l.X is < 96 or > 416);
        if (_voidAge > 0 && ++_voidAge > 330)
        {
            _voidAge = 0;
        }
        if (_handAge > 0)
        {
            Tick(floor);
        }
    }

    private void Bills(Floor floor, (int X, int Y) feet)
    {
        for (int k = _bills.Count - 1; k >= 0; k--)
        {
            var bill = _bills[k];
            bill.Age++;
            if (bill.Age <= bill.Waits)
            {
                float t = Math.Min(1, bill.Age / 30f);
                t = t * (2 - t);
                (bill.X, bill.Y, bill.Z) = (bill.FromX + (bill.ToX - bill.FromX) * t, bill.FromY + (bill.ToY - bill.FromY) * t + 2 * MathF.Sin(bill.Age * .2f), 20);
                if (bill.Age == bill.Waits)
                {
                    float far = Math.Max(1, FightTools.Far(bill.X, bill.Y, feet.X, feet.Y - 6));
                    (bill.Dx, bill.Dy) = ((feet.X - bill.X) / far * 2.8f, (feet.Y - 6 - bill.Y) / far * 2.8f);
                    Game.Sound.PlayEffect(SoundEffect.Swish);
                }
                continue;
            }
            (bill.X, bill.Y, bill.Z) = (bill.X + bill.Dx, bill.Y + bill.Dy, Math.Max(4, bill.Z - .7f));
            if (FightTools.IsCut(floor, bill.X, bill.Y, 34, 18))
            {
                Scraps(bill.X, bill.Y, 5);
                Game.Sound.PlayEffect(SoundEffect.GrassRustle);
                _bills.RemoveAt(k);
            }
            else if (bill.Z < 12 && FightCrew.IsMet(floor, bill.X, bill.Y, 5, 3))
            {
                FightCrew.Hurt(floor, bill.X, bill.Y, 5, 3, Burns, true);
                Scraps(bill.X, bill.Y, 4);
                _bills.RemoveAt(k);
            }
            else if (bill.X is < 40 or > 472 || bill.Y is < 190 or > 520)
            {
                _bills.RemoveAt(k);
            }
        }
    }

    // the clock: he stands in its middle, and there the hand is slow
    private void Tick(Floor floor)
    {
        _handAge++;
        if (_handAge > HandWaits)
        {
            _hand += _handSign * HandTurns;
            if (_handAge % 30 == 0)
            {
                Game.Sound.PlayEffect(SoundEffect.MenuCursor);
            }
            FightCrew.HurtWhere(floor, this, static (he, at) => he.OnTheHand(at.X, at.Y - 3, he._hand), Burns, true);
        }
        if (_handAge > HandWaits + HandRuns)
        {
            _handAge = 0;
        }
    }

    // (seen from above at a slant everything round is a little flat: the hand, too)
    private bool OnTheHand(float x, float y, float turn)
    {
        float dx = MathF.Cos(turn), dy = MathF.Sin(turn), along = (x - X) * dx + (y - Y) * dy, beside = Math.Abs((x - X) * dy - (y - Y) * dx);
        return along > 12 && beside < 8;
    }

    // ---- the receipt on the floor: it runs out, its red stamps catch fire, he sweeps with it

    private void Whip(Floor floor, (int X, int Y) feet)
    {
        if (Age == 24)
        {
            _whip = _whipFrom = MathF.Atan2(feet.Y - Y, feet.X - X);
            _swing = Dice.Next(2) * 2 - 1;
            Says(Dice.Next(3) switch { 0 => "Your receipt.", 1 => "Please keep this.", _ => "Sign at the flames." }, 84, 80);
            Game.Sound.PlayEffect(SoundEffect.Boomerang);
        }
        // towards the end of this part some bills come with it
        if (Age == Unrolled && Left <= Third + 3)
        {
            for (int k = 0; k < 3; k++)
            {
                AddBill(X, Y - 20, X + 34 * (k - 1), Math.Max(216, Y - 50), 60 + 26 * k);
            }
        }
        _flip = MathF.Cos(_whip) < 0;
        if (Age == Burning)
        {
            Game.Sound.PlayEffect(SoundEffect.Flame);
        }
        if (Age is > Burning and < Rolled)
        {
            // there and back again
            _whip = _whipFrom + _swing * .62f * MathF.Sin((Age - Burning) * MathF.PI * 1.5f / (Rolled - Burning));
            for (int k = 0; k < Stamps; k++)
            {
                var (x, y) = OnTheReceipt(FirstStamp + k * StampStep, _whip);
                if (FightTools.IsFloor(floor, x, y))
                {
                    FightCrew.HurtWhere(floor, (X: x, Y: y), static (stamp, at) => FightTools.Far(stamp.X, stamp.Y, at.X, at.Y - 2) < 14, Burns, true);
                }
            }
        }
        if (Age >= _lasts)
        {
            Send();
        }
    }

    /// The place on the receipt so far from him: it lies in waves.
    private (float X, float Y) OnTheReceipt(float along, float way)
    {
        float wave = 15 * MathF.Sin(along * .045f) * Math.Min(1, along / 40), dx = MathF.Cos(way), dy = MathF.Sin(way);
        return (X + dx * along - dy * wave, Y - 2 + dy * along + dx * wave);
    }

    private float Reaches => Age < 28 ? 0 : Age < Unrolled ? (Age - 28) * 230f / (Unrolled - 28) : Age < Rolled ? 230 : Math.Max(0, 230 - (Age - Rolled) * 8);
}
