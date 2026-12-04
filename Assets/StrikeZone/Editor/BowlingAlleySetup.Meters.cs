using UnityEngine;
using UnityEngine.UI;

namespace StrikeZone.EditorTools
{
    /// <summary>
    /// Builds the placement and power meters under the HUD, wired the same way they were first laid out by hand.
    /// Change sizes, positions and colors here, not in the scene: the scene is rebuilt from scratch.
    /// </summary>
    public static partial class BowlingAlleySetup
    {
        static readonly Color MeterFrame = new Color32(15, 15, 20, 200);

        static void BuildMeters(Canvas hud, BowlingLane lane)
        {
            var debugThrower = lane.GetComponentInChildren<DebugThrower>(true);
            var placement = BuildPlacementMeter(hud.transform, lane, debugThrower);
            BuildPowerMeter(hud.transform, lane, placement, debugThrower);
        }

        static PlacementMeter BuildPlacementMeter(Transform hud, BowlingLane lane, DebugThrower debugThrower)
        {
            // Dark frame, bottom center of the screen.
            var bar = MeterRect("Placement Bar", hud, new Vector2(0.5f, 0f), new Vector2(0f, 118f), new Vector2(750f, 50f));
            MeterImage(bar, MeterFrame, true);

            // Hierarchy order is draw order: track, zones, then the marker on top.
            var center = new Vector2(0.5f, 0.5f);
            var red = MeterRect("Redzone", bar, center, Vector2.zero, new Vector2(700f, 30f));
            MeterGradientFill(red, vertical: false, mirrored: true, flip: false);

            // The orange and green zones only mark widths for PlacementMeter.ZoneAt. The gradient shows the colors,
            // so their images stay off. Keep the widths in line with the gradient keys (see MeterGradient).
            var orange = MeterRect("Orangezone", bar, center, Vector2.zero, new Vector2(280f, 30f));
            MeterImage(orange, new Color32(210, 105, 30, 255), false);
            var green = MeterRect("Greenzone", bar, center, Vector2.zero, new Vector2(70f, 30f));
            MeterImage(green, new Color32(154, 205, 50, 255), false);

            var marker = MeterRect("Marker", bar, center, Vector2.zero, new Vector2(8f, 50f));
            MeterImage(marker, Color.white, true);

            var meter = bar.gameObject.AddComponent<PlacementMeter>();
            meter.lane = lane;
            meter.debugThrower = debugThrower;
            meter.bar = bar;
            meter.redZone = red;
            meter.orangeZone = orange;
            meter.greenZone = green;
            meter.marker = marker;
            meter.sweepsPerSecond = 0.8f;
            meter.enableDebugThrowerAfterLock = false; // the power meter takes over after the lock
            meter.hideAfterLock = true;
            return meter;
        }

        static void BuildPowerMeter(Transform hud, BowlingLane lane, PlacementMeter placement, DebugThrower debugThrower)
        {
            // Dark frame, bottom left of the screen. Pivot at its bottom edge.
            var bar = MeterRect("Power Bar", hud, Vector2.zero, new Vector2(76f, 100f), new Vector2(40f, 200f));
            bar.pivot = new Vector2(0.5f, 0f);
            MeterImage(bar, MeterFrame, true);

            // Fill stretches to the frame with a 6 px border. Pivot Y is 0 so it grows up from the bottom.
            var fill = (RectTransform)new GameObject("Power Fill", typeof(RectTransform)).transform;
            fill.SetParent(bar, false);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.pivot = new Vector2(0.5f, 0f);
            fill.anchoredPosition = new Vector2(0f, 6f);
            fill.sizeDelta = new Vector2(-12f, -12f);
            MeterGradientFill(fill, vertical: true, mirrored: false, flip: true);

            var meter = bar.gameObject.AddComponent<PowerMeter>();
            meter.lane = lane;
            meter.placementMeter = placement;
            meter.debugThrower = debugThrower;
            meter.fill = fill;
            meter.fillsPerSecond = 1.2f;
            meter.onlyShowWhileCharging = true;
        }

        static RectTransform MeterRect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        static void MeterImage(RectTransform rect, Color color, bool visible)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            image.enabled = visible;
        }

        /// <summary>RawImage plus MeterGradient with its default colors (green center, orange, red edges).</summary>
        static void MeterGradientFill(RectTransform rect, bool vertical, bool mirrored, bool flip)
        {
            rect.gameObject.AddComponent<RawImage>().raycastTarget = false;
            var gradient = rect.gameObject.AddComponent<MeterGradient>();
            gradient.vertical = vertical;
            gradient.mirrored = mirrored;
            gradient.flip = flip;
        }
    }
}
