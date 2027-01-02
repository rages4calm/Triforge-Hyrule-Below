using Triforge.Api;

namespace HyruleBelow;

// The light in the squares, the beams, the marks, and the knight himself. Nothing here flashes over the whole picture: the
// squares swell with the beat (not twice a second), and what warns grows slowly.
internal sealed partial class DiscoFight
{
    private enum Mark { None = -1, Round, Star, Heart, Triangle, Feet, Up, Right, Down, Left }

    private static uint C(int r, int g, int b, int a = 255) => (uint)(a << 24 | b << 16 | g << 8 | r);
    // blue, gold, pink, green: far apart in lightness too, and each has its own mark
    private static readonly uint[] s_deep = [C(28, 72, 232), C(240, 160, 8), C(232, 32, 144), C(16, 160, 80)];
    private static readonly uint[] s_light = [C(150, 200, 255), C(255, 240, 130), C(255, 170, 215), C(170, 255, 170)];

    private readonly int[] _deal = new int[Columns * Rows];         // each square's colour, -1: none (a lamp stands there)
    private readonly int[] _order = new int[Columns * Rows];        // in which they go out at his end
    private static readonly Dictionary<int, uint[]> s_tiles = new();

    // ---- who gets which colour

    private static bool HasLamp(Floor floor, int i, int j) =>
        floor.Storey.Torches.Exists(t => t.X * 8 + 15 >= Left0 + i * Rim && t.X * 8 < Left0 + (i + 1) * Rim && t.Y * 8 + 15 >= Top0 + j * Rim && t.Y * 8 < Top0 + (j + 1) * Rim);

    private void Deal(Floor floor, int first, int second, (int X, int Y) feet = default)
    {
        float least = float.MaxValue;
        var best = new int[_deal.Length];
        for (int tries = 0; tries < (first < 0 ? 1 : 60); tries++)
        {
            for (int k = 0; k < _deal.Length; k++)
            {
                int color = Dice.Next(4);
                // (in the later rounds what he calls is rare)
                if (second >= 0 && (color == first || color == second) && Dice.Next(3) == 0)
                {
                    color = Enumerable.Range(0, 4).First(c => c != first && c != second && (c + k) % 2 == 0 || c == 3);
                }
                _deal[k] = HasLamp(floor, k % Columns, k / Columns) ? -1 : color;
            }
            if (first < 0)
            {
                return;
            }
            // a walk to do, but one that can be done: from Link to the first colour, from any of those to the second (and back)
            float far = Nearest(feet.X, feet.Y, first) is var (x, y) ? Frames(x - feet.X, y - feet.Y) : 999, worst = far < 14 ? 200 : Math.Max(0, far - 74) * 4;
            worst += Crew.IsMany ? ForOthers(floor, first) : 0;
            for (int k = 0; second >= 0 && k < _deal.Length; k++)
            {
                if (_deal[k] == first || _deal[k] == second && _calls > 2)
                {
                    float mx = MidX(k % Columns), my = MidY(k / Columns);
                    worst += Nearest(mx, my, first + second - _deal[k]) is var (sx, sy) ? Math.Max(0, Frames(sx - mx, sy - my) - 46) : 99;
                }
            }
            if (worst < least)
            {
                least = worst;
                _deal.CopyTo(best, 0);
                if (worst == 0)
                {
                    break;
                }
            }
        }
        best.CopyTo(_deal, 0);
    }

    // how much too far it is for the other Links (the same walk as for him)
    private float ForOthers(Floor floor, int color)
    {
        float worst = 0;
        foreach (var one in Crew.All)
        {
            if (Crew.Stands(one) && !one.IsCurrent && FightCrew.FeetOf(floor, one) is var (fx, fy) && Nearest(fx, fy, color) is var (x, y))
            {
                worst += Math.Max(0, Frames(x - fx, y - fy) - 74) * 2;
            }
        }
        return worst;
    }

    // so long Link walks that far (askew he is slower each way), until he stands well in the square
    private static float Frames(float dx, float dy)
    {
        (dx, dy) = (Math.Max(0, Math.Abs(dx) - 8), Math.Max(0, Math.Abs(dy) - 8));
        return Math.Min(dx, dy) / 1.06f + Math.Abs(dx - dy) / 1.5f;
    }

    // the middle of the nearest square of this colour that he himself does not stand on
    private (float X, float Y)? Nearest(float x, float y, int color)
    {
        (float, float)? best = null;
        float least = 9999;
        for (int k = 0; k < _deal.Length; k++)
        {
            float mx = MidX(k % Columns), my = MidY(k / Columns);
            if (_deal[k] == color && k >= Columns && !(Math.Abs(mx - X) < 38 && Math.Abs(my - Y) < 30) && FightTools.IsFloor(Tower.Now.Here, mx, my) && Frames(mx - x, my - y) is var far && far < least)
            {
                (least, best) = (far, (mx, my));
            }
        }
        return best;
    }

    // his feet are on a square of this colour (three pixels beside it are forgiven)
    private bool StandsOn((int X, int Y) feet, int color)
    {
        for (int k = 0; k < 9; k++)
        {
            int i = (feet.X + (k % 3 - 1) * 3 - Left0) / Rim, j = (feet.Y + (k / 3 - 1) * 3 - Top0) / Rim;
            if (i is >= 0 and < Columns && j is >= 0 and < Rows && _deal[j * Columns + i] == color)
            {
                return true;
            }
        }
        return false;
    }

    // ---- one square's light

    // bright: 0 to 15; white: 0 to 7, how much it pales
    private static uint[] Tile(int color, Mark mark, int bright, int white)
    {
        int key = (color + 1) << 16 | ((int)mark + 1) << 8 | bright << 4 | white;
        if (s_tiles.TryGetValue(key, out var px))
        {
            return px;
        }
        px = new uint[Rim * Rim];
        uint deep = color < 0 ? C(84, 72, 216) : s_deep[color], light = color < 0 ? C(190, 190, 255) : s_light[color];
        float strong = bright / 15f;
        for (int k = 0; k < px.Length; k++)
        {
            float x = k % Rim + .5f - 16, y = k / Rim + .5f - 16;
            // a rounded square with a bright rim, a softer light inside that is strongest in the middle
            float qx = Math.Max(0, Math.Abs(x) - 10), qy = Math.Max(0, Math.Abs(y) - 10), edge = MathF.Sqrt(qx * qx + qy * qy) - 4.6f;
            float inside = Math.Clamp(.5f - edge, 0, 1), rim = Math.Clamp(1.3f - Math.Abs(edge + 1), 0, 1);
            float glow = inside * (.42f + .34f * MathF.Exp(-(x * x + y * y) / 150)), shape = mark == Mark.None ? 0 : Math.Clamp(.5f - Shape(mark, x, y), 0, 1);
            float halo = mark == Mark.None ? 0 : .35f * Math.Clamp(1 - Shape(mark, x, y) / 4, 0, 1) * inside;
            float a = Math.Clamp((glow + halo + rim * .4f * inside) * strong + shape * (.3f + .65f * strong), 0, .96f);
            uint c = LandView.Mix(deep, light, (int)(256 * Math.Clamp(Math.Max(shape, rim * .55f) + halo * .5f, 0, 1)));
            c = LandView.Mix(c, 0xffffffff, white * 26);
            px[k] = a < .02f ? 0 : (uint)(a * 255) << 24 | c & 0xffffff;
        }
        return s_tiles[key] = px;
    }

    // how far this place is from the mark's line (less than 0: in it)
    private static float Shape(Mark mark, float x, float y)
    {
        switch (mark)
        {
            case Mark.Round:
                return MathF.Sqrt(x * x + y * y) - 6.3f;
            case Mark.Star:
            {
                float way = MathF.Atan2(x, -y), far = MathF.Sqrt(x * x + y * y), part = MathF.Abs(way / (MathF.Tau / 5) - MathF.Round(way / (MathF.Tau / 5))) * 2;
                return (far - (9 - 5.2f * MathF.Pow(part, .75f))) * .8f;
            }
            case Mark.Heart:
            {
                float hx = Math.Abs(x), hy = y + 1;
                float lobe = MathF.Sqrt((hx - 3.6f) * (hx - 3.6f) + (hy + 2.6f) * (hy + 2.6f)) - 4.1f;
                float point = Math.Max((hx * .78f + hy * .66f) - 5.1f, -hy - 2);
                return Math.Min(lobe, point);
            }
            case Mark.Triangle:
                return Math.Max(y - 5.5f, Math.Abs(x) * .87f - y * .5f - 4);
            case Mark.Feet:
            {
                float side = Math.Abs(x) - 4.4f;
                return Math.Min(MathF.Sqrt(side * side * 2.2f + (y + 2) * (y + 2) * .55f) - 3.7f, MathF.Sqrt(side * side + (y - 6) * (y - 6)) - 2.1f);
            }
            default:
            {
                (x, y) = mark switch { Mark.Right => (y, -x), Mark.Down => (x, -y), Mark.Left => (y, x), _ => (x, y) };
                float head = Math.Max((Math.Abs(x) - y - 8) * .71f, y - 1), stem = Math.Max(Math.Abs(x) - 2.5f, Math.Abs(y - 4) - 5);
                return Math.Min(head, stem);
            }
        }
    }

    private void Lit(Floor floor, int k, int color, Mark mark, float bright, float white = 0)
    {
        int x = Left0 + k % Columns * Rim, y = Top0 + k / Columns * Rim;
        int b = (int)(15 * Math.Clamp(bright, 0, 1) + .5f);
        if (b > 0 && FightTools.IsFloor(floor, x + 16, y + 16))
        {
            Tower.Now.View.Things.Add(new(Tile(color, mark, b, (int)(7 * Math.Clamp(white, 0, 1) + .5f)), Rim, Rim, x, y, 0, 1, 0, 0) { Soft = true });
        }
    }

    /// 1 on the beat, then it fades until the next one.
    private float Pulse => 1 - _tick % Beat / (float)Beat;

    private void PaintFloor(Floor floor)
    {
        float pulse = Pulse * Pulse;
        for (int k = 0; k < _deal.Length; k++)
        {
            int color = _deal[k], i = k % Columns, j = k / Columns;
            if (color < 0)
            {
                continue;
            }
            var mark = (Mark)color;
            if (Dying)
            {
                // every one of them swells up a last time, and is out
                int left = Dark + _order[k] * (Gone - Dark - 24) / _order.Length - Age;
                Lit(floor, k, color, mark, left > 0 ? .4f + .15f * pulse : Math.Max(0, 1 + left / 12f), left is <= 0 and > -4 ? .5f : 0);
                continue;
            }
            switch (_phase)
            {
                case 1 when _does == Does.Calls:
                {
                    bool good = color == _color;
                    float soon = Math.Clamp((Age - (CountsFor - Beat)) / (float)Beat, 0, 1);   // the last beat: what will strike grows pale
                    float help = Taken < 2 && good ? .16f : 0;
                    // (after the first call of two the floor still shows what has just struck)
                    float hit = _flash > 0 && color != _last ? _flash / 26f : 0;
                    Lit(floor, k, color, mark, .5f + help + .2f * pulse + (good ? .25f : .3f) * soon + .3f * hit, good ? .2f * soon : .5f * soon + .6f * hit);
                    break;
                }
                case 1:
                {
                    bool good = color == _color;
                    float hit = _flash / 26f;
                    Lit(floor, k, color, mark, _flash > 0 && good ? .85f : .42f + .16f * pulse + .5f * hit, good ? 0 : .7f * hit);
                    break;
                }
                case 2:
                {
                    // rings that run outwards from him, dimmer than what can hurt
                    float far = FightTools.Far(MidX(i), MidY(j), X, Y) / 46 - (_tick / (float)Beat);
                    float wave = MathF.Max(0, MathF.Cos(far * MathF.Tau / 2));
                    Lit(floor, k, ((i + j) & 1) == 0 ? 0 : 2, Mark.None, .26f + (_does == Does.Changes ? .5f : .3f) * wave);
                    break;
                }
                default:
                    PaintSteps(floor, k, i, j, pulse);
                    break;
            }
        }
    }

    private void PaintSteps(Floor floor, int k, int i, int j, float pulse)
    {
        bool dances = _does is Does.Shows or Does.Watches || _does is Does.Tears or Does.Laughs;
        if (!dances)
        {
            Lit(floor, k, ((i + j) & 1) == (_tick / Beat & 1) ? 2 : 1, Mark.None, .3f + .25f * pulse);
            return;
        }
        // where he has been stays lit, with the step that led there
        int x = _startI, y = _startJ;
        int color = -2;
        var mark = Mark.None;
        if ((i, j) == (x, y))
        {
            (color, mark) = (_step < 0 ? 1 : 3, Mark.Feet);
        }
        for (int n = 0; n < Math.Max(0, _step) && n < _row.Count; n++)
        {
            (x, y) = (x + s_steps[_row[n]].X, y + s_steps[_row[n]].Y);
            if ((i, j) == (x, y))
            {
                (color, mark) = (3, Mark.Up + _row[n]);
            }
        }
        if (color > -2)
        {
            Lit(floor, k, color, mark, color == 1 ? .65f + .35f * pulse : .8f, 0);
            return;
        }
        // the first row of all: the next square is hinted at
        if (_does == Does.Watches && _step >= 0 && Left > 3 && (i, j) == (_cellI + s_steps[_row[_step]].X, _cellJ + s_steps[_row[_step]].Y))
        {
            Lit(floor, k, 1, Mark.Up + _row[_step], .25f + .4f * pulse);
            return;
        }
        Lit(floor, k, -1, Mark.None, i is >= 2 and <= 7 && j is >= 3 and <= 5 ? .42f + .14f * pulse : .16f);
    }

    // ---- beams and lines: one picture over the whole platform

    private const int Wide = Columns * Rim, Tall = Rows * Rim;
    private readonly uint[] _light = new uint[Wide * Tall];

    // Every pixel of the platform near a line from him goes through paint: how far along it is, how far beside, and what it is now.
    private void Stripe(Floor floor, float c, float s, float half, Func<float, float, uint> paint)
    {
        for (int row = 0; row < Tall; row++)
        {
            float dy = Top0 + row + .5f - Y;
            int from = 0, to = Wide;
            if (Math.Abs(s) > .02f)
            {
                float one = (dy * c - half) / s, other = (dy * c + half) / s;
                from = Math.Max(0, (int)(X - Left0 + Math.Min(one, other)));
                to = Math.Min(Wide, (int)(X - Left0 + Math.Max(one, other)) + 2);
            }
            else if (Math.Abs(dy) > half + 8)
            {
                continue;
            }
            for (int column = from; column < to; column++)
            {
                float dx = Left0 + column + .5f - X, along = dx * c + dy * s, across = Math.Abs(dx * s - dy * c);
                if (along > 6 && across < half && floor.Storey.M[((Top0 + row) >> 3) * 64 + ((Left0 + column) >> 3)] == Storey.Floor && paint(along, across) is var p and not 0)
                {
                    int k = row * Wide + column;
                    _light[k] = FightTools.Over(_light[k], p);
                }
            }
        }
    }

    private void ShowLight() => Tower.Now.View.Things.Add(new(_light, Wide, Tall, Left0, Top0, 0, 1, 0, 0) { Soft = true });

    private static uint Seen(float a, uint c) => (uint)(255 * Math.Clamp(a, 0, 1)) << 24 | c & 0xffffff;

    private void PaintBeams(Floor floor)
    {
        const int back = BeamsWarn + BeamsTurn, on = back + BeamsPause;
        Array.Clear(_light);
        // a mark is a thin dotted line that gets denser until it burns
        float grows = Age < BeamsWarn ? Age / (float)BeamsWarn : Age is >= back and < on ? (Age - back) / (float)BeamsPause : 1;
        for (int n = 0; n < _spokes; n++)
        {
            float way = _turn + n * MathF.Tau / _spokes;
            uint light = s_light[n % 4], deep = s_deep[n % 4];
            Stripe(floor, MathF.Cos(way), MathF.Sin(way), 14, Burns > 0
                ? (along, across) => Seen((across < 8 ? .95f - .03f * across : .5f * (14 - across) / 6) * Math.Min(1, (along - 6) / 12), across < 8 ? LandView.Mix(0xffffffff, light, (int)Math.Min(256, 40 * across)) : deep)
                : (along, across) => Seen(across < 1.6f && ((int)(along + 400 - Age) & 15) < 5 + 9 * grows ? .45f + .5f * grows : across < 8 ? .14f + .14f * grows : 0, light));
        }
        ShowLight();
    }

    // where he will come along: two rows of lamps, and arrow heads that run his way
    private void PaintLine(Floor floor, float half, uint color)
    {
        Array.Clear(_light);
        float until = (_far + 8) * Math.Min(1, Age / 12f);
        Stripe(floor, _dx, _dy, half + 1, (along, across) =>
            along > until ? 0 : across > half - 1.5f ? Seen(((int)along & 7) < 5 ? .95f : .35f, 0xffffffff) : Seen(((int)(along + across + 640 - Age * 1.6f) & 31) < 9 ? .66f : .2f, color));
        ShowLight();
    }

    // ---- the spots of the broken ball

    private readonly List<(float X, float Y, float ToX, float ToY, int Color, int Size)> _spots = new();
    private static readonly Dictionary<(int, int), uint[]> s_spots = new();

    private void Scatter(Floor floor)
    {
        _spots.Clear();
        for (int k = 0; k < 54; k++)
        {
            float x = Left0 + 12 + Dice.Next(Columns * Rim - 24), y = Top0 + 12 + Dice.Next(Rows * Rim - 24);
            _spots.Add((_ballX, _ballY - 6, x, y, Dice.Next(5) - 1, 8 + 4 * Dice.Next(3)));
        }
    }

    private void PaintSpots(Floor floor)
    {
        int age = Age - Shatters;
        float part = 1 - MathF.Pow(1 - Math.Clamp(age / 46f, 0, 1), 3), drift = age * .006f;
        for (int k = 0; k < _spots.Count; k++)
        {
            var (x, y, toX, toY, color, size) = _spots[k];
            int left = Gone - 10 - k - Age;
            float px = x + (toX - x) * part + 9 * MathF.Sin(drift + k), py = y + (toY - y) * part + 5 * MathF.Cos(drift + k);
            if (left <= 0 || !FightTools.IsFloor(floor, px, py))
            {
                continue;
            }
            if (!s_spots.TryGetValue((color, size), out var px2))
            {
                px2 = new uint[size * size];
                for (int n = 0; n < px2.Length; n++)
                {
                    float dx = (n % size + .5f) / size * 2 - 1, dy = (n / size + .5f) / size * 2 - 1, far = dx * dx + dy * dy * 1.5f;
                    px2[n] = far > 1 ? 0 : (uint)(215 * (1 - far * far)) << 24 | (far < .3f ? 0xffffff : color < 0 ? C(225, 235, 255) : s_light[color]) & 0xffffff;
                }
                s_spots[(color, size)] = px2;
            }
            Tower.Now.View.Things.Add(new(px2, size, size, px - size / 2f, py - size / 2f, 0, 1, 0, 0) { Soft = true });
        }
    }

    // ---- all of it

    protected override void Paint(Floor floor)
    {
        PaintFloor(floor);
        if (Dying)
        {
            PaintEnd(floor);
            return;
        }
        switch (_does)
        {
            case Does.Beams:
                PaintBeams(floor);
                break;
            case Does.Aims or Does.Slides:
                PaintLine(floor, 15, s_light[1]);
                break;
            case Does.Twirls:
                PaintLine(floor, 13, s_light[2]);
                break;
        }
        var art = OwnArt.Of("disco_knight", 4);
        string legs = _bare ? "b_" : "";
        int beat = _tick % (4 * Beat / 2);
        BossArt.Shadow(floor, X, Y - 1, _does == Does.Slides ? 60 : 48, 13, 110);
        bool struck = Hurt > 16;
        if (Hurt > 6)
        {
            art.Draw(floor, legs + "hurt", 0, X + (Hurt / 2 % 2 * 2 - 1), Y, 0, _flip, struck);
            return;
        }
        switch (_does)
        {
            case Does.Calls:
                art.Draw(floor, "call_" + s_tags[_color], beat, X, Y);
                // the colour on his open hand, with its mark
                Hold(floor, s_tags[_color], X + 38, Y - 61 - 3 * Pulse);
                break;
            case Does.Poses:
                art.Draw(floor, Age < 12 ? "pose" : "hold", Age < 12 ? Age : beat, X, Y);
                break;
            case Does.Bows:
                art.Draw(floor, "bow", Age, X, Y);
                break;
            case Does.Changes:
                art.Draw(floor, "clap", Age, X, Y);
                break;
            case Does.Beams:
                art.Draw(floor, "lights", Age, X, Y);
                break;
            case Does.Aims:
                art.Draw(floor, "crouch", 0, X + (Age > Marks - 12 ? Age / 2 % 2 : 0), Y, 0, _flip);
                break;
            case Does.Slides:
                art.Draw(floor, "slide", Age, X, Y, 0, _flip);
                break;
            case Does.Kneels:
                art.Draw(floor, Age < 18 ? "getup" : "crouch", 0, X, Y, 0, _flip);
                break;
            case Does.Totters when _bonked:
            {
                art.Draw(floor, "hurt", 0, X + (Age < 14 ? Age / 2 % 2 : 0), Y, 0, _flip);
                for (int k = 0; k < 4; k++)
                {
                    float way = Age * .09f + k * MathF.Tau / 4;
                    var star = FightTools.Dot(k % 2 == 0 ? 4 : 3, s_light[1]);
                    Game.Graphics.DrawWorldStanding(star, 0, floor.ToWorldX((int)(X - 6 + 20 * MathF.Cos(way))), floor.ToWorldY((int)(Y - 80 + 5 * MathF.Sin(way))), floor.ToWorldY((int)Y + (MathF.Sin(way) > 0 ? 1 : -1)));
                }
                break;
            }
            case Does.Totters:
                art.Draw(floor, "teeter", Age, X, Y, 0, _flip);
                break;
            case Does.Shows when Shown > 0:
            {
                int way = _row[Shown - 1];
                art.Draw(floor, legs + (way == 3 ? "right" : s_ways[way]), Age % Beat, X, Y, 0, way == 3);
                break;
            }
            case Does.Tears:
                art.Draw(floor, _bare ? "b_hurt" : "rip", 0, X + (Age < 16 ? Age / 2 % 2 : 0), Y);
                break;
            case Does.Hides:
                art.Draw(floor, "shy", beat, X, Y);
                break;
            case Does.Laughs:
                art.Draw(floor, legs + "ha", Age, X, Y);
                break;
            case Does.Twirls:
                art.Draw(floor, legs + "twirl", Age > Marks ? Age : Age / 2, X, Y);
                break;
            default:
                art.Draw(floor, legs + "idle", beat, X, Y);
                break;
        }
        if (_does is Does.Shows or Does.Watches || _does is Does.Laughs or Does.Tears)
        {
            PaintRow(floor);
        }
    }

    // a sign with its middle here, before him and everybody
    private static void Hold(Floor floor, string sign, float x, float y) => OwnArt.Of("disco_signs", 0).Draw(floor, sign, 0, x, y + 12, foot: y + 300);

    // the steps, before his chest (his face stays free), always in the picture
    private void PaintRow(Floor floor)
    {
        float y = Math.Max(Y - 44, SeenFrom - floor.ToWorldY(0) + 62);
        for (int n = 0; n < Shown; n++)
        {
            bool now = _does == Does.Shows ? n == Shown - 1 : _does == Does.Watches && n == _step;
            string state = n == _wrongAt ? "_bad" : n < _step ? "_done" : now ? "_on" : "";
            Hold(floor, s_ways[_row[n]] + state, X + (n - (_row.Count - 1) / 2f) * 23, y - (now ? 3 * Pulse : 0));
        }
    }

    private void PaintEnd(Floor floor)
    {
        var art = OwnArt.Of("disco_knight", 4);
        if (Age >= Shatters)
        {
            PaintSpots(floor);
        }
        BossArt.Shadow(floor, X, Y - 1, 48, 13, 110);
        if (Age < Off)
        {
            art.Draw(floor, "b_hurt", 0, X + Age / 2 % 2 * 2 - 1, Y, 0, false, Age < 8);
        }
        else if (Age < LastPose)
        {
            art.Draw(floor, "grope", Age - Off, X, Y);
        }
        else if (Age < Falls)
        {
            art.Draw(floor, "last", Age - LastPose, X, Y);
        }
        else
        {
            art.Draw(floor, Age < Encore ? "falls" : "encore", Age - (Age < Encore ? Falls : Encore), X, Y);
        }
        if (Age is >= Off and < Shatters)
        {
            BossArt.Shadow(floor, _ballX, _ballY, 22, 8, 100);
            OwnArt.Of("disco_ball", 7).Draw(floor, "roll", X < 256 ? Age - Off : 400 - Age, _ballX, _ballY, _ballZ);
        }
    }
}
