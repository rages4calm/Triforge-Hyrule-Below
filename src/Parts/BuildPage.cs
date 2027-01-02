using Triforge.Api;
using Color = Microsoft.Xna.Framework.Color;

namespace HyruleBelow;

/// The building page: a floor from above, as it will be, and everything that can be put on it.
internal static class BuildPage
{
    /// The page that is open; null: none.
    public static BuildScreen Current { get; private set; }

    public static void Open(BuildJob job)
    {
        if (Current is { IsClosed: false } || job?.Tower == null)
        {
            return;
        }
        Current = new BuildScreen(job);
        Game.Ui.Screens.Open(Current);
    }
}

/// Board on the left, the floors as a tower beside it, words on the right (under it in 4:3). Everything else (the palette, the
/// menu, a name, the letters) opens over the words, so that the floor stays in sight.
/// The cursor moves with the pad, A puts down, B picks up, X is the palette, Y one step back, L and R are the stairs.
internal sealed partial class BuildScreen : ModScreen
{
    private enum View { Board, Palette, Menu, Name, Letters }

    private const uint White = 0xfff8f8f8, Gold = 0xff58d0f8, Grey = 0xffa89890, Red = 0xff6878f8, Green = 0xff80e890;   // 0xAABBGGRR
    private static readonly Color s_back = new(12, 14, 34), s_line = new(56, 62, 110), s_field = new(24, 28, 60);
    private const int SaysFor = 260;

    private readonly BuildJob _job;
    private readonly BuildWork _work;
    private readonly uint[][] _land;
    private View _view;
    private int _floor, _x = 6, _y = 8, _frame;
    private BuildItem _hand = BuildItems.Of(Ground.Hole);
    private bool _near;                    // the close-up
    private string _says;
    private int _saysAge;
    private uint _saysColor;
    private Pointer _pointer;
    private ScreenInput _input;
    private bool _answered;
    private (int Count, int X, int Y, string Hand, int Floor) _asked = (-1, 0, 0, "", 0);
    private bool _same;                    // it is there already
    private string _whyNot;                // the thing in hand cannot go where the cursor is

    public BuildScreen(BuildJob job)
    {
        (_job, _work) = (job, new BuildWork(job));
        _land = (Tower.Now.Scene?.Land ?? new Scene().Land).LightMips;
        _floor = Math.Clamp(job.Floor, 1, Math.Max(1, job.Tower.Floors.Count));
        if (job.Tower.Floors.Count == 0)
        {
            Say("An empty lawn. Start: another floor.", Gold);
        }
    }

    public override bool ShowsPointer => true;
    public override bool TakesKeyboard => _view is View.Name;
    public override bool DimsGame => false;   // (nothing of it is seen)

    private Blueprint House => _job.Tower;
    private BlueFloor Here => House[_floor];
    private bool IsWide => _canvasWidth >= 400;

    public override void OnClose()
    {
        if (!_answered)
        {
            _answered = true;
            _job.Floor = _floor;
            _job.Closed?.Invoke();
        }
    }

    private void Say(string text, uint color)
    {
        (_says, _saysAge, _saysColor) = (text, 0, color);
    }

    // what came of something: null is well
    private bool Went(string why, SoundEffect well)
    {
        if (why != null)
        {
            Say(why, Red);
            Game.Sound.PlayEffect(SoundEffect.Error);
            return false;
        }
        _says = null;
        Game.Sound.PlayEffect(well);
        return true;
    }

    // ---- every frame

    public override void Update(ScreenInput input)
    {
        (_input, _frame, _pointer) = (input, input.Frame, Pointer.Read(input));
        _saysAge++;
        TowerPost.Take();
        BuildIcons.Work(_land[0]);
        Shots();
        Inspect();
        if (_frame < 6)
        {
            return;   // (the button that opened it)
        }
        if (_pointer.IsThere && _view != View.Board && (_pointer.Moved || _pointer.LeftPressed))
        {
            Spots();
        }
        switch (_view)
        {
            case View.Palette:
                Choosing();
                break;
            case View.Menu:
                Ordering();
                break;
            case View.Name:
                Naming();
                break;
            case View.Letters:
                Lettering();
                break;
            default:
                Building();
                break;
        }
    }

    private void Building()
    {
        if (_input.IsPressed(Buttons.Start))
        {
            OpenMenu();
            return;
        }
        if (_input.IsPressed(Buttons.X) || _pointer.IsThere && _pointer.LeftPressed && IsOn(_words))
        {
            OpenPalette();
            return;
        }
        if (_input.IsPressed(Buttons.Select))
        {
            _near = !_near;
            Game.Sound.PlayEffect(SoundEffect.Swish);
        }
        if (_input.IsRepeated(Buttons.R) || _pointer.Wheel > 0)
        {
            Go(_floor + 1);
        }
        else if (_input.IsRepeated(Buttons.L) || _pointer.Wheel < 0)
        {
            Go(_floor - 1);
        }
        if (_pointer.IsThere && _pointer.Left && IsOn(_floors) && House.Floors.Count > 0)
        {
            Go(1 + Math.Clamp((_floors.Y + _floors.H - 1 - _pointer.Y) / Math.Max(1, _each), 0, House.Floors.Count - 1), true);
        }
        if (_input.IsRepeated(Buttons.Y))
        {
            Back(_work.Undo(out string why), why, "Nothing left to undo.");
        }
        if (Here == null)
        {
            return;
        }
        bool moved = Walk();
        var ground = _hand.Ground;
        bool put = _input.IsPressed(Buttons.A) || _pointer.LeftPressed && IsOn(_board), take = _input.IsPressed(Buttons.B) || _pointer.RightPressed && IsOn(_board);
        if (put || take)
        {
            _work.NewStroke();
        }
        if (put && !_same)
        {
            Put();
        }
        else if (take)
        {
            Take(true);
        }
        else if (moved && ground != null && ((_input.Held & Buttons.A) != 0 || _pointer.Left && IsOn(_board)))
        {
            // (painting: where it cannot be he says nothing twice)
            if (Here.Squares[_y / 2 * Blueprint.Wide + _x / 2] != ground)
            {
                Put();
            }
        }
        else if (moved && ((_input.Held & Buttons.B) != 0 || _pointer.Right && IsOn(_board)))
        {
            Take(false);
        }
    }

    // the cursor; true: it is somewhere else now
    private bool Walk()
    {
        int step = _hand.Ground != null ? 2 : 1, x = _x, y = _y;
        int dx = _input.IsRepeated(Buttons.Right) ? 1 : _input.IsRepeated(Buttons.Left) ? -1 : 0, dy = _input.IsRepeated(Buttons.Down) ? 1 : _input.IsRepeated(Buttons.Up) ? -1 : 0;
        if (dx != 0 || dy != 0)
        {
            (x, y) = (x + dx * step, y + dy * step);
        }
        else if (_pointer.IsThere && IsOn(_board) && (_pointer.Moved || _pointer.LeftPressed || _pointer.RightPressed))
        {
            (x, y) = Under(_pointer.X, _pointer.Y);
        }
        var (w, h) = Size(_hand);
        (x, y) = (Math.Clamp(x, 0, 2 * Blueprint.Wide - w), Math.Clamp(y, 0, 2 * Blueprint.High - h));
        if (_hand.Ground != null)
        {
            (x, y) = (x & ~1, y & ~1);
        }
        bool moved = (x, y) != (_x, _y);
        if (moved && (dx != 0 || dy != 0))
        {
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        (_x, _y) = (x, y);
        return moved;
    }

    // how many half squares it covers
    private static (int W, int H) Size(BuildItem item) => item.Ground != null ? (2, 2) : item.Thing is Thing.None or Thing.Captain or Thing.Boss ? (1, 1) : Solids.Board(item.Thing);

    private void Put()
    {
        if (_hand.Thing == Thing.Sign && _work.Turn(_floor, _x, _y) is { } sign)
        {
            _hand = sign;
            Say(sign.Name, Gold);
            Game.Sound.PlayEffect(SoundEffect.TextLetter);
            return;
        }
        Went(_work.Put(_floor, _hand, _x, _y), _hand.Ground != null ? SoundEffect.Tink : _hand.Thing is Thing.Foe or Thing.Captain or Thing.Boss ? SoundEffect.PoofIn : SoundEffect.Thud);
    }

    // what it was goes into his hand: so a thing is moved
    private void Take(bool tell)
    {
        string why = _work.Take(_floor, _x, _y, out var taken);
        if (taken == null)
        {
            if (tell)
            {
                Went("There is nothing here.", SoundEffect.Error);
            }
            return;
        }
        if (Went(why, SoundEffect.Swish) && taken.Thing != Thing.None && tell)
        {
            _hand = taken;
        }
    }

    private void Back(int floor, string why, string nothing)
    {
        if (Went(floor == 0 ? why ?? nothing : null, SoundEffect.Swish))
        {
            _floor = floor;
        }
    }

    private void Go(int floor, bool quiet = false)
    {
        int to = Math.Clamp(floor, 1, Math.Max(1, House.Floors.Count));
        if (to != _floor)
        {
            _floor = to;
            _says = null;
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        else if (!quiet && floor > to && _input.IsPressed(Buttons.R))
        {
            Say("The roof. Start: another floor.", White);
        }
    }

    // ---- what the inspector says, one floor a frame

    private readonly Dictionary<(BlueFloor, bool), List<BlueWord>> _checked = new();

    private List<BlueWord> Words(int number) => House[number] is { } floor ? _checked.GetValueOrDefault((floor, number % 2 == 1)) : null;

    private void Inspect()
    {
        if (_checked.Count > 300)
        {
            _checked.Clear();
        }
        for (int k = 0; k < House.Floors.Count; k++)
        {
            int number = (_floor - 1 + k) % House.Floors.Count + 1;
            if (House[number] is { } floor && !_checked.ContainsKey((floor, number % 2 == 1)))
            {
                _checked[(floor, number % 2 == 1)] = House.Check(number);
                break;
            }
        }
        // (and what is in hand: may it go there?)
        var ask = (_work.Count, _x, _y, _hand.Key, _floor);
        if (_view == View.Board && ask != _asked && Here != null)
        {
            _asked = ask;
            _same = _hand.Ground is { } ground && Here.Squares[_y / 2 * Blueprint.Wide + _x / 2] == ground;
            _whyNot = _same ? null : _work.Plan(_floor, _hand, _x, _y, null, out _);
        }
    }
}
