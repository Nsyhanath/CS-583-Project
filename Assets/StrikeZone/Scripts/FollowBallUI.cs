using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// FOLLOW BALL UI (visual only)
    ///
    /// Keeps a piece of UI (like the power bar) floating next to a 3D object (like the bowling ball).
    ///
    /// How it works:
    ///   1. Take the ball's position in the 3D world and add a small offset (up and to the right).
    ///   2. Ask the camera where that point lands on the screen (Camera.WorldToScreenPoint).
    ///   3. Move the UI to that screen spot.
    ///   This runs in LateUpdate, after the ball and camera have moved for the frame, so the UI doesn't lag behind.
    ///
    /// Setup:
    ///   Put this on the UI object you want to move (the Power Bar) and drag the ball into Target.
    ///   Only works on a Screen Space Overlay canvas. Our HUD canvas is one.
    ///   In Overlay mode a UI object's position is measured in screen pixels, so we can set it directly.
    /// </summary>
    public class FollowBallUI : MonoBehaviour
    {
        [Tooltip("The 3D object to follow. Drag in Ball (inside Bowling Lane).")]
        public Transform target;

        [Tooltip("Offset from the ball in meters (the 3D world). X = right, Y = up.")]
        public Vector3 worldOffset = new Vector3(0.3f, 0.35f, 0f);

        [Tooltip("Extra nudge on screen in UI units, after the world offset. Use this for fine tuning.")]
        public Vector2 screenOffset = Vector2.zero;

        RectTransform rect;
        Canvas canvas;

        void Awake()
        {
            rect = (RectTransform)transform;
            canvas = GetComponentInParent<Canvas>();
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (target == null || cam == null) return;

            // Where the point next to the ball shows up on screen, in pixels.
            Vector3 screen = cam.WorldToScreenPoint(target.position + worldOffset);

            // z is the distance in front of the camera. Negative means it's behind the camera, so don't draw it there.
            if (screen.z < 0f) return;

            // screenOffset is in UI units. scaleFactor converts UI units into real pixels for this screen size.
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            rect.position = new Vector3(screen.x + screenOffset.x * scale, screen.y + screenOffset.y * scale, 0f);
        }
    }
}