using UnityEngine;

namespace StrikeZone.EditorTools
{
    /// <summary>
    /// The lanes either side of the player's, each with pins, a ball, TVs and a simulated game
    /// (see BackgroundLane). Owned by feat/background-lane.
    /// </summary>
    public static partial class BowlingAlleySetup
    {
        const int PlayerLane = 3;

        // Lane centers, left to right. 0 is the player's lane; the rest are background lanes.
        static readonly float[] LaneCenters = { -2f * NeighborOffset, -NeighborOffset, 0f, NeighborOffset, 2f * NeighborOffset };

        /// <summary>Total width the approach, pit and masking unit must cover to span every lane.</summary>
        static float AlleyWidth => (LaneCenters.Length - 1) * NeighborOffset + LaneWidth + 2f * GutterWidth + 0.5f;

        static void BuildBackgroundLanes(Transform alley, Assets a)
        {
            for (int i = 0; i < LaneCenters.Length; i++)
            {
                float x = LaneCenters[i];
                if (Mathf.Approximately(x, 0f)) continue;
                int number = i + 1;

                var group = Group("Background Lane " + number, alley);
                BuildLane(group, x, a, false);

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

                var lane = group.gameObject.AddComponent<BackgroundLane>();
                lane.config = a.config;
                lane.laneX = x;
                lane.ball = ball.transform;
                lane.ballRenderer = ball.transform.Find("Body").GetComponent<Renderer>();
                lane.ballMaterials = new[] { a.balls[0].material, a.balls[1].material, a.balls[2].material };
                lane.pins = pins;
                lane.scoreTv = BuildScoreTv(group, x, number, a);
            }
        }
    }
}
