using Triforge.Api;
using Color = Microsoft.Xna.Framework.Color;

namespace HyruleBelow;

/// The map button. The game's own map has nothing to show in here (our floors are no dungeon of its own), so the moment it
/// would open, this page of the tower comes instead. The game decides when: its button, and never while Link is busy.
internal sealed class TowerMap : Part
{
    private const int ItemOnX = 0x656;   // the game's own place for it

    public override void Always()
    {
        if (Tower.Here == null || Tower.Riding)
        {
            return;
        }
        var memory = Game.Memory;
        if (memory.main_module_index == 14 && memory.submodule_index == 3)
        {
            // back to the game, before its map has done anything
            memory.main_module_index = memory.saved_module_for_menu;
            memory.submodule_index = 0;
            memory.overworld_map_state = 0;
        }
        else if (!IsPressed(memory))
        {
            return;
        }
        if (!Game.Ui.Screens.IsOpen)
        {
            Game.Sound.PlayEffect(SoundEffect.MapOpen);
            Game.Ui.Screens.Open(new TowerMapPage(Tower));
        }
    }

    // Where a room belongs to no dungeon (a loaded climb) the game does not answer its map button. The same button, and only
    // when the game itself would let a menu open: X, or Select while an item lies on X.
    private bool IsPressed(GameMemory memory)
    {
        if (!Tower.Playing || memory.cur_palace_index_x2 != 0xff || (memory.flag_custom_spell_anim_active | memory.flag_is_link_immobilized | memory.flag_block_link_menu) != 0)
        {
            return false;
        }
        return memory.Byte(ItemOnX) != 0 ? (memory.filtered_joypad_H & 0x20) != 0 : (memory.filtered_joypad_L & 0x40) != 0;
    }
}

/// The whole tower at the left, one floor of it at the right as he left it. Up and Down: the next floor, Left and Right:
/// ten floors. Where he has never been it says so, and no more.
internal sealed class TowerMapPage : ModScreen
{
    private const uint White = 0xFFF8F8F8, Gold = 0xFF58D0F8, Grey = 0xFFB8A898, Green = 0xFF60D868, Red = 0xFF5858F0;
    private const int High = 200, Wide = 40, Side = 128;   // the tower: two rows a floor; a floor: two dots a tile

    // the stone of the ten blocks, as they look outside
    /// The stone of the ten houses, in their order.
    internal static uint[] Stones => s_stone;

    private static readonly uint[] s_stone = [0xFF317E9C, 0xFF5F985B, 0xFF5B5D96, 0xFF507B8E, 0xFF367396, 0xFF868886, 0xFF8C7A73, 0xFFB06939, 0xFF32609A, 0xFF616995];

    /// The stone of a block of ten floors (0 to 9), 0xAABBGGRR.
    public static uint StoneOf(int block) => s_stone[Math.Clamp(block, 0, s_stone.Length - 1)];

    private readonly Tower _tower;
    private readonly Dictionary<int, uint[]> _plans = new();
    private readonly int _here;
    private readonly HashSet<int> _pictured = new();
    private readonly int _top, _each;   // the roof's number, and how many rows a floor has
    private int _at, _time, _still;

    public TowerMapPage(Tower tower)
    {
        _tower = tower;
        _at = _here = tower.Here.Number;
        (_top, _each) = (tower.Top, Math.Clamp(High / tower.Top, 2, 14));
    }

    public override void Update(ScreenInput input)
    {
        _time = input.Frame;
        if (_time > 1 && input.IsPressed(Buttons.X | Buttons.B | Buttons.A | Buttons.Start | Buttons.Select))
        {
            Game.Sound.PlayEffect(SoundEffect.MapOpen);
            Close();
            return;
        }
        // (its real picture when he stays a moment: it takes a little while to make)
        if (++_still == 6 && _at > 0 && Seen(_at) && _pictured.Add(_at))
        {
            Picture(_at);
        }
        int step = (input.IsRepeated(Buttons.Up) ? 1 : 0) - (input.IsRepeated(Buttons.Down) ? 1 : 0)
            + (input.IsRepeated(Buttons.Right) ? 10 : 0) - (input.IsRepeated(Buttons.Left) ? 10 : 0);
        int to = Math.Clamp(_at + step, 0, _top);
        if (to != _at)
        {
            _at = to;
            _still = 0;
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
    }

    private bool Seen(int floor) => floor == 0 || floor == _here || _tower.Climb.Floors.TryGetValue(floor, out var known) && known.Seen;

    public override void Draw(Canvas canvas)
    {
        int left = canvas.Width / 2 - 124, top = (canvas.Height - 212) / 2;
        canvas.FillRect(left - 4, top - 2, 256, 216, new Color(12, 14, 34));
        Whole(canvas, left + 8, top + 6);
        One(canvas, left + 76, top);
    }

    // ---- the tower

    private void Whole(Canvas canvas, int x, int y)
    {
        var climb = _tower.Climb;
        for (int floor = 1; floor <= _top; floor++)
        {
            int row = y + High - floor * _each, part = _tower.Blue != null ? 0 : (floor - 1) % 10, inset = floor * 2 / 68;   // (a little narrower towards the top)
            uint stone = s_stone[_tower.Blue is { } blue ? blue[Math.Min(floor, _top - 1)]?.Look % 10 ?? 0 : (floor - 1) / 10];
            if (!Seen(floor))
            {
                stone = Numbers.Mix(0xFF22120C, stone, .22f);
            }
            canvas.FillRect(x + inset, row, Wide - 2 * inset, _each, Of(part == 9 ? Numbers.Mix(stone, White, .25f) : stone));
            canvas.FillRect(x + inset, row, 2, _each, Of(Numbers.Mix(stone, White, .3f)));
            canvas.FillRect(x + Wide - inset - 3, row, 3, _each, Of(Numbers.Mix(stone, 0xFF100808, .5f)));
            if (_each > 3)
            {
                canvas.FillRect(x + inset, row, Wide - 2 * inset, 1, Of(Numbers.Mix(stone, 0xFF100808, .45f)));   // (few floors: each one is seen)
            }
            // light in the windows where he has been
            for (int k = 7 + floor / (_each > 3 ? 1 : 2) % 2 * 4; Seen(floor) && ((floor & 1) == 1 || _each > 3) && part != 9 && k < Wide - 6; k += 8)
            {
                canvas.FillRect(x + k, row + (_each - 1) / 2, 2, 2 + _each / 7, new Color(248, 216, 120));
            }
            if (_tower.Blue != null ? Seen(floor) && _tower[floor].IsGarden : part == 9 && floor < 100 && Seen(floor) && climb.Of(floor).Open || floor == 95 && Seen(95))
            {
                canvas.FillRect(x + inset, row, Wide - 2 * inset - 3, 2, Of(Green));   // a garden
            }
        }
        canvas.FillRect(x - 6, y + High, Wide + 12, 3, Of(Green));   // the lawn
        if (climb.Highest is > 0 and var highest)
        {
            int flag = Row(highest);
            canvas.FillRect(x + Wide + 1, flag - 5, 1, 7, Of(White));
            canvas.FillRect(x + Wide + 2, flag - 5, 5, 3, Of(Red));
        }
        if (climb.Purse is { } purse)
        {
            canvas.FillRect(x + Wide / 2 - 1, Row(purse.Floor) - 1, 3, 3, Of(Gold));
        }
        if (Rival.FloorNow is { } theirs)
        {
            Rival.Mark(canvas, x - 4, Row(theirs));   // (on the outside, and not where his own flag is)
        }
        if ((_time / 16 & 1) == 0)
        {
            canvas.FillRect(x + Wide / 2 - 6, Row(_here) - 1, 4, 4, Of(White));
            canvas.FillRect(x + Wide / 2 - 5, Row(_here), 2, 2, Of(Green));
        }
        // the floor he looks at
        int at = Row(_at);
        canvas.FillRect(x - 5, at - 1, Wide + 7, 1, Of(Gold));
        canvas.FillRect(x - 5, at + 2, Wide + 7, 1, Of(Gold));
        canvas.FillRect(x - 5, at - 1, 1, 4, Of(Gold));
        canvas.FillRect(x + Wide + 1, at - 1, 1, 4, Of(Gold));

        int Row(int floor) => y + High - Math.Max(0, floor * _each - (_each - 2) / 2);
    }

    // ---- one floor

    private void One(Canvas canvas, int x, int y)
    {
        const int width = 168;
        int middle = x + width / 2;
        bool seen = Seen(_at);
        Write(canvas, _at == 0 ? "The lawn" : "Floor " + _at, middle, y + 2, _at == _here ? Gold : White);
        Write(canvas, Kind(seen), middle, y + 18, Grey);
        int mapX = middle - Side / 2, mapY = y + 37;
        if (seen)
        {
            var plan = PlanOf(_at);
            canvas.DrawPixels(Side, Side, (i, j) => plan[j * Side + i], mapX, mapY);
            if (_at == _here && (_time / 16 & 1) == 0)
            {
                var (lx, ly) = _tower.Here.LinkAt;
                canvas.FillRect(mapX + (lx + 8) / 4 - 2, mapY + (ly + 12) / 4 - 2, 5, 5, Of(0xFF181010));
                canvas.FillRect(mapX + (lx + 8) / 4 - 1, mapY + (ly + 12) / 4 - 1, 3, 3, Of(Green));
            }
        }
        else
        {
            Write(canvas, "?", middle, mapY + Side / 2 - 16, 0xFF706058, 2);
        }
        var (first, second) = Words(seen);
        Write(canvas, first, middle, y + 169, White);
        Write(canvas, second, middle, y + 184, White);
        Write(canvas, _top > 12 ? "Up, Down: 1   Left, Right: 10" : "Up, Down: another floor", middle, y + 199, Grey);
    }

    private string Kind(bool seen)
    {
        if (_at == 0)
        {
            return "The way in";
        }
        var floor = _tower[_at];
        return floor.Kind switch
        {
            FloorKind.Roof => "The roof",
            FloorKind.Garden => "A garden",
            FloorKind.Boss when !seen => "Somebody big lives here",
            FloorKind.Boss => floor.Record.Open ? "A garden" : Boss.Waiting(floor)?.Name ?? "Somebody big",
            FloorKind.Captain => seen && floor.Record.Open ? "The captain is gone" : "A captain",
            _ when !seen => "Not seen yet",
            FloorKind.Treasure => "A quiet floor",
            _ => floor.Storey.Puzzle != Puzzle.None ? "A riddle" : "Rooms",
        };
    }

    // what is still to do there
    private (string, string) Words(bool seen)
    {
        var climb = _tower.Climb;
        if (climb.Purse is { } purse && purse.Floor == _at)
        {
            return ("You lost " + purse.Rupees + " rupees here", Left(seen));
        }
        if (_at == 0)
        {
            return ("Highest: floor " + climb.Highest, "");
        }
        if (!seen)
        {
            return (Rival.FloorNow == _at ? Rival.OnMap : "", "");
        }
        var floor = _tower[_at];
        string stairs = _at == _top || floor.IsGarden ? "" : floor.Record.Open || _at < climb.Highest ? "The stairs are open" : "The stairs are shut";
        string left = Left(true);
        return left == "" ? (stairs, Rival.FloorNow == _at ? Rival.OnMap : "") : (left, stairs);
    }

    private string Left(bool seen)
    {
        if (!seen || _at == 0)
        {
            return "";
        }
        int chests = _tower.Part<Loot>().Left(_tower[_at]);
        return chests == 0 ? "" : chests == 1 ? "One chest is still shut" : chests + " chests are still shut";
    }

    // its walls, floor, pits, stairs and shut chests
    private uint[] PlanOf(int number)
    {
        if (_plans.TryGetValue(number, out var known))
        {
            return known;
        }
        var floor = _tower[number];
        var storey = floor.Storey;
        uint stone = number == 0 ? 0xFF48A050 : s_stone[floor.House], ground = Numbers.Mix(stone, White, .35f), wall = Numbers.Mix(stone, 0xFF180C08, .45f);
        var px = new uint[Side * Side];
        for (int y = 0; y < Storey.N; y++)
        {
            for (int x = 0; x < Storey.N; x++)
            {
                int tile = y * Storey.N + x;
                uint color = storey.M[tile] switch
                {
                    Storey.Floor => storey.Lawn.Contains(tile) && (number == 0 || floor.IsGarden) ? 0xFF50A848 : ground,
                    Storey.Wall => wall,
                    Storey.Pit => 0xFF301810,
                    _ => 0,
                };
                Fill(px, x, y, 1, 1, color);
            }
        }
        Marks(px, number);
        return _plans[number] = px;
    }

    private void Picture(int number)
    {
        try
        {
            if (_tower.Builder.Glance(_tower[number]) is { } picture)
            {
                Marks(picture, number);
                _plans[number] = picture;
            }
        }
        catch (Exception e)
        {
            Tower.Say($"no picture of floor {number} for the map: {e.Message}");   // (the plan does)
        }
    }

    // its stairs, and the chests he has not opened
    private void Marks(uint[] px, int number)
    {
        var floor = _tower[number];
        var storey = floor.Storey;
        if (storey.HasUp && number != _top)
        {
            Fill(px, storey.Up.X, storey.Up.Y, 4, 4, floor.Record.Open || number < _tower.Climb.Highest ? White : Red);
        }
        if (storey.HasDown)
        {
            Fill(px, storey.Down.X, storey.Down.Y, 4, 4, 0xFF906858);
        }
        for (int i = 0; i < floor.Plan.Loot.Count; i++)
        {
            var find = floor.Plan.Loot[i];
            if (find.What.StartsWith("chest.") && (floor.Record.Taken >> i & 1) == 0)
            {
                Fill(px, find.X / 8 - 1, find.Y / 8 - 1, 4, 4, 0xFF181010);
                Fill(px, find.X / 8, find.Y / 8, 2, 2, Gold);
            }
        }
    }

    private static void Fill(uint[] px, int x, int y, int w, int h, uint color)
    {
        for (int j = Math.Max(0, y * 2); j < Math.Min(Side, (y + h) * 2); j++)
        {
            for (int i = Math.Max(0, x * 2); i < Math.Min(Side, (x + w) * 2); i++)
            {
                px[j * Side + i] = color;
            }
        }
    }

    private static void Write(Canvas canvas, string text, int middle, int y, uint color, int size = 1)
    {
        if (text != "")
        {
            var picture = Letters.Picture(text, color);
            canvas.DrawImage(picture, 0, middle - picture.Width * size / 2, y, size);
        }
    }

    private static Color Of(uint c) => new((byte)c, (byte)(c >> 8), (byte)(c >> 16));
}
