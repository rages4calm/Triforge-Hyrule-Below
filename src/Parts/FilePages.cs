using Triforge.Api;
using Color = Microsoft.Xna.Framework.Color;

namespace HyruleBelow;

/// A page that asks for one of two things. Files opens it, and again when another mod's screen took its place.
internal abstract class FilePage : ModScreen
{
    private bool _answered;

    /// What to do with the answer: true for the tower. Null: the question is not asked any more.
    public Action<bool> Done { get; set; }

    /// How often it was opened.
    public int Shown { get; set; }

    /// It stays open after the answer.
    protected virtual bool Stays => false;

    public void Answer(bool tower)
    {
        if (_answered)
        {
            return;
        }
        _answered = true;
        if (!Stays)
        {
            Close();
        }
        Done?.Invoke(tower);
    }

    /// Text in the game's own letters, in the middle of x.
    protected static void Write(Canvas canvas, string text, int middle, int y, uint color, int size = 1)
    {
        var picture = Letters.Picture(text, color);
        canvas.DrawImage(picture, 0, middle - picture.Width * size / 2, y, size);
    }

    /// The same in lines of at most so many pixels. How high they are.
    protected static int WriteLines(Canvas canvas, string text, int middle, int y, int width, uint color)
    {
        int top = y;
        string line = "";
        foreach (string word in text.Split(' '))
        {
            string longer = line == "" ? word : line + " " + word;
            if (line != "" && Letters.Picture(longer, color).Width > width)
            {
                Write(canvas, line, middle, y, color);
                y += 16;
                longer = word;
            }
            line = longer;
        }
        Write(canvas, line, middle, y, color);
        return y + 16 - top;
    }
}

/// Words, and one or two answers. The first one changes nothing: B and closing the page mean it too.
internal sealed class TextPage(string title, string text, params string[] answers) : FilePage
{
    private const uint White = 0xFFF8F8F8, Gold = 0xFF58D0F8, Grey = 0xFFA89890;

    private int _at;

    public override void Update(ScreenInput input)
    {
        if (input.Frame > 20 && input.IsPressed(Buttons.A | Buttons.Start))
        {
            Answer(_at == 1);
        }
        else if (input.Frame > 20 && input.IsPressed(Buttons.B))
        {
            Answer(false);
        }
        else if (answers.Length > 1 && input.IsPressed(Buttons.Up | Buttons.Down))
        {
            _at = 1 - _at;
        }
    }

    public override void OnClose() => Answer(false);

    public override void Draw(Canvas canvas)
    {
        int middle = canvas.Width / 2, top = canvas.Height / 2 - 84;
        canvas.FillRect(middle - 124, top - 8, 248, 176, new Color(8, 12, 32));
        canvas.DrawBox(middle - 128, top - 12, 32, 23, Canvas.Gold);
        Write(canvas, title, middle, top + 2, Gold);
        WriteLines(canvas, text, middle, top + 26, 228, White);
        for (int i = 0; i < answers.Length; i++)
        {
            int y = top + 150 - (answers.Length - 1 - i) * 18;
            Write(canvas, answers[i], middle, y, i == _at ? Gold : Grey);
            if (i == _at)
            {
                Write(canvas, ">", middle - 112, y, Gold);
            }
        }
    }
}

/// A new file: the tower, or the normal adventure? Up is the tower, down is the ground, and the picture goes there.
internal sealed partial class NewFilePage(string name, int next, string reason, bool tell) : FilePage
{
    private const uint White = 0xFFF8F8F8, Gold = 0xFF58D0F8, Grey = 0xFFB8B0A8;

    private readonly Dictionary<string, ModImage> _texts = new();
    private FileView _view, _ofName, _ofDay;   // the tower that is seen; his name's, and today's
    private ModImage _link;
    private bool _tower = true, _telling, _noView;
    private int _frame, _chosen, _mode;
    private readonly Mode[] _modes = Modes.Open;

    public const int MostTowers = 99;

    /// Which of the towers of his name: the first he has not climbed yet, until he chooses another.
    public int Number { get; private set; } = next;

    /// The tower of the day, the boss rush and what somebody built are the same whatever he is called.
    public bool HasNumber => Mode is not (Mode.Day or Mode.Rush or Mode.Landlord or Mode.Guest);

    /// How he wants to climb.
    public Mode Mode => _modes[_mode];

    /// The day of the tower of the day, as it was when he was asked.
    public int Day { get; } = DayTower.Today;

    /// The tower was chosen, and it is dark by now: the file may start under the page. Files closes it once it has.
    public bool Goes => _chosen > 0 && _frame - _chosen > 26;

    /// The words about a profile of its own were read.
    public Action Told { get; init; }

    public override bool RunsGame => true;   // (the file select's music goes on)

    protected override bool Stays => _chosen > 0;

    public override void Update(ScreenInput input)
    {
        _frame = input.Frame;
        if (_frame == 2 && _view == null)
        {
            try
            {
                _view = _ofName = new FileView(Rng.SeedOf(name, Number));
            }
            catch (Exception e)
            {
                _noView = true;   // (the question is asked without its picture)
                Tower.Say("no picture for the question: " + e);
            }
        }
        _view?.Move(_tower);
        if (_frame < 15 || _chosen > 0)
        {
            if (_chosen > 0 && _frame - _chosen > 240)
            {
                Close();   // (it does not start by itself: then he does it at the file select)
            }
            return;   // (the button that ended the name)
        }
        if (_asks)
        {
            Asking(input);
            return;
        }
        if (input.IsPressed(Buttons.B))
        {
            if (_telling)
            {
                _telling = false;
                return;
            }
            // (B answers nothing: it goes to the other choice, so nobody loses his tower by a slip)
            _tower = !_tower;
            Game.Sound.PlayEffect((SoundEffect)0x220);
        }
        else if (!_telling && (input.IsPressed(Buttons.Up) && !_tower || input.IsPressed(Buttons.Down) && _tower || input.IsPressed(Buttons.Select)))
        {
            _tower = !_tower;
            Game.Sound.PlayEffect((SoundEffect)0x220);
        }
        else if (!_telling && _tower && _modes.Length > 1 && input.IsPressed(Buttons.Left | Buttons.Right))
        {
            _mode = (_mode + (input.IsPressed(Buttons.Right) ? 1 : _modes.Length - 1)) % _modes.Length;
            Game.Sound.PlayEffect((SoundEffect)0x220);
            if (_view != null)
            {
                _view = Mode == Mode.Day ? _ofDay ??= new FileView(DayTower.SeedOf(Day)) : _ofName;
            }
        }
        else if (!_telling && _tower && reason == null && HasNumber && input.IsPressed(Buttons.X | Buttons.Y))
        {
            Number = (Number - 1 + (input.IsPressed(Buttons.X) ? 1 : MostTowers - 1)) % MostTowers + 1;
            Game.Sound.PlayEffect((SoundEffect)0x220);
            if (_view != null)
            {
                _view = _ofName = new FileView(Rng.SeedOf(name, Number));
            }
        }
        else if (input.IsPressed(Buttons.A | Buttons.Start))
        {
            if (_tower && reason != null)
            {
                Game.Sound.PlayEffect(SoundEffect.Error);
            }
            else if (_tower && tell && !_telling)
            {
                _telling = true;
            }
            else
            {
                if (_telling)
                {
                    Told?.Invoke();
                    _telling = false;
                }
                if (_tower && Mode == Mode.Guest && Friend == null)
                {
                    Ask();
                    return;
                }
                Game.Sound.PlayEffect(SoundEffect.SwordShine);
                if (_tower)
                {
                    _chosen = _frame;
                }
                Answer(_tower);
            }
        }
    }

    public override void OnClose() => Answer(false);

    public override void Draw(Canvas canvas)
    {
        int middle = canvas.Width / 2, high = canvas.Height;
        var upper = (X: middle - 124, Y: 26, W: 248, H: _modes.Length > 1 ? 84 : 62);
        var lower = (X: middle - 124, Y: high - 76, W: 248, H: 62);
        var words = (X: middle - 134, Y: 16, W: 268, H: high - 32);
        var ask = AskBox(middle, high, Friend != null);
        var pixels = _view?.Render();
        int left = -(canvas.Width - 256) / 2 - Scene.Left, top = -(high - 224) / 2 - Scene.Top;
        float light = Math.Clamp((_frame - 4) / 24f, 0, 1);
        if (_chosen > 0)
        {
            light = Math.Clamp(1 - (_frame - _chosen) / 24f, 0, 1);
        }
        canvas.DrawPixels(canvas.Width, high, (x, y) =>
        {
            uint c = pixels == null ? 0xFF2C1008 : pixels[(y + top) * Scene.Width + x + left] | 0xFF000000;
            float part = light;
            bool Inside((int X, int Y, int W, int H) box) => x >= box.X && x < box.X + box.W && y >= box.Y && y < box.Y + box.H;
            if (_telling)
            {
                part *= Inside(words) ? .28f : .6f;
            }
            else if (_asks)
            {
                part *= Inside(ask) ? .26f : Friend == null ? .5f : y > high - 46 ? .5f : 1;
            }
            else if (Inside(upper))
            {
                part *= _tower ? .42f : .30f;
            }
            else if (Inside(lower))
            {
                part *= _tower ? .30f : .42f;
            }
            int k = (int)(part * 256);
            return 0xFF000000 | (c >> 16 & 255) * (uint)k >> 8 << 16 | (c >> 8 & 255) * (uint)k >> 8 << 8 | (c & 255) * (uint)k >> 8;
        }, 0, 0);
        if (_chosen > 0)
        {
            return;
        }
        if (_telling)
        {
            Write(canvas, "One thing first", middle, 26, Gold);
            WriteLines(canvas, "There is an adventure in this profile already. Mods and save states are shared by all files of a profile. The tower is best played in one of its own: in the launcher, press Install at Hyrule Below and choose A new profile.", middle, 50, 244, White);
            Write(canvas, "A: climb here anyway", middle, high - 58, Gold);
            Write(canvas, "B: back", middle, high - 38, White);
            return;
        }
        if (_asks)
        {
            DrawAsk(canvas, middle, high);
            return;
        }
        if (_view is { Up: < .02f })
        {
            canvas.DrawImage(_link ??= Game.Graphics.Link.Standing(), 0, middle - 8, high / 2 - 2);   // down on the lawn
        }
        Write(canvas, Letters.CanWrite(name) ? name + ", where to?" : "Where to?", middle, 6, White);
        Frame(canvas, _tower ? upper : lower);
        Write(canvas, "Hyrule Below", middle, upper.Y + (reason == null && _modes.Length > 1 ? 2 : 6), _tower ? Gold : Grey, 2);
        Write(canvas, "A Link to the Past", middle, lower.Y + 6, _tower ? Grey : Gold, 2);
        Write(canvas, "The normal adventure", middle, lower.Y + 41, _tower ? Grey : White);
        if (reason == null && _modes.Length > 1)
        {
            var (way, text) = Mode switch { Mode.Day => ("Tower of " + DayTower.Long(Day), DayTower.Asked(Day)), Mode.Rush => (Modes.Words(Mode).Name, BossRush.Asked()), _ => Modes.Words(Mode) };
            Ways(canvas, middle, upper.Y + 36);
            var title = Letters.Picture(way, _tower ? White : Grey);
            int first = middle - (title.Width + ModeArt.Size + 4) / 2;
            canvas.DrawImage(ModeArt.Picture(Mode, _tower ? 100 : 60), 0, first, upper.Y + 53);
            canvas.DrawImage(title, 0, first + ModeArt.Size + 4, upper.Y + 51);
            Write(canvas, text, middle, upper.Y + 66, Grey);
            if (_tower && HasNumber)
            {
                Write(canvas, Letters.CanWrite(name) ? "Tower: " + Rng.NameOf(name, Number) : "Your tower no. " + Number, middle, upper.Y + upper.H + 5, White);
                Write(canvas, "X, Y: another one", middle, upper.Y + upper.H + 20, Grey);
            }
        }
        else if (reason == null)
        {
            Write(canvas, "Climb the tower", middle, upper.Y + 41, _tower ? White : Grey);
        }
        else
        {
            WriteLines(canvas, reason, middle, upper.Y + upper.H + 4, 250, White);
        }
    }

    // all the ways to climb, his own one bright: left and right go along them
    private void Ways(Canvas canvas, int middle, int y)
    {
        const int Step = ModeArt.Size + 6;
        int x = middle - (_modes.Length * Step - 6) / 2;
        for (int i = 0; i < _modes.Length; i++)
        {
            canvas.DrawImage(ModeArt.Picture(_modes[i], i != _mode ? 45 : _tower ? 100 : 60), 0, x + i * Step, y);
        }
        if (_tower)
        {
            Write(canvas, "<", x - 10, y - 2, White);
            Write(canvas, ">", x + _modes.Length * Step + 4, y - 2, White);
        }
    }

    // a golden frame that breathes
    private void Frame(Canvas canvas, (int X, int Y, int W, int H) box)
    {
        double glow = .75 + .25 * Math.Sin(_frame * .09);
        var gold = new Color((int)(248 * glow), (int)(208 * glow), (int)(88 * glow));
        canvas.FillRect(box.X, box.Y, box.W, 2, gold);
        canvas.FillRect(box.X, box.Y + box.H - 2, box.W, 2, gold);
        canvas.FillRect(box.X, box.Y, 2, box.H, gold);
        canvas.FillRect(box.X + box.W - 2, box.Y, 2, box.H, gold);
    }
}
