using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace StrikeZone
{
    /// <summary>
    /// SHOT SETUP (between the placement and power steps of a throw)
    ///
    /// The player picks a target arrow, axis rotation, axis tilt and speed. Up/Down picks a row,
    /// Left/Right changes it, Space confirms. A line on the lane shows where the ball is aimed.
    ///
    ///   Arrow    - sets the launch angle so the ball rolls over that arrow.
    ///   Rotation - how much the ball hooks. 0 = straight, positive hooks left, negative hooks right.
    ///   Tilt     - how long the ball skids before it hooks. More tilt = later break.
    ///   Speed    - a set speed, or TIMED to use the power meter.
    ///
    /// PowerMeter creates and drives this, so nothing needs adding to the scene.
    /// Choices are remembered from throw to throw.
    /// </summary>
    public class ShotSetup : MonoBehaviour
    {
        const float MphPerMs = 2.23694f;
        const float SpeedStep = 0.25f;      // m/s, about half a mph
        const float RotationStep = 5f;
        const float TiltStep = 1f;
        const float MetersPerTiltDegree = 0.1f;
        const float NeutralTilt = 15f;      // breaks at LaneConfig.breakpointZ
        const int Rows = 4;

        /// <summary>True once the player has pressed Space for this throw.</summary>
        public bool Confirmed { get; private set; }
        /// <summary>True if speed should come from the power meter.</summary>
        public bool Timed { get; private set; }
        public float Speed { get; private set; } = 7.5f;
        public float Rotation { get; private set; } = 55f;
        public float Tilt { get; private set; } = NeutralTilt;
        public float Hook => Mathf.Sin(Rotation * Mathf.Deg2Rad);
        public float BreakpointShift => (Tilt - NeutralTilt) * MetersPerTiltDegree;
        public RectTransform Panel { get; private set; }

        BowlingLane lane;
        int arrowBoard;     // 5, 10 ... 35. 0 = not chosen yet
        int row;
        bool showing;
        Canvas canvas;
        TextMeshProUGUI text;
        LineRenderer guide;

        public void Init(BowlingLane owner)
        {
            lane = owner;
            Build();
            SetShown(false);
        }

        /// <summary>Launch angle in degrees that takes the ball from where it sits over the chosen arrow.</summary>
        public float AngleDeg
        {
            get
            {
                Vector3 from = lane.ball.transform.position;
                Vector3 to = ArrowPoint(arrowBoard);
                return Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
            }
        }

        /// <summary>Call every frame while the player is setting up.</summary>
        public void Edit()
        {
            // First frame: just appear, so the Space press that locked placement isn't counted again.
            if (!showing)
            {
                // Until the player picks one, use the arrow closest to straight ahead.
                if (arrowBoard == 0) arrowBoard = Mathf.Clamp(Mathf.RoundToInt(lane.Board / 5f) * 5, 5, 35);
                SetShown(true);
                Refresh();
                return;
            }

            var k = Keyboard.current;
            if (MenuPanel.Busy || k == null) return;

            if (k.upArrowKey.wasPressedThisFrame) row = (row + Rows - 1) % Rows;
            if (k.downArrowKey.wasPressedThisFrame) row = (row + 1) % Rows;
            if (k.leftArrowKey.wasPressedThisFrame) Change(-1);
            if (k.rightArrowKey.wasPressedThisFrame) Change(1);
            Refresh();

            if (k.spaceKey.wasPressedThisFrame)
            {
                Confirmed = true;
                canvas.enabled = false;
            }
        }

        /// <summary>Put everything away, ready for the next throw.</summary>
        public void Hide()
        {
            Confirmed = false;
            SetShown(false);
        }

        /// <summary>Hide the panel and line for a moment without losing the confirmed state.</summary>
        public void SetVisible(bool visible)
        {
            canvas.enabled = visible && showing && !Confirmed;
            guide.enabled = visible && showing;
        }

        void Change(int direction)
        {
            Vector2 range = SpeedRange;
            switch (row)
            {
                // Right moves the target to the right, which is a lower board number.
                case 0: arrowBoard = Mathf.Clamp(arrowBoard - direction * 5, 5, 35); break;
                case 1: Rotation = Mathf.Clamp(Rotation + direction * RotationStep, -90f, 90f); break;
                case 2: Tilt = Mathf.Clamp(Tilt + direction * TiltStep, 0f, 30f); break;
                case 3:
                    // TIMED sits one step below the slowest speed.
                    if (Timed) Timed = direction < 0;
                    else if (direction < 0 && Speed <= range.x + 0.001f) Timed = true;
                    else Speed = Mathf.Clamp(Speed + direction * SpeedStep, range.x, range.y);
                    break;
            }
        }

        Vector2 SpeedRange => lane.CurrentBall != null ? lane.CurrentBall.speedRange : new Vector2(6f, 8.5f);

        Vector3 ArrowPoint(int board)
        {
            // Same V shape as the arrows painted by BowlingAlleySetup: the middle one is farthest.
            float z = 4.88f - Mathf.Abs(board - 20) / 5f * 0.305f;
            return new Vector3(lane.config.BoardToX(board), 0.005f, z);
        }

        void Refresh()
        {
            // A ball change can move the speed range.
            Vector2 range = SpeedRange;
            Speed = Mathf.Clamp(Speed, range.x, range.y);

            canvas.enabled = true;
            string curve = Rotation > 0f ? "hooks left" : Rotation < 0f ? "hooks right" : "straight";
            text.text =
                "<color=#FFC846>SET YOUR SHOT</color>\n" +
                Line(0, "Arrow", "board " + arrowBoard) +
                Line(1, "Rotation", Mathf.Abs(Rotation).ToString("0") + "°  " + curve) +
                Line(2, "Tilt", Tilt.ToString("0") + "°") +
                Line(3, "Speed", Timed ? "TIMED (power meter)" : (Speed * MphPerMs).ToString("0.0") + " mph") +
                "<size=70%>Up/Down pick   Left/Right change   SPACE " + (Timed ? "start meter" : "throw") + "</size>";

            guide.enabled = true;
            Vector3 from = lane.ball.transform.position;
            from.y = 0.005f;
            guide.SetPosition(0, from);
            guide.SetPosition(1, ArrowPoint(arrowBoard));
        }

        string Line(int index, string label, string value)
        {
            string line = (index == row ? "> " : "   ") + label + "<pos=40%>" + value;
            return (index == row ? "<color=#FFC846>" + line + "</color>" : line) + "\n";
        }

        void SetShown(bool shown)
        {
            showing = shown;
            canvas.enabled = shown;
            guide.enabled = shown;
        }

        void Build()
        {
            var root = new GameObject("Shot Setup", typeof(RectTransform));
            canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90; // over the HUD, under the practice card and menus
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Bottom right, clear of the ball and lane.
            var box = MenuPanel.Box("Panel", root.transform, MenuPanel.WindowColor, true);
            Panel = box.rectTransform;
            Panel.pivot = new Vector2(1f, 0f);
            MenuPanel.Anchor(Panel, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(540f, 290f));

            text = MenuPanel.Text("Rows", box.transform, "", 28f, MenuPanel.Ink, TextAlignmentOptions.TopLeft);
            text.fontStyle = FontStyles.Normal;
            MenuPanel.Stretch(text.rectTransform, 24f);

            guide = new GameObject("Aim Line").AddComponent<LineRenderer>();
            guide.material = new Material(Shader.Find("Sprites/Default"));
            guide.startColor = guide.endColor = new Color(1f, 0.78f, 0.27f, 0.85f);
            guide.widthMultiplier = 0.015f;
            guide.positionCount = 2;
        }
    }
}
