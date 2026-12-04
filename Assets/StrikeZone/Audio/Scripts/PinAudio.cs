using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Makes one pin clatter when it knocks into something. LaneAudio adds this to every pin when the scene starts.
    /// </summary>
    public class PinAudio : MonoBehaviour
    {
        const float MinSpeed = 0.8f;     // slower bumps are silent
        const float LoudSpeed = 7f;      // this fast or faster is full volume
        const float MinGap = 0.035f;     // shortest time between two clatters, across all pins

        static float lastPlayed;

        void OnCollisionEnter(Collision collision)
        {
            float speed = collision.relativeVelocity.magnitude;
            if (speed < MinSpeed) return;

            // Ten pins can all collide in the same frame. Without a limit that's a wall of noise.
            float now = Time.time;
            if (now < lastPlayed) lastPlayed = 0f; // the clock restarted (new play session)
            if (now - lastPlayed < MinGap) return;
            lastPlayed = now;

            AudioManager.Play(Sfx.PinClatter, Mathf.Lerp(0.25f, 1f, Mathf.InverseLerp(MinSpeed, LoudSpeed, speed)));
        }
    }
}
