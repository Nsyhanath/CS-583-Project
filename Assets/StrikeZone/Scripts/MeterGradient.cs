using UnityEngine;
using UnityEngine.UI;

namespace StrikeZone
{
    /// <summary>
    /// METER GRADIENT (visual only)
    ///
    /// Paints a smooth color gradient across a meter bar.
    /// Unity's UI Image can only show one flat color, so this script builds a small texture
    /// from a Gradient and shows it on a RawImage.
    ///
    /// The gradient is MIRRORED around the center of the bar:
    ///   Left end of the gradient editor  = center of the bar (the green target)
    ///   Right end of the gradient editor = both outer edges of the bar
    /// So you only design one half and both sides match.
    ///
    /// Lining the colors up with the meter's zones:
    ///   A zone's edge sits at (zone width / red track width) in the gradient.
    ///   Example: Green Zone 140 wide on a 1420 wide track = 0.10
    ///            Orange Zone 560 wide on a 1420 wide track = 0.39
    ///   The default colors below already use those numbers.
    ///
    /// Setup:
    ///   Put this on the Red Zone object next to a RawImage (not an Image).
    ///   Click the Gradient in the Inspector to change colors. The bar updates right away, even outside Play mode.
    ///   This does not affect scoring. PlacementMeter still uses the Orange Zone and Green Zone widths for that.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RawImage))]
    public class MeterGradient : MonoBehaviour
    {
        [Tooltip("Left = center of the bar, right = outer edges. Mirrored so both sides match.")]
        public Gradient gradient = DefaultGradient();

        [Tooltip("How many color samples across the bar. 256 is plenty.")]
        [Range(32, 1024)] public int resolution = 256;

        // The texture we draw into. It's rebuilt every time the scene loads, so it's never saved as an asset.
        Texture2D texture;

        // Set when a value changes in the Inspector. We redraw on the next Update (see OnValidate).
        bool needsRedraw;

        void OnEnable() => Redraw();

        // Unity calls this when you edit a value in the Inspector.
        // Changing UI from inside OnValidate can cause warnings, so we only flag it here and redraw in Update.
        void OnValidate() => needsRedraw = true;

        void Update()
        {
            if (!needsRedraw) return;
            needsRedraw = false;
            Redraw();
        }

        void OnDestroy()
        {
            // Clean up the texture so it doesn't leak memory in the editor.
            if (texture == null) return;
            if (Application.isPlaying) Destroy(texture);
            else DestroyImmediate(texture);
        }

        /// <summary>Rebuilds the gradient texture and puts it on the RawImage.</summary>
        void Redraw()
        {
            // Make the texture the first time, or resize it if the resolution changed.
            if (texture == null)
            {
                texture = new Texture2D(resolution, 1, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear, // blends neighboring pixels so the gradient looks smooth
                    hideFlags = HideFlags.HideAndDontSave
                };
            }
            else if (texture.width != resolution)
            {
                texture.Reinitialize(resolution, 1);
            }

            // Fill the texture one pixel at a time, left to right.
            for (int x = 0; x < resolution; x++)
            {
                float u = x / (resolution - 1f);            // 0 = left edge of the bar, 1 = right edge
                float distance = Mathf.Abs(u - 0.5f) * 2f;  // 0 = center, 1 = either edge
                texture.SetPixel(x, 0, gradient.Evaluate(distance));
            }
            texture.Apply();

            GetComponent<RawImage>().texture = texture;
        }

        /// <summary>
        /// Starting colors: deep green in the center that gets lighter toward the edge of the green zone,
        /// orange in the middle, then red that gets darker toward the outer edges.
        /// </summary>
        static Gradient DefaultGradient()
        {
            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color32(0x1E, 0x84, 0x49, 255), 0.00f), // deep green (dead center)
                    new GradientColorKey(new Color32(0x2E, 0xCC, 0x71, 255), 0.10f), // bright green (edge of green zone)
                    new GradientColorKey(new Color32(0xF5, 0xB0, 0x41, 255), 0.16f), // light orange
                    new GradientColorKey(new Color32(0xE6, 0x7E, 0x22, 255), 0.39f), // orange (edge of orange zone)
                    new GradientColorKey(new Color32(0xE7, 0x4C, 0x3C, 255), 0.46f), // bright red
                    new GradientColorKey(new Color32(0x7B, 0x24, 0x1C, 255), 1.00f), // dark red (outer edges)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }
    }
}