using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StrikeZone
{
    /// <summary>Which seat the player watches from. Press V in game to cycle.</summary>
    public enum CameraView
    {
        /// <summary>Behind the bowler, then follows the ball downlane and moves in on the pins.</summary>
        Bowler,
        /// <summary>A raised seat behind the approach. Never moves; pans and zooms to track the ball.</summary>
        Audience,
        /// <summary>Rides on top of the ball and looks where it is heading.</summary>
        Ball,
    }

    /// <summary>
    /// The lane camera (spec.md, section 9.2). Three views the player can switch between with V,
    /// plus two overrides that work in every view: the score TV close-up (I) and a slow orbit
    /// around the pin deck after a strike.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class LaneCamera : MonoBehaviour
    {
        public const string ViewKey = "StrikeZone.CameraView";

        public BowlingLane lane;

        [Header("View")]
        [Tooltip("Starting view. The player's last choice is remembered and replaces this.")]
        public CameraView view = CameraView.Bowler;
        [Tooltip("Optional HUD text that shows the current view and the key to change it.")]
        public TextMeshProUGUI viewLabel;

        [Header("Bowler POV: behind (aiming)")]
        public Vector3 behindOffset = new Vector3(0f, 0.62f, -1.7f);

        [Header("Bowler POV: follow")]
        public float followHeight = 0.6f;
        public float followDistance = 1.9f;
        [Tooltip("The camera stops following once the ball passes this Z, so it can watch the pins.")]
        public float followStopZ = 13.5f;

        [Header("Bowler POV: pin cam")]
        public float pinCamDelay = 1.5f;
        public Vector3 pinCamPosition = new Vector3(0f, 0.7f, 16.4f);

        [Header("Audience POV")]
        [Tooltip("Where the spectator sits. Behind the approach, up and off to the left.")]
        public Vector3 audienceSeat = new Vector3(-2.4f, 1.2f, -3.6f);
        [Tooltip("Field of view while the ball is on the approach.")]
        public float audienceWideFov = 46f;
        [Tooltip("Field of view once the ball reaches the pins. Smaller = more zoom.")]
        public float audienceTightFov = 15f;

        [Header("Ball POV")]
        [Tooltip("How far above the top of the ball the camera sits.")]
        public float ballCamHeight = 0.07f;
        public float ballCamFov = 78f;
        [Tooltip("How far ahead of the ball the camera looks.")]
        public float ballCamLookAhead = 6f;

        [Header("Strike orbit")]
        [Tooltip("Seconds of slow orbit around the pin deck after a strike. 0 turns it off.")]
        public float strikeOrbitSeconds = 3f;
        public float orbitRadius = 2.3f;
        [Tooltip("Low enough to see the pins under the masking unit.")]
        public float orbitHeight = 0.8f;
        [Tooltip("How far around the pins the camera swings, side to side. Wider than this runs into the kickbacks.")]
        public float orbitSweep = 64f;

        [Header("Smoothing")]
        public float sharpness = 3.5f;

        /// <summary>Fired when the player switches view.</summary>
        public event System.Action<CameraView> ViewChanged;

        Vector3 lookPoint;
        Camera cam;
        BowlingGame game;
        float baseFov;
        float orbitStart = -1f;
        float orbitUntil = -1f;
        bool wasInspecting;
        bool wasRidingBall;

        void Start()
        {
            if (lane == null) return;
            cam = GetComponent<Camera>();
            baseFov = cam.fieldOfView;
            game = lane.GetComponent<BowlingGame>();
            if (game != null) game.RollScored += OnRollScored;

            view = (CameraView)Mathf.Clamp(PlayerPrefs.GetInt(ViewKey, (int)view), 0, 2);
            RefreshLabel();

            Target(out var pos, out lookPoint, out float fov, out _);
            transform.position = pos;
            transform.LookAt(lookPoint);
            cam.fieldOfView = fov;
        }

        void OnDestroy()
        {
            if (game != null) game.RollScored -= OnRollScored;
        }

        void Update()
        {
            if (lane == null || lane.IsInspectingScoreboard || MenuPanel.Busy) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.vKey.wasPressedThisFrame) SetView((CameraView)(((int)view + 1) % 3));
        }

        /// <summary>Switches view and remembers the choice for next time.</summary>
        public void SetView(CameraView next)
        {
            if (view == next) return;
            view = next;
            PlayerPrefs.SetInt(ViewKey, (int)view);
            RefreshLabel();
            ViewChanged?.Invoke(view);
        }

        void RefreshLabel()
        {
            if (viewLabel == null) return;
            string name = view == CameraView.Bowler ? "BOWLER POV" : view == CameraView.Audience ? "AUDIENCE POV" : "BALL POV";
            viewLabel.text = "V  CAMERA  ·  " + name;
        }

        void OnRollScored(RollOutcome outcome)
        {
            if (outcome.kind != RollKind.Strike || strikeOrbitSeconds <= 0f) return;
            orbitStart = Time.time;
            orbitUntil = Time.time + strikeOrbitSeconds;
            // Keep the fallen pins on the deck until the orbit is over.
            game.HoldPinsetter(strikeOrbitSeconds);
        }

        void LateUpdate()
        {
            if (lane == null) return;
            Target(out var pos, out var look, out float fov, out bool ridingBall);

            bool inspecting = lane.IsInspectingScoreboard;
            float k = 1f - Mathf.Exp(-sharpness * Time.deltaTime);
            // Cut instead of gliding when entering or leaving the score TV (the camera may be at the pin deck),
            // and when the ball camera lets go of the ball (it would fly backwards through the pins).
            bool cut = inspecting || wasInspecting || (wasRidingBall && !ridingBall);
            if (cut) k = 1f;

            // The ball camera is bolted to the ball. Any lag and the ball would roll out from under it.
            transform.position = ridingBall ? pos : Vector3.Lerp(transform.position, pos, k);
            float lookK = ridingBall ? 1f - Mathf.Exp(-12f * Time.deltaTime) : k;
            lookPoint = Vector3.Lerp(lookPoint, look, lookK);
            transform.LookAt(lookPoint);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, k);

            wasInspecting = inspecting;
            wasRidingBall = ridingBall;
        }

        /// <summary>Where the camera wants to be this frame.</summary>
        void Target(out Vector3 pos, out Vector3 look, out float fov, out bool ridingBall)
        {
            fov = baseFov;
            ridingBall = false;

            // Override 1: close-up of the score TV.
            var screen = game != null ? game.ScoreScreen : null;
            if (lane.IsInspectingScoreboard && screen != null)
            {
                var size = ScoreTv.WideSize;
                float halfHeight = Mathf.Tan(baseFov * 0.5f * Mathf.Deg2Rad);
                float distance = 0.61f * Mathf.Max(size.y, size.x / cam.aspect) / halfHeight;
                look = screen.position;
                pos = look - screen.forward * distance;
                return;
            }

            var cfg = lane.config;
            var ball = lane.ball;
            Vector3 ballPos = ball.transform.position;
            var pins = new Vector3(0f, 0.12f, cfg.headPinZ + 0.4f);
            bool ready = lane.State == LaneState.Ready;
            bool ballGone = ball.InPit || ballPos.y < -0.05f || ballPos.z > cfg.pitEdgeZ;

            // The audience never leaves their seat. They turn their head and zoom in as the ball travels.
            if (view == CameraView.Audience)
            {
                pos = audienceSeat;
                if (ready)
                {
                    look = new Vector3(ballPos.x * 0.5f, 0.2f, 3f);
                    fov = audienceWideFov;
                }
                else
                {
                    bool atPins = ballGone || lane.FirstContactTime >= 0f || lane.State != LaneState.Rolling;
                    look = atPins ? pins : ballPos;
                    float travelled = atPins ? 1f : Mathf.InverseLerp(0f, cfg.headPinZ, ballPos.z);
                    fov = Mathf.Lerp(audienceWideFov, audienceTightFov, travelled);
                }
                return;
            }

            // Override 2: slow orbit around the pin deck after a strike.
            if (!ready && Time.time < orbitUntil)
            {
                float angle = Mathf.Lerp(-0.5f, 0.5f, (Time.time - orbitStart) / strikeOrbitSeconds) * orbitSweep * Mathf.Deg2Rad;
                pos = pins + new Vector3(Mathf.Sin(angle) * orbitRadius, orbitHeight, -Mathf.Cos(angle) * orbitRadius);
                look = pins;
                return;
            }

            if (view == CameraView.Ball && !ballGone && (ready || lane.State == LaneState.Rolling))
            {
                ridingBall = true;
                fov = ballCamFov;
                pos = ballPos + Vector3.up * (cfg.ballRadius + ballCamHeight);

                // Look where the ball is heading, not where it is spinning. Flat, so bumps don't shake the view.
                Vector3 heading = Vector3.forward;
                if (!ready)
                {
                    Vector3 v = ball.Body.linearVelocity;
                    v.y = 0f;
                    if (v.sqrMagnitude > 0.25f) heading = v.normalized;
                }
                look = pos + heading * ballCamLookAhead;
                look.y = 0.1f;
                return;
            }

            bool pinCam = lane.State == LaneState.Resolving || lane.State == LaneState.GameOver || ballGone ||
                          (lane.FirstContactTime >= 0f && Time.time - lane.FirstContactTime >= pinCamDelay);

            if (ready)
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
                float fz = Mathf.Min(ballPos.z, followStopZ);
                pos = new Vector3(0f, followHeight, fz - followDistance);
                look = new Vector3(0f, 0.15f, Mathf.Min(fz + 7f, cfg.headPinZ + 0.3f));
            }
        }
    }
}
