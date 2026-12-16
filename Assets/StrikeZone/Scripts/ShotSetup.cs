using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace StrikeZone
{
    /// <summary>
    /// SHOT SETUP (between the placement and power steps of a throw)
    ///
    /// The player picks a target arrow, axis rotation and axis tilt. Up/Down picks a row,
    /// Left/Right changes it, Space confirms and starts the
    /// power meter, which sets the speed. A line on the lane shows where the ball is aimed.
    ///
    /// A button (or H) switches between right and left handed. Arrows, boards and rotation are all
    /// counted from the player's own side, so the same settings give a mirror-image shot.
    ///
    ///   Arrow    - sets the launch angle so the ball rolls over that arrow.
    ///   Rotation - how much the ball hooks. 0 = straight. Positive hooks left for a right hander
    ///              and right for a left hander; negative is a backup ball.
    ///   Tilt     - how long the ball skids before it hooks. More tilt = later break.
    ///
    /// PowerMeter creates and drives this, so nothing needs adding to the scene.
    /// Choices are remembered from throw to throw.
    /// </summary>
    public class ShotSetup : MonoBehaviour
    {
        const float RotationStep = 5f;
        const float TiltStep = 1f;
        const float MetersPerTiltDegree = 0.1f;
        const float NeutralTilt = 15f;      // breaks at LaneConfig.breakpointZ
        const int Rows = 3;
        const string HandKey = "StrikeZone.LeftHanded";

        /// <summary>True once the player has pressed Space for this throw.</summary>
        public bool Confirmed { get; private set; }
        public float Rotation { get; private set; } = 55f;
        public float Tilt { get; private set; } = NeutralTilt;
        /// <summary>Remembered between games.</summary>
        public bool LeftHanded { get; private set; }
        /// <summary>Hook for ThrowParams: positive curves left.</summary>
        public float Hook => Mathf.Sin(Rotation * Mathf.Deg2Rad) * (LeftHanded ? -1f : 1f);
        public float BreakpointShift => (Tilt - NeutralTilt) * MetersPerTiltDegree;
        public RectTransform Panel { get; private set; }

        BowlingLane lane;
        int arrow;          // 5, 10 ... 35, counted from the player's side. 0 = not chosen yet
        int row;
        bool showing;
        Canvas canvas;
        TextMeshProUGUI text;
        LineRenderer guide;
        RectTransform handButton;
        TextMeshProUGUI handText;

        public void Init(BowlingLane owner)
        {
            lane = owner;
            LeftHanded = PlayerPrefs.GetInt(HandKey, 0) == 1;
            Build();
            SetShown(false);
        }

        /// <summary>Launch angle in degrees that takes the ball from where it sits over the chosen arrow.</summary>
        public float AngleDeg
        {
            get
            {
                Vector3 from = lane.ball.transform.position;
                Vector3 to = ArrowPoint(Mirror(arrow));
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
                if (arrow == 0) arrow = Mathf.Clamp(Mathf.RoundToInt(Mirror(lane.Board) / 5f) * 5, 5, 35);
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

            var mouse = Mouse.current;
            bool clicked = mouse != null && mouse.leftButton.wasPressedThisFrame &&
                           RectTransformUtility.RectangleContainsScreenPoint(handButton, mouse.position.ReadValue());
            if (clicked || k.hKey.wasPressedThisFrame) SwitchHand();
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
            switch (row)
            {
                // Right moves the target to the right: a lower number for a right hander, higher for a left.
                case 0: arrow = Mathf.Clamp(arrow + direction * (LeftHanded ? 5 : -5), 5, 35); break;
                case 1: Rotation = Mathf.Clamp(Rotation + direction * RotationStep, -90f, 90f); break;
                case 2: Tilt = Mathf.Clamp(Tilt + direction * TiltStep, 0f, 30f); break;
            }
        }

        /// <summary>Converts between lane boards (counted from the right) and the player's own count.</summary>
        int Mirror(int board) => LeftHanded ? lane.config.boardCount + 1 - board : board;

        void SwitchHand()
        {
            LeftHanded = !LeftHanded;
            PlayerPrefs.SetInt(HandKey, LeftHanded ? 1 : 0);
            Refresh();
        }

        Vector3 ArrowPoint(int board)
        {
            // Same V shape as the arrows painted by BowlingAlleySetup: the middle one is farthest.
            float z = 4.88f - Mathf.Abs(board - 20) / 5f * 0.305f;
            return new Vector3(lane.config.BoardToX(board), 0.005f, z);
        }

        void Refresh()
        {
            canvas.enabled = true;
            string curve = Hook > 0f ? "hooks left" : Hook < 0f ? "hooks right" : "straight";
            handText.text = (LeftHanded ? "LEFT HANDED" : "RIGHT HANDED") + "   (H)";
            text.text =
                "<color=#FFC846>SET YOUR SHOT</color>\n" +
                "<size=80%>Standing on board " + Mirror(lane.Board) + "</size>\n" +
                Line(0, "Arrow", "board " + arrow) +
                Line(1, "Rotation", Mathf.Abs(Rotation).ToString("0") + "°  " + curve) +
                Line(2, "Tilt", Tilt.ToString("0") + "°") +
                "<size=70%>Up/Down pick   Left/Right change   SPACE start meter</size>";

            guide.enabled = true;
            Vector3 from = lane.ball.transform.position;
            from.y = 0.005f;
            guide.SetPosition(0, from);
            guide.SetPosition(1, ArrowPoint(Mirror(arrow)));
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
            MenuPanel.Anchor(Panel, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(540f, 340f));

            text = MenuPanel.Text("Rows", box.transform, "", 28f, MenuPanel.Ink, TextAlignmentOptions.TopLeft);
            text.fontStyle = FontStyles.Normal;
            MenuPanel.Stretch(text.rectTransform, 24f);

            // The right/left hand button along the bottom of the panel. Clicks are checked in Edit().
            var button = MenuPanel.Box("Hand Button", box.transform, MenuPanel.BorderColor, true);
            handButton = button.rectTransform;
            handButton.pivot = new Vector2(0.5f, 0f);
            MenuPanel.Anchor(handButton, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(360f, 50f));
            handText = MenuPanel.Text("Label", button.transform, "", 24f, MenuPanel.WindowColor, TextAlignmentOptions.Center);
            MenuPanel.Stretch(handText.rectTransform, 0f);

            guide = new GameObject("Aim Line").AddComponent<LineRenderer>();
            guide.material = new Material(Shader.Find("Sprites/Default"));
            guide.startColor = guide.endColor = new Color(1f, 0.78f, 0.27f, 0.85f);
            guide.widthMultiplier = 0.015f;
            guide.positionCount = 2;
        }
    }
}
