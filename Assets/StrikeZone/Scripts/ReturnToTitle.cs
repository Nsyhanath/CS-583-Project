using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StrikeZone
{
    /// <summary>
    /// Opens the pause menu when the player presses Esc (or Start on a gamepad).
    /// From there they can resume or go back to the title screen.
    /// </summary>
    public class ReturnToTitle : MonoBehaviour
    {
        public string titleScene = "TitleScreen";

        void Update()
        {
            if (MenuPanel.Busy || !BackPressed()) return;
            PauseMenu.Open(titleScene);
        }

        static bool BackPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null && k.escapeKey.wasPressedThisFrame) return true;
            var g = Gamepad.current;
            return g != null && g.startButton.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }
}
