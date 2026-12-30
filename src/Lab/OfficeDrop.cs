using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_DROP=age: so many frames after he came to a big boss Link stands over the edge, once. HB_LOSE=age: he is out of hearts. HB_RAW=class: while he falls, one blow of the
/// engine's own class hits the boss (as an arrow that was still in the air). HB_KILL=age: the engine's health of the boss is gone, once, as
/// by something that does not ask the mod. What the body, the bar and the door do is in the log.
internal sealed class OfficeDrop : Part
{
#pragma warning disable CA2255   // (so it joins the parts by itself)
    [ModuleInitializer]
    internal static void Join() => Parts.All.Add(new OfficeDrop());
#pragma warning restore CA2255

    private int _age, _raw;
    private bool _dropped, _killed;
    private string _last = "";

    public override void Ready(Floor floor) => Tower.Say($"DROP {Tower.Frame}: the room of floor {floor.Number} is made");

    public override void Frame(Floor floor)
    {
        if (floor.Kind != FloorKind.Boss || !Lab.Has("DROP") && !Lab.Has("KILL") && !Lab.Has("LOSE"))
        {
            return;
        }
        _age++;
        if (!_dropped && _age == Lab.Number("DROP", -1))
        {
            _dropped = true;
            Game.Link.X = floor.ToWorldX(60);
            Game.Link.Y = floor.ToWorldY(330);
        }
        if (!_dropped && _age == Lab.Number("LOSE", -1))
        {
            _dropped = true;
            Tower.Part<Losing>().Lose();
        }
        if (_age == Lab.Number("TAKEN", -1))
        {
            Game.Memory.dung_savegame_state_bits |= 0x8000;   // (HB_TAKEN=age: as if he had the game's heart container from here)
        }
        if (!_killed && _age == Lab.Number("KILL", -1) && Body is { } body)
        {
            _killed = true;
            if (Lab.Has("GONE"))
            {
                body.Remove();   // (HB_GONE=1: not beaten, simply away)
                return;
            }
            Game.Memory.Set_sprite_health(body.Slot, 0);
            OfficeTest.Engine("ZeldaGame.Sprite", "Sprite_OutOfHealth", body.Slot);
        }
    }

    private static Sprite Body => Game.Actors.Sprites.FirstOrDefault(s => s.Exists && s.Kind == ActorKind.Boss);

    public override void Always()
    {
        if (!Lab.Has("DROP") && !Lab.Has("KILL") && !Lab.Has("LOSE"))
        {
            return;
        }
        if (_dropped && Tower.Here == null && Lab.Has("RAW") && ++_raw == 8 && Body is { } body)
        {
            OfficeTest.Engine("ZeldaGame.Sprite", "Ancilla_CheckDamageToSprite_preset", body.Slot, Lab.Number("RAW", 9));
        }
        var boss = Tower.Part<HyruleBelow.Boss>();
        var record = Tower.Shown?.Record;
        string now = $"on floor {Tower.Here?.Number.ToString() ?? "none"}, wounds {record?.Wounds}, open {record?.Open}, dying {boss.IsDying}, bar {boss.Bar?.Left:F2}, menu shut {Game.Memory.flag_block_link_menu}: {string.Join(", ", Game.Actors.Sprites.Where(s => s.Exists && s.Kind is ActorKind.Boss or ActorKind.Pickup).Select(s => $"{s.Name} state {s.State} health {s.Health}"))}";
        if (now != _last)
        {
            Tower.Say($"DROP {Tower.Frame}: {_last = now}");
        }
    }
}
