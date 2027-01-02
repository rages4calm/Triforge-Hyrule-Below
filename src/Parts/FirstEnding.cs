using Triforge.Api;

namespace HyruleBelow;

/// Floor 50 is won: the view, a few names and this climb's numbers, then Agahnim's last spell runs out over the land and
/// makes it the Dark World. It stays that up to floor 60; on floor 61 the light comes back. Outside asks here how much of
/// the other world is to be seen (World) and how much of the evening (Evening).
internal sealed class FirstEnding : Part
{
    public override bool OnlyInHundred => true;

    // the climb's notes
    private const string Told = "ending.credits", Cast = "ending.spell", Light = "ending.light";

    public const int First = 50, Last = 60;                                   // the floors that may see the Dark World

    // frames
    private const int Out = 110, Home = 84, Ripple = 230, Still = 80, Softly = 150, Fade = 24;
    private const float Speed = .42f;                                         // how fast the lines go up

    private const int Down = 412;                                             // the camera's place: the platform's edge is at the picture's top
    private const uint White = 0xffffffff, Gold = 0xff60d0f8, Pale = 0xffe8d8c8;

    private enum Act { None, Goes, Rolls, Turns, Returns }

    private sealed class Line { public uint[] Px; public int W, H, X; public float Y; }

    private readonly List<Line> _lines = new();
    private Act _act;
    private int _age, _calm, _light, _aside;                                  // _aside: in a wide picture the tower stands to the left, the lines to the right of it
    private int _middle;                                                      // of the lines, on the screen
    private bool _late;                                                       // the spell was cast before: only the lines
    private float _from, _world, _evening, _long, _seen;
    private (int X, int Y) _camera;                                           // the game's own, from before (room pixels)
    private (int X, int Y) _next;                                             // where the camera will be in the next frame (the world's pixels)
    private readonly List<(ActorPicture Look, int X, int Y)> _links = new();   // the Links as they stood there, room pixels
    private readonly List<Sprite> _along = new();
    private IDisposable _listening;

    /// The scene has the picture for itself: nobody else opens anything.
    public bool IsShown => _act != Act.None;

    /// How much of the land is the Dark World (0 to 1), and how much it is the evening of floor 50.
    public float World => _world;
    public float Evening => _evening;

    private bool Has(string note) => Tower.Climb.Notes.ContainsKey(note);

    // over this height the land is the light one again, once he has been on floor 61
    private float Aim(float height) => Has(Cast) && height > First - .5f && (height < Last + .5f || !Has(Light)) ? 1 : 0;

    public override void Begin(bool resumed)
    {
        (_act, _age, _calm, _light) = (Act.None, 0, 0, 0);
        _world = Aim(Tower.Climb.Floor);
        _evening = Tower.Climb.Floor == First && !Has(Cast) ? 1 : 0;
        _listening = Crew.Listen(Read);
    }

    public override void End()
    {
        _listening?.Dispose();
        _listening = null;
        if (IsShown)
        {
            Free();
        }
        _world = _evening = 0;
    }

    private void Free()
    {
        _act = Act.None;
        _lines.Clear();
        Show();
        Company.OnePicture(false);
        Opening.ShowHud(true);
    }

    private void Read(InputArgs input, Buttons pressed, int who)
    {
        if (IsShown)
        {
            input.Held = Buttons.None;
        }
    }

    public override void Arrive(Floor floor, Way way)
    {
        _calm = 0;
        if (BossRush.Is)
        {
            return;   // (it belongs to those who climb)
        }
        if (floor.Number > Last && Has(Cast) && !Has(Light))
        {
            Tower.Climb.Notes[Light] = 1;
            _light = Softly;
            Game.Sound.PlayEffect(SoundEffect.Warp);
        }
        else if (floor.Number is > First and <= Last && !Has(Cast))
        {
            // he went by without looking at the view: the spell finds him here
            Tower.Climb.Notes[Cast] = 1;
            _light = Ripple;
            Game.Sound.PlayEffect(SoundEffect.AgahnimSpell);
            Game.Sound.PlayEffect(SoundEffect.Quake);
            Tower.Announce(Sorry(floor));
        }
    }

    private static string Sorry(Floor floor) => $"Floor {floor.Number} of 100. The view has changed. Sorry.";

    // ---- when it begins

    public override void Frame(Floor floor)
    {
        if (IsShown)
        {
            Plays(floor);
            return;
        }
        if (BossRush.Is || floor.Number != First || !floor.Record.Open || Has(Told) || Tower.Part<Gifts>().IsOffering || Tower.Part<Prizes>().IsBusy || Tower.Part<Garden>().IsBusy
            || !floor.Record.Notes.ContainsKey(Gifts.Chosen) || floor.Platform is { Grown: false, Growing: < 200 } || Game.Link.State != LinkState.Ground)
        {
            _calm = 0;
            return;
        }
        // (a tree waits for him to step aside: the garden may never be quite complete)
        // he walks up to the edge, or has looked round long enough, or is about to leave
        _calm++;
        bool edge = Crew.Is(f => f.LinkAt is var (x, y) && y > 208 && (x < 122 || x > 374 || y > 412), floor);
        bool leaves = Crew.Is(f => f.LinkAt is var (x, y) && f.Storey.Up is var (ux, uy) && Math.Abs(x - ux * 8 - 8) < 30 && Math.Abs(y - uy * 8) < 40, floor);
        if (_calm > 70 && edge || _calm > 780 || _calm > 20 && leaves)
        {
            Start(floor);
        }
    }

    /// The scene from its beginning.
    public void Start(Floor floor)
    {
        Tower.Say($"the first ending begins, frame {Tower.Frame}");
        (_act, _age) = (Act.Goes, 0);
        _late = Has(Cast);
        _camera = (Game.Camera.X - floor.ToWorldX(0), Game.Camera.Y - floor.ToWorldY(0));
        _next = (Game.Camera.X, Game.Camera.Y);
        _aside = Math.Min(72, Game.Graphics.View.Current.Sides * 6 / 7);
        Opening.ShowHud(false);
        Company.OnePicture(Crew.IsMany);
        Hide(floor);
        Write();
    }

    // ---- the scene

    private void Plays(Floor floor)
    {
        _age++;
        int shake = 0;
        switch (_act)
        {
            case Act.Goes:
                Look(Scene.Smooth(_age / (float)Out));
                if (_age >= Out)
                {
                    Next(Act.Rolls);
                    _seen = 1;
                }
                break;
            case Act.Rolls:
                Look(1);
                Roll(_age * Speed);
                if (_age * Speed > _long || _age > 30 && Tower.PressedByAny != Buttons.None)
                {
                    _from = _age;
                    Next(Act.Turns);
                    Tower.Climb.Notes[Told] = 1;
                    Tower.Climb.Notes[Cast] = 1;
                    Tower.SaveSoon();
                    if (_late)
                    {
                        break;
                    }
                    Tower.Part<Tunes>().Instead = MusicTrack.DarkWorldDungeon;       // (the old one fades out while the ground shakes)
                    Game.Sound.PlayEffect(SoundEffect.AgahnimSpell);
                }
                break;
            case Act.Turns:
                if (_age < Fade)
                {
                    _seen = 1 - _age / (float)Fade;                            // (skipped: what is still there fades)
                    Roll((_from + _age) * Speed);
                }
                if (_late)
                {
                    Look(1);
                    if (_age >= Fade)
                    {
                        Next(Act.Returns);
                    }
                    break;
                }
                if (_age is 14 or 90 or 160)
                {
                    Game.Sound.PlayEffect(SoundEffect.Quake);
                }
                _world = Math.Clamp((_age - 20) / (float)Ripple, 0, 1);
                shake = _age is > 14 and < 200 && _age / 3 % 2 == 0 ? 1 : 0;
                Look(1);
                if (_age == Ripple - 20)
                {
                    Tower.Announce(Sorry(floor));
                }
                if (_age >= Ripple + Still)
                {
                    Next(Act.Returns);
                }
                break;
            case Act.Returns:
                Look(1 - Scene.Smooth(_age / (float)Home));
                if (_age >= Home)
                {
                    Free();
                    Machine.SetCamera(floor.ToWorldX(_camera.X), floor.ToWorldY(_camera.Y));
                    return;
                }
                break;
        }

        _next = _act switch
        {
            Act.Goes => At(Scene.Smooth((_age + 1) / (float)Out)),
            Act.Returns => At(1 - Scene.Smooth((_age + 1) / (float)Home)),
            _ => At(1),
        };
        if (_act == Act.Returns && _age == Home - 1)
        {
            Show();   // (seen from the next frame on)
        }

        (int X, int Y) At(float t) => (floor.ToWorldX((int)MathF.Round(_camera.X + (128 + _aside - _camera.X) * t)), floor.ToWorldY((int)MathF.Round(_camera.Y + (Down - _camera.Y) * t)));

        void Look(float t)
        {
            var (cx, cy) = At(t);
            Machine.SetCamera(cx, cy + shake);
            Machine.OpenBelow(floor, cy - floor.ToWorldY(0));
            // (under the room's lower end the game's own picture of it would begin again at its top: all of it is ours)
            Game.Graphics.HideGameLayers(true, true);
            Tower.Scene.ShiftAgain();
            Tower.Scene.Stand(floor);
            Tower.View.Moving = true;
            foreach (var (picture, x, y) in _links)
            {
                Tower.View.Things.Add(new(picture.Image.GetPixels(), picture.Image.Width, picture.Image.Height, x + picture.OffsetX, y + picture.OffsetY, 0, 1, 0, 0));
            }
        }
    }

    // a soft shade behind the lines, darkest in the middle: narrower and narrower ones on each other
    private const int Shade = 250;
    private static readonly (uint[] Px, int W, int X)[] s_shade = Enumerable.Range(0, 7).Select(k => (Enumerable.Repeat(0xff201018, (212 - k * 16) * Shade).ToArray(), 212 - k * 16, -106 + k * 8)).ToArray();

    // The game draws its sprites for its own camera, which follows Link again in every frame: they are told where ours will be.
    private sealed class Along(FirstEnding scene) : ILook
    {
        public void Draw(Actor actor, int priority)
        {
            var (cx, cy) = (Game.Camera.X, Game.Camera.Y);
            if (actor is Sprite { ModType: { } type } sprite)
            {
                // (one of a mod's draws himself: for him the camera is there already)
                Machine.SetCamera(scene._next.X, scene._next.Y);
                type.Draw(sprite);
                Machine.SetCamera(cx, cy);
                return;
            }
            int right = cx - scene._next.X, down = cy - scene._next.Y;
            Game.Graphics.DrawGamePicture(piece => piece.X + right is > -200 and < 456 && piece.Y + down is > -24 and < 248 ? piece with { X = piece.X + right, Y = piece.Y + down } : null);
        }
    }

    // Link cannot be told that: he is hidden, and his picture stands where he stood
    private void Hide(Floor floor)
    {
        _links.Clear();
        Crew.Each(_ =>
        {
            if (LinkPicture.Now(false) is { } look)
            {
                _links.Add((look, floor.LinkAt.X, floor.LinkAt.Y));
            }
            Game.Memory.link_visibility_status = 12;
        });
        foreach (var sprite in Game.Actors.Sprites.Where(s => s.Exists && s.Look == null))
        {
            sprite.Look = new Along(this);
            _along.Add(sprite);
        }
    }

    private void Show()
    {
        Crew.Each(_ => Game.Memory.link_visibility_status = 0);
        foreach (var sprite in _along.Where(s => s.Look is Along))
        {
            sprite.Look = null;
        }
        _along.Clear();
    }

    private void Next(Act act) => (_act, _age) = (act, 0);

    // the lines come up out of the land and fade before they reach the platform
    private void Roll(float up)
    {
        var view = Tower.View;
        int low = 226, high = _aside > 40 ? 10 : 66;                          // on the screen (in a narrow one under the platform)
        float dark = _seen * Math.Min(1, up / 70);
        foreach (var (px, w, x) in s_shade)
        {
            view.Things.Add(new(px, w, Shade, view.CamX - 128 + _middle + x, view.CamY - 124, 0, 1, 0, 0) { Seen = (int)(17 * dark) });
        }
        foreach (var line in _lines)
        {
            float y = low + line.Y - up;
            float seen = Math.Min(Math.Clamp((low - 8 - y) / 26, 0, 1), Math.Clamp((y - high) / 26, 0, 1)) * _seen;
            if (seen > 0)
            {
                view.Things.Add(new(line.Px, line.W, line.H, view.CamX - 128 + line.X, view.CamY - 112 + MathF.Round(y), 0, 1, 0, 0) { Seen = (int)(256 * seen) });
            }
        }
    }

    // ---- what is written

    private void Write()
    {
        _lines.Clear();
        _middle = 128 + (_aside > 40 ? _aside + 34 : 0);
        var climb = Tower.Climb;
        float y = 0;
        Middle("Hyrule Below", Gold, 2, 38);
        Middle("a tower of one hundred floors", Pale, 1, 44);
        Middle("made by", Pale, 1, 17);
        Middle("Crono", White, 1, 44);
        Middle("Thanks to", Pale, 1, 17);
        Middle("Lejiww", White, 1, 17);
        Middle("who made Triforge", Pale, 1, 28);
        Middle("Beardmo", White, 1, 17);
        Middle("for the open floors", Pale, 1, 52);
        Middle("Your climb so far", Gold, 1, 26);
        long seconds = climb.Frames / 60;
        Row("Time", $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}");
        Row("Falls", climb.Falls.ToString());
        Row("Foes beaten", climb.Foes.ToString());
        Row("Level", climb.Level.ToString());
        if (Modes.Of(climb) == Mode.Puzzles)
        {
            Row("Riddles solved", $"{Riddles.SolvedIn(climb)}");
        }
        y += 34;
        Middle("Fifty floors up.", White, 1, 17);
        Middle("Fifty to go.", White, 1, 0);
        _long = y + 170;

        void Add(string text, uint color, int size, Func<int, int> left)
        {
            var picture = Letters.Picture(text, color);
            picture = size > 1 ? Pixels.Bigger(picture, size) : picture;
            _lines.Add(new Line { Px = picture.GetPixels(), W = picture.Width, H = picture.Height, X = left(picture.Width), Y = y });
        }
        void Middle(string text, uint color, int size, int down)
        {
            Add(text, color, size, w => _middle - w / 2);
            y += down;
        }
        void Row(string name, string value)
        {
            Add(name, Pale, 1, _ => _middle - 68);
            Add(value, White, 1, w => _middle + 68 - w);
            y += 19;
        }
    }

    // ---- the land

    public override void Always()
    {
        float height = Tower.Height, evening = !Has(Cast) && height > First - .5f && height < First + .5f ? 1 : 0;
        _evening += Math.Clamp(evening - _evening, -1 / 240f, 1 / 90f);
        if (IsShown)
        {
            return;
        }
        // on the way up from floor 60 it stays dark until he is there
        float aim = Tower.Trip != null && height > Last && height < Last + 1 && Has(Light) && _world > .99f ? 1 : Aim(height);
        float step = _light > 0 ? 1f / (Has(Light) && height > Last ? Softly : Ripple) : 1 / 50f;
        _light = Math.Max(0, _light - 1);
        _world += Math.Clamp(aim - _world, -step, step);
    }
}
