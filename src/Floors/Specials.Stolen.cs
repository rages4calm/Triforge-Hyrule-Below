using Triforge.Api;

namespace HyruleBelow;

/// A piece of Hyrule as it lies on a storey (Storey.Stolen). Places are tiles of the storey (left upper of 2 x 2).
internal sealed class StolenPiece
{
    /// No tile of the piece: the tower's own floor there.
    public const byte None = 255;

    public StolenPlace Place;

    /// Its left upper tile on the storey.
    public int X, Y;

    /// What each of the storey's tiles does (TileBehavior); None outside of the piece.
    public readonly byte[] Kinds = new byte[4096];

    public readonly List<(int X, int Y)> Residents = new();

    /// The label the thief left, on the tower's floor beside the shaft.
    public (int X, int Y) Label;

    /// What somebody has hidden: under a bush or a stone (Under), or it lies in the open.
    public (int X, int Y) Purse;
    public bool Under;

    /// The view draws this tile: the piece, and the row of floor before it, on which its cut edge shows.
    public bool Covers(int tile) => (tile & 63) is var x && x >= X && x < X + Place.Width && tile >> 6 is var y && y >= Y - 1 && y < Y + Place.Height;

    public TileBehavior? KindAt(int tile) => Kinds[tile] == None ? null : (TileBehavior)Kinds[tile];

    /// The piece into the storey's picture (512 pixels wide), with an edge of earth where it was cut off.
    public void Paint(uint[] px)
    {
        var from = Place.Pixels;
        int w = Place.Width * 8, h = Place.Height * 8;
        for (int y = 0; y < h; y++)
        {
            Array.Copy(from, y * w, px, (Y * 8 + y) * 512 + X * 8, w);
        }
        uint line = LandView.Rgb(30, 20, 14), earth = LandView.Rgb(112, 74, 42), deep = LandView.Rgb(78, 50, 30);
        for (int x = 0; x < w; x++)
        {
            int thick = 3 + ((x / 5 * 7 + x / 11 * 5) % 3 + (x % 5 == 0 ? 0 : 1)) / 2;   // (a spade is not a ruler)
            for (int k = 0; k < thick + 2; k++)
            {
                int at = (Y * 8 - 1 - k) * 512 + X * 8 + x;
                px[at] = k == 0 ? line : k < thick ? (x * 3 + k * 5) % 7 < 2 ? deep : earth : k == thick ? line : LandView.Mix(px[at], 0xff000000, 90);
            }
        }
    }
}

internal sealed partial class Storey
{
    /// A piece of Hyrule lies here (floors 12, 32, 52, 72, 92); null: none.
    public StolenPiece Stolen;
}

internal static partial class Specials
{
    /// A walled hall: a strip of the tower's floor at the stairs with a shaft to look down, and before it the piece, from wall to wall.
    private static Storey StolenOwn(ulong seed, int floor, Storeys.Section q)
    {
        if (StolenPlaces.For(seed, floor) is not { } place)
        {
            return null;
        }
        const int N = Storey.N, Left = 8, Wide = 48, Bottom = 54;
        int top = Bottom - place.Height;
        var s = new Storey { Look = q.Look, Name = "stolen " + place.Name };
        s.Hall(Left, Storeys.Top + 4, Wide, Bottom - Storeys.Top - 4).Walls();
        var piece = new StolenPiece { Place = place, X = Left, Y = top };
        Array.Fill(piece.Kinds, StolenPiece.None);

        // a shaft in the strip, as wide as there is room, and the label where he sees it as he comes up
        bool Beside(int from, int to, int stairs) => to <= stairs - 1 || from >= stairs + 5;
        bool Room(int from, int to) => from >= Left && to <= Left + Wide && Beside(from, to, q.A) && Beside(from, to, q.B);
        var shafts = Enumerable.Range(Left + 1, Wide - 1).SelectMany(x => Enumerable.Range(6, 15).Select(w => (X: x, Wide: w))).Where(h => Room(h.X - 1, h.X + h.Wide + 1)).ToList();
        var shaft = shafts.OrderByDescending(h => h.Wide).ThenBy(h => Math.Abs(h.X + h.Wide / 2 - 32)).ThenBy(h => h.X).FirstOrDefault();
        if (shaft.Wide > 0)
        {
            s.Hole(shaft.X, Storeys.Top + 5, shaft.Wide, top - 3 - Storeys.Top - 5);
        }
        var labels = Enumerable.Range(Left + 1, Wide - 3).Where(x => Room(x, x + 2) && (shaft.Wide == 0 || x + 3 <= shaft.X || x >= shaft.X + shaft.Wide + 1)).ToList();
        if (labels.Count > 0)
        {
            piece.Label = (labels.MinBy(x => Math.Abs(x - q.A - 1)), Storeys.Top + 5);
            Shut(piece.Label);
        }
        s.StairsUp(q.B, Storeys.Top);
        s.StairsDown(q.A, Storeys.Top);
        s.Ledge();

        // where he gets with what is in his way (bush, stone: false) and without it (true)
        var start = (X: q.A + 1, Y: Storeys.Top + 6);
        var now = Walks(false);
        var later = Walks(true);
        for (int y = 0; y < place.Height; y++)
        {
            for (int x = 0; x < Wide; x++)
            {
                int t = (top + y) * N + Left + x, kind = place.KindAt(x, y);
                bool free = IsFree(kind), loose = IsLoose(kind);
                piece.Kinds[t] = (byte)(free && (now[t] || later[t]) ? kind == 0x48 ? 0 : kind : loose ? kind : (int)TileBehavior.Solid);
                if (!free || !now[t])
                {
                    s.Solid.Add(t);
                }
            }
        }

        // who lives there, and what he has hidden: with room all round, in nobody's way
        var r = new Rng(seed, floor, Rng.Purpose("stolen people"));
        foreach (var _ in place.Residents)
        {
            if ((Spot(r, 3, 2, 12) ?? Spot(r, 2, 2, 7)) is { } at)
            {
                piece.Residents.Add(at);
                Shut(at);
            }
        }
        var covers = new List<(int X, int Y)>();
        for (int y = 0; y < place.Height; y += 2)
        {
            for (int x = 0; x < Wide; x += 2)
            {
                int t = (top + y) * N + Left + x;
                bool same = new[] { t, t + 1, t + N, t + N + 1 }.All(i => piece.Kinds[i] is 0x50 or 0x51);
                if (same && later[t] && new[] { t - 1, t + 2, t - N, t + 2 * N }.Any(i => now[i]))
                {
                    covers.Add((Left + x, top + y));
                }
            }
        }
        piece.Under = covers.Count > 0;
        piece.Purse = covers.Count > 0 ? r.Of(covers) : Spot(r, 0, 0, 8) ?? (0, 0);
        s.Stolen = piece;

        if (!s.Whole(out _))
        {
            throw new Exception($"no way through {place.Name} {seed}/{floor}");   // (proven in the lab for all of them)
        }
        for (int t = 0, k = 0; t < N * N && s.Foes.Count < 8; t++)
        {
            if (t >> 6 > top + 2 && s.Reached[t] && ++k % 97 == 0)
            {
                s.Foes.Add((t & 63, t >> 6));
            }
        }
        return s;

        static bool IsFree(int kind) => kind is 0 or 0x48 or 0x40 or 0x09 or 0x22;
        static bool IsLoose(int kind) => kind is >= 0x50 and <= 0x53 or >= 0x55 and <= 0x57;

        void Shut((int X, int Y) at)
        {
            s.Put(at.X, at.Y, 2, 2);
            for (int k = 0; k < 4; k++)
            {
                piece.Kinds[(at.Y + k / 2) * N + at.X + k % 2] = (byte)TileBehavior.Solid;
            }
        }

        // the tiles his two by two can cover from the stairs on
        bool[] Walks(bool without)
        {
            bool Free(int x, int y)
            {
                int t = y * N + x;
                if (y < top || x < Left || x >= Left + Wide || y >= Bottom)
                {
                    return s.At(x, y) == Storey.Floor && !s.Rim.Contains(t) && !s.Body.Contains(t);
                }
                int kind = place.KindAt(x - Left, y - top);
                return IsFree(kind) || without && IsLoose(kind);
            }
            bool Stands(int x, int y) => Free(x, y) && Free(x + 1, y) && Free(x, y + 1) && Free(x + 1, y + 1);
            var covered = new bool[N * N];
            var seen = new bool[N * N];
            var next = new Queue<(int X, int Y)>();
            next.Enqueue(start);
            seen[start.Y * N + start.X] = true;
            while (next.TryDequeue(out var at))
            {
                for (int k = 0; k < 4; k++)
                {
                    covered[(at.Y + k / 2) * N + at.X + k % 2] = true;
                }
                foreach (var (x, y) in new[] { (at.X + 1, at.Y), (at.X - 1, at.Y), (at.X, at.Y + 1), (at.X, at.Y - 1) })
                {
                    if (!seen[y * N + x] && Stands(x, y))
                    {
                        seen[y * N + x] = true;
                        next.Enqueue((x, y));
                    }
                }
            }
            return covered;
        }

        // room: so many free tiles round it, if there are some such places; least: never fewer (with two he still gets by)
        (int X, int Y)? Spot(Rng chance, int room, int least, int apart)
        {
            var places = new List<(int X, int Y)>();
            for (; room >= least && places.Count < 6; room--)
            {
                places.Clear();
                for (int y = top + 3; y < Bottom - 3; y++)
                {
                    for (int x = Left + 2; x < Left + Wide - 3; x++)
                    {
                        bool free = piece.Residents.All(p => Math.Abs(p.X - x) + Math.Abs(p.Y - y) >= apart);
                        for (int j = y - room; j < y + 2 + room && free; j++)
                        {
                            for (int i = x - room; i < x + 2 + room && free; i++)
                            {
                                free = now[j * N + i] && !s.Body.Contains(j * N + i) && !s.Solid.Contains(j * N + i);
                            }
                        }
                        if (free)
                        {
                            places.Add((x, y));
                        }
                    }
                }
            }
            return places.Count == 0 ? null : chance.Of(places);
        }
    }
}
