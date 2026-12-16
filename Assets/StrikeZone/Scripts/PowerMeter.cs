using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace StrikeZone
{
    /// <summary>
    /// POWER METER (step 2 of a throw)
    ///
    /// What the player sees:
    ///   After the placement meter locks, a vertical bar starts filling up and emptying over and over.
    ///   The fill shows the same gradient as the placement bar (MeterGradient on the Power Fill),
    ///   revealed from the bottom up as it fills.
    ///   The player presses Space to throw. The fuller the bar, the faster the ball.
    ///
    /// How it works:
    ///   1. It waits until PlacementMeter.Locked is true.
    ///   2. Every frame, Mathf.PingPong gives a "power" number that bounces between 0 and 1.
    ///   3. The fill image is stretched to that height (power 0.5 = half full).
    ///   4. On Space, power picks a speed inside the current ball's speed range and we call lane.Throw().
    ///
    /// Aim, hook and speed:
    ///   Before the bar starts, ShotSetup lets the player pick the arrow, rotation, tilt and speed.
    ///   The bar only runs if they choose TIMED speed.
    ///
    /// How it connects to the rest of the game:
    ///   Uses BowlingLane (Throw, State, CurrentBall) and reads PlacementMeter.Locked.
    ///   DebugThrower continues to provide ball selection and A/D steering.
    ///   On the PlacementMeter, uncheck "Enable Debug Thrower After Lock" or both scripts will try to throw.
    ///
    /// Scene setup:
    ///   Power Bar (dark frame, UI Image under HUD) with a child Power Fill (UI Image).
    ///   Power Fill must have its Pivot Y set to 0 so it grows up from the bottom.
    ///   For the gradient look, Power Fill uses a RawImage plus MeterGradient (Vertical on, Mirrored off).
    ///   If Power Fill is a plain Image instead, it gets a single color from Fill Colors.
    ///   With "Only Show While Charging" on, the whole bar (and anything inside it, like a label)
    ///   is hidden until the placement locks, and hides again as soon as the ball is thrown.
    /// </summary>
    public class PowerMeter : MonoBehaviour
    {
        // ------------------------------------------------------------
        // Inspector fields (drag these in from the Hierarchy)
        // ------------------------------------------------------------

        [Header("Links")]
        [Tooltip("The Bowling Lane object. This is how we throw the ball.")]
        public BowlingLane lane;

        [Tooltip("The placement meter. The power meter starts once this one is locked.")]
        public PlacementMeter placementMeter;

        [Tooltip("Turned off for release input while this meter runs.")]
        public DebugThrower debugThrower;

        [Tooltip("The colored image inside the bar that grows and shrinks. Set its Pivot Y to 0.")]
        public RectTransform fill;

        [Header("Feel")]
        [Tooltip("How many times per second the bar goes from empty to full. Higher = harder. Divided by the ball's Control.")]
        public float fillsPerSecond = 1.2f;

        [Tooltip("Only used if Power Fill is a plain Image (no MeterGradient). Left = empty, right = full.")]
        public Gradient fillColors = DefaultColors();

        [Tooltip("Hide the bar except while it's filling. Hides the fill's parent (the Power Bar) and everything inside it.")]
        public bool onlyShowWhileCharging = true;

        // ------------------------------------------------------------
        // Results (other scripts can read these after the throw)
        // ------------------------------------------------------------

        /// <summary>Power when Space was pressed. 0 = empty, 1 = full.</summary>
        public float Power { get; private set; }

        /// <summary>True while the bar is filling and waiting for Space.</summary>
        public bool Charging { get; private set; }

        // ------------------------------------------------------------
        // Private state
        // ------------------------------------------------------------

        // Keeps counting up while charging. PingPong turns it into the 0 to 1 up and down value.
        float timer;

        // Cached so we don't call GetComponent every frame. Power Fill has one or the other.
        Image fillImage;
        RawImage fillRaw;

        /// <summary>The arrow, rotation, tilt and speed picker that runs before the bar.</summary>
        public ShotSetup Shot { get; private set; }

        // Fades the whole bar in and out. A CanvasGroup's alpha applies to every UI child at once.
        CanvasGroup group;

        // ------------------------------------------------------------
        // Unity events
        // ------------------------------------------------------------

        void Start()
        {
            fillImage = fill.GetComponent<Image>();
            fillRaw = fill.GetComponent<RawImage>();

            // The bar is the fill's parent. Add a CanvasGroup to it if it doesn't have one, so we can hide it.
            var bar = fill.parent.gameObject;
            group = bar.GetComponent<CanvasGroup>();
            if (group == null) group = bar.AddComponent<CanvasGroup>();

            SetFill(0f);
            SetVisible(false);

            Shot = gameObject.AddComponent<ShotSetup>();
            Shot.Init(lane);
        }

        void Update()
        {
            if (!placementMeter.Locked || lane.State != LaneState.Ready)
            {
                if (Charging) StopCharging();
                Shot.Hide();
                return;
            }

            Shot.SetVisible(!lane.IsInspectingScoreboard);
            if (lane.IsInspectingScoreboard) return;

            // Arrow, rotation, tilt and speed come first.
            if (!Shot.Confirmed)
            {
                Shot.Edit();
                if (Shot.Confirmed && !Shot.Timed) Release(Shot.Speed);
                return;
            }
            if (!Shot.Timed) return;

            // Placement just locked: start filling. We return here so the same Space press
            // that locked the placement doesn't also count as the power press.
            if (!Charging)
            {
                StartCharging();
                return;
            }

            // Move the timer forward. A ball with lower Control (heavier) fills faster.
            float control = lane.CurrentBall != null ? lane.CurrentBall.control : 1f;
            timer += Time.deltaTime * fillsPerSecond * GameSettings.MeterSpeedScale / control;

            // PingPong counts 0 up to 1, then back down to 0, over and over.
            SetFill(Mathf.PingPong(timer, 1f));

            // Space throws the ball.
            var keyboard = Keyboard.current;
            if (!MenuPanel.Busy && keyboard != null && keyboard.spaceKey.wasPressedThisFrame) ThrowBall();
        }

        // ------------------------------------------------------------
        // Meter steps
        // ------------------------------------------------------------

        void StartCharging()
        {
            Charging = true;
            timer = 0f; // start empty
            SetFill(0f);
            SetVisible(true);
            if (debugThrower != null) debugThrower.SetReleaseInput(false);
        }

        void StopCharging()
        {
            Charging = false;
            SetFill(0f);
            SetVisible(false);
        }

        /// <summary>Freezes the bar, turns power into speed and throws the ball.</summary>
        void ThrowBall()
        {
            Charging = false;
            Power = Mathf.PingPong(timer, 1f);
            SetVisible(false);

            // Each ball has its own speed range (for example 6 to 8.5 m/s for the 12 lb ball).
            // Power 0 gives the slowest speed in that range and power 1 gives the fastest.
            Vector2 range = lane.CurrentBall != null ? lane.CurrentBall.speedRange : new Vector2(6f, 8.5f);
            float speed = Mathf.Lerp(range.x, range.y, Power);

            Release(speed);
        }

        void Release(float speed)
        {
            lane.Throw(new ThrowParams
            {
                speed = speed,
                angleDeg = Shot.AngleDeg,
                hook = Shot.Hook,
                breakpointShift = Shot.BreakpointShift,
            });
        }

        /// <summary>Shows the bar at a power level and colors it.</summary>
        void SetFill(float power)
        {
            // With Pivot Y at 0, scaling Y grows the image up from the bottom edge.
            fill.localScale = new Vector3(1f, power, 1f);

            if (fillRaw != null)
            {
                // Gradient fill: only show the bottom part of the gradient texture.
                // Without this the whole gradient would squish into the smaller height.
                // uvRect height 0.5 means "show the bottom half of the texture".
                fillRaw.uvRect = new Rect(0f, 0f, 1f, power);
            }
            else if (fillImage != null)
            {
                // Plain fill: one color that changes with power.
                fillImage.color = fillColors.Evaluate(power);
            }
        }

        /// <summary>Shows or hides the whole bar (only if Only Show While Charging is on).</summary>
        void SetVisible(bool visible)
        {
            if (group != null) group.alpha = (visible || !onlyShowWhileCharging) ? 1f : 0f;
        }

        /// <summary>Starting colors: green when low, yellow in the middle, red at full power.</summary>
        static Gradient DefaultColors()
        {
            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color32(0x2E, 0xCC, 0x71, 255), 0.0f), // green (low)
                    new GradientColorKey(new Color32(0xF1, 0xC4, 0x0F, 255), 0.5f), // yellow (medium)
                    new GradientColorKey(new Color32(0xE7, 0x4C, 0x3C, 255), 1.0f), // red (full power)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }
    }
}
