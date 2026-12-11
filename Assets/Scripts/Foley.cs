using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
// Synthesised natural sounds, built once at start-up: a tiger's padded paws on leaf litter, stone, mud
// and water, and looping monsoon rain made of hiss, rumble and thousands of single drops.
// Several takes of each paw sound are made so consecutive steps never repeat exactly.
static class Foley
{
    public enum Floor { Litter, Stone, Mud, Water }

    // RBJ biquad filter.
    struct Biquad
    {
        float b0, b1, b2, a1, a2, x1, x2, y1, y2;
        static Biquad Make(float b0, float b1, float b2, float a0, float a1, float a2) =>
            new Biquad { b0 = b0 / a0, b1 = b1 / a0, b2 = b2 / a0, a1 = a1 / a0, a2 = a2 / a0 };
        public static Biquad Low(float f, float q, int rate)
        {
            float w = 2 * PI * f / rate, c = Cos(w), a = Sin(w) / (2 * q);
            return Make((1 - c) / 2, 1 - c, (1 - c) / 2, 1 + a, -2 * c, 1 - a);
        }
        public static Biquad High(float f, float q, int rate)
        {
            float w = 2 * PI * f / rate, c = Cos(w), a = Sin(w) / (2 * q);
            return Make((1 + c) / 2, -(1 + c), (1 + c) / 2, 1 + a, -2 * c, 1 - a);
        }
        public static Biquad Band(float f, float q, int rate)
        {
            float w = 2 * PI * f / rate, c = Cos(w), a = Sin(w) / (2 * q);
            return Make(a, 0, -a, 1 + a, -2 * c, 1 - a);
        }
        public float Run(float x)
        {
            float y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x; y2 = y1; y1 = y;
            return y;
        }
    }

    static System.Random rng = new System.Random(4301);
    static float R => (float)rng.NextDouble();
    static float N => (float)rng.NextDouble() * 2 - 1;

    static void Normalise(float[] s, float peak)
    {
        float m = 1e-5f;
        foreach (var v in s) m = Max(m, Abs(v));
        for (int i = 0; i < s.Length; i++) s[i] *= peak / m;
    }

    // A short noise burst through a band filter, added at a sample offset: one leaf crackle,
    // grit grain or raindrop.
    static void Grain(float[] s, int at, int stride, int channel, float length, float freq, float q, float amp, int rate)
    {
        var f = Biquad.Band(freq, q, rate);
        int n = (int)(length * rate);
        for (int i = 0; i < n * 3; i++)
        {
            int k = at + i;
            if (k * stride + channel >= s.Length) break;
            float e = i < n ? 1 - (float)i / n : 0;
            s[k * stride + channel] += f.Run(N * e * e) * amp;
        }
    }

    public static AudioClip[] Paws(Floor floor, int takes)
    {
        const int rate = 44100;
        var clips = new AudioClip[takes];
        for (int t = 0; t < takes; t++)
        {
            float length = floor == Floor.Water ? .34f : floor == Floor.Mud ? .3f : .24f;
            var s = new float[(int)(length * rate)];
            // The weight landing through a soft pad: a low thud that drops in pitch, never a click.
            float f0 = floor == Floor.Stone ? 105 + 25 * R : 62 + 22 * R, phase = 0;
            float tau = floor == Floor.Stone ? .022f : .038f;
            var pad = Biquad.Low(floor == Floor.Stone ? 520 : 330, .7f, rate);
            for (int i = 0; i < s.Length; i++)
            {
                float u = (float)i / rate;
                float env = Min(1, u / .004f) * Exp(-u / tau);
                phase += 2 * PI * (f0 * (.72f + .28f * Exp(-u / .03f))) / rate;
                s[i] = .55f * Sin(phase) * env + .38f * pad.Run(N) * Min(1, u / .002f) * Exp(-u / (tau * .7f));
            }
            switch (floor)
            {
                case Floor.Litter:
                    // Dry leaves and twigs crackling under the paw, densest just after contact.
                    int crackles = 7 + rng.Next(9);
                    for (int c = 0; c < crackles; c++)
                    {
                        float when = .004f + .09f * R * R;
                        Grain(s, (int)(when * rate), 1, 0, .0012f + .004f * R, 1400 + 4200 * R, 1.5f + 3 * R, .22f * (.35f + R) * (1 - when * 6), rate);
                    }
                    Grain(s, 0, 1, 0, .03f, 2600, .6f, .05f, rate);
                    break;
                case Floor.Stone:
                    // Claws and grit scraping on rock.
                    Grain(s, (int)(.003f * rate), 1, 0, .045f, 3200 + 900 * R, 1.2f, .2f, rate);
                    for (int c = 0; c < 5; c++) Grain(s, (int)((.005f + .05f * R) * rate), 1, 0, .0008f, 5000 + 3000 * R, 4, .12f * R, rate);
                    break;
                case Floor.Mud:
                    {
                        // Wet suction as the paw sinks and lifts: a resonance sweeping upward.
                        float sweep = 280 + 120 * R, low = 0, band = 0;
                        for (int i = 0; i < s.Length; i++)
                        {
                            float u = (float)i / rate;
                            // State-variable filter, so the resonance can glide every sample without clicks.
                            float fc = 2 * Sin(PI * sweep * (1 + 2.2f * u / length) / rate);
                            float high = N - low - .25f * band;
                            band += fc * high; low += fc * band;
                            float env = Sin(PI * Clamp01((u - .02f) / (length * .8f)));
                            s[i] += band * .35f * env * env;
                        }
                        Drops(s, 3, .05f, length * .8f, rate);
                        break;
                    }
                case Floor.Water:
                    {
                        // A splash: bright spray noise, then droplets falling back.
                        var spray = Biquad.Band(1500 + 700 * R, .8f, rate);
                        for (int i = 0; i < s.Length; i++)
                        {
                            float u = (float)i / rate;
                            s[i] += spray.Run(N) * .7f * Min(1, u / .006f) * Exp(-u / .07f);
                        }
                        Drops(s, 5 + rng.Next(4), .03f, length * .9f, rate);
                        break;
                    }
            }
            Normalise(s, .9f);
            clips[t] = AudioClip.Create("Paw " + floor + " " + t, s.Length, 1, rate, false);
            clips[t].SetData(s, 0);
        }
        return clips;
    }

    // Droplets: tiny bubbles whose pitch rises as they close.
    static void Drops(float[] s, int count, float from, float to, int rate)
    {
        for (int c = 0; c < count; c++)
        {
            int at = (int)((from + (to - from) * R) * rate);
            float f = 700 + 1300 * R, amp = .12f + .2f * R, ph = 0;
            int n = (int)(.025f * rate);
            for (int i = 0; i < n && at + i < s.Length; i++)
            {
                float u = (float)i / rate;
                ph += 2 * PI * f * (1 + 1.6f * u / .025f) / rate;
                s[at + i] += Sin(ph) * amp * Exp(-u / .007f);
            }
        }
    }

    // Seamless stereo rain loop. heavy=false is a light shower on leaves: mostly separate drops.
    // heavy=true is a downpour: dense hiss over a low roar, drops blurred together.
    public static AudioClip Rain(bool heavy)
    {
        const int rate = 32000;
        const float seconds = 7, fade = .4f;
        int n = (int)(seconds * rate), x = (int)(fade * rate), total = n + x;
        var s = new float[total * 2];
        for (int ch = 0; ch < 2; ch++)
        {
            var hp = Biquad.High(heavy ? 350 : 900, .7f, rate);
            var lp = Biquad.Low(heavy ? 7500 : 9500, .7f, rate);
            var roar = Biquad.Low(170, .7f, rate);
            var roar2 = Biquad.Low(170, .7f, rate);
            float offset = ch * 1.7f;
            for (int i = 0; i < total; i++)
            {
                float u = (float)i / n;
                // Swells in whole cycles over the loop so the seam stays invisible.
                float swell = .82f + .12f * Sin(2 * PI * 2 * u + offset) + .06f * Sin(2 * PI * 5 * u + 2 * offset);
                float hiss = lp.Run(hp.Run(N)) * (heavy ? .5f : .12f);
                float low = heavy ? roar2.Run(roar.Run(N)) * 1.6f : 0;
                s[i * 2 + ch] = (hiss + low) * swell;
            }
            // Individual drops: on leaves (short, bright) and in puddles (a little lower and longer).
            int drops = (int)((heavy ? 210 : 70) * (seconds + fade));
            for (int d = 0; d < drops; d++)
            {
                int at = rng.Next(total);
                float leaf = R;
                float amp = (heavy ? .05f : .11f) * Pow(R, 1.8f) + .01f;
                if (leaf < .7f) Grain(s, at, 2, ch, .0008f + .0025f * R, 1800 + 5200 * R, 2 + 5 * R, amp, rate);
                else Grain(s, at, 2, ch, .003f + .004f * R, 700 + 1500 * R, 3 + 4 * R, amp * 1.3f, rate);
            }
        }
        // Fold the tail over the start with an equal-power crossfade so the loop has no seam.
        var loop = new float[n * 2];
        for (int i = 0; i < n; i++)
            for (int ch = 0; ch < 2; ch++)
            {
                float v = s[i * 2 + ch];
                if (i < x)
                {
                    float a = (float)i / x;
                    v = v * Sin(.5f * PI * a) + s[(n + i) * 2 + ch] * Cos(.5f * PI * a);
                }
                loop[i * 2 + ch] = v;
            }
        Normalise(loop, .8f);
        var clip = AudioClip.Create(heavy ? "Downpour" : "Light rain", n, 2, rate, false);
        clip.SetData(loop, 0);
        return clip;
    }

    // One soft bell tone added at a sample offset: a sine with a quiet octave and a little third
    // harmonic, an optional upward glide and an exponential decay, with 5 ms edges so it never clicks.
    static void Tone(float[] s, int at, float from, float to, float glide, float length, float decay, float amp, int rate)
    {
        int n = Min((int)(length * rate), s.Length - at);
        int edge = (int)(.005f * rate);
        float ph = 0;
        for (int i = 0; i < n; i++)
        {
            float u = (float)i / rate;
            float f = Lerp(from, to, glide > 0 ? 1 - Exp(-u / glide) : 1);
            ph += 2 * PI * f / rate;
            float env = Exp(-u / decay) * Min(1, (float)i / edge) * Min(1, (float)(n - i) / edge);
            s[at + i] += (Sin(ph) + .28f * Sin(2 * ph) + .08f * Sin(3 * ph)) * env * amp;
        }
    }
    static AudioClip Clip(string name, float[] s, float peak, int rate)
    {
        Normalise(s, peak);
        var clip = AudioClip.Create(name, s.Length, 1, rate, false);
        clip.SetData(s, 0);
        return clip;
    }

    // Coin pickup: a bright blip that glides 880 to 1320 Hz in its first 90 ms, then a quieter
    // sparkle a fifth above. Callers vary the pitch so a run of coins climbs instead of repeating.
    public static AudioClip Coin()
    {
        const int rate = 32000;
        var s = new float[(int)(.24f * rate)];
        Tone(s, 0, 880, 1320, .03f, .2f, .05f, 1, rate);
        Tone(s, (int)(.035f * rate), 1980, 1980, 0, .2f, .045f, .35f, rate);
        return Clip("Coin", s, .7f, rate);
    }

    // Power token (shield, magnet, double paws): two rising notes, E5 then B5.
    public static AudioClip Token()
    {
        const int rate = 32000;
        var s = new float[(int)(.42f * rate)];
        Tone(s, 0, 659, 659, 0, .2f, .09f, 1, rate);
        Tone(s, (int)(.09f * rate), 988, 988, 0, .33f, .12f, 1, rate);
        return Clip("Token", s, .75f, rate);
    }

    // Level clear: three ascending notes of C major, 120 ms apart with a little overlap,
    // then the full chord held and fading.
    public static AudioClip Sting()
    {
        const int rate = 32000;
        var s = new float[(int)(1.5f * rate)];
        float[] notes = { 523.25f, 659.25f, 783.99f };
        for (int k = 0; k < 3; k++) Tone(s, (int)(k * .12f * rate), notes[k], notes[k], 0, .2f, .1f, 1, rate);
        int chord = (int)(.36f * rate);
        for (int k = 0; k < 3; k++) Tone(s, chord, notes[k], notes[k], 0, 1.1f, .38f, .6f, rate);
        Tone(s, chord, 1046.5f, 1046.5f, 0, 1.1f, .3f, .4f, rate);
        return Clip("Level clear", s, .8f, rate);
    }

    // Distant thunder: a soft crack, then a long rolling rumble.
    public static AudioClip Thunder()
    {
        const int rate = 22050;
        int n = (int)(6.5f * rate);
        var s = new float[n];
        var low = Biquad.Low(110, .7f, rate);
        var low2 = Biquad.Low(70, .7f, rate);
        var crack = Biquad.Band(900, .7f, rate);
        float roll = 0, target = 1, next = 0;
        for (int i = 0; i < n; i++)
        {
            float u = (float)i / rate;
            if (u >= next) { target = .35f + .65f * R; next = u + .25f + .6f * R; }
            roll += (target - roll) * .0004f;
            float body = low2.Run(low.Run(N)) * 6 * roll * Min(1, u / .35f) * Exp(-u / 2.1f);
            float snap = crack.Run(N) * .25f * Exp(-u / .09f) * Min(1, u / .01f);
            s[i] = body + snap;
        }
        Normalise(s, .9f);
        var clip = AudioClip.Create("Thunder", n, 1, rate, false);
        clip.SetData(s, 0);
        return clip;
    }
}
}
