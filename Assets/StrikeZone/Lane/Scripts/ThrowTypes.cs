using System;

namespace StrikeZone
{
    public enum LaneState
    {
        /// <summary>Ball is on the approach, waiting for a throw.</summary>
        Ready,
        /// <summary>Ball is rolling; pins may be falling.</summary>
        Rolling,
        /// <summary>Throw is finished and reported. Waiting for RackAll() or ClearFallen().</summary>
        Resolving,
        /// <summary>The final ball has been scored. Waiting for a new game.</summary>
        GameOver,
    }

    /// <summary>What the release meter hands to BowlingLane.Throw().</summary>
    [Serializable]
    public struct ThrowParams
    {
        /// <summary>Meters per second. Clamped to the current ball's speed range.</summary>
        public float speed;
        /// <summary>Launch direction in degrees. 0 = straight down the lane, positive = to the right.</summary>
        public float angleDeg;
        /// <summary>-1..1. Back-end curve. Positive curves left (a right-hander's hook).</summary>
        public float hook;
        /// <summary>Meters added to LaneConfig.breakpointZ. Positive = the ball skids longer before hooking.</summary>
        public float breakpointShift;
    }

    /// <summary>Reported once per throw by BowlingLane.ThrowResolved.</summary>
    public struct ThrowResult
    {
        public int knockedThisThrow;
        public int standingAfter;
        /// <summary>Index 0 = pin 1 ... index 9 = pin 10. True = still standing.</summary>
        public bool[] standingMask;
        public bool gutter;
        /// <summary>Ball speed (m/s) at first pin contact, 0 if it never touched a pin.</summary>
        public float impactSpeed;
        /// <summary>Ball direction at first pin contact, degrees. Negative = moving left.</summary>
        public float entryAngleDeg;
    }

    public enum RollKind
    {
        /// <summary>Some or no pins, rack not cleared.</summary>
        Open,
        /// <summary>No pins, and the ball went in the gutter.</summary>
        Gutter,
        /// <summary>Cleared what was left of the rack on a later ball.</summary>
        Spare,
        /// <summary>All ten pins from a full rack.</summary>
        Strike,
    }

    /// <summary>
    /// Reported once per roll by BowlingGame.RollScored, after the roll is on the scorecard.
    /// Sound, camera and celebrations listen to this instead of working out strikes and spares themselves.
    /// </summary>
    public struct RollOutcome
    {
        public RollKind kind;
        /// <summary>Pins knocked down by this roll.</summary>
        public int pins;
        /// <summary>Frame (1-10) and ball (1-3) that was just rolled.</summary>
        public int frame;
        public int ball;
        /// <summary>Strikes in a row including this roll. 2 = double, 3 = turkey. 0 unless kind is Strike.</summary>
        public int strikeStreak;
        /// <summary>Game total after this roll.</summary>
        public int total;
        /// <summary>This was the last roll of the game.</summary>
        public bool gameOver;
        /// <summary>The game ended on a new high score.</summary>
        public bool newHighScore;
        /// <summary>The game ended on 300.</summary>
        public bool perfectGame;
        /// <summary>The physics result this roll was scored from (gutter, impact speed, standing pins).</summary>
        public ThrowResult throwResult;
    }
}
