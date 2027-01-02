using Triforge.Api;
using Color = Microsoft.Xna.Framework.Color;

namespace HyruleBelow;

/// The palette: six groups, every entry with its picture. What belongs to the whole floor (outline, look, goal, wind) happens at
/// once and the palette stays open, so that he can try them; everything else goes into his hand.
internal sealed partial class BuildScreen
{
    private const int Cell = 22, Across = 7, GridTop = 40, GridHigh = 126, Caption = 11;

    private readonly record struct Place(BuildItem Item, int X, int Y, int Row);

    private static readonly string[] s_groups = ["The floor", "Ground", "Machines", "Staff", "Things", "House"];
    private static readonly string[] s_signs = ["shape.Octagon", "ground.grass", "ground.belt.e", "foe.GreenSwordSoldier", "thing.pot", "thing.vending"];

    private readonly int[] _ats = new int[6];
    private BuildGroup _group = BuildGroup.Ground;
    private Place[] _places = [];
    private (string Text, int Y)[] _captions = [];
    private int _at, _rows;
    private float _scroll;
    private Box _sheet, _grid;

    private void OpenPalette()
    {
        _view = View.Palette;
        _says = null;
        Lay(_hand.Group);
        _at = Math.Max(0, Array.FindIndex(_places, p => p.Item == _hand));
        _scroll = Wanted();
        Game.Sound.PlayEffect(SoundEffect.MapOpen);
    }

    // where everything lies in this group
    private void Lay(BuildGroup group)
    {
        _group = group;
        var places = new List<Place>();
        var captions = new List<(string, int)>();
        int y = 0, row = 0;
        void Section(string caption, IEnumerable<BuildItem> items)
        {
            if (caption != null)
            {
                captions.Add((caption, y));
                y += Caption;
            }
            int k = 0;
            foreach (var item in items)
            {
                if (k > 0 && k % Across == 0)
                {
                    (y, row) = (y + Cell, row + 1);
                }
                places.Add(new Place(item, k++ % Across * Cell, y, row));
            }
            (y, row) = (y + Cell + 2, row + 1);
        }
        var all = BuildItems.All.Where(i => i.Group == group && (i.Thing != Thing.Sign || i.Kind == 0)).ToArray();
        switch (group)
        {
            case BuildGroup.Floor:
                Section("OUTLINE", all.Where(i => i.Shape != null));
                Section("LOOK", all.Where(i => i.Look != null));
                Section("GOAL", all.Where(i => i.Goal != null));
                break;
            case BuildGroup.Foes:
                Section("BY THE DAY", all.Where(i => i.Thing == Thing.Foe));
                Section("CAPTAINS: ALONE", all.Where(i => i.Thing == Thing.Captain));
                Section("BOSSES: ALONE", all.Where(i => i.Thing == Thing.Boss));
                break;
            case BuildGroup.Machine:
                Section("ONE ON EACH FLOOR", all);
                break;
            default:
                Section(null, all);
                break;
        }
        (_places, _captions, _rows, _at) = ([.. places], [.. captions], y, 0);
    }

    private float Wanted() => _places.Length == 0 || _rows <= GridHigh ? 0 : Math.Clamp(_places[_at].Y + Cell / 2 - GridHigh / 2, 0, _rows - GridHigh);

    private void Choosing()
    {
        _scroll += (Wanted() - _scroll) * .3f;
        if (_input.IsPressed(Buttons.B | Buttons.X | Buttons.Start) || _pointer.RightPressed || _pointer.LeftPressed && !IsOn(_sheet))
        {
            Leave();
            return;
        }
        int turn = _input.IsPressed(Buttons.R) ? 1 : _input.IsPressed(Buttons.L) ? -1 : 0;
        if (_pointer.LeftPressed && _pointer.Y < _sheet.Y + 26 && IsOn(_sheet) && (_pointer.X - _sheet.X - 2) / 26 is >= 0 and < 6 and var tab)
        {
            turn = tab - (int)_group;
        }
        if (turn != 0)
        {
            _ats[(int)_group] = _at;
            Lay((BuildGroup)(((int)_group + turn + 6) % 6));
            _at = Math.Min(_ats[(int)_group], _places.Length - 1);
            _scroll = Wanted();
            _says = null;
            Game.Sound.PlayEffect(SoundEffect.Swish);
            return;
        }
        int dx = _input.IsRepeated(Buttons.Right) ? 1 : _input.IsRepeated(Buttons.Left) ? -1 : 0, dy = _input.IsRepeated(Buttons.Down) ? 1 : _input.IsRepeated(Buttons.Up) ? -1 : 0;
        if (_pointer.Wheel != 0)
        {
            dy = -Math.Sign(_pointer.Wheel);
        }
        int to = _at;
        if (dx != 0)
        {
            to = (_at + dx + _places.Length) % _places.Length;
        }
        else if (dy != 0)
        {
            int rows = _places[^1].Row + 1, row = (_places[_at].Row + dy + rows) % rows, x = _places[_at].X;
            to = Enumerable.Range(0, _places.Length).Where(k => _places[k].Row == row).MinBy(k => Math.Abs(_places[k].X - x));
        }
        if (to != _at)
        {
            _at = to;
            _says = null;
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        if (_input.IsPressed(Buttons.A) || _pointer.LeftPressed && IsOn(_grid) && HitGrid() >= 0)
        {
            Choose(_places[_at].Item);
        }
    }

    private void Choose(BuildItem item)
    {
        if (_work.Refusal(item) is { } no)
        {
            Went(no, SoundEffect.Error);
            return;
        }
        if (item.Shape != null || item.Look != null || item.Goal != null || item.Machine == Trick.Edge)
        {
            _work.NewStroke();
            Went(_work.Put(_floor, item, _x, _y), item.Shape != null ? SoundEffect.HeavyPush : SoundEffect.Chime);
            return;
        }
        _hand = item;
        Leave();
        if (item.Thing is Thing.Captain or Thing.Boss)
        {
            Say("A: he moves in. Everything else goes.", White);
        }
    }

    private void Leave()
    {
        _view = View.Board;
        _says = null;
        Walk();   // (squares or half squares: the cursor fits what he holds)
        Game.Sound.PlayEffect(SoundEffect.Swish);
    }

    private int HitGrid()
    {
        if (!IsOn(_grid))
        {
            return -1;
        }
        int x = _pointer.X - _grid.X, y = _pointer.Y - _grid.Y + (int)MathF.Round(_scroll);
        return Array.FindIndex(_places, p => x >= p.X && x < p.X + Cell && y >= p.Y && y < p.Y + Cell);
    }

    // the mouse points at something of the sheet
    private void Spots()
    {
        if (_view == View.Palette && HitGrid() is >= 0 and var at && at != _at)
        {
            _at = at;
            _says = null;
        }
        if (_view == View.Menu && HitMenu() is >= 0 and var order)
        {
            _order = order;
        }
        if (_view == View.Name && _pad.Hit(_pointer.X - _padAt.X, _pointer.Y - _padAt.Y) is >= 0 and var letter)
        {
            _pad.Point(letter);
        }
    }

    // ---- how it looks

    // the sheet over the words, and what is on it now
    private void Sheet(Canvas canvas)
    {
        const int w = 158, h = MostHigh;
        _sheet = IsWide ? _words : new Box((canvas.Width + 256) / 2 - w - 6, 8, w, h);
        canvas.FillRect(_sheet.X - 4, _sheet.Y - 4, w + 8, h + 8, new Color(8, 8, 20));
        canvas.FillRect(_sheet.X - 3, _sheet.Y - 3, w + 6, h + 6, s_line);
        canvas.FillRect(_sheet.X - 2, _sheet.Y - 2, w + 4, h + 4, s_back);
        switch (_view)
        {
            case View.Palette:
                Palette(canvas);
                break;
            case View.Menu:
                Menu(canvas);
                break;
            case View.Name:
                Name(canvas);
                break;
            case View.Letters:
                Seven(canvas);
                break;
        }
    }

    private void Palette(Canvas canvas)
    {
        int x = _sheet.X, y = _sheet.Y, w = _sheet.W;
        _grid = new Box(x + 2, y + GridTop, Across * Cell, GridHigh);
        int scroll = (int)MathF.Round(_scroll);
        foreach (var (caption, at) in _captions)
        {
            if (at - scroll is > -8 and < GridHigh)
            {
                Small(canvas, caption, _grid.X, _grid.Y + at - scroll + 1, Grey);
            }
        }
        for (int k = 0; k < _places.Length; k++)
        {
            var (item, px, py, _) = _places[k];
            int left = _grid.X + px, top = _grid.Y + py - scroll;
            if (top < _grid.Y - Cell || top > _grid.Y + GridHigh)
            {
                continue;
            }
            bool lit = k == _at, has = Here is { } floor && (item.Shape == floor.Shape || item.Look == floor.Look || item.Goal == floor.Goal || item.Machine == Trick.Edge && floor.Machine == Trick.Edge) || item == _hand;
            canvas.FillRect(left, top, Cell - 1, Cell - 1, lit ? Of(Gold) : has ? new Color(104, 168, 112) : s_field);
            canvas.FillRect(left + 1, top + 1, Cell - 3, Cell - 3, s_field);
            if (BuildIcons.Of(item, Here?.Look ?? 0) is { } picture)
            {
                var fits = picture.Width <= Cell - 3 && picture.Height <= Cell - 3 ? picture : Fitting(picture, Cell - 3);
                if (_work.Refusal(item) != null)
                {
                    fits = Dim(fits);
                }
                canvas.DrawImage(fits, 0, left + (Cell - 1 - fits.Width) / 2, top + (Cell - 1 - fits.Height) / 2);
            }
        }
        // (a short list: the one he looks at once more, large)
        if (GridHigh - _rows > 56 && BuildIcons.Of(_places[_at].Item, Here?.Look ?? 0) is { } shown)
        {
            int by = Math.Min(3, 56 / Math.Max(shown.Width, shown.Height)), free = _grid.Y + _rows + (GridHigh - _rows - shown.Height * by) / 2;
            canvas.DrawImage(shown, 0, x + (w - shown.Width * by) / 2, free, Math.Max(1, by));
        }
        // (what stuck out of the grid)
        canvas.FillRect(x, _grid.Y - Cell, w, Cell, s_back);
        canvas.FillRect(x, _grid.Y + GridHigh, w, Cell + 2, s_back);
        if (_rows > GridHigh)
        {
            int bar = GridHigh * GridHigh / _rows;
            canvas.FillRect(x + w - 1, _grid.Y, 2, GridHigh, s_field);
            canvas.FillRect(x + w - 1, _grid.Y + (GridHigh - bar) * scroll / Math.Max(1, _rows - GridHigh), 2, bar, Of(Grey));
        }
        for (int k = 0; k < 6; k++)
        {
            bool on = k == (int)_group;
            int left = x + 2 + k * 26;
            canvas.FillRect(left, y, 24, 24, on ? Of(Gold) : s_line);
            canvas.FillRect(left + 1, y + 1, 22, on ? 24 : 22, on ? s_back : s_field);
            if (BuildIcons.Of(BuildItems.Of(s_signs[k]), Here?.Look ?? 0) is { } sign)
            {
                var fits = Fitting(sign, 22);
                canvas.DrawImage(on ? fits : Dim(fits), 0, left + 12 - fits.Width / 2, y + 12 - fits.Height / 2);
            }
        }
        Write(canvas, s_groups[(int)_group], x + w / 2, y + 25, Gold);
        Small(canvas, "L", x + 4, y + 30, Grey);
        Small(canvas, "R", x + w - 12, y + 30, Grey);

        // the one he looks at
        var chosen = _places[_at].Item;
        int foot = _grid.Y + GridHigh + 1;
        canvas.FillRect(x, foot, w, 1, s_line);
        Left(canvas, Short(chosen.Name, w), x, foot + 1, White);
        Small(canvas, chosen.Price > 0 && _job.Rupees is { } rupees ? $"{chosen.Price}/{rupees()}" : Price(chosen), x, foot + 17, chosen.Price == 0 ? Green : Gold);
        if (chosen.Wage > 0)
        {
            SmallRight(canvas, $"{chosen.Wage} A DAY", x + w, foot + 17, Grey);
        }
        bool told = _says != null && _saysAge < SaysFor;
        string text = told ? _says : _work.Refusal(chosen) ?? chosen.Text;
        Lines(canvas, text, x, foot + 25, w, 2, told ? _saysColor : _work.Refusal(chosen) != null ? Red : Grey);
    }

    private static readonly Dictionary<ModImage, ModImage> s_dim = new();

    private static ModImage Dim(ModImage of) => s_dim.TryGetValue(of, out var known) ? known : s_dim[of] = of.Recolor(c => LandView.Mix(c, 0xff3c1c18, 150) | 0xff000000);
}
