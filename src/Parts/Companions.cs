using Triforge.Api;

namespace HyruleBelow;

/// Several Links in one tower: falls, last hearts, gifts, and who counts.
/// As long as somebody stands nobody is lost. Who steps into a hole alone is fished out by Gerald after five seconds, a heart
/// poorer; when the others follow him meanwhile, all fall, as one alone does. Who has no hearts left lies there and gets up
/// again, three times between two gardens; then he watches until the next one.
internal sealed class Companions : Part
{
    private const string LastTurn = "crew.turn", Ups = "crew.ups.", Most = "crew";

    private const int Times = 3, Gone = 300, Comes = 50, Pulls = 26;   // frames: in the hole; until Gerald is there; the way up through the air
    private const int Heart = 8, Back = 24;

    private static readonly string[] s_catches = ["Got one.", "Heavy today.", "Throw it back?", "No swimming.", "I only wanted lunch.", "Same one again.", "It waved.", "Too small. Keep it anyway.", "I hold the record now.", "I am Gerald too."];

    /// One who hangs on the line, or has just come off it.
    private struct Fish
    {
        public int Left;          // frames until he stands again; 0: nobody hangs here
        public int After;         // frames in which Gerald still packs up
        public int X, Y;          // the hole, room pixels
        public int EdgeX, EdgeY;  // where Gerald stands
        public int Line;          // what he says
    }

    private readonly Fish[] _fish = new Fish[Crew.Most];
    private readonly int[] _rose = new int[Crew.Most];   // who got up just now: so many times are left for him, and 1
    private readonly ActorPicture[] _looks = new ActorPicture[Crew.Most];
    private readonly List<IDisposable> _listening = new();
    private bool _together;

    /// There was company in this climb, at any time.
    public static bool Had(Climb climb) => climb.Notes.GetValueOrDefault(Most) > 1;

    public override bool OnStage => true;

    public override void Begin(bool resumed)
    {
        Forget();
        _together = Game.Players.StayTogether;
        Game.Players.StayTogether = true;
        _listening.Add(Game.Events.Player.FallingBelow.Subscribe(Falls));
        _listening.Add(Game.Events.Player.GettingUp.Subscribe(GetsUp));
    }

    public override void End()
    {
        foreach (var one in _listening)
        {
            one.Dispose();
        }
        _listening.Clear();
        Game.Players.StayTogether = _together;
        Forget();
    }

    public override void Leave(Floor floor, Way way) => Forget();

    private void Forget()
    {
        Array.Clear(_fish);
        Array.Clear(_rose);
        Array.Clear(_looks);
    }

    // ---- holes

    // one of them went into a hole, and another one stands
    private void Falls(FallingBelowArgs fall)
    {
        if (!Tower.Climbing || Tower.Here is not { } floor || Tower.Riding)
        {
            return;
        }
        fall.StaysHere = true;
        fall.Frames = Gone;
        int edge = Game.Memory.Word(0x51);   // (the height the game found the hole at: he has sunk a little since)
        int x = fall.Player.X - floor.ToWorldX(0), y = (Math.Abs(edge - fall.Player.Y) < 40 ? edge : fall.Player.Y + 12) - floor.ToWorldY(0);
        Tower.Part<Hand>().Fell(floor, x + 8, y + 18);
        if (Tower.Part<Hand>().Catches(floor, fall))
        {
            return;   // (a rope lies there: no line, and no heart)
        }
        fall.Health = Math.Max(Math.Min(fall.Health, Heart), fall.Health - Heart);   // (never the last one)
        var (edgeX, edgeY) = floor.NearestStand(x, y + 8);
        _fish[fall.Player.Number - 1] = new Fish { Left = Gone, X = x, Y = y, EdgeX = edgeX, EdgeY = edgeY - 8, Line = _fish.Any(f => f.Left > 0) ? s_catches.Length - 1 : (Extras.Count("crew.fished") - 1) % (s_catches.Length - 1) };
        Tower.Say($"floor {floor.Number}: {fall.Player} hangs in a hole at {x}, {y}");
    }

    /// He can decide to fall on: nobody else is there whom it would take along without asking.
    private static bool DecidesAlone(LinkPlayer one) => !Tower.Part<Visitors>().IsOn && !one.IsComputer && Crew.All.All(p => p == one || p.IsComputer);

    private void Fishing(Floor floor)
    {
        for (int k = 0; k < Crew.Count; k++)
        {
            ref var fish = ref _fish[k];
            fish.After = Math.Max(0, fish.After - 1);
            if (fish.Left == 0)
            {
                continue;
            }
            var one = Crew.All[k];
            fish.Left--;
            if (!one.FellBelow)
            {
                fish.Left = 0;
                fish.After = 40;
                continue;
            }
            // the computer's friends do not jump after him: who is alone with them says so himself, and two who both hang there have said it
            bool persons = Crew.All.Any(p => !p.IsComputer && Crew.Stands(p));
            bool all = !persons && Crew.All.Count(p => p.FellBelow && !p.IsComputer) > 1;
            if (all || DecidesAlone(one) && fish.Left < Gone - 20 && fish.Left > Pulls && (Tower.PressedBy(k) & Buttons.A) != 0)
            {
                if (one.FallOn())
                {
                    Tower.Say($"floor {floor.Number}: they all go on down");
                    return;
                }
            }
        }
    }

    // ---- the last heart

    private void GetsUp(GettingUpArgs up)
    {
        if (!Tower.Climbing || up.IsNew)
        {
            return;
        }
        Company.SpreadSoon();
        int who = up.Player.Number - 1;
        if (up.FellBelow)
        {
            return;
        }
        if (Tower.Trip is { Way: Way.Loss or Way.Lift or Way.Dive } || Tower.Here is { } floor && Rests(floor))
        {
            up.Health = Math.Max((int)Game.Memory.link_health_capacity, Back);   // (down they all begin again; and in a garden nobody lies about)
            return;
        }
        int times = Extras.Count(Ups + who);
        up.StaysOut = times > Times;
        _rose[who] = up.StaysOut ? 0 : 1 + Times - times;
        if (up.StaysOut)
        {
            Tower.Announce($"{Crew.NameOf(up.Player)} watches from here. There is a bed in the next garden.");
        }
        Tower.Say($"{up.Player}: {(up.StaysOut ? "out until the next garden" : $"up again, {Times - times} times left")}");
    }

    private static bool Rests(Floor floor) => floor.Number == 0 || Garden.StandsOn(floor);

    /// Somebody else than Game.Link is on his feet: nothing is lost yet.
    public static bool OthersStand() => Crew.IsMany && Crew.All.Any(p => !p.IsCurrent && Crew.Stands(p));

    /// Those who lie there or only watch stand up, with all hearts; who hangs in a hole is out of it. From now on everybody has his three times again.
    public static void EverybodyUp()
    {
        for (int k = 0; Crew.IsMany && k < Crew.Count; k++)
        {
            var one = Crew.All[k];
            if ((one.IsDown || one.IsSpectator) && !Tower.Now.Part<Hand>().Has(k))
            {
                one.GetUp(Math.Max((int)Game.Memory.link_health_capacity, Back));
            }
        }
        for (int k = 0; k < Crew.Most; k++)
        {
            Tower.Climb.Notes.Remove(Ups + k);
        }
    }

    public override void Frame(Floor floor)
    {
        if (!Crew.IsMany)
        {
            return;
        }
        var notes = Tower.Climb.Notes;
        if (notes.GetValueOrDefault(Most) < Crew.Count)
        {
            notes[Most] = Crew.Count;
            Tower.SaveSoon();
        }
        if (Tower.Frame % 30 == 0 && Rests(floor) && (Crew.All.Any(p => p.IsDown) || notes.Keys.Any(key => key.StartsWith(Ups))))
        {
            EverybodyUp();
        }
        if (Tower.Frame % 8 == 0)
        {
            Company.Learn();
            for (int k = 0; k < Crew.Count; k++)
            {
                _looks[k] = Crew.Stands(Crew.All[k]) && Crew.PictureOf(Crew.All[k]) is { } look ? look : _looks[k];
            }
        }
        Fishing(floor);
    }

    // ---- whose turn it is

    /// Who takes the next gift (his place in an array): one after the other, those who stand, and only who can be asked.
    public static int NextAtTheCards()
    {
        if (!Crew.IsMany)
        {
            return 0;
        }
        var notes = Tower.Climb.Notes;
        int last = notes.GetValueOrDefault(LastTurn, Crew.Most);   // (1 to 4; the first time it is the first one's)
        for (int k = 1; k <= Crew.Most; k++)
        {
            int next = (last - 1 + k) % Crew.Most;
            if (next < Crew.Count && Crew.Stands(Crew.All[next]) && !Crew.All[next].IsComputer)
            {
                notes[LastTurn] = next + 1;
                return next;
            }
        }
        return Crew.First.Number - 1;
    }

    // ---- what is seen of it

    public override void Always()
    {
        if (!Crew.IsMany || Tower.Here is not { } floor || Tower.Riding)
        {
            return;
        }
        for (int k = 0; k < Crew.Count; k++)
        {
            var one = Crew.All[k];
            if (_rose[k] > 0 && Crew.Stands(one))
            {
                Tower.Part<Numbers>().Show(_rose[k] switch { 1 => "THE LAST TIME", 2 => "ONCE MORE", _ => "TWICE MORE" }, Crew.ColorOf(one), one.X + 8, one.Y - 14);
                _rose[k] = 0;
            }
            if (_fish[k].Left > 0 || _fish[k].After > 0)
            {
                Gerald(floor, one, _fish[k], _looks[k]);
            }
        }
    }

    // he stands at the edge with his rod; then the line jerks, and who hung on it flies over to the others
    private static void Gerald(Floor floor, LinkPlayer one, Fish fish, ActorPicture look)
    {
        int there = Gone - fish.Left - Comes;
        if (fish.Left > 0 && there < 0 || GeraldArt.Him() is not { } him)
        {
            return;
        }
        if (there == 0)
        {
            Game.Sound.PlayEffect(SoundEffect.Pop);
        }
        if (fish.Left == Pulls)
        {
            Game.Sound.PlayEffect(SoundEffect.Throw);
        }
        bool blink = there is >= 0 and < 12 && there % 4 < 2 || fish.Left == 0 && fish.After < 14 && fish.After % 4 < 2;
        int x = floor.ToWorldX(fish.EdgeX), y = floor.ToWorldY(fish.EdgeY), foot = y + 23;
        bool right = fish.X >= fish.EdgeX;
        bool pulls = fish.Left < Pulls;
        int lean = pulls ? right ? -2 : 2 : there % 50 > 44 ? right ? 1 : -1 : 0;
        if (!blink)
        {
            int top = foot - him.Body.Height + 1;
            Game.Graphics.DrawWorldStanding(him.Body, 0, x, top, foot);
            Game.Graphics.DrawWorldStanding(him.Head, 0, x + lean, top - him.Head.Height, foot + 2, 2, !right);
            var rod = pulls ? s_up : s_rod;
            Game.Graphics.DrawWorldStanding(rod, 0, right ? x + 10 : x + 6 - rod.Width, top + 6 - rod.Height, foot + 3, 2, !right);
            if (!pulls)
            {
                // the line, and the float that bobs on nothing
                int tipX = right ? x + 9 + rod.Width : x + 6 - rod.Width, tipY = top + 6 - rod.Height, endY = Math.Max(tipY + 8, floor.ToWorldY(fish.Y + 14)) + (int)MathF.Round(1.5f * MathF.Sin(there * .09f));
                for (int at = tipY; at < endY; at += 8)
                {
                    Game.Graphics.DrawWorldInFront(s_line[Math.Min(8, endY - at) - 1], 0, tipX, at, 2);
                }
                Game.Graphics.DrawWorldInFront(s_float, 0, tipX - 1, endY, 2);
            }
        }
        if (fish.Left is > 0 and < 84 || fish.Left == 0 && fish.After > 14)
        {
            var words = GeraldArt.Bubble(s_catches[fish.Line], false);
            Game.Graphics.DrawWorldInFront(words, 0, Machine.KeepIn(x + 8 - words.Width / 2, words.Width), foot - 34 - words.Height, 3);
        }
        else if (fish.Left > Pulls && DecidesAlone(one))
        {
            var sign = GardenArt.Sign("A: Go on down", Numbers.White);
            Game.Graphics.DrawWorldInFront(sign, 0, Machine.KeepIn(x + 8 - sign.Width / 2, sign.Width), foot - 48, 3);
        }
        if (fish.Left is > 0 and < Pulls && look != null)
        {
            var to = Crew.Nearest(one.X, one.Y);
            float t = 1 - fish.Left / (float)Pulls;
            int fromX = floor.ToWorldX(fish.X), fromY = floor.ToWorldY(fish.Y);
            int ax = (int)(fromX + (to.X - fromX) * t), ay = (int)(fromY + (to.Y - fromY) * t - 58 * MathF.Sin(MathF.PI * t));
            Game.Graphics.DrawWorldInFront(look.Image, 0, ax + look.OffsetX, ay + look.OffsetY, 3, t is > .2f and < .7f && fish.Left / 3 % 2 == 0);
        }
    }

    // ---- his rod

    private static readonly uint s_dark = GardenArt.C(40, 24, 16), s_wood = GardenArt.C(168, 112, 56), s_light = GardenArt.C(216, 168, 96), s_cord = GardenArt.C(216, 216, 232), s_red = GardenArt.C(224, 48, 40);

    private static readonly ModImage s_rod = Rod(18, 13), s_up = Rod(9, 20);
    private static readonly ModImage[] s_line = [.. Enumerable.Range(1, 8).Select(k => new ModImage(1, k, Enumerable.Repeat(s_cord, k).ToArray()))];
    private static readonly ModImage s_float = new GardenArt.Pad(3, 5).Box(0, 0, 3, 5, s_dark).Box(1, 1, 1, 1, s_cord).Box(1, 2, 1, 2, s_red).Image();

    // from his hand at the lower left up to the tip at the upper right
    private static ModImage Rod(int wide, int high)
    {
        var pad = new GardenArt.Pad(wide, high);
        int steps = Math.Max(wide, high) * 2;
        for (int pass = 0; pass < 2; pass++)
        {
            for (int k = 0; k <= steps; k++)
            {
                float t = k / (float)steps;
                int x = (int)MathF.Round((wide - 2) * t), y = (int)MathF.Round((high - 2) * (1 - MathF.Pow(t, .8f)));
                if (pass == 0)
                {
                    pad.Box(x, y, 2, 2, s_dark);
                }
                else
                {
                    pad.Box(x, y, 1, 1, t < .3f ? s_light : s_wood);
                }
            }
        }
        return pad.Image();
    }
}
