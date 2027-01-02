using Triforge.Api;

namespace HyruleBelow;

/// Everything on the floor that hurts, as it is in this frame: looked up once, for all whom the computer plays.
internal static class Sight
{
    public struct Danger
    {
        public Sprite Body;
        public SpriteId Id;
        public int Slot, Age;
        public float X, Y, W, H;       // its box, room pixels
        public float DX, DY;           // pixels a frame
        public bool Shot, Trap, Foe;   // Foe: can be beaten with the sword
        public bool Live;              // touching it now hurts worse than a bump (electric, a whirling ball)
        public bool Stops;             // a shield held against it stops it
        public bool Asleep;            // it lies there and does nothing until somebody runs against it
        public int Turns;              // a bar of fire round its middle: how far it turns in a frame (512: once round); 0: none
        public float Angle;
        public readonly float CX => X + W / 2;
        public readonly float CY => Y + H / 2;
    }

    public static readonly Danger[] All = new Danger[64];
    public static int Count;

    /// What lies there to be picked up (left upper corner, room pixels).
    public static readonly (float X, float Y, SpriteId Id, int Age)[] Finds = new (float, float, SpriteId, int)[32];
    public static int FindCount;

    /// What stands in everybody's way and is no part of the walls: the block, the riddle's ball (left upper
    /// tiles of 2 x 2).
    public static readonly List<int> Blocks = new();

    /// Where it is better not to walk: round a bar of fire, a dog on its chain (tile + 4096 * radius in tiles).
    public static readonly List<int> Zones = new();

    /// What each of those who play here goes for (chests 1-8, pots from 9 on), and when he said so: nobody runs for what another one is at.
    public static readonly (int What, int When)[] Claims = new (int, int)[Crew.Most];

    private static int s_frame = -1;
    private static Floor s_floor;
    private static readonly int[] s_seen = new int[64];   // by slot: since when it is there
    private static readonly Sprite[] s_who = new Sprite[64];

    public static void Look(Floor floor)
    {
        int now = Tower.Now.Frame;
        if (s_frame == now && s_floor == floor)
        {
            return;
        }
        (s_frame, s_floor) = (now, floor);
        Count = FindCount = 0;
        Blocks.Clear();
        Zones.Clear();
        if (Tower.Now.Part<Goals>() is { } goals && goals.SetupOf(floor)?.Block != null && goals.BlockPlace is { } lies)
        {
            Blocks.Add((int)lies.Y / 8 * 64 + (int)lies.X / 8);
        }
        if (Tower.Now.Part<Wind>()?.BallCell is { } ball)
        {
            Blocks.Add(ball.Y * 64 + ball.X);
        }
        foreach (var planned in floor.Plan.Foes)
        {
            if (planned.Kind == (int)SpriteId.ChainChomp)
            {
                Zones.Add(planned.Y / 8 * 64 + planned.X / 8 + 4096 * 8);
            }
        }
        int wx = floor.ToWorldX(0), wy = floor.ToWorldY(0);
        var foes = Tower.Now.Part<Foes>();
        foreach (var body in Game.Actors.Sprites)
        {
            if (!body.Exists || (uint)body.Slot >= 64)
            {
                continue;
            }
            if (s_who[body.Slot] != body)
            {
                s_who[body.Slot] = body;
                s_seen[body.Slot] = now;
            }
            int age = now - s_seen[body.Slot];
            var kind = body.Kind;
            if (kind == ActorKind.Pickup)
            {
                if (FindCount < Finds.Length && body.ModType == null)
                {
                    Finds[FindCount++] = (body.X - wx, body.Y - wy, body.GameType, age);
                }
                continue;
            }
            if (kind is not (ActorKind.Enemy or ActorKind.Boss or ActorKind.Hazard or ActorKind.Projectile) || !body.IsAlive || body.ModType != null || body.IsLookout || Count == All.Length)
            {
                continue;
            }
            var id = body.GameType;
            if (id == SpriteId.BombSoldier && !foes.IsOurs(body) && Tower.Now.Here?.Kind == FloorKind.Captain)
            {
                continue;
            }
            var box = body.HitBox;
            if (box.Width <= 0)
            {
                box = new Box(body.X, body.Y, 16, 16);
            }
            bool shot = body.IsShot, trap = Bestiary.Of(id) is { Role: FoeRole.Trap } || kind == ActorKind.Hazard;
            bool fire = id is SpriteId.FireBarClockwise or SpriteId.FireBarCounterClockwise;
            if (fire)
            {
                Zones.Add(Math.Clamp((body.Y - wy) / 8, 0, 63) * 64 + Math.Clamp((body.X - wx) / 8, 0, 63) + 4096 * 10);
            }
            All[Count++] = new Danger
            {
                Body = body, Id = id, Slot = body.Slot, Age = age,
                X = box.X - wx, Y = box.Y - wy, W = box.Width, H = box.Height,
                DX = body.VelocityX / 16f, DY = body.VelocityY / 16f,
                Turns = fire ? id == SpriteId.FireBarClockwise ? -2 : 2 : 0, Angle = fire ? body.VarA | body.VarB << 8 : 0,
                Shot = shot, Trap = trap, Foe = !shot && !trap && kind is ActorKind.Enemy or ActorKind.Boss,
                Stops = shot && body.BlockedByShield && Game.Memory.link_shield_type != 0,
                Asleep = id == SpriteId.Stal && body.AiState == 0,
                Live = id == SpriteId.BallAndChainTrooper && body.AiState >= 2 || id is SpriteId.BlueBari or SpriteId.RedBari && body.AiState != 0 && body.Timer > 0,
            };
        }
    }

    public static void Forget()
    {
        Array.Clear(s_who);
        Array.Clear(All);
        s_floor = null;
        s_frame = -1;
        Count = FindCount = 0;
    }
}
