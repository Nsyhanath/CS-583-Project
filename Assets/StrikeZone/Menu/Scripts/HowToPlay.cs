using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StrikeZone
{
    /// <summary>
    /// How to Play. Two parts:
    ///   1. A window with the rules and the controls (HOW TO PLAY on the title screen, and in the pause menu).
    ///   2. A practice game on the real lane, where PracticeGuide walks the player through a throw.
    ///      The window's START PRACTICE GAME button begins it. Practice scores are never saved.
    /// </summary>
    public static class HowToPlay
    {
        const string AlleyScene = "BowlingAlley";

        const string Rules =
            "A game is <color=#FFC846>ten frames</color>. Each frame you get up to two balls to knock down ten pins.\n\n" +
            "<color=#FFC846>STRIKE</color>   All ten with your first ball. Scores 10 plus your next two balls.\n\n" +
            "<color=#FFC846>SPARE</color>   The rest with your second ball. Scores 10 plus your next ball.\n\n" +
            "Strikes in a row build on each other. Twelve of them is a perfect game: <color=#FFC846>300</color>.";

        const string Throw =
            "<color=#FFC846>1  AIM</color>   A marker slides across the bar. SPACE locks where the ball starts.\n" +
            "<color=#FFC846>2  POWER</color>   A bar fills and empties. SPACE throws. Fuller is faster.\n" +
            "<color=#FFC846>3  STEER</color>   Hold A or D to nudge the ball while it rolls.";

        /// <summary>True while the game in the alley is a practice one.</summary>
        public static bool Practice { get; private set; }

        static bool practiceRequested;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            Practice = practiceRequested = false;
            MenuPanel.Register("HOW TO PLAY", Open);
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        public static void Open()
        {
            // Offered from the title screen only: starting it from the pause menu would throw away the game in progress.
            bool onTitleScreen = Object.FindAnyObjectByType<BowlingGame>() == null;

            MenuPanel.Open("HOW TO PLAY", new Vector2(1500f, 860f), panel =>
            {
                var left = panel.Column();
                panel.Header(left, "THE GAME");
                Paragraph(panel, left, Rules, 300f);
                panel.Header(left, "A THROW");
                Paragraph(panel, left, Throw, 130f);

                var right = panel.Column();
                panel.Header(right, "CONTROLS");
                var controls = Paragraph(panel, right, SettingsMenu.Controls, 330f);
                controls.lineSpacing = 22f;
                panel.Label(right, "", 10f, onTitleScreen ? 36f : 102f); // a gap, so the buttons sit at the bottom
                if (onTitleScreen) panel.Button(right, "START PRACTICE GAME", StartPractice);
                panel.Button(right, "DONE", panel.Close);
            });
        }

        static TextMeshProUGUI Paragraph(MenuPanel panel, RectTransform column, string text, float height)
        {
            var paragraph = panel.Label(column, text, 25f, height);
            paragraph.alignment = TextAlignmentOptions.TopLeft;
            paragraph.textWrappingMode = TextWrappingModes.Normal;
            return paragraph;
        }

        /// <summary>Loads the alley with the guide switched on.</summary>
        public static void StartPractice()
        {
            if (!Application.CanStreamedLevelBeLoaded(AlleyScene))
            {
                Debug.LogWarning($"Strike Zone: '{AlleyScene}' isn't in the build scene list, so practice can't start.");
                return;
            }
            practiceRequested = true;
            SceneManager.LoadScene(AlleyScene);
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Practice = practiceRequested;
            practiceRequested = false;
            if (!Practice) return;

            var game = Object.FindAnyObjectByType<BowlingGame>();
            if (game != null) game.gameObject.AddComponent<PracticeGuide>();
            else Practice = false;
        }
    }
}
