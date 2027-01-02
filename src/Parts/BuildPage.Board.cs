using Triforge.Api;
using Color = Microsoft.Xna.Framework.Color;

namespace HyruleBelow;

/// The floor from above: the same picture the tower will have, at half its size (or close by), with everybody who works there.
internal sealed partial class BuildScreen
{
    private readonly record struct Box(int X, int Y, int W, int H);

    private sealed record Shot(uint[] Small, uint[] Large);

    // the part of a floor's 512 x 512 pixels that is shown
    private const int FromX = 24, FromY = 16, Wide = 232, MostHigh = 220;

    private readonly Dictionary<(BlueFloor, bool), Shot> _shots = new();
    private (BlueFloor, bool) _doing;
    private Task<Shot> _task;
    private Shot _last;
    private Box _board, _floors, _words;
    private int _each = 8, _canvasWidth = 426, _top = FromY;

    private bool IsOn(Box box) => _pointer.X >= box.X && _pointer.X < box.X + box.W && _pointer.Y >= box.Y && _pointer.Y < box.Y + box.H;

    // ---- its picture, made beside the game

    private void Shots()
    {
        if (_task is { IsCompleted: true })
        {
            if (_task.IsCompletedSuccessfully)
            {
                if (_shots.Count > 30)
                {
                    _shots.Clear();
                }
                _shots[_doing] = _task.Result;
            }
            else
            {
                Tower.Say("no picture of a floor: " + _task.Exception?.GetBaseException().Message);
            }
            _task = null;
        }
        if (_task != null || Here is not { } floor)
        {
            return;
        }
        // (this one first, then its neighbours: so the stairs are quick)
        foreach (int number in (int[])[_floor, _floor + 1, _floor - 1])
        {
            if (House[number] is { } wanted && !_shots.ContainsKey((wanted, number % 2 == 1)))
            {
                _doing = (wanted, number % 2 == 1);
                _task = Take(House.Make(number));
                return;
            }
        }
    }

    private Task<Shot> Take(Storey storey)
    {
        storey.AsAtFirst();
        var drawn = StoreyDraw.Read(storey, StoreyDraw.Define(storey));
        return Task.Run(() =>
        {
            var px = StoreyDraw.Picture(storey, drawn, _land[0], true);
            uint Far(int x, int y, int mip, int zoom)
            {
                // the land below, in the evening light of a building site
                int side = LandView.Side >> mip, lx = (2048 >> mip) + (x - 256) / zoom, ly = (1750 >> mip) + (y - 256) / zoom;
                uint c = _land[mip][Math.Clamp(ly, 0, side - 1) * side + Math.Clamp(lx, 0, side - 1)];
                return LandView.Mix(c, 0xff401c10, 120) | 0xff000000;
            }
            var small = new uint[Wide * MostHigh];
            for (int i = 0; i < small.Length; i++)
            {
                int x = FromX + i % Wide * 2, y = FromY + i / Wide * 2;
                small[i] = BuildIcons.Mean(px, 512, x, y, 2) is var c && c != 0 ? c : Far(x, y, 2, 2);
            }
            for (int i = 0; i < px.Length; i++)
            {
                px[i] = px[i] >> 24 == 0 ? Far(i % 512, i / 512, 2, 2) : px[i];
            }
            return new Shot(small, px);
        });
    }

    // ---- where is what

    private static (int X, int Y) Room(int x, int y) => ((Blueprint.Left + 2 * x) * 8, (Blueprint.TopRow + 2 * y) * 8);

    // the corner of the close-up, in room pixels: the cursor is in its middle
    private (int X, int Y) Near()
    {
        var (x, y) = Room(_x, _y);
        return (Math.Clamp(x + 8 - _board.W / 2, 0, 512 - _board.W), Math.Clamp(y + 8 - _board.H / 2, 0, 512 - _board.H));
    }

    private (int X, int Y) OnBoard(int roomX, int roomY)
    {
        if (_near)
        {
            var (left, top) = Near();
            return (_board.X + roomX - left, _board.Y + roomY - top);
        }
        return (_board.X + (roomX - FromX) / 2, _board.Y + (roomY - _top) / 2);
    }

    // the half square under this pixel of the page
    private (int X, int Y) Under(int px, int py)
    {
        var (left, top) = _near ? Near() : (FromX, _top);
        int by = _near ? 1 : 2;
        var (w, h) = Size(_hand);
        int room = 16, x = left + (px - _board.X) * by - Blueprint.Left * 8 - (_hand.Ground != null ? 0 : (w - 1) * 8), y = top + (py - _board.Y) * by - Blueprint.TopRow * 8 - (_hand.Ground != null ? 0 : (h - 1) * 8);
        return ((int)MathF.Floor(x / (float)room), (int)MathF.Floor(y / (float)room));
    }

    private void DrawBoard(Canvas canvas)
    {
        if (Here is not { } floor)
        {
            // (the lawn the tower will stand on)
            canvas.DrawPixels(_board.W, _board.H, (x, y) => LandView.Mix(_land[0][(1640 + y) * LandView.Side + 2048 - _board.W / 2 + x], 0xff401c10, 60) | 0xff000000, _board.X, _board.Y);
            Write(canvas, "Nothing yet.", _board.X + _board.W / 2, _board.Y + _board.H / 2 - 8, White);
            return;
        }
        var shot = _shots.GetValueOrDefault((floor, _floor % 2 == 1)) ?? _last;
        if (shot != null)
        {
            _last = shot;
            if (_near)
            {
                var (left, top) = Near();
                canvas.DrawPixels(_board.W, _board.H, (x, y) => shot.Large[(y + top) * 512 + x + left], _board.X, _board.Y);
            }
            else
            {
                int skip = (_top - FromY) / 2;
                canvas.DrawPixels(_board.W, _board.H, (x, y) => shot.Small[(y + skip) * Wide + x], _board.X, _board.Y);
            }
        }
        foreach (var thing in floor.Things.OrderBy(t => t.Y))
        {
            Staff(canvas, thing);
        }
        // what the inspector means
        if (Words(_floor) is { } words && _frame % 40 < 26)
        {
            foreach (var word in words)
            {
                if (word.X >= 0)
                {
                    var (rx, ry) = Room(word.X, word.Y);
                    var (x, y) = OnBoard(rx + 8, ry + 8);
                    Mark(canvas, x - 4, y - 5, word.Bad);
                }
            }
        }
        if (_view == View.Board)
        {
            Cursor(canvas);
        }
    }

    // who and what is not in the floor's own picture
    private void Staff(Canvas canvas, BlueThing thing)
    {
        if (BuildItems.Of(thing) is not { } item || (item.Thing is not (Thing.Foe or Thing.Captain or Thing.Boss or Thing.Lamp or Thing.Plate or Thing.Key or Thing.Gerald)))
        {
            return;
        }
        Show(canvas, item, thing.X, thing.Y);
    }

    private void Show(Canvas canvas, BuildItem item, int x, int y)
    {
        bool alone = item.Thing is Thing.Captain or Thing.Boss;
        var picture = item.Thing == Thing.Boss ? BuildIcons.BossOf(item.Kind) : item.Thing == Thing.Gerald ? GeraldArt.Whole() : BuildIcons.Of(item, Here?.Look ?? 0);
        if (picture == null)
        {
            return;
        }
        var (rx, ry) = alone ? (248, 264) : Room(x, y);
        var (w, h) = item.Ground != null || item.Thing == Thing.Star ? (32, 32) : alone ? (16, 16) : (Size(item).W * 16, Size(item).H * 16);
        if (item.Thing == Thing.Star)
        {
            (rx, ry) = (rx - 8, ry - 8);
        }
        int lift = item.Thing == Thing.Gerald ? 14 : item.Thing == Thing.Foe ? 1 : 0;
        bool large = item.Ground != null || item.Thing == Thing.Star;   // (their icons are half as large already)
        var (left, top) = OnBoard(rx + w / 2, ry + h - lift);
        if (_near)
        {
            int by = large ? 2 : 1;
            canvas.DrawImage(picture, 0, left - picture.Width * by / 2, top - picture.Height * by, by);
        }
        else
        {
            var small = large ? picture : Smaller(picture);
            canvas.DrawImage(small, 0, left - small.Width / 2, top - small.Height);
        }
    }

    private static readonly Dictionary<ModImage, ModImage> s_small = new();

    private static ModImage Smaller(ModImage of) => s_small.TryGetValue(of, out var small) ? small : s_small[of] = BuildIcons.Half(of);

    private static void Mark(Canvas canvas, int x, int y, bool bad)
    {
        var ink = new Color(24, 12, 20);
        canvas.FillRect(x + 1, y, 6, 10, ink);
        canvas.FillRect(x, y + 1, 8, 8, ink);
        canvas.FillRect(x + 1, y + 1, 6, 8, bad ? new Color(232, 72, 64) : new Color(240, 184, 56));
        canvas.FillRect(x + 3, y + 2, 2, 4, Color.White);
        canvas.FillRect(x + 3, y + 7, 2, 1, Color.White);
    }

    private void Cursor(Canvas canvas)
    {
        var (w, h) = Size(_hand);
        bool alone = _hand.Thing is Thing.Captain or Thing.Boss;
        var (rx, ry) = Room(_x, _y);
        var (x, y) = OnBoard(rx, ry);
        int unit = _near ? 16 : 8;
        int there = Here == null ? -1 : BuildWork.ThingAt(Here, _x, _y);
        if (_whyNot == null && !_same && there < 0 && _frame % 32 < 22)
        {
            Show(canvas, _hand, _x, _y);   // (how it would stand there)
        }
        var color = _whyNot == null && !_same ? new Color(128, 240, 136) : there >= 0 || _same ? new Color(248, 208, 88) : new Color(240, 104, 88);
        if (there >= 0 && !alone)
        {
            // (round what stands there: B picks it up)
            var thing = Here.Things[there];
            var size = Solids.Board(thing.What);
            if (thing.What is not (Thing.Captain or Thing.Boss))
            {
                var at = Room(thing.X, thing.Y);
                ((x, y), (w, h)) = (OnBoard(at.X, at.Y), size);
            }
        }
        int beat = _frame / 12 % 2;
        Corners(canvas, x - 1 - beat, y - 1 - beat, w * unit + 2 + 2 * beat, h * unit + 2 + 2 * beat, color);
    }

    // four corners with a dark edge: what is inside stays clear
    private static void Corners(Canvas canvas, int x, int y, int w, int h, Color color)
    {
        int arm = Math.Max(3, Math.Min(w, h) / 3);
        var ink = new Color(16, 12, 24);
        for (int pass = 0; pass < 2; pass++)
        {
            int o = pass == 0 ? 1 : 0;
            var c = pass == 0 ? ink : color;
            foreach (var (cx, cy) in (ReadOnlySpan<(int, int)>)[(0, 0), (1, 0), (0, 1), (1, 1)])
            {
                int left = cx == 0 ? x : x + w - arm, up = cy == 0 ? y : y + h - 1;
                canvas.FillRect(left - o, up - o, arm + 2 * o, 1 + 2 * o, c);
                int side = cx == 0 ? x : x + w - 1, from = cy == 0 ? y : y + h - arm;
                canvas.FillRect(side - o, from - o, 1 + 2 * o, arm + 2 * o, c);
            }
        }
    }
}
