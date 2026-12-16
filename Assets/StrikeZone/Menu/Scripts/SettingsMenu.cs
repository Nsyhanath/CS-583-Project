using TMPro;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// The Settings window: sound, game options, display, a list of the controls, and erasing saved data.
    /// It opens from the SETTINGS button on the title screen and from the pause menu.
    ///
    /// To add a setting: store it in GameSettings, then add one row in Open() below.
    /// </summary>
    public static class SettingsMenu
    {
        static readonly string[] OffOn = { "OFF", "ON" };

        internal const string Controls =
            "<color=#FFC846>SPACE</color>   Lock position, then throw\n" +
            "<color=#FFC846>ARROWS</color>   Set arrow, rotation, tilt\n" +
            "<color=#FFC846>H</color>   Right or left handed\n" +
            "<color=#FFC846>A  D</color>   Nudge the ball as it rolls\n" +
            "<color=#FFC846>1  2  3</color>   Pick a ball weight\n" +
            "<color=#FFC846>V</color>   Change camera\n" +
            "<color=#FFC846>I</color>   Look at the scoreboard\n" +
            "<color=#FFC846>R</color>   New game, once one is over\n" +
            "<color=#FFC846>M</color>   Mute        <color=#FFC846>ESC</color>   Pause";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => MenuPanel.Register("SETTINGS", Open);

        public static void Open()
        {
            MenuPanel.Open("SETTINGS", new Vector2(1500f, 900f), panel =>
            {
                var left = panel.Column();

                panel.Header(left, "AUDIO");
                panel.Slider(left, "Sound effects", AudioManager.SfxVolume, value => AudioManager.SfxVolume = value);
                panel.Slider(left, "Background", AudioManager.AmbienceVolume, value => AudioManager.AmbienceVolume = value);
                panel.Choice(left, "Mute everything", OffOn, AudioManager.Muted ? 1 : 0, index => AudioManager.Muted = index == 1);

                panel.Header(left, "GAME");
                var camera = Object.FindAnyObjectByType<LaneCamera>();
                int view = camera != null ? (int)camera.view : Mathf.Clamp(PlayerPrefs.GetInt(LaneCamera.ViewKey, 0), 0, 2);
                panel.Choice(left, "Camera", new[] { "BOWLER", "AUDIENCE", "BALL" }, view, index =>
                {
                    if (camera != null) camera.SetView((CameraView)index);
                    else PlayerPrefs.SetInt(LaneCamera.ViewKey, index);
                });
                panel.Choice(left, "Celebrations", new[] { "FULL", "SHORT", "OFF" }, (int)GameSettings.Celebrations,
                    index => GameSettings.Celebrations = (CelebrationMode)index);
                panel.Choice(left, "Meter speed", new[] { "SLOW", "NORMAL", "FAST" }, (int)GameSettings.Meters,
                    index => GameSettings.Meters = (MeterSpeed)index);

                panel.Header(left, "DISPLAY");
                panel.Choice(left, "Fullscreen", OffOn, Screen.fullScreen ? 1 : 0, index =>
                    Screen.fullScreenMode = index == 1 ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);

                var right = panel.Column();

                panel.Header(right, "CONTROLS");
                var controls = panel.Label(right, Controls, 25f, 354f);
                controls.alignment = TextAlignmentOptions.TopLeft;
                controls.lineSpacing = 22f;

                panel.Header(right, "SAVED DATA");
                Confirmed(panel, right, "ERASE HIGH SCORES", "HIGH SCORES ERASED", BowlingGame.ClearHighScore);
                panel.Button(right, "RESET ALL SETTINGS", () =>
                {
                    GameSettings.ResetAll();
                    panel.Close();
                    Open(); // drawn again so every row shows its new value
                });
                panel.Button(right, "DONE", panel.Close);
            });
        }

        /// <summary>A button that asks to be pressed a second time before it does anything.</summary>
        static void Confirmed(MenuPanel panel, RectTransform column, string label, string done, System.Action action)
        {
            bool asked = false, finished = false;
            TextMeshProUGUI caption = null;
            var button = panel.Button(column, label, () =>
            {
                if (finished) return;
                if (!asked)
                {
                    asked = true;
                    caption.text = "PRESS AGAIN TO CONFIRM";
                    return;
                }
                finished = true;
                action();
                caption.text = done;
            });
            caption = button.GetComponentInChildren<TextMeshProUGUI>();
        }
    }
}
