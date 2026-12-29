using Triforge.Api;

namespace HyruleBelow;

internal sealed partial class BossRush
{
    private const int PlateWidth = 61, PlateHeight = 13;          // as the floor's plate: it stands right under this one
    private const int Width = 232, Height = 172;
    private const uint Dim = 0xff6888a0, Pale = 0xffd0b8a8;

    private readonly Dictionary<(int, bool), ModImage> _plates = new();
    private ModImage _page, _splitPlate;
    private int _splitOf, _age, _at;

    /// The page with the times is open: everybody waits.
    public bool IsShowing => _page != null;

    // ---- the clock, in the picture's corner

    /// What stands over the floor's plate now; null: nothing.
    public ModImage Plate()
    {
        if (!Is)
        {
            return null;
        }
        int all = Total(Tower.Climb) / 6;   // (tenths)
        if (!_plates.TryGetValue((all, _runs), out var plate))
        {
            if (_plates.Count > 40)
            {
                _plates.Clear();
            }
            var px = Pixels.Plate(PlateWidth, PlateHeight, 0xff281810);
            string text = Clock(all * 6);
            Time(px, PlateWidth, text, PlateWidth - 5 - Wide(text), 3, _runs ? Pixels.Amber : Dim);
            _plates[(all, _runs)] = plate = new ModImage(PlateWidth, PlateHeight, px);
        }
        if (_split == 0)
        {
            return plate;
        }
        if (_splitPlate == null || _splitOf != _split)
        {
            (_splitPlate, _splitOf) = (SplitPlate(), _split);
        }
        return _splitPlate;
    }

    // after a boss: his own time, how much better or worse than ever before, and the clock under it
    private ModImage SplitPlate()
    {
        const int rows = 11;
        int time = TimeOn(Tower.Climb, _split), height = PlateHeight + (_was > 0 ? 2 : 1) * rows;
        var px = Pixels.Plate(PlateWidth, height, 0xff281810);
        bool better = _was == 0 || time < _was;
        string text = Clock(time), all = Clock(Total(Tower.Climb));
        Pixels.Small(px, PlateWidth, _split.ToString(), 4, 4, Pale);
        Time(px, PlateWidth, text, PlateWidth - 5 - Wide(text), 3, better ? Numbers.Green : Numbers.White);
        if (_was > 0)
        {
            string off = (better ? "-" : "+") + Clock(Math.Abs(time - _was));
            Time(px, PlateWidth, off, PlateWidth - 5 - Wide(off), 3 + rows, better ? Numbers.Green : Numbers.Red);
        }
        Time(px, PlateWidth, all, PlateWidth - 5 - Wide(all), height - 10, Dim);
        return new ModImage(PlateWidth, height, px);
    }

    // the lift's numbers, with narrow signs between them
    private static int Wide(string text) => text.Sum(c => char.IsDigit(c) ? 6 : c is '+' or '-' ? 5 : 3) - 1;

    private static void Time(uint[] px, int width, string text, int x, int y, uint color)
    {
        foreach (char c in text)
        {
            if (char.IsDigit(c))
            {
                Pixels.Digits(px, width, c.ToString(), x, y, color);
                x += 6;
                continue;
            }
            for (int k = 0; k < 35; k++)
            {
                int i = k % 5, j = k / 5;
                bool on = c switch { '.' => i == 0 && j == 6, ':' => i == 0 && (j is 2 or 5), '-' => j == 3 && i < 3, _ => j == 3 && i < 3 || i == 1 && (j is 2 or 4) };
                if (on)
                {
                    px[(y + j) * width + x + i] = color;
                }
            }
            x += c is '+' or '-' ? 5 : 3;
        }
    }

    // ---- the page at the end

    private void ShowPage()
    {
        _page = MakePage();
        (_age, _at) = (0, 0);
        Game.Actors.AreHeld = true;
        Game.Sound.PlayEffect(SoundEffect.MapOpen);
        Tower.Say($"RUSH RESULT: {Clock(Total(Tower.Climb))}, lost {Tower.Climb.Losses} times, {Tower.Climb.Falls} falls, best {Clock(Best)}");
    }

    private void ClosePage()
    {
        if (_page != null)
        {
            Game.Actors.AreHeld = false;
        }
        _page = null;
    }

    public override void Always()
    {
        if (_page == null)
        {
            return;
        }
        // (whoever still strikes at the air has not chosen anything)
        if (++_age > 50)
        {
            if ((Tower.Pressed & (Buttons.Up | Buttons.Down)) != 0)
            {
                _at = 1 - _at;
                Game.Sound.PlayEffect(SoundEffect.MenuCursor);
            }
            bool take = (Tower.Pressed & (Buttons.A | Buttons.Start)) != 0;
            if (take || (Tower.Pressed & Buttons.B) != 0)
            {
                bool again = take && _at == 1;
                Game.Sound.PlayEffect(again ? SoundEffect.SwordShine : SoundEffect.MenuCursor);
                ClosePage();
                if (again)
                {
                    Again();
                }
                return;
            }
        }
        float t = 1 - Math.Min(1, _age / 12f);
        int x = 128 - Width / 2 + Machine.CameraShift(), y = 48 + (int)(190 * t * t * t);
        Game.Graphics.DrawScreenInFront(_page, x, y);
        string[] choices = ["STAY UP HERE", "ONCE MORE"];
        for (int k = 0; k < 2; k++)
        {
            Game.Graphics.DrawScreenInFront(Numbers.Words((k == _at ? "> " : "  ") + choices[k], k == _at ? Numbers.Gold : Pale), x + 10, y + Height - 26 + k * 11);
        }
    }

    private static ModImage MakePage()
    {
        var climb = Tower.Climb;
        var px = Pixels.Plate(Width, Height, 0xff30140c);
        int all = Total(climb), best = Best;
        Lay(ModeArt.Picture(Mode.Rush), 10, 7);
        Text("BOSS RUSH", 25, 8, Numbers.Gold);
        Right(Clock(all), Width - 10, 8, !climb.Helped && all <= best ? Numbers.Green : Numbers.White);
        Rule(20);
        for (int k = 0; k < 10; k++)
        {
            int floor = (k + 1) * 10, time = TimeOn(climb, floor), y = 24 + k * 10;
            Pixels.Small(px, Width, floor.ToString(), floor == 100 ? 8 : 12, y + 1, Pale);
            string name = floor == Roof ? "SOMEBODY" : Boss.Of(Tower[floor]).Name.ToUpperInvariant();
            Text(name.Length > 19 ? name[..19] : name, 25, y, Numbers.White);
            if (time > 0)
            {
                Right(Clock(time), Width - 10, y + 1, !climb.Helped && time <= BestOn(floor) ? Numbers.Green : Numbers.White);
            }
        }
        Rule(126);
        string lost = climb.Losses == 0 ? "NEVER LOST" : $"LOST {climb.Losses}";
        Text($"{lost}  FALLS {climb.Falls}{(climb.Helped ? "  HELPED" : "")}", 10, 130, Pale);
        if (best > 0)
        {
            Text("BEST", 134, 147, Pale);
            Right(Clock(best), Width - 10, 147, Numbers.Gold);
            Text("GREEN: A BEST", 118, 158, 0xff806860);
        }
        return new ModImage(Width, Height, px);

        void Lay(ModImage picture, int x, int y) => Pixels.Lay(px, Width, picture, x, y);
        void Text(string text, int x, int y, uint color) => Lay(Numbers.Words(text, color), x, y);
        void Right(string text, int x, int y, uint color) => Time(px, Width, text, x - Wide(text), y, color);
        void Rule(int y)
        {
            for (int x = 8; x < Width - 8; x++)
            {
                px[y * Width + x] = Pixels.RimDark;
            }
        }
    }

    // ---- the net

    private static ModImage s_ring;

    // from above: a ring in two colours, and cords in it
    private static ModImage Trampoline
    {
        get
        {
            if (s_ring != null)
            {
                return s_ring;
            }
            const int w = 76, h = 50;
            var px = new uint[w * h];
            for (int i = 0; i < px.Length; i++)
            {
                float x = (i % w - w / 2f + .5f) / (w / 2f), y = (i / w - h / 2f + .5f) / (h / 2f), far = MathF.Sqrt(x * x + y * y);
                bool red = ((int)((MathF.Atan2(y, x) + MathF.PI) * 12 / MathF.Tau) & 1) == 0;
                px[i] = far > 1 ? 0 : far > .96f ? Pixels.Ink : far > .82f ? red ? 0xff3038d0 : 0xffe0ecf0 : far > .78f ? Pixels.Ink
                    : (i % w + i / w) % 7 == 0 || (i % w - i / w + 70) % 7 == 0 ? 0xffb0c8d8 : 0;
            }
            return s_ring = new ModImage(w, h, px);
        }
    }
}
