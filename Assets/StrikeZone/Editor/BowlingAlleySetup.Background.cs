using TMPro;
using UnityEngine;

namespace StrikeZone.EditorTools
{
    /// <summary>
    /// The lanes either side of the player's, each with pins, a ball, a score sign and a simulated game
    /// (see BackgroundLane). Owned by feat/background-lane.
    /// </summary>
    public static partial class BowlingAlleySetup
    {
        // Lane centers, left to right. 0 is the player's lane; the rest are background lanes.
        static readonly float[] LaneCenters = { -2f * NeighborOffset, -NeighborOffset, 0f, NeighborOffset, 2f * NeighborOffset };

        /// <summary>Total width the approach, pit and masking unit must cover to span every lane.</summary>
        static float AlleyWidth => (LaneCenters.Length - 1) * NeighborOffset + LaneWidth + 2f * GutterWidth + 0.5f;

        static void BuildBackgroundLanes(Transform alley, Assets a)
        {
            var lights = new GameObject("Background Lane Lights").transform;
            for (int i = 0; i < LaneCenters.Length; i++)
            {
                float x = LaneCenters[i];
                if (Mathf.Approximately(x, 0f)) continue;
                int number = i + 1;

                var group = Group("Background Lane " + number, alley);
                BuildLane(group, x, a, false);

                // Looks only, no colliders: the divider on the far side from the player, and both kickbacks.
                float outward = Mathf.Sign(x);
                Box("Divider", group, new Vector3(x + outward * 0.86f, 0f, 9.0f), new Vector3(0.183f, 0.06f, 23.0f), a.divider, null);
                for (int s = -1; s <= 1; s += 2)
                    Box(s < 0 ? "Kickback L" : "Kickback R", group, new Vector3(x + s * 0.82f, 0.25f, 18.75f),
                        new Vector3(0.05f, 0.6f, 1.7f), a.kickback, null);

                // Pins and ball are copies of the artwork only: no rigidbody, no collider, no Pin script.
                var pinArt = a.pinPrefab.transform.Find("Visual").gameObject;
                var pinGroup = Group("Pins", group);
                var pins = new Transform[10];
                for (int p = 0; p < 10; p++)
                {
                    var pin = Object.Instantiate(pinArt, pinGroup);
                    pin.name = "Pin " + (p + 1);
                    pin.transform.SetPositionAndRotation(a.config.PinHome(p) + new Vector3(x, 0f, 0f), Quaternion.identity);
                    pins[p] = pin.transform;
                }

                var ball = Object.Instantiate(a.ballPrefab.transform.Find("Visual").gameObject, group);
                ball.name = "Ball";
                ball.transform.position = new Vector3(x, BallRadius, a.config.ballStartZ);

                var deck = NewLight("Lane " + number + " Deck", lights, LightType.Point, Hex("#FFE6B0"), 1.4f);
                deck.transform.position = new Vector3(x, 1.3f, 18.1f);
                deck.range = 3.2f;

                var lane = group.gameObject.AddComponent<BackgroundLane>();
                lane.config = a.config;
                lane.laneX = x;
                lane.laneNumber = number;
                lane.ball = ball.transform;
                lane.ballRenderer = ball.transform.Find("Body").GetComponent<Renderer>();
                lane.ballMaterials = new[] { a.balls[0].material, a.balls[1].material, a.balls[2].material };
                lane.pins = pins;
                lane.scoreSign = BuildScoreSign(group, x);
            }
        }

        /// <summary>Glowing score readout on the masking unit above the pins.</summary>
        static TextMeshPro BuildScoreSign(Transform parent, float x)
        {
            if (TMP_Settings.defaultFontAsset == null) return null;
            var go = new GameObject("Score Sign", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, 1.05f, 19.32f);
            var text = go.AddComponent<TextMeshPro>();
            text.font = TMP_Settings.defaultFontAsset;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 3.2f;
            text.lineSpacing = -20f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.color = Hex("#6FF0D8");
            text.text = "<size=30%>LANE</size>\n0";
            text.rectTransform.sizeDelta = new Vector2(1.5f, 0.6f);
            return text;
        }
    }
}
