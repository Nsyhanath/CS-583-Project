using UnityEngine;

namespace StrikeZone
{
    public enum CelebrationMode { Full, Short, Off }
    public enum MeterSpeed { Slow, Normal, Fast }

    /// <summary>
    /// The player's choices from the Settings window that aren't about sound (those live in AudioManager).
    /// Saved with PlayerPrefs, so they are remembered between sessions.
    ///
    /// To use one:  if (GameSettings.Celebrations == CelebrationMode.Off) return;
    /// </summary>
    public static class GameSettings
    {
        const string CelebrationKey = "StrikeZone.Celebrations";
        const string MeterSpeedKey = "StrikeZone.MeterSpeed";

        /// <summary>How much of a strike or spare celebration to show.</summary>
        public static CelebrationMode Celebrations
        {
            get => (CelebrationMode)Mathf.Clamp(PlayerPrefs.GetInt(CelebrationKey, 0), 0, 2);
            set => PlayerPrefs.SetInt(CelebrationKey, (int)value);
        }

        /// <summary>How fast the aim and power meters sweep. Slower is easier.</summary>
        public static MeterSpeed Meters
        {
            get => (MeterSpeed)Mathf.Clamp(PlayerPrefs.GetInt(MeterSpeedKey, 1), 0, 2);
            set => PlayerPrefs.SetInt(MeterSpeedKey, (int)value);
        }

        /// <summary>What the meters multiply their speed by.</summary>
        public static float MeterSpeedScale => Meters == MeterSpeed.Slow ? 0.7f : Meters == MeterSpeed.Fast ? 1.4f : 1f;

        /// <summary>Puts every setting, sound included, back to how the game ships. Scores are not touched.</summary>
        public static void ResetAll()
        {
            Celebrations = CelebrationMode.Full;
            Meters = MeterSpeed.Normal;
            AudioManager.SfxVolume = 1f;
            AudioManager.AmbienceVolume = 1f;
            AudioManager.MusicVolume = 0.7f;
            AudioManager.Muted = false;
        }
    }
}
