using Triforge.Api;
using Color = Microsoft.Xna.Framework.Color;

namespace HyruleBelow;

/// A friend's tower on a new file's page: seven letters with the pad or the keyboard, or whatever he copied elsewhere. Then who
/// built it, what others said of it, and the tower itself behind the words.
internal sealed partial class NewFilePage
{
    private const uint Red = 0xFF6878F8, Green = 0xFF80E890;

    private readonly LetterPad _letters = new(TowerPost.Letters, 10, TowerPost.Length);
    private bool _asks;
    private string _askSays;
    private uint _askColor;
    private TowerPost.Word? _word;
    private (int X, int Y) _lettersAt;

    /// The tower he wants to climb, once it was found; null: none yet.
    public Blueprint Friend { get; private set; }

    /// Its seven letters; null: it came as a whole, from the clipboard.
    public string FriendId { get; private set; }

    public override bool ShowsPointer => _asks;
    public override bool TakesKeyboard => _asks && Friend == null;

    private void Ask()
    {
        (_asks, _askSays) = (true, null);
        Game.Sound.PlayEffect(SoundEffect.MapOpen);
    }

    private void Hear(string text, uint color, SoundEffect sound)
    {
        (_askSays, _askColor) = (text, color);
        Game.Sound.PlayEffect(sound);
    }

    private void Asking(ScreenInput input)
    {
        TowerPost.Take();
        if (TowerPost.IsBusy)
        {
            return;
        }
        var pointer = Pointer.Read(input);
        if (Friend != null)
        {
            if (input.IsPressed(Buttons.B) || pointer.RightPressed)
            {
                (Friend, FriendId, _word, _view) = (null, null, null, _ofName);
                _letters.Clear();
                Game.Sound.PlayEffect(SoundEffect.Swish);
            }
            else if (input.IsPressed(Buttons.A | Buttons.Start) || pointer.LeftPressed)
            {
                Game.Sound.PlayEffect(SoundEffect.SwordShine);
                (_asks, _chosen) = (false, _frame);
                Answer(true);
            }
            return;
        }
        int over = pointer.IsThere ? _letters.Hit(pointer.X - _lettersAt.X, pointer.Y - _lettersAt.Y) : -1;
        if (over >= 0 && pointer.Moved)
        {
            _letters.Point(over);
        }
        if (over >= 0 && pointer.LeftPressed)
        {
            _letters.Write(TowerPost.Letters[over]);
            _askSays = null;
        }
        else if (input.IsPressed(Buttons.Y))
        {
            Paste();
        }
        else if (input.IsPressed(Buttons.Start))
        {
            Look();
        }
        else if (input.IsPressed(Buttons.B) && _letters.Text == "")
        {
            _asks = false;
            Game.Sound.PlayEffect(SoundEffect.Swish);
        }
        else if (_letters.Typed(pointer.Text, true) || _letters.Update(input))
        {
            _askSays = null;
        }
    }

    // seven letters, or the whole tower: whatever is there
    private void Paste()
    {
        string text = Game.Ui.ClipboardText;
        if (Blueprint.FindCode(text) != null)
        {
            Take(Blueprint.FromCode(text, out string why), why, null);
        }
        else if (TowerPost.Tidy(text) is { } seven)
        {
            _letters.Clear();
            foreach (char c in seven)
            {
                _letters.Write(c);
            }
            Hear("Seven letters. Start looks for them.", White, SoundEffect.Chime);
        }
        else
        {
            Hear("There is no tower in what you copied.", Red, SoundEffect.Error);
        }
    }

    private void Look()
    {
        if (!_letters.IsFull)
        {
            Hear($"{TowerPost.Length} letters. {TowerPost.Length - _letters.Text.Length} to go.", Red, SoundEffect.Error);
            return;
        }
        string id = _letters.Text;
        _askSays = null;
        TowerPost.Fetch(id, (found, why) =>
        {
            if (found == null)
            {
                Hear(why ?? "Nobody answered.", Red, SoundEffect.Error);
                return;
            }
            var tower = Blueprint.FromCode(found.Code, out string broken);
            if (tower != null)
            {
                // (the names as the post office gives them, not those inside the code)
                (tower.Name, tower.Author) = (Blueprint.Tidy(found.Name, "No name"), Blueprint.Tidy(found.Author, "Somebody"));
            }
            _word = found.Word;
            Take(tower, broken, id);
        });
    }

    private void Take(Blueprint tower, string why, string id)
    {
        if (GuestTower.WhyNot(tower, why, true) is { } no)
        {
            Hear(no, Red, SoundEffect.Error);
            return;
        }
        (tower.Name, tower.Author) = (Blueprint.Tidy(tower.Name, "No name"), Blueprint.Tidy(tower.Author, "Somebody"));
        (Friend, FriendId, _askSays) = (tower, id, null);
        try
        {
            _view = new FileView(tower);
        }
        catch (Exception e)
        {
            Tower.Say("no picture of a friend's tower: " + e.Message);
        }
        Game.Sound.PlayEffect(SoundEffect.Secret);
    }

    // ---- how it looks

    private static (int X, int Y, int W, int H) AskBox(int middle, int high, bool found) => found ? (middle - 124, 6, 248, 108) : (middle - 124, 14, 248, high - 28);

    private void DrawAsk(Canvas canvas, int middle, int high)
    {
        var box = AskBox(middle, high, Friend != null);
        Frame(canvas, box);
        if (Friend is { } tower)
        {
            string title = Letters.CanWrite(tower.Name) ? tower.Name : "A friend's tower";
            int size = Letters.Picture(title, Gold).Width * 2 <= box.W - 8 ? 2 : 1;
            Write(canvas, title, middle, box.Y + 5 + (2 - size) * 8, Gold, size);
            int foes = tower.Floors.Sum(f => f.Things.Count(t => t.What is Thing.Foe or Thing.Captain or Thing.Boss));
            Write(canvas, Letters.CanWrite(tower.Author) ? "Built by " + tower.Author : "Built by somebody", middle, box.Y + 39, White);
            Write(canvas, $"{tower.Floors.Count} {(tower.Floors.Count == 1 ? "floor" : "floors")}, {foes} on the staff.", middle, box.Y + 54, White);
            if (_word is { Climbs: > 0 } word)
            {
                for (int k = 0; k < 5; k++)
                {
                    canvas.DrawImage(k * 10 + 5 <= word.Stars ? HouseArt.StarOn : HouseArt.StarOff, 0, middle - 48 + k * 20, box.Y + 72);
                }
                Write(canvas, $"{word.Climbs} climbed it, {word.Won} got to the flag, {word.Falls} {(word.Falls == 1 ? "fall" : "falls")}.", middle, box.Y + 88, White);
            }
            else
            {
                Write(canvas, _word == null ? "Nobody can say what it is like." : "Nobody has said anything about it yet.", middle, box.Y + 78, Grey);
            }
            Write(canvas, "A: climb it", middle, high - 42, Gold);
            Write(canvas, "B: another one", middle, high - 24, White);
            return;
        }
        Write(canvas, "A friend's tower", middle, box.Y + 4, Gold, 2);
        Write(canvas, "Seven letters, please.", middle, box.Y + 40, White);
        BuildScreen.Letter(canvas, _letters.Text, middle, box.Y + 60);
        _lettersAt = (middle - _letters.Width / 2, box.Y + 98);
        _letters.Draw(canvas, _lettersAt.X, _lettersAt.Y, Grey, White);
        int y = box.Y + 136;
        if (TowerPost.IsBusy)
        {
            Write(canvas, "Looking" + new string('.', _frame / 20 % 4), middle, y, White);
        }
        else if (_askSays != null)
        {
            WriteLines(canvas, _askSays, middle, y, 236, _askColor);
        }
        else
        {
            WriteLines(canvas, TowerPost.IsThere ? "Start: sends these letters to carl-prewitt.com and looks for the tower." : "There is no post office here. Pasting works.", middle, y, 236, Grey);
        }
        Write(canvas, "Y: paste letters, or a whole tower", middle, box.Y + box.H - 36, White);
        Write(canvas, _letters.Text == "" ? "B: back" : "B: one letter back", middle, box.Y + box.H - 20, Grey);
    }
}
