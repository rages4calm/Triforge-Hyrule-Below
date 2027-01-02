using Triforge.Api;

namespace HyruleBelow;

// What the landlord sees of a day: the floor from far away or a guest from near, what they think, who is in, and the reviews
// as they are written. And the place for the tower's hand: where he points, and the buttons nobody else has.
internal sealed partial class Landlord
{
    private Visit _eye;            // whom he follows
    private bool _near;
    private int _fast;             // 0: the clock as it is, 1: faster
    private int _zoomed = -1;      // the floor the view was set for, and how
    private float _pointX = 256, _pointY = 240;
    private readonly List<(Told Words, int Age)> _slips = new();
    private ModImage _list;
    private string _listOf;

    /// Where he points, room pixels of the floor the guests are on. The cross moves it, or the mouse.
    public (int X, int Y) Pointer => ((int)_pointX, (int)_pointY);

    /// The buttons of his that are free for the hand: A, B and Y. (L: near or far. R: the next guest. X: faster. Start: the book.)
    public Buttons Free => IsDay && _book == null ? Visitors.Held & (Buttons.A | Buttons.B | Buttons.Y) : 0;
    public Buttons FreePressed => IsDay && _book == null ? Visitors.Pressed & (Buttons.A | Buttons.B | Buttons.Y) : 0;

    /// The guest nearest to where he points, within so many pixels; null: nobody.
    public Visit Pointed(int within = 28)
    {
        Visit best = null;
        float least = within;
        foreach (var who in Visitors.Here)
        {
            if (Tower.Here is { } floor && Visitors.LinkOf(who) is { } one)
            {
                float dx = one.X - floor.ToWorldX(0) + 8 - _pointX, dy = one.Y - floor.ToWorldY(0) + 12 - _pointY, far = MathF.Sqrt(dx * dx + dy * dy);
                if (far < least)
                {
                    (best, least) = (who, far);
                }
            }
        }
        return best;
    }

    private void BeginLook()
    {
        (_eye, _near, _fast, _zoomed, _far) = (null, false, 0, -1, false);
        _pointWas = (_pointX, _pointY);
        _slips.Clear();
        Tower.Part<Hud>().IsShown = false;
        Game.Camera.FollowWith(Where, 12);
        BeginHand();
    }

    private void EndLook()
    {
        _slips.Clear();
        _book = null;
        _hand = null;
        Tower.Part<Hud>().IsShown = true;
        Game.Camera.FollowWith(null);
        Game.Camera.ZoomTo(1, 0);
        Game.Camera.ZoomOnFollowed(0);
        Game.Controls.Turbo = false;
        Game.Actors.AreHeld = false;
    }

    private void Follow(Visit who) => _eye = who;

    private bool _far;             // the whole floor is seen: it stays so on the stairs and in a fall
    private (int X, int Y) _middle;

    // the middle of the room the first Link is in, whatever happens to him there
    private static (int X, int Y) Middle => ((Game.Link.X & ~511) + 256, (Game.Link.Y & ~511) + 240);

    // the place of the world the camera looks at
    private (int X, int Y)? Where()
    {
        if (_far || Tower.Here is not { })
        {
            return _far ? Middle : null;
        }
        return _eye != null && Visitors.LinkOf(_eye) is { } one ? (one.X + 8, one.Y + 12) : null;
    }

    private void Eye()
    {
        if (_eye == null || !Visitors.Here.Contains(_eye))
        {
            _eye = Visitors.Here.Count > 0 ? Visitors.Here[0] : _eye;
        }
        if (Tower.Here is not { } floor || Tower.Riding)
        {
            // (the next floor is another room of the world: it is there at once, and nothing of the picture moves)
            if (_far && _middle != Middle)
            {
                _middle = Middle;
                Game.Camera.ZoomOn(_middle.X, _middle.Y, 1);
            }
            return;
        }
        int now = floor.Number == 0 ? 0 : _near ? 1 : 2 + floor.Number;
        if (now == _zoomed)
        {
            return;
        }
        bool was = _far;
        (_zoomed, _far) = (now, now >= 2);
        if (_far)
        {
            _middle = Middle;
            Game.Camera.ZoomTo(.55, was ? 1 : 40);
            Game.Camera.ZoomOn(_middle.X, _middle.Y, was ? 1 : 40);
        }
        else if (was || now == 0)
        {
            Game.Camera.ZoomTo(1, 24);
            Game.Camera.ZoomOnFollowed(24);
        }
    }

    private void Nearer()
    {
        _near = !_near;
        Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        if (_near && _eye != null && Tower.Here is { } floor && Visitors.LinkOf(_eye) is { } one)
        {
            (_pointX, _pointY) = (one.X - floor.ToWorldX(0) + 40, one.Y - floor.ToWorldY(0) + 12);   // (his hand is where he looks)
        }
    }

    private void Keys()
    {
        var pressed = Visitors.Pressed;
        if (_book != null)
        {
            BookKeys(pressed);
            return;
        }
        if ((pressed & Buttons.L) != 0)
        {
            Nearer();
        }
        if ((pressed & Buttons.R) != 0 && Visitors.Here.Count > 0)
        {
            int at = Math.Max(0, Visitors.Here.ToList().IndexOf(_eye));
            _eye = Visitors.Here[(at + 1) % Visitors.Here.Count];
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        if ((pressed & Buttons.X) != 0)
        {
            _fast = 1 - _fast;
            Game.Controls.Turbo = _fast > 0;
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        if ((pressed & Buttons.Start) != 0)
        {
            OpenBook();
            return;
        }
        var held = Visitors.Held;
        float speed = _near ? 2 : 3.4f;
        _pointX = Math.Clamp(_pointX + ((held & Buttons.Right) != 0 ? speed : 0) - ((held & Buttons.Left) != 0 ? speed : 0), 40, 472);
        _pointY = Math.Clamp(_pointY + ((held & Buttons.Down) != 0 ? speed : 0) - ((held & Buttons.Up) != 0 ? speed : 0), 40, 472);
    }

    // ---- what is drawn

    private void Look()
    {
        for (int k = _slips.Count - 1; k >= 0; k--)
        {
            _slips[k] = (_slips[k].Words, _slips[k].Age + 1);
            if (_slips[k].Age > 420)
            {
                _slips.RemoveAt(k);
            }
        }
        if (!IsDay)
        {
            DrawPages();
            return;
        }
        Eye();
        if (Visitors.IsOn)
        {
            Keys();
        }
        _said_.Clear();
        if (Tower.Here is { } floor && !Tower.Riding)
        {
            foreach (var who in Visitors.Here)
            {
                Over(who);
            }
            Point(floor);
        }
        List();
        Slips(HandPlateHigh());
        DrawPages();
    }

    /// Where a place of the world is on the screen, in the HUD's pixels (the sides of a wide picture are left of 0 and right of 255).
    public static (int X, int Y) OnScreen(int worldX, int worldY)
    {
        var seen = Game.World.View;
        var shape = Game.Graphics.View.Current;
        float wide = 256 + 2 * shape.Sides, high = shape.Taller ? 240 : 224;
        return ((int)((worldX - seen.X) * wide / seen.Width) - shape.Sides, (int)((worldY - seen.Y) * high / seen.Height));
    }

    /// The other way round: what lies there in the world.
    private static (float X, float Y) InWorld(float screenX, float screenY)
    {
        var seen = Game.World.View;
        var shape = Game.Graphics.View.Current;
        return (seen.X + (screenX + shape.Sides) * seen.Width / (256 + 2 * shape.Sides), seen.Y + screenY * seen.Height / (shape.Taller ? 240 : 224));
    }

    private static int High => Game.Graphics.View.Current.Taller ? 240 : 224;

    private static void Draw(ModImage picture, int x, int y) => Game.Graphics.DrawBesideHud(picture, 0, x, y);

    // who says something keeps clear of what the others say
    private readonly List<(int X, int Y, int Wide, int High)> _said_ = new();

    // his name, or what he thinks
    private void Over(Visit who)
    {
        if (Visitors.LinkOf(who) is not { } one || one.FellBelow || Tower.Here is not { } floor || one.X - floor.ToWorldX(0) is < -8 or > 520 || one.Y - floor.ToWorldY(0) is < -8 or > 520)
        {
            return;   // (or he is not through the door yet)
        }
        int sides = Game.Graphics.View.Current.Sides;
        var (x, y) = OnScreen(one.X + 8, one.Y - 4);
        if (who.Says != null)
        {
            var words = GeraldArt.Bubble(who.Says, false);
            int left = Math.Clamp(x - words.Width / 2, 4 - sides, 252 + sides - words.Width);
            int top = Math.Max(30, y - words.Height);
            foreach (var (bx, by, wide, high) in _said_)
            {
                if (left < bx + wide && bx < left + words.Width && top < by + high && by < top + words.Height)
                {
                    top = by >= 30 + words.Height ? by - words.Height : by + high;
                }
            }
            _said_.Add((left, top, words.Width, words.Height));
            Draw(words, left, top);
        }
        else if (who == _eye && !_near)
        {
            var name = NameTag(who.Name, who.Color);
            Draw(name, x - name.Width / 2, y - name.Height - 1);
        }
    }

    private static readonly Dictionary<(string, int), ModImage> s_tags = new();

    private static ModImage NameTag(string name, int color)
    {
        if (!s_tags.TryGetValue((name, color), out var tag))
        {
            var words = Numbers.Words(name, Tint(color));
            s_tags[(name, color)] = tag = new GardenArt.Pad(words.Width + 6, words.Height + 4).Box(1, 0, words.Width + 4, words.Height + 4, 0xff281810).Box(0, 1, words.Width + 6, words.Height + 2, 0xff281810).Put(words, 3, 2).Image();
        }
        return tag;
    }

    /// The colour of somebody's name.
    public static uint Tint(int color) => (PlayerColor)color switch
    {
        PlayerColor.Blue => 0xffffa868, PlayerColor.Red => 0xff6878ff, PlayerColor.Gold => 0xff50d0ff, PlayerColor.Purple => 0xffff80c0,
        PlayerColor.Pink => 0xffc8a0ff, PlayerColor.Teal => 0xffd8e060, PlayerColor.White => 0xfff8f8f8, _ => 0xff70e878,
    };

    // the hand is seen only while he moves it, and a while after
    private int _pointed;
    private (float, float) _pointWas;

    private void Point(Floor floor)
    {
        _pointed = (_pointX, _pointY) != _pointWas || Free != 0 ? 180 : Math.Max(0, _pointed - 1);
        _pointWas = (_pointX, _pointY);
        DrawHand(floor);
    }

    // at the bottom left: the day, and who is in with the hearts he has left
    private void List()
    {
        var here = Visitors.Here;
        int waiting = 0;
        foreach (var guest in _guests)
        {
            waiting += guest.Tour > _tour ? 1 : 0;
        }
        string key = $"{House.Day}.{waiting}.{_fast}.{Tower.FloorShown}";
        foreach (var who in here)
        {
            key += $"|{who.Name}{(Visitors.LinkOf(who) is { } one ? (one.Health + 3) / 4 : 0)}{(who == _eye ? "*" : "")}";
        }
        if (key != _listOf)
        {
            _listOf = key;
            _list = MakeList(here, waiting);
        }
        Draw(_list, 6 - Game.Graphics.View.Current.Sides, High - 6 - _list.Height);
    }

    private ModImage MakeList(IReadOnlyList<Visit> here, int waiting)
    {
        string floor = Tower.FloorShown == 0 ? "The lawn" : Tower.FloorShown > _open ? "The roof" : "Floor " + Tower.FloorShown;
        var title = GeraldArt.Ink(floor + (_fast > 0 ? "  >>" : ""), Numbers.Gold);
        var rest = GeraldArt.Ink(waiting == 0 ? "last ones" : waiting + " wait", 0xffb0a098);
        var names = here.Select(who => GeraldArt.Ink(who.Name, Tint(who.Color))).ToList();
        int wide = title.Width + rest.Width + 22;
        for (int k = 0; k < here.Count; k++)
        {
            wide = Math.Max(wide, names[k].Width + here[k].Hearts / 8 * 7 + 20);
        }
        int high = 22 + here.Count * 12;
        var px = Pixels.Plate(wide, high, 0xff281810);
        Pixels.Lay(px, wide, title, 6, 4);
        Pixels.Lay(px, wide, rest, wide - 6 - rest.Width, 4);
        for (int k = 0; k < here.Count; k++)
        {
            var who = here[k];
            int y = 16 + k * 12;
            if (who == _eye && here.Count > 1)
            {
                for (int i = 0; i < 9; i++)
                {
                    px[(y + 1 + i) * wide + 3] = px[(y + 1 + i) * wide + 4] = Numbers.Gold;
                }
            }
            Pixels.Lay(px, wide, names[k], 7, y);
            int hearts = Visitors.LinkOf(who) is { } one ? (one.Health + 3) / 4 : 0;
            for (int h = 0; h < who.Hearts / 8; h++)
            {
                Pixels.Lay(px, wide, s_hearts[Math.Clamp(hearts - h * 2, 0, 2)], wide - 6 - (who.Hearts / 8 - h) * 7, y + 3);
            }
        }
        return new ModImage(wide, high, px);
    }

    // empty, half, full: 6 x 6
    private static readonly ModImage[] s_hearts = [Heart(0), Heart(1), Heart(2)];

    private static ModImage Heart(int halves)
    {
        string[] rows = [".x.x..", "xxxxx.", "xxxxx.", ".xxx..", "..x...", "......"];
        var px = new uint[36];
        for (int i = 0; i < 36; i++)
        {
            px[i] = rows[i / 6][i % 6] != 'x' ? 0 : i % 6 < (halves == 2 ? 6 : halves == 1 ? 3 : 0) ? 0xff4048f0 : 0xff584050;
        }
        return new ModImage(6, 6, px);
    }

    private static void Coins(Visit who, int rupees)
    {
        if (Visitors.LinkOf(who) is { } one)
        {
            Tower.Part<Numbers>().Show("+" + rupees, Numbers.Green, one.X + 8, one.Y - 8);
        }
    }

    // ---- what they write, as they write it: a slip at the right, for a few seconds

    private void Writing(Visit who)
    {
        _slips.Add((new Told { Name = who.Name, Kind = (int)who.Kind, Color = who.Color, Stars = who.Stars, Text = who.Review }, 0));
        Game.Sound.PlayEffect(SoundEffect.MapOpen);
    }

    private void Slips(int above)
    {
        int right = 250 + Game.Graphics.View.Current.Sides, y = High - 8 - above;
        for (int k = _slips.Count - 1; k >= Math.Max(0, _slips.Count - 2); k--)   // (the others are in the evening's book)
        {
            var (words, age) = _slips[k];
            var slip = SlipOf(words);
            y -= slip.Height + 3;
            float t = Math.Clamp(Math.Min(age / 14f, (420 - age) / 14f), 0, 1);
            Draw(slip, right - slip.Width + (int)((1 - t * t * (3 - 2 * t)) * (slip.Width + 12)), y);
        }
    }

    private static readonly Dictionary<Told, ModImage> s_slips = new();

    /// A review on paper: the name, the stars, the words.
    private static ModImage SlipOf(Told told, int wide = 176)
    {
        if (s_slips.TryGetValue(told, out var known))
        {
            return known;
        }
        if (s_slips.Count > 60)
        {
            s_slips.Clear();
        }
        var rows = GeraldArt.Rows(told.Text, wide - 16);
        int high = 21 + rows.Count * 12;
        var pad = new GardenArt.Pad(wide, high).Box(1, 0, wide - 2, high, s_line).Box(0, 1, wide, high - 2, s_line).Box(1, 1, wide - 2, high - 2, s_edge).Box(2, 2, wide - 4, high - 4, s_paper);
        pad.Put(GeraldArt.Ink($"{told.Name}, {Temper.Of((TemperKind)told.Kind).Name}", GardenArt.C(88, 64, 136)), 7, 3);
        for (int k = 0; k < told.Stars; k++)
        {
            pad.Put(s_star, wide - 9 - (told.Stars - k) * 9, 5);
        }
        for (int k = 0; k < rows.Count; k++)
        {
            pad.Put(GeraldArt.Ink(rows[k]), 7, 16 + k * 12);
        }
        return s_slips[told] = pad.Image();
    }

    private static readonly uint s_paper = GardenArt.C(248, 240, 208), s_edge = GardenArt.C(200, 176, 128);
    private static readonly ModImage s_star = MakeStar(GardenArt.C(216, 128, 24)), s_noStar = MakeStar(s_edge);

    private static ModImage MakeStar(uint ink)
    {
        string[] rows = ["...x...", "...x...", "xxxxxxx", ".xxxxx.", ".xxxxx.", "xxx.xxx", "x.....x"];
        return new ModImage(7, 7, [.. rows.SelectMany(r => r).Select(c => c == 'x' ? ink : 0u)]);
    }
}
