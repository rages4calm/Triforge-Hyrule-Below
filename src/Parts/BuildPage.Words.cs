using Triforge.Api;
using Color = Microsoft.Xna.Framework.Color;

namespace HyruleBelow;

/// Everything written on the building page: the house, the thing in hand, what the inspector says, what it costs.
internal sealed partial class BuildScreen
{
    // the floors' stone, in the order of the looks (as on the tower's map)
    private static uint[] s_stone => TowerMapPage.Stones;

    private static readonly Dictionary<(string, uint), ModImage> s_texts = new();

    private static ModImage Line(string text, uint color)
    {
        if (s_texts.Count > 400)
        {
            s_texts.Clear();
        }
        return s_texts.TryGetValue((text, color), out var known) ? known : s_texts[(text, color)] = Letters.Picture(text, color);
    }

    private static void Write(Canvas canvas, string text, int middle, int y, uint color, int size = 1)
    {
        var picture = Line(text, color);
        canvas.DrawImage(picture, 0, middle - picture.Width * size / 2, y, size);
    }

    private static int Left(Canvas canvas, string text, int x, int y, uint color)
    {
        var picture = Line(text, color);
        canvas.DrawImage(picture, 0, x, y);
        return picture.Width;
    }

    // in lines of at most this width, at most so many: how high they are. (A line is 14 high: closer than the game's text box.)
    private static int Lines(Canvas canvas, string text, int x, int y, int width, int most, uint color)
    {
        int lines = 0;
        foreach (string line in Rows(text, width, color))
        {
            if (lines == most)
            {
                break;
            }
            canvas.DrawImage(Line(line, color), 0, x, y + lines++ * 14);
        }
        return lines * 14;
    }

    private static readonly Dictionary<(string, int), string[]> s_rows = new();

    private static string[] Rows(string text, int width, uint color)
    {
        if (s_rows.TryGetValue((text, width), out var known))
        {
            return known;
        }
        var rows = new List<string>();
        string line = "";
        foreach (string word in text.Split(' '))
        {
            string longer = line == "" ? word : line + " " + word;
            if (line != "" && Line(longer, color).Width > width)
            {
                rows.Add(line);
                longer = word;
            }
            line = longer;
        }
        rows.Add(line);
        return s_rows[(text, width)] = [.. rows];
    }

    private static void Small(Canvas canvas, string text, int x, int y, uint color) => canvas.DrawImage(Numbers.Words(text, color), 0, x, y);
    private static void SmallRight(Canvas canvas, string text, int right, int y, uint color) => canvas.DrawImage(Numbers.Words(text, color), 0, right - 8 * text.Length, y);

    private static Color Of(uint c) => new((int)(c & 255), (int)(c >> 8 & 255), (int)(c >> 16 & 255));

    public override void Draw(Canvas canvas)
    {
        _canvasWidth = canvas.Width;
        int high = canvas.Height;
        if (IsWide)
        {
            int left = (canvas.Width - 424) / 2, up = (high - MostHigh) / 2;
            _top = FromY;
            (_board, _floors, _words) = (new(left + 4, up, Wide, MostHigh), new(left + 241, up, 14, MostHigh), new(left + 262, up, 158, MostHigh));
        }
        else
        {
            int left = (canvas.Width - 256) / 2;
            _top = 56;
            (_board, _floors, _words) = (new(left + 2, 2, Wide, 196), new(left + 238, 2, 14, 196), new(left + 4, 201, 248, 38));
        }
        canvas.FillRect(0, 0, canvas.Width, high, s_back);
        DrawBoard(canvas);
        // (what stuck out of the board)
        canvas.FillRect(0, 0, _board.X, high, s_back);
        canvas.FillRect(0, 0, canvas.Width, _board.Y, s_back);
        canvas.FillRect(0, _board.Y + _board.H, canvas.Width, high - _board.Y - _board.H, s_back);
        canvas.FillRect(_board.X + _board.W, 0, canvas.Width - _board.X - _board.W, high, s_back);
        Rim(canvas, _board);
        DrawFloors(canvas);
        switch (_view)
        {
            case View.Board when IsWide:
                Side(canvas);
                break;
            case View.Board:
                Strip(canvas);
                break;
            default:
                Sheet(canvas);
                break;
        }
    }

    private static void Rim(Canvas canvas, Box box)
    {
        canvas.FillRect(box.X - 1, box.Y - 1, box.W + 2, 1, s_line);
        canvas.FillRect(box.X - 1, box.Y + box.H, box.W + 2, 1, s_line);
        canvas.FillRect(box.X - 1, box.Y, 1, box.H, s_line);
        canvas.FillRect(box.X + box.W, box.Y, 1, box.H, s_line);
    }

    // the whole house, floor on floor, each in its stone; red: the inspector closed it
    private void DrawFloors(Canvas canvas)
    {
        int n = House.Floors.Count;
        _each = Math.Min(10, (_floors.H - 8) / Math.Max(1, n));
        int foot = _floors.Y + _floors.H;
        canvas.FillRect(_floors.X - 2, foot - 1, _floors.W + 4, 1, new Color(88, 176, 96));
        for (int f = 1; f <= n; f++)
        {
            int y = foot - 1 - f * _each;
            uint stone = s_stone[House[f].Look % 10];
            canvas.FillRect(_floors.X + 1, y, _floors.W - 2, _each - 1, Of(f == _floor ? Numbers.Mix(stone, White, .35f) : stone));
            canvas.FillRect(_floors.X + 1, y, 2, _each - 1, Of(Numbers.Mix(stone, White, .5f)));
            canvas.FillRect(_floors.X + 4, y + _each / 2 - 1, 2, 2, new Color(248, 216, 120));
            canvas.FillRect(_floors.X + 8, y + _each / 2 - 1, 2, 2, new Color(248, 216, 120));
            if (Words(f) is { } words && words.Exists(w => w.Bad) && _frame % 40 < 26)
            {
                canvas.FillRect(_floors.X + 4, y + 1, 6, _each - 3, new Color(232, 72, 64));
            }
            if (f == _floor)
            {
                canvas.FillRect(_floors.X - 1, y - 1, _floors.W + 2, 1, Of(Gold));
                canvas.FillRect(_floors.X - 1, y + _each - 1, _floors.W + 2, 1, Of(Gold));
                canvas.FillRect(_floors.X - 1, y - 1, 1, _each + 1, Of(Gold));
                canvas.FillRect(_floors.X + _floors.W, y - 1, 1, _each + 1, Of(Gold));
            }
        }
        int roof = foot - 1 - n * _each;
        canvas.FillRect(_floors.X + 6, roof - 8, 1, 8, Of(White));
        canvas.FillRect(_floors.X + 7, roof - 8, 5, 3, new Color(224, 80, 72));
    }

    private string Price(BuildItem item) => item.Price == 0 ? "FREE" : item.Price.ToString();

    private void Side(Canvas canvas)
    {
        int x = _words.X, y = _words.Y, w = _words.W, right = x + w;
        Left(canvas, House.Name == "" ? "No name yet" : House.Name, x, y - 2, Gold);
        Small(canvas, $"FLOOR {(Here == null ? 0 : _floor)}/{House.Floors.Count}", x, y + 15, White);
        if (Here is { } floor)
        {
            SmallRight(canvas, Blueprint.Tempers[Blueprint.TemperOf(floor)].ToUpperInvariant(), right, y + 15, Grey);
        }
        canvas.FillRect(x, y + 26, w, 1, s_line);

        // what he has in his hand
        Slot(canvas, _hand, x, y + 31, 28, true);
        Left(canvas, Short(_hand.Name, w - 34), x + 34, y + 29, White);
        Small(canvas, Price(_hand), x + 34, y + 45, _hand.Price == 0 ? Green : Gold);
        if (_hand.Wage > 0)
        {
            SmallRight(canvas, $"{_hand.Wage} A DAY", right, y + 45, Grey);
        }
        Lines(canvas, _hand.Text, x, y + 60, w, 2, Grey);
        canvas.FillRect(x, y + 91, w, 1, s_line);

        // what is under the cursor, or what just happened
        var (text, color) = Now();
        Lines(canvas, text, x, y + 94, w, 3, color);
        canvas.FillRect(x, y + 139, w, 1, s_line);

        // the inspector
        Inspector(canvas, x, y + 143, w, 2);
        canvas.FillRect(x, y + 183, w, 1, s_line);
        Money(canvas, x, right, y + 187);
        Small(canvas, "A PUT B TAKE X LIST", x, y + 201, Grey);
        Small(canvas, "Y UNDO  START MENU", x, y + 211, Grey);
    }

    private void Money(Canvas canvas, int x, int right, int y)
    {
        int wages = BuildItems.WageOf(House);
        string left = _job.Rupees is { } has ? $"RUPEES {has()}" : $"WORTH {House.Floors.Sum(BuildItems.PriceOf)}", day = $"{wages} A DAY";
        int room = (right - x) / 8 - 1;   // (letters, with a gap between the two)
        if (left.Length + day.Length > room)
        {
            day = $"{wages}/DAY";
            left = left.Length + day.Length > room ? left.Replace("RUPEES", "HAVE") : left;
        }
        Small(canvas, left, x, y, Gold);
        SmallRight(canvas, day, right, y, wages > 0 ? White : Grey);
    }

    private void Inspector(Canvas canvas, int x, int y, int w, int lines)
    {
        if (Words(_floor) is not { } words)
        {
            Small(canvas, Here == null ? "" : "INSPECTOR: ...", x, y, Grey);
            return;
        }
        int bad = words.Count(k => k.Bad);
        Small(canvas, bad > 0 ? "INSPECTOR: CLOSED" : "INSPECTOR: OPEN", x, y, bad > 0 ? Red : Green);
        if (words.Count > 0)
        {
            // (one after the other; the one he points at first)
            var word = words.Find(k => k.X / 2 == _x / 2 && k.Y / 2 == _y / 2 && k.X >= 0) is { Text: not null } near ? near : words[_frame / 240 % words.Count];
            Lines(canvas, word.Text, x, y + 10, w, lines, word.Bad ? White : Grey);
        }
        else
        {
            Lines(canvas, "No complaints. He is sorry.", x, y + 10, w, lines, Grey);
        }
    }

    // the line in the middle
    private (string, uint) Now()
    {
        if (_says != null && _saysAge < SaysFor)
        {
            return (_says, _saysColor);
        }
        if (Here is not { } floor)
        {
            return ("Start: another floor.", White);
        }
        int at = BuildWork.ThingAt(floor, _x, _y);
        if (at >= 0)
        {
            var thing = BuildItems.Of(floor.Things[at]);
            return (thing.Thing == Thing.Sign ? "It says: " + BuildItems.Signs[floor.Things[at].Kind % BuildItems.Signs.Length] : thing.Name + ".", White);
        }
        if (_whyNot != null)
        {
            return (_whyNot, Grey);
        }
        return (BuildItems.Of(floor.Squares[_y / 2 * Blueprint.Wide + _x / 2])?.Name + ".", Grey);
    }

    // 4:3: under the board
    private void Strip(Canvas canvas)
    {
        int x = _words.X, y = _words.Y, w = _words.W, right = x + w;
        Slot(canvas, _hand, x, y + 1, 24, true);
        var (text, color) = Now();
        bool told = _says != null && _saysAge < SaysFor, closed = Words(_floor)?.Exists(k => k.Bad) == true;
        if (!told && closed && _frame % 480 < 240)
        {
            (text, color) = (Words(_floor).First(k => k.Bad).Text, Red);
        }
        Left(canvas, Short(text, w - 30), x + 30, y - 2, color);
        Small(canvas, $"{_hand.Name.ToUpperInvariant()} {Price(_hand)}", x + 30, y + 14, White);
        SmallRight(canvas, _job.Rupees is { } has ? $"RUPEES {has()}" : $"FLOOR {_floor}", right, y + 14, Gold);
        Small(canvas, "X LIST Y UNDO START MENU", x + 30, y + 27, Grey);
    }

    private static string Short(string text, int width)
    {
        if (Line(text, White).Width <= width)
        {
            return text;
        }
        while (text.Length > 1 && Line(text + "..", White).Width > width)
        {
            text = text[..^1].TrimEnd();
        }
        return text + "..";
    }

    // a small field with the thing in it
    private void Slot(Canvas canvas, BuildItem item, int x, int y, int size, bool lit)
    {
        canvas.FillRect(x, y, size, size, lit ? s_line : s_field);
        canvas.FillRect(x + 1, y + 1, size - 2, size - 2, s_field);
        if (BuildIcons.Of(item, Here?.Look ?? 0) is { } picture)
        {
            var fits = picture.Width <= size - 2 && picture.Height <= size - 2 ? picture : Fitting(picture, size - 2);
            canvas.DrawImage(fits, 0, x + (size - fits.Width) / 2, y + (size - fits.Height) / 2);
        }
    }

    private static readonly Dictionary<(ModImage, int), ModImage> s_fitting = new();

    private static ModImage Fitting(ModImage picture, int most) => s_fitting.TryGetValue((picture, most), out var known) ? known : s_fitting[(picture, most)] = BuildIcons.Smaller(picture, most);
}
