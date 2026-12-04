using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StrikeZone
{
    internal sealed class BowlingScorebug
    {
        public static readonly Vector2 CabinetSize = new(1.52f, 0.68f);

        static readonly Color Ink = new Color32(240, 247, 255, 255);
        static readonly Color Muted = new Color32(160, 183, 218, 255);
        static readonly Color Aqua = new Color32(111, 240, 216, 255);
        static readonly Color Header = new Color32(34, 52, 83, 255);
        static readonly Color ActiveHeader = new Color32(39, 107, 110, 255);

        readonly Image[] frameHeaders = new Image[BowlingScore.FrameCount];
        readonly TextMeshProUGUI[][] rollMarks = new TextMeshProUGUI[BowlingScore.FrameCount][];
        readonly TextMeshProUGUI[] frameTotals = new TextMeshProUGUI[BowlingScore.FrameCount];
        readonly TextMeshProUGUI status;
        readonly TextMeshProUGUI controls;
        readonly TextMeshProUGUI currentScore;
        readonly TextMeshProUGUI highScore;

        public Transform Screen { get; }

        public BowlingScorebug(Transform lane, Vector3 position, Material cabinetMaterial)
        {
            var tv = new GameObject("Score TV").transform;
            tv.SetParent(lane, false);
            tv.localPosition = position;

            AddCabinetPart(tv, "Cabinet", new Vector3(0f, -0.018f, 0.058f),
                new Vector3(CabinetSize.x, CabinetSize.y, 0.112f), cabinetMaterial);
            AddCabinetPart(tv, "Mount", new Vector3(0f, -0.86f, 0.10f),
                new Vector3(0.095f, 1.10f, 0.10f), cabinetMaterial);
            AddCabinetPart(tv, "Base", new Vector3(0f, -1.43f, 0.10f),
                new Vector3(0.45f, 0.045f, 0.28f), cabinetMaterial);

            var display = new GameObject("Scorecard", typeof(RectTransform), typeof(Canvas));
            var screen = (RectTransform)display.transform;
            screen.SetParent(tv, false);
            screen.localScale = Vector3.one * 0.001f;
            screen.sizeDelta = new Vector2(1440f, 600f);
            display.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            Screen = screen;

            Fill(screen, "Bezel Rim", -40f, -22f, 1520f, 680f, new Color32(69, 76, 88, 255));
            Fill(screen, "Bezel Face", -36f, -18f, 1512f, 672f, new Color32(36, 40, 48, 255));
            Fill(screen, "Power Light", 1404f, 622f, 12f, 7f, Aqua);
            Fill(screen, "Screen Background", 0f, 0f, 1440f, 600f, new Color32(13, 23, 43, 255));
            Fill(screen, "Top Stripe", 0f, 0f, 1440f, 7f, Aqua);
            Label(screen, "Title", "STRIKE ZONE", 36f, 22f, 850f, 84f, 64f, Ink, TextAlignmentOptions.Left);
            Label(screen, "High Score Label", "HIGH SCORE", 1050f, 37f, 192f, 52f, 26f, Muted);
            highScore = Label(screen, "High Score", "", 1242f, 22f, 164f, 84f, 53f, Aqua);

            const float gridLeft = 34f;
            const float gridTop = 142f;
            const float gridWidth = 1372f;
            const float gridHeight = 350f;
            Fill(screen, "Grid Lines", gridLeft, gridTop, gridWidth, gridHeight, new Color32(95, 119, 156, 255));

            const float line = 4f;
            float x = gridLeft + line;
            for (int i = 0; i < BowlingScore.FrameCount; i++)
            {
                int boxes = i == BowlingScore.FrameCount - 1 ? 3 : 2;
                float width = boxes == 3 ? 166f : 116f;
                float innerWidth = width - line;
                var column = Area(screen, $"Frame {i + 1}", x, gridTop + line, innerWidth, gridHeight - 2f * line);
                frameHeaders[i] = Fill(column, "Frame Header", 0f, 0f, innerWidth, 62f, Header);
                Label(column, "Number", (i + 1).ToString(), 0f, 0f, innerWidth, 62f, 37f, Ink);

                rollMarks[i] = new TextMeshProUGUI[boxes];
                float boxWidth = width / boxes;
                for (int box = 0; box < boxes; box++)
                {
                    float left = box * boxWidth;
                    Fill(column, "Roll Cell", left, 66f, boxWidth - line, 89f, new Color32(24, 40, 67, 255));
                    rollMarks[i][box] = Label(column, $"Ball {box + 1}", "", left, 66f, boxWidth - line, 89f, 40f, Aqua);
                }

                Fill(column, "Total Cell", 0f, 159f, innerWidth, 183f, new Color32(19, 31, 55, 255));
                frameTotals[i] = Label(column, "Running Total", "", 0f, 159f, innerWidth, 183f, 52f, Ink);
                x += width;
            }

            float totalWidth = gridLeft + gridWidth - x - line;
            Fill(screen, "Current Score Column", x, gridTop + line, totalWidth, gridHeight - 2f * line, Header);
            Label(screen, "Current Score Label", "TOTAL", x, gridTop + line, totalWidth, 62f, 31f, Aqua);
            currentScore = Label(screen, "Current Score", "", x, gridTop + 68f, totalWidth, 278f, 65f, Ink);

            status = Label(screen, "Game Status", "", 36f, 510f, 735f, 64f, 33f, Ink, TextAlignmentOptions.Left);
            controls = Label(screen, "Controls", "", 775f, 510f, 629f, 64f, 29f, Muted, TextAlignmentOptions.Right);
        }

        public void Refresh(BowlingScore score, int best, bool inspecting)
        {
            for (int i = 0; i < BowlingScore.FrameCount; i++)
            {
                int frame = i + 1;
                frameHeaders[i].color = !score.IsComplete && score.Frame == frame ? ActiveHeader : Header;
                for (int box = 0; box < rollMarks[i].Length; box++)
                    rollMarks[i][box].text = score.RollMark(frame, box + 1);

                frameTotals[i].text = score.TotalThroughFrame(frame)?.ToString() ?? "";
            }

            status.text = score.IsComplete ? "GAME OVER" : $"FRAME {score.Frame} / 10   ·   BALL {score.Ball}";
            string inspectControl = inspecting ? "I  RETURN TO LANE" : "I  INSPECT SCREEN";
            controls.text = score.IsComplete ? $"R  PLAY AGAIN     {inspectControl}" : inspectControl;
            currentScore.SetText("{0}", score.Total);
            highScore.SetText("{0}", best);
        }

        static void AddCabinetPart(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            var collider = part.GetComponent<Collider>();
            collider.enabled = false;
            Object.Destroy(collider);
            if (material != null) part.GetComponent<MeshRenderer>().sharedMaterial = material;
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
