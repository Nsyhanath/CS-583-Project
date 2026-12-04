using TMPro;
using UnityEngine;

namespace StrikeZone.EditorTools
{
    /// <summary>Camera rig. Owned by feat/camera-angle.</summary>
    public static partial class BowlingAlleySetup
    {
        static void BuildCameras(GameObject mainCamera, BowlingLane lane, BowlingGame game)
        {
            var laneCamera = mainCamera.AddComponent<LaneCamera>();
            laneCamera.lane = lane;

            // "V  CAMERA  ·  BOWLER POV" in the bottom right, just above the score TV hint.
            var font = TMP_Settings.defaultFontAsset;
            if (game.hud == null || font == null) return;
            HudText(game.hud.transform, "Camera Hint", "V  CAMERA",
                new Vector2(1f, 0f), new Vector2(-40f, 84f), TextAlignmentOptions.BottomRight, font);
            laneCamera.viewLabel = game.hud.transform.Find("Camera Hint").GetComponent<TextMeshProUGUI>();
        }
    }
}
