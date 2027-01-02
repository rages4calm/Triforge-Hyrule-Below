using Triforge.Api;

namespace HyruleBelow;

/// The hour, the weather and the season outside: the world's own (Living World's, any mod's: Game.Time, Game.Weather), read
/// and shown on the land, never in the rooms. Without such a mod the tower has a day of its own.
internal sealed class Outside : Part
{
    public override bool OnStage => true;

    private readonly Dice _dice = new();
    private (int X, int Y, int Size, uint Color)[] _lamps, _pale;
    private double _clock = -1;

    /// How many times faster than a day of 24 minutes, where the tower itself moves the clock on (tests).
    public int Speed { get; set; } = 1;
    private double? _rate;          // the clock's own speed, when it stood still and we let it go on
    private int _strike = 999;      // frames since the last lightning
    private int _nextStrike = 120;
    private bool _began;            // from now on the weather changes softly

    /// Another part's hour for now, whatever the clock says: how dark (0-1), how orange (0-1), how much of the other world.
    /// Null: the world's own. Set it each frame.
    public (float Night, float Dusk, float Dark)? Instead { get; set; }

    public override void Begin(bool resumed)
    {
        _began = false;
        _strike = 999;
        _nextStrike = 120;
        _rate = null;
        Instead = null;
        _lamps = null;
    }

    public override void End()
    {
        if (_rate is { } rate)
        {
            Game.Time.MinutesPerFrame = rate;
            _rate = null;
        }
    }

    public override void Always()
    {
        var view = Tower.View;
        var time = Game.Time;
        if (time.MinutesPerFrame == 0)
        {
            // it stands still indoors: up here it goes on, a whole day in 24 minutes
            _rate ??= 0;
            time.MinutesPerFrame = Speed * 1440.0 / (24 * 3600);
        }
        // Living World holds the clock while Link is indoors, and without it nobody moves it on. Up here the day goes on; it
        // runs evenly, at the speed that stands there, so that Living World's weather changes with the hours as well
        if (time.Minutes == _clock && Game.World.Module == GameModule.Dungeon)
        {
            time.Minutes += time.MinutesPerFrame;
        }
        _clock = time.Minutes;
        double hour = _clock % 1440 / 60;
        float grey = view.Air.Grey;
        view.Night = Sun(hour, time.Sunrise, time.Sunset);
        view.Dusk = Glow(hour, time.Sunrise, time.Sunset) * (1 - .75f * Math.Clamp((grey - .2f) / .6f, 0, 1));
        // the evening of floor 50, and the land after Agahnim's last spell
        var ending = Tower.Part<FirstEnding>();
        view.Night += (.13f - view.Night) * ending.Evening;
        view.Dusk += (1 - view.Dusk) * ending.Evening;
        view.Dark = ending.World;
        if (Instead is { } other)
        {
            (view.Night, view.Dusk, view.Dark) = other;
            Instead = null;
        }
        if (_lamps == null || _lampsFor != Captives.Freed)
        {
            // one light more before a house for everybody he has freed, brighter than a window
            _lampsFor = Captives.Freed;
            var homes = HouseLamps();
            homes = homes.Concat(homes.Where((_, i) => i % 7 == 0).Take(_lampsFor).Select(h => (h.X + 14, h.Y + 34, 34, LandView.Rgb(255, 226, 150)))).ToArray();
            _lamps = homes.Where(h => !Stolen.IsGone(h.X, h.Y, false)).ToArray();   // (nobody puts a light into a hole)
            _pale = homes.Where(h => !Stolen.IsGone(h.X, h.Y, true)).Select((l, i) => (l.X, l.Y, l.Size * 3 / 4, i % 3 == 0 ? LandView.Rgb(150, 220, 190) : LandView.Rgb(196, 150, 240))).ToArray();
        }
        // (over there nobody keeps a warm light in the window)
        view.Lamps = view.Dark < .5f ? _lamps : _pale;
        if (Tower.Shown is { } floor)
        {
            // the player's "Room ambience" dims a room by the lamps that burn in it: not at all under the open sky, and elsewhere
            // never below three lamps (a riddle's lamps are not the game's own, and the land outside would get dark with the room)
            bool sky = floor.Number == 0 || floor.IsGarden;
            Game.Memory.dung_num_lit_torches = sky ? (byte)8 : Math.Max(Game.Memory.dung_num_lit_torches, (byte)3);
        }
        Air(view, Tower.Height, view.Dark > .5f);
        Lightning(view);
    }

    // how closed the sky is, what falls, what lies on the land
    private void Air(TowerView view, float h, bool dark)
    {
        var weather = Game.Weather;
        var time = Game.Time;
        var kind = dark ? WeatherKind.Clear : weather.Kind;
        float below = 1 - Scene.Smooth((h - 28) / 14);   // over the clouds nothing falls
        var (cover, grey, rain, snow, fog) = kind switch
        {
            WeatherKind.Cloudy => (.72f, .45f, 0f, 0f, 0f),
            WeatherKind.Rain => (1f, .80f, .65f, 0f, .05f),
            WeatherKind.Storm => (1f, 1f, 1f, 0f, .08f),
            WeatherKind.Snow => (.94f, .30f, 0f, .65f, .10f),
            WeatherKind.Blizzard => (1f, .50f, 0f, 1f, .35f),
            WeatherKind.Fog => (.55f, .30f, 0f, 0f, .85f),
            _ => (.22f, 0f, 0f, 0f, 0f),
        };
        ref var air = ref view.Air;
        air.Cover = To(air.Cover, cover);
        air.Grey = To(air.Grey, grey);
        air.Rain = To(air.Rain, rain * below);
        air.Snow = To(air.Snow, snow * below);
        air.Fog = To(air.Fog, fog);
        air.White = To(air.White, dark ? 0 : (float)weather.SnowCover);
        air.Autumn = To(air.Autumn, time.Season == Season.Autumn && !dark ? .55f + .45f * (float)time.SeasonProgress : 0);
        air.Wind = To(air.Wind, weather.Wind == 0 ? .8f : (float)Math.Clamp(weather.Wind, -3.5, 3.5));
        view.Drift += air.Wind * .23f;
        _began = true;
    }

    private float To(float now, float aim) => _began ? now + Math.Clamp(aim - now, -.006f, .006f) : aim;

    /// A lightning over the land there (the tower's pixels), whatever the weather is.
    public void Strike(float x, float y)
    {
        _strike = 0;
        (Tower.View.Air.FlashX, Tower.View.Air.FlashY) = (x, y);
    }

    // one slow glow inside the clouds, never a flicker; the player's "Dim flashes" softens it like the game's own
    private void Lightning(TowerView view)
    {
        ref var air = ref view.Air;
        if (Game.Weather.Kind == WeatherKind.Storm && view.Dark < .5f && --_nextStrike <= 0)
        {
            _strike = 0;
            _nextStrike = 90 + _dice.Next(260);
            air.FlashX = view.CamX + _dice.Next(-900, 900);
            air.FlashY = view.CamY + _dice.Next(-700, 700);
        }
        float glow = _strike < 12 ? .9f * Scene.Smooth(_strike / 12f) : _strike < 100 ? .9f * MathF.Exp(-(_strike - 12) / 20f) : 0;
        bool dim = (Game.Memory.Byte(Game.Memory.kRam_Features0 + 2) & 1) != 0;
        air.Flash = glow * (dim ? 3f / 14 : 1);
        _strike++;
    }

    // how dark: quite dark an hour after the sunset
    private static float Sun(double hour, double rise, double set)
    {
        return hour > set - .1 ? Scene.Smooth((float)((hour - (set - .1)) / 1.15)) : hour < rise + .1 ? 1 - Scene.Smooth((float)((hour - (rise - 1.05)) / 1.15)) : 0;
    }

    // the orange light: from two hours before the sunset until the dark
    private static float Glow(double hour, double rise, double set)
    {
        double d = hour > 12 ? hour - set : rise - hour;
        return d < -1.9 || d > 1.0 ? 0 : d < 0 ? Scene.Smooth((float)((d + 1.9) / 1.5)) : 1 - Scene.Smooth((float)d);
    }

    // the villages' windows at night: by the doors of the game's own list
    private int _lampsFor;   // (so many he has freed)

    private static (int X, int Y, int Size, uint Color)[] HouseLamps()
    {
        int[] homes = [0x18, 0x1B, 0x13, 0x16, 0x22, 0x28, 0x29, 0x2C, 0x34, 0x35, 0x02, 0x30, 0x1E, 0x03, 0x11];
        var areas = Game.Data.Assets.Get("kOverworld_Entrance_Area");
        var places = Game.Data.Assets.Get("kOverworld_Entrance_Pos");
        var lamps = new List<(int X, int Y, int Size, uint Color)>();
        for (int i = 0; i * 2 + 1 < areas.Length; i++)
        {
            int area = BitConverter.ToUInt16(areas, i * 2), tile = BitConverter.ToUInt16(places, i * 2) / 2;
            int x = (area & 7) * 512 + tile % 64 * 16 + 8, y = (area >> 3) * 512 + tile / 64 * 16 + 8;
            if (!homes.Contains(area) || lamps.Any(l => Math.Abs(l.X - x) < 20 && Math.Abs(l.Y - y) < 20))
            {
                continue;
            }
            int k = i * 7 % 5;
            lamps.Add((x, y + 4, 26, LandView.Rgb(255, 180, 82)));
            lamps.Add((x - 34 + k * 3, y - 20 - k * 2, 15, LandView.Rgb(255, 208, 128)));
            if (k != 2)
            {
                lamps.Add((x + 30 + k * 4, y - 16 + k * 3, 15, LandView.Rgb(255, 198, 108)));
            }
        }
        return lamps.ToArray();
    }
}
