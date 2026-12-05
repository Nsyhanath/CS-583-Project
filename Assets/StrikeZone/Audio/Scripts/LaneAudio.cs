using System.Collections;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Turns what happens on the lane into sound: the release, the rolling rumble, gutters, the pins (via PinAudio),
    /// the pinsetter, the placement lock, and a stinger for strikes, spares and the end of the game.
    /// Lives on the Bowling Lane object. It only listens to the lane and game; it changes nothing about them.
    /// </summary>
    [RequireComponent(typeof(BowlingLane))]
    public class LaneAudio : MonoBehaviour
    {
        [Tooltip("Ball speed (m/s) at which the rolling rumble is at full volume.")]
        public float fullRumbleSpeed = 8f;

        BowlingLane lane;
        BowlingGame game;
        PlacementMeter placement;
        AudioSource rumble;
        LaneState lastState;
        bool wasLocked;

        void Awake()
        {
            lane = GetComponent<BowlingLane>();
            game = GetComponent<BowlingGame>();

            rumble = gameObject.AddComponent<AudioSource>();
            rumble.playOnAwake = false;
            rumble.loop = true;
            rumble.spatialBlend = 0f;
            rumble.volume = 0f;
        }

        void OnEnable()
        {
            lane.BallReleased += OnReleased;
            lane.BallEnteredGutter += OnGutter;
            lane.BallHitPins += OnHitPins;
            if (game != null) game.RollScored += OnRollScored;
        }

        void OnDisable()
        {
            lane.BallReleased -= OnReleased;
            lane.BallEnteredGutter -= OnGutter;
            lane.BallHitPins -= OnHitPins;
            if (game != null) game.RollScored -= OnRollScored;
        }

        void Start()
        {
            placement = FindAnyObjectByType<PlacementMeter>();
            lastState = lane.State;
            wasLocked = placement != null && placement.Locked;

            // Each pin makes its own sounds from its own collisions (see PinAudio), so a crash is built
            // from what actually happens on the deck instead of one canned recording.
            foreach (var pin in lane.pinSetter.Pins)
                if (pin.GetComponent<PinAudio>() == null) pin.gameObject.AddComponent<PinAudio>();
            PlaceholderSounds.Warm();

            var library = AudioManager.Instance != null ? AudioManager.Instance.Library : null;
            rumble.clip = library != null && library.ballRollLoop != null ? library.ballRollLoop : PlaceholderSounds.RollLoop();
        }

        void OnReleased() => AudioManager.Play(Sfx.BallRelease);

        void OnGutter() => AudioManager.Play(Sfx.Gutter);

        /// <summary>
        /// One heavy crash as the ball reaches the pins, under the pin-by-pin sounds from PinAudio.
        /// A faster ball hits harder. Recording only: with no clip in the slot, nothing plays.
        /// </summary>
        void OnHitPins()
        {
            if (!AudioManager.HasClips(Sfx.PinImpact)) return;
            float speed = lane.ball.Body.linearVelocity.magnitude;
            AudioManager.Play(Sfx.PinImpact, Mathf.Lerp(0.45f, 1f, Mathf.InverseLerp(3f, 9f, speed)));
        }

        void OnRollScored(RollOutcome outcome)
        {
            if (outcome.kind == RollKind.Strike) Stinger(Sfx.Strike, 1.5f);
            else if (outcome.kind == RollKind.Spare) Stinger(Sfx.Spare, 0.9f);
            else if (outcome.kind == RollKind.Gutter) Stinger(Sfx.GutterBall, 1f);

            // The crowd joins the celebration: a cheer for a strike, a bigger one for a streak, applause for a spare.
            if (outcome.kind == RollKind.Strike)
            {
                AudioManager.Play(Sfx.Cheer);
                if (outcome.strikeStreak >= 3 || outcome.perfectGame) AudioManager.Play(Sfx.CheerBig);
            }
            else if (outcome.kind == RollKind.Spare) AudioManager.Play(Sfx.Applause);

            if (outcome.gameOver) StartCoroutine(EndOfGame(outcome));
        }

        static void Stinger(Sfx sound, float seconds)
        {
            AudioManager.DuckMusic(seconds);
            AudioManager.Play(sound);
        }

        IEnumerator EndOfGame(RollOutcome outcome)
        {
            // Let the strike or spare stinger finish first.
            yield return new WaitForSeconds(outcome.kind == RollKind.Open ? 0.6f : 1.8f);
            Stinger(outcome.newHighScore ? Sfx.HighScore : Sfx.GameOver, 2.2f);
            if (outcome.newHighScore) AudioManager.Play(Sfx.CheerBig);
        }

        void Update()
        {
            // Pinsetter: the lane just became ready again after a throw (or a new game).
            if (lane.State == LaneState.Ready && lastState != LaneState.Ready) AudioManager.Play(Sfx.Pinsetter);
            lastState = lane.State;

            // Placement meter: the player just locked the ball's position.
            bool locked = placement != null && placement.Locked;
            if (locked && !wasLocked) AudioManager.Play(Sfx.MeterLock);
            wasLocked = locked;

            UpdateRumble();
        }

        void UpdateRumble()
        {
            var ball = lane.ball;
            bool rolling = lane.State == LaneState.Rolling && ball.Rolling && !ball.InPit && ball.transform.position.y > -0.05f;
            float speed = rolling ? ball.Body.linearVelocity.magnitude : 0f;

            var library = AudioManager.Instance != null ? AudioManager.Instance.Library : null;
            float level = (library != null ? library.ballRollVolume : 0.55f) * AudioManager.SfxVolume;
            float target = Mathf.InverseLerp(0.3f, fullRumbleSpeed, speed) * level;
            if (ball.InGutter) target *= 0.6f; // duller in the channel

            rumble.volume = Mathf.MoveTowards(rumble.volume, target, Time.deltaTime * 4f);
            rumble.pitch = Mathf.Lerp(0.7f, 1.3f, Mathf.InverseLerp(0f, 9f, speed));

            if (rumble.volume > 0.001f && !rumble.isPlaying) rumble.Play();
            else if (rumble.volume <= 0.001f && rumble.isPlaying) rumble.Stop();
        }
    }
}
