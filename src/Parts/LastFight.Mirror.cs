using Triforge.Api;

namespace HyruleBelow;

/// The second act: Link in a mirror, the mirror's edge is the middle of the roof. Blows do nothing to him. But the holes
/// are not the same on both sides: where Link still has floor, he may have none.
internal sealed partial class LastFight
{
    // His side and Link's, folded onto each other: seven rows, four columns from the outside to the middle.
    // L: a hole on Link's side, S: a hole on his side, #: on both.
    private static readonly string[][] s_holes =
    [
        [
            "....", 
            "....", 
            ".SS.", 
            ".SS.", 
            "....", 
            "....", 
            "....",
        ],
        [
            "....",
            "LLL.",
            "....",
            ".LLL",
            "..SS",
            ".LLL",
            "....",
        ],
        [
            "..L.",
            "L...",
            "..LL",
            "L...",
            "..L.",
            ".LLS",
            "..L.",
        ],
        [
            "....",
            ".L.L",
            "....",
            "L.L.",
            "....",
            ".L.L",
            "..SL",
        ],
    ];

    private const int Relay = 96;     // so many frames before he comes back the floor cracks for him
    private const int UnderHim = 210; // so often the slab under Link cracks

    private int _under, _aims;
    private bool _lay;

    private void BeginMirror()
    {
        _beams.Clear();
        _squares.RiseAll();
        Vanish(210);
        (_lay, _under, _aims) = (true, 0, 0);
        Once("Please mind the gap.");
    }

    private void Mirror(int lx, int ly)
    {
        // on Link's way into the hall there is no mirror
        if (ly < 212)
        {
            if (_away == 0)
            {
                Vanish(2);
            }
            _away = Math.Max(_away, _lay ? Relay + 1 : 2);
            return;
        }
        if (_away > 0)
        {
            _away--;
            _forming = 0;
            if (_away <= Relay && _lay)
            {
                _lay = false;
                Lay(lx, ly);
            }
            return;
        }
        (_x, _y) = (496 - lx, ly);
        _way = Game.Link.Facing switch { Facing.Left => Facing.Right, Facing.Right => Facing.Left, var same => same };
        Show(_now, true);
        // nobody stands still up here
        if (++_under >= UnderHim && LastSquares.At(lx + 8, ly + 18) is { } slab)
        {
            _under = 0;
            _squares.Crack(slab.C, slab.R, 170);
        }
        if (_forming < Forms)
        {
            if (_forming == 1)
            {
                Game.Sound.PlayEffect(SoundEffect.PoofIn);
            }
            // (over a hole he is only a glimmer: he has to have stood somewhere before he can fall)
            _forming = IsOverHole ? 1 : _forming + 1;
            return;
        }
        if (IsOverHole)
        {
            _lay = _caught || !Tower.Part<Gifts>().Has("catch");
            bool lost = _lay;
            Fall();
            if (lost && _act == Act.Mirror)
            {
                Once("He did not mind the gap.");
                _squares.RiseAll(20);
                _beams.Clear();
                _away = 190;
            }
            return;
        }
        // in the middle they push each other away
        if (Math.Abs(lx - 248) < 15)
        {
            if (_safe == 0)
            {
                Clank();
            }
            int off = lx < 248 ? -1 : 1;
            if (_floor.Stand(lx + off * 3, ly))
            {
                Game.Memory.drag_player_x = (ushort)(short)(off * 3);
            }
        }
        // Link's own cut comes back
        int sword = Game.Link.SwordFrames;
        _blade = sword;
        if (sword == 3 && _trail[_n - 2 & 255].Sword != 3 && _beams.Count < 3)
        {
            var (wx, wy) = Of(_way);
            Throw(_x + 8 + wx * 16, _y + 14 + wy * 16, wx * 2.7f, wy * 2.7f);
        }
        // and now and then he sends one of his own along the row
        if (++_aims % 190 == 166)
        {
            Game.Sound.PlayEffect(SoundEffect.SwordCharged);
        }
        if (_aims % 190 is >= 166 and < 188 && _clock % 3 == 0)
        {
            Burst(_x + 8, _y + 14, 2, 1.1f);
        }
        if (_aims % 190 == 189)
        {
            float to = lx < _x ? -1 : 1;
            Throw(_x + 8 + to * 14, _y + 14, to * 2.7f, 0);
        }
    }

    // the mirror is another one's now: the floor comes back, and then his holes
    private void Afresh()
    {
        _squares.RiseAll(20);
        _beams.Clear();
        _lay = true;
        Fade(190);
    }

    // the holes of this round, for the side on which Link is now
    private void Lay(int lx, int ly)
    {
        var holes = s_holes[Math.Clamp(Wounds - Mirrors, 0, s_holes.Length - 1)];
        bool left = lx < 248;
        for (int r = 0; r < LastSquares.Rows; r++)
        {
            for (int k = 0; k < 4; k++)
            {
                char hole = holes[r][k];
                int mine = left ? k : 8 - k, his = 8 - mine;
                if (hole is 'L' or '#' && !IsUnderAny(mine, r))
                {
                    _squares.Crack(mine, r);
                }
                if (hole is 'S' or '#')
                {
                    _squares.Crack(his, r);
                }
            }
        }
        _under = 0;
    }

    // under anybody's feet
    private bool IsUnderAny(int c, int r)
    {
        if (!Crew.IsMany)
        {
            var (lx, ly) = _floor.LinkAt;
            return IsUnder(c, r, lx, ly);
        }
        foreach (var one in Crew.All)
        {
            if (Crew.Stands(one) && IsUnder(c, r, one.X - _floor.ToWorldX(0), one.Y - _floor.ToWorldY(0)))
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsUnder(int c, int r, int lx, int ly)
    {
        var (x, y) = LastSquares.Corner(c, r);
        return lx + 16 > x && lx < x + LastSquares.Size && ly + 24 > y && ly + 8 < y + LastSquares.Size;
    }
}
