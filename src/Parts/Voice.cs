using Triforge.Api;

namespace HyruleBelow;

/// The tower's polite lift voice: a brass plate at the bottom of the screen, typed letter by letter with the
/// game's sound. Lines wait in a queue, so there are never two at once, and they wait while a text of the game is open.
/// Everybody else calls Tower.Announce(text) and never this class.
internal sealed class Voice : Part
{
    private const int PerLetter = 2;   // frames
    private const int Stays = 62;      // frames a line stays once it is written
    private const int Pause = 8;       // between two lines
    private const int Widest = 218;    // of the letters; a longer line is broken
    private const int Bottom = 216;    // the box's lower edge, on the game's 256 x 224

    private const uint White = 0xffffffff, Shade = 0xff3a1c10, Inside = 0xff2a1410;   // 0xAABBGGRR
    private const uint Rim = 0xff0c1420, Brass = 0xff4aa4d8, OldBrass = 0xff1c4c74, Rivet = 0xff90d8f8;
    private const int Cut = 6;         // so much of each corner is cut off

    private readonly Queue<string> _waiting = new();
    private string[] _line;   // what is said now, in rows
    private int _letters, _age, _drawn;
    private ModImage _box;

    public override bool OnStage => true;

    /// What was said last, for the tests.
    public string LastLine { get; private set; }

    /// It speaks, or has something to say.
    public bool IsSpeaking => _line != null || _waiting.Count > 0;

    public override void Begin(bool resumed)
    {
        Hush();
        LastLine = null;
    }

    public override void End() => Hush();

    public void Announce(string text)
    {
        if (!_waiting.Contains(text))
        {
            _waiting.Enqueue(text);
        }
    }

    /// Silence at once, and nothing of what was waiting is said (a scene was skipped).
    public void Hush()
    {
        _waiting.Clear();
        _line = null;
        _box = null;
    }

    // only where the tower cannot keep its rooms still by itself, and once in a climb
    public override void Frame(Floor floor)
    {
        if (InBetween.Shakes && !Tower.Stage && Tower.Climb.Notes.TryAdd("voice.shakes", 1))
        {
            Announce("Do the rooms shake? Turn off Motion smoothing: Options, Video.");
        }
    }

    public override void Always()
    {
        if (Game.World.Module == GameModule.Interface)
        {
            return;   // (a text or a menu of the game: we wait, the line goes on afterwards)
        }
        if (_line == null)
        {
            if (_waiting.Count == 0)
            {
                return;
            }
            LastLine = _waiting.Dequeue();
            _line = Rows(LastLine);
            _letters = _line.Sum(row => row.Length);
            (_age, _drawn) = (0, -1);
        }
        int typed = Math.Min(_letters, _age / PerLetter + 1);
        if (typed != _drawn)
        {
            _drawn = typed;
            _box = Box(typed);
            if (typed % 2 == 1 && Letter(typed - 1) != ' ')
            {
                Game.Sound.PlayEffect(SoundEffect.TextLetter);
            }
        }
        int over = _age++ - _letters * PerLetter;
        if (over >= Stays + Pause)
        {
            _line = null;
        }
        else if (over < Stays)
        {
            // (in a narrow picture over the floor's display, not on it)
            int up = Game.Graphics.View.Current.Sides < 40 ? 36 : 0;
            Game.Graphics.DrawHud(_box, 0, 128 - _box.Width / 2, Bottom - up - _box.Height);
        }
    }

    private char Letter(int n)
    {
        foreach (string row in _line)
        {
            if (n < row.Length)
            {
                return row[n];
            }
            n -= row.Length;
        }
        return ' ';
    }

    private static string[] Rows(string text)
    {
        var rows = new List<string>();
        string row = "";
        foreach (string word in text.Split(' '))
        {
            string longer = row == "" ? word : row + " " + word;
            if (row != "" && Game.Texts.Picture(longer).Width > Widest)
            {
                rows.Add(row);
                longer = word;
            }
            row = longer;
        }
        rows.Add(row);
        return rows.ToArray();
    }

    // the frame and the first letters of the line
    private ModImage Box(int typed)
    {
        int w = _line.Max(row => Game.Texts.Picture(row).Width) + 22, h = 16 * _line.Length + 14;
        var px = new uint[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                px[y * w + x] = Frame(Math.Min(x, w - 1 - x), Math.Min(y, h - 1 - y));
            }
        }
        for (int i = 0; i < _line.Length && typed > 0; i++)
        {
            var words = Game.Texts.Picture(_line[i][..Math.Min(typed, _line[i].Length)], White);
            typed -= _line[i].Length;
            var from = words.GetPixels();
            for (int y = 0; y < words.Height; y++)
            {
                for (int x = 0; x < words.Width; x++)
                {
                    if (from[y * words.Width + x] is var c && c >> 24 != 0)
                    {
                        px[(7 + 16 * i + y) * w + 11 + x] = c == White ? White : Shade;
                    }
                }
            }
        }
        return new ModImage(w, h, px);
    }

    // a lift's brass plate, our own: its corners are cut off, and a rivet sits in each of them. x, y: from the nearest corner
    private static uint Frame(int x, int y)
    {
        int slant = x + y - Cut;
        if (slant < 0)
        {
            return 0;
        }
        if (x is 6 or 7 && y is 6 or 7)
        {
            return x + y == 12 ? Rivet : x + y == 14 ? OldBrass : Brass;
        }
        return Math.Min(Math.Min(x, y), slant * 5 / 7) switch { 0 => Rim, 1 => Brass, 2 => OldBrass, _ => Inside };
    }
}

/// The lift's display at the top of the screen: the floor, and the way it goes.
internal static class LiftSign
{
    private const int Width = 78, Height = 26;
    private const uint Amber = 0xff3cbeff, White = 0xffffffff, Gold = 0xff4aa4d8, Brass = 0xff0a3e5a, Glass = 0xff160a0c;

    private static readonly Dictionary<(int, bool, bool), ModImage> s_signs = new();

    /// down: the arrow points down. bright: for some frames after its bell. y: its upper edge.
    public static void Draw(int floor, bool down, bool bright, int y = 8)
    {
        if (!s_signs.TryGetValue((floor, down, bright), out var sign))
        {
            s_signs[(floor, down, bright)] = sign = Make(floor == 0 ? "G" : floor.ToString(), down, bright ? White : Amber);
        }
        Game.Graphics.DrawHud(sign, 0, 128 - Width / 2, y);
    }

    /// One clean stroke of its bell (our own sound, made by tools/ding.py).
    public static void Ring()
    {
        if (!Game.Sound.PlayEffectFile(Tower.Now.Context, "Content/Sounds/ding.wav", 0, .8f))
        {
            Game.Sound.PlayEffect(SoundEffect.Chime);
        }
    }

    private static ModImage Make(string text, bool down, uint light)
    {
        var px = new uint[Width * Height];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                int edge = Math.Min(Math.Min(x, Width - 1 - x), Math.Min(y, Height - 1 - y));
                px[y * Width + x] = edge == 0 ? Gold : edge == 1 ? Brass : Glass;
            }
        }
        for (int i = 0; i < 7; i++)
        {
            for (int x = 4 + i; x <= 17 - i; x++)
            {
                px[(down ? 10 + i : 16 - i) * Width + x] = light;
            }
        }
        // the game's small letters, twice as large, without their dark edge
        var words = ModImage.Text(text, White, false);
        var from = words.GetPixels();
        int left = 22 + (3 - text.Length) * 8;
        for (int y = 0; y < words.Height * 2; y++)
        {
            for (int x = 0; x < words.Width * 2; x++)
            {
                if (from[y / 2 * words.Width + x / 2] == White && left + x < Width - 2 && 3 + y < Height - 2)
                {
                    px[(3 + y) * Width + left + x] = light;
                }
            }
        }
        return new ModImage(Width, Height, px);
    }
}
