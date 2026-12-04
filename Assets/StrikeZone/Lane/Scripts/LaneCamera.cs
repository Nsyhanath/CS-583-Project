using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Placeholder camera until Cinemachine (spec.md, section 9.2).
    /// Stays centered on the lane while aiming, follows the roll downlane, then moves in on the pins.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class LaneCamera : MonoBehaviour
    {
        public BowlingLane lane;

        [Header("Behind (aiming)")]
        public Vector3 behindOffset = new Vector3(0f, 0.62f, -1.7f);

        [Header("Follow")]
        public float followHeight = 0.6f;
        public float followDistance = 1.9f;
        [Tooltip("The camera stops following once the ball passes this Z, so it can watch the pins.")]
        public float followStopZ = 13.5f;

        [Header("Pin cam")]
        public float pinCamDelay = 1.5f;
        public Vector3 pinCamPosition = new Vector3(0f, 0.7f, 16.4f);

        [Header("Smoothing")]
        public float sharpness = 3.5f;

        Vector3 lookPoint;
        Camera view;
        BowlingGame game;
        bool wasInspecting;

        void Start()
        {
            if (lane == null) return;
            view = GetComponent<Camera>();
            game = lane.GetComponent<BowlingGame>();
            Target(out var pos, out lookPoint);
            transform.position = pos;
            transform.LookAt(lookPoint);
        }

        void LateUpdate()
        {
            if (lane == null) return;
            Target(out var pos, out var look);
            bool inspecting = lane.IsInspectingScoreboard;
            // The lane camera can be at the pin deck when inspection starts.
            float k = inspecting || wasInspecting ? 1f : 1f - Mathf.Exp(-sharpness * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, pos, k);
            lookPoint = Vector3.Lerp(lookPoint, look, k);
            transform.LookAt(lookPoint);
            wasInspecting = inspecting;
        }

        void Target(out Vector3 pos, out Vector3 look)
        {
            var screen = game?.ScoreScreen;
            if (lane.IsInspectingScoreboard && screen != null)
            {
                var size = BowlingScorebug.CabinetSize;
                float halfHeight = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
                float distance = 0.61f * Mathf.Max(size.y, size.x / view.aspect) / halfHeight;
                look = screen.position;
                pos = look - screen.forward * distance;
                return;
            }

            var cfg = lane.config;
            var pins = new Vector3(0f, 0.12f, cfg.headPinZ + 0.4f);

            bool pinCam = lane.State == LaneState.Resolving || lane.State == LaneState.GameOver ||
                          (lane.FirstContactTime >= 0f && Time.time - lane.FirstContactTime >= pinCamDelay);

            if (lane.State == LaneState.Ready)
            {
                pos = new Vector3(0f, 0f, cfg.ballStartZ) + behindOffset;
                look = new Vector3(0f, 0.15f, cfg.headPinZ);
            }
            else if (pinCam)
            {
                pos = pinCamPosition;
                look = pins;
            }
            else
            {
                float fz = Mathf.Min(lane.ball.transform.position.z, followStopZ);
                pos = new Vector3(0f, followHeight, fz - followDistance);
                look = new Vector3(0f, 0.15f, Mathf.Min(fz + 7f, cfg.headPinZ + 0.3f));
            }
        }
    }
}
