using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace HyruleBelow;

/// A blow so hard that the game's picture slips on its nail and hangs crooked in the window, with the bare wall behind it.
/// The next heavy blow sets it straight, or Link running into something, or into the picture's edge. Only with leave
/// (GeraldCalls asks for it, Options has the switch). It is the window alone that is crooked: nothing in the game knows of
/// it, so it is in no save, no replay and no score.
/// Who may do it: the Cleaning Staff (30), the Lift (60), his own shadow (100); Gerald, when he says on the telephone that it
/// was him; and once in a climb Link himself, who has run into one wall too many.
internal sealed class Crooked : Part
{
    private const int After = 3;              // so many heavy blows of a fight only shake the wall
    private const int Least = 210;            // it hangs at least so long before a blow sets it straight
    private const int Most = 1500;            // and if nothing does, it slips back by itself
    private const int Rest = 2400;            // so long it hangs straight after that
    private const int BonksNeeded = 3;

    private readonly Hanging _hanging = new();
    private int _blows, _rest, _bonks, _sound;
    private bool _bonked, _ownBonk, _fight;
    private IDisposable _listening;

    /// A heavy blow has just come down. Shows something, or nothing.
    public static void Heavy(string who) => Tower.Now.Part<Crooked>().Shaken(who, Tower.Now.Here?.Kind == FloorKind.Roof ? 2 : After);   // (that fight is short)

    /// Somebody outside gives it a push, and nobody has to wait for it.
    public static void Push(string who) => Tower.Now.Part<Crooked>().Shaken(who, 1);

    /// Whoever pushed it puts it right again.
    public static void Put(string who)
    {
        var it = Tower.Now.Part<Crooked>();
        if (it._hanging.Is == Hangs.Crooked && it._hanging.Age > 40)
        {
            it.SetStraight(who);
        }
    }

    /// It hangs crooked (or still swings).
    public bool IsCrooked => _hanging.Is != Hangs.Straight;

    public override void Begin(bool resumed)
    {
        Straight("the climb begins");
        (_blows, _rest, _bonks, _bonked, _ownBonk, _fight) = (0, 0, 0, false, false, false);
        _listening?.Dispose();
        _listening = Game.Events.Player.Bonked.Subscribe(_ => _bonked = true);
    }

    public override void End()
    {
        Straight("the climb is over");
        _listening?.Dispose();
        _listening = null;
    }

    public override void Arrive(Floor floor, Way way) => _blows = 0;
    public override void Leave(Floor floor, Way way) => Straight("he leaves the floor");

    private static bool MayHang => Options.Tricks == Options.Yes && Tower.Now.Playing && !FightTools.StandsStill && !Quiet.IsBusy()
        && (Game.Ui.Stage.Scene is null or Hanging);   // (another mod's scene around the picture is that mod's)

    private void Shaken(string who, int after)
    {
        _blows++;
        if (GeraldCalls.Pretend)
        {
            Tower.Say($"CROOKED? {who}, frame {Tower.Frame}: blow {_blows}, may {MayHang}, now {_hanging.Is} for {_hanging.Age}, rest {_rest}, voice {Tower.Part<Voice>().IsSpeaking}");
        }
        if (!MayHang)
        {
            return;
        }
        bool reads = Tower.Part<Voice>().IsSpeaking;   // (a line to be read hangs straight)
        if (_hanging.Is == Hangs.Crooked && _hanging.Age > Least)
        {
            SetStraight(who);
        }
        else if (_hanging.Is == Hangs.Straight && _blows >= after && _rest == 0 && !reads)
        {
            // 2 to 4.5 degrees, to one side and then to the other (no dice: nothing of the climb may depend on it)
            int k = _tilts++;
            float degrees = (2 + k * 7 % 6 * .5f) * (k % 2 == 0 ? 1 : -1);
            _hanging.Tilt(degrees, TowerMapPage.StoneOf(Tower.Here?.Block ?? 0));
            Game.Ui.Stage.Show(_hanging);
            Game.Sound.PlayEffect(SoundEffect.Bonk);
            (_sound, _fight) = (14, Tower.Part<Boss>().IsFighting || Tower.Here?.Kind == FloorKind.Roof);
            Tower.Say($"CROOKED: {who} hangs the picture at {degrees:0.0} degrees, frame {Tower.Frame}");
        }
    }

    /// (for the tests: where the row of angles begins)
    public int Tilts { get => _tilts; set => _tilts = value; }

    private int _tilts;

    private void SetStraight(string who)
    {
        _hanging.Right();
        (_rest, _blows) = (Rest, 0);
        Game.Sound.PlayEffect(SoundEffect.Thud);
        Tower.Say($"CROOKED: straight again, {who}, frame {Tower.Frame}");
    }

    // at once: a menu, a text, the end of something
    private void Straight(string why)
    {
        if (_hanging.Is != Hangs.Straight)
        {
            Tower.Say($"CROOKED: straight at once, {why}");
            (_rest, _blows) = (Rest, 0);
        }
        _hanging.Still();
        Game.Ui.Stage.Hide(_hanging);
    }

    public override void Frame(Floor floor)
    {
        bool bonked = _bonked;
        _bonked = false;
        if (bonked)
        {
            _bonks++;
            if (IsCrooked)
            {
                if (_hanging.Is == Hangs.Crooked && _hanging.Age > 40)
                {
                    SetStraight("Link ran into something");
                }
            }
            else if (!_ownBonk && _bonks >= BonksNeeded && floor.Kind == FloorKind.Rooms && !Quiet.IsFight(150) && MayHang)
            {
                _ownBonk = true;
                Shaken("Link's head", 0);
            }
        }
        if (_hanging.Is == Hangs.Crooked && _hanging.Age > 40 && IsAtTheEdge())
        {
            SetStraight("Link ran into the edge");
        }
    }

    // he walks into the edge of what is seen of the world
    private static bool IsAtTheEdge()
    {
        var link = Game.Link;
        int sides = Game.Graphics.View.Current.Sides;
        if (Crew.IsMany)
        {
            // (one picture for all or a view for each: the edge of what they see together, where he who walks away from the others is stopped)
            var seen = Game.World.View;
            return Crew.Is(() => Game.Link.IsWalking && (Game.Link.Facing == Facing.Left && Game.Link.X < seen.X + 18 || Game.Link.Facing == Facing.Right && Game.Link.X > seen.X + seen.Width - 34));
        }
        return link.IsWalking && (link.Facing == Facing.Left && link.ScreenX < 4 - sides || link.Facing == Facing.Right && link.ScreenX > 236 + sides);
    }

    public override void Always()
    {
        _rest = Math.Max(0, _rest - 1);
        if (_sound > 0 && --_sound == 0 && IsCrooked)
        {
            Game.Sound.PlayEffect(SoundEffect.Rattle);
        }
        if (!IsCrooked)
        {
            return;
        }
        if (!MayHang)
        {
            Straight("something else is open");
            return;
        }
        _hanging.Step();
        if (_hanging.Is == Hangs.Crooked && Tower.Part<Voice>().IsSpeaking)
        {
            SetStraight("there is something to read");
        }
        if (_hanging.Is == Hangs.Straight)
        {
            Game.Ui.Stage.Hide(_hanging);
        }
        else if (_hanging.Is == Hangs.Crooked && (_hanging.Age > Most || _fight && Tower.Here is { Record.Open: true }))
        {
            SetStraight(_hanging.Age > Most ? "by itself" : "the fight is over");
        }
    }

    public enum Hangs { Straight, Crooked, Rights }

    /// The wall, the nail, the frame, and how the picture swings on it.
    public sealed class Hanging : PictureScene
    {
        private const float Frame = .016f, Above = .034f;   // the frame's width and the room for the nail: parts of the window's height

        private float _rest, _from;
        private uint _stone;

        public Hangs Is { get; private set; }
        public int Age { get; private set; }

        /// By how many degrees it is turned now; and how much room it has made for that (0: none, the picture fills the window; 1).
        public float Angle { get; private set; }
        public float Room { get; private set; }

        public void Tilt(float degrees, uint stone) => (Is, Age, _rest, _stone, Angle, Room) = (Hangs.Crooked, 0, degrees, stone, 0, 0);
        public void Right() => (Is, Age, _from) = (Hangs.Rights, 0, Angle);
        public void Still() => (Is, Age, Angle, Room) = (Hangs.Straight, 0, 0, 0);

        public void Step()
        {
            Age++;
            if (Is == Hangs.Crooked)
            {
                // one end slips down, and it swings until it has found its rest
                Angle = _rest * (1 - MathF.Exp(-Age / 34f) * MathF.Cos(Age * .125f));
                Room = Ease(Age / 16f);
            }
            else if (Is == Hangs.Rights)
            {
                // knocked back: a little too far, twice, and then it fills the window again
                Angle = _from * MathF.Exp(-Age / 9f) * MathF.Cos(Age * .2f);
                Room = 1 - Ease((Age - 26) / 16f);
                if (Age >= 42)
                {
                    Still();
                }
            }
        }

        private static float Ease(float t)
        {
            t = Math.Clamp(t, 0, 1);
            return t * t * (3 - 2 * t);
        }

        // ---- the stage

        /// (the world's shape stays what it is: this must not change how much of it is seen)
        public override bool TakesShape => false;

        /// The one place where the turning is said.
        public override float Turn(int width, int height) => Angle;

        // as large as it can be with its corners still in the window
        public override Rectangle GamePlace(int width, int height)
        {
            if (Room <= 0)
            {
                return new Rectangle(0, 0, width, height);
            }
            float turn = Math.Abs(_rest) * MathF.PI / 180, cos = MathF.Cos(turn), sin = MathF.Sin(turn), frame = height * Frame, above = height * Above;
            float fits = Math.Min((height - 2 * frame - above) / (height * cos + width * sin), (width - 2 * frame) / (width * cos + height * sin));
            float size = 1 + (fits - 1) * Room;
            int w = (int)MathF.Round(width * size), h = (int)MathF.Round(height * size);
            return new Rectangle((width - w) / 2, (int)((height - h + above * Room) / 2), w, h);
        }

        public override void Draw(UiPainter p)
        {
            if (Room <= 0)
            {
                return;
            }
            var view = p.GameView;
            float turn = Angle * MathF.PI / 180, cos = MathF.Cos(turn), sin = MathF.Sin(turn), frame = MathF.Max(2, p.Height * Frame * Room);
            var mid = new Vector2(view.X + view.Width / 2f, view.Y + view.Height / 2f);
            float hw = view.Width / 2f, hh = view.Height / 2f;
            Vector2 At(float x, float y) => new(mid.X + x * cos - y * sin, mid.Y + x * sin + y * cos);
            Wall(p, mid, hw, hh, cos, sin);
            // its shadow on the wall
            float off = frame * .55f;
            var low = new Vector2(off * .6f, off);
            Around(frame * .5f + off * .5f, frame + off, Color.Black * .35f, low);
            // the nail, and the wire from it to the back of the frame
            var nail = new Vector2(p.Width / 2f, p.Height * Above * .42f);
            float wire = MathF.Max(1.5f, p.Height / 420f);
            foreach (int side in new[] { -1, 1 })
            {
                var end = At(side * hw * .22f, -hh - frame * .8f);
                p.Line(nail + new Vector2(0, wire * 2), end + new Vector2(0, wire * 2), wire, Color.Black * .4f);
                p.Line(nail, end, wire, new Color(176, 170, 160));
            }
            float head = MathF.Max(3, p.Height / 96f);
            p.Disc(nail + new Vector2(head * .3f, head * .5f), head, Color.Black * .45f);
            p.Disc(nail, head, new Color(92, 88, 96));
            p.Disc(nail - new Vector2(head * .25f, head * .3f), head * .5f, new Color(214, 210, 220));
            // the frame: dark wood, old gold, a light edge inside
            Around(frame * .5f, frame, new Color(58, 34, 22), Vector2.Zero);
            Around(frame * .52f, frame * .68f, new Color(170, 116, 48), Vector2.Zero);
            Around(frame * .68f, frame * .2f, new Color(238, 196, 108), Vector2.Zero);
            Around(frame * .1f, MathF.Max(1, frame * .2f), new Color(30, 18, 14), Vector2.Zero);

            // four bars around the picture, their middle so far outside of its edge
            void Around(float far, float width, Color color, Vector2 moved)
            {
                float x = hw + far, y = hh + far, over = width / 2;
                p.Line(At(-x - over, -y) + moved, At(x + over, -y) + moved, width, color);
                p.Line(At(-x - over, y) + moved, At(x + over, y) + moved, width, color);
                p.Line(At(-x, -y + over) + moved, At(-x, y - over) + moved, width, color);
                p.Line(At(x, -y + over) + moved, At(x, y - over) + moved, width, color);
            }
        }

        // the bare wall: bricks of the tower's own stone, row by row of dots, and only where the picture is not (it is drawn over
        // the picture, and lies under the frame at its edge)
        private void Wall(UiPainter p, Vector2 mid, float hw, float hh, float cos, float sin)
        {
            int dot = Math.Max(1, p.Height / 240), rows = p.Height / dot + 1, wide = p.Width;
            for (int row = 0; row < rows; row++)
            {
                float y = (row + .5f) * dot - mid.Y;
                // where this row of the window is inside of the turned picture: x cos + y sin in -hw..hw, and -x sin + y cos in -hh..hh
                float left = (-hw - y * sin) / cos, right = (hw - y * sin) / cos;
                if (Math.Abs(sin) > 1e-5f)
                {
                    float a = (y * cos - hh) / sin, b = (y * cos + hh) / sin;
                    (left, right) = (Math.Max(left, Math.Min(a, b)), Math.Min(right, Math.Max(a, b)));
                }
                else if (Math.Abs(y) > hh)
                {
                    right = left;
                }
                if (right <= left)
                {
                    Bricks(p, row, dot, 0, wide);
                    continue;
                }
                Bricks(p, row, dot, 0, Math.Clamp((int)MathF.Ceiling(mid.X + left), 0, wide));
                Bricks(p, row, dot, Math.Clamp((int)MathF.Floor(mid.X + right), 0, wide), wide);
            }
        }

        private const int BrickWide = 24, BrickHigh = 10;

        private void Bricks(UiPainter p, int row, int dot, int from, int to)
        {
            if (from >= to)
            {
                return;
            }
            int course = row / BrickHigh, line = row % BrickHigh, high = Math.Min(dot, p.Height - row * dot);
            p.Fill(new Rectangle(from, row * dot, to - from, high), Shade(.3f));
            if (line == BrickHigh - 1)
            {
                return;   // (mortar)
            }
            int shift = course % 2 * (BrickWide / 2);
            for (int brick = (from / dot + shift) / BrickWide; ; brick++)
            {
                int start = (brick * BrickWide - shift) * dot, end = start + (BrickWide - 1) * dot;
                if (start >= to)
                {
                    return;
                }
                int a = Math.Max(from, start), b = Math.Min(to, end);
                if (a < b)
                {
                    uint mixed = (uint)(brick * 73856093 ^ course * 19349663);
                    float light = .62f + (mixed >> 8) % 5 * .045f + (line == 0 ? .16f : line == BrickHigh - 2 ? -.14f : 0);
                    p.Fill(new Rectangle(a, row * dot, b - a, high), Shade(light));
                }
            }
        }

        private Color Shade(float light) => new((int)((_stone & 255) * light), (int)((_stone >> 8 & 255) * light), (int)((_stone >> 16 & 255) * light));
    }
}
