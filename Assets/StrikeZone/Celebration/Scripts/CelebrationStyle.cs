using UnityEngine;

namespace StrikeZone
{
    /// <summary>What one celebration looks like: the words, the colors and how big a party it is.</summary>
    public struct CelebrationStyle
    {
        public string title;
        public string subtitle;
        /// <summary>How long it stays on screen, in seconds.</summary>
        public float seconds;
        /// <summary>How many pins come out to dance. 0 = none.</summary>
        public int dancers;
        /// <summary>How many pieces of confetti are fired.</summary>
        public int confetti;
        /// <summary>Top and bottom color of the big letters.</summary>
        public Color top, bottom;
        /// <summary>Color of the spinning starburst behind the letters.</summary>
        public Color burst;
        /// <summary>Letters cycle through the rainbow instead of using top and bottom.</summary>
        public bool rainbow;
        /// <summary>For bad news (gutter ball): the title droops instead of bouncing, and there is no flash.</summary>
        public bool sad;

        // The early-2000s palette: chrome, hot pink, cyan, lime and yellow.
        public static readonly Color Chrome = new Color32(245, 250, 255, 255);
        public static readonly Color Steel = new Color32(70, 130, 235, 255);
        public static readonly Color HotPink = new Color32(255, 46, 147, 255);
        public static readonly Color Cyan = new Color32(0, 229, 255, 255);
        public static readonly Color Lime = new Color32(182, 255, 0, 255);
        public static readonly Color Yellow = new Color32(255, 230, 0, 255);
        public static readonly Color Purple = new Color32(157, 78, 221, 255);
        public static readonly Color Orange = new Color32(255, 140, 0, 255);

        public static readonly Color[] Party = { HotPink, Cyan, Lime, Yellow, Purple, Orange };

        /// <summary>Picks the celebration for a roll. Returns false when the roll doesn't earn one.</summary>
        public static bool ForRoll(RollOutcome roll, out CelebrationStyle style)
        {
            style = default;
            if (roll.perfectGame)
            {
                style = new CelebrationStyle
                {
                    title = "PERFECT GAME!", subtitle = "300  ·  TWELVE STRIKES IN A ROW", seconds = 8f,
                    dancers = 10, confetti = 160, rainbow = true, burst = Yellow,
                };
                return true;
            }

            switch (roll.kind)
            {
                case RollKind.Strike:
                    style = Strike(roll.strikeStreak);
                    return true;
                case RollKind.Spare:
                    style = new CelebrationStyle
                    {
                        title = "SPARE!", subtitle = "NICE PICKUP", seconds = 2.6f,
                        dancers = 3, confetti = 30, top = Chrome, bottom = Lime, burst = Cyan,
                    };
                    return true;
                case RollKind.Gutter:
                    style = new CelebrationStyle
                    {
                        title = "GUTTER BALL", subtitle = "SHAKE IT OFF", seconds = 1.8f,
                        top = new Color32(190, 200, 215, 255), bottom = new Color32(90, 100, 125, 255),
                        burst = new Color32(60, 70, 95, 255), sad = true,
                    };
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Strikes get bigger the longer the streak runs.</summary>
        static CelebrationStyle Strike(int streak)
        {
            switch (streak)
            {
                case 0:
                case 1:
                    return new CelebrationStyle
                    {
                        title = "STRIKE!", subtitle = "ALL TEN DOWN", seconds = 3.2f,
                        dancers = 5, confetti = 60, top = Chrome, bottom = Steel, burst = HotPink,
                    };
                case 2:
                    return new CelebrationStyle
                    {
                        title = "DOUBLE!", subtitle = "2 STRIKES IN A ROW", seconds = 3.6f,
                        dancers = 6, confetti = 80, top = Yellow, bottom = HotPink, burst = Cyan,
                    };
                case 3:
                    return new CelebrationStyle
                    {
                        title = "TURKEY!", subtitle = "3 STRIKES IN A ROW", seconds = 4.2f,
                        dancers = 8, confetti = 110, top = Yellow, bottom = Orange, burst = Purple,
                    };
                default:
                    return new CelebrationStyle
                    {
                        title = streak == 4 ? "FOUR-BAGGER!" : streak == 5 ? "FIVE-BAGGER!" : "ON FIRE!",
                        subtitle = streak + " STRIKES IN A ROW", seconds = 4.6f,
                        dancers = 10, confetti = 130, rainbow = true, burst = HotPink,
                    };
            }
        }

        public static CelebrationStyle HighScore(int total)
        {
            return new CelebrationStyle
            {
                title = "NEW HIGH SCORE!", subtitle = total + " POINTS", seconds = 4.5f,
                dancers = 10, confetti = 140, rainbow = true, burst = Lime,
            };
        }
    }
}
