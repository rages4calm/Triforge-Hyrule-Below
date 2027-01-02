using Triforge.Api;

namespace HyruleBelow;

// The bell: Gerald comes up the stairs, walks to where it rang, sweeps there and is in the way. Whoever pushes past waits; whoever
// strikes him sends him home.
internal sealed partial class Hand
{
    /// Gerald was called and is here (room pixels).
    public Box? GeraldTakes => _gerald.Takes;

    private sealed class Called
    {
        private enum Does { Nothing, Rings, Walks, Sweeps, Goes }

        private const int Works = 430, Most = 400;

        private Does _does;
        private int _age, _line, _stuck, _rings;
        private float _x, _y;                 // the middle of his feet, room pixels
        private bool _right, _rude;
        private List<(int X, int Y)> _way = [];
        private int _step;

        private static readonly string[] s_works = ["I was called.", "Mind the wet spot.", "Somebody rang?", "This takes a moment.", "I do this floor on Fridays.", "Lift your feet, please.", "You are standing on it."];
        private static readonly string[] s_struck = ["Right. I am off.", "I also work here.", "That is going in the book."];

        public bool Busy => _does != Does.Nothing;

        /// Where he and what he says are on the floor: the glove is not drawn full over it.
        public Box? Takes => _does is Does.Walks or Does.Sweeps or Does.Goes ? new Box((int)_x - 20, (int)_y - 52, 40, 52) : null;

        public void Clear()
        {
            (_does, _age, _stuck) = (Does.Nothing, 0, 0);
            _way.Clear();
        }

        public void Ring(Floor floor, int x, int y)
        {
            _way = Way(floor, x, y);
            (_does, _age, _stuck, _rude, _step) = (Does.Rings, 0, 0, false, 0);
            _line = _rings++ % s_works.Length;
            (_x, _y) = _way[0];
            Game.Sound.PlayEffect(SoundEffect.Chime);
        }

        // from the nearer stairs to that place, by the middle of his feet; where no way leads, or a very long one, he is simply there
        private static List<(int X, int Y)> Way(Floor floor, int x, int y)
        {
            var s = floor.Storey;
            var from = new int[4096];
            Array.Fill(from, -1);
            int start = (y - 12 >> 3) * 64 + (x - 8 >> 3), end = -1;
            var next = new Queue<int>();
            next.Enqueue(start);
            from[start] = start;
            int down = (s.Down.Y + 5) * 64 + s.Down.X + 1, up = s.HasUp ? (s.Up.Y + 5) * 64 + s.Up.X + 1 : -1;
            while (next.TryDequeue(out int t))
            {
                if (t == down || t == up)
                {
                    end = t;
                    break;
                }
                for (int k = 0; k < 4; k++)
                {
                    int n = t + (k == 0 ? 1 : k == 1 ? -1 : k == 2 ? 64 : -64);
                    if ((uint)n < 4096 && from[n] < 0 && floor.StandTile(n & 63, n >> 6))
                    {
                        from[n] = t;
                        next.Enqueue(n);
                    }
                }
            }
            var way = new List<(int X, int Y)>();
            for (int t = end; t >= 0; t = from[t])
            {
                way.Add(((t & 63) * 8 + 8, (t >> 6) * 8 + 15));
                if (t == start)
                {
                    break;
                }
            }
            if (way.Count > 46)
            {
                way.RemoveRange(0, way.Count - 46);   // (he knows short cuts)
            }
            return way.Count > 0 ? way : [(x, y)];
        }

        public void Frame(Floor floor)
        {
            if (_does == Does.Nothing)
            {
                return;
            }
            _age++;
            switch (_does)
            {
                case Does.Rings:
                    if (_age % 14 == 7 && _age < 40)
                    {
                        Game.Sound.PlayEffect(SoundEffect.Chime);
                    }
                    if (_age == 56)
                    {
                        To(Does.Walks);
                        Game.Sound.PlayEffect(SoundEffect.Pop);
                    }
                    return;
                case Does.Walks:
                    if (Step(1) || _age > Most)
                    {
                        To(Does.Sweeps);
                    }
                    break;
                case Does.Sweeps:
                    if (_age % 30 == 1)
                    {
                        _right = !_right;
                        Game.Sound.PlayEffect(SoundEffect.MantleSlide);
                    }
                    if (_age > Works)
                    {
                        To(Does.Goes);
                    }
                    break;
                case Does.Goes:
                    // (by the way he came, as far as anybody looks)
                    if (_age > 40 && (Step(-1) || _age > 150))
                    {
                        Clear();
                        Game.Sound.PlayEffect(SoundEffect.Pop);
                        return;
                    }
                    break;
            }
            if (_does != Does.Goes && Foes.IsOpen(floor, (int)_x, (int)_y - 3))
            {
                To(Does.Goes);   // (the floor under him has gone: he has seen worse)
            }
            if (_does is Does.Walks or Does.Sweeps && Crew.Is(static (f, him) => FightTools.IsCut(f, him._x, him._y - 8, 30, 16), floor, this))
            {
                _rude = true;
                Game.Sound.PlayEffect(SoundEffect.Bonk);
                To(Does.Goes);
            }
            bool pushed = false;
            if (_does != Does.Goes)
            {
                Crew.Each(_ => pushed |= Push(floor));
            }
            // whoever has no room to step aside is not held: he goes away instead
            _stuck = pushed ? _stuck + 1 : Math.Max(0, _stuck - 2);
            if (_stuck > 100)
            {
                To(Does.Goes);
            }
        }

        private void To(Does does) => (_does, _age, _stuck) = (does, 0, 0);

        // one frame of the way; true: he is at its end
        private bool Step(int on)
        {
            int to = _step + on;
            if (to < 0 || to >= _way.Count)
            {
                return true;
            }
            float dx = _way[to].X - _x, dy = _way[to].Y - _y, far = MathF.Sqrt(dx * dx + dy * dy);
            if (far < 1.4f)
            {
                (_x, _y) = _way[to];
                _step = to;
                return false;
            }
            _x += dx / far * 1.3f;
            _y += dy / far * 1.3f;
            if (Math.Abs(dx) > 2)
            {
                _right = dx > 0;
            }
            return false;
        }

        private bool Push(Floor floor)
        {
            var (lx, ly) = floor.LinkAt;
            float dx = lx + 8 - _x, dy = ly + 20 - _y;
            if (Math.Abs(dx) >= 15 || Math.Abs(dy) >= 12 || Game.Link.Z > 4)
            {
                return false;
            }
            // (never over an edge: where there is no floor to step on he lets them through)
            int px = dx < 0 ? -2 : 2, py = dy < 0 ? -2 : 2;
            bool sideways = Math.Abs(dx) * 12 > Math.Abs(dy) * 15;
            var m = Game.Memory;
            if (sideways && IsFirm(floor, lx + px * 5, ly) || !sideways && !IsFirm(floor, lx, ly + py * 5) && IsFirm(floor, lx + px * 5, ly))
            {
                m.drag_player_x = (ushort)(short)((short)m.drag_player_x + px);
            }
            else if (IsFirm(floor, lx, ly + py * 5))
            {
                m.drag_player_y = (ushort)(short)((short)m.drag_player_y + py);
            }
            return true;
        }

        // all of Link's feet are on the floor there
        private static bool IsFirm(Floor floor, int x, int y) => !Foes.IsOpen(floor, x + 2, y + 12) && !Foes.IsOpen(floor, x + 13, y + 12) && !Foes.IsOpen(floor, x + 2, y + 23) && !Foes.IsOpen(floor, x + 13, y + 23);

        public void Draw(Floor floor)
        {
            if (_does == Does.Nothing)
            {
                return;
            }
            if (_does == Does.Rings)
            {
                var end = _way[^1];
                int swing = (Tower.Frame / 5 % 4) switch { 1 => 1, 3 => -1, _ => 0 };
                Game.Graphics.DrawWorldInFront(HandArt.Icons[(int)HandAct.Gerald], 0, floor.ToWorldX(end.X) - 8 + swing, floor.ToWorldY(end.Y) - 34, 2);
                return;
            }
            if (GeraldArt.Him() is not { } him || _does == Does.Walks && _step == 0 && _age < 10 && _age % 4 < 2 || _does == Does.Goes && _age > 140 && _age % 4 < 2)
            {
                return;
            }
            bool walks = _does == Does.Walks || _does == Does.Goes && _age > 40;
            int x = floor.ToWorldX((int)_x) - 8, foot = floor.ToWorldY((int)_y) + 1, top = foot - him.Body.Height + 1, bob = walks && Tower.Frame / 6 % 2 == 0 ? 1 : 0, sweep = _does == Does.Sweeps ? Tower.Frame / 10 % 3 : 1;
            Shadow(floor, _x, _y, .5f);
            Game.Graphics.DrawWorldStanding(him.Body, 0, x, top, foot, 2, _right);
            Game.Graphics.DrawWorldStanding(him.Head, 0, x, top - him.Head.Height + bob, foot + 2, 2, _right);
            Game.Graphics.DrawWorldStanding(GeraldArt.Broom[_right ? 1 : 0], 0, x + (_right ? 5 : -7) + sweep * 3 - 3, foot - 16, foot + 4);
            string says = _does == Does.Sweeps && _age < 170 ? s_works[_line] : _does == Does.Goes && _rude && _age < 110 ? s_struck[_line % s_struck.Length] : null;
            if (says != null)
            {
                var words = GeraldArt.Bubble(says, false);
                Game.Graphics.DrawWorldInFront(words, 0, Machine.KeepIn(x + 8 - words.Width / 2, words.Width), top - him.Head.Height - 3 - words.Height, 3);
            }
        }
    }

    private readonly Called _gerald = new();
}
