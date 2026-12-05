using UnityEngine;
using UnityEngine.SceneManagement;

namespace StrikeZone
{
    /// <summary>
    /// The window Esc opens during a game: resume, any windows that have been registered (Settings),
    /// or back to the title screen. The game stands still while it is open.
    /// </summary>
    public static class PauseMenu
    {
        /// <summary>Windows offered here when something has registered them with MenuPanel.Register.</summary>
        static readonly string[] Extras = { "SETTINGS", "HOW TO PLAY" };

        public static void Open(string titleScene)
        {
            if (MenuPanel.Busy) return;

            float speedBefore = Time.timeScale;
            Time.timeScale = 0f;
            AudioManager.Play(Sfx.UiSelect);
            MenuPanel.Open("PAUSED", new Vector2(620f, 300f + 66f * (2 + Offered())), panel =>
            {
                var column = panel.Column();
                panel.Button(column, "RESUME", panel.Close);
                foreach (var extra in Extras)
                {
                    string name = extra;
                    if (MenuPanel.IsRegistered(name)) panel.Button(column, name, () => MenuPanel.TryOpen(name));
                }
                panel.Button(column, "BACK TO TITLE", () =>
                {
                    panel.Close();
                    if (Application.CanStreamedLevelBeLoaded(titleScene)) SceneManager.LoadScene(titleScene);
                    else Debug.LogWarning($"Strike Zone: '{titleScene}' isn't in the build scene list, so the game can't go back to it.");
                });
            }, () => Time.timeScale = speedBefore);
        }

        static int Offered()
        {
            int count = 0;
            foreach (var extra in Extras)
                if (MenuPanel.IsRegistered(extra)) count++;
            return count;
        }
    }
}
