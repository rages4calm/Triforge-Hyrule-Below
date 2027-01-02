using Triforge.Api;

namespace HyruleBelow;

/// The hero's page: held Select on a floor shows it, everybody waits. A short tap of Select is still the game's.
internal sealed class HeroPage : Part
{
    private const int Width = 208, Height = 150, Foot = 16, Hold = 12;

    private IDisposable _listening;
    private ModImage _picture;
    private bool _second;   // the page of what works by itself
    private int _held, _tap, _age;

    public bool IsOpen => _picture != null;

    public override void Load()
    {
        Options.Load(Tower.Context);
        Game.Items.Inventory.AddPage(new BelongingsPage());
    }

    public override void Begin(bool resumed)
    {
        (_held, _tap) = (0, 0);
        _listening = Crew.Listen(Read);
    }

    public override void End()
    {
        Close();
        _listening?.Dispose();
        _listening = null;
    }

    private void Read(InputArgs input, Buttons pressed, int who)
    {
        if (!IsFrom(who))
        {
            // (one at a time: who begins to hold it has it)
            if (_picture != null)
            {
                input.Held = Buttons.None;
                return;
            }
            if (_held > 0 || _tap > 0 || (pressed & Buttons.Select) == 0)
            {
                return;
            }
            With = who;
        }
        if (_tap > 0)
        {
            _tap--;
            input.Held |= Buttons.Select;
            return;
        }
        bool down = (Tower.HeldBy(who) & Buttons.Select) != 0;
        if (IsOpen)
        {
            input.Held = Buttons.None;
            if ((pressed & (Buttons.Left | Buttons.Right)) != 0 && Belongings.All().Count > 0)
            {
                _second = !_second;
                _picture = _second ? Second() : Page();
                Game.Sound.PlayEffect(SoundEffect.MenuCursor);
            }
            if (!down)
            {
                Close();
            }
            return;
        }
        if (down && (_held > 0 || Tower.Playing && (pressed & Buttons.Select) != 0) && Tower.Playing && !Tower.Part<Gifts>().IsOffering && !Tower.Part<FirstEnding>().IsShown && !Tower.Part<Complaints>().IsOpen && !Tower.Part<Knock>().IsOpen && !Tower.Part<BossRush>().IsShowing)
        {
            input.Held &= ~Buttons.Select;
            if (++_held > Hold)
            {
                _held = 0;
                Open();
            }
        }
        else
        {
            // (let go early: the game gets its tap a little late)
            _tap = _held > 0 && !down && Tower.Playing ? 2 : 0;
            _held = 0;
        }
    }

    private void Open()
    {
        _second = false;
        _picture = Page();
        _age = 0;
        Game.Actors.AreHeld = true;
        Game.Sound.PlayEffect(SoundEffect.MapOpen);
    }

    private void Close()
    {
        if (_picture == null)
        {
            return;
        }
        _picture = null;
        Game.Actors.AreHeld = false;
    }

    public override void Always()
    {
        if (_picture == null)
        {
            return;
        }
        float t = Math.Min(1, ++_age / 9f);
        Machine.InFront(_picture, 128 - Width / 2, 66 + Height - _picture.Height + (int)(170 * (1 - t) * (1 - t) * (1 - t)));
    }

    // everything that works by itself, and how
    private static ModImage Second()
    {
        var all = Belongings.All();
        int height = Math.Max(Height + Foot, 28 + all.Count * 21);
        var px = Pixels.Plate(Width, height, 0xff30140c);
        Pixels.Lay(px, Width, Numbers.Words("< ALWAYS WITH YOU", Numbers.Gold), 10, 8);
        for (int k = 0; k < all.Count; k++)
        {
            int y = 25 + k * 21;
            Pixels.Lay(px, Width, all[k].Icon, 9, y + 2);
            Pixels.Lay(px, Width, Numbers.Words(all[k].Name.ToUpperInvariant() + (all[k].Count > 1 ? " " + all[k].Count : ""), Numbers.White), 25, y);
            Pixels.Lay(px, Width, Numbers.Words(all[k].Brief.ToUpperInvariant(), 0xffd0b8a8), 25, y + 9);
        }
        return new ModImage(Width, height, px);
    }

    private ModImage Page()
    {
        var climb = Tower.Climb;
        // (one line more at the foot when there is something for it)
        bool foot = Belongings.All().Count > 0;
        int height = Height + (foot ? Foot : 0);
        var px = Pixels.Plate(Width, height, 0xff30140c);
        string name = string.IsNullOrWhiteSpace(climb.Name) ? "YOUR TOWER" : climb.Name.ToUpperInvariant();
        name = name.Length > 23 ? name[..23] : name;
        var head = Numbers.Words(name, Numbers.Gold);
        Pixels.Lay(px, Width, head, 10, 8);
        // how he climbs, at the right (beside a very long name only its sign)
        var mode = Modes.Of(climb);
        int day = DayTower.Of(climb);
        var way = Numbers.Words((day > 0 ? DayTower.Short(day) + " " + day / 10000 : Modes.Words(mode).Name).ToUpperInvariant(), ModeArt.Color(mode));
        bool wide = 10 + head.Width + 8 + ModeArt.Size + 3 + way.Width <= Width - 10;
        Pixels.Lay(px, Width, ModeArt.Picture(mode), Width - 10 - ModeArt.Size - (wide ? way.Width + 3 : 0), 6);
        if (wide)
        {
            Pixels.Lay(px, Width, way, Width - 10 - way.Width, 8);
        }
        Rule(21);
        Line(0, 0, "LEVEL", climb.Level.ToString());
        Line(1, 0, "ATTACK", Tower.Part<Levels>().Attack.ToString());
        Line(0, 1, "FLOOR", climb.Floor == 0 ? "G" : climb.Floor.ToString());
        Line(1, 1, "HIGHEST", climb.Highest.ToString());
        if (mode == Mode.Puzzles)
        {
            Line(0, 2, "RIDDLES", $"{Riddles.SolvedIn(climb)}/40");
        }
        else if (day > 0)
        {
            Line(0, 2, "IN A ROW", DayTower.InARow(day).ToString());
        }
        else
        {
            Line(0, 2, "FOES", climb.Foes.ToString());
        }
        Line(1, 2, "FALLS", climb.Falls.ToString());
        long minutes = climb.Frames / 3600;
        Line(0, 3, "TIME", $"{minutes / 60}H{minutes % 60:D2}");
        if (day > 0)
        {
            Line(1, 3, "THAT DAY", DayTower.BestOn(day).ToString());
        }
        else
        {
            Line(1, 3, "TO NEXT", (Levels.Need(climb.Level) - climb.Xp).ToString());
        }
        Rule(80);
        Text("GIFTS", 10, 85, Numbers.Gold);
        var gifts = GiftShelf.Of(climb);
        if (gifts.Count == 0)
        {
            Text("NONE YET", 10, 100, Numbers.White);
            Text(BossRush.Is ? "THE BOSSES HAVE THEM" : "THE CAPTAINS HAVE THEM", 10, 112, Numbers.White);
        }
        if (gifts.Count > 6)
        {
            // too many for their names: all the pictures
            for (int k = 0; k < gifts.Count; k++)
            {
                if (gifts[k].Icon != null)
                {
                    Pixels.Lay(px, Width, GiftShelf.Counted(gifts[k]), 12 + k % 7 * 27, 98 + k / 7 * 18);
                }
            }
        }
        // three in a column, two columns when they need it
        bool two = gifts.Count > 3;
        for (int k = 0; gifts.Count <= 6 && k < gifts.Count; k++)
        {
            int x = two ? k > 2 ? 106 : 7 : 10, y = 98 + k % 3 * 16, room = two ? 12 : 24;
            var gift = gifts[k];
            if (gift.Icon != null)
            {
                var icon = GiftShelf.Counted(gift);
                Pixels.Lay(px, Width, icon, x, y + 5 - icon.Height / 2);
                x += icon.Width + 1;
                room -= 2;
            }
            string title = gift.Title + (gift.Count > 1 && gift.Icon == null ? " " + gift.Count : "");
            Text(title.Length > room ? title[..room] : title, x, y, Numbers.White);
        }
        string best = Keepsakes.BestHeight == 0 ? "" : $"BEST {Keepsakes.BestHeight}" + (Keepsakes.BestTime > 0 ? $" {Keepsakes.BestTime / 60}H{Keepsakes.BestTime % 60:D2}" : "");
        if (Modes.BestBreath > 0)
        {
            best += $"  1B {Modes.BestBreath}";
        }
        if (day > 0)
        {
            var (top, on) = DayTower.BestEver;
            best = top == 0 ? "" : $"BEST {top}, {DayTower.Short(on).ToUpperInvariant()}";
        }
        else if (mode == Mode.Rush)
        {
            best = BossRush.Best == 0 ? "" : "BEST " + BossRush.Clock(BossRush.Best);
        }
        Text(best, Width - 10 - best.Length * 8, 85, 0xffd0b8a8);
        if (foot)
        {
            Rule(Height - 3);
            int at = 10;
            foreach (var good in Belongings.Bought())
            {
                Pixels.Lay(px, Width, good.Icon, at, Height + 1);
                string much = good.Short[(good.Short.IndexOf(' ') + 1)..];
                Text(much, at + 13, Height + 3, Numbers.White);
                at += 18 + much.Length * 8;
            }
            Text("MORE >", Width - 58, Height + 3, Numbers.Gold);
        }
        return new ModImage(Width, height, px);

        void Text(string text, int x, int y, uint color) => Pixels.Lay(px, Width, Numbers.Words(text, color), x, y);

        void Line(int column, int row, string what, string value)
        {
            int x = 10 + column * 98, y = 26 + row * 13;
            Text(what, x, y, 0xffd0b8a8);
            Text(value, x + 90 - value.Length * 8, y, Numbers.White);
        }

        void Rule(int y)
        {
            for (int x = 8; x < Width - 8; x++)
            {
                px[y * Width + x] = Pixels.RimDark;
            }
        }
    }
}
