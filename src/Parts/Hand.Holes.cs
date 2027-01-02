using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow;

// A square the hand loosens: it cracks and shakes for a second and still carries, then it falls, and after a while it comes up again.
// It works on any plain floor: the view takes the square and the tiles around it over from the game, and gives them back.
internal sealed partial class Hand
{
    private const int Side = 32, Reach = 24, Stays = 420, Comes = 26;   // pixels; so far from where it points a square is looked for; frames

    private sealed class Hole
    {
        public int X, Y;          // left upper corner, room pixels
        public int Age, Shakes;
        public ushort[] Words;    // what the game draws on these tiles (the square and one tile around it)
        public uint[] Piece;      // what falls
        public bool Open;
    }

    private readonly List<Hole> _holes = new();
    private StoreyDraw.Drawn _drawn;
    private Floor _drawnOf;

    private readonly Dictionary<(int X, int Y), bool> _spared = new();   // squares that were asked for, and the answer with the holes of now

    // the floor's own picture under what was changed (of a picture, not of the game: no snapshot has it)
    private static readonly ConditionalWeakTable<TowerView.Level, Dictionary<int, uint[]>> s_kept = new();

    /// So many squares may be away at once.
    private static int MostHoles(Floor floor) => 1 + Math.Min(2, floor.Number / 30);

    private static IEnumerable<int> TilesOf(Hole hole, bool ring)
    {
        int x = hole.X >> 3, y = hole.Y >> 3, more = ring ? 1 : 0;
        for (int j = y - more; j < y + 4 + more; j++)
        {
            for (int i = x - more; i < x + 4 + more; i++)
            {
                yield return j * 64 + i;
            }
        }
    }

    /// The square nearest to this place that can fall without cutting anybody off. False: none near enough (then the one under it).
    private bool Square(Floor floor, int x, int y, out int sx, out int sy)
    {
        (sx, sy) = ((x - Side / 2 + 4) & ~7, (y - Side / 2 + 4) & ~7);
        int bx = sx, by = sy;
        for (int ring = 0; ring * 8 <= Reach; ring++)
        {
            (int X, int Y)? best = null;
            int least = int.MaxValue;
            for (int j = -ring; j <= ring; j++)
            {
                for (int i = -ring; i <= ring; i++)
                {
                    if (Math.Max(Math.Abs(i), Math.Abs(j)) != ring)
                    {
                        continue;
                    }
                    int tx = bx + i * 8, ty = by + j * 8, far = (tx + 16 - x) * (tx + 16 - x) + (ty + 16 - y) * (ty + 16 - y);
                    if (far < least && MayFall(floor, tx, ty))
                    {
                        (least, best) = (far, (tx, ty));
                    }
                }
            }
            if (best is { } at && Spared(floor, at.X, at.Y))
            {
                (sx, sy) = at;
                return true;
            }
        }
        return false;
    }

    private bool MayFall(Floor floor, int x, int y)
    {
        if (x < 16 || y < 16 || x > 464 || y > 464 || !floor.Storey.IsPlain(x >> 3, y >> 3) || _holes.Exists(h => Math.Abs(h.X - x) < Side + 24 && Math.Abs(h.Y - y) < Side + 24))
        {
            return false;
        }
        foreach (var (kx, ky) in Kept(floor))
        {
            if (kx + 24 > x && kx - 8 < x + Side && ky + 24 > y && ky - 8 < y + Side)
            {
                return false;
            }
        }
        return true;
    }

    // what the floor's goal needs stays where it is (left upper corners of 2 x 2 tiles, room pixels)
    private IEnumerable<(int X, int Y)> Kept(Floor floor)
    {
        if (Tower.Part<Goals>().SetupOf(floor) is not { } setup)
        {
            yield break;
        }
        foreach (var (x, y) in setup.Lamps.Concat(setup.Plates).Concat(setup.Glass))
        {
            yield return (x * 8, y * 8);
        }
        if (setup.Key != default)
        {
            yield return (setup.Key.X * 8, setup.Key.Y * 8);
        }
        if (setup.Target != default)
        {
            yield return (setup.Target.X * 8, setup.Target.Y * 8);
        }
    }

    private bool Spared(Floor floor, int x, int y)
    {
        if (!_spared.TryGetValue((x, y), out bool can))
        {
            _spared[(x, y)] = can = floor.Storey.Spares([.. TilesOf(new Hole { X = x, Y = y }, false)]);
        }
        return can;
    }

    private void Loosen(Floor floor, int x, int y)
    {
        var hole = new Hole { X = x, Y = y, Shakes = Warn(floor, 64) };
        if (_drawnOf != floor || _drawn == null)
        {
            (_drawn, _drawnOf) = (StoreyDraw.Read(floor.Storey, floor.Definition), floor);
        }
        var level = floor.Level;
        var kept = s_kept.GetOrCreateValue(level);
        var m = Game.Memory;
        hole.Words = [.. TilesOf(hole, true).Select(t => m.Get_dung_bg2(t))];
        hole.Piece = new uint[Side * Side];
        for (int k = 0; k < hole.Piece.Length; k++)
        {
            hole.Piece[k] = level.Px[(y + k / Side) * 512 + x + k % Side];
        }
        Cracks(hole);
        foreach (int tile in TilesOf(hole, true))
        {
            if (!kept.ContainsKey(tile))
            {
                kept[tile] = Pixels(level, tile);
            }
        }
        _holes.Add(hole);
        Take(floor, hole);
        Game.Sound.PlayEffect(SoundEffect.Rattle);
    }

    private static uint[] Pixels(TowerView.Level level, int tile)
    {
        var px = new uint[64];
        for (int k = 0; k < 8; k++)
        {
            Array.Copy(level.Px, (tile / 64 * 8 + k) * 512 + tile % 64 * 8, px, k * 8, 8);
        }
        return px;
    }

    // dark lines from its middle outward, the same for every square
    private static void Cracks(Hole hole)
    {
        ReadOnlySpan<sbyte> lines = [16, 15, 12, 11, 7, 9, 3, 4, 16, 15, 21, 12, 24, 6, 29, 3, 16, 15, 20, 20, 27, 22, 29, 28, 16, 15, 13, 21, 8, 24, 4, 29, 12, 11, 13, 5, 12, 2, 20, 20, 19, 27, 21, 30];
        for (int k = 0; k + 3 < lines.Length; k += 2)
        {
            if (k is 6 or 14 or 22 or 30 or 36)
            {
                continue;   // (here the next line begins)
            }
            int x0 = lines[k], y0 = lines[k + 1], x1 = lines[k + 2], y1 = lines[k + 3], steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
            for (int n = 0; n <= steps; n++)
            {
                int at = (y0 + (y1 - y0) * n / Math.Max(1, steps)) * Side + x0 + (x1 - x0) * n / Math.Max(1, steps);
                hole.Piece[at] = LandView.Mix(hole.Piece[at], 0xff000000, 168) | 0xff000000;
                if (at + Side < hole.Piece.Length)
                {
                    hole.Piece[at + Side] = LandView.Mix(hole.Piece[at + Side], 0xffffffff, 56) | 0xff000000;
                }
            }
        }
    }

    // the view draws these tiles from now on
    private void Take(Floor floor, Hole hole)
    {
        foreach (int tile in TilesOf(hole, true))
        {
            floor.Level.Own[tile] = 1;
        }
        Paint(floor, hole);
        Show(floor, hole, false);
    }

    private void Paint(Floor floor, Hole hole)
    {
        var level = floor.Level;
        var kept = s_kept.GetOrCreateValue(level);
        var px = new uint[64];
        foreach (int tile in TilesOf(hole, true))
        {
            var word = StoreyDraw.Torn(floor.Storey, _drawn, tile);
            var from = kept.GetValueOrDefault(tile);
            if (word is { } rim)
            {
                Array.Clear(px);
                if ((rim & 0x3ff) != Machine.NoTile)
                {
                    _drawn.Room.DrawTile(rim, px);
                }
                from = px;
            }
            for (int k = 0; from != null && k < 8; k++)
            {
                Array.Copy(from, k * 8, level.Px, (tile / 64 * 8 + k) * 512 + tile % 64 * 8, 8);
            }
            TowerView.Mend(level, tile, TowerView.Beyond(floor.Storey.M, tile));
        }
    }

    // what the game itself draws there: nothing, or its own tiles again
    private static void Show(Floor floor, Hole hole, bool own)
    {
        if (Tower.Shown != floor)
        {
            return;
        }
        var m = Game.Memory;
        int at = m.vram_upload_offset >> 1, n = 0;
        foreach (int tile in TilesOf(hole, true))
        {
            ushort word = own ? hole.Words[n] : Machine.NoTile;
            n++;
            m.Set_dung_bg2(tile, word);
            int pos = tile * 2, to = (pos & 0x40) << 4 | (pos & 0x303f) >> 1 | (pos & 0xf80) >> 2;
            m.Set_vram_upload_data(at++, (ushort)(to >> 8 | to << 8));
            m.Set_vram_upload_data(at++, 0x100);
            m.Set_vram_upload_data(at++, word);
        }
        m.Set_vram_upload_data(at, 0xffff);
        m.vram_upload_offset = (ushort)(at * 2);
        m.nmi_load_bg_from_vram = 1;
    }

    private void Lay(Floor floor, Hole hole, bool open)
    {
        hole.Open = open;
        foreach (int tile in TilesOf(hole, false))
        {
            floor.Storey.M[tile] = open ? Storey.Pit : Storey.Floor;
            floor.Tile(tile, open ? TileBehavior.Pit : null);
        }
        _spared.Clear();
        floor.Restand();
        if (floor.HasPicture)
        {
            Paint(floor, hole);
        }
    }

    // the square is as it was, and the game's again
    private void Give(Floor floor, Hole hole)
    {
        if (hole.Open)
        {
            Lay(floor, hole, false);
        }
        if (floor.HasPicture)
        {
            foreach (int tile in TilesOf(hole, true))
            {
                floor.Level.Own[tile] = 0;
            }
        }
        Show(floor, hole, true);
    }

    private void Holes(Floor floor)
    {
        for (int k = _holes.Count - 1; k >= 0; k--)
        {
            var hole = _holes[k];
            hole.Age++;
            if (hole.Age == hole.Shakes)
            {
                Lay(floor, hole, true);
                Game.Sound.PlayEffect(SoundEffect.Crash);
            }
            else if (hole.Age == hole.Shakes + Stays)
            {
                Lay(floor, hole, false);
                _holes.RemoveAt(k);
                Give(floor, hole);
                Game.Sound.PlayEffect(SoundEffect.Thud);
            }
        }
    }

    /// Everything the hand has changed on that floor is as it was: nobody is there any more.
    private void Mended(Floor floor)
    {
        foreach (var hole in _holes)
        {
            Give(floor, hole);
        }
        _holes.Clear();
        _spared.Clear();
    }

    // what is seen of them
    private void DrawHoles(Floor floor)
    {
        var view = Tower.View;
        foreach (var hole in _holes)
        {
            if (hole.Age < hole.Shakes)
            {
                // more and more, and dust from its edges
                int much = hole.Age * 3 / hole.Shakes;
                float dx = hole.Age % 4 < 2 ? 0 : much * .5f, dy = hole.Age % 6 < 3 ? 0 : much * .5f;
                view.Things.Add(new(hole.Piece, Side, Side, hole.X + floor.OffX + dx, hole.Y + floor.OffY + dy, 0, 1, 0, 0));
                if (hole.Age % 9 == 1)
                {
                    int n = hole.Age / 9 * 11 % 32;
                    _motes.Add(hole.X + n, hole.Y + (hole.Age / 9 % 2 == 0 ? 1 : 31), 0, 0, 0, .5f, 22, 3, 0xffb8c8d0, 0xff788890);
                }
                continue;
            }
            int since = hole.Age - hole.Shakes;
            float deep = 3 + 1.4f * since + .16f * since * since;
            if (since < 60 && !(deep > view.Step - 4 && view.Levels.Count > 1 && view.Levels[1].Foot[Math.Clamp(hole.Y + 16, 0, 511) * 512 + Math.Clamp(hole.X + 16, 0, 511)] == 1))
            {
                view.Things.Add(new(hole.Piece, Side, Side, hole.X + floor.OffX, hole.Y + floor.OffY, deep, 1, Math.Max(view.Gloom.Much, Math.Min(190, 80 + (int)deep)), view.Gloom.Much > 0 ? view.Gloom.Color : 0xff201a26));
            }
            int left = Stays - since;
            if (left is > 0 and <= Comes)
            {
                float t = 1 - left / (float)Comes;
                view.Things.Add(new(hole.Piece, Side, Side, hole.X + floor.OffX, hole.Y + floor.OffY, Math.Max(.6f, 150 * MathF.Pow(1 - t, 1.4f)), 1, Math.Max(view.Gloom.Much, (int)(150 * (1 - t))), view.Gloom.Much > 0 ? view.Gloom.Color : 0xfffff0d8));
            }
        }
    }

    // a snapshot has put the squares back as they were then; the floor's picture still shows something else
    private void Repaint(Floor floor)
    {
        if (!floor.HasPicture)
        {
            return;
        }
        var level = floor.Level;
        if (s_kept.TryGetValue(level, out var kept))
        {
            var still = _holes.SelectMany(h => TilesOf(h, true)).ToHashSet();
            foreach (var (tile, px) in kept)
            {
                if (still.Contains(tile))
                {
                    continue;
                }
                for (int k = 0; k < 8; k++)
                {
                    Array.Copy(px, k * 8, level.Px, (tile / 64 * 8 + k) * 512 + tile % 64 * 8, 8);
                }
                level.Own[tile] = 0;
                TowerView.Mend(level, tile, TowerView.Beyond(floor.Storey.M, tile));
            }
        }
        if (_holes.Count == 0)
        {
            return;
        }
        (_drawn, _drawnOf) = (StoreyDraw.Read(floor.Storey, floor.Definition), floor);
        kept = s_kept.GetOrCreateValue(level);
        foreach (var hole in _holes)
        {
            foreach (int tile in TilesOf(hole, true))
            {
                if (!kept.ContainsKey(tile))
                {
                    kept[tile] = Pixels(level, tile);   // (a picture made anew has the whole floor)
                }
                level.Own[tile] = 1;
            }
            Paint(floor, hole);
        }
    }
}
