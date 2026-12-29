using Triforge.Api;

namespace HyruleBelow;

/// How the Lift looks: the cabin with its cable, its buttons, the doors on their rails, the weight, and who gets out at last.
internal sealed partial class LiftFight
{
    private const uint Spark = 0xffb0f4ff, Brass = 0xff2c92d2, Dust = 0xffccc2d0, DustDark = 0xff9a7684, Ink = 0xff1e0a12, Red = 0xff482ebc, Ivory = 0xffe2f8ff;   // 0xAABBGGRR
    private const int EmptyAt = 34, ShutAt = 128, SinksAt = 146, GoneAt = 214;       // of its end

    private static readonly uint[] s_inside = [Red, Ivory, Brass, Dust];
    private static readonly string[] s_bags = ["trunk", "case", "hats", "piano"], s_guests = ["lady", "clerk", "bones"];
    private static readonly Dictionary<int, ModImage> s_buttons = new(), s_cables = new();
    private static readonly Dictionary<(int Frame, int Rows), ModImage> s_sunk = new();
    private static uint[] s_ring;

    private static OwnArt Cabin => OwnArt.Of("lift", 3);

    protected override void Paint(Floor floor)
    {
        if (Dying)
        {
            PaintEnd(floor);
            return;
        }
        Lying(floor);
        Posts(floor);
        Weight(floor);
        foreach (var lane in _lanes)
        {
            Leaves(floor, lane);
        }
        foreach (var bag in _bags)
        {
            float t = bag.Age / (float)BagFlies, x = bag.FromX + (bag.X - bag.FromX) * t, y = bag.FromY + (bag.Y - bag.FromY) * t;
            OwnArt.Of("lift_bags", 4).Draw(floor, s_bags[bag.Kind], 0, x, y + 6, bag.FromZ * (1 - t * t) + 70 * t * (1 - t));
        }
        if (_does == Does.Hunts)
        {
            return;
        }
        var (tag, age) = Pose();
        bool lets = _does is Does.Asks or Does.Rides;
        float shake = _does == Does.Rides && Age < 290 ? Age / 3 % 2 : _does == Does.Hangs && _knock > 8 ? Age / 2 % 2 * 2 - 1 : 0;
        if (_sunk < 1)
        {
            BossArt.Shadow(floor, X, Y - 2, Z > 40 ? 50 : 72, Z > 40 ? 14 : 18, Z > 120 ? 60 : 110);
        }
        Draw(floor, tag, age, X + shake, Y, Z, _sunk, lets ? Y - 20 : Y, Hurt > 18);
        if (_does == Does.Rides)
        {
            OwnArt.Of("lift_gate", 3).Draw(floor, "gate", 0, X + shake, Y, foot: Y + 12);
        }
    }

    // the cabin with all that hangs on it; sunk: so much of it is under the floor
    private void Draw(Floor floor, string tag, int age, float x, float y, float z, float sunk, float foot, bool flash)
    {
        if (sunk >= Tall)
        {
            return;
        }
        float top = y - z - 76 + sunk;
        Cable(floor, x, top, foot - 1);
        if (sunk > 0)
        {
            int rows = Cabin.Height - (int)sunk;
            Game.Graphics.DrawWorldStanding(Upper(tag, age, rows), 0, floor.ToWorldX((int)MathF.Round(x) - Cabin.Width / 2), floor.ToWorldY((int)MathF.Round(y - z) - rows + 1), floor.ToWorldY((int)foot));
        }
        else
        {
            Cabin.Draw(floor, tag, age, x, y, z, flash: flash, foot: foot);
        }
        if (sunk > 60)
        {
            return;
        }
        // (its hand on the dial says how it is, not where; during the ride it does its best)
        int hand = _does == Does.Rides ? (int)(4 + 3.9f * MathF.Sin(Age * .045f)) : Dying ? Math.Max(0, 5 - Age / 24) : _does is Does.Opens or Does.Reels ? 4 + Age / 4 % 3 - 1 : 5;
        int dips = tag is "wind" ? 2 : 0;
        OwnArt.Of("lift_needle", 0).Draw(floor, "n" + hand, 0, x + .5f, y + dips - 57 + sunk, z, foot: foot + 1);
        if (Phase == 1 && _knows && !Dying)
        {
            OwnArt.Of("lift_lamp", 0).Draw(floor, _up ? "up" : "down", 0, x + (_up ? -26.5f : 27.5f), y - 40 + dips + sunk, z, foot: foot + 1);
        }
    }

    private static ModImage Upper(string tag, int age, int rows)
    {
        int frame = Cabin.At(tag, age);
        if (!s_sunk.TryGetValue((frame, rows), out var known))
        {
            s_sunk[(frame, rows)] = known = new ModImage(Cabin.Width, rows, Cabin.Pixels(tag, age)[..(Cabin.Width * rows)]);
        }
        return known;
    }

    // from here up out of the picture
    private static void Cable(Floor floor, float x, float low, float foot)
    {
        int high = (floor.ToWorldY((int)low) - Game.Camera.Y + 24) / 16 * 16;
        if (high <= 0)
        {
            return;
        }
        high = Math.Min(high, 320);
        if (!s_cables.TryGetValue(high, out var known))
        {
            var px = new uint[4 * high];
            for (int k = 0; k < px.Length; k++)
            {
                px[k] = (k % 4) switch { 0 or 3 => Ink, 1 => (k / 4) % 4 < 2 ? 0xffb0a49a : 0xff8e7268, _ => (k / 4) % 4 < 2 ? 0xff8e7268 : 0xff60423c };
            }
            s_cables[high] = known = new ModImage(4, high, px);
        }
        Game.Graphics.DrawWorldStanding(known, 0, floor.ToWorldX((int)MathF.Round(x) - 2), floor.ToWorldY((int)MathF.Round(low)) - high, floor.ToWorldY((int)foot));
    }

    private (string Tag, int Age) Pose()
    {
        if (Hurt > 6 && _does is Does.Opens or Does.Reels or Does.Rides or Does.Arrives && Hurt > 6)
        {
            return ("hurt", 24 - Hurt);
        }
        int opening = Cabin.Lasts("opens") - 40;
        return _does switch
        {
            Does.Slams => Age % 40 < 6 ? ("sulk", 0) : _lanes.Exists(l => l.Age is >= LaneWarns and < LaneWarns + 30) ? ("slam", _lanes.Find(l => l.Age >= LaneWarns).Age - LaneWarns) : ("wind", Age - 6),
            Does.Spits => Age < 18 ? ("wind", Age) : Age < 90 ? ("slot", Age) : ("land", 60),
            Does.Sinks or Does.Travels or Does.Hoists => ("travel", 0),
            Does.Bursts => _sunk > 0 ? ("slam", 20) : ("land", Age - 7),
            Does.Falls => ("opens", 0),
            Does.Opens => Age < 17 ? ("opens", Age) : ("open", Age),
            Does.Shuts => ("shuts", Age),
            Does.Reels => ("broke", Age),
            Does.Hangs => _knock > 0 ? ("opens", 0) : Age % 86 > 66 ? ("wind", 10) : ("sulk", Age),
            Does.Asks => Age < 11 ? ("opens", 6 + Age) : ("asks", Age),
            Does.Rides => ("bliss", Age),
            Does.Arrives => ("cry", Age),
            _ => ("sulk", Age),
        };
    }

    // (only in the first part anybody needs them)
    private void Posts(Floor floor)
    {
        if (Phase > 1)
        {
            return;
        }
        foreach (int side in s_sides)
        {
            var (x, y) = Post(side);
            string way = side < 0 ? "up" : "down";
            string tag = IsDead ? way + "_off" : _called == side ? way + "_lit" : _called == 0 && (!_knows || _missed > 0 && side < 0 == _up) ? way + "_blink" : way;
            BossArt.Shadow(floor, x, y - 1, 24, 7);
            OwnArt.Of("lift_post", 3).Draw(floor, tag, Tower.Now.Frame, x, y);
        }
    }

    private void Weight(Floor floor)
    {
        if (!_iron)
        {
            return;
        }
        float x = WeightX, y = WeightY;
        BossArt.Shadow(floor, x, y - 3, 44, 14, 110);
        Cable(floor, x, y - _weightZ - 47, y - 1);
        OwnArt.Of("lift_weight", 4).Draw(floor, _knock > 8 ? "ow" : _calm < 80 && _does == Does.Hangs && Z < High - 2 || _does == Does.Falls ? "awake" : "sleep", 0, x + (_knock > 8 ? _knock / 2 % 2 * 2 - 1 : 0), y, _weightZ, flash: _knock > 13);
    }

    private void Lying(Floor floor)
    {
        if (_does is Does.Sinks or Does.Hunts or Does.Bursts)
        {
            bool goes = _does == Does.Hunts;
            float x = goes ? _toX : X, y = (goes ? _toY : Y) - 6;
            var shaft = OwnArt.Of("lift_shaft");
            if (_does != Does.Bursts || Age < 40)
            {
                shaft.Lie(goes && Age > 34 ? "shines" : "opens", _does == Does.Bursts ? Math.Max(0, 38 - Age) / 4 + (Age < 24 ? 20 : 0) : Age, x, y);
            }
        }
        foreach (var lane in _lanes)
        {
            if (lane.Age < LaneWarns + LaneShuts + 8)
            {
                Tower.Now.View.Things.Add(new(lane.Rails ??= Rails(floor, lane), 320, 26, 96, lane.Y - 17, 0, 1, 0, 0) { Seen = lane.Age < LaneWarns && lane.Age / 6 % 2 == 0 ? 150 : 250 });
            }
        }
        foreach (var bag in _bags)
        {
            int grown = 14 + bag.Age * 22 / BagFlies;
            Tower.Now.View.Things.Add(new(s_ring ??= Target(), 44, 26, bag.X - 22, bag.Y - 15, 0, 1, 0, 0) { Seen = bag.Age / 5 % 2 == 0 ? 256 : 150 });
            BossArt.Shadow(floor, bag.X, bag.Y - 2, grown, grown / 2, 60 + bag.Age);
        }
        if (_does == Does.Asks)
        {
            OwnArt.Of("lift_carpet").Lie("roll", Age, X, Y + 27);
        }
        if (_does == Does.Travels && Age > Up && FightTools.Far(X, Y, _toX, _toY) > 8)
        {
            BossArt.Shadow(floor, _toX, _toY - 2, 50, 14, 60);
        }
    }

    // a round target on the floor
    private static uint[] Target()
    {
        var px = new uint[44 * 26];
        for (int k = 0; k < px.Length; k++)
        {
            float dx = (k % 44 - 21.5f) / 21, dy = (k / 44 - 12.5f) / 12, far = MathF.Sqrt(dx * dx + dy * dy), turn = MathF.Atan2(dy, dx) / MathF.Tau * 8 + 8;
            px[k] = far is < 1 and > .84f && turn % 1 < .7f ? Red : far is < 1.04f and > .8f && turn % 1 < .74f ? Ink : 0;
        }
        return px;
    }

    // two rails along the lane, and arrows to where the leaves will meet
    private static uint[] Rails(Floor floor, Lane lane)
    {
        const int high = 26;
        var px = new uint[320 * high];
        for (int x = 0; x < 320; x++)
        {
            for (int y = 0; y < high; y++)
            {
                if (!FightTools.IsFloor(floor, 96 + x, lane.Y - 17 + y))
                {
                    continue;
                }
                float off = MathF.Abs(96 + x - lane.Meet);
                int bow = Math.Abs(y - high / 2);
                px[y * 320 + x] = y is 1 or high - 3 ? Spark : y is 0 or 2 or high - 4 or high - 2 ? Brass : y == high - 1 ? Ink
                    : bow < 7 && (off - bow) % 26 is >= 8 and < 13 && off > 16 ? Red : off < 2 ? Red : 0;
            }
        }
        return px;
    }

    private static void Leaves(Floor floor, Lane lane)
    {
        // (they come up out of the rail's ends)
        float rises = Math.Max(0, 1 - (lane.Age - LaneWarns + 22) / 14f), falls = Math.Max(0, (lane.Age - LaneWarns - LaneShuts - LaneStays - 6) / 12f);
        float hidden = Math.Max(rises, falls);
        if (hidden >= 1)
        {
            return;
        }
        var art = OwnArt.Of("lift_leaf", 4);
        var (left, right) = Seams(lane);
        int back = lane.Age < LaneWarns ? lane.Age / 2 % 2 : 0;
        float down = hidden * 60;
        if (down > 0)
        {
            int rows = art.Height - (int)down;
            var upper = new ModImage(art.Width, rows, art.Pixels("leaf", 0)[..(art.Width * rows)]);
            Game.Graphics.DrawWorldStanding(upper, 0, floor.ToWorldX((int)left - 42 - back), floor.ToWorldY((int)lane.Y - rows), floor.ToWorldY((int)lane.Y));
            Game.Graphics.DrawWorldStanding(upper, 0, floor.ToWorldX((int)right - 4 + back), floor.ToWorldY((int)lane.Y - rows), floor.ToWorldY((int)lane.Y), flipX: true);
            return;
        }
        BossArt.Shadow(floor, left - 19, lane.Y, 40, 8);
        BossArt.Shadow(floor, right + 19, lane.Y, 40, 8);
        art.Draw(floor, "leaf", 0, left - 19 - back, lane.Y);
        art.Draw(floor, "leaf", 0, right + 19 + back, lane.Y, flip: true);
    }

    // one of the round ones with a number
    private static ModImage Button(int number)
    {
        if (!s_buttons.TryGetValue(number, out var known))
        {
            var px = new uint[13 * 13];
            for (int k = 0; k < px.Length; k++)
            {
                float dx = k % 13 - 6, dy = k / 13 - 6, far = dx * dx + dy * dy;
                px[k] = far > 42 ? 0 : far > 30 ? Ink : far > 18 ? dx + dy < 0 ? Spark : Brass : Ivory;
            }
            Pixels.Small(px, 13, number.ToString(), 5, 4, Ink);
            s_buttons[number] = known = new ModImage(13, 13, px);
        }
        return known;
    }

    // ---- everybody out

    private static readonly int[] s_outAt = [EmptyAt + 12, EmptyAt + 32, EmptyAt + 54];

    protected override bool Dies(Floor floor)
    {
        switch (Age)
        {
            case 0:
                if (_does is Does.Rides)
                {
                    PutOut(floor);
                }
                Leave();
                (_does, _iron, _sunk, Z) = (Does.Reels, false, 0, 0);
                Says("It was... a nice ride.", Tall, 60);
                Game.Sound.PlayEffect(SoundEffect.Shatter);
                break;
            case EmptyAt:
                LiftSign.Ring();
                Tower.Now.Announce("Everybody out, please.");
                break;
            case EmptyAt + 40:
                Says("Is this the lobby?", 50, 60);
                break;
            case ShutAt:
                Game.Sound.PlayEffect(SoundEffect.DoorShut);
                Says("Going down.", Tall, 40);
                break;
            case SinksAt:
                Game.Sound.PlayEffect(SoundEffect.StairsDown);
                break;
            case GoneAt - 12:
                LiftSign.Ring();
                break;
        }
        _sunk = Age < SinksAt ? 0 : Math.Min(Tall, (Age - SinksAt) * 2);
        if (Array.IndexOf(s_outAt, Age) >= 0)
        {
            Game.Sound.PlayEffect(SoundEffect.DashStep);
        }
        if (Age < GoneAt)
        {
            return false;
        }
        for (int k = 0; k < s_guests.Length; k++)
        {
            var (x, y) = Guest(k);
            for (int n = 0; n < 8; n++)
            {
                Motes.Add(x, y, 4 + n * 3, MathF.Cos(n * 2.4f), MathF.Sin(n * 2.4f) * .5f, .5f, 34, 7, Dust, DustDark);
            }
        }
        Game.Sound.PlayEffect(SoundEffect.Poof);
        return true;
    }

    // where this one is by now: out over the carpet, then each its own way
    private (float X, float Y) Guest(int k)
    {
        int age = Age - s_outAt[k];
        float side = k switch { 0 => -1, 1 => 1, _ => -.35f }, off = Math.Max(0, age - 16);
        return (Math.Clamp(X + side * off * .8f, 112, 400), Math.Min(Y - 6 + Math.Min(age, 22) * .9f + (k == 2 ? off * .5f : 0), 456));
    }

    private void PaintEnd(Floor floor)
    {
        if (Age >= SinksAt - 8)
        {
            OwnArt.Of("lift_shaft").Lie("opens", Age < GoneAt - 14 ? Age - SinksAt + 8 : Math.Max(0, GoneAt - 6 - Age), X, Y - 6);
        }
        else
        {
            BossArt.Shadow(floor, X, Y - 2, 72, 18, 110);
        }
        var (tag, age) = Age < EmptyAt ? ("broke", Age) : Age < ShutAt ? ("open", Age) : ("calm", Age - ShutAt);
        Draw(floor, tag, age, X, Y, 0, _sunk, Y - 12, false);
        for (int k = 0; k < s_guests.Length; k++)
        {
            if (Age >= s_outAt[k] && Age < GoneAt)
            {
                var (x, y) = Guest(k);
                BossArt.Shadow(floor, x, y, 16, 5);
                OwnArt.Of("lift_guest", 3).Draw(floor, s_guests[k], Age, x, y, flip: k == 1);
            }
        }
        // the cap was never tied on
        if (Age > SinksAt + 35)
        {
            float t = Age - SinksAt - 36;
            OwnArt.Of("lift_cap").Draw(floor, "cap", 0, X + 13, Y - 2, Math.Max(0, 16 + 2 * t - .1f * t * t), foot: Y + 2);
        }
    }
}
