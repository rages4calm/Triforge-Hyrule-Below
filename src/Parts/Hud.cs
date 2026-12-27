using Triforge.Api;

namespace HyruleBelow;

/// The HUD of a climb: the lift's display with the floor, level and experience, a captain's or boss's life at the bottom.
internal sealed class Hud : Part
{
    private const int Left = 65, Top = 37, FloorWidth = 51, LevelWidth = 42, Height = 13, BarWidth = 132;

    /// Off: for pictures and films.
    public bool IsShown = true;

    private readonly Dictionary<(int, int), ModImage> _floors = new();
    private readonly Dictionary<(int, int, bool), ModImage> _levels = new();
    private readonly Dictionary<(int, int), ModImage> _bars = new();
    private ModImage _row;
    private int _rowOf;
    private ModHudPart _part;
    private int _floor = -1, _quiet, _white;
    private string _name;
    private int _now, _most, _bossMost, _foeAge;
    private float _trail;
    private bool _byHand;

    public override void Load()
    {
        _part = Game.Ui.Hud.AddPart("HyruleBelow.Climb", "Floor and level", Left, Top, FloorWidth + LevelWidth, Height);
        _part.Shown = false;
    }

    public override void Begin(bool resumed)
    {
        _floor = -1;
        _row = null;
        HideFoe();
    }

    public override void End()
    {
        _part.Shown = false;
        HideFoe();
    }

    /// A captain's or boss's name and life at the bottom. Call it whenever it changes (or each frame); now 0 empties it.
    public void ShowFoe(string name, int now, int most)
    {
        _byHand = true;
        Foe(name, now, most);
    }

    public void HideFoe()
    {
        _name = null;
        _byHand = false;
        _bossMost = 0;
    }

    private void Foe(string name, int now, int most)
    {
        now = Math.Clamp(now, 0, Math.Max(1, most));
        if (_name != name)
        {
            (_foeAge, _trail) = (0, now);
        }
        else if (now < _now)
        {
            _white = 5;
        }
        (_name, _now, _most) = (name, now, Math.Max(1, most));
    }

    public override void Leave(Floor floor, Way way) => HideFoe();

    // the bosses by themselves: all of them together have one bar
    public override void Frame(Floor floor)
    {
        if (_byHand)
        {
            return;
        }
        int life = 0;
        Sprite first = null;
        foreach (var foe in Game.Actors.Sprites)
        {
            if (foe.Exists && foe.IsAlive && foe.Kind == ActorKind.Boss)
            {
                first ??= foe;
                life += foe.Health;
            }
        }
        if (first != null && !Tower.Part<Boss>().IsDying)
        {
            _bossMost = Math.Max(_bossMost, life);
            Foe(first.Name, life, _bossMost);
        }
        else if (_name != null)
        {
            Foe(_name, 0, _most);
        }
    }

    public override void Always()
    {
        Ding();
        bool card = Tower.Part<Gifts>().IsOffering || Tower.Part<HeroPage>().IsOpen;
        _part.Shown = IsShown && !card;
        if (!_part.Shown)
        {
            return;
        }
        if (Tower.Riding || Tower.Here == null)
        {
            Game.Graphics.DrawHud(FloorPlate(), 0, Left, Top);   // (the display rolls; the rest waits)
            return;
        }
        if (!Tower.Playing)
        {
            return;
        }
        var climb = Tower.Climb;
        Game.Graphics.DrawHud(FloorPlate(), 0, Left, Top);
        Game.Graphics.DrawHud(LevelPlate(climb.Level, climb.Xp * (LevelWidth - 8) / Levels.Need(climb.Level), Tower.Part<Levels>().IsRising), 0, Left + FloorWidth, Top);
        if (GiftRow(GiftShelf.Of(climb)) is { } row)
        {
            Game.Graphics.DrawHud(row, 0, Left, Top + Height);
        }
        FoeBar();
    }

    // the gifts on a plate of their own under it, six in a row
    private ModImage GiftRow(IReadOnlyList<GiftSign> gifts)
    {
        var icons = gifts.Where(gift => gift.Icon != null).ToList();
        if (icons.Count == 0)
        {
            return null;
        }
        int sum = gifts.Sum(gift => gift.Count) * 100 + icons.Count;
        if (_row == null || _rowOf != sum)
        {
            int width = Math.Min(6, icons.Count) * 15 + 3, height = (icons.Count + 5) / 6 * 15 + 3;
            var px = Pixels.Plate(width, height, 0xff281810);
            for (int k = 0; k < icons.Count; k++)
            {
                Pixels.Lay(px, width, GiftShelf.Counted(icons[k]), 2 + k % 6 * 15, 2 + k / 6 * 15);
            }
            (_row, _rowOf) = (new ModImage(width, height, px), sum);
        }
        return _row;
    }

    // one soft ding for each floor that goes by, not more than ten in a second
    private void Ding()
    {
        _quiet--;
        int floor = Tower.FloorShown;
        if (floor != _floor && _quiet <= 0)
        {
            if (_floor >= 0 && Tower.Frame > 60)
            {
                Game.Sound.PlayEffect(SoundEffect.Blip);
                _quiet = 6;
            }
            _floor = floor;
        }
    }

    private static string Name(int floor) => floor <= 0 ? "G" : floor.ToString();

    private ModImage FloorPlate()
    {
        // between two floors both numbers are in the window, one above the other
        int below = Math.Clamp((int)MathF.Floor(Tower.Height), 0, 100), part = (int)((Tower.Height - below) * 9);
        part = Math.Clamp(part, 0, 8);
        if (_floors.TryGetValue((below, part), out var known))
        {
            return known;
        }
        var px = Pixels.Plate(FloorWidth, Height, Pixels.AmberDim);
        Pixels.Small(px, FloorWidth, "FLOOR", 5, 4, Pixels.Amber);
        Number(Name(below), 3 + part);
        if (part > 0)
        {
            Number(Name(below + 1), 3 + part - 9);
        }
        return _floors[(below, part)] = new ModImage(FloorWidth, Height, px);

        void Number(string text, int y) => Pixels.Digits(px, FloorWidth, text, 37 - text.Length * 3, y, Pixels.Amber, 2, Height - 2);
    }

    private ModImage LevelPlate(int level, int full, bool shine)
    {
        shine &= Tower.Frame / 4 % 2 == 0;
        if (_levels.TryGetValue((level, full, shine), out var known))
        {
            return known;
        }
        var px = Pixels.Plate(LevelWidth, Height, 0xff281810);
        uint color = shine ? Numbers.White : Numbers.Gold;
        string text = level.ToString();
        Pixels.Small(px, LevelWidth, "LV", 12 - text.Length * 2, 3, color);
        Pixels.Small(px, LevelWidth, text, 22 - text.Length * 2, 3, color);
        for (int k = 0; k < LevelWidth - 8; k++)
        {
            bool on = k < full;
            px[9 * LevelWidth + 4 + k] = on ? shine ? Numbers.White : 0xff90f8a8 : 0xff503828;
            px[10 * LevelWidth + 4 + k] = on ? shine ? Numbers.White : 0xff40b050 : 0xff402818;
        }
        return _levels[(level, full, shine)] = new ModImage(LevelWidth, Height, px);
    }

    private void FoeBar()
    {
        if (_name == null)
        {
            return;
        }
        _foeAge++;
        _trail = Math.Max(_now, _trail - Math.Max(.05f, (_trail - _now) * .06f));
        if (_now == 0 && _trail < .5f)
        {
            return;
        }
        _white--;
        int inside = BarWidth - 4;
        int open = Math.Min(inside, _foeAge * 4);   // (it fills once as he comes)
        int full = Math.Min(open, (_now * inside + _most - 1) / _most), trail = Math.Min(open, (int)(_trail * inside / _most));
        const int y = 203;
        var name = Numbers.Words(_name.ToUpperInvariant(), _white > 0 ? Numbers.Red : Numbers.White);
        Game.Graphics.DrawHud(name, 0, 128 - name.Width / 2, y - 10);
        Game.Graphics.DrawHud(LifeBar(full, trail), 0, 128 - BarWidth / 2, y);
    }

    private ModImage LifeBar(int full, int trail)
    {
        if (_bars.TryGetValue((full, trail), out var known))
        {
            return known;
        }
        var px = Pixels.Plate(BarWidth, 8, 0xff281818);
        for (int y = 2; y < 6; y++)
        {
            for (int x = 0; x < BarWidth - 4; x++)
            {
                if (x < trail)
                {
                    px[y * BarWidth + x + 2] = x >= full ? 0xffa8e0f8 : y == 2 ? 0xff90a0f8 : y == 5 ? 0xff2830a8 : 0xff4048e0;
                }
            }
        }
        if (_bars.Count > 600)
        {
            _bars.Clear();
        }
        return _bars[(full, trail)] = new ModImage(BarWidth, 8, px);
    }
}
