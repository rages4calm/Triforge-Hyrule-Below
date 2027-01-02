using Triforge.Api;

namespace HyruleBelow;

/// The gifts: he chooses one of three cards with small moving pictures. This file: the cards and the choosing (Offer).
/// GiftsList.cs: which gifts there are, when they are offered. GiftsEffects.cs: what they do. GiftsPictures.cs: their pictures.
internal sealed partial class Gifts : Part
{
    /// One gift as a card. Move: which of Link's own moves plays on it ("spin", "dash", "cut").
    public sealed record Card(string Id, string Title, string[] Lines, string Move, bool Double = false);

    private const int Width = 112, Height = 148;            // a card
    private const int StageWidth = 88, StageHeight = 66;    // the little stage on it
    private const uint Dark = 0xff100808;

    /// Link's own moves, one picture a frame, recorded while he makes them: nothing of the game is in the mod.
    public Dictionary<string, List<ActorPicture>> Moves { get; } = new();

    private readonly Dictionary<(int, bool, int), ModImage> _pictures = new();
    private Card[] _cards;
    private Action<Card> _taken;
    private uint[] _stage;
    private ModImage _veil;
    private int _age, _at, _chosen;
    private IDisposable _holding;

    public bool IsOffering => _cards != null;

    private bool _still;   // the button that took the card is still down: it does nothing else

    // Left and right choose a card and do not move Link; A takes one and does not lift, open or pull anything.
    private void Hold(InputArgs input, Buttons pressed, int who)
    {
        if (_cards != null)
        {
            _still = true;
            input.Held = Buttons.None;
        }
        else if (_still && IsFrom(who))
        {
            _still = (input.Held & (Buttons.A | Buttons.B)) != 0;
            input.Held &= ~(Buttons.A | Buttons.B);
        }
    }

    /// Three cards over the picture; everybody stands still until one is taken (left, right, A).
    public void Offer(Card[] cards, Action<Card> taken)
    {
        _cards = cards;
        _taken = taken;
        _pictures.Clear();
        (_age, _at, _chosen) = (0, 0, -1);
        With = Companions.NextAtTheCards();
        Crew.As(Crew.All[With], () => _stage = Stage(Tower.Here));
        _now = Crew.PictureOf(Crew.All[With]) ?? _now;
        Game.Actors.AreHeld = true;
    }

    public override void Begin(bool resumed)
    {
        Close();
        _still = false;
        _holding?.Dispose();
        _holding = Crew.Listen(Hold);   // (after the tower's own: Tower.Pressed has them)
        BeginEffects();
        _wait = 0;
    }

    public override void End()
    {
        Close();
        _holding?.Dispose();
        _holding = null;
        EndEffects();
        Moves.Clear();
    }

    private void Close()
    {
        if (_cards != null)
        {
            Game.Actors.AreHeld = false;
        }
        _cards = null;
        _pictures.Clear();
    }

    public override void Always()
    {
        DrawEffects();
        if (_cards == null)
        {
            return;
        }
        _age++;
        Choose();
        _veil ??= Veil();
        if (_age > 4)
        {
            Machine.InFront(_veil, -192, 0);
        }
        var head = Numbers.Words("CHOOSE A GIFT", Numbers.Gold);
        if (Crew.IsMany && With < Crew.Count)
        {
            // (the gift is everybody's; who chooses it, goes round)
            var who = Crew.All[With];
            var name = Numbers.Words(Crew.NameOf(who).ToUpperInvariant() + ",", Crew.ColorOf(who));
            int left = 128 - (name.Width + 4 + head.Width) / 2;
            Machine.InFront(name, left, 62 + Height + 4);
            Machine.InFront(head, left + name.Width + 4, 62 + Height + 4);
        }
        else
        {
            Machine.InFront(head, 128 - head.Width / 2, 62 + Height + 4);   // below the cards: above them are the rupees and other mods' clocks
        }
        for (int k = 0; k < _cards.Length; k++)
        {
            if (_chosen > 24 && k != _at)
            {
                continue;
            }
            float rise = 1 - Math.Clamp((_age - 6 - k * 7) / 16f, 0, 1);
            rise = rise * rise * rise;
            int x = 128 - Width / 2 + (k * 2 - _cards.Length + 1) * 62;
            int y = 62 + (int)(190 * rise) - (k == _at && rise == 0 ? 3 : 0);
            if (_chosen > 24)
            {
                x += (int)((128 - Width / 2 - x) * Math.Min(1, (_chosen - 24) / 14f));
            }
            bool flash = _chosen is >= 0 and < 24 && _chosen / 4 % 2 == 0 && k == _at;
            if (y < 230)
            {
                Machine.InFront(Picture(k, k == _at, _age / 2 % 60, flash), x, y);
            }
        }
        if (_chosen > 70)
        {
            var card = _cards[_at];
            Close();
            _taken?.Invoke(card);
        }
    }

    private void Choose()
    {
        if (_chosen >= 0)
        {
            _chosen++;
            return;
        }
        if (_age < 40)
        {
            return;   // (they are still coming up)
        }
        var pressed = Crew.IsMany ? Tower.PressedBy(With) : Tower.Pressed;
        int step = (pressed & Buttons.Right) != 0 ? 1 : (pressed & Buttons.Left) != 0 ? -1 : 0;
        if (step != 0)
        {
            _at = (_at + step + _cards.Length) % _cards.Length;
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        if ((pressed & Buttons.A) != 0)
        {
            _chosen = 0;
        }
    }

    // a piece of the floor he stands on, the nearest to him without a wall or a hole: the stage of the small pictures
    private static uint[] Stage(Floor floor)
    {
        const int tilesX = StageWidth / 8, tilesY = StageHeight / 8;
        var (lx, ly) = floor.LinkAt;
        (int X, int Y) best = (25, 25);
        int least = int.MaxValue;
        for (int ty = 2; ty < 62 - tilesY; ty++)
        {
            for (int tx = 2; tx < 62 - tilesX; tx++)
            {
                int far = Math.Abs(tx * 8 + 36 - lx) + Math.Abs(ty * 8 + 24 - ly);
                bool free = far < least;
                for (int i = 0; free && i < tilesX * tilesY; i++)
                {
                    free = floor.StandTile(tx + i % tilesX, ty + i / tilesX);
                }
                if (free)
                {
                    (least, best) = (far, (tx, ty));
                }
            }
        }
        var stage = new uint[StageWidth * StageHeight];
        for (int y = 0; y < StageHeight; y++)
        {
            Array.Copy(floor.Level.Px, (best.Y * 8 + y) * 512 + best.X * 8, stage, y * StageWidth, StageWidth);
        }
        return stage;
    }

    // every other pixel dark
    private static ModImage Veil()
    {
        const int w = 640, h = 240;
        var px = new uint[w * h];
        for (int i = 0; i < px.Length; i++)
        {
            if ((i % w + i / w & 1) == 0)
            {
                px[i] = 0xff180c08;
            }
        }
        return new ModImage(w, h, px);
    }

    private ModImage Picture(int k, bool on, int frame, bool flash)
    {
        if (!flash && _pictures.TryGetValue((k, on, frame), out var known))
        {
            return known;
        }
        var card = _cards[k];
        var px = Frame(on, flash);
        for (int y = 0; y < StageHeight; y++)
        {
            for (int x = 0; x < StageWidth; x++)
            {
                bool rim = x == 0 || y == 0 || x == StageWidth - 1 || y == StageHeight - 1;
                px[(y + 12) * Width + x + 12] = rim ? Dark : _stage[y * StageWidth + x] | 0xff000000;
            }
        }
        if (!Scene(px, card, frame))
        {
            Play(px, card, frame);
        }
        for (int i = 0; i < 18 * 18; i++)
        {
            int x = i % 18, y = i / 18;   // (a small plate for the icon, on the stage's corner)
            bool corner = (x is 0 or 17) && (y is 0 or 17);
            if (!corner)
            {
                px[(StageHeight - 3 + y) * Width + Width - 27 + x] = x is 0 or 17 || y is 0 or 17 ? Dark : x is 1 or 16 || y is 1 or 16 ? on ? 0xff58d0ff : 0xff5a78a0 : 0xff48241c;
            }
        }
        Stamp(px, IconOf(card.Id), Width - 25, StageHeight - 1);
        Line(px, card.Title, 84, Numbers.Gold);
        for (int i = 0; i < card.Lines.Length; i++)
        {
            Line(px, card.Lines[i], 102 + i * 12, Numbers.White);
        }
        var picture = new ModImage(Width, Height, px);
        if (!flash)
        {
            _pictures[(k, on, frame)] = picture;
        }
        return picture;
    }

    private static uint[] Frame(bool on, bool flash)
    {
        uint gold = flash ? 0xffffffff : on ? 0xff58d0ff : 0xff5a78a0;
        uint fill = flash ? 0xffa07858 : 0xff48241c;
        uint deep = 0xff30140c;
        var px = new uint[Width * Height];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                int sideways = Math.Min(x, Width - 1 - x), upright = Math.Min(y, Height - 1 - y);
                if (sideways + upright < 3)
                {
                    continue;   // (round corners)
                }
                px[y * Width + x] = Math.Min(sideways, upright) switch
                {
                    0 or 3 => Dark,
                    1 => gold,
                    2 => Numbers.Mix(gold, Dark, .55f),
                    _ => Numbers.Mix(fill, deep, y / (float)Height),
                };
            }
        }
        return px;
    }

    // Link's move on the stage
    private void Play(uint[] px, Card card, int frame)
    {
        if (!Moves.TryGetValue(card.Move, out var move) || move.Count == 0)
        {
            return;
        }
        int x = Width / 2 - 8, y = 34;
        if (card.Move == "dash")
        {
            var now = move[frame % move.Count];
            y = 10 + frame % 30 * 2;
            for (int k = 3; k > 0; k--)
            {
                float thin = .35f + .18f * k;
                Put(px, now, x, y - k * 9, c => Numbers.Mix(c, 0xff586830, thin));
            }
            Put(px, now, x, y, null);
            return;
        }
        var look = move[Math.Min(frame * move.Count / 40, move.Count - 1)];
        if (card.Double)
        {
            Put(px, look, x + 14, y, c => Numbers.Mix(c, 0xff40102a, .78f));
            x -= 14;
        }
        Put(px, look, x, y, null);
    }

    private static void Put(uint[] px, ActorPicture look, int x, int y, Func<uint, uint> tint)
    {
        var from = look.Image.GetPixels();
        for (int i = 0; i < from.Length; i++)
        {
            int px1 = x + look.OffsetX + i % look.Image.Width, py = y + look.OffsetY + i / look.Image.Width;
            if (from[i] >> 24 != 0 && px1 is > 12 and < Width - 13 && py is > 12 and < 77)
            {
                px[py * Width + px1] = tint == null ? from[i] : tint(from[i]);
            }
        }
    }

    private static void Line(uint[] px, string text, int y, uint color)
    {
        var words = Numbers.Words(text, color);
        var from = words.GetPixels();
        int left = Width / 2 - words.Width / 2;
        for (int i = 0; i < from.Length; i++)
        {
            int x = left + i % words.Width;
            if (from[i] >> 24 != 0 && x is >= 0 and < Width)
            {
                px[(y + i / words.Width) * Width + x] = from[i];
            }
        }
    }
}
