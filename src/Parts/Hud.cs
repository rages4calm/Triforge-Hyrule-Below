using Triforge.Api;

namespace HyruleBelow;

/// The HUD of a climb: the lift's display with the way he climbs, the floor, level and experience in the picture's lower left corner, where
/// nothing of the game's is; the gifts over it; a captain's or boss's life at the bottom. The player can move the display.
internal sealed class Hud : Part
{
    private const int PlateWidth = 61, Height = 13, BarWidth = 132, Margin = 6;
    private const int OverTheThird = 36;   // (in one picture for all, the third player's hearts are in that corner)

    /// Off: for pictures and films.
    public bool IsShown = true;

    private readonly Dictionary<(Mode, int, int), ModImage> _floors = new();
    private readonly Dictionary<(int, int, bool), ModImage> _levels = new();
    private readonly Dictionary<(int, int), ModImage> _bars = new();
    private ModImage _row;
    private int _rowOf, _x, _y;
    private ModHudPart _part;
    private int _floor = -1, _quiet, _white;
    private string _name;
    private int _now, _most, _bossMost, _foeAge;
    private float _trail;
    private bool _byHand;

    public override void Load()
    {
        _part = Game.Ui.Hud.AddPart("HyruleBelow.Climb", "Floor and level", Margin, 224 - Margin - 2 * Height, PlateWidth, 2 * Height);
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
        // (blows are counted by Boss and Captain; the sprite's own health stays the same through the fight)
        if ((Tower.Part<Boss>().Bar ?? Tower.Part<Captain>().Bar) is { } bar)
        {
            Foe(bar.Name, (int)MathF.Round(bar.Left * 240), 240);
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
        Tower.Scene?.Over.Clear();
        Ding();
        bool card = Tower.Part<Gifts>().IsOffering || Tower.Part<HeroPage>().IsOpen || Tower.Part<BossRush>().IsShowing || Tower.Part<BossTips>().IsOpen;
        _part.Shown = IsShown && !card;
        if (!_part.Shown)
        {
            return;
        }
        bool ride = Tower.Riding || Tower.Here == null;
        if (Game.World.Module == GameModule.Interface)
        {
            return;   // (a menu or a text of the game)
        }
        var climb = Tower.Climb;
        var row = GiftRow(GiftShelf.Of(climb));
        var clock = Tower.Part<BossRush>().Plate() ?? Tower.Part<Repeat>().Plate();
        int over = clock?.Height ?? 0;
        Place(over + (row?.Height ?? 0));
        Draw(FloorPlate(), 0);
        Draw(LevelPlate(climb.Level, climb.Xp * (PlateWidth - 8) / Levels.Need(climb.Level), Tower.Part<Levels>().IsRising), Height);
        if (clock != null)
        {
            Draw(clock, -over);
        }
        if (row != null)
        {
            Draw(row, -over - row.Height);
        }
        if (!ride && Tower.Playing)
        {
            FoeBar();
        }
    }

    // the lower left corner of the picture as it is now; on a touch screen (its cross is there) under the magic
    private void Place(int over)
    {
        var view = Game.Graphics.View.Current;
        (_x, _y) = Game.Controls.ByTouch ? (22, 62 + over) : (Margin - view.Sides, (view.Taller ? 240 : 224) - Margin - 2 * Height);
        if (Crew.Count > 2 && Game.Players.InOnePicture && Crew.All[2] is { IsComputer: false } third && (!third.IsSpectator || Game.Players.SpectatorControls) && !Game.Controls.ByTouch)
        {
            _y -= OverTheThird;
        }
        _part.Area = new Box(_x, _y - over, PlateWidth, 2 * Height + over);
    }

    // The game's HUD layer ends at the old picture's sides, so this is drawn in front of the room instead, where the player
    // has the display. down: from its floor plate.
    private void Draw(ModImage picture, int down)
    {
        var at = _part.Place;
        int over = _y - _part.Area.Y;
        int y = at.Y + over + down;
        Machine.InFront(picture, at.X, y - (Game.Graphics.View.Current.Taller ? 8 : 0));
        if (Crew.IsMany)
        {
            return;   // (that one is in the game's display, which is seen on a ride too)
        }
        Tower.Scene?.Over.Add((picture, at.X, y));   // (on a ride the game shows no sprites: into the view itself too)
    }

    // the gifts on a plate of their own over it, three in a row
    private ModImage GiftRow(IReadOnlyList<GiftSign> gifts)
    {
        var icons = gifts.Where(gift => gift.Icon != null).ToList();
        if (icons.Count == 0)
        {
            return null;
        }
        int InARow = icons.Count > 6 ? 5 : 3;
        int sum = gifts.Sum(gift => gift.Count) * 100 + icons.Count;
        if (_row == null || _rowOf != sum)
        {
            int width = Math.Min(InARow, icons.Count) * 15 + 3, height = (icons.Count + InARow - 1) / InARow * 15 + 3;
            var px = Pixels.Plate(width, height, 0xff281810);
            for (int k = 0; k < icons.Count; k++)
            {
                Pixels.Lay(px, width, GiftShelf.Counted(icons[k]), 2 + k % InARow * 15, 2 + k / InARow * 15);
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
        int below = Math.Clamp((int)MathF.Floor(Tower.Height), 0, Tower.Top), part = (int)((Tower.Height - below) * 9);
        part = Math.Clamp(part, 0, 8);
        bool twelve = below == 13 && part == 0 && Tower.Part<FloorJokes>().IsTwelveB;
        var key = (Modes.Of(Tower.Climb), twelve ? -13 : below, part);
        if (_floors.TryGetValue(key, out var known))
        {
            return known;
        }
        var px = Pixels.Plate(PlateWidth, Height, Pixels.AmberDim);
        Pixels.Lay(px, PlateWidth, ModeArt.Bare(key.Item1), 3, 2);
        Pixels.Small(px, PlateWidth, "FLOOR", 15, 4, Pixels.Amber);
        Number(twelve ? "12B" : Name(below), 3 + part);
        if (part > 0)
        {
            Number(Name(below + 1), 3 + part - 9);
        }
        return _floors[key] = new ModImage(PlateWidth, Height, px);

        void Number(string text, int y) => Pixels.Digits(px, PlateWidth, text, 47 - text.Length * 3, y, Pixels.Amber, 2, Height - 2);
    }

    private ModImage LevelPlate(int level, int full, bool shine)
    {
        shine &= Tower.Frame / 4 % 2 == 0;
        if (_levels.TryGetValue((level, full, shine), out var known))
        {
            return known;
        }
        var px = Pixels.Plate(PlateWidth, Height, 0xff281810);
        uint color = shine ? Numbers.White : Numbers.Gold;
        string text = level.ToString();
        Pixels.Small(px, PlateWidth, "LV", 21 - text.Length * 2, 3, color);
        Pixels.Small(px, PlateWidth, text, 31 - text.Length * 2, 3, color);
        for (int k = 0; k < PlateWidth - 8; k++)
        {
            bool on = k < full;
            px[9 * PlateWidth + 4 + k] = on ? shine ? Numbers.White : 0xff90f8a8 : 0xff503828;
            px[10 * PlateWidth + 4 + k] = on ? shine ? Numbers.White : 0xff40b050 : 0xff402818;
        }
        return _levels[(level, full, shine)] = new ModImage(PlateWidth, Height, px);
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
