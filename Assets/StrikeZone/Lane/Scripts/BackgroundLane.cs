using System.Collections;
using TMPro;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// A neighbouring lane with somebody else's game going on: a ball rolls down, pins fall, the pinsetter
    /// clears and re-racks, and a sign over the pins keeps a real ten-pin score.
    ///
    /// It is all animation. There are no rigidbodies or colliders, so nothing here can touch the player's lane,
    /// knock the player's pins, or change the player's score. Each lane gets its own bowler: how well they aim,
    /// how hard they throw and how long they take between balls are picked at random when the scene starts.
    ///
    /// The scene builder creates these (BowlingAlleySetup.Background.cs).
    /// </summary>
    public class BackgroundLane : MonoBehaviour
    {
        const float PinKnockReach = 0.34f; // how far to the side of the ball's path a pin can still be taken out

        [Header("Links (set by the scene builder)")]
        public LaneConfig config;
        [Tooltip("Center of this lane, in meters from the player's lane.")]
        public float laneX;
        public int laneNumber = 1;
        public Transform ball;
        public Renderer ballRenderer;
        [Tooltip("The bowler picks one of these ball colors for each game.")]
        public Material[] ballMaterials;
        [Tooltip("Pin 1 to pin 10, in order.")]
        public Transform[] pins;
        public TextMeshPro scoreSign;

        [Header("Bowler")]
        [Tooltip("0 = sprays the ball everywhere, 1 = hits the pocket almost every time. -1 = pick at random.")]
        [Range(-1f, 1f)] public float skill = -1f;
        [Tooltip("Shortest and longest pause before each throw, in seconds.")]
        public Vector2 thinkSeconds = new Vector2(2.5f, 7f);
        [Tooltip("Slowest and fastest throw, m/s.")]
        public Vector2 throwSpeed = new Vector2(5.5f, 8.5f);

        [Header("Sound")]
        [Tooltip("How loud this lane's pin crash is. Keep it low: it's background.")]
        [Range(0f, 1f)] public float crashVolume = 0.5f;

        Vector3[] homes;
        bool[] standing;
        BowlingScore score;

        void Awake()
        {
            homes = new Vector3[pins.Length];
            standing = new bool[pins.Length];
            for (int i = 0; i < pins.Length; i++) homes[i] = pins[i].position;
            if (skill < 0f) skill = Random.Range(0.25f, 0.9f);
        }

        void OnEnable() => StartCoroutine(PlayForever());

        IEnumerator PlayForever()
        {
            ball.gameObject.SetActive(false);
            RackAll(false);
            score = new BowlingScore();
            RefreshSign();
            // Lanes start out of step with each other, and partway through a game.
            for (int i = Random.Range(0, 9); i > 0 && !score.IsComplete; i--)
                score.RecordRoll(Random.Range(0, score.PinsStanding + 1));
            // If that left the bowler on their second ball, take away pins so the deck matches the scorecard.
            for (int left = pins.Length; left > score.PinsStanding; left--)
            {
                int pick = Random.Range(0, pins.Length);
                while (!standing[pick]) pick = (pick + 1) % pins.Length;
                standing[pick] = false;
            }
            ClearFallen();
            RefreshSign();
            yield return new WaitForSeconds(Random.Range(0.5f, 6f));

            while (true)
            {
                if (ballMaterials != null && ballMaterials.Length > 0 && ballRenderer != null)
                    ballRenderer.sharedMaterial = ballMaterials[Random.Range(0, ballMaterials.Length)];

                while (!score.IsComplete)
                {
                    yield return new WaitForSeconds(Random.Range(thinkSeconds.x, thinkSeconds.y));

                    int knocked = 0;
                    yield return Roll(count => knocked = count);

                    bool rackAll = score.RecordRoll(knocked);
                    RefreshSign();

                    // Pinsetter: sweep away what fell, then set a fresh rack if the frame is over.
                    yield return new WaitForSeconds(1.6f);
                    ClearFallen();
                    if (rackAll && !score.IsComplete)
                    {
                        yield return new WaitForSeconds(0.7f);
                        yield return RackWithDrop();
                    }
                }

                // Leave the final score up for a while, then the next game starts.
                yield return new WaitForSeconds(Random.Range(5f, 9f));
                score = new BowlingScore();
                yield return RackWithDrop();
                RefreshSign();
            }
        }

        // ---------- One throw ----------

        IEnumerator Roll(System.Action<int> report)
        {
            float half = config.HalfLaneWidth;
            float radius = config.ballRadius;

            // Where the ball starts and where it is aimed. A weaker bowler misses the pocket by more.
            float startX = Random.Range(-0.3f, 0.3f);
            float pocket = Random.value < 0.8f ? 0.06f : -0.06f; // most people are right-handed
            float miss = (Random.value + Random.value - 1f) * Mathf.Lerp(0.75f, 0.12f, skill);
            float endX = pocket + miss;
            float speed = Random.Range(throwSpeed.x, throwSpeed.y);

            // Aimed off the edge of the lane: it drops into the gutter somewhere along the way.
            bool gutter = Mathf.Abs(endX) > half;
            float gutterZ = Random.Range(5f, 15f);
            float gutterX = Mathf.Sign(endX) * (half + config.gutterWidth * 0.5f);

            ball.gameObject.SetActive(true);
            float z = config.ballStartZ;
            float stopZ = config.pitEdgeZ + 0.5f;
            bool hit = false;
            int knocked = 0;

            while (z < stopZ)
            {
                float step = speed * Time.deltaTime;
                z += step;

                // A gentle curve toward the target, like a hook that breaks late.
                float along = Mathf.InverseLerp(config.ballStartZ, config.headPinZ, z);
                float x = Mathf.Lerp(startX, endX, along * along);
                float y = radius;
                if (gutter)
                {
                    float toGutter = Mathf.InverseLerp(config.ballStartZ, gutterZ, z);
                    x = Mathf.Lerp(startX, gutterX, toGutter * toGutter);
                    if (toGutter >= 1f) y = radius - 0.048f; // sitting down in the channel
                }
                if (z > config.pitEdgeZ) y -= (z - config.pitEdgeZ) * 0.8f; // dropping into the pit

                ball.position = new Vector3(laneX + x, y, z);
                ball.Rotate(Vector3.right, step / radius * Mathf.Rad2Deg, Space.World);

                if (!hit && z >= config.headPinZ - radius)
                {
                    hit = true;
                    if (!gutter) knocked = KnockPins(x);
                    if (knocked > 0)
                    {
                        // More pins = bigger crash. Lanes to the left are heard on the left.
                        // The lanes next door are louder than the ones at the far walls.
                        float pan = Mathf.Clamp(laneX / 4f, -1f, 1f);
                        float nearness = Mathf.Lerp(1f, 0.6f, Mathf.InverseLerp(1.7f, 3.5f, Mathf.Abs(laneX)));
                        AudioManager.Play(Sfx.PinCrash, crashVolume * nearness * Mathf.Lerp(0.45f, 1f, knocked / 10f), pan);
                    }
                }
                yield return null;
            }

            ball.gameObject.SetActive(false);
            yield return new WaitForSeconds(0.6f); // let the last pins finish falling
            report(knocked);
        }

        /// <summary>Decides which standing pins fall, starts their animations, and returns how many.</summary>
        int KnockPins(float ballX)
        {
            // A hit in the pocket (just off the head pin) scatters pins sideways and takes more of them.
            bool pocketHit = Mathf.Abs(ballX) > 0.03f && Mathf.Abs(ballX) < 0.11f;
            int count = 0;
            for (int i = 0; i < pins.Length; i++)
            {
                if (!standing[i]) continue;
                Vector3 home = homes[i];
                float sideways = Mathf.Abs(home.x - laneX - ballX);

                // Directly in the ball's path = certain. Further out = less and less likely.
                float chance = Mathf.Clamp01(1.25f - sideways / PinKnockReach);
                if (pocketHit) chance += 0.35f;
                chance *= Mathf.Lerp(0.8f, 1f, skill);
                if (sideways > 0.14f && Random.value > chance) continue;

                standing[i] = false;
                count++;
                float delay = (home.z - config.headPinZ) / 6f + Random.Range(0f, 0.12f); // back rows fall later
                Vector3 away = new Vector3(Mathf.Sign(home.x - laneX - ballX) * Random.Range(0.2f, 1f), 0f, 1f).normalized;
                StartCoroutine(Topple(pins[i], away, delay));
            }
            return count;
        }

        IEnumerator Topple(Transform pin, Vector3 direction, float delay)
        {
            yield return new WaitForSeconds(delay);

            Vector3 from = pin.position;
            Vector3 to = from + direction * Random.Range(0.12f, 0.45f) + Vector3.up * 0.058f; // lying on its side
            Vector3 axis = Vector3.Cross(Vector3.up, direction);
            float angle = Random.Range(84f, 96f);
            float spin = Random.Range(-140f, 140f);
            float seconds = Random.Range(0.28f, 0.45f);

            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                float fall = t * t; // slow to start, then gravity takes over
                pin.position = Vector3.Lerp(from, to, t);
                pin.rotation = Quaternion.AngleAxis(spin * t, Vector3.up) * Quaternion.AngleAxis(angle * fall, axis);
                yield return null;
            }
            pin.position = to;
            pin.rotation = Quaternion.AngleAxis(spin, Vector3.up) * Quaternion.AngleAxis(angle, axis);
        }

        // ---------- Pinsetter ----------

        void ClearFallen()
        {
            for (int i = 0; i < pins.Length; i++)
                if (!standing[i]) pins[i].gameObject.SetActive(false);
        }

        void RackAll(bool raised)
        {
            for (int i = 0; i < pins.Length; i++)
            {
                standing[i] = true;
                pins[i].gameObject.SetActive(true);
                pins[i].SetPositionAndRotation(homes[i] + (raised ? Vector3.up * 0.3f : Vector3.zero), Quaternion.identity);
            }
        }

        /// <summary>A fresh rack is lowered onto the deck from above.</summary>
        IEnumerator RackWithDrop()
        {
            RackAll(true);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
            {
                float height = 0.3f * (1f - t) * (1f - t);
                for (int i = 0; i < pins.Length; i++) pins[i].position = homes[i] + Vector3.up * height;
                yield return null;
            }
            RackAll(false);
        }

        // ---------- Score sign ----------

        void RefreshSign()
        {
            if (scoreSign == null) return;
            string status = score.IsComplete ? "FINAL" : "FRAME " + score.Frame;
            scoreSign.text = "<size=30%>LANE " + laneNumber + "  ·  " + status + "</size>\n" + score.Total;
        }
    }
}
