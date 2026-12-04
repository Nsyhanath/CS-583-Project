using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StrikeZone
{
    [RequireComponent(typeof(BowlingLane))]
    [DefaultExecutionOrder(-20)]
    public sealed class BowlingGame : MonoBehaviour
    {
        const string HighScoreKey = "StrikeZone.BowlingHighScore";

        public Canvas hud;
        public Vector3 scoreboardPosition = new(1.14f, 1.34f, 2.75f);
        public Material scoreboardCabinet;
        [Min(0f)] public float pinsetterDelay = 1.5f;

        internal Transform ScoreScreen => scorebug?.Screen;

        BowlingLane lane;
        BowlingScore score;
        BowlingScorebug scorebug;
        TextMeshProUGUI inspectHint;
        int highScore;

        void Awake() => lane = GetComponent<BowlingLane>();
        void OnEnable() => lane.ThrowResolved += OnThrowResolved;
        void OnDisable() => lane.ThrowResolved -= OnThrowResolved;

        void Start()
        {
            score = new BowlingScore();
            highScore = PlayerPrefs.GetInt(HighScoreKey, 0);
            scorebug = new BowlingScorebug(transform, scoreboardPosition, scoreboardCabinet);
            if (hud != null) inspectHint = CreateInspectHint(hud.transform);
            RefreshScorebug();
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.iKey.wasPressedThisFrame) SetInspecting(!lane.IsInspectingScoreboard);
            if (!score.IsComplete || !keyboard.rKey.wasPressedThisFrame) return;

            score = new BowlingScore();
            lane.RestartGame();
            SetInspecting(false);
        }

        void SetInspecting(bool inspecting)
        {
            if (inspecting) lane.Steer(0f);
            lane.IsInspectingScoreboard = inspecting;
            if (hud != null) hud.enabled = !inspecting;
            RefreshScorebug();
        }

        void OnThrowResolved(ThrowResult result)
        {
            bool rackAll = score.RecordRoll(result.knockedThisThrow);
            if (score.IsComplete)
            {
                lane.FinishGame();
                if (score.Total > highScore)
                {
                    highScore = score.Total;
                    PlayerPrefs.SetInt(HighScoreKey, highScore);
                    PlayerPrefs.Save();
                }
            }
            else
            {
                // Keep the leave from the scored result even if a pin moves during the pinsetter delay.
                var leave = rackAll ? null : lane.pinSetter.CaptureLeave(result.standingMask);
                StartCoroutine(PrepareNextBall(leave));
            }

            RefreshScorebug();
        }

        IEnumerator PrepareNextBall(Vector3?[] leave)
        {
            yield return new WaitForSeconds(pinsetterDelay);
            if (leave == null) lane.RackAll();
            else lane.ClearFallen(leave);
        }

        void RefreshScorebug()
        {
            scorebug?.Refresh(score, highScore, lane.IsInspectingScoreboard);
            if (inspectHint != null)
            {
                inspectHint.text = score.IsComplete
                    ? "GAME OVER   ·   I  INSPECT SCREEN   ·   R  PLAY AGAIN"
                    : "I  INSPECT SCREEN";
            }
        }

        static TextMeshProUGUI CreateInspectHint(Transform parent)
        {
            var hint = new GameObject("Inspect Score TV", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            var rect = hint.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.right;
            rect.anchoredPosition = new Vector2(-40f, 40f);
            rect.sizeDelta = new Vector2(800f, 40f);
            hint.fontSize = 26f;
            hint.alignment = TextAlignmentOptions.BottomRight;
            hint.color = new Color32(255, 246, 230, 220);
            hint.raycastTarget = false;
            return hint;
        }
    }
}
