using Triforge.Api;

namespace HyruleBelow;

// The page at the end of such a climb: what it took, and one to five stars for whoever built it.
internal sealed partial class GuestTower
{
    private const int Width = 232, Height = 160;
    private const uint Pale = 0xffd0b8a8, Dim = 0xff9c8478;
    private const string Stars = "blue.stars";

    private ModImage _page;
    private int _age, _at, _stars;

    // (what the post office said is no part of the climb)
    private static string s_post;
    private static bool s_sent;

    public bool IsShowing => _page != null;

    // it came by seven letters: somebody waits for a word
    private static bool CanTell => Tower.Climb.BlueId != null && TowerPost.IsThere;

    private static readonly string[] s_words = ["Fell off. Twice.", "The holes were nice.", "It stood up.", "Would fall again.", "Moving in."];

    private void ShowPage()
    {
        _page = MakePage();
        (_age, _at, _stars) = (0, 0, Tower.Climb.Notes.GetValueOrDefault(Stars, 3));
        s_post = null;
        Game.Actors.AreHeld = true;
        Game.Sound.PlayEffect(SoundEffect.MapOpen);
    }

    private void ClosePage()
    {
        if (_page != null || _hoist > 0)
        {
            Game.Actors.AreHeld = false;
        }
        _page = null;
    }

    // 0: the stars; then the lines below them
    private static string[] Lines => CanTell ? [s_sent ? "The review is sent" : "Send the review", "Stay up here", "Once more"] : ["Stay up here", "Once more"];

    private void ThePage()
    {
        if (_page == null)
        {
            return;
        }
        if (!Game.Replay.IsPlaying)
        {
            TowerPost.Take();
        }
        var lines = Lines;
        // (whoever still strikes at the air has not chosen anything)
        if (++_age > 30 && Keys(lines))
        {
            return;
        }
        float t = 1 - Math.Min(1, _age / 12f);
        int x = 128 - Width / 2 + Machine.CameraShift(), y = 54 + (int)(190 * t * t * t);
        Game.Graphics.DrawScreenInFront(_page, x, y);
        for (int k = 0; k < 5; k++)
        {
            Game.Graphics.DrawScreenInFront(k < _stars ? HouseArt.StarOn : HouseArt.StarOff, x + 22 + k * 20, y + 67);
        }
        string word = s_words[_stars - 1];
        Put(word, 22, 84, _at == 0 ? Numbers.Gold : Numbers.White);
        if (_at == 0)
        {
            Put("<", 11, 71, Numbers.Gold);
            Put(">", 122, 71, Numbers.Gold);
        }
        for (int k = 0; k < lines.Length; k++)
        {
            Put((k + 1 == _at ? "> " : "  ") + lines[k], 6, 101 + k * 12, k + 1 == _at ? Numbers.Gold : Pale);
        }
        string small = CanTell ? s_post ?? (TowerPost.IsBusy ? "On its way..." : _at == 1 && !s_sent ? "Goes to carl-prewitt.com" : null) : null;
        if (small != null)
        {
            Put(small, 10, Height - 17, Dim);
        }
        void Put(string text, int dx, int dy, uint color) => Game.Graphics.DrawScreenInFront(Numbers.Words(text, color), x + dx, y + dy);
    }

    private bool Keys(string[] lines)
    {
        var pressed = Tower.Pressed;
        int step = (pressed & Buttons.Down) != 0 ? 1 : (pressed & Buttons.Up) != 0 ? -1 : 0, side = (pressed & Buttons.Right) != 0 ? 1 : (pressed & Buttons.Left) != 0 ? -1 : 0;
        if (step != 0)
        {
            _at = (_at + step + lines.Length + 1) % (lines.Length + 1);
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        if (side != 0 && _at == 0)
        {
            int stars = Math.Clamp(_stars + side, 1, 5);
            s_sent &= stars == _stars;   // (he thinks otherwise now: the next one takes the place of the last)
            _stars = stars;
            Tower.Climb.Notes[Stars] = _stars;
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        if ((pressed & Buttons.B) != 0)
        {
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
            ClosePage();
            return true;
        }
        if ((pressed & (Buttons.A | Buttons.Start)) == 0)
        {
            return false;
        }
        if (_at == 0)
        {
            _at = 1;
            Tower.Climb.Notes[Stars] = _stars;
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
            return false;
        }
        int chosen = _at - (CanTell ? 1 : 0);   // 0: the review, 1: stay, 2: once more
        if (chosen == 0)
        {
            Tell();
            return false;
        }
        Game.Sound.PlayEffect(chosen == 2 ? SoundEffect.SwordShine : SoundEffect.MenuCursor);
        ClosePage();
        if (chosen == 2)
        {
            Again();
        }
        return true;
    }

    private void Tell()
    {
        Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        if (s_sent || TowerPost.IsBusy || Game.Replay.IsPlaying)
        {
            return;
        }
        var climb = Tower.Climb;
        s_post = null;
        TowerPost.Tell(climb.BlueId, Tower.Blue.Floors.Count, climb.Falls, _stars, true, (word, why) =>
        {
            s_sent = why == null;
            s_post = why ?? (word is { Climbs: > 1 } all ? $"{all.Climbs} reviews, {all.Stars / 10}.{all.Stars % 10} stars." : "The first review. Brave.");
        });
    }

    // the same file, the same tower, from the lawn
    private static void Again()
    {
        var old = Tower.Climb;
        var fresh = new Climb { Name = old.Name, Seed = old.Seed, Blue = old.Blue, BlueId = old.BlueId };
        Modes.Set(fresh, Modes.Of(old));
        Tower.Say("GUEST: once more");
        s_sent = false;
        if (Tower.Part<Files>().Renew(fresh))
        {
            return;
        }
        var block = Block.OfGame();   // (a climb without a game file: only the tests have one)
        Block.EmptyHands(block);
        Block.ToGame(block);
        Tower.Begin(fresh, false);
    }

    private static ModImage MakePage()
    {
        var climb = Tower.Climb;
        var px = Pixels.Plate(Width, Height, 0xff30140c);
        Lay(ModeArt.Picture(Mode.Guest), 27, 7);
        Text("The top", 42, 8, Numbers.Gold);
        string time = BossRush.Clock(climb.Notes.GetValueOrDefault(Time));
        Right(time, 8, Numbers.White);
        Rule(20);
        Text(Short(Tower.Blue.Name), 10, 25, Numbers.White);
        Text("by " + Short(Tower.Blue.Author), 10, 37, Pale);
        string lost = climb.Losses == 0 ? "never lost" : $"lost {climb.Losses}";
        Text($"{climb.Falls} falls, {lost}", 10, 49, Pale);
        Rule(61);
        return new ModImage(Width, Height, px);

        void Lay(ModImage picture, int x, int y) => Pixels.Lay(px, Width, picture, x, y);
        void Text(string text, int x, int y, uint color) => Lay(Numbers.Words(text, color), x, y);
        void Right(string text, int y, uint color)
        {
            var words = Numbers.Words(text, color);
            Lay(words, Width - 10 - words.Width, y);
        }
        void Rule(int y)
        {
            for (int x = 8; x < Width - 8; x++)
            {
                px[y * Width + x] = Pixels.RimDark;
            }
        }
    }

    private static string Short(string text) => text.Length <= 25 ? text : text[..23] + "..";
}
