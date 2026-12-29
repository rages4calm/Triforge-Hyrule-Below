using Triforge.Api;
using Color = Microsoft.Xna.Framework.Color;

namespace HyruleBelow;

/// Which music plays where: first all places with what they have, then for one of them all there is to choose from. What is
/// chosen is heard at once.
internal sealed class SoundtrackPage : ModScreen
{
    private const uint White = 0xFFF8F8F8, Gold = 0xFF58D0F8, Grey = 0xFFB8A898, Green = 0xFF60D868;
    private const int Rows = 11, Step = 14, Wide = 248;

    private readonly List<Soundtrack.Source> _sources;
    private Soundtrack.Place _place;     // null: all of them are shown
    private int _row, _source, _track;
    private string _says = "";
    private bool _isSpoilt;              // a tune of the game was tried out: the chip has to be told again what it played

    /// What the options show first. (It keeps the sound: without that the game's own tunes could not be heard in here.)
    public static ModMenu Menu()
    {
        var files = Soundtrack.Files();
        string found = files.Count == 0 ? "Nothing in there yet." : "Found: " + string.Join(", ", files.Select(source => $"{source.Name} ({source.Tracks.Count})")) + ".";
        return new ModMenu("Tower soundtrack", "Which music plays where") { KeepsSound = true }
            .Screen("Choose the music", () => Game.Ui.Screens.Open(new SoundtrackPage()), "Every ten floors, the gardens, the captains, the bosses, the roof. All of it can be heard right here.")
            .Button("Shuffle", () => Done(Soundtrack.Shuffle), "Deals out everything there is. It stays like that until you shuffle again. With five or more files of your own, only those.")
            .Button("All as it comes", () => Done(Soundtrack.AllAsTheyCome), "The tower's own order again.")
            .Slider("Your files' volume", 10, 100, () => Soundtrack.Volume, Soundtrack.SetVolume, 10, "If your own files drown out the swords. It counts in the tower, from the next piece on.", percent => percent + " %")
            .Header("Your own music")
            .Text("Any music you have, from any game: .pcm (MSU-1 packs), .ogg, .mp3 or .wav. Put it here, one folder for each pack:")
            .Text(Soundtrack.Home)
            .Text(found);
    }

    private static void Done(Action what)
    {
        what();
        Game.Sound.PlayEffect(SoundEffect.Secret);
        if (Tower.Now.Climbing)
        {
            Tower.Now.Part<Tunes>().Anew();
        }
    }

    public SoundtrackPage()
    {
        if (Tower.Now.Climbing)
        {
            Tunes.SeePack();
        }
        Soundtrack.LookAgain();
        _sources = Soundtrack.Sources();
    }

    public override void Update(ScreenInput input)
    {
        if (input.Frame <= 1)
        {
            return;
        }
        int step = (input.IsRepeated(Buttons.Down) ? 1 : 0) - (input.IsRepeated(Buttons.Up) ? 1 : 0) + (input.IsRepeated(Buttons.R) ? Rows - 1 : 0) - (input.IsRepeated(Buttons.L) ? Rows - 1 : 0);
        if (_place == null)
        {
            Move(ref _row, step, Soundtrack.Places.Count);
            if (input.IsPressed(Buttons.B | Buttons.Start | Buttons.Select))
            {
                Game.Sound.PlayEffect(SoundEffect.MenuCursor);
                Close();
            }
            else if (input.IsPressed(Buttons.A))
            {
                Open(Soundtrack.Places[_row]);
            }
            else if (input.IsPressed(Buttons.X | Buttons.Y))
            {
                Try(Soundtrack.For(Soundtrack.Places[_row].Id));
            }
            return;
        }
        Move(ref _track, step, Count);
        int turn = (input.IsRepeated(Buttons.Right) ? 1 : 0) - (input.IsRepeated(Buttons.Left) ? 1 : 0);
        if (turn != 0)
        {
            _source = (_source + turn + _sources.Count) % _sources.Count;
            _track = 0;
            _says = "";
            Find();
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        if (input.IsPressed(Buttons.B | Buttons.Start | Buttons.Select))
        {
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
            Game.Sound.StopPreview();
            (_place, _says) = (null, "");
        }
        else if (input.IsPressed(Buttons.A | Buttons.X | Buttons.Y))
        {
            string choice = At(_track).Choice;
            if (Try(choice))
            {
                Soundtrack.Choose(_place.Id, choice);
            }
        }
    }

    private void Move(ref int at, int step, int count)
    {
        if (step == 0)
        {
            return;
        }
        // (one by one it goes round, page by page it stops at the ends)
        at = Math.Abs(step) == 1 ? (at + step + count) % count : Math.Clamp(at + step, 0, count - 1);
        _says = "";
        Game.Sound.PlayEffect(SoundEffect.MenuCursor);
    }

    private int Count => _sources[_source].Tracks.Count + 1;

    // the first line of every list is "As it comes"
    private Soundtrack.Track At(int k) => k == 0 ? new("", "As it comes") : _sources[_source].Tracks[k - 1];

    private void Open(Soundtrack.Place place)
    {
        Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        (_place, _track, _says) = (place, 0, "");
        string now = Soundtrack.For(place.Id);
        int there = _sources.FindIndex(source => source.Tracks.Exists(track => track.Choice == now));
        _source = there >= 0 ? there : _source;
        Find();
    }

    private void Find() => _track = 1 + _sources[_source].Tracks.FindIndex(track => track.Choice == Soundtrack.For(_place.Id));

    // It is heard now. False: it cannot be, so nobody should have it.
    private bool Try(string choice)
    {
        Game.Sound.StopPreview();
        if (choice == "")
        {
            _says = "Whatever the place brings.";
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
            return true;
        }
        if (Soundtrack.TuneOf(choice) is { } tune)
        {
            Tunes.Hear(tune);
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);   // (the sound chip only listens while the game is paused when an effect is sent, too)
            (_isSpoilt, _says) = (true, "Playing: " + Soundtrack.TitleOf(choice));
            return true;
        }
        if (Soundtrack.RecordingOf(choice) is { } number)
        {
            if (Tunes.InThePack(number) is { } recording && Game.Sound.PreviewMusic(recording))
            {
                _says = "Playing: " + Soundtrack.TitleOf(choice);
                return true;
            }
            _says = "Kept. You will hear it in the tower.";
            return Game.Sound.HasRecording(number);
        }
        if (Soundtrack.PathOf(choice) is not { } path || !Game.Sound.PreviewMusic(path))
        {
            _says = "This file cannot be played.";
            Game.Sound.PlayEffect(SoundEffect.Error);
            return false;
        }
        _says = "Playing: " + Soundtrack.TitleOf(choice);
        return true;
    }

    public override void OnClose()
    {
        Game.Sound.StopPreview();
        if (Tower.Now.Climbing)
        {
            Tower.Now.Part<Tunes>().Anew();
        }
        else if (_isSpoilt && Game.Memory.music_unk1 is > 0 and < 0xf0 and var before)
        {
            Tunes.Hear((MusicTrack)before);
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
    }

    // ---- what is seen

    public override void Draw(Canvas canvas)
    {
        int left = canvas.Width / 2 - Wide / 2, top = (canvas.Height - 212) / 2, middle = canvas.Width / 2;
        canvas.FillRect(left - 4, top - 2, Wide + 8, 216, new Color(12, 14, 34));
        canvas.FillRect(left, top + 32, Wide, 1, new Color(104, 88, 72));
        canvas.FillRect(left, top + 192, Wide, 1, new Color(104, 88, 72));
        if (_place == null)
        {
            Middle(canvas, "Tower soundtrack", middle, top, Gold);
            Middle(canvas, Soundtrack.Places[_row].Looks, middle, top + 15, Grey);
            List(canvas, left, top + 35, Soundtrack.Places.Count, _row, k =>
            {
                string choice = Soundtrack.For(Soundtrack.Places[k].Id);
                return (Soundtrack.Places[k].Name, Soundtrack.TitleOf(choice), choice != "");
            });
            Middle(canvas, _says != "" ? _says : "A: change   Y: hear it   B: back", middle, top + 195, _says != "" ? Green : Grey);
            return;
        }
        Middle(canvas, $"{_place.Name}: {Soundtrack.TitleOf(Soundtrack.For(_place.Id))}", middle, top, Gold);
        Middle(canvas, $"<  {_sources[_source].Name}  >", middle, top + 15, White);
        List(canvas, left, top + 35, Count, _track, k => (At(k).Title, At(k).Choice == Soundtrack.For(_place.Id) ? "chosen" : "", true));
        Middle(canvas, _says != "" ? _says : "A: take it   Left, Right: more", middle, top + 195, _says != "" ? Green : Grey);
    }

    private static void List(Canvas canvas, int left, int top, int count, int at, Func<int, (string Name, string Value, bool Bright)> line)
    {
        int first = Math.Clamp(at - Rows / 2, 0, Math.Max(0, count - Rows));
        for (int k = first; k < Math.Min(count, first + Rows); k++)
        {
            int y = top + (k - first) * Step;
            var (name, value, bright) = line(k);
            if (k == at)
            {
                canvas.FillRect(left + 2, y + 1, Wide - 8, Step, new Color(88, 56, 40));
            }
            int room = Wide - 24;
            if (value != "")
            {
                var right = Cut(value, 132, k == at ? Gold : bright ? Green : Grey);
                canvas.DrawImage(right, 0, left + Wide - 12 - right.Width, y);
                room -= right.Width + 6;
            }
            canvas.DrawImage(Cut(name, room, k == at ? Gold : White), 0, left + 8, y);
        }
        if (count > Rows)
        {
            int all = Rows * Step, bar = Math.Max(8, all * Rows / count);
            canvas.FillRect(left + Wide - 4, top + (all - bar) * first / (count - Rows), 2, bar, new Color(232, 184, 72));
        }
    }

    private static void Middle(Canvas canvas, string text, int middle, int y, uint color)
    {
        var picture = Cut(text, Wide - 8, color);
        canvas.DrawImage(picture, 0, middle - picture.Width / 2, y);
    }

    private static readonly Dictionary<(string, int, uint), ModImage> s_cut = new();

    // a file's name can be as long as it likes, and in any letters
    private static ModImage Cut(string text, int room, uint color)
    {
        if (s_cut.TryGetValue((text, room, color), out var known))
        {
            return known;
        }
        string plain = string.Concat(text.Select(c => c is >= ' ' and <= '~' ? c : '?')), shown = plain;
        var picture = Letters.Picture(shown, color);
        for (int n = plain.Length - 1; picture.Width > room && n > 0; n--)
        {
            picture = Letters.Picture(shown = plain[..n].TrimEnd() + "...", color);
        }
        if (s_cut.Count > 500)
        {
            s_cut.Clear();
        }
        return s_cut[(text, room, color)] = picture;
    }
}
