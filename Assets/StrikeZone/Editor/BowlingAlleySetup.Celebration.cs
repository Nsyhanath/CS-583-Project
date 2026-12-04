using UnityEngine;

namespace StrikeZone.EditorTools
{
    /// <summary>Strike / spare celebration objects. Owned by feat/celebration-animation.</summary>
    public static partial class BowlingAlleySetup
    {
        static void BuildCelebration(BowlingLane lane, BowlingGame game, Canvas hud)
        {
            // The director builds its overlay and dancing pins at runtime, the first time they're needed.
            lane.gameObject.AddComponent<CelebrationDirector>();
        }
    }
}
