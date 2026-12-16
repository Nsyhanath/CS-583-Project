using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StrikeZone
{
    /// <summary>
    /// Walks a new player through their first two throws on the real lane. A card at the side of the screen
    /// says what to do, and a gold frame pulses around the part of the screen it is talking about.
    /// Each step waits for the player to actually do the thing, so nothing here takes the controls away.
    ///
    /// HowToPlay adds this to the Bowling Lane object when a practice game starts.
    /// To change the lesson, edit the steps in Run().
    /// </summary>
    public sealed class PracticeGuide : MonoBehaviour
    {
        const int Steps = 6;

        BowlingGame game;
        BowlingLane lane;
        PlacementMeter placement;
        PowerMeter power;
        CelebrationDirector celebrations;

        Canvas canvas;
        GameObject card;
        TextMeshProUGUI stepText, headingText, bodyText;
        RectTransform frame;
        CanvasGroup frameGroup;
        Func<Rect?> target;

        int rolls;
        RollOutcome lastRoll;

        void Start()
        {
            game = GetComponent<BowlingGame>();
            lane = GetComponent<BowlingLane>();
            celebrations = GetComponent<CelebrationDirector>();
            placement = FindAnyObjectByType<PlacementMeter>();
            power = FindAnyObjectByType<PowerMeter>();
            if (placement == null || power == null)
            {
                Debug.LogWarning("Strike Zone: the practice guide needs the placement and power meters in the scene.");
                enabled = false;
                return;
            }

            Build();
            game.RollScored += OnRollScored;
            StartCoroutine(Run());
        }

        void OnDestroy()
        {
            if (game != null) game.RollScored -= OnRollScored;
            if (canvas != null) Destroy(canvas.gameObject);
        }

        void OnRollScored(RollOutcome roll)
        {
            rolls++;
            lastRoll = roll;
        }

        // ---------- The lesson ----------

        IEnumerator Run()
        {
            Show(1, "AIM",
                "The white marker slides across the bar, and the ball slides along the line with it.\n\n" +
                "Press <color=#FFC846>SPACE</color> to lock the ball where you want it. Green is the middle of the lane.",
                () => ScreenRect(placement.bar));
            yield return new WaitUntil(() => placement.Locked);

            Show(2, "SET YOUR SHOT",
                "Pick your arrow, rotation and tilt with the <color=#FFC846>ARROW KEYS</color>.\n\n" +
                "Press <color=#FFC846>SPACE</color> to start the power bar.",
                () => ScreenRect(power.Shot.Panel));
            yield return new WaitUntil(() => power.Charging || lane.State != LaneState.Ready);

            Show(3, "POWER",
                "The power bar fills and empties.\n\n" +
                "Press <color=#FFC846>SPACE</color> to throw. The fuller the bar, the faster the ball.",
                () => ScreenRect((RectTransform)power.fill.parent));
            yield return new WaitUntil(() => lane.State != LaneState.Ready);

            Show(4, "STEER",
                "The ball is away!\n\nHold <color=#FFC846>A</color> or <color=#FFC846>D</color> to nudge it left or right while it rolls.",
                null);
            yield return new WaitUntil(() => rolls >= 1);

            string result = lastRoll.kind == RollKind.Strike ? "A strike: all ten with one ball!"
                : lastRoll.kind == RollKind.Gutter ? "Into the gutter. It happens to everyone."
                : lastRoll.pins + (lastRoll.pins == 1 ? " pin down." : " pins down.");
            Show(5, "SCORE",
                result + " Your score is on the TV over your lane. Press <color=#FFC846>I</color> for a closer look.\n\n" +
                "All ten with the first ball is a <color=#FFC846>STRIKE</color>. Clearing the rest with the second is a <color=#FFC846>SPARE</color>. Both earn bonus pins from your next throws.",
                TvRect);
            yield return new WaitForSeconds(4f);
            yield return new WaitUntil(() => lane.State == LaneState.Ready && !Celebrating);

            Show(6, "MORE CONTROLS",
                "Try these before your next throw:\n\n" +
                "<color=#FFC846>1  2  3</color>   Lighter or heavier ball\n" +
                "<color=#FFC846>V</color>   Change camera\n\n" +
                "Then aim and throw again.",
                null);
            yield return new WaitUntil(() => rolls >= 2);

            card.SetActive(false);
            target = null;
            yield return new WaitForSeconds(2f);
            yield return new WaitUntil(() => !Celebrating && !MenuPanel.Busy);
            Finished();
        }

        bool Celebrating => celebrations != null && celebrations.Playing;

        void Finished()
        {
            MenuPanel.Open("YOU'RE READY", new Vector2(720f, 560f), panel =>
            {
                var column = panel.Column();
                var note = panel.Label(column, "That's everything. Practice scores are never saved.", 24f, 48f);
                note.alignment = TextAlignmentOptions.Center;
                note.color = MenuPanel.Muted;
                panel.Button(column, "PLAY A REAL GAME", () =>
                {
                    panel.Close();
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                });
                panel.Button(column, "KEEP PRACTISING", panel.Close);
                panel.Button(column, "BACK TO TITLE", () =>
                {
                    var back = FindAnyObjectByType<ReturnToTitle>();
                    panel.Close();
                    SceneManager.LoadScene(back != null ? back.titleScene : "TitleScreen");
                });
            });
        }

        void Show(int step, string heading, string body, Func<Rect?> pointAt)
        {
            stepText.text = "PRACTICE   ·   STEP " + step + " OF " + Steps;
            headingText.text = heading;
            bodyText.text = body;
            target = pointAt;
            AudioManager.Play(Sfx.UiSelect);
        }

        // ---------- Pointing at things ----------

        void Update()
        {
            // Out of the way while the player studies the scoreboard up close.
            canvas.enabled = !lane.IsInspectingScoreboard;

            Rect? area = target?.Invoke();
            frame.gameObject.SetActive(area.HasValue);
            if (!area.HasValue) return;

            const float padding = 14f;
            float scale = canvas.scaleFactor;
            frame.anchoredPosition = (area.Value.min - Vector2.one * padding) / scale;
            frame.sizeDelta = (area.Value.size + Vector2.one * padding * 2f) / scale;
            frameGroup.alpha = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 5f);
        }

        /// <summary>Where a piece of the HUD is on screen, in pixels.</summary>
        static Rect? ScreenRect(RectTransform rect)
        {
            if (rect == null) return null;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners); // the HUD canvas is an overlay, so these are already pixels
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        /// <summary>Where the scorecard TV is on screen, or nothing if this camera can't see it.</summary>
        Rect? TvRect()
        {
            var view = Camera.main;
            if (view == null || game.scoreTv == null) return null;

            Vector2 half = ScoreTv.WideSize * 0.5f;
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            for (int i = 0; i < 4; i++)
            {
                var corner = new Vector3(i % 2 == 0 ? -half.x : half.x, i < 2 ? -half.y : half.y, 0f);
                Vector3 point = view.WorldToScreenPoint(game.scoreTv.Screen.TransformPoint(corner));
                if (point.z <= 0f) return null;
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            var area = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return area.Overlaps(new Rect(0f, 0f, Screen.width, Screen.height)) ? area : null;
        }

        // ---------- Drawing ----------

        void Build()
        {
            var root = new GameObject("Practice Guide", typeof(RectTransform));
            canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150; // over the HUD, under any MenuPanel window
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // The pulsing frame: four thin gold bars around whatever is being pointed at.
            frame = (RectTransform)new GameObject("Pointer", typeof(RectTransform)).transform;
            frame.SetParent(root.transform, false);
            frame.anchorMin = frame.anchorMax = frame.pivot = Vector2.zero;
            frameGroup = frame.gameObject.AddComponent<CanvasGroup>();
            frameGroup.blocksRaycasts = false;
            const float thick = 5f;
            Edge("Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, thick));
            Edge("Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, thick));
            Edge("Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(thick, 0f));
            Edge("Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(thick, 0f));

            // The card, on the right where it doesn't cover the lane.
            var border = MenuPanel.Box("Card", root.transform, MenuPanel.BorderColor, true);
            card = border.gameObject;
            border.rectTransform.pivot = new Vector2(1f, 0.5f);
            MenuPanel.Anchor(border.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, 40f), new Vector2(560f, 400f));
            var inside = MenuPanel.Box("Inside", card.transform, MenuPanel.WindowColor, true);
            MenuPanel.Stretch(inside.rectTransform, 4f);

            stepText = MenuPanel.Text("Step", inside.transform, "", 20f, MenuPanel.Muted, TextAlignmentOptions.TopLeft);
            MenuPanel.Anchor(stepText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -40f), new Vector2(-56f, 30f));
            stepText.characterSpacing = 4f;
            headingText = MenuPanel.Text("Heading", inside.transform, "", 44f, MenuPanel.Gold, TextAlignmentOptions.TopLeft);
            MenuPanel.Anchor(headingText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -88f), new Vector2(-56f, 56f));
            bodyText = MenuPanel.Text("Body", inside.transform, "", 25f, MenuPanel.Ink, TextAlignmentOptions.TopLeft);
            bodyText.fontStyle = FontStyles.Normal;
            bodyText.textWrappingMode = TextWrappingModes.Normal;
            bodyText.rectTransform.anchorMin = Vector2.zero;
            bodyText.rectTransform.anchorMax = Vector2.one;
            bodyText.rectTransform.offsetMin = new Vector2(28f, 24f);
            bodyText.rectTransform.offsetMax = new Vector2(-28f, -128f);

            var tag = MenuPanel.Text("Practice Tag", root.transform, "PRACTICE GAME   ·   SCORES ARE NOT SAVED", 22f, MenuPanel.Gold, TextAlignmentOptions.Left);
            // Top left, under the TVs, clear of both meters.
            tag.rectTransform.pivot = new Vector2(0f, 1f);
            MenuPanel.Anchor(tag.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -250f), new Vector2(700f, 30f));
        }

        void Edge(string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
        {
            var edge = MenuPanel.Box(name, frame, MenuPanel.Gold);
            edge.raycastTarget = false;
            MenuPanel.Anchor(edge.rectTransform, anchorMin, anchorMax, Vector2.zero, size);
        }
    }
}
