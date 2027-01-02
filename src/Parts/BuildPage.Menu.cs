using Triforge.Api;
using Color = Microsoft.Xna.Framework.Color;

namespace HyruleBelow;

/// The menu of the building page: whole floors, the house's name, the examples, and the two ways to give the house to a friend.
internal sealed partial class BuildScreen
{
    private const int OrderHigh = 12;

    private const string Written = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,!?'-";

    // Text: one line under the list. Turn: left and right do something here. Gap: a line above it.
    private sealed record Order(Func<string> Name, Func<string> Text, Action Do, Action<int> Turn = null, bool Gap = false);

    private Order[] _orders = [];
    private int _order, _example;
    private LetterPad _pad;
    private (int X, int Y) _padAt;
    private string _seven, _sevenWhy;       // the letters, or why there are none
    private bool _copied, _down;
    private TowerPost.Mine[] _mine;         // his towers with seven letters, and what became of them; null: not asked yet
    private int _oneOfMine;

    private void OpenMenu()
    {
        _view = View.Menu;
        _says = null;
        Game.Sound.PlayEffect(SoundEffect.MapOpen);
        _orders =
        [
            new(() => "Another floor", () => $"On top of this one. {BuildItems.AnotherFloor.Price} rupees' worth of stone.", () => Floors(_work.Add(Here == null ? 0 : _floor, false), 1)),
            new(() => "Copy this floor", () => "The same once more, on top of it.", () => Floors(Here == null ? "There is no floor here." : _work.Add(_floor, true), 1)),
            new(() => $"Move it: < {(_down ? "down" : "up")} >", () => _down ? "It changes places with the one below." : "It changes places with the one above.", () => Floors(_work.Move(_floor, _down ? -1 : 1), _down ? -1 : 1), _ => _down = !_down),
            new(() => "Empty this floor", () => "Everything out. The walls stay.", () => Floors(_work.Clear(_floor), 0)),
            new(() => "Take this floor away", () => "Y brings it back.", () => Floors(_work.Remove(_floor), 0)),
            new(() => "Do it again", () => "What Y took back.", () => Again()),
            new(() => "A name for the house", () => House.Name == "" ? "It has none yet." : House.Name, OpenName, Gap: true),
            new(() => $"Example: < {ExampleName} >", () => "A finished tower instead of yours. Y brings yours back.", TakeExample, by => _example = (_example + by + Blueprints.All.Length) % Blueprints.All.Length),
            new(() => "Copy the whole tower", () => "As text, for the clipboard. Nothing is sent.", CopyAll, Gap: true),
            new(() => "Make seven letters", () => TowerPost.IsThere ? "Sends the tower, your file's name and your key to carl-prewitt.com." : "There is no post office here.", MakeSeven),
            new(() => Theirs is { } one ? $"On: < {(one.Name.Length > 18 ? one.Name[..18] : one.Name)} >" : "What they said", TheySaid, AskThem, by => _oneOfMine += by),
            new(() => "Paste a tower", () => "Somebody's text instead of yours. Y brings yours back.", Paste),
            new(() => "Close", () => "Everything is kept.", Close, Gap: true),
        ];
        _order = Math.Min(_order, _orders.Length - 1);
    }

    // ---- what became of the towers he gave away

    private TowerPost.Mine Theirs => _mine is { Length: > 0 } ? _mine[(_oneOfMine % _mine.Length + _mine.Length) % _mine.Length] : null;

    private string TheySaid()
    {
        if (TowerPost.IsBusy)
        {
            return "One moment...";
        }
        if (Theirs is not { } one)
        {
            return _mine != null ? "No tower of yours has seven letters yet." : TowerPost.IsThere ? "Asks carl-prewitt.com. Sends your key, nothing else." : "There is no post office here.";
        }
        var (climbs, _, falls, stars) = one.Word;
        return climbs == 0 ? $"{one.Id}: fetched {one.Fetched} times. No review yet." : $"{one.Id}: {climbs} {(climbs == 1 ? "review" : "reviews")}, {stars / 10}.{stars % 10} stars, {falls} {(falls == 1 ? "fall" : "falls")}.";
    }

    private void AskThem()
    {
        if (!Went(TowerPost.IsThere ? null : "There is no post office here.", SoundEffect.Chime) || TowerPost.IsBusy)
        {
            return;
        }
        _says = null;
        TowerPost.Ask((mine, why) =>
        {
            _mine = mine ?? _mine;
            if (why != null)
            {
                Went(why, SoundEffect.Error);
            }
            else
            {
                Game.Sound.PlayEffect(SoundEffect.Secret);
            }
        });
    }

    private string ExampleName => Blueprints.All[_example] switch { "small" => "small", "every" => "all machines", _ => "cruel" };

    // what came of it; by: he looks at the floor above or below afterwards
    private void Floors(string why, int by)
    {
        if (Went(why, SoundEffect.HeavyPush))
        {
            _floor = Math.Clamp(_floor + (House.Floors.Count == 1 ? 0 : by), 1, Math.Max(1, House.Floors.Count));
        }
    }

    private void Again()
    {
        int floor = _work.Redo(out string why);
        if (Went(floor == 0 ? why ?? "Nothing was taken back." : null, SoundEffect.Swish))
        {
            _floor = floor;
        }
    }

    private void TakeExample() => Instead(Blueprints.Of(Blueprints.All[_example]));

    private void Instead(Blueprint other)
    {
        if (Went(_work.Become(other), SoundEffect.Secret))
        {
            _floor = 1;
            Say($"{other.Name}: {other.Floors.Count} {(other.Floors.Count == 1 ? "floor" : "floors")}.", Green);
        }
    }

    private void Paste()
    {
        var tower = Blueprint.FromCode(Game.Ui.ClipboardText, out string why);
        if (tower is { Floors.Count: 0 })
        {
            (tower, why) = (null, "A lawn. There is no floor in it.");
        }
        if (tower == null)
        {
            Went(why, SoundEffect.Error);
            return;
        }
        Instead(tower);
    }

    // may it go to a friend? null: yes
    private string NotReady()
    {
        if (House.Floors.Count == 0)
        {
            return "There is no floor to climb yet.";
        }
        for (int f = 1; f <= House.Floors.Count; f++)
        {
            if (House.Check(f).Find(w => w.Bad) is { Text: not null } word)
            {
                _floor = f;
                return $"Floor {f} is closed: {word.Text}";
            }
        }
        return null;
    }

    private string Code()
    {
        House.Author = Blueprint.Tidy(Tower.Now.Climb?.Name, "Somebody");
        return House.ToCode();
    }

    private void CopyAll()
    {
        if (!Went(NotReady(), SoundEffect.Chime))
        {
            return;
        }
        string code = Code();
        Game.Ui.ClipboardText = code;
        Say($"Copied: {code.Length} letters. A friend pastes them at a new file.", Green);
    }

    private void MakeSeven()
    {
        if (!Went(NotReady() ?? (TowerPost.IsThere ? null : "There is no post office here."), SoundEffect.Chime))
        {
            return;
        }
        (_view, _seven, _sevenWhy, _copied) = (View.Letters, null, null, false);
        string code = Code();
        TowerPost.Share(code, House.Name == "" ? "No name" : House.Name, House.Author, House.Floors.Count, (id, why) =>
        {
            (_seven, _sevenWhy) = (TowerPost.Tidy(id), why);
            if (_seven != null)
            {
                Game.Ui.ClipboardText = _seven;
                _copied = true;
                Game.Sound.PlayEffect(SoundEffect.Secret);
            }
            else
            {
                _sevenWhy ??= "The answer made no sense.";
                Game.Sound.PlayEffect(SoundEffect.Error);
            }
        });
    }

    private void OpenName()
    {
        _pad = new LetterPad(Written, 9, Blueprint.LongestName, Blueprint.Tidy(House.Name, ""));
        _view = View.Name;
    }

    // ---- every frame

    private void Ordering()
    {
        if (_input.IsPressed(Buttons.B | Buttons.Start | Buttons.X) || _pointer.RightPressed || _pointer.LeftPressed && !IsOn(_sheet))
        {
            Leave();
            return;
        }
        if (_input.IsPressed(Buttons.Y))
        {
            Back(_work.Undo(out string why), why, "Nothing left to undo.");
        }
        if (_input.IsPressed(Buttons.L | Buttons.R))
        {
            Go(_floor + (_input.IsPressed(Buttons.R) ? 1 : -1), true);
        }
        int dy = _input.IsRepeated(Buttons.Down) ? 1 : _input.IsRepeated(Buttons.Up) ? -1 : 0, dx = _input.IsRepeated(Buttons.Right) ? 1 : _input.IsRepeated(Buttons.Left) ? -1 : 0;
        if (dy != 0)
        {
            _order = (_order + dy + _orders.Length) % _orders.Length;
            _says = null;
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        else if (dx != 0 && _orders[_order].Turn is { } turn)
        {
            turn(dx);
            _says = null;
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        else if (_input.IsPressed(Buttons.A) || _pointer.LeftPressed && HitMenu() >= 0)
        {
            _work.NewStroke();
            _orders[_order].Do();
        }
    }

    private void Naming()
    {
        if (_pad.Typed(_pointer.Text, false) || _pad.Update(_input))
        {
            return;
        }
        if (_pointer.LeftPressed && _pad.Hit(_pointer.X - _padAt.X, _pointer.Y - _padAt.Y) is >= 0 and var at)
        {
            _pad.Write(Written[at]);
        }
        else if (_input.IsPressed(Buttons.Start) || _input.IsPressed(Buttons.B) || _pointer.LeftPressed && !IsOn(_sheet))
        {
            // (B with nothing left: back, the old name stays)
            string name = Blueprint.Tidy(_pad.Text.Trim(), "");
            if (name != House.Name && name != "")
            {
                _work.NewStroke();
                _work.Call(name);
                Game.Sound.PlayEffect(SoundEffect.SwordShine);
            }
            _view = View.Menu;
        }
    }

    private void Lettering()
    {
        if (TowerPost.IsBusy)
        {
            return;
        }
        if (_seven != null && _input.IsPressed(Buttons.Y))
        {
            Game.Ui.ClipboardText = _seven;
            _copied = true;
            Game.Sound.PlayEffect(SoundEffect.Chime);
        }
        else if (_input.IsPressed(Buttons.A | Buttons.B | Buttons.Start) || _pointer.LeftPressed)
        {
            _view = View.Menu;
            Game.Sound.PlayEffect(SoundEffect.Swish);
        }
    }

    // ---- how it looks

    private int OrderY(int at) => _sheet.Y + 16 + at * OrderHigh + 4 * _orders.Take(at + 1).Count(o => o.Gap);

    private int HitMenu() => IsOn(_sheet) ? Array.FindIndex(_orders, o => Array.IndexOf(_orders, o) is var k && _pointer.Y >= OrderY(k) + 2 && _pointer.Y < OrderY(k) + 2 + OrderHigh) : -1;

    private void Menu(Canvas canvas)
    {
        int x = _sheet.X, w = _sheet.W;
        Write(canvas, Here == null ? "The house" : $"Floor {_floor} of {House.Floors.Count}", x + w / 2, _sheet.Y - 2, Gold);
        for (int k = 0; k < _orders.Length; k++)
        {
            int y = OrderY(k);
            if (_orders[k].Gap)
            {
                canvas.FillRect(x, y - 1, w, 1, s_line);
            }
            if (k == _order)
            {
                canvas.FillRect(x - 1, y + 2, w + 2, OrderHigh, s_field);
            }
            Left(canvas, _orders[k].Name(), x + 4, y, k == _order ? Gold : White);
        }
        int foot = OrderY(_orders.Length - 1) + OrderHigh + 4;
        canvas.FillRect(x, foot, w, 1, s_line);
        bool told = _says != null && _saysAge < SaysFor;
        Lines(canvas, told ? _says : _orders[_order].Text(), x, foot + 1, w, 2, told ? _saysColor : Grey);
    }

    private void Name(Canvas canvas)
    {
        int x = _sheet.X, y = _sheet.Y, w = _sheet.W;
        Write(canvas, "What is it called?", x + w / 2, y, Gold);
        canvas.FillRect(x, y + 20, w, 20, s_field);
        string text = _pad.Text + (_frame % 30 < 18 && !_pad.IsFull ? "_" : "");
        int wide = Line(_pad.Text, White).Width;
        Left(canvas, text, x + Math.Min(3, w - 10 - wide), y + 22, White);
        _padAt = (x + (w - _pad.Width) / 2, y + 48);
        _pad.Draw(canvas, _padAt.X, _padAt.Y, Grey, White);
        Small(canvas, "A WRITE  B BACK", x, y + MostHigh - 20, Grey);
        Small(canvas, "START DONE", x, y + MostHigh - 9, Grey);
    }

    private void Seven(Canvas canvas)
    {
        int x = _sheet.X, y = _sheet.Y, w = _sheet.W, middle = x + w / 2;
        Write(canvas, House.Name == "" ? "No name" : House.Name, middle, y + 4, Gold);
        if (TowerPost.IsBusy)
        {
            Write(canvas, "One moment" + new string('.', _frame / 20 % 4), middle, y + 70, White);
            return;
        }
        if (_seven == null)
        {
            Lines(canvas, _sevenWhy ?? "", x, y + 60, w, 4, Red);
            Small(canvas, "B BACK", x, y + MostHigh - 9, Grey);
            return;
        }
        Letter(canvas, _seven, middle, y + 52);
        Lines(canvas, "Write them down, or paste them to a friend. A new file asks for them: A friend's tower.", x, y + 96, w, 5, White);
        if (_copied)
        {
            Small(canvas, "COPIED", x, y + MostHigh - 32, Green);
        }
        Small(canvas, "Y COPY ONCE MORE", x, y + MostHigh - 20, Grey);
        Small(canvas, "A DONE", x, y + MostHigh - 9, Grey);
    }

    /// Seven letters, each in a field of its own: 154 pixels wide, 30 high.
    internal static void Letter(Canvas canvas, string text, int middle, int y)
    {
        const int step = 22;
        int x = middle - TowerPost.Length * step / 2;
        for (int k = 0; k < TowerPost.Length; k++)
        {
            int left = x + k * step;
            canvas.FillRect(left + 1, y, step - 2, 30, s_line);
            canvas.FillRect(left + 2, y + 1, step - 4, 28, s_field);
            if (k < text.Length)
            {
                var picture = Numbers.Words(text[k].ToString(), Numbers.Gold);
                canvas.DrawImage(picture, 0, left + 1, y + 5, 2);
            }
        }
    }
}
