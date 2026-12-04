using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// A row of cartoon pins with googly eyes that pop up along the bottom of the screen and dance to the beat.
    ///
    /// They are copies of the pin's artwork only, with no physics, so the real pins on the lane are never touched
    /// and scoring is unaffected. The row is attached to the camera, so it shows up the same in every camera view.
    /// CelebrationDirector calls Begin() once, then Tick() every frame, then Hide().
    /// </summary>
    [DefaultExecutionOrder(100)] // after the lane camera has moved for the frame
    public class DancingPins : MonoBehaviour
    {
        const int MaxDancers = 10;
        const float PinHeight = 0.381f;   // real pin height in meters
        const float Distance = 1f;        // how far in front of the camera the row stands

        [Tooltip("How much of the screen height a dancer takes up. 0.3 = 30%.")]
        public float screenHeight = 0.3f;

        Transform[] dancers;
        Transform[] pupils;
        Light spotlight;
        Camera cam;
        int count;
        float elapsed, seconds;
        bool dancing;

        public static DancingPins Create(BowlingLane lane)
        {
            var go = new GameObject("Dancing Pins");
            var pins = go.AddComponent<DancingPins>();
            pins.Build(lane);
            return pins;
        }

        void Build(BowlingLane lane)
        {
            // Copy the artwork ("Visual") of a real pin. Fall back to the first thing with a mesh.
            Transform art = null;
            var setter = lane != null ? lane.pinSetter : null;
            var source = setter != null && setter.Pins != null && setter.Pins.Length > 0 ? setter.Pins[0] : null;
            if (source != null)
            {
                art = source.transform.Find("Visual");
                if (art == null)
                {
                    var renderer = source.GetComponentInChildren<MeshRenderer>(true);
                    if (renderer != null) art = renderer.transform;
                }
            }

            dancers = new Transform[MaxDancers];
            pupils = new Transform[MaxDancers * 2];
            for (int i = 0; i < MaxDancers; i++)
            {
                var dancer = new GameObject("Dancer " + (i + 1)).transform;
                dancer.SetParent(transform, false);
                if (art != null)
                {
                    var body = Instantiate(art.gameObject, dancer);
                    body.name = "Body";
                    body.transform.localPosition = Vector3.zero;
                    body.transform.localRotation = Quaternion.identity;
                    body.SetActive(true);
                    foreach (var collider in body.GetComponentsInChildren<Collider>(true)) Destroy(collider);
                }
                pupils[i * 2] = AddEye(dancer, -0.0145f);
                pupils[i * 2 + 1] = AddEye(dancer, 0.0145f);
                dancers[i] = dancer;
            }

            // The alley is dark, so the dancers bring their own light.
            var lightGo = new GameObject("Dancer Light");
            lightGo.transform.SetParent(transform, false);
            spotlight = lightGo.AddComponent<Light>();
            spotlight.type = LightType.Point;
            spotlight.color = new Color(1f, 0.96f, 0.9f);
            spotlight.shadows = LightShadows.None;

            gameObject.SetActive(false);
        }

        /// <summary>A white eyeball with a black pupil on the front of the pin's head. Returns the pupil.</summary>
        static Transform AddEye(Transform dancer, float x)
        {
            var eye = Ball("Eye", dancer, new Vector3(x, 0.338f, -0.026f), 0.027f, Color.white);
            return Ball("Pupil", eye, new Vector3(0f, 0f, -0.38f), 0.45f, Color.black);
        }

        static Transform Ball(string name, Transform parent, Vector3 position, float size, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = Vector3.one * size;
            go.GetComponent<MeshRenderer>().material.color = color;
            return go.transform;
        }

        // ---------- Playing ----------

        public void Begin(int dancerCount, float duration)
        {
            cam = Camera.main;
            count = Mathf.Clamp(dancerCount, 0, MaxDancers);
            if (cam == null || count == 0)
            {
                Hide();
                return;
            }

            transform.SetParent(cam.transform, false);
            elapsed = 0f;
            seconds = duration;
            dancing = true;
            for (int i = 0; i < MaxDancers; i++) dancers[i].gameObject.SetActive(i < count);
            gameObject.SetActive(true);
            Pose();
        }

        public void Tick(float time)
        {
            elapsed = time;
        }

        public void Hide()
        {
            dancing = false;
            if (this != null) gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (dancing && cam != null) Pose();
        }

        void Pose()
        {
            // How much of the world fits on screen at the row's distance. It changes with the camera's zoom,
            // so the dancers are resized every frame to always take up the same share of the screen.
            float halfHeight = Distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfWidth = halfHeight * cam.aspect;
            float pinSize = screenHeight * 2f * halfHeight;
            float scale = pinSize / PinHeight;
            float floor = -halfHeight * 0.98f;

            transform.localPosition = new Vector3(0f, 0f, Distance);
            transform.localRotation = Quaternion.identity;
            spotlight.transform.localPosition = new Vector3(0f, floor + pinSize * 1.4f, -Distance * 0.55f);
            spotlight.range = Distance * 4f + pinSize * 4f;
            spotlight.intensity = 0.55f;

            float beats = BeatClock.Beats;
            for (int i = 0; i < count; i++)
            {
                // Pop up one after another at the start, and all drop away together at the end.
                float enter = EaseOutBack(Mathf.Clamp01((elapsed - i * 0.06f) / 0.35f));
                float exit = Mathf.Clamp01((seconds - elapsed) / 0.3f);
                float hidden = (1f - enter * exit) * pinSize * 1.4f;

                // Every other pin is half a beat behind, so the row moves like a wave.
                float beat = beats + (i % 2) * 0.5f;
                float hop = Mathf.Pow(Mathf.Abs(Mathf.Sin(beat * Mathf.PI)), 0.7f) * pinSize * 0.22f;
                float stretch = 1f + 0.13f * Mathf.Sin(beat * 2f * Mathf.PI + 1.2f); // tall in the air, squashed on landing
                float sway = Mathf.Sin(beat * Mathf.PI + i * 0.7f) * 13f;
                // Every fourth bar of two beats, a full spin.
                float spinBeat = Mathf.Repeat(beat, 8f);
                float spin = spinBeat < 1f ? spinBeat * 360f : Mathf.Sin(beat * Mathf.PI * 0.5f) * 28f;

                var dancer = dancers[i];
                float x = Mathf.Lerp(-halfWidth * 0.78f, halfWidth * 0.78f, count == 1 ? 0.5f : i / (count - 1f));
                dancer.localPosition = new Vector3(x, floor + hop - hidden, 0f);
                dancer.localRotation = Quaternion.Euler(0f, spin, sway);
                dancer.localScale = new Vector3(scale / Mathf.Sqrt(stretch), scale * stretch, scale / Mathf.Sqrt(stretch));

                // Googly eyes: the pupils roll around a little.
                var look = new Vector3(Mathf.Sin(beat * 2.3f + i) * 0.12f, Mathf.Cos(beat * 1.7f + i) * 0.1f, -0.38f);
                pupils[i * 2].localPosition = look;
                pupils[i * 2 + 1].localPosition = look;
            }
        }

        static float EaseOutBack(float t)
        {
            const float overshoot = 1.70158f;
            float u = t - 1f;
            return 1f + (overshoot + 1f) * u * u * u + overshoot * u * u;
        }
    }
}
