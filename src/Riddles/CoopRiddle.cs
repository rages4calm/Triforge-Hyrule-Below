using Triforge.Api;

namespace HyruleBelow;

/// Chickens out, chickens in. They walk away from him: so he has to be where they shall not go.
internal sealed class CoopRiddle : Riddle
{
    public sealed class Hen
    {
        public float X, Y, Vx, Vy;
        public int Time, Fright;
        public bool Home, Right, Clever;
    }

    private const float DoorX = 256, DoorY = 318;
    private readonly List<Hen> _all = new();

    public override string Hello => Hard == 0 ? "The chicken is out. Please bring her in. Do not run. Do not wave. Do not breathe." : Hard == 1 ? "Two chickens are out. They have a plan." : "Everybody is out. Nobody left the gate open. Nobody.";
    public override string Help => "They walk away from you. Get behind them, seen from the coop.";
    public override string More => "Go all the way round until the chicken stands between you and the coop. Then walk slowly towards it.";
    public override string Bravo => Hard == 0 ? "Please close the gate. Thank you. No, the other way." : null;

    public override void Start()
    {
        var r = Floor.Random("coop");
        int many = Hard + 1;
        for (int k = 0; k < many; k++)
        {
            _all.Add(new Hen { X = r.Range(180, 332), Y = r.Range(205, 270), Clever = k == 1, Right = r.Chance(50) });
        }
        Count = many;
    }

    protected override void Work()
    {
        foreach (var hen in _all)
        {
            Move(hen);
        }
        Done = _all.Count(h => h.Home);
    }

    protected override void After()
    {
        foreach (var hen in _all)
        {
            Move(hen);
        }
    }

    private void Move(Hen h)
    {
        h.Time--;
        h.Fright = Math.Max(0, h.Fright - 1);
        if (h.Home)
        {
            if (h.Time <= 0)
            {
                h.Time = 40 + Dice.Next(120);
                (h.Vx, h.Vy) = Dice.Next(3) == 0 ? ((Dice.NextSingle() - .5f) * .7f, (Dice.NextSingle() - .5f) * .4f) : (0, 0);
            }
            h.X = Math.Clamp(h.X + h.Vx, 226, 286);
            h.Y = Math.Clamp(h.Y + h.Vy, 336, 362);
            h.Right = h.Vx > 0 || h.Vx == 0 && h.Right;
            return;
        }
        var who = Near(h.X, h.Y);
        float dx = h.X - Cx, dy = h.Y - Cy, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
        bool swings = false;
        Crew.As(who, () => swings = Game.Link.IsSwingingSword || Game.Link.IsDashing);
        float gx = DoorX - h.X, gy = DoorY + 14 - h.Y, gate = Math.Max(1, MathF.Sqrt(gx * gx + gy * gy));
        if (h.Clever && gate < 44 && far < 90)
        {
            h.Clever = false;   // (once: she sees through it)
            h.Fright = 50;
            (h.Vx, h.Vy) = (h.X < DoorX ? -1.9f : 1.9f, -1.5f);
            Say("Nice try.", h.X, h.Y - 20, 80);
            Game.Sound.PlayEffect(SoundEffect.Cucco);
        }
        else if (h.Fright > 30)
        {
            // (she is on her way)
        }
        else if (far < (swings ? 80 : 46))
        {
            float fast = swings ? 2.4f : 1.35f;
            if (swings && h.Fright == 0)
            {
                h.Fright = 30;
                Say("BAWK!", h.X, h.Y - 20, 40);
                Game.Sound.PlayEffect(SoundEffect.Cucco);
            }
            (h.Vx, h.Vy) = (dx / far * fast, dy / far * fast);
            if (gate < 60 && h.Y < DoorY)
            {
                h.Vx += gx / gate * .8f;   // (near the gate she takes the gate)
                h.Vy += gy / gate * .5f;
            }
            h.Time = 20;
        }
        else if (h.Time <= 0)
        {
            h.Time = 30 + Dice.Next(80);
            (h.Vx, h.Vy) = Dice.Next(2) == 0 ? (0, 0) : ((Dice.NextSingle() - .5f) * .9f, (Dice.NextSingle() - .5f) * .7f);
        }
        float x = h.X + h.Vx, y = h.Y + h.Vy;
        const float left = Puzzles.Left + 12, right = Puzzles.Left + Puzzles.Size - 12, top = Puzzles.Top + 16, low = Puzzles.Top + Puzzles.Size - 6;
        if (x is < left or > right)
        {
            h.Vy += h.Vy >= 0 ? .5f : -.5f;   // (she slides along the edge)
            x = Math.Clamp(x, left, right);
        }
        if (y is < top or > low)
        {
            h.Vx += h.Vx >= 0 ? .5f : -.5f;
            y = Math.Clamp(y, top, low);
        }
        // the coop: in by its gate, else along its fence
        if (x is > 204 and < 308 && y > 316)
        {
            if (h.Y <= 320 && x is > 222 and < 290)
            {
                h.Home = true;
                (h.Vx, h.Vy, h.Time) = (0, .6f, 30);
                (h.X, h.Y) = (x, y);
                Game.Sound.PlayEffect(SoundEffect.Chime);
                Say(_all.Count(q => q.Home) == _all.Count ? "We were going anyway." : "Fine.", x, y - 20, 90);
                return;
            }
            if (h.Y <= 316)
            {
                y = 316;
            }
            else
            {
                x = h.X <= 256 ? 204 : 308;
            }
        }
        h.Right = x > h.X || x == h.X && h.Right;
        (h.X, h.Y) = (x, y);
    }

    public override void Draw(bool here)
    {
        Put(RiddleArt.Straw, 216, 320);
        for (int k = 0; k < 6; k++)
        {
            Put(RiddleArt.Fence, 208, 312 + k * 8, 326 + k * 8);
            Put(RiddleArt.Fence, 296, 312 + k * 8, 326 + k * 8);
        }
        for (int k = 0; k < 12; k++)
        {
            Put(RiddleArt.Fence, 208 + k * 8, 360, 376);
        }
        foreach (var h in _all)
        {
            float x = h.X, y = h.Y;
            if (Won > 9000 && !h.Home)
            {
                (x, y) = (230 + _all.IndexOf(h) * 16, 350);
            }
            bool walks = here && Math.Abs(h.Vx) + Math.Abs(h.Vy) > .1f;
            Put(RiddleArt.Shadow, x - 7, y - 3);
            Stand(RiddleArt.Chicken(walks ? Age / 5 : Age / 90 % 7 == 0 ? 1 : 0, h.Right), x, y, h.Fright > 0 ? Math.Abs(6 * MathF.Sin(h.Fright * .3f)) : 0);
        }
    }

#if LAB
    public override int Play(Func<float, float, Func<int, int, bool>, int> walk)
    {
        var h = _all.Where(q => !q.Home).MinBy(q => MathF.Abs(q.X - DoorX) + MathF.Abs(q.Y - DoorY));
        if (h == null)
        {
            return 0;
        }
        // behind her on the line to the gate; around her on the way there
        float gx = DoorX - h.X, gy = DoorY + 10 - h.Y, far = Math.Max(1, MathF.Sqrt(gx * gx + gy * gy)), bx = h.X - gx / far * 40, by = h.Y - gy / far * 40;
        bool behind = Math.Abs(Cx - bx) < 14 && Math.Abs(Cy - by) < 14;
        bool pushes = ((Cx - h.X) * gx + (Cy - h.Y) * gy) / far < -20 && Math.Abs((Cx - h.X) * gy - (Cy - h.Y) * gx) / far < 16;
        return behind || pushes ? walk(h.X - gx / far * 16, h.Y - gy / far * 16, null) : walk(bx, by, (x, y) => (x - h.X) * (x - h.X) + (y - h.Y) * (y - h.Y) < 44 * 44);
    }
#endif
}
