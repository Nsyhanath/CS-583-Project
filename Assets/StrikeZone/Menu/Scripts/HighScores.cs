using System;
using System.Collections.Generic;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>One finished game on the high score table.</summary>
    [Serializable]
    public class HighScoreEntry
    {
        public string name;
        public int score;
        /// <summary>-1 when not known (a score saved before the table existed).</summary>
        public int strikes = -1;
        public int spares = -1;
        /// <summary>The day it was bowled, as year-month-day.</summary>
        public string date;
    }

    /// <summary>
    /// The ten best games played on this computer. Saved with PlayerPrefs.
    ///
    ///   var entry = HighScores.Add(187, strikes, spares);   null if it didn't make the table
    ///   HighScores.Rename(entry, "PAT");
    ///   foreach (var e in HighScores.All) ...                best first
    /// </summary>
    public static class HighScores
    {
        public const int Size = 10;
        public const int NameLength = 3;

        const string TableKey = "StrikeZone.HighScores";
        const string NameKey = "StrikeZone.PlayerName";
        const string OldBestKey = "StrikeZone.BowlingHighScore"; // the single best score, from before the table

        [Serializable]
        class Table { public List<HighScoreEntry> entries = new(); }

        static Table table;

        /// <summary>Best first.</summary>
        public static IReadOnlyList<HighScoreEntry> All => Load().entries;

        public static int Best => All.Count > 0 ? All[0].score : 0;

        /// <summary>The name typed last time, offered again for the next score.</summary>
        public static string LastName => PlayerPrefs.GetString(NameKey, "AAA");

        /// <summary>1 for the top of the table. 0 if the entry isn't on it.</summary>
        public static int RankOf(HighScoreEntry entry) => Load().entries.IndexOf(entry) + 1;

        /// <summary>Puts a finished game on the table if it is good enough. Returns it, or null if it isn't.</summary>
        public static HighScoreEntry Add(int score, int strikes, int spares)
        {
            var entries = Load().entries;
            if (score <= 0 || (entries.Count >= Size && score <= entries[entries.Count - 1].score)) return null;

            var entry = new HighScoreEntry
            {
                name = LastName,
                score = score,
                strikes = strikes,
                spares = spares,
                date = DateTime.Now.ToString("yyyy-MM-dd"),
            };
            // An equal score goes below the one that got there first.
            int at = 0;
            while (at < entries.Count && entries[at].score >= score) at++;
            entries.Insert(at, entry);
            if (entries.Count > Size) entries.RemoveRange(Size, entries.Count - Size);
            Save();
            return entry;
        }

        public static void Rename(HighScoreEntry entry, string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            entry.name = name;
            PlayerPrefs.SetString(NameKey, name);
            Save();
        }

        public static void Clear()
        {
            table = new Table();
            PlayerPrefs.DeleteKey(OldBestKey);
            Save();
        }

        static Table Load()
        {
            if (table != null) return table;
            table = JsonUtility.FromJson<Table>(PlayerPrefs.GetString(TableKey, "")) ?? new Table();

            // Carry over the best score from before there was a table.
            int oldBest = PlayerPrefs.GetInt(OldBestKey, 0);
            if (table.entries.Count == 0 && oldBest > 0)
            {
                table.entries.Add(new HighScoreEntry { name = "---", score = oldBest, date = "" });
                Save();
            }
            return table;
        }

        static void Save()
        {
            PlayerPrefs.SetString(TableKey, JsonUtility.ToJson(table));
            PlayerPrefs.Save();
        }

        // The table is kept in memory between scenes. Forget it when Play starts in the editor
        // (where memory isn't always cleared), so it is read from disk again.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => table = null;
    }
}
