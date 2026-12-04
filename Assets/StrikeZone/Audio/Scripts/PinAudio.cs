using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Makes one pin sound like a real pin. Every time it collides, it works out what it hit and how hard,
    /// and plays the matching sound:
    ///   the ball         heavy thump             (Sfx.PinHit)
    ///   another pin      bright clack            (Sfx.PinClatter)
    ///   the lane         lower wooden knock      (Sfx.PinDeck)
    ///   a side panel     padded thud             (Sfx.PinWall)
    /// Harder hits are louder and slightly lower, and the sound comes from the side of the lane the pin is on.
    /// A pin that tips over and slaps down flat also knocks on the lane, even though it never left the ground.
    ///
    /// LaneAudio adds this to every pin when the scene starts.
    /// </summary>
    [RequireComponent(typeof(Pin))]
    public class PinAudio : MonoBehaviour
    {
        const float MinSpeed = 0.5f;        // slower bumps are silent
        const float LoudSpeed = 7f;         // this fast or faster is full volume
        const float PinGap = 0.045f;        // one pin can't sound more often than this
        const float SameSoundGap = 0.012f;  // nor can the same kind of sound, across all pins
        const float FlatDegrees = 68f;      // tilted this far, a pin is lying down
        const float PanWidth = 0.7f;        // meters from the lane center to fully left or right

        // Shared by all pins: when each kind of sound last played.
        static readonly float[] lastPlayed = new float[System.Enum.GetValues(typeof(Sfx)).Length];

        Pin pin;
        float lastSound = -1f;
        bool lyingDown;

        void Awake() => pin = GetComponent<Pin>();

        void OnCollisionEnter(Collision collision)
        {
            float speed = collision.relativeVelocity.magnitude;
            if (speed < MinSpeed) return;

            Sfx sound;
            float weight = 1f;
            var otherPin = collision.collider.GetComponentInParent<Pin>();
            if (otherPin != null)
            {
                // Both pins are told about the same collision. Only one of them should make the noise.
                if (otherPin.number < pin.number) return;
                sound = Sfx.PinClatter;
            }
            else if (collision.collider.GetComponentInParent<BowlingBall>() != null)
            {
                sound = Sfx.PinHit;
                weight = 1.25f; // the ball is three to five times heavier than a pin
            }
            else
            {
                // The lane and gutters use the "LaneSurface" physics material; panels and cushions use others.
                var surface = collision.collider.sharedMaterial;
                bool lane = surface != null && surface.name.StartsWith("LaneSurface");
                sound = lane ? Sfx.PinDeck : Sfx.PinWall;
            }

            Play(sound, Mathf.InverseLerp(MinSpeed, LoudSpeed, speed) * weight);
        }

        void FixedUpdate()
        {
            // A pin that topples stays in contact with the lane the whole way down, so Unity reports no new
            // collision when its side slaps the boards. Watch the tilt instead and knock once when it goes flat.
            float tilt = Vector3.Angle(transform.up, Vector3.up);
            if (!lyingDown && tilt > FlatDegrees)
            {
                lyingDown = true;
                bool onLane = transform.position.y > -0.03f && !pin.InPit;
                float turning = pin.Body != null ? pin.Body.angularVelocity.magnitude : 0f;
                // A recorded topple is a whole rattle-to-rest; without one, a single knock on the boards.
                if (onLane && turning > 1f)
                    Play(AudioManager.HasClips(Sfx.PinTopple) ? Sfx.PinTopple : Sfx.PinDeck, Mathf.InverseLerp(1f, 14f, turning));
            }
            else if (lyingDown && tilt < 20f)
            {
                lyingDown = false; // stood back up by the pinsetter
            }
        }

        void Play(Sfx sound, float strength)
        {
            float now = Time.time;
            // Time.time starts again from zero in a new play session; forget anything from the last one.
            if (now < lastSound) lastSound = -1f;
            if (now < lastPlayed[(int)sound]) lastPlayed[(int)sound] = -1f;
            if (now - lastSound < PinGap || now - lastPlayed[(int)sound] < SameSoundGap) return;
            lastSound = now;
            lastPlayed[(int)sound] = now;

            strength = Mathf.Clamp01(strength);
            // Loudness: ears hear in ratios, so a gentle tap should still be clearly audible.
            float volume = Mathf.Lerp(0.18f, 1f, Mathf.Sqrt(strength));
            // A hard hit excites the lower, fuller ring; a light tap sounds thinner and higher.
            // That only suits the built-in synthesized sounds. A recording is played exactly as recorded.
            float pitch = AudioManager.HasClips(sound) ? 1f : Mathf.Lerp(1.12f, 0.94f, strength);
            float pan = Mathf.Clamp(transform.position.x / PanWidth, -1f, 1f) * 0.6f;
            AudioManager.Play(sound, volume, pan, pitch);
        }
    }
}
