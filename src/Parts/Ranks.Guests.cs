using Triforge.Api;

namespace HyruleBelow;

/// Blows that another mod deals out. The tower counts blows and not health: a captain has so many, whatever strikes him. A mod
/// can go around that in two ways. It takes the engine's own health of a foe away (Creature.Damage tells nobody), and a captain
/// of 200 dies of nine such blows in two seconds; or it calls Hurt with the greatest weapon there is, which nobody has fired.
///
/// So the health is put back, and either way it is ONE cut of the sword: as often as the sword could strike, on a captain or a
/// boss every one and a half seconds. The other mod still works, it only does not end the fight for him.
///
/// Nothing of this runs while only mods are there that change no fight (Ranks.Mods.cs): such a climb is the same as ever.
internal sealed partial class Ranks
{
    /// A floor's note: so many blows of another mod counted there.
    public const string Guest = "guest";

    private const int Between = 90;     // frames between two of them on a captain or a boss
    private const int ShotFor = 45;     // so long after a shot was last seen its blow may still come

    private static readonly Sprite[] s_whose = new Sprite[16];
    private static readonly int[] s_should = new int[16], s_guestAt = new int[16];   // the health it should have; the last such blow on it
    private static readonly bool[] s_ours = new bool[16];                            // the next unknown blow on it is one of this mod
    private static readonly int[] s_shot = new int[256];                             // when each kind of shot was last in the air

#if LAB
    private static bool Guests => Lab.Lab.Has("GUESTS") || Mods.Any(mod => !mod.Fair);
#else
    private static bool Guests => Mods.Any(mod => !mod.Fair);
#endif

    /// How many blows of another mod counted on this floor.
    public static int GuestsOn(Floor floor) => floor.Record.Notes.GetValueOrDefault(Guest);

    private static bool IsGreat(Sprite foe) => foe.Kind == ActorKind.Boss || Captain.Is(foe);

    // every frame: who has lost health that nobody told us of?
    private static void Guard()
    {
        if (!Guests || Tower.Here == null || Tower.Riding)
        {
            return;
        }
        for (int k = 0; k < 10; k++)
        {
            s_shot[Game.Memory.Get_ancilla_type(k)] = Tower.Frame;
        }
        foreach (var foe in Game.Actors.Sprites)
        {
            int slot = foe.Slot;
            if (slot is < 0 or > 15 || foe.ModType != null || !foe.Exists || !foe.IsAlive || !IsGreat(foe) && !Blows.HasLife(foe))
            {
                continue;
            }
            int now = foe.Health;
            if (s_whose[slot] != foe || now >= s_should[slot])
            {
                if (s_whose[slot] != foe)
                {
                    (s_guestAt[slot], s_ours[slot]) = (-Between, false);
                }
                (s_whose[slot], s_should[slot]) = (foe, now);
                continue;
            }
            foe.Health = s_should[slot];
            // (while it still flashes from the last blow, no other one counts: the engine's own rule for the sword)
            if (foe.HitFlash == 0 && foe.PendingDamage == 0 && (Game.Memory.Get_sprite_hit_timer(slot) & 0x80) == 0 && Takes(foe))
            {
                Blows.Own(foe, 1);
                foe.PendingDamage = 4;
                foe.HitFlash = 25;
            }
        }
    }

    // (after all the others: what this blow leaves it is right)
    public override void Hit(Sprite foe, DamageArgs blow)
    {
        if (foe.Slot is >= 0 and < 16 && foe.ModType == null)
        {
            s_should[foe.Slot] = Math.Max(0, foe.Health - (blow.Cancel ? 0 : blow.Amount));
        }
    }

    // a blow of another mod counts now, and is written down
    private static bool Takes(Sprite foe)
    {
        int slot = foe.Slot, since = Math.Abs(Tower.Frame - s_guestAt[slot]);
        if (since > 0 && since < Between && IsGreat(foe))
        {
            return false;
        }
        if (since > 0)
        {
            s_guestAt[slot] = Tower.Frame;
            var notes = Tower.Here.Record.Notes;
            notes[Guest] = notes.GetValueOrDefault(Guest) + 1;
        }
        return true;
    }

    /// This mod strikes it itself: that is no guest's blow.
    public static void Ours(Sprite foe)
    {
        if (foe.Slot is >= 0 and < 16)
        {
            s_ours[foe.Slot] = true;
        }
    }

    /// What this blow is worth, when it may be one that nobody dealt out.
    public static float Worth(Sprite foe, Stroke stroke, float worth)
    {
        if (foe.Slot is < 0 or > 15 || Tower.Here == null)
        {
            return worth;
        }
        bool ours = s_ours[foe.Slot];
        if (stroke == Stroke.Other)
        {
            s_ours[foe.Slot] = false;
        }
        if (!Guests || (stroke == Stroke.Other ? ours : IsReal(stroke)))
        {
            return worth;
        }
        return Takes(foe) ? Math.Min(1, worth) : 0;
    }

    // is, or was a moment ago, such a thing in the air? (Of the sword and what is worth no more than a cut nobody asks.)
    private static bool IsReal(Stroke stroke) => stroke switch
    {
        Stroke.SilverArrow or Stroke.Arrow => Was(AncillaId.Arrow),
        Stroke.Bomb => Was(AncillaId.Bomb) || Was(AncillaId.BigBombExplosion),
        Stroke.FireRod => Was(AncillaId.FireRodShot) || Was(AncillaId.LampFlame),
        Stroke.IceRod => Was(AncillaId.IceRodShot),
        Stroke.Medallion => Was(AncillaId.Bombos) || Was(AncillaId.Ether) || Was(AncillaId.Quake),
        _ => true,
    };

    private static bool Was(AncillaId shot) => Math.Abs(Tower.Frame - s_shot[(int)shot]) < ShotFor;
}
