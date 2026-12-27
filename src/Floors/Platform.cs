using Triforge.Api;

namespace HyruleBelow;

/// An open platform (a boss's, a star's, a cloud's): squares of 32 x 32 pixels fall out of it and come up again, and a
/// garden can grow over it. Its floor's picture and what its tiles do for Link always change together.
internal sealed class Platform
{
    public const int Size = 32;
    private const uint Grass = 0xff4a9c4a, Front = 0xffb8f0a0;

    private sealed class Loose { public uint[] Px; public float X, Y; public int Age; }
    private sealed class Rising { public int X, Y, Age; }

    private readonly Floor _floor;
    private readonly StoreyDraw.Drawn _drawn;
    private readonly uint[] _world;
    private readonly uint[] _whole;    // the bare stone with all its squares
    private readonly uint[] _garden;
    private readonly HashSet<int> _grown = new();
    private readonly List<Loose> _loose = new();
    private readonly List<Rising> _rising = new();
    private uint[] _stone;             // the bare stone as it is now
    private int _growing = -1;
    private int _fromX, _fromY;

    public Platform(Floor floor, StoreyDraw.Drawn drawn, uint[] stone, uint[] garden, uint[] world)
    {
        _floor = floor;
        _drawn = drawn;
        _world = world;
        _stone = stone;
        _whole = (uint[])stone.Clone();
        _garden = garden;
        Grown = floor.Record.Open;
        // a floor whose second set of squares is not there at first
        foreach (var (x, y) in floor.Storey.Gaps)
        {
            Missing.Add((x, y));
            Square(x, y, Storey.Pit);
        }
        _dirty = floor.Storey.Gaps.Count > 0;
    }

    public static bool IsOne(Storey storey) => storey.Name is "roof" or "star" or "cloud";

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

    /// This square falls away now. Floor.Break.
    public void Break(int x, int y)
    {
        if (Missing.Contains((x, y)))
        {
            return;
        }
        var piece = new uint[Size * Size];
        for (int j = 0; j < Size; j++)
        {
            Array.Copy(_floor.Level.Px, (y + j) * 512 + x, piece, j * Size, Size);
        }
        _loose.Add(new Loose { Px = piece, X = x, Y = y });
        Missing.Add((x, y));
        Square(x, y, Storey.Pit);
        Redraw();
    }

    /// This square comes up again, after some frames. Floor.Rise.
    public void Rise(int x, int y, int after)
    {
        if (Missing.Contains((x, y)) && !_rising.Exists(r => r.X == x && r.Y == y))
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
            piece.Age++;
            float deep = piece.Age < 10 ? 0 : .055f * (piece.Age - 10) * (piece.Age - 10);
            if (deep > view.Step - 4 && view.Levels.Count > 1 && view.Levels[1].Foot[Math.Clamp((int)piece.Y + 16, 0, 511) * 512 + Math.Clamp((int)piece.X + 16, 0, 511)] == 1)
            {
                piece.Age = 999;   // (it lies on the floor below: gone)
                continue;
            }
            float shake = piece.Age < 10 ? piece.Age % 4 / 2 : 0;
            view.Things.Add(new(piece.Px, Size, Size, piece.X + shake, piece.Y, Math.Max(.6f, deep), 1, Math.Min(200, (int)(deep * .12f)), 0xffb0a090));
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
            float deep = 150 * MathF.Pow(1 - t, 2.2f) - 3 * MathF.Sin(t * MathF.PI) * t;
            var piece = new uint[Size * Size];
            for (int j = 0; j < Size; j++)
            {
                Array.Copy(_whole, (square.Y + j) * 512 + square.X, piece, j * Size, Size);
            }
            view.Things.Add(new(piece, Size, Size, square.X, square.Y, Math.Max(.6f, deep), 1, (int)(150 * (1 - t)), 0xfffff0d8));
        }
    }

    // what this square is, in the plan and for Link
    private void Square(int x, int y, byte cell)
    {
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

    // the bare stone again, with the rims where its squares now end
    private void Redraw()
    {
        _dirty = false;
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
        foreach (int tile in storey.Lawn)
        {
            if (_grown.Contains(tile))
            {
                continue;
            }
            int tx = tile % 64 * 8, ty = tile / 64 * 8;
            float far = Far(tx + 4, ty + 4);
            // no hedge grows over Link: grass, until he steps aside
            bool wait = storey.Solid.Contains(tile) && Math.Abs(tx + 4 - (lx + 8)) < 30 && Math.Abs(ty + 4 - (ly + 16)) < 30;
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
