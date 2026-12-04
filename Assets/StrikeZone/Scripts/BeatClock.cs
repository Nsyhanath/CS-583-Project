using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Shared musical clock. The music player sets the tempo when a track starts, and anything that
    /// should move in time (dancing pins, pulsing lights) reads the beat from here.
    /// With no music playing it keeps ticking at the default tempo, so animations still work.
    /// </summary>
    public static class BeatClock
    {
        public const float DefaultBpm = 120f;

        /// <summary>Beats per minute of the current music.</summary>
        public static float Bpm { get; private set; } = DefaultBpm;

        static double startTime;

        /// <summary>Call when a music track starts playing. A bpm of 0 or less falls back to the default.</summary>
        public static void Restart(float bpm)
        {
            Bpm = bpm > 0f ? bpm : DefaultBpm;
            startTime = Time.unscaledTimeAsDouble;
        }

        /// <summary>Beats since the track started, with fractions. 2.5 = halfway through the third beat.</summary>
        public static float Beats => (float)((Time.unscaledTimeAsDouble - startTime) * Bpm / 60.0);

        /// <summary>0 at the start of each beat, rising to 1 just before the next.</summary>
        public static float Phase => Mathf.Repeat(Beats, 1f);

        /// <summary>1 exactly on the beat, falling to 0 before the next. Handy for pulses.</summary>
        public static float Pulse => 1f - Phase;
    }
}
