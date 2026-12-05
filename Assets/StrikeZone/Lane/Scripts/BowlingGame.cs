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
        public Canvas hud;
        [Tooltip("The TVs over this lane.")]
        public ScoreTv scoreTv;
        [Min(0f)] public float pinsetterDelay = 1.5f;

        internal Transform ScoreScreen => scoreTv != null ? scoreTv.Screen : null;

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
        bool[] standing;
        TextMeshProUGUI inspectHint;
        int highScore;
        int strikeStreak;
        int strikes, spares;
        int gameNumber;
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

        /// <summary>Forgets every saved score, on disk and on the TVs. Settings › Saved data uses this.</summary>
        public static void ClearHighScore()
        {
            HighScores.Clear();
            var game = FindAnyObjectByType<BowlingGame>();
            if (game == null) return;
            game.highScore = 0;
            game.RefreshScorebug();
        }

        void Awake() => lane = GetComponent<BowlingLane>();
        void OnEnable() => lane.ThrowResolved += OnThrowResolved;
        void OnDisable() => lane.ThrowResolved -= OnThrowResolved;

        void Start()
        {
            score = new BowlingScore();
            highScore = HighScores.Best;
            if (hud != null) inspectHint = CreateInspectHint(hud.transform);
            RefreshScorebug();
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || MenuPanel.Busy) return;
            if (keyboard.iKey.wasPressedThisFrame) SetInspecting(!lane.IsInspectingScoreboard);
            if (!score.IsComplete || !keyboard.rKey.wasPressedThisFrame) return;

            score = new BowlingScore();
            strikeStreak = 0;
            strikes = spares = 0;
            gameNumber++;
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
            if (kind == RollKind.Strike) strikes++;
            if (kind == RollKind.Spare) spares++;

            standing = result.standingMask;
            bool newHighScore = false;
            bool rackAll = score.RecordRoll(pins);
            if (score.IsComplete)
            {
                lane.FinishGame();
                // A practice game (How to Play) never reaches the table.
                newHighScore = !HowToPlay.Practice && score.Total > highScore;
                // Saved straight away under the last name used, so it is kept even if the player quits now.
                var entry = HowToPlay.Practice ? null : HighScores.Add(score.Total, strikes, spares);
                highScore = HighScores.Best;
                if (entry != null) StartCoroutine(AskForName(entry));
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

        /// <summary>Once the celebrations are over, asks whose score this is and shows the table.</summary>
        IEnumerator AskForName(HighScoreEntry entry)
        {
            int game = gameNumber;
            var celebrations = GetComponent<CelebrationDirector>();
            yield return new WaitForSeconds(1.5f);
            while ((celebrations != null && celebrations.Playing) || MenuPanel.Busy) yield return null;
            if (game == gameNumber) HighScoresMenu.AskName(entry);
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
            if (scoreTv != null)
            {
                string hint = lane.IsInspectingScoreboard ? "I  RETURN TO LANE" : "";
                if (score.IsComplete) hint = "R  PLAY AGAIN     " + hint;
                scoreTv.Refresh(score, standing, highScore, hint);
            }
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
