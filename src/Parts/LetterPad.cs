using Triforge.Api;

namespace HyruleBelow;

/// Writing with a controller: letters in rows, a cursor, A writes, B takes the last one back. For seven letters and for names.
/// Who has a keyboard may type (Typed).
internal sealed class LetterPad(string letters, int across, int most, string text = "")
{
    public const int Step = 16;

    private int _at;

    public string Text { get; private set; } = text;
    public bool IsFull => Text.Length >= most;
    public int Rows => (letters.Length + across - 1) / across;
    public int Width => across * Step;

    public void Clear() => Text = "";

    /// What happened: true when something was written or taken back.
    public bool Update(ScreenInput input)
    {
        int step = input.IsRepeated(Buttons.Right) ? 1 : input.IsRepeated(Buttons.Left) ? -1 : 0, row = input.IsRepeated(Buttons.Down) ? 1 : input.IsRepeated(Buttons.Up) ? -1 : 0;
        if (step != 0)
        {
            int first = _at / across * across, wide = Math.Min(across, letters.Length - first);
            _at = first + (_at - first + step + wide) % wide;
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        if (row != 0)
        {
            int to = (_at / across + row + Rows) % Rows * across + _at % across;
            _at = Math.Min(to, letters.Length - 1);
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        if (input.IsPressed(Buttons.A))
        {
            return Write(letters[_at]);
        }
        return input.IsRepeated(Buttons.B) && Back();
    }

    public bool Write(char c)
    {
        if (IsFull || !letters.Contains(c) || c == ' ' && Text.Length == 0)
        {
            Game.Sound.PlayEffect(SoundEffect.Error);
            return false;
        }
        Text += c;
        Game.Sound.PlayEffect(SoundEffect.TextLetter);
        return true;
    }

    public bool Back()
    {
        if (Text.Length == 0)
        {
            return false;
        }
        Text = Text[..^1];
        Game.Sound.PlayEffect(SoundEffect.Swish);
        return true;
    }

    /// From a keyboard: letters, and '\b' for one back. capitals: small ones count as large ones.
    public bool Typed(string typed, bool capitals)
    {
        bool any = false;
        foreach (char c in typed ?? "")
        {
            char letter = capitals ? char.ToUpperInvariant(c) : c;
            any |= letter == '\b' ? Back() : letters.Contains(letter) && Write(letter);
        }
        return any;
    }

    /// Which letter is at this place of the pad (pixels from its left upper corner); -1: none.
    public int Hit(int x, int y)
    {
        int k = y / Step * across + x / Step;
        return x >= 0 && y >= 0 && x < Width && y < Rows * Step && k < letters.Length ? k : -1;
    }

    public void Point(int at) => _at = at;

    public void Draw(Canvas canvas, int x, int y, uint color, uint lit)
    {
        for (int k = 0; k < letters.Length; k++)
        {
            int left = x + k % across * Step, top = y + k / across * Step;
            if (k == _at)
            {
                canvas.FillRect(left, top, Step, Step, Canvas.Gold);
                canvas.FillRect(left + 1, top + 1, Step - 2, Step - 2, new Microsoft.Xna.Framework.Color(32, 36, 72));
            }
            var picture = Letters.Picture(letters[k] == ' ' ? "_" : letters[k].ToString(), k == _at ? lit : color);
            canvas.DrawImage(picture, 0, left + (Step - picture.Width + 1) / 2, top);
        }
    }
}
