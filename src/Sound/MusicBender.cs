using Triforge.Api;

namespace HyruleBelow;

/// What the climb does to the music: thinner and with more air the higher it is, backwards while Link falls, softer when a
/// file has to fade (the game only fades its own music and a pack's).
///
/// It sits on a sound bus. The game has mixed the music in already, so what is given back is the difference to what it should
/// be: the sum is the bent music alone. With nothing to do that is exactly nothing.
///
/// Bend runs on the sound's side, for one frame's sound at a time: it asks nobody anything and makes nothing new.
internal sealed class MusicBender
{
    private const int Ring = 1 << 19, Mask = Ring - 1;   // the last twelve seconds, to play them backwards
    private const float Slope = .15f;                    // seconds from forwards to standing still
    private const float Back = .16f, Again = .06f;       // seconds: from the tape to the live music; from one place of the tape to another
    private const float Tiny = 1e-18f;                   // (numbers too small are slow to reckon with)

    // ---- set by the game's side

    /// How high he is: 0 down on the lawn, 1 at the top.
    public volatile float Height;

    /// He falls.
    public volatile bool Backwards;

    /// The game's own music is off meanwhile: there is nothing to keep, and the tape lasts longer.
    public volatile bool Deaf;

    /// How loud the music shall be (1: as it comes), and in how many seconds it gets there.
    public volatile float Gain = 1, GainTakes = .01f;

    /// Counts the frames in which the music was not silent (is a file really heard?).
    public volatile int Heard;

    // ---- the sound's side

    private readonly float[] _ring = new float[Ring * 2];
    private long _written;                        // frames in all; the newest one is _written - 1
    private bool _onTape;
    private double _at, _from;                    // where the tape is read, and where it was read before the last leap
    private float _speed, _mix, _leap;            // the tape's speed; 1: only the tape, 0: only live; 1 to 0 after a leap
    private float _high, _gain = 1;
    private readonly float[] _low = new float[2], _top = new float[2], _cut = new float[2];
    private int _rate;
    private float _kLow, _kTop, _kCut, _kDamp;

    // the air up there: two crossing echoes, each behind two small rooms that blur it
    private const int Room = 1 << 15, RoomMask = Room - 1;
    private readonly float[][] _echo = [new float[Room], new float[Room]];
    private readonly float[][] _blur = [new float[4096], new float[4096], new float[4096], new float[4096]];
    private readonly float[] _damp = new float[2];
    private readonly int[] _echoLong = new int[2], _blurLong = new int[4];
    private int _step;

    public void Bend(SoundBusBlock block)
    {
        var input = block.Input;
        var output = block.Output;
        if (block.SampleRate != _rate)
        {
            Tune(block.SampleRate);
        }
        bool sounds = false;
        bool keeps = !Deaf;
        long first = _written;
        for (int i = 0; i < block.Frames && keeps; i++)
        {
            int k = (int)((first + i) & Mask) * 2;
            sounds |= (_ring[k] = input[i * 2]) != 0;
            sounds |= (_ring[k + 1] = input[i * 2 + 1]) != 0;
        }
        _written += keeps ? block.Frames : 0;
        Heard += sounds ? 1 : 0;

        bool falls = Backwards;
        float gain = Gain, height = Height;
        float gainStep = 1 / (Math.Max(.002f, GainTakes) * _rate), slow = 1f / _rate / .5f, turn = 1 / (Slope * _rate);
        if (falls && !_onTape)
        {
            // (it begins as the live music itself: no seam)
            (_onTape, _at, _speed, _mix, _leap) = (true, first, 1, 1, 0);
        }
        if (!_onTape && _high < 1e-4f && height == 0 && gain == 1 && _gain == 1)
        {
            _high = 0;
            Rest(input, block.Frames);
            return;
        }
        for (int i = 0; i < block.Frames; i++)
        {
            float inL = input[i * 2], inR = input[i * 2 + 1];
            _high += (height - _high) * slow;
            _gain = _gain < gain ? Math.Min(gain, _gain + gainStep) : Math.Max(gain, _gain - gainStep);
            float l = inL * _gain, r = inR * _gain;
            if (_onTape)
            {
                long now = keeps ? first + i : first - 1;
                Read(_at, now, out float tl, out float tr);
                if (_leap > 0)
                {
                    Read(_from, now, out float ol, out float or);
                    float s = _leap * _leap * (3 - 2 * _leap);
                    (tl, tr) = (tl + (ol - tl) * s, tr + (or - tr) * s);
                    _from += _speed;
                    _leap -= 1 / (Again * _rate);
                }
                float m = _mix * _mix * (3 - 2 * _mix);
                (l, r) = (l + (tl - l) * m, r + (tr - r) * m);
                _speed = falls ? Math.Max(-1, _speed - turn) : Math.Min(1, _speed + turn);
                _at += _speed;
                if (!falls && (_mix -= 1 / (Back * _rate)) <= 0)
                {
                    _onTape = false;
                }
                else if (falls && _leap <= 0 && (now - _at > Ring - (keeps ? 3 : 1) * _rate || _at < 4))
                {
                    // the tape is at its beginning: once more from now
                    (_from, _at, _leap) = (_at, now, 1);
                }
            }
            (l, r) = (Thin(l, 0), Thin(r, 1));
            Air(ref l, ref r);
            output[i * 2] = l - inL;
            output[i * 2 + 1] = r - inR;
        }
    }

    // nothing to do: only what the filters remember goes on, so that they can begin at any moment
    private void Rest(ReadOnlySpan<float> input, int frames)
    {
        for (int i = 0; i < frames * 2; i++)
        {
            int side = i & 1;
            _low[side] += (input[i] - _low[side]) * _kLow + Tiny;
            _top[side] += (input[i] - _top[side]) * _kTop + Tiny;
        }
    }

    // less body, a little more edge
    private float Thin(float x, int side)
    {
        _low[side] += (x - _low[side]) * _kLow + Tiny;
        _top[side] += (x - _top[side]) * _kTop + Tiny;
        return (x - .66f * _high * _low[side] + .30f * _high * (x - _top[side])) * (1 + .10f * _high);
    }

    private void Air(ref float l, ref float r)
    {
        float wet = Math.Max(0, _high - .4f) * .5f;   // (from about floor 55 on)
        for (int side = 0; side < 2; side++)
        {
            float x = side == 0 ? l : r;
            _cut[side] += (x - _cut[side]) * _kCut + Tiny;
            float back = _echo[1 - side][(_step - _echoLong[1 - side]) & RoomMask];
            _damp[side] += (back - _damp[side]) * _kDamp + Tiny;
            float into = (x - _cut[side]) * .7f + _damp[side] * .46f;
            for (int k = side * 2; k < side * 2 + 2; k++)
            {
                float old = _blur[k][(_step - _blurLong[k]) & 4095], now = into + .55f * old;
                _blur[k][_step & 4095] = now;
                into = old - .55f * now;
            }
            _echo[side][_step & RoomMask] = into;
            if (side == 0)
            {
                l += _damp[0] * wet;
            }
            else
            {
                r += _damp[1] * wet;
            }
        }
        _step++;
    }

    // One moment of the tape, between two samples: a curve through four of them.
    private void Read(double at, long newest, out float l, out float r)
    {
        long n = (long)Math.Floor(at);
        float t = (float)(at - n);
        int a = Place(n - 1, newest), b = Place(n, newest), c = Place(n + 1, newest), d = Place(n + 2, newest);
        l = Curve(_ring[a], _ring[b], _ring[c], _ring[d], t);
        r = Curve(_ring[a + 1], _ring[b + 1], _ring[c + 1], _ring[d + 1], t);
    }

    private static int Place(long n, long newest) => (int)(Math.Clamp(n, 0, newest) & Mask) * 2;

    private static float Curve(float a, float b, float c, float d, float t) =>
        b + .5f * t * (c - a + t * (2 * a - 5 * b + 4 * c - d + t * (3 * (b - c) + d - a)));

    private void Tune(int rate)
    {
        _rate = rate;
        _onTape = false;
        _kLow = Pass(230);
        _kTop = Pass(4500);
        _kCut = Pass(400);
        _kDamp = Pass(3800);
        int Long(float ms, int most) => Math.Min(most - 1, (int)(ms * rate / 1000));
        (_echoLong[0], _echoLong[1]) = (Long(187, Room), Long(241, Room));
        (_blurLong[0], _blurLong[1], _blurLong[2], _blurLong[3]) = (Long(13.7f, 4096), Long(29.3f, 4096), Long(16.1f, 4096), Long(25.7f, 4096));

        float Pass(float hertz) => 1 - MathF.Exp(-MathF.Tau * hertz / rate);
    }
}
