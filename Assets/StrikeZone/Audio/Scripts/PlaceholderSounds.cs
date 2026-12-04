using System;
using System.Collections.Generic;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Stand-in sound effects made from code (sine waves and noise), used for any SoundLibrary slot that is
    /// still empty. They are meant to be replaced: drop a real clip into the slot and the placeholder is ignored.
    /// </summary>
    public static class PlaceholderSounds
    {
        const int Rate = 44100;

        static readonly Dictionary<Sfx, AudioClip> cache = new Dictionary<Sfx, AudioClip>();
        static AudioClip rollLoop;

        public static AudioClip Get(Sfx sound)
        {
            if (cache.TryGetValue(sound, out var clip) && clip != null) return clip;
            clip = ToClip("Placeholder " + sound, Build(sound));
            cache[sound] = clip;
            return clip;
        }

        /// <summary>Two seconds of low rumble that loops without a click.</summary>
        public static AudioClip RollLoop()
        {
            if (rollLoop != null) return rollLoop;
            var random = new System.Random(7);
            int length = Rate * 2;
            int fade = Rate / 4;
            var raw = new float[length + fade];
            float low = 0f, lower = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float white = (float)random.NextDouble() * 2f - 1f;
                low += (white - low) * 0.035f;   // two gentle low-pass filters in a row = deep rumble
                lower += (low - lower) * 0.12f;
                float wobble = 0.75f + 0.25f * Mathf.Sin(i * 2f * Mathf.PI * 9f / Rate);
                raw[i] = lower * wobble;
            }
            // Blend the tail into the start so the end of the loop matches its beginning.
            var data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float k = i < fade ? i / (float)fade : 1f;
                data[i] = raw[i] * k + (i < fade ? raw[length + i] * (1f - k) : 0f);
            }
            rollLoop = ToClip("Placeholder Ball Roll", data);
            return rollLoop;
        }

        static float[] Build(Sfx sound)
        {
            var random = new System.Random((int)sound * 31 + 5);
            switch (sound)
            {
                case Sfx.BallRelease:
                {
                    var d = Buffer(0.35f);
                    Tone(d, 0f, 0.3f, 75f, 45f, 0.9f, 14f);
                    Noise(d, random, 0f, 0.08f, 0.35f, 40f, 0.2f);
                    return d;
                }
                case Sfx.Gutter:
                {
                    var d = Buffer(0.5f);
                    Tone(d, 0f, 0.45f, 120f, 95f, 0.7f, 9f);
                    Tone(d, 0f, 0.4f, 185f, 170f, 0.35f, 11f);
                    Noise(d, random, 0f, 0.12f, 0.4f, 30f, 0.15f);
                    return d;
                }
                case Sfx.PinHit:
                {
                    // A crash is a handful of single knocks landing close together.
                    var d = Buffer(0.9f);
                    for (int i = 0; i < 9; i++)
                        Knock(d, random, i == 0 ? 0f : (float)random.NextDouble() * 0.35f, i == 0 ? 1f : 0.35f + (float)random.NextDouble() * 0.4f);
                    return d;
                }
                case Sfx.PinClatter:
                {
                    var d = Buffer(0.3f);
                    Knock(d, random, 0f, 1f);
                    return d;
                }
                case Sfx.Pinsetter:
                {
                    var d = Buffer(1.3f);
                    int n = d.Length;
                    for (int i = 0; i < n; i++)
                    {
                        float t = i / (float)Rate;
                        float envelope = Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((1.1f - t) / 0.2f);
                        float hum = Mathf.Sin(t * 2f * Mathf.PI * 58f) + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * 116f) +
                                    0.25f * Mathf.Sin(t * 2f * Mathf.PI * 174f);
                        d[i] += hum * envelope * 0.3f;
                    }
                    Tone(d, 1.05f, 0.2f, 90f, 60f, 0.8f, 18f);
                    Noise(d, random, 1.05f, 0.06f, 0.4f, 50f, 0.3f);
                    return d;
                }
                case Sfx.MeterLock:
                {
                    var d = Buffer(0.12f);
                    Tone(d, 0f, 0.1f, 880f, 1320f, 0.6f, 22f, true);
                    return d;
                }
                case Sfx.UiMove:
                {
                    var d = Buffer(0.06f);
                    Tone(d, 0f, 0.05f, 1250f, 1250f, 0.5f, 60f);
                    return d;
                }
                case Sfx.UiSelect:
                {
                    var d = Buffer(0.25f);
                    Tone(d, 0f, 0.1f, 660f, 660f, 0.5f, 18f, true);
                    Tone(d, 0.08f, 0.16f, 990f, 990f, 0.5f, 14f, true);
                    return d;
                }
                case Sfx.Strike:
                    return Jingle(new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }, 0.085f, 1.1f, true);
                case Sfx.Spare:
                    return Jingle(new[] { 392f, 523.25f, 659.25f }, 0.1f, 0.6f, false);
                case Sfx.GutterBall:
                {
                    var d = Buffer(1.0f);
                    Tone(d, 0f, 0.3f, 311f, 294f, 0.5f, 5f, true);
                    Tone(d, 0.3f, 0.3f, 277f, 262f, 0.5f, 5f, true);
                    Tone(d, 0.6f, 0.4f, 247f, 196f, 0.5f, 4f, true);
                    return d;
                }
                case Sfx.GameOver:
                    return Jingle(new[] { 523.25f, 440f, 349.23f, 261.63f }, 0.28f, 1.2f, false);
                case Sfx.HighScore:
                    return Jingle(new[] { 523.25f, 523.25f, 523.25f, 659.25f, 783.99f, 659.25f, 783.99f, 1046.5f }, 0.13f, 1.6f, true);
                default:
                    return Buffer(0.05f);
            }
        }

        // ---------- Building blocks ----------

        static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];

        /// <summary>A tone that slides from one pitch to another and dies away. Square = buzzier, arcade sound.</summary>
        static void Tone(float[] data, float start, float seconds, float fromHz, float toHz, float amplitude, float decay, bool square = false)
        {
            int first = (int)(start * Rate);
            int count = (int)(seconds * Rate);
            float phase = 0f;
            for (int i = 0; i < count && first + i < data.Length; i++)
            {
                float t = i / (float)Rate;
                float hz = Mathf.Lerp(fromHz, toHz, i / (float)count);
                phase += hz / Rate;
                float wave = Mathf.Sin(phase * 2f * Mathf.PI);
                if (square) wave = 0.6f * wave + 0.4f * Mathf.Sign(wave);
                float attack = Mathf.Clamp01(i / (0.004f * Rate)); // short fade in, no click
                float release = Mathf.Clamp01((count - i) / (0.01f * Rate));
                data[first + i] += wave * amplitude * Mathf.Exp(-decay * t) * attack * release;
            }
        }

        /// <summary>A burst of hiss. Brightness 0 = dull thump, 1 = sharp crack.</summary>
        static void Noise(float[] data, System.Random random, float start, float seconds, float amplitude, float decay, float brightness)
        {
            int first = (int)(start * Rate);
            int count = (int)(seconds * Rate);
            float smooth = 0f;
            for (int i = 0; i < count && first + i < data.Length; i++)
            {
                float white = (float)random.NextDouble() * 2f - 1f;
                smooth += (white - smooth) * Mathf.Lerp(0.05f, 1f, brightness);
                data[first + i] += smooth * amplitude * Mathf.Exp(-decay * i / Rate);
            }
        }

        /// <summary>One wooden knock: a sharp crack plus a few ringing tones.</summary>
        static void Knock(float[] data, System.Random random, float start, float amplitude)
        {
            float tune = 0.85f + (float)random.NextDouble() * 0.3f;
            Noise(data, random, start, 0.05f, 0.7f * amplitude, 70f, 0.9f);
            Tone(data, start, 0.2f, 940f * tune, 900f * tune, 0.35f * amplitude, 28f);
            Tone(data, start, 0.16f, 1480f * tune, 1440f * tune, 0.22f * amplitude, 34f);
            Tone(data, start, 0.12f, 2250f * tune, 2200f * tune, 0.12f * amplitude, 40f);
            Tone(data, start, 0.12f, 310f * tune, 280f * tune, 0.3f * amplitude, 30f);
        }

        /// <summary>A run of notes, arcade style. With a chord, the notes ring out together at the end.</summary>
        static float[] Jingle(float[] notes, float noteSeconds, float tailSeconds, bool chord)
        {
            var d = Buffer(notes.Length * noteSeconds + tailSeconds);
            for (int i = 0; i < notes.Length; i++)
            {
                bool last = i == notes.Length - 1;
                float length = last ? tailSeconds : noteSeconds * 1.6f;
                Tone(d, i * noteSeconds, length, notes[i], notes[i], 0.32f, last ? 3f : 9f, true);
                Tone(d, i * noteSeconds, length, notes[i] * 2.005f, notes[i] * 2.005f, 0.1f, last ? 4f : 12f); // sparkle an octave up
            }
            if (chord)
            {
                float at = (notes.Length - 1) * noteSeconds;
                for (int i = Mathf.Max(0, notes.Length - 4); i < notes.Length - 1; i++)
                    Tone(d, at, tailSeconds, notes[i], notes[i], 0.16f, 3f, true);
            }
            return d;
        }

        static AudioClip ToClip(string name, float[] data)
        {
            // Bring the loudest point to 0.8 so every placeholder plays at a similar level.
            float peak = 0.0001f;
            foreach (float sample in data) peak = Mathf.Max(peak, Mathf.Abs(sample));
            float gain = 0.8f / peak;
            for (int i = 0; i < data.Length; i++) data[i] *= gain;

            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
