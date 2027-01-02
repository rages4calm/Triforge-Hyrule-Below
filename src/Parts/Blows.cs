using Triforge.Api;

namespace HyruleBelow;

/// With what Link struck.
internal enum Stroke
{
    /// A cut, also the first blow of a dash's end.
    Cut,
    /// The sword held out before him.
    Held,
    Spin,
    Dash,
    /// The sword's beam, the canes.
    Beam,
    Hammer,
    Boomerang,
    Arrow,
    Hookshot,
    Bomb,
    SilverArrow,
    Powder,
    FireRod,
    IceRod,
    Medallion,
    /// A pot, a stone, a stunned foe.
    Thrown,
    /// The mod itself, or not known.
    Other,
}

/// What a blow is worth, for both sides. The engine only tells who struck whom with what: how much that takes is ours.
///
/// A foe's life is counted in CUTS: one cut of the sword at attack 1 takes 1. While it lives its own health stands at 200,
/// so nothing in the engine can kill it by another table; the blow that takes the last of its life kills it.
/// Captains and bosses do not use this: they count whole blows (Whole) and keep them in the floor's record.
internal static class Blows
{
    // ---- attack

    /// One level is 10 percent more attack.
    public const float EachLevel = 1.10f;

    /// The better sword after 20, 50 and 80.
    public const float EachSword = 1.25f;

    /// What a gift adds to every blow (1: nothing). Whoever changes it puts it back in Part.End.
    /// Each Link has his own (the bad mood is his).
    public static float Gift { get => s_gift[Crew.Now]; set => s_gift[Crew.Now] = value; }
    private static float[] s_gift = [1, 1, 1, 1];

    /// What the sword's beam and the canes are worth: more with the gift.
    public static float Beam { get; set; } = .5f;

    /// Of a hundred blows so many count twice.
    public static int Lucky { get; set; } = 10;

    /// The attack of a hero of this level with this sword (1 to 4).
    public static float AttackOf(int level, int sword)
    {
        return MathF.Pow(EachLevel, Math.Max(0, level - 1)) * MathF.Pow(EachSword, Math.Clamp(sword, 1, 4) - 1);
    }

    /// The attack he should have on this floor: two and a half levels for each block, and the swords. On the two floors
    /// after a new sword it is still the old one, so that he feels it.
    public static float Expected(int floor)
    {
        int block = Math.Max(0, floor - 1) / 10;
        int swords = (floor > 22 ? 1 : 0) + (floor > 52 ? 1 : 0) + (floor > 82 ? 1 : 0);
        return MathF.Pow(EachLevel, 2.5f * block) * MathF.Pow(EachSword, swords);
    }

    /// What his gifts, the shop and the things he finds are worth by then: from floor 25 on foes are that much tougher.
    public static float Extra(int floor) => 1 + .009f * Math.Max(0, floor - 25);

    // ---- a foe's life

    private static readonly PropertyKey<float> s_life = new("HyruleBelow.Life");
    private static readonly PropertyKey<float> s_full = new("HyruleBelow.FullLife");

    /// Told after every blow that counted: the foe, the number to show (a cut of a new hero is 10), a lucky one?
    public static event Action<Sprite, int, bool> Landed;

    /// Gives a foe its life: so many cuts for a hero as strong as this floor expects, one less for him at the block's end.
    public static void Give(Sprite foe, int blows, int floor, float times = 1)
    {
        float cuts = blows switch
        {
            <= 1 => 0.8f,
            2 => 1.6f,
            3 => 2.4f,
            4 => 3.5f,
            _ => blows - 0.4f,
        };
        float life = cuts * Expected(floor) * Extra(floor) * (Modes.IsHard ? 1.3f : 1) * times;
        foe.Properties.Set(s_life, life);
        foe.Properties.Set(s_full, life);
        foe.Health = Alive;
    }

    /// How much of its life a foe still has, 0 to 1. (For the bar over it.)
    public static float Left(Sprite foe)
    {
        float full = foe.Properties.Get(s_full);
        return full <= 0 ? 1 : Math.Clamp(foe.Properties.Get(s_life) / full, 0, 1);
    }

    public static bool HasLife(Sprite foe) => foe.Properties.Get(s_full) > 0;

    private const int Alive = 200;   // the engine's health of a foe that lives
    private const int Deadly = 250;  // more is not a wound but a stun, a fire ...

    /// A blow that is about to land on an ordinary foe (Part.Hit).
    public static void Land(Sprite foe, DamageArgs blow, int floor, float attack, int luck)
    {
        if (!HasLife(foe))
        {
            // one the game made itself: a piece of a big one, a bari's children
            Give(foe, Bestiary.Of(foe.GameType)?.Blows is > 0 and var blows ? Math.Min(blows, 2) : 1, floor);
        }
        float worth = Worth(blow);
        if (worth <= 0)
        {
            blow.Cancel = true;
            return;
        }
        bool lucky = luck < Lucky;
        float points = worth * attack * Gift * (float)Game.Perks.Damage.For(blow) * (lucky ? 2 : 1);
        float life = foe.Properties.Get(s_life) - points;
        foe.Properties.Set(s_life, life);
        if (life > 0.001f)
        {
            foe.Health = Alive;
            blow.Amount = 1;
        }
        else
        {
            foe.Health = 1;
            blow.Amount = Deadly;
            Tower.Now.Part<PerkCards>().Fell(foe, blow);
        }
        Landed?.Invoke(foe, Math.Max(1, (int)MathF.Round(points * 10)), lucky);
    }

    /// The number of a blow that a captain or a boss took.
    public static void Tell(Sprite foe, int number, bool big) => Landed?.Invoke(foe, number, big);

    /// The mod itself strikes a foe (a gift, a falling stone): worth so many cuts.
    public static void Strike(Sprite foe, float cuts)
    {
        Own(foe, cuts);
        foe.Damage(1);
    }

    /// The next blow of our own on it is worth so many cuts.
    public static void Own(Sprite foe, float cuts)
    {
        foe.Properties.Set(s_own, cuts);
        Ranks.Ours(foe);
    }

    // ---- what it was

    /// So many cuts is this blow worth.
    public static float Worth(DamageArgs blow)
    {
        if (blow.Perk != null)
        {
            return (float)blow.Cuts;   // (a perk of the API, ours or another mod's)
        }
        var stroke = Of(blow);
        return Ranks.Worth(blow.Sprite, stroke, stroke == Stroke.Other ? blow.Sprite.Properties.Get(s_own) : stroke == Stroke.Beam ? Beam : Worth(stroke));
    }

    public static float Worth(Stroke stroke) => stroke switch
    {
        Stroke.Cut => 1,
        Stroke.Held => 0.5f,
        Stroke.Spin => 2,
        Stroke.Dash => 1.5f,
        Stroke.Beam => 0.5f,
        Stroke.Hammer => 2,
        Stroke.Boomerang => 0.8f,
        Stroke.Arrow => 1,
        Stroke.Hookshot => 1,
        Stroke.Bomb => 3,
        Stroke.SilverArrow => 5,
        Stroke.Powder => 0,
        Stroke.FireRod => 2,
        Stroke.IceRod => 2,
        Stroke.Medallion => 4,
        Stroke.Thrown => 1.5f,
        _ => 1,
    };

    /// For those who count whole blows. A half one counts when it is the second.
    public static int Whole(DamageArgs blow)
    {
        // (a great one with magic or silver would end a captain in two: against them it is worth three cuts at most)
        float worth = Math.Min(3, Worth(blow)) + s_half;
        int whole = (int)worth;
        s_half = worth - whole;
        return whole;
    }

    private static readonly PropertyKey<float> s_own = new("HyruleBelow.OwnBlow", 1);
    private static float s_half;

    // the sword's button in the last frames: a sword's blow counts five frames after it struck
    private static readonly byte[] s_button = new byte[8 * Crew.Most];   // (of each Link)
    private static int s_at;
    private const int SwordDelay = 5;

    /// Once every frame of the climb (Part.Always).
    public static void Watch()
    {
        s_at = s_at + 1 & 7;
        Crew.Each(_ => s_button[Crew.Now * 8 + s_at] = Game.Memory.button_b_frames);
    }

    /// With what he struck.
    public static Stroke Of(DamageArgs blow)
    {
        if (blow.ByThrown)
        {
            return Stroke.Thrown;
        }
        if (blow.ByHammer)
        {
            return Stroke.Hammer;
        }
        if (blow.BySword)
        {
            int slot = blow.Sprite.Slot;
            if (slot is >= 0 and < 16)
            {
                // the engine's own mark of a blow by hand; a beam or a cane has it not
                if ((Game.Memory.Get_sprite_hit_timer(slot) & 0x80) == 0)
                {
                    return Stroke.Beam;
                }
                if (Game.Memory.Get_sprite_unk1(slot) != 0)
                {
                    return Stroke.Dash;
                }
            }
            byte button = s_button[Crew.Now * 8 + (s_at - SwordDelay + 8 & 7)];
            return button >= 0x80 ? Stroke.Spin : button >= 9 ? Stroke.Held : Stroke.Cut;
        }
        return blow.Weapon switch
        {
            Weapon.Boomerang => Stroke.Boomerang,
            Weapon.Arrow => Stroke.Arrow,
            Weapon.Hookshot => Stroke.Hookshot,
            Weapon.Bomb => Stroke.Bomb,
            Weapon.SilverArrow => Stroke.SilverArrow,
            Weapon.Powder => Stroke.Powder,
            Weapon.FireRod => Stroke.FireRod,
            Weapon.IceRod => Stroke.IceRod,
            Weapon.Bombos or Weapon.Ether or Weapon.Quake => Stroke.Medallion,
            _ => Stroke.Other,
        };
    }

    // ---- against Link

    // eighths of a heart, block by block
    private static readonly int[] s_normal = [4, 4, 8, 10, 10, 14, 16, 20, 22, 26];
    private static readonly int[] s_heavy = [8, 12, 12, 18, 20, 26, 30, 32, 36, 40];

    // the blue mail takes a quarter off, the red one half
    private static float Mail => Game.Memory.link_armor switch { 0 => 1, 1 => .75f, _ => .5f };

    private const string Rest = "blows.rest";

    /// What a gift or the easy way takes off every blow against him (1: nothing).
    public static float Armour { get; set; } = 1;

    /// A blow against Link in eighths of a heart, as the curve says.
    public static int AgainstLink(int floor, bool heavy)
    {
        int block = Math.Clamp((floor - 1) / 10, 0, 9);
        float blow = (heavy ? s_heavy : s_normal)[block] * Modes.Soft * Mail;
        if (Armour >= 1)
        {
            return Math.Max(1, (int)MathF.Round(blow));
        }
        // (5 percent of a small blow is less than the smallest piece of a heart: what is left over waits for the next blow)
        var notes = Tower.Now.Climb.Notes;
        int parts = (int)MathF.Round(MathF.Round(blow) * Armour * 100) + notes.GetValueOrDefault(Rest, 50);
        int whole = Math.Max(1, parts / 100);
        notes[Rest] = Math.Clamp(parts - whole * 100, 0, 99);
        return whole;
    }

    /// Is this one's touch a heavy blow? (null: an arrow, a javelin, a fire: a normal one.)
    public static bool IsHeavy(Sprite attacker, bool elite)
    {
        if (attacker == null)
        {
            return false;
        }
        return elite || attacker.Kind == ActorKind.Boss || Bestiary.Of(attacker.GameType)?.Heavy == true;
    }

    /// As a climb starts and ends.
    public static void Reset()
    {
        Array.Fill(s_gift, 1);
        Armour = 1;
        Lucky = 10;
        Beam = .5f;
        s_half = 0;
        Array.Clear(s_button);
    }
}
