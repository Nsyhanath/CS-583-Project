using UnityEngine;
using UnityEngine.InputSystem;

namespace StrikeZone
{
    /// <summary>Which colored part of the bar the marker landed in.</summary>
    public enum PlacementZone { Green, Orange, Red }

    /// <summary>
    /// PLACEMENT METER (step 1 of a throw)
    ///
    /// What the player sees:
    ///   A white marker slides back and forth across a bar at the bottom of the screen.
    ///   The ball slides along the foul line at the same time, so the player can see where it will start.
    ///   The player presses Space to lock the ball in place.
    ///   The bar has three colored zones: green in the middle (center of the lane, board 20),
    ///   orange around the green (close), and red on the outside (far from center).
    ///
    /// How it works:
    ///   1. Every frame, Mathf.PingPong gives us a number "t" that bounces between 0 and 1.
    ///   2. t moves the marker across the bar (0 = left end, 1 = right end).
    ///   3. t also picks a board on the lane and moves the ball there with lane.PlaceBall().
    ///   4. When Space is pressed, we freeze t, save how close it was to the center,
    ///      and record which color zone the marker landed in.
    ///
    /// How it connects to the rest of the game:
    ///   It only talks to BowlingLane (PlaceBall, State, CurrentBall, config).
    ///   It does not change any lane code.
    ///   While this meter is running it turns off DebugThrower's release input.
    ///   After the player locks, one of two things happens:
    ///     With the PowerMeter in the scene, uncheck "Enable Debug Thrower After Lock" and the power meter takes over.
    ///     Without it, DebugThrower turns back on and the next Space throws (handy for testing this meter alone).
    ///
    /// Scene setup:
    ///   Put this on an empty GameObject (ours is called "Meters") and fill in the Links in the Inspector.
    ///   The bar, zones and marker are UI Images under the HUD canvas.
    ///   The bar is a dark frame. Red Zone sits inside it with a small border, and the marker sweeps across the Red Zone.
    ///   Red Zone, Orange Zone, Green Zone and Marker must be children of the bar so their positions are measured from the bar's center.
    ///   Hierarchy order matters for drawing: Red Zone, Orange Zone, Green Zone, then Marker (last one draws on top).
    ///   With "Hide After Lock" on, the whole bar (and anything inside it) disappears once the player locks,
    ///   so only the power meter is on screen. It comes back when the next throw starts.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public class PlacementMeter : MonoBehaviour
    {
        // ------------------------------------------------------------
        // Inspector fields (drag these in from the Hierarchy)
        // ------------------------------------------------------------

        [Header("Links")]
        [Tooltip("The Bowling Lane object. This is how we move the ball.")]
        public BowlingLane lane;

        [Tooltip("Provides a fallback release input when the power meter is absent.")]
        public DebugThrower debugThrower;

        [Tooltip("The dark frame behind everything.")]
        public RectTransform bar;

        [Tooltip("The red track inside the frame. The marker sweeps from one end of it to the other. If empty, the marker uses the whole bar.")]
        public RectTransform redZone;

        [Tooltip("The orange area around the green. Child of the bar. Must be wider than the green zone.")]
        public RectTransform orangeZone;

        [Tooltip("The green target in the middle of the bar. Child of the bar.")]
        public RectTransform greenZone;

        [Tooltip("The white line that slides back and forth. Child of the bar.")]
        public RectTransform marker;

        [Header("Feel")]
        [Tooltip("How many times per second the marker crosses the bar. Higher = harder. Divided by the ball's Control, so heavy balls sweep faster.")]
        public float sweepsPerSecond = 0.8f;

        [Header("Hand off")]
        [Tooltip("On: after locking, DebugThrower's Space throws the ball. Turn this OFF when the PowerMeter is in the scene.")]
        public bool enableDebugThrowerAfterLock = true;

        [Tooltip("Hide the placement bar once it's locked, so only the power meter shows. It comes back for the next throw.")]
        public bool hideAfterLock = true;

        // ------------------------------------------------------------
        // Results (other scripts can read these after the player locks)
        // ------------------------------------------------------------

        /// <summary>True once the player has pressed Space for this throw.</summary>
        public bool Locked { get; private set; }

        /// <summary>How centered the ball was when locked. 1 = dead center, 0 = edge of the lane.</summary>
        public float Accuracy { get; private set; }

        /// <summary>Which color zone the marker was in when locked (Green, Orange or Red).</summary>
        public PlacementZone Zone { get; private set; }

        // ------------------------------------------------------------
        // Private state
        // ------------------------------------------------------------

        // Keeps counting up while the meter runs. PingPong turns it into the 0 to 1 back and forth value.
        float timer;

        // The lane's state last frame. Used to notice when a new throw starts.
        LaneState lastState;

        // Set when the player locks. We wait one frame before turning DebugThrower back on (see Update).
        bool enableDebugNextFrame;

        // Fades the whole bar in and out. A CanvasGroup's alpha applies to every UI child at once.
        // We use alpha instead of turning the object off, because turning it off would also stop this script.
        CanvasGroup group;

        // ------------------------------------------------------------
        // Unity events
        // ------------------------------------------------------------

        void Start()
        {
            // Add a CanvasGroup to the bar if it doesn't have one, so we can hide it.
            group = bar.GetComponent<CanvasGroup>();
            if (group == null) group = bar.gameObject.AddComponent<CanvasGroup>();

            StartPlacing();
            lastState = lane.State;
        }

        void Update()
        {
            // Turn DebugThrower back on one frame after locking.
            // If we did it on the same frame, DebugThrower would see the same Space press and throw right away.
            if (enableDebugNextFrame)
            {
                enableDebugNextFrame = false;
                if (debugThrower != null) debugThrower.SetReleaseInput(true);
            }

            // Start the placement meter whenever the lane is ready for the next ball.
            if (lane.State == LaneState.Ready && lastState != LaneState.Ready) StartPlacing();
            if (lane.State == LaneState.GameOver && group != null) group.alpha = 0f;
            lastState = lane.State;

            // Nothing to do if the player already locked or the ball is rolling.
            if (Locked || lane.State != LaneState.Ready || lane.IsInspectingScoreboard) return;

            // Move the timer forward. A ball with lower Control (heavier) makes the meter faster.
            float control = lane.CurrentBall != null ? lane.CurrentBall.control : 1f;
            timer += Time.deltaTime * sweepsPerSecond * GameSettings.MeterSpeedScale / control;

            // PingPong counts 0 up to 1, then back down to 0, over and over.
            float t = Mathf.PingPong(timer, 1f); // 0 = left end of the bar, 1 = right end

            MoveMarker(t);
            MoveBall(t);

            // Space locks the placement.
            var keyboard = Keyboard.current;
            if (!MenuPanel.Busy && keyboard != null && keyboard.spaceKey.wasPressedThisFrame) Lock(t);
        }

        // ------------------------------------------------------------
        // Meter steps
        // ------------------------------------------------------------

        /// <summary>Resets the meter for a new throw.</summary>
        void StartPlacing()
        {
            Locked = false;
            timer = 0.5f; // 0.5 starts the marker (and ball) in the middle
            if (group != null) group.alpha = 1f; // show the bar again for the new throw
            if (debugThrower != null) debugThrower.SetReleaseInput(false);
        }

        /// <summary>Slides the marker across the red track. t = 0 is the left end, t = 1 is the right end.</summary>
        void MoveMarker(float t)
        {
            // The marker sweeps across the Red Zone so it never runs onto the frame's border.
            float trackWidth = redZone != null ? redZone.rect.width : bar.rect.width;

            // The marker's position is measured from the center of the bar,
            // so the left end is minus half the width and the right end is plus half.
            float half = trackWidth * 0.5f;
            marker.anchoredPosition = new Vector2(Mathf.Lerp(-half, half, t), marker.anchoredPosition.y);
        }

        /// <summary>Moves the ball to the board that matches the marker.</summary>
        void MoveBall(float t)
        {
            // Boards are counted from the RIGHT edge (board 1 = far right, board 39 = far left).
            // So the left end of the bar (t = 0) maps to the highest board, and the middle (t = 0.5) is board 20.
            int board = Mathf.RoundToInt(Mathf.Lerp(lane.config.boardCount, 1, t));

            // Only call PlaceBall when the board actually changes, not every frame.
            if (board != lane.Board) lane.PlaceBall(board);
        }

        /// <summary>Freezes the meter and saves the result.</summary>
        void Lock(float t)
        {
            Locked = true;

            // Distance from the center: t = 0.5 gives 1 (perfect), t = 0 or 1 gives 0 (edge).
            Accuracy = 1f - Mathf.Abs(t - 0.5f) * 2f;

            Zone = ZoneAt(marker.anchoredPosition.x);

            // Hide the bar so the power meter has the screen to itself.
            if (hideAfterLock) group.alpha = 0f;

            // Only hand Space back to DebugThrower if no power meter is taking over.
            enableDebugNextFrame = enableDebugThrowerAfterLock;
            Debug.Log($"Placement locked: board {lane.Board}, accuracy {Accuracy:P0}, zone {Zone}");
        }

        /// <summary>Finds which color zone a marker position is in.</summary>
        PlacementZone ZoneAt(float markerX)
        {
            // All zones are centered on the bar, so we only need the distance from the center.
            // A zone covers half its width on each side of the center.
            float distance = Mathf.Abs(markerX);

            // Check the smallest zone first. Green sits inside orange, so green wins if it's in both.
            if (distance <= greenZone.rect.width * 0.5f) return PlacementZone.Green;
            if (distance <= orangeZone.rect.width * 0.5f) return PlacementZone.Orange;
            return PlacementZone.Red;
        }
    }
}
