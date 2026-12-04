using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StrikeZone
{
    /// <summary>
    /// The on-screen part of a celebration, in an early-2000s bowling alley style: a white flash, a spinning
    /// starburst, chunky 3D letters that slam in, a blinking caption and confetti cannons.
    ///
    /// Everything is built from code on its own canvas, so there is nothing to set up in the scene.
    /// CelebrationDirector calls Play() once, then Tick() every frame, then Hide().
    /// </summary>
    public class CelebrationOverlay : MonoBehaviour
    {
        const int TitleDepth = 9;      // how many stacked copies make the letters look thick
        const int CaptionDepth = 4;
        const int MaxConfetti = 160;

        CanvasGroup group;
        RectTransform root;
        Image flash;
        RectTransform burst;
        RawImage burstImage;
        RectTransform titleRoot, captionRoot;
        TextMeshProUGUI titleFace, captionFace;
        TextMeshProUGUI[] titleSides, captionSides;

        // Confetti is simulated by hand: each piece has a position, a speed and a spin.
        RectTransform[] pieces;
        Image[] pieceImages;
        Vector2[] piecePosition, pieceVelocity;
        float[] pieceSpin;
        int pieceCount;

        CelebrationStyle style;

        public static CelebrationOverlay Create()
        {
            var go = new GameObject("Celebration Overlay", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50; // above the HUD
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var overlay = go.AddComponent<CelebrationOverlay>();
            overlay.Build();
            return overlay;
        }

        void Build()
        {
            root = (RectTransform)transform;
            group = gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            group.alpha = 0f;

            // Draw order = creation order: starburst at the back, flash on top.
            burst = Rect("Starburst", root, new Vector2(2600f, 2600f));
            burstImage = burst.gameObject.AddComponent<RawImage>();
            burstImage.texture = StarburstTexture();
            burstImage.raycastTarget = false;

            pieces = new RectTransform[MaxConfetti];
            pieceImages = new Image[MaxConfetti];
            piecePosition = new Vector2[MaxConfetti];
            pieceVelocity = new Vector2[MaxConfetti];
            pieceSpin = new float[MaxConfetti];
            var confetti = Rect("Confetti", root, Vector2.zero);
            for (int i = 0; i < MaxConfetti; i++)
            {
                pieces[i] = Rect("Piece", confetti, new Vector2(Random.Range(14f, 26f), Random.Range(20f, 38f)));
                pieceImages[i] = pieces[i].gameObject.AddComponent<Image>();
                pieceImages[i].raycastTarget = false;
                pieces[i].gameObject.SetActive(false);
            }

            titleRoot = Rect("Title", root, new Vector2(1760f, 340f));
            titleRoot.anchoredPosition = new Vector2(0f, 150f);
            titleSides = new TextMeshProUGUI[TitleDepth];
            titleFace = BuildLetters(titleRoot, titleSides, 230f, 5f);

            captionRoot = Rect("Caption", root, new Vector2(1760f, 120f));
            captionRoot.anchoredPosition = new Vector2(0f, -40f);
            captionSides = new TextMeshProUGUI[CaptionDepth];
            captionFace = BuildLetters(captionRoot, captionSides, 68f, 2.5f);
            captionFace.characterSpacing = 10f;
            foreach (var side in captionSides) side.characterSpacing = 10f;

            var flashRect = Rect("Flash", root, Vector2.zero);
            flashRect.anchorMin = Vector2.zero;
            flashRect.anchorMax = Vector2.one;
            flash = flashRect.gameObject.AddComponent<Image>();
            flash.raycastTarget = false;
            flash.color = Color.clear;
        }

        /// <summary>
        /// Thick letters, WordArt style: several dark copies stacked down and to the right make the side,
        /// and one bright copy on top is the face. Returns the face.
        /// </summary>
        static TextMeshProUGUI BuildLetters(RectTransform parent, TextMeshProUGUI[] sides, float size, float step)
        {
            // Deepest copy first so the face is drawn last, on top.
            for (int i = sides.Length - 1; i >= 0; i--)
            {
                sides[i] = Letters("Side " + (i + 1), parent, size);
                sides[i].rectTransform.anchoredPosition = new Vector2(step * (i + 1), -step * (i + 1));
            }
            var face = Letters("Face", parent, size);
            face.enableVertexGradient = true;
            return face;
        }

        static TextMeshProUGUI Letters(string name, RectTransform parent, float size)
        {
            var rect = Rect(name, parent, parent.sizeDelta);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.enableAutoSizing = true; // long titles shrink to fit instead of wrapping
            text.fontSizeMax = size;
            text.fontSizeMin = size * 0.4f;
            text.fontStyle = FontStyles.Bold | FontStyles.Italic;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        static RectTransform Rect(string name, RectTransform parent, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            return rect;
        }

        /// <summary>Rays fanning out from the center, bright and dim in turn, fading toward the edge.</summary>
        static Texture2D StarburstTexture()
        {
            const int size = 256;
            const int rays = 14;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float ray = Mathf.Sin(Mathf.Atan2(dy, dx) * rays);
                    float bright = Mathf.SmoothStep(0.25f, 1f, Mathf.InverseLerp(-0.15f, 0.15f, ray));
                    float fade = Mathf.Clamp01(1f - distance);
                    float glow = Mathf.Clamp01(1f - distance * 3f); // soft hot spot in the middle
                    float alpha = Mathf.Clamp01(bright * Mathf.Pow(fade, 0.7f) + glow);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        // ---------- Playing ----------

        public void Play(CelebrationStyle next)
        {
            style = next;

            SetText(titleFace, titleSides, style.title);
            SetText(captionFace, captionSides, style.subtitle ?? "");
            ColorSides(titleSides, style.rainbow ? CelebrationStyle.Purple : style.bottom);
            ColorSides(captionSides, new Color32(40, 20, 70, 255));
            captionFace.colorGradient = new VertexGradient(Color.white, Color.white, CelebrationStyle.Yellow, CelebrationStyle.Yellow);

            // Confetti cannons in the two bottom corners, firing up and inward.
            Vector2 half = root.rect.size * 0.5f;
            pieceCount = Mathf.Min(style.confetti, MaxConfetti);
            for (int i = 0; i < MaxConfetti; i++)
            {
                bool active = i < pieceCount;
                pieces[i].gameObject.SetActive(active);
                if (!active) continue;
                bool left = i % 2 == 0;
                piecePosition[i] = new Vector2(left ? -half.x : half.x, -half.y);
                float angle = Random.Range(48f, 82f) * Mathf.Deg2Rad;
                float speed = Random.Range(900f, 2100f);
                pieceVelocity[i] = new Vector2(Mathf.Cos(angle) * speed * (left ? 1f : -1f), Mathf.Sin(angle) * speed);
                pieceSpin[i] = Random.Range(-720f, 720f);
                pieceImages[i].color = CelebrationStyle.Party[Random.Range(0, CelebrationStyle.Party.Length)];
            }

            Tick(0f, 0f);
        }

        /// <summary>Moves everything one frame on. Elapsed counts up from 0 to the style's seconds.</summary>
        public void Tick(float elapsed, float deltaTime)
        {
            float remaining = style.seconds - elapsed;
            group.alpha = Mathf.Clamp01(elapsed / 0.08f) * Mathf.Clamp01(remaining / 0.35f);

            // Flash: a white pop that is gone in a quarter of a second.
            float flashAlpha = style.sad ? 0f : 0.85f * Mathf.Clamp01(1f - elapsed / 0.25f);
            flash.color = new Color(1f, 1f, 1f, flashAlpha);

            // Starburst: spins, breathes with the beat, and grows in at the start.
            float pulse = BeatClock.Pulse;
            float grow = EaseOut(Mathf.Clamp01(elapsed / 0.4f));
            burst.localRotation = Quaternion.Euler(0f, 0f, elapsed * (style.sad ? 8f : 42f));
            burst.localScale = Vector3.one * grow * (1f + (style.sad ? 0f : 0.05f * pulse));
            var burstColor = style.burst;
            burstColor.a = style.sad ? 0.3f : 0.55f;
            burstImage.color = burstColor;

            AnimateTitle(elapsed, pulse);
            AnimateCaption(elapsed);
            AnimateConfetti(deltaTime);
        }

        void AnimateTitle(float elapsed, float pulse)
        {
            if (style.sad)
            {
                // Bad news sinks in slowly and hangs crooked.
                float drop = EaseOut(Mathf.Clamp01(elapsed / 0.5f));
                titleRoot.localScale = Vector3.one * Mathf.Lerp(1.2f, 0.9f, drop);
                titleRoot.localRotation = Quaternion.Euler(0f, 0f, -5f * drop + Mathf.Sin(elapsed * 2f) * 1.5f);
                titleRoot.anchoredPosition = new Vector2(0f, 150f - 40f * drop);
            }
            else
            {
                // Slam: starts huge, lands in a fifth of a second, then bounces on the beat.
                float land = Mathf.Clamp01(elapsed / 0.22f);
                float scale = Mathf.Lerp(5f, 1f, EaseOut(land));
                if (land >= 1f)
                {
                    float settle = elapsed - 0.22f;
                    scale += 0.18f * Mathf.Exp(-settle * 7f) * Mathf.Cos(settle * 26f); // wobble after landing
                    scale += 0.06f * pulse;
                }
                titleRoot.localScale = Vector3.one * scale;
                titleRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(elapsed * 3.1f) * 3.5f);
                titleRoot.anchoredPosition = new Vector2(0f, 150f);
            }

            if (style.rainbow)
            {
                // Each corner of each letter gets a different hue, and they all drift over time.
                float hue = elapsed * 0.45f;
                titleFace.colorGradient = new VertexGradient(Hue(hue), Hue(hue + 0.18f), Hue(hue + 0.5f), Hue(hue + 0.68f));
            }
            else
            {
                // Chrome look: a shine that slides across the top edge of the letters.
                float shine = 0.5f + 0.5f * Mathf.Sin(elapsed * 5f);
                var left = Color.Lerp(style.top, Color.white, shine);
                var right = Color.Lerp(style.top, Color.white, 1f - shine);
                titleFace.colorGradient = new VertexGradient(left, right, style.bottom, style.bottom);
            }
        }

        void AnimateCaption(float elapsed)
        {
            // The caption arrives a moment after the title and then blinks like an arcade "INSERT COIN".
            float arrive = Mathf.Clamp01((elapsed - 0.3f) / 0.2f);
            captionRoot.localScale = new Vector3(Mathf.Lerp(2f, 1f, EaseOut(arrive)), arrive, 1f);
            bool blinkOn = style.sad || Mathf.Repeat(elapsed, 0.5f) < 0.36f;
            captionFace.alpha = arrive * (blinkOn ? 1f : 0.25f);
        }

        void AnimateConfetti(float deltaTime)
        {
            const float gravity = 1500f;
            for (int i = 0; i < pieceCount; i++)
            {
                pieceVelocity[i].y -= gravity * deltaTime;
                pieceVelocity[i] *= 1f - 0.6f * deltaTime; // air drag
                piecePosition[i] += pieceVelocity[i] * deltaTime;
                pieces[i].anchoredPosition = piecePosition[i];
                pieces[i].localRotation = Quaternion.Euler(0f, 0f, pieceSpin[i] * Time.time);
                // Squashing the width back and forth looks like the paper tumbling.
                pieces[i].localScale = new Vector3(Mathf.Cos(Time.time * 9f + i), 1f, 1f);
            }
        }

        public void Hide()
        {
            group.alpha = 0f;
            pieceCount = 0;
            for (int i = 0; i < MaxConfetti; i++) pieces[i].gameObject.SetActive(false);
        }

        // ---------- Helpers ----------

        static void SetText(TextMeshProUGUI face, TextMeshProUGUI[] sides, string value)
        {
            face.text = value;
            foreach (var side in sides) side.text = value;
        }

        /// <summary>Sides get darker the deeper they are, which reads as a shaded edge.</summary>
        static void ColorSides(TextMeshProUGUI[] sides, Color color)
        {
            for (int i = 0; i < sides.Length; i++)
            {
                float depth = (i + 1f) / sides.Length;
                var shaded = Color.Lerp(color * 0.55f, Color.black, depth * 0.75f);
                shaded.a = 1f;
                sides[i].color = shaded;
            }
        }

        static Color Hue(float hue) => Color.HSVToRGB(Mathf.Repeat(hue, 1f), 0.85f, 1f);

        static float EaseOut(float t) => 1f - (1f - t) * (1f - t) * (1f - t);
    }
}
