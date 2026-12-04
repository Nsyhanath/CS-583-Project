using System;
using System.Collections.Generic;

namespace StrikeZone
{
    internal sealed class BowlingScore
    {
        public const int FrameCount = 10;
        const int RackSize = 10;

        readonly List<int> rolls = new(21);
        readonly int[] frameStarts = new int[FrameCount];
        int firstBall;
        int pinsAvailable = RackSize;

        public int Frame { get; private set; } = 1;
        public int Ball { get; private set; } = 1;
        public bool IsComplete { get; private set; }
        /// <summary>Pins standing for the next roll. 10 means a fresh rack.</summary>
        public int PinsStanding => pinsAvailable;

        // Include bonus pins as they're earned, even when a strike is still waiting on its second bonus ball.
        public int Total => CalculateTotal(FrameCount, false).GetValueOrDefault();

        public int? TotalThroughFrame(int frame) => CalculateTotal(frame, true);

        int? CalculateTotal(int throughFrame, bool settledOnly)
        {
            if (settledOnly && (throughFrame > Frame || (throughFrame == FrameCount && !IsComplete)))
                return null;

            int total = 0;
            for (int frame = 1; frame <= throughFrame && frame <= Frame; frame++)
            {
                int start = frameStarts[frame - 1];
                if (frame == FrameCount)
                {
                    for (int roll = start; roll < rolls.Count; roll++) total += rolls[roll];
                    break;
                }

                int first = PinsAt(start);
                int second = PinsAt(start + 1);
                bool hasBonus = first == RackSize || first + second == RackSize;
                int countedRolls = hasBonus ? 3 : 2;
                if (settledOnly && start + countedRolls > rolls.Count) return null;
                total += first + second;
                if (hasBonus) total += PinsAt(start + 2);
            }
            return total;
        }

        public string RollMark(int frame, int box)
        {
            if (frame > Frame) return "";

            int start = frameStarts[frame - 1];
            int end = frame < Frame ? frameStarts[frame] : rolls.Count;
            if (start == end) return "";

            int first = rolls[start];
            // In frames 1–9, put a strike in the right-hand box.
            if (frame < FrameCount && first == RackSize) return box == 2 ? "X" : "";

            int index = start + box - 1;
            if (index >= end) return "";

            int pins = rolls[index];
            bool sameRack = (box == 2 && first < RackSize) ||
                            (box == 3 && first == RackSize && rolls[index - 1] < RackSize);
            if (sameRack && pins + rolls[index - 1] == RackSize) return "/";
            if (pins == RackSize) return "X";
            return pins == 0 ? "-" : pins.ToString();
        }

        int PinsAt(int index) => index < rolls.Count ? rolls[index] : 0;

        // Returns whether the pinsetter needs a full rack for the next ball.
        public bool RecordRoll(int pins)
        {
            if (IsComplete) throw new InvalidOperationException("The game is complete.");
            if (pins < 0 || pins > pinsAvailable) throw new ArgumentOutOfRangeException(nameof(pins));

            rolls.Add(pins);
            pinsAvailable -= pins;
            if (Ball == 1) firstBall = pins;

            if (Frame < FrameCount && (pinsAvailable == 0 || Ball == 2))
            {
                Frame++;
                frameStarts[Frame - 1] = rolls.Count;
                Ball = 1;
                pinsAvailable = RackSize;
                return true;
            }

            if (Frame == FrameCount && (Ball == 3 || (Ball == 2 && firstBall < RackSize && pinsAvailable > 0)))
            {
                IsComplete = true;
                return false;
            }

            Ball++;
            if (pinsAvailable != 0) return false;

            pinsAvailable = RackSize;
            return true;
        }
    }
}
