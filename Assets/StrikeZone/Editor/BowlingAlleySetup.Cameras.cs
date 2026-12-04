using UnityEngine;

namespace StrikeZone.EditorTools
{
    /// <summary>Camera rig. Owned by feat/camera-angle.</summary>
    public static partial class BowlingAlleySetup
    {
        static void BuildCameras(GameObject mainCamera, BowlingLane lane, BowlingGame game)
        {
            mainCamera.AddComponent<LaneCamera>().lane = lane;
        }
    }
}
