using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace StrikeZone
{
    /// <summary>
    /// Runs the celebrations. It listens for BowlingGame.RollScored, picks a celebration to match
    /// (spare, strike, double, turkey, longer streaks, perfect game, gutter ball, new high score),
    /// holds the pinsetter while it plays, then lets the game carry on.
    ///
    /// Space or Enter skips a celebration once it has been on screen for a moment.
    /// Lives on the Bowling Lane object. What each celebration looks like is in CelebrationStyle.
    /// </summary>
    [RequireComponent(typeof(BowlingGame))]
    public class CelebrationDirector : MonoBehaviour
    {
        [Tooltip("Turn off to play without celebrations. Players choose Full / Short / Off in Settings.")]
        public bool celebrationsOn = true;
        [Tooltip("Seconds before Space or Enter can skip a celebration.")]
        public float skipAfter = 0.6f;

        const float ShortSeconds = 1.4f;

        /// <summary>True while a celebration is on screen.</summary>
        public bool Playing { get; private set; }

        BowlingGame game;
        BowlingLane lane;
        CelebrationOverlay overlay;
        DancingPins pins;
        Coroutine routine;

        void Awake()
        {
            game = GetComponent<BowlingGame>();
            lane = GetComponent<BowlingLane>();
        }

        void OnEnable()
        {
            game.RollScored += OnRollScored;
            game.GameRestarted += Stop;
        }

        void OnDisable()
        {
            game.RollScored -= OnRollScored;
            game.GameRestarted -= Stop;
            Stop();
        }

        void OnDestroy()
        {
            if (overlay != null) Destroy(overlay.gameObject);
            if (pins != null) Destroy(pins.gameObject);
        }

        void OnRollScored(RollOutcome roll)
        {
            if (!celebrationsOn || GameSettings.Celebrations == CelebrationMode.Off) return;

            var queue = new List<CelebrationStyle>();
            if (CelebrationStyle.ForRoll(roll, out var style)) queue.Add(style);
            // A new high score gets its own celebration after the roll's one. A perfect game already says it all.
            if (roll.gameOver && roll.newHighScore && !roll.perfectGame) queue.Add(CelebrationStyle.HighScore(roll.total));
            if (queue.Count == 0) return;

            // Short: the same celebration, cut off early.
            if (GameSettings.Celebrations == CelebrationMode.Short)
            {
                for (int i = 0; i < queue.Count; i++)
                {
                    var brief = queue[i];
                    brief.seconds = Mathf.Min(brief.seconds, ShortSeconds);
                    queue[i] = brief;
                }
            }

            // Keep the fallen pins where they are until the party is over.
            float total = 0f;
            foreach (var item in queue) total += item.seconds;
            if (!roll.gameOver) game.HoldPinsetter(total);

            Stop();
            routine = StartCoroutine(Run(queue));
        }

        IEnumerator Run(List<CelebrationStyle> queue)
        {
            // Built the first time they're needed, so a game with no strikes never pays for them.
            if (overlay == null) overlay = CelebrationOverlay.Create();
            if (pins == null) pins = DancingPins.Create(lane);

            Playing = true;
            foreach (var style in queue)
            {
                overlay.Play(style);
                pins.Begin(style.dancers, style.seconds);

                for (float elapsed = 0f; elapsed < style.seconds; elapsed += Time.deltaTime)
                {
                    overlay.Tick(elapsed, Time.deltaTime);
                    pins.Tick(elapsed);
                    if (elapsed > skipAfter && SkipPressed())
                    {
                        game.ReleasePinsetter();
                        Finish();
                        yield break;
                    }
                    yield return null;
                }
            }
            Finish();
        }

        static bool SkipPressed()
        {
            var keyboard = Keyboard.current;
            return !MenuPanel.Busy && keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame);
        }

        void Finish()
        {
            routine = null;
            Playing = false;
            if (overlay != null) overlay.Hide();
            if (pins != null) pins.Hide();
        }

        /// <summary>Ends whatever is playing right now.</summary>
        public void Stop()
        {
            if (routine != null) StopCoroutine(routine);
            Finish();
        }

        // ---------- Self-install ----------
        // The scene builder adds this component. These lines cover a scene that was saved before it did,
        // so celebrations work without rebuilding the scene.

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Install();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Install();

        static void Install()
        {
            var found = FindAnyObjectByType<BowlingGame>();
            if (found != null && found.GetComponent<CelebrationDirector>() == null)
                found.gameObject.AddComponent<CelebrationDirector>();
        }
    }
}
