using System;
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

        /// <summary>
        /// Fired once per roll, after it is scored. Says whether it was a strike, spare, gutter or open roll,
        /// the strike streak, and whether the game just ended. Sound, camera and celebrations hook in here.
        /// </summary>
        public event Action<RollOutcome> RollScored;

        /// <summary>Fired when the player starts a new game after game over.</summary>
        public event Action GameRestarted;

        /// <summary>True while the pinsetter is being held back for a celebration.</summary>
        public bool PinsetterHeld => Time.time < pinsetterHoldUntil;

        BowlingLane lane;
        BowlingScore score;
        BowlingScorebug scorebug;
        TextMeshProUGUI inspectHint;
        int highScore;
        int strikeStreak;
        float pinsetterHoldUntil;

        /// <summary>
        /// Keeps the pins and ball where they are for at least this many seconds from now, so a celebration
        /// can play before the next rack. Call it from a RollScored handler. The longest request wins.
        /// </summary>
        public void HoldPinsetter(float seconds)
        {
            pinsetterHoldUntil = Mathf.Max(pinsetterHoldUntil, Time.time + seconds);
        }

        /// <summary>Ends a hold early, for example when the player skips a celebration.</summary>
        public void ReleasePinsetter() => pinsetterHoldUntil = 0f;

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
            strikeStreak = 0;
            pinsetterHoldUntil = 0f;
            lane.RestartGame();
            SetInspecting(false);
            GameRestarted?.Invoke();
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
            // Read these before the roll is recorded: recording moves the score on to the next ball.
            int frame = score.Frame;
            int ball = score.Ball;
            int standingBefore = score.PinsStanding;
            int pins = result.knockedThisThrow;

            RollKind kind = RollKind.Open;
            if (pins == standingBefore) kind = standingBefore == 10 ? RollKind.Strike : RollKind.Spare;
            else if (pins == 0 && result.gutter) kind = RollKind.Gutter;
            strikeStreak = kind == RollKind.Strike ? strikeStreak + 1 : 0;

            bool newHighScore = false;
            bool rackAll = score.RecordRoll(pins);
            if (score.IsComplete)
            {
                lane.FinishGame();
                if (score.Total > highScore)
                {
                    newHighScore = true;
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

            RollScored?.Invoke(new RollOutcome
            {
                kind = kind,
                pins = pins,
                frame = frame,
                ball = ball,
                strikeStreak = strikeStreak,
                total = score.Total,
                gameOver = score.IsComplete,
                newHighScore = newHighScore,
                perfectGame = score.IsComplete && score.Total == 300,
                throwResult = result,
            });
        }

        IEnumerator PrepareNextBall(Vector3?[] leave)
        {
            yield return new WaitForSeconds(pinsetterDelay);
            // A celebration can ask for more time with HoldPinsetter().
            while (PinsetterHeld) yield return null;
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
