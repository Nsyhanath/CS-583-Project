using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StrikeZone
{
    /// <summary>
    /// One lane's pair of TVs, hanging from the ceiling over the foul line. The wide one shows the full
    /// scorecard. The narrow one shows the total and which pins are still standing.
    ///
    /// The scene builder hangs a set over every lane (BowlingAlleySetup.ScoreTvs.cs). The pictures on the
    /// screens are drawn here when the game starts. BowlingGame and BackgroundLane call Refresh().
    /// </summary>
    public sealed class ScoreTv : MonoBehaviour
    {
        /// <summary>Screen sizes in meters.</summary>
        public static readonly Vector2 WideSize = new(1.14f, 0.641f);
        public static readonly Vector2 NarrowSize = new(0.47f, 0.641f);

        const float UnitsPerMeter = 1440f / 1.14f;
        const float Height = 810f;
        const float NarrowWidth = 594f;

        static readonly Color Ink = new Color32(240, 247, 255, 255);
        static readonly Color Muted = new Color32(160, 183, 218, 255);
        static readonly Color Aqua = new Color32(111, 240, 216, 255);
        static readonly Color Gold = new Color32(255, 200, 70, 255);
        static readonly Color Back = new Color32(20, 16, 48, 255);
        static readonly Color Header = new Color32(58, 36, 120, 255);
        static readonly Color ActiveHeader = new Color32(210, 62, 130, 255);
        static readonly Color PinDown = new Color32(52, 44, 92, 255);

        static Sprite disc;

        [Tooltip("Number shown on the screen.")]
        public int laneNumber = 1;
        [Tooltip("Center of the wide screen. Its blue arrow (Z) points into the screen.")]
        public Transform wideMount;
        [Tooltip("Center of the narrow screen.")]
        public Transform narrowMount;

        readonly Image[] frameHeaders = new Image[BowlingScore.FrameCount];
        readonly TextMeshProUGUI[][] rollMarks = new TextMeshProUGUI[BowlingScore.FrameCount][];
        readonly TextMeshProUGUI[] frameTotals = new TextMeshProUGUI[BowlingScore.FrameCount];
        readonly Image[] pinLights = new Image[10];
        TextMeshProUGUI status, controls, total, highScore;
        bool built;

        /// <summary>Center of the scorecard, for the close-up camera.</summary>
        public Transform Screen => wideMount;

        /// <summary>
        /// Redraws both screens. Standing says which pins are up after the last ball (null = all of them).
        /// Leave best and hint empty for lanes the player isn't bowling on.
        /// </summary>
        internal void Refresh(BowlingScore score, bool[] standing, int? best = null, string hint = "")
        {
            Build();
            for (int i = 0; i < BowlingScore.FrameCount; i++)
            {
                int frame = i + 1;
                frameHeaders[i].color = !score.IsComplete && score.Frame == frame ? ActiveHeader : Header;
                for (int box = 0; box < rollMarks[i].Length; box++)
                    rollMarks[i][box].text = score.RollMark(frame, box + 1);
                frameTotals[i].text = score.TotalThroughFrame(frame)?.ToString() ?? "";
            }

            status.text = score.IsComplete ? "FINAL SCORE" : $"FRAME {score.Frame}  ·  BALL {score.Ball}";
            controls.text = hint;
            total.text = score.Total.ToString();
            highScore.text = best.HasValue ? "HIGH SCORE  <color=#FFC846>" + best.Value + "</color>" : "";

            bool freshRack = standing == null || score.PinsStanding == pinLights.Length;
            for (int i = 0; i < pinLights.Length; i++)
                pinLights[i].color = freshRack || standing[i] ? Ink : PinDown;
        }

        void Build()
        {
            if (built) return;
            built = true;
            BuildScorecard(NewScreen(wideMount, "Scorecard", 1440f));
            BuildSummary(NewScreen(narrowMount, "Summary", NarrowWidth));
        }

        void BuildScorecard(RectTransform screen)
        {
            Fill(screen, "Top Bar", 0f, 0f, 1440f, 118f, Header);
            Fill(screen, "Top Line", 0f, 118f, 1440f, 8f, Gold);
            Label(screen, "Lane", "LANE " + laneNumber, 36f, 0f, 400f, 118f, 72f, Gold, TextAlignmentOptions.Left);
            highScore = Label(screen, "High Score", "", 640f, 0f, 764f, 118f, 48f, Ink, TextAlignmentOptions.Right);

            const float gridLeft = 20f, gridTop = 146f, gridHeight = 540f, line = 6f;
            Fill(screen, "Grid Lines", gridLeft, gridTop, 1400f, gridHeight, new Color32(120, 98, 190, 255));
            float x = gridLeft + line;
            for (int i = 0; i < BowlingScore.FrameCount; i++)
            {
                int boxes = i == BowlingScore.FrameCount - 1 ? 3 : 2;
                float width = boxes == 3 ? 193f : 133.4f;
                float inner = width - line;
                var column = Area(screen, $"Frame {i + 1}", x, gridTop + line, inner, gridHeight - 2f * line);
                frameHeaders[i] = Fill(column, "Frame Header", 0f, 0f, inner, 92f, Header);
                Label(column, "Number", (i + 1).ToString(), 0f, 0f, inner, 92f, 58f, Ink);

                rollMarks[i] = new TextMeshProUGUI[boxes];
                float boxWidth = width / boxes;
                for (int box = 0; box < boxes; box++)
                {
                    float left = box * boxWidth;
                    Fill(column, "Roll Cell", left, 96f, boxWidth - line, 176f, new Color32(36, 28, 78, 255));
                    rollMarks[i][box] = Label(column, $"Ball {box + 1}", "", left, 96f, boxWidth - line, 176f, 78f, Aqua);
                }

                Fill(column, "Total Cell", 0f, 276f, inner, 256f, new Color32(28, 22, 62, 255));
                frameTotals[i] = Label(column, "Running Total", "", 0f, 276f, inner, 256f, 70f, Ink);
                x += width;
            }

            status = Label(screen, "Game Status", "", 36f, 692f, 760f, 112f, 58f, Ink, TextAlignmentOptions.Left);
            controls = Label(screen, "Controls", "", 760f, 692f, 644f, 112f, 40f, Muted, TextAlignmentOptions.Right);
        }

        void BuildSummary(RectTransform screen)
        {
            Fill(screen, "Top Bar", 0f, 0f, NarrowWidth, 118f, ActiveHeader);
            Fill(screen, "Top Line", 0f, 118f, NarrowWidth, 8f, Gold);
            Label(screen, "Brand", "STRIKE ZONE", 0f, 0f, NarrowWidth, 118f, 66f, Ink);
            total = Label(screen, "Total", "", 0f, 130f, NarrowWidth, 300f, 250f, Gold);

            // Pins seen from above, head pin nearest the bowler.
            const float spacing = 118f, size = 74f;
            int pin = 0;
            for (int row = 0; row < 4; row++)
            for (int i = 0; i <= row; i++, pin++)
            {
                float left = NarrowWidth / 2f + (i - row / 2f) * spacing - size / 2f;
                pinLights[pin] = Fill(screen, "Pin " + (pin + 1), left, 712f - row * 88f, size, size, Ink);
                pinLights[pin].sprite = Disc();
            }
        }

        RectTransform NewScreen(Transform mount, string title, float width)
        {
            var display = new GameObject(title, typeof(RectTransform), typeof(Canvas));
            var screen = (RectTransform)display.transform;
            screen.SetParent(mount, false);
            screen.localScale = Vector3.one / UnitsPerMeter;
            screen.sizeDelta = new Vector2(width, Height);
            display.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            Fill(screen, "Background", 0f, 0f, width, Height, Back);
            return screen;
        }

        /// <summary>A soft-edged white circle.</summary>
        static Sprite Disc()
        {
            if (disc != null) return disc;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "Pin Light" };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float edge = size / 2f - 1f - new Vector2(x - (size - 1) / 2f, y - (size - 1) / 2f).magnitude;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(edge)));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            disc = Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f);
            return disc;
        }

        static RectTransform Area(RectTransform parent, string name, float left, float top, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(left, -top);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        static Image Fill(RectTransform parent, string name, float left, float top, float width, float height, Color color)
        {
            var image = Area(parent, name, left, top, width, height).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static TextMeshProUGUI Label(RectTransform parent, string name, string value, float left, float top,
            float width, float height, float fontSize, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var label = Area(parent, name, left, top, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            label.text = value;
            label.fontSize = fontSize;
            label.fontStyle = FontStyles.Bold;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            return label;
        }
    }
}
