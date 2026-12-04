using System;
using System.Collections.Generic;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Sound effects made from code, used for any SoundLibrary slot that is still empty.
    /// Drop a real clip into a slot and the built-in sound for it is ignored.
    ///
    /// The pin sounds are modelled on how a real pin rings. A struck pin is a hard maple body in a plastic shell:
    /// it gives a sharp click at the moment of contact, then rings at a handful of fixed pitches ("modes") that
    /// are not musical multiples of each other, with the high ones dying away fastest. Each pin sound is built
    /// from exactly that: a click plus a set of decaying tones, then a touch of room echo for the alley.
    /// Several slightly different versions of each are made so that a crash never sounds like one clip repeated.
    /// </summary>
    public static class PlaceholderSounds
    {
        const int Rate = 44100;

        static readonly Dictionary<Sfx, AudioClip[]> cache = new Dictionary<Sfx, AudioClip[]>();
        static AudioClip rollLoop;

        // How a pin rings. Each number is a pitch as a multiple of the lowest one, with how loud it is.
        static readonly float[] PinModes = { 1f, 1.47f, 2.09f, 2.76f, 3.59f, 4.41f, 5.6f, 7.1f, 9.2f };
        static readonly float[] PinGains = { 1f, 0.8f, 0.9f, 0.6f, 0.7f, 0.45f, 0.35f, 0.25f, 0.15f };
        // The lane is a long wooden board: fewer, lower, more spread-out pitches.
        static readonly float[] WoodModes = { 1f, 2.3f, 3.6f, 5.1f, 6.8f };
        static readonly float[] WoodGains = { 1f, 0.7f, 0.5f, 0.3f, 0.18f };
        // Kickbacks and cushions are padded panels: a dull bonk with almost no ring.
        static readonly float[] PanelModes = { 1f, 1.9f, 2.7f };
        static readonly float[] PanelGains = { 1f, 0.5f, 0.25f };

        /// <summary>A clip for this sound. Sounds with several versions return a random one each time.</summary>
        public static AudioClip Get(Sfx sound)
        {
            var clips = Variants(sound);
            return clips[UnityEngine.Random.Range(0, clips.Length)];
        }

        /// <summary>Builds the pin sounds ahead of time, so the first crash of the game doesn't stutter.</summary>
        public static void Warm()
        {
            Variants(Sfx.PinHit);
            Variants(Sfx.PinClatter);
            Variants(Sfx.PinDeck);
            Variants(Sfx.PinWall);
            Variants(Sfx.PinCrash);
        }

        static AudioClip[] Variants(Sfx sound)
        {
            if (cache.TryGetValue(sound, out var clips) && clips[0] != null) return clips;
            clips = new AudioClip[VariantCount(sound)];
            for (int i = 0; i < clips.Length; i++)
            {
                // A fixed seed per version: the sounds are the same every time the game runs.
                var random = new System.Random((int)sound * 131 + i * 17 + 5);
                clips[i] = ToClip("Built-in " + sound + " " + (i + 1), Build(sound, random));
            }
            cache[sound] = clips;
            return clips;
        }

        static int VariantCount(Sfx sound)
        {
            switch (sound)
            {
                case Sfx.PinClatter: return 8;
                case Sfx.PinDeck: return 6;
                case Sfx.PinHit: return 4;
                case Sfx.PinWall: return 4;
                case Sfx.PinCrash: return 3;
                default: return 1;
            }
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
            rollLoop = ToClip("Built-in Ball Roll", data);
            return rollLoop;
        }

        static float[] Build(Sfx sound, System.Random random)
        {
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
                    // The ball driving into a pin: a heavy low thump with the pin's ring on top.
                    var d = Buffer(0.9f);
                    BallThock(d, random, 0f, 1f);
                    Finish(d, 0.10f);
                    return d;
                }
                case Sfx.PinClatter:
                {
                    // Pin against pin: the bright "clack".
                    var d = Buffer(0.8f);
                    PinClack(d, random, 0f, 1f);
                    Finish(d, 0.10f);
                    return d;
                }
                case Sfx.PinDeck:
                {
                    // A pin falling onto the lane: a lower wooden knock, sometimes rattling to rest.
                    var d = Buffer(1.1f);
                    DeckKnock(d, random, 0f, 1f, true);
                    Finish(d, 0.09f);
                    return d;
                }
                case Sfx.PinWall:
                {
                    // A pin thrown into a kickback or the back cushion: a padded thud.
                    var d = Buffer(0.8f);
                    PanelThud(d, random, 0f, 1f);
                    Finish(d, 0.12f);
                    return d;
                }
                case Sfx.PinCrash:
                {
                    // A whole strike heard from a few lanes away: the same sounds piled up, then muffled by distance.
                    var d = Buffer(2.2f);
                    BallThock(d, random, 0f, 1f);
                    int hits = random.Next(14, 23);
                    for (int i = 0; i < hits; i++)
                    {
                        // Most collisions happen in the first fifth of a second, then they thin out.
                        float at = 0.02f + Mathf.Min(1.1f, -Mathf.Log(1f - (float)random.NextDouble() * 0.999f) * 0.16f);
                        float level = Mathf.Lerp(0.35f, 1f, (float)random.NextDouble()) * Mathf.Exp(-at * 1.8f);
                        double kind = random.NextDouble();
                        if (kind < 0.6) PinClack(d, random, at, level);
                        else if (kind < 0.85) DeckKnock(d, random, at, level, false);
                        else PanelThud(d, random, at, level);
                    }
                    LowPass(d, 3000f);
                    Finish(d, 0.35f);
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

        // ---------- Pin impacts ----------

        /// <summary>
        /// A set of ringing tones that die away, like a struck object. BaseHz is the lowest pitch, ratios and gains
        /// describe the others, and ringSeconds is how long the lowest one lasts. Higher tones fade faster,
        /// which is what makes wood sound like wood and not like a bell.
        /// </summary>
        static void Ring(float[] data, System.Random random, float start, float baseHz, float[] ratios, float[] gains,
            float ringSeconds, float amplitude)
        {
            int first = (int)(start * Rate);
            for (int k = 0; k < ratios.Length; k++)
            {
                float hz = baseHz * ratios[k] * (0.985f + (float)random.NextDouble() * 0.03f);
                if (hz > Rate * 0.45f) continue;
                float life = ringSeconds / (1f + 0.45f * k);
                float gain = amplitude * gains[k] * (0.7f + (float)random.NextDouble() * 0.6f);
                float phase = (float)random.NextDouble() * 2f * Mathf.PI;
                int count = (int)(life * 7f * Rate);
                for (int i = 0; i < count && first + i < data.Length; i++)
                {
                    float t = i / (float)Rate;
                    float attack = 1f - Mathf.Exp(-t / 0.0004f); // a fraction of a millisecond: instant, but no pop
                    data[first + i] += gain * attack * Mathf.Exp(-t / life) * Mathf.Sin(2f * Mathf.PI * hz * t + phase);
                }
            }
        }

        /// <summary>Pin against pin. Bright click, short ring, and now and then a second tap as the pins chatter.</summary>
        static void PinClack(float[] data, System.Random random, float start, float amplitude)
        {
            float pitch = 560f + (float)random.NextDouble() * 150f;
            Noise(data, random, start, 0.006f, 0.6f * amplitude, 700f, 1f);                      // the contact click
            Tone(data, start, 0.02f, 4300f * pitch / 600f, 3900f * pitch / 600f, 0.2f * amplitude, 240f); // plastic shell "tick"
            Ring(data, random, start, pitch, PinModes, PinGains, 0.032f, 0.5f * amplitude);

            if (random.NextDouble() < 0.35)
            {
                float again = start + 0.009f + (float)random.NextDouble() * 0.009f;
                Noise(data, random, again, 0.004f, 0.25f * amplitude, 800f, 1f);
                Ring(data, random, again, pitch * 1.04f, PinModes, PinGains, 0.016f, 0.2f * amplitude);
            }
        }

        /// <summary>The ball hitting a pin. The ball is heavy and solid, so most of the sound is a low thump.</summary>
        static void BallThock(float[] data, System.Random random, float start, float amplitude)
        {
            float pitch = 380f + (float)random.NextDouble() * 70f;
            Tone(data, start, 0.2f, 150f, 95f, 1f * amplitude, 33f);     // the thump
            Tone(data, start, 0.3f, 72f, 66f, 0.4f * amplitude, 20f);    // the lane boards booming underneath
            Noise(data, random, start, 0.008f, 0.5f * amplitude, 500f, 0.9f);
            Ring(data, random, start, pitch, PinModes, PinGains, 0.03f, 0.55f * amplitude);
        }

        /// <summary>A pin landing on the lane. With rattle on, it may bounce a few times, each bounce quicker and quieter.</summary>
        static void DeckKnock(float[] data, System.Random random, float start, float amplitude, bool rattle)
        {
            float pitch = 300f + (float)random.NextDouble() * 80f;
            float gap = 0.07f + (float)random.NextDouble() * 0.04f;
            int bounces = rattle && random.NextDouble() < 0.5 ? random.Next(2, 5) : 1;
            for (int i = 0; i < bounces; i++)
            {
                Noise(data, random, start, 0.01f, 0.4f * amplitude, 350f, 0.5f);
                Tone(data, start, 0.2f, 215f, 180f, 0.8f * amplitude, 25f);     // the board's own thud
                Ring(data, random, start, pitch, WoodModes, WoodGains, 0.03f, 0.5f * amplitude);
                Ring(data, random, start, pitch * 1.9f, PinModes, PinGains, 0.014f, 0.18f * amplitude); // the pin itself
                start += gap;
                gap *= 0.6f;
                amplitude *= 0.55f;
                pitch *= 1.03f;
            }
        }

        /// <summary>A pin hitting a padded side panel or the back cushion.</summary>
        static void PanelThud(float[] data, System.Random random, float start, float amplitude)
        {
            float pitch = 190f + (float)random.NextDouble() * 70f;
            Noise(data, random, start, 0.05f, 0.7f * amplitude, 60f, 0.15f);
            Ring(data, random, start, pitch, PanelModes, PanelGains, 0.025f, 0.8f * amplitude);
            Ring(data, random, start, 640f, PinModes, PinGains, 0.012f, 0.12f * amplitude); // a little of the pin's ring
        }

        /// <summary>Muffles a sound by removing its high end, as distance does.</summary>
        static void LowPass(float[] data, float cutoffHz)
        {
            float k = 1f - Mathf.Exp(-2f * Mathf.PI * cutoffHz / Rate);
            float smooth = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                smooth += (data[i] - smooth) * k;
                data[i] = smooth;
            }
        }

        /// <summary>
        /// Adds the echo of a big hard room and fades the very end so the clip doesn't cut off with a click.
        /// Wet is how much echo: 0.1 is close by, 0.35 is across the building.
        /// </summary>
        static void Finish(float[] data, float wet)
        {
            // A standard small reverb: four echoes that feed back into themselves at different lengths,
            // then two smearing stages so the echoes blur together instead of sounding like repeats.
            int[] combs = { 1310, 1637, 1811, 1927 };
            var echo = new float[data.Length];
            foreach (int length in combs)
            {
                var line = new float[length];
                int index = 0;
                float damp = 0f;
                for (int i = 0; i < data.Length; i++)
                {
                    float delayed = line[index];
                    damp += (delayed - damp) * 0.6f;      // each trip round the room loses some treble
                    line[index] = data[i] + damp * 0.74f;
                    index = (index + 1) % length;
                    echo[i] += delayed;
                }
            }
            foreach (int length in new[] { 221, 75 })
            {
                var line = new float[length];
                int index = 0;
                for (int i = 0; i < echo.Length; i++)
                {
                    float delayed = line[index];
                    float output = delayed - 0.6f * echo[i];
                    line[index] = echo[i] + 0.6f * output;
                    index = (index + 1) % length;
                    echo[i] = output;
                }
            }

            int fade = Rate / 50;
            for (int i = 0; i < data.Length; i++)
            {
                data[i] += echo[i] * wet * 0.25f;
                int fromEnd = data.Length - 1 - i;
                if (fromEnd < fade) data[i] *= fromEnd / (float)fade;
            }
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
