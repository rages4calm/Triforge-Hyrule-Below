using Triforge.Api;

namespace HyruleBelow;

/// A floor whose squares fall and come up again: an open platform (a boss's: squares of 32 x 32 pixels,
/// and a garden can grow over it) or a room with a trick (Storey.Squares, of Storey.Grain pixels each).
/// Its floor's picture and what its tiles do for Link always change together.
internal sealed class Platform
{
    private const uint Grass = 0xff4a9c4a, Front = 0xffb8f0a0;
    private const int Shakes = 10;     // a square that gives way shakes so long, and still carries him

    private sealed class Loose { public uint[] Px; public float X, Y; public int Age; }
    private sealed class Rising { public uint[] Px; public int X, Y, Age; }

    private readonly Floor _floor;
    private readonly StoreyDraw.Drawn _drawn;
    private readonly uint[] _world;
    private readonly uint[] _whole;    // the bare stone with all its squares
    private readonly bool _room;       // a room with a trick: only its squares and what is beside them ever changes
    private readonly HashSet<int> _changed = new();   // tiles to draw again
    private readonly uint[] _garden;
    private readonly HashSet<int> _grown = new();
    private readonly List<Loose> _loose = new();
    private readonly List<Rising> _rising = new();
    private uint[] _stone;             // the bare stone as it is now
    private int _growing = -1;
    private int _fromX, _fromY;

    public Platform(Floor floor, StoreyDraw.Drawn drawn, uint[] stone, uint[] garden, uint[] whole, uint[] world)
    {
        _floor = floor;
        _drawn = drawn;
        _world = world;
        _stone = stone;
        _room = floor.Storey.Loose.Count > 0;
        _whole = _room || whole != stone ? whole : (uint[])stone.Clone();
        _garden = garden;
        Grown = _room || floor.IsGarden;
        Size = floor.Storey.Grain;
        // a floor whose second set of squares is not there at first
        foreach (var (x, y) in floor.Storey.Gaps)
        {
            Missing.Add((x, y));
            Square(x, y, Storey.Pit);
        }
        _dirty = !_room && floor.Storey.Gaps.Count > 0;   // (a room's picture was drawn without them)
        _changed.Clear();
    }

    public static bool IsOne(Storey storey) => storey.Name == "roof" || storey.Loose.Count > 0;

    /// The side of a square, in pixels.
    public int Size { get; }

    /// The garden stands: its trees and hedges are walls now.
    public bool Grown { get; private set; }

    /// How many frames it has been growing, and from where (room pixels); -1: it does not grow.
    public int Growing => _growing;
    public int FromX => _fromX;
    public int FromY => _fromY;

    /// The squares that are missing now (left upper corners).
    public List<(int X, int Y)> Missing { get; } = new();

    /// Squares are on their way up or about to come.
    public bool IsRising => _rising.Count > 0;

    /// Something that stands here looks different now (an opened chest): drawn has changed the tiles, these are painted again.
    public void Again(Action<ushort[]> change, IEnumerable<int> tiles)
    {
        change(_drawn.Tiles);
        _changed.UnionWith(tiles);
        Redraw();
    }

    /// The missing squares that are holes by now, without the ones that still shake.
    public IEnumerable<(int X, int Y)> Open => Missing.Where(m => !_loose.Exists(l => l.Age < Shakes && (int)l.X == m.X && (int)l.Y == m.Y));

    /// It counts as missing and still shakes: a moment later it is a hole.
    public bool IsLoose(int x, int y)
    {
        foreach (var one in _loose)
        {
            if (one.Age < Shakes && (int)one.X == x && (int)one.Y == y)
            {
                return true;
            }
        }
        return false;
    }

    /// This square falls away now: it shakes, then the hole, its picture and what falls come in the same frame. Floor.Break.
    public void Break(int x, int y)
    {
        if (Missing.Contains((x, y)))
        {
            return;
        }
        _loose.Add(new Loose { Px = Piece(_floor.Level.Px, x, y), X = x, Y = y });
        Missing.Add((x, y));
    }

    /// All squares as they are when he comes here, at once and unseen.
    public void Restore()
    {
        Whole();
        if (_changed.Count > 0 || !_room)
        {
            Redraw();
        }
    }

    /// The same without the picture. Needed before the picture is thrown away, too: the plan and what each tile does stay for
    /// the whole climb, and the next picture would show floor where there still is a hole.
    public void Whole()
    {
        _loose.Clear();
        _rising.Clear();
        var gaps = _floor.Storey.Gaps;
        foreach (var (x, y) in Missing.Where(m => !gaps.Contains(m)).ToArray())
        {
            Missing.Remove((x, y));
            Square(x, y, Storey.Floor);
        }
        foreach (var (x, y) in gaps.Where(g => !Missing.Contains(g)))
        {
            Missing.Add((x, y));
            Square(x, y, Storey.Pit);
        }
    }

    // what falls or comes up: of a room's square only the tiles that belong to it and not the foot it leaves at a wall
    private uint[] Piece(uint[] from, int x, int y)
    {
        var piece = new uint[Size * Size];
        var storey = _floor.Storey;
        for (int j = 0; j < Size; j++)
        {
            for (int i = 0; i < Size; i++)
            {
                int tile = (y + j >> 3) * 64 + (x + i >> 3);
                if (!_room || storey.Kind[tile] != 0 && !storey.Ledges.Contains(tile))
                {
                    piece[j * Size + i] = from[(y + j) * 512 + x + i];
                }
            }
        }
        return piece;
    }

    /// This square comes up again, after some frames. Floor.Rise.
    public void Rise(int x, int y, int after)
    {
        if (_rising.Find(r => r.X == x && r.Y == y) is { } waits)
        {
            waits.Age = Math.Max(waits.Age, -after);   // (it comes sooner than it would have)
        }
        else if (Missing.Contains((x, y)))
        {
            _rising.Add(new Rising { X = x, Y = y, Age = -after });
        }
    }

    /// The garden grows from this place on. Floor.Grow.
    public void Grow(int x, int y)
    {
        if (_growing >= 0 || Grown)
        {
            return;
        }
        _growing = 0;
        (_fromX, _fromY) = (x, y);
        _floor.Record.Open = true;
    }

    private bool _dirty;

    /// Every frame he is on this floor.
    public void Frame(TowerView view)
    {
        Fall(view);
        ComeUp(view);
        if (_dirty)
        {
            Redraw();
        }
        if (_growing >= 0)
        {
            GrowOn();
        }
    }

    private void Fall(TowerView view)
    {
        foreach (var piece in _loose)
        {
            if (++piece.Age < Shakes)
            {
                view.Things.Add(new(piece.Px, Size, Size, piece.X + piece.Age % 4 / 2, piece.Y, 0, 1, 0, 0));
                continue;
            }
            if (piece.Age == Shakes)
            {
                Square((int)piece.X, (int)piece.Y, Storey.Pit);
                _dirty = true;
            }
            int since = piece.Age - Shakes;
            float deep = 3 + 1.4f * since + .16f * since * since;   // (he falls with it: it may not seem to stay, so it is dark at once too)
            if (deep > view.Step - 4 && view.Levels.Count > 1 && view.Levels[1].Foot[Math.Clamp((int)piece.Y + Size / 2, 0, 511) * 512 + Math.Clamp((int)piece.X + Size / 2, 0, 511)] == 1)
            {
                piece.Age = 999;   // (it lies on the floor below: gone)
                continue;
            }
            view.Things.Add(new(piece.Px, Size, Size, piece.X, piece.Y, deep, 1, Math.Max(view.Gloom.Much, Math.Min(190, 80 + (int)deep)), view.Gloom.Much > 0 ? view.Gloom.Color : 0xff201a26));
        }
        _loose.RemoveAll(piece => piece.Age > 170);
    }

    private void ComeUp(TowerView view)
    {
        const int frames = 26;
        for (int k = _rising.Count - 1; k >= 0; k--)
        {
            var square = _rising[k];
            square.Age++;
            if (square.Age < 0)
            {
                continue;
            }
            if (square.Age >= frames)
            {
                _rising.RemoveAt(k);
                Missing.Remove((square.X, square.Y));
                Square(square.X, square.Y, Storey.Floor);
                _dirty = true;
                continue;
            }
            float t = square.Age / (float)frames;
            float deep = 150 * MathF.Pow(1 - t, 1.4f);   // (seen on its way until it is there: before that it does not carry him)
            square.Px ??= Piece(_whole, square.X, square.Y);
            view.Things.Add(new(square.Px, Size, Size, square.X, square.Y, Math.Max(.6f, deep), 1, Math.Max(view.Gloom.Much, (int)(150 * (1 - t))), view.Gloom.Much > 0 ? view.Gloom.Color : 0xfffff0d8));
        }
    }

    // what this square is, in the plan and for Link
    private void Square(int x, int y, byte cell)
    {
        if (_room)
        {
            var storey = _floor.Storey;
            foreach (int t in storey.TilesOf(x, y))
            {
                storey.Lay(t, cell);
                for (int k = 0; k < 9; k++)
                {
                    int n = t + (k / 3 - 1) * 64 + k % 3 - 1;
                    if (storey.Loose.Contains(n))
                    {
                        _changed.Add(n);
                    }
                    else if (storey.At(n & 63, n >> 6) == Storey.Wall)
                    {
                        _floor.Tile(n, null);   // (the wall's foot)
                    }
                }
                _floor.Tile(t, cell == Storey.Floor ? TileBehavior.Floor : TileBehavior.Pit);
            }
            _floor.Restand();
            return;
        }
        for (int j = y / 8; j < (y + Size) / 8; j++)
        {
            for (int i = x / 8; i < (x + Size) / 8; i++)
            {
                _floor.Storey.M[j * 64 + i] = cell;
                _floor.Tile(j * 64 + i, cell == Storey.Floor ? TileBehavior.Floor : TileBehavior.Pit);
            }
        }
        _floor.Restand();
    }

    /// Its squares were set from outside (a snapshot): the picture follows.
    public void Repaint()
    {
        if (_room)
        {
            foreach (var (x, y) in Missing)
            {
                foreach (int t in _floor.Storey.TilesOf(x, y))
                {
                    _changed.UnionWith(Enumerable.Range(0, 9).Select(k => t + (k / 3 - 1) * 64 + k % 3 - 1).Where(n => _floor.Storey.Loose.Contains(n)));
                }
            }
        }
        Redraw();
    }

    // the bare stone again, with the rims where its squares now end
    private void Redraw()
    {
        _dirty = false;
        if (_room)
        {
            var level = _floor.Level;
            StoreyDraw.Patch(_floor.Storey, _drawn, level.Px, _changed);
            foreach (int tile in _changed)
            {
                TowerView.Mend(level, tile, TowerView.Beyond(_floor.Storey.M, tile));
            }
            _changed.Clear();
            return;
        }
        _stone = StoreyDraw.Picture(_floor.Storey, _drawn, _world, false);
        foreach (int tile in _floor.Storey.Lawn)
        {
            if (!_grown.Contains(tile))
            {
                Copy(_stone, tile);
            }
        }
    }

    private void Copy(uint[] from, int tile)
    {
        var level = _floor.Level;
        for (int y = 0; y < 8; y++)
        {
            int i = (tile / 64 * 8 + y) * 512 + tile % 64 * 8;
            Array.Copy(from, i, level.Px, i, 8);
        }
        TowerView.Mend(level, tile, TowerView.Beyond(_floor.Storey.M, tile));
    }

    // grass first, from where he fell; what stands on it comes up behind the front
    private void GrowOn()
    {
        int n = _growing++;
        float grass = 2.3f * n, tall = 2.0f * (n - 34);
        bool all = true;
        var storey = _floor.Storey;
        var level = _floor.Level;
        var (lx, ly) = _floor.LinkAt;
        // on the ledge at its side: that side's hedge waits until he has come in, or he would be shut out
        var inside = _floor.Inside();
        bool isOut = !inside.Contains((ly + 8 >> 3) * 64 + (lx >> 3)) && !inside.Contains((ly + 15 >> 3) * 64 + (lx + 7 >> 3));
        foreach (int tile in storey.Lawn)
        {
            if (_grown.Contains(tile))
            {
                continue;
            }
            int tx = tile % 64 * 8, ty = tile / 64 * 8;
            float far = Far(tx + 4, ty + 4);
            // no hedge grows over Link: grass, until he steps aside
            bool wait = storey.Solid.Contains(tile) && Math.Abs(tx + 4 - (lx + 8)) < (isOut ? 64 : 30) && (isOut || Math.Abs(ty + 4 - (ly + 16)) < 30);
            if (tall > far + 30 && !wait)
            {
                Copy(_garden, tile);
                _grown.Add(tile);
                _floor.Tile(tile, storey.Solid.Contains(tile) ? TileBehavior.Solid : TileBehavior.Floor);
                continue;
            }
            all = false;
            if (grass < far - 24)
            {
                continue;
            }
            for (int k = 0; k < 64; k++)
            {
                int x = tx + k % 8, y = ty + k / 8, i = y * 512 + x;
                float d = Far(x, y) + (Grain(x >> 1, y >> 1) & 15);
                if (grass > d)
                {
                    uint grown = _garden[i];
                    level.Px[i] = grass - d < 5 ? Front : !wait && (grown == Grass || tall > d) ? grown : Grass;
                }
            }
            TowerView.Mend(level, tile, TowerView.Beyond(storey.M, tile));
        }
        if (all)
        {
            _growing = -1;
            Grown = true;
            _floor.Restand();
        }
        float Far(float x, float y) => MathF.Sqrt((x - _fromX) * (x - _fromX) + (y - _fromY) * (y - _fromY));
    }

    private static int Grain(int x, int y)
    {
        uint h = (uint)(x * 374761393 + y * 668265263);
        h = (h ^ h >> 13) * 1274126177;
        return (int)(h ^ h >> 16) & 0x7fffffff;
    }
}
