using Triforge.Api;

namespace HyruleBelow;

/// The gifts that are perks of the game's API (Game.Perks): other mods can find them ("HyruleBelow.guard") and change them.
/// They are chosen and shown like the other gifts, and which ones he has stands in Climb.Gifts: Sync tells the API.
///   ears   hints come sooner (the number "hints": so many times as fast)
///   pass   a riddle can be left out and is paid all the same (the number "passes": so many in every ten floors)
///   proud  every riddle solved makes him strike harder, until he is hurt
///   guard  a chicken goes round him and does what chickens do
internal sealed class PerkCards : Part
{
    private const string Proud = "gifts.proud", Used = "gifts.pass.";

    /// So many riddles in a row count.
    private const int Proudest = 5;

    private static readonly string[] s_words = ["Bok.", "He had it coming.", "Next!", "I do my own stunts.", "Tell the others.", "This is my floor now."];

    private readonly Dictionary<string, Perk> _perks = new();
    private readonly Dice _dice = new();
    private PerkSet _set;
    private PerkNumber _hints, _passes;
    private OrbitPart _hen;

    public static bool Is(string id) => id is "ears" or "pass" or "proud" or "guard";

    /// Two of them are only of use where there are riddles on every second floor.
    public static bool Comes(string id) => id is not ("ears" or "pass") || Modes.Of(Tower.Now.Climb) == Mode.Puzzles;

    public override void Load()
    {
        var context = Tower.Context;
        _hints = context.AddPerkNumber("hints", 1);
        _passes = context.AddPerkNumber("passes", 0);
        _set = context.AddPerkSet("gifts", "Hyrule Below");
        _set.KeepInFile = false;   // (Climb.Gifts is in our own file)

        Add("ears", "Good ears", PerkPart.Times(_hints, n => n switch { 1 => 3, 2 => 5, _ => 9 }));
        Add("pass", "Backstage pass", PerkPart.Plus(_passes, n => n));
        Add("proud", "Show-off", PerkPart.Times(Game.Perks.Damage, n => 1 + (.05 + .05 * n) * Pride), new PerkPart("modest")
        {
            Happened = (_, what) =>
            {
                if (what.Moment == PerkMoment.Hurt && Pride > 0)
                {
                    Tower.Climb.Notes[Proud] = 0;
                    Tower.Part<Numbers>().Show("OH.", Numbers.White, Game.Link.X + 8, Game.Link.Y - 18);
                }
            },
        });
        _hen = new OrbitPart("hen") { Damage = n => .5 + .1 * n, Radius = _ => 34, Frames = 150, Glow = null, Which = Gifts.Common };
        Add("guard", "Bodyguard", _hen);
    }

    private void Add(string id, string name, params PerkPart[] parts)
    {
        var perk = Tower.Context.AddPerk(id, name);
        perk.Most = Gifts.Most;
        foreach (var part in parts)
        {
            perk.Parts.Add(part);
        }
        _set.Perks.Add(perk);
        _perks[id] = perk;
    }

    /// The API knows what he has. After every new gift, and as a climb begins.
    public void Sync()
    {
        _hen.Image ??= Hen();
        if (!_set.IsRunning)
        {
            _set.Start();
        }
        foreach (var (id, perk) in _perks)
        {
            int more = Tower.Part<Gifts>().Count(id) - _set.Count(perk);
            if (more > 0)
            {
                _set.Give(perk, more);
            }
            else if (more < 0)
            {
                _set.Take(perk, -more);
            }
        }
    }

    public override void End() => _set.End();

    // the player's own chicken, two pictures side by side
    private static ModImage Hen()
    {
        Pic one = RiddleArt.Chicken(0, true), two = RiddleArt.Chicken(1, true);
        int w = Math.Max(one.W, two.W), h = Math.Max(one.H, two.H);
        var px = new uint[2 * w * h];
        foreach (var (pic, at) in new[] { (one, 0), (two, w) })
        {
            for (int y = 0; y < pic.H; y++)
            {
                Array.Copy(pic.Px, y * pic.W, px, (y + h - pic.H) * 2 * w + at, pic.W);
            }
        }
        return new ModImage(2 * w, h, px, w, h);
    }

    // ---- ears

    /// So many times as fast do the hints come.
    public float HintSpeed => (float)Math.Max(.1, _hints.Now);

    // ---- pass

    private static string UsedOn(Floor floor) => Used + (floor.Number - 1) / 10;

    /// Riddles he may leave out in these ten floors.
    public int PassesFor(Floor floor) => floor.Storey.Puzzle == Puzzle.None ? 0 : Math.Max(0, (int)_passes.Now - Tower.Climb.Notes.GetValueOrDefault(UsedOn(floor)));

    public void UsePass(Floor floor) => Tower.Climb.Notes[UsedOn(floor)] = Tower.Climb.Notes.GetValueOrDefault(UsedOn(floor)) + 1;

    // ---- proud

    private static int Pride => Tower.Now.Climb?.Notes.GetValueOrDefault(Proud) ?? 0;

    /// He has opened the stairs with his head.
    public void Solved()
    {
        if (_set.Has(_perks["proud"]))
        {
            Tower.Climb.Notes[Proud] = Math.Min(Proudest, Pride + 1);
            Tower.Part<Numbers>().Show(Pride == Proudest ? "UNBEARABLE!" : "SHOW-OFF x" + Pride, Numbers.Gold, Game.Link.X + 8, Game.Link.Y - 30);
        }
    }

    // ---- guard

    /// Somebody was beaten by a perk's blow.
    public void Fell(Sprite foe, DamageArgs blow)
    {
        if (blow.PerkPart != _hen)
        {
            return;
        }
        Tower.Say($"{foe.Name} is beaten by the chicken");
        if (_dice.Next(3) == 0)
        {
            Tower.Part<OddOnes>().SayAt(s_words[_dice.Next(s_words.Length)], foe.X, foe.Y, 90);
        }
    }
}
