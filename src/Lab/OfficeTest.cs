using System.Reflection;
using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow
{
    internal sealed partial class ReceptionFight
    {
        /// What it does now, and (for the test) the shutter up at once.
        internal string Now => _does.ToString();
        internal void OpenNow() => Open(false);
    }
}

namespace HyruleBelow.Lab
{
    /// HB_CLASS=n on floor 10: a blow of the engine's damage class n (0 boomerang, 1-5 swords, 6 arrow, 7 hookshot, 8 bomb,
    /// 9 silver arrow, 10 powder, 11 fire rod, 12 ice rod, 13-15 medallions) as the weapon itself deals it, while the Front
    /// Desk is open. HB_AGAIN=frames between two (default 0: only one). What becomes of the body goes into the log.
    internal sealed class OfficeTest : Part
    {
#pragma warning disable CA2255   // (so it joins the parts by itself)
        [ModuleInitializer]
        internal static void Join() => Parts.All.Add(new OfficeTest());
#pragma warning restore CA2255

        private string _last = "";
        private int _since, _struck = -1;

        public override void Arrive(Floor floor, Way way) => (_since, _struck) = (Tower.Frame, -1);

        public override void Frame(Floor floor)
        {
            if (!Lab.Has("CLASS"))
            {
                return;
            }
            Game.Memory.link_health_current = Game.Memory.link_health_capacity;
            int cls = Lab.Number("CLASS", 1), age = Tower.Frame - _since, again = Lab.Number("AGAIN", 0);
            var m = Game.Memory;
            if (age == 60)
            {
                Tower.Say("rows of plain numbers: " + string.Join(" ", Enumerable.Range(0, 16).Select(c => m.Get_enemy_damage_data((int)Bestiary.PlainNumbers * 16 | c))) + "; the body's own: " + string.Join(" ", Enumerable.Range(0, 16).Select(c => m.Get_enemy_damage_data((int)SpriteId.Vitreous * 16 | c))) + $"; hurt like {Game.Sprites[SpriteId.Vitreous].HurtLike}; of the captains': " + string.Join(" ", Enumerable.Range(0, 16).Select(c => m.Get_enemy_damage_data((int)Bestiary.PlainNumbersAndStun * 16 | c))));
            }
            if (floor.Record.Open || Tower.Part<HyruleBelow.Boss>().Fight is not { } fight)
            {
                Tell(floor, null);
                return;
            }
            var desk = fight as ReceptionFight;
            if (age > 60 && (_struck < 0 || again > 0 && age - _struck >= again) && !floor.Record.Open)
            {
                if (desk != null && desk.Now != "Opens")
                {
                    desk.OpenNow();
                }
                if (fight.Target(floor) != null)
                {
                    _struck = age;
                    Engine("ZeldaGame.Sprite", "Ancilla_CheckDamageToSprite_preset", 0, cls);
                }
            }
            Tell(floor, desk?.Now);
        }

        private void Tell(Floor floor, string does)
        {
            var m = Game.Memory;
            string now = $"wounds {floor.Record.Wounds}, open {floor.Record.Open}, place 0: type {m.Get_sprite_type(0):X2} state {m.Get_sprite_state(0)}, bar {Tower.Part<HyruleBelow.Boss>().Bar?.Left:F2}, others {string.Join(",", Game.Actors.Sprites.Where(s => s.Exists && s.Slot != 0).Select(s => s.Name).Distinct())}";
            if (now != _last)
            {
                Tower.Say($"OFFICE {Tower.Frame} {does}: {_last = now}, health {m.Get_sprite_health(0)}");
            }
        }

        internal static void Engine(string type, string method, params object[] with)
        {
            var found = AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name == "Triforge.Game").SelectMany(a => a.GetTypes()).First(t => t.FullName.EndsWith(type));
            found.GetMethod(method, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, with);
        }
    }

    /// HB_MASH=seed: every weapon there is, at random and at any moment, on the boss of this floor: bumps into him with the real
    /// buttons, and blows of the engine's own classes. HB_ONLY=class: only that one. What nobody has planned goes into the log.
    internal sealed class MashTest : Part
    {
#pragma warning disable CA2255
        [ModuleInitializer]
        internal static void Join() => Parts.All.Add(new MashTest());
#pragma warning restore CA2255

        private Random _dice;
        private int _keys, _for, _age;
        private string _last = "";
        private bool _listens;

        public override void Begin(bool resumed)
        {
            if (Lab.Has("MASH") && !_listens)
            {
                _listens = true;
                _dice = new Random(Lab.Number("MASH", 1));
                Game.Events.Input.Read.Subscribe(input =>
                {
                    if (Tower.Climbing && Tower.Now.Here?.Kind == FloorKind.Boss)
                    {
                        input.Held = (Buttons)_keys;
                    }
                });
            }
        }

        public override void Always()
        {
            if (_dice != null && !Tower.Playing)
            {
                _keys = Tower.Frame % 40 < 3 ? (int)Buttons.A : 0;
            }
        }

        public override void Frame(Floor floor)
        {
            if (_dice == null || floor.Kind != FloorKind.Boss)
            {
                return;
            }
            var m = Game.Memory;
            var boss = Tower.Part<HyruleBelow.Boss>();
            m.link_health_current = m.link_health_capacity;
            m.link_magic_power = 128;
            _age++;
            m.link_item_bow = 2;
            m.link_item_boomerang = 1;
            m.link_item_hookshot = m.link_item_fire_rod = m.link_item_ice_rod = m.link_item_hammer = m.link_item_bombos_medallion = m.link_item_ether_medallion = m.link_item_quake_medallion = m.link_item_cane_somaria = m.link_item_cane_byrna = m.link_item_boots = 1;
            m.link_item_mushroom = 2;
            m.link_item_bombs = 20;
            m.link_num_arrows = 20;
            if (Game.Actors.Sprites.FirstOrDefault(s => s.Exists && s.Kind == ActorKind.Boss) is { } him && boss.Fight is { } fight)
            {
                int only = Lab.Number("ONLY", -1);
                if (_age % 23 == 0 && _dice.Next(3) == 0)
                {
                    int cls = only >= 0 ? only : _dice.Next(16);
                    if (!him.IgnoresProjectiles && m.sprite_hit_timer[him.Slot] == 0 && !Lab.Has("REAL"))
                    {
                        OfficeTest.Engine("ZeldaGame.Sprite", "Ancilla_CheckDamageToSprite_preset", him.Slot, cls);
                    }
                }
                if (--_for <= 0)
                {
                    _for = 4 + _dice.Next(26);
                    var at = fight.Target(floor) ?? (him.X - floor.ToWorldX(0) + 8, him.Y - floor.ToWorldY(0) + 24);
                    var (x, y) = FightTools.Feet(floor);
                    _keys = (at.X < x - 6 ? (int)Buttons.Left : at.X > x + 6 ? (int)Buttons.Right : 0) | (at.Y < y - 6 ? (int)Buttons.Up : at.Y > y + 6 ? (int)Buttons.Down : 0);
                    _keys |= _dice.Next(8) switch { < 4 => (int)Buttons.B, 4 or 5 => (int)Buttons.Y, 6 => (int)Buttons.A, _ => 0 };
                    if ((_keys & (int)Buttons.Y) != 0)
                    {
                        int[] items = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 12, 17, 18];
                        m.hud_cur_item = (byte)items[_dice.Next(items.Length)];
                    }
                }
                if ((_for & 7) == 0)
                {
                    _keys &= ~(int)(Buttons.B | Buttons.Y);
                }
            }
            var body = Game.Actors.Sprites.Where(s => s.Exists && s.Kind == ActorKind.Boss).Select(s => $"{s.Name}#{s.Slot} state {m.Get_sprite_state(s.Slot)}{(s.IsAlive ? "" : " dead")}{(s.Health < 90 ? " health " + s.Health : "")}");
            string now = $"floor {floor.Number} wounds {floor.Record.Wounds} dying {boss.IsDying} open {floor.Record.Open} bar {boss.Bar?.Left:F2}: {string.Join(", ", body)}; {string.Join(",", Game.Actors.Sprites.Where(s => s.Exists && s.Kind == ActorKind.Pickup).Select(s => s.Name))}";
            if (now != _last)
            {
                Tower.Say($"MASH {Tower.Frame}: {_last = now}");
            }
        }
    }
}
