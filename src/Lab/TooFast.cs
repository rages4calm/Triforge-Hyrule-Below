using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// "I killed him too fast": the robot that knows the trick plays (HB_DUEL=1), and on top of its sword everything else falls on
/// the boss. HB_FAST=1: as soon as a blow counts, the strongest there is, in every single frame. 2: every weapon of the engine,
/// any moment, open or shut. 3: another mod takes his health by hand (Sprite.Damage), 40 of 100 every two seconds. 4: another
/// mod's spell that hurts whatever is near (Sprite.HurtBy), every second. In the end: how many blows met him while he was open,
/// how many of them counted, and in what he does the parts changed.
internal sealed class TooFast : Part
{
#pragma warning disable CA2255   // (so it joins the parts by itself, and the list in Lab.cs stays as it is)
    [ModuleInitializer]
    internal static void Join() => Parts.All.Add(new TooFast());
#pragma warning restore CA2255

    private readonly Random _dice = new(Lab.Number("DICE", 1));
    private int _wounds, _met, _counted, _wasOpen, _shutBlows;
    private bool _open;

    public override void Arrive(Floor floor, Way way) => (_wounds, _met, _counted, _shutBlows, _open) = (floor.Record.Wounds, 0, 0, 0, false);

    public override void Frame(Floor floor)
    {
        if (!Lab.Has("FAST"))
        {
            return;
        }
        var boss = Tower.Part<HyruleBelow.Boss>();
        if (floor.Record.Wounds != _wounds)
        {
            _counted += Math.Max(0, floor.Record.Wounds - _wounds);
            Tower.Say($"FAST {Tower.Frame}: {_wounds} -> {floor.Record.Wounds} while {(boss.Fight as IWished)?.Now ?? "?"}, met open {_met}, shut {_shutBlows}, counted {_counted}");
            _wounds = floor.Record.Wounds;
        }
        if (boss.Fight is not { } fight || boss.IsDying || Game.Actors.Sprites.FirstOrDefault(s => s.Exists && fight.IsHis(s)) is not { } him)
        {
            return;
        }
        bool open = fight.Target(floor) != null;
        if (open && !_open)
        {
            _wasOpen = 0;
        }
        _open = open;
        _wasOpen++;
        switch (Lab.Number("FAST", 1))
        {
            case 1 when open:
                Blows.Own(him, 5);
                him.PendingDamage = 4;
                _met++;
                break;
            case 2 when _dice.Next(3) == 0 && !him.IgnoresProjectiles && Game.Memory.sprite_hit_timer[him.Slot] == 0:
                OfficeTest.Engine("ZeldaGame.Sprite", "Ancilla_CheckDamageToSprite_preset", him.Slot, _dice.Next(16));
                (_met, _shutBlows) = open ? (_met + 1, _shutBlows) : (_met, _shutBlows + 1);
                break;
            case 3 when Tower.Frame % 120 == 0:
                him.Damage(40);
                (_met, _shutBlows) = open ? (_met + 1, _shutBlows) : (_met, _shutBlows + 1);
                Tower.Say($"FAST {Tower.Frame}: his health is {him.Health} now, {(boss.Fight as IWished)?.Now}");
                break;
            case 4 when Tower.Frame % 60 == 0:
                him.HurtBy(60, Game.Link, 48);
                (_met, _shutBlows) = open ? (_met + 1, _shutBlows) : (_met, _shutBlows + 1);
                break;
        }
    }
}
