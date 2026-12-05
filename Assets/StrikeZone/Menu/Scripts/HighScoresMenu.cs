using System;
using System.Globalization;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// The High Scores window (the HIGH SCORES button on the title screen), and the small window
    /// that asks for a name when a game makes the table. The scores themselves are in HighScores.
    /// </summary>
    public static class HighScoresMenu
    {
        // Where each column starts, as a share of the window's width.
        const string Row = "<pos=2%>{0}<pos=14%>{1}<pos=36%>{2}<pos=54%>{3}<pos=71%>{4}<pos=86%>{5}";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => MenuPanel.Register("HIGH SCORES", () => Open());

        /// <summary>Shows the table. Pass an entry to pick it out in gold.</summary>
        public static void Open(HighScoreEntry highlight = null)
        {
            MenuPanel.Open("HIGH SCORES", new Vector2(1040f, 860f), panel =>
            {
                var column = panel.Column();
                var heading = panel.Label(column, string.Format(Row, "", "NAME", "SCORE", "STRIKES", "SPARES", "DATE"), 22f, 34f);
                heading.color = MenuPanel.Muted;
                heading.fontStyle = TMPro.FontStyles.Bold;

                var scores = HighScores.All;
                for (int i = 0; i < HighScores.Size; i++)
                {
                    string rank = (i + 1) + ".";
                    if (i >= scores.Count)
                    {
                        panel.Label(column, string.Format(Row, rank, "---", "", "", "", ""), 30f, 36f).color = new Color(1f, 1f, 1f, 0.25f);
                        continue;
                    }
                    var entry = scores[i];
                    var line = panel.Label(column, string.Format(Row, rank, entry.name, entry.score,
                        Count(entry.strikes), Count(entry.spares), Day(entry.date)), 30f, 36f);
                    line.fontStyle = TMPro.FontStyles.Bold;
                    if (entry == highlight) line.color = MenuPanel.Gold;
                }

                if (scores.Count == 0)
                    panel.Label(column, "Finish a game to put your name on the board.", 24f, 34f).color = MenuPanel.Muted;
                panel.Button(column, "DONE", panel.Close);
            });
        }

        /// <summary>Asks whose score this is, saves the name, then shows the table with it picked out.</summary>
        public static void AskName(HighScoreEntry entry)
        {
            int rank = HighScores.RankOf(entry);
            if (rank == 0) return;

            string name = entry.name;
            string title = rank == 1 ? "NEW HIGH SCORE" : "TOP 10 SCORE";
            MenuPanel.Open(title, new Vector2(720f, 470f), panel =>
            {
                var column = panel.Column();
                var summary = panel.Label(column, entry.score + " points   ·   " + Place(rank) + " place", 30f, 52f);
                summary.alignment = TMPro.TextAlignmentOptions.Center;
                panel.NameEntry(column, "Type your name", name, HighScores.NameLength, typed => name = typed);
                panel.Button(column, "SAVE", panel.Close);
            }, () =>
            {
                HighScores.Rename(entry, name);
                Open(entry);
            });
        }

        static string Count(int value) => value < 0 ? "-" : value.ToString();

        static string Place(int rank) => rank == 1 ? "1st" : rank == 2 ? "2nd" : rank == 3 ? "3rd" : rank + "th";

        /// <summary>"2026-12-04" becomes "4 DEC".</summary>
        static string Day(string date)
        {
            return DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
                ? day.ToString("d MMM", CultureInfo.InvariantCulture).ToUpperInvariant()
                : "";
        }
    }
}
