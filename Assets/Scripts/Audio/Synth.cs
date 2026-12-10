using UnityEngine;

namespace CubeFlyer
{
    /// <summary>
    /// Builds every sound effect and the background music from simple waveforms at startup.
    /// </summary>
    public static class Synth
    {
        const int SR = 44100;
        const float TAU = Mathf.PI * 2f;
        static readonly System.Random rng = new System.Random(1234);

        static float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);
        static float MidiToHz(int m) => 440f * Mathf.Pow(2f, (m - 69) / 12f);
        static float Tri(float ph) => Mathf.PingPong(ph / Mathf.PI, 2f) - 1f;
        static float SoftSquare(float ph) => (Mathf.Sin(ph) + Mathf.Sin(3f * ph) / 3f + Mathf.Sin(5f * ph) / 5f) * 0.8f;

        static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SR, false);
            clip.SetData(data, 0);
            return clip;
        }

        // ---------------------------------------------------------------- sfx

        public static AudioClip Flap()
        {
            float dur = 0.16f;
            var d = new float[(int)(SR * dur)];
            float ph = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                float f = Mathf.Lerp(380f, 880f, t / dur);
                ph += TAU * f / SR;
                float env = Mathf.Min(1f, t * 300f) * Mathf.Exp(-t * 24f);
                d[i] = (Mathf.Sin(ph) * 0.7f + Tri(ph * 0.5f) * 0.25f + Noise() * 0.08f) * env * 0.8f;
            }
            return Make("Flap", d);
        }

        public static AudioClip Score()
        {
            float dur = 0.26f;
            var d = new float[(int)(SR * dur)];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                bool second = t > 0.07f;
                float f = second ? 1318.5f : 987.8f;
                float lt = second ? t - 0.07f : t;
                float env = Mathf.Min(1f, lt * 500f) * Mathf.Exp(-lt * (second ? 14f : 30f));
                d[i] = (SoftSquare(TAU * f * t) * 0.5f + Mathf.Sin(TAU * f * 2f * t) * 0.15f) * env * 0.6f;
            }
            return Make("Score", d);
        }

        public static AudioClip Death()
        {
            float dur = 0.9f;
            var d = new float[(int)(SR * dur)];
            float ph = 0f, lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                float f = Mathf.Lerp(260f, 35f, Mathf.Sqrt(t / dur));
                ph += TAU * f / SR;
                lp += (Noise() - lp) * Mathf.Lerp(0.6f, 0.05f, t / dur);   // darkening noise
                float tone = SoftSquare(ph) * Mathf.Exp(-t * 3.5f);
                float crash = lp * Mathf.Exp(-t * 5f) * 1.4f;
                d[i] = Mathf.Clamp((tone * 0.55f + crash) * 0.9f, -1f, 1f);
            }
            return Make("Death", d);
        }

        public static AudioClip Click()
        {
            float dur = 0.06f;
            var d = new float[(int)(SR * dur)];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                d[i] = (Mathf.Sin(TAU * 1400f * t) * 0.6f + Noise() * 0.2f) * Mathf.Exp(-t * 70f) * 0.7f;
            }
            return Make("Click", d);
        }

        public static AudioClip Hover()
        {
            float dur = 0.05f;
            var d = new float[(int)(SR * dur)];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                d[i] = Mathf.Sin(TAU * 2100f * t) * Mathf.Exp(-t * 90f) * 0.3f;
            }
            return Make("Hover", d);
        }

        public static AudioClip StartJingle()
        {
            int[] notes = { 72, 76, 79, 84 };
            float noteLen = 0.07f;
            float dur = noteLen * notes.Length + 0.25f;
            var d = new float[(int)(SR * dur)];
            for (int n = 0; n < notes.Length; n++)
                AddNote(d, n * noteLen, 0.3f, MidiToHz(notes[n]), 0.35f, 1, 0.003f, 10f);
            return Make("Start", d);
        }

        // -------------------------------------------------------------- music

        /// <summary>8-bar looping synth track: kick, snare, hats, bass, arpeggio and pad.</summary>
        public static AudioClip Music()
        {
            const float bpm = 124f;
            float beat = 60f / bpm;
            float step = beat / 4f;
            const int bars = 8;
            int steps = bars * 16;
            var d = new float[(int)(steps * step * SR)];

            int[] bass = { 45, 41, 48, 43 };                 // Am  F  C  G
            int[][] chords =
            {
                new[] { 57, 60, 64 },
                new[] { 57, 60, 65 },
                new[] { 55, 60, 64 },
                new[] { 55, 59, 62 },
            };
            int[] arpA = { 0, 1, 2, 3, 2, 1, 0, 1, 2, 3, 4, 3, 2, 1, 2, 3 };
            int[] arpB = { 3, 2, 1, 0, 1, 2, 4, 2, 3, 1, 4, 5, 4, 3, 2, 1 };

            for (int s = 0; s < steps; s++)
            {
                int bar = s / 16;
                int k = s % 16;
                int c = bar % 4;
                float t = s * step;

                // drums
                if (k % 4 == 0) AddKick(d, t);
                if (k == 4 || k == 12) AddSnare(d, t);
                if (k % 2 == 1) AddHat(d, t, k % 4 == 3 ? 0.07f : 0.045f);

                // bass on eighth notes, octave jump for movement
                if (k % 2 == 0)
                {
                    int note = bass[c] + ((k == 6 || k == 14) ? 12 : 0);
                    AddNote(d, t, step * 1.8f, MidiToHz(note), 0.24f, 2, 0.004f, 5f);
                }

                // arpeggio, second half switches pattern
                int[] pat = bar >= 4 ? arpB : arpA;
                int idx = pat[k];
                int tone = chords[c][idx % 3] + 12 * (idx / 3) + 12;
                AddNote(d, t, step * 0.9f, MidiToHz(tone), bar >= 4 ? 0.1f : 0.08f, 1, 0.002f, 14f);

                // pad at the start of each bar
                if (k == 0)
                    foreach (int n in chords[c])
                        AddNote(d, t, beat * 4f, MidiToHz(n), 0.045f, 0, 0.35f, 0.6f);
            }

            Normalize(d, 0.85f);
            return Make("Music", d);
        }

        // ------------------------------------------------------------ helpers

        /// <summary>Adds a note into the buffer, wrapping around so loops are seamless.
        /// wave: 0 sine, 1 triangle/square mix, 2 soft square.</summary>
        static void AddNote(float[] d, float start, float dur, float freq, float vol, int wave, float attack, float decay)
        {
            int s0 = (int)(start * SR);
            int len = (int)((dur + 0.05f) * SR);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SR;
                float ph = TAU * freq * t;
                float w;
                switch (wave)
                {
                    case 0: w = Mathf.Sin(ph); break;
                    case 1: w = Tri(ph) * 0.6f + (Mathf.Sin(ph) > 0f ? 0.25f : -0.25f); break;
                    default: w = SoftSquare(ph); break;
                }
                float env = Mathf.Min(1f, t / attack) * Mathf.Exp(-t * decay);
                if (t > dur) env *= Mathf.Clamp01(1f - (t - dur) / 0.05f);
                d[(s0 + i) % d.Length] += w * env * vol;
            }
        }

        static void AddKick(float[] d, float start)
        {
            int s0 = (int)(start * SR);
            int len = (int)(0.3f * SR);
            float ph = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SR;
                float f = 45f + 110f * Mathf.Exp(-t * 30f);
                ph += TAU * f / SR;
                d[(s0 + i) % d.Length] += Mathf.Sin(ph) * Mathf.Exp(-t * 9f) * 0.55f;
            }
        }

        static void AddSnare(float[] d, float start)
        {
            int s0 = (int)(start * SR);
            int len = (int)(0.2f * SR);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SR;
                float v = Noise() * Mathf.Exp(-t * 18f) * 0.25f + Mathf.Sin(TAU * 190f * t) * Mathf.Exp(-t * 25f) * 0.15f;
                d[(s0 + i) % d.Length] += v;
            }
        }

        static void AddHat(float[] d, float start, float vol)
        {
            int s0 = (int)(start * SR);
            int len = (int)(0.05f * SR);
            float prev = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SR;
                float n = Noise();
                float hp = n - prev;            // crude high-pass for a crisp hat
                prev = n;
                d[(s0 + i) % d.Length] += hp * Mathf.Exp(-t * 70f) * vol;
            }
        }

        static void Normalize(float[] d, float peak)
        {
            float max = 0.0001f;
            foreach (float v in d) max = Mathf.Max(max, Mathf.Abs(v));
            float g = peak / max;
            for (int i = 0; i < d.Length; i++) d[i] *= g;
        }
    }
}
