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

    public void Answer(bool tower)
    {
        if (_answered)
        {
            return;
        }
        _answered = true;
        Close();
        Done?.Invoke(tower);
    }

    /// Text in the game's own letters, in the middle of x.
    protected static void Write(Canvas canvas, string text, int middle, int y, uint color, int size = 1)
    {
        var picture = Game.Graphics.Font.Picture(text, color);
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
            if (line != "" && Game.Graphics.Font.Picture(longer, color).Width > width)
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

/// A new file: the tower, or the normal adventure? Up is the tower, down is the ground.
internal sealed class NewFilePage(string name, string reason, bool tell) : FilePage
{
    private const uint White = 0xFFF8F8F8, Gold = 0xFF58D0F8, Grey = 0xFFB0A8A0;

    private bool _tower = true, _telling;

    /// The words about a profile of its own were read.
    public Action Told { get; init; }

    public override bool RunsGame => true;   // (the file select's music goes on)

    public override void Update(ScreenInput input)
    {
        if (input.Frame < 15)
        {
            return;   // (the button that ended the name)
        }
        if (input.IsPressed(Buttons.B))
        {
            if (_telling)
            {
                _telling = false;
                return;
            }
            Answer(false);
        }
        else if (input.IsPressed(Buttons.Up | Buttons.Down) && !_telling)
        {
            _tower = !_tower;
            Game.Sound.PlayEffect((SoundEffect)0x220);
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
                }
                Game.Sound.PlayEffect(SoundEffect.SwordShine);
                Answer(_tower);
            }
        }
    }

    public override void OnClose() => Answer(false);

    public override void Draw(Canvas canvas)
    {
        int middle = canvas.Width / 2;
        canvas.FillRect(0, 0, canvas.Width, canvas.Height, new Color(10, 16, 44));
        if (_telling)
        {
            Write(canvas, "One thing first", middle, 24, Gold);
            WriteLines(canvas, "There is an adventure in this profile already. Mods and save states are shared by all its files. The tower is best played in a profile of its own: in the launcher, press Install at Hyrule Below and choose A new profile.", middle, 52, 236, White);
            Write(canvas, "A: climb here anyway", middle, canvas.Height - 52, Gold);
            Write(canvas, "B: back", middle, canvas.Height - 32, Grey);
            return;
        }
        Write(canvas, name + ", where to?", middle, 14, White);
        Choice(canvas, middle, 44, "Hyrule Below", reason == null ? "Climb the tower" : null, _tower);
        if (reason != null)
        {
            WriteLines(canvas, reason, middle, 80, 236, _tower ? White : Grey);
        }
        Choice(canvas, middle, canvas.Height - 92, "A Link to the Past", "The normal adventure", !_tower);
    }

    private static void Choice(Canvas canvas, int middle, int y, string title, string words, bool chosen)
    {
        canvas.FillRect(middle - 126, y - 6, 252, 66, chosen ? new Color(40, 56, 120) : new Color(16, 24, 60));
        Write(canvas, title, middle, y, chosen ? Gold : Grey, 2);
        if (words != null)
        {
            Write(canvas, words, middle, y + 36, chosen ? White : Grey);
        }
    }
}
