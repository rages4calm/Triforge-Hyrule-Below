using Triforge.Api;

namespace HyruleBelow;

/// Now and then one foe of a floor is not like the others: far too big, far too small, the manager ... It has a name over
/// its head and says something. How it differs is a trait of the game's API (Game.Traits); its life stays ours (Blows).
/// Who it is: FoePlan. Who puts it onto the floor: Foes.
internal sealed class OddOnes : Part
{
    /// title: over its head. Life: times its kind's. first, last: what it says as he comes near, and at the end.
    public sealed record Odd(int Id, string Title, float Life, string[] First, string[] Last, Action<Trait> Make);

    public const int Doug = 1, Tim = 2, Manager = 3, Purse = 4, Pilot = 5, Cold = 6, Intern = 7;

    public static readonly Odd[] All =
    [
        new(Doug, "BIG DOUG", 2.2f, ["The stairs were not built for me.", "I had soup.", "I am the small one at home."], ["Tell Mum I was big.", "Timber."],
            t => (t.Scale, t.Speed) = (1.75, .75)),
        new(Tim, "TINY TIM", .6f, ["I am not small. I am far away.", "Down here! No. More down.", "My sword is a real sword. Stop laughing."], ["Now I am even further away.", "Tell nobody."],
            t => (t.Scale, t.Speed) = (.5, 1.5)),
        new(Manager, "THE MANAGER", 1.4f, ["Do you have a minute? It is about you.", "This could have been a letter."], ["I will delegate this.", "Interns! Deal with it."],
            t => t.Color = Trait.Tint(0xff604840, .7)),
        new(Purse, "HAS NO MONEY", 1.6f, ["I have no money. Do not shake me.", "That is not coins. Those are my knees."], ["Fine. It was in my boots.", "I was saving up for a door."],
            t => (t.Speed, t.Color) = (1.25, Trait.Tint(0xff40c8f8, .6))),
        new(Pilot, "PILOT", 1, ["I have a licence.", "Please stay seated.", "The other guards take the stairs."], ["Mayday.", "We will be landing early today."],
            t => t.Hover = 12),
        new(Cold, "COLD FEET", 1.3f, ["Can we do this somewhere warm?", "I am not scared. That is shivering."], ["I was just warming up to you.", "Finally. A break."],
            t =>
            {
                t.Color = Trait.Tint(0xfff8d080, .75);
                t.Inflict(Game.Statuses.Slowed, 90);
            }),
        new(Intern, "INTERN", 1, [], [], t => (t.Scale, t.Speed) = (.5, 1.3)),
    ];

    private static readonly Trait[] s_traits = new Trait[All.Length + 1];

    /// 0: an ordinary one.
    public static Odd Of(int id) => id > 0 && id <= All.Length ? All[id - 1] : null;

    public override void Load()
    {
        foreach (var odd in All)
        {
            var trait = Tower.Context.AddTrait("odd" + odd.Id);
            trait.Name = "";
            odd.Make(trait);
            s_traits[odd.Id] = trait;
        }
    }

    public static void Give(Sprite foe, int id)
    {
        if (id > 0 && s_traits[id] is { } trait)
        {
            // Its body is said outright: up to Triforge 1.0.8 a creature of another size cannot be touched where our rooms lie
            // (its hit box is worked out as if the lower half of the map were above the map).
            if (trait.Scale != 1 && KeepsBody && foe.HitBox is { Width: > 0 } box)
            {
                foe.Body = new Box(box.X - foe.X, box.Y - foe.Y + foe.Z, box.Width, box.Height);
            }
            foe.Traits.Add(trait);
        }
    }

    // ---- which floor has one

    private static readonly SpriteId[] s_fit =
    [
        SpriteId.Rat, SpriteId.Rope, SpriteId.Popo, SpriteId.Popo2, SpriteId.HardhatBeetle, SpriteId.MiniHelmasaur, SpriteId.GreenKnifeSoldier, SpriteId.GreenSwordSoldier, SpriteId.BlueSwordSoldier,
        SpriteId.RedSpearSoldier, SpriteId.AssaultSoldier, SpriteId.Stalfos, SpriteId.Ropa, SpriteId.BlueZazak, SpriteId.Pengator,
    ];

    /// For the tests: false leaves the body to the game.
    public static bool KeepsBody { get; set; } = true;

    /// For the tests: always this one.
    public static int Only { get; set; }

    /// Makes one of these foes an odd one, on every third floor or so. Never the strong one with the crown.
    public static void Choose(List<PlannedFoe> plan, Storey storey, int floor, ulong seed)
    {
        var chance = new Rng(seed, floor, Rng.Purpose("odd ones"));
        bool today = chance.Chance(38) || floor == 7 || Only > 0;
        var fit = plan.Where(f => !f.Elite && s_fit.Contains((SpriteId)f.Kind)).ToList();
        if (!today || floor < 3 || fit.Count == 0)
        {
            return;
        }
        // soldiers first: they have more to say
        var talkers = fit.Where(f => Bestiary.Of(f.Kind).Role == FoeRole.Soldier).ToList();
        var who = chance.Of(talkers.Count > 0 ? talkers : fit);
        // (a big one needs wide floor, and where the floor itself moves nobody is slow)
        int id = 1 + chance.Below(6);
        id = id == Doug && storey.Restless ? Tim : id == Pilot && Bestiary.Of(who.Kind).Role != FoeRole.Soldier ? Purse : id;
        who.Odd = Only > 0 ? Only : id;
    }

    // ---- what they say

    private string _words;
    private int _age, _x, _y, _said;
    private Sprite _speaker;

    public override void Ready(Floor floor) => (_words, _speaker, _said) = (null, null, 0);

    /// He is near one for the first time.
    public void Greets(Sprite foe, Odd odd, Floor floor) => Say(foe, odd.First, floor);

    public void SaysGoodbye(Sprite foe, Odd odd, Floor floor)
    {
        Say(foe, odd.Last, floor);
        _speaker = null;   // (the words stay where he stood)
    }

    /// Somebody else says something here (Gerald, through the stairs).
    public void SayAt(string text, int x, int y, int frames) => (_words, _speaker, _age, _x, _y) = (text, null, 130 - frames, x, y);

    private void Say(Sprite foe, string[] lines, Floor floor)
    {
        if (lines.Length == 0)
        {
            return;
        }
        _words = floor.Random("odd words " + _said++).Of(lines);
        (_speaker, _age, _x, _y) = (foe, 0, foe.X, foe.Y);
        Game.Sound.PlayEffect(SoundEffect.TextLetter);
    }

    public override void Always()
    {
        if (_words == null || Tower.Here == null || Tower.Riding || !Tower.Playing)
        {
            return;
        }
        if (++_age > 130)
        {
            _words = null;
            return;
        }
        if (_speaker is { Exists: true, IsAlive: true })
        {
            (_x, _y) = (_speaker.X, _speaker.Y - _speaker.Z);
        }
        // under him where the hearts would hide it
        int high = GeraldArt.Bubble(_words, false).Height;
        bool below = _y - 20 - high - Machine.Top < 56;
        var bubble = GeraldArt.Bubble(_words, below);
        Game.Graphics.DrawWorldInFront(bubble, 0, Machine.KeepIn(_x + 8 - bubble.Width / 2, bubble.Width), below ? _y + 26 : _y - 20 - high, 3);
    }

    /// The name over its head.
    public void Tag(Sprite foe, Odd odd)
    {
        if (_words != null && (_speaker == foe || _speaker == null) || Crew.NearestAt(foe.X, foe.Y) is var near && (Math.Abs(foe.X - near.X) > 128 || Math.Abs(foe.Y - near.Y) > 96))
        {
            return;
        }
        var name = Numbers.Words(odd.Title, odd.Id == Intern ? Numbers.White : Numbers.Gold);
        Game.Graphics.DrawWorldInFront(name, 0, foe.X + 8 - name.Width / 2, foe.Y - foe.Z - (odd.Id == Doug ? 24 : odd.Id is Tim or Intern ? 6 : 16), 3);
    }
}
